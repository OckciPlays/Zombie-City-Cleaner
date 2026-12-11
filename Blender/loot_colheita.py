# Os itens da colheita da mata (06/12/2026, a etapa 5 do Docs/31-A-Vegetacao-Nova.md): os modelos definitivos do punhado
# de mirtilos (Item.PunhadoDeMirtilos, o modelo "Mirtilos"), dos cogumelos (Item.Cogumelos, "Cogumelos") e da amanita
# (Item.Amanita, "Amanita"), no lugar das caixinhas provisórias do Loot/ItensDaCaca.Colheita.cs.
#
# O formato é o dos outros itens soltos (o loot.py e o loot_etapa34.py): cada modelo é um objeto Item_<modelo>_corpo
# girado 90° em X, com a malha nos eixos da Unity (o alto em +Y), feito aqui nos eixos do Blender (o alto em +Z, a frente
# em -Y); o material "Pistola", com a Paleta.png (Art/Paleta.png): cada face pega a cor de uma célula da paleta pelo UV,
# sem textura própria. A montagem do jogo (MontagemDasArmas.JuntarDaSucata) junta as peças Item_<modelo>_* do FBX numa
# malha Malhas/Loot_<modelo>.asset, que o ItensNoMundo usa no chão e na mão.
# - São comida (Itens.Comer: o clipe e o lugar da lata na mão), então a origem fica onde a mão segura, como no loot.py: no
#   meio da caixa do modelo (a lata tem a origem no meio dela). No chão, a Unity apoia o item pela caixa da malha, então a
#   origem não importa lá.
# - Não usa o exportar_fbx do Vegetacao/comum.py de propósito: aquele assa o giro no objeto para as peças desenhadas por
#   instância; os itens do saque saem como os do loot.py (o objeto girado e a malha nos eixos da Unity), que é o que a
#   montagem junta sem mexer.
#
# Tamanhos de verdade: os mirtilos de 1,1 a 1,4 cm (20 frutos, 17 no montinho sobre uma folha larga e 3 soltos), os
# cogumelos de 5 a 7,5 cm (dois em pé num torrão e um colhido, deitado) e a amanita de 11 cm (o chapéu de 8 cm).
#
# Como rodar (Blender 5.x, em segundo plano; um Blender por vez; os arquivos do projeto só são lidos):
#   blender -b --factory-startup --disable-autoexec --python Blender/loot_colheita.py -- tudo [<pasta de saída>]
#   (as etapas: exportar, icones, previas, relatorio; "tudo" faz todas. A saída padrão é a pasta de trabalho
#   D:/Zombiegame/Trabalho-Claude/vegetacao/para_o_jogo: Itens/Loot_Colheita.fbx, Itens/Icones/Icone_<modelo>.png e
#   Foto_<modelo>.png, previas/itens_*.png, e o relatório em vegetacao/relatorio_itens.txt)

import math
import os
import random
import re
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

AQUI = os.path.dirname(os.path.abspath(__file__))
if AQUI not in sys.path:
    sys.path.insert(0, AQUI)
import equipamentos as eq  # noqa: E402
import loot  # noqa: E402

C, Z, E = loot.C, loot.Z, loot.E

TRABALHO = "D:/Zombiegame/Trabalho-Claude/vegetacao"
COLHEITA_CS = os.path.join(eq.REPO, "Assets", "_Game", "Scripts", "Loot", "ItensDaCaca.Colheita.cs")
FBX = "Loot_Colheita.fbx"

# os 3 modelos: o nome do modelo no Itens.cs (o "Mirtilos" do Item.PunhadoDeMirtilos), o Item e o índice no loot
# (conferidos no _loot do Itens.cs em 06/12/2026: os últimos três com modelo)
ITENS = [("Mirtilos", "PunhadoDeMirtilos", 122), ("Cogumelos", "Cogumelos", 123), ("Amanita", "Amanita", 124)]

# as cores da colheita (linha, coluna da Paleta.png; todas já existiam nela, nenhuma célula nova)
eq.CORES.update({
    # o mirtilo: o azul-escuro, o azul fosco, o azul acinzentado da pruína, o roxo do que ainda não amadureceu e a coroinha
    "mirtilo_escuro": (0, 4), "mirtilo": (1, 12), "mirtilo_fosco": (4, 8), "mirtilo_pruina": (5, 2),
    "mirtilo_verde": (4, 3), "mirtilo_coroa": (5, 11),
    # a folha: o verde de cima, a nervura mais clara, o verde-escuro de baixo e o cabinho
    "folha_cima": (2, 10), "folha_nervura": (7, 12), "folha_baixo": (7, 10), "folha_talo": (7, 13),
    # os cogumelos do mato: o chapéu do marrom do meio ao bege da borda, as lamelas e a sombra entre elas, o pé creme, a
    # terra do torrão e o musgo
    "chapeu_centro": (12, 0), "chapeu": (4, 12), "chapeu_claro": (4, 13), "chapeu_borda": (1, 4),
    "lamela": (8, 12), "lamela_sombra": (8, 10), "pe_creme": (3, 9), "pe_claro": (9, 10),
    "terra": (4, 10), "terra_escura": (5, 10), "musgo": (7, 11),
    # a amanita: o vermelho, o vermelho-escuro do meio, as verrugas brancas, o pé, o anel e o bulbo (a volva)
    "amanita": (11, 6), "amanita_escuro": (0, 0), "verruga": (11, 14), "amanita_pe": (13, 5),
    "amanita_anel": (11, 15), "volva": (6, 1), "lamela_branca": (11, 14), "lamela_branca_sombra": (6, 10),
    # o chão das prévias
    "chao_previa": (9, 4),
})


