# Um leitor pequeno de FBX em TEXTO (ASCII), só para as malhas.
#
# O importador do Blender recusa o FBX em texto ("ASCII FBX files are not supported"), e o Cracked Tree Trunk (Aliosa)
# vem assim (FBX 7.7 do 3ds Max). Em vez de passar pela Unity (que está aberta e não deve ser mexida), este arquivo lê
# o texto direto: os vértices, os polígonos, as normais e o UV de cada Geometry, o nome do Model a que ela pertence e a
# transformação do Model (a geométrica, que o 3ds Max usa para o pivô, e a do nó). Só Python puro (sem bpy, sem
# numpy), para poder ser conferido fora do Blender com python -I.
#
# O que sai de ler(): uma lista de malhas, cada uma um dicionário com
#   nome, verts [(x, y, z)], polys [[i, j, k...]], normais [(x, y, z) por canto, na ordem dos cantos dos polys],
#   uvs [(u, v) por canto] (ou None), já na unidade metro e nos eixos do ARQUIVO (o "para cima" que o cabeçalho diz).
# E os eixos do arquivo: {"up": (eixo, sinal), "front": (eixo, sinal), "coord": (eixo, sinal), "metro": fator}.

import math
import re

_NUM = re.compile(r"[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?")


def _numeros(texto):
    return [float(x) for x in _NUM.findall(texto)]


def _array(bloco, nome):
    """O array 'nome: *N { a: ... }' de dentro de um bloco de texto (o primeiro que aparecer), ou None."""
    m = re.search(r"\b" + nome + r":\s*\*(\d+)\s*\{\s*a:([^}]*)\}", bloco)
    if not m:
        return None
    vals = _numeros(m.group(2))
    if len(vals) != int(m.group(1)):
        raise ValueError(f"o array {nome} diz {m.group(1)} valores e tem {len(vals)}")
    return vals


def _blocos(texto, cabeca):
    """Os blocos que começam com a regex 'cabeca' e terminam na chave que fecha (contando as chaves)."""
    out = []
    for m in re.finditer(cabeca, texto):
        i = texto.index("{", m.end() - 1)
        nivel = 0
        j = i
        while True:
            ch = texto[j]
            if ch == "{":
                nivel += 1
            elif ch == "}":
                nivel -= 1
                if nivel == 0:
                    break
            j += 1
        out.append((m, texto[i + 1:j]))
    return out


def _prop(bloco, nome, padrao):
    """Uma propriedade P: "nome", ... com 3 números no fim (os vetores do Model)."""
    m = re.search(r'P:\s*"' + re.escape(nome) + r'"[^\n]*', bloco)
    if not m:
        return padrao
    vals = _numeros(m.group(0).split('"')[-1])
    return tuple(vals[-3:]) if len(vals) >= 3 else padrao


def _prop1(bloco, nome, padrao):
    m = re.search(r'P:\s*"' + re.escape(nome) + r'"[^\n]*', bloco)
    if not m:
        return padrao
    vals = _numeros(m.group(0).split('"')[-1])
    return vals[-1] if vals else padrao


# ---------------------------------------------------------------- matrizes 4x4 em listas (sem mathutils)

def _mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]


def _identidade():
    return [[1.0 if i == j else 0.0 for j in range(4)] for i in range(4)]


def _translacao(t):
    m = _identidade()
    m[0][3], m[1][3], m[2][3] = t
    return m


def _escala(s):
    m = _identidade()
    m[0][0], m[1][1], m[2][2] = s
    return m


def _rot_xyz(graus):
    """A rotação do FBX (ordem XYZ: primeiro X, depois Y, depois Z), como matriz Rz * Ry * Rx."""
    x, y, z = (math.radians(g) for g in graus)
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    rx = [[1, 0, 0, 0], [0, cx, -sx, 0], [0, sx, cx, 0], [0, 0, 0, 1]]
    ry = [[cy, 0, sy, 0], [0, 1, 0, 0], [-sy, 0, cy, 0], [0, 0, 0, 1]]
    rz = [[cz, -sz, 0, 0], [sz, cz, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1]]
    return _mul(rz, _mul(ry, rx))


def _aplicar(m, p, w=1.0):
    return tuple(m[i][0] * p[0] + m[i][1] * p[1] + m[i][2] * p[2] + m[i][3] * w for i in range(3))


def _inversa_transposta_3(m):
    """Para as normais: a inversa transposta da parte 3x3 (a escala da geometria é uniforme, mas fica certo sempre)."""
    a = [row[:3] for row in m[:3]]
    det = (a[0][0] * (a[1][1] * a[2][2] - a[1][2] * a[2][1]) - a[0][1] * (a[1][0] * a[2][2] - a[1][2] * a[2][0])
           + a[0][2] * (a[1][0] * a[2][1] - a[1][1] * a[2][0]))
    cof = [[(a[(i + 1) % 3][(j + 1) % 3] * a[(i + 2) % 3][(j + 2) % 3]
             - a[(i + 1) % 3][(j + 2) % 3] * a[(i + 2) % 3][(j + 1) % 3]) / det for j in range(3)] for i in range(3)]
    return cof  # a matriz dos cofatores / det = (A^-1)^T


def _normalizar(v):
    n = math.sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]) or 1.0
    return (v[0] / n, v[1] / n, v[2] / n)


# ---------------------------------------------------------------- a leitura

