# O mato e as flores da floresta (06/12/2026), a partir das malhas do Low-Lying Plant Pack (cartas com alfa, em pé).
#
# Continuam recortadas pelo alfa, como a grama do jogo, mas ganham a cor do vértice do vento e texturas de 512:
# - Mato.fbx: Mato_Capim_1..3 (Grass D Bush 1..3; o 4 tem 640 tris e ficou fora), Mato_Alho_1..3 (Garlic Mustard, com
#   duas submalhas: as folhas e o caule) e Mato_Lupulo_1..2 (Glower Hop 1B e 1A, as duas ramas deitadas);
# - Flores.fbx: Flor_DenteDeLeao_1..3, Flor_Orquidea_1 (Purple Fringeless Orchid) e Flor_Fada_1..2 (Fairy Chute Flower).
#
# As escolhas:
# - o pacote desenha cada carta duas vezes (a frente e o verso, às vezes três). O GramaDensa.shader já é Cull Off, então
#   a cópia só dobrava os triângulos e brigava na profundidade: fica uma só;
# - a fase do vento (G) é uma por haste solta; a folha ou a pétala presa numa haste (a menos de 3 cm dela) pega a fase da
#   haste, senão ela balança fora do tempo e se solta do talo no vento forte;
# - o R (o balanço) já vem em escala de metros: o shader anda cor.r * força * 0,6 m, o mesmo em toda peça. Então o R é a
#   altura relativa vezes min(1, altura / ALTO_REF): a roseta de 7 cm balança pouco, o capim de 0,8 m balança inteiro;
# - o pé: a origem no meio da base (a média dos vértices mais baixos), o z como o pacote fez (o que desce abaixo de 0 fica
#   enterrado); só a peça que começa acima do chão desce até ele. A rama deitada do lúpulo fica com a origem no meio do
#   contorno (a raiz dela é numa ponta, e a Unity espalha as peças em volta da origem);
# - o lúpulo: no pacote o número é a cor da folha e a letra a forma. A coluna 1 já é a verde, então nenhum UV aponta para
#   folha de fantasia; o atlas novo (Lupulo.png) guarda só a folha verde e os três talos, com a folha bem maior.
#
# Rodar: blender -b --factory-startup --disable-autoexec --python mato_flores.py

import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comum as c

import math
import random
import zlib

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

PARTE = "mato_flores"
MATO = c.SAIDA + "/Mato"
FLORES = c.SAIDA + "/Flores"

CURVA = 1.2            # o pé mais firme que a ponta
TREMOR_PE = 0.15       # o tremor no pé...
TREMOR_TOPO = 0.7      # ...e no topo das folhas
TREMOR_FLOR = 0.5      # a cabeça da flor treme menos que a folha solta (é mais pesada)
PRESA = 0.03           # a folha a menos disso (m) de uma haste é presa nela (pega a fase dela)
CORTE = 0.4            # o corte do alfa (o _Cutoff do GramaDensa), só nas prévias
ALTO_REF = 0.7         # (m) a altura do capim e da grama do jogo: dela para cima a ponta tem R = 1
ALTO_REF_TREMOR = 0.3  # (m) o tremor (até 3 cm no shader) só diminui nas peças menores que isso

# as texturas: o nome no pacote, a pasta, se tem alfa (o caule do alho é um tubo sem alfa) e o acerto da cor.
# O verde do pacote é claro e azulado (o capim tinha matiz 0,36 e valor 0,53; a Grama_Folhas do jogo, 0,23 e 0,33): o
# verde vai para o matiz alvo (desloca, sem achatar a variação), com menos saturação e mais escuro, para não brilhar ao
# lado da grama do jogo. A flor (o que não é verde nem branco) só perde um pouco da saturação: o rosa do pacote é de
# bala. verde = (matiz alvo, vezes a saturação, vezes o valor); flor = (vezes a saturação, vezes o valor).
TEXTURAS = {
    "Capim": ("Grass D Texture.png", MATO, True, (0.25, 0.9, 0.72), None),
    "AlhoFolhas": ("Garlic Mustard and Tree of Heaven Leaves Texture.png", MATO, True, (0.255, 0.85, 0.72), None),
    "AlhoCaule": ("Garlic Mustard Stem Texture.png", MATO, False, (0.27, 0.5, 0.85), None),
    "Lupulo": ("Glower Hop Texture.png", MATO, True, (0.24, 0.7, 0.72), None),
    # o verde dos atlas das flores e do lúpulo é mais vivo que o do capim e o do alho: a saturação cai mais, para a
    # mediana do verde ficar perto de 0,55 em todas (veja "verde_medido_matiz_sat_val" no relatório)
    "FlorDenteOrquidea": ("Dandelion and Purple Fringeless Orchid Texture.png", FLORES, True, (0.25, 0.58, 0.8),
                          (0.85, 0.95)),
    "FlorFada": ("Fairy Chute Texture.png", FLORES, True, (0.24, 0.75, 0.8), (0.6, 0.85)),
}

