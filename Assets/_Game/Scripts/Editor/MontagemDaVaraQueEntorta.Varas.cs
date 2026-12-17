using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// (16/12/2026) As 5 varas de pesca (<see cref="Varas"/>): os modelos do Blender (D:\teste blender\Varas, copiados para
    /// Art/Pesca/Varas/Vara_&lt;Nome&gt;.fbx, no formato do Vara.fbx e com as mesmas medidas: a pegada na origem, a carretilha,
    /// o eixo da manivela e a ponta no mesmo lugar) viram as malhas que entortam de cada uma, do mesmo jeito da vara de hoje
    /// (a incomum, que continua a do Vara.fbx e a dos braços do FBX):
    /// <list type="bullet">
    /// <item><b>No corpo:</b> a vara subdividida e pesada na corrente (Art/Pesca/Varas/Vara_QueEntorta_&lt;Nome&gt;.asset) e a
    /// manivela do FBX dela.</item>
    /// <item><b>Nos braços:</b> a malha dos braços do FBX sem a vara de hoje (os triângulos pesados 100% nos ossos "vara" e
    /// "manivela"), com a vara nova no lugar (do espaço do Vara.fbx para o do osso "vara", pelo giro medido na vara de hoje:
    /// a ponta, a carretilha e o lado da manivela) e a manivela nova no osso "manivela"; depois a mesma subdivisão e os
    /// mesmos pesos da corrente (Art/Characters/Jogador/Malhas/FP_Bracos_Vara_&lt;Nome&gt;.asset).</item>
    /// </list>
    /// As malhas vão no <see cref="MalhasDasVaras"/> dos dois prefabs, com o material que brilha da mística. Rode depois da
    /// vara que entorta (Montar a vara de pesca). Menu Zombie City Cleaner > Jogador > Montar as 5 varas.
    /// </summary>
    public static partial class MontagemDaVaraQueEntorta
    {
        const string PastaDasVaras = "Assets/_Game/Art/Pesca/Varas";
        const string MaterialMistico = PastaDasVaras + "/Vara_Mistica.mat";

        static string FbxDaVara(int k) => k == 1 ? MontagemDaVara.FbxDaVara : $"{PastaDasVaras}/Vara_{Varas.Nomes[k]}.fbx";

        [MenuItem("Zombie City Cleaner/Jogador/Montar as 5 varas")]
        public static void MontarAsVaras()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de montar as varas.");
                return;
            }
            AcertarOsFbx();
            string corpo = VarasNoCorpo(), bracos = VarasNosBracos();
            AssetDatabase.SaveAssets();
            Debug.Log($"As 5 varas: o corpo {corpo}; os braços {bracos}.");
        }

        // os FBX novos com a importação do Vara.fbx (a mesma escala e os mesmos eixos)
        static void AcertarOsFbx()
        {
            if (AssetImporter.GetAtPath(MontagemDaVara.FbxDaVara) is not ModelImporter modelo) return;
            for (int k = 0; k < 5; k++)
            {
                if (k == 1 || AssetImporter.GetAtPath(FbxDaVara(k)) is not ModelImporter mi) continue;
                if (mi.globalScale == modelo.globalScale && mi.useFileScale == modelo.useFileScale && mi.bakeAxisConversion == modelo.bakeAxisConversion
                    && mi.materialImportMode == modelo.materialImportMode && mi.importNormals == modelo.importNormals && mi.isReadable == modelo.isReadable
                    && !mi.importAnimation && !mi.importCameras && !mi.importLights) continue;
                mi.globalScale = modelo.globalScale;
                mi.useFileScale = modelo.useFileScale;
                mi.bakeAxisConversion = modelo.bakeAxisConversion;
                mi.materialImportMode = modelo.materialImportMode;
                mi.importNormals = modelo.importNormals;
                mi.isReadable = modelo.isReadable;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.SaveAndReimport();
            }
        }

        static float[] Juntas(float comprimento)
        {
            var juntas = new float[VaraQueEntorta.Ossos];
            float pedaco = (comprimento - Comeco) / VaraQueEntorta.Ossos;
            for (int k = 0; k < juntas.Length; k++) juntas[k] = Comeco + pedaco * k;
            return juntas;
        }

        static Material OMaterialMistico(Material normal)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialMistico);
            if (m == null)
            {
                m = new Material(normal) { name = "Vara_Mistica" };
                AssetDatabase.CreateAsset(m, MaterialMistico);
            }
            else m.CopyPropertiesFromMaterial(normal);
            // o brilho azul: a própria paleta como máscara (os anéis claros brilham mais que o azul-escuro do cabo)
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (m.HasProperty("_EmissionMap") && m.HasProperty("_BaseMap")) m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(0.35f, 0.85f, 1f) * 1.6f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ no corpo

        static string VarasNoCorpo()
        {
            var raiz = PrefabUtility.LoadPrefabContents(PrefabDoCorpo);
            try
            {
                var vara = Achar(raiz.transform, "Vara");
                var ponta = vara != null ? Achar(vara, "Ponta") : null;
                var man = vara != null ? Achar(vara, "Manivela") : null;
                var pele = vara != null ? vara.GetComponent<SkinnedMeshRenderer>() : null;
                if (pele == null || ponta == null) return "sem a vara que entorta no prefab (rode Montar a vara de pesca antes)";
                Vector3 rumo = ponta.localPosition.normalized;
                var juntas = Juntas(ponta.localPosition.magnitude);
                var malhas = raiz.GetComponent<MalhasDasVaras>();
                if (malhas == null) malhas = raiz.AddComponent<MalhasDasVaras>();
                malhas.pele = pele;
                malhas.submalhaDaVara = 0;
                malhas.normal = pele.sharedMaterials[0];
                malhas.mistica = OMaterialMistico(malhas.normal);
                malhas.manivela = man != null ? man.GetComponent<MeshFilter>() : null;
                malhas.malhas = new Mesh[5];
                malhas.manivelas = new Mesh[5];
                malhas.malhas[1] = pele.sharedMesh;
                malhas.manivelas[1] = malhas.manivela != null ? malhas.manivela.sharedMesh : null;
                var relato = new List<string>();
                for (int k = 0; k < 5; k++)
                {
                    if (k == 1) continue;
                    string fbx = FbxDaVara(k);
                    var fonte = MalhaDoFbx(fbx, "Vara");
                    if (fonte == null) { relato.Add($"{Varas.Nomes[k]}: falta {fbx}"); continue; }
                    // conferir: a ponta do FBX novo no lugar da de hoje
                    var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                    var pontaNova = modelo != null ? Achar(modelo.transform, "Ponta") : null;
                    float erro = pontaNova != null ? Vector3.Distance(pontaNova.localPosition, ponta.localPosition) : -1f;
                    var malha = Subdividir(fonte, 0, v => Vector3.Dot(v, rumo), Comeco - Mistura, out _);
                    malha.name = "Vara_QueEntorta_" + Varas.Nomes[k];
                    var vertices = malha.vertices;
                    var pesos = new BoneWeight[vertices.Length];
                    for (int i = 0; i < vertices.Length; i++) pesos[i] = Pesos(Vector3.Dot(vertices[i], rumo), juntas, 0, 1);
                    malha.boneWeights = pesos;
                    malha.bindposes = pele.sharedMesh.bindposes;
                    string caminho = $"{PastaDasVaras}/{malha.name}.asset";
                    Gravar(malha, caminho);
                    malhas.malhas[k] = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
                    malhas.manivelas[k] = MalhaDoFbx(fbx, "Manivela");
                    relato.Add($"{Varas.Nomes[k]}: {vertices.Length} vértices, a ponta a {erro * 100f:0.0} cm da de hoje");
                }
                PrefabUtility.SaveAsPrefabAsset(raiz, PrefabDoCorpo);
                return string.Join("; ", relato);
            }
            finally { PrefabUtility.UnloadPrefabContents(raiz); }
        }

        // ------------------------------------------------------------------ nos braços

        static string VarasNosBracos()
        {
            var fonte = MalhaDoFbx(MontagemDaVara.FbxFP, "FP_Bracos_Vara");
            if (fonte == null) return "sem a malha \"FP_Bracos_Vara\" do FBX";
            var hoje = MalhaDoFbx(MontagemDaVara.FbxDaVara, "Vara");
            var modeloDeHoje = AssetDatabase.LoadAssetAtPath<GameObject>(MontagemDaVara.FbxDaVara);
            if (hoje == null || modeloDeHoje == null) return "sem a vara de hoje (Vara.fbx)";
            var raiz = PrefabUtility.LoadPrefabContents(PrefabDosBracos);
            try
            {
                var pele = raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault();
                if (pele == null) return "sem a malha dos braços";
                var lista = pele.bones.Where(o => o == null || !o.name.StartsWith(VaraQueEntorta.Prefixo)).ToArray();
                if (lista.Length != fonte.bindposes.Length) return "a lista de ossos não bate com a malha do FBX";
                int n = lista.Length;
                int iVara = System.Array.FindIndex(lista, o => o != null && o.name == "vara");
                int iMan = System.Array.FindIndex(lista, o => o != null && o.name == "manivela");
                if (iVara < 0 || iMan < 0) return "sem os ossos \"vara\" e \"manivela\"";
                var osso = lista[iVara];
                var pontaOsso = Achar(osso, "ponta");
                if (pontaOsso == null) return "sem o osso \"ponta\"";
                Vector3 rumo = pontaOsso.localPosition.normalized;
                var juntas = Juntas(pontaOsso.localPosition.magnitude);
                var poses = fonte.bindposes;
                var naVara = poses[iVara];
                var daVara = naVara.inverse;

                // o giro do espaço do Vara.fbx para o do osso "vara", medido na vara de hoje: a ponta, a carretilha e o lado
                // da manivela (os vértices da vara de hoje nos braços, no espaço do osso)
                var pesosDaFonte = fonte.boneWeights;
                var vertsDaFonte = fonte.vertices;
                var naoOsso = new List<Vector3>();
                for (int i = 0; i < vertsDaFonte.Length; i++)
                    if (pesosDaFonte[i].boneIndex0 == iVara && pesosDaFonte[i].weight0 >= 0.999f) naoOsso.Add(naVara.MultiplyPoint3x4(vertsDaFonte[i]));
                var pontaHoje = Achar(modeloDeHoje.transform, "Ponta");
                var manHoje = Achar(modeloDeHoje.transform, "Manivela");
                if (pontaHoje == null || manHoje == null) return "sem a Ponta ou a Manivela no Vara.fbx";
                var manOsso = lista[iMan];
                Vector3 pivoNoOsso = osso.InverseTransformPoint(manOsso.position);
                var giro = Giro(hoje.vertices, pontaHoje.localPosition, manHoje.localPosition, naoOsso, pontaOsso.localPosition, pivoNoOsso);
                // conferir: a vara de hoje levada assim cai em cima da dos braços
                float erro = Erro(hoje.vertices, giro, naoOsso);

                var malhas = raiz.GetComponent<MalhasDasVaras>();
                if (malhas == null) malhas = raiz.AddComponent<MalhasDasVaras>();
                malhas.pele = pele;
                malhas.submalhaDaVara = 1;
                malhas.normal = pele.sharedMaterials.Length > 1 ? pele.sharedMaterials[1] : pele.sharedMaterials[0];
                malhas.mistica = OMaterialMistico(malhas.normal);
                malhas.manivela = null;
                malhas.malhas = new Mesh[5];
                malhas.manivelas = new Mesh[5];
                malhas.malhas[1] = pele.sharedMesh;
                var relato = new List<string> { $"o giro confere com a vara de hoje a {erro * 100f:0.00} cm" };
                for (int k = 0; k < 5; k++)
                {
                    if (k == 1) continue;
                    string fbx = FbxDaVara(k);
                    var vara = MalhaDoFbx(fbx, "Vara");
                    var manivela = MalhaDoFbx(fbx, "Manivela");
                    var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                    var manT = modelo != null ? Achar(modelo.transform, "Manivela") : null;
                    if (vara == null || manivela == null || manT == null) { relato.Add($"{Varas.Nomes[k]}: falta {fbx}"); continue; }
                    var naVaraDoFbx = Matrix4x4.TRS(manT.localPosition, manT.localRotation, manT.localScale);
                    var malha = BracosComAVara(fonte, iVara, iMan, daVara, giro, vara, manivela, naVaraDoFbx);
                    // a mesma subdivisão e os mesmos pesos da vara que entorta
                    malha = Subdividir(malha, 1, v => Vector3.Dot(naVara.MultiplyPoint3x4(v), rumo), Comeco - Mistura, out _);
                    malha.name = "FP_Bracos_Vara_" + Varas.Nomes[k];
                    var vertices = malha.vertices;
                    var pesos = malha.boneWeights;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        var p = pesos[i];
                        if (p.boneIndex0 != iVara || p.weight0 < 0.999f) continue;
                        pesos[i] = Pesos(Vector3.Dot(naVara.MultiplyPoint3x4(vertices[i]), rumo), juntas, iVara, n);
                    }
                    malha.boneWeights = pesos;
                    var novas = new Matrix4x4[n + VaraQueEntorta.Ossos];
                    System.Array.Copy(poses, novas, n);
                    for (int j = 0; j < VaraQueEntorta.Ossos; j++) novas[n + j] = Matrix4x4.Translate(-rumo * juntas[j]) * naVara;
                    malha.bindposes = novas;
                    string caminho = $"Assets/_Game/Art/Characters/Jogador/Malhas/{malha.name}.asset";
                    Gravar(malha, caminho);
                    malhas.malhas[k] = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
                    relato.Add($"{Varas.Nomes[k]}: {vertices.Length} vértices");
                }
                PrefabUtility.SaveAsPrefabAsset(raiz, PrefabDosBracos);
                return string.Join("; ", relato);
            }
            finally { PrefabUtility.UnloadPrefabContents(raiz); }
        }

        /// <summary>
        /// O giro (sem mudar o lugar: a origem é a pegada nos dois) do espaço do Vara.fbx para o do osso "vara": a ponta com a
        /// ponta, a carretilha (o lado de cima: o meio dos vértices em volta dela, fora do eixo) com a carretilha e o lado da
        /// manivela com o lado da manivela (se ele vier trocado, é um espelho).
        /// </summary>
        static Matrix4x4 Giro(Vector3[] doFbx, Vector3 pontaFbx, Vector3 pivoFbx, List<Vector3> noOsso, Vector3 pontaOsso, Vector3 pivoOsso)
        {
            var (t1, c1, l1) = Eixos(doFbx, pontaFbx, pivoFbx);
            var (t2, c2, l2) = Eixos(noOsso, pontaOsso, pivoOsso);
            var a = new Matrix4x4(t1, c1, l1, new Vector4(0, 0, 0, 1));
            var b = new Matrix4x4(t2, c2, l2, new Vector4(0, 0, 0, 1));
            return b * a.transpose;
        }

        static (Vector3 ponta, Vector3 cima, Vector3 lado) Eixos(IEnumerable<Vector3> verts, Vector3 ponta, Vector3 pivo)
        {
            var t = ponta.normalized;
            float zc = Vector3.Dot(pivo, t);
            Vector3 soma = Vector3.zero;
            int quantos = 0;
            foreach (var v in verts)
            {
                float ao = Vector3.Dot(v, t);
                if (Mathf.Abs(ao - zc) > 0.03f) continue;
                soma += v - ao * t;
                quantos++;
            }
            var cima = Vector3.ProjectOnPlane(quantos > 0 ? soma / quantos : Vector3.up, t).normalized;
            var lado = Vector3.Cross(t, cima).normalized;
            if (Vector3.Dot(pivo, lado) < 0f) lado = -lado;   // o lado da manivela
            return (t, cima, lado);
        }

        // a distância média (m) de cada vértice da vara de hoje, levado pelo giro, ao vértice mais perto da vara dos braços
        static float Erro(Vector3[] doFbx, Matrix4x4 giro, List<Vector3> noOsso)
        {
            if (noOsso.Count == 0) return -1f;
            float soma = 0f;
            int n = 0;
            for (int i = 0; i < doFbx.Length; i += 7)
            {
                var p = giro.MultiplyPoint3x4(doFbx[i]);
                float melhor = float.MaxValue;
                foreach (var q in noOsso) melhor = Mathf.Min(melhor, (p - q).sqrMagnitude);
                soma += Mathf.Sqrt(melhor);
                n++;
            }
            return soma / Mathf.Max(1, n);
        }

        /// <summary>
        /// A malha dos braços do FBX sem a vara e a manivela de hoje (os triângulos com os 3 vértices 100% nos ossos delas),
        /// com a vara e a manivela novas na submalha 1: do espaço do Vara.fbx pelo giro para o do osso "vara" e dali, pela
        /// pose de repouso dele, para o da malha; a vara pesa no osso "vara", a manivela no "manivela".
        /// </summary>
        static Mesh BracosComAVara(Mesh fonte, int iVara, int iMan, Matrix4x4 daVara, Matrix4x4 giro, Mesh vara, Mesh manivela, Matrix4x4 manivelaNaVara)
        {
            var pos = new List<Vector3>(fonte.vertices);
            var nor = new List<Vector3>(fonte.normals);
            var tan = new List<Vector4>(fonte.tangents);
            var cor = new List<Color>(fonte.colors);
            var pes = new List<BoneWeight>(fonte.boneWeights);
            var uvs = new List<List<Vector2>>();
            for (int c = 0; c < 8; c++)
            {
                var l = new List<Vector2>();
                fonte.GetUVs(c, l);
                uvs.Add(l);
            }
            bool DaVara(int i) => (pes[i].boneIndex0 == iVara || pes[i].boneIndex0 == iMan) && pes[i].weight0 >= 0.999f;
            var subs = new List<List<int>>();
            for (int s = 0; s < fonte.subMeshCount; s++)
            {
                var tris = fonte.GetTriangles(s);
                var fica = new List<int>();
                for (int i = 0; i < tris.Length; i += 3)
                    if (!(DaVara(tris[i]) && DaVara(tris[i + 1]) && DaVara(tris[i + 2]))) fica.AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
                subs.Add(fica);
            }
            while (subs.Count < 2) subs.Add(new List<int>());
            void Por(Mesh m, Matrix4x4 naVaraDoFbx, int ossoDela)
            {
                var M = daVara * giro * naVaraDoFbx;
                bool espelho = M.determinant < 0f;
                int base0 = pos.Count;
                var v = m.vertices;
                var nn = m.normals;
                var uv = new List<Vector2>();
                m.GetUVs(0, uv);
                for (int i = 0; i < v.Length; i++)
                {
                    pos.Add(M.MultiplyPoint3x4(v[i]));
                    if (nor.Count > 0) nor.Add(i < nn.Length ? M.MultiplyVector(nn[i]).normalized : Vector3.up);
                    if (tan.Count > 0) tan.Add(new Vector4(1, 0, 0, 1));
                    if (cor.Count > 0) cor.Add(Color.white);
                    for (int c = 0; c < uvs.Count; c++)
                        if (uvs[c].Count > 0) uvs[c].Add(c == 0 && i < uv.Count ? uv[i] : Vector2.zero);
                    pes.Add(new BoneWeight { boneIndex0 = ossoDela, weight0 = 1f });
                }
                var t = m.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    if (espelho) subs[1].AddRange(new[] { base0 + t[i], base0 + t[i + 2], base0 + t[i + 1] });
                    else subs[1].AddRange(new[] { base0 + t[i], base0 + t[i + 1], base0 + t[i + 2] });
                }
            }
            Por(vara, Matrix4x4.identity, iVara);
            Por(manivela, manivelaNaVara, iMan);
            var malha = Object.Instantiate(fonte);
            malha.indexFormat = pos.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : malha.indexFormat;
            malha.subMeshCount = subs.Count;
            malha.SetVertices(pos);
            if (nor.Count > 0) malha.SetNormals(nor);
            if (tan.Count > 0) malha.SetTangents(tan);
            if (cor.Count > 0) malha.SetColors(cor);
            for (int c = 0; c < uvs.Count; c++) if (uvs[c].Count > 0) malha.SetUVs(c, uvs[c]);
            malha.boneWeights = pes.ToArray();
            malha.bindposes = fonte.bindposes;
            for (int s = 0; s < subs.Count; s++) malha.SetTriangles(subs[s], s, false);
            malha.RecalculateBounds();
            return malha;
        }
    }
}
