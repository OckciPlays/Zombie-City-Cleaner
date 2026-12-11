# Os pés de mirtilo (06/12/2026): feitos do zero, sem pacote.
#
# Mirtilo do mato (Vaccinium): muitos caules finos saindo de uma touceira, ramificando em 2 níveis, folhas pequenas
# alternadas e os frutos em cachos perto das pontas. O jogador colhe segurando E: o arbusto fica e os frutos somem, por
# isso cada tamanho sai em dois objetos com a mesma origem (o pé): Mirtilo_A (caules e folhas) e Mirtilo_A_Frutos.
#
# Tudo opaco (sem alfa): as folhas são polígonos pequenos com o contorno da folha, e uma textura só (Mirtilo.png, um
# atlas gerado aqui, sem canal de alfa) dá a cor da folha, da casca, do fruto e da coroinha. O vento vai na cor do
# vértice (veja o comum.py); cada fruto leva a cor do ponto do galho onde está preso, e o pé de cada folha a cor do
# caule ali, para andarem junto com ele.
#
# A revisão (06/12, à tarde): a moita ficava rala, uma vassoura de caules com tufos nas pontas. Agora os caules abrem em
# camadas até embaixo (a saia), as folhas começam perto da touceira, ficam espalhadas por igual (sem amontoar nas pontas)
# e viradas para fora; cada galho termina num par de folhas; os cachos ficam do lado de fora, longe das folhas.
#
# A segunda revisão (06/12, fim da tarde): ainda rala (só ~35% do contorno tapado de lado) e os frutos sumiam a 3-4 m.
# Agora o teto é o dobro (4000 triângulos no arbusto, 2000 nos frutos): a folha tem 4 triângulos (a dobra na nervura) e
# 4 a 5 cm, são 400 a 600 por moita, em muito mais raminhos curtos na casca da copa; os frutos (9 a 10 mm, a pruína
# clara) vêm em cachos de 4 a 10 pendurados num cabinho comum (a ráquis, um fio de caule que fica no arbusto quando
# os frutos são colhidos) na parte de fora da copa, e as folhas que tapariam o cacho visto de fora não saem.
#
# A terceira revisão (06/12, noite): o fruto saía cinza-lilás claro (a pruína cobria 60%), da mesma luz da folha; agora
# é azul-arroxeado escuro e saturado com manchas de pruína (uns 25%). São 117 frutos no A (16 triângulos cada, mais o
# cabinho), em cachos de 7 a 10 na metade de cima, sem sair do contorno da copa. A copa fecha mais: 40 ramos no A (um
# em cada quatro indo até dentro da copa), três raminhos a mais nos ramos do alto, ramos e ráquis de 3 lados (os
# triângulos poupados viram folhas, ~730 no A), e a vista de cima pesa mais na escolha das folhas. A folha da ponta tenta
# outros ângulos antes de desistir, e o galho que fica sem ela é encurtado até a última folha. A touceira abre (~15 cm,
# os caules de baixo saindo deitados), a folha é mais oval, e as fotos do jogo põem a cápsula ao lado e atrás da moita.
#
# A quarta revisão (06/12, noite): os frutos ainda sumiam na câmera do jogo, porque tinham a mesma LUZ da folha (só o
# matiz mudava, e com 2 a 3 pixels por fruto o matiz some). Agora o maduro é azul-pó (a pruína cobrindo quase tudo, o
# azul-escuro só nas manchas onde o pó saiu), bem mais claro que a folha, e as normais dele puxam para cima e para fora
# (o fruto inteiro pega a luz, não vira um ponto escuro). O raio compensa o polígono de 4 lados (o vão medido nos
# vértices fica em 9,5 a 10 mm nos maduros), os cachos são de 8 a 10, abertos em leque para o lado de fora da ráquis, e
# o meio do cacho não passa da casca da copa. O relatório mede tudo também na foto de 1920x1080 com 60° (fotos_1080),
# com o teto: os pixels onde se vê fruto (a máscara), que limitam a conta da diferença entre a cheia e a pelada.
#
# A sexta revisão (06/12, noite): de perto o fruto parecia um dadinho azul com uma estrela preta. Agora o corpo tem 5
# lados (20 triângulos, então cabem 95 frutos no A), a pruína é um azul-acinzentado fosco (menos saturado, quase a mesma
# luz) e a coroinha é uma estrela pequena da cor da casca, com só o buraquinho do meio escuro.

import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comum as c

import math
import random

import bpy
import numpy as np
from mathutils import Quaternion, Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import closest_point_on_tri, intersect_ray_tri

PASTA = c.SAIDA + "/Mirtilo"
MATERIAL = "Rasteira_Mirtilo"
TEX = 512
CIMA = Vector((0.0, 0.0, 1.0))

# os dois tamanhos (a semente fixa: o arbusto sai igual a cada vez que o módulo roda)
# caules: os principais; ramos: os do nível 1 (cada um vai até um ponto da casca do arbusto); raminhos: o sorteio de
# quantos saem de cada ramo; folha: o comprimento (m); frutos: quantos (16 ou 17 triângulos cada)
TAMANHOS = {
    "A": dict(altura=0.60, largura=0.68, caules=9, ramos=40, raminhos=(2, 3, 3, 4), folha=(0.046, 0.050),
              folhas=740, frutos=117, semente=11),
    "B": dict(altura=0.45, largura=0.50, caules=7, ramos=28, raminhos=(3, 3, 4), folha=(0.040, 0.045),
              folhas=660, frutos=76, semente=23),
}
TETO_ARBUSTO = 4000     # triângulos dos caules + folhas
TETO_FRUTOS = 2000      # triângulos dos frutos
LADOS_FRUTO = 5         # as voltas do fruto: 5 lados dão 20 triângulos no corpo (as duas voltas desencontradas e as
                        # normais de esfera o deixam redondo); assim cabem ~115 frutos no teto
TRIS_FRUTO = 4 * LADOS_FRUTO + 1      # o corpo e 1 do cabinho: a conta pelo pior caso
FRUTO_PARA_FORA = 0.7   # quanto os frutos do cacho se puxam para o lado de fora da ráquis (0: em volta dela por igual)
NORMAL_PARA_LUZ = 0.5   # quanto as normais do fruto se puxam para cima e para fora (veja o fruto())
CACHO_ALTO = 0.25       # quanto a escolha do nó do cacho prefere o alto da copa (visto da câmera do jogo de todo lado)

# ---------------------------------------------------------------- o atlas (pixels: x0, y0, x1, y1, a linha 0 embaixo)

FOLHA_VERDE = (0, 256, 256, 512)
FOLHA_VERMELHA = (256, 256, 512, 512)
CASCA = (0, 128, 512, 256)            # x: a idade (0 velho, 1 broto); y: a volta do caule
FRUTO = {"maduro": (0, 0, 128, 128), "verde": (128, 0, 192, 128), "rosado": (192, 0, 256, 128)}
CALICE = {"maduro": (256, 0, 384, 128), "verde": (384, 0, 448, 128), "rosado": (448, 0, 512, 128)}
MARGEM = 4                            # a folga dentro de cada região (o mipmap não puxa a cor do vizinho)

# o fruto maduro (o corpo): a casca azul-escura (base), o pó por cima (pruína), quanto do fruto ela cobre (camada), quanto
# as manchas onde o pó saiu tiram (manchas) e quanto ela enfraquece junto da coroinha (coroa, 0 a 1). Medido na foto da
# câmera do jogo (1920x1080, 60°, a 3,1 m): o azul-pó claro, como o mirtilo-do-mato com a pruína, destaca bem mais da folha
# do que o azul quase preto, que some na sombra da copa (D:/Zombiegame/Trabalho-Claude/vegetacao/scripts/mirtilo_r5/
# cores.py: com o quase preto a luz média dos pixels de fruto ficava em 0,31-0,34, abaixo da folha, 0,35-0,41; com o
# azul-pó, 0,43-0,53). Um azul mais saturado destacava um pouco mais, mas de perto parecia plástico
MADURO = dict(base=(0.10, 0.10, 0.34), pruina=(0.54, 0.60, 0.76), camada=0.9, manchas=0.45, coroa=0.7)

# a folha em coordenadas próprias: x de 0 (pé) a 1 (ponta), y para o lado (em comprimentos); 6 vértices no contorno e
# 4 triângulos em leque a partir do pé: a aresta pé-ponta (0-3) é a nervura, onde a folha dobra em V. Elíptica, com a
# ponta aguda (a folha do mirtilo tem uns 0,6 da largura pelo comprimento), a parte mais larga um pouco abaixo do meio e
# os lados fechando devagar até a ponta: antes o par de baixo, largo já a 20% do comprimento, deixava a folha um losango
# (uma pipa), e com os dois pares na mesma largura ela vira um hexágono
CONTORNO = [(0.0, 0.0), (0.30, 0.30), (0.64, 0.27), (1.0, 0.0), (0.64, -0.27), (0.30, -0.30)]
TRIS_FOLHA = ((0, 1, 2), (0, 2, 3), (0, 3, 4), (0, 4, 5))
LARGURA_UV = 0.32                     # o y da folha vai de -0,32 a 0,32 no atlas


def uv_em(reg, a, b):
    """O UV de um ponto (a, b em 0..1) dentro de uma região do atlas, com a folga."""
    x0, y0, x1, y1 = reg
    return ((x0 + MARGEM + a * (x1 - x0 - 2 * MARGEM)) / TEX, (y0 + MARGEM + b * (y1 - y0 - 2 * MARGEM)) / TEX)


# ---------------------------------------------------------------- a textura (numpy)

def ruido(rng, h, w, cy, cx, oitavas=3):
    """Um ruído suave que repete nas bordas (cy x cx células na primeira oitava), de 0 a 1."""
    tot = np.zeros((h, w), np.float32)
    peso = 0.0
    amp = 1.0
    for _ in range(oitavas):
        g = rng.random((cy, cx)).astype(np.float32)
        y = np.arange(h) * cy / h
        x = np.arange(w) * cx / w
        y0 = np.floor(y).astype(int)
        x0 = np.floor(x).astype(int)
        fy = y - y0
        fx = x - x0
        fy = fy * fy * (3 - 2 * fy)
        fx = fx * fx * (3 - 2 * fx)
        y1 = (y0 + 1) % cy
        x1 = (x0 + 1) % cx
        a = g[y0][:, x0] * (1 - fx) + g[y0][:, x1] * fx
        b = g[y1][:, x0] * (1 - fx) + g[y1][:, x1] * fx
        tot += (a * (1 - fy[:, None]) + b * fy[:, None]) * amp
        peso += amp
        amp *= 0.5
        cy *= 2
        cx *= 2
    return tot / peso


def misturar(a, b, t):
    t = np.clip(t, 0, 1)[..., None]
    return a * (1 - t) + b * t


def regiao(px, reg):
    """A fatia do atlas de uma região e as coordenadas locais (a, b) de 0 a 1 em cada pixel."""
    x0, y0, x1, y1 = reg
    h, w = y1 - y0, x1 - x0
    b, a = np.mgrid[0:h, 0:w].astype(np.float32)
    a = (a + 0.5 - MARGEM) / (w - 2 * MARGEM)
    b = (b + 0.5 - MARGEM) / (h - 2 * MARGEM)
    return px[y0:y1, x0:x1], a, b


def pintar_folha(px, reg, rng, vermelha):
    fatia, a, b = regiao(px, reg)
    h, w = a.shape
    x = np.clip(a, 0, 1)
    y = (np.clip(b, 0, 1) * 2 - 1) * LARGURA_UV
    meia = 0.32 * np.sqrt(np.clip(1 - (2 * x - 1) ** 2, 0.02, 1))
    borda = np.clip(np.abs(y) / meia, 0, 1)            # 0 na nervura, 1 no contorno
    verde = np.array([0.29, 0.40, 0.17], np.float32)
    claro = np.array([0.38, 0.47, 0.20], np.float32)   # o pé da folha, mais novo e amarelado
    cor = misturar(np.broadcast_to(claro, (h, w, 3)), np.broadcast_to(verde, (h, w, 3)), x * 1.6)
    cor = cor * (1.0 - 0.10 * x[..., None])            # a ponta um pouco mais escura
    cor = cor * (1.0 - 0.12 * np.clip((borda - 0.75) / 0.25, 0, 1)[..., None])
    # as nervuras secundárias (claras, fracas) e a principal
    sec = np.abs(((x - np.abs(y) * 1.5) * 8.0) % 1.0 - 0.5)
    cor = misturar(cor, cor * 1.12, (sec < 0.05) * (borda < 0.85) * 0.6)
    nerv = np.abs(y) < (0.007 + 0.006 * (1 - x))
    cor = misturar(cor, np.broadcast_to(np.array([0.46, 0.53, 0.29], np.float32), (h, w, 3)), nerv * 0.8)
    n = ruido(rng, h, w, 6, 6)
    cor = cor * (0.93 + 0.14 * n[..., None])
    if vermelha:
        # o toque avermelhado: mais forte no contorno e na ponta, nunca a folha inteira
        verm = np.array([0.46, 0.20, 0.13], np.float32)
        t = np.clip(0.05 + 0.6 * borda ** 2 + 0.3 * x ** 2 + 0.5 * (n - 0.5), 0, 1) * 0.5
        cor = misturar(cor, np.broadcast_to(verm, (h, w, 3)) * (0.93 + 0.14 * n[..., None]), t)
    fatia[..., :3] = cor


