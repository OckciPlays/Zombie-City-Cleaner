using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// Os modelos de verdade dos peixes (16/12/2026, <see cref="PeixesDosModelos"/>): de Art/Pesca/Peixes/&lt;Item&gt;.fbx e
    /// &lt;Item&gt;_Cor.png (copiados de D:\teste blender\Fauna\export\peixes, com o nome do item) para Resources/Peixes:
    /// <list type="bullet">
    /// <item>a malha deitada de lado, como as caixinhas do ItensDaCaca.Peixes.cs: o comprimento em X (a cabeça em +X; no FBX
    /// ela vem em +Z), a grossura em Y (de 0 para cima) e a altura do corpo em Z; o meio do comprimento e da altura no 0;</item>
    /// <item>o material (URP Lit com a textura, em Art/Pesca/Peixes) e o prefab com os dois;</item>
    /// <item>o ícone (128 px por casa da mochila, <see cref="Itens.Tamanho"/>) e a foto (600×500), fotografados na vista dos
    /// ícones (de frente-direita e de cima, ortográfica), com o fundo transparente (fotografado no preto e no branco).</item>
    /// </list>
    /// Menu Zombie City Cleaner > Pesca > Montar os peixes.
    /// </summary>
    public static class MontagemDosPeixes
    {
        const string Fontes = "Assets/_Game/Art/Pesca/Peixes";
        const string Destino = "Assets/_Game/Resources/" + PeixesDosModelos.Pasta;

        [MenuItem("Zombie City Cleaner/Pesca/Montar os peixes")]
        public static void Montar()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de montar os peixes.");
                return;
            }
            if (!AssetDatabase.IsValidFolder(Destino)) AssetDatabase.CreateFolder("Assets/_Game/Resources", PeixesDosModelos.Pasta);
            var relato = new List<string>();
            // (16/12/2026) os peixes pelo item e, depois, os 6 místicos novos (Mistico_<arquivo>, no comprimento de cada um)
            for (int k = 0; k < PeixesDosModelos.Quantos; k++)
            {
                string nome = PeixesDosModelos.Nome(k);
                var (item, comprimento) = PeixesDosModelos.DoModelo(k);
                try { relato.Add(Um(nome, item, comprimento)); }
                catch (System.Exception e) { relato.Add($"{nome}: ERRO {e.Message}"); }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Os peixes:\n" + string.Join("\n", relato));
        }

        static string Um(string nome, Item item, float comprimento)
        {
            string fbx = $"{Fontes}/{nome}.fbx", png = $"{Fontes}/{nome}_Cor.png";
            if (!File.Exists(fbx) || !File.Exists(png)) return $"{nome}: falta {fbx} ou {png}";
            Importacao(fbx, png);
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);

            var malha = Malha(modelo, nome);
            // (16/12/2026) o místico novo vem com 1 m: vai para o comprimento dele (o meio e o chão ficam no lugar)
            if (comprimento > 0f && malha.bounds.size.x > 1e-3f)
            {
                float s = comprimento / malha.bounds.size.x;
                var v = malha.vertices;
                for (int i = 0; i < v.Length; i++) v[i] *= s;
                malha.vertices = v;
                malha.RecalculateBounds();
            }
            string caminhoMalha = $"{Destino}/{nome}_Malha.asset";
            // (por cima da que já existe, sem apagar: o prefab, já carregado, continua apontando para ela)
            var existente = AssetDatabase.LoadAssetAtPath<Mesh>(caminhoMalha);
            if (existente != null)
            {
                EditorUtility.CopySerialized(malha, existente);
                Object.DestroyImmediate(malha);
                EditorUtility.SetDirty(existente);
                malha = existente;
            }
            else
            {
                AssetDatabase.CreateAsset(malha, caminhoMalha);
                malha = AssetDatabase.LoadAssetAtPath<Mesh>(caminhoMalha);
            }

            var material = OMaterial($"{Fontes}/{nome}.mat", tex);

            var go = new GameObject(nome);
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(go, $"{Destino}/{nome}.prefab");
            Object.DestroyImmediate(go);

            var t = Itens.Tamanho(item);
            Fotografar(malha, material, 128 * Mathf.Max(1, t.x), 128 * Mathf.Max(1, t.y), $"{Destino}/Icone_{nome}.png");
            Fotografar(malha, material, 600, 500, $"{Destino}/Foto_{nome}.png");
            var b = malha.bounds.size;
            return $"{nome}: {malha.triangles.Length / 3} triângulos, {b.x:0.00} × {b.y:0.00} × {b.z:0.00} m (comprimento, grossura, altura)";
        }

        static void Importacao(string fbx, string png)
        {
            if (AssetImporter.GetAtPath(fbx) is ModelImporter mi
                && (mi.importAnimation || mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importCameras || mi.importLights || !mi.isReadable))
            {
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importCameras = false;
                mi.importLights = false;
                mi.isReadable = true;
                mi.SaveAndReimport();
            }
            if (AssetImporter.GetAtPath(png) is TextureImporter ti && (ti.maxTextureSize != 1024 || !ti.sRGBTexture))
            {
                ti.maxTextureSize = 1024;
                ti.sRGBTexture = true;
                ti.SaveAndReimport();
            }
        }

        // todas as malhas do FBX no espaço do modelo, com os eixos trocados: (x, y, z) da Unity -> (z, x, y) (um giro: o
        // comprimento, que vem em Z, vai para X; a grossura, de X, para Y; a altura, de Y, para Z)
        static Mesh Malha(GameObject modelo, string nome)
        {
            var pos = new List<Vector3>();
            var nor = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            // (o giro da raiz do FBX conta: é ele que põe o modelo do Blender nos eixos da Unity)
            foreach (var mf in modelo.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh;
                if (m == null) continue;
                var M = mf.transform.localToWorldMatrix;
                int base0 = pos.Count;
                var v = m.vertices;
                var n = m.normals;
                var uv = new List<Vector2>();
                m.GetUVs(0, uv);
                for (int i = 0; i < v.Length; i++)
                {
                    pos.Add(Trocar(M.MultiplyPoint3x4(v[i])));
                    nor.Add(i < n.Length ? Trocar(M.MultiplyVector(n[i])).normalized : Vector3.up);
                    uvs.Add(i < uv.Count ? uv[i] : Vector2.zero);
                }
                bool espelho = M.determinant < 0f;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        tris.Add(base0 + t[i]);
                        tris.Add(base0 + (espelho ? t[i + 2] : t[i + 1]));
                        tris.Add(base0 + (espelho ? t[i + 1] : t[i + 2]));
                    }
                }
            }
            // o meio do comprimento e da altura no 0, a grossura de 0 para cima
            var b = new Bounds(pos[0], Vector3.zero);
            foreach (var p in pos) b.Encapsulate(p);
            var desloca = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            for (int i = 0; i < pos.Count; i++) pos[i] += desloca;
            var malha = new Mesh { name = nome + "_Malha" };   // (o nome do arquivo)
            if (pos.Count > 65000) malha.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            malha.SetVertices(pos);
            malha.SetNormals(nor);
            malha.SetUVs(0, uvs);
            malha.SetTriangles(tris, 0);
            malha.RecalculateBounds();
            malha.RecalculateTangents();
            return malha;
        }

        static Vector3 Trocar(Vector3 p) => new Vector3(p.z, p.x, p.y);

        static Material OMaterial(string caminho, Texture2D tex)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, caminho);
            }
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ o ícone e a foto

        static void Fotografar(Mesh malha, Material material, int largura, int altura, string caminho)
        {
            var cena = EditorSceneManager.NewPreviewScene();
            var rt = new RenderTexture(largura * 2, altura * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                var peixe = new GameObject("peixe");
                peixe.AddComponent<MeshFilter>().sharedMesh = malha;
                peixe.AddComponent<MeshRenderer>().sharedMaterial = material;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(peixe, cena);
                var luz = new GameObject("luz", typeof(Light));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(luz, cena);
                var l = luz.GetComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.25f;
                l.color = new Color(1f, 0.97f, 0.92f);
                // a vista dos ícones (o ItensDaCaca.Desenho): de frente-direita e de cima
                var giro = Quaternion.Euler(28f, -35f, 0f);
                luz.transform.rotation = giro * Quaternion.Euler(18f, -25f, 0f);
                var camGo = new GameObject("camera", typeof(Camera));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, cena);
                var cam = camGo.GetComponent<Camera>();
                cam.scene = cena;
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 50f;
                camGo.transform.rotation = giro;
                // caber com margem: os cantos da malha na tela da câmera
                var paraTela = Quaternion.Inverse(giro);
                float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                foreach (var v in malha.vertices)
                {
                    var p = paraTela * v;
                    x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
                }
                float aspecto = (float)largura / altura;
                float meiaAltura = Mathf.Max((y1 - y0) * 0.5f, (x1 - x0) * 0.5f / aspecto) * 1.12f;
                cam.orthographicSize = meiaAltura;
                cam.aspect = aspecto;
                var meio = giro * new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
                camGo.transform.position = meio - camGo.transform.forward * 10f;
                cam.targetTexture = rt;

                var preto = Ler(cam, rt, Color.black);
                var branco = Ler(cam, rt, Color.white);
                // o fundo transparente: o alfa pela diferença entre o fundo preto e o branco; a cor, a do preto dividida pelo alfa
                var px = new Color[largura * altura];
                for (int y = 0; y < altura; y++)
                    for (int x = 0; x < largura; x++)
                    {
                        // reduz 2×2 -> 1 (a foto foi feita no dobro)
                        Color p = Color.clear, w = Color.clear;
                        for (int dy = 0; dy < 2; dy++)
                            for (int dx = 0; dx < 2; dx++)
                            {
                                int k = (y * 2 + dy) * rt.width + (x * 2 + dx);
                                p += preto[k];
                                w += branco[k];
                            }
                        p /= 4f;
                        w /= 4f;
                        float a = Mathf.Clamp01(1f - ((w.r - p.r) + (w.g - p.g) + (w.b - p.b)) / 3f);
                        px[y * largura + x] = a > 0.004f ? new Color(Mathf.Clamp01(p.r / a), Mathf.Clamp01(p.g / a), Mathf.Clamp01(p.b / a), a) : Color.clear;
                    }
                var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
                tex.SetPixels(px);
                tex.Apply();
                File.WriteAllBytes(caminho, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                cam.targetTexture = null;
            }
            finally
            {
                rt.Release();
                Object.DestroyImmediate(rt);
                EditorSceneManager.ClosePreviewScene(cena);
            }
            AssetDatabase.ImportAsset(caminho);
            if (AssetImporter.GetAtPath(caminho) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        static Color[] Ler(Camera cam, RenderTexture rt, Color fundo)
        {
            cam.backgroundColor = fundo;
            cam.Render();
            var antes = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            t.Apply();
            RenderTexture.active = antes;
            var px = t.GetPixels();
            Object.DestroyImmediate(t);
            return px;
        }
    }
}
