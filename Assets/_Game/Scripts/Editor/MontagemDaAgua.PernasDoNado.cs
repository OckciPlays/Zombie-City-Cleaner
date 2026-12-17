using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// As pernas do corpo na água (16/12/2026, a pedido: "as pernas abrem demais, parece um sapo"). O Nadar e o Boiar do
    /// <c>Blender/agua_animacoes.py</c> faziam a pernada de peito (os joelhos a 0,73 m um do outro, quase 4 vezes o
    /// quadril) e um agachamento aberto parado. Aqui só as curvas das pernas (coxa, canela, pé e dedos, nos dois lados)
    /// dos clipes <c>Personagens/Agua/Nadar.anim</c> e <c>Boiar.anim</c> são reescritas; os braços, o tronco e o quadril
    /// ficam como vieram do Blender.
    /// <list type="bullet">
    /// <item>Nadar: a pernada alternada de crawl, de 6 tempos (3 batidas de cada perna por braçada de 1,2 s): as pernas
    /// juntas, a coxa subindo e descendo a partir do quadril, o joelho dobrando um pouco antes da batida para baixo e
    /// esticando nela, os pés esticados para trás com os dedões para dentro.</item>
    /// <item>Boiar: as pernas juntas pedalando devagar, uma de cada vez (2 voltas de cada perna no clipe de 2 s).</item>
    /// </list>
    /// As poses partem do repouso do <c>Personagem_PrincipalBloco.fbx</c> (as pernas em pé) e giram nos eixos do corpo
    /// medidos nele (o lado, de uma coxa à outra; a frente; o joelho e o pé no X do osso). Cada movimento é uma senoide com
    /// um número inteiro de voltas no clipe: o último quadro é igual ao primeiro, e o laço não dá tranco.
    /// <see cref="ClipesDoCorpo"/> chama isto no fim (refazer o nado pelo menu não volta o sapo); o menu
    /// Zombie City Cleaner > Jogador > Corrigir as pernas do nado faz só esta parte.
    /// </summary>
    public static partial class MontagemDaAgua
    {
        /// <summary>Uma pernada: cada perna, a cada volta (a direita meia volta atrás da esquerda). Ângulos em graus.</summary>
        struct Pernada
        {
            public int voltas;              // voltas de cada perna no clipe
            public float coxaMeio, coxaAmp; // a flexão do quadril (a coxa para a frente do corpo): o meio e a amplitude
            public float aduzir;            // a coxa para dentro (fecha as pernas a partir do repouso, que é um pouco aberto)
            public float torcer;            // o giro da coxa para dentro (os dedões se aproximam)
            public float joelhoMin, joelhoAmp, joelhoAtraso;   // a dobra do joelho (o ângulo entre a coxa e a canela)
            public float peEsticado, peAmp, peAtraso;          // o pé esticado para trás a partir do repouso (em pé)
        }

        // o crawl: a coxa de -5° a 13° (as duas em oposição, até 18° uma da outra), o joelho de 10° (esticado no fim da batida
        // para baixo) a 30° (dobrado no começo dela), o pé a 20–36° da linha da canela
        static readonly Pernada PernasDoNadar = new Pernada
        {
            voltas = 3, coxaMeio = 4f, coxaAmp = 9f, aduzir = 3.5f, torcer = 6f,
            joelhoMin = 10f, joelhoAmp = 20f, joelhoAtraso = 0.3f,
            peEsticado = 45f, peAmp = 8f, peAtraso = -1.2f,
        };

        // boiando: a coxa de 22° a 50°, o joelho de 35° a 70° (mais dobrado com a coxa em cima), os pés meio esticados
        static readonly Pernada PernasDoBoiar = new Pernada
        {
            voltas = 2, coxaMeio = 28f, coxaAmp = 14f, aduzir = 2.5f, torcer = 4f,
            joelhoMin = 35f, joelhoAmp = 35f, joelhoAtraso = Mathf.PI - 0.5f,
            peEsticado = 25f, peAmp = 10f, peAtraso = 0f,
        };

        [MenuItem("Zombie City Cleaner/Jogador/Corrigir as pernas do nado")]
        public static void CorrigirAsPernasDoNado()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de corrigir as pernas do nado.");
                return;
            }
            int feitos = PernasDoNado();
            AssetDatabase.SaveAssets();
            Debug.Log($"As pernas do nado corrigidas ({feitos} de 2 clipes: o Nadar com a pernada de crawl, o Boiar pedalando).");
        }

        /// <summary>Reescreve as pernas do Nadar e do Boiar (sem salvar os assets). Devolve quantos clipes mudaram.</summary>
        static int PernasDoNado()
        {
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(FbxDoPersonagem);
            if (modelo == null)
            {
                Debug.LogError($"As pernas do nado: falta {FbxDoPersonagem} (o repouso do esqueleto).");
                return 0;
            }
            string quadril = RigDoCorpo + "/root/hips";
            var repouso = new Dictionary<string, Quaternion>();
            var caminhos = new Dictionary<string, string>();
            foreach (var s in new[] { "L", "R" })
            {
                string coxa = $"{quadril}/thigh.{s}", canela = $"{coxa}/shin.{s}", pe = $"{canela}/foot.{s}", dedos = $"{pe}/toe.{s}";
                caminhos["thigh." + s] = coxa; caminhos["shin." + s] = canela; caminhos["foot." + s] = pe; caminhos["toe." + s] = dedos;
            }
            foreach (var par in caminhos)
            {
                var osso = modelo.transform.Find(par.Value);
                if (osso == null)
                {
                    Debug.LogError($"As pernas do nado: o {FbxDoPersonagem} não tem o osso {par.Value}.");
                    return 0;
                }
                repouso[par.Key] = osso.localRotation;
            }
            var coxaL = modelo.transform.Find(caminhos["thigh.L"]);
            var coxaR = modelo.transform.Find(caminhos["thigh.R"]);
            var coluna = modelo.transform.Find(quadril + "/spine");
            // os eixos do corpo no espaço do quadril (no repouso: o lado em +X, para cima em +Y, a frente em +Z)
            Vector3 lado = (coxaR.localPosition - coxaL.localPosition).normalized;            // da coxa esquerda para a direita
            Vector3 cima = coluna != null ? coluna.localPosition : Vector3.up;
            cima = (cima - Vector3.Dot(cima, lado) * lado).normalized;
            Vector3 frente = Vector3.Cross(lado, cima).normalized;
            // a dobra do joelho no repouso (a canela já sai um pouco dobrada da coxa)
            float joelhoNoRepouso = (Vector3.Angle(Vector3.up, repouso["shin.L"] * Vector3.up) + Vector3.Angle(Vector3.up, repouso["shin.R"] * Vector3.up)) / 2f;

            int feitos = 0;
            foreach (var (nome, pernada) in new[] { ("Nadar", PernasDoNadar), ("Boiar", PernasDoBoiar) })
            {
                var clipe = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{PastaDosClipesDoCorpo}/{nome}.anim");
                if (clipe == null)
                {
                    Debug.LogWarning($"As pernas do nado: falta {PastaDosClipesDoCorpo}/{nome}.anim (Montar o nado e a remada).");
                    continue;
                }
                float fps = clipe.frameRate > 0f ? clipe.frameRate : 30f;
                float duracao = clipe.length;
                int quadros = Mathf.Max(2, Mathf.RoundToInt(duracao * fps));
                float h = 0.25f / fps;
                var ligacoes = new List<EditorCurveBinding>();
                var curvas = new List<AnimationCurve>();
                foreach (var s in new[] { "L", "R" })
                {
                    float deslocar = s == "L" ? 0f : Mathf.PI;
                    foreach (var osso in new[] { "thigh", "shin", "foot", "toe" })
                    {
                        string chave = osso + "." + s;
                        Quaternion Giro(float t) => PoseDaPerna(pernada, s, 2f * Mathf.PI * pernada.voltas * t / duracao + deslocar,
                            repouso, lado, frente, joelhoNoRepouso)[osso];
                        var chaves = new Keyframe[4][];
                        for (int c = 0; c < 4; c++) chaves[c] = new Keyframe[quadros + 1];
                        Quaternion antes = Giro(0f);
                        for (int i = 0; i <= quadros; i++)
                        {
                            float t = i == quadros ? duracao : i / fps;
                            var q = Alinhar(Giro(t), antes);
                            var qa = Alinhar(Giro(t - h), q);
                            var qb = Alinhar(Giro(t + h), q);
                            for (int c = 0; c < 4; c++)
                            {
                                float inclinacao = (qb[c] - qa[c]) / (2f * h);
                                chaves[c][i] = new Keyframe(t, q[c], inclinacao, inclinacao);
                            }
                            antes = q;
                        }
                        string[] componentes = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
                        for (int c = 0; c < 4; c++)
                        {
                            ligacoes.Add(EditorCurveBinding.FloatCurve(caminhos[chave], typeof(Transform), componentes[c]));
                            curvas.Add(new AnimationCurve(chaves[c]));
                        }
                    }
                }
                AnimationUtility.SetEditorCurves(clipe, ligacoes.ToArray(), curvas.ToArray());
                EditorUtility.SetDirty(clipe);
                feitos++;
            }
            return feitos;
        }

        // o mesmo hemisfério do quaternion de referência (sem a volta inteira entre dois quadros)
        static Quaternion Alinhar(Quaternion q, Quaternion referencia) =>
            Quaternion.Dot(q, referencia) < 0f ? new Quaternion(-q.x, -q.y, -q.z, -q.w) : q;

        /// <summary>A pose de uma perna numa fase (radianos): os giros locais da coxa, da canela, do pé e dos dedos.</summary>
        static Dictionary<string, Quaternion> PoseDaPerna(Pernada p, string s, float fase, Dictionary<string, Quaternion> repouso,
            Vector3 lado, Vector3 frente, float joelhoNoRepouso)
        {
            float sinal = s == "L" ? 1f : -1f;   // a esquerda fica do lado -lado
            float coxa = p.coxaMeio + p.coxaAmp * Mathf.Sin(fase);
            // o joelho: mais dobrado no começo da batida para baixo (a coxa no ponto mais alto da volta), esticado no fim
            float joelho = p.joelhoMin + p.joelhoAmp * (1f - Mathf.Sin(fase + p.joelhoAtraso)) / 2f;
            float pe = p.peEsticado + p.peAmp * Mathf.Sin(fase + p.peAtraso);
            // a coxa: fecha (gira no eixo da frente), vai para a frente (gira no eixo do lado) e torce no próprio eixo (o Y do osso)
            Quaternion giroCoxa = Quaternion.AngleAxis(coxa, -lado) * Quaternion.AngleAxis(-p.aduzir, -sinal * frente) * repouso["thigh." + s]
                                  * Quaternion.AngleAxis(p.torcer * sinal, Vector3.up);
            // o joelho e o pé dobram no X do osso de cima (o calcanhar para trás; o pé esticado leva os dedos para longe da canela)
            Quaternion giroCanela = Quaternion.AngleAxis(-(joelho - joelhoNoRepouso), Vector3.right) * repouso["shin." + s];
            Quaternion giroPe = Quaternion.AngleAxis(-pe, Vector3.right) * repouso["foot." + s];
            return new Dictionary<string, Quaternion>
            {
                { "thigh", giroCoxa }, { "shin", giroCanela }, { "foot", giroPe }, { "toe", repouso["toe." + s] },
            };
        }
    }
}