def pintar_casca(px, reg, rng):
    fatia, a, b = regiao(px, reg)
    h, w = a.shape
    x = np.clip(a, 0, 1)
    # da velha para o broto: marrom-acinzentado, marrom-avermelhado, vermelho, verde-avermelhado na ponta
    paradas = [(0.0, (0.30, 0.27, 0.23)), (0.35, (0.33, 0.25, 0.20)), (0.55, (0.40, 0.22, 0.16)),
               (0.85, (0.43, 0.24, 0.16)), (1.0, (0.40, 0.33, 0.18))]
    cor = np.zeros((h, w, 3), np.float32)
    for (x0, c0), (x1, c1) in zip(paradas[:-1], paradas[1:]):
        t = np.clip((x - x0) / (x1 - x0), 0, 1)
        dentro = (x >= x0) & (x <= x1)
        cor[dentro] = (np.array(c0) * (1 - t[..., None]) + np.array(c1) * t[..., None])[dentro]
    n = ruido(rng, h, w, 4, 24)
    cor = cor * (0.86 + 0.28 * n[..., None])
    # a casca velha descasca em manchas cinzentas
    m = ruido(rng, h, w, 8, 32)
    cinza = np.array([0.42, 0.40, 0.37], np.float32)
    cor = misturar(cor, np.broadcast_to(cinza, (h, w, 3)), np.clip((m - 0.62) * 3, 0, 1) * np.clip(1 - x * 2.2, 0, 1) * 0.7)
    fatia[..., :3] = cor


def pintar_fruto(px, reg, rng, tipo):
    """O corpo do fruto: a = a volta (longitude), b = do lado da coroinha (0) ao cabinho (1)."""
    fatia, a, b = regiao(px, reg)
    h, w = a.shape
    v = np.clip(b, 0, 1)
    n1 = ruido(rng, h, w, 6, 4)
    n2 = ruido(rng, h, w, 16, 10, 2)
    if tipo == "maduro":
        # o azul-arroxeado escuro da casca por baixo e a pruína (o pó azulado) por cima, veja MADURO. O fruto precisa
        # de contraste de VALOR com a folha, não só de matiz: com 2 a 3 pixels por fruto na câmera do jogo, o matiz
        # some e só a luz conta. Na 3ª revisão o cinza-lilás tinha a luz da folha; na 4ª o azul-escuro também (a parte
        # iluminada dele ficava na luz da folha da sombra). Agora a pruína cobre quase tudo, num azul-pó bem mais claro
        # que a folha, e o azul-escuro aparece só nas manchas onde o pó saiu (veja o comentário de MADURO)
        base = np.array(MADURO["base"], np.float32)
        pruina = np.array(MADURO["pruina"], np.float32)
        # as manchas sem pó (onde o fruto foi tocado), mais perto da coroinha; o resto coberto pela pruína
        mancha = np.clip((n1 + 0.4 * (n2 - 0.5) - 0.55) * 4.0, 0, 1)
        t = MADURO["camada"] - MADURO["manchas"] * mancha
        t = t * (MADURO["coroa"] + (1 - MADURO["coroa"]) * np.clip(v / 0.3, 0, 1))
        cor = misturar(np.broadcast_to(base, (h, w, 3)), np.broadcast_to(pruina, (h, w, 3)), t)
        # o pó é granulado: um pouco de variação fina na luz
        cor = cor * (0.94 + 0.12 * n2[..., None])
    elif tipo == "verde":
        # o verde do fruto novo é claro e amarelado (mais que a folha), com um pó esbranquiçado
        base = np.array([0.52, 0.60, 0.32], np.float32)
        cor = misturar(np.broadcast_to(base, (h, w, 3)), np.broadcast_to(np.array([0.64, 0.68, 0.54], np.float32), (h, w, 3)),
                       0.25 + 0.3 * (n1 - 0.5))
    else:
        # o rosado: vermelho-arroxeado do lado da coroinha, ainda esverdeado no cabinho (amadurece de baixo para cima)
        base = np.array([0.58, 0.25, 0.33], np.float32)
        cab = np.array([0.52, 0.45, 0.30], np.float32)
        cor = misturar(np.broadcast_to(base, (h, w, 3)), np.broadcast_to(cab, (h, w, 3)), np.clip((v - 0.55) * 2.5, 0, 1) + 0.3 * (n1 - 0.5))
        cor = misturar(cor, np.broadcast_to(np.array([0.50, 0.42, 0.50], np.float32), (h, w, 3)), 0.15 + 0.2 * (n2 - 0.5))
    # a volta da cicatriz do cabinho, um pouco mais escura no alto
    cor = cor * (1.0 - 0.25 * np.clip((v - 0.85) / 0.15, 0, 1))[..., None]
    fatia[..., :3] = cor


def pintar_calice(px, reg, rng, tipo):
    """A coroinha vista de baixo: um disco (raio 0,42 da região) com a estrela de 5 sépalas e o buraquinho no meio."""
    fatia, a, b = regiao(px, reg)
    h, w = a.shape
    dx, dy = a - 0.5, b - 0.5
    r = np.sqrt(dx * dx + dy * dy)
    ang = np.arctan2(dy, dx)
    n = ruido(rng, h, w, 8, 8, 2)
    if tipo == "maduro":
        # (o fundo em volta da coroa com o mesmo pó do corpo, um pouco mais fraco)
        fundo = misturar(np.broadcast_to(np.array(MADURO["base"], np.float32), (h, w, 3)),
                         np.broadcast_to(np.array(MADURO["pruina"], np.float32) * 0.92, (h, w, 3)), 0.45 + 0.35 * n)
        sepala = np.array([0.14, 0.13, 0.24], np.float32)
        poeira = np.array([0.34, 0.36, 0.46], np.float32)
        meio = np.array([0.07, 0.06, 0.08], np.float32)
    elif tipo == "rosado":
        # o lado da coroinha é o que amadurece primeiro: já arroxeado
        fundo = misturar(np.broadcast_to(np.array([0.36, 0.20, 0.28], np.float32), (h, w, 3)),
                         np.broadcast_to(np.array([0.46, 0.36, 0.44], np.float32), (h, w, 3)), 0.2 + 0.3 * n)
        sepala = np.array([0.24, 0.13, 0.15], np.float32)
        poeira = np.array([0.38, 0.30, 0.34], np.float32)
        meio = np.array([0.12, 0.08, 0.08], np.float32)
    else:
        fundo = np.broadcast_to(np.array([0.48, 0.42, 0.30], np.float32), (h, w, 3)).copy()
        sepala = np.array([0.36, 0.30, 0.20], np.float32)
        poeira = np.array([0.44, 0.38, 0.30], np.float32)
        meio = np.array([0.22, 0.17, 0.12], np.float32)
    # 5 sépalas curtas e largas (triângulos) em volta do buraquinho: a coroa do mirtilo
    # (a 6ª revisão: a estrela grande e quase preta parecia um ícone colado no fruto; agora ela é pequena, do raio 0,09
    # ao 0,17, com a cor da casca e um pouco de pó, e só o buraquinho do meio fica quase preto)
    estrela = 0.09 + 0.08 * ((0.5 + 0.5 * np.cos(5 * ang)) ** 1.3)
    dentro = np.clip((estrela - r) / 0.025, 0, 1)
    cor = misturar(fundo, np.broadcast_to(sepala, (h, w, 3)), dentro * 0.85)
    # as pontas das sépalas pegam um pouco de pó
    cor = misturar(cor, np.broadcast_to(poeira, (h, w, 3)), dentro * np.clip((r - 0.06) / 0.08, 0, 1) * 0.5)
    cor = misturar(cor, np.broadcast_to(meio, (h, w, 3)), np.clip((0.035 - r) / 0.02, 0, 1))
    fatia[..., :3] = cor


def gravar_png_sem_alfa(px, caminho):
    """Como o c.gravar_png, mas o PNG sai RGB (sem o canal de alfa): a textura é toda opaca, e assim nenhum
    importador (nem o do Blender, nem o da Unity) acha que o material é transparente."""
    h, w = px.shape[:2]
    img = bpy.data.images.new("grava_" + os.path.basename(caminho), w, h, alpha=False)
    img.colorspace_settings.name = "Non-Color"
    q = np.clip(px, 0, 1).copy()
    q[..., 3] = 1.0
    img.pixels[:] = q.ravel()
    img.filepath_raw = caminho
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    return caminho


def gerar_textura(caminho):
    rng = np.random.default_rng(5)
    px = np.zeros((TEX, TEX, 4), np.float32)
    px[..., 3] = 1.0
    pintar_folha(px, FOLHA_VERDE, rng, False)
    pintar_folha(px, FOLHA_VERMELHA, rng, True)
    pintar_casca(px, CASCA, rng)
    for tipo, reg in FRUTO.items():
        pintar_fruto(px, reg, rng, tipo)
    for tipo, reg in CALICE.items():
        pintar_calice(px, reg, rng, tipo)
    px = c.espalhar(px)        # tudo opaco: não muda nada, mas fica igual às outras partes
    return gravar_png_sem_alfa(px, caminho)


# ---------------------------------------------------------------- o esqueleto (os caules como linhas com raio)

class Galho:
    def __init__(self, pontos, raios, s0, nivel, fase, idade, lados=4):
        self.p = pontos
        self.r = raios
        self.nivel = nivel
        self.fase = fase            # o G do caule principal de onde ele sai
        self.idade = idade          # (u no pé, u na ponta) na casca
        self.s0 = s0                # o comprimento do caminho desde a touceira até o pé deste galho
        self.lados = lados          # 4 nos caules; 3 nos ramos, nos raminhos curtos e nas ráquis
        self.ocupado = 0.0          # a fração mais longe onde sai outro galho (ou a ráquis de um cacho): não encurta antes
        self.calcular()

    def encurtar(self, f):
        """Corta o galho na fração f (a ponta vira um cone ali). O que fica antes não muda: as folhas já postas nele
        continuam no lugar."""
        alvo = max(0.0, min(1.0, f)) * self.L
        acc = 0.0
        pts, raios = [self.p[0]], [self.r[0]]
        for i, d in enumerate(self.comp):
            if acc + d >= alvo - 1e-6:
                k = (alvo - acc) / max(d, 1e-6)
                if k > 1e-3:
                    pts.append(self.p[i].lerp(self.p[i + 1], k))
                    raios.append(0.0)
                else:
                    raios[-1] = 0.0
                break
            acc += d
            pts.append(self.p[i + 1])
            raios.append(self.r[i + 1])
        if len(pts) < 2:
            return
        # (a idade da casca na nova ponta: a mesma conta linear do tubo)
        self.idade = (self.idade[0], self.idade[0] + (self.idade[1] - self.idade[0]) * (len(pts) - 1) / (len(self.p) - 1))
        self.p, self.r = pts, raios
        self.calcular()

    def calcular(self):
        """Comprimentos e os referenciais (transporte paralelo: o tubo não torce)."""
        self.seg = [(self.p[i + 1] - self.p[i]) for i in range(len(self.p) - 1)]
        self.comp = [s.length for s in self.seg]
        self.L = sum(self.comp)
        self.s = [self.s0]
        for d in self.comp:
            self.s.append(self.s[-1] + d)
        self.t = []
        for i in range(len(self.p)):
            if i == 0:
                t = self.seg[0]
            elif i == len(self.p) - 1:
                t = self.seg[-1]
            else:
                t = self.seg[i - 1].normalized() + self.seg[i].normalized()
            self.t.append(t.normalized())
        n = self.t[0].cross(Vector((1, 0, 0)) if abs(self.t[0].x) < 0.9 else Vector((0, 1, 0))).normalized()
        self.n = []
        for i, t in enumerate(self.t):
            if i > 0:
                n = (n - t * n.dot(t)).normalized()
            self.n.append(n)
        self.b = [t.cross(n).normalized() for t, n in zip(self.t, self.n)]

    def em(self, f):
        """O ponto a uma fração f do comprimento: posição, direção, raio, caminho e o referencial (n, b)."""
        alvo = max(0.0, min(1.0, f)) * self.L
        acc = 0.0
        for i, d in enumerate(self.comp):
            if acc + d >= alvo or i == len(self.comp) - 1:
                k = (alvo - acc) / max(d, 1e-6)
                p = self.p[i].lerp(self.p[i + 1], k)
                t = self.seg[i].normalized()
                r = self.r[i] + (self.r[i + 1] - self.r[i]) * k
                n = (self.n[i] - t * self.n[i].dot(t)).normalized()
                return p, t, r, self.s0 + acc + d * k, n, t.cross(n).normalized()
            acc += d


