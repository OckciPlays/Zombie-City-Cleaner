using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (13/12/2026, a Parte C, lote 3, onda 2: o F12, o projeto 11.2) O desenho da arena da pedreira, no quadro da peça "Arena"
    /// do lote 2: o meio do fosso (<see cref="KitDaPedreira.Arena.Centro"/>) na altura da beira, x = u - 30, z = v - 45 (o giro
    /// do par: o x da peça é o u), o fundo em y = <see cref="Fundo"/>. Os ângulos contam do +u para o +v (os da
    /// <see cref="KitDaPedreira.Arena.AngulosDasJaulas"/>). Puro: o LugaresNaCena (as peças), o PedreiraDoMundo (o evento), o
    /// ZombieManager (as vagas) e a luneta leem daqui; a conta das folgas está no teste/conferir_geometria.py do rascunho.
    /// </summary>
    public static class DesenhoDaArena
    {
        /// <summary>O fundo do fosso, a partir da beira (m): -7.</summary>
        public const float Fundo = KitDaPedreira.Arena.AlturaDoFundo - KitDaPedreira.Arena.AlturaDaBeira;
        /// <summary>As 2 jaulas do fundo: o meio a 13,2 m do centro, as costas na parede; a dos presos embaixo do portão de 135°
        /// do lote 2, a do gladiador a 162° (o lado aberto para o pé da escada).</summary>
        public const float RaioDasJaulas = 13.2f, AnguloDaJaulaDosPresos = 135f, AnguloDaJaulaDoGladiador = 162f;
        /// <summary>A jaula do anel do lote 2 que ganha o vão (a de 225°, o índice 1 da KitDaPedreira.Arena.AngulosDasJaulas).</summary>
        public const int PortaoAberto = 1;
        /// <summary>A escada do gladiador (a KitDaCidadeDoCla.Escada(7; 1,5)): o pé no fundo e o topo, em r e ângulo.</summary>
        public const float RaioDoPe = 12.8f, AnguloDoPe = 177.5f, RaioDoTopo = 13.6f, AnguloDoTopo = 225f, LarguraDaEscada = 1.5f;
        /// <summary>
        /// O patamar maciço na radial de 225° (do topo da escada até a linha da grade), na altura da beira. (16/12/2026, o conserto do
        /// Play, D5 da arena) começa em r 13,75 e não em 13: a escada chega de lado (62° da radial), e os 2 últimos degraus ficavam
        /// dentro da caixa (sobrava um degrau de 0,5–0,75 m na quina); agora o maior é 0,25 m, e a fresta até o tampo é de 0,35 m.
        /// </summary>
        public const float PatamarDe = 13.75f, PatamarAte = 16.95f, LarguraDoPatamar = 2f;
        /// <summary>As arquibancadas (20 m) e o camarote, na faixa funda (o quadro do par, u e v) e o giro de cada um.</summary>
        public const float ComprimentoDaArquibancada = 20f, GiroDaArquibancadaLeste = 180f, GiroDaArquibancadaSul = -90f;
        public static readonly Vector2 ArquibancadaLeste = new Vector2(34.5f, 26f), ArquibancadaSul = new Vector2(10.5f, 45f);
        public static readonly Vector2 Camarote = new Vector2(20.5f, 27f);
        /// <summary>Os 2 holofotes da arena: na beira, a 18,5 m do centro, nestes ângulos.</summary>
        public static readonly float[] AngulosDosHolofotes = { 330f, 100f };
        public const float RaioDosHolofotes = 18.5f, AlcanceDoHolofote = 45f, AberturaDoHolofote = 70f, ForcaDoHolofote = 30f;
        /// <summary>O mirante, fora do alambrado norte (o quadro do par).</summary>
        public static readonly Vector2 Mirante = new Vector2(66f, 28f);
        /// <summary>O chefe nasce a 2 m da estaca (fora da caixa dela).</summary>
        public const float ChefeLongeDaEstaca = 2f;
        /// <summary>Montar e sair (m): a arena 250/300, o mirante 300/350.</summary>
        public const float RaioDeMontar = 250f, RaioDeSair = 300f, RaioDeMontarDoMirante = 300f, RaioDeSairDoMirante = 350f;

        // ------------------------------------------------------------------ as contas (no quadro da arena)

        /// <summary>Um ponto em r e ângulo (graus, do +u para o +v) na altura y.</summary>
        public static Vector3 Polar(float r, float graus, float y = 0f) =>
            new Vector3(r * Mathf.Cos(graus * Mathf.Deg2Rad), y, r * Mathf.Sin(graus * Mathf.Deg2Rad));

        /// <summary>O giro (y) de uma peça no ângulo dado com as costas (+z) para fora do fosso.</summary>
        public static float GiroDeFora(float graus) => 90f - graus;

        /// <summary>Um ponto do quadro do par no quadro da arena.</summary>
        public static Vector3 DoPar(Vector2 uv, float y = 0f) => new Vector3(uv.x - KitDaPedreira.Arena.Centro.x, y, uv.y - KitDaPedreira.Arena.Centro.y);

        /// <summary>Um ponto do quadro da arena no quadro do par.</summary>
        public static Vector2 ParaOPar(Vector3 local) => KitDaPedreira.Arena.Centro + new Vector2(local.x, local.z);

        public static Matrix4x4 Em(Vector3 p, float giro) => Matrix4x4.TRS(p, Quaternion.Euler(0f, giro, 0f), Vector3.one);

        /// <summary>A jaula i (0 a dos presos, 1 a do gladiador): o meio, no chão do fundo, e o giro.</summary>
        public static (Vector3 meio, float giro) Jaula(int i)
        {
            float a = i == 0 ? AnguloDaJaulaDosPresos : AnguloDaJaulaDoGladiador;
            return (Polar(RaioDasJaulas, a, Fundo), GiroDeFora(a));
        }

        /// <summary>Um ponto no quadro da jaula i (x para o lado, z para as costas) no quadro da arena.</summary>
        public static Vector3 NaJaula(int i, Vector3 local)
        {
            var (meio, giro) = Jaula(i);
            return Em(meio, giro).MultiplyPoint3x4(local);
        }

        /// <summary>A estaca do chefe (o meio do fundo).</summary>
        public static Vector3 Estaca => new Vector3(0f, Fundo, 0f);

        public static Vector3 PeDaEscada => Polar(RaioDoPe, AnguloDoPe, Fundo);
        public static Vector3 TopoDaEscada => Polar(RaioDoTopo, AnguloDoTopo, 0f);

        /// <summary>O giro da escada (ela sobe para +z, do pé para o topo).</summary>
        public static float GiroDaEscada
        {
            get
            {
                var d = TopoDaEscada - PeDaEscada;
                return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            }
        }

        /// <summary>O patamar: o meio (do fundo à beira) e o tamanho, no giro <see cref="GiroDeFora"/>(225).</summary>
        public static Vector3 MeioDoPatamar => Polar((PatamarDe + PatamarAte) * 0.5f, AnguloDoTopo, Fundo * 0.5f);
        public static Vector3 TamanhoDoPatamar => new Vector3(LarguraDoPatamar, -Fundo, PatamarAte - PatamarDe);

        /// <summary>
        /// O caminho do gladiador (no quadro da arena), de cima para baixo: a beira atrás do camarote, o meio da jaula do anel
        /// de 225° (aberta), o patamar, o topo e o pé da escada, o lado aberto da jaula 2 e o lugar dele dentro dela.
        /// </summary>
        public static List<Vector3> CaminhoDoGladiador()
        {
            return new List<Vector3>
            {
                Polar(23f, AnguloDoTopo), Polar(18.4f, AnguloDoTopo), Polar(15.5f, AnguloDoTopo), TopoDaEscada, PeDaEscada,
                NaJaula(1, new Vector3(-2.7f, 0f, 0f)), NaJaula(1, new Vector3(-0.6f, 0f, -0.2f)),
            };
        }

        /// <summary>Para onde o gladiador vai quando a luta começa (o meio do caminho entre a jaula 2 e a estaca).</summary>
        public static Vector3 LugarDaLuta => Polar(9f, 170f, Fundo);

        /// <summary>O ponto do fundo longe do chefe (a ação 206 do F1: o teste da saída).</summary>
        public static Vector3 FundoLongeDoChefe => Polar(11f, 60f, Fundo);

        /// <summary>Os 6 lugares dos presos na jaula 1, no quadro do par (o ponto e o giro do par, olhando para o fosso).</summary>
        public static List<(Vector2 ponto, float giro)> PresosNoPar()
        {
            var (_, giro) = Jaula(0);
            var lista = new List<(Vector2, float)>();
            foreach (var p in KitDaArena.PontosNaJaula()) lista.Add((ParaOPar(NaJaula(0, p)), giro + 180f));
            return lista;
        }

        /// <summary>
        /// Os 6 lugares da plateia (no quadro da arena): os 3 do meio do degrau de baixo de cada arquibancada, intercalados; o
        /// giro (para o fosso) e se senta (o do meio de cada trio fica de pé).
        /// </summary>
        public static List<(Vector3 ponto, float giro, bool sentado)> LugaresDaPlateia()
        {
            var lista = new List<(Vector3, float, bool)>();
            var pontos = KitDaArena.PontosDaArquibancada(ComprimentoDaArquibancada);
            var leste = Em(DoPar(ArquibancadaLeste), GiroDaArquibancadaLeste);
            var sul = Em(DoPar(ArquibancadaSul), GiroDaArquibancadaSul);
            for (int i = 0; i < 3 && i < pontos.Count; i++)
            {
                lista.Add((leste.MultiplyPoint3x4(pontos[i]), GiroDaArquibancadaLeste + 180f, i != 1));
                lista.Add((sul.MultiplyPoint3x4(pontos[i]), GiroDaArquibancadaSul + 180f, i != 1));
            }
            return lista;
        }

        /// <summary>O giro do camarote (a frente, -z, para o meio do fosso).</summary>
        public static float GiroDoCamarote
        {
            get
            {
                var c = DoPar(Camarote);
                return Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg;
            }
        }

        /// <summary>O giro do mirante, no quadro do par (a frente, -z, e a luneta para o meio do fosso).</summary>
        public static float GiroDoMirante
        {
            get
            {
                var d = KitDaPedreira.Arena.Centro - Mirante;
                return Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg;
            }
        }

        // ------------------------------------------------------------------ no mundo

        /// <summary>
        /// O quadro da arena no mundo (o meio do fosso na altura da beira, a do chão na <see cref="KitDaPedreira.Arena.Borda"/>,
        /// como a peça "Arena" do lote 2). Falso sem o Lakewood.
        /// </summary>
        public static bool Quadro(LugarDaParteC l, out Matrix4x4 M)
        {
            M = Matrix4x4.identity;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (l == null || chao == null) return false;
            var b = l.DoPar(KitDaPedreira.Arena.Borda);
            float beira = chao.Altura(b.x, b.y);
            var c = l.DoPar(KitDaPedreira.Arena.Centro);
            M = Matrix4x4.TRS(OrigemDeLakewood.NoMundo(new Vector3(c.x, beira, c.y)), Quaternion.Euler(0f, l.GiroDoPar, 0f), Vector3.one);
            return true;
        }

        /// <summary>Um ponto do quadro da arena no mundo (o zero sem o Lakewood).</summary>
        public static Vector3 NoMundo(LugarDaParteC l, Vector3 local) => Quadro(l, out var M) ? M.MultiplyPoint3x4(local) : Vector3.zero;

        /// <summary>O meio do fundo do fosso no mundo (a estaca).</summary>
        public static Vector3 EstacaNoMundo(LugarDaParteC l) => NoMundo(l, Estaca);

        /// <summary>O mirante no mundo: o pé (no chão de lá) e o piso (6 m acima), e a luneta.</summary>
        public static bool MiranteNoMundo(LugarDaParteC l, out Vector3 piso, out float giroNoMundo)
        {
            piso = default;
            giroNoMundo = 0f;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (l == null || chao == null) return false;
            var q = l.DoPar(Mirante);
            var pe = OrigemDeLakewood.NoMundo(new Vector3(q.x, chao.Altura(q.x, q.y), q.y));
            giroNoMundo = l.GiroDoPar + GiroDoMirante;
            var M = Matrix4x4.TRS(pe, Quaternion.Euler(0f, giroNoMundo, 0f), Vector3.one);
            piso = M.MultiplyPoint3x4(new Vector3(0f, KitDaArena.PisoDoMirante + 0.05f, 0.6f));
            return true;
        }
    }

    public sealed partial class LugaresNaCena
    {
        /// <summary>Os nomes das peças da arena (o F12).</summary>
        public const string PecaDoFossoDaArena = "Arena: o fosso", PecaDaArquibancadaLeste = "Arena: a arquibancada leste",
                            PecaDaArquibancadaSul = "Arena: a arquibancada sul", PecaDoCamarote = "Arena: o camarote e os holofotes",
                            PecaDoMirante = "Arena: o mirante";

        // (13/12/2026, a Parte C, lote 3, onda 2: o F12, o projeto 11.2) as peças da arena, no quadro da peça "Arena" do lote 2 (o
        // meio do fosso, na altura da beira; Vale = Ligada; 250/300 m; o mirante 300/350): o fundo (as 2 jaulas, a estaca com a
        // lona, a escada do gladiador e o patamar), as 2 arquibancadas, o camarote com os 2 holofotes e o mirante com a luneta
        partial void PecasDaArena(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null || l.Tipo != TipoDoLugarC.Pedreira) return;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return;
            int antes = m.Pecas.Count, k = 60;   // (as sementes depois das do lote 2 e da cidade do clã)
            var bq = l.DoPar(KitDaPedreira.Arena.Borda);
            float beira = chao.Altura(bq.x, bq.y);
            var centro = KitDaPedreira.Arena.Centro;

            // o fundo do fosso: as jaulas, a estaca com a lona, a escada do gladiador e o patamar
            {
                var p = NovaPecaDaArena(l, chao, PecaDoFossoDaArena, centro, k++, beira, false);
                var semPassagem = new List<(Vector3 meio, Vector3 tam, float giro)>();
                int sementeDaGrade = p.Semente + 1;
                p.Fazer = (vis, col, s) =>
                {
                    var lista = new List<(Vector3 meio, Vector3 tam, float giro)>();
                    FazerOFossoDaArena(vis, col, new System.Random(s), lista);
                    lock (semPassagem)
                    {
                        semPassagem.Clear();
                        semPassagem.AddRange(lista);
                    }
                };
                p.Depois = go =>
                {
                    // a grade da jaula dos presos: à parte, para subir na luta (a GradeDaArena lê a fase)
                    var mr = go.GetComponent<MeshRenderer>();
                    var mg = new MalhaDeObra(1024);
                    KitDaArena.GradeDaJaula(mg, Matrix4x4.identity, new System.Random(sementeDaGrade));
                    var grade = new GameObject("Grade da jaula dos presos");
                    grade.transform.SetParent(go.transform, false);
                    var (meioDaJaula, giroDaJaula) = DesenhoDaArena.Jaula(0);
                    grade.transform.SetLocalPositionAndRotation(meioDaJaula, Quaternion.Euler(0f, giroDaJaula, 0f));
                    grade.AddComponent<MeshFilter>().sharedMesh = mg.ParaMesh("Arena: a grade da jaula dos presos");
                    grade.AddComponent<MeshRenderer>().sharedMaterial = mr != null ? mr.sharedMaterial : null;
                    grade.AddComponent<GradeDaArena>();
                    // as áreas de dentro: embaixo da lona e das 2 jaulas (a sombra e a neblina)
                    AreaInternaDaArena(go.transform, DesenhoDaArena.Estaca + Vector3.up * (KitDaArena.AlturaDaLona * 0.5f), 0f,
                                       new Vector3(KitDaArena.LadoDaLona, KitDaArena.AlturaDaLona, KitDaArena.LadoDaLona));
                    for (int j = 0; j < 2; j++)
                    {
                        var (meio, giro) = DesenhoDaArena.Jaula(j);
                        AreaInternaDaArena(go.transform, meio + Vector3.up * (KitDaArena.TamanhoDaJaula.y * 0.5f), giro, KitDaArena.TamanhoDaJaula);
                    }
                    // a escada e o patamar não são caminho de zumbi (o NavMeshDoMundo.SemPassagem; sai com a peça)
                    var fechada = go.AddComponent<PassagemFechadaDaArena>();
                    lock (semPassagem)
                        foreach (var (meio, tam, giro) in semPassagem)
                            fechada.Por(go.transform.TransformPoint(meio), tam, go.transform.eulerAngles.y + giro);
                };
                LogDoCasco(p);
                m.Por(p);
            }

            // as 2 arquibancadas
            foreach (var (nome, ondeNoPar, giroDela) in new[]
            {
                (PecaDaArquibancadaLeste, DesenhoDaArena.ArquibancadaLeste, DesenhoDaArena.GiroDaArquibancadaLeste),
                (PecaDaArquibancadaSul, DesenhoDaArena.ArquibancadaSul, DesenhoDaArena.GiroDaArquibancadaSul),
            })
            {
                var p = NovaPecaDaArena(l, chao, nome, centro, k++, beira, false);
                var A = DesenhoDaArena.Em(DesenhoDaArena.DoPar(ondeNoPar), giroDela);
                p.Fazer = (vis, col, s) => KitDaArena.Arquibancada(vis, col, A, DesenhoDaArena.ComprimentoDaArquibancada, out _, new System.Random(s));
                LogDoCasco(p);
                m.Por(p);
            }

            // o camarote (com o alto-falante) e os 2 holofotes (a luz acende só na chamada e na luta: o HolofoteDaArena)
            {
                var p = NovaPecaDaArena(l, chao, PecaDoCamarote, centro, k++, beira, false);
                var C = DesenhoDaArena.Em(DesenhoDaArena.DoPar(DesenhoDaArena.Camarote), DesenhoDaArena.GiroDoCamarote);
                p.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    KitDaArena.Camarote(vis, col, C, out _, r);
                    foreach (float a in DesenhoDaArena.AngulosDosHolofotes)
                        KitDaArena.Holofote(vis, col, DesenhoDaArena.Em(DesenhoDaArena.Polar(DesenhoDaArena.RaioDosHolofotes, a), DesenhoDaArena.GiroDeFora(a)), r);
                };
                p.Depois = go =>
                {
                    foreach (float a in DesenhoDaArena.AngulosDosHolofotes)
                    {
                        var H = DesenhoDaArena.Em(DesenhoDaArena.Polar(DesenhoDaArena.RaioDosHolofotes, a), DesenhoDaArena.GiroDeFora(a));
                        var lampada = H.MultiplyPoint3x4(KitDaArena.LuzDoHolofoteDaArena);
                        var luzGo = new GameObject("Holofote da arena");
                        luzGo.transform.SetParent(go.transform, false);
                        luzGo.transform.localPosition = lampada;
                        var mira = DesenhoDaArena.Estaca - lampada;
                        luzGo.transform.localRotation = Quaternion.LookRotation(mira.normalized, Vector3.up);
                        var luz = luzGo.AddComponent<Light>();
                        luz.type = LightType.Spot;
                        luz.range = DesenhoDaArena.AlcanceDoHolofote;
                        luz.spotAngle = DesenhoDaArena.AberturaDoHolofote;
                        luz.innerSpotAngle = DesenhoDaArena.AberturaDoHolofote * 0.6f;
                        luz.intensity = DesenhoDaArena.ForcaDoHolofote;
                        luz.color = new Color(1f, 0.94f, 0.8f);
                        luz.shadows = LightShadows.None;
                        luz.enabled = false;
                        luzGo.AddComponent<HolofoteDaArena>().luz = luz;
                    }
                };
                LogDoCasco(p);
                m.Por(p);
            }

            // o mirante fora do alambrado norte, com a luneta (no chão de lá: a altura da peça é a do chão)
            {
                var p = NovaPecaDaPedreira(l, chao, PecaDoMirante, DesenhoDaArena.Mirante, k++, out _);
                p.RaioDeMontar = DesenhoDaArena.RaioDeMontarDoMirante;
                p.RaioDeSair = DesenhoDaArena.RaioDeSairDoMirante;
                float giro = DesenhoDaArena.GiroDoMirante;
                var Mm = DesenhoDaArena.Em(Vector3.zero, giro);
                p.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    KitDaArena.Mirante(vis, col, Mm, out _, r);
                    KitDaArena.Luneta(vis, Mm * DesenhoDaArena.Em(KitDaArena.LunetaNoMirante, 0f), r);
                };
                p.Depois = go =>
                {
                    var pe = Mm.MultiplyPoint3x4(KitDaArena.LunetaNoMirante);
                    var olho = Mm.MultiplyPoint3x4(KitDaArena.LunetaNoMirante + KitDaArena.OlhoDaLuneta);
                    LunetaNaMira.Por(go.transform, pe, giro, olho, l);
                };
                LogDoCasco(p);
                m.Por(p);
            }
            Debug.Log($"[Arena] {l.Nome}: {m.Pecas.Count - antes} peças da arena na lista (montam a {DesenhoDaArena.RaioDeMontar:0} m; o mirante a {DesenhoDaArena.RaioDeMontarDoMirante:0} m).");
        }

        // uma peça da arena: o meio do fosso, na altura da beira; 250/300 m
        static PecaDoLugar NovaPecaDaArena(LugarDaParteC l, ChaoDeLakewood chao, string nome, Vector2 meioNoPar, int k, float beira, bool silhueta)
        {
            var p = NovaPecaDaPedreira(l, chao, nome, meioNoPar, k, out _, beira);
            p.RaioDeMontar = DesenhoDaArena.RaioDeMontar;
            p.RaioDeSair = DesenhoDaArena.RaioDeSair;
            p.TrocaASilhueta = silhueta;
            return p;
        }

        // o fundo (no quadro da arena: o fundo em y = -7): as 2 jaulas (a dos presos sem a grade, que vai à parte; a do
        // gladiador com o lado da escada aberto), a estaca com a lona (sem a corrente no chão: o chefe está nela), a escada do
        // gladiador e o patamar maciço até a linha da grade; 'semPassagem': as 2 caixas (a escada inteira e o patamar) que o
        // NavMesh marca como sem passagem
        static void FazerOFossoDaArena(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, System.Random r,
                                       List<(Vector3 meio, Vector3 tam, float giro)> semPassagem)
        {
            var (m0, g0) = DesenhoDaArena.Jaula(0);
            KitDaArena.Jaula(vis, col, DesenhoDaArena.Em(m0, g0), out _, r, LadosDaJaula.Nenhum, false);
            var (m1, g1) = DesenhoDaArena.Jaula(1);
            KitDaArena.Jaula(vis, col, DesenhoDaArena.Em(m1, g1), out _, r, LadosDaJaula.Esquerdo, true);
            KitDaArena.EstacaECorrente(vis, col, DesenhoDaArena.Em(DesenhoDaArena.Estaca, 0f), 0f, out _, r);
            // a escada (sobe 7 m, do pé no fundo até o topo na altura da beira)
            float giroDaEscada = DesenhoDaArena.GiroDaEscada, altura = -DesenhoDaArena.Fundo;
            var E = DesenhoDaArena.Em(DesenhoDaArena.PeDaEscada, giroDaEscada);
            // (16/12/2026, o conserto do Play, D5 da arena: a rodada 1 dos consertos) com o patamar recuado para 13,75 m ficava um vão
            // entre o último degrau e o patamar (no meio e do lado de fora, s 10,75–11,5): o patamar maciço de 1,5 m depois do topo o fecha
            const float patamarNoTopo = 1.5f;
            KitDaCidadeDoCla.Escada(vis, col, E, altura, DesenhoDaArena.LarguraDaEscada, out _, r, patamarNoTopo);
            float comprimento = KitDaCidadeDoCla.ComprimentoDaEscada(altura) + patamarNoTopo;
            semPassagem.Add((E.MultiplyPoint3x4(new Vector3(0f, altura * 0.5f, comprimento * 0.5f)),
                             new Vector3(DesenhoDaArena.LarguraDaEscada + 0.6f, altura + 3f, comprimento + 0.6f), giroDaEscada));
            // o patamar: entulho com o tampo de tábua, do fundo até a beira
            float giroDoPatamar = DesenhoDaArena.GiroDeFora(DesenhoDaArena.AnguloDoTopo);
            var meio = DesenhoDaArena.MeioDoPatamar;
            var tam = DesenhoDaArena.TamanhoDoPatamar;
            vis.Caixa(DesenhoDaArena.Em(meio + Vector3.down * 0.05f, giroDoPatamar), tam - new Vector3(0f, 0.1f, 0f), "Entulho");
            vis.Caixa(DesenhoDaArena.Em(new Vector3(meio.x, -0.05f, meio.z), giroDoPatamar), new Vector3(tam.x + 0.1f, 0.1f, tam.z), "MadeiraVelha");
            col.Add((meio, tam, giroDoPatamar));
            semPassagem.Add((meio, tam + new Vector3(0.6f, 3f, 0.6f), giroDoPatamar));
        }

        static void AreaInternaDaArena(Transform pai, Vector3 meio, float giro, Vector3 tamanho)
        {
            var ai = new GameObject("Área interna");
            ai.transform.SetParent(pai, false);
            ai.transform.SetLocalPositionAndRotation(meio, Quaternion.Euler(0f, giro, 0f));
            ai.AddComponent<AreaInterna>().tamanho = tamanho;
        }
    }

    /// <summary>
    /// (13/12/2026, a Parte C, lote 3, onda 2: o F12) A grade da jaula dos presos: sobe pelas guias na luta e no fim, desce na
    /// calma (em cada máquina, pela fase da arena no <see cref="SobreviventesDoMundo.Lote3"/>; só visual, sem colisão).
    /// </summary>
    public sealed class GradeDaArena : MonoBehaviour
    {
        const float Subir = 2.5f;
        Vector3 _embaixo;
        float _k;

        void Awake() => _embaixo = transform.localPosition;

        void Update()
        {
            var f = SobreviventesDoMundo.Lote3.Fase;
            bool aberta = f == FaseDaArena.Luta || f == FaseDaArena.Fim;
            float k = Mathf.MoveTowards(_k, aberta ? 1f : 0f, Time.deltaTime / Subir);
            if (Mathf.Approximately(k, _k)) return;
            _k = k;
            transform.localPosition = _embaixo + transform.localRotation * (KitDaArena.AberturaDaGrade * Mathf.SmoothStep(0f, 1f, _k));
        }

        void OnDestroy()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
        }
    }

    /// <summary>(13/12/2026, a Parte C, lote 3, onda 2: o F12) Um holofote da arena: aceso só na chamada e na luta (em cada máquina).</summary>
    public sealed class HolofoteDaArena : MonoBehaviour
    {
        public Light luz;

        void Update()
        {
            if (luz == null) return;
            var f = SobreviventesDoMundo.Lote3.Fase;
            bool acesa = f == FaseDaArena.Chamando || f == FaseDaArena.Luta;
            if (luz.enabled != acesa) luz.enabled = acesa;
        }
    }

    /// <summary>
    /// (13/12/2026, a Parte C, lote 3, onda 2: o F12) As caixas sem passagem de uma peça (a escada do gladiador e o patamar) no
    /// <see cref="NavMeshDoMundo.SemPassagem"/>: entram com a peça e saem com ela (o NavMesh as lê na próxima montagem).
    /// </summary>
    public sealed class PassagemFechadaDaArena : MonoBehaviour
    {
        readonly List<(Vector3 meio, Vector3 tamanho, float giro)> _minhas = new List<(Vector3, Vector3, float)>();

        public void Por(Vector3 meio, Vector3 tamanho, float giro)
        {
            var x = (meio, tamanho, giro);
            NavMeshDoMundo.SemPassagem.Add(x);
            _minhas.Add(x);
        }

        void OnDestroy()
        {
            foreach (var x in _minhas) NavMeshDoMundo.SemPassagem.Remove(x);
            _minhas.Clear();
        }
    }
}
