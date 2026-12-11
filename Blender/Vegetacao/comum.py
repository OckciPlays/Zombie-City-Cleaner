# A vegetação nova (06/12/2026): o que todas as partes usam.
#
# As peças vêm do Low-Lying Plant Pack (Jonathan Foust) e dos Mushrooms (DzenGames), lidos do projeto de teste separado
# D:/Zombiegame/TesteVegetacao (os cogumelos passados antes para OBJ, porque o FBX deles é o 6100, que o Blender não lê).
# Nada é escrito no jogo daqui: tudo sai em D:/Zombiegame/Trabalho-Claude/vegetacao/para_o_jogo e só depois é copiado
# para Assets/_Game/Art/Floresta/Rasteiras.
#
# As regras de todas as peças:
# - metros, o pé (a origem) no chão, o alto em +Z (no Blender); o FBX sai com a transformação assada
#   (bake_space_transform), então a MALHA já fica nos eixos da Unity (Y para cima) e o objeto sem giro: a peça é desenhada
#   por instâncias (RenderMeshInstanced), que ignoram o giro do objeto importado;
# - a cor do vértice é a do vento da grama do jogo (Shaders/GramaDensa.shader): R o balanço (0 no pé, 1 na ponta), G a
#   fase (0..1, um valor por haste), B o tremor (0 no pé, 1 nas folhas soltas). Gravada em float e exportada linear;
# - as texturas saem com 512 no máximo, com a cor espalhada nas partes transparentes (sem a borda escura no mipmap).

import json
import math
import os

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

REPO = "D:/Zombiegame/Zombie-City-Cleaner"
TESTE = "D:/Zombiegame/TesteVegetacao/Assets"
PACOTE = TESTE + "/Jonathan Foust"
MALHAS = PACOTE + "/Meshes/"
TEXTURAS = PACOTE + "/Materials/"
COGUMELOS_OBJ = "D:/Zombiegame/Trabalho-Claude/vegetacao/para_o_jogo/cogumelos_obj/"
COGUMELOS_TEX = TESTE + "/Mushrooms/Textures/"
CASCA = REPO + "/Assets/_Game/Art/Floresta/T_Casca_Pinheiro.png"
CASCA_NORMAL = REPO + "/Assets/_Game/Art/Floresta/T_Casca_Pinheiro_Normal.png"

TRABALHO = "D:/Zombiegame/Trabalho-Claude/vegetacao/para_o_jogo"
SAIDA = TRABALHO + "/Rasteiras"          # as pastas Chao, Mato, Flores, Mirtilo, Cogumelos, TroncoCaido
PREVIAS = TRABALHO + "/previas"
RELATORIO = TRABALHO + "/relatorio"     # um JSON por parte

TAM_TEXTURA = 512


def pasta(*partes):
    p = os.path.join(*partes).replace("\\", "/")
    os.makedirs(p, exist_ok=True)
    return p


def limpar_cena():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cena = bpy.context.scene
    cena.unit_settings.system = "METRIC"
    cena.unit_settings.scale_length = 1.0
    return cena


def importar_fbx(nome):
    """Importa um FBX do pacote (pelo nome, sem a extensão) e devolve os objetos de malha novos."""
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=MALHAS + nome + ".fbx")
    return [o for o in bpy.data.objects if o not in antes and o.type == "MESH"]


def importar_obj(nome):
    """Importa um cogumelo já passado para OBJ (Y para cima no arquivo, como a Unity)."""
    antes = set(bpy.data.objects)
    bpy.ops.wm.obj_import(filepath=COGUMELOS_OBJ + nome + ".obj", forward_axis="NEGATIVE_Z", up_axis="Y")
    return [o for o in bpy.data.objects if o not in antes and o.type == "MESH"]


def aplicar(o):
    """Assa a transformação do objeto na malha (o objeto fica na origem, sem giro e escala 1)."""
    o.data.transform(o.matrix_world)
    o.matrix_world = Matrix.Identity(4)
    o.parent = None


def juntar(objs, nome):
    """Junta vários objetos de malha num só (as transformações assadas)."""
    for o in objs:
        aplicar(o)
    if len(objs) == 1:
        objs[0].name = nome
        objs[0].data.name = nome
        return objs[0]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = nome
    o.data.name = nome
    return o


# ---------------------------------------------------------------- as texturas

def ler_imagem(caminho):
    """Lê uma imagem e devolve um array (altura, largura, 4) em float, a linha 0 embaixo (como o Blender)."""
    img = bpy.data.images.load(caminho, check_existing=True)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    return px