def girar(v, eixo, ang):
    return Quaternion(eixo, ang) @ v


def bezier(p0, p1, p2, ts):
    return [p0 * (1 - t) ** 2 + p1 * (2 * t * (1 - t)) + p2 * (t * t) for t in ts]


# a copa: um elipsoide em cima dos caules (o meio a 0,56 da altura, o fundo a 0,12): a folhagem fecha uma bola
# arredondada e a touceira aparece embaixo dela
COPA_MEIO, COPA_RZ = 0.56, 0.44


def copa(cfg, H):
    """O meio da copa, o raio de lado e o de cima."""
    return Vector((0.0, 0.0, COPA_MEIO * H)), cfg["largura"] / 2, COPA_RZ * H


def cupula(cfg, theta, phi, H, k=1.0):
    """Um ponto na casca da copa (k = 1) ou para dentro dela (k < 1, na mesma direção a partir do meio); theta 0 no
    topo, 90° no meio da altura da copa."""
    cc, rx, rz = copa(cfg, H)
    return cc + Vector((rx * math.sin(theta) * math.cos(phi), rx * math.sin(theta) * math.sin(phi), rz * math.cos(theta))) * k


def para_fora(cfg, p):
    """Quanto o ponto está para fora na copa (0 no meio, 1 na casca do elipsoide)."""
    cc, rx, rz = copa(cfg, cfg["altura"])
    return math.sqrt((p.x / rx) ** 2 + (p.y / rx) ** 2 + ((p.z - cc.z) / rz) ** 2)


def zigue(pts, rng, amp):
    """O zigue-zague dos nós (o galho do mirtilo muda um pouco de rumo a cada folha): mexe de lado os pontos do meio."""
    for p in pts[1:-1]:
        p += Vector((rng.uniform(-amp, amp), rng.uniform(-amp, amp), rng.uniform(-amp, amp) * 0.4))
    return pts


def esqueleto(cfg, rng):
    """Uma moita arredondada: os caules saem da touceira em camadas (uns quase em pé, outros abertos, os de baixo
    mais deitados), os ramos crescem curtos até pontos espalhados por igual na casca da copa (um elipsoide em cima da
    touceira, de cima até um pouco abaixo do meio) e os raminhos abrem de lado na casca. Assim a folhagem fecha a bola
    da copa e os caules aparecem embaixo dela."""
    H = cfg["altura"]
    esc = H / 0.65
    galhos = []
    n = cfg["caules"]
    az0 = rng.uniform(0, 2 * math.pi)
    fases = [(i + rng.uniform(0.1, 0.9)) / n for i in range(n)]
    rng.shuffle(fases)
    principais = []
    for i in range(n):
        az = az0 + 2 * math.pi * (i + rng.uniform(-0.3, 0.3)) / n
        # dois em pé, a maioria no meio e uns deitados (a saia); os do meio e de baixo alternam em volta
        camada = 0 if i % 4 == 0 else (1 if i % 2 else 2)
        # a touceira tem uns 15 cm: os caules não saem de um ponto só (de lado parecia um buquê amarrado no pé); os de
        # fora saem mais longe do meio
        raio_pe = (rng.uniform(0.02, 0.04), rng.uniform(0.04, 0.065), rng.uniform(0.055, 0.08))[camada] * esc
        pe = Vector((math.cos(az) * raio_pe, math.sin(az) * raio_pe, -0.016))
        theta = math.radians((rng.uniform(4, 20), rng.uniform(35, 55), rng.uniform(70, 95))[camada])
        # (os em pé vão mais longe: as pontas deles fecham o alto do meio, senão a copa abre em dois lóbulos)
        alvo = cupula(cfg, theta, az + rng.uniform(-0.2, 0.2), H, rng.uniform(0.72, 0.85) if camada == 0 else rng.uniform(0.55, 0.75))
        # sai da touceira (os em pé retos; os do meio e os de baixo já inclinados para fora desde o chão) e abre
        # depois (a curva do caule)
        # (os de baixo saem quase deitados e sobem em arco: a saia; com todos subindo retos a touceira parecia um buquê)
        abre = (rng.uniform(0.18, 0.26), rng.uniform(0.34, 0.45), rng.uniform(0.55, 0.7))[camada]
        sobe = (rng.uniform(0.55, 0.7), rng.uniform(0.45, 0.6), rng.uniform(0.3, 0.42))[camada]
        meio = Vector((pe.x + (alvo.x - pe.x) * abre, pe.y + (alvo.y - pe.y) * abre, max(alvo.z * sobe, 0.05 * esc)))
        pts = zigue(bezier(pe, meio, alvo, (0.0, 0.35, 0.7, 1.0)), rng, 0.008 * esc)
        r0 = rng.uniform(0.0028, 0.0034) * math.sqrt(esc)     # 6 a 7 mm de grossura no pé: o mirtilo é fino
        principal = Galho(pts, [r0, r0 * 0.7, r0 * 0.42, 0.0], 0.0, 0, fases[i], (0.0, 0.42))
        principal.az = az
        galhos.append(principal)
        principais.append(principal)
    # os ramos (nível 1): um para cada ponto da casca (pelo ângulo de ouro, a área igual), saindo do ponto de caule mais
    # perto: curtos e juntos, não o vaso aberto
    k1 = cfg["ramos"]
    tmin, tmax = math.radians(6), math.radians(140)
    usos = {id(g): 0 for g in principais}
    ramos = []
    for k in range(k1):
        u = (k + 0.5) / k1
        theta = math.acos(math.cos(tmin) - u * (math.cos(tmin) - math.cos(tmax)))
        phi = az0 + k * 2.39996 + rng.uniform(-0.15, 0.15)
        # um em cada quatro vai até dentro da copa (60 a 80% do raio): fecha o anel de furos que se via de cima a uns
        # 60% do raio, entre os ramos que só iam para a casca
        alvo = cupula(cfg, theta, phi, H, rng.uniform(0.82, 0.98) if k % 4 else rng.uniform(0.6, 0.8))
        melhor = None
        for g in principais:
            for f in [0.15 + 0.05 * j for j in range(17)]:
                p, t, r, s, _, _ = g.em(f)
                ida = alvo - p
                if ida.length < 0.05 * esc or p.z > alvo.z + 0.04 * esc:
                    continue
                ang = t.angle(ida)
                if ang > math.radians(85):
                    continue
                nota = ida.length + 0.04 * usos[id(g)] + 0.03 * ang
                if melhor is None or nota < melhor[0]:
                    melhor = (nota, g, f)
        if melhor is None:
            continue
        _, g, f = melhor
        usos[id(g)] += 1
        g.ocupado = max(g.ocupado, f)
        p, t, r, s, _, _ = g.em(f)
        ida = alvo - p
        fora = Vector((ida.x, ida.y, 0.0))
        fora = fora.normalized() if fora.length > 1e-4 else t
        # o arco: sai subindo junto do caule e chega na casca já de lado (o ramo carregado se deita)
        ctrl = p + (fora * 0.55 + t * 0.35 + CIMA * 0.25).normalized() * (0.5 * ida.length)
        pts = zigue(bezier(p, ctrl, alvo, (0.0, 0.5, 1.0)), rng, 0.006 * esc)
        r1 = max(0.0018, min(r * 0.85, 0.0024)) * math.sqrt(esc)   # o ramo do alto do caule não fica um fio
        # (3 lados: com 2 a 4 mm de grossura ninguém vê a diferença, e os triângulos vão para as folhas)
        ramo = Galho(pts, [r1, r1 * 0.55, 0.0], s, 1, g.fase, (0.40, 0.78), lados=3)
        ramo.theta, ramo.phi = theta, phi
        galhos.append(ramo)
        ramos.append(ramo)
    # os raminhos (nível 2): curtos e retos (um cone de 3 triângulos), de lado pela casca; ali ficam folhas e cachos
    for ramo in ramos:
        # (os ramos do alto ganham três raminhos a mais: de cima, sem eles, sobrava um anel de furos a 40-60% do raio)
        extra = 3 if ramo.theta < math.radians(55) else 0
        for j in range(rng.choice(cfg["raminhos"]) + extra):
            f2 = rng.uniform(0.35, 0.85)
            ramo.ocupado = max(ramo.ocupado, f2)
            p2, t2, r2, s2, _, _ = ramo.em(f2)
            lado = 1 if (j + rng.random() > 0.5) else -1
            th = max(0.05, min(2.3, ramo.theta + rng.uniform(-0.2, 0.25)))
            alvo = cupula(cfg, th, ramo.phi + lado * rng.uniform(0.2, 0.5), H, rng.uniform(0.88, 1.03))
            ida = alvo - p2
            comp = max(0.09 * H, min(0.16 * H, ida.length))
            d = (ida.normalized() + t2 * 0.3).normalized()
            d.z = d.z * 0.7 + 0.03            # o raminho fica mais deitado que o ramo: as folhas em leque
            d.normalize()
            rr = max(0.0014, min(r2 * 0.95, 0.0020)) * math.sqrt(esc)
            galhos.append(Galho([p2, p2 + d * comp], [rr, 0.0], s2, 2, ramo.fase, (0.74, 1.0), lados=3))
    # os brotos de baixo: dois raminhos curtos saindo de lado na parte baixa de cada caule (fecham o fundo da copa;
    # abaixo deles a touceira fica à vista)
    for g in principais + principais:
        fb = rng.uniform(0.28, 0.48)
        g.ocupado = max(g.ocupado, fb)
        p, t, r, s, _, _ = g.em(fb)
        fora = Vector((p.x, p.y, 0.0))
        fora = fora.normalized() if fora.length > 1e-3 else Vector((math.cos(g.az), math.sin(g.az), 0.0))
        fora = girar(fora, CIMA, math.radians(rng.uniform(-40, 40)))
        d = (fora + CIMA * rng.uniform(0.3, 0.7)).normalized()
        rr = max(0.0014, min(r * 0.6, 0.0020)) * math.sqrt(esc)
        galhos.append(Galho([p, p + d * rng.uniform(0.10, 0.14) * H], [rr, 0.0], s, 2, g.fase, (0.6, 0.95), lados=3))
    return galhos


# ---------------------------------------------------------------- a malha (listas: vértices, faces, UV por canto, o vento)

class Malha:
    def __init__(self):
        self.v = []         # Vector
        self.f = []         # tuplas de índices
        self.uv = []        # por face, os UV dos cantos
        self.cor = []       # por vértice: o (R, G, B) do vento (o R preenchido no fim, pela altura)
        self.meta = []      # por vértice: ("caule"|"folha"|"fruto", ...)
        self.normal = {}    # normais próprias (só os frutos): índice -> Vector

    def vert(self, p, meta):
        self.v.append(p.copy())
        self.meta.append(meta)
        return len(self.v) - 1

    def face(self, idx, uvs, fora):
        """Uma face com a frente para 'fora' (vira a ordem se precisar)."""
        a, b, cc = (self.v[i] for i in idx[:3])
        normal = (b - a).cross(cc - a)
        if normal.dot(fora) < 0:
            idx = tuple(reversed(idx))
            uvs = tuple(reversed(uvs))
        self.f.append(tuple(idx))
        self.uv.append(tuple(uvs))

    def tris(self):
        return sum(len(f) - 2 for f in self.f)


def tubo(m, g):
    """O caule como um tubo de g.lados lados afinando até a ponta (o último ponto, raio 0, vira um cone). A ponta fina
    fica escondida no par de folhas do fim do galho."""
    if getattr(g, "removido", False):
        return
    lados = g.lados
    aneis = []
    np_ = len(g.p)
    for i in range(np_):
        u = g.idade[0] + (g.idade[1] - g.idade[0]) * i / (np_ - 1)
        # (a altura do eixo vai junto: o R do anel inteiro sai dela, igual ao que o cor_no_galho dá ao fruto preso ali)
        meta = ("caule", g.s[i], g.fase, g.p[i].z)
        if g.r[i] <= 0.0:
            aneis.append(([m.vert(g.p[i], meta)], u))
            continue
        anel = []
        for k in range(lados):
            a = 2 * math.pi * k / lados
            anel.append(m.vert(g.p[i] + (g.n[i] * math.cos(a) + g.b[i] * math.sin(a)) * g.r[i], meta))
        aneis.append((anel, u))
    for i in range(np_ - 1):
        (a0, u0), (a1, u1) = aneis[i], aneis[i + 1]
        for k in range(lados):
            k2 = (k + 1) % lados
            va, vb = k / lados, (k + 1) / lados
            ang = 2 * math.pi * (k + 0.5) / lados
            fora = g.n[i] * math.cos(ang) + g.b[i] * math.sin(ang)
            if len(a1) == 1:
                m.face((a0[k], a0[k2], a1[0]), (uv_em(CASCA, u0, va), uv_em(CASCA, u0, vb), uv_em(CASCA, u1, (va + vb) / 2)), fora)
            else:
                m.face((a0[k], a0[k2], a1[k2], a1[k]),
                       (uv_em(CASCA, u0, va), uv_em(CASCA, u0, vb), uv_em(CASCA, u1, vb), uv_em(CASCA, u1, va)), fora)