# ------------------------------------------------------------------ as peças novas (bmesh: o padrão do loot.py)

def _torno(bm, uv, pontos, lados, M=None, curva=0.0, ondas=None, fase=0.0):
    """Uma peça de torno, como o loot._torno, com mais três coisas: a matriz M (o lugar e o giro da peça), a curva (o pé
    torto: x += curva·z²) e as ondas (no anel do ponto k, os vértices pares sobem e os ímpares descem ondas[k]: as
    lamelas em relevo). Os pontos são (raio, z, cor), a cor do trecho que vai até o próximo; a cor pode ser um par (a, b),
    as listras alternadas em volta (as lamelas e a sombra entre elas). Um raio 0 fecha a ponta num vértice só: todas as
    peças daqui são fechadas (a Unity apaga o lado de trás das faces)."""
    M = M or Matrix.Identity(4)
    ondas = ondas or {}
    aneis = []
    for k, (r, z, _) in enumerate(pontos):
        dx = curva * z * z
        if r <= 1e-7:
            aneis.append([bm.verts.new(M @ Vector((dx, 0.0, z)))])
            continue
        anel = []
        for i in range(lados):
            a = 2 * math.pi * i / lados + fase
            dz = ondas.get(k, 0.0) * (1 if i % 2 == 0 else -1)
            anel.append(bm.verts.new(M @ Vector((dx + r * math.cos(a), r * math.sin(a), z + dz))))
        aneis.append(anel)
    for k in range(len(aneis) - 1):
        a, b = aneis[k], aneis[k + 1]
        cor = pontos[k][2]
        for i in range(lados):
            j = (i + 1) % lados
            if len(a) == 1 and len(b) == 1:
                continue
            if len(a) == 1:
                vs = [a[0], b[j], b[i]]
            elif len(b) == 1:
                vs = [a[i], a[j], b[0]]
            else:
                vs = [a[i], a[j], b[j], b[i]]
            f = bm.faces.new(vs)
            eq._pintar(bm, uv, [f], cor if isinstance(cor, str) else cor[i % 2])


def T(pontos, lados, M=None, curva=0.0, ondas=None, fase=0.0):
    return (_torno, pontos, lados, M, curva, ondas, fase)


def _bolha(bm, uv, cor, raios, M, u=5, v=3):
    """Uma bolha (a verruga da amanita, o torrão): a esfera baixa achatada pelos raios (x, y, z) e levada por M."""
    r = bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=1.0)
    bmesh.ops.transform(bm, matrix=M @ Matrix.Diagonal((raios[0], raios[1], raios[2], 1.0)), verts=r["verts"])
    eq._pintar(bm, uv, list({f for vv in r["verts"] for f in vv.link_faces}), cor)


def B(cor, raios, M, u=5, v=3):
    return (_bolha, cor, raios, M, u, v)


def _no_chao(bm, uv, M, pecas):
    """As peças (no espaço delas) levadas por M e depois baixadas até o ponto mais baixo encostar no chão (z = 0): o
    cogumelo colhido, deitado de lado. As novas são achadas pelo conjunto, como no loot._com_matriz."""
    antes = set(bm.verts)
    for p in pecas:
        p[0](bm, uv, *p[1:])
    novos = [v for v in bm.verts if v not in antes]
    bmesh.ops.transform(bm, matrix=M, verts=novos)
    z0 = min(v.co.z for v in novos)
    bmesh.ops.translate(bm, vec=Vector((0, 0, -z0)), verts=novos)


def _centrar(bm, uv):
    """A última peça de cada modelo: a origem no meio da caixa dele (onde a mão segura, como a lata do loot.py)."""
    lo = Vector([min(v.co[i] for v in bm.verts) for i in range(3)])
    hi = Vector([max(v.co[i] for v in bm.verts) for i in range(3)])
    bmesh.ops.translate(bm, vec=-(lo + hi) / 2, verts=bm.verts)


def _no_pe(z, curva):
    """O lugar no alto z de um pé torto (x += curva·z²): deslocado e inclinado pela tangente dele, em volta do ponto do
    eixo nessa altura (o chapéu e o anel acompanham a curva do pé)."""
    giro = math.atan(2 * curva * z)
    return Matrix.Translation((curva * z * z, 0, 0)) @ Matrix.Translation((0, 0, z)) @ \
        Matrix.Rotation(giro, 4, "Y") @ Matrix.Translation((0, 0, -z))


# ------------------------------------------------------------------ o punhado de mirtilos

# a folha larga onde os frutos ficam (uma folha do mato, servindo de prato): o comprimento, a largura, a grossura, a
# concha (as bordas sobem) e o arco (as pontas sobem), e o lugar e o giro dela
FOLHA = dict(comp=0.088, larg=0.052, grossura=0.0012, concha=0.0045, arco=0.003, giro=18.0, centro=(-0.003, 0.002))
FOLHA_V = (-1.0, -0.55, -0.09, 0.09, 0.55, 1.0)   # as faixas de lado a lado (a do meio é a nervura)
FOLHA_U = 10                                          # os trechos do cabo à ponta


def _meia_largura(u):
    """A meia largura da folha em u (0 no cabo, 1 na ponta): oval, mais larga um pouco antes do meio, a ponta fina."""
    return 0.5 * FOLHA["larg"] * (math.sin(math.pi * u) ** 0.85) * (1.08 - 0.22 * u)


