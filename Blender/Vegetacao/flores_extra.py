# As flores e as moitas que faltavam do Low-Lying Plant Pack (06/12/2026), "com cara de real".
#
# O mato_flores.py levou o capim, o alho, o lúpulo verde, o dente-de-leão, a orquídea roxa e a flor de fada; o folhas.py
# levou as folhas da vinha e do salgueiro para o chão. Aqui entram TODAS as outras plantas inteiras do pacote. O jogo é
# uma floresta dos EUA, realista e fosca, e o pacote tem cores azuladas e de fantasia: cada textura tem a cor acertada
# na própria imagem (o verde vai para o verde medido nas peças que já estão no jogo, e a flor e a folha colorida para
# tons naturais e foscos). O Pedro decide depois o peso de cada uma na mata.
#
# O que sai (em c.SAIDA/FloresExtra):
# - FloresExtra.fbx: Flor_Espiga_* (a "Orchid" do pacote nas 9 cores) e Flor_Girassol_1..3;
# - MoitasExtra.fbx: Moita_Coleus, Moita_Hosta (verde, clara e amarela), Moita_Hortela, Moita_Cardo, Moita_Flecha,
#   Moita_Fada, Moita_Espinheiro, Moita_Salgueiro e Arvoreta_Salgueiro;
# - MatoExtra.fbx: Mato_Capim_4, Mato_CapimTufo_1..2 e o lúpulo nas outras 7 cores (Mato_LupuloVermelho_1..2 etc.);
# - 4 texturas novas de 512: FloresExtra_Folhas.png (coleus, hosta, hortelã/cardo e flecha, 2x2),
#   FloresExtra_Arbustos.png (girassol, salgueiro, o caule do girassol e a casca do salgueiro, 2x2),
#   FloresExtra_Espigas.png (as 9 cores da espiga, 3x3) e LupuloCores.png (o atlas do lúpulo, com as cores acertadas
#   folha por folha). A moita de fada, o capim e o ailanto usariam as texturas que já estão no jogo (FlorFada, Capim).
#
# As regras são as do mato_flores.py (e as funções são as dele): uma carta só (o verso repetido sai), o pé no chão, o
# vento na cor do vértice (R a altura relativa vezes o fator da altura em metros, G a fase por haste, B o tremor) e o
# material cortado pelo alfa. As escolhas novas:
# - várias texturas do pacote numa só (2x2 ou 3x3): o UV de cada face vai para a célula da textura de onde ela veio. A
#   peça inteira fica com UM material (o girassol e o salgueiro tinham dois: as pétalas e o caule), e o caule, que não
#   tem alfa, fica opaco na célula dele (o corte do alfa não come nada ali). Cada célula tem uma folga de 3 a 4 px com a
#   borda repetida, para o mipmap não puxar a cor da vizinha;
# - o acerto da cor mede a mediana do verde de cada textura e leva para o verde das peças que já estão no jogo (matiz
#   0,255, saturação 0,55, valor 0,38; veja "verde_medido_matiz_sat_val" no relatório do mato_flores), sem achatar a
#   variação. Nas de fantasia a matiz ainda é apertada (o verde-azulado e o verde-água viram verde de folha);
# - a árvore do céu (Tree of Heaven, o ailanto) é uma árvore de 3,6 m: só entra se couber em ~400 triângulos sem ficar
#   pelada (veja AILANTO_MAX).
#
# Rodar: blender -b --factory-startup --disable-autoexec --python flores_extra.py

import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comum as c
import mato_flores as mf

import json
import math
import random

import bpy
import numpy as np
from mathutils import Vector

PARTE = "flores_extra"
SAIDA = c.SAIDA + "/FloresExtra"
TRABALHO = "D:/Zombiegame/Trabalho-Claude/vegetacao"
ANTES = TRABALHO + "/flores_extra/antes"              # os atlas sem o acerto da cor (só para a prévia do antes)
RELATORIO_TXT = TRABALHO + "/relatorio_flores_extra.txt"
EXISTENTES = c.SAIDA                                  # as peças que já foram para o jogo (Mato, Flores)

TAM = c.TAM_TEXTURA
MAX_TRIS = 400
AILANTO_MAX = 400      # o ailanto (2307 tris no pacote) só entra se ficar abaixo disso tirando as folhinhas menores
AILANTO_PERDA_MAX = 0.45  # ...e sem perder mais que essa fração da área das folhas (senão fica pelado)

# o verde das peças que já estão no jogo (a mediana medida no Capim, no Lúpulo e nas flores, todas perto disso)
VERDE = {"matiz": 0.255, "sat": 0.55, "val": 0.38}


# ---------------------------------------------------------------- as texturas de origem e o acerto da cor
#
# Cada regra: "verde" (a janela do que é verde: centro, meia largura e rampa da matiz; "aperto" < 1 junta as matizes
# em volta do alvo), "outra" (o que é colorido e não é verde: a flor ou a folha de fantasia; "faixa" limita a matiz
# onde ela vale, "matiz" + "puxar" levam a matiz para um tom natural, "sat" e "val" multiplicam), "resto" (o colorido
# fora da faixa da "outra") e "claro" (o branco e o cinza claro: leva para um tom pálido de folha ou de flor).
# "caixas": regras só para um pedaço da textura (u0, v0, u1, v1), a medida do verde feita dentro dele.

def regra(**k):
    r = {"verde": {"centro": 0.31, "meia": 0.15, "rampa": 0.04, "aperto": 1.0, **VERDE}}
    for chave, valor in k.items():
        if chave == "verde":
            r["verde"] = {**r["verde"], **valor}
        else:
            r[chave] = valor
    return r


# a espiga ("Orchid"): a mesma planta em 9 texturas, só a cor das florzinhas muda. O verde é estreito (a flor ciano
# fica a 0,5 de matiz, colada no verde-água). A cor de cada uma vai para uma flor de verdade da mata americana.
ESPIGA_VERDE = {"centro": 0.30, "meia": 0.09, "rampa": 0.03}
ESPIGAS = {
    # nome: (a textura do pacote, a regra da flor, de onde vem o tom)
    "Branca": ("Orchid White Texture.png",
               {"claro": {"matiz": 0.14, "sat": 0.07, "val": 0.9}},
               "branca: a cimicífuga e a flor-de-espuma (foamflower) da mata"),
    "Amarela": ("Orchid Yellow Texture.png",
                {"outra": {"faixa": (0.15, 0.06), "matiz": 0.14, "puxar": 0.5, "sat": 0.62, "val": 0.82}},
                "amarela: a vara-de-ouro (goldenrod), mais mostarda que limão"),
    "Vermelha": ("Orchid Red Texture.png",
                 {"outra": {"faixa": (0.98, 0.05), "matiz": 0.985, "puxar": 0.5, "sat": 0.72, "val": 0.78}},
                 "vermelha: a lobélia-cardeal (cardinal flower), um vermelho fundo e fosco"),
    "Azul": ("Orchid Blue Texture.png",
             {"outra": {"faixa": (0.63, 0.06), "matiz": 0.69, "puxar": 0.7, "sat": 0.5, "val": 0.85}},
             "azul: a lobélia-azul (great blue lobelia), um azul-violeta"),
    "Violeta": ("Orchid Violet Texture.png",
                {"outra": {"faixa": (0.83, 0.06), "matiz": 0.78, "puxar": 0.8, "sat": 0.48, "val": 0.82}},
                "violeta: o magenta do pacote puxado para o roxo da liátris e do verbasco-roxo"),
    "Rosa": ("Orchid Pink Texture.png",
             {"outra": {"faixa": (0.97, 0.05), "matiz": 0.95, "puxar": 0.4, "sat": 0.55, "val": 0.88}},
             "rosa: o rosa de bala do pacote apagado para o rosa da orquídea-de-franja"),
    "Laranja": ("Orchid Orange Texture.png",
                {"outra": {"faixa": (0.07, 0.05), "matiz": 0.075, "puxar": 0.3, "sat": 0.7, "val": 0.82}},
                "laranja: a orquídea-de-franja-laranja (Platanthera ciliaris), que existe no leste dos EUA"),
    "AzulClara": ("Orchid Cyan Texture.png",
                  {"outra": {"faixa": (0.52, 0.07), "matiz": 0.62, "puxar": 1.0, "sat": 0.4, "val": 0.9}},
                  "FANTASIA no pacote (ciano): virou um azul-claro acinzentado, como a lobélia pálida"),
    "Lilas": ("Orchid Special Texture.png",
              {"outra": {"faixa": (0.52, 0.08), "matiz": 0.72, "puxar": 1.0, "sat": 0.3, "val": 0.9},
               "claro": {"matiz": 0.72, "sat": 0.08, "val": 0.92}},
              "FANTASIA no pacote (ciano com pintas brancas): virou lilás pálido"),
}

