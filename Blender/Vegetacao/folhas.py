# As folhas do chão (06/12/2026): a correção do piscar das folhas chatas do pacote.
#
# O bug: as folhas do Low-Lying Plant Pack ficavam no mesmo plano do chão (z de -1,3 cm a +0,4 cm), então o chão e a
# folha brigavam pela profundidade (z-fighting) conforme a câmera mexia, e o recorte do alfa ainda cintilava de longe.
# A saída: cada folha vira uma peça de malha OPACA, cortada no contorno do alfa (sem recorte nenhum no material), deitada
# com o miolo a 6 mm do chão e as bordas subindo (folha seca levemente enrolada). Nenhum vértice abaixo de 6 mm.
#
# O que sai (em c.SAIDA/Chao): FolhasDoChao.png (512, um atlas só com os recortes escolhidos) e FolhasDoChao.fbx
# (FolhaChao_01..12, material "Rasteira_FolhasDoChao"). A cor do vértice é R = 0 e B = 0 (folha caída não balança) e
# G uma fase por peça. As prévias em c.PREVIAS (folhas_pecas, folhas_chao, folhas_close, folhas_baixo) e o relatório
# "folhas".
#
# A segunda revisão (06/12/2026):
# - o talo e o galho ficam deitados: a subida da borda depende da largura do lugar (parte fina não enrola);
# - os cachos são um grupo só de folhinhas (uns 27 cm), com os vãos fechados no máximo a 2 px e os buracos maiores
#   mantidos como buracos na malha: a malha fica sobre a folha, não sobre o transparente;
# - o PNG sai com alfa = 1 (a malha já faz o recorte; com alfa a Unity ou o Blender podiam ligar o recorte de novo);
# - as nervuras roxas do pacote puxadas para o marrom-oliva.

import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comum as c

import math
import random
from collections import deque

import bpy
import numpy as np
from mathutils import Vector, kdtree
from mathutils.geometry import delaunay_2d_cdt

ATLAS_VINHA = "Underbrush Vine Texture.png"
ATLAS_LUPULO = "Glower Hop Texture.png"
ATLAS_SALGUEIRO = "Snake Eye Tree  and  Windswept Thorn Tree Leaves  Texture.png"

# Os recortes: o atlas, o retângulo onde a peça está (px do atlas de 2048, x para a direita e y PARA CIMA, como o
# Blender lê a imagem; tudo múltiplo de 4), o maior lado real em metros, o tipo, a saturação que fica (o pacote é
# vivo demais para o jogo, que é fosco), o tom e, nos cachos, a semente. Os retângulos vieram das componentes conexas
# do alfa (a análise em scripts/analise_folhas.py); a peça é a componente que mais preenche o retângulo, então a sobra
# dos vizinhos não entra. O cacho inteiro do pacote tem umas 300 arestas de contorno (não cabe nos 160 triângulos sem
# virar uma manta): fica só o grupo de folhinhas mais perto da semente (px do retângulo, a análise em
# scripts/folhas_v3/analise_cachos.py), separado das gavinhas finas.
RECORTES = [
    # nome curto, atlas, (x0, y0, x1, y1), maior lado (m), tipo, saturação, tom (multiplica o RGB no fim), semente
    ("cacho verde-amarelado", ATLAS_VINHA, (656, 1032, 1412, 1776), 0.27, "cacho", 0.70, (1.0, 1.0, 0.9), (364, 581)),
    ("cacho verde-escuro", ATLAS_VINHA, (1268, 1300, 2024, 2048), 0.28, "cacho", 0.80, (1.0, 1.0, 1.0), (464, 410)),
    ("folha grande verde-escura", ATLAS_VINHA, (0, 0, 432, 592), 0.19, "folha", 0.80, (1.0, 1.0, 1.0), None),
    ("folha grande amarelo-esverdeada", ATLAS_VINHA, (1320, 276, 1756, 876), 0.18, "folha", 0.70, (0.97, 0.95, 0.88),
     None),
    ("par de folhas amarelo-esverdeadas", ATLAS_VINHA, (184, 220, 640, 700), 0.16, "folha", 0.70, (0.97, 0.95, 0.88),
     None),
    ("folha verde com talo", ATLAS_VINHA, (708, 64, 1088, 564), 0.17, "folha", 0.75, (1.0, 1.0, 1.0), None),
    ("bordo verde-escuro", ATLAS_LUPULO, (0, 1528, 540, 2048), 0.14, "folha", 0.58, (0.95, 0.93, 0.84), None),
    # a verde-clara do pacote puxa para o menta: mais amarela, mais escura e mais apagada (oliva)
    ("bordo verde-claro", ATLAS_LUPULO, (1068, 1528, 1612, 2048), 0.13, "folha", 0.36, (0.78, 0.74, 0.50), None),
    # as de outono pareciam flores de tão vivas: mais escuras e puxadas para o marrom
    ("bordo amarelo", ATLAS_LUPULO, (1068, 1012, 1616, 1540), 0.15, "folha", 0.40, (0.78, 0.66, 0.50), None),
    ("bordo de outono", ATLAS_LUPULO, (0, 476, 520, 1020), 0.14, "folha", 0.42, (0.76, 0.60, 0.48), None),
    # o raminho não é folha solta nem cacho: um galhinho de uns 28 cm com folhas estreitas
    ("raminho de salgueiro", ATLAS_SALGUEIRO, (628, 860, 1112, 1496), 0.28, "raminho", 0.70, (1.0, 1.0, 0.84), None),
    ("folha de salgueiro solta", ATLAS_SALGUEIRO, (0, 1644, 460, 2012), 0.12, "folha", 0.75, (1.0, 1.0, 0.88), None),
]

# as folhas verdes com a nervura rosa/roxa do pacote: a nervura vira marrom-oliva
NERVURA_OLIVA = {"folha grande verde-escura", "folha verde com talo", "cacho verde-escuro"}

# a faixa de tamanho (maior lado, m) que vale para cada tipo; o relatório confere
FAIXA = {"folha": (0.08, 0.20), "cacho": (0.25, 0.45), "raminho": (0.20, 0.30)}