def _matriz_da_folha():
    return Matrix.Translation((FOLHA["centro"][0], FOLHA["centro"][1], 0.0)) @ Matrix.Rotation(math.radians(FOLHA["giro"]), 4, "Z")


def _alto_da_folha(u, v):
    """O alto da face de baixo da folha em (u, v): a concha nas bordas e o arco nas pontas (o meio encosta no chão)."""
    return FOLHA["concha"] * v * v + FOLHA["arco"] * (2 * u - 1) ** 2


def _chao_do_punhado(x, y):
    """Onde um fruto em (x, y) se apoia: em cima da folha, ou no chão fora dela."""
    p = _matriz_da_folha().inverted() @ Vector((x, y, 0))
    u = p.x / FOLHA["comp"] + 0.5
    if 0.0 < u < 1.0:
        w = _meia_largura(u)
        if w > 1e-4 and abs(p.y) < w:
            return _alto_da_folha(u, p.y / w) + FOLHA["grossura"]
    return 0.0


def _folha(bm, uv):
    """A folha com grossura (a face de cima, a de baixo e a borda), fechada: a nervura do meio mais clara em cima, o
    verde-escuro embaixo, e o cabinho saindo do pé."""
    M = _matriz_da_folha()
    nu, vs = FOLHA_U, FOLHA_V

    def grade(topo):
        g = []
        for k in range(nu + 1):
            u = k / nu
            w = _meia_largura(u)
            if k in (0, nu):
                p = bm.verts.new(M @ Vector(((u - 0.5) * FOLHA["comp"], 0.0, _alto_da_folha(u, 0) + (FOLHA["grossura"] if topo else 0))))
                g.append([p] * len(vs))
            else:
                g.append([bm.verts.new(M @ Vector(((u - 0.5) * FOLHA["comp"], v * w, _alto_da_folha(u, v) + (FOLHA["grossura"] if topo else 0))))
                          for v in vs])
        return g

    def face(quatro, cor):
        unicos = []
        for v in quatro:
            if v not in unicos:
                unicos.append(v)
        if len(unicos) >= 3:
            eq._pintar(bm, uv, [bm.faces.new(unicos)], cor)

    cima, baixo = grade(True), grade(False)
    meio = len(vs) // 2 - 1   # a faixa do meio (entre -0,09 e 0,09): a nervura
    for k in range(nu):
        for m in range(len(vs) - 1):
            face([cima[k][m], cima[k + 1][m], cima[k + 1][m + 1], cima[k][m + 1]], "folha_nervura" if m == meio else "folha_cima")
            face([baixo[k][m + 1], baixo[k + 1][m + 1], baixo[k + 1][m], baixo[k][m]], "folha_baixo")
        # a borda: um lado num sentido e o outro no contrário (as normais para fora)
        m = len(vs) - 1
        face([cima[k][0], baixo[k][0], baixo[k + 1][0], cima[k + 1][0]], "folha_baixo")
        face([cima[k + 1][m], baixo[k + 1][m], baixo[k][m], cima[k][m]], "folha_baixo")
    # o cabinho: do pé da folha para fora, um pouco erguido
    pe = M @ Vector((-0.5 * FOLHA["comp"], 0.0, _alto_da_folha(0, 0) + 0.0006))
    ponta = M @ Vector((-0.5 * FOLHA["comp"] - 0.016, 0.003, 0.0035))
    loot._ripa(bm, uv, "folha_talo", pe, ponta, 0.0022, 0.0018, lado=(0.0, 0.0, 1.0))


def _baga(bm, uv, cima, baixo, raio, centro, giro):
    """Um mirtilo: a bolinha um pouco achatada, a coroinha (o umbigo escuro afundado no alto) e duas cores, a de cima
    (o lado que pega luz, às vezes mais fosco) e a de baixo. Sete lados: 42 triângulos."""
    R = raio
    pontos = [(0.0, 0.74 * R, "mirtilo_coroa"), (0.36 * R, 0.90 * R, cima), (0.98 * R, 0.28 * R, cima),
              (0.86 * R, -0.52 * R, baixo), (0.0, -0.90 * R, baixo)]
    M = Matrix.Translation(centro) @ Matrix.Rotation(math.radians(giro[2]), 4, "Z") @ \
        Matrix.Rotation(math.radians(giro[1]), 4, "Y") @ Matrix.Rotation(math.radians(giro[0]), 4, "X")
    _torno(bm, uv, pontos, 7, M)


