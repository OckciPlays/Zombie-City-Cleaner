using System;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12-13/12/2026, a Parte C, lote 3, onda 2: o F13, o projeto 12.1 e 12.2) As peças da casa de força da usina (o lugar "Usina"),
    /// pelo kit do K3b (<see cref="KitDaUsina"/>). Cada peça do salão vai no piso dele (<see cref="UsinaDeLakewood.PisoDoSalao"/>),
    /// com o giro da usina e o M do kit (<see cref="KitDaUsina.DoSalaoParaAPeca"/>):
    ///  - "Dentro" (450/520 m): sem malha; a <see cref="AreaInterna"/> do salão inteiro (os Ocos de dentro ficam acordados ao meio-dia);
    ///  - "Salão oeste" e "Salão leste" (80/100): os geradores, as passarelas a +10 m (só enfeite) e o entulho de cada metade;
    ///  - "Mezanino" (80/100): a laje a +5 m com a escada de 2 lances e o corpo da sala (o saque 1012); fica em todo estado (quem
    ///    está em cima não cai quando a sala troca);
    ///  - "Sala apagada" e "Sala tomada" (80/100): a sala de controle pelo estado do lugar (Apagada ou Vazio), com o painel ("Sem
    ///    ninguém para operar isto."). A sala que aparece só troca com o jogador desta máquina a mais de 40 m dela (sem trocar os
    ///    móveis na frente de ninguém);
    ///  - "Oficina" (80/100): embaixo do mezanino, com o gerador da masmorra (o <see cref="GeradorDaUsina"/>);
    ///  - "Corredor" (80/100): o corredor de inspeção, o vestiário (6 caixotes 1012), o depósito (2 baús 1012), 2 corpos com o
    ///    caixote ao lado e o alçapão "RESTRICTED AREA" trancado;
    ///  - "Porta fechada" (sem a Parte C) e "Porta meio aberta" (com ela), 700/800 m, em toda época: a porta de enrolar da
    ///    parede leste (saiu do desenho do Awake);
    ///  - "Porta leste", "Porta oeste", "Galeria 1", "Galeria 2" (60/80): sem malha, o <see cref="PortaTrancadaNaMira"/> nas portas
    ///    de gente das pontas ("A porta está emperrada.") e nas bocas das galerias ("Uma porta de aço da galeria.").
    /// Todas com a Parte C ligada (o Vale), menos a "Porta fechada" (o contrário). Nenhuma luz além da do gerador.
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        /// <summary>Os nomes das peças da usina (o F1 e o log).</summary>
        public const string PecaDentroDaUsina = "Dentro", PecaSalaoOeste = "Salão oeste", PecaSalaoLeste = "Salão leste", PecaMezanino = "Mezanino",
                            PecaSalaApagada = "Sala apagada", PecaSalaTomada = "Sala tomada", PecaOficina = "Oficina", PecaCorredor = "Corredor",
                            PecaPortaFechada = "Porta fechada", PecaPortaMeioAberta = "Porta meio aberta";
        /// <summary>As dicas das portas trancadas da usina (o projeto 12.1 e 12.2).</summary>
        public const string DicaDaPortaEmperrada = "A porta está emperrada.", DicaDaGaleria = "Uma porta de aço da galeria.",
                            DicaDoAlcapao = "Uma porta de aço. Daqui para baixo, as galerias.";
        /// <summary>Os raios da peça "Dentro", da porta de enrolar (a saída; a entrada é o RegrasDoLote3.MontarPortaDaUsina) e das portas emperradas.</summary>
        const float MontarDentroDaUsina = 450f, SairDentroDaUsina = 520f, SairPortaDaUsina = 800f, MontarPortaEmperrada = 60f, SairPortaEmperrada = 80f;
        /// <summary>A sala de controle só troca (apagada ↔ tomada) com o jogador desta máquina a mais disto do meio dela (m).</summary>
        const float LongeDaSalaParaTrocar = 40f;
        /// <summary>O meio de cada peça no salão (u, v): os mesmos do catálogo do K3b.</summary>
        static readonly Vector2 MeioDoSalaoOeste = new Vector2(630.5f, 52f), MeioDoSalaoLeste = new Vector2(699.5f, 52f), MeioDoMezanino = new Vector2(690f, 32f),
                                MeioDaSala = new Vector2(712f, 28.5f), MeioDaOficina = new Vector2(712f, 29f), MeioDoCorredor = new Vector2(620f, 29f);
        /// <summary>A divisa das metades do salão (u): os geradores 613 e 648 e a metade oeste das passarelas de um lado; o resto do outro.</summary>
        const float DivisaDoSalao = 665f;
        /// <summary>O giro dos geradores no salão (a frente, com as portinholas e a placa, para o lado do mezanino e da porta).</summary>
        const float GiroDosGeradores = 180f;
        /// <summary>
        /// O topo da plataforma de concreto na frente da porta de enrolar (a do Awake, pe + 0,2): a porta meio aberta deixa os 2 m do
        /// projeto acima dela (a cortina a 2,2 m do pé). Com 2 m do pé, sobrava 1,8 m em cima da plataforma: o jogador (1,8 m) não passava.
        /// </summary>
        public const float TopoDaPlataformaDaPorta = 0.2f;

        // a sala de controle que aparece nesta máquina (Apagada ou Vazio; decidida na primeira consulta) e o meio dela no mundo
        static EstadoDoLugar _salaDaUsina = EstadoDoLugar.Apagada;
        static bool _salaDecidida;
        static Vector3 _meioDaSalaDaUsina;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAUsina()
        {
            _salaDaUsina = EstadoDoLugar.Apagada;
            _salaDecidida = false;
            _meioDaSalaDaUsina = Vector3.zero;
        }

        // (a partida nova: a sala é decidida de novo pelo estado da partida, sem esperar o jogador se afastar 40 m)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirAPartidaDaUsina()
        {
            GanchosDaParteC.AoComecarAPartida -= EsquecerASalaDaUsina;
            GanchosDaParteC.AoComecarAPartida += EsquecerASalaDaUsina;
        }

        static void EsquecerASalaDaUsina() => _salaDecidida = false;

        // as saídas do kit (o Fazer, numa Task) para o Depois (na thread principal)
        sealed class SaidasDaUsina
        {
            public AberturaDoKit Painel, Gerador, Alcapao;
            public volatile bool TemPainel, TemGerador, TemAlcapao;
        }

        partial void PecasDaUsina(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null || l.Tipo != TipoDoLugarC.Usina) return;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            var usina = chao != null ? chao.Usina : null;
            if (usina == null || !usina.Tem) return;
            int antes = m.Pecas.Count, indice = l.Indice;
            float pe = usina.AlturaDoPe, piso = usina.PisoDoSalao;
            Func<bool> ligada = () => RegrasDaParteC.Ligada;
            _salaDecidida = false;
            _meioDaSalaDaUsina = NaUsina(usina, MeioDaSala.x, piso + KitDaUsina.PisoDoMezanino, MeioDaSala.y);

            // o barulho do gerador para os zumbis (no anfitrião, fora das peças: o RoncoDaUsina), nos 2 pontos do kit
            var barulho = KitDaUsina.BarulhoDoGerador;
            var pontos = new Vector3[barulho.Length];
            for (int i = 0; i < barulho.Length; i++) pontos[i] = NaUsina(usina, barulho[i].x, piso + barulho[i].y, -barulho[i].z);
            RoncoDaUsina.Por(transform, pontos);

            // o "Dentro": a área interna do salão inteiro (do pé - 0,5 ao forro)
            var c = UsinaDeLakewood.CasaDeForca;
            var dentro = NovaPecaDaUsina(l, usina, PecaDentroDaUsina, c.center, pe, MontarDentroDaUsina, SairDentroDaUsina, 0, ligada);
            dentro.Fazer = (vis, col, sem) => { };
            dentro.Depois = go =>
            {
                var ai = new GameObject("Área interna (o salão)");
                ai.transform.SetParent(go.transform, false);
                ai.transform.localPosition = new Vector3(0f, (KitDaUsina.AlturaDoSalao - 0.5f) * 0.5f, 0f);
                ai.AddComponent<AreaInterna>().tamanho = new Vector3(c.width, KitDaUsina.AlturaDoSalao + 0.5f, c.height);
                Debug.Log($"[Usina] dentro: a área interna do salão ({c.width:0} × {c.height:0} × {KitDaUsina.AlturaDoSalao + 0.5f:0.0} m).");
            };
            m.Por(dentro);

            // as duas metades do salão: os geradores, as passarelas (só enfeite: sem caixa) e o entulho
            m.Por(MetadeDoSalao(l, usina, PecaSalaoOeste, MeioDoSalaoOeste, piso, 1, ligada, true));
            m.Por(MetadeDoSalao(l, usina, PecaSalaoLeste, MeioDoSalaoLeste, piso, 2, ligada, false));

            // o mezanino (a laje e a escada; o corpo da sala com o caixote dele): em todo estado
            {
                var M = KitDaUsina.DoSalaoParaAPeca(MeioDoMezanino.x, MeioDoMezanino.y);
                var mz = NovaPecaDaUsina(l, usina, PecaMezanino, MeioDoMezanino, piso, RegrasDoLote3.MontarUsinaDentro, RegrasDoLote3.SairUsinaDentro, 3, ligada);
                var corpos = KitDaUsina.PontosDosCorpos;
                mz.Caixas.Add(CaixaDoCorpo(M, corpos[2]));
                mz.Fazer = (vis, col, sem) =>
                {
                    var r = new System.Random(sem);
                    KitDaUsina.Mezanino(vis, col, M, out _, r);
                    CorpoComCaixote(vis, col, M, corpos[2], r);
                };
                mz.Depois = go => Debug.Log($"[Usina] mezanino montado ({mz.Triangulos} tri; o corpo da sala com o caixote).");
                m.Por(mz);
            }

            // a sala de controle pelo estado (a que aparece troca longe do jogador), com o painel
            m.Por(SalaDaUsina(l, usina, PecaSalaApagada, EstadoDoLugar.Apagada, piso, 4));
            m.Por(SalaDaUsina(l, usina, PecaSalaTomada, EstadoDoLugar.Vazio, piso, 5));

            // a oficina, com o gerador da masmorra
            {
                var M = KitDaUsina.DoSalaoParaAPeca(MeioDaOficina.x, MeioDaOficina.y);
                var saidas = new SaidasDaUsina();
                var of = NovaPecaDaUsina(l, usina, PecaOficina, MeioDaOficina, piso, RegrasDoLote3.MontarUsinaDentro, RegrasDoLote3.SairUsinaDentro, 6, ligada);
                of.Fazer = (vis, col, sem) =>
                {
                    KitDaUsina.Oficina(vis, col, M, out var gerador, new System.Random(sem));
                    saidas.Gerador = KitDaUsina.Levar(gerador, M);
                    saidas.TemGerador = true;
                };
                of.Depois = go =>
                {
                    if (!saidas.TemGerador) return;
                    var luz = go.transform.TransformPoint(M.MultiplyPoint3x4(KitDaUsina.LuzDoGeradorDaMasmorra));
                    GeradorDaUsina.Por(go.transform, saidas.Gerador, luz);
                    Debug.Log($"[Usina] oficina montada ({of.Triangulos} tri), com o gerador da masmorra.");
                };
                m.Por(of);
            }

            // o corredor: as caixas do vestiário e do depósito, os 2 corpos com o caixote, o alçapão trancado
            {
                var M = KitDaUsina.DoSalaoParaAPeca(MeioDoCorredor.x, MeioDoCorredor.y);
                var saidas = new SaidasDaUsina();
                var co = NovaPecaDaUsina(l, usina, PecaCorredor, MeioDoCorredor, piso, RegrasDoLote3.MontarUsinaDentro, RegrasDoLote3.SairUsinaDentro, 7, ligada);
                var corpos = KitDaUsina.PontosDosCorpos;
                co.Caixas.AddRange(KitDaUsina.CaixasDoCorredor(M));
                co.Caixas.Add(CaixaDoCorpo(M, corpos[0]));
                co.Caixas.Add(CaixaDoCorpo(M, corpos[1]));
                co.Fazer = (vis, col, sem) =>
                {
                    var r = new System.Random(sem);
                    KitDaUsina.Corredor(vis, col, M, out var alcapao, r);
                    CorpoComCaixote(vis, col, M, corpos[0], r);
                    CorpoComCaixote(vis, col, M, corpos[1], r);
                    saidas.Alcapao = KitDaUsina.Levar(alcapao, M);
                    saidas.TemAlcapao = true;
                };
                co.Depois = go =>
                {
                    if (saidas.TemAlcapao)
                    {
                        var a = saidas.Alcapao;
                        PortaTrancadaNaMira.Por(go.transform, a.Meio - new Vector3(0f, a.Tamanho.y * 0.5f, 0f), a.Giro, a.Tamanho, DicaDoAlcapao);
                    }
                    Debug.Log($"[Usina] corredor montado ({co.Triangulos} tri, {co.Caixas.Count} caixas que abrem, o alçapão trancado).");
                };
                m.Por(co);
            }

            // a porta de enrolar da parede leste: fechada sem a Parte C (como antes), meio aberta com ela (a entrada); em toda época
            {
                var meio = new Vector2(UsinaDeLakewood.CasaDeForca.xMax, KitDaUsina.VDaPortaDeEnrolar);
                var M = KitDaUsina.DoSalaoParaAPeca(meio.x, meio.y) * KitDaUsina.PortaDeEnrolarNoSalao;
                var fechada = NovaPecaDaUsina(l, usina, PecaPortaFechada, meio, pe, RegrasDoLote3.MontarPortaDaUsina, SairPortaDaUsina, 8, () => !RegrasDaParteC.Ligada);
                fechada.SoDepois = false;
                fechada.Fazer = (vis, col, sem) => KitDaUsina.PortaDeEnrolar(vis, col, M, 0f, new System.Random(sem));
                fechada.Depois = go => Debug.Log("[Usina] porta fechada (sem a Parte C).");
                m.Por(fechada);
                var aberta = NovaPecaDaUsina(l, usina, PecaPortaMeioAberta, meio, pe, RegrasDoLote3.MontarPortaDaUsina, SairPortaDaUsina, 8, ligada);
                aberta.SoDepois = false;
                aberta.Fazer = (vis, col, sem) => KitDaUsina.PortaDeEnrolar(vis, col, M, KitDaUsina.AbertaDaPortaDeEnrolar + TopoDaPlataformaDaPorta, new System.Random(sem));
                aberta.Depois = go => Debug.Log("[Usina] porta meio aberta (Parte C).");
                m.Por(aberta);
            }

            // as portas emperradas: as de gente das pontas (a parede inteira atrás) e as bocas das galerias
            m.Por(PortaEmperrada(l, usina, "Porta leste", UsinaDeLakewood.L(c.xMax, pe, UsinaDeLakewood.VDaPortaLeste), 90f, new Vector3(1.1f, 2.3f, 0.3f), DicaDaPortaEmperrada, 9));
            m.Por(PortaEmperrada(l, usina, "Porta oeste", UsinaDeLakewood.L(c.xMin, pe, UsinaDeLakewood.VDaPortaOeste), 90f, new Vector3(1.1f, 2.3f, 0.3f), DicaDaPortaEmperrada, 10));
            for (int g = 0; g < UsinaDeLakewood.UDasBocasDasGalerias.Length; g++)
                m.Por(PortaEmperrada(l, usina, $"Galeria {g + 1}", usina.PortaDaGaleria(UsinaDeLakewood.UDasBocasDasGalerias[g]), 0f, new Vector3(2.6f, 3f, 0.3f), DicaDaGaleria, 11 + g));

            Debug.Log($"[Usina] {l.Nome}: {m.Pecas.Count - antes} peças na lista (o piso do salão a {piso:0.00} m; o estado {SobreviventesDoMundo.EstadoDe(indice)}).");
        }

        // ------------------------------------------------------------------ as ajudas

        // um ponto da moldura da usina (u, y, v) no mundo
        static Vector3 NaUsina(UsinaDeLakewood usina, float u, float y, float v) => OrigemDeLakewood.NoMundo(usina.NoMundo(UsinaDeLakewood.L(u, y, v)));

        // uma peça da usina com o pé em (u, v) na altura y, o giro da usina
        static PecaDoLugar NovaPecaDaUsina(LugarDaParteC l, UsinaDeLakewood usina, string nome, Vector2 meio, float y, float montar, float sair, int k, Func<bool> vale) => new PecaDoLugar
        {
            Nome = nome, Centro = NaUsina(usina, meio.x, y, meio.y), Giro = usina.Giro, RaioDeMontar = montar, RaioDeSair = sair, SoDepois = true, SoAntes = false,
            Semente = unchecked(l.Semente * 31 + k * 7919 + 17), Vale = vale,
        };

        // uma metade do salão (o oeste: u < 665; o leste: o resto)
        static PecaDoLugar MetadeDoSalao(LugarDaParteC l, UsinaDeLakewood usina, string nome, Vector2 meio, float piso, int k, Func<bool> vale, bool oeste)
        {
            var M = KitDaUsina.DoSalaoParaAPeca(meio.x, meio.y);
            var p = NovaPecaDaUsina(l, usina, nome, meio, piso, RegrasDoLote3.MontarUsinaDentro, RegrasDoLote3.SairUsinaDentro, k, vale);
            p.Fazer = (vis, col, sem) =>
            {
                var r = new System.Random(sem);
                foreach (float u in KitDaUsina.UDosGeradores)
                    if (u < DivisaDoSalao == oeste) KitDaUsina.Gerador(vis, col, M * Em(KitDaUsina.S(u, 0f, KitDaUsina.VDosGeradores), GiroDosGeradores), r);
                if (oeste) KitDaUsina.Passarelas(vis, M, r, float.NegativeInfinity, DivisaDoSalao);
                else KitDaUsina.Passarelas(vis, M, r, DivisaDoSalao, float.PositiveInfinity);
                foreach (var (u, v, giro) in KitDaUsina.EntulhoNoSalao)
                    if (u < DivisaDoSalao == oeste) KitDaUsina.Entulho(vis, col, M * Em(KitDaUsina.S(u, 0f, v), giro), r);
            };
            p.Depois = go => Debug.Log($"[Usina] {nome} montado ({p.Triangulos} tri).");
            return p;
        }

        // a sala de controle de um estado (Apagada ou Vazio): vale com a Parte C e com a sala que aparece nesta máquina
        static PecaDoLugar SalaDaUsina(LugarDaParteC l, UsinaDeLakewood usina, string nome, EstadoDoLugar estado, float piso, int k)
        {
            var M = KitDaUsina.DoSalaoParaAPeca(MeioDaSala.x, MeioDaSala.y);
            int indice = l.Indice;
            var saidas = new SaidasDaUsina();
            var p = NovaPecaDaUsina(l, usina, nome, MeioDaSala, piso, RegrasDoLote3.MontarUsinaDentro, RegrasDoLote3.SairUsinaDentro, k,
                                    () => RegrasDaParteC.Ligada && SalaQueAparece(indice) == estado);
            p.Fazer = (vis, col, sem) =>
            {
                KitDaUsina.SalaDeControle(vis, col, M, estado, out var painel, new System.Random(sem));
                saidas.Painel = KitDaUsina.Levar(painel, M);
                saidas.TemPainel = true;
            };
            p.Depois = go =>
            {
                if (saidas.TemPainel) PainelDaUsina.Por(go.transform, saidas.Painel);
                Debug.Log($"[Usina] sala de controle {(estado == EstadoDoLugar.Vazio ? "tomada" : "apagada")} montada ({p.Triangulos} tri, o painel).");
            };
            return p;
        }

        // uma porta trancada sem malha (o gatilho no pé dela, na moldura da usina), com a dica
        static PecaDoLugar PortaEmperrada(LugarDaParteC l, UsinaDeLakewood usina, string nome, Vector3 naMoldura, float giro, Vector3 tamanho, string dica, int k)
        {
            var p = new PecaDoLugar
            {
                Nome = nome, Centro = OrigemDeLakewood.NoMundo(usina.NoMundo(naMoldura)), Giro = usina.Giro, RaioDeMontar = MontarPortaEmperrada,
                RaioDeSair = SairPortaEmperrada, SoDepois = true, Semente = unchecked(l.Semente * 31 + k * 7919 + 17), Vale = () => RegrasDaParteC.Ligada,
            };
            p.Fazer = (vis, col, sem) => { };
            p.Depois = go => PortaTrancadaNaMira.Por(go.transform, Vector3.zero, giro, tamanho, dica);
            return p;
        }

        // a sala pelo estado do lugar: tomada só no Vazio; em qualquer outro, a apagada
        static EstadoDoLugar SalaPeloEstado(EstadoDoLugar e) => e == EstadoDoLugar.Vazio ? EstadoDoLugar.Vazio : EstadoDoLugar.Apagada;

        /// <summary>
        /// A sala de controle que aparece nesta máquina (Apagada ou Vazio): segue o estado do lugar, mas só troca com o jogador
        /// local (a câmera) a mais de 40 m do meio dela, ou sem câmera. O Vale das duas peças da sala (a cada 0,25 s, por peça).
        /// A primeira consulta da partida pega o estado como está.
        /// </summary>
        public static EstadoDoLugar SalaQueAparece(int indice)
        {
            var agora = SalaPeloEstado(SobreviventesDoMundo.EstadoDe(indice));
            if (!_salaDecidida)
            {
                _salaDecidida = true;
                _salaDaUsina = agora;
            }
            if (agora == _salaDaUsina) return _salaDaUsina;
            var cam = Camera.main;
            if (cam != null)
            {
                var d = cam.transform.position - _meioDaSalaDaUsina;
                if (d.sqrMagnitude < LongeDaSalaParaTrocar * LongeDaSalaParaTrocar) return _salaDaUsina;
            }
            Debug.Log($"[Usina] a sala de controle: {(_salaDaUsina == EstadoDoLugar.Vazio ? "tomada" : "apagada")} → {(agora == EstadoDoLugar.Vazio ? "tomada" : "apagada")} (nesta máquina, longe dela).");
            _salaDaUsina = agora;
            return _salaDaUsina;
        }

        // o caixote dos pertences do corpo: ao lado dele, no rumo do corpo (o corpo deitado em u; o caixote 1,5 m para +u)
        static PontoDeCaixa CaixaDoCorpo(Matrix4x4 M, Vector3 corpo) => new PontoDeCaixa
        {
            Lugar = M.MultiplyPoint3x4(LugarDoCaixoteDoCorpo(corpo)), Giro = 0f, Forma = SaqueDoLugar.Caixote, Unidade = KitDaUsina.UnidadeDaUsina,
        };

        /// <summary>Onde fica o caixote de um corpo da usina (no quadro do salão): 1,5 m além da cabeça, na linha do corpo.</summary>
        public static Vector3 LugarDoCaixoteDoCorpo(Vector3 corpo) => corpo + new Vector3(1.5f, 0f, 0f);

        // o corpo no saco preto (deitado em u) e o caixote dos pertences ao lado (o modelo do kit da fazenda: a CaixaNaMira não desenha)
        static void CorpoComCaixote(MalhaDeObra vis, System.Collections.Generic.List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector3 corpo, System.Random r)
        {
            KitDoForte.SacoDeCorpo(vis, M * Em(corpo, 90f), r);
            KitDaFazenda.Caixote(vis, col, M * Em(LugarDoCaixoteDoCorpo(corpo), 0f), r);
        }

        // o M de um ponto com o giro em y (graus), sem o Quaternion (o Fazer roda numa Task)
        static Matrix4x4 Em(Vector3 p, float giro)
        {
            float a = giro * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            var m = Matrix4x4.identity;
            m.m00 = cs; m.m02 = sn; m.m20 = -sn; m.m22 = cs;
            m.m03 = p.x; m.m13 = p.y; m.m23 = p.z;
            return m;
        }
    }
}
