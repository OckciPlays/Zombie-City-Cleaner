# A vegetação nova (06/12/2026): os cogumelos e os troncos caídos.
#
# O dono do jogo quer cogumelos PEQUENOS, em cachos em cima dos troncos caídos (para coletar), e alguns do chão
# encostados nos troncos. Daqui saem:
# - Cogumelos/CogumelosDoChao.fbx: Amanita (9 cm), Boletus (8 cm) e Macrolepiota (12 cm), um por objeto, o pé no chão;
# - Cogumelos/CachosDeCogumelo.fbx: 3 cachos para o alto do tronco e 2 para o lado, com as espécies de madeira
#   (Armillaria, Lepista, Lactarius), já curvados num cilindro de raio 0,30 m;
# - TroncoCaido/TroncosCaidos.fbx: dois troncos deitados ao longo de X, a casca com o UV em metros / 0,5 (a casca do
#   pinheiro do jogo com tiling 1x1) e as pontas com o cerne (a textura Cerne.png, gerada aqui).
# Cogumelo e tronco não balançam: a cor do vento é (0, 0, 0), mas o atributo existe (o shader da grama o lê).
#
# Rodar: blender -b --factory-startup --disable-autoexec --python cogumelos_troncos.py

import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comum as c

import math
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

PARTE = "cogumelos_troncos"
PASTA_COG = c.SAIDA + "/Cogumelos"
PASTA_TRONCO = c.SAIDA + "/TroncoCaido"

# A casca do pinheiro: o comum.py aponta para Floresta/, mas ela mora em Floresta/Texturas/ (só lida, para as prévias).
CASCA = c.CASCA if os.path.exists(c.CASCA) else c.REPO + "/Assets/_Game/Art/Floresta/Texturas/T_Casca_Pinheiro.png"

# Os materiais que a Unity casa pelo nome.
MAT_MADEIRA = "Rasteira_Cogumelo_Madeira"
MAT_BOLETUS = "Rasteira_Cogumelo_Boletus"
MAT_MACRO = "Rasteira_Cogumelo_MacroAmanita"
MAT_CASCA = "Rasteira_TroncoCaido"
MAT_CERNE = "Rasteira_TroncoCaido_Cerne"

# A textura de cada material: a do pacote (TGA 1024) e o PNG reduzido que sai.
TEXTURAS = {
    MAT_MADEIRA: ("Armillaria_Lactarius_Lepista_nuda_diffuse.tga", "CogumeloMadeira.png"),
    MAT_BOLETUS: ("Boletus edulis1_Diffuse_.tga", "CogumeloBoletus.png"),
    MAT_MACRO: ("Macrolepiota_procera_Amanitaceae_diffusel_.tga", "CogumeloMacroAmanita.png"),
}

# O cilindro dos cachos (o tronco "médio") e quanto o pé afunda nele.
RAIO_CACHO = 0.30
AFUNDA_CACHO = 0.005
AFUNDA_CHAO = 0.003
TRIS_CHAO = 200
TRIS_CACHO = 2500

# A casca: 1 repetição a cada 0,5 m nos dois sentidos.
METROS_POR_REPETICAO = 0.5

Z = Vector((0, 0, 1))


def sem_cor(o):
    """Cogumelo e tronco não balançam, mas o atributo do vento precisa existir."""
    return c.cor_do_vento(o, lambda _p, _i: (0.0, 0.0, 0.0))


# ================================================================ os cogumelos: separar, endireitar, medir

def _componentes(bm):
    """As partes soltas da malha (cada uma uma lista de índices de faces). Faces que só dividem um vértice contam
    como a mesma parte (os discos do pé do pacote são assim)."""
    bm.faces.ensure_lookup_table()
    vista = set()
    partes = []
    for f in bm.faces:
        if f.index in vista:
            continue
        pilha = [f]
        vista.add(f.index)
        grupo = []
        while pilha:
            a = pilha.pop()
            grupo.append(a.index)
            for v in a.verts:
                for b in v.link_faces:
                    if b.index not in vista:
                        vista.add(b.index)
                        pilha.append(b)
        partes.append(grupo)
    return partes


def _verts_de(bm, faces):
    vs = {v.index: v.co.copy() for fi in faces for v in bm.faces[fi].verts}
    return list(vs.values())


def _e_disco(cos, nfaces):
    """O disco embaixo do pé (fica enterrado): poucas faces e quase sem altura."""
    zs = [p.z for p in cos]
    return nfaces <= 12 and (max(zs) - min(zs)) < 0.006


def separar_cogumelos(nome_obj):
    """Lê um OBJ e devolve um cogumelo por item: {faces, disco, base, topo}. Um modelo em grupo vira vários.

    Cada cogumelo do pacote é feito de partes soltas (pé, disco do pé, lamelas, chapéu). As partes de um mesmo cogumelo
    encostam (vértices no mesmo lugar); as que não encostam vão para o pé mais perto."""
    objs = c.importar_obj(nome_obj)
    o = objs[0]
    c.aplicar(o)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.faces.ensure_lookup_table()
    comp = _componentes(bm)
    cos = [_verts_de(bm, fs) for fs in comp]
    # juntar as partes que dividem 3 ou mais vértices (a costura entre o chapéu e as lamelas, o pé e o disco)
    pai = list(range(len(comp)))

    def raiz(i):
        while pai[i] != i:
            pai[i] = pai[pai[i]]
            i = pai[i]
        return i

    arvores = []
    for k in range(len(comp)):
        kd = KDTree(len(cos[k]))
        for i, p in enumerate(cos[k]):
            kd.insert(p, i)
        kd.balance()
        arvores.append(kd)
    for a in range(len(comp)):
        for b in range(a + 1, len(comp)):
            juntos = sum(1 for p in cos[a] if arvores[b].find(p)[2] < 0.0003)
            if juntos >= 3:
                pai[raiz(a)] = raiz(b)
    grupos = {}
    for k in range(len(comp)):
        grupos.setdefault(raiz(k), []).append(k)
    grupos = list(grupos.values())
    # os grupos com pé (algo encostando no chão) e os soltos (chapéus que só atravessam o pé)
    def toca_chao(g):
        return min(p.z for k in g for p in cos[k]) < 0.003
    com_pe = [g for g in grupos if toca_chao(g)]
    soltos = [g for g in grupos if not toca_chao(g)]
    # um disco sozinho vai para o pé que começa mais perto dele
    def so_disco(g):
        return all(_e_disco(cos[k], len(comp[k])) for k in g)
    discos = [g for g in com_pe if so_disco(g)]
    pes = [g for g in com_pe if not so_disco(g)]

    def base_de(g):
        # o disco que encosta no chão (o mais baixo, se houver mais de um)
        dk = [k for k in g if _e_disco(cos[k], len(comp[k])) and min(p.z for p in cos[k]) < 0.003]
        dk = sorted(dk, key=lambda k: min(p.z for p in cos[k]))[:1]
        pts = [p for k in (dk or g) for p in cos[k]]
        if not dk:
            zmin = min(p.z for p in pts)
            pts = [p for p in pts if p.z < zmin + 0.002]
        return sum(pts, Vector()) / len(pts)

    # um "pé" com pouquíssimas faces é um pedaço de disco que não encostou: vai junto com os discos
    discos += [g for g in pes if sum(len(comp[k]) for k in g) < 20]
    pes = [g for g in pes if sum(len(comp[k]) for k in g) >= 20]
    for d in discos:
        bd = base_de(d)
        melhor = min(pes, key=lambda g: min((p - bd).length for k in g for p in cos[k]))
        melhor.extend(d)
    # cada chapéu solto vai para o pé cuja ponta (o vértice mais longe da base) fica mais perto dele
    for s in soltos:
        pts = [p for k in s for p in cos[k]]

        def dist(g):
            b = base_de(g)
            ponta = max((p for k in g for p in cos[k]), key=lambda p: (p - b).length)
            return min((p - ponta).length for p in pts)
        min(pes, key=dist).extend(s)
    cogumelos = []
    for g in pes:
        base = base_de(g)
        faces = [fi for k in g for fi in comp[k]]
        disco = [fi for k in g if _e_disco(cos[k], len(comp[k])) for fi in comp[k]]
        # o topo: o centro da parte mais longe da base (o chapéu)
        longe = max(g, key=lambda k: ((sum(cos[k], Vector()) / len(cos[k])) - base).length)
        topo = sum(cos[longe], Vector()) / len(cos[longe])
        cogumelos.append({"faces": faces, "disco": disco, "base": base, "topo": topo})
    bm.free()
    return o, cogumelos