# o atlas novo do lúpulo: (u0, v0, u1, v1) no atlas do pacote -> (u0, v0, u1, v1) no novo. O do pacote tem 9 folhas (só a
# de cima à esquerda é verde natural) e 3 talos; as peças 1A e 1B só usam a folha verde e os talos. No novo a folha fica
# com ~310 px de lado (era ~134 no atlas reduzido), e uma folga de ~10 px entre as caixas segura o mipmap.
LUPULO_ATLAS = {
    "folha": ((0.0, 0.749, 0.262, 1.0), (0.0, 0.40, 0.62, 1.0)),
    "talo_em_pe": ((0.787, 0.498, 1.0, 1.0), (0.64, 0.40, 1.0, 1.0)),
    "talo_curvo": ((0.602, 0.253, 1.0, 0.475), (0.0, 0.18, 0.62, 0.38)),
    "talo_longo": ((0.0, 0.0, 1.0, 0.235), (0.0, 0.0, 1.0, 0.16)),
}


# ---------------------------------------------------------------- a malha

def semente(nome):
    """Uma semente que não muda de uma rodada para outra (o hash() do Python muda)."""
    return zlib.crc32(nome.encode("utf-8"))


def tirar_duplicadas(o):
    """Tira as faces repetidas (o verso da carta, nos mesmos vértices). Devolve quantas saíram."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    vistas = set()
    fora = []
    for f in bm.faces:
        chave = frozenset((round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4)) for v in f.verts)
        if chave in vistas:
            fora.append(f)
        else:
            vistas.add(chave)
    bmesh.ops.delete(bm, geom=fora, context="FACES_ONLY")
    soltos = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=soltos, context="VERTS")
    bm.to_mesh(o.data)
    bm.free()
    o.data.update()
    return len(fora)


def partes_soltas(me):
    """As partes soltas (cada carta ou haste): listas de faces. Vértices no mesmo lugar contam como um (a costura do UV
    não separa a parte)."""
    pai = list(range(len(me.vertices)))

    def raiz(i):
        while pai[i] != i:
            pai[i] = pai[pai[i]]
            i = pai[i]
        return i

    def unir(a, b):
        ra, rb = raiz(a), raiz(b)
        if ra != rb:
            pai[ra] = rb

    lugar = {}
    for v in me.vertices:
        k = (round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4))
        if k in lugar:
            unir(v.index, lugar[k])
        else:
            lugar[k] = v.index
    for p in me.polygons:
        vs = list(p.vertices)
        for v in vs[1:]:
            unir(vs[0], v)
    grupos = {}
    for p in me.polygons:
        grupos.setdefault(raiz(p.vertices[0]), []).append(p.index)
    return list(grupos.values())


def fases_por_parte(o, nome):
    """A fase (G) de cada vértice: uma por haste solta; o que está preso numa haste pega a dela. Devolve o dicionário
    vértice -> fase e quantos grupos de fase saíram."""
    me = o.data
    partes = partes_soltas(me)
    zs = [v.co.z for v in me.vertices]
    alto = max(max(zs) - max(min(zs), 0.0), 1e-4)
    cos = [v.co.copy() for v in me.vertices]

    def verts(parte):
        return sorted({vi for pi in parte for vi in me.polygons[pi].vertices})

    info = []
    for parte in partes:
        vs = verts(parte)
        z0 = min(cos[i].z for i in vs)
        z1 = max(cos[i].z for i in vs)
        # haste: sai do chão e sobe boa parte da altura da peça
        haste = (z1 - z0) >= 0.5 * alto and z0 <= max(min(zs), 0.0) + 0.15 * alto
        arvore = BVHTree.FromPolygons(cos, [tuple(me.polygons[pi].vertices) for pi in parte])
        info.append({"vs": vs, "haste": haste, "arvore": arvore, "fase": None})

    sorteio = random.Random(semente(nome))
    grupos = 0
    for p in info:
        if p["haste"]:
            p["fase"] = sorteio.random()
            grupos += 1
    # a distância entre cada par de partes, nos dois sentidos (o canto da carta da flor fica longe do talo, mas a ponta
    # do talo encosta no meio da carta)
    n = len(info)
    perto = {}
    for i in range(n):
        for j in range(i + 1, n):
            d = None
            for a, b in ((i, j), (j, i)):
                for vi in info[a]["vs"]:
                    achou = info[b]["arvore"].find_nearest(cos[vi], PRESA)
                    if achou[0] is not None and (d is None or achou[3] < d):
                        d = achou[3]
            if d is not None:
                perto[(i, j)] = perto[(j, i)] = d
    # as folhas presas: a mais perto de uma parte que já tem fase pega a dela, e assim por diante (a folha presa no
    # pecíolo, o pecíolo no talo)
    while True:
        melhor = None
        for (i, j), d in perto.items():
            if info[i]["fase"] is None and info[j]["fase"] is not None and (melhor is None or d < melhor[0]):
                melhor = (d, i, j)
        if melhor is None:
            break
        info[melhor[1]]["fase"] = info[melhor[2]]["fase"]
    for p in info:
        if p["fase"] is None:
            p["fase"] = sorteio.random()
            grupos += 1
    fase = {}
    for p in info:
        for vi in p["vs"]:
            fase[vi] = p["fase"]
    return fase, grupos, len(partes)


def vento(o, nome, flor=False):
    """A cor do vento: R pela altura (curva 1,2) vezes o fator da altura em metros, G a fase por parte, B o tremor (0,15
    no pé, 0,7 no topo; a cabeça da flor fica em 0,5), menor nas peças baixinhas. Devolve os números para o relatório."""
    fase, grupos, partes = fases_por_parte(o, nome)
    zs = [v.co.z for v in o.data.vertices]
    base = max(min(zs), 0.0)
    alto = max(max(zs) - base, 1e-4)
    # o shader anda o mesmo tanto (em metros) em toda peça com o mesmo R: a peça baixa precisa de um R menor
    f_balanco = min(1.0, alto / ALTO_REF)
    f_tremor = min(1.0, alto / ALTO_REF_TREMOR)

    def cor(p, i):
        t = max(0.0, min(1.0, (p.z - base) / alto)) ** CURVA
        b = TREMOR_PE + (TREMOR_TOPO - TREMOR_PE) * t
        if flor:
            b = min(b, TREMOR_FLOR)
        return (t * f_balanco, fase[i], b * f_tremor)

    c.cor_do_vento(o, cor)
    return {"partes_soltas": partes, "grupos_de_fase": grupos, "altura_do_vento_m": round(alto, 4),
            "fator_do_balanco": round(f_balanco, 3), "fator_do_tremor": round(f_tremor, 3),
            "r_max": round(f_balanco, 3)}


def pe_no_chao(o, contorno=False):
    """A origem no meio da base (a média dos vértices nos 3 cm de baixo), ou no meio do contorno (a rama deitada); a peça
    que começa acima do chão desce até ele. Devolve onde ficou a base em relação à origem (x, y no Blender)."""
    me = o.data
    zs = [v.co.z for v in me.vertices]
    z0 = min(zs)
    baixo = [v.co for v in me.vertices if v.co.z <= z0 + 0.03]
    bx = sum(p.x for p in baixo) / len(baixo)
    by = sum(p.y for p in baixo) / len(baixo)
    if contorno:
        xs = [v.co.x for v in me.vertices]
        ys = [v.co.y for v in me.vertices]
        cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    else:
        cx, cy = bx, by
    dz = -z0 if z0 > 0.0 else 0.0
    for v in me.vertices:
        v.co.x -= cx
        v.co.y -= cy
        v.co.z += dz
    me.update()
    return (round(bx - cx, 4), round(by - cy, 4))


def remapear_lupulo(o):
    """Leva o UV de cada face do lúpulo para a caixa dela no atlas novo (LUPULO_ATLAS). Devolve as faces por caixa."""
    me = o.data
    uv = me.uv_layers.active.data
    conta = {k: 0 for k in LUPULO_ATLAS}
    conta["fora"] = 0
    for p in me.polygons:
        us = [uv[li].uv.copy() for li in p.loop_indices]
        cu = sum(u.x for u in us) / len(us)
        cv = sum(u.y for u in us) / len(us)
        for nome, ((a0, b0, a1, b1), (d0, e0, d1, e1)) in LUPULO_ATLAS.items():
            if a0 <= cu <= a1 and b0 <= cv <= b1:
                for li, u in zip(p.loop_indices, us):
                    uv[li].uv = (d0 + (u.x - a0) / (a1 - a0) * (d1 - d0), e0 + (u.y - b0) / (b1 - b0) * (e1 - e0))
                conta[nome] += 1
                break
        else:
            conta["fora"] += 1
    return conta


def amostrar(pre, us, vs):
    """Amostra bilinear (u, v de 0 a 1, a linha 0 embaixo) da imagem já com a cor vezes o alfa (a borda não escurece)."""
    h, w = pre.shape[:2]
    x = np.clip(us * w - 0.5, 0, w - 1)
    y = np.clip(vs * h - 0.5, 0, h - 1)
    x0 = np.floor(x).astype(int)
    y0 = np.floor(y).astype(int)
    x1 = np.minimum(x0 + 1, w - 1)
    y1 = np.minimum(y0 + 1, h - 1)
    fx = (x - x0)[..., None]
    fy = (y - y0)[..., None]
    return (pre[y0, x0] * (1 - fx) * (1 - fy) + pre[y0, x1] * fx * (1 - fy)
            + pre[y1, x0] * (1 - fx) * fy + pre[y1, x1] * fx * fy)


def atlas_do_lupulo(px, tam=c.TAM_TEXTURA, sub=4):
    """O atlas novo do lúpulo: cada caixa do pacote copiada (com sub x sub amostras por pixel) para a caixa nova."""
    soma = np.zeros((tam, tam, 4), dtype=np.float32)
    pre = np.concatenate([px[..., :3] * px[..., 3:4], px[..., 3:4]], axis=-1)
    for (a0, b0, a1, b1), (d0, e0, d1, e1) in LUPULO_ATLAS.values():
        i0, i1 = int(round(e0 * tam)), int(round(e1 * tam))
        j0, j1 = int(round(d0 * tam)), int(round(d1 * tam))
        acc = np.zeros((i1 - i0, j1 - j0, 4), dtype=np.float32)
        for sy in range(sub):
            for sx in range(sub):
                v = (np.arange(i0, i1) + (sy + 0.5) / sub) / tam
                u = (np.arange(j0, j1) + (sx + 0.5) / sub) / tam
                vv, uu = np.meshgrid(b0 + (v - e0) / (e1 - e0) * (b1 - b0),
                                     a0 + (u - d0) / (d1 - d0) * (a1 - a0), indexing="ij")
                acc += amostrar(pre, uu, vv)
        soma[i0:i1, j0:j1] = acc / (sub * sub)
    a = soma[..., 3:4]
    cor = soma[..., :3] / np.maximum(a, 1e-6)
    return np.concatenate([cor, a], axis=-1).astype(np.float32)


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


# ---------------------------------------------------------------- os materiais

def material(nome, textura):
    """O material com o nome que a Unity casa; nas prévias o alfa corta em CORTE, como o GramaDensa."""
    m = c.material(nome, textura, alfa=True, brilho=0.95)
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex = next(n for n in nt.nodes if n.type == "TEX_IMAGE")
    corte = next((n for n in nt.nodes if n.type == "MATH"), None) or nt.nodes.new("ShaderNodeMath")
    corte.operation = "GREATER_THAN"
    corte.inputs[1].default_value = CORTE
    nt.links.new(tex.outputs["Alpha"], corte.inputs[0])
    nt.links.new(corte.outputs[0], bsdf.inputs["Alpha"])
    bsdf.inputs["Specular IOR Level"].default_value = 0.2
    return m


def rgb_hsv(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx = rgb.max(axis=-1)
    mn = rgb.min(axis=-1)
    d = mx - mn
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0.0)
    dd = np.maximum(d, 1e-6)
    h = np.where(mx == r, ((g - b) / dd) % 6.0, np.where(mx == g, (b - r) / dd + 2.0, (r - g) / dd + 4.0)) / 6.0
    h = np.where(d > 1e-6, h, 0.0)
    return h % 1.0, s, mx


def hsv_rgb(h, s, v):
    i = np.floor(h * 6.0).astype(int) % 6
    f = h * 6.0 - np.floor(h * 6.0)
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    r = np.choose(i, [v, q, p, p, t, v])
    g = np.choose(i, [t, v, v, q, p, p])
    b = np.choose(i, [p, p, t, v, v, q])
    return np.stack([r, g, b], axis=-1)


def acertar_cor(px, verde, flor):
    """O acerto da cor (veja TEXTURAS). O peso do verde vem do matiz (0,15 a 0,48) e da saturação (o branco e o cinza
    ficam como estão)."""
    out = px.copy()
    h, s, v = rgb_hsv(px[..., :3])
    colorido = np.clip((s - 0.12) / 0.13, 0.0, 1.0)
    longe = np.abs(h - 0.31)
    eh_verde = np.clip((0.19 - longe) / 0.04, 0.0, 1.0) * colorido
    opaco = px[..., 3] > 0.5
    alvo, f_sat, f_val = verde
    peso = eh_verde * opaco
    media = float((h * peso).sum() / max(peso.sum(), 1e-6))
    h2 = h + (alvo - media) * eh_verde
    s2 = s * (1.0 + (f_sat - 1.0) * eh_verde)
    v2 = v * (1.0 + (f_val - 1.0) * eh_verde)
    if flor:
        eh_flor = (1.0 - eh_verde) * colorido
        s2 = s2 * (1.0 + (flor[0] - 1.0) * eh_flor)
        v2 = v2 * (1.0 + (flor[1] - 1.0) * eh_flor)
    out[..., :3] = hsv_rgb(h2 % 1.0, np.clip(s2, 0, 1), np.clip(v2, 0, 1))
    return out.astype(np.float32)


def medir_verde(px):
    """A matiz, a saturação e o valor medianos do verde opaco (para comparar as texturas entre si no relatório)."""
    h, s, v = rgb_hsv(px[..., :3])
    sel = (px[..., 3] > 0.5) & (s > 0.12) & (np.abs(h - 0.28) < 0.15)
    if not sel.any():
        return None
    return [round(float(np.median(x[sel])), 3) for x in (h, s, v)]


def texturas():
    """As texturas do pacote reduzidas a 512 (o lúpulo num atlas novo), com a cor acertada e espalhada no transparente.
    Devolve nome -> caminho e nome -> o verde medido (matiz, saturação, valor)."""
    feitas = {}
    verdes = {}
    for nome, (origem, destino, alfa, verde, flor) in TEXTURAS.items():
        px = c.ler_imagem(c.TEXTURAS + origem)
        px = atlas_do_lupulo(px) if nome == "Lupulo" else c.reduzir(px)
        px = acertar_cor(px, verde, flor)
        verdes[nome] = medir_verde(px)
        if alfa:
            px = c.espalhar(px)
        else:
            px[..., 3] = 1.0
        feitas[nome] = c.gravar_png(px, c.pasta(destino) + "/" + nome + ".png")
        print("TEXTURA", nome, px.shape, "verde (h, s, v)", verdes[nome])
    return feitas, verdes


# ---------------------------------------------------------------- as peças

def peca(arquivo, nome, materiais, flor=False, lupulo=False, alvo_tris=None):
    """Importa, junta, tira o verso repetido, põe o pé no chão, troca os materiais e grava o vento. materiais: o nome do
    material do pacote -> o material novo (a ordem do dicionário é a ordem das submalhas)."""
    o = c.juntar(c.importar_fbx(arquivo), nome)
    antes = tris(o)
    tiradas = tirar_duplicadas(o)
    extra = {"arquivo": arquivo + ".fbx", "tris_no_pacote": antes, "faces_repetidas_tiradas": tiradas}
    if lupulo:
        extra["faces_no_atlas_novo"] = remapear_lupulo(o)
    if alvo_tris and tris(o) > alvo_tris:
        extra["reducao"] = reduzir(o, alvo_tris)
    # a rama deitada do lúpulo: a origem no meio do contorno, e anotado onde fica a raiz (no Blender, x e y)
    base = pe_no_chao(o, contorno=lupulo)
    if lupulo:
        extra["origem"] = "meio do contorno"
        extra["raiz_em_relacao_a_origem_m_blender_xy"] = list(base)
        extra["raiz_distancia_da_origem_m"] = round(math.hypot(*base), 3)
    # os materiais na ordem pedida (a submalha 0 é sempre a mesma em todas as peças do mesmo tipo)
    velhos = [s.material.name if s.material else "" for s in o.material_slots]
    novos = list(materiais.values())
    ordem = {}
    for i, v in enumerate(velhos):
        chave = next((k for k in materiais if v.startswith(k)), None) if len(materiais) > 1 else next(iter(materiais))
        ordem[i] = list(materiais).index(chave)
    # o índice guardado antes: o materials.clear() zera o material_index das faces
    indices = [ordem.get(p.material_index, 0) for p in o.data.polygons]
    o.data.materials.clear()
    for m in novos:
        o.data.materials.append(m)
    for p, i in zip(o.data.polygons, indices):
        p.material_index = i
    extra["faces_por_material"] = {m.name: indices.count(k) for k, m in enumerate(novos)}
    extra.update(vento(o, nome, flor=flor))
    return o, extra


def reduzir(o, alvo):
    """Tira as menores partes soltas que não são haste (os pedacinhos escondidos entre as flores) até o alvo de
    triângulos. Devolve o que foi feito."""
    me = o.data
    partes = partes_soltas(me)

    def area(parte):
        return sum(me.polygons[pi].area for pi in parte)

    zs = [v.co.z for v in me.vertices]
    alto = max(zs) - max(min(zs), 0.0)
    candidatas = []
    for parte in partes:
        pz = [me.vertices[vi].co.z for pi in parte for vi in me.polygons[pi].vertices]
        if max(pz) - min(pz) < 0.5 * alto:
            candidatas.append(parte)
    candidatas.sort(key=area)
    total = tris(o)
    fora = []
    tiradas = 0
    for parte in candidatas:
        if total <= alvo:
            break
        fora.extend(parte)
        tiradas += 1
        total -= sum(len(me.polygons[pi].vertices) - 2 for pi in parte)
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    tirar = set(fora)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index in tirar], context="FACES_ONLY")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()
    me.update()
    return {"partes_tiradas": tiradas, "tris_depois": tris(o)}


def construir():
    c.limpar_cena()
    tex, verdes = texturas()
    m = {n: material("Rasteira_" + n, tex[t]) for n, t in [
        ("Capim", "Capim"), ("Alho_Folhas", "AlhoFolhas"), ("Alho_Caule", "AlhoCaule"), ("Lupulo", "Lupulo"),
        ("FlorDenteOrquidea", "FlorDenteOrquidea"), ("FlorFada", "FlorFada")]}

    relatorio = {
        "texturas": tex, "mato": [], "flores": [],
        "acerto_de_cor": {n: {"verde_matiz_sat_val": t[3], "flor_sat_val": t[4]} for n, t in TEXTURAS.items()},
        "verde_medido_matiz_sat_val": verdes,
        "vento": {
            "R": f"altura relativa ^ {CURVA} vezes min(1, altura da peça / {ALTO_REF} m): o R já vem dimensionado em "
                 "metros (o shader anda cor.r * força * _Balanco * 0,6 m, igual em toda peça); a peça de 0,7 m ou mais "
                 "tem R = 1 na ponta, a de 7 cm só 0,1. Na Unity a escala da instância não entra na conta",
            "B": f"{TREMOR_PE} no pé a {TREMOR_TOPO} no topo ({TREMOR_FLOR} no máximo nas flores), vezes "
                 f"min(1, altura / {ALTO_REF_TREMOR} m)",
            "G": "uma fase por haste, não por parte solta: a folha ou a pétala presa (a menos de "
                 f"{PRESA} m) pega a fase da haste, senão balançaria fora do tempo e se soltaria do talo. O tremor do "
                 "shader (q = t*6 + pe.x*3,1 + pe.z*2,7) não usa o G, então a planta inteira treme junta; para as folhas "
                 "variarem entre si, o G teria de entrar no q do shader",
        },
        "lupulo": "Glower Hop 1B (o montinho, 0,43 m) e 1A (a rama deitada). No pacote o número é a cor da folha e a "
                  "letra a forma; a coluna 1 já é a verde, então o UV original não apontava para nenhuma folha de "
                  "fantasia e não foi preciso trocar de folha. O 1D (uma folha só num talinho, 14 cm) saiu. O Lupulo.png "
                  "é um atlas novo só com a folha verde e os 3 talos (LUPULO_ATLAS), e o UV foi levado para ele",
    }
    mato = []
    for i in (1, 2, 3):
        mato.append(peca(f"Grass D Bush {i}", f"Mato_Capim_{i}", {"": m["Capim"]}))
    for i in (1, 2, 3):
        mato.append(peca(f"Garlic Mustard {i}", f"Mato_Alho_{i}",
                         {"Leaves": m["Alho_Folhas"], "Stem": m["Alho_Caule"]}))
    for i, arq in enumerate(("Glower Hop 1B", "Glower Hop 1A"), 1):
        mato.append(peca(arq, f"Mato_Lupulo_{i}", {"": m["Lupulo"]}, lupulo=True))

    flores = []
    for i, arq in enumerate(("Dandelion 1", "Dandelion 2 ", "Dandelion 3 "), 1):
        flores.append(peca(arq, f"Flor_DenteDeLeao_{i}", {"": m["FlorDenteOrquidea"]}, flor=True))
    flores.append(peca("Purple Fringeless Orchid", "Flor_Orquidea_1", {"": m["FlorDenteOrquidea"]}, flor=True,
                       alvo_tris=400))
    for i in (1, 2):
        flores.append(peca(f"Fairy Chute Flower {i}", f"Flor_Fada_{i}", {"": m["FlorFada"]}, flor=True))

    for lista, chave in ((mato, "mato"), (flores, "flores")):
        for o, extra in lista:
            d = c.contar(o)
            d.update(extra)
            d["altura_m"] = round(d["z_max"], 3)
            d["largura_m"] = round(max(d["tamanho_m"][0], d["tamanho_m"][1]), 3)
            relatorio[chave].append(d)
            print("PECA", d["nome"], d["tris"], "tris", d["tamanho_m"], "fases", extra["grupos_de_fase"], "/",
                  extra["partes_soltas"], "R max", extra["r_max"], "tremor x", extra["fator_do_tremor"],
                  extra.get("faces_no_atlas_novo", ""), extra.get("raiz_distancia_da_origem_m", ""),
                  extra.get("reducao", ""))

    objs_mato = [o for o, _ in mato]
    objs_flores = [o for o, _ in flores]
    relatorio["fbx"] = [c.exportar_fbx(objs_mato, MATO + "/Mato.fbx"), c.exportar_fbx(objs_flores, FLORES + "/Flores.fbx")]

    relatorio["previas"] = previas(objs_mato, objs_flores)
    c.gravar_relatorio(PARTE, relatorio)
    print("PRONTO", PARTE)


# ---------------------------------------------------------------- as prévias

def enfileirar(objs, folga=0.15, angulo=20.0):
    """Põe as peças lado a lado, numa fila de frente para a câmera do c.previa (que olha de lado, de +x e -y)."""
    a = math.radians(angulo)
    olhar = Vector((0.55, -math.cos(a), 0.0)).normalized()
    fila = Vector((-olhar.y, olhar.x, 0.0))
    x = 0.0
    for o in objs:
        xs = [v.co @ fila for v in o.data.vertices]
        x += -min(xs)
        o.location = fila * x
        x += max(xs) + folga
    bpy.context.view_layer.update()
    return x


def canteiro(fonte, n=25, lado=3.0):
    """Umas 25 peças misturadas num chão de lado x lado (cópias ligadas, giradas e na escala de cada uma)."""
    sorteio = random.Random(semente("canteiro"))
    copias = []
    pesos = []
    for o in fonte:
        nome = o.name
        peso, esc = 1.0, (0.8, 1.1)
        if nome.startswith("Mato_Capim"):
            peso, esc = 2.0, (0.5, 0.8)
        elif nome.startswith("Mato_Alho"):
            peso, esc = 1.2, (0.55, 0.8)
        elif nome.startswith("Mato_Lupulo"):
            peso, esc = 1.0, (0.8, 1.1)
        elif nome.startswith("Flor_Orquidea"):
            peso, esc = 1.5, (0.6, 0.85)
        elif nome.startswith("Flor_DenteDeLeao"):
            peso = 1.0
        elif nome.startswith("Flor_Fada"):
            peso, esc = 1.3, (0.8, 1.0)
        pesos.append((o, peso, esc))
    total = sum(p for _, p, _ in pesos)
    for k in range(n):
        r = sorteio.random() * total
        for o, p, esc in pesos:
            r -= p
            if r <= 0:
                break
        cp = o.copy()
        cp.hide_render = False
        bpy.context.scene.collection.objects.link(cp)
        cp.location = (sorteio.uniform(-lado / 2, lado / 2), sorteio.uniform(-lado / 2, lado / 2), 0.0)
        cp.rotation_euler = (0.0, 0.0, sorteio.uniform(0, 2 * math.pi))
        s = sorteio.uniform(*esc)
        cp.scale = (s, s, s)
        copias.append(cp)
    bpy.context.view_layer.update()
    return copias


def previas(objs_mato, objs_flores):
    feitas = []
    for o in objs_mato + objs_flores:
        o.hide_render = True
    # o mato: a fila com a cápsula ao lado, como o c.previa faz
    for o in objs_mato:
        o.hide_render = False
    largura = enfileirar(objs_mato, angulo=20.0)
    feitas.append(c.previa(objs_mato, c.PREVIAS + "/mato.png", distancia=largura * 0.85 + 1.5, angulo=20.0))
    for o in objs_mato:
        o.hide_render = True
    # as flores são pequenas: a câmera mais perto e a cápsula atrás da fila (ao lado ela tapava a frente da foto)
    for o in objs_flores:
        o.hide_render = False
    largura = enfileirar(objs_flores, folga=0.1, angulo=20.0)
    a = math.radians(20.0)
    olhar = Vector((0.55, -math.cos(a), 0.0)).normalized()
    fila = Vector((-olhar.y, olhar.x, 0.0))
    bpy.ops.mesh.primitive_cylinder_add(radius=0.22, depth=1.8, location=fila * (largura * 0.5) - olhar * 0.9 + Vector((0, 0, 0.9)))
    pessoa = bpy.context.active_object
    c.por_material(pessoa, c.material("_previa_pessoa", cor=(0.55, 0.55, 0.6), brilho=0.8))
    feitas.append(c.previa(objs_flores, c.PREVIAS + "/flores.png", distancia=largura * 0.6 + 0.9, angulo=14.0,
                           com_pessoa=False))
    bpy.data.objects.remove(pessoa, do_unlink=True)
    for o in objs_flores:
        o.hide_render = True
    copias = canteiro(objs_mato + objs_flores)
    feitas.append(c.previa(copias, c.PREVIAS + "/mato_flores_canteiro.png", distancia=4.6, angulo=24.0))
    for cp in copias:
        bpy.data.objects.remove(cp, do_unlink=True)
    for o in objs_mato + objs_flores:
        o.location = (0.0, 0.0, 0.0)
        o.hide_render = False
    return feitas


if __name__ == "__main__":
    construir()