def reduzir(px, tam=TAM_TEXTURA):
    """Reduz pela média em blocos (a cor pesada pelo alfa, para a borda não escurecer) até no máximo tam."""
    h, w = px.shape[:2]
    f = max(1, max(h, w) // tam)
    if f == 1:
        return px.copy()
    h2, w2 = h // f, w // f
    p = px[: h2 * f, : w2 * f].reshape(h2, f, w2, f, 4)
    a = p[..., 3:4]
    soma_a = a.sum(axis=(1, 3))
    cor = (p[..., :3] * a).sum(axis=(1, 3)) / np.maximum(soma_a, 1e-6)
    alfa = soma_a / (f * f)
    return np.concatenate([cor, alfa], axis=-1).astype(np.float32)


def espalhar(px, passos=24):
    """Espalha a cor das partes opacas para as transparentes (o alfa não muda), como o Espalhar do GeradorDeGrama."""
    out = px.copy()
    tem = out[..., 3] > 0.02
    cor = out[..., :3] * tem[..., None]
    peso = tem.astype(np.float32)
    for _ in range(passos):
        if tem.all():
            break
        soma = np.zeros_like(cor)
        cont = np.zeros_like(peso)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            soma += np.roll(np.roll(cor, dy, 0), dx, 1)
            cont += np.roll(np.roll(peso, dy, 0), dx, 1)
        novo = (~tem) & (cont > 0)
        cor[novo] = soma[novo] / cont[novo][:, None]
        peso[novo] = 1.0
        tem = tem | novo
    media = out[..., :3][out[..., 3] > 0.5].mean(axis=0) if (out[..., 3] > 0.5).any() else np.array([0.3, 0.35, 0.2])
    cor[~tem] = media
    out[..., :3] = cor
    return out


def gravar_png(px, caminho):
    """Grava o array (linha 0 embaixo) como PNG RGBA de 8 bits, sem gestão de cor (os valores como estão)."""
    h, w = px.shape[:2]
    nome = "grava_" + os.path.basename(caminho)
    img = bpy.data.images.new(nome, w, h, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.pixels[:] = np.clip(px, 0, 1).ravel()
    img.filepath_raw = caminho
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    return caminho


def textura_reduzida(origem, destino, tam=TAM_TEXTURA, com_alfa=True):
    """A textura do pacote reduzida (máx. tam) e com a cor espalhada no transparente. Devolve o caminho gravado."""
    px = reduzir(ler_imagem(origem), tam)
    if com_alfa:
        px = espalhar(px)
    else:
        px[..., 3] = 1.0
    return gravar_png(px, destino)


# ---------------------------------------------------------------- a cor do vento

def cor_do_vento(o, funcao):
    """Grava a cor do vértice do vento: funcao(posicao_local: Vector, indice_do_vertice) -> (r, g, b)."""
    me = o.data
    for a in list(me.color_attributes):
        me.color_attributes.remove(a)
    cor = me.color_attributes.new("Vento", "FLOAT_COLOR", "CORNER")
    valores = {}
    for v in me.vertices:
        valores[v.index] = funcao(v.co, v.index)
    for poly in me.polygons:
        for li in poly.loop_indices:
            r, g, b = valores[me.loops[li].vertex_index]
            cor.data[li].color = (r, g, b, 1.0)
    me.color_attributes.active_color = cor
    me.color_attributes.render_color_index = me.color_attributes.active_color_index
    return cor


def vento_pela_altura(o, fase=None, tremor_max=0.6, curva=1.0):
    """O vento mais comum: R e B pela altura relativa (curva > 1 deixa o pé mais firme), G uma fase só (0..1)."""
    zs = [v.co.z for v in o.data.vertices]
    z0, z1 = min(zs), max(zs)
    alto = max(z1 - max(z0, 0.0), 1e-4)
    f = (hash(o.name) % 1000) / 1000.0 if fase is None else fase

    def cor(p, _i):
        t = max(0.0, min(1.0, (p.z - max(z0, 0.0)) / alto)) ** curva
        return (t, f, t * tremor_max)

    return cor_do_vento(o, cor)


# ---------------------------------------------------------------- o material (só para as prévias; a Unity faz os dela)

def material(nome, textura=None, alfa=False, cor=(0.5, 0.5, 0.5), brilho=0.9):
    """Um material simples, com o nome que a Unity vai casar. A textura (PNG) e o recorte do alfa só servem às prévias."""
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = brilho
    bsdf.inputs["Base Color"].default_value = (*cor, 1.0)
    if textura:
        tex = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None) or nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(textura, check_existing=True)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        if alfa:
            nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
            try:
                m.surface_render_method = "DITHERED"
            except (AttributeError, TypeError):
                pass
    m.use_backface_culling = False
    return m


def por_material(o, m):
    o.data.materials.clear()
    o.data.materials.append(m)


# ---------------------------------------------------------------- as contas e o relatório

def contar(o):
    dg = bpy.context.evaluated_depsgraph_get()
    me = o.evaluated_get(dg).to_mesh()
    me.calc_loop_triangles()
    ws = [o.matrix_world @ v.co for v in me.vertices]
    mn = [min(w[i] for w in ws) for i in range(3)] if ws else [0, 0, 0]
    mx = [max(w[i] for w in ws) for i in range(3)] if ws else [0, 0, 0]
    d = {
        "nome": o.name,
        "tris": len(me.loop_triangles),
        "verts": len(me.vertices),
        "tamanho_m": [round(mx[i] - mn[i], 4) for i in range(3)],
        "z_min": round(mn[2], 4),
        "z_max": round(mx[2], 4),
        "materiais": [s.material.name for s in o.material_slots if s.material],
        "uvs": len(me.uv_layers),
        "cor_do_vento": [a.name for a in me.color_attributes],
    }
    o.evaluated_get(dg).to_mesh_clear()
    return d


def gravar_relatorio(parte, itens):
    pasta(RELATORIO)
    with open(f"{RELATORIO}/{parte}.json", "w", encoding="utf-8") as fh:
        json.dump(itens, fh, indent=1, ensure_ascii=False)


# ---------------------------------------------------------------- o FBX

def exportar_fbx(objs, caminho):
    """Exporta só estes objetos, no formato das peças por instância: a malha nos eixos da Unity (Y para cima), sem giro
    no objeto, metros, a cor do vértice linear, sem animação e sem as texturas dentro."""
    pasta(os.path.dirname(caminho))
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=caminho, use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
        axis_forward="-Z", axis_up="Y",
        bake_anim=False, mesh_smooth_type="FACE", use_mesh_modifiers=True,
        colors_type="LINEAR", prioritize_active_color=True,
        path_mode="STRIP", embed_textures=False, add_leaf_bones=False,
    )
    return caminho