def _punhado(bm, uv):
    """Os frutos no montinho sobre a folha (cada um apoiado no que já está embaixo, do chão para cima) e três soltos no
    chão ao lado. As cores vêm sorteadas: a maioria azul-escuro, alguns mais foscos em cima e um roxo, que
    ainda não amadureceu."""
    rnd = random.Random(2491)
    bagas = []   # (centro, raio)

    def apoio(x, y, r):
        z = _chao_do_punhado(x, y) + r * 0.92
        for c, rr in bagas:
            d2 = (x - c.x) ** 2 + (y - c.y) ** 2
            s = (r + rr) * 0.96
            if d2 < s * s:
                z = max(z, c.z + math.sqrt(s * s - d2))
        return z

    # (sem a pruína acinzentada, a (5, 2): com ela, o punhado saía cinza na luz de estúdio; ela fica na lista para quem
    # quiser um ou outro mais claro)
    cores = [("mirtilo_escuro", "mirtilo_escuro"), ("mirtilo_escuro", "mirtilo_escuro"), ("mirtilo", "mirtilo_escuro"),
             ("mirtilo_fosco", "mirtilo_escuro"), ("mirtilo_escuro", "mirtilo_fosco")]
    meio = Vector((0.004, 0.002))
    # o montinho em três camadas, como laranjas na feira: embaixo, um no meio e dois anéis de seis em volta (os de fora na
    # beira da folha); no meio, três nos vãos entre eles; em cima, um. Cada um cai no ponto (x, y) dele e para no que
    # encontrar embaixo. (Os da mesma camada não podem se tocar: com cinco no anel do meio, um se apoiava no outro e eles
    # subiam numa torre de 7 cm.)
    lugares = [(0.0, 0.0)] + [(0.0136, a) for a in range(0, 360, 60)] + [(0.026, a) for a in range(30, 360, 60)] + \
              [(0.0079, a) for a in (30, 150, 270)] + [(0.0, 0)]
    for d, a in lugares:
        r = rnd.uniform(0.0056, 0.0066)
        a = math.radians(a + rnd.uniform(-6, 6))
        d += rnd.uniform(-0.0006, 0.0006)
        x, y = meio.x + d * math.cos(a), meio.y + d * math.sin(a)
        bagas.append((Vector((x, y, apoio(x, y, r))), r))
    # os soltos, que rolaram para o chão
    for x, y in ((0.038, -0.028), (-0.034, -0.030), (-0.044, 0.018)):
        r = rnd.uniform(0.0056, 0.0064)
        bagas.append((Vector((x, y, apoio(x, y, r))), r))
    for k, (c, r) in enumerate(bagas):
        cima, baixo = ("mirtilo_verde", "mirtilo_verde") if k == 12 else cores[rnd.randrange(len(cores))]
        # a coroinha para cima ou de lado (raramente para baixo: o fruto rola, mas o umbigo pesa pouco)
        giro = (rnd.uniform(-75, 75), rnd.uniform(-75, 75), rnd.uniform(0, 360))
        _baga(bm, uv, cima, baixo, r, c, giro)


def _mirtilos():
    return [(_folha,), (_punhado,), (_centrar,)]


# ------------------------------------------------------------------ os cogumelos do mato

def _chapeu(R, hc, alto, rs, cores, ondas=0.0012):
    """O perfil do chapéu (de baixo, do pé para a borda, e por cima, da borda ao meio): as lamelas por baixo em listras
    (a lamela e a sombra entre elas), a borda caindo um pouco abaixo do encaixe no pé, e a cúpula escurecendo para o
    meio. Devolve os pontos e as ondas (o anel do meio das lamelas em zigue-zague)."""
    lam, som, borda, claro, meio, centro = cores
    pontos = [
        (0.0, hc + 0.002, lam),
        (rs * 1.05, hc + 0.002, (lam, som)),
        (R * 0.55, hc + 0.0005, (lam, som)),
        (R * 0.92, hc - 0.0015, lam),
        (R, hc - 0.0005, borda),
        (R * 0.95, hc + alto * 0.42, claro),
        (R * 0.72, hc + alto * 0.80, meio),
        (R * 0.36, hc + alto * 0.97, centro),
        (0.0, hc + alto, centro),
    ]
    return pontos, {2: ondas}


def _cogumelo(altura, R, rs, curva=0.0, alto=None, cores=None):
    """Um cogumelo do mato em pé (o pé no chão, em z = 0): o pé creme, mais grosso embaixo e sujo de terra no pé, e o
    chapéu bege e marrom com as lamelas por baixo. O pé pode ser torto (curva), e o chapéu acompanha."""
    alto = alto or R * 0.62
    hc = altura - alto
    cores = cores or ("lamela", "lamela_sombra", "chapeu_borda", "chapeu_claro", "chapeu", "chapeu_centro")
    pe = [(0.0, 0.0, "terra_escura"), (rs * 1.28, 0.0, "terra"), (rs * 1.34, 0.006, "pe_creme"), (rs * 1.12, 0.018, "pe_creme"),
          (rs, hc * 0.55, "pe_claro"), (rs * 0.88, hc + 0.003, "pe_claro"), (0.0, hc + 0.003, "pe_claro")]
    pontos, ondas = _chapeu(R, hc, alto, rs * 0.88, cores)
    return [T(pe, 9, curva=curva), T(pontos, 14, _no_pe(hc, curva), ondas=ondas)]


def _cogumelos():
    """Dois cogumelos em pé saindo do mesmo torrão (um alto e um menor, tortos para lados contrários), com um pouco de
    musgo, e um terceiro, mais novo e de chapéu mais fechado, colhido e deitado ao lado."""
    p = [
        # o torrão: a terra achatada e duas bolotas de musgo
        B("terra", (0.026, 0.019, 0.0075), Matrix.Translation((0.003, 0.003, 0.002)), 8, 4),
        B("musgo", (0.010, 0.008, 0.004), Matrix.Translation((-0.014, 0.012, 0.006)) @ Matrix.Rotation(0.4, 4, "Z"), 6, 3),
        B("musgo", (0.007, 0.006, 0.003), Matrix.Translation((0.021, -0.006, 0.0055)), 6, 3),
        # o alto (7,5 cm, o chapéu de 6 cm) e o menor (6 cm, o chapéu de 4,8 cm)
        (loot._com_matriz, Matrix.Translation((-0.008, 0.002, 0.0)) @ Matrix.Rotation(math.radians(200), 4, "Z"),
         _cogumelo(0.075, 0.030, 0.0068, curva=0.9)),
        (loot._com_matriz, Matrix.Translation((0.017, 0.007, 0.0)) @ Matrix.Rotation(math.radians(20), 4, "Z"),
         _cogumelo(0.060, 0.024, 0.0058, curva=2.2)),
        # o colhido: mais novo (o chapéu mais alto que largo, a borda fechada), deitado de lado na frente do torrão
        (_no_chao, Matrix.Translation((0.004, -0.036, 0.0)) @ Matrix.Rotation(math.radians(-28), 4, "Z") @
         Matrix.Rotation(math.radians(84), 4, "Y"),
         _cogumelo(0.052, 0.019, 0.0055, curva=0.6, alto=0.016)),
        (_centrar,),
    ]
    return p


