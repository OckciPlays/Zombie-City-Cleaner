using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// As animações do Mixamo nos zumbis (26/11/2026, a pedido do Pedro: "zombie crawl", "zombie biting (para alguns ocos
    /// que estão caídos)", "mutant idle", "mutant walking", "mutant run", "mutant right turn 45" para o Brutamonte). Baixadas
    /// do Mixamo sem a malha (Trabalho-Claude/mixamo_26_11_zumbis), cada uma num FBX em Art/Characters/Oco/Mixamo, importado
    /// como Humanoid (o esqueleto do Mixamo vira o avatar), e gravadas no esqueleto de cada zumbi como os outros clipes
    /// (<see cref="Gravar"/>). Os ritmos casam com o chão: o passo de cada clipe é medido no próprio modelo (o pé, ou a mão,
    /// que fica parado no chão, anda para trás em relação ao corpo) e o clipe é esticado até a velocidade em que o jogo o toca.
    /// <list type="bullet">
    /// <item>os Ocos (e os especiais): <b>MorderNoChao</b> (o "Zombie Biting": de quatro, mordendo), no estado novo
    /// "MordendoNoChao" ("Pernas" em 8: o Oco que rasteja ataca mordendo, Zumbi.Mixamo.cs) e nas figuras que devoram os corpos
    /// no Dia 0 (o Oco.controller do Oco de teste); <b>RastejarMixamo</b> (o "Zombie Crawl"), no lugar do Rastejar na árvore do
    /// "Rastejando" (a 0,35 m/s);</item>
    /// <item>o Brutamonte (o NovoBrutamonte): o parado, o andar e o correr do mutante no lugar dos do Oco (o override dele) e
    /// o giro de 45° no estado novo "VirandoNoLugar" ("Pernas" em 9: procurando, parado, ele gira 22°/s).</item>
    /// </list>
    /// (29/11/2026, a etapa 2 do plano do Mixamo: Zumbi.Brutamonte.Mixamo.cs) As ações do Brutamonte, gravadas no lugar (o
    /// andar do clipe sai da pose; o código anda o corpo) e em estados sem transição, onde o código entra: o salto
    /// (BrutoSalto), o tapa (BrutoTapa), o rugido (BrutoRugir), os músculos (BrutoMusculos) e o giro de 90° (BrutoVirar90,
    /// e o espelho dele, BrutoVirar90E, os dois no dobro do ritmo). As mortes ficam para a etapa 3.
    /// Menu Zombie City Cleaner > Zumbis > Gravar as animações do Mixamo (sem remontar); a montagem completa dos zumbis
    /// também as grava (<see cref="ClipesHumanoides"/>, <see cref="GravarClipes"/>, <see cref="ControladorDoZumbi"/>,
    /// <see cref="Sobrepor"/>).
    /// </summary>
    public static partial class MontagemDosZumbis
    {
        const string PastaDoMixamo = "Assets/_Game/Art/Characters/Oco/Mixamo";
        const string ControladorDoOcoDeTeste = "Assets/_Game/Art/Characters/Oco/Oco.controller";
        const string Bruto = "NovoBrutamonte";
        internal const string EstadoDaMordida = "MordendoNoChao";
        const string EstadoDoGiro = "VirandoNoLugar";
        /// <summary>O giro do Brutamonte procurando (Zumbi.Brutamonte.cs, o transform.Rotate) e o do clipe (45° em 1,33 s).</summary>
        const float GiroDoBruto = 22f, GiroDoClipe = 45f / 1.333f;

        // o nome no jogo, o FBX do Mixamo, em laço, o giro fica na raiz (sai do corpo) e a velocidade do jogo em que o clipe
        // casa com o chão (0: não muda o ritmo), medida pelo pé (ou pela mão, no rastejar)
        static readonly (string nome, string fbx, bool loop, bool giroNaRaiz, float velocidade, bool pelasMaos)[] DoMixamo =
        {
            ("MorderNoChao", "Oco_Morder_Chao", true, false, 0f, false),
            ("RastejarMixamo", "Oco_Rastejar", true, false, 0.35f, true),
            // (29/11/2026, a etapa 3) as mortes, tocadas no corpo que cai (CorpoDeZumbi.Morte.cs), com o andar na pose
            ("MorteParaFrente", "Oco_Morte_Frente", false, false, 0f, false),
            ("MorteDeCostas", "Oco_Morte_Costas", false, false, 0f, false),
            // (29/11/2026, a etapa 5) o alerta (na camada das ações) e o descer para comer (os pedaços: Zumbi.Devorar.cs)
            ("Alerta", "Oco_Alerta", false, false, 0f, false),
            ("DescerParaComer", "Oco_Descer_Morder", false, false, 0f, false),
        };
        static readonly (string nome, string fbx, bool loop, bool giroNaRaiz, float velocidade, bool pelasMaos)[] DoMixamoNoBruto =
        {
            ("BrutoParado", "Bruta_Parado", true, false, 0f, false),
            ("BrutoAndar", "Bruta_Andar", true, false, 1.12f, false),
            ("BrutoCorrer", "Bruta_Correr", true, false, 3.8f, false),
            ("BrutoVirar", "Bruta_Virar_D45", true, true, 0f, false),
            // (29/11/2026, a etapa 2) as ações dele
            ("BrutoSalto", "Bruta_Pulo_Ataque", false, false, 0f, false),
            ("BrutoTapa", "Bruta_Golpe", false, false, 0f, false),
            ("BrutoRugir", "Bruta_Rugir", false, false, 0f, false),
            ("BrutoMusculos", "Bruta_Musculos", false, false, 0f, false),
            ("BrutoVirar90", "Bruta_Virar_D90", false, true, 0f, false),
            // (29/11/2026, a etapa 3) a morte dele (de costas), no corpo que cai
            ("BrutoMorte", "Bruta_Morte", false, false, 0f, false),
        };
        /// <summary>(29/11/2026) Os do Oco que o Brutamonte não grava: as mortes (ele tem a dele, a "BrutoMorte"), o alerta e o devorar.</summary>
        static readonly HashSet<string> MortesDoOco = new HashSet<string> { "MorteParaFrente", "MorteDeCostas", "Alerta", "DescerParaComer" };
        /// <summary>
        /// (29/11/2026) Os clipes gravados no lugar: o andar do clipe (o salto anda 1,7 m, o tapa 0,7) sai da pose para a raiz
        /// (o "Bake Into Pose" do XZ desligado); no jogo, o código anda o corpo. A altura fica na pose (o arco do salto).
        /// </summary>
        static readonly HashSet<string> NoLugar = new HashSet<string> { "BrutoSalto", "BrutoTapa", "BrutoRugir", "BrutoMusculos", "BrutoVirar90" };
        /// <summary>(29/11/2026) Os espelhos: o nome no jogo e o clipe de que ele é o espelho (gravado com o estado espelhado).</summary>
        static readonly (string espelho, string fonte)[] Espelhos = { ("BrutoVirar90E", "BrutoVirar90") };
        internal static readonly HashSet<string> ClipesEspelhados = new HashSet<string>(Espelhos.Select(e => e.espelho));
        /// <summary>(29/11/2026) As ações do Brutamonte no controlador (sem transição) e o ritmo de cada estado.</summary>
        static readonly (string nome, float ritmo)[] AcoesDoBruto =
        {
            ("BrutoSalto", 1f), ("BrutoTapa", 1f), ("BrutoRugir", 1f), ("BrutoMusculos", 1f), ("BrutoVirar90", 2f), ("BrutoVirar90E", 2f),
        };
        // no override do Brutamonte: o clipe do Oco (do controlador) e o do mutante no lugar dele
        static readonly (string doOco, string doBruto)[] TrocasDoBruto =
        {
            ("Idle", "BrutoParado"), ("Walk", "BrutoAndar"), ("Chase", "BrutoAndar"), ("Correr", "BrutoCorrer"),
        };

        static IEnumerable<(string nome, bool loop)> ListaDoMixamo(string modelo) =>
            DoMixamo.Where(d => modelo != Bruto || !MortesDoOco.Contains(d.nome))
                    .Concat(modelo == Bruto ? DoMixamoNoBruto : new (string nome, string fbx, bool loop, bool giroNaRaiz, float velocidade, bool pelasMaos)[0])
                    .Select(d => (d.nome, d.loop))
                    .Concat(modelo == Bruto ? Espelhos.Select(e => (e.espelho, false)) : Enumerable.Empty<(string, bool)>());

        /// <summary>Os clipes Humanoid do Mixamo (os que já estão na pasta), pelo nome do jogo.</summary>
        static Dictionary<string, AnimationClip> ClipesHumanoidesDoMixamo()
        {
            var saida = new Dictionary<string, AnimationClip>();
            foreach (var d in DoMixamo.Concat(DoMixamoNoBruto))
            {
                string fbx = $"{PastaDoMixamo}/{d.fbx}.fbx";
                if (!(AssetImporter.GetAtPath(fbx) is ModelImporter imp)) continue;
                var clipe = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => c.name == d.nome);
                bool noLugar = NoLugar.Contains(d.nome);
                bool pronto = clipe != null && imp.animationType == ModelImporterAnimationType.Human && imp.clipAnimations.Length == 1
                              && imp.clipAnimations[0].loopTime == d.loop && imp.clipAnimations[0].lockRootRotation == !d.giroNaRaiz
                              && imp.clipAnimations[0].lockRootPositionXZ == !noLugar;
                if (!pronto)
                {
                    imp.animationType = ModelImporterAnimationType.Human;
                    imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    imp.importAnimation = true;
                    imp.materialImportMode = ModelImporterMaterialImportMode.None;
                    var padrao = imp.defaultClipAnimations;
                    if (padrao.Length == 0)
                    {
                        imp.SaveAndReimport();
                        padrao = imp.defaultClipAnimations;
                    }
                    if (padrao.Length == 0)
                    {
                        Debug.LogError($"[Mixamo] {fbx} sem animação (o arquivo veio inteiro?).");
                        continue;
                    }
                    var c = padrao[0];
                    c.name = d.nome;
                    c.loopTime = d.loop;
                    c.loopPose = d.loop;
                    // no lugar: a altura do quadril fica na pose; o giro também, menos no giro do Brutamonte (o código gira)
                    c.lockRootRotation = !d.giroNaRaiz;
                    c.keepOriginalOrientation = true;
                    c.lockRootHeightY = true;
                    c.keepOriginalPositionY = true;
                    c.lockRootPositionXZ = !noLugar;   // (29/11/2026: no lugar, o andar vai para a raiz e sai)
                    c.keepOriginalPositionXZ = true;
                    imp.clipAnimations = new[] { c };
                    imp.SaveAndReimport();
                    clipe = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(x => x.name == d.nome);
                }
                if (clipe != null) saida[d.nome] = clipe;
            }
            foreach (var (espelho, fonte) in Espelhos)
                if (saida.TryGetValue(fonte, out var c)) saida[espelho] = c;   // (o mesmo clipe; o Gravar espelha)
            return saida;
        }

        /// <summary>A mordida no chão Humanoid, para o Oco.controller do Oco de teste (as figuras do Dia 0), ou null.</summary>
        internal static AnimationClip MordidaHumanoide() =>
            ClipesHumanoidesDoMixamo().TryGetValue("MorderNoChao", out var c) ? c : null;

        /// <summary>
        /// Depois de gravar no modelo: o ritmo de cada clipe com a velocidade do jogo, pelo passo medido nele (o
        /// <see cref="Gravar"/> regrava do zero, então o ajuste não acumula).
        /// </summary>
        static void AjustarORitmoDoMixamo(string modelo, string fbx, Dictionary<string, AnimationClip> gravados)
        {
            // o passo é medido antes dos ajustes do chão: com os braços dobrados (o rastejar), a mão não fica mais parada no chão
            // do mesmo jeito, e a medida errava (o rastejar saía 2,5× mais lento)
            var fatores = new List<(AnimationClip clipe, float fator)>();
            foreach (var d in DoMixamo.Concat(DoMixamoNoBruto))
            {
                if (d.velocidade <= 0f || !gravados.TryGetValue(d.nome, out var clipe)) continue;
                float natural = VelocidadeDoPasso(fbx, clipe, d.pelasMaos);
                if (natural < 0.05f)
                {
                    Debug.LogWarning($"[Mixamo] {modelo}: o passo do {d.nome} não deu para medir; fica no ritmo do Mixamo.");
                    continue;
                }
                float fator = Mathf.Clamp(natural / d.velocidade, 0.4f, 2.5f);
                fatores.Add((clipe, fator));
                if (modelo == Bruto || modelo == Modelos[0])
                    Debug.Log($"[Mixamo] {modelo}: {d.nome} anda {natural:F2} m/s no Mixamo; esticado {fator:F2}× para {d.velocidade:F2} m/s.");
            }
            // as do chão: o corpo para cima do chão (veja AssentarNoChao) e, no rastejar, os braços dobrados para as mãos não
            // entrarem nele (MaosAcimaDoChao)
            foreach (var (nome, contatos, dobrarOsBracos) in NoChao)
                if (gravados.TryGetValue(nome, out var noChao))
                {
                    AssentarNoChao(modelo, fbx, noChao, contatos);
                    if (dobrarOsBracos) MaosAcimaDoChao(modelo, fbx, noChao);
                }
            foreach (var (clipe, fator) in fatores) MudarORitmo(clipe, fator);
        }

        /// <summary>
        /// A velocidade em que o clipe casa com o chão: o pé (ou a mão) mais baixo, parado no chão, anda para trás em relação
        /// ao corpo; a mediana disso no plano (como no Trabalho-Claude/retarget/medir_passos.cs).
        /// </summary>
        static float VelocidadeDoPasso(string fbx, AnimationClip clipe, bool pelasMaos)
        {
            var go = (GameObject)Object.Instantiate(Carregar<GameObject>(fbx));
            try
            {
                // (o Animator com o avatar Humanoid do FBX segura os ossos: sem ele, o SampleAnimation os mexe)
                var animador = go.GetComponent<Animator>();
                if (animador != null) Object.DestroyImmediate(animador);
                var ossos = go.GetComponentsInChildren<Transform>();
                string a = pelasMaos ? "hand.L" : "foot.L", b = pelasMaos ? "hand.R" : "foot.R";
                var apoio = new[] { ossos.FirstOrDefault(t => t.name == a), ossos.FirstOrDefault(t => t.name == b) };
                if (apoio[0] == null || apoio[1] == null) return 0f;
                int q = Mathf.Max(8, Mathf.RoundToInt(clipe.length * 60f));
                var pos = new[] { new Vector3[q + 1], new Vector3[q + 1] };
                for (int i = 0; i <= q; i++)
                {
                    clipe.SampleAnimation(go, clipe.length * i / q);
                    for (int k = 0; k < 2; k++) pos[k][i] = go.transform.InverseTransformPoint(apoio[k].position);
                }
                float minimo = Mathf.Min(pos[0].Min(p => p.y), pos[1].Min(p => p.y));
                float dt = clipe.length / q;
                var vel = new List<float>();
                for (int i = 0; i < q; i++)
                {
                    int k = pos[0][i].y < pos[1][i].y ? 0 : 1;
                    if (pos[k][i].y > minimo + 0.05f || pos[k][i + 1].y > minimo + 0.05f) continue;
                    var d = (pos[k][i + 1] - pos[k][i]) / dt;
                    vel.Add(new Vector2(d.x, d.z).magnitude);
                }
                if (vel.Count < 4) return 0f;
                vel.Sort();
                return vel[vel.Count / 2];
            }
            finally { Object.DestroyImmediate(go); }
        }

        // as animações deitadas e de quatro: o Humanoid guarda os ângulos, não as posições, e no esqueleto do Oco (os braços
        // mais compridos que os do boneco do Mixamo) o corpo afundava no chão: no rastejar, a mão 23 cm e a cabeça 3 cm abaixo
        // o quanto cada osso fica acima do chão, no mínimo (o osso é o pulso, o tornozelo, a base da cabeça: a malha passa dele)
        static readonly (string osso, float folga)[] ContatosComOChao =
        {
            ("hand.L", 0.03f), ("hand.R", 0.03f), ("forearm.L", 0.05f), ("forearm.R", 0.05f), ("foot.L", 0.06f), ("foot.R", 0.06f),
            ("shin.L", 0.07f), ("shin.R", 0.07f), ("head", 0.12f),
        };
        // no rastejar, sem as mãos e os antebraços (26/11/2026, o Pedro: "parece que ele não está encostando no chão, e sim
        // flutuando"): subindo o corpo até as mãos saírem do chão, ele subia 27 cm e flutuava. O corpo sobe só o que a cabeça e
        // as pernas pedem, e os braços dobram (MaosAcimaDoChao)
        static readonly (string osso, float folga)[] ContatosDoRastejar =
        {
            ("foot.L", 0.05f), ("foot.R", 0.05f), ("shin.L", 0.05f), ("shin.R", 0.05f), ("head", 0.05f), ("hips", 0.12f),
        };
        static readonly (string nome, (string osso, float folga)[] contatos, bool dobrarOsBracos)[] NoChao =
        {
            ("MorderNoChao", ContatosComOChao, false), ("RastejarMixamo", ContatosDoRastejar, true),
        };

        /// <summary>
        /// As mãos para cima do chão, dobrando os braços (o <see cref="MaosNoChao"/> da Furia: o braço e o antebraço, um IK de
        /// dois ossos), quadro a quadro, depois do corpo assentado: o giro novo dos dois ossos de cada braço entra no clipe.
        /// </summary>
        static void MaosAcimaDoChao(string modelo, string fbx, AnimationClip clipe)
        {
            var go = (GameObject)Object.Instantiate(Carregar<GameObject>(fbx));
            try
            {
                var animador = go.GetComponent<Animator>();
                if (animador != null) Object.DestroyImmediate(animador);
                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                var maos = smr != null ? MaosNoChao.De(go, smr, modelo) : null;
                if (maos == null)
                {
                    Debug.LogWarning($"[Mixamo] {modelo}: sem os ossos ou a malha das mãos; o {clipe.name} fica sem os braços dobrados.");
                    return;
                }
                var ossos = go.GetComponentsInChildren<Transform>();
                var bracos = new[] { "upper_arm.L", "forearm.L", "upper_arm.R", "forearm.R" }.Select(n => ossos.FirstOrDefault(t => t.name == n)).Where(t => t != null).ToArray();
                string[] eixos = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
                var ligacoes = bracos.Select(b => eixos.Select(e => EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(b, go.transform), typeof(Transform), e)).ToArray()).ToArray();
                var curvas = ligacoes.Select(l => l.Select(b => AnimationUtility.GetEditorCurve(clipe, b)).ToArray()).ToArray();
                if (curvas.Any(c => c.Any(x => x == null || x.length == 0))) return;
                var tempos = curvas[0][0].keys.Select(k => k.time).ToArray();
                var novas = bracos.Select(_ => new Quaternion[tempos.Length]).ToArray();
                for (int i = 0; i < tempos.Length; i++)
                {
                    clipe.SampleAnimation(go, tempos[i]);
                    maos.Aplicar();
                    for (int b = 0; b < bracos.Length; b++)
                    {
                        var q = bracos[b].localRotation;
                        if (i > 0 && Quaternion.Dot(novas[b][i - 1], q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);   // (sem virar do avesso)
                        novas[b][i] = q;
                    }
                }
                for (int b = 0; b < bracos.Length; b++)
                    for (int e = 0; e < 4; e++)
                    {
                        var curva = new AnimationCurve(tempos.Select((t, i) => new Keyframe(t, novas[b][i][e])).ToArray());
                        for (int k = 0; k < curva.length; k++)
                        {
                            AnimationUtility.SetKeyLeftTangentMode(curva, k, AnimationUtility.TangentMode.ClampedAuto);
                            AnimationUtility.SetKeyRightTangentMode(curva, k, AnimationUtility.TangentMode.ClampedAuto);
                        }
                        AnimationUtility.SetEditorCurve(clipe, ligacoes[b][e], curva);
                    }
                EditorUtility.SetDirty(clipe);
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>
        /// O corpo para cima do chão (o chão é a raiz do modelo, onde estão os pés de pé): em cada quadro, o quanto o osso mais
        /// fundo passou da folga dele; isso, suavizado no tempo (o maior de cada janela de ±5 quadros, depois a média dela,
        /// para o corpo não pular), sobe o quadril.
        /// </summary>
        static void AssentarNoChao(string modelo, string fbx, AnimationClip clipe, (string osso, float folga)[] contatosDoClipe)
        {
            var go = (GameObject)Object.Instantiate(Carregar<GameObject>(fbx));
            try
            {
                var animador = go.GetComponent<Animator>();
                if (animador != null) Object.DestroyImmediate(animador);
                var ossos = go.GetComponentsInChildren<Transform>();
                var quadril = ossos.FirstOrDefault(t => t.name == "hips");
                var contatos = contatosDoClipe.Select(c => (t: ossos.FirstOrDefault(o => o.name == c.osso), c.folga)).Where(c => c.t != null).ToArray();
                if (quadril == null || quadril.parent == null || contatos.Length == 0) return;
                string caminho = AnimationUtility.CalculateTransformPath(quadril, go.transform);
                var eixos = new[] { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z" }
                    .Select(p => EditorCurveBinding.FloatCurve(caminho, typeof(Transform), p)).ToArray();
                var curvas = eixos.Select(b => AnimationUtility.GetEditorCurve(clipe, b)).ToArray();
                if (curvas.Any(c => c == null || c.length == 0)) return;
                var tempos = curvas[1].keys.Select(k => k.time).ToArray();
                int n = tempos.Length;
                var falta = new float[n];
                var paraCima = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    clipe.SampleAnimation(go, tempos[i]);
                    float chao = go.transform.position.y, pior = 0f;
                    foreach (var (t, folga) in contatos) pior = Mathf.Max(pior, chao + folga - t.position.y);
                    falta[i] = pior;
                    paraCima[i] = quadril.parent.InverseTransformVector(Vector3.up);
                }
                const int J = 5;
                var maior = new float[n];
                for (int i = 0; i < n; i++)
                    for (int k = -J; k <= J; k++) maior[i] = Mathf.Max(maior[i], falta[((i + k) % n + n) % n]);
                var suave = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float s = 0f;
                    for (int k = -J; k <= J; k++) s += maior[((i + k) % n + n) % n];
                    suave[i] = s / (2 * J + 1);
                }
                if (suave.Max() < 0.005f) return;
                for (int e = 0; e < 3; e++)
                {
                    var chaves = curvas[e].keys;
                    for (int i = 0; i < chaves.Length; i++)
                    {
                        int q = System.Array.BinarySearch(tempos, chaves[i].time);
                        if (q < 0) q = Mathf.Clamp(~q, 0, n - 1);
                        chaves[i].value += paraCima[q][e] * suave[q];
                    }
                    curvas[e].keys = chaves;
                    AnimationUtility.SetEditorCurve(clipe, eixos[e], curvas[e]);
                }
                EditorUtility.SetDirty(clipe);
                if (modelo == Bruto || modelo == Modelos[0])
                    Debug.Log($"[Mixamo] {modelo}: {clipe.name} subiu até {suave.Max() * 100f:F0} cm (no chão: o osso mais fundo passava {falta.Max() * 100f:F0} cm).");
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Estica o clipe no tempo (fator maior que 1: mais lento).</summary>
        static void MudarORitmo(AnimationClip clipe, float fator)
        {
            if (Mathf.Abs(fator - 1f) < 0.01f) return;
            foreach (var b in AnimationUtility.GetCurveBindings(clipe))
            {
                var curva = AnimationUtility.GetEditorCurve(clipe, b);
                var chaves = curva.keys;
                for (int i = 0; i < chaves.Length; i++)
                {
                    chaves[i].time *= fator;
                    chaves[i].inTangent /= fator;
                    chaves[i].outTangent /= fator;
                }
                curva.keys = chaves;
                AnimationUtility.SetEditorCurve(clipe, b, curva);
            }
            EditorUtility.SetDirty(clipe);
        }

        /// <summary>
        /// No controlador dos zumbis (c: os clipes do primeiro modelo; bruto: os do NovoBrutamonte): o rastejar do Mixamo na
        /// árvore do "Rastejando", o estado da mordida no chão ("Pernas" em 8) e o do giro do Brutamonte ("Pernas" em 9).
        /// </summary>
        internal static void EstadosDoMixamo(AnimatorController ctrl, Dictionary<string, AnimationClip> c, Dictionary<string, AnimationClip> bruto)
        {
            var sm = ctrl.layers[0].stateMachine;
            AnimatorState Achar(string nome) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == nome);
            if (c.TryGetValue("RastejarMixamo", out var rastejar) && c.TryGetValue("Rastejar", out var antigo)
                && Achar("Rastejando")?.motion is BlendTree arvore)
            {
                var filhos = arvore.children;
                for (int i = 0; i < filhos.Length; i++)
                    if (filhos[i].motion == antigo) filhos[i].motion = rastejar;
                arvore.children = filhos;
                EditorUtility.SetDirty(arvore);
            }
            void EstadoSemVolta(string nome, Motion clipe, int pernas, float ritmo)
            {
                if (clipe == null) return;
                var e = Achar(nome);
                if (e == null)
                {
                    e = Estado(sm, nome, clipe);
                    var ida = sm.AddAnyStateTransition(e);
                    ida.AddCondition(AnimatorConditionMode.Equals, pernas, "Pernas");
                    ida.canTransitionToSelf = false;
                    ida.hasExitTime = false;
                    ida.duration = 0.2f;
                }
                e.motion = clipe;
                e.speed = ritmo;
                e.writeDefaultValues = false;
            }
            EstadoSemVolta(EstadoDaMordida, c.TryGetValue("MorderNoChao", out var morder) ? morder : null, 8, 1f);
            // (29/11/2026, a etapa 5) o devorar: descer (10), comer (12) e levantar (11), cada um pelo "Pernas", a descida e o
            // levantar como pedaços do "Oco_Descer_Morder" (o começo pelo deslocamento da transição)
            if (c.TryGetValue("DescerParaComer", out var descer) && morder != null)
            {
                float dur = Mathf.Max(0.01f, descer.length);
                EstadoPeloPernas(sm, "DescendoParaComer", descer, 10, 1f, Zumbi.DescerComerDe / dur);
                EstadoPeloPernas(sm, "Comendo", morder, 12, 1f, 0f);
                EstadoPeloPernas(sm, "LevantandoDoChao", descer, 11, Zumbi.RitmoDoLevantarDoComer, Zumbi.LevantarDoComerDe / dur);
            }
            // o alerta, na camada das ações (só o tronco): o código entra nele, e ele volta sozinho para o "Vazio"
            if (c.TryGetValue("Alerta", out var alerta) && ctrl.layers.Length > 1)
            {
                var acoes = ctrl.layers[1].stateMachine;
                var vazio = acoes.states.Select(s => s.state).FirstOrDefault(s => s.name == "Vazio");
                var e = acoes.states.Select(s => s.state).FirstOrDefault(s => s.name == "Alerta");
                if (e == null && vazio != null)
                {
                    e = acoes.AddState("Alerta", new Vector3(300f, 260f, 0f));
                    var volta = e.AddTransition(vazio);
                    volta.hasExitTime = true;
                    volta.exitTime = 0.92f;
                    volta.duration = 0.2f;
                }
                if (e != null)
                {
                    e.motion = alerta;
                    e.writeDefaultValues = false;
                }
            }
            EstadoSemVolta(EstadoDoGiro, bruto != null && bruto.TryGetValue("BrutoVirar", out var virar) ? virar : null, 9, GiroDoBruto / GiroDoClipe);
            // (29/11/2026, a etapa 2) as ações do Brutamonte: sem transição (o "Pernas" em 6), o código entra no estado
            // (Zumbi.Brutamonte.Mixamo.cs); o "Pernas" de antes leva de volta, como na fúria
            if (bruto != null)
                foreach (var (nome, ritmo) in AcoesDoBruto)
                {
                    if (!bruto.TryGetValue(nome, out var clipe) || clipe == null) continue;
                    var e = Achar(nome) ?? Estado(sm, nome, clipe);
                    e.motion = clipe;
                    e.speed = ritmo;
                    e.writeDefaultValues = false;
                }
            EditorUtility.SetDirty(ctrl);
        }

        /// <summary>
        /// (29/11/2026) Um estado da camada base que entra pelo "Pernas" (sem volta: o "Pernas" de antes leva de volta), no
        /// ritmo e começando do ponto (normalizado) do clipe.
        /// </summary>
        static void EstadoPeloPernas(AnimatorStateMachine sm, string nome, Motion clipe, int pernas, float ritmo, float comeco)
        {
            var e = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == nome);
            AnimatorStateTransition ida = null;
            if (e == null)
            {
                e = Estado(sm, nome, clipe);
                ida = sm.AddAnyStateTransition(e);
                ida.AddCondition(AnimatorConditionMode.Equals, pernas, "Pernas");
                ida.canTransitionToSelf = false;
                ida.hasExitTime = false;
                ida.duration = 0.2f;
            }
            else ida = sm.anyStateTransitions.FirstOrDefault(t => t.destinationState == e);
            if (ida != null) ida.offset = Mathf.Clamp01(comeco);
            e.motion = clipe;
            e.speed = ritmo;
            e.writeDefaultValues = false;
        }

        /// <summary>As trocas do override de um modelo para os clipes do Mixamo (do primeiro modelo para os dele; no
        /// Brutamonte, também os do mutante no lugar dos do Oco).</summary>
        static void TrocasDoMixamo(AnimatorOverrideController aoc, string modelo, Dictionary<string, AnimationClip> doPrimeiro, Dictionary<string, AnimationClip> doModelo)
        {
            var trocas = new List<KeyValuePair<AnimationClip, AnimationClip>>(aoc.overridesCount);
            aoc.GetOverrides(trocas);
            var porChave = new Dictionary<AnimationClip, AnimationClip>();
            foreach (var d in DoMixamo)
                if (doPrimeiro.TryGetValue(d.nome, out var a) && doModelo.TryGetValue(d.nome, out var b)) porChave[a] = b;
            if (modelo == Bruto)
                foreach (var (doOco, doBruto) in TrocasDoBruto)
                    if (doPrimeiro.TryGetValue(doOco, out var a) && doModelo.TryGetValue(doBruto, out var b)) porChave[a] = b;
            for (int k = 0; k < trocas.Count; k++)
                if (trocas[k].Key != null && porChave.TryGetValue(trocas[k].Key, out var novo))
                    trocas[k] = new KeyValuePair<AnimationClip, AnimationClip>(trocas[k].Key, novo);
            aoc.ApplyOverrides(trocas);
            EditorUtility.SetDirty(aoc);
        }

        /// <summary>A mordida no chão no Oco.controller (as figuras do Dia 0), sem refazer o resto dele.</summary>
        static void MordidaNoOcoDeTeste(AnimationClip mordida)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControladorDoOcoDeTeste);
            if (ctrl == null || mordida == null) return;
            var sm = ctrl.layers[0].stateMachine;
            var e = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == EstadoDaMordida) ?? sm.AddState(EstadoDaMordida);
            e.motion = mordida;
            EditorUtility.SetDirty(ctrl);
        }

        /// <summary>
        /// Só as animações do Mixamo, sem remontar os zumbis: grava as dos Ocos em cada modelo (e as do mutante no
        /// NovoBrutamonte), ajusta os ritmos, põe os estados no Zombie.controller, as trocas nos overrides e a mordida no
        /// Oco.controller.
        /// </summary>
        [MenuItem("Zombie City Cleaner/Zumbis/Gravar as animações do Mixamo (sem remontar)")]
        public static void GravarAsAnimacoesDoMixamo()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de gravar as animações do Mixamo.");
                return;
            }
            var fontes = ClipesHumanoidesDoMixamo();
            if (!fontes.ContainsKey("MorderNoChao") || !fontes.ContainsKey("RastejarMixamo"))
            {
                Debug.LogError($"[Mixamo] Faltam os FBX do Mixamo em {PastaDoMixamo}.");
                return;
            }
            var porModelo = new Dictionary<string, Dictionary<string, AnimationClip>>();
            foreach (var nome in TodosOsModelos)
            {
                string fbx = FbxDe(nome);
                var humano = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault(a => a.isHuman && a.isValid);
                if (humano == null) throw new System.Exception($"{nome}: sem o avatar Humanoid (monte os zumbis uma vez).");
                var lista = ListaDoMixamo(nome).Where(c => fontes.ContainsKey(c.nome)).ToArray();
                var gravados = Gravar(nome, fbx, humano, fontes, lista);
                AjustarORitmoDoMixamo(nome, fbx, gravados);
                porModelo[nome] = gravados;
            }
            AssetDatabase.SaveAssets();
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controlador);
            if (ctrl == null) throw new System.IO.FileNotFoundException("Falta o controlador dos zumbis (monte os zumbis uma vez)", Controlador);
            var doPrimeiro = ClipesGravados(Modelos[0]);
            EstadosDoMixamo(ctrl, doPrimeiro, porModelo.TryGetValue(Bruto, out var b) ? b : null);
            foreach (var nome in TodosOsModelos.Skip(1))
            {
                var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>($"{Arte}/Zombie_{nome}.overrideController");
                if (aoc == null) continue;
                aoc.runtimeAnimatorController = ctrl;
                TrocasDoMixamo(aoc, nome, doPrimeiro, ClipesGravados(nome));
            }
            MordidaNoOcoDeTeste(fontes["MorderNoChao"]);
            // (29/11/2026, a etapa 3) as mortes nos corpos que caem
            int comMorte = 0;
            foreach (var nome in TodosOsModelos)
            {
                var corpo = AssetDatabase.LoadAssetAtPath<CorpoDeZumbi>($"{Prefabs}/Corpo_{nome}.prefab");
                if (corpo == null || !porModelo.TryGetValue(nome, out var gravados)) continue;
                if (MorteNoCorpo(corpo, nome, gravados)) comMorte++;
                EditorUtility.SetDirty(corpo);
                PrefabUtility.SavePrefabAsset(corpo.gameObject);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Mixamo] As animações do Mixamo gravadas em {porModelo.Count} modelos (o Brutamonte: {(b != null ? "sim" : "não")}); a morte animada em {comMorte} corpos.");
        }

        /// <summary>
        /// (29/11/2026, a etapa 3) As mortes do Mixamo no corpo que cai do modelo (CorpoDeZumbi.Morte.cs): nos Ocos, para a
        /// frente e de costas; no Brutamonte, a dele (de costas). True: tem pelo menos uma.
        /// </summary>
        internal static bool MorteNoCorpo(CorpoDeZumbi corpo, string modelo, Dictionary<string, AnimationClip> clipes)
        {
            if (corpo == null || clipes == null) return false;
            AnimationClip Clipe(string nome) => clipes.TryGetValue(nome, out var c) ? c : null;
            if (modelo == Bruto)
            {
                corpo.morteParaFrente = null;
                corpo.morteDeCostas = Clipe("BrutoMorte");
            }
            else
            {
                corpo.morteParaFrente = Clipe("MorteParaFrente");
                corpo.morteDeCostas = Clipe("MorteDeCostas");
            }
            return corpo.morteParaFrente != null || corpo.morteDeCostas != null;
        }
    }
}
