using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D8, o projeto 11) As peças da serraria fora dos lotes, no montador do lugar "Serraria"
    /// (o PecasDoLote2 do D0 chama o <see cref="PecasDaSerraria"/>). O pátio (o lote Acampamento "serraria") e o galpão da serra
    /// (o lote Galpao, que o kit das obras já monta limpo antes e sujo depois) são os 2 lotes em código do D0; aqui ficam só:
    ///  - no Antes (o Dia 0: a serraria funcionando), as 6 pilhas de toras arrumadas, em 2 peças (oeste e leste);
    ///  - fora do Antes, 4 pilhas desmanchadas e 6 toras soltas, em 2 peças (oeste e leste);
    ///  - a placa WOODCREEK SAWMILL na entrada, de frente para o começo da Sawmill Road: em pé no Antes, torta depois.
    /// As toras ficam na faixa entre a frente do galpão (que olha para o pátio) e o pátio, deixando livre o corredor da porta do
    /// galpão. O quadro da serraria: a origem no meio da frente do galpão, +v para a frente dele (o pátio), +u à direita de quem
    /// sai pela porta. A época de cada peça vai no Vale (não no SoAntes/SoDepois), para a ação 132 do F1 poder forçar o antes ou o
    /// depois só nestas peças (as fotos); o material continua o da época de verdade. A conferência dos lotes e das peças (a ação
    /// 133) é o <see cref="ConferirASerraria"/>; a mesma conta, sem a Unity, no conferir_serraria.py do rascunho do D8.
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        // ------------------------------------------------------------------ as medidas (o conferir_serraria.py lê estas linhas)

        /// <summary>A estrada da entrada da serraria (o nome no asset) e a distância da placa ao começo dela (m).</summary>
        public const string NomeDaSawmillRoad = "Sawmill Road";
        public const float DistanciaDaPlaca = 18f;
        /// <summary>A placa: a largura e a altura da tábua (m).</summary>
        public const float LarguraDaPlacaDaSerraria = 4f, AlturaDaPlacaDaSerraria = 0.9f;
        /// <summary>Nenhum lote nem peça da serraria a menos disto da beira do asfalto de uma estrada (m; o projeto 5.3 e 11).</summary>
        public const float FolgaDaEstradaNaSerraria = 12f;
        /// <summary>As peças montam a menos disto de alguém e saem a mais disto (m): a serraria se vê do fim da estrada.</summary>
        public const float RaioDeMontarDaSerraria = 160f, RaioDeSairDaSerraria = 190f;

        /// <summary>As 6 pilhas arrumadas do Antes: (u, v, giro) no quadro da serraria (a pilha tem 6 m no x dela).</summary>
        public static readonly Vector3[] PilhasArrumadasDaSerraria =
        {
            new Vector3(-30f, 12f, 0f), new Vector3(-22f, 12f, 0f), new Vector3(-14f, 12f, 0f),
            new Vector3(14f, 12f, 0f), new Vector3(22f, 12f, 0f), new Vector3(30f, 12f, 0f),
        };
        /// <summary>As 4 pilhas desmanchadas de depois: (u, v, giro).</summary>
        public static readonly Vector3[] PilhasEspalhadasDaSerraria =
        {
            new Vector3(-29f, 15f, -22f), new Vector3(-17f, 10f, 14f),
            new Vector3(16f, 13f, -9f), new Vector3(28f, 9f, 27f),
        };
        /// <summary>As 6 toras soltas de depois: (u, v, giro, comprimento).</summary>
        public static readonly Vector4[] TorasSoltasDaSerraria =
        {
            new Vector4(-36f, 20f, 10f, 3.0f), new Vector4(-23f, 4f, 60f, 3.4f), new Vector4(-6f, 7f, 70f, 4.2f),
            new Vector4(5f, 16f, -40f, 3.6f), new Vector4(22f, 20f, -15f, 3.8f), new Vector4(37f, 17f, 95f, 4.6f),
        };

        // a meia caixa de cada coisa, no quadro dela (para a conferência; a espalhada é tratada como um quadrado que cobre o
        // círculo das toras dela)
        static readonly Vector2 MeiaDaPilhaArrumadaNaSerraria = new Vector2(3.1f, 1.75f), MeiaDaPilhaEspalhadaNaSerraria = new Vector2(3.6f, 3.6f);
        const float RaioDaToraSoltaNaSerraria = 0.27f;

        // ------------------------------------------------------------------ a época forçada (a ação 132)

        /// <summary>A ação 132: 0 = a época de verdade; 1 = o antes; 2 = o depois (só nas peças da serraria; nesta máquina).</summary>
        public static int EpocaForcadaDaSerraria { get; private set; }

        /// <summary>As peças da serraria postas no último montador do lugar (o F1 conta as montadas).</summary>
        static readonly List<PecaDoLugar> _pecasDaSerraria = new List<PecaDoLugar>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarASerraria()
        {
            EpocaForcadaDaSerraria = 0;
            _pecasDaSerraria.Clear();
        }

        // (depois do SubsystemRegistration, que zera os GanchosDaParteC: a inscrição fica)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirAPartidaDaSerraria()
        {
            GanchosDaParteC.AoComecarAPartida -= AoComecarASerraria;
            GanchosDaParteC.AoComecarAPartida += AoComecarASerraria;
        }

        static void AoComecarASerraria() => EpocaForcadaDaSerraria = 0;

        /// <summary>A ação 132: força o antes (1), o depois (2) ou volta à época de verdade (0) nas peças da serraria.</summary>
        public static void ForcarAEpocaDaSerraria(int qual) => EpocaForcadaDaSerraria = qual == 1 || qual == 2 ? qual : 0;

        /// <summary>A época das peças da serraria agora (a forçada ou a do mundo). Barato: o Vale roda a cada 0,25 s por peça.</summary>
        public static bool SerrariaNoAntes => EpocaForcadaDaSerraria == 1 || (EpocaForcadaDaSerraria == 0 && LakewoodNaCena.NoAntes);

        /// <summary>Quantas peças da serraria estão na cena e quantas existem (o F1).</summary>
        public static (int montadas, int total) PecasDaSerrariaNaCena()
        {
            int n = 0;
            foreach (var p in _pecasDaSerraria) if (p.Objeto != null) n++;
            return (n, _pecasDaSerraria.Count);
        }

        // ------------------------------------------------------------------ o quadro e as coisas

        /// <summary>Uma coisa da serraria no mapa: uma pilha, uma tora solta ou a placa.</summary>
        public struct CoisaDaSerraria
        {
            /// <summary>0: a pilha arrumada; 1: a pilha desmanchada; 2: a tora solta; 3: a placa.</summary>
            public int Tipo;
            /// <summary>O lado do corredor (-1 oeste, +1 leste; 0 a placa).</summary>
            public int Lado;
            public Vector2 NoMapa;
            /// <summary>O giro no mundo (graus, o y da Unity: a frente da peça é o -z dela).</summary>
            public float Giro;
            /// <summary>A meia caixa no quadro da coisa (x, z).</summary>
            public Vector2 Meia;
            /// <summary>O comprimento da tora solta.</summary>
            public float Comprimento;

            public string Nome => Tipo switch
            {
                0 => "pilha arrumada",
                1 => "pilha desmanchada",
                2 => "tora solta",
                _ => "placa",
            };

            /// <summary>Os 4 cantos e o meio, no mapa.</summary>
            public Vector2[] Amostras()
            {
                float g = Giro * Mathf.Deg2Rad, c = Mathf.Cos(g), s = Mathf.Sin(g);
                // o x local no mundo (c, -s) e o z local (s, c): o mesmo do Quaternion.Euler(0, Giro, 0)
                var ex = new Vector2(c, -s) * Meia.x;
                var ez = new Vector2(s, c) * Meia.y;
                return new[] { NoMapa, NoMapa + ex + ez, NoMapa + ex - ez, NoMapa - ex - ez, NoMapa - ex + ez };
            }
        }

        /// <summary>
        /// O quadro da serraria (puro): a origem no meio da frente do galpão, +v para a frente dele (para o pátio), +u à direita de
        /// quem sai pela porta, e o giro do quadro (o y da Unity que leva o +z local ao +v). Falso sem os 2 lotes do lugar.
        /// </summary>
        public static bool QuadroDaSerraria(ChaoDeLakewood chao, LugarDaParteC l, out Vector2 origem, out Vector2 eixoU, out Vector2 eixoV,
                                            out float giro, out LoteDoMapa patio, out LoteDoMapa galpao)
        {
            origem = eixoU = eixoV = Vector2.zero;
            giro = 0f;
            patio = galpao = null;
            if (chao == null || l == null || l.Lotes == null) return false;
            foreach (int i in l.Lotes)
            {
                if (i < 0 || i >= chao.TodosOsLotes.Count) continue;
                var lote = chao.TodosOsLotes[i];
                if (lote == null) continue;
                if (lote.tipo == UsoDoLote.Acampamento && patio == null) patio = lote;
                else if (lote.tipo == UsoDoLote.Galpao && galpao == null) galpao = lote;
            }
            if (patio == null || galpao == null) return false;
            eixoV = galpao.Frente;
            eixoU = new Vector2(eixoV.y, -eixoV.x);
            origem = galpao.MeioDaFrente;
            giro = Mathf.Atan2(eixoV.x, eixoV.y) * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>O começo da Sawmill Road (a ponta mais perto do pátio), no mapa. Sem a estrada no asset, 30 m na frente do pátio.</summary>
        public static Vector2 ComecoDaSawmillRoad(ChaoDeLakewood chao, LoteDoMapa patio)
        {
            var estradas = chao != null && chao.Mapa != null ? chao.Mapa.estradas : null;
            if (estradas != null)
                foreach (var e in estradas)
                {
                    if (e == null || e.nome != NomeDaSawmillRoad || e.pontos == null || e.pontos.Count < 2) continue;
                    var a = e.pontos[0];
                    var b = e.pontos[e.pontos.Count - 1];
                    return (a - patio.meio).sqrMagnitude <= (b - patio.meio).sqrMagnitude ? a : b;
                }
            return patio.MeioDaFrente + patio.Frente * 30f;
        }

        /// <summary>Todas as coisas da serraria no mapa (as das duas épocas e a placa). Puro. Vazio sem o quadro.</summary>
        public static List<CoisaDaSerraria> CoisasDaSerraria(ChaoDeLakewood chao, LugarDaParteC l)
        {
            var lista = new List<CoisaDaSerraria>();
            if (!QuadroDaSerraria(chao, l, out var o, out var eu, out var ev, out float gq, out var patio, out _)) return lista;
            Vector2 No(float u, float v) => o + eu * u + ev * v;
            foreach (var p in PilhasArrumadasDaSerraria)
                lista.Add(new CoisaDaSerraria { Tipo = 0, Lado = p.x < 0f ? -1 : 1, NoMapa = No(p.x, p.y), Giro = gq + p.z, Meia = MeiaDaPilhaArrumadaNaSerraria });
            foreach (var p in PilhasEspalhadasDaSerraria)
                lista.Add(new CoisaDaSerraria { Tipo = 1, Lado = p.x < 0f ? -1 : 1, NoMapa = No(p.x, p.y), Giro = gq + p.z, Meia = MeiaDaPilhaEspalhadaNaSerraria });
            foreach (var t in TorasSoltasDaSerraria)
                lista.Add(new CoisaDaSerraria
                {
                    Tipo = 2, Lado = t.x < 0f ? -1 : 1, NoMapa = No(t.x, t.y), Giro = gq + t.z,
                    Meia = new Vector2(t.w * 0.5f, RaioDaToraSoltaNaSerraria + 0.1f), Comprimento = t.w,
                });
            // a placa: a 18 m do começo da estrada, na direção do meio do pátio, com a cara (o -z) para o começo da estrada
            var comeco = ComecoDaSawmillRoad(chao, patio);
            var dir = patio.meio - comeco;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : -patio.Frente;
            var placa = comeco + dir * DistanciaDaPlaca;
            var olha = comeco - placa;
            lista.Add(new CoisaDaSerraria
            {
                Tipo = 3, Lado = 0, NoMapa = placa, Giro = Mathf.Atan2(-olha.x, -olha.y) * Mathf.Rad2Deg,
                Meia = new Vector2(LarguraDaPlacaDaSerraria * 0.5f + 0.1f, 0.2f),
            });
            return lista;
        }

        // ------------------------------------------------------------------ as peças (o partial do D0)

        partial void PecasDaSerraria(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null || l.Nome != LugaresDaParteC.NomeDaSerraria) return;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return;
            var coisas = CoisasDaSerraria(chao, l);
            if (coisas.Count == 0)
            {
                Debug.LogWarning("[Serraria] Sem o pátio e o galpão da serra no lugar: nenhuma peça da serraria.");
                return;
            }
            _pecasDaSerraria.Clear();
            int semente = l.Semente;
            foreach (int lado in new[] { -1, 1 })
            {
                string qual = lado < 0 ? "oeste" : "leste";
                GrupoDaSerraria(chao, m, coisas, 0, lado, $"as toras arrumadas ({qual})", true, unchecked(semente * 31 + 11 + lado));
                GrupoDaSerraria(chao, m, coisas, -1, lado, $"as toras espalhadas ({qual})", false, unchecked(semente * 31 + 23 + lado));
            }
            foreach (var c in coisas)
            {
                if (c.Tipo != 3) continue;
                PlacaDaSerraria(chao, m, c, true, unchecked(semente * 31 + 41));
                PlacaDaSerraria(chao, m, c, false, unchecked(semente * 31 + 43));
                var comeco = ComecoDaSawmillRoad(chao, PatioDaSerraria(chao, l));
                Debug.Log($"[Serraria] As peças: {PilhasArrumadasDaSerraria.Length} pilhas arrumadas (antes) em 2 peças, {PilhasEspalhadasDaSerraria.Length} pilhas desmanchadas e {TorasSoltasDaSerraria.Length} toras soltas (depois) em 2 peças, "
                          + $"e a placa a {Vector2.Distance(c.NoMapa, comeco):0} m do começo da {NomeDaSawmillRoad} ({c.NoMapa.x:0}; {c.NoMapa.y:0}).");
            }
        }

        static LoteDoMapa PatioDaSerraria(ChaoDeLakewood chao, LugarDaParteC l) =>
            QuadroDaSerraria(chao, l, out _, out _, out _, out _, out var patio, out _) ? patio : null;

        // o chão no ponto do mapa (com a altura do relevo)
        static float ChaoDaSerraria(ChaoDeLakewood chao, Vector2 p) => chao.Altura(p.x, p.y);

        // a altura em que a coisa assenta: a mais baixa dos cantos e do meio (afunda um pouco no lado mais alto; nunca flutua)
        static float AssentoDaCoisaDaSerraria(ChaoDeLakewood chao, CoisaDaSerraria c)
        {
            float h = float.MaxValue;
            foreach (var a in c.Amostras()) h = Mathf.Min(h, ChaoDaSerraria(chao, a));
            return h - 0.05f;
        }

        // um grupo de um lado do corredor numa peça: as pilhas arrumadas (tipo 0, o antes) ou as desmanchadas e as toras soltas
        // (tipo -1, o depois). A peça fica no meio do grupo, no chão, com giro 0 (o quadro dela é o do mundo, como a cerca do C5).
        void GrupoDaSerraria(ChaoDeLakewood chao, MontadorDeLugar m, List<CoisaDaSerraria> coisas, int tipo, int lado, string nome, bool antes, int semente)
        {
            var itens = new List<CoisaDaSerraria>();
            foreach (var c in coisas)
                if (c.Lado == lado && (tipo == 0 ? c.Tipo == 0 : c.Tipo == 1 || c.Tipo == 2)) itens.Add(c);
            if (itens.Count == 0) return;
            var meio = Vector2.zero;
            foreach (var c in itens) meio += c.NoMapa;
            meio /= itens.Count;
            float h0 = ChaoDaSerraria(chao, meio);
            // cada item no quadro da peça: (o meio, o giro, o tipo, o comprimento)
            var locais = new (Vector3 pos, float giro, int tipo, float comp)[itens.Count];
            for (int i = 0; i < itens.Count; i++)
            {
                var c = itens[i];
                locais[i] = (new Vector3(c.NoMapa.x - meio.x, AssentoDaCoisaDaSerraria(chao, c) - h0, c.NoMapa.y - meio.y), c.Giro, c.Tipo, c.Comprimento);
            }
            var peca = new PecaDoLugar
            {
                Nome = nome,
                Centro = OrigemDeLakewood.NoMundo(new Vector3(meio.x, h0, meio.y)),
                Giro = 0f, RaioDeMontar = RaioDeMontarDaSerraria, RaioDeSair = RaioDeSairDaSerraria,
                // (a época vai no Vale, para a ação 132 poder forçar; a peça vale nas duas épocas do montador)
                SoDepois = false, SoAntes = false,
                Vale = antes ? (Func<bool>)(() => SerrariaNoAntes) : () => !SerrariaNoAntes,
                Semente = semente,
                Fazer = (vis, col, s) => FazerOGrupoDaSerraria(vis, col, s, locais),
            };
            m.Por(peca);
            _pecasDaSerraria.Add(peca);
        }

        // PURO (a Task do montador): as pilhas do kit da cidadela e as toras soltas
        static void FazerOGrupoDaSerraria(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, int semente,
                                (Vector3 pos, float giro, int tipo, float comp)[] locais)
        {
            var r = new System.Random(semente);
            for (int i = 0; i < locais.Length; i++)
            {
                var (pos, giro, tipo, comp) = locais[i];
                var M = Matrix4x4.TRS(pos, Quaternion.Euler(0f, giro, 0f), Vector3.one);
                int s = unchecked(semente * 7 + i * 131);
                if (tipo == 0) KitDaCidadela.PilhaDeToras(vis, col, M, true, s);
                else if (tipo == 1) KitDaCidadela.PilhaDeToras(vis, col, M, false, s);
                else
                {
                    float raio = RaioDaToraSoltaNaSerraria * (0.85f + 0.3f * (float)r.NextDouble());
                    ToraSoltaDaSerraria(vis, M, comp, raio, r);
                    col?.Add((pos + Vector3.up * raio, new Vector3(comp, 2f * raio, 2f * raio), giro));
                }
            }
        }

        // uma tora deitada no chão, ao longo do x local, com o meio na origem; os cortes das pontas mais claros. PURO.
        static void ToraSoltaDaSerraria(MalhaDeObra vis, Matrix4x4 M, float comp, float raio, System.Random r)
        {
            const int lados = 8;
            // o cilindro vai ao longo do +y local: o giro de 90° no z o deita para o -x, a partir da ponta do +x
            var deitada = Quaternion.Euler(0f, 0f, 90f);
            string casca = r.NextDouble() < 0.6 ? "Tronco" : "TroncoEscuro";
            vis.Cilindro(M * Matrix4x4.TRS(new Vector3(comp * 0.5f, raio, 0f), deitada, Vector3.one), raio, raio * 0.95f, comp, lados, casca, tampas: false);
            vis.Cilindro(M * Matrix4x4.TRS(new Vector3(comp * 0.5f + 0.01f, raio, 0f), deitada, Vector3.one), raio * 0.98f, raio * 0.98f, 0.02f, lados, "TroncoClaro");
            vis.Cilindro(M * Matrix4x4.TRS(new Vector3(-comp * 0.5f + 0.01f, raio, 0f), deitada, Vector3.one), raio * 0.93f, raio * 0.93f, 0.02f, lados, "TroncoClaro");
        }

        // a placa WOODCREEK SAWMILL: em pé no antes; depois, torta (os postes cedendo para um lado) e um pouco virada
        void PlacaDaSerraria(ChaoDeLakewood chao, MontadorDeLugar m, CoisaDaSerraria c, bool antes, int semente)
        {
            float h = AssentoDaCoisaDaSerraria(chao, c);
            var peca = new PecaDoLugar
            {
                Nome = antes ? "a placa WOODCREEK SAWMILL" : "a placa WOODCREEK SAWMILL (abandonada)",
                Centro = OrigemDeLakewood.NoMundo(new Vector3(c.NoMapa.x, h, c.NoMapa.y)),
                Giro = c.Giro + (antes ? 0f : 4f), RaioDeMontar = RaioDeMontarDaSerraria, RaioDeSair = RaioDeSairDaSerraria,
                SoDepois = false, SoAntes = false,
                Vale = antes ? (Func<bool>)(() => SerrariaNoAntes) : () => !SerrariaNoAntes,
                Semente = semente,
                Fazer = (vis, col, s) =>
                {
                    var M = antes ? Matrix4x4.identity : Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, 6f), Vector3.one);
                    KitDaCidadela.PlacaComPostes(vis, col, M, "WOODCREEK SAWMILL", LarguraDaPlacaDaSerraria, AlturaDaPlacaDaSerraria);
                },
            };
            m.Por(peca);
            _pecasDaSerraria.Add(peca);
        }

        // ------------------------------------------------------------------ a conferência (a ação 133)

        /// <summary>O lugar "Serraria" do registro (null sem o Lakewood ou sem ele).</summary>
        public static LugarDaParteC LugarDaSerraria(ChaoDeLakewood chao)
        {
            if (chao == null) return null;
            foreach (var l in chao.Lugares)
                if (l != null && l.Nome == LugaresDaParteC.NomeDaSerraria) return l;
            return null;
        }

        /// <summary>
        /// A ação 133 (na thread principal, com o chão pronto): os 2 lotes e as coisas da serraria contra os lotes, a água (o lago
        /// pela grade, o rio pelo canal) e as estradas (a beira do asfalto a ≥ 12 m; a Sawmill Road à parte: é a da fuga); e o
        /// desnível do chão (o patamar do lote contra o relevo em volta; a pilha contra o chão embaixo dela). Tudo no log
        /// "[Serraria] …"; devolve o resumo.
        /// </summary>
        public static string ConferirASerraria(ChaoDeLakewood chao)
        {
            var l = LugarDaSerraria(chao);
            if (l == null) return "Sem o lugar \"Serraria\" no registro (o D0 não entrou?).";
            if (!QuadroDaSerraria(chao, l, out _, out _, out _, out _, out var patio, out var galpao))
                return "A serraria sem o pátio ou sem o galpão da serra (os lotes em código do D0).";
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            // as estradas perto (os trechos a menos de 500 m do meio do lugar)
            var trechos = new List<(Vector2 a, Vector2 b, float meia, string nome)>();
            foreach (var e in chao.Estradas)
            {
                if (e == null || e.Pontos == null) continue;
                string nome = e.Via != null ? e.Via.nome : "?";
                for (int k = 1; k < e.Pontos.Length; k++)
                {
                    var a = e.Pontos[k - 1];
                    var b = e.Pontos[k];
                    if (Linhas.DistanciaDoSegmento(l.Centro, a, b, out _) < 500f) trechos.Add((a, b, e.MeiaLargura, nome));
                }
            }
            var sb = new StringBuilder();
            int falhas = 0;
            int ip = chao.TodosOsLotes.IndexOf(patio), ig = chao.TodosOsLotes.IndexOf(galpao);
            falhas += ConferirOLoteDaSerraria(chao, trechos, patio, ip, "o pátio", sb);
            falhas += ConferirOLoteDaSerraria(chao, trechos, galpao, ig, "o galpão", sb);
            var coisas = CoisasDaSerraria(chao, l);
            int k2 = 0;
            foreach (var c in coisas) falhas += ConferirACoisaDaSerraria(chao, trechos, c, k2++, sb);
            sb.Append($"\n[Serraria] {(falhas == 0 ? "Tudo ok" : $"{falhas} problema(s)")}: 2 lotes e {coisas.Count} coisas, em {relogio.Elapsed.TotalMilliseconds:0} ms.");
            Debug.Log(sb.ToString().TrimStart('\n'));
            return falhas == 0 ? $"A serraria: os 2 lotes e as {coisas.Count} coisas ok (o log [Serraria])." : $"A serraria: {falhas} problema(s) (o log [Serraria]).";
        }

        // as amostras do retângulo de um lote: a beira a cada 2 m e o meio a cada 8 m
        static List<Vector2> AmostrasDoLoteDaSerraria(LoteDoMapa lote, float fora = 0f)
        {
            var lista = new List<Vector2>();
            float a = lote.largura * 0.5f + fora, b = lote.fundo * 0.5f + fora;
            int nx = Mathf.Max(1, Mathf.CeilToInt(2f * a / 2f)), nz = Mathf.Max(1, Mathf.CeilToInt(2f * b / 2f));
            for (int i = 0; i <= nx; i++)
            {
                float x = -a + 2f * a * i / nx;
                lista.Add(lote.NoMapa(x, -b));
                lista.Add(lote.NoMapa(x, b));
            }
            for (int j = 1; j < nz; j++)
            {
                float z = -b + 2f * b * j / nz;
                lista.Add(lote.NoMapa(-a, z));
                lista.Add(lote.NoMapa(a, z));
            }
            if (fora <= 0f)
                for (float x = -a + 4f; x < a; x += 8f)
                for (float z = -b + 4f; z < b; z += 8f)
                    lista.Add(lote.NoMapa(x, z));
            return lista;
        }

        // a estrada mais perto das amostras (a distância à beira do asfalto) e a distância à Sawmill Road (à beira)
        static (float beira, string nome, float sawmill) EstradasPertoDaSerraria(List<(Vector2 a, Vector2 b, float meia, string nome)> trechos, IList<Vector2> amostras)
        {
            float melhor = float.MaxValue, sawmill = float.MaxValue;
            string nome = "nenhuma a menos de 500 m";
            foreach (var p in amostras)
                foreach (var (a, b, meia, n) in trechos)
                {
                    float d = Linhas.DistanciaDoSegmento(p, a, b, out _) - meia;
                    if (d < melhor) { melhor = d; nome = n; }
                    if (n == NomeDaSawmillRoad && d < sawmill) sawmill = d;
                }
            return (melhor, nome, sawmill);
        }

        // a água nas amostras: quantas caem nela e a mais perto (o lago pela grade de 12 m, o rio pelo canal; até 80 m)
        static (int dentro, float perto) AguaPertoDaSerraria(ChaoDeLakewood chao, IList<Vector2> amostras)
        {
            int dentro = 0;
            float perto = 80f;
            foreach (var p in amostras)
            {
                if (chao.Agua(p.x, p.y, out _)) dentro++;
                perto = Mathf.Min(perto, chao.DistanciaDaAgua(p.x, p.y, 80f, out _));
                if (chao.RioMaisPerto(p.x, p.y, 80f, out var rio)) perto = Mathf.Min(perto, Mathf.Max(0f, rio.Dist - rio.Meia));
            }
            return (dentro, perto);
        }

        static string MetrosDaSerraria(float d) => d >= float.MaxValue * 0.5f ? "—" : $"{d:0}";

        static int ConferirOLoteDaSerraria(ChaoDeLakewood chao, List<(Vector2 a, Vector2 b, float meia, string nome)> trechos, LoteDoMapa lote, int indice,
                                 string nome, StringBuilder sb)
        {
            var amostras = AmostrasDoLoteDaSerraria(lote);
            var (beira, qual, sawmill) = EstradasPertoDaSerraria(trechos, amostras);
            var (naAgua, agua) = AguaPertoDaSerraria(chao, amostras);
            // os lotes que encostam (todos os outros, do asset e em código)
            var encosta = new List<int>();
            for (int i = 0; i < chao.TodosOsLotes.Count; i++)
            {
                var o = chao.TodosOsLotes[i];
                if (o == null || i == indice) continue;
                if ((o.meio - lote.meio).sqrMagnitude > 250f * 250f) continue;
                if (LoteDoMapa.Encostam(lote, o)) encosta.Add(i);
            }
            // o desnível: o patamar do lote contra o relevo nos cantos, 6 m para fora
            float patamar = indice >= 0 && indice < chao.Lotes.Count ? chao.Lotes[indice].Altura : float.NaN, desnivel = 0f;
            foreach (var p in AmostrasDoLoteDaSerraria(lote, 6f))
                if (!float.IsNaN(patamar)) desnivel = Mathf.Max(desnivel, Mathf.Abs(chao.Altura(p.x, p.y) - patamar));
            bool ok = beira >= FolgaDaEstradaNaSerraria && naAgua == 0 && encosta.Count == 0;
            sb.Append($"\n[Serraria] Lote {indice} ({nome}, {lote.largura:0} × {lote.fundo:0} em ({lote.meio.x:0}; {lote.meio.y:0})): {(ok ? "ok" : "PROBLEMA")}, ");
            sb.Append($"{MetrosDaSerraria(sawmill)} m da {NomeDaSawmillRoad}, a estrada mais perto a {MetrosDaSerraria(beira)} m ({qual}); ");
            sb.Append(naAgua > 0 ? $"{naAgua} amostra(s) NA ÁGUA; " : $"a água a {(agua >= 80f ? "mais de 80" : agua.ToString("0"))} m; ");
            sb.Append(encosta.Count > 0 ? $"ENCOSTA nos lotes {string.Join(", ", encosta)}; " : "nenhum lote encostando; ");
            sb.Append(float.IsNaN(patamar) ? "sem o patamar." : $"o patamar a {patamar:0.0} m, o desnível até 6 m fora {desnivel:0.0} m.");
            return ok ? 0 : 1;
        }

        static int ConferirACoisaDaSerraria(ChaoDeLakewood chao, List<(Vector2 a, Vector2 b, float meia, string nome)> trechos, CoisaDaSerraria c, int k, StringBuilder sb)
        {
            var amostras = c.Amostras();
            var (beira, qual, sawmill) = EstradasPertoDaSerraria(trechos, amostras);
            var (naAgua, agua) = AguaPertoDaSerraria(chao, amostras);
            int lote = -1;
            foreach (var p in amostras)
            {
                var em = chao.LoteEm(p.x, p.y, 0.5f);
                if (em != null) { lote = em.Indice; break; }
            }
            float hMin = float.MaxValue, hMax = float.MinValue;
            foreach (var p in amostras)
            {
                float h = chao.Altura(p.x, p.y);
                hMin = Mathf.Min(hMin, h);
                hMax = Mathf.Max(hMax, h);
            }
            bool ok = beira >= FolgaDaEstradaNaSerraria && naAgua == 0 && lote < 0;
            sb.Append($"\n[Serraria] {c.Nome} {k} ({c.NoMapa.x:0}; {c.NoMapa.y:0}): {(ok ? "ok" : "PROBLEMA")}, {MetrosDaSerraria(sawmill)} m da {NomeDaSawmillRoad}, ");
            sb.Append($"a estrada mais perto a {MetrosDaSerraria(beira)} m ({qual}); ");
            sb.Append(naAgua > 0 ? "NA ÁGUA; " : $"a água a {(agua >= 80f ? "mais de 80" : agua.ToString("0"))} m; ");
            sb.Append(lote >= 0 ? $"DENTRO DO LOTE {lote}; " : "");
            sb.Append($"o chão embaixo varia {hMax - hMin:0.00} m.");
            return ok ? 0 : 1;
        }
    }
}