# ------------------------------------------------------------------ a amanita

AMANITA_CURVA = 0.9
AMANITA_HC = 0.082      # o encaixe do chapéu no pé
AMANITA_R = 0.041       # o raio do chapéu (8,2 cm de largura)
AMANITA_ALTO = 0.029    # do encaixe ao alto do chapéu (11,1 cm no total)


def _cupula_da_amanita():
    """Os pontos de cima do chapéu (da borda ao meio) e a altura e a inclinação da superfície num raio r."""
    pontos, _ = _chapeu(AMANITA_R, AMANITA_HC, AMANITA_ALTO, 0.0078,
                        ("lamela_branca", "lamela_branca_sombra", "amanita", "amanita", "amanita", "amanita_escuro"), 0.001)
    return pontos


def _verrugas():
    """As verrugas brancas (os restos do véu): bolhas achatadas deitadas na cúpula, pela normal dela, mais juntas e
    maiores no meio, pequenas perto da borda."""
    cupula = [(r, z) for r, z, _ in _cupula_da_amanita()[4:]]   # da borda (o raio maior) ao meio
    cupula.sort()

    def alto(r):
        for (r0, z0), (r1, z1) in zip(cupula, cupula[1:]):
            if r0 <= r <= r1:
                t = (r - r0) / (r1 - r0)
                return z0 + (z1 - z0) * t, (z1 - z0) / (r1 - r0)
        return cupula[-1][1], 0.0

    rnd = random.Random(2471)
    M = _no_pe(AMANITA_HC, AMANITA_CURVA)
    p = []
    lugares = [(0.0, 0.0)] + [(0.009, a) for a in (20, 140, 260)] + [(0.017, a) for a in (70, 130, 200, 270, 330)] + \
              [(0.025, a) for a in (0, 45, 100, 150, 190, 240, 290)] + [(0.032, a) for a in (25, 80, 125, 175, 220, 265, 315)]
    for r, a in lugares:
        r = max(0.0, r + rnd.uniform(-0.0025, 0.0025)) if r else 0.0
        a = math.radians(a + rnd.uniform(-15, 15))
        z, inclina = alto(r)
        radial = Vector((math.cos(a), math.sin(a), 0.0))
        normal = (Vector((0, 0, 1)) - radial * inclina).normalized()
        tam = 0.0066 - 0.085 * r + rnd.uniform(-0.0007, 0.0007)
        lugar = Vector((r * math.cos(a), r * math.sin(a), z)) + normal * tam * 0.18
        giro = normal.to_track_quat("Z", "Y").to_matrix().to_4x4() @ Matrix.Rotation(rnd.uniform(0, 6.28), 4, "Z")
        p.append(B("verruga", (tam, tam * rnd.uniform(0.75, 1.0), tam * 0.42), M @ Matrix.Translation(lugar) @ giro, 5, 3))
    return p


def _amanita():
    """A amanita (Amanita muscaria), 11 cm: o bulbo com os aros da volva e a terra embaixo, o pé branco um pouco torto, o
    anel (a saia) caindo do alto do pé, o chapéu vermelho em cúpula com as lamelas brancas por baixo e as verrugas."""
    pe = [(0.0, 0.0, "terra"), (0.012, 0.0015, "volva"), (0.019, 0.008, "volva"), (0.0205, 0.013, "amanita_anel"),
          (0.018, 0.017, "volva"), (0.0186, 0.0198, "amanita_anel"), (0.014, 0.025, "amanita_pe"),
          (0.0105, 0.032, "amanita_pe"), (0.0098, 0.050, "amanita_pe"), (0.0092, 0.070, "amanita_pe"),
          (0.0086, AMANITA_HC + 0.003, "amanita_pe"), (0.0, AMANITA_HC + 0.003, "amanita_pe")]
    # (a saia larga e caída até 5,6 cm: mais curta, o chapéu a escondia nas fotos de cima)
    z_anel = 0.066
    anel = [(0.0, 0.0705, "amanita_anel"), (0.0094, 0.0718, "amanita_anel"), (0.0138, 0.0712, "amanita_anel"),
            (0.0185, 0.0632, "amanita_anel"), (0.0198, 0.0568, "amanita_anel"), (0.0178, 0.0574, "amanita_anel"),
            (0.0100, 0.0680, "amanita_anel"), (0.0, 0.069, "amanita_anel")]
    # o anel fica no pé torto: centrado no eixo na altura dele (o torno põe a curva por z; aqui ela vai pela matriz)
    anel = [(r, z - z_anel, c) for r, z, c in anel]
    M_anel = _no_pe(z_anel, AMANITA_CURVA) @ Matrix.Translation((0, 0, z_anel))
    _, ondas = _chapeu(AMANITA_R, AMANITA_HC, AMANITA_ALTO, 0.0078, ("",) * 6, 0.001)
    return [
        T(pe, 12, curva=AMANITA_CURVA),
        T(anel, 12, M_anel),
        T(_cupula_da_amanita(), 16, _no_pe(AMANITA_HC, AMANITA_CURVA), ondas=ondas),
    ] + _verrugas() + [(_centrar,)]


