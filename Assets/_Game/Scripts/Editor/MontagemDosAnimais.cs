using System.IO;
using UnityEditor;
using UnityEngine;
using ZombieCityCleaner.Fauna;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// (14/11/2026) Os animais do Tripo do Gustavo (Blender/Fauna/Animais/Animais.blend, exportados pelo
    /// exportar_unity.py para Art/Fauna/Tripo: &lt;Nome&gt;.fbx, &lt;Nome&gt;_Cor.jpg e o Medidas.json) viram os prefabs
    /// Art/Fauna/Resources/Fauna/Tripo/&lt;Nome&gt;, que o Fauna/ModelosDosBichos carrega (sem o prefab, o bicho sai de
    /// caixas). Um material por bicho (URP Lit, fosco, a textura do Tripo com filtro e mipmap, no máximo 1024), sem o
    /// Animator (a animação ainda é a do código: AnimacaoDoBicho; as ações do Gustavo estão nos FBX como takes, com a
    /// importação de animação desligada até a fase 2) e com as medidas (MedidasDoModelo: os colisores, a boca, a altura).
    /// Menu Zombie City Cleaner > Fauna > Montar os animais do Tripo.
    /// </summary>
    public static class MontagemDosAnimais
    {
        const string Pasta = "Assets/_Game/Art/Fauna/Tripo";
        const string PastaDosPrefabs = "Assets/_Game/Art/Fauna/Resources/Fauna/Tripo";

        [System.Serializable]
        class Osso
        {
            public string nome;
            public float[] pos;
        }

        [System.Serializable]
        class Medida
        {
            public string nome, grupo;
            public float[] corpoCentro, corpoTamanho, cabecaCentro, cabecaTamanho, boca;
            public float altura, comprimento, desvioDoRepouso;
            public int triangulos;
            public Osso[] ossos;
            public string[] acoes;
        }

        [System.Serializable]
        class Lista
        {
            public Medida[] bichos;
        }

        static Vector3 V(float[] a) => a != null && a.Length == 3 ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;

        [MenuItem("Zombie City Cleaner/Fauna/Montar os animais do Tripo")]
        public static void Montar() => Montar(Pasta, PastaDosPrefabs, "_Cor.jpg", false);

        /// <summary>
        /// (15/12/2026) As aves novas do Blender (D:\teste blender\Fauna: o pato, o urubu e a águia, de asa aberta no
        /// repouso e com a ação &lt;Nome&gt;_AsaFechada), em Art/Fauna/Aves, viram os prefabs Resources/Fauna/Aves/&lt;Nome&gt;:
        /// o mesmo dos animais do Tripo e mais a asa fechada (o <see cref="AsasDoModelo"/>), lida da ação.
        /// </summary>
        [MenuItem("Zombie City Cleaner/Fauna/Montar as aves novas")]
        public static void MontarAves() => Montar("Assets/_Game/Art/Fauna/Aves", "Assets/_Game/Art/Fauna/Resources/Fauna/Aves", "_Cor.png", true);

        static void Montar(string Pasta, string PastaDosPrefabs, string sufixoDaCor, bool aves)
        {
            string arq = Pasta + "/Medidas.json";
            if (!File.Exists(arq))
            {
                Debug.LogWarning($"MontagemDosAnimais: falta {arq} (rode o Blender/Fauna/Animais/exportar_unity.py).");
                return;
            }
            var lista = JsonUtility.FromJson<Lista>(File.ReadAllText(arq));
            if (!AssetDatabase.IsValidFolder(PastaDosPrefabs))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(PastaDosPrefabs).Replace('\\', '/'), Path.GetFileName(PastaDosPrefabs));
            int feitos = 0;
            float pior = 0f;
            string doPior = "";
            var relato = new System.Text.StringBuilder();
            foreach (var med in lista.bichos)
            {
                string nome = med.nome, fbx = $"{Pasta}/{nome}.fbx", jpg = $"{Pasta}/{nome}{sufixoDaCor}";
                if (AssetImporter.GetAtPath(fbx) is not ModelImporter mi || AssetImporter.GetAtPath(jpg) is not TextureImporter ti)
                {
                    Debug.LogWarning($"MontagemDosAnimais: falta {fbx} ou {jpg}.");
                    continue;
                }
                // a textura: com filtro e mipmap (a pintura do Tripo), comprimida, no máximo 1024
                if (ti.textureType != TextureImporterType.Default || !ti.sRGBTexture || ti.filterMode != FilterMode.Bilinear || !ti.mipmapEnabled
                    || ti.wrapMode != TextureWrapMode.Clamp || ti.maxTextureSize != 1024 || ti.textureCompression != TextureImporterCompression.Compressed
                    || ti.alphaSource != TextureImporterAlphaSource.None)
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.sRGBTexture = true;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.mipmapEnabled = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.maxTextureSize = 1024;
                    ti.textureCompression = TextureImporterCompression.Compressed;
                    ti.alphaSource = TextureImporterAlphaSource.None;
                    ti.SaveAndReimport();
                }
                // o modelo: sem os materiais do FBX, sem câmera e luz, a animação genérica e (por enquanto) sem os clipes
                if (mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importNormals != ModelImporterNormals.Import || mi.importBlendShapes
                    || mi.importCameras || mi.importLights || mi.animationType != ModelImporterAnimationType.Generic || mi.importAnimation != aves || mi.isReadable)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.importNormals = ModelImporterNormals.Import;
                    mi.importBlendShapes = false;
                    mi.importCameras = false;
                    mi.importLights = false;
                    mi.animationType = ModelImporterAnimationType.Generic;
                    mi.importAnimation = aves;   // as aves: a ação da asa fechada (só lida aqui; o jogo não toca clipes)
                    mi.isReadable = false;
                    mi.SaveAndReimport();
                }

                var textura = AssetDatabase.LoadAssetAtPath<Texture2D>(jpg);
                string caminhoDoMaterial = $"{Pasta}/{nome}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(caminhoDoMaterial);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat, caminhoDoMaterial);
                }
                mat.SetTexture("_BaseMap", textura);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Smoothness", 0.15f);
                mat.SetFloat("_Metallic", 0f);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);

                var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                var inst = (GameObject)Object.Instantiate(modelo);
                inst.name = nome;
                string asas = aves ? AsaFechada(inst, fbx) : "";
                var animador = inst.GetComponent<Animator>();
                if (animador != null) Object.DestroyImmediate(animador);
                int malhas = 0;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = false;
                    malhas++;
                }
                var m = inst.AddComponent<MedidasDoModelo>();
                m.corpoCentro = V(med.corpoCentro);
                m.corpoTamanho = V(med.corpoTamanho);
                m.cabecaCentro = V(med.cabecaCentro);
                m.cabecaTamanho = V(med.cabecaTamanho);
                m.boca = V(med.boca);
                m.altura = med.altura;
                m.comprimento = med.comprimento;

                // conferir: os ossos no lugar do Blender (a frente em +z, o lado L à esquerda: x < 0)
                float desvio = 0f;
                string ladoErrado = "";
                var todos = inst.GetComponentsInChildren<Transform>(true);
                if (med.ossos != null)
                    foreach (var o in med.ossos)
                    {
                        Transform t = null;
                        foreach (var c in todos) if (c.name == o.nome) { t = c; break; }
                        if (t == null) { ladoErrado += $" falta {o.nome};"; continue; }
                        Vector3 aqui = inst.transform.InverseTransformPoint(t.position);
                        desvio = Mathf.Max(desvio, Vector3.Distance(aqui, V(o.pos)));
                        if (o.nome.EndsWith(".L") && aqui.x > 0.005f) ladoErrado += $" {o.nome} à direita;";
                    }
                if (desvio > pior) { pior = desvio; doPior = nome; }
                relato.Append($"\n  {nome}: {med.triangulos} triângulos, {malhas} malha(s), {med.acoes?.Length ?? 0} ações, ossos a {desvio * 100f:0.0} cm do Blender{ladoErrado}{asas}");

                PrefabUtility.SaveAsPrefabAsset(inst, $"{PastaDosPrefabs}/{nome}.prefab");
                Object.DestroyImmediate(inst);
                feitos++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"MontagemDosAnimais: {feitos} de {lista.bichos.Length} animais montados em {PastaDosPrefabs}; o maior desvio dos ossos: {pior * 100f:0.0} cm ({doPior}).{relato}");
        }
    
        /// <summary>
        /// A asa fechada: a ação &lt;Nome&gt;_AsaFechada (um quadro) posta no modelo; os ossos da asa e das penas que mudaram
        /// guardam o giro local no <see cref="AsasDoModelo"/>, e o modelo volta ao repouso (a asa aberta).
        /// </summary>
        static string AsaFechada(GameObject inst, string fbx)
        {
            AnimationClip clipe = null, aberta = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__"))
                {
                    if (c.name.EndsWith("AsaFechada")) clipe = c;
                    else if (c.name.EndsWith("_Aberta")) aberta = c;
                }
            if (clipe == null) return " SEM a ação AsaFechada (asa sempre aberta)";
            // (16/12) o FBX sai do Blender com a pose de uma das ações nos ossos: o repouso (a asa aberta) é a ação Aberta
            if (aberta != null) PorAcao(inst, aberta);
            var todos = inst.GetComponentsInChildren<Transform>(true);
            var antes = new Quaternion[todos.Length];
            var posAntes = new Vector3[todos.Length];
            for (int i = 0; i < todos.Length; i++) { antes[i] = todos[i].localRotation; posAntes[i] = todos[i].localPosition; }
            PorAcao(inst, clipe);
            var ossos = new System.Collections.Generic.List<Transform>();
            var fechada = new System.Collections.Generic.List<Quaternion>();
            for (int i = 0; i < todos.Length; i++)
            {
                var t = todos[i];
                if ((t.name.StartsWith("Asa") || t.name.StartsWith("Pena")) && Quaternion.Angle(antes[i], t.localRotation) > 0.5f)
                {
                    ossos.Add(t);
                    fechada.Add(t.localRotation);
                }
                t.localRotation = antes[i];
                t.localPosition = posAntes[i];
            }
            if (ossos.Count == 0) return " a ação AsaFechada não mexe nas asas";
            var a = inst.AddComponent<AsasDoModelo>();
            a.ossos = ossos.ToArray();
            a.fechada = fechada.ToArray();
            return $", asa fechada em {ossos.Count} ossos";
        }
    
        /// <summary>O giro dos ossos no começo de uma ação, lido direto das curvas (o SampleAnimation não põe a pose no Editor).</summary>
        static void PorAcao(GameObject inst, AnimationClip clipe)
        {
            var giros = new System.Collections.Generic.Dictionary<string, Vector4>();
            foreach (var b in AnimationUtility.GetCurveBindings(clipe))
            {
                if (b.type != typeof(Transform) || !b.propertyName.StartsWith("m_LocalRotation.")) continue;
                var curva = AnimationUtility.GetEditorCurve(clipe, b);
                if (curva == null) continue;
                giros.TryGetValue(b.path, out var q);
                switch (b.propertyName[b.propertyName.Length - 1])
                {
                    case 'x': q.x = curva.Evaluate(0f); break;
                    case 'y': q.y = curva.Evaluate(0f); break;
                    case 'z': q.z = curva.Evaluate(0f); break;
                    case 'w': q.w = curva.Evaluate(0f); break;
                }
                giros[b.path] = q;
            }
            foreach (var par in giros)
            {
                var t = inst.transform.Find(par.Key);
                if (t != null) t.localRotation = new Quaternion(par.Value.x, par.Value.y, par.Value.z, par.Value.w).normalized;
            }
        }
    }
}