TAM = c.TAM_TEXTURA
MARGEM = 4                  # px do atlas novo em volta de cada recorte (a cor espalhada mora aí)
ERRO_ALVO = 1.0             # o Douglas-Peucker em px do atlas novo (o erro final fica um pouco acima, pela escada)
# os triângulos por peça (o teto é 160, o alvo 40-120): o total e o que o contorno pode gastar (o resto vai nos pontos
# de dentro, a curvatura). O cacho tem muitas folhinhas: ganha mais, sem passar do teto
TRIS_MAX = {"folha": 128, "raminho": 156, "cacho": 156}
TRIS_CONTORNO = {"folha": 100, "raminho": 140, "cacho": 140}
Z_MIOLO = 0.006             # a regra dura: nada abaixo de 6 mm
NOME_MATERIAL = "Rasteira_FolhasDoChao"
# os cachos: os vãos entre as folhinhas fecham com este raio (px do atlas novo; no máximo FECHAR_MAX, para a malha não
# virar manta sobre o transparente) e as gavinhas finas saem com o outro
FECHAR_CACHO = 1.5
FECHAR_MAX = 2.0
ABRIR_CACHO = 1.0
ABRIR_SEMENTE = 4           # px do atlas de 2048: corta as gavinhas que ligam os grupos de folhinhas do cacho
# os buracos menores que isto (lado, px do atlas novo, uns 1,2 cm) são tapados; os maiores ficam buracos na malha.
# (com 4 px o raminho ficava com 4 frestinhas entre as folhas e o contorno tinha de simplificar a 1,7 px para caber)
BURACO_MIN = 6.0
# a parte fina (talo, galho) não enrola: a subida da borda cresce com a meia-largura do lugar, de LARG_0 a LARG_1
LARG_0 = 0.0015
LARG_1 = 0.0080
RAIO_LARGURA = 0.008        # até onde a parte larga ainda puxa a vizinha (o talo sobe aos poucos até a folha)


# ---------------------------------------------------------------- máscaras (numpy puro: o Blender não tem scipy)

def componentes(m):
    """As componentes conexas (vizinhança de 8): o mapa dos rótulos e a área de cada uma (índice 0 = fundo)."""
    h, w = m.shape
    lab = np.zeros((h, w), np.int32)
    areas = [0]
    ys, xs = np.nonzero(m)
    for y0, x0 in zip(ys.tolist(), xs.tolist()):
        if lab[y0, x0]:
            continue
        n = len(areas)
        lab[y0, x0] = n
        q = deque([(y0, x0)])
        cont = 0
        while q:
            y, x = q.popleft()
            cont += 1
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    yy, xx = y + dy, x + dx
                    if 0 <= yy < h and 0 <= xx < w and m[yy, xx] and not lab[yy, xx]:
                        lab[yy, xx] = n
                        q.append((yy, xx))
        areas.append(cont)
    return lab, areas


def _vizinhos(m, cruz):
    """Um passo de dilatação: em cruz ou em quadrado (alternar os dois dá um disco octogonal)."""
    out = m.copy()
    out[1:] |= m[:-1]
    out[:-1] |= m[1:]
    out[:, 1:] |= m[:, :-1]
    out[:, :-1] |= m[:, 1:]
    if not cruz:
        out[1:, 1:] |= m[:-1, :-1]
        out[:-1, :-1] |= m[1:, 1:]
        out[1:, :-1] |= m[:-1, 1:]
        out[:-1, 1:] |= m[1:, :-1]
    return out


def dilatar(m, r):
    for i in range(int(round(r))):
        m = _vizinhos(m, i % 2 == 0)
    return m


def erodir(m, r):
    return ~dilatar(~m, r)


def tapar_buracos(m, area_max=None):
    """Enche os buracos: o que é vazio e não chega na borda do recorte vira cheio (busca em largura pelo vazio). Com
    area_max, só os buracos menores que ela (px) são tapados; os outros ficam."""
    h, w = m.shape
    fora = np.zeros_like(m)
    q = deque()
    for y in range(h):
        for x in (0, w - 1):
            if not m[y, x] and not fora[y, x]:
                fora[y, x] = True
                q.append((y, x))
    for x in range(w):
        for y in (0, h - 1):
            if not m[y, x] and not fora[y, x]:
                fora[y, x] = True
                q.append((y, x))
    while q:
        y, x = q.popleft()
        for yy, xx in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
            if 0 <= yy < h and 0 <= xx < w and not m[yy, xx] and not fora[yy, xx]:
                fora[yy, xx] = True
                q.append((yy, xx))
    if area_max is None:
        return ~fora
    buracos = ~m & ~fora
    lab, areas = componentes(buracos)
    out = m.copy()
    for k in range(1, len(areas)):
        if areas[k] < area_max:
            out |= lab == k
    return out


# ---------------------------------------------------------------- o contorno

def contorno(m):
    """O contorno externo da máscara (o laço de maior área)."""
    return max(contornos(m), key=area_do_laço)


def contornos(m):
    """Os laços da máscara pelas arestas dos pixels (cantos inteiros, a área à esquerda): o de fora anti-horário (área
    positiva), os buracos horário (área negativa). Cada um é um array (n, 2) em px do recorte, x para a direita e y
    para cima."""
    h, w = m.shape
    p = np.zeros((h + 2, w + 2), bool)
    p[1:-1, 1:-1] = m
    dentro = p[1:-1, 1:-1]
    ys, xs = np.nonzero(dentro & ~p[:-2, 1:-1])          # embaixo vazio: anda em +x
    arestas = [((x, y), (x + 1, y)) for y, x in zip(ys.tolist(), xs.tolist())]
    ys, xs = np.nonzero(dentro & ~p[1:-1, 2:])           # à direita vazio: anda em +y
    arestas += [((x + 1, y), (x + 1, y + 1)) for y, x in zip(ys.tolist(), xs.tolist())]
    ys, xs = np.nonzero(dentro & ~p[2:, 1:-1])           # em cima vazio: anda em -x
    arestas += [((x + 1, y + 1), (x, y + 1)) for y, x in zip(ys.tolist(), xs.tolist())]
    ys, xs = np.nonzero(dentro & ~p[1:-1, :-2])          # à esquerda vazio: anda em -y
    arestas += [((x, y + 1), (x, y)) for y, x in zip(ys.tolist(), xs.tolist())]
    saindo = {}
    for a, b in arestas:
        saindo.setdefault(a, []).append(b)
    laços = []
    while saindo:
        ini = next(iter(saindo))
        laço = [ini]
        atual = ini
        anterior = None
        while True:
            opcoes = saindo.get(atual)
            if not opcoes:
                break
            if len(opcoes) > 1 and anterior is not None:
                # no canto em diagonal, vira à esquerda: as duas partes que se tocam pela ponta ficam juntas
                dx, dy = atual[0] - anterior[0], atual[1] - anterior[1]
                esq = (atual[0] - dy, atual[1] + dx)
                prox = esq if esq in opcoes else opcoes[0]
            else:
                prox = opcoes[0]
            opcoes.remove(prox)
            if not opcoes:
                del saindo[atual]
            anterior, atual = atual, prox
            if atual == ini:
                break
            laço.append(atual)
        laços.append(np.array(laço, np.float64))
    return laços