def tris_dos_caules(galhos):
    m = Malha()
    for g in galhos:
        tubo(m, g)
    return m.tris()


# ---------------------------------------------------------------- o vento dos caules

def cor_do_caule(z, s, H, s_max):
    """O vento de um ponto de caule: R pela altura (o pé firme, curva 1,5), B de 0 no pé até 0,3 na ponta."""
    return max(0.0, min(1.0, z / H)) ** 1.5, 0.3 * min(1.0, s / s_max) ** 1.2


def cor_no_galho(g, f, H, s_max):
    """A cor do vento num ponto do galho do jeito que o shader vê: a mistura linear das cores dos dois anéis em volta
    (o triângulo do caule anda pela média dos vértices dele). O fruto preso ali leva esta cor e anda junto."""
    alvo = max(0.0, min(1.0, f)) * g.L
    acc = 0.0
    for i, d in enumerate(g.comp):
        if acc + d >= alvo or i == len(g.comp) - 1:
            k = max(0.0, min(1.0, (alvo - acc) / max(d, 1e-6)))
            r0, b0 = cor_do_caule(g.p[i].z, g.s[i], H, s_max)
            r1, b1 = cor_do_caule(g.p[i + 1].z, g.s[i + 1], H, s_max)
            return (r0 + (r1 - r0) * k, g.fase, b0 + (b1 - b0) * k)
        acc += d


# ---------------------------------------------------------------- as folhas

def desenhar_folha(cfg, g, f, j, ponta, phi0, tam, rng, H, s_max):
    """Uma folha presa no galho g na fração f: devolve os 8 pontos do contorno (a dobra em V na nervura), os UV e o
    tremor (B) de cada vértice, ou None se encostaria no chão.
    A face olha para fora da moita e para cima: na lateral as folhas ficam mais de pé e aparecem vistas de lado."""
    p, tg, r, s, n, b = g.em(f)
    lado = tg.cross(CIMA)
    if g.nivel == 0 or lado.length < 0.35:
        # nos caules em pé elas dão a volta (2/5)
        phi = phi0 + j * math.radians(144) + math.radians(rng.uniform(-12, 12))
        perp = n * math.cos(phi) + b * math.sin(phi)
    else:
        # alternadas, uma de cada lado, um pouco para cima ou para baixo
        perp = lado.normalized() * (1 if j % 2 == 0 else -1)
        perp = girar(perp, tg.normalized(), math.radians(rng.uniform(-35, 35)))
    if ponta:
        # a do fim do galho: quase na direção dele (cobre a ponta fina)
        ang = math.radians(rng.uniform(4, 16))
    else:
        ang = math.radians(rng.uniform(35, 65))
    d = tg * math.cos(ang) + perp * math.sin(ang)
    fora = normal_da_copa(cfg, p, H)
    w = rng.uniform(0.5, 0.9)
    # (na borda, toda virada para fora fica de fio para quem olha de lado e vira uma agulha: ela se espalha para
    # qualquer lado; no alto da copa um pouco menos, para fechar a copa vista de cima)
    sol = 0.4 - 0.1 * max(0.0, fora.z) ** 2
    luz = (fora * w + CIMA * (1 - w) + Vector((rng.uniform(-sol, sol), rng.uniform(-sol, sol), rng.uniform(-0.1, 0.1)))).normalized()
    # a folha fica no plano virado para a luz: tira de d o que vai na direção dela, e deixa a ponta cair um pouco
    d2 = d - luz * d.dot(luz)
    if d2.length < 0.25:
        d2 = perp - luz * perp.dot(luz)
    d = d2.normalized()
    d.z -= 0.08
    d.normalize()
    normal = (luz - d * luz.dot(d)).normalized()
    normal = girar(normal, d, math.radians(rng.uniform(-20, 20)))
    lado_f = normal.cross(d).normalized()
    comp = rng.uniform(*tam)
    dobra = rng.uniform(0.15, 0.32)       # a dobra leve em V
    # o pé encostado no caule, do lado para onde a folha vai
    sai = d - tg * d.dot(tg)
    base = p + (sai.normalized() * r * 0.7 if sai.length > 1e-4 else Vector())
    pts = [base + d * (x * comp) + lado_f * (y * comp) + normal * (abs(y) * comp * dobra) for x, y in CONTORNO]
    if min(q.z for q in pts) < 0.008:
        return None
    reg = FOLHA_VERMELHA if rng.random() < 0.12 else FOLHA_VERDE
    uvs = [uv_em(reg, x, (y / LARGURA_UV + 1) / 2) for x, y in CONTORNO]
    # o tremor: o pé da folha com o do caule ali (não descola no vento), subindo até 0,6-1,0 na ponta
    b_caule = cor_do_caule(p.z, s, H, s_max)[1]
    b_ponta = rng.uniform(0.6, 1.0)
    tremor = [b_caule + (b_ponta - b_caule) * x for x, _y in CONTORNO]
    return dict(pts=pts, uvs=uvs, tremor=tremor, fase=g.fase, normal=normal, base=base, comp=comp, ponta=ponta,
                centro=base + d * comp * 0.5)


def bate_em_fruto(fl, frutos, folga=0.002):
    """A folha passa a menos de um raio (mais a folga) do centro de algum fruto?"""
    for fr in frutos:
        cc, r = fr["centro"], fr["raio"]
        if (cc - fl["base"]).length > fl["comp"] + r + 0.005:
            continue
        for a, b, d in TRIS_FOLHA:
            q = closest_point_on_tri(cc, fl["pts"][a], fl["pts"][b], fl["pts"][d])
            if (q - cc).length < r + folga:
                return True
    return False


def normal_da_copa(cfg, p, H):
    """A direção para fora da copa num ponto (a normal do elipsoide que passa por ele)."""
    cc, rx, rz = copa(cfg, H)
    v = Vector((p.x / rx ** 2, p.y / rx ** 2, (p.z - cc.z) / rz ** 2))
    return v.normalized() if v.length > 1e-6 else CIMA.copy()


def raios_de_ver(cfg, fr, H):
    """Os raios por onde o fruto é visto de fora: o da normal da copa e os da câmera do jogo (de 20° a 45° acima,
    de frente para ele e 35° para cada lado). Saem da casca do fruto, não do centro (uma folha encostada de lado não
    conta)."""
    nrm = normal_da_copa(cfg, fr["centro"], H)
    horiz = Vector((nrm.x, nrm.y, 0.0))
    dirs = [nrm]
    if horiz.length > 0.25:
        horiz.normalize()
        for daz, el in ((0, 20), (0, 45), (-35, 28), (35, 28)):
            h = girar(horiz, CIMA, math.radians(daz))
            e = math.radians(el)
            dirs.append((h * math.cos(e) + CIMA * math.sin(e)).normalized())
    else:
        dirs.append(CIMA.copy())
    return [(fr["centro"] + d * fr["raio"] * 1.05, d) for d in dirs]


def tapa_fruto(fl, raios, alcance=0.25):
    """A folha corta algum dos raios por onde um fruto é visto de fora (até 'alcance' metros)?"""
    pts = fl["pts"]
    for orig, d in raios:
        ida = fl["centro"] - orig
        if ida.dot(d) < -fl["comp"] or ida.length > alcance + fl["comp"]:
            continue
        for a, b, cc in TRIS_FOLHA:
            q = intersect_ray_tri(pts[a], pts[b], pts[cc], d, orig, True)
            if q is not None and (q - orig).length < alcance:
                return True
    return False


# as vistas que contam para a moita parecer fechada: a câmera do jogo (terceira pessoa, uns 25° acima) em volta, de
# lado quase rente ao chão e de cima; (azimute, elevação em graus, peso)
# (a de cima e as rentes pesam mais desde a 3ª revisão: de cima sobrava um anel de furos a 60% do raio)
VISTAS = [(az, 25.0, 1.0) for az in range(0, 360, 60)] + [(az + 22.5, 5.0, 1.25) for az in range(0, 360, 45)] + [(0.0, 90.0, 5.0)]
CELULA = 0.008          # o tamanho da célula da grade de cada vista (m)
# os pontos de amostra dentro da folha (por triângulo, em baricêntricas): onde ela cobre o que está atrás
AMOSTRAS = [(a, b, 1 - a - b) for a, b in ((1 / 3, 1 / 3), (0.6, 0.2), (0.2, 0.6), (0.2, 0.2), (0.45, 0.45), (0.1, 0.45),
                                          (0.45, 0.1))]


def celulas_da_folha(fl, base_vistas):
    """As células (índice único por vista) que a folha cobre em cada vista."""
    pts = fl["pts"]
    return celulas_de_pontos([pts[a] * wa + pts[b] * wb + pts[d] * wd for a, b, d in TRIS_FOLHA
                              for wa, wb, wd in AMOSTRAS], base_vistas)


def celulas_de_pontos(pontos, base_vistas):
    """As células (índice único por vista) onde caem estes pontos em cada vista."""
    amostras = np.array([tuple(q) for q in pontos])
    ids = []
    for (e1, e2, peso, deslocar, largura) in base_vistas:
        u = np.floor(amostras @ e1 / CELULA).astype(int) + largura // 2
        v = np.floor(amostras @ e2 / CELULA).astype(int) + largura // 2
        dentro = (u >= 0) & (u < largura) & (v >= 0) & (v < largura)
        ids.append(np.unique(deslocar + v[dentro] * largura + u[dentro]))
    return np.concatenate(ids)