# as texturas de origem: nome -> (o arquivo do pacote, se tem alfa, a regra)
FONTES = {
    # coleus: 4 folhas (verde-escura, vermelha, verde-limão e vinho). As vermelhas e vinho ficam bronze/oliva: folha de
    # verdade que pegou sol ou começa a secar, sem o vermelho de jardim
    "Coleus": ("Coleus Texture.png", True,
               regra(outra={"matiz": 0.11, "puxar": 0.8, "sat": 0.5, "val": 0.85}, verde={"aperto": 0.7})),
    # hosta: em cima a verde, no meio a variegada (o branco vira verde pálido), embaixo a amarela (vira um verde-mostarda
    # de folha velha)
    "Hosta": ("Hosta Texture.png", True,
              regra(claro={"matiz": 0.2, "sat": 0.32, "val": 0.7},
                    caixas=[((0.0, 0.0, 1.0, 0.335),
                             regra(verde={"centro": 0.31, "meia": 0.07, "rampa": 0.04},
                                   outra={"matiz": 0.19, "puxar": 0.45, "sat": 0.55, "val": 0.72}))])),
    # hortelã (Flat Mint) e cardo (Trap Leaf): já verdes, só o verde do jogo
    "HortelaCardo": ("Flat Mint and Trap Leaf Texture.png", True, regra(outra={"sat": 0.8, "val": 0.9})),
    # flecha (Arrowhead Chute): verde-azulado com nervura laranja e folhas vermelhas e roxas -> verde de folha, as
    # vermelhas viram oliva-bronze
    "Flecha": ("Arrowhead Chute Texture.png", True,
               regra(verde={"centro": 0.33, "meia": 0.16, "aperto": 0.45},
                     outra={"matiz": 0.13, "puxar": 0.75, "sat": 0.45, "val": 0.85})),
    # girassol: o amarelo puro (saturação 1, valor 0,99) apagado para um amarelo de flor no sol, o miolo e a folha
    "Girassol": ("Sunflower Petals Texture.png", True,
                 regra(verde={"centro": 0.30, "meia": 0.09, "rampa": 0.04},
                       outra={"faixa": (0.13, 0.06), "matiz": 0.125, "puxar": 0.3, "sat": 0.65, "val": 0.72},
                       resto={"sat": 0.8, "val": 0.85})),
    "GirassolCaule": ("Sunflower Stem Texture.png", False, regra(resto={"sat": 0.8, "val": 0.85})),
    # salgueiro (Snake Eye) e espinheiro (Windswept Thorn): a mancha vermelha no meio da folha (o "olho de cobra") é
    # fantasia: vira verde-oliva. O galho marrom fica, um pouco mais fosco
    "Salgueiro": ("Snake Eye Tree  and  Windswept Thorn Tree Leaves  Texture.png", True,
                  regra(verde={"aperto": 0.6},
                        outra={"faixa": (0.99, 0.06), "matiz": 0.25, "puxar": 1.0, "sat": 0.5, "val": 0.6},
                        resto={"sat": 0.8, "val": 0.92})),
    "SalgueiroCasca": ("Snake Eye Tree  and  Windswept Thorn Tree StemTexture.png", False,
                       regra(resto={"sat": 0.8, "val": 0.92})),
    # o lúpulo: o atlas do pacote tem 8 folhas, uma por cor (a 1 é a verde que já foi). Cada célula com a sua regra
    "LupuloCores": ("Glower Hop Texture.png", True,
                    regra(caixas=[
                        # 2: vermelha com a borda amarela -> outono, mais fosco
                        ((0.262, 0.749, 0.524, 1.0), regra(outra={"sat": 0.6, "val": 0.8})),
                        # 3: verde-menta pálido (fantasia) -> verde claro de folha nova
                        ((0.524, 0.749, 0.787, 1.0), regra(verde={"sat": 0.48, "val": 0.42, "aperto": 0.6})),
                        # 4: branca e cinza variegada (fantasia) -> verde pálido
                        ((0.0, 0.497, 0.262, 0.749), regra(claro={"matiz": 0.21, "sat": 0.25, "val": 0.72},
                                                           verde={"aperto": 0.6})),
                        # 5: preta com a borda vermelha (fantasia) -> a folha inteira vinho-escuro, como a trepadeira
                        # no outono: o preto sobe um pouco e tudo vai para a mesma matiz
                        ((0.262, 0.497, 0.524, 0.749), regra(tudo={"matiz": 0.985, "puxar": 1.0, "sat": 0.5,
                                                                   "mistura": 1.0, "val": (0.22, 0.45)})),
                        # 6: amarela -> amarelo de outono, mais fosco
                        ((0.524, 0.497, 0.787, 0.749), regra(verde={"centro": 0.31, "meia": 0.08},
                                                             outra={"matiz": 0.13, "puxar": 0.3, "sat": 0.6,
                                                                    "val": 0.8})),
                        # 7: laranja -> laranja de outono, mais fosco
                        ((0.0, 0.235, 0.251, 0.497), regra(outra={"sat": 0.6, "val": 0.8})),
                        # 8: verde-água (fantasia) -> verde-escuro
                        ((0.251, 0.235, 0.503, 0.497), regra(verde={"aperto": 0.4, "val": 0.33})),
                    ])),
}
for _n, (_arq, _r, _txt) in ESPIGAS.items():
    _base = regra(verde=ESPIGA_VERDE, resto={"sat": 0.8, "val": 0.92})
    _base.update(_r)
    FONTES["Espiga" + _n] = (_arq, True, _base)

