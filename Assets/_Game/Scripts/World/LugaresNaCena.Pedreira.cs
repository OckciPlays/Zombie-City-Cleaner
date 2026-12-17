using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D9a, o projeto 13.2) O casco da pedreira de Crowley: as peças fora dos lotes, feitas
    /// pelo kit do K2 (<see cref="KitDaPedreira"/>) no quadro do lugar (o giro 270: +u = norte, +v = oeste; o x da peça = o u, o
    /// z = o v). Os 3 muros de T-wall (o sul em 2 peças, o oeste com o portão de aço, o alto-falante e a placa, o leste com a
    /// placa), o alambrado do norte na beira da cava, as 4 torres dos cantos (os holofotes na NO e na SE; a NO troca a
    /// silhueta), o pátio do clã na faixa rasa da cava (k = 0: 6 barracas pretas, 3 fogueiras, uma delas o farol, 2 pilhas de
    /// pedra e 3 caixas da unidade Rival) e a grade do fosso da arena. Todas só depois (o SoDepois), só com a Parte C ligada
    /// (o Vale), montando a 300 m e saindo a 360 m. O chão de cada pé vem do ChaoDeLakewood (seguro em qualquer thread).
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        /// <summary>O raio de montar e o de sair das peças da pedreira (m).</summary>
        public const float RaioDeMontarDaPedreira = 300f, RaioDeSairDaPedreira = 360f;
        /// <summary>Os nomes das peças que não são trechos do muro.</summary>
        public const string PecaDoPatioDaPedreira = "Pátio", PecaDaArenaDaPedreira = "Arena";

        /// <summary>
        /// As barracas do pátio do clã (no quadro do lugar): o meio, o giro (a porta, o −z da barraca, para o corredor do meio,
        /// em v = −51), a variante (par fechada, ímpar aberta) e se tem a caixa (do lado de fora, ao lado da porta: a barraca
        /// do kit é uma caixa de colisão inteira, a caixa lá dentro não seria achada).
        /// </summary>
        public static readonly (Vector2 noPar, float giroNoPar, int variante, bool caixa)[] BarracasDaPedreira =
        {
            (new Vector2(-35f, -62f), 180f, 0, false), (new Vector2(-10f, -62f), 180f, 1, true), (new Vector2(15f, -62f), 180f, 2, false),
            (new Vector2(-35f, -40f), 0f, 3, true), (new Vector2(-10f, -40f), 0f, 4, false), (new Vector2(15f, -40f), 0f, 5, true),
        };
        /// <summary>A caixa de uma barraca, no quadro dela (fora, à direita da porta) e o giro (de frente para o corredor).</summary>
        public static readonly Vector3 CaixaNaBarraca = new Vector3(1.5f, 0f, -3.7f);
        public const float GiroDaCaixaNaBarraca = 180f;
        /// <summary>As 3 fogueiras no corredor do pátio; a do meio é o farol (a única com a luz).</summary>
        public static readonly Vector2[] FogueirasDaPedreira = { new Vector2(-24f, -51f), new Vector2(0f, -51f), new Vector2(26f, -51f) };
        public const int FogueiraDoFarol = 1;
        /// <summary>O alcance da luz da fogueira do farol (m; as outras duas, sem luz).</summary>
        public const float LuzDaFogueiraDoFarol = 14f;
        /// <summary>As 2 pilhas de pedra (o meio e o giro no quadro do lugar).</summary>
        public static readonly (Vector2 noPar, float giroNoPar)[] PilhasDaPedreira = { (new Vector2(40f, -63f), 20f), (new Vector2(42f, -37f), -35f) };
        /// <summary>O meio da peça do pátio (o corredor da faixa rasa).</summary>
        public static readonly Vector2 PatioDaPedreiraNoPar = new Vector2(0f, -51f);

        /// <summary>
        /// Os holofotes de perto das torres montadas (nas duas máquinas): a luz (desligada; o PedreiraDoMundo acende de noite e
        /// varre) e o giro de base dela no mundo (para fora, em diagonal). A peça que sai leva a luz junto (fica null).
        /// </summary>
        public static readonly List<(Light luz, float giroDeBase)> HolofotesDaPedreira = new List<(Light, float)>();

        static readonly Func<bool> ValeDaPedreira = () => RegrasDaParteC.Ligada;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAPedreira() => HolofotesDaPedreira.Clear();

        partial void PecasDaPedreira(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null || l.Tipo != TipoDoLugarC.Pedreira) return;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return;
            int antes = m.Pecas.Count, k = 0;
            float AlturaNoPar(Vector2 uv)
            {
                var q = l.DoPar(uv);
                return chao.Altura(q.x, q.y);
            }

            // os trechos do muro e o alambrado, juntos pelo nome da peça (o muro oeste tem 2 trechos, com o vão do portão)
            var nomes = new List<string>();
            foreach (var (peca, _, _, _) in KitDaPedreira.Trechos)
                if (!nomes.Contains(peca)) nomes.Add(peca);
            foreach (var nome in nomes)
            {
                var trechos = new List<(Vector2 de, Vector2 ate, bool alambrado)>();
                var soma = Vector2.zero;
                foreach (var (peca, de, ate, alambrado) in KitDaPedreira.Trechos)
                    if (peca == nome)
                    {
                        trechos.Add((de, ate, alambrado));
                        soma += de + ate;
                    }
                var meio = soma / (2f * trechos.Count);
                var p = NovaPecaDaPedreira(l, chao, nome, meio, k++, out float baseY);
                bool oeste = nome == "Muro oeste";
                var placas = new List<(string texto, Vector2 noPar, float altura, float giroNoPar)>();
                foreach (var pl in KitDaPedreira.Placas)
                    if ((oeste && pl.noPar.y > 0f) || (nome == "Muro leste" && pl.noPar.y < 0f)) placas.Add(pl);
                var M0 = Matrix4x4.Translate(new Vector3(-meio.x, -baseY, -meio.y));
                p.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    float Chao(Vector3 noPar) => AlturaNoPar(new Vector2(noPar.x, noPar.z));
                    foreach (var (de, ate, alambrado) in trechos)
                    {
                        var a = new Vector3(de.x, 0f, de.y);
                        var b = new Vector3(ate.x, 0f, ate.y);
                        if (alambrado) KitDaPedreira.Alambrado(vis, col, M0, a, b, r, Chao);
                        else KitDaPedreira.TWallDeAte(vis, col, M0, a, b, r, Chao);
                    }
                    if (oeste)
                    {
                        var g = KitDaPedreira.PortaoDeAcoNoPar;
                        KitDaPedreira.PortaoDeAco(vis, col, M0 * EmDaPedreira(new Vector3(g.x, AlturaNoPar(g), g.y), KitDaPedreira.GiroDoPortaoNoPar), r);
                        var af = KitDaPedreira.AltoFalanteNoPar;
                        KitDaPedreira.AltoFalante(vis, M0 * EmDaPedreira(new Vector3(af.x, AlturaNoPar(af), af.y), KitDaPedreira.GiroDoAltoFalanteNoPar), r);
                    }
                    foreach (var (texto, noPar, altura, giroNoPar) in placas)
                        KitDaCidadela.PlacaPendurada(vis, M0 * EmDaPedreira(new Vector3(noPar.x, AlturaNoPar(noPar) + altura, noPar.y), giroNoPar), texto,
                                                     texto.Length > 20 ? 4.6f : 3.4f, 0.8f, "PlacaBranca", "PlacaVermelha");
                };
                LogDoCasco(p);
                m.Por(p);
            }

            // as 4 torres (o holofote na NO e na SE; a NO troca a silhueta)
            foreach (var (nome, noPar, giroNoPar, holofote) in KitDaPedreira.Torres)
            {
                var p = NovaPecaDaPedreira(l, chao, nome, noPar, k++, out _);
                p.TrocaASilhueta = nome == "Torre NO";
                float giro = giroNoPar;
                bool comHolofote = holofote;
                p.Fazer = (vis, col, s) => KitDaPedreira.Torre(vis, col, EmDaPedreira(Vector3.zero, giro), new System.Random(s), comHolofote);
                if (comHolofote)
                {
                    // a lâmpada do holofote no quadro da peça (a torre girada; o holofote no canto, caído 15°) e o giro de base dela
                    var H = EmDaPedreira(Vector3.zero, giro) * EmDaPedreira(KitDaPedreira.HolofoteNaTorre, KitDaPedreira.GiroDoHolofoteNaTorre);
                    var lampada = H.MultiplyPoint3x4(KitDaPedreira.LuzDoHolofote);
                    var frente = H.MultiplyVector(Vector3.back);
                    float giroDaFrente = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
                    p.Depois = go =>
                    {
                        var luzGo = new GameObject("Holofote");
                        luzGo.transform.SetParent(go.transform, false);
                        luzGo.transform.localPosition = lampada;
                        var luz = luzGo.AddComponent<Light>();
                        luz.type = LightType.Spot;
                        luz.range = PedreiraDoMundo.AlcanceDoHolofote;
                        luz.spotAngle = PedreiraDoMundo.AberturaDoHolofote;
                        luz.innerSpotAngle = PedreiraDoMundo.AberturaDoHolofote * 0.7f;
                        luz.intensity = PedreiraDoMundo.ForcaDoHolofote;
                        luz.color = new Color(1f, 0.96f, 0.86f);
                        luz.shadows = LightShadows.None;
                        luz.enabled = false;
                        HolofotesDaPedreira.RemoveAll(h => h.luz == null);
                        HolofotesDaPedreira.Add((luz, go.transform.eulerAngles.y + giroDaFrente));
                    };
                }
                LogDoCasco(p);
                m.Por(p);
            }

            // o pátio do clã: as barracas, as fogueiras (a do meio é o farol, com a luz) e as pilhas de pedra; as 3 caixas
            {
                var meio = PatioDaPedreiraNoPar;
                var p = NovaPecaDaPedreira(l, chao, PecaDoPatioDaPedreira, meio, k++, out float baseY);
                var M0 = Matrix4x4.Translate(new Vector3(-meio.x, -baseY, -meio.y));
                foreach (var (noPar, giroNoPar, _, caixa) in BarracasDaPedreira)
                {
                    if (!caixa) continue;
                    var B = M0 * EmDaPedreira(new Vector3(noPar.x, AlturaNoPar(noPar), noPar.y), giroNoPar);
                    p.Caixas.Add(new PontoDeCaixa
                    {
                        Lugar = B.MultiplyPoint3x4(CaixaNaBarraca), Giro = giroNoPar + GiroDaCaixaNaBarraca, Forma = 1, Unidade = l.Unidade,
                    });
                }
                var fogos = new Vector3[FogueirasDaPedreira.Length];
                for (int i = 0; i < fogos.Length; i++)
                {
                    var f = FogueirasDaPedreira[i];
                    fogos[i] = new Vector3(f.x - meio.x, AlturaNoPar(f) - baseY, f.y - meio.y);
                }
                p.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    foreach (var (noPar, giroNoPar, variante, _) in BarracasDaPedreira)
                        KitDaPedreira.Barraca(vis, col, M0 * EmDaPedreira(new Vector3(noPar.x, AlturaNoPar(noPar), noPar.y), giroNoPar), variante, r);
                    foreach (var (noPar, giroNoPar) in PilhasDaPedreira)
                        KitDaPedreira.PilhaDePedra(vis, col, M0 * EmDaPedreira(new Vector3(noPar.x, AlturaNoPar(noPar), noPar.y), giroNoPar), r);
                    foreach (var f in fogos) FogueiraDaPedreira(vis, col, EmDaPedreira(f, (float)r.NextDouble() * 360f), r);
                };
                p.Depois = go =>
                {
                    var cnm = ConstrucoesNoMundo.Instancia;
                    if (cnm == null || cnm.materialDoFogo == null) return;
                    for (int i = 0; i < fogos.Length; i++)
                        ConstrucoesNoMundo.Fogo(go.transform, fogos[i] + new Vector3(0f, 0.12f, 0f), cnm.materialDoFogo, 1f,
                                                i == FogueiraDoFarol ? LuzDaFogueiraDoFarol : 0f, true, go.layer);
                };
                LogDoCasco(p);
                m.Por(p);
            }

            // a arena: a grade do fosso, na beira (a −12 m), o meio no meio do fosso
            {
                var centro = KitDaPedreira.Arena.Centro;
                var p = NovaPecaDaPedreira(l, chao, PecaDaArenaDaPedreira, centro, k++, out _, AlturaNoPar(KitDaPedreira.Arena.Borda));
                p.Fazer = (vis, col, s) => KitDaPedreira.GradeDoFosso(vis, col, Matrix4x4.identity, KitDaPedreira.Arena.RaioDaGrade, new System.Random(s),
                                                                     DesenhoDaArena.PortaoAberto);   // (15/12/2026, o F12: a jaula da escada aberta)
                LogDoCasco(p);
                m.Por(p);
            }
            Debug.Log($"[Casco] {l.Nome}: {m.Pecas.Count - antes} peças na lista (montam a {RaioDeMontarDaPedreira:0} m, só com a Parte C ligada).");
        }

        /// <summary>O ponto (no mundo) da fogueira do farol da pedreira, no chão (o pé da fumaça do FarolDoLugar).</summary>
        public static bool FarolDaPedreira(LugarDaParteC l, out Vector3 ponto)
        {
            ponto = default;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (l == null || chao == null) return false;
            var q = l.DoPar(FogueirasDaPedreira[FogueiraDoFarol]);
            ponto = OrigemDeLakewood.NoMundo(new Vector3(q.x, chao.Altura(q.x, q.y), q.y));
            return true;
        }

        // uma peça da pedreira: o meio no quadro do lugar, no chão (ou na altura dada); o giro do par (o x da peça = o u)
        static PecaDoLugar NovaPecaDaPedreira(LugarDaParteC l, ChaoDeLakewood chao, string nome, Vector2 meioNoPar, int k, out float baseY,
                                              float altura = float.NaN)
        {
            var mp = l.DoPar(meioNoPar);
            baseY = float.IsNaN(altura) ? chao.Altura(mp.x, mp.y) : altura;
            return new PecaDoLugar
            {
                Nome = nome, Centro = OrigemDeLakewood.NoMundo(new Vector3(mp.x, baseY, mp.y)), Giro = l.GiroDoPar,
                RaioDeMontar = RaioDeMontarDaPedreira, RaioDeSair = RaioDeSairDaPedreira, SoDepois = true, SoAntes = false,
                Semente = unchecked(l.Semente * 31 + k * 7919 + 13), Vale = ValeDaPedreira,
            };
        }

        // o log do casco quando a peça entra ("[Casco] Muro oeste: 7420 triângulos, 52 caixas."; o tempo fica no [Montador])
        static void LogDoCasco(PecaDoLugar p)
        {
            var antes = p.Depois;
            p.Depois = go =>
            {
                antes?.Invoke(go);
                int caixas = 0;
                foreach (Transform c in go.transform)
                    if (c.GetComponent<BoxCollider>() != null) caixas++;
                Debug.Log($"[Casco] {p.Nome}: {p.Triangulos} triângulos, {caixas} caixas.");
            };
        }

        // a fogueira do pátio (Ø 1,6 m): o anel de 9 pedras, as 4 toras cruzadas e as cinzas; colisão: uma caixa baixa
        static void FogueiraDaPedreira(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f + (float)r.NextDouble() * 0.2f, t = 0.22f + (float)r.NextDouble() * 0.1f;
                vis.Caixa(M * EmDaPedreira(new Vector3(Mathf.Cos(a) * 0.72f, t * 0.35f, Mathf.Sin(a) * 0.72f), a * -Mathf.Rad2Deg), new Vector3(t * 1.3f, t * 0.8f, t), i % 3 == 0 ? "PedraEscura" : "Pedra");
            }
            vis.Cilindro(M * Matrix4x4.Translate(new Vector3(0f, -0.02f, 0f)), 0.6f, 0.55f, 0.05f, 8, "Entulho");
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + (float)r.NextDouble() * 20f;
                var L = M * EmDaPedreira(new Vector3(0f, 0.16f, 0f), a) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 72f)) * Matrix4x4.Translate(new Vector3(0f, -0.55f, 0f));
                vis.Cilindro(L, 0.07f, 0.06f, 1.1f, 5, i % 2 == 0 ? "Tronco" : "TroncoEscuro");
            }
            col.Add((M.MultiplyPoint3x4(new Vector3(0f, 0.2f, 0f)), new Vector3(1.6f, 0.4f, 1.6f), M.rotation.eulerAngles.y));
        }

        // o quadro de um ponto com o giro em volta do y (o mesmo sentido do Quaternion.Euler: o +z vai para o +x)
        static Matrix4x4 EmDaPedreira(Vector3 p, float giroY) => Matrix4x4.TRS(p, Quaternion.Euler(0f, giroY, 0f), Vector3.one);
    }
}
