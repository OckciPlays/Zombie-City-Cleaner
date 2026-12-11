# A toca do guaxinim (06/12/2026): o "Cracked Tree Trunk" (Aliosa) virado numa toca de verdade.
#
# O pacote é um toco oco de árvore quebrada, em pé: 3,55 m do pé das raízes até a ponta da lasca mais alta, as raízes
# abertas em saia (2,8 x 2,2 m no chão) e o oco por dentro com o fundo a uns 0,5 m do chão. Ele já vem com 4 LODs
# (3.309, 1.650, 810 e 149 triângulos) e com texturas de 4096 (a cor, a normal, a oclusão e um mapa metálico/brilho
# em TGA de 67 MB, que NÃO vai para o jogo). O FBX é em texto (o importador do Blender recusa), então a malha é lida pelo
# fbx_texto.py, aqui do lado.
#
# O que este script faz:
# - deixa o toco em pé, na escala do pacote (já é a real), o eixo do tronco em x = y = 0 e o chão em z = 0 no ponto
#   onde a saia das raízes inteira fica enterrada (nada flutua, nem a ponta de uma raiz);
# - abre a BOCA DA TOCA no chão: o toco tem uma rachadura na frente (o lado -Y) que só abre a ~0,7 m do chão e com
#   0,05 a 0,35 m de largura, onde um guaxinim não passa. A rachadura é puxada para baixo (só para baixo, então nada
#   sai do chão) e aberta para os lados, com pesos suaves; a parede que ficava embaixo dela vai para dentro da terra.
#   A boca fica olhando para -Y no Blender, que é +Z (a frente) na Unity;
# - TocaDoGuaxinim (o LOD0 do pacote, deformado) e TocaDoGuaxinim_LOD1 (o LOD1 do pacote, com a mesma deformação);
# - TocaDoGuaxinim_Colisor: um sólido simples (dois prismas de 16 lados) que fecha o tronco até 2,4 m e deixa um
#   bolsão na boca, do chão até a altura livre da boca, entrando no oco;
# - BocaDaToca: um ponto vazio no chão, na frente da boca, sem giro: a frente dele (+Z na Unity) aponta para fora da
#   toca, que é por onde os guaxinins saem;
# - as texturas: a cor em 1024 (com a oclusão do pacote misturada e o tom puxado para a casca dos nossos pinheiros) e a
#   normal em 512. O mapa metálico/brilho fica de fora: o material é fosco (rugosidade 0,92, metálico 0).
#
# Rodar: blender -b --factory-startup --disable-autoexec --python toca.py

import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comum as c
import fbx_texto

import math
import re

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

PARTE = "toca"
PASTA = c.SAIDA + "/Toca"
ORIGEM = c.TESTE + "/CrackedTree"
FBX_ORIGEM = ORIGEM + "/models/urp/crackedOldTree.fbx"
TEX_COR = ORIGEM + "/textures/URP/rackedTree_BaseColor.png"
TEX_NORMAL = ORIGEM + "/textures/URP/rackedTree_Normal.png"
TEX_AO = ORIGEM + "/textures/URP/rackedTree_Ambient_occlusi.png"
# (o rackedTree_metalicSmoothness.tga, de 67 MB, nunca é lido)

# A casca do pinheiro mora em Floresta/Texturas/ (o comum.py aponta para Floresta/); só lida.
CASCA = c.CASCA if os.path.exists(c.CASCA) else c.REPO + "/Assets/_Game/Art/Floresta/Texturas/T_Casca_Pinheiro.png"
TRONCOS_FBX = c.SAIDA + "/TroncoCaido/TroncosCaidos.fbx"
CERNE_PNG = c.SAIDA + "/TroncoCaido/Cerne.png"
RELATORIO_TXT = "D:/Zombiegame/Trabalho-Claude/vegetacao/relatorio_toca.txt"

NOME = "TocaDoGuaxinim"
NOME_LOD1 = "TocaDoGuaxinim_LOD1"
NOME_COLISOR = "TocaDoGuaxinim_Colisor"
NOME_BOCA = "BocaDaToca"
MAT = "Rasteira_TocaDoGuaxinim"
MAT_COLISOR = "Rasteira_TocaDoGuaxinim_Colisor"
PNG_COR = "TocaDoGuaxinim_Cor.png"
PNG_NORMAL = "TocaDoGuaxinim_Normal.png"

TAM_COR = 1024
TAM_NORMAL = 512
RUGOSIDADE = 0.92          # na Unity: Smoothness 0,08, Metallic 0
FORCA_AO = 0.5             # quanto da oclusão do pacote entra na cor (o URP Lit sem o mapa de oclusão)
PUXAR_CASCA = 0.9          # quanto o tom da cor vai para o da casca do pinheiro (0 nada, 1 tudo)
CONTRASTE_MIN = 0.6        # o espalhamento de cada canal cai no máximo para 60% (a casca do pinheiro é bem lisa)

# A boca: a largura mínima de rachadura que vira o fundo da boca, a altura em que ele fica e quanto cada lado abre.
LARGURA_DA_BOCA = 0.28     # (m) a altura da rachadura onde ela já tem esta largura desce até ALTURA_DO_FUNDO
ALTURA_DO_FUNDO = 0.06     # (m) acima do chão
ABRE_CADA_LADO = 0.10      # (m) a rachadura abre isso para cada lado, embaixo
SUAVE_ALTURA = 1.8         # (m) acima do fundo da boca, a descida some aos poucos nesta altura (o estico da casca)
CHAO_DO_OCO = 0.02         # (m) o fundo do oco perto da boca não desce abaixo disso (não briga com a terra)
ENTERRADO = -0.12          # (m) as faces com todos os vértices abaixo disso saem (ficam dentro da terra)

# O guaxinim de teste: 0,7 de comprimento x 0,3 de largura x 0,3 de altura.
GUAXINIM = (0.30, 0.70, 0.30)
COLISOR_LADOS = 16
COLISOR_TOPO = 2.4
COLISOR_RECUO = 0.03       # o colisor fica 3 cm para dentro da casca (não segura o jogador no ar)

Z = Vector((0, 0, 1))


def suave(e0, e1, x):
    """O smoothstep: 0 até e0, 1 a partir de e1, em S no meio (e0 > e1 inverte)."""
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


# ================================================================ 1. a leitura e o lugar no mundo