def ler(caminho):
    with open(caminho, "r", encoding="utf-8", errors="replace") as fh:
        texto = fh.read()
    if not texto.lstrip().startswith("; FBX"):
        raise ValueError("não é um FBX em texto: " + caminho)

    gs = _blocos(texto, r"GlobalSettings:\s*\{")
    g = gs[0][1] if gs else ""
    eixos = {
        "up": (int(_prop1(g, "UpAxis", 1)), int(_prop1(g, "UpAxisSign", 1))),
        "front": (int(_prop1(g, "FrontAxis", 2)), int(_prop1(g, "FrontAxisSign", 1))),
        "coord": (int(_prop1(g, "CoordAxis", 0)), int(_prop1(g, "CoordAxisSign", 1))),
        # UnitScaleFactor = quantos centímetros vale uma unidade do arquivo
        "metro": _prop1(g, "UnitScaleFactor", 1.0) / 100.0,
    }

    geometrias = {}
    for m, bloco in _blocos(texto, r"Geometry:\s*(\d+),\s*\"[^\"]*\",\s*\"Mesh\"\s*\{"):
        gid = m.group(1)
        verts = _array(bloco, "Vertices")
        pvi = _array(bloco, "PolygonVertexIndex")
        normais = None
        nb = _blocos(bloco, r"LayerElementNormal:\s*\d+\s*\{")
        if nb:
            nbloco = nb[0][1]
            if '"ByPolygonVertex"' not in nbloco or '"Direct"' not in nbloco:
                raise ValueError("normais num formato que este leitor não conhece")
            normais = _array(nbloco, "Normals")
        uvs = None
        ub = _blocos(bloco, r"LayerElementUV:\s*\d+\s*\{")
        if ub:
            ubloco = ub[0][1]
            if '"ByPolygonVertex"' not in ubloco:
                raise ValueError("UV num formato que este leitor não conhece")
            uv = _array(ubloco, "UV")
            if '"IndexToDirect"' in ubloco:
                idx = _array(ubloco, "UVIndex")
                uvs = [(uv[2 * int(i)], uv[2 * int(i) + 1]) for i in idx]
            else:
                uvs = [(uv[2 * i], uv[2 * i + 1]) for i in range(len(uv) // 2)]
        geometrias[gid] = {"verts": verts, "pvi": pvi, "normais": normais, "uvs": uvs}

    modelos = {}
    for m, bloco in _blocos(texto, r"Model:\s*(\d+),\s*\"Model::([^\"]*)\",\s*\"Mesh\"\s*\{"):
        # a transformação geométrica (o pivô do 3ds Max): mexe só nos vértices, não passa para os filhos
        geo = _mul(_translacao(_prop(bloco, "GeometricTranslation", (0, 0, 0))),
                   _mul(_rot_xyz(_prop(bloco, "GeometricRotation", (0, 0, 0))),
                        _escala(_prop(bloco, "GeometricScaling", (1, 1, 1)))))
        # o nó: T * Rpre * R * S (sem pai: todos os Model deste pacote ficam na raiz)
        no = _mul(_translacao(_prop(bloco, "Lcl Translation", (0, 0, 0))),
                  _mul(_rot_xyz(_prop(bloco, "PreRotation", (0, 0, 0))),
                       _mul(_rot_xyz(_prop(bloco, "Lcl Rotation", (0, 0, 0))),
                            _escala(_prop(bloco, "Lcl Scaling", (1, 1, 1))))))
        modelos[m.group(1)] = {"nome": m.group(2), "matriz": _mul(no, geo)}

    # Geometry -> Model pelas conexões "OO"
    dono = {}
    for a, b in re.findall(r'C:\s*"OO",\s*(\d+),\s*(\d+)', texto):
        if a in geometrias and b in modelos:
            dono[a] = b

    malhas = []
    for gid, geo in geometrias.items():
        mod = modelos.get(dono.get(gid))
        mat = mod["matriz"] if mod else _identidade()
        k = eixos["metro"]
        mat = _mul(_escala((k, k, k)), mat)
        nmat = _inversa_transposta_3(mat)
        vs = geo["verts"]
        verts = [_aplicar(mat, (vs[3 * i], vs[3 * i + 1], vs[3 * i + 2])) for i in range(len(vs) // 3)]
        polys, atual = [], []
        for x in geo["pvi"]:
            i = int(x)
            if i < 0:
                atual.append(-i - 1)  # o último canto do polígono vem negado (~i)
                polys.append(atual)
                atual = []
            else:
                atual.append(i)
        normais = None
        if geo["normais"]:
            ns = geo["normais"]
            normais = [_normalizar(tuple(sum(nmat[r][c] * ns[3 * i + c] for c in range(3)) for r in range(3)))
                       for i in range(len(ns) // 3)]
        malhas.append({"nome": mod["nome"] if mod else gid, "verts": verts, "polys": polys,
                       "normais": normais, "uvs": geo["uvs"]})
    malhas.sort(key=lambda m: m["nome"])
    return malhas, eixos


if __name__ == "__main__":
    import sys
    ms, ex = ler(sys.argv[1])
    print("eixos", ex)
    for m in ms:
        xs = [v[0] for v in m["verts"]]
        ys = [v[1] for v in m["verts"]]
        zs = [v[2] for v in m["verts"]]
        tris = sum(len(p) - 2 for p in m["polys"])
        print(m["nome"], "verts", len(m["verts"]), "polys", len(m["polys"]), "tris", tris,
              "uv", bool(m["uvs"]), "normais", bool(m["normais"]),
              "x", round(min(xs), 3), round(max(xs), 3), "y", round(min(ys), 3), round(max(ys), 3),
              "z", round(min(zs), 3), round(max(zs), 3))