# os atlas novos: nome -> (a grade, a folga em px, {fonte: (coluna, linha)}); a linha 0 é a de baixo (v = 0)
ATLAS = {
    "FloresExtra_Folhas": (2, 4, {"Coleus": (0, 1), "Hosta": (1, 1), "HortelaCardo": (0, 0), "Flecha": (1, 0)}),
    "FloresExtra_Arbustos": (2, 4, {"Girassol": (0, 1), "Salgueiro": (1, 1), "GirassolCaule": (0, 0),
                                    "SalgueiroCasca": (1, 0)}),
    "FloresExtra_Espigas": (3, 3, {"Espiga" + n: (i % 3, 2 - i // 3) for i, n in enumerate(ESPIGAS)}),
    "LupuloCores": (1, 0, {"LupuloCores": (0, 0)}),
}
CELULA = {f: (a, col, lin) for a, (g, m, cel) in ATLAS.items() for f, (col, lin) in cel.items()}

# as texturas que já estão no jogo (o material e o PNG): a peça usa como está, sem mexer no UV
REUSO = {
    "FlorFada": ("Rasteira_FlorFada", EXISTENTES + "/Flores/FlorFada.png"),
    "Capim": ("Rasteira_Capim", EXISTENTES + "/Mato/Capim.png"),
    "AlhoFolhas": ("Rasteira_Alho_Folhas", EXISTENTES + "/Mato/AlhoFolhas.png"),
    "AlhoCaule": ("Rasteira_Alho_Caule", EXISTENTES + "/Mato/AlhoCaule.png"),
    "Lupulo": ("Rasteira_Lupulo", EXISTENTES + "/Mato/Lupulo.png"),
    "FlorDenteOrquidea": ("Rasteira_FlorDenteOrquidea", EXISTENTES + "/Flores/FlorDenteOrquidea.png"),
}


# ---------------------------------------------------------------- as peças
#
# (o arquivo do pacote, o nome novo, o grupo/FBX, {o começo do nome do material do pacote: a fonte}, opções)
# opções: flor (a cabeça treme menos), rama (o lúpulo deitado: a origem no meio do contorno), curva e rigidez (a
# arvoreta: o pé mais firme e a ponta andando menos), alvo (o teto de triângulos, tirando as partes menores).

PECAS = []
for _i, _n in enumerate(ESPIGAS):
    PECAS.append(("Orchid", f"Flor_Espiga_{_n}", "Flores", {"": "Espiga" + _n}, {"flor": True}))
for _i in (1, 2, 3):
    PECAS.append((f"Sunflower {_i}", f"Flor_Girassol_{_i}", "Flores",
                  {"Sunflower Petal": "Girassol", "Sunflower Stem": "GirassolCaule"}, {"flor": True}))
for _i in (1, 2, 3, 4):
    PECAS.append((f"Coleus {_i}", f"Moita_Coleus_{_i}", "Moitas", {"": "Coleus"}, {}))
for _cor, _nome in ((1, "Hosta"), (2, "HostaClara"), (3, "HostaAmarela")):
    for _k, _f in enumerate("ABC", 1):
        PECAS.append((f"Hosta {_cor}{_f}", f"Moita_{_nome}_{_k}", "Moitas", {"": "Hosta"}, {}))
for _i in (1, 2, 3):
    PECAS.append((f"Flat Mint Bush {_i}", f"Moita_Hortela_{_i}", "Moitas", {"": "HortelaCardo"}, {}))
for _i in (1, 2):
    PECAS.append((f"Thorn Leaf Bush {_i}", f"Moita_Cardo_{_i}", "Moitas", {"": "HortelaCardo"}, {}))
for _i in (1, 2, 3, 4):
    PECAS.append((f"Arrowhead Chute Plant {_i}", f"Moita_Flecha_{_i}", "Moitas", {"": "Flecha"}, {}))
for _i in range(1, 9):
    PECAS.append((f"Fairy Chute Bush {_i}", f"Moita_Fada_{_i}", "Moitas", {"": "FlorFada"}, {}))
for _i in (1, 2):
    PECAS.append((f"Windswept Thorn Leaf {_i}", f"Moita_Espinheiro_{_i}", "Moitas",
                  {"Leaves": "Salgueiro", "Stem": "SalgueiroCasca"}, {}))
for _i in (1, 2, 3):
    PECAS.append((f"Snake Eye Sapling {_i}", f"Moita_Salgueiro_{_i}", "Moitas", {"": "Salgueiro"}, {}))
for _i, _arq in enumerate(("Snake Eye Tree Small", "Snake Eye Tree Big"), 1):
    PECAS.append((_arq, f"Arvoreta_Salgueiro_{_i}", "Moitas", {"Material": "Salgueiro", "Stem": "SalgueiroCasca"},
                  {"curva": 1.8, "rigidez": 0.5}))
PECAS.append(("Tree of Heaven", "Arvoreta_Ailanto_1", "Moitas", {"Leaves": "AlhoFolhas", "Trunk": "AlhoCaule"},
              {"curva": 1.8, "rigidez": 0.5, "alvo": AILANTO_MAX, "ailanto": True}))
PECAS.append(("Grass D Bush 4", "Mato_Capim_4", "Mato", {"": "Capim"}, {"alvo": MAX_TRIS}))
for _i in (1, 2):
    PECAS.append((f"Grass D Blades {_i}", f"Mato_CapimTufo_{_i}", "Mato", {"": "Capim"}, {}))
LUPULO_CORES = {2: "Vermelho", 3: "Claro", 4: "Palido", 5: "Vinho", 6: "Amarelo", 7: "Laranja", 8: "Escuro"}
for _cor, _nome in LUPULO_CORES.items():
    # a forma B (o montinho) é a _1 e a A (a rama deitada) a _2, como o Mato_Lupulo_1..2
    for _k, _f in enumerate("BA", 1):
        PECAS.append((f"Glower Hop {_cor}{_f}", f"Mato_Lupulo{_nome}_{_k}", "Mato", {"": "LupuloCores"},
                      {"rama": True}))

GRUPOS = {"Flores": "FloresExtra.fbx", "Moitas": "MoitasExtra.fbx", "Mato": "MatoExtra.fbx"}

# as peças de fantasia (para a prévia do antes/depois da cor)
FANTASIA = ["Flor_Espiga_AzulClara", "Flor_Espiga_Lilas", "Flor_Espiga_Azul", "Flor_Espiga_Violeta",
            "Flor_Girassol_1", "Moita_Coleus_2", "Moita_Coleus_4", "Moita_Flecha_1", "Moita_Flecha_3",
            "Moita_HostaClara_1", "Moita_HostaAmarela_1", "Moita_Salgueiro_1", "Arvoreta_Salgueiro_1",
            "Mato_LupuloClaro_1", "Mato_LupuloPalido_1", "Mato_LupuloVinho_1", "Mato_LupuloEscuro_1"]


# ---------------------------------------------------------------- o acerto da cor

def circ(alvo, h):
    """A menor diferença de matiz (alvo - h), dando a volta no círculo (o vermelho fica nos dois lados)."""
    return (alvo - h + 0.5) % 1.0 - 0.5


def janela(h, centro, meia, rampa):
    return np.clip((meia + rampa - np.abs(circ(centro, h))) / max(rampa, 1e-4), 0.0, 1.0)


def corrigir(px, r):
    """O acerto de uma regra (veja FONTES) em px (altura, largura, 4). Devolve o px novo."""
    out = px.copy()
    h, s, v = mf.rgb_hsv(px[..., :3])
    opaco = px[..., 3] > 0.5
    colorido = np.clip((s - 0.12) / 0.13, 0.0, 1.0)
    vd = r["verde"]
    w = janela(h, vd["centro"], vd["meia"], vd["rampa"]) * colorido
    h2, s2, v2 = h.copy(), s.copy(), v.copy()
    sel = opaco & (w > 0.5)
    if sel.sum() > 20:
        # a mediana do verde (a matiz pela diferença ao alvo, para não quebrar na volta do círculo)
        mh = vd["matiz"] - float(np.median(circ(vd["matiz"], h[sel])))
        ms = float(np.median(s[sel]))
        mv = float(np.median(v[sel]))
        alvo_h = vd["matiz"] + circ(h, mh) * vd["aperto"]   # o alvo mais a distância (apertada) à mediana
        h2 = h + w * circ(alvo_h, h)
        fs = float(np.clip(vd["sat"] / max(ms, 1e-3), 0.35, 1.4))
        fv = float(np.clip(vd["val"] / max(mv, 1e-3), 0.55, 1.15))
        s2 = s * (1.0 + w * (fs - 1.0))
        v2 = v * (1.0 + w * (fv - 1.0))
    outra = r.get("outra")
    resto = r.get("resto")
    nao_verde = (1.0 - w) * colorido
    if outra:
        if "faixa" in outra:
            f = janela(h, outra["faixa"][0], outra["faixa"][1], 0.03) * nao_verde
        else:
            f = nao_verde
        if outra.get("matiz") is not None:
            h2 = h2 + f * outra.get("puxar", 1.0) * circ(outra["matiz"], h2)
        s2 = s2 * (1.0 + f * (outra.get("sat", 1.0) - 1.0))
        v2 = v2 * (1.0 + f * (outra.get("val", 1.0) - 1.0))
    else:
        f = np.zeros_like(h)
    if resto:
        g = np.clip(nao_verde - f, 0.0, 1.0)
        s2 = s2 * (1.0 + g * (resto.get("sat", 1.0) - 1.0))
        v2 = v2 * (1.0 + g * (resto.get("val", 1.0) - 1.0))
    claro = r.get("claro")
    if claro:
        k = (1.0 - colorido) * np.clip((v - 0.5) / 0.15, 0.0, 1.0)
        h2 = np.where(k > 0, h2 + k * circ(claro["matiz"], h2), h2)
        s2 = s2 + k * (claro["sat"] - s2)
        v2 = v2 * (1.0 + k * (claro["val"] - 1.0))
    tudo = r.get("tudo")
    if tudo:
        # a folha inteira para um tom só (a de fantasia sem nada de natural para guardar): a matiz e a saturação vão
        # para o alvo e o valor fica entre val[0] e val[0] + val[1], misturados pela "mistura"
        m = tudo["mistura"]
        h2 = h2 + m * tudo["puxar"] * circ(tudo["matiz"], h2)
        s2 = s2 + m * (tudo["sat"] - s2)
        v2 = v2 + m * ((tudo["val"][0] + v2 * tudo["val"][1]) - v2)
    out[..., :3] = mf.hsv_rgb(h2 % 1.0, np.clip(s2, 0, 1), np.clip(v2, 0, 1))
    return out.astype(np.float32)


def acertar(px, r):
    """A regra na textura inteira e, por cima, as regras das caixas (cada uma medida só dentro dela)."""
    out = corrigir(px, r)
    hgt, wid = px.shape[:2]
    for (u0, v0, u1, v1), sub in r.get("caixas", []):
        i0, i1 = int(round(v0 * hgt)), int(round(v1 * hgt))
        j0, j1 = int(round(u0 * wid)), int(round(u1 * wid))
        out[i0:i1, j0:j1] = corrigir(px[i0:i1, j0:j1], sub)
    return out


def medir(px):
    """A matiz, a saturação e o valor medianos do verde opaco e do colorido que não é verde."""
    h, s, v = mf.rgb_hsv(px[..., :3])
    op = px[..., 3] > 0.5
    verde = op & (s > 0.12) & (np.abs(h - 0.28) < 0.15)
    outro = op & (s > 0.25) & ~verde
    m = lambda sel: [round(float(np.median(x[sel])), 3) for x in (h, s, v)] if sel.sum() > 20 else None
    return {"verde": m(verde), "outro": m(outro), "fracao_outro": round(float(outro.sum() / max(op.sum(), 1)), 3)}


# ---------------------------------------------------------------- os atlas

def celula_px(grade, folga, col, lin):
    """O retângulo da célula (em px, x0, y0, x1, y1) e o de dentro da folga."""
    lado = TAM / grade
    x0, y0 = int(round(col * lado)), int(round(lin * lado))
    x1, y1 = int(round((col + 1) * lado)), int(round((lin + 1) * lado))
    return (x0, y0, x1, y1), (x0 + folga, y0 + folga, x1 - folga, y1 - folga)


def montar_atlas(fontes_px, grade, folga, celulas, alfa=True, sub=3):
    """O atlas: cada fonte (já reduzida a 512) amostrada na célula dela, com sub x sub amostras por pixel; a folga repete
    a borda (o UV é preso em 0..1)."""
    if grade == 1:
        return fontes_px[next(iter(celulas))].copy()
    soma = np.zeros((TAM, TAM, 4), dtype=np.float32)
    for f, (col, lin) in celulas.items():
        px = fontes_px[f]
        pre = np.concatenate([px[..., :3] * px[..., 3:4], px[..., 3:4]], axis=-1)
        (x0, y0, x1, y1), (a0, b0, a1, b1) = celula_px(grade, folga, col, lin)
        acc = np.zeros((y1 - y0, x1 - x0, 4), dtype=np.float32)
        for sy in range(sub):
            for sx in range(sub):
                v = np.clip((np.arange(y0, y1) + (sy + 0.5) / sub - b0) / (b1 - b0), 0.0, 1.0)
                u = np.clip((np.arange(x0, x1) + (sx + 0.5) / sub - a0) / (a1 - a0), 0.0, 1.0)
                vv, uu = np.meshgrid(v, u, indexing="ij")
                acc += mf.amostrar(pre, uu, vv)
        soma[y0:y1, x0:x1] = acc / (sub * sub)
    a = soma[..., 3:4]
    cor = soma[..., :3] / np.maximum(a, 1e-6)
    return np.concatenate([cor, a], axis=-1).astype(np.float32)


def texturas():
    """As fontes do pacote reduzidas a 512, com e sem o acerto da cor, e os 4 atlas (o "depois" na saída e o "antes" na
    pasta de trabalho). Devolve os caminhos, as medidas e o que foi feito."""
    depois, antes, medidas = {}, {}, {}
    for f, (arq, alfa, r) in FONTES.items():
        px = c.reduzir(c.ler_imagem(c.TEXTURAS + arq))
        if not alfa:
            px[..., 3] = 1.0
        antes[f] = px
        depois[f] = acertar(px, r)
        medidas[f] = {"antes": medir(px), "depois": medir(depois[f])}
        print("FONTE", f, medidas[f])
    feitos = {}
    for nome, (grade, folga, cel) in ATLAS.items():
        for versao, fontes, pasta in (("depois", depois, c.pasta(SAIDA)), ("antes", antes, c.pasta(ANTES))):
            px = montar_atlas(fontes, grade, folga, cel)
            px = c.espalhar(px)
            caminho = c.gravar_png(px, f"{pasta}/{nome}.png")
            if versao == "depois":
                feitos[nome] = caminho
                medidas["atlas_" + nome] = medir(px)
    return feitos, medidas


# ---------------------------------------------------------------- a malha

def fonte_da_face(mapa, nome_mat):
    if len(mapa) == 1:
        return next(iter(mapa.values()))
    for chave in sorted(mapa, key=len, reverse=True):
        if nome_mat.startswith(chave):
            return mapa[chave]
    return next(iter(mapa.values()))


def remapear(o, mapa):
    """Leva o UV de cada face para a célula do atlas da fonte dela e devolve, por face, o nome do material novo."""
    me = o.data
    uv = me.uv_layers.active.data
    velhos = [s.material.name if s.material else "" for s in o.material_slots]
    mats = []
    conta = {}
    for p in me.polygons:
        f = fonte_da_face(mapa, velhos[p.material_index] if velhos else "")
        conta[f] = conta.get(f, 0) + 1
        if f in REUSO:
            mats.append(REUSO[f][0])
            continue
        atlas, col, lin = CELULA[f]
        grade, folga, _ = ATLAS[atlas]
        mats.append("Rasteira_" + atlas)
        if grade == 1:
            continue
        _, (a0, b0, a1, b1) = celula_px(grade, folga, col, lin)
        for li in p.loop_indices:
            u, v = uv[li].uv
            uv[li].uv = ((a0 + min(max(u, 0.0), 1.0) * (a1 - a0)) / TAM, (b0 + min(max(v, 0.0), 1.0) * (b1 - b0)) / TAM)
    return mats, conta


def celulas_do_lupulo(o):
    """Quantas faces do lúpulo caem em cada folha do atlas (para conferir que a cor k só usa a folha k e os talos)."""
    caixas = {k: b for k, (b, _) in enumerate(FONTES["LupuloCores"][2]["caixas"], 2)}
    caixas[1] = (0.0, 0.749, 0.262, 1.0)
    me = o.data
    uv = me.uv_layers.active.data
    conta = {}
    for p in me.polygons:
        us = [uv[li].uv for li in p.loop_indices]
        cu = sum(u.x for u in us) / len(us)
        cv = sum(u.y for u in us) / len(us)
        k = next((k for k, (a0, b0, a1, b1) in caixas.items() if a0 <= cu <= a1 and b0 <= cv <= b1), "talo")
        conta[str(k)] = conta.get(str(k), 0) + 1
    return conta


def vento(o, nome, flor=False, curva=mf.CURVA, rigidez=1.0):
    """O vento do mato_flores (R, G, B), com a curva e a rigidez da arvoreta: o pé mais firme e a ponta andando menos."""
    fase, grupos, partes = mf.fases_por_parte(o, nome)
    zs = [v.co.z for v in o.data.vertices]
    base = max(min(zs), 0.0)
    alto = max(max(zs) - base, 1e-4)
    f_balanco = min(1.0, alto / mf.ALTO_REF) * rigidez
    f_tremor = min(1.0, alto / mf.ALTO_REF_TREMOR)

    def cor(p, i):
        t = max(0.0, min(1.0, (p.z - base) / alto)) ** curva
        b = mf.TREMOR_PE + (mf.TREMOR_TOPO - mf.TREMOR_PE) * t
        if flor:
            b = min(b, mf.TREMOR_FLOR)
        return (t * f_balanco, fase[i], b * f_tremor)

    c.cor_do_vento(o, cor)
    return {"partes_soltas": partes, "grupos_de_fase": grupos, "altura_do_vento_m": round(alto, 4),
            "fator_do_balanco": round(f_balanco, 3), "fator_do_tremor": round(f_tremor, 3),
            "r_max": round(f_balanco, 3), "curva": curva}


def area_folhas(o):
    return sum(p.area for p in o.data.polygons)


def peca(arquivo, nome, mapa, op, materiais):
    o = c.juntar(c.importar_fbx(arquivo), nome)
    extra = {"arquivo": arquivo + ".fbx", "tris_no_pacote": mf.tris(o)}
    extra["faces_repetidas_tiradas"] = mf.tirar_duplicadas(o)
    extra["tris_sem_o_verso"] = mf.tris(o)
    if op.get("rama"):
        extra["faces_por_folha_do_atlas"] = celulas_do_lupulo(o)
    nomes_mat, conta = remapear(o, mapa)
    extra["faces_por_fonte"] = conta
    if op.get("alvo") and mf.tris(o) > op["alvo"]:
        area0 = area_folhas(o)
        # o reduzir tira faces: o material novo de cada face vai junto num atributo (o índice muda depois)
        ordem = sorted(set(nomes_mat), key=lambda n: (("Caule" in n) or ("Casca" in n), n))
        o.data.materials.clear()
        for n in ordem:
            o.data.materials.append(materiais[n])
        for p, n in zip(o.data.polygons, nomes_mat):
            p.material_index = ordem.index(n)
        extra["reducao"] = mf.reduzir(o, op["alvo"])
        extra["area_que_ficou"] = round(area_folhas(o) / max(area0, 1e-6), 3)
        nomes_mat = [ordem[p.material_index] for p in o.data.polygons]
    ordem = sorted(set(nomes_mat), key=lambda n: (("Caule" in n) or ("Casca" in n), n))
    o.data.materials.clear()
    for n in ordem:
        o.data.materials.append(materiais[n])
    for p, n in zip(o.data.polygons, nomes_mat):
        p.material_index = ordem.index(n)
    extra["faces_por_material"] = {n: nomes_mat.count(n) for n in ordem}
    base = mf.pe_no_chao(o, contorno=op.get("rama", False))
    if op.get("rama"):
        extra["origem"] = "meio do contorno"
        extra["raiz_distancia_da_origem_m"] = round(math.hypot(*base), 3)
    extra.update(vento(o, nome, flor=op.get("flor", False), curva=op.get("curva", mf.CURVA),
                       rigidez=op.get("rigidez", 1.0)))
    return o, extra


# ---------------------------------------------------------------- as prévias

def preparar_render():
    cena = bpy.context.scene
    c._motor(cena)
    # poucas amostras e um atlas de sombra pequeno: a Unity aberta na mesma máquina ocupa a placa (com o padrão o
    # EEVEE não conseguia o atlas de sombra e uma foto saía sem o sol)
    for prop, valor in (("taa_render_samples", 16), ("shadow_pool_size", "64"), ("shadow_ray_count", 1),
                        ("shadow_step_count", 2)):
        try:
            setattr(cena.eevee, prop, valor)
        except (AttributeError, TypeError):
            pass


def em_grade(objs, largura_max, folga=0.12, folga_fila=0.25):
    """Põe as peças em filas ao longo de x; as filas vão para trás (+y). As baixas na frente (a lista já vem na
    ordem). Devolve a largura e a profundidade."""
    x, y, prof = 0.0, 0.0, 0.0
    larg = 0.0
    for o in objs:
        xs = [v.co.x for v in o.data.vertices]
        ys = [v.co.y for v in o.data.vertices]
        w = max(xs) - min(xs)
        if x > 0 and x + w > largura_max:
            y += prof + folga_fila
            x, prof = 0.0, 0.0
        o.location = (x - min(xs), y - min(ys), 0.0)
        x += w + folga
        prof = max(prof, max(ys) - min(ys))
        larg = max(larg, x)
    bpy.context.view_layer.update()
    return larg, y + prof


def so_estes(visiveis, todos):
    for o in todos:
        o.hide_render = o not in visiveis


def importar_existentes(materiais):
    """As peças que já estão no jogo (o Mato.fbx e o Flores.fbx de antes), com as texturas delas."""
    objs = []
    for arq in (EXISTENTES + "/Flores/Flores.fbx", EXISTENTES + "/Mato/Mato.fbx"):
        antes = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=arq)
        novos = [o for o in bpy.data.objects if o not in antes and o.type == "MESH"]
        for o in novos:
            c.aplicar(o)
            for s in o.material_slots:
                base = s.material.name.split(".")[0] if s.material else ""
                if base in materiais:
                    s.material = materiais[base]
            o.name = "Jogo_" + o.name
        objs += novos
    return objs


def capsula(pos):
    bpy.ops.mesh.primitive_cylinder_add(radius=0.22, depth=1.8, location=(pos[0], pos[1], 0.9))
    p = bpy.context.active_object
    c.por_material(p, c.material("_previa_pessoa", cor=(0.55, 0.55, 0.6), brilho=0.8))
    return p


def foto(objs, caminho, todos, distancia, angulo=24.0, pessoa=None):
    vis = list(objs) + ([pessoa] if pessoa else [])
    so_estes(vis, todos + ([pessoa] if pessoa else []))
    return c.previa(vis, caminho, distancia=distancia, angulo=angulo, com_pessoa=False)


def juntar_lado_a_lado(a, b, destino):
    """As duas fotos (o antes e o depois) lado a lado, com uma faixa escura no meio."""
    pa, pb = c.ler_imagem(a), c.ler_imagem(b)
    faixa = np.zeros((pa.shape[0], 6, 4), np.float32)
    faixa[..., 3] = 1.0
    c.gravar_png(np.concatenate([pa, faixa, pb], axis=1), destino)
    return destino


def previas(pecas, materiais):
    preparar_render()
    feitas = []
    novos = [o for o, _ in pecas]
    jogo = importar_existentes(materiais)
    todos = novos + jogo
    por_nome = {o.name: o for o in todos}

    def altura(o):
        return max(v.co.z for v in o.data.vertices)

    # as pranchas por grupo: a cápsula de 1,80 m no fim da fila da frente, as peças que já estão no jogo na última fila
    grupos = [
        ("flores", [o for o in novos if o.name.startswith("Flor_")],
         [o for o in jogo if o.name.startswith("Jogo_Flor_")], 4.5),
        ("moitas_baixas", [o for o in novos if o.name.startswith(("Moita_Hortela", "Moita_Cardo", "Moita_Coleus",
                                                                  "Moita_Hosta"))],
         [o for o in jogo if o.name.startswith(("Jogo_Flor_DenteDeLeao", "Jogo_Mato_Lupulo"))], 5.0),
        ("moitas_altas", [o for o in novos if o.name.startswith(("Moita_Flecha", "Moita_Fada", "Moita_Espinheiro",
                                                                  "Moita_Salgueiro", "Arvoreta_"))],
         [o for o in jogo if o.name.startswith(("Jogo_Mato_Alho", "Jogo_Flor_Fada", "Jogo_Flor_Orquidea"))], 8.0),
        ("mato", [o for o in novos if o.name.startswith("Mato_")],
         [o for o in jogo if o.name.startswith(("Jogo_Mato_Capim", "Jogo_Mato_Lupulo"))], 7.0),
    ]
    for nome, objs, ref, largura in grupos:
        lista = sorted(objs, key=altura) + ref
        larg, prof = em_grade(lista, largura)
        pessoa = capsula((larg + 0.35, 0.3))
        dist = max(larg, prof) * 1.4 + 2.2
        feitas.append(foto(lista, f"{c.PREVIAS}/flores_extra_{nome}.png", todos, dist, 30.0, pessoa))
        bpy.data.objects.remove(pessoa, do_unlink=True)

    # a prancha geral: todas as peças novas e as que já estão no jogo, na mesma luz
    lista = sorted(novos, key=altura) + jogo
    larg, prof = em_grade(lista, 10.0, folga=0.08, folga_fila=0.2)
    pessoa = capsula((larg + 0.35, prof * 0.5))   # no meio da fundura: na frente ela saía cortada
    feitas.append(foto(lista, f"{c.PREVIAS}/flores_extra_prancha.png", todos, max(larg, prof) * 1.35 + 3.0, 42.0,
                       pessoa))
    bpy.data.objects.remove(pessoa, do_unlink=True)

    # o antes e o depois da cor das de fantasia: a mesma foto com os atlas sem o acerto e com ele
    lista = [por_nome[n] for n in FANTASIA if n in por_nome]
    larg, prof = em_grade(lista, 5.0)
    pessoa = capsula((larg + 0.35, 0.3))
    dist = max(larg, prof) * 1.25 + 2.0
    depois = foto(lista, f"{TRABALHO}/flores_extra/depois.png", todos, dist, 24.0, pessoa)
    trocadas = []
    for nome in ATLAS:
        m = materiais.get("Rasteira_" + nome)
        tex = next(n for n in m.node_tree.nodes if n.type == "TEX_IMAGE")
        trocadas.append((tex, tex.image))
        tex.image = bpy.data.images.load(f"{ANTES}/{nome}.png", check_existing=True)
    antes = foto(lista, f"{TRABALHO}/flores_extra/antes.png", todos, dist, 24.0, pessoa)
    for tex, img in trocadas:
        tex.image = img
    bpy.data.objects.remove(pessoa, do_unlink=True)
    feitas.append(juntar_lado_a_lado(antes, depois, f"{c.PREVIAS}/flores_extra_antes_depois.png"))

    # o antes e o depois das texturas (os 4 atlas lado a lado, em cima o antes e embaixo o depois)
    linhas = []
    for versao in (ANTES, SAIDA):
        fila = []
        for nome in ATLAS:
            px = c.ler_imagem(f"{versao}/{nome}.png")
            a = px[..., 3:4]
            fundo = px.copy()
            fundo[..., :3] = px[..., :3] * a + 0.5 * (1 - a)
            fundo[..., 3] = 1.0
            fila.append(fundo[::2, ::2])
        linhas.append(np.concatenate(fila, axis=1))
    feitas.append(c.gravar_png(np.concatenate([linhas[1], linhas[0]], axis=0),
                               f"{c.PREVIAS}/flores_extra_antes_depois_texturas.png"))
    return feitas


# ---------------------------------------------------------------- o relatório

ESPECIES = [
    # (a espécie no pacote, os arquivos, a situação, a classificação, o motivo)
    ("Grass D", "Grass D Bush 1..4, Grass D Blades 1..2", "Bush 1..3 já entraram (Mato_Capim_1..3); agora o Bush 4 "
     "(Mato_Capim_4) e os 2 tufos (Mato_CapimTufo_1..2)", "real", "capim comum; a textura é a Capim.png do jogo"),
    ("Garlic Mustard", "Garlic Mustard 1..3, Garlic Mustard Leaf", "já entrou (Mato_Alho_1..3); a Leaf é uma folha "
     "solta", "real", "o alho-mostarda é uma erva invasora comum nas matas dos EUA"),
    ("Glower Hop", "Glower Hop 1A..8E (8 cores x 5 formas)", "a cor 1 (verde), formas A e B, já entrou; agora as cores "
     "2..8 nas formas A e B (14 peças). As formas C, D e E são uma folha solta ou um talinho de 14 cm e ficam de fora, "
     "como o 1D ficou", "real (2, 6, 7) / fantasia (3, 4, 5, 8)",
     "2 vermelha com borda amarela, 6 amarela e 7 laranja são cores de outono de trepadeira de verdade; 3 verde-menta, "
     "4 branca variegada, 5 preta e vermelha e 8 verde-água não existem na mata: viraram verde claro, verde pálido, "
     "vinho-escuro e verde-escuro"),
    ("Dandelion", "Dandelion 1..3", "já entrou (Flor_DenteDeLeao_1..3)", "real", ""),
    ("Purple Fringeless Orchid", "Purple Fringeless Orchid", "já entrou (Flor_Orquidea_1)", "real", ""),
    ("Fairy Chute", "Fairy Chute Flower 1..2, Fairy Chute Bush 1..8, Fairy Chute Leaf", "a flor já entrou "
     "(Flor_Fada_1..2); agora as 8 moitas (Moita_Fada_1..8). A Leaf é uma folha solta", "real (com a cor já acertada)",
     "moita de folhas largas e compridas, como um lírio-de-um-dia; a flor rosa pintada é a mesma da Flor_Fada, com a "
     "cor já aprovada, e a moita usa a mesma textura (FlorFada.png)"),
    ("Underbrush Vine", "Underbrush Vine Flat/Leaf/Dual Leaf/Stem Leaf/Vertical 1..3", "já entrou pelas folhas do "
     "chão (folhas.py). As Vertical (uma carta de 1,1 m que desce da origem, para pendurar em muro ou tronco) ficam de "
     "fora: não são rasteira e precisam de outro jeito de espalhar", "real", ""),
    ("Snake Eye (salgueiro)", "Snake Eye Leaves 1..3, Leaf, Sapling 1..3, Tree Small, Tree Big", "as folhas já entraram "
     "pelo folhas.py; agora as 3 mudas (Moita_Salgueiro_1..3) e as 2 arvoretas (Arvoreta_Salgueiro_1..2, 1,9 e 2,4 m)",
     "fantasia", "a folha é de salgueiro, mas a mancha vermelha no meio (o 'olho de cobra') não existe: virou verde-oliva"),
    ("Windswept Thorn", "Windswept Thorn Leaf 1..2, Windswept Thorn Leaf Leaf", "agora (Moita_Espinheiro_1..2); a "
     "Leaf Leaf é uma folha solta", "real", "galho com folhas estreitas, como um espinheiro ou um salgueiro novo"),
    ("Coleus", "Coleus 1..4, Coleus 1..4 Leaf", "agora (Moita_Coleus_1..4); as Leaf são folhas soltas",
     "fantasia (2 e 4) / real (1 e 3)", "o coleus é planta de jardim; o verde-escuro (1) e o verde-limão (3) passam por "
     "erva da mata, o vermelho (2) e o vinho (4) viraram bronze e oliva"),
    ("Hosta", "Hosta 1A..3C, Hosta 1..3 Leaf", "agora (Moita_Hosta_1..3, Moita_HostaClara_1..3, "
     "Moita_HostaAmarela_1..3); as Leaf são folhas soltas", "real (1) / fantasia leve (2 e 3)",
     "a folha larga parece o lírio e o alho-silvestre da mata; a variegada branca (2) e a amarela (3) são de jardim: "
     "viraram verde pálido e verde-mostarda de folha velha"),
    ("Flat Mint", "Flat Mint Bush 1..3, Flat Mint Leaf", "agora (Moita_Hortela_1..3); a Leaf é uma folha solta", "real",
     "rosetinha de hortelã ou hera-terrestre (ground ivy), de 9 a 13 cm"),
    ("Thorn Leaf (Trap Leaf)", "Thorn Leaf Bush 1..2, Thorn Leaf Leaf", "agora (Moita_Cardo_1..2); a Leaf é uma folha "
     "solta", "real", "roseta de folha recortada e espinhenta, como a do cardo antes de subir a flor"),
    ("Arrowhead Chute", "Arrowhead Chute Plant 1..4, Arrowhead Chute Leaf 1..4", "agora (Moita_Flecha_1..4); as Leaf "
     "são folhas soltas e deitadas", "fantasia", "a forma é a da sagitária e do arum-flecha dos brejos, mas a folha é "
     "verde-azulada com nervura laranja, e as das plantas 1 e 2 têm folhas vermelhas e roxas: tudo virou verde de "
     "folha, as vermelhas oliva-bronze"),
    ("Orchid (a espiga)", "Orchid (1 malha) x 9 texturas (Blue, Cyan, Orange, Pink, Red, Special, Violet, White, "
     "Yellow)", "agora (Flor_Espiga_*, 9 peças, uma por cor)", "real (7) / fantasia (Cyan e Special)",
     "uma haste com florzinhas em espiga, como a lobélia; branco, amarelo, vermelho, azul, roxo, rosa e laranja "
     "existem em flores da mata (mais foscos); o ciano e o 'especial' não: viraram azul-claro e lilás"),
    ("Sunflower", "Sunflower 1..3, Sunflower Leaf", "agora (Flor_Girassol_1..3); a Leaf é uma folha solta", "real",
     "o girassol é nativo dos EUA (beira de estrada, clareira, campo); o amarelo puro do pacote ficou mais fosco"),
    ("Tree of Heaven (ailanto)", "Tree of Heaven", "só entra se couber em ~400 triângulos sem ficar pelado (veja o fim da seção 2)", "real",
     "o ailanto é uma árvore invasora comum nos EUA; é árvore de 3,6 m, não rasteira"),
]


def escrever_relatorio(rel):
    L = []
    w = L.append
    w("AS FLORES E MOITAS QUE FALTAVAM DO 'PBR Low-Lying Plant Pack' (Jonathan Foust) - 06/12/2026")
    w("Script: Blender/Vegetacao/flores_extra.py (usa o comum.py e as funções do mato_flores.py)")
    w(f"Saída: {SAIDA}")
    w("")
    w("1. AS ESPÉCIES DO PACOTE")
    w("-" * 100)
    for esp, arqs, sit, cls, motivo in ESPECIES:
        w(f"* {esp}  [{cls}]")
        w(f"    arquivos: {arqs}")
        w(f"    situação: {sit}")
        if motivo:
            w(f"    motivo: {motivo}")
    w("")
    w("As 'Leaf' (Coleus 1 Leaf, Hosta 2 Leaf, Flat Mint Leaf...) são uma folha só, a peça que o autor usou para montar")
    w("a planta: não são planta inteira e não entram (as folhas caídas no chão já vêm do folhas.py).")
    w("")
    w("2. AS PEÇAS NOVAS")
    w("-" * 100)
    w(f"{'malha':28s} {'FBX':16s} {'tris':>5s} {'(pacote)':>8s} {'alt m':>6s} {'larg m':>6s}  material (alfa)")
    for d in rel["pecas"]:
        mats = ", ".join(d["materiais"])
        w(f"{d['nome']:28s} {d['fbx']:16s} {d['tris']:5d} {d['tris_no_pacote']:8d} {d['altura_m']:6.2f} "
          f"{d['largura_m']:6.2f}  {mats}")
    w("")
    tot = sum(d["tris"] for d in rel["pecas"])
    w(f"{len(rel['pecas'])} peças, {tot} triângulos ao todo; a maior tem {max(d['tris'] for d in rel['pecas'])}.")
    for d in rel["pecas"]:
        if "reducao" in d:
            w(f"{d['nome']}: {d['tris_sem_o_verso']} tris sem o verso, reduzido para {d['reducao']['tris_depois']} "
              f"tirando {d['reducao']['partes_tiradas']} partes menores; ficou {int(d['area_que_ficou'] * 100)}% da "
              f"área das folhas.")
    if rel.get("fora"):
        w("")
        for n, motivo in rel["fora"]:
            w(f"FICOU DE FORA: {n}: {motivo}")
    w("")
    w("3. OS MATERIAIS E AS TEXTURAS (todas de 512, RGBA, a cor espalhada no transparente, sem specular nem normal)")
    w("-" * 100)
    w("Todos com recorte pelo alfa (o GramaDensa, Cull Off, corte 0,4), como os do mato_flores. A célula do caule")
    w("(girassol) e da casca (salgueiro) dentro do FloresExtra_Arbustos tem alfa 1 (opaca): o recorte não come nada.")
    uso = {}
    for d in rel["pecas"]:
        for m in d["materiais"]:
            uso.setdefault(m, []).append(d["nome"])
    for m, ns in uso.items():
        png = rel["materiais"].get(m, "")
        w(f"* {m}  ->  {png}")
        w(f"    alfa: sim (recorte)   peças ({len(ns)}): {', '.join(ns)}")
    w("")
    w("As células dos atlas novos (u0, v0, u1, v1 em 0..1; v = 0 embaixo, como o UV):")
    for nome, (grade, folga, cel) in ATLAS.items():
        for f, (col, lin) in cel.items():
            _, (a0, b0, a1, b1) = celula_px(grade, folga, col, lin)
            w(f"    {nome}: {f:16s} <- {FONTES[f][0]:62s} ({a0 / TAM:.3f}, {b0 / TAM:.3f}, {a1 / TAM:.3f}, "
              f"{b1 / TAM:.3f})")
    w("")
    w("4. A COR (a mediana medida: matiz, saturação, valor; o verde das peças que já estão no jogo é ~0,255 / 0,55 / "
      "0,38)")
    w("-" * 100)
    w("Na Unity o material ainda leva a tinta aprovada (0,72; 0,76; 0,64), como os outros: o verde foi medido na")
    w("textura sem a tinta, igual ao relatório do mato_flores.")
    for f, m in rel["medidas"].items():
        if f.startswith("atlas_"):
            continue
        a, d = m["antes"], m["depois"]
        w(f"* {f:16s} verde {a['verde']} -> {d['verde']}   outra cor {a['outro']} -> {d['outro']} "
          f"({int(a['fracao_outro'] * 100)}% da folha)")
    w("")
    w("As cores das espigas:")
    for n, (arq, _, txt) in ESPIGAS.items():
        w(f"    Flor_Espiga_{n:10s} ({arq}): {txt}")
    w("")
    w("5. O VENTO (a cor do vértice, como nas peças que já estão no jogo)")
    w("-" * 100)
    w(f"R = altura relativa ^ {mf.CURVA} x min(1, altura / {mf.ALTO_REF} m) (0 no pé); nas arvoretas a curva é 1,8 e o R")
    w("vai só até 0,5 (o tronco não balança como o capim). G = uma fase por haste (a folha presa pega a da haste).")
    w(f"B = {mf.TREMOR_PE} no pé a {mf.TREMOR_TOPO} no topo ({mf.TREMOR_FLOR} no máximo nas flores), vezes min(1, "
      f"altura / {mf.ALTO_REF_TREMOR} m). Lúpulo deitado: a origem no meio do contorno, como o Mato_Lupulo.")
    w("")
    w(f"{'malha':28s} {'R max':>6s} {'fases/partes':>13s}")
    for d in rel["pecas"]:
        w(f"{d['nome']:28s} {d['r_max']:6.2f} {d['grupos_de_fase']:6d}/{d['partes_soltas']:<6d}")
    w("")
    w("6. AS PRÉVIAS")
    w("-" * 100)
    for p in rel["previas"]:
        w(f"* {p}")
    w("")
    w("7. PARA A UNITY")
    w("-" * 100)
    w("Copiar a pasta FloresExtra para Assets/_Game/Art/Floresta/Rasteiras/FloresExtra. Os 3 FBX já saem com a malha")
    w("em Y para cima, sem giro no objeto, em metros, e a cor do vértice linear. Os materiais novos (os 4 atlas) seguem")
    w("o padrão dos Rasteira_* que já existem; Rasteira_FlorFada e Rasteira_Capim são os mesmos do jogo.")
    with open(RELATORIO_TXT, "w", encoding="utf-8") as fh:
        fh.write("\n".join(L) + "\n")
    return RELATORIO_TXT


# ---------------------------------------------------------------- tudo

def construir():
    c.limpar_cena()
    atlas, medidas = texturas()
    materiais = {}
    png = {}
    for nome, caminho in atlas.items():
        materiais["Rasteira_" + nome] = mf.material("Rasteira_" + nome, caminho)
        png["Rasteira_" + nome] = caminho
    for f, (mat, caminho) in REUSO.items():
        materiais[mat] = mf.material(mat, caminho)
        png[mat] = caminho + " (a que já está no jogo)"

    feitas = []
    fora = []
    for arquivo, nome, grupo, mapa, op in PECAS:
        o, extra = peca(arquivo, nome, mapa, op, materiais)
        if op.get("ailanto"):
            ok = mf.tris(o) <= AILANTO_MAX and extra.get("area_que_ficou", 1.0) >= 1.0 - AILANTO_PERDA_MAX
            if not ok:
                fora.append((nome, f"o ailanto (Tree of Heaven) tem {extra['tris_sem_o_verso']} triângulos sem o verso; "
                                   f"para caber em {AILANTO_MAX} ficaria com {int(extra.get('area_que_ficou', 0) * 100)}% "
                                   "da folhagem (pelado). É árvore de 3,6 m, não rasteira: fica para uma tarefa de "
                                   "árvores, se o Pedro quiser"))
                bpy.data.objects.remove(o, do_unlink=True)
                continue
        d = c.contar(o)
        d.update(extra)
        d["fbx"] = GRUPOS[grupo]
        d["grupo"] = grupo
        d["altura_m"] = round(d["z_max"], 3)
        d["largura_m"] = round(max(d["tamanho_m"][0], d["tamanho_m"][1]), 3)
        feitas.append((o, d))
        print("PECA", nome, d["tris"], "tris", d["tamanho_m"], d["materiais"], "fases", extra["grupos_de_fase"], "/",
              extra["partes_soltas"], extra.get("faces_por_folha_do_atlas", ""), extra.get("reducao", ""))

    relatorio = {"texturas": atlas, "materiais": png, "medidas": medidas, "pecas": [d for _, d in feitas],
                 "fora": fora, "fbx": []}
    for grupo, arq in GRUPOS.items():
        objs = [o for o, d in feitas if d["grupo"] == grupo]
        relatorio["fbx"].append(c.exportar_fbx(objs, f"{SAIDA}/{arq}"))
    relatorio["previas"] = previas(feitas, materiais)
    c.gravar_relatorio(PARTE, relatorio)
    print("RELATORIO", escrever_relatorio(relatorio))
    print("PRONTO", PARTE)


if __name__ == "__main__":
    construir()