def ler_lods():
    """Os LOD0 e LOD1 do pacote em listas (vértices em Z para cima, polígonos, UV por canto, normal por canto)."""
    malhas, eixos = fbx_texto.ler(FBX_ORIGEM)
    if eixos["up"] != (1, 1):
        raise RuntimeError(f"o FBX não é Y para cima: {eixos}")
    out = {}
    for m in malhas:
        if m["nome"].endswith("_LOD0") or m["nome"].endswith("_LOD1"):
            # Y para cima (arquivo) -> Z para cima (Blender): (x, y, z) -> (x, -z, y), uma rotação (não espelha)
            m["verts"] = [Vector((v[0], -v[2], v[1])) for v in m["verts"]]
            m["normais"] = [Vector((n[0], -n[2], n[1])) for n in m["normais"]]
            out[m["nome"][-4:]] = m
    return out, eixos


def criar_malha(nome, m, desloca):
    """Cria o objeto. A face cuja ordem dos cantos aponta contra as normais do arquivo é virada (o 3ds Max manda a
    normal; a Unity desenha pela ordem). Devolve o objeto e quantas faces viraram."""
    me = bpy.data.meshes.new(nome)
    vs = [v + desloca for v in m["verts"]]
    polys = []
    viradas = 0
    k = 0
    cantos_uv = []
    for p in m["polys"]:
        ns = m["normais"][k:k + len(p)]
        uvs = m["uvs"][k:k + len(p)]
        k += len(p)
        a, b, cc = (vs[i] for i in p[:3])
        n_face = (b - a).cross(cc - a)
        media = sum(ns, Vector())
        if n_face.length > 1e-12 and n_face.dot(media) < 0:
            p = list(reversed(p))
            uvs = list(reversed(uvs))
            viradas += 1
        polys.append(p)
        cantos_uv.extend(uvs)
    me.from_pydata([tuple(v) for v in vs], [], polys)
    uv = me.uv_layers.new(name="UVMap")
    for i, u in enumerate(cantos_uv):
        uv.data[i].uv = u
    me.validate(clean_customdata=False)
    me.update()
    o = bpy.data.objects.new(nome, me)
    bpy.context.scene.collection.objects.link(o)
    return o, viradas


def bordas_abertas_z(o):
    """Os z dos vértices nas bordas abertas (a beira da saia das raízes, que é aberta por baixo)."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    zs = sorted({v.index: v.co.z for e in bm.edges if e.is_boundary for v in e.verts}.values())
    bm.free()
    return zs


def lugar(lods):
    """O deslocamento que põe o eixo do tronco em x = y = 0 e o chão em z = 0.

    O eixo: o meio da caixa dos vértices entre 0,9 e 1,5 m (o tronco já sem a saia). O chão: o z mais alto da beira
    aberta da saia, mais 1 cm, para a saia inteira ficar enterrada (a beira solta mostraria o oco por baixo)."""
    m = lods["LOD0"]
    z0 = min(v.z for v in m["verts"])
    faixa = [v for v in m["verts"] if z0 + 0.9 <= v.z <= z0 + 1.5]
    cx = (min(v.x for v in faixa) + max(v.x for v in faixa)) / 2
    cy = (min(v.y for v in faixa) + max(v.y for v in faixa)) / 2
    # um objeto provisório só para achar a beira aberta
    o, _ = criar_malha("_sonda", m, Vector((0, 0, 0)))
    # só a beira de baixo (até 0,6 m do pé): se houver alguma borda aberta lá em cima, ela não mexe no chão
    zs = [z for z in bordas_abertas_z(o) if z < z0 + 0.6]
    bpy.data.objects.remove(o, do_unlink=True)
    chao = max(zs) + 0.01
    info = {"z_mais_baixo_do_pacote": round(z0, 3), "beira_aberta_vertices": len(zs),
            "beira_aberta_z_min_max": [round(zs[0] - chao, 3), round(zs[-1] - chao, 3)],
            "raizes_enterradas_ate_m": round(chao - z0, 3), "eixo_no_pacote_xy": [round(cx, 3), round(cy, 3)]}
    return Vector((-cx, -cy, -chao)), info


# ================================================================ 2. a boca da toca

def _bvh(o):
    return BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get())


def passa(bvh, x, h, y_alem=0.0):
    """Um raio de fora, vindo de -Y em direção a +Y, na posição (x, h): passa pela parede da frente? (sem bater em nada
    antes de chegar em y = y_alem)."""
    hit = bvh.ray_cast(Vector((x, -4.0, h)), Vector((0, 1, 0)), 10.0)
    return hit[0] is None or hit[0].y > y_alem


def mapa_da_frente(bvh, alturas, xs, y_alem=0.0):
    """Para cada altura, os trechos abertos (x_ini, x_fim) vistos da frente."""
    out = {}
    for h in alturas:
        abertos = [passa(bvh, x, h, y_alem) for x in xs]
        trechos = []
        ini = None
        for x, a in zip(xs, abertos):
            if a and ini is None:
                ini = x
            if not a and ini is not None:
                trechos.append((ini, x))
                ini = None
        if ini is not None:
            trechos.append((ini, xs[-1]))
        out[round(h, 3)] = trechos
    return out


def achar_rachadura(o):
    """A linha do meio da rachadura da frente (-Y), altura por altura, e a altura onde ela fica larga para a boca."""
    bvh = _bvh(o)
    xs = [i * 0.01 for i in range(-60, 61)]
    alturas = [0.2 + i * 0.025 for i in range(0, 73)]   # 0,2 a 2,0 m
    mapa = mapa_da_frente(bvh, alturas, xs)
    linha = []      # (h, x_esq, x_dir)
    atual = None
    for h in alturas:
        trechos = [t for t in mapa[round(h, 3)] if t[1] - t[0] >= 0.02]
        if not trechos:
            if atual is not None:
                linha.append((h, None, None))
            continue
        alvo = 0.0 if atual is None else atual
        t = min(trechos, key=lambda t: abs((t[0] + t[1]) / 2 - alvo))
        if atual is None and abs((t[0] + t[1]) / 2) > 0.35:
            continue
        atual = (t[0] + t[1]) / 2
        linha.append((h, t[0], t[1]))
    validas = [(h, a, b) for h, a, b in linha if a is not None]
    soleira = validas[0][0]
    larga = next((h for h, a, b in validas if b - a >= LARGURA_DA_BOCA), None)
    if larga is None:
        raise RuntimeError("a rachadura da frente nunca chega à largura da boca")
    return {"linha": validas, "soleira": soleira, "larga": larga}


def centro_da_rachadura(rach, h):
    """O x do meio da rachadura na altura h (abaixo da soleira, o da soleira; acima do último, o do último)."""
    pts = [(hh, (a + b) / 2) for hh, a, b in rach["linha"]]
    if h <= pts[0][0]:
        return pts[0][1]
    if h >= pts[-1][0]:
        return pts[-1][1]
    for (h0, x0), (h1, x1) in zip(pts, pts[1:]):
        if h0 <= h <= h1:
            t = (h - h0) / (h1 - h0) if h1 > h0 else 0
            return x0 + (x1 - x0) * t
    return pts[-1][1]


def deformar(o, rach):
    """Abre a boca: a rachadura da frente desce e abre para os lados. Só a frente do toco (y < 0) mexe.

    - desce = L * frente * meio * altura: L leva a altura onde a rachadura tem LARGURA_DA_BOCA até ALTURA_DO_FUNDO;
      frente vai de 0 (no eixo) a 1 (da parede da frente para fora); meio é 1 até 0,25 m do meio da rachadura e some
      a 0,75 m; altura é 1 até a altura larga e some em SUAVE_ALTURA acima dela;
    - abre = ABRE_CADA_LADO para cada lado do meio da rachadura (some a 0,5 m dele), só embaixo (some de 1,2 a 2,0 m
      da altura original): os dois lábios da rachadura se afastam; abaixo da soleira a parede estica, mas desce para
      dentro da terra;
    - o fundo do oco (os vértices a menos de 0,5 m do eixo) não desce abaixo de CHAO_DO_OCO: vira uma rampa até a boca.
    Tudo só desce, então nada que estava no chão sai dele."""
    L = rach["larga"] - ALTURA_DO_FUNDO
    h_larga = rach["larga"]
    for v in o.data.vertices:
        p = v.co
        h = p.z
        d = -p.y
        lat = p.x - centro_da_rachadura(rach, h)
        frente = suave(0.05, 0.40, d)
        if frente <= 0:
            continue
        meio = 1.0 - suave(0.25, 0.75, abs(lat))
        alto = 1.0 - suave(h_larga, h_larga + SUAVE_ALTURA, h)
        desce = L * frente * meio * alto
        alto_abre = 1.0 - suave(h_larga + 0.25, h_larga + 1.05, h)
        abre = math.copysign(ABRE_CADA_LADO, lat) * (1.0 - suave(0.0, 0.5, abs(lat))) * frente * alto_abre
        nz = h - desce
        if math.hypot(p.x, p.y) < 0.5:
            nz = max(nz, min(h, CHAO_DO_OCO))
        v.co = Vector((p.x + abre, p.y, nz))
    o.data.update()
    return L


def tirar_enterrado(o):
    """Tira as faces com todos os vértices abaixo de ENTERRADO (dentro da terra, ninguém vê) e os vértices soltos."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    fora = [f for f in bm.faces if all(v.co.z < ENTERRADO for v in f.verts)]
    n = len(fora)
    bmesh.ops.delete(bm, geom=fora, context="FACES_ONLY")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(o.data)
    bm.free()
    o.data.update()
    return n