MODELOS = {"Mirtilos": _mirtilos, "Cogumelos": _cogumelos, "Amanita": _amanita}
# como no loot.py: o punhado é baixo e largo (visto mais de cima no ícone, como os deitados); os outros, em pé
DEITADOS = {"Mirtilos"}


# ------------------------------------------------------------------ as caixinhas de hoje (lidas do C#, para comparar)

def caixinhas_do_cs():
    """As caixinhas provisórias de cada item, lidas do ItensDaCaca.Colheita.cs (C e Bolinha: o centro e o tamanho em
    metros nos eixos da Unity, a célula da paleta (coluna, linha) e o giro em volta do eixo vertical)."""
    texto = open(COLHEITA_CS, encoding="utf-8").read()
    num = r"(-?[\d.]+)f?"
    blocos = {}
    for modelo, item, _ in ITENS:
        ini = texto.index(f"Item.{item} =>")
        fim = texto.index("},", ini)
        trecho = texto[ini:fim]
        caixas = []
        for m in re.finditer(r"\bBolinha\(" + r",\s*".join([num] * 5) + r"\)", trecho):
            x, y, z, px, py = (float(g) for g in m.groups())
            caixas.append((x, y, z, 0.018, 0.018, 0.018, int(px), int(py), 45.0))
        for m in re.finditer(r"\bC\(" + r",\s*".join([num] * 8) + r"(?:,\s*" + num + r")?\)", trecho):
            g = m.groups()
            caixas.append(tuple(float(v) for v in g[:6]) + (int(float(g[6])), int(float(g[7])), float(g[8] or 0.0)))
        blocos[modelo] = caixas
    return blocos


def _pecas_da_caixinha(caixas):
    """As caixinhas nos eixos do Blender: a Unity (x, y, z) com y para cima vira (x, z, y) aqui (a troca de dois eixos já
    passa da mão esquerda para a direita), e o giro em volta do y da Unity vira o giro contrário em volta do z."""
    p = []
    for x, y, z, lx, ly, lz, px, py, giro in caixas:
        nome = f"celula_{py}_{px}"
        eq.CORES[nome] = (py, px)
        p.append((eq._caixa, nome, (lx, lz, ly), (x, z, y), (0, 0, -giro), 0.0))
    return p


# ------------------------------------------------------------------ construir, exportar e as imagens

def _limpar():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    return bpy.context.scene


def _no_chao_da_cena(o, x, y):
    """Põe o objeto em (x, y) com o ponto mais baixo no chão (as prévias)."""
    o.location = (0, 0, 0)
    bpy.context.view_layer.update()
    cantos = [o.matrix_world @ Vector(c) for c in o.bound_box]
    meio = sum(cantos, Vector()) / 8
    o.location = (x - meio.x, y - meio.y, -min(c.z for c in cantos))


def construir():
    cena = _limpar()
    objs = {}
    for i, (nome, f) in enumerate(MODELOS.items()):
        o = eq._objeto("Item_" + nome, f(), cena)
        o.location = (i * 0.4, 0, 0)
        objs[nome] = o
    return objs


def contar(o):
    me = o.data
    me.calc_loop_triangles()
    vs = [v.co for v in me.vertices]
    # a malha está nos eixos da Unity (o alto em y): largura x, alto y, fundo z
    lo = Vector([min(v[i] for v in vs) for i in range(3)])
    hi = Vector([max(v[i] for v in vs) for i in range(3)])
    cores = set()
    uvl = me.uv_layers.active.data
    for poly in me.polygons:
        u, v = uvl[poly.loop_indices[0]].uv
        cores.add((int(round((1.0 - v) * 16 - 0.5)), int(round(u * 16 - 0.5))))
    return {"tris": len(me.loop_triangles), "verts": len(me.vertices), "tam": hi - lo, "lo": lo, "hi": hi,
            "cores": sorted(cores), "malha": me.name}


def exportar(objs, pasta):
    os.makedirs(pasta, exist_ok=True)
    for o in bpy.context.scene.objects:
        o.select_set(o in objs.values())
    bpy.context.view_layer.objects.active = next(iter(objs.values()))
    caminho = os.path.join(pasta, FBX)
    # o mesmo do loot.py e do loot_etapa34.py (o formato que a montagem do jogo já lê)
    bpy.ops.export_scene.fbx(filepath=caminho, use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                             bake_anim=False, mesh_smooth_type="FACE")
    print("loot_colheita: gravado", caminho)
    return caminho


def _vista(nome):
    """A câmera do ícone e a da foto, como o loot.imagens: o ícone ortográfico de frente-direita e de cima (os deitados,
    mais de cima), a foto em perspectiva de 3/4."""
    if nome in DEITADOS:
        return (0.35, -0.7, 1.0), (0.6, -0.9, 1.0)
    return (0.45, -1.0, 0.45), (0.8, -1.0, 0.6)


def _escala(nome):
    """A escala do ícone, vezes o tamanho maior do modelo: 1,3 como no loot.py; o punhado, mais perto (1,15), porque a
    folha é larga e os frutos ficavam pequenos no quadro de 128 px."""
    return 1.15 if nome in DEITADOS else 1.3