def area_do_laço(l):
    x, y = l[:, 0], l[:, 1]
    return 0.5 * float(np.sum(x * np.roll(y, -1) - np.roll(x, -1) * y))


def _dist_segmentos(pts, a, b):
    """Distância de cada ponto (n, 2) até cada segmento (a[k], b[k]); devolve (n, k)."""
    ab = b - a
    t = ((pts[:, None, :] - a[None]) * ab[None]).sum(-1) / np.maximum((ab * ab).sum(-1), 1e-12)[None]
    t = np.clip(t, 0, 1)
    proj = a[None] + t[..., None] * ab[None]
    return np.linalg.norm(pts[:, None, :] - proj, axis=-1)


def dist_a_borda(pts, polis):
    """A menor distância de cada ponto até as arestas de qualquer um dos polígonos."""
    a = np.vstack(polis)
    b = np.vstack([np.roll(p, -1, axis=0) for p in polis])
    out = np.empty(len(pts))
    for k in range(0, len(pts), 2000):
        out[k:k + 2000] = _dist_segmentos(pts[k:k + 2000], a, b).min(1)
    return out


def douglas_peucker(laço, eps):
    """Simplifica um laço fechado: corta no ponto mais longe do primeiro e simplifica as duas metades."""
    n = len(laço)
    d0 = np.linalg.norm(laço - laço[0], axis=1)
    k = int(np.argmax(d0))
    fica = np.zeros(n + 1, bool)
    pts = np.vstack([laço, laço[:1]])
    fica[[0, k, n]] = True
    pilha = [(0, k), (k, n)]
    while pilha:
        i, j = pilha.pop()
        if j <= i + 1:
            continue
        meio = pts[i + 1:j]
        d = _dist_segmentos(meio, pts[i:i + 1], pts[j:j + 1])[:, 0]
        m = int(np.argmax(d))
        if d[m] > eps:
            kk = i + 1 + m
            fica[kk] = True
            pilha += [(i, kk), (kk, j)]
    return pts[:-1][fica[:-1]]


def dentro_do_poligono(pts, poli):
    """Par ou ímpar (raio para +x), vetorizado: (n, 2) pontos contra o polígono (m, 2)."""
    a = poli
    b = np.roll(poli, -1, axis=0)
    out = np.zeros(len(pts), bool)
    for k in range(0, len(pts), 20000):
        px, py = pts[k:k + 20000, 0:1], pts[k:k + 20000, 1:2]
        ay, by = a[None, :, 1], b[None, :, 1]
        cruza = (ay > py) != (by > py)
        xint = a[None, :, 0] + (py - ay) * (b[None, :, 0] - a[None, :, 0]) / np.where(by - ay == 0, 1e-12, by - ay)
        out[k:k + 20000] = (np.sum(cruza & (px < xint), axis=1) % 2) == 1
    return out


def dentro_da_forma(pts, laços):
    """Dentro de uma forma com buracos (ou de várias ilhas que não se tocam): par ou ímpar somando todos os laços."""
    out = np.zeros(len(pts), bool)
    for l in laços:
        out ^= dentro_do_poligono(pts, l)
    return out


def area_da_forma(laços):
    """A área de uma ilha: o de fora menos os buracos."""
    return abs(area_do_laço(laços[0])) - sum(abs(area_do_laço(l)) for l in laços[1:])


def _arvore(pts):
    arv = kdtree.KDTree(len(pts))
    for i, p in enumerate(pts):
        arv.insert((p[0], p[1], 0.0), i)
    arv.balance()
    return arv


def _amostras(poli, passo=0.5):
    out = []
    for p, q in zip(poli, np.roll(poli, -1, axis=0)):
        n = max(2, int(np.linalg.norm(q - p) / passo))
        out.append(p + (q - p) * np.linspace(0, 1, n, endpoint=False)[:, None])
    return np.vstack(out)


def desvio_do_poligono(polis, borda):
    """O quanto a aresta do polígono se afasta da borda de verdade (amostras a cada meio px)."""
    arv = _arvore(borda)
    return max(arv.find((s[0], s[1], 0.0))[2] for p in polis for s in _amostras(p))


def desvio_da_borda(polis, borda):
    """O quanto a borda de verdade fica longe do polígono (o que o contorno deixou de fora ou cortou)."""
    return float(dist_a_borda(borda, polis).max())


def pontos_da_borda(m):
    """Os meios das arestas dos pixels da borda (todos os laços), para medir o erro."""
    h, w = m.shape
    p = np.zeros((h + 2, w + 2), bool)
    p[1:-1, 1:-1] = m
    d = p[1:-1, 1:-1]
    out = []
    ys, xs = np.nonzero(d & ~p[:-2, 1:-1]); out.append(np.c_[xs + 0.5, ys])
    ys, xs = np.nonzero(d & ~p[2:, 1:-1]); out.append(np.c_[xs + 0.5, ys + 1.0])
    ys, xs = np.nonzero(d & ~p[1:-1, :-2]); out.append(np.c_[xs, ys + 0.5])
    ys, xs = np.nonzero(d & ~p[1:-1, 2:]); out.append(np.c_[xs + 1.0, ys + 0.5])
    return np.vstack(out).astype(np.float64)


# ---------------------------------------------------------------- a textura

def reamostrar(px, s):
    """Reduz pela área (qualquer escala s < 1), com a cor pesada pelo alfa, como o c.reduzir."""
    h, w = px.shape[:2]
    h2, w2 = int(math.ceil(h * s)), int(math.ceil(w * s))

    def pesos(n, n2):
        r = np.zeros((n2, n), np.float32)
        for i in range(n2):
            a, b = i / s, (i + 1) / s
            for j in range(int(a), min(n, int(math.ceil(b)))):
                r[i, j] = max(0.0, min(b, j + 1) - max(a, j))
        return r / np.maximum(r.sum(1, keepdims=True), 1e-9)

    ry, rx = pesos(h, h2), pesos(w, w2)
    a = px[..., 3]
    pre = px[..., :3] * a[..., None]
    a2 = ry @ a @ rx.T
    cor = np.stack([ry @ pre[..., k] @ rx.T for k in range(3)], -1) / np.maximum(a2[..., None], 1e-6)
    return np.concatenate([cor, a2[..., None]], -1).astype(np.float32)