def normais_lisas(o):
    """O LOD0 do pacote vem com uma normal por vértice (todo liso); depois de deformar, as normais são refeitas lisas."""
    o.data.shade_smooth()


def tris(o):
    o.data.calc_loop_triangles()
    return len(o.data.loop_triangles)


def medir_boca(objs):
    """A boca vista de frente: em cada altura, o trecho aberto que passa da parede (o raio chega a y > -0,25 sem bater;
    o fundo do oco sobe em rampa logo atrás). Devolve o mapa e as medidas pelo pior dos objetos."""
    xs = [i * 0.01 for i in range(-60, 61)]
    alturas = [0.02 + i * 0.02 for i in range(0, 40)]
    res = {}
    for o in objs:
        mapa = mapa_da_frente(_bvh(o), alturas, xs, y_alem=-0.25)
        res[o.name] = mapa
    return res, alturas


def caixa(nome, centro, tam, mat=None):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=centro)
    b = bpy.context.active_object
    b.name = nome
    b.scale = tam
    # tudo assado na malha: o BVHTree.FromObject lê a malha no espaço do objeto, sem o lugar dele
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if mat:
        c.por_material(b, mat)
    return b


def bate(o, outro):
    """Quantos pares de triângulos se cruzam entre os dois objetos (0 = o guaxinim passa sem encostar)."""
    dg = bpy.context.evaluated_depsgraph_get()
    a = BVHTree.FromObject(o, dg)
    b = BVHTree.FromObject(outro, dg)
    return len(a.overlap(b))


def teste_do_guaxinim(objs, x_boca, y_parede):
    """A caixa do guaxinim (0,3 x 0,7 x 0,3) entra pela boca, de frente (ao longo de +Y), 4 cm acima do chão: até onde
    ela vai sem encostar em nenhuma face de cada LOD (o quanto do corpo fica dentro da parede da frente)."""
    out = {}
    for o in objs:
        prof = None
        for k in range(0, 61):
            frente_y = y_parede - 0.10 + k * 0.01  # o focinho
            cen = (x_boca, frente_y - GUAXINIM[1] / 2, 0.04 + GUAXINIM[2] / 2)
            b = caixa("_guaxinim_teste", cen, GUAXINIM)
            n = bate(o, b)
            bpy.data.objects.remove(b, do_unlink=True)
            if n:
                break
            prof = frente_y - y_parede
        out[o.name] = None if prof is None else round(prof, 2)
    return out


# ================================================================ 3. o colisor

def raio_de_fora(bvh, ang, h, r_max=3.0):
    """O raio (distância do eixo) da primeira casca que um raio vindo de fora, na direção do eixo, encontra."""
    d = Vector((math.cos(ang), math.sin(ang), 0))
    hit = bvh.ray_cast(d * r_max + Vector((0, 0, h)), -d, r_max)
    if hit[0] is None:
        return None
    return Vector((hit[0].x, hit[0].y, 0)).length


def contorno(bvh, h, lados, boca_ang=None, boca_meia=0.0):
    """Os raios do tronco em volta (lados direções), na altura h. As direções que passam pela rachadura (ou que caem
    no setor da boca) pegam a média das vizinhas boas, para o colisor não entrar nas fendas."""
    angs = [-math.pi / 2 + 2 * math.pi * j / lados for j in range(lados)]  # a primeira direção é a da boca (-Y)
    rs = []
    for a in angs:
        r = raio_de_fora(bvh, a, h)
        no_setor = boca_ang is not None and abs(math.atan2(math.sin(a - boca_ang), math.cos(a - boca_ang))) < boca_meia
        rs.append(None if (r is None or r < 0.3 or no_setor) else r)
    for j in range(lados):
        if rs[j] is None:
            viz = [rs[(j + k) % lados] for k in (-2, -1, 1, 2) if rs[(j + k) % lados] is not None]
            rs[j] = sum(viz) / len(viz) if viz else 0.6
    return angs, rs