def _foto(cena, objs_visiveis, todos, caminho, w, h, direcao, orto, folga, enquadrar=None):
    """Uma foto só dos objetos visíveis, a câmera mirando o meio da caixa dos enquadrados (sem o chão, que é maior que
    tudo; por padrão, os visíveis)."""
    for o in todos:
        o.hide_render = o not in objs_visiveis
    bpy.context.view_layer.update()
    cantos = [o.matrix_world @ Vector(c) for o in (enquadrar or objs_visiveis) for c in o.bound_box]
    lo = Vector([min(c[i] for c in cantos) for i in range(3)])
    hi = Vector([max(c[i] for c in cantos) for i in range(3)])
    tam = max(hi - lo)
    r = cena.render
    r.resolution_x, r.resolution_y = w, h
    r.resolution_percentage = 100
    if orto:
        eq._camera(cena, True, (lo + hi) / 2, direcao, 3.0, tam * folga)
    else:
        eq._camera(cena, False, (lo + hi) / 2, direcao, tam * folga, tam)
    r.filepath = caminho
    bpy.ops.render.render(write_still=True)
    return caminho


def icones(objs, pasta):
    """Os ícones (128 x 128) e as fotos (600 x 500) no estilo do loot.imagens (o Workbench com a textura, a cavidade, o
    contorno e o fundo transparente), com os nomes que a montagem procura: Icone_<modelo>.png e Foto_<modelo>.png."""
    cena = bpy.context.scene
    loot._estilo(cena)
    os.makedirs(pasta, exist_ok=True)
    todos = [o for o in cena.objects if o.type == "MESH"]
    feitos = []
    for nome, o in objs.items():
        icone, foto = _vista(nome)
        feitos.append(_foto(cena, [o], todos, os.path.join(pasta, f"Icone_{nome}.png"), 128, 128, icone, True, _escala(nome)))
        feitos.append(_foto(cena, [o], todos, os.path.join(pasta, f"Foto_{nome}.png"), 600, 500, foto, False, 2.4))
    for o in todos:
        o.hide_render = False
    return feitos


def _ler_png(caminho):
    im = bpy.data.images.load(caminho, check_existing=False)
    w, h = im.size
    px = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(px)
    bpy.data.images.remove(im)
    return px.reshape(h, w, 4)


def _gravar_png(px, caminho):
    h, w = px.shape[:2]
    out = bpy.data.images.new("folha_" + os.path.basename(caminho), w, h, alpha=False)
    out.pixels.foreach_set(np.clip(px, 0, 1).ravel())
    out.filepath_raw = caminho
    out.file_format = "PNG"
    out.save()
    bpy.data.images.remove(out)
    return caminho


def previas(objs, pasta):
    """As prévias (640 x 400, o Workbench, sem GPU pesada):
    - itens_<modelo>.png: o modelo novo ao lado da caixinha de hoje e da lata de feijão do loot.py (a escala);
    - itens_comparacao.png: os três novos na frente, as três caixinhas atrás e a lata no canto;
    - itens_icones.png: os ícones no tamanho do jogo (128 px, em quadros como os da mochila), as caixinhas em cima e os
      novos embaixo (o ícone de hoje é desenhado no Play pelo C#; aqui, as mesmas caixinhas no estilo do loot.py)."""
    cena = bpy.context.scene
    os.makedirs(pasta, exist_ok=True)
    caixas = caixinhas_do_cs()
    velhos = {nome: eq._objeto("Caixinha_" + nome, _pecas_da_caixinha(caixas[nome]), cena) for nome in objs}
    lata = eq._objeto("Lata_Feijao", loot._feijao(), cena)
    chao = eq._objeto("Chao_Previa", [C("chao_previa", (1.6, 1.0, 0.002), (0.0, 0.0, -0.001), chanfro=0.0)], cena)
    todos = [o for o in cena.objects if o.type == "MESH"]
    r = loot._estilo(cena)
    r.film_transparent = False
    mundo = cena.world or bpy.data.worlds.new("Mundo_Previa")
    cena.world = mundo
    mundo.color = (0.55, 0.62, 0.70)
    feitos = []

    # um por um: a caixinha à esquerda, o novo no meio e a lata à direita
    for nome, o in objs.items():
        _no_chao_da_cena(velhos[nome], -0.11, 0.0)
        _no_chao_da_cena(o, 0.0, 0.0)
        _no_chao_da_cena(lata, 0.105, 0.0)
        chao.location = (0, 0, 0)
        cena.display.shading.show_object_outline = True
        feitos.append(_foto(cena, [velhos[nome], o, lata, chao], todos, os.path.join(pasta, f"itens_{nome.lower()}.png"),
                            640, 400, (0.25, -1.0, 0.55), False, 1.75, [velhos[nome], o, lata]))
    # todos juntos
    xs = {"Mirtilos": -0.2, "Cogumelos": 0.0, "Amanita": 0.2}
    for nome, o in objs.items():
        _no_chao_da_cena(o, xs[nome], -0.03)
        _no_chao_da_cena(velhos[nome], xs[nome], 0.11)
    _no_chao_da_cena(lata, 0.34, 0.03)
    feitos.append(_foto(cena, list(objs.values()) + list(velhos.values()) + [lata, chao], todos,
                        os.path.join(pasta, "itens_comparacao.png"), 640, 400, (0.15, -1.0, 0.75), False, 1.6,
                        list(objs.values()) + list(velhos.values()) + [lata]))

    # os ícones no tamanho do jogo
    loot._estilo(cena)
    tmp = bpy.app.tempdir
    linhas = []
    for grupo in (velhos, objs):
        linha = []
        for nome in objs:
            arq = os.path.join(tmp, f"icone_previa_{grupo[nome].name}.png")
            _foto(cena, [grupo[nome]], todos, arq, 128, 128, _vista(nome)[0], True, _escala(nome))
            linha.append(_ler_png(arq))
        linhas.append(linha)
    W, H, Q = 640, 400, 148
    folha = np.zeros((H, W, 4), np.float32)
    folha[..., :3] = (0.12, 0.13, 0.14)
    folha[..., 3] = 1.0
    x0 = (W - (3 * Q + 2 * 40)) // 2
    for li, linha in enumerate(linhas):
        y_topo = 30 + li * (Q + 44)
        for ci, px in enumerate(linha):
            x = x0 + ci * (Q + 40)
            y = H - y_topo - Q   # as linhas da imagem contam de baixo
            folha[y:y + Q, x:x + Q, :3] = (0.22, 0.23, 0.25)                       # o quadro da mochila
            folha[y + 2:y + Q - 2, x + 2:x + Q - 2, :3] = (0.17, 0.18, 0.20)
            yi, xi = y + (Q - 128) // 2, x + (Q - 128) // 2
            a = px[..., 3:4]
            folha[yi:yi + 128, xi:xi + 128, :3] = folha[yi:yi + 128, xi:xi + 128, :3] * (1 - a) + px[..., :3] * a
    feitos.append(_gravar_png(folha, os.path.join(pasta, "itens_icones.png")))
    for o in list(velhos.values()) + [lata, chao]:
        bpy.data.objects.remove(o, do_unlink=True)
    return feitos