def _limpar_normais(o):
    """Tira as normais do OBJ (não sobrevivem ao giro e à dizimação) e suaviza pelo ângulo."""
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o], selected_editable_objects=[o]):
        try:
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
        except RuntimeError:
            pass
    o.data.shade_smooth()
    o.data.set_sharp_from_angle(angle=math.radians(80))


def _conferir_normais(o):
    """Confere se as faces apontam para fora: o chapéu (as faces de cima) para cima, o pé para longe do eixo.
    Devolve a fração que aponta para dentro (deve ser quase 0)."""
    me = o.data
    dentro = 0
    total = 0
    for p in me.polygons:
        cen = p.center
        n = p.normal
        radial = Vector((cen.x, cen.y, 0))
        if n.z > 0.5 or n.z < -0.5:
            continue  # chapéu e lamelas: conferidos pela altura abaixo
        if radial.length > 0.002:
            total += 1
            if n.dot(radial) < 0:
                dentro += 1
    # o alto do chapéu: as faces mais altas (10%) precisam apontar para cima
    altas = sorted(me.polygons, key=lambda p: -p.center.z)[: max(3, len(me.polygons) // 10)]
    para_baixo = sum(1 for p in altas if p.normal.z < 0)
    return {"pe_para_dentro": f"{dentro}/{total}", "topo_para_baixo": f"{para_baixo}/{len(altas)}"}


def prototipo(o_fonte, cog, nome, sem_disco=True):
    """Um cogumelo solto num objeto novo: a base na origem, o eixo (base -> chapéu) em +Z. Sem escala ainda."""
    o = o_fonte.copy()
    o.data = o_fonte.data.copy()
    bpy.context.scene.collection.objects.link(o)
    o.name = o.data.name = nome
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.faces.ensure_lookup_table()
    fica = set(cog["faces"]) - (set(cog["disco"]) if sem_disco else set())
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in fica], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(o.data)
    bm.free()
    eixo = (cog["topo"] - cog["base"]).normalized()
    giro = eixo.rotation_difference(Z).to_matrix().to_4x4()
    o.data.transform(giro @ Matrix.Translation(-cog["base"]))
    o.data.update()
    _limpar_normais(o)
    return o


def medidas(o):
    vs = [v.co for v in o.data.vertices]
    zmin = min(v.z for v in vs)
    zmax = max(v.z for v in vs)
    diam = max(max(v.x for v in vs) - min(v.x for v in vs), max(v.y for v in vs) - min(v.y for v in vs))
    return zmin, zmax, diam


def dizimar(o, alvo):
    """Dizima (colapso) só o que passa do alvo. O colapso do Blender segura as bordas abertas (a costura entre o
    chapéu e as lamelas), então a silhueta fica; a dizimação vai baixando até caber."""
    me = o.data
    me.calc_loop_triangles()
    tris = len(me.loop_triangles)
    if tris <= alvo:
        return tris
    razao = alvo / tris
    for _ in range(12):
        mod = o.modifiers.new("Dizimar", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = razao
        mod.use_collapse_triangulate = True
        dg = bpy.context.evaluated_depsgraph_get()
        nova = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        o.modifiers.remove(mod)
        nova.calc_loop_triangles()
        if len(nova.loop_triangles) <= alvo:
            velha = o.data
            o.data = nova
            nova.name = velha.name
            bpy.data.meshes.remove(velha)
            _limpar_normais(o)
            return len(nova.loop_triangles)
        bpy.data.meshes.remove(nova)
        razao *= 0.97
    raise RuntimeError(f"não coube em {alvo} triângulos: {o.name}")


def tirar_da_cena(o):
    for col in list(o.users_collection):
        col.objects.unlink(o)


# ================================================================ 1. os cogumelos do chão

# (nome do objeto, OBJ, altura total, material, qual cogumelo do OBJ: "maior" para os grupos)
CHAO = [
    ("Cogumelo_Amanita_1", "Amanitaceae_1_", 0.09, MAT_MACRO),
    ("Cogumelo_Amanita_2", "Amanitaceae_2_", 0.09, MAT_MACRO),
    ("Cogumelo_Boletus_1", "Boletus_edulis_1_", 0.08, MAT_BOLETUS),
    ("Cogumelo_Boletus_2", "Boletus_edulis_2_", 0.08, MAT_BOLETUS),
    ("Cogumelo_Boletus_3", "Boletus_edulis_3_", 0.08, MAT_BOLETUS),
    ("Cogumelo_Macrolepiota_1", "Macrolepiota_procera_1_", 0.12, MAT_MACRO),
]


def anel_do_pe(o):
    """O anel de baixo do pé: a volta de bordas abertas mais baixa (sem o disco, o pé fica aberto embaixo).
    Só as bordas deitadas da quinta parte de baixo: o OBJ tem costuras do UV abertas que sobem o pé, e elas puxariam
    o plano do anel para a vertical. Se não houver, os vértices até 2% da altura acima do mais baixo."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    zs = [v.co.z for v in bm.verts]
    z_baixo = min(zs) + (max(zs) - min(zs)) * 0.2
    pai = {}

    def raiz(i):
        while pai[i] != i:
            pai[i] = pai[pai[i]]
            i = pai[i]
        return i

    for e in bm.edges:
        v1, v2 = e.verts
        d = v2.co - v1.co
        deitada = abs(d.z) < 0.5 * d.length
        if e.is_boundary and deitada and max(v1.co.z, v2.co.z) < z_baixo:
            a, b = v1.index, v2.index
            pai.setdefault(a, a)
            pai.setdefault(b, b)
            pai[raiz(a)] = raiz(b)
    voltas = {}
    for i in pai:
        voltas.setdefault(raiz(i), []).append(bm.verts[i].co.copy())
    voltas = [vs for vs in voltas.values() if len(vs) >= 5]
    if voltas:
        pts = min(voltas, key=lambda vs: sum(p.z for p in vs) / len(vs))
    else:
        zs = [v.co.z for v in bm.verts]
        z0, z1 = min(zs), max(zs)
        pts = [v.co.copy() for v in bm.verts if v.co.z < z0 + (z1 - z0) * 0.02]
    bm.free()
    return pts


def nivelar_pe(o):
    """Deixa o anel do pé plano e com o centro na origem: gira até a normal do plano do anel ficar em +Z (um pé torto
    inclina o cogumelo inteiro, como no mato) e põe o centro do anel no (0, 0, 0)."""
    pts = anel_do_pe(o)
    a = np.array([tuple(p) for p in pts])
    cen = a.mean(axis=0)
    _, _, vt = np.linalg.svd(a - cen)
    n = Vector(vt[2]).normalized()
    if n.z < 0:
        n = -n
    giro = n.rotation_difference(Z).to_matrix().to_4x4()
    o.data.transform(giro @ Matrix.Translation(-Vector(cen)))
    o.data.update()
    return math.degrees(n.angle(Z))


def afundar_pe(o, afunda):
    """Afunda pelo anel do pé, não pelo vértice mais baixo: o anel inteiro fica pelo menos afunda abaixo do chão."""
    pts = anel_do_pe(o)
    z_alto = max(p.z for p in pts)
    desce = Vector((0, 0, -afunda - z_alto))
    o.data.transform(Matrix.Translation(desce))
    o.data.update()
    return [p + desce for p in pts]


def z_por_octante(o):
    """O z mais baixo dos vértices até 12 mm do fundo, por octante em volta do pé (em mm), como o revisor mede."""
    vs = np.array([tuple(v.co) for v in o.data.vertices])
    baixo = vs[vs[:, 2] < vs[:, 2].min() + 0.012]
    angs = np.arctan2(baixo[:, 1], baixo[:, 0])
    out = []
    for k in range(8):
        a0 = -math.pi + k * math.pi / 4
        sel = baixo[(angs >= a0) & (angs < a0 + math.pi / 4)]
        out.append(round(float(sel[:, 2].min()) * 1000, 1) if len(sel) else None)
    return out


def cogumelos_do_chao(info):
    feitos = []
    for nome, obj, altura, mat in CHAO:
        fonte, cogs = separar_cogumelos(obj)
        # num grupo, o melhor é o mais alto (o mais inteiro e o que mais se vê)
        cog = max(cogs, key=lambda k: (k["topo"] - k["base"]).length)
        # o disco do pé sai em todos: no Boletus ele era um cone embaixo do pé, e o cogumelo se equilibrava na ponta
        o = prototipo(fonte, cog, nome, sem_disco=True)
        bpy.data.objects.remove(fonte, do_unlink=True)
        inclinacao = nivelar_pe(o)
        zmin, zmax, _ = medidas(o)
        # a altura total vai do fundo do anel (afundado 3 mm) até o alto do chapéu
        s = altura / (zmax - min(0.0, zmin))
        o.data.transform(Matrix.Scale(s, 4))
        antes = len(o.data.polygons)
        tris = dizimar(o, TRIS_CHAO)
        # depois da dizimação (que segura a borda do pé, mas confere de novo)
        pts = afundar_pe(o, AFUNDA_CHAO)
        anel = np.array([tuple(p) for p in pts])
        c.por_material(o, c.material(mat))
        sem_cor(o)
        info[nome] = {"obj": obj, "cogumelos_no_obj": len(cogs), "tris_antes": antes, "tris": tris,
                      "pe_inclinado_graus": round(inclinacao, 1),
                      "anel_do_pe_z_mm": [round(float(anel[:, 2].min()) * 1000, 1),
                                          round(float(anel[:, 2].max()) * 1000, 1)],
                      "anel_do_pe_centro_mm": [round(float(v) * 1000, 1) for v in anel[:, :2].mean(axis=0)],
                      "z_por_octante_mm": z_por_octante(o),
                      "normais": _conferir_normais(o)}
        print("CHAO", nome, info[nome])
        feitos.append(o)
    return feitos


# ================================================================ 2. os cachos de madeira

def prototipos_de_madeira():
    """Todos os cogumelos de madeira soltos, endireitados e sem o disco (enterrado nos 5 mm)."""
    protos = {"Armillaria": [], "Lepista": [], "Lactarius": []}
    for especie, objs in (("Armillaria", ["Armillaria1", "Armillaria2"]),
                          ("Lepista", ["Lepista_nuda_1_", "Lepista_nuda_2_"]),
                          ("Lactarius", ["Lactarius_1_"])):
        for obj in objs:
            fonte, cogs = separar_cogumelos(obj)
            print("SEPAROU", obj, len(cogs), "cogumelos:", [len(k["faces"]) for k in cogs])
            for i, cog in enumerate(cogs):
                o = prototipo(fonte, cog, f"_proto_{obj}_{i}")
                zmin, zmax, diam = medidas(o)
                # o tamanho do cogumelo: o maior entre a altura e a largura do chapéu
                protos[especie].append({"obj": o, "tam": max(zmax - zmin, diam), "alto": zmax, "diam": diam})
                tirar_da_cena(o)
            bpy.data.objects.remove(fonte, do_unlink=True)
    return protos


def _superficie(lado, u, v):
    """O ponto e a normal no cilindro dos cachos (raio 0,30, eixo em X), pelo comprimento u e o arco v.
    Topo: o cilindro embaixo da origem, a normal na origem é +Z. Lado: o cilindro em +Y, a normal na origem é -Y."""
    t = v / RAIO_CACHO
    if lado:
        centro = Vector((u, RAIO_CACHO, 0))
        n = Vector((0, -math.cos(t), math.sin(t)))
        arco = Vector((0, math.sin(t), math.cos(t)))
    else:
        centro = Vector((u, 0, -RAIO_CACHO))
        n = Vector((0, math.sin(t), math.cos(t)))
        arco = Vector((0, math.cos(t), -math.sin(t)))
    return centro + n * RAIO_CACHO, n, arco, centro


def _inclinar(d, para, ang):
    """Gira o vetor d na direção do vetor para (o ângulo em radianos)."""
    eixo = d.cross(para)
    if eixo.length < 1e-6:
        return d.copy()
    return (Matrix.Rotation(ang, 3, eixo.normalized()) @ d).normalized()


def _tufos(rnd):
    """Os centros dos tufos ao longo do tronco (u) e em volta dele (v): de -0,09 a +0,09, pelo menos 8 cm entre
    eles, para o cacho cobrir os ~25 cm da mancha."""
    n = rnd.choice((2, 3))
    for _ in range(200):
        us = sorted(rnd.uniform(-0.09, 0.09) for _ in range(n))
        if all(b - a >= 0.08 for a, b in zip(us, us[1:])) and us[-1] - us[0] >= 0.13:
            break
    return [(u, rnd.uniform(-0.02, 0.02)) for u in us]


def _se_atravessam(chapeu, raio, cima, q):
    """Dois chapéus se sobrepõem como num cacho quando um fica claramente acima do outro (mais de 1,5 cm ao longo do
    "para cima" dos dois); na mesma altura, eles se cortariam, então precisam ficar quase lado a lado."""
    d = chapeu - q["chapeu"]
    media = (cima + q["cima"]).normalized()
    fator = 0.72 if abs(d.dot(media)) > 0.015 else 0.9
    return d.length < fator * (raio + q["raio"])


def montar_cacho(nome, protos, lado, semente):
    """Um cacho de 8 a 14 cogumelos numa mancha de ~25 x 12 cm na curva do cilindro.

    Como os de verdade: 2 ou 3 tufos, os grandes no meio do tufo e os pequenos na beira, abrindo para fora;
    o "para cima" de cada um no meio do caminho entre o alto do mundo (+Z) e a normal do tronco. Se a mancha sair
    fora dos 22 a 26 cm ao longo do tronco, sorteia de novo (outra semente derivada); fica o mais perto de 24 cm."""
    melhor = None
    for tentativa in range(80):
        postos = _sortear_cacho(protos, lado, semente * 100 + tentativa)
        if len(postos) < 8:
            continue
        # a largura de verdade: pelos chapéus (que abrem para fora do tufo), não pelos pés
        largura = (max(q["chapeu"].x + q["raio"] for q in postos) - min(q["chapeu"].x - q["raio"] for q in postos))
        if melhor is None or abs(largura - 0.24) < abs(melhor[1] - 0.24):
            melhor = (postos, largura)
        if 0.22 <= largura <= 0.26:
            break
    return _juntar_cacho(nome, melhor[0], lado, melhor[1])


def _sortear_cacho(protos, lado, semente):
    rnd = random.Random(semente)
    n_alvo = rnd.randint(9, 14)
    tufos = _tufos(rnd)
    postos = []
    tentativas = 0
    while len(postos) < n_alvo and tentativas < 4000:
        tentativas += 1
        tu, tv = rnd.choice(tufos)
        du, dv = rnd.gauss(0, 0.025), rnd.gauss(0, 0.014)
        u = max(-0.115, min(0.115, tu + du))
        v = max(-0.05, min(0.05, tv + dv))
        dist = math.hypot(u - tu, v - tv)
        tam = max(0.045, min(0.08, 0.08 - dist * 0.45 + rnd.gauss(0, 0.006)))
        proto = rnd.choice(protos)
        s = tam / proto["tam"]
        p, n, arco, centro = _superficie(lado, u, v)
        cima = (Z + n).normalized()
        # abre para fora do tufo (até ~25°) e um pouco ao acaso
        fora = Vector((u - tu, 0, 0)) + arco * (v - tv)
        if fora.length > 1e-4:
            cima = _inclinar(cima, fora.normalized(), min(math.radians(25), math.radians(6) + dist * 8.0))
        cima = _inclinar(cima, Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))).normalized(),
                         math.radians(rnd.uniform(0, 8)))
        if cima.dot(n) < 0.35:
            continue  # entraria no tronco
        base = p - n * AFUNDA_CACHO
        alto = proto["alto"] * s
        raio_chapeu = proto["diam"] * s / 2
        chapeu = base + cima * alto * 0.85
        # o chapéu não pode entrar no tronco
        rel = chapeu - centro
        if Vector((0, rel.y, rel.z)).length < RAIO_CACHO + raio_chapeu * 0.4:
            continue
        # sobrepor um pouco, como num cacho, mas sem um chapéu atravessar o outro
        if any(_se_atravessam(chapeu, raio_chapeu, cima, q) for q in postos):
            continue
        giro = Z.rotation_difference(cima).to_matrix().to_4x4() @ Matrix.Rotation(rnd.uniform(0, 2 * math.pi), 4, "Z")
        postos.append({"proto": proto, "m": Matrix.Translation(base) @ giro @ Matrix.Scale(s, 4),
                       "chapeu": chapeu, "raio": raio_chapeu, "cima": cima, "tam": tam, "u": u, "v": v})
    return postos


def _juntar_cacho(nome, postos, lado, largura):
    # a origem no meio da mancha: os tufos caem ao acaso, então o cacho anda ao longo do eixo (u) e gira em volta
    # dele (v) até o meio dos pés ficar na origem. O giro é de poucos graus; o "para cima" quase não muda.
    us = [q["u"] for q in postos]
    vs = [q["v"] for q in postos]
    mu, mv = (min(us) + max(us)) / 2, (min(vs) + max(vs)) / 2
    _, _, _, eixo = _superficie(lado, 0.0, 0.0)
    acerto = (Matrix.Translation((-mu, 0, 0)) @ Matrix.Translation(eixo) @ Matrix.Rotation(mv / RAIO_CACHO, 4, "X")
              @ Matrix.Translation(-eixo))
    partes = []
    for i, q in enumerate(postos):
        o = q["proto"]["obj"].copy()
        o.data = q["proto"]["obj"].data.copy()
        bpy.context.scene.collection.objects.link(o)
        o.matrix_world = acerto @ q["m"]
        partes.append(o)
    o = c.juntar(partes, nome)
    o.data.shade_smooth()
    o.data.set_sharp_from_angle(angle=math.radians(80))
    c.por_material(o, c.material(MAT_MADEIRA))
    sem_cor(o)
    tamanhos = sorted(round(q["tam"] * 100, 1) for q in postos)
    return o, {"chapeus": len(postos), "tamanhos_cm": tamanhos, "mancha_ao_longo_cm": round(largura * 100, 1)}


CACHOS = [
    ("Cacho_Topo_1", "Armillaria", False, 11),
    ("Cacho_Topo_2", "Lepista", False, 22),
    ("Cacho_Topo_3", "Lactarius", False, 33),
    ("Cacho_Lado_1", "Armillaria", True, 44),
    ("Cacho_Lado_2", "Lepista", True, 55),
]


def cachos_de_madeira(info):
    protos = prototipos_de_madeira()
    info["_prototipos"] = {k: len(v) for k, v in protos.items()}
    feitos = []
    for nome, especie, lado, semente in CACHOS:
        o, d = montar_cacho(nome, protos[especie], lado, semente)
        o.data.calc_loop_triangles()
        d["tris"] = len(o.data.loop_triangles)
        d["especie"] = especie
        if d["tris"] > TRIS_CACHO:
            raise RuntimeError(f"{nome} passou de {TRIS_CACHO} triângulos: {d['tris']}")
        info[nome] = d
        print("CACHO", nome, d)
        feitos.append(o)
    for lista in protos.values():
        for p in lista:
            bpy.data.objects.remove(p["obj"], do_unlink=True)
    return feitos


# ================================================================ 3. as texturas dos cogumelos

def texturas_dos_cogumelos():
    feitas = {}
    for mat, (origem, destino) in TEXTURAS.items():
        caminho = c.textura_reduzida(c.COGUMELOS_TEX + origem, c.pasta(PASTA_COG) + "/" + destino, com_alfa=False)
        feitas[mat] = caminho
    return feitas


# ================================================================ 5. os troncos caídos

def _ruido(rnd, tam, celulas):
    """Ruído suave (valores ao acaso numa grade, ampliados com interpolação bilinear), de 0 a 1."""
    g = np.array([[rnd.random() for _ in range(celulas + 1)] for _ in range(celulas + 1)], np.float32)
    x = np.linspace(0, celulas, tam, endpoint=False)
    i = x.astype(int)
    f = x - i
    f = f * f * (3 - 2 * f)
    a = g[i][:, i] * (1 - f)[None, :] + g[i][:, i + 1] * f[None, :]
    b = g[i + 1][:, i] * (1 - f)[None, :] + g[i + 1][:, i + 1] * f[None, :]
    return a * (1 - f)[:, None] + b * f[:, None]


def textura_do_cerne(caminho, tam=256):
    """O cerne de um tronco velho: anéis de largura irregular, cinza amarronzado e fosco, rachaduras finas de secagem
    (da casca para dentro), o miolo apodrecendo em manchas escuras e a borda mais gasta. Gravado em sRGB."""
    rnd = random.Random(7)
    y, x = np.mgrid[0:tam, 0:tam].astype(np.float32)
    cx, cy = tam * 0.53, tam * 0.47  # o miolo nunca fica bem no meio
    dx, dy = (x - cx) / (tam / 2), (y - cy) / (tam / 2)
    ang = np.arctan2(dy, dx)
    torto = (_ruido(rnd, tam, 4) - 0.5) * 0.08 + (_ruido(rnd, tam, 10) - 0.5) * 0.02
    r = np.sqrt(dx * dx + dy * dy) * (1 + 0.035 * np.sin(3 * ang + 1.1) + 0.02 * np.sin(5 * ang + 0.3)) + torto
    # os anéis: a largura varia de ano para ano (o ruído no raio), largos no miolo e apertados para fora
    r = np.maximum(r, 0.0)  # o ruído "torto" deixaria o miolo com raio negativo (e a potência dá NaN, um ponto preto)
    ano = (r ** 0.85) * 20.0 + (_ruido(rnd, tam, 3) - 0.5) * 1.5
    anel = ano - np.floor(ano)
    tardio = np.clip((anel - 0.68) / 0.32, 0, 1) ** 1.2  # a faixa escura do lenho tardio, no fim de cada ano
    base = np.array([0.42, 0.36, 0.29], np.float32)
    escuro = np.array([0.27, 0.22, 0.17], np.float32)
    cinza = np.array([0.44, 0.43, 0.40], np.float32)
    podre = np.array([0.22, 0.17, 0.12], np.float32)
    cor = base[None, None] * (1 - tardio[..., None] * 0.8) + escuro[None, None] * tardio[..., None] * 0.8
    # a borda acinzentada (sol e chuva), em manchas
    tempo = np.clip((r - 0.35) / 0.6, 0, 1) * (0.6 + 0.4 * _ruido(rnd, tam, 5))
    cor = cor * (1 - tempo[..., None] * 0.5) + cinza[None, None] * tempo[..., None] * 0.5
    # o miolo apodrecendo: escuro e irregular
    mancha = _ruido(rnd, tam, 5) * 0.7 + _ruido(rnd, tam, 13) * 0.3
    miolo = np.clip((0.42 - r) / 0.25, 0, 1) * np.clip((mancha - 0.3) * 2.5, 0, 1)
    cor = cor * (1 - miolo[..., None] * 0.8) + podre[None, None] * miolo[..., None] * 0.8
    # as rachaduras de secagem: finas, quase retas, da borda para o meio (umas até o miolo)
    for _ in range(6):
        a0 = rnd.uniform(-math.pi, math.pi)
        ate = rnd.uniform(0.05, 0.6)  # até onde ela entra
        larg = rnd.uniform(0.008, 0.014)
        torce = rnd.uniform(-0.15, 0.15)
        da = np.angle(np.exp(1j * (ang - a0 - torce * r)))
        dist = np.abs(da) * np.maximum(r, 0.02)
        abre = larg * np.clip((r - ate) / 0.5, 0.15, 1.0)  # mais aberta na borda
        fenda = np.clip(1 - dist / abre, 0, 1) * (r > ate) * (r < 0.97)
        cor = cor * (1 - fenda[..., None] * 0.75)
    # o grão fino e a sujeira
    grao = (_ruido(rnd, tam, 90) - 0.5) * 0.08 + (_ruido(rnd, tam, 24) - 0.5) * 0.10
    cor = cor * (1 + grao[..., None])
    # a casca escura em volta (a borda do disco) e fora dele
    fora = np.clip((r - 0.93) / 0.05, 0, 1)[..., None]
    cor = cor * (1 - fora) + np.array([0.19, 0.15, 0.11], np.float32)[None, None] * fora
    px = np.concatenate([np.clip(cor, 0, 1), np.ones((tam, tam, 1), np.float32)], axis=-1)
    return c.gravar_png(px, caminho)


def montar_tronco(nome, comprimento, raio, lados, aneis, semente):
    """Um tronco caído ao longo de X, a origem no centro, no chão: o eixo em z = 0,85 x raio (afundado 15%).

    A casca é um tubo de raio irregular (calombos, achatado, levemente torto, mais grosso no pé em -X); a ponta +X
    quebrada em lascas, a -X cortada e apodrecida; 2 ou 3 tocos de galho. Material 0 a casca, 1 o cerne."""
    rnd = random.Random(semente)
    L, R = comprimento, raio
    meio = L / 2
    calombos = [(rnd.uniform(-meio, meio), rnd.uniform(-math.pi, math.pi), rnd.uniform(0.04, 0.11),
                 rnd.uniform(0.25, 0.7), rnd.uniform(0.4, 1.0)) for _ in range(rnd.randint(6, 9))]
    fase_elipse = rnd.uniform(0, math.pi)
    fase_curva = rnd.uniform(0, 2 * math.pi)
    torto_y = rnd.uniform(0.04, 0.08)
    torto_z = rnd.uniform(0.01, 0.025)

    def raio_em(s, th):
        t = (s + meio) / L
        r = R * (1.07 - 0.14 * t)  # o pé (-X) mais grosso que a ponta
        r *= 1 + 0.045 * math.cos(2 * (th - fase_elipse)) + 0.02 * math.sin(3 * th + fase_curva)
        for s0, th0, amp, ls, lt in calombos:
            dth = math.atan2(math.sin(th - th0), math.cos(th - th0))
            r *= 1 + amp * math.exp(-((s - s0) / ls) ** 2 - (dth / lt) ** 2)
        return r

    def centro_em(s):
        t = (s + meio) / L
        return Vector((s, torto_y * math.sin(math.pi * t * 1.3 + fase_curva),
                       0.85 * R + torto_z * math.sin(math.pi * t * 2.1 + fase_curva * 0.7)))

    def ponto(s, th, r=None):
        r = raio_em(s, th) if r is None else r
        return centro_em(s) + Vector((0, r * math.cos(th), r * math.sin(th)))

    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    volta = 2 * math.pi * R / METROS_POR_REPETICAO  # u de uma volta inteira

    def face(vs, uvs, mat, liso):
        f = bm.faces.new(vs)
        f.material_index = mat
        f.smooth = liso
        for l, (a, b) in zip(f.loops, uvs):
            l[uv].uv = (a, b)
        return f

    # a costura do UV fica embaixo (dentro do chão): theta começa em -90°
    ths = [-math.pi / 2 + 2 * math.pi * j / lados for j in range(lados)]
    ss = [-meio + L * i / (aneis - 1) for i in range(aneis)]
    for i in range(1, aneis - 1):
        ss[i] += rnd.uniform(-0.25, 0.25) * L / (aneis - 1)
    anel = [[bm.verts.new(ponto(s, th)) for th in ths] for s in ss]

    def u_de(j):
        return volta * j / lados

    def v_de(x):
        return (x + meio) / METROS_POR_REPETICAO

    def tubo(a, b, xa, xb, mat=0, liso=True):
        """Faixa entre dois anéis (a para b no sentido do tronco): as faces para fora."""
        for j in range(lados):
            k = (j + 1) % lados
            face([a[j], a[k], b[k], b[j]],
                 [(u_de(j), xa[j]), (u_de(j + 1), xa[k]), (u_de(j + 1), xb[k]), (u_de(j), xb[j])], mat, liso)

    for i in range(aneis - 1):
        tubo(anel[i], anel[i + 1], [v_de(ss[i])] * lados, [v_de(ss[i + 1])] * lados)

    # o cerne: projeção plana (o miolo da textura no eixo, a borda dela um pouco além da casca)
    escala_cerne = 1.0 / (2 * R * 1.12)

    def uv_cerne(p, cen, e1, e2):
        d = p - cen
        return (0.5 + d.dot(e1) * escala_cerne, 0.5 + d.dot(e2) * escala_cerne)

    Y, Zv = Vector((0, 1, 0)), Vector((0, 0, 1))

    # ---- a ponta +X quebrada: o dobro de lascas (uma entre cada par de lados), as do meio compridas e finas, as
    # outras curtas; a quebra mais funda de um lado (a árvore rachou torta). Por fora a casca, por dentro o cerne.
    fim = ss[-1]
    cfim = centro_em(fim)
    lado_fundo = rnd.uniform(-math.pi, math.pi)

    def inclinada(th):
        return 0.05 * (1 + math.cos(th - lado_fundo))

    pontas, comps = [], []
    for m in range(2 * lados):
        th = -math.pi / 2 + math.pi * m / lados
        # as lascas compridas ficam mais do lado fundo da quebra (as fibras que seguraram até o fim)
        fundo = max(0.0, math.cos(th - lado_fundo))
        if m % 2 == 1 and rnd.random() < 0.2 + 0.65 * fundo:
            lasca = rnd.uniform(0.03, 0.08 + 0.14 * fundo)
        else:
            lasca = rnd.uniform(0.0, 0.03)
        comp = inclinada(th) + lasca + 0.01
        comps.append(comp)
        # as lascas compridas afinam para dentro (a madeira rasgou)
        r = raio_em(fim, th) * rnd.uniform(0.86, 0.96) * (1 - 0.6 * lasca)
        pontas.append(bm.verts.new(cfim + Vector((comp, r * math.cos(th), r * math.sin(th)))))
    miolo = []
    for j, th in enumerate(ths):
        r = raio_em(fim, th) * rnd.uniform(0.48, 0.6)
        miolo.append(bm.verts.new(cfim + Vector((inclinada(th) * 0.7 + rnd.uniform(0.0, 0.03),
                                                 r * math.cos(th), r * math.sin(th)))))
    pontas_c = [bm.verts.new(p.co) for p in pontas]
    centro_q = bm.verts.new(cfim + Vector((0.03 + rnd.uniform(0.0, 0.03), 0, 0)))
    n2 = 2 * lados
    for j in range(lados):
        k = (j + 1) % lados
        t0, t1, t2 = 2 * j, 2 * j + 1, (2 * j + 2) % n2
        ua, um, ub = u_de(j), u_de(j + 0.5), u_de(j + 1)
        L0, L1 = anel[-1][j], anel[-1][k]
        P0, P1, P2 = pontas[t0], pontas[t1], pontas[t2]
        v0 = v_de(fim)
        # a casca (para fora): os três triângulos do pentágono anel-anel-lasca-lasca-lasca
        face([L0, L1, P1], [(ua, v0), (ub, v0), (um, v_de(fim + comps[t1]))], 0, True)
        face([L0, P1, P0], [(ua, v0), (um, v_de(fim + comps[t1])), (ua, v_de(fim + comps[t0]))], 0, True)
        face([L1, P2, P1], [(ub, v0), (ub, v_de(fim + comps[t2])), (um, v_de(fim + comps[t1]))], 0, True)
        # o cerne por dentro das lascas (o avesso da casca) e o miolo
        C0, C1, C2 = pontas_c[t0], pontas_c[t1], pontas_c[t2]
        for vs in ([C0, C1, miolo[j]], [C1, miolo[k], miolo[j]], [C1, C2, miolo[k]], [centro_q, miolo[j], miolo[k]]):
            face(vs, [uv_cerne(v.co, cfim, Y, Zv) for v in vs], 1, False)

    # ---- a ponta -X cortada e apodrecida: a borda gasta e arredondada, o cerne afundado no miolo
    ini = ss[0]
    cini = centro_em(ini)
    borda = [bm.verts.new(cini + Vector((-0.015, 0, 0)) + Vector((0, math.cos(th), math.sin(th))) * raio_em(ini, th) * 0.94)
             for th in ths]
    tubo(borda, anel[0], [v_de(ini - 0.015)] * lados, [v_de(ini)] * lados)
    borda_c = [bm.verts.new(v.co) for v in borda]
    dentro = []
    for th in ths:
        r = raio_em(ini, th) * rnd.uniform(0.5, 0.62)
        dentro.append(bm.verts.new(cini + Vector((rnd.uniform(-0.01, 0.015), r * math.cos(th), r * math.sin(th)))))
    oco = bm.verts.new(cini + Vector((0.05, rnd.uniform(-0.02, 0.02), rnd.uniform(-0.02, 0.02))))
    for j in range(lados):
        k = (j + 1) % lados
        vs = [borda_c[j], dentro[j], dentro[k], borda_c[k]]
        face(vs, [uv_cerne(v.co, cini, -Y, Zv) for v in vs], 1, False)
        vs = [oco, dentro[k], dentro[j]]
        face(vs, [uv_cerne(v.co, cini, -Y, Zv) for v in vs], 1, False)

    # ---- os tocos de galho quebrados: em cima e dos lados, apontando para a ponta fina (+X)
    tocos = []
    for g in range(rnd.choice((2, 3))):
        for _ in range(50):
            s0 = rnd.uniform(-0.35 * L, 0.35 * L)
            if all(abs(s0 - t) > 0.6 for t in tocos):
                break
        tocos.append(s0)
        th0 = math.pi / 2 + rnd.uniform(-1.3, 1.3)
        radial = Vector((0, math.cos(th0), math.sin(th0)))
        incl = math.radians(rnd.uniform(30, 50))  # o galho sai inclinado para a ponta da árvore
        eixo = (radial * math.cos(incl) + Vector((1, 0, 0)) * math.sin(incl)).normalized()
        rb = rnd.uniform(0.04, 0.065) * R / 0.32
        comp = rnd.uniform(0.10, 0.26)
        e1 = eixo.orthogonal().normalized()
        e2 = eixo.cross(e1)
        n6 = 7
        angs = [2 * math.pi * j / n6 for j in range(n6)]
        # o anel da base fica todo dentro da casca: inclinado, um lado dele sobe rb*sin(incl) para fora, e a face
        # plana entre dois lados do tubo fica R*(1 - cos(pi/lados)) para dentro do raio. Afunda até caber, e o toco
        # cresce o mesmo tanto (o que se vê dele não muda).
        prof = 0.04 + rb * math.sin(incl)
        dentro_da_face = math.cos(math.pi / lados)
        for _ in range(40):
            base = centro_em(s0) + radial * (raio_em(s0, th0) - prof)
            fora = 0.0
            for a in angs:
                p = base + (e1 * math.cos(a) + e2 * math.sin(a)) * rb
                rel = p - centro_em(p.x)
                th = math.atan2(rel.z, rel.y)
                fora = max(fora, Vector((0, rel.y, rel.z)).length - (raio_em(p.x, th) * dentro_da_face - 0.004))
            if fora <= 0:
                break
            prof += max(fora, 0.002)
        comp += prof - 0.04
        anel_b = [bm.verts.new(base + (e1 * math.cos(a) + e2 * math.sin(a)) * rb) for a in angs]
        alt = [comp + rnd.uniform(-0.03, 0.03) for _ in angs]
        anel_t = [bm.verts.new(base + eixo * alt[j] + (e1 * math.cos(a) + e2 * math.sin(a)) * rb * 0.62)
                  for j, a in enumerate(angs)]
        voltinha = 2 * math.pi * rb / METROS_POR_REPETICAO
        for j in range(n6):
            k = (j + 1) % n6
            face([anel_b[j], anel_b[k], anel_t[k], anel_t[j]],
                 [(voltinha * j / n6, 0), (voltinha * (j + 1) / n6, 0),
                  (voltinha * (j + 1) / n6, alt[k] / METROS_POR_REPETICAO), (voltinha * j / n6, alt[j] / METROS_POR_REPETICAO)],
                 0, True)
        ponta_t = bm.verts.new(base + eixo * (comp + rnd.uniform(-0.02, 0.04)))
        topo_c = [bm.verts.new(v.co) for v in anel_t]
        cen_t = base + eixo * comp
        for j in range(n6):
            k = (j + 1) % n6
            vs = [ponta_t, topo_c[j], topo_c[k]]
            face(vs, [uv_cerne(v.co, cen_t, e1, e2) for v in vs], 1, False)

    me = bpy.data.meshes.new(nome)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nome, me)
    bpy.context.scene.collection.objects.link(o)
    me.materials.append(c.material(MAT_CASCA))
    me.materials.append(c.material(MAT_CERNE))
    sem_cor(o)
    return o


TRONCOS = [
    ("TroncoCaido_A", 6.0, 0.32, 14, 17, 101),
    ("TroncoCaido_B", 4.5, 0.28, 12, 13, 202),
]


def troncos_caidos(info):
    feitos = []
    for nome, comp, raio, lados, aneis, semente in TRONCOS:
        o = montar_tronco(nome, comp, raio, lados, aneis, semente)
        o.data.calc_loop_triangles()
        info[nome] = {"comprimento": comp, "raio": raio, "lados": lados, "aneis": aneis,
                      "tris": len(o.data.loop_triangles)}
        print("TRONCO", nome, info[nome])
        feitos.append(o)
    return feitos


# ================================================================ 6. as prévias

def mostrar_so(objs):
    """A prévia fotografa a cena inteira: esconde do render tudo o que não é desta foto."""
    for o in bpy.context.scene.objects:
        o.hide_render = o not in objs


def foto(objs, caminho, mira=None, **kw):
    """Uma prévia só destes objetos (a câmera enquadra os da mira, se vier). Atualiza a cena antes: a prévia mira
    pelo matrix_world, que só muda depois."""
    mostrar_so(objs)
    bpy.context.view_layer.update()
    return c.previa(mira or objs, caminho, **kw)


def _copia(o, m):
    n = o.copy()
    n.data = o.data
    bpy.context.scene.collection.objects.link(n)
    n.matrix_world = m
    return n


def _raio(o, origem, direcao):
    """Onde um raio bate no objeto (no espaço do mundo; o objeto está sem giro). Devolve (ponto, normal) ou None."""
    inv = o.matrix_world.inverted()
    ok, p, n, _ = o.ray_cast(inv @ origem, (inv.to_3x3() @ direcao).normalized())
    if not ok:
        return None
    return o.matrix_world @ p, (o.matrix_world.to_3x3() @ n).normalized()


def encostar_no_tronco(tronco, o, x, inclina, folga=0.002):
    """Um cogumelo do chão encostado no lado -Y do tronco (o tronco sem giro, na origem): inclinado um pouco para FORA
    do tronco e chegado em +Y até a parte que primeiro bate (quase sempre a beira do chapéu, onde o tronco é mais
    largo que no pé) ficar a folga da casca. Medido vértice por vértice, com um raio em +Y de cada um."""
    m0 = (Matrix.Translation((x, -1.5, 0)) @ Matrix.Rotation(math.radians(inclina), 4, "X")
          @ Matrix.Rotation(random.Random(int(x * 100)).uniform(0, 6.28), 4, "Z"))
    perto = None
    for v in o.data.vertices:
        bate = _raio(tronco, m0 @ v.co, Vector((0, 1, 0)))
        if bate:
            d = (bate[0] - (m0 @ v.co)).y
            perto = d if perto is None else min(perto, d)
    if perto is None:
        return Matrix.Translation((0, 1.5 - 0.35, 0)) @ m0
    return Matrix.Translation((0, perto - folga, 0)) @ m0


def _mais_fundo(bvh, o):
    """Quanto o pior vértice do objeto fica dentro do tronco (0 se nenhum entra)."""
    pior = 0.0
    for v in o.data.vertices:
        p = o.matrix_world @ v.co
        loc, nor, _, d = bvh.find_nearest(p)
        if loc is not None and (p - loc).dot(nor) < 0:
            pior = max(pior, d)
    return pior


def previas(chao, cachos, troncos, texturas, cerne):
    # agora sim os materiais ganham as texturas (só para as fotos; o FBX já saiu sem elas)
    for mat, caminho in texturas.items():
        c.material(mat, caminho, brilho=0.75)
    c.material(MAT_CASCA, CASCA, brilho=0.95)
    c.material(MAT_CERNE, cerne, brilho=0.95)
    temp = []

    # os 6 do chão lado a lado, com o cubo de 10 cm
    for i, o in enumerate(chao):
        o.location = (i * 0.115 - 0.33, 0, 0)
    bpy.ops.mesh.primitive_cube_add(size=0.1, location=(-0.46, 0.04, 0.05))
    cubo = bpy.context.active_object
    cubo.name = "_regua_10cm"
    c.por_material(cubo, c.material("_previa_regua", cor=(0.45, 0.45, 0.43), brilho=0.8))
    temp.append(cubo)
    foto(chao + [cubo], c.PREVIAS + "/cogumelos_chao.png", distancia=0.95, com_pessoa=False, angulo=20)
    for o in chao:
        o.location = (0, 0, 0)

    # os 5 cachos num cilindro de raio 0,30 (o tronco deitado em X, o eixo a 0,30 do chão)
    bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=RAIO_CACHO, depth=1.0, location=(0, 0, RAIO_CACHO),
                                        rotation=(0, math.pi / 2, 0))
    cil = bpy.context.active_object
    cil.name = "_cilindro"
    # o UV da casca em metros / 0,5 também no cilindro da prévia
    me = cil.data
    uvl = me.uv_layers.active.data
    for p in me.polygons:
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            ang = math.atan2(co.y, co.x)
            uvl[li].uv = ((ang + math.pi) * RAIO_CACHO / METROS_POR_REPETICAO, co.z / METROS_POR_REPETICAO)
    c.por_material(cil, c.material(MAT_CASCA))
    temp.append(cil)
    fotos = [cil]
    for k, o in enumerate(cachos):
        if o.name.startswith("Cacho_Topo"):
            m = Matrix.Translation((-0.3 + 0.3 * k, 0, 2 * RAIO_CACHO))
        else:
            m = Matrix.Translation((-0.15 + 0.3 * (k - 3), -RAIO_CACHO, RAIO_CACHO))
        fotos.append(_copia(o, m))
    temp += fotos[1:]
    foto(fotos, c.PREVIAS + "/cachos.png", mira=fotos[1:], distancia=1.3, com_pessoa=False, angulo=30)

    # os 2 troncos com a cápsula de 1,80 m
    a, b = troncos
    b.location = (0, 1.3, 0)
    foto([a, b], c.PREVIAS + "/troncos.png")
    b.location = (0, 0, 0)

    # o tronco A com 3 cachos no alto, 2 do lado e 3 cogumelos do chão encostados, de 3ª pessoa
    fotos = [a]
    for k, x in enumerate((-0.7, 0.05, 0.75)):
        bate = _raio(a, Vector((x, 0.0, 2.0)), Vector((0, 0, -1)))
        p, n = bate
        giro = Z.rotation_difference(n).to_matrix().to_4x4()
        fotos.append(_copia(cachos[k], Matrix.Translation(p) @ giro))
    for k, x in enumerate((-0.3, 0.45)):
        zeixo = 0.85 * 0.32 + 0.02
        bate = _raio(a, Vector((x, -2.0, zeixo)), Vector((0, 1, 0)))
        p, n = bate
        horiz = Vector((n.x, n.y, 0)).normalized()
        giro = Vector((0, -1, 0)).rotation_difference(horiz).to_matrix().to_4x4()
        fotos.append(_copia(cachos[3 + k], Matrix.Translation(p) @ giro))
    for o, x, inclina in ((chao[0], -0.6, 8), (chao[2], 0.15, 5), (chao[5], 0.75, 10)):
        fotos.append(_copia(o, encostar_no_tronco(a, o, x, inclina)))
    temp += fotos[1:]
    info_previa = {}
    bvh = BVHTree.FromObject(a, bpy.context.evaluated_depsgraph_get())
    for n in fotos[1:]:
        if n.name.startswith("Cogumelo_"):
            info_previa[n.name] = round(_mais_fundo(bvh, n) * 1000, 1)
    print("ENCOSTADOS (mm dentro do tronco, o pior vértice):", info_previa)
    foto(fotos, c.PREVIAS + "/tronco_com_cachos.png", distancia=2.0, com_pessoa=False, angulo=32)

    for t in temp:
        bpy.data.objects.remove(t, do_unlink=True)
    for o in bpy.context.scene.objects:
        o.hide_render = False
    return info_previa


# ================================================================ tudo

def construir():
    c.limpar_cena()
    info = {}
    chao = cogumelos_do_chao(info)
    cachos = cachos_de_madeira(info)
    troncos = troncos_caidos(info)

    # o FBX sai antes de os materiais ganharem textura (a Unity casa os materiais pelo nome)
    fbx_chao = c.exportar_fbx(chao, PASTA_COG + "/CogumelosDoChao.fbx")
    fbx_cachos = c.exportar_fbx(cachos, PASTA_COG + "/CachosDeCogumelo.fbx")
    fbx_troncos = c.exportar_fbx(troncos, PASTA_TRONCO + "/TroncosCaidos.fbx")

    texturas = texturas_dos_cogumelos()
    cerne = textura_do_cerne(c.pasta(PASTA_TRONCO) + "/Cerne.png")

    pecas = [c.contar(o) for o in chao + cachos + troncos]
    for p in pecas:
        p.update(info.get(p["nome"], {}))

    encostados = previas(chao, cachos, troncos, texturas, cerne)

    c.gravar_relatorio(PARTE, {
        "pecas": pecas,
        "prototipos_de_madeira": info.get("_prototipos"),
        "previa_encostados_mm_dentro_do_tronco": encostados,
        "fbx": [fbx_chao, fbx_cachos, fbx_troncos],
        "texturas": list(texturas.values()) + [cerne],
        "previas": [c.PREVIAS + "/" + n for n in ("cogumelos_chao.png", "cachos.png", "troncos.png",
                                                    "tronco_com_cachos.png")],
        "convencoes": {
            "eixos": "no Blender +Z para cima; o FBX sai com a transformação assada (Y para cima na Unity, sem giro)",
            "cogumelos_do_chao": "origem no centro do anel de baixo do pé, no chão; o pé aberto embaixo (sem o disco) e "
                                 "nivelado; o anel inteiro afundado pelo menos 3 mm (z <= -0,003 em toda a volta); altura "
                                 "total Amanita 9 cm, Boletus 8 cm, Macrolepiota 12 cm; até 200 triângulos",
            "encostar_no_tronco": "na prévia, cada cogumelo do chão inclinado 5-10 graus para fora do tronco e chegado até "
                                  "a parte mais perto (a beira do chapéu) ficar a 2 mm da casca; na Unity, a mesma ideia",
            "cacho_topo": "origem = o ponto de encaixe na superfície do tronco; +Z = a normal (para fora); a mancha "
                          "(~25 x 12 cm) segue um cilindro de raio 0,30 m com o eixo ao longo de X, o eixo em z = -0,30; "
                          "os pés afundados 5 mm; cada chapéu com o 'para cima' entre +Z e a normal local",
            "cacho_lado": "origem = o ponto de encaixe; a normal da superfície na origem é -Y; o cilindro (raio 0,30 m, "
                          "eixo ao longo de X) fica em +Y da origem (eixo em y = +0,30, z = 0); o mundo 'para cima' é +Z; "
                          "os chapéus inclinados ~45° entre -Y e +Z; os pés afundados 5 mm",
            "tamanho_dos_cachos": "cada cogumelo com 4,5 a 8 cm no maior entre a altura e a largura do chapéu (~6,5 no meio "
                                  "do tufo, menores na beira)",
            "troncos": "deitados ao longo de X, a origem no centro no chão, o eixo em z = 0,85 x raio (afundado 15%); "
                       "-X é o pé (mais grosso, cortado e apodrecido), +X a ponta quebrada em lascas",
            "uv_da_casca": "metros / 0,5: u ao redor (uma volta de raio 0,32 = ~4 repetições), v ao longo (1 a cada 0,5 m); "
                           "na Unity a T_Casca_Pinheiro com tiling 1x1; a costura do UV fica embaixo, no chão",
            "materiais_dos_troncos": "slot 0 Rasteira_TroncoCaido (a casca, sem textura exportada), slot 1 "
                                     "Rasteira_TroncoCaido_Cerne (Cerne.png 256, projeção plana nas pontas e nos tocos)",
            "cor_do_vertice": "tudo (0, 0, 0): cogumelo e tronco não balançam; o atributo 'Vento' existe",
            "texturas_dos_cogumelos": "512 sem alfa (o alfa do pacote já era todo 1)",
        },
    })
    print("COGUMELOS_TRONCOS OK")


if __name__ == "__main__":
    construir()