def montar_colisor(o, x_boca, meia_largura, teto, y_fundo):
    """Dois prismas fechados (a Unity aceita várias cascas num MeshCollider estático):
    - a base, do chão (-0,15) até o teto da boca: o contorno do tronco a 0,35 m de altura, com o bolsão da boca
      recortado (largura 2 x meia_largura, do lado de fora até y_fundo, já dentro do oco);
    - o corpo, do teto da boca até COLISOR_TOPO: anéis em 3 alturas, fechado em cima e embaixo (o embaixo é o teto
      do bolsão)."""
    bvh = _bvh(o)
    lados = COLISOR_LADOS
    bm = bmesh.new()

    def anel(h_amostra, z, setor=0.0):
        angs, rs = contorno(bvh, h_amostra, lados, boca_ang=-math.pi / 2, boca_meia=setor)
        return [Vector((math.cos(a) * min(r - COLISOR_RECUO, 1.05), math.sin(a) * min(r - COLISOR_RECUO, 1.05), z))
                for a, r in zip(angs, rs)]

    # --- a base com o bolsão: o contorno em volta, começando logo à direita da boca e voltando pela boca
    base = anel(0.35, 0.0, setor=math.radians(15))
    # o y da parede da frente nas duas beiras do bolsão (a reta entre os vizinhos do contorno, nesse x)
    def y_na_beira(x):
        pts = base + [base[0]]
        melhor = None
        for p, q in zip(pts, pts[1:]):
            if p.y > 0 or q.y > 0:
                continue
            if (p.x - x) * (q.x - x) <= 0 and abs(q.x - p.x) > 1e-6:
                t = (x - p.x) / (q.x - p.x)
                y = p.y + (q.y - p.y) * t
                melhor = y if melhor is None else min(melhor, y)
        return melhor
    xd, xe = x_boca + meia_largura, x_boca - meia_largura
    yd, ye = y_na_beira(xd), y_na_beira(xe)
    # os pontos do contorno que não caem dentro da largura do bolsão, na ordem em volta, a partir da direita da boca
    angs = [-math.pi / 2 + 2 * math.pi * j / lados for j in range(lados)]
    fora = [(a, p) for a, p in zip(angs, base) if not (p.y < 0 and xe <= p.x <= xd)]
    # ordenar pelo ângulo a partir da beira direita (-90° + um pouco), no sentido anti-horário
    fora.sort(key=lambda t: (t[0] - math.atan2(yd, xd)) % (2 * math.pi))
    contorno_base = ([Vector((xd, yd, 0))] + [p for _, p in fora] + [Vector((xe, ye, 0)), Vector((xe, y_fundo, 0)),
                                                                       Vector((xd, y_fundo, 0))])

    def prisma(contorno2d, z0, z1):
        baixo = [bm.verts.new((p.x, p.y, z0)) for p in contorno2d]
        cima = [bm.verts.new((p.x, p.y, z1)) for p in contorno2d]
        n = len(contorno2d)
        for j in range(n):
            k = (j + 1) % n
            bm.faces.new([baixo[j], baixo[k], cima[k], cima[j]])
        bm.faces.new(list(reversed(baixo)))
        bm.faces.new(cima)

    prisma(contorno_base, -0.15, teto)

    # --- o corpo: anéis no teto da boca, a 1,2 m e no topo (as fendas preenchidas pelos vizinhos)
    setor = math.radians(30)
    aneis = [anel(max(teto, 0.6), teto, setor), anel(1.2, 1.2, setor), anel(1.9, 1.9, setor),
             anel(2.3, COLISOR_TOPO, setor)]
    vs = [[bm.verts.new(p) for p in a] for a in aneis]
    for i in range(len(vs) - 1):
        for j in range(lados):
            k = (j + 1) % lados
            bm.faces.new([vs[i][j], vs[i][k], vs[i + 1][k], vs[i + 1][j]])
    bm.faces.new(list(reversed(vs[0])))
    bm.faces.new(vs[-1])

    bm.normal_update()
    # as faces viradas para dentro (o contorno da base pode ter saído no sentido horário): conferir pelo volume
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method="BEAUTY", ngon_method="BEAUTY")
    me = bpy.data.meshes.new(NOME_COLISOR)
    bm.to_mesh(me)
    bm.free()
    col = bpy.data.objects.new(NOME_COLISOR, me)
    bpy.context.scene.collection.objects.link(col)
    c.por_material(col, c.material(MAT_COLISOR, cor=(0.8, 0.2, 0.2)))
    return col, {"contorno_base_pontos": len(contorno_base), "bolsao_x": [round(xe, 3), round(xd, 3)],
                 "bolsao_y_parede": [round(ye, 3), round(yd, 3)], "bolsao_y_fundo": round(y_fundo, 3),
                 "bolsao_teto": round(teto, 3)}


# ================================================================ 4. as texturas