def empacotar(tamanhos, lado=TAM):
    """Empacota retângulos (w, h) no quadrado pelo horizonte (skyline, o mais baixo e mais à esquerda primeiro).
    Devolve as posições (x, y) ou None se não couber."""
    ordem = sorted(range(len(tamanhos)), key=lambda i: (-tamanhos[i][1], -tamanhos[i][0]))
    horizonte = [(0, 0, lado)]   # (x, y, largura)
    pos = [None] * len(tamanhos)
    for i in ordem:
        w, h = tamanhos[i]
        melhor = None
        for k in range(len(horizonte)):
            x = horizonte[k][0]
            if x + w > lado:
                break
            y, largura, j = 0, 0, k
            while largura < w:
                y = max(y, horizonte[j][1])
                largura += horizonte[j][2]
                j += 1
            if y + h <= lado and (melhor is None or (y + h, x) < (melhor[0] + h, melhor[1])):
                melhor = (y, x)
        if melhor is None:
            return None
        y, x = melhor
        pos[i] = (x, y)
        novo = []
        for (sx, sy, sw) in horizonte:
            fim = sx + sw
            if fim <= x or sx >= x + w:
                novo.append((sx, sy, sw))
            else:
                if sx < x:
                    novo.append((sx, sy, x - sx))
                if fim > x + w:
                    novo.append((x + w, sy, fim - x - w))
        novo.append((x, y + h, w))
        novo.sort()
        junto = []
        for seg in novo:
            if junto and junto[-1][1] == seg[1] and junto[-1][0] + junto[-1][2] == seg[0]:
                junto[-1] = (junto[-1][0], seg[1], junto[-1][2] + seg[2])
            else:
                junto.append(seg)
        horizonte = junto
    return pos


def gravar_png_rgb(px, caminho):
    """Como o c.gravar_png, mas só RGB (sem o canal alfa no arquivo: nem a Unity nem o Blender têm o que recortar)."""
    h, w = px.shape[:2]
    img = bpy.data.images.new("grava_" + os.path.basename(caminho), w, h, alpha=False)
    img.colorspace_settings.name = "Non-Color"
    px = np.clip(px, 0, 1).copy()
    px[..., 3] = 1.0
    img.pixels[:] = px.ravel()
    img.filepath_raw = caminho
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    return caminho


def apagar_cor(rgb, saturacao, nervura=False):
    """Tira o exagero do pacote: menos saturação e um pouco menos de brilho (o jogo é realista e fosco). O roxo (o
    vermelho e o azul acima do verde) vira um marrom-oliva do mesmo brilho: folha caída de verdade não tem. Com
    nervura, todo tom avermelhado também vira oliva (a nervura rosa das folhas verdes do pacote; nas de outono não)."""
    lum = (rgb * np.array([0.30, 0.59, 0.11], np.float32)).sum(-1, keepdims=True)
    roxo = np.clip((np.minimum(rgb[..., 0:1], rgb[..., 2:3]) - rgb[..., 1:2]) * 6.0, 0, 1)
    if nervura:
        roxo = np.maximum(roxo, np.clip((rgb[..., 0:1] - rgb[..., 1:2]) * 6.0, 0, 1))
    oliva = lum * np.array([1.12, 1.04, 0.62], np.float32)
    rgb = rgb * (1 - roxo) + oliva * roxo
    return np.clip((lum + (rgb - lum) * saturacao) * 0.93, 0, 1)


# ---------------------------------------------------------------- as peças