def relatorio(objs, caminho, arquivos):
    linhas = ["Os itens da colheita (Blender/loot_colheita.py, " + bpy.app.version_string + ")", ""]
    caixas = caixinhas_do_cs()
    for nome, item, k in ITENS:
        d = contar(objs[nome])
        t = d["tam"]
        linhas.append(f"{nome} (Item.{item}, índice do loot {k}):")
        linhas.append(f"  malha {d['malha']} (objeto {objs[nome].name}), {d['tris']} triângulos, {d['verts']} vértices")
        linhas.append(f"  tamanho: {t.x * 100:.1f} cm de largura x {t.z * 100:.1f} cm de fundo x {t.y * 100:.1f} cm de alto "
                      f"(a origem no meio da caixa: y de {d['lo'].y * 100:.1f} a {d['hi'].y * 100:.1f} cm)")
        linhas.append("  células da paleta (linha, coluna): " + ", ".join(f"({a},{b})" for a, b in d["cores"]))
        lc = caixas[nome]
        lx = (min(c[0] - c[3] / 2 for c in lc), max(c[0] + c[3] / 2 for c in lc))
        ly = (min(c[1] - c[4] / 2 for c in lc), max(c[1] + c[4] / 2 for c in lc))
        lz = (min(c[2] - c[5] / 2 for c in lc), max(c[2] + c[5] / 2 for c in lc))
        linhas.append(f"  a caixinha de hoje: {len(lc)} caixas ({len(lc) * 12} triângulos), "
                      f"{(lx[1] - lx[0]) * 100:.1f} x {(lz[1] - lz[0]) * 100:.1f} x {(ly[1] - ly[0]) * 100:.1f} cm")
        linhas.append("")
    linhas.append("Textura: nenhuma própria (o material \"Pistola\" com a Art/Paleta.png, como os outros itens do loot).")
    linhas.append(f"FBX: {FBX}, no formato do Loot_Etapa34.fbx (objetos Item_<modelo>_corpo girados 90° em X, a malha com o alto")
    linhas.append("em +Y, metros, sem animação); a origem no meio da caixa de cada modelo (o lugar da lata na mão).")
    linhas.append("Ícones: Icone_<modelo>.png 128 x 128 (ortográfico, de frente-direita e de cima) e Foto_<modelo>.png 600 x 500,")
    linhas.append("no estilo do loot.imagens (o Workbench com a cavidade e o contorno, o fundo transparente).")
    linhas.append("")
    linhas.append("Arquivos:")
    linhas += ["  " + a.replace("\\", "/") for a in arquivos]
    os.makedirs(os.path.dirname(caminho), exist_ok=True)
    with open(caminho, "w", encoding="utf-8") as fh:
        fh.write("\n".join(linhas) + "\n")
    print("\n".join(linhas))


def rodar(etapas, pasta):
    import traceback
    try:
        objs = construir()
        arquivos = []
        tudo = "tudo" in etapas
        if tudo or "exportar" in etapas:
            arquivos.append(exportar(objs, os.path.join(pasta, "Itens")))
        if tudo or "icones" in etapas:
            arquivos += icones(objs, os.path.join(pasta, "Itens", "Icones"))
        if tudo or "previas" in etapas:
            arquivos += previas(objs, os.path.join(pasta, "previas"))
        if tudo or "relatorio" in etapas:
            relatorio(objs, os.path.join(TRABALHO, "relatorio_itens.txt"), arquivos)
        print("ETAPAS OK")
    except Exception:
        traceback.print_exc()
        print("ETAPA FALHOU")
        sys.exit(1)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["tudo"]
    etapas = [a for a in args if not (os.sep in a or "/" in a or ":" in a)] or ["tudo"]
    pastas = [a for a in args if a not in etapas]
    rodar(etapas, pastas[0] if pastas else TRABALHO + "/para_o_jogo")