def ler_reduzida(caminho, tam, colorspace="sRGB"):
    """Lê a imagem de 4096 (em bytes, 64 MB), reduz no próprio Blender (média em caixa, em C) e devolve o array
    (tam, tam, 4) em float, a linha 0 embaixo. A imagem grande sai da memória logo depois."""
    img = bpy.data.images.load(caminho)
    img.colorspace_settings.name = colorspace
    original = tuple(img.size)
    img.scale(tam, tam)
    px = np.empty(tam * tam * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return px.reshape(tam, tam, 4), original


def mascara_do_uv(m, tam):
    """Os pixels que o UV do LOD0 cobre (para a média da cor não contar o que sobra do atlas)."""
    masc = np.zeros((tam, tam), dtype=bool)
    k = 0
    for p in m["polys"]:
        uvs = m["uvs"][k:k + len(p)]
        k += len(p)
        for i in range(1, len(p) - 1):
            tri = np.array([uvs[0], uvs[i], uvs[i + 1]], dtype=np.float64) * tam
            x0, y0 = np.floor(tri.min(axis=0)).astype(int)
            x1, y1 = np.ceil(tri.max(axis=0)).astype(int)
            x0, y0 = max(x0, 0), max(y0, 0)
            x1, y1 = min(x1, tam - 1), min(y1, tam - 1)
            if x1 < x0 or y1 < y0:
                continue
            gy, gx = np.mgrid[y0:y1 + 1, x0:x1 + 1] + 0.5
            (ax, ay), (bx, by), (cx, cy) = tri
            den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
            if abs(den) < 1e-12:
                continue
            l1 = ((by - cy) * (gx - cx) + (cx - bx) * (gy - cy)) / den
            l2 = ((cy - ay) * (gx - cx) + (ax - cx) * (gy - cy)) / den
            l3 = 1 - l1 - l2
            dentro = (l1 >= -0.01) & (l2 >= -0.01) & (l3 >= -0.01)
            masc[y0:y1 + 1, x0:x1 + 1] |= dentro
    return masc


def textura_da_cor(m):
    """A cor em 1024: a do pacote vezes a oclusão (FORCA_AO), e o tom (média e espalhamento de cada canal, só onde o UV
    cobre) puxado PUXAR_CASCA para o da casca do pinheiro do jogo. O contraste do pacote quase fica (o espalhamento
    cai no máximo para CONTRASTE_MIN), então as rachaduras e o miolo continuam lendo."""
    cor, tam_cor = ler_reduzida(TEX_COR, TAM_COR)
    ao, tam_ao = ler_reduzida(TEX_AO, TAM_COR, "Non-Color")
    casca, tam_casca = ler_reduzida(CASCA, 256)  # 1024 no disco; a média não precisa mais
    rgb = cor[..., :3] * (1.0 - FORCA_AO + FORCA_AO * ao[..., :1])
    masc = mascara_do_uv(m, TAM_COR)
    fonte = rgb[masc]
    alvo = casca[..., :3].reshape(-1, 3)
    mu_s, sd_s = fonte.mean(axis=0), fonte.std(axis=0)
    mu_d, sd_d = alvo.mean(axis=0), alvo.std(axis=0)
    k = np.clip(sd_d / np.maximum(sd_s, 1e-4), CONTRASTE_MIN, 1.25)
    puxada = (rgb - mu_s) * k + mu_d
    final = np.clip(rgb * (1 - PUXAR_CASCA) + puxada * PUXAR_CASCA, 0, 1)
    px = np.concatenate([final, np.ones(final.shape[:2] + (1,), np.float32)], axis=-1)
    caminho = c.gravar_png(px, c.pasta(PASTA) + "/" + PNG_COR)
    depois = final[masc]
    info = {"original": tam_cor, "oclusao_original": tam_ao, "casca_do_pinheiro": tam_casca,
            "cobertura_do_uv": round(float(masc.mean()), 3),
            "media_srgb_antes": [round(float(x), 3) for x in mu_s],
            "media_srgb_casca_pinheiro": [round(float(x), 3) for x in mu_d],
            "media_srgb_depois": [round(float(x), 3) for x in depois.mean(axis=0)],
            "espalhamento_antes": [round(float(x), 3) for x in sd_s],
            "espalhamento_casca": [round(float(x), 3) for x in sd_d],
            "espalhamento_depois": [round(float(x), 3) for x in depois.std(axis=0)]}
    return caminho, info


def textura_da_normal():
    """A normal em 512 (a do pacote é no padrão da Unity, Y para cima, o mesmo do Blender), renormalizada depois da
    média (a média de vetores encurta)."""
    px, tam = ler_reduzida(TEX_NORMAL, TAM_NORMAL, "Non-Color")
    n = px[..., :3] * 2 - 1
    n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-6)
    px[..., :3] = n * 0.5 + 0.5
    px[..., 3] = 1.0
    return c.gravar_png(px, c.pasta(PASTA) + "/" + PNG_NORMAL), {"original": tam}


# ================================================================ 5. o FBX

def exportar(objs, caminho):
    """Como o comum.exportar_fbx (Y para cima, a transformação assada, metros, sem giro nos objetos), mas levando
    também o ponto vazio BocaDaToca."""
    c.pasta(os.path.dirname(caminho))
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=caminho, use_selection=True, object_types={"MESH", "EMPTY"},
        apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
        axis_forward="-Z", axis_up="Y",
        bake_anim=False, mesh_smooth_type="FACE", use_mesh_modifiers=True,
        colors_type="LINEAR", prioritize_active_color=True,
        path_mode="STRIP", embed_textures=False, add_leaf_bones=False,
    )
    return caminho


def conferir_fbx(caminho, esperado):
    """Lê o FBX de volta (na mesma cena: no segundo plano não há janela para trocar de cena) e confere os nomes, os
    triângulos, as caixas e o lugar da BocaDaToca. Os objetos lidos ganham ".001" no nome, que sai na conferência."""
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=caminho)
    novos = [o for o in bpy.data.objects if o not in antes]
    bpy.context.view_layer.update()
    out = {}
    for o in novos:
        nome = re.sub(r"\.\d{3}$", "", o.name)
        d = {"tipo": o.type, "local": [round(x, 3) for x in o.matrix_world.translation],
             "giro_graus": [round(math.degrees(x), 2) for x in o.matrix_world.to_euler()]}
        if o.type == "MESH":
            ws = [o.matrix_world @ v.co for v in o.data.vertices]
            d["tris"] = tris(o)
            d["caixa_min"] = [round(min(w[i] for w in ws), 3) for i in range(3)]
            d["caixa_max"] = [round(max(w[i] for w in ws), 3) for i in range(3)]
        out[nome] = d
    for o in novos:
        bpy.data.objects.remove(o, do_unlink=True)
    faltam = [n for n in esperado if n not in out]
    return out, faltam


# ================================================================ 6. as prévias