def preparar(recorte):
    """Lê o recorte e separa a peça: a componente (vista a 1/4, como na análise) que mais preenche o retângulo; a cor
    dos vizinhos sai. No cacho, só o grupo de folhinhas mais perto da semente (as gavinhas cortadas)."""
    nome, atlas, (x0, y0, x1, y1), lado_m, tipo, saturacao, tom, semente = recorte
    px = c.ler_imagem(c.TEXTURAS + atlas)
    sub = px[y0:y1, x0:x1].copy()
    h, w = sub.shape[:2]
    a4 = sub[..., 3].reshape(h // 4, 4, w // 4, 4).mean(axis=(1, 3))
    lab, areas = componentes(a4 > 0.5)
    melhor, nota = 1, -1.0
    for k in range(1, len(areas)):
        ys, xs = np.nonzero(lab == k)
        caixa_k = (xs.max() - xs.min() + 1) * (ys.max() - ys.min() + 1)
        nota_k = caixa_k / float(lab.size) + areas[k] / float(lab.size)
        if nota_k > nota:
            melhor, nota = k, nota_k
    sel = np.repeat(np.repeat(lab == melhor, 4, 0), 4, 1)
    sel = dilatar(sel, 4)
    real = (sub[..., 3] > 0.5) & sel
    if semente is not None:
        # abre (as gavinhas de poucos px somem), e fica o grupo cujo centro está mais perto da semente
        aberta = dilatar(erodir(real, ABRIR_SEMENTE), ABRIR_SEMENTE) & real
        lab, areas = componentes(aberta)
        perto, dist = 1, 1e18
        for k in range(1, len(areas)):
            if areas[k] < 400:
                continue
            ys, xs = np.nonzero(lab == k)
            dk = (xs.mean() - semente[0]) ** 2 + (ys.mean() - semente[1]) ** 2
            if dk < dist:
                perto, dist = k, dk
        real = real & dilatar(lab == perto, 3)
    sub[..., 3] *= dilatar(real, 3)
    return {"nome": nome, "atlas": atlas, "ret": (x0, y0, x1, y1), "px": sub, "real": real,
            "lado_m": lado_m, "tipo": tipo, "cacho": tipo == "cacho", "saturacao": saturacao,
            "tom": np.array(tom, np.float32)}


def forma(p, s, fechar_extra=0.0):
    """A máscara que vira malha, em ilhas: nos cachos os vãos estreitos fecham e as gavinhas finas saem; os pedaços
    miúdos (menos de uns 3 x 3 px no atlas novo) somem; os buracos pequenos são tapados e os grandes ficam. Devolve a
    máscara e a lista de ilhas."""
    m = p["real"].copy()
    if p["cacho"]:
        r = max(1, round((FECHAR_CACHO + fechar_extra) / s))
        pad = r + 2
        m = erodir(dilatar(np.pad(m, pad), r), r)[pad:-pad, pad:-pad] | m
        r = max(1, round(ABRIR_CACHO / s))
        m = dilatar(erodir(m, r), r) & m
    m = tapar_buracos(m, (BURACO_MIN / s) ** 2)
    lab, areas = componentes(m)
    minimo = max((3.0 / s) ** 2, 0.004 * max(areas[1:]))
    ilhas = [lab == k for k in range(1, len(areas)) if areas[k] >= minimo]
    m = np.zeros_like(m)
    for il in ilhas:
        m |= il
    return m, ilhas


def caixa(m):
    ys, xs = np.nonzero(m)
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1


def celula_de(m, s):
    """A célula da peça no atlas novo: a origem em px do recorte (inteira, para o pixel da célula cair certo na
    redução) e a largura e a altura em px do atlas novo, com pelo menos MARGEM px em volta."""
    x0, y0, x1, y1 = caixa(m)
    ox, oy = int(math.floor(x0 - MARGEM / s)), int(math.floor(y0 - MARGEM / s))
    wc = int(math.ceil((x1 - ox) * s + MARGEM))
    hc = int(math.ceil((y1 - oy) * s + MARGEM))
    return ox, oy, wc, hc


def tris_da_ilha(laços):
    """Os triângulos de uma ilha só com o contorno: n - 2 + 2 por buraco."""
    return sum(len(l) for l in laços) - 2 + 2 * (len(laços) - 1)


def contornar(p, s):
    """Os contornos simplificados (por ilha: o de fora e os buracos), dentro do limite de triângulos: se passar, os
    cachos fecham um pouco mais os vãos (até FECHAR_MAX); depois disso o erro aceito cresce um pouco."""
    eps = ERRO_ALVO
    fechar_extra = 0.0
    teto = TRIS_CONTORNO[p["tipo"]]
    for _ in range(20):
        m, ilhas = forma(p, s, fechar_extra)
        polis = []
        for il in ilhas:
            laços = sorted(contornos(il), key=area_do_laço, reverse=True)
            fora = douglas_peucker(laços[0], eps / s)
            if len(fora) < 3:
                continue
            buracos = [douglas_peucker(l, eps / s) for l in laços[1:] if area_do_laço(l) < 0]
            polis.append([fora] + [b for b in buracos if len(b) >= 3])
        if sum(tris_da_ilha(q) for q in polis) <= teto:
            return m, ilhas, polis, eps, fechar_extra
        if p["cacho"] and FECHAR_CACHO + fechar_extra < FECHAR_MAX:
            fechar_extra += 0.25
        else:
            eps *= 1.05
    return m, ilhas, polis, eps, fechar_extra


def pontos_internos(laços, n_max):
    """Uma grade hexagonal dentro da ilha (fora dos buracos), longe da borda: dá a curvatura do miolo."""
    if n_max <= 0:
        return np.zeros((0, 2))
    poli = laços[0]
    mn, mx = poli.min(0), poli.max(0)
    area = area_da_forma(laços)
    passo = math.sqrt(max(area, 1e-6) / n_max) * 0.6
    melhor = np.zeros((0, 2))
    for _ in range(30):
        pts = []
        lin = 0
        y = mn[1] + passo * 0.5
        while y < mx[1]:
            x = mn[0] + passo * (0.5 if lin % 2 == 0 else 1.0)
            while x < mx[0]:
                pts.append((x, y))
                x += passo
            y += passo * 0.866
            lin += 1
        pts = np.array(pts) if pts else np.zeros((0, 2))
        if len(pts):
            pts = pts[dentro_da_forma(pts, laços)]
        if len(pts):
            pts = pts[dist_a_borda(pts, laços) > passo * 0.45]
        if len(pts) <= n_max:
            return pts
        passo *= 1.1
    return melhor


def triangular(laços, internos):
    """Delaunay com as arestas do contorno (e dos buracos) presas; ficam só os triângulos de dentro, todos com a normal
    para +Z."""
    verts = [Vector((float(x), float(y))) for x, y in np.vstack(list(laços) + [internos])]
    arestas = []
    base = 0
    for l in laços:
        n = len(l)
        arestas += [(base + i, base + (i + 1) % n) for i in range(n)]
        base += n
    vs, _ar, faces, *_ = delaunay_2d_cdt(verts, arestas, [], 0, 1e-6)
    vs = np.array([(v.x, v.y) for v in vs])
    faces = [f for f in faces if len(f) == 3]
    centros = np.array([vs[list(f)].mean(0) for f in faces])
    ok = dentro_da_forma(centros, laços)
    tris = []
    for f, bom in zip(faces, ok):
        if not bom:
            continue
        a, b, cc = vs[f[0]], vs[f[1]], vs[f[2]]
        cruz = (b[0] - a[0]) * (cc[1] - a[1]) - (b[1] - a[1]) * (cc[0] - a[0])
        if abs(cruz) < 1e-9:
            continue
        tris.append(tuple(f) if cruz > 0 else (f[0], f[2], f[1]))
    usados = sorted({i for t in tris for i in t})
    novo = {v: k for k, v in enumerate(usados)}
    return vs[usados], [tuple(novo[i] for i in t) for t in tris]


def textura_da_celula(p, s, m, polis):
    """A cor da célula no atlas novo: a peça reduzida, os vãos de dentro do contorno pintados de sombra (folha sobre
    folha, a terra aparecendo) e o alfa = o próprio contorno (a Unity não usa, mas a cor espalhada parte dele)."""
    ox, oy, wc, hc = celula_de(m, s)
    sub = p["px"]
    h, w = sub.shape[:2]
    ix1, iy1 = int(math.ceil(ox + wc / s)) + 1, int(math.ceil(oy + hc / s)) + 1
    grande = np.zeros((iy1 - oy, ix1 - ox, 4), np.float32)
    sx0, sy0, sx1, sy1 = max(ox, 0), max(oy, 0), min(ix1, w), min(iy1, h)
    grande[sy0 - oy:sy1 - oy, sx0 - ox:sx1 - ox] = sub[sy0:sy1, sx0:sx1]
    cel = reamostrar(grande, s)[:hc, :wc]
    if cel.shape[0] < hc or cel.shape[1] < wc:
        cel = np.pad(cel, ((0, hc - cel.shape[0]), (0, wc - cel.shape[1]), (0, 0)))
    esp = c.espalhar(cel, passos=40)
    a = np.clip(cel[..., 3:4] * 1.6 - 0.3, 0, 1)
    # (preto puro parecia buraco, e o marrom-escuro virava uma manta: os vãos fechados ficam da cor da serapilheira,
    # perto do chão do jogo, com um pouco da folha vizinha)
    terra = np.array([0.27, 0.21, 0.14], np.float32)
    sombra = esp[..., :3] * 0.2 + terra * 0.8
    nervura = p["nome"] in NERVURA_OLIVA
    cor = np.clip(apagar_cor(esp[..., :3] * a + sombra * (1 - a), p["saturacao"], nervura) * p["tom"], 0, 1)
    # o alfa pelo contorno (2 x 2 amostras por pixel), com o polígono em px da célula
    yy, xx = np.mgrid[0:hc, 0:wc]
    cob = np.zeros((hc, wc), np.float32)
    for dx, dy in ((0.25, 0.25), (0.75, 0.25), (0.25, 0.75), (0.75, 0.75)):
        pts = np.c_[xx.ravel() + dx, yy.ravel() + dy]
        dentro = np.zeros(len(pts), bool)
        for laços in polis:
            dentro |= dentro_da_forma(pts, [(q - np.array([ox, oy])) * s for q in laços])
        cob += dentro.reshape(hc, wc) * 0.25
    return np.concatenate([cor, cob[..., None]], -1), (ox, oy)


def meia_largura(xy_m, laços_m, passo=0.001):
    """A meia-largura de cada ponto (m): o raio do maior disco de dentro que o cobre (a espessura local, como nos ossos),
    e a mesma com o vizinho largo ainda puxando até RAIO_LARGURA além da beira do disco (a transição do talo para a
    folha fica uma rampa, e a ponta fina de um lóbulo largo ainda enrola junto). Devolve (puxada, local)."""
    todos = np.vstack(laços_m)
    mn, mx = todos.min(0), todos.max(0)
    gx = np.arange(mn[0] + passo / 2, mx[0], passo)
    gy = np.arange(mn[1] + passo / 2, mx[1], passo)
    g = np.stack(np.meshgrid(gx, gy), -1).reshape(-1, 2)
    g = g[dentro_da_forma(g, laços_m)]
    dg = dist_a_borda(g, laços_m)
    puxada = np.zeros(len(xy_m))
    local = np.zeros(len(xy_m))
    for k in range(0, len(g), 4000):
        gk, dk = g[k:k + 4000], dg[None, k:k + 4000]
        dist = np.linalg.norm(xy_m[:, None, :] - gk[None], axis=-1)
        fora = np.maximum(dist - dk, 0.0)
        puxada = np.maximum(puxada, (dk * np.clip(1.0 - fora / RAIO_LARGURA, 0, 1)).max(1))
        local = np.maximum(local, np.where(fora <= passo * 0.75, dk, 0.0).max(1))
    return puxada, local


def curvatura(xy_m, laços_m, rng, tipo):
    """A altura de cada vértice: o miolo a 6 mm, as bordas subindo (~1,4 cm nas laterais, uns 2,3 cm nas pontas).
    Só o ponto mais fundo de cada ilha fica nos 6 mm: duas folhas sobrepostas se cruzam numa linha, nunca no mesmo
    plano (o que piscaria igual ao chão). A parte fina (talo, galho, gavinha) não enrola: a subida da borda é
    multiplicada pela meia-largura do lugar (0 até LARG_0, inteira a partir de LARG_1), e o talo fica deitado a 6-7 mm.
    Devolve a altura e a meia-largura local (para conferir)."""
    d = dist_a_borda(xy_m, laços_m)
    todos = np.vstack(laços_m)
    centro = todos.mean(0)
    r = np.linalg.norm(xy_m - centro, axis=1)
    rmax = max(float(np.linalg.norm(todos - centro, axis=1).max()), 1e-4)
    cacho = tipo == "cacho"
    fundo = max(float(d.max()), 1e-4)
    if cacho:
        # no cacho cada folhinha se enrola sozinha (a profundidade conta até uns 2 cm da borda) e o todo abaula pouco
        fundo = min(fundo, 0.02)
    # (com 3 cm nas pontas a sombra descolava a folha do chão na prévia: parecia flutuar; fica em uns 2,3 cm)
    borda = (0.0075 if cacho else 0.0080) + (0.008 if cacho else 0.0085) * (r / rmax) ** 2
    puxada, local = meia_largura(xy_m, laços_m)
    fator = np.clip((puxada - LARG_0) / (LARG_1 - LARG_0), 0, 1)
    t = 1.0 - np.clip(d / fundo, 0, 1)
    # o tremido (até 1,2 mm) também é menor na parte fina, mas não some: dois talos cruzados não ficam no mesmo plano
    z = Z_MIOLO + borda * t ** 1.7 * fator + rng.uniform(0.0, 0.0012, len(d)) * t * (0.35 + 0.65 * fator)
    return np.maximum(z, Z_MIOLO), local, puxada


def montar_peca(i, p, s, cel_xy, rng):
    """Monta a malha FolhaChao_NN: os contornos, os pontos de dentro, a curvatura, o UV no atlas novo e a cor do vento."""
    polis = p["polis"]
    verts, tris = [], []
    b_total = sum(tris_da_ilha(q) for q in polis)
    sobra = max(0, (TRIS_MAX[p["tipo"]] - b_total) // 2 - 2)
    area_total = sum(area_da_forma(q) for q in polis)
    for laços in polis:
        cota = int(sobra * area_da_forma(laços) / area_total)
        cota = min(cota, max(12, len(laços[0]) // 2))
        vs, ts = triangular(laços, pontos_internos(laços, cota))
        base = sum(len(v) for v in verts)
        verts.append(vs)
        tris += [tuple(base + k for k in t) for t in ts]
    vs = np.vstack(verts)
    x0, y0, x1, y1 = caixa(p["m"])
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0                # o pé: o centro do recorte
    metro = p["lado_m"] / max(x1 - x0, y1 - y0)              # metros por px do atlas de 2048
    xy_m = (vs - np.array([cx, cy])) * metro
    laços_m = [(q - np.array([cx, cy])) * metro for laços in polis for q in laços]
    z, local, puxada = curvatura(xy_m, laços_m, rng, p["tipo"])
    # a conferência do talo: os vértices de parte fina (menos de 5 mm de largura) e a altura deles. A ponta de um
    # lóbulo e o dente da borda também são finos, mas enrolam junto com a parte larga ao lado (de propósito): o talo
    # de verdade é o fino longe da parte larga (mais de RAIO_LARGURA)
    fino = local < 0.0025
    talo = fino & (puxada < 2 * LARG_0)
    p["fino_verts"] = int(fino.sum())
    p["fino_z_max_mm"] = round(float(z[fino].max()) * 1000, 1) if fino.any() else None
    p["talo_verts"] = int(talo.sum())
    p["talo_z_max_mm"] = round(float(z[talo].max()) * 1000, 1) if talo.any() else None
    p["talo_acima_de_9mm"] = int((z[talo] > 0.009).sum())
    ox, oy = p["origem_celula"]
    uv = ((vs - np.array([ox, oy])) * s + np.array(cel_xy)) / TAM
    nome = f"FolhaChao_{i + 1:02d}"
    me = bpy.data.meshes.new(nome)
    me.from_pydata([(float(x), float(y), float(zz)) for (x, y), zz in zip(xy_m, z)], [], tris)
    camada = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        poly.use_smooth = True
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            camada.data[li].uv = (float(uv[vi, 0]), float(uv[vi, 1]))
    me.update()
    o = bpy.data.objects.new(nome, me)
    bpy.context.scene.collection.objects.link(o)
    fase = float(rng.uniform(0, 1))
    c.cor_do_vento(o, lambda _p, _i: (0.0, fase, 0.0))
    return o


def comparar_com_o_alfa(p, s, real=None):
    """A malha contra o alfa > 0,5 de verdade da peça (no atlas de 2048, convertido para px do atlas novo): a fração
    da malha que fica sobre o transparente, o IoU e o erro nos dois sentidos (a aresta da malha até a borda real, e a
    borda real até a malha: o que a silhueta deixou de mostrar)."""
    real = p["real"] if real is None else real
    laços = [q for il in p["polis"] for q in il]
    x0, y0, x1, y1 = caixa(p["m"] | real)
    yy, xx = np.mgrid[y0:y1, x0:x1]
    pts = np.c_[xx.ravel() + 0.5, yy.ravel() + 0.5]
    malha = dentro_da_forma(pts, laços).reshape(y1 - y0, x1 - x0)
    alfa = real[y0:y1, x0:x1]
    sobra = float((malha & ~alfa).sum()) / max(float(malha.sum()), 1.0)
    iou = float((malha & alfa).sum()) / max(float((malha | alfa).sum()), 1.0)
    borda = pontos_da_borda(real)
    ida = desvio_do_poligono(laços, borda) * s
    volta = dist_a_borda(borda, laços) * s
    return {"malha_sobre_transparente": round(sobra, 3), "iou_com_o_alfa": round(iou, 3),
            "erro_malha_ate_borda_real_px": round(ida, 2),
            "erro_borda_real_ate_malha_px": {"max": round(float(volta.max()), 2),
                                             "p95": round(float(np.percentile(volta, 95)), 2),
                                             "acima_de_1_5px": round(float((volta > 1.5).mean()), 3)}}


def construir():
    c.limpar_cena()
    pasta_chao = c.pasta(c.SAIDA, "Chao")
    rng = np.random.default_rng(612)

    pecas = [preparar(r) for r in RECORTES]

    # a escala do atlas novo: a maior que deixa todas as células caberem no 512 (a mesma para todas: a mesma nitidez
    # que o pacote tinha entre as folhas)
    formas = [forma(p, 0.25)[0] for p in pecas]

    def celulas(s):
        return [celula_de(m, s)[2:] for m in formas]

    baixo, alto = 0.12, 0.40
    for _ in range(10):
        meio = (baixo + alto) / 2
        if empacotar(celulas(meio)) is not None:
            baixo = meio
        else:
            alto = meio
    s = baixo * 0.99
    while True:
        for p in pecas:
            p["m"], p["ilhas"], p["polis"], p["eps"], p["fechar_extra"] = contornar(p, s)
        tamanhos = [celula_de(p["m"], s)[2:] for p in pecas]
        posicoes = empacotar(tamanhos)
        if posicoes is not None:
            break
        s *= 0.98       # o fechar extra dos cachos pode ter crescido uma caixa: reduz um pouco e tenta de novo
    print(f"[folhas] escala do atlas novo: {s:.4f} px por px do original")

    # o atlas novo
    atlas = np.zeros((TAM, TAM, 4), np.float32)
    for p, (wc, hc), (ax, ay) in zip(pecas, tamanhos, posicoes):
        cel, origem = textura_da_celula(p, s, p["m"], p["polis"])
        p["origem_celula"] = origem
        p["celula"] = (ax, ay, wc, hc)
        atlas[ay:ay + hc, ax:ax + wc] = cel
    atlas = c.espalhar(atlas, passos=48)
    # o alfa sai todo 1: quem recorta é a malha. Com o alfa do contorno no PNG, o Blender (e a Unity, com o "Alpha Is
    # Transparency" ou um material com recorte) religavam a transparência sozinhos, e o cintilado voltava
    atlas[..., 3] = 1.0
    caminho_png = gravar_png_rgb(atlas, f"{pasta_chao}/FolhasDoChao.png")

    mat = c.material(NOME_MATERIAL, textura=caminho_png, alfa=False, brilho=0.9)

    objs, relatorio = [], []
    for i, p in enumerate(pecas):
        ax, ay, wc, hc = p["celula"]
        o = montar_peca(i, p, s, (ax, ay), rng)
        c.por_material(o, mat)
        objs.append(o)
        # o erro do contorno, em px do atlas novo: contra a forma que virou malha (as duas direções) e contra o alfa de
        # verdade (as duas direções, e quanto da malha cai sobre o transparente)
        laços = [q for il in p["polis"] for q in il]
        borda_forma = pontos_da_borda(p["m"])
        e_forma = max(desvio_do_poligono(laços, borda_forma), desvio_da_borda(laços, borda_forma)) * s
        alfa = comparar_com_o_alfa(p, s)
        if p["cacho"]:
            # o mesmo sem as gavinhas (mais finas que 2 px do atlas novo, uns 4 mm): não cabem numa malha de 160
            # triângulos e já saíam na abertura da forma
            r = max(1, round(ABRIR_CACHO / s))
            alfa["sem_as_gavinhas"] = comparar_com_o_alfa(p, s, dilatar(erodir(p["real"], r), r) & p["real"])
        x0, y0, x1, y1 = p["ret"]
        bx0, by0, bx1, by1 = caixa(p["m"])
        area_real = float(p["real"].sum())
        d = c.contar(o)
        lado = max(d["tamanho_m"][0], d["tamanho_m"][1])
        faixa = FAIXA[p["tipo"]]
        d.update({
            "recorte": p["nome"],
            "tipo": p["tipo"],
            "faixa_de_tamanho_m": list(faixa),
            "tamanho_na_faixa": faixa[0] <= lado <= faixa[1] + 1e-3,
            "atlas_de_origem": p["atlas"],
            # o retângulo da peça no atlas de 2048, em px da imagem (x para a direita, y PARA BAIXO, como num editor)
            "retangulo_px": [x0 + bx0, 2048 - (y0 + by1), x0 + bx1, 2048 - (y0 + by0)],
            "celula_no_atlas_novo": [ax, TAM - (ay + hc), wc, hc],
            "ilhas": len(p["polis"]),
            "buracos": sum(len(il) - 1 for il in p["polis"]),
            "vertices_do_contorno": int(sum(len(q) for q in laços)),
            "erro_contorno_px": round(e_forma, 2),
            "contra_o_alfa": alfa,
            "area_coberta_pelo_alfa": round(float((p["real"] & p["m"]).sum()) / area_real, 3),
            "vaos_fechados_raio_px": round(FECHAR_CACHO + p["fechar_extra"], 2) if p["cacho"] else 0.0,
            "douglas_peucker_px": round(p["eps"], 2),
            # a parte fina (menos de 5 mm de largura) e a altura dela; o talo é a parte fina longe da parte larga
            "fino_vertices": p["fino_verts"],
            "fino_z_max_mm": p["fino_z_max_mm"],
            "talo_vertices": p["talo_verts"],
            "talo_z_max_mm": p["talo_z_max_mm"],
            "talo_acima_de_9mm": p["talo_acima_de_9mm"],
            "lado_real_m": p["lado_m"],
        })
        relatorio.append(d)
        print(f"[folhas] {o.name} {p['nome']}: {d['tris']} tris, {d['ilhas']} ilhas, {d['buracos']} buracos, "
              f"erro {e_forma:.2f} px (dp {p['eps']:.2f}), alfa {alfa}, talo {p['talo_verts']} verts z max "
              f"{p['talo_z_max_mm']} mm ({p['talo_acima_de_9mm']} acima de 9), z {d['z_min']}..{d['z_max']}, "
              f"{d['tamanho_m']}")

    c.exportar_fbx(objs, f"{pasta_chao}/FolhasDoChao.fbx")
    relatorio.append({"nome": "_atlas", "png": caminho_png, "fbx": f"{pasta_chao}/FolhasDoChao.fbx",
                      "escala_px": round(s, 4), "pecas": len(objs),
                      "tris_total": sum(d["tris"] for d in relatorio)})
    c.gravar_relatorio("folhas", relatorio)

    previas(objs)


# ---------------------------------------------------------------- as prévias

def _copia(o, nome, lugar, giro=0.0):
    k = bpy.data.objects.new(nome, o.data)
    bpy.context.scene.collection.objects.link(k)
    k.location = lugar
    k.rotation_euler = (0.0, 0.0, giro)
    return k


def _foto(objs, caminho, **kw):
    bpy.context.view_layer.update()     # sem isto a matrix_world das cópias ainda é a da origem e a câmera erra o alvo
    c.previa(objs, caminho, **kw)
    for k in objs:
        bpy.data.objects.remove(k, do_unlink=True)


def previas(objs):
    random.seed(7)
    for o in objs:
        o.hide_render = True

    # 1) as peças lado a lado (4 por linha)
    lado = [_copia(o, "_lado_" + o.name, ((i % 4) * 0.42, -(i // 4) * 0.42, 0.0)) for i, o in enumerate(objs)]
    _foto(lado, f"{c.PREVIAS}/folhas_pecas.png", com_pessoa=False, angulo=58, distancia=1.9)

    # 2) o chão: 150 cópias espalhadas e giradas em 3 x 3 m, vistas de 3ª pessoa (1,7 m de altura, uns 3 m)
    pesos = [0.35 if r[4] == "cacho" else 1.0 for r in RECORTES]      # os cachos são grandes: menos deles
    chao = [_copia(random.choices(objs, weights=pesos)[0], f"_chao_{n}",
                   (random.uniform(-1.5, 1.5), random.uniform(-1.5, 1.5), 0.0), random.uniform(0, 2 * math.pi))
            for n in range(150)]
    _foto(chao, f"{c.PREVIAS}/folhas_chao.png", com_pessoa=False, distancia=3.0, altura_da_camera=1.7, angulo=33)

    # 3) o close: três folhas e, ao lado, as mesmas com a malha desenhada por cima (o contorno e os triângulos).
    # A câmera do c.previa olha de +X, então a fila das folhas corre em Y (fica na horizontal da foto)
    fio = c.material("_previa_fio", cor=(0.02, 0.02, 0.02), brilho=1.0)
    close = []
    for j, o in enumerate([objs[6], objs[4], objs[11]]):
        close.append(_copia(o, f"_close_{j}", (0.0, j * 0.2, 0.0)))
        w = bpy.data.objects.new(f"_close_fio_{j}", o.data.copy())
        bpy.context.scene.collection.objects.link(w)
        w.location = (0.2, j * 0.2, 0.0)
        mod = w.modifiers.new("fio", "WIREFRAME")
        mod.thickness = 0.0006
        mod.use_replace = True
        w.data.materials.clear()
        w.data.materials.append(fio)
        close.append(w)
        # a folha embaixo do fio, um tiquinho mais baixa (o fio por cima fica visível)
        close.append(_copia(o, f"_close_b_{j}", (0.2, j * 0.2, -0.0006)))
    _foto(close, f"{c.PREVIAS}/folhas_close.png", com_pessoa=False, angulo=89, distancia=0.62)

    # 4) a câmera baixa (10 cm do chão): o talo, o raminho, um cacho e uma folha grande; nada pode aparecer no ar
    cena = bpy.context.scene
    baixo = [_copia(objs[2], "_baixo_0", (-0.22, 0.0, 0.0)), _copia(objs[5], "_baixo_1", (0.02, 0.0, 0.0)),
             _copia(objs[10], "_baixo_2", (0.30, 0.0, 0.0)), _copia(objs[0], "_baixo_3", (0.62, 0.10, 0.0))]
    bpy.ops.mesh.primitive_plane_add(size=20, location=(0, 0, 0))
    chao_b = bpy.context.active_object
    c.por_material(chao_b, c.material("_previa_chao", cor=(0.23, 0.18, 0.12), brilho=1.0))
    sol = bpy.data.objects.new("_baixo_sol", bpy.data.lights.new("_baixo_sol", "SUN"))
    sol.data.energy = 3.5
    sol.rotation_euler = (math.radians(50), math.radians(10), math.radians(30))
    cena.collection.objects.link(sol)
    cam = bpy.data.objects.new("_baixo_cam", bpy.data.cameras.new("_baixo_cam"))
    cam.data.lens = 50
    cena.collection.objects.link(cam)
    cam.location = Vector((0.2, -1.3, 0.10))
    cam.rotation_euler = (Vector((0.2, 0.0, 0.01)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    cena.camera = cam
    cena.render.filepath = f"{c.PREVIAS}/folhas_baixo.png"
    bpy.ops.render.render(write_still=True)
    for k in baixo + [chao_b, sol, cam]:
        bpy.data.objects.remove(k, do_unlink=True)

    for o in objs:
        o.hide_render = False


if __name__ == "__main__":
    construir()