def planejar_folhas(cfg, galhos, total, H, s_max, semente, frutos=(), cortar=False):
    """As folhas nos galhos novos, desde perto da touceira (caules a partir de 0,26, ramos de 0,12, raminhos de 0,05),
    com um par no fim de cada galho (esconde a ponta fina). A moita só parece fechada se pouca folha for gasta atrás de
    outra: sai uma folha candidata a cada ~1,2 cm de galho, e a escolha é gulosa, pela área nova que cada uma cobre nas
    vistas da câmera do jogo (como a planta, que abre as folhas para onde ainda há luz). Pula as que tocariam um fruto,
    as que tapariam um fruto visto de fora e o nó onde o cacho está pendurado; a ráquis do cacho (nível 3) não tem
    folha. O que os frutos já cobrem nas vistas não conta como ganho. Cada candidata tem o seu sorteio: uma pulada não
    muda as outras.
    A folha da ponta, se bater num fruto ou tapar um, tenta outro ângulo, outro lado e um nó um pouco antes; se nenhuma
    servir e 'cortar', o galho é encurtado até logo depois da última folha que ficou nele (nunca antes de onde sai outro
    galho ou um cacho): nenhum galho termina numa agulha nua."""
    import heapq
    zonas = {0: 0.18, 1: 0.12, 2: 0.05}
    tam = cfg["folha"]
    trechos = {}
    for fr in frutos:
        g, f = fr["pega"]
        a, b = trechos.get(id(g), (9.0, -9.0))
        trechos[id(g)] = (min(a, f), max(b, f))
    raios = [r for fr in frutos for r in raios_de_ver(cfg, fr, H)]
    obrigatorias, candidatas = [], []
    sem_ponta = []
    for gi, g in enumerate(galhos):
        if g.nivel not in zonas:
            continue
        f0, fe = zonas[g.nivel], max(zonas[g.nivel] + 0.05, 1.0 - 0.03 / g.L)
        k = max(1, int(g.L * (fe - f0) / 0.012))
        lista = [(f0 + (fe - f0) * (j + 0.5) / k, False) for j in range(k)]
        # a folha do fim (quase na direção do galho, cobre a ponta fina) é obrigatória; a de perto dela é candidata
        lista += [(1.0 - 0.02 / g.L, False), (1.0 - 0.007 / g.L, True)]
        phi0 = random.Random(semente + gi * 7919).uniform(0, 2 * math.pi)
        tr = trechos.get(id(g))
        for j, (f, ponta) in enumerate(lista):
            if ponta:
                # a da ponta: a primeira que servir (o mesmo sorteio de antes na primeira tentativa)
                # (as 12 primeiras quase na direção do galho; as 12 outras abertas de lado, como as do meio)
                for tent in range(24):
                    rng = random.Random(semente + gi * 7919 + (j + 1) * 104729 + tent * 15485863)
                    fp = 1.0 - (0.007, 0.004, 0.0055)[(tent // 4) % 3] / g.L
                    fl = desenhar_folha(cfg, g, fp, j + tent, tent < 12, phi0 + tent * 1.3, tam, rng, H, s_max)
                    if fl is not None and not (frutos and (bate_em_fruto(fl, frutos) or tapa_fruto(fl, raios))):
                        fl["galho"], fl["s"] = gi, fp * g.L
                        obrigatorias.append(fl)
                        break
                else:
                    sem_ponta.append(gi)
                continue
            rng = random.Random(semente + gi * 7919 + (j + 1) * 104729)
            f += rng.uniform(-0.3, 0.3) * (fe - f0) / k
            if tr and tr[0] - 0.008 / g.L <= f <= tr[1] + 0.008 / g.L:
                continue
            fl = desenhar_folha(cfg, g, f, j, ponta, phi0, tam, rng, H, s_max)
            if fl is None or (frutos and (bate_em_fruto(fl, frutos) or tapa_fruto(fl, raios))):
                continue
            fl["galho"], fl["s"] = gi, f * g.L
            candidatas.append(fl)
    # as grades das vistas (ortográficas, centradas no meio do arbusto)
    meio = Vector((0.0, 0.0, H * 0.45))
    largura = int(math.ceil(1.1 * max(cfg["largura"], H) / CELULA)) + 2
    base_vistas = []
    pesos = []
    for n_vista, (az, el, peso) in enumerate(VISTAS):
        az, el = math.radians(az), math.radians(el)
        olho = Vector((math.cos(el) * math.cos(az), math.cos(el) * math.sin(az), math.sin(el)))
        e1 = olho.cross(CIMA) if el < math.radians(80) else Vector((1.0, 0.0, 0.0))
        e1.normalize()
        e2 = e1.cross(olho).normalized() if el < math.radians(80) else Vector((0.0, 1.0, 0.0))
        base_vistas.append((np.array(e1), np.array(e2), peso, n_vista * largura * largura, largura))
        pesos.append(np.full(largura * largura, peso, np.float32))
    # (a grade fica centrada no meio do arbusto: desloca as amostras para lá)
    for fl in obrigatorias + candidatas:
        fl["pts_grade"] = [q - meio for q in fl["pts"]]
    peso_celula = np.concatenate(pesos)
    coberta = np.zeros(peso_celula.size, bool)

    def celulas(fl):
        return celulas_da_folha(dict(pts=fl["pts_grade"]), base_vistas)

    escolhidas = list(obrigatorias)
    for fl in obrigatorias:
        coberta[celulas(fl)] = True
    # os frutos já tapam o que está atrás deles: uma folha ali não ganha nada (e não vai para a frente do cacho)
    for fr in frutos:
        cc, r = fr["centro"] - meio, fr["raio"]
        amostras = [cc] + [cc + Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e))) * r * 0.8
                           for a in (0.0, 1.57, 3.14, 4.71) for e in (-0.6, 0.0, 0.6)] + [cc + Vector((0, 0, r * 0.8)),
                                                                                         cc - Vector((0, 0, r * 0.8))]
        coberta[celulas_de_pontos(amostras, base_vistas)] = True
    ids = [celulas(fl) for fl in candidatas]
    # a gulosa preguiçosa: o ganho de uma folha só cai quando outras são escolhidas, então basta reavaliar a do topo
    fila = [(-float(peso_celula[i].sum()), n) for n, i in enumerate(ids)]
    heapq.heapify(fila)
    perto = {}               # por galho: os comprimentos já ocupados (duas folhas não saem do mesmo nó)
    for fl in escolhidas:
        perto.setdefault(fl["galho"], []).append(fl["s"])
    # (as pontas que ficaram sem folha guardam lugar para a folha da ponta nova, depois do corte)
    while fila and len(escolhidas) < total - (len(sem_ponta) if cortar else 0):
        _neg, n = heapq.heappop(fila)
        fl = candidatas[n]
        if any(abs(fl["s"] - s) < 0.008 for s in perto.get(fl["galho"], ())):
            continue
        i = ids[n]
        ganho = float(peso_celula[i][~coberta[i]].sum())
        if fila and ganho < -fila[0][0] - 1e-6:
            heapq.heappush(fila, (-ganho, n))
            continue
        escolhidas.append(fl)
        coberta[i] = True
        perto.setdefault(fl["galho"], []).append(fl["s"])
    # os galhos sem a folha da ponta: encurtados até logo depois da última folha (ou de onde sai o último filho)
    cortes = 0
    if cortar:
        for gi in sem_ponta:
            g = galhos[gi]
            ultima = max((fl["s"] for fl in escolhidas if fl["galho"] == gi), default=0.0) / g.L
            if ultima <= 0.0 and g.ocupado <= 0.0 and g.nivel == 2:
                # um raminho sem folha nenhuma e sem cacho: não sai
                g.removido = True
                cortes += 1
                continue
            fim = max(ultima + 0.004 / g.L, g.ocupado + 0.002 / g.L)
            if fim < 0.97:
                g.encurtar(fim)
                g.cortado = True
                cortes += 1
            if fim > ultima + 0.006 / g.L:
                # o corte parou num filho ou no nó de um cacho, longe da última folha: uma folha nova na ponta nova
                for tent in range(24):
                    rng = random.Random(semente + gi * 7919 + 77 + tent * 15485863)
                    fp = 1.0 - (0.005, 0.009)[tent % 2] / g.L
                    fl = desenhar_folha(cfg, g, fp, tent, tent < 12, tent * 1.3, tam, rng, H, s_max)
                    if fl is not None and not (bate_em_fruto(fl, frutos) or tapa_fruto(fl, raios)):
                        fl["galho"], fl["s"] = gi, fp * g.L
                        escolhidas.append(fl)
                        break
    planejar_folhas.sem_ponta = (len(sem_ponta), cortes)
    return escolhidas


def por_folhas(m, folhas):
    """As folhas planejadas na malha: 6 vértices e 4 triângulos cada, opacas."""
    for fl in folhas:
        idx = [m.vert(q, ("folha", tb, fl["fase"])) for q, tb in zip(fl["pts"], fl["tremor"])]
        for tri in TRIS_FOLHA:
            m.face(tuple(idx[i] for i in tri), tuple(fl["uvs"][i] for i in tri), fl["normal"])


# ---------------------------------------------------------------- os frutos

def dist_segmento(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-12)))
    return (a + ab * t - p).length, t


def longe_dos_caules(centro, raio, galhos, proprio, pega=None):
    """O fruto não atravessa nenhum caule. Na ráquis dele mesmo (proprio) a conta é mais folgada (o fruto pende dela
    pelo cabinho curto); no galho de onde o cacho sai, perto do nó, também."""
    for g in galhos:
        for i in range(len(g.p) - 1):
            d, t = dist_segmento(centro, g.p[i], g.p[i + 1])
            rg = g.r[i] + (g.r[i + 1] - g.r[i]) * t
            minimo = (0.75 * raio + rg) if g is proprio else (raio + rg + 0.0005)
            if d < minimo:
                return False
    return True


def montar_cacho(cfg, g, f, n, tipos, galhos, H, s_max, rng):
    """Um cacho de n frutos (o racemo do mirtilo): uma ráquis fina (2 a 4 cm) sai do galho g na fração f, pende para
    fora da copa e um pouco para baixo, e os frutos ficam presos nela em espiral (o ângulo de ouro), cada um num cabinho
    curto, caídos para baixo dela (o cacho fica um punhado, não uma coluna). O último fica na ponta. Devolve
    (frutos, ráquis) ou None se algum fruto bateria num caule ou no chão."""
    p, t, r, s, _, _ = g.em(f)
    nrm = normal_da_copa(cfg, p, H)
    horiz = Vector((nrm.x, nrm.y, 0.0))
    horiz = horiz.normalized() if horiz.length > 0.2 else Vector((t.x, t.y, 0.0)).normalized()
    baixo = Vector((0.0, 0.0, -1.0))
    # (menos para fora que antes: os cachos de borda ficavam soltos fora do contorno, presos só pela ráquis nua)
    desce = (horiz * rng.uniform(0.45, 0.7) + baixo * rng.uniform(0.5, 0.75) + nrm * 0.15).normalized()
    comp = 0.010 + 0.0028 * n      # (os frutos abrem de lado em volta dela: o cacho é um punhado, não uma coluna)
    fim = p + desce * comp + baixo * comp * 0.25
    # (um cone reto de 3 triângulos: com 1 a 4 cm, coberto de frutos, a curva dela não aparece, e os triângulos
    # poupados vão para as folhas)
    raque = Galho([p, fim], [0.0011, 0.0], s, 3, g.fase, (0.82, 0.97), lados=3)
    # (o raio de 5,3 a 5,5 mm: o fruto tem só 4 lados, e o vão maior medido nos vértices é 1,8 raio, 9,5 a 10 mm nos
    # maduros; os verdes e rosados, menores, 8 a 9 mm)
    r_base = rng.uniform(0.0053, 0.0055)
    raios = [r_base * (rng.uniform(0.99, 1.0) if tp == "maduro" else rng.uniform(0.85, 0.90)) for tp in tipos]
    lugares = []
    giro0 = rng.uniform(0, 2 * math.pi)
    for i in range(n):
        ponta = i == n - 1
        fi = 0.97 if ponta else 0.22 + 0.68 * i / max(1, n - 2)
        q, tq, _rq, _sq, nq, bq = raque.em(fi)
        if ponta:
            d = (tq + baixo * 0.6).normalized()
        else:
            a = giro0 + i * 2.39996
            # (puxados para o lado de fora da ráquis: o cacho abre em leque virado para quem olha a moita, em vez de
            # esconder metade dos frutos atrás da própria ráquis e dos outros frutos)
            d = ((nq * math.cos(a) + bq * math.sin(a)) * 1.0 + horiz * FRUTO_PARA_FORA + baixo * 0.45).normalized()
        lugares.append([q + d * (raios[i] + 0.0012), fi, q])
    # afasta os que ficaram perto demais (descem e se abrem, como as uvas de um cacho cheio)
    for _ in range(30):
        mexeu = False
        for i in range(n):
            for k in range(i + 1, n):
                v = lugares[k][0] - lugares[i][0]
                dist = v.length
                minimo = 0.96 * (raios[i] + raios[k]) * 1.02
                if dist < minimo:
                    v = v / dist if dist > 1e-6 else Vector((1, 0, 0))
                    empurra = (minimo - dist) / 2 + 1e-4
                    lugares[k][0] = lugares[k][0] + (v + baixo * 0.2).normalized() * empurra
                    lugares[i][0] = lugares[i][0] - (v - baixo * 0.2).normalized() * empurra
                    mexeu = True
        if not mexeu:
            break
    # (o meio do cacho não passa da casca da copa: na 4ª revisão uns cachos de borda ficavam soltos fora do contorno,
    # presos só pela ráquis)
    if para_fora(cfg, sum((lg[0] for lg in lugares), Vector()) / n) > 0.97:
        return None
    frutos = []
    for (centro, fi, q), tipo, raio in zip(lugares, tipos, raios):
        if centro.z - raio < 0.02 or para_fora(cfg, centro) > 1.06 or not longe_dos_caules(centro, raio, galhos, raque):
            return None
        # o eixo aponta para o nó na ráquis (o cabinho), um pouco torto: a coroinha aparece de lado e para fora
        eixo = (q - centro).normalized()
        eixo = girar(eixo, Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized(), math.radians(rng.uniform(-20, 20)))
        frutos.append(dict(centro=centro, eixo=eixo, raio=raio, tipo=tipo, preso=q, galho=raque, f=fi, pega=(g, f), fora=nrm,
                           cor=cor_no_galho(raque, fi, H, s_max)))
    return frutos, raque