def material_da_toca(cor, normal):
    """O material das prévias: a cor, a normal (512) e a rugosidade alta. A Unity faz o dela (o nome casa)."""
    m = c.material(MAT, cor, brilho=RUGOSIDADE)
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(normal, check_existing=True)
    tex.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(tex.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Metallic"].default_value = 0.0
    m.use_backface_culling = True  # como na Unity (o URP Lit desenha só a frente)
    return m


def foto(visiveis, caminho, cam, alvo, lente=35, chao=True):
    """Uma prévia 640x400 (EEVEE com poucas amostras): só os objetos visiveis, o chão marrom, o sol e o céu."""
    cena = bpy.context.scene
    for o in cena.objects:
        o.hide_render = o not in visiveis
    cena.render.resolution_x, cena.render.resolution_y = 640, 400
    cena.render.resolution_percentage = 100
    cena.render.image_settings.file_format = "PNG"
    cena.view_settings.view_transform = "Standard"
    motor = c._motor(cena)
    try:
        cena.eevee.taa_render_samples = 16
    except AttributeError:
        pass
    extras = []
    if chao:
        bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, 0))
        p = bpy.context.active_object
        c.por_material(p, c.material("_previa_chao", cor=(0.23, 0.18, 0.12), brilho=1.0))
        extras.append(p)
    sol = bpy.data.objects.new("_previa_sol", bpy.data.lights.new("_previa_sol", "SUN"))
    sol.data.energy = 3.5
    sol.rotation_euler = (math.radians(50), math.radians(10), math.radians(-30))
    cena.collection.objects.link(sol)
    extras.append(sol)
    mundo = cena.world or bpy.data.worlds.new("_previa_mundo")
    cena.world = mundo
    mundo.use_nodes = True
    fundo = next((n for n in mundo.node_tree.nodes if n.type == "BACKGROUND"), None)
    if fundo:
        fundo.inputs["Color"].default_value = (0.55, 0.62, 0.7, 1.0)
        fundo.inputs["Strength"].default_value = 0.9
    camera = bpy.data.objects.new("_previa_cam", bpy.data.cameras.new("_previa_cam"))
    camera.data.lens = lente
    cena.collection.objects.link(camera)
    extras.append(camera)
    camera.location = Vector(cam)
    camera.rotation_euler = (Vector(alvo) - camera.location).to_track_quat("-Z", "Y").to_euler()
    cena.camera = camera
    cena.render.filepath = caminho
    c.pasta(os.path.dirname(caminho))
    bpy.ops.render.render(write_still=True)
    for e in extras:
        bpy.data.objects.remove(e, do_unlink=True)
    for o in cena.objects:
        o.hide_render = False
    return motor


def pessoa(local):
    """A cápsula de 1,80 m (o cilindro das outras prévias, com as pontas redondas). Montada na origem e levada para
    o lugar pelo objeto (assim dá para mudar de lugar entre uma foto e outra)."""
    bpy.ops.mesh.primitive_cylinder_add(radius=0.22, depth=1.36, location=(0, 0, 0.9))
    corpo = bpy.context.active_object
    partes = [corpo]
    for z in (0.22, 1.58):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.22, location=(0, 0, z), segments=16, ring_count=8)
        partes.append(bpy.context.active_object)
    p = c.juntar(partes, "_pessoa")
    p.location = (local[0], local[1], 0)
    c.por_material(p, c.material("_previa_pessoa", cor=(0.55, 0.55, 0.6), brilho=0.8))
    return p


def importar_troncos():
    """O TroncoCaido_A do FBX que já saiu (a casca do pinheiro com o UV em metros / 0,5, as pontas com o Cerne)."""
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=TRONCOS_FBX)
    novos = [o for o in bpy.data.objects if o not in antes]
    a = next(o for o in novos if o.name.startswith("TroncoCaido_A"))
    for o in novos:
        if o is not a:
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.view_layer.update()
    for s in a.material_slots:
        if s.material and s.material.name.startswith("Rasteira_TroncoCaido_Cerne"):
            s.material = c.material("_previa_cerne", CERNE_PNG, brilho=0.95)
        elif s.material:
            s.material = c.material("_previa_casca", CASCA, brilho=0.95)
    return a


def previas(lod0, lod1, colisor, boca, x_boca, y_parede, entra, cor, normal):
    mat = material_da_toca(cor, normal)
    for o in (lod0, lod1):
        c.por_material(o, mat)
    feitas = []
    p = pessoa((1.6, -0.6))
    # o guaxinim (a caixa) entrando pela boca até onde ele passa sem encostar (no máximo metade do corpo dentro)
    nariz = y_parede + min(max(entra or 0.0, 0.0), 0.35)
    g = caixa("_guaxinim", (x_boca, nariz - GUAXINIM[1] / 2, 0.04 + GUAXINIM[2] / 2), GUAXINIM,
              c.material("_previa_guaxinim", cor=(0.42, 0.40, 0.38), brilho=0.8))
    # de lado (de +X, um pouco de cima): a boca fica na beira esquerda
    foto([lod0, p, g], c.PREVIAS + "/toca_lado.png", cam=(7.5, -2.2, 2.4), alvo=(0, 0, 1.3))
    feitas.append("toca_lado.png")
    # de frente para a boca, com a cápsula ao lado
    p.location = (x_boca + 1.25, -0.9, 0)
    foto([lod0, p, g], c.PREVIAS + "/toca_boca.png", cam=(x_boca + 0.6, -5.2, 1.3), alvo=(x_boca, 0, 0.8))
    feitas.append("toca_boca.png")
    # a boca de perto (de frente, na altura do guaxinim)
    foto([lod0, g], c.PREVIAS + "/toca_boca_perto.png", cam=(x_boca + 0.25, -2.4, 0.55), alvo=(x_boca, 0, 0.35),
         lente=40)
    feitas.append("toca_boca_perto.png")
    # ao lado do TroncoCaido_A, para comparar a cor da casca
    t = importar_troncos()
    t.matrix_world = Matrix.Translation((4.6, -0.7, 0)) @ t.matrix_world
    p.location = (2.1, 1.4, 0)
    foto([lod0, t, p], c.PREVIAS + "/toca_e_tronco.png", cam=(3.2, -9.0, 3.0), alvo=(3.0, 0, 0.9))
    feitas.append("toca_e_tronco.png")
    # o colisor por cima do LOD0 (as arestas em vermelho) e o LOD0 ao lado do LOD1
    arame = colisor.copy()
    arame.data = colisor.data.copy()
    bpy.context.scene.collection.objects.link(arame)
    mod = arame.modifiers.new("Arame", "WIREFRAME")
    mod.thickness = 0.02
    c.por_material(arame, c.material("_previa_arame", cor=(0.9, 0.1, 0.1), brilho=0.5))
    foto([lod0, arame, g], c.PREVIAS + "/toca_colisor.png", cam=(3.2, -6.0, 2.6), alvo=(0, 0, 1.0))
    feitas.append("toca_colisor.png")
    lod1.location = (3.2, 0, 0)
    foto([lod0, lod1], c.PREVIAS + "/toca_lod0_lod1.png", cam=(1.6, -9.0, 2.6), alvo=(1.6, 0, 1.4))
    lod1.location = (0, 0, 0)
    feitas.append("toca_lod0_lod1.png")
    for o in (p, g, t, arame):
        bpy.data.objects.remove(o, do_unlink=True)
    return feitas


# ================================================================ tudo

def kb(caminho):
    return round(os.path.getsize(caminho) / 1024, 1)