# ---------------------------------------------------------------- as prévias

def _motor(cena):
    """EEVEE (com a transparência recortada); se não der no segundo plano, o Workbench com a textura."""
    for nome in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            cena.render.engine = nome
            return nome
        except TypeError:
            continue
    cena.render.engine = "BLENDER_WORKBENCH"
    cena.display.shading.color_type = "TEXTURE"
    return "BLENDER_WORKBENCH"


def previa(objs, caminho, distancia=None, altura_da_camera=None, com_pessoa=True, chao=True, angulo=35.0):
    """Uma foto 640x400 dos objetos, com o chão marrom, o sol e (se com_pessoa) a cápsula de 1,80 m ao lado."""
    cena = bpy.context.scene
    cena.render.resolution_x, cena.render.resolution_y = 640, 400
    cena.render.resolution_percentage = 100
    cena.render.image_settings.file_format = "PNG"
    cena.view_settings.view_transform = "Standard"
    _motor(cena)
    extras = []
    cantos = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    mn = Vector([min(c[i] for c in cantos) for i in range(3)])
    mx = Vector([max(c[i] for c in cantos) for i in range(3)])
    centro = (mn + mx) / 2
    tam = max((mx - mn).length, 0.1)
    if chao:
        bpy.ops.mesh.primitive_plane_add(size=max(6.0, tam * 4), location=(centro.x, centro.y, 0.0))
        p = bpy.context.active_object
        por_material(p, material("_previa_chao", cor=(0.23, 0.18, 0.12), brilho=1.0))
        extras.append(p)
    if com_pessoa:
        bpy.ops.mesh.primitive_cylinder_add(radius=0.22, depth=1.8, location=(mx.x + 0.5, centro.y, 0.9))
        c = bpy.context.active_object
        por_material(c, material("_previa_pessoa", cor=(0.55, 0.55, 0.6), brilho=0.8))
        extras.append(c)
        cantos += [c.matrix_world @ Vector(k) for k in c.bound_box]
        mn = Vector([min(k[i] for k in cantos) for i in range(3)])
        mx = Vector([max(k[i] for k in cantos) for i in range(3)])
        centro = (mn + mx) / 2
        tam = (mx - mn).length
    sol = bpy.data.objects.new("_previa_sol", bpy.data.lights.new("_previa_sol", "SUN"))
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
    cam = bpy.data.objects.new("_previa_cam", bpy.data.cameras.new("_previa_cam"))
    cam.data.lens = 40
    cena.collection.objects.link(cam)
    extras.append(cam)
    d = distancia or tam * 1.35 + 0.4
    a = math.radians(angulo)
    alvo = centro
    cam.location = alvo + Vector((d * 0.55, -d * math.cos(a), altura_da_camera if altura_da_camera is not None else d * math.sin(a)))
    direcao = alvo - cam.location
    cam.rotation_euler = direcao.to_track_quat("-Z", "Y").to_euler()
    cena.camera = cam
    cena.render.filepath = caminho
    pasta(os.path.dirname(caminho))
    bpy.ops.render.render(write_still=True)
    for e in extras:
        bpy.data.objects.remove(e, do_unlink=True)
    return caminho
