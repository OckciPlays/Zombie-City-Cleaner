using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// O pulo parado (28/11/2026, a pedido do Pedro: "Se eu estiver completamente parado na janela e apertar apenas espaço a
    /// animação que vai fazer é aquela que eu tinha dito"; depois, sem outra parecida no Mixamo: "vamos adaptar a do
    /// subir_caixa"). O "Climbing — Starting To Climb Onto A Box Or Short Fence" (o Subir_Caixa) gira uns 60° para a esquerda,
    /// anda de lado até a caixa, apoia as duas mãos nela (a 0,84 m) e sobe o joelho esquerdo, e para aí. Aqui ele vira o
    /// clipe <see cref="ClipeDoPuloParado"/>:
    /// <list type="bullet">
    /// <item>o Subir_Caixa do quadro <see cref="InicioA"/> ao <see cref="FimA"/> (as mãos e o joelho no obstáculo), um pouco
    /// mais rápido (<see cref="VelocidadeA"/>), com o giro desfeito no quadril (pela média do giro das pernas e do peito): ele
    /// fica de frente para o obstáculo;</item>
    /// <item>uma mistura de <see cref="Mistura"/> quadros até o quadro <see cref="PlantaB"/> do pulo de duas mãos (o
    /// Pular_Janela_Mixamo: as mãos no peitoril e as pernas encolhidas por cima dele): o pé de trás sai do chão e o corpo
    /// sobe;</item>
    /// <item>o resto do pulo de duas mãos, até o pé no chão do outro lado.</item>
    /// </list>
    /// O caminho da raiz (o PuloDaJanela.Parado) sai daqui também: até as mãos chegarem, uma subida suave; com as mãos no
    /// obstáculo, o quanto o quadril anda para elas ficarem paradas; depois delas, o caminho do pulo de duas mãos. A conta vai
    /// para o Console e para Trabalho-Claude/pulos3/parado/caminho.txt (os números entram no PuloDaJanela à mão).
    /// </summary>
    public static class MontagemDoPuloParado
    {
        public const string ClipeDoPuloParado = "Pular_Parado_Mixamo";
        const string Fonte = "Subir_Caixa";
        // (as mãos chegam na altura do obstáculo no 22 e deslizam por cima dele até o 55, logo antes do impulso: elas
        // "firmam" ali, com o quadril a uns 45 cm da face, e quem está colado na janela não precisa recuar)
        const int InicioA = 8, FimA = 56, PlantaA = 55;
        const float VelocidadeA = 1.35f;
        const int Mistura = 9, PlantaB = 12, DoMeioB = 9;
        const float QPS = 30f;
        // o caminho do quadril do pulo de duas mãos (o PuloDaJanela.DuasMaos.frente)
        static readonly float[] FrenteDoPuloB =
        {
            0f, 0.09f, 0.17f, 0.25f, 0.34f, 0.46f, 0.58f, 0.70f, 0.81f, 0.93f, 1.05f, 1.18f,
            1.31f, 1.47f, 1.60f, 1.71f, 1.82f, 1.93f, 2.03f, 2.13f, 2.23f, 2.32f, 2.41f, 2.50f,
        };

        struct Quadro { public float fa, fb, w; }

        [MenuItem("Zombie City Cleaner/Jogador/Montar o clipe do pulo parado")]
        public static void Compor()
        {
            var a = MontagemDoMixamoNoJogador.Clipe(Fonte);
            var b = MontagemDoMixamoNoJogador.Clipe(MontagemDoMixamoNoJogador.ClipeDoPulo);
            if (a == null || b == null)
            {
                Debug.LogError($"[Pulo parado] Falta o {Fonte} ou o {MontagemDoMixamoNoJogador.ClipeDoPulo} (Pôr as animações do Mixamo no jogador).");
                return;
            }
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(MontagemDasArmas.ArtePersonagens + "/Personagem_PrincipalBloco.fbx");
            var go = (GameObject)Object.Instantiate(modelo);
            go.hideFlags = HideFlags.HideAndDontSave;
            try { Compor(a, b, go); }
            finally { Object.DestroyImmediate(go); }
        }

        static void Compor(AnimationClip a, AnimationClip b, GameObject go)
        {
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            // os ossos animados (a rotação de todos e a posição de quem anda)
            var caminhos = new SortedSet<string>();
            var comPosicao = new HashSet<string>();
            foreach (var c in new[] { a, b })
                foreach (var bd in AnimationUtility.GetCurveBindings(c))
                {
                    if (bd.propertyName.StartsWith("m_LocalRotation")) caminhos.Add(bd.path);
                    else if (bd.propertyName.StartsWith("m_LocalPosition")) { caminhos.Add(bd.path); comPosicao.Add(bd.path); }
                }
            var ossos = caminhos.ToDictionary(p => p, p => go.transform.Find(p));
            var faltam = ossos.Where(kv => kv.Value == null).Select(kv => kv.Key).ToList();
            if (faltam.Count > 0) Debug.LogWarning("[Pulo parado] Sem o osso: " + string.Join(", ", faltam));
            var todos = go.GetComponentsInChildren<Transform>(true);
            var repouso = todos.ToDictionary(t => t, t => (t.localPosition, t.localRotation));
            Transform O(string n) => todos.First(t => t.name == n);
            Transform hips = O("hips"), coxaE = O("thigh.L"), coxaD = O("thigh.R"), ombroE = O("upper_arm.L"), ombroD = O("upper_arm.R");
            Transform maoE = O("hand.L"), maoD = O("hand.R"), joelhoE = O("shin.L");

            void Repouso() { foreach (var kv in repouso) { kv.Key.localPosition = kv.Value.localPosition; kv.Key.localRotation = kv.Value.localRotation; } }
            float Giro(Transform e, Transform d)
            {
                var f = Vector3.Cross(d.position - e.position, Vector3.up);
                return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            }
            // o giro do Subir_Caixa no quadro 0 (a referência)
            Repouso();
            a.SampleAnimation(go, 0f);
            float giro0 = (Giro(coxaE, coxaD) + Giro(ombroE, ombroD)) * 0.5f;

            // amostra um clipe num quadro, com o giro desfeito (só o Subir_Caixa), e devolve as poses locais
            Dictionary<string, (Vector3 p, Quaternion r)> Amostra(AnimationClip c, float quadro, bool desgirar)
            {
                Repouso();
                c.SampleAnimation(go, quadro / QPS);
                if (desgirar)
                {
                    float giro = (Mathf.DeltaAngle(giro0, Giro(coxaE, coxaD)) + Mathf.DeltaAngle(giro0, Giro(ombroE, ombroD))) * 0.5f;
                    hips.rotation = Quaternion.AngleAxis(-giro, Vector3.up) * hips.rotation;
                    // a perna esquerda: no Mixamo a caixa estava à esquerda, e a coxa sobe de lado (o joelho a 40 cm para a
                    // esquerda, na altura do quadril). Sem o giro, ela ficava esticada para o lado e para trás; aqui a coxa
                    // gira em volta do quadril até o joelho ir para a frente (10° para a esquerda), na medida em que ela sai
                    // de baixo do corpo: o joelho no peitoril e a canela deitada ao longo dele
                    var joelho = joelhoE.position - coxaE.position;
                    joelho.y = 0f;
                    float longe = Mathf.Clamp01((joelho.magnitude - 0.12f) / 0.15f);
                    if (longe > 0f)
                    {
                        float agora = Mathf.Atan2(joelho.x, joelho.z) * Mathf.Rad2Deg;
                        coxaE.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(agora, -10f) * longe, Vector3.up) * coxaE.rotation;
                    }
                }
                return ossos.Where(kv => kv.Value != null).ToDictionary(kv => kv.Key, kv => (kv.Value.localPosition, kv.Value.localRotation));
            }

            // a linha do tempo
            var quadros = new List<Quadro>();
            for (float fa = InicioA; fa <= FimA + 1e-3f; fa += VelocidadeA) quadros.Add(new Quadro { fa = fa, w = 0f });
            int kPlanta = Mathf.RoundToInt((PlantaA - InicioA) / VelocidadeA);
            float ultimoA = quadros[quadros.Count - 1].fa;
            for (int j = 1; j <= Mistura; j++)
            {
                float s = j / (float)Mistura;
                quadros.Add(new Quadro
                {
                    fa = Mathf.Min(ultimoA + j * VelocidadeA * 0.5f, 68f),
                    fb = Mathf.Lerp(DoMeioB, PlantaB, s),
                    w = s * s * (3f - 2f * s),
                });
            }
            int kB = quadros.Count - 1;   // o quadro PlantaB do pulo de duas mãos
            int ultimoB = Mathf.RoundToInt(b.length * QPS);
            for (int fb = PlantaB + 1; fb <= ultimoB; fb++) quadros.Add(new Quadro { fb = fb, w = 1f });

            // as poses e as mãos
            var poses = new List<Dictionary<string, (Vector3 p, Quaternion r)>>();
            var frenteDaMao = new List<float>();
            var alturaDaMao = new List<float>();
            foreach (var q in quadros)
            {
                Dictionary<string, (Vector3 p, Quaternion r)> pose;
                if (q.w <= 0f) pose = Amostra(a, q.fa, true);
                else if (q.w >= 1f) pose = Amostra(b, q.fb, false);
                else
                {
                    var pa = Amostra(a, q.fa, true);
                    var pb = Amostra(b, q.fb, false);
                    pose = pa.ToDictionary(kv => kv.Key, kv => pb.TryGetValue(kv.Key, out var vb)
                        ? (Vector3.Lerp(kv.Value.p, vb.p, q.w), Quaternion.Slerp(kv.Value.r, vb.r, q.w)) : kv.Value);
                }
                poses.Add(pose);
                // as mãos nesta pose, em relação ao quadril (para a frente: o z do personagem)
                Repouso();
                foreach (var kv in pose) { ossos[kv.Key].localPosition = kv.Value.p; ossos[kv.Key].localRotation = kv.Value.r; }
                frenteDaMao.Add((maoE.position.z + maoD.position.z) * 0.5f - hips.position.z);
                alturaDaMao.Add((maoE.position.y + maoD.position.y) * 0.5f);
            }

            // o clipe
            string caminhoDoClipe = $"{MontagemDoMixamoNoJogador.Pasta}/{ClipeDoPuloParado}.anim";
            var clipe = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminhoDoClipe);
            bool novo = clipe == null;
            if (novo) clipe = new AnimationClip { name = ClipeDoPuloParado };
            else clipe.ClearCurves();
            clipe.frameRate = QPS;
            foreach (var caminho in caminhos)
            {
                if (ossos[caminho] == null) continue;
                var r = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                var p = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                Quaternion antes = poses[0][caminho].r;
                for (int k = 0; k < poses.Count; k++)
                {
                    float t = k / QPS;
                    var v = poses[k][caminho];
                    var qr = v.r;
                    // o mesmo lado da esfera do quadro de antes (q e -q são a mesma rotação; a curva por componente, não)
                    if (Quaternion.Dot(antes, qr) < 0f) qr = new Quaternion(-qr.x, -qr.y, -qr.z, -qr.w);
                    antes = qr;
                    r[0].AddKey(t, qr.x); r[1].AddKey(t, qr.y); r[2].AddKey(t, qr.z); r[3].AddKey(t, qr.w);
                    if (comPosicao.Contains(caminho)) { p[0].AddKey(t, v.p.x); p[1].AddKey(t, v.p.y); p[2].AddKey(t, v.p.z); }
                }
                string[] nr = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
                for (int i = 0; i < 4; i++) Gravar(clipe, caminho, nr[i], r[i]);
                if (comPosicao.Contains(caminho))
                {
                    string[] np = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z" };
                    for (int i = 0; i < 3; i++) Gravar(clipe, caminho, np[i], p[i]);
                }
            }
            var ajustes = AnimationUtility.GetAnimationClipSettings(clipe);
            ajustes.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clipe, ajustes);
            if (novo) AssetDatabase.CreateAsset(clipe, caminhoDoClipe);
            else EditorUtility.SetDirty(clipe);
            AssetDatabase.SaveAssets();

            // o caminho da raiz: antes das mãos, suave; com as mãos no obstáculo (até elas saírem no pulo de duas mãos), o
            // quanto o quadril anda para elas ficarem paradas; depois, o caminho do pulo de duas mãos
            int kSaindo = kB + 3, kPouso = kB + 9, kUltimo = poses.Count - 1;
            const float Aproximacao = 0.35f;
            var frente = new float[poses.Count];
            for (int k = 0; k <= kPlanta; k++)
            {
                float s = k / (float)kPlanta;
                frente[k] = Aproximacao * s * s * (3f - 2f * s);
            }
            for (int k = kPlanta + 1; k <= kSaindo; k++)
                frente[k] = Mathf.Max(frente[k - 1], frente[kPlanta] + (frenteDaMao[kPlanta] - frenteDaMao[k]));
            for (int k = kSaindo + 1; k < poses.Count; k++)
            {
                int fb = Mathf.RoundToInt(quadros[k].fb);
                frente[k] = frente[k - 1] + (FrenteDoPuloB[fb] - FrenteDoPuloB[fb - 1]);
            }
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine($"// o {ClipeDoPuloParado}: {poses.Count} quadros ({poses.Count / QPS:F2} s); as mãos no obstáculo no {kPlanta} (a {alturaDaMao[kPlanta]:F2} m, {frenteDaMao[kPlanta]:F2} à frente do quadril), o pulo de duas mãos a partir do {kB}");
            sb.AppendLine("frente = new[] { " + string.Join(", ", frente.Select(v => v.ToString("0.00", ci) + "f")) + " },");
            sb.AppendLine($"maos = {kPlanta}, maosSaindo = {kSaindo}, pouso = {kPouso}, ultimo = {kUltimo},");
            sb.AppendLine(string.Format(ci, "quadrilNasMaos = {0:0.00}f, quadrilNoPouso = 0.74f, peitoril = {1:0.00}f, depois = 0.92f,", -(frenteDaMao[kPlanta] - 0.08f), alturaDaMao[kPlanta] - 0.03f));
            sb.AppendLine($"subidaAte = {kPlanta}, descidaDe = {kB + 5},");
            sb.AppendLine("// a mão (à frente do quadril, altura) por quadro:");
            for (int k = 0; k < poses.Count; k++)
                sb.AppendLine(string.Format(ci, "{0,3}  A {1,5:F1}  B {2,5:F1}  w {3:F2}  mão {4,6:F2} {5,5:F2}  frente {6,5:F2}", k, quadros[k].fa, quadros[k].fb, quadros[k].w, frenteDaMao[k], alturaDaMao[k], frente[k]));
            System.IO.Directory.CreateDirectory(@"D:\Zombiegame\Trabalho-Claude\pulos3\parado");
            System.IO.File.WriteAllText(@"D:\Zombiegame\Trabalho-Claude\pulos3\parado\caminho.txt", sb.ToString());
            Debug.Log("[Pulo parado] " + sb.ToString().Split('\n')[0]);
        }

        static void Gravar(AnimationClip clipe, string caminho, string propriedade, AnimationCurve curva)
        {
            for (int i = 0; i < curva.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curva, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curva, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clipe, EditorCurveBinding.FloatCurve(caminho, typeof(Transform), propriedade), curva);
        }
    }
}