def construir():
    c.limpar_cena()
    lods, eixos = ler_lods()
    desloca, info_lugar = lugar(lods)
    lod0, viradas0 = criar_malha(NOME, lods["LOD0"], desloca)
    lod1, viradas1 = criar_malha(NOME_LOD1, lods["LOD1"], desloca)
    print("LUGAR", info_lugar, "viradas", viradas0, viradas1)

    # a rachadura medida no LOD0 de antes; a mesma deformação vale para o LOD1 (é uma função do lugar)
    rach = achar_rachadura(lod0)
    print("RACHADURA soleira", rach["soleira"], "larga", rach["larga"])
    L0 = deformar(lod0, rach)
    deformar(lod1, rach)
    tirados = {NOME: tirar_enterrado(lod0), NOME_LOD1: tirar_enterrado(lod1)}
    for o in (lod0, lod1):
        normais_lisas(o)

    # a boca medida depois: o meio, a largura por altura e a parede da frente no meio da boca
    x_boca = centro_da_rachadura(rach, rach["larga"])
    mapa, alturas = medir_boca([lod0, lod1])
    larguras = {}
    for nome, m in mapa.items():
        linha = []
        for h in alturas:
            ts = [t for t in m[round(h, 3)] if t[0] - 0.02 <= x_boca <= t[1] + 0.02]
            linha.append(round(ts[0][1] - ts[0][0], 2) if ts else 0.0)
        larguras[nome] = linha
    # a parede da frente ao lado da boca: o y da casca a 0,25 m para cada lado, na altura 0,3
    bvh0 = _bvh(lod0)
    ys = []
    for dx in (-0.3, 0.3):
        hit = bvh0.ray_cast(Vector((x_boca + dx, -4.0, 0.3)), Vector((0, 1, 0)), 10.0)
        if hit[0] is not None:
            ys.append(hit[0].y)
    y_parede = min(ys) if ys else -0.7
    entra = teste_do_guaxinim([lod0, lod1], x_boca, y_parede)
    print("BOCA x", round(x_boca, 3), "parede y", round(y_parede, 3), "guaxinim entra", entra)

    # o colisor: o bolsão da boca com a largura e a altura livres dos dois LODs (menos 3 cm de folga)
    livres = []
    for nome, linha in larguras.items():
        for h, w in zip(alturas, linha):
            if h >= 0.06:
                livres.append((h, w, nome))
    meia = max(0.16, min(w for h, w, _ in livres if h <= 0.36) / 2 - 0.03)
    teto = 0.06
    for h in alturas:
        if h < 0.06:
            continue
        if all(dict(zip(alturas, larguras[n]))[h] >= 2 * meia for n in larguras):
            teto = h
        else:
            break
    teto = max(0.36, teto)
    colisor, info_col = montar_colisor(lod0, x_boca, meia, teto, y_fundo=-0.12)
    entra_col = teste_do_guaxinim([colisor], x_boca, y_parede)

    # o ponto vazio: no chão, 15 cm para fora da parede, no meio da boca, sem giro (a frente +Z da Unity = -Y aqui)
    boca = bpy.data.objects.new(NOME_BOCA, None)
    boca.empty_display_type = "SINGLE_ARROW"
    boca.empty_display_size = 0.4
    boca.location = (x_boca, y_parede - 0.15, 0.0)
    bpy.context.scene.collection.objects.link(boca)

    # o material (só o nome vai no FBX; as texturas ficam fora) e a exportação
    for o in (lod0, lod1):
        c.por_material(o, c.material(MAT, brilho=RUGOSIDADE))
    fbx = exportar([lod0, lod1, colisor, boca], PASTA + "/TocaDoGuaxinim.fbx")
    conferido, faltam = conferir_fbx(fbx, [NOME, NOME_LOD1, NOME_COLISOR, NOME_BOCA])
    print("CONFERIDO", conferido, "faltam", faltam)

    cor, info_cor = textura_da_cor(lods["LOD0"])
    normal, info_normal = textura_da_normal()
    print("COR", info_cor)

    pecas = [c.contar(o) for o in (lod0, lod1, colisor)]
    feitas = previas(lod0, lod1, colisor, boca, x_boca, y_parede, min(v for v in entra.values() if v is not None)
                     if any(v is not None for v in entra.values()) else 0.0, cor, normal)

    unity = lambda p: [round(-p[0], 3), round(p[2], 3), round(-p[1], 3)]
    dados = {
        "fbx": fbx, "fbx_kb": kb(fbx), "conferido_no_reimport": conferido, "faltam": faltam,
        "pecas": pecas, "faces_viradas_do_pacote": {NOME: viradas0, NOME_LOD1: viradas1},
        "faces_enterradas_tiradas": tirados, "lugar": info_lugar,
        "rachadura": {"soleira_m": round(rach["soleira"], 3), "altura_com_a_largura_da_boca_m": round(rach["larga"], 3),
                      "desceu_m": round(L0, 3), "linha": [[round(h, 3), round(a, 3), round(b, 3)]
                                                          for h, a, b in rach["linha"]]},
        "boca": {"x": round(x_boca, 3), "y_parede": round(y_parede, 3), "alturas_m": [round(h, 2) for h in alturas],
                 "larguras_m": larguras, "guaxinim_entra_m": entra, "guaxinim_entra_no_colisor_m": entra_col},
        "boca_da_toca_blender": [round(x, 3) for x in boca.location],
        "boca_da_toca_unity": unity(boca.location),
        "colisor": info_col,
        "texturas": {PNG_COR: {"tam": TAM_COR, "kb": kb(cor), **info_cor},
                     PNG_NORMAL: {"tam": TAM_NORMAL, "kb": kb(normal), **info_normal}},
        "previas": [c.PREVIAS + "/" + n for n in feitas],
    }
    c.gravar_relatorio(PARTE, dados)
    escrever_relatorio_txt(dados)
    print("TOCA OK")


