using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// A vitrine do kit da fazenda (11/12/2026, a Parte C, lote 1: o módulo K; o projeto, seção 11): monta na cena aberta um
    /// objeto "Vitrine do kit (não salvar)" (HideFlags.DontSave: não vai para a cena salva) com todas as peças do
    /// <see cref="KitDaFazenda.Catalogo"/> lado a lado, em fileiras, cada uma com o nome em cima; as silhuetas com o
    /// ClimaParticula; e as 6 malhas do milho do Cidade_Arvores.fbx. Faz o teste das cores (monta tudo e para com o nome da cor
    /// que a Paleta não tem) e escreve no Console "[Fazendas] Kit: peça T triângulos, V vértices", com a caixa e o teto. Não
    /// salva a cena. As fotos são da sessão principal (o T1). Recusa no Play.
    /// </summary>
    [InitializeOnLoad]
    public static class KitDaFazendaNoEditor
    {
        // os objetos DontSave sobrevivem à entrada no Play: a vitrine (com as caixas de colisão) sai sozinha antes do Play
        static KitDaFazendaNoEditor()
        {
            EditorApplication.playModeStateChanged += estado =>
            {
                if (estado == PlayModeStateChange.ExitingEditMode && Existe())
                {
                    Tirar();
                    Debug.Log("[Fazendas] Kit: a vitrine saiu antes do Play.");
                }
            };
        }

        static bool Existe() => Resources.FindObjectsOfTypeAll<GameObject>().Any(g => g != null && g.name == Nome && g.transform.parent == null && !EditorUtility.IsPersistent(g));

        public const string Nome = "Vitrine do kit (não salvar)";
        static readonly string[] Filas = { "celeiros", "torres", "campo", "pequenas", "milho", "silhuetas" };
        static readonly string[] MalhasDoMilho = { "Milho_A", "Milho_A_Longe1", "Milho_A_Longe2", "Milho_B", "Milho_B_Longe1", "Milho_B_Longe2" };

        [MenuItem("Zombie City Cleaner/Lakewood/Parte C: a vitrine do kit da fazenda", false, 45)]
        public static void Menu() => Montar();

        [MenuItem("Zombie City Cleaner/Lakewood/Parte C: tirar a vitrine do kit da fazenda", false, 45)]
        public static void MenuTirar() => Tirar();

        /// <summary>
        /// Monta a vitrine (tira a de antes) em 'onde' (null: no chão debaixo do meio da Scene View, ou na origem) e devolve o
        /// resumo (o mesmo do Console), ou null se não montou.
        /// </summary>
        public static string Montar(Vector3? onde = null)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Fazendas] Kit: saia do Play antes de montar a vitrine.");
                return null;
            }
            Tirar();
            // o teste das cores: monta tudo; uma cor que a Paleta não tem para aqui, com o nome dela
            List<PecaDoKit> pecas;
            try
            {
                pecas = KitDaFazenda.Catalogo();
            }
            catch (KeyNotFoundException e)
            {
                Debug.LogError($"[Fazendas] Kit: o teste das cores FALHOU: {e.Message}");
                return null;
            }
            var origem = onde ?? Lugar();
            var raiz = new GameObject(Nome) { hideFlags = HideFlags.DontSave };
            raiz.transform.position = origem;
            var material = MaterialDasPecas();
            var materialDaSilhueta = MaterialDaSilhueta();
            var resumo = new StringBuilder();
            resumo.Append($"[Fazendas] Kit: o teste das cores passou ({pecas.Count} peças, todas as cores na Paleta).");
            int acima = 0;
            float z = 0f;
            foreach (var fila in Filas)
            {
                float x = 0f, fundo = 0f;
                foreach (var p in pecas.Where(q => q.Fila == fila))
                {
                    Bounds caixa;
                    GameObject go;
                    if (p.Silhueta != null)
                    {
                        caixa = p.Silhueta.Limites;
                        go = Objeto(p.Nome, p.Silhueta.ParaMesh(p.Nome), materialDaSilhueta, raiz.transform);
                    }
                    else
                    {
                        var mesh = p.Malha.ParaMesh(p.Nome);
                        caixa = mesh.bounds;
                        go = Objeto(p.Nome, mesh, material, raiz.transform);
                        if (p.Extra != null)
                        {
                            var extra = Objeto(p.Nome + ": a peça à parte", p.Extra.ParaMesh(p.Nome + " (à parte)"), material, go.transform);
                            extra.transform.localPosition = p.ExtraEm.GetColumn(3);
                            extra.transform.localRotation = p.ExtraEm.rotation;
                        }
                        // as caixas de colisão, para conferir (sem renderizar: só o gizmo do BoxCollider)
                        foreach (var (meio, tam, giro) in p.Colisao)
                        {
                            var c = new GameObject("colisão") { hideFlags = HideFlags.DontSave };
                            c.transform.SetParent(go.transform, false);
                            c.transform.localPosition = meio;
                            c.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
                            c.AddComponent<BoxCollider>().size = tam;
                        }
                    }
                    // lado a lado: a peça começa onde a anterior terminou, com 3 m de folga
                    float largura = Mathf.Max(1f, caixa.size.x);
                    go.transform.localPosition = new Vector3(x - caixa.min.x, 0f, z - caixa.min.z);
                    x += largura + 3f;
                    fundo = Mathf.Max(fundo, caixa.size.z);
                    Etiqueta(go.transform, p.Nome, caixa);
                    bool passou = p.Teto > 0 && p.Triangulos > p.Teto;
                    if (passou) acima++;
                    string linha = $"[Fazendas] Kit: {p.Nome} {p.Triangulos} triângulos, {p.Vertices} vértices, a caixa {caixa.size.x:F2} × {caixa.size.y:F2} × {caixa.size.z:F2} m (o projeto: {p.Medida}; o teto {p.Teto}){(passou ? " ACIMA DO TETO" : "")}.";
                    if (passou) Debug.LogWarning(linha);
                    else Debug.Log(linha);
                    resumo.Append('\n').Append(linha);
                }
                z += fundo + 8f;
            }
            // as 6 malhas do milho do FBX (para o teto do milharal do C3)
            z += MilhoDoFbx(raiz.transform, z, resumo);
            resumo.Append($"\n[Fazendas] Kit: a vitrine montada em {origem.x:F0}; {origem.y:F0}; {origem.z:F0} ({pecas.Count} peças; {acima} acima do teto). Não salve a cena.");
            Debug.Log(resumo.ToString());
            Enquadrar(raiz);
            return resumo.ToString();
        }

        /// <summary>Tira a vitrine (e as malhas e os materiais dela).</summary>
        public static void Tirar()
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go == null || go.name != Nome || go.transform.parent != null || EditorUtility.IsPersistent(go)) continue;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && (mf.sharedMesh.hideFlags & HideFlags.DontSave) != 0 && !EditorUtility.IsPersistent(mf.sharedMesh))
                        Object.DestroyImmediate(mf.sharedMesh);   // (a revisão do K: nunca as malhas do FBX do milho)
                foreach (var tm in go.GetComponentsInChildren<MeshRenderer>(true))
                    if (tm.sharedMaterial != null && (tm.sharedMaterial.hideFlags & HideFlags.DontSave) != 0 && !EditorUtility.IsPersistent(tm.sharedMaterial))
                        Object.DestroyImmediate(tm.sharedMaterial);
                Object.DestroyImmediate(go);
            }
        }

        // no chão debaixo do meio da Scene View (um raio de cima), ou nele mesmo; sem a Scene View, a origem
        static Vector3 Lugar()
        {
            var sv = SceneView.lastActiveSceneView;
            if (sv == null) return Vector3.zero;
            var p = sv.pivot;
            if (Physics.Raycast(p + Vector3.up * 500f, Vector3.down, out var hit, 2000f)) p = hit.point;
            return p;
        }

        static void Enquadrar(GameObject raiz)
        {
            var sv = SceneView.lastActiveSceneView;
            if (sv == null) return;
            var rs = raiz.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            sv.Frame(b, false);
        }

        static GameObject Objeto(string nome, Mesh mesh, Material material, Transform pai)
        {
            mesh.hideFlags = HideFlags.DontSave;
            var go = new GameObject(nome) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(pai, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            return go;
        }

        // o nome em cima da peça (um TextMesh virado para -z, o lado de onde se olha a vitrine)
        static void Etiqueta(Transform peca, string texto, Bounds caixa)
        {
            var go = new GameObject("nome") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(peca, false);
            go.transform.localPosition = new Vector3(caixa.center.x, caixa.max.y + 0.8f, caixa.min.z);
            var t = go.AddComponent<TextMesh>();
            t.text = texto;
            t.anchor = TextAnchor.LowerCenter;
            t.alignment = TextAlignment.Center;
            t.fontSize = 64;
            t.characterSize = Mathf.Clamp(caixa.size.x * 0.012f, 0.025f, 0.12f);
            t.color = Color.white;
            var fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fonte != null)
            {
                t.font = fonte;
                go.GetComponent<MeshRenderer>().sharedMaterial = fonte.material;
            }
        }

        // o material das casas (o atlas da Paleta, com o abandono); sem ele, um Lit com a Paleta
        static Material MaterialDasPecas()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(TexturasDoAbandono.MaterialDasCasas);
            if (m != null) return m;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var novo = new Material(lit != null ? lit : Shader.Find("Standard")) { name = "Kit (Paleta)", hideFlags = HideFlags.DontSave };
            var paleta = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Paleta.png");
            if (paleta != null) novo.SetTexture("_BaseMap", paleta);
            Debug.LogWarning($"[Fazendas] Kit: sem o {TexturasDoAbandono.MaterialDasCasas}; a vitrine usa um Lit com a Paleta.");
            return novo;
        }

        // a silhueta como o C2c vai desenhar (o projeto, 9.4): o ClimaParticula com a cor branca, a luz da cena, sem misturar
        static Material MaterialDaSilhueta()
        {
            var shader = Shader.Find("ZombieCityCleaner/ClimaParticula");
            if (shader == null)
            {
                Debug.LogWarning("[Fazendas] Kit: o shader ZombieCityCleaner/ClimaParticula não foi achado; as silhuetas vão sem material.");
                return null;
            }
            var m = new Material(shader) { name = "Silhueta (vitrine)", hideFlags = HideFlags.DontSave };
            m.SetColor("_Cor", Color.white);
            m.SetFloat("_Forma", 1f);
            m.SetFloat("_Luz", 1f);
            m.SetFloat("_Neblina", 0f);
            m.SetFloat("_Origem", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_Destino", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
            return m;
        }

        // as 6 malhas do milho do Cidade_Arvores.fbx, numa fileira, com os triângulos de cada uma no log; devolve o fundo usado
        static float MilhoDoFbx(Transform raiz, float z, StringBuilder resumo)
        {
            // (a revisão do K: o primeiro de cada nome; o ToDictionary lançava com dois nomes iguais no FBX)
            var fbx = new Dictionary<string, Mesh>();
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(MontagemDoMundo.FbxDasArvores).OfType<Mesh>())
                if (m != null && !fbx.ContainsKey(m.name)) fbx.Add(m.name, m);
            var vegetacao = AssetDatabase.LoadAssetAtPath<Material>(MontagemDoMundo.MaterialDaVegetacao);
            float x = 0f;
            int achadas = 0;
            foreach (var nome in MalhasDoMilho)
            {
                string linha;
                if (!fbx.TryGetValue(nome, out var mesh))
                    linha = $"[Fazendas] Kit: {nome}: NÃO ACHADA no {MontagemDoMundo.FbxDasArvores} (o milharal usa o pé feito em código).";
                else
                {
                    achadas++;
                    long tris = 0;
                    for (int s = 0; s < mesh.subMeshCount; s++) tris += mesh.GetIndexCount(s) / 3;
                    linha = $"[Fazendas] Kit: {nome} {tris} triângulos, {mesh.vertexCount} vértices, a caixa {mesh.bounds.size.x:F2} × {mesh.bounds.size.y:F2} × {mesh.bounds.size.z:F2} m (o FBX; 4.000 pés deste = {tris * 4000 / 1000} mil triângulos).";
                    var go = new GameObject(nome) { hideFlags = HideFlags.DontSave };
                    go.transform.SetParent(raiz, false);
                    go.transform.localPosition = new Vector3(x, 0f, z);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = vegetacao;
                    Etiqueta(go.transform, nome, mesh.bounds);
                    x += Mathf.Max(1.5f, mesh.bounds.size.x) + 1.5f;
                }
                Debug.Log(linha);
                resumo.Append('\n').Append(linha);
            }
            if (achadas == 0) Debug.LogWarning("[Fazendas] Kit: nenhuma malha do milho no FBX: o C3 usa o KitDaFazenda.PeDeMilho.");
            return 4f;
        }
    }
}