def planejar_frutos(cfg, galhos, total, H, s_max, rng):
    """Os cachos de 4 a 10 frutos pendurados na parte de fora da copa, da metade de cima e dos lados (o que a câmera
    em terceira pessoa vê): os nós de pega ficam nos ramos e raminhos, perto da casca do arbusto, e cada cacho vai no
    nó mais longe dos já postos. Devolve os frutos e as ráquis (que entram no arbusto)."""
    pegas = []
    for g in galhos:
        if g.nivel not in (1, 2):
            continue
        for f in (0.45, 0.6, 0.75, 0.88):
            p = g.em(f)[0]
            pf = para_fora(cfg, p)
            if p.z > 0.48 * H and 0.80 < pf < 1.08:
                pegas.append((g, f, p, pf))
    # os tamanhos dos cachos (4 a 10, somando o total) e os não maduros (12%: metade verde, metade rosada), sorteados
    # antes, para a conta sair exata
    tamanhos = []
    resto = total
    while resto > 0:
        # (os cachos cheios, de 8 a 10, leem a 3-4 m; só o último pode sair menor)
        k = resto if resto <= 10 else rng.choice((8, 8, 9, 9, 10, 10)) if resto - 10 >= 4 else resto - 4
        tamanhos.append(k)
        resto -= k
    n_verdes = round(total * 0.12)
    tipos = ["verde"] * (n_verdes // 2) + ["rosado"] * (n_verdes - n_verdes // 2)
    tipos += ["maduro"] * (total - len(tipos))
    rng.shuffle(tipos)
    frutos, raques, postos = [], [], []
    usados = set()
    for cacho_n, n in enumerate(tamanhos):
        def nota(pg):
            g, f, p, pf = pg
            longe = min(((p - q).length for q in postos), default=1.0)
            # (espalhados, para fora e no alto: a câmera do jogo, a ~25° acima, vê a metade de cima e os lados)
            return longe + 0.06 * min(pf, 1.0) + CACHO_ALTO * p.z / H + rng.uniform(0, 0.01)
        livres = [pg for pg in pegas if id(pg[0]) not in usados]
        for g, f, p, pf in sorted(livres, key=nota, reverse=True)[:60]:
            feito = montar_cacho(cfg, g, f, n, tipos[len(frutos):len(frutos) + n], galhos + raques, H, s_max, rng)
            if feito is None:
                continue
            cacho, raque = feito
            if all((a["centro"] - b["centro"]).length > 1.05 * (a["raio"] + b["raio"]) for a in cacho for b in frutos):
                break
        else:
            continue
        usados.add(id(g))
        g.ocupado = max(g.ocupado, f)
        raques.append(raque)
        postos.append(sum((fr["centro"] for fr in cacho), Vector()) / len(cacho))
        for fr in cacho:
            fr["cacho"] = cacho_n
        frutos += cacho
    return frutos, raques


def fruto(m, fr):
    """Um fruto de 4 × LADOS_FRUTO triângulos (mais 1 do cabinho até a ráquis, quando ele não encosta nela): o corpo achatado com
    o alto (a cicatriz do cabinho), duas voltas de LADOS_FRUTO desencontradas e o fundo um pouco afundado, onde fica a coroinha
    (o disco com a estrela)."""
    centro, eixo, raio, tipo, preso = fr["centro"], fr["eixo"], fr["raio"], fr["tipo"], fr["preso"]
    e1 = eixo.cross(Vector((1, 0, 0)) if abs(eixo.x) < 0.9 else Vector((0, 1, 0))).normalized()
    e2 = eixo.cross(e1).normalized()
    ach = 0.86         # o mirtilo é mais largo que alto
    meta = ("fruto", fr["cor"])

    def ponto(polar, az, k=1.0):
        return centro + (eixo * (math.cos(polar) * ach * k) + (e1 * math.cos(az) + e2 * math.sin(az)) * math.sin(polar)) * raio

    topo = m.vert(ponto(0.0, 0.0), meta)
    N = LADOS_FRUTO
    a1 = [m.vert(ponto(math.radians(56), 2 * math.pi * j / N), meta) for j in range(N)]
    a2 = [m.vert(ponto(math.radians(116), 2 * math.pi * (j + 0.5) / N), meta) for j in range(N)]
    fundo = m.vert(ponto(math.pi, 0.0, 0.72), meta)       # a coroa do mirtilo fica um pouco afundada
    # o diâmetro de verdade (o maior vão entre os vértices do corpo): o polígono fica dentro da esfera do raio
    corpo = [m.v[i] for i in [topo] + a1 + a2 + [fundo]]
    fr["diam"] = max((a - b).length for a in corpo for b in corpo)
    # as normais saem do centro (como numa esfera): com só 10 vértices, a luz deixa o fruto redondo, não facetado.
    # Puxadas um pouco para cima e para fora da copa (NORMAL_PARA_LUZ): a 3-4 m o fruto tem 2 a 3 pixels, e com a
    # metade de baixo na sombra ele virava um ponto escuro, da luz da folha; assim ele inteiro pega a luz do céu
    luz = (CIMA + fr["fora"]).normalized() * NORMAL_PARA_LUZ
    for i in [topo] + a1 + a2:
        m.normal[i] = ((m.v[i] - centro).normalized() + luz).normalized()
    m.normal[fundo] = (-eixo + luz).normalized()
    reg = FRUTO[tipo]
    cal = CALICE[tipo]
    U = 1 + 0.5 / N      # a volta vai de 0 a 1 + meio passo (o anel de baixo é deslocado): cabe na região

    def uv(u, v):
        return uv_em(reg, u / U, v)

    def uvc(j):
        # a coroinha: o anel de baixo vai na borda do disco do cálice, o fundo no meio (a estrela fica no terço de baixo)
        a = 2 * math.pi * (j + 0.5) / N
        return uv_em(cal, 0.5 + 0.46 * math.cos(a), 0.5 + 0.46 * math.sin(a))

    for j in range(N):
        j2 = (j + 1) % N
        m.face((topo, a1[j], a1[j2]), (uv((j + 0.5) / N, 0.96), uv(j / N, 0.68), uv((j + 1) / N, 0.68)),
               ponto(math.radians(40), 2 * math.pi * (j + 0.5) / N) - centro)
        m.face((a1[j], a2[j], a1[j2]), (uv(j / N, 0.68), uv((j + 0.5) / N, 0.3), uv((j + 1) / N, 0.68)),
               ponto(math.radians(85), 2 * math.pi * (j + 0.4) / N) - centro)
        m.face((a1[j2], a2[j], a2[j2]), (uv((j + 1) / N, 0.68), uv((j + 0.5) / N, 0.3), uv((j + 1.5) / N, 0.3)),
               ponto(math.radians(95), 2 * math.pi * (j + 1.0) / N) - centro)
        m.face((fundo, a2[j], a2[j2]), (uv_em(cal, 0.5, 0.5), uvc(j), uvc(j2)), -eixo)
    # o cabinho: uma tira fina do alto do fruto até dentro da ráquis (só falta se o fruto encostar nela); o shader
    # desenha os dois lados
    base = m.v[topo] - eixo * raio * 0.15
    ida = preso - base
    if ida.length < 0.0025:
        return 4 * N
    w = ida.normalized()
    u1 = w.cross(Vector((1, 0, 0)) if abs(w.x) < 0.9 else Vector((0, 1, 0))).normalized()
    u2 = w.cross(u1).normalized()
    rc = 0.0007
    idx = (m.vert(base + u1 * rc, meta), m.vert(base - u1 * rc, meta), m.vert(preso, meta))
    for i in idx:
        m.normal[i] = u2
    m.face(idx, (uv_em(CASCA, 0.86, 0.3), uv_em(CASCA, 0.86, 0.7), uv_em(CASCA, 0.95, 0.5)), u2)
    return 4 * N + 1


# ---------------------------------------------------------------- um tamanho

def criar_objeto(nome, m):
    me = bpy.data.meshes.new(nome)
    me.from_pydata([tuple(v) for v in m.v], [], m.f)
    me.update()
    uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for k, li in enumerate(poly.loop_indices):
            uv.data[li].uv = m.uv[poly.index][k]
    me.shade_smooth()
    if m.normal:
        me.normals_split_custom_set_from_vertices([tuple(m.normal.get(i, v.normal)) for i, v in enumerate(me.vertices)])
    o = bpy.data.objects.new(nome, me)
    bpy.context.scene.collection.objects.link(o)
    cores = m.cor
    c.cor_do_vento(o, lambda _p, i: cores[i])
    return o


def montar(letra, cfg, mat):
    rng = random.Random(cfg["semente"])
    H = cfg["altura"]
    galhos = esqueleto(cfg, rng)
    n_tri = len(TRIS_FOLHA)
    # 1) as folhas no ensaio, só para medir o arbusto inteiro e acertar a altura e a largura (algumas vezes: a folha
    #    não cresce com a escala, então cada passada corrige o resto da anterior). As ráquis dos cachos ainda não
    #    existem: o ensaio deixa uma folga para elas no teto
    n_ensaio = min(cfg["folhas"], (TETO_ARBUSTO - tris_dos_caules(galhos) - 150) // n_tri)
    for _ in range(4):
        s_max = max(g.s[-1] for g in galhos)
        ensaio = planejar_folhas(cfg, galhos, n_ensaio, H, s_max, cfg["semente"] + 1)
        pts = [q for fl in ensaio for q in fl["pts"]] + [p for g in galhos for p in g.p]
        zmax = max(p.z for p in pts)
        larg = ((max(p.x for p in pts) - min(p.x for p in pts)) + (max(p.y for p in pts) - min(p.y for p in pts))) / 2
        ez, exy = H / zmax, cfg["largura"] / larg
        for g in galhos:
            for p in g.p:
                p.x *= exy
                p.y *= exy
                if p.z > 0:
                    p.z *= ez
            g.calcular()
    # (o s_max fica fixo daqui em diante: a cor do fruto e a do caule onde ele está preso saem da mesma conta)
    s_max = max(g.s[-1] for g in galhos)
    # 2) os frutos primeiro (as folhas desviam deles); as ráquis entram no arbusto
    frutos, raques = planejar_frutos(cfg, galhos, min(cfg["frutos"], TETO_FRUTOS // TRIS_FRUTO), H, s_max,
                                     random.Random(cfg["semente"] + 2))
    galhos = galhos + raques
    # 3) quantas folhas cabem no teto, e as folhas
    tris_caules = tris_dos_caules(galhos)
    n_folhas = min(cfg["folhas"], (TETO_ARBUSTO - tris_caules) // n_tri)
    folhas = planejar_folhas(cfg, galhos, n_folhas, H, s_max, cfg["semente"] + 1, frutos, cortar=True)
    sem_ponta, cortes = planejar_folhas.sem_ponta
    m = Malha()
    for g in galhos:
        tubo(m, g)
    por_folhas(m, folhas)
    # o vento: R pela altura (o pé firme, curva 1,5), G do caule, B 0 no pé até 0,3 na ponta (folhas: o do caule no
    # pé, 0,6 a 1 na ponta)
    for p, meta in zip(m.v, m.meta):
        rr = max(0.0, min(1.0, p.z / H)) ** 1.5
        if meta[0] == "caule":
            rc, bc = cor_do_caule(meta[3], meta[1], H, s_max)
            m.cor.append((rc, meta[2], bc))
        else:
            m.cor.append((rr, meta[2], meta[1]))
    arbusto = criar_objeto("Mirtilo_" + letra, m)
    # 4) os frutos (cada vértice com a cor do ponto da ráquis onde ele está preso)
    mf = Malha()
    tris_cada = [fruto(mf, fr) for fr in frutos]
    mf.cor = [meta[1] for meta in mf.meta]
    obj_frutos = criar_objeto("Mirtilo_" + letra + "_Frutos", mf)
    for o in (arbusto, obj_frutos):
        c.por_material(o, mat)
    cachos = {}
    for fr in frutos:
        cachos[fr["cacho"]] = cachos.get(fr["cacho"], 0) + 1
    info = {
        "caules": sum(1 for g in galhos if g.nivel == 0),
        "ramos": sum(1 for g in galhos if g.nivel == 1),
        "raminhos": sum(1 for g in galhos if g.nivel == 2),
        "raques": len(raques),
        "tris_caules": tris_caules,
        "tris_folhas": len(folhas) * n_tri,
        "tris_arbusto": m.tris(),
        "folhas": len(folhas),
        "folha_cm": [round(min(fl["comp"] for fl in folhas) * 100, 1), round(max(fl["comp"] for fl in folhas) * 100, 1)],
        "frutos": len(frutos),
        "cachos": len(cachos),
        "frutos_por_cacho": sorted(cachos.values()),
        # (o diâmetro medido nos vértices, não 2 x o raio: o fruto de 4 lados fica dentro da esfera)
        "fruto_mm_medido_min_med_max": [round(min(fr["diam"] for fr in frutos) * 1000, 2),
                                        round(sorted(fr["diam"] for fr in frutos)[len(frutos) // 2] * 1000, 2),
                                        round(max(fr["diam"] for fr in frutos) * 1000, 2)],
        "fruto_maduro_mm_medido_min": round(min(fr["diam"] for fr in frutos if fr["tipo"] == "maduro") * 1000, 2),
        "frutos_verdes": sum(1 for fr in frutos if fr["tipo"] == "verde"),
        "frutos_rosados": sum(1 for fr in frutos if fr["tipo"] == "rosado"),
        "fruto_para_fora_min": round(min(para_fora(cfg, fr["centro"]) for fr in frutos), 2),
        "fruto_altura_rel_min": round(min(fr["centro"].z for fr in frutos) / H, 2),
        "tris_frutos": sum(tris_cada),
        "pontas_sem_folha_e_encurtadas": [sem_ponta, cortes],
        "ponta_mais_longe_de_folha_mm": round(ponta_mais_longe(galhos, folhas) * 1000, 1),
    }
    print("MIRTILO", letra, info)
    return arbusto, obj_frutos, frutos, info


def ponta_mais_longe(galhos, folhas):
    """A maior distância entre a ponta de um galho (caule, ramo ou raminho) e o vértice de folha mais perto."""
    from mathutils.kdtree import KDTree
    kd = KDTree(len(folhas) * len(CONTORNO))
    k = 0
    for fl in folhas:
        for q in fl["pts"]:
            kd.insert(q, k)
            k += 1
    kd.balance()
    longe = sorted(((kd.find(g.p[-1])[2], g.nivel, round(g.L, 3), getattr(g, "cortado", False)) for g in galhos
                    if g.nivel in (0, 1, 2) and not getattr(g, "removido", False)), reverse=True)
    print("MIRTILO pontas mais longe (m, nível, comprimento, cortado):", [(round(a, 4), b, cc, d) for a, b, cc, d in longe[:8]])
    return longe[0][0]


# ---------------------------------------------------------------- tudo

def so_mostrar(visiveis):
    for o in bpy.context.scene.objects:
        if o.type == "MESH":
            o.hide_render = o not in visiveis


def cacho_para_a_foto(arbusto, frutos, d, ang):
    """O cacho que a câmera da foto de perto vê melhor: ela fica à frente e à direita dele (como no c.previa) ou, com a
    distância negativa, do lado oposto; conta os frutos que um raio da câmera alcança sem passar por folha, caule ou
    outro fruto do cacho, prefere o cacho visto inteiro e com a folhagem atrás (o raio que passa pelo fruto bate na
    moita logo depois), não o que fica contra o chão. Devolve (nota, meio, vistos, frutos, sinal da distância)."""
    bvh = BVHTree.FromObject(arbusto, bpy.context.evaluated_depsgraph_get())
    grupos = {}
    for fr in frutos:
        grupos.setdefault(fr["cacho"], []).append(fr)
    melhor = None
    for lista, sinal in [(lista, sinal) for lista in grupos.values() for sinal in (1, -1)]:
        meio = sum((fr["centro"] for fr in lista), Vector()) / len(lista)
        cam = meio + Vector((sinal * d * 0.55, -sinal * d * math.cos(ang), d * math.sin(ang)))
        vistos = 0
        fundo = 0
        for fr in lista:
            ida = fr["centro"] - cam
            hit = bvh.ray_cast(cam, ida.normalized(), ida.length - fr["raio"])
            if hit[0] is not None:
                continue
            fundo += bvh.ray_cast(fr["centro"] + ida.normalized() * fr["raio"] * 1.5, ida.normalized(), 0.25)[0] is not None
            # um fruto do próprio cacho na frente também esconde (o cacho visto de ponta vira um fruto só)
            dirc = ida.normalized()
            tapado = False
            for outro in lista:
                if outro is fr:
                    continue
                v = outro["centro"] - cam
                t = v.dot(dirc)
                if 0 < t < ida.length and (v - dirc * t).length < 1.1 * outro["raio"]:
                    tapado = True
                    break
            vistos += not tapado
        # o mais visto (e inteiro); no empate, o com mais folha atrás
        nota = vistos + 3.0 * vistos / len(lista) + 0.4 * fundo
        if melhor is None or nota > melhor[0]:
            melhor = (nota, meio, vistos, len(lista), sinal)
    return melhor


def bvh_de(objs):
    """Uma BVH só com os triângulos destes objetos (nas coordenadas do mundo)."""
    vs, fs = [], []
    for o in objs:
        base = len(vs)
        vs += [o.matrix_world @ v.co for v in o.data.vertices]
        fs += [tuple(base + i for i in p.vertices) for p in o.data.polygons]
    return BVHTree.FromPolygons(vs, fs)


def grade_de_raios(objs, az, el, passo=0.003):
    """Raios paralelos olhando de (az, el) graus, numa grade de 'passo' m: a grade de acertos (o mesmo critério do
    revisor, sem depender da luz da foto)."""
    bvh = bvh_de(objs)
    a, e = math.radians(az), math.radians(el)
    olho = Vector((math.cos(e) * math.cos(a), math.cos(e) * math.sin(a), math.sin(e)))
    e1 = olho.cross(CIMA) if el < 80 else Vector((1.0, 0.0, 0.0))
    e1.normalize()
    e2 = e1.cross(olho).normalized() if el < 80 else Vector((0.0, 1.0, 0.0))
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    meio = sum(pts, Vector()) / len(pts)
    meia = max((p - meio).length for p in pts) + 0.01
    n = int(2 * meia / passo)
    g = np.zeros((n, n), bool)
    for j in range(n):
        for i in range(n):
            orig = meio + e1 * (-meia + (i + 0.5) * passo) + e2 * (-meia + (j + 0.5) * passo) + olho * 2.0
            g[j, i] = bvh.ray_cast(orig, -olho, 4.0)[0] is not None
    return g, meio, meia, passo


def fracao_tapada(g):
    """Duas medidas: por linha (do primeiro ao último acerto de cada linha, a fração que bate) e por linha E coluna
    (só as células que estão dentro nos dois sentidos)."""
    dentro = tap = 0
    lin = np.zeros_like(g)
    for y in range(g.shape[0]):
        xs = np.nonzero(g[y])[0]
        if len(xs) > 1:
            dentro += xs[-1] - xs[0] + 1
            tap += len(xs)
            lin[y, xs[0]:xs[-1] + 1] = True
    col = np.zeros_like(g)
    for x in range(g.shape[1]):
        ys = np.nonzero(g[:, x])[0]
        if len(ys) > 1:
            col[ys[0]:ys[-1] + 1, x] = True
    ambos = lin & col
    return float(tap) / max(dentro, 1), float(g[ambos].sum()) / max(int(ambos.sum()), 1)


def cobertura_de_cima(objs, arbusto):
    """De cima: a fração tapada no miolo (o disco com 60% do maior raio do arbusto)."""
    g, meio, meia, passo = grade_de_raios(objs, 0.0, 90.0)
    raio = 0.6 * max(math.hypot(v.co.x, v.co.y) for v in arbusto.data.vertices)
    dentro = tapado = 0
    for j in range(g.shape[0]):
        for i in range(g.shape[1]):
            x = meio.x - meia + (i + 0.5) * passo
            y = meio.y - meia + (j + 0.5) * passo
            if x * x + y * y < raio * raio:
                dentro += 1
                tapado += g[j, i]
    return float(tapado) / max(dentro, 1)


def frutos_a_vista(arbusto, frutos, dist=3.1, alt=1.8):
    """Quantos frutos a câmera do jogo vê (o raio da câmera até o fruto não passa por folha, caule nem outro fruto),
    em 8 voltas em torno da moita."""
    bvh = bvh_de([arbusto])
    vistos = []
    for k in range(8):
        a = math.radians(k * 45 + 10)
        cam = Vector((math.cos(a) * dist, math.sin(a) * dist, alt))
        n = 0
        for fr in frutos:
            ida = fr["centro"] - cam
            dirc = ida.normalized()
            if bvh.ray_cast(cam, dirc, ida.length - fr["raio"])[0] is not None:
                continue
            tapado = False
            for outro in frutos:
                if outro is fr:
                    continue
                v = outro["centro"] - cam
                t = v.dot(dirc)
                if 0 < t < ida.length - fr["raio"] and (v - dirc * t).length < 0.9 * outro["raio"]:
                    tapado = True
                    break
            n += not tapado
        vistos.append(n)
    return vistos


def ler_png(caminho):
    img = bpy.data.images.load(caminho)
    w, h = img.size
    px = np.array(img.pixels[:], np.float32).reshape(h, w, 4)
    bpy.data.images.remove(img)
    return px


def diferenca_dos_frutos(cheia, pelada):
    """Quanto a prévia cheia difere da pelada (a mesma conta do revisor): os pixels da moita (os esverdeados da pelada)
    e os que mudam de forma clara (a soma das diferenças de R, G e B passa de 0,15)."""
    a, p = ler_png(cheia)[..., :3], ler_png(pelada)[..., :3]
    d = np.abs(a - p).sum(-1)
    verde = (p[..., 1] > p[..., 0] * 1.08) & (p[..., 1] > p[..., 2] * 1.1)
    return int(verde.sum()), int((d > 0.15).sum())


def recorte_ampliado(cheia, pelada, destino, vezes=3):
    """O recorte da moita das duas fotos do jogo (a mesma foto, só ampliada 'vezes' sem suavizar), lado a lado: cheia
    à esquerda, pelada à direita."""
    a, p = ler_png(cheia), ler_png(pelada)
    verde = (p[..., 1] > p[..., 0] * 1.08) & (p[..., 1] > p[..., 2] * 1.1)
    muda = np.abs(a[..., :3] - p[..., :3]).sum(-1) > 0.15
    ys, xs = np.nonzero(verde | muda)
    y0, y1 = max(0, ys.min() - 10), min(a.shape[0], ys.max() + 11)
    x0, x1 = max(0, xs.min() - 10), min(a.shape[1], xs.max() + 11)
    partes = []
    for img in (a, p):
        q = img[y0:y1, x0:x1]
        partes.append(np.repeat(np.repeat(q, vezes, 0), vezes, 1))
    branco = np.ones((partes[0].shape[0], 8, 4), np.float32)
    return gravar_png_sem_alfa(np.concatenate([partes[0], branco, partes[1]], axis=1), destino)


def camera_do_jogo(objs, dist=3.1, alt=1.8, az=-118.0):
    """Os parâmetros do c.previa para pôr a câmera onde ela fica no jogo: a 'dist' m da moita no chão (uns 3,5 m em
    linha reta até ela) e a 'alt' m de altura, olhando de 'az' graus. O c.previa põe a cápsula à direita (+X) da moita e
    a câmera a (0,55 d, -d cos a) do meio das duas: com d negativo ela fica do outro lado, e a cápsula sai ao lado e
    atrás da moita, não na frente. Olhando de -118° (do lado do sol, um pouco de lado) a moita fica iluminada.
    O c.previa mira o meio da caixa de tudo (com a cápsula, a ~0,9 m de altura), o que deixava a moita espremida na
    beira de baixo da foto: um marcador escondido 1 m abaixo do chão, no meio da moita, baixa a mira para ~0,4 m.
    Devolve os parâmetros e o marcador (para pôr na lista de objetos do c.previa e apagar depois)."""
    cantos = [o.matrix_world @ Vector(k) for o in objs for k in o.bound_box]
    mn = Vector([min(k[i] for k in cantos) for i in range(3)])
    mx = Vector([max(k[i] for k in cantos) for i in range(3)])
    moita = (mn + mx) / 2
    bpy.ops.mesh.primitive_cube_add(size=0.01, location=(moita.x, moita.y, -1.0))
    marcador = bpy.context.active_object
    marcador.hide_render = True
    mn.z = -1.005
    # o meio que o c.previa vai usar: a moita mais a cápsula (raio 0,22, em pé de 0 a 1,8 m, 0,5 m à direita)
    cx = (min(mn.x, mx.x + 0.28) + max(mx.x, mx.x + 0.72)) / 2
    cy = (min(mn.y, moita.y - 0.22) + max(mx.y, moita.y + 0.22)) / 2
    cz = (min(mn.z, 0.0) + max(mx.z, 1.8)) / 2
    a = math.radians(az)
    cam = Vector((moita.x + math.cos(a) * dist, moita.y + math.sin(a) * dist, alt))
    d = (cam.x - cx) / 0.55
    ang = math.degrees(math.acos(max(-1.0, min(1.0, -(cam.y - cy) / d))))
    return dict(distancia=d, angulo=ang, altura_da_camera=alt - cz), marcador


def foto_do_jogo(objs, caminho):
    """A foto da câmera do jogo (veja camera_do_jogo)."""
    params, marcador = camera_do_jogo(objs)
    c.previa(list(objs) + [marcador], caminho, **params)
    bpy.data.objects.remove(marcador, do_unlink=True)


LUMA = np.array([0.2126, 0.7152, 0.0722], np.float32)
LOGS = "D:/Zombiegame/Trabalho-Claude/vegetacao/logs"


def fotos_1080(par, prefixo, azimutes=(-110, -30, 60, 150)):
    """A conta do revisor na foto mais perto do jogo: 1920x1080, campo vertical de 60°, a câmera a 3,1 m da moita no
    chão e 1,8 m de altura, olhando para 0,6 m acima do pé, em 4 lados; cheia (par) e pelada (só o arbusto, par[0]).
    Mede os pixels da moita (os esverdeados da pelada), os que mudam de forma clara (a soma das diferenças de R, G e B
    passa de 0,15) e a luz média dos pixels de fruto e da folha. Grava as fotos com o 'prefixo' e o recorte da moita
    (cheia | pelada, 2 vezes, sem suavizar) da primeira vista."""
    cena = bpy.context.scene
    c._motor(cena)
    cena.view_settings.view_transform = "Standard"
    cena.render.resolution_x, cena.render.resolution_y = 1920, 1080
    cena.render.resolution_percentage = 100
    cena.render.image_settings.file_format = "PNG"
    extras = []
    bpy.ops.mesh.primitive_plane_add(size=14.0, location=(0.0, 0.0, 0.0))
    chao = bpy.context.active_object
    c.por_material(chao, c.material("_previa_chao", cor=(0.23, 0.18, 0.12), brilho=1.0))
    extras.append(chao)
    sol = bpy.data.objects.new("_f1080_sol", bpy.data.lights.new("_f1080_sol", "SUN"))
    sol.data.energy = 3.5
    sol.rotation_euler = (math.radians(50), math.radians(10), math.radians(30))
    cena.collection.objects.link(sol)
    extras.append(sol)
    mundo = cena.world or bpy.data.worlds.new("_previa_mundo")
    cena.world = mundo
    mundo.use_nodes = True
    fundo = next((n for n in mundo.node_tree.nodes if n.type == "BACKGROUND"), None)
    if fundo:
        fundo.inputs["Color"].default_value = (0.55, 0.62, 0.7, 1.0)
        fundo.inputs["Strength"].default_value = 0.9
    cam = bpy.data.objects.new("_f1080_cam", bpy.data.cameras.new("_f1080_cam"))
    cam.data.sensor_fit = "VERTICAL"
    cam.data.angle_y = math.radians(60.0)
    cena.collection.objects.link(cam)
    extras.append(cam)
    cena.camera = cam
    branco = bpy.data.materials.get("_mascara_branca") or bpy.data.materials.new("_mascara_branca")
    preto = bpy.data.materials.get("_mascara_preta") or bpy.data.materials.new("_mascara_preta")
    for mt, cor in ((branco, 1.0), (preto, 0.0)):
        mt.use_nodes = True
        bs = next(n for n in mt.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bs.inputs["Base Color"].default_value = (0, 0, 0, 1)
        bs.inputs["Emission Color"].default_value = (cor, cor, cor, 1)
        bs.inputs["Emission Strength"].default_value = 1.0
    alvo = Vector((0.0, 0.0, 0.6))
    res = {}
    for k, az in enumerate(azimutes):
        a = math.radians(az)
        cam.location = Vector((math.cos(a) * 3.1, math.sin(a) * 3.1, 1.8))
        cam.rotation_euler = (alvo - cam.location).to_track_quat("-Z", "Y").to_euler()
        fotos = []
        for nome, vis in ((f"{prefixo}_{k}.png", par), (f"{prefixo}_{k}_pelado.png", [par[0]])):
            so_mostrar(list(vis) + [chao])
            cena.render.filepath = nome
            bpy.ops.render.render(write_still=True)
            fotos.append(ler_png(nome)[..., :3])
        # a máscara: os frutos brancos e todo o resto preto, sem luz; dá os pixels onde se vê fruto (o teto da conta:
        # nem com o fruto da cor mais berrante muda mais que isso, fora a borda suavizada)
        guardados = [(o, list(o.data.materials)) for o in list(par) + [chao]]
        for o in par[1:]:
            c.por_material(o, branco)
        for o in (par[0], chao):
            c.por_material(o, preto)
        so_mostrar(list(par) + [chao])
        forca = fundo.inputs["Strength"].default_value if fundo else None
        if fundo:
            fundo.inputs["Strength"].default_value = 0.0
        sol.hide_render = True
        nome = f"{prefixo}_{k}_mascara.png"
        cena.render.filepath = nome
        bpy.ops.render.render(write_still=True)
        mascara = ler_png(nome)[..., 0] > 0.5
        sol.hide_render = False
        if fundo:
            fundo.inputs["Strength"].default_value = forca
        for o, mats in guardados:
            o.data.materials.clear()
            for mt in mats:
                o.data.materials.append(mt)
        cheia, pelada = fotos
        d = np.abs(cheia - pelada).sum(-1)
        moita = (pelada[..., 1] > pelada[..., 0] * 1.08) & (pelada[..., 1] > pelada[..., 2] * 1.1)
        muda = d > 0.15
        res[str(az)] = dict(pixels_da_moita=int(moita.sum()), mudam=int(muda.sum()),
                            fracao=round(float(muda.sum()) / max(int(moita.sum()), 1), 3),
                            # os pixels de fruto à vista, e quantos deles mudam de forma clara (a força do contraste)
                            pixels_de_fruto=int(mascara.sum()),
                            teto=round(float(mascara.sum()) / max(int(moita.sum()), 1), 3),
                            fruto_que_muda=round(float((muda & mascara).sum()) / max(int(mascara.sum()), 1), 3),
                            fruto_que_muda_forte=round(float(((d > 0.45) & mascara).sum()) / max(int(mascara.sum()), 1), 3),
                            luz_fruto=round(float((cheia[mascara] @ LUMA).mean()), 3) if mascara.any() else None,
                            luz_folha=round(float((pelada[moita] @ LUMA).mean()), 3))
        if k == 0:
            recorte_ampliado(f"{prefixo}_{k}.png", f"{prefixo}_{k}_pelado.png", f"{prefixo}_recorte.png", vezes=2)
    for e in extras:
        bpy.data.objects.remove(e, do_unlink=True)
    vs = list(res.values())
    res["fracao_media"] = round(sum(v["fracao"] for v in vs) / len(vs), 3)
    res["fracao_pior"] = min(v["fracao"] for v in vs)
    res["teto_medio"] = round(sum(v["teto"] for v in vs) / len(vs), 3)
    res["fruto_que_muda_medio"] = round(sum(v["fruto_que_muda"] for v in vs) / len(vs), 3)
    res["fruto_que_muda_forte_medio"] = round(sum(v["fruto_que_muda_forte"] for v in vs) / len(vs), 3)
    return res


def construir():
    c.limpar_cena()
    pasta = c.pasta(PASTA)
    png = gerar_textura(pasta + "/Mirtilo.png")
    mat = c.material(MATERIAL, png, alfa=False, brilho=0.92)
    objs = {}
    infos = {}
    frutos_de = {}
    for letra, cfg in TAMANHOS.items():
        a, f, frutos, info = montar(letra, cfg, mat)
        objs[letra] = (a, f)
        infos[letra] = info
        frutos_de[letra] = frutos
    todos = [objs["A"][0], objs["A"][1], objs["B"][0], objs["B"][1]]
    fbx = c.exportar_fbx(todos, pasta + "/Mirtilo.fbx")

    # as prévias (cada uma só com o que interessa à vista). A câmera do jogo: a uns 3,1 m da moita no chão e 1,8 m de
    # altura (uns 3,4 m em linha reta), com a cápsula de 1,80 m ao lado e atrás da moita
    # (a pelada usa a caixa do arbusto com os frutos: a mesma câmera da cheia)
    so_mostrar(objs["A"])
    foto_do_jogo(objs["A"], c.PREVIAS + "/mirtilo_A.png")
    so_mostrar([objs["A"][0]])
    foto_do_jogo(objs["A"], c.PREVIAS + "/mirtilo_A_pelado.png")
    so_mostrar(objs["B"])
    foto_do_jogo(objs["B"], c.PREVIAS + "/mirtilo_B.png")
    so_mostrar([objs["B"][0]])
    foto_do_jogo(objs["B"], c.PREVIAS + "/mirtilo_B_pelado.png")
    # a moita das duas fotos do jogo, ampliada 3 vezes (a mesma foto, só o recorte), cheia e pelada lado a lado
    for letra in TAMANHOS:
        recorte_ampliado(c.PREVIAS + f"/mirtilo_{letra}.png", c.PREVIAS + f"/mirtilo_{letra}_pelado.png",
                         c.PREVIAS + f"/mirtilo_{letra}_recorte.png")
    # de lado, rente, contra o céu (sem chão nem cápsula): a densidade
    so_mostrar(objs["A"])
    c.previa(list(objs["A"]), c.PREVIAS + "/mirtilo_lado.png", distancia=1.45, angulo=0.0, altura_da_camera=0.0,
             com_pessoa=False, chao=False)
    # de perto (a câmera a uns 40 cm): o cacho do A que ela vê inteiro, sem folha na frente
    d, ang = 0.35, math.radians(20.0)
    _nota, alvo, vistos, n_cacho, sinal = cacho_para_a_foto(objs["A"][0], frutos_de["A"], d, ang)
    print("MIRTILO foto de perto: cacho de", n_cacho, "frutos,", vistos, "à vista")
    bpy.ops.mesh.primitive_cube_add(size=0.02, location=alvo)
    mira = bpy.context.active_object
    mira.hide_render = True
    c.previa([mira], c.PREVIAS + "/mirtilo_close.png", distancia=sinal * d, com_pessoa=False, angulo=math.degrees(ang),
             altura_da_camera=d * math.sin(ang))
    bpy.data.objects.remove(mira, do_unlink=True)
    so_mostrar(todos)

    # a cobertura (o critério do revisor): de lado rente (3°, 8 lados), da câmera do jogo (27°, 3 lados) e de cima no
    # miolo; e quantos frutos a câmera do jogo vê, e quanto a foto cheia difere da pelada
    medidas = {}
    for letra, cfg in TAMANHOS.items():
        par = list(objs[letra])
        lado = [fracao_tapada(grade_de_raios(par, az, 3.0)[0]) for az in range(0, 360, 45)]
        jogo27 = [fracao_tapada(grade_de_raios(par, az, 27.0)[0])[0] for az in (20, 140, 260)]
        vistos = frutos_a_vista(objs[letra][0], frutos_de[letra])
        medidas[letra] = {
            "lado_por_linha": [round(x[0], 3) for x in lado],
            "lado_media_linha": round(sum(x[0] for x in lado) / len(lado), 3),
            "lado_pior_linha": round(min(x[0] for x in lado), 3),
            "lado_media_linha_e_coluna": round(sum(x[1] for x in lado) / len(lado), 3),
            "jogo_27_media": round(sum(jogo27) / len(jogo27), 3),
            "cima_miolo": round(cobertura_de_cima(par, objs[letra][0]), 3),
            "frutos_a_vista_do_jogo": vistos,
        }
    for letra in TAMANHOS:
        moita, mudam = diferenca_dos_frutos(c.PREVIAS + f"/mirtilo_{letra}.png", c.PREVIAS + f"/mirtilo_{letra}_pelado.png")
        medidas[f"previa_{letra}_pixels_da_moita"] = moita
        medidas[f"previa_{letra}_pixels_que_mudam"] = mudam
        medidas[f"previa_{letra}_fracao_que_muda"] = round(mudam / max(moita, 1), 3)
    # a mesma conta na foto mais perto do jogo (1920x1080, 60°): no 640x400 cada fruto fica com uns 2 pixels
    for letra in TAMANHOS:
        medidas[f"jogo_1080_{letra}"] = fotos_1080(list(objs[letra]), f"{LOGS}/mirtilo_1080_{letra}")
    so_mostrar(todos)
    print("MIRTILO cobertura", medidas)
    for letra in TAMANHOS:
        # (a faixa pedida era de 350 a 600 folhas; com menos, o contorno de lado não fecha os 70%: passa de propósito,
        # dentro do teto de triângulos)
        if infos[letra]["folhas"] > 600:
            # (medido na 5ª revisão, scripts/mirtilo_r5/folhas600.py: com 600 folhas o A fica com 66% do contorno de lado
            # tapado, o pior lado 64%; o B com 71%, o pior lado 67%)
            infos[letra]["folhas_acima_de_600"] = ("de propósito: com 600 folhas o contorno de lado fica abaixo dos 70% "
                                                   "tapados (A 66%, B com o pior lado em 67%); o teto de 4000 "
                                                   "triângulos é respeitado")

    c.gravar_relatorio("mirtilo", {
        "fbx": fbx,
        "textura": png,
        "material": MATERIAL,
        "objetos": [c.contar(o) for o in todos],
        "A": infos["A"],
        "B": infos["B"],
        "cobertura": medidas,
    })
    print("MIRTILO OK", fbx)


if __name__ == "__main__":
    construir()