def escrever_relatorio_txt(d):
    L = []
    p = {x["nome"]: x for x in d["pecas"]}

    def caixa_unity(t):
        return f"{t[0]:.2f} x {t[2]:.2f} x {t[1]:.2f} m (largura X x altura Y x fundo Z, na Unity)"

    L.append("A TOCA DO GUAXINIM (Cracked Tree Trunk, Aliosa) - relatório do toca.py, 06/12/2026")
    L.append("")
    L.append("ARQUIVOS (em " + PASTA + ")")
    L.append(f"  TocaDoGuaxinim.fbx  {d['fbx_kb']} KB  (Y para cima, metros, a transformação assada, sem giro)")
    for nome, t in d["texturas"].items():
        L.append(f"  {nome}  {t['tam']}x{t['tam']}  {t['kb']} KB  (do original {t['original'][0]}x{t['original'][1]})")
    L.append("  O rackedTree_metalicSmoothness.tga (67 MB) e a oclusão em separado NÃO foram usados.")
    L.append("")
    L.append("MALHAS")
    for nome in (NOME, NOME_LOD1, NOME_COLISOR):
        x = p[nome]
        L.append(f"  {nome}: {x['tris']} triângulos, {x['verts']} vértices, {caixa_unity(x['tamanho_m'])}, "
                 f"z de {x['z_min']} a {x['z_max']} m, materiais {x['materiais']}")
    L.append(f"  Faces do pacote com a ordem dos cantos contra a normal (viradas): {d['faces_viradas_do_pacote']}")
    L.append(f"  Faces tiradas por ficarem enterradas (abaixo de {ENTERRADO} m): {d['faces_enterradas_tiradas']}")
    L.append("")
    L.append("O LUGAR")
    lu = d["lugar"]
    L.append(f"  Em pé, escala do pacote (já em metros). O eixo do tronco em x = y = 0; o chão em z = 0 = o ponto mais "
             f"alto da beira aberta da saia das raízes + 1 cm: as pontas das raízes afundam até {lu['raizes_enterradas_ate_m']} m.")
    L.append(f"  A beira aberta (por baixo, ninguém vê) fica entre {lu['beira_aberta_z_min_max'][0]} e "
             f"{lu['beira_aberta_z_min_max'][1]} m.")
    L.append("")
    L.append("A BOCA DA TOCA")
    r = d["rachadura"]
    b = d["boca"]
    L.append(f"  No pacote, a rachadura da frente abre a {r['soleira_m']} m do chão e só chega a {LARGURA_DA_BOCA} m de "
             f"largura a {r['altura_com_a_largura_da_boca_m']} m. Ela desceu {r['desceu_m']} m (o fundo da boca a "
             f"{ALTURA_DO_FUNDO} m do chão) e abriu {ABRE_CADA_LADO} m para cada lado; o fundo do oco virou uma rampa "
             f"que não desce abaixo de {CHAO_DO_OCO} m.")
    L.append(f"  A boca olha para -Y no Blender = +Z (a frente) na Unity. Meio da boca: x = {b['x']} (Blender); a "
             f"parede da frente em y = {b['y_parede']}.")
    L.append("  Largura livre da boca vista de frente (m), por altura:")
    for nome, ws in b["larguras_m"].items():
        pares = [f"{h:.2f}:{w:.2f}" for h, w in zip(b["alturas_m"], ws) if h <= 0.8]
        L.append(f"    {nome}: " + "  ".join(pares))
    L.append(f"  O guaxinim (caixa 0,3 larg. x 0,7 compr. x 0,3 alt., 4 cm acima do chão) entra de frente, sem encostar "
             f"em nenhuma face, até o focinho ficar a {b['guaxinim_entra_m']} m para dentro da parede da frente "
             f"(no colisor: {b['guaxinim_entra_no_colisor_m']} m). Dali para dentro o fundo do oco sobe em rampa "
             "(o guaxinim de verdade sobe nela).")
    L.append("")
    L.append("BocaDaToca (o ponto vazio no FBX, sem giro; a frente dele aponta para fora da toca)")
    L.append(f"  Blender (x, y, z): {d['boca_da_toca_blender']}")
    L.append(f"  Unity (x, y, z), no espaço do prefab: {d['boca_da_toca_unity']}  (a frente +Z = para fora da boca)")
    bo = d["conferido_no_reimport"].get(NOME_BOCA)
    if bo:
        L.append(f"  Conferido lendo o FBX de volta no Blender: local {bo['local']}, giro {bo['giro_graus']} graus.")
    L.append("")
    L.append("O COLISOR (TocaDoGuaxinim_Colisor)")
    co = d["colisor"]
    L.append(f"  Dois prismas de {COLISOR_LADOS} lados, {COLISOR_RECUO * 100:.0f} cm para dentro da casca: a base de "
             f"-0,15 m até {co['bolsao_teto']} m, com o bolsão da boca (x de {co['bolsao_x'][0]} a {co['bolsao_x'][1]}, "
             f"da parede até y = {co['bolsao_y_fundo']}, já dentro do oco); o corpo do teto do bolsão até "
             f"{COLISOR_TOPO} m, fechado em cima (as lascas acima de {COLISOR_TOPO} m ficam sem colisor).")
    L.append("  Na Unity: MeshCollider (não convexo) no TocaDoGuaxinim_Colisor e o MeshRenderer dele desligado.")
    L.append("")
    L.append("AS TEXTURAS E O MATERIAL")
    tc = d["texturas"][PNG_COR]
    L.append(f"  Cor: a do pacote x a oclusão ({FORCA_AO:.0%}), o tom puxado {PUXAR_CASCA:.0%} para a casca do pinheiro "
             f"(T_Casca_Pinheiro). Média sRGB antes {tc['media_srgb_antes']}, a do pinheiro "
             f"{tc['media_srgb_casca_pinheiro']}, depois {tc['media_srgb_depois']}; espalhamento antes "
             f"{tc['espalhamento_antes']}, pinheiro {tc['espalhamento_casca']}, depois {tc['espalhamento_depois']}.")
    L.append(f"  O UV cobre {tc['cobertura_do_uv']:.0%} do atlas.")
    L.append(f"  Material {MAT}: URP Lit opaco, Base Map = {PNG_COR} (sRGB), Normal Map = {PNG_NORMAL} (tipo Normal "
             f"map na importação), Metallic 0, Smoothness {1 - RUGOSIDADE:.2f} (rugosidade {RUGOSIDADE}), sem "
             "mapa de oclusão. LOD Group: TocaDoGuaxinim (LOD0) e TocaDoGuaxinim_LOD1.")
    L.append("")
    L.append("PRÉVIAS")
    for f in d["previas"]:
        L.append("  " + f)
    L.append("")
    L.append("CONFERÊNCIA DO FBX (lido de volta no Blender)")
    for nome, x in d["conferido_no_reimport"].items():
        L.append(f"  {nome}: {x}")
    if d["faltam"]:
        L.append(f"  FALTAM: {d['faltam']}")
    with open(RELATORIO_TXT, "w", encoding="utf-8") as fh:
        fh.write("\n".join(L) + "\n")


if __name__ == "__main__":
    construir()
