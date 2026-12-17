using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    // (11/12/2026, a Parte C do Docs/33, lote 1) O registro dos lugares da Parte C: as fazendas, o sítio antigo da West Shore e o
    // lugar de teste do F1. Escrito no construtor do ChaoDeLakewood (e, no Teste, pela main thread: o Centro, o Raio, o Ativo, a
    // OrigemDoPar e a MeiaCaixa); fixo depois do Awake do Lakewood. Os outros leem em qualquer thread. Tudo no espaço do MAPA.

    /// <summary>O tipo de um lugar da Parte C (só cresce no fim).</summary>
    public enum TipoDoLugarC : byte { Fazenda = 0, Teste = 1, Pedreira = 2, FortCrowley = 3, Usina = 4, BaseAliada = 5, Rival = 6 }

    /// <summary>O estado de um lugar (vai pela rede, um byte por lugar; só cresce no fim).</summary>
    public enum EstadoDoLugar : byte { Fechado = 0, Hostil = 1, Amigo = 2, Vazio = 3, Conquistado = 4, Apagada = 5, Ligada = 6 }

    /// <summary>Um lugar da Parte C (no espaço do mapa).</summary>
    public sealed class LugarDaParteC
    {
        /// <summary>A CHAVE do save: "Farm 1" … "Farm 8", "Sitio West Shore", "Teste".</summary>
        public string Nome;
        /// <summary>"Fazenda Sullivan" (nas frases com o artigo: <see cref="NaFrase"/>).</summary>
        public string NomeNaTela;
        public TipoDoLugarC Tipo;
        /// <summary>A posição no registro = o índice na NetworkList dos estados.</summary>
        public int Indice;
        /// <summary>No MAPA: o meio da caixa do lugar (os 2 lotes e o milharal).</summary>
        public Vector2 Centro;
        /// <summary>A metade da caixa, no quadro do par (u, v).</summary>
        public Vector2 MeiaCaixa;
        /// <summary>O círculo que contém a caixa (o teste rápido), m.</summary>
        public float Raio;
        /// <summary>No mapa: o meio das duas frentes.</summary>
        public Vector2 OrigemDoPar;
        /// <summary>O giro do par (o do lote da casa), graus.</summary>
        public float GiroDoPar;
        /// <summary>No quadro do par (u, v); largura 0 = sem milharal.</summary>
        public Rect Milharal;
        public bool SemFauna, SemNascer, SemPovoamento;
        /// <summary>A folga do SemNascer, m.</summary>
        public float FolgaDeNascer;
        /// <summary>1010..1014 (0: nenhuma; 12/12/2026, a Parte C, lote 3: a 1014 é o comando do Fort Crowley).</summary>
        public int Unidade;
        /// <summary>A do lote da casa.</summary>
        public int Semente;
        /// <summary>Os índices em TodosOsLotes: a casa, o celeiro (o que existir).</summary>
        public int[] Lotes = new int[0];
        /// <summary>A Farm N (0 fora das fazendas).</summary>
        public int Numero;
        public DesenhoDaFazenda Desenho;
        public EstadoDaFazenda EstadoDaFazenda;
        /// <summary>O "Teste" nasce desligado; as Farms 2–8, até o C5 (<see cref="FazendasDaParteC.AsSeteProntas"/>).</summary>
        public bool Ativo = true;
        /// <summary>
        /// (11/12/2026, a Parte C, lote 2) Nas bases aliadas: o índice do acampamento do lote Lotes[0] no IMundoDoJogo.Acampamentos
        /// (quantos lotes Acampamento vêm antes dele no TodosOsLotes: a North Shore 0, a serraria 1); -1 nos outros.
        /// </summary>
        public int Acampamento = -1;

        // o eixo u (ao longo da estrada, o "Lado" do lote da casa) e o v (para os fundos), pelo giro
        public Vector2 EixoU
        {
            get
            {
                float g = GiroDoPar * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(g), -Mathf.Sin(g));
            }
        }

        public Vector2 EixoV
        {
            get
            {
                float g = GiroDoPar * Mathf.Deg2Rad;
                return new Vector2(Mathf.Sin(g), Mathf.Cos(g));
            }
        }

        /// <summary>Mapa → (u, v) no quadro do par.</summary>
        public Vector2 NoPar(Vector2 mapa)
        {
            var q = mapa - OrigemDoPar;
            return new Vector2(Vector2.Dot(q, EixoU), Vector2.Dot(q, EixoV));
        }

        /// <summary>(u, v) do quadro do par → mapa.</summary>
        public Vector2 DoPar(Vector2 uv) => OrigemDoPar + EixoU * uv.x + EixoV * uv.y;

        /// <summary>Se o ponto do mapa está na caixa (no quadro do par), mais a folga.</summary>
        public bool Dentro(Vector2 mapa, float folga = 0f)
        {
            var q = mapa - Centro;
            return Mathf.Abs(Vector2.Dot(q, EixoU)) <= MeiaCaixa.x + folga && Mathf.Abs(Vector2.Dot(q, EixoV)) <= MeiaCaixa.y + folga;
        }

        /// <summary>Se o ponto do mapa está no milharal (no quadro do par).</summary>
        public bool NoMilharal(Vector2 mapa) => Milharal.width > 0f && Milharal.Contains(NoPar(mapa));

        /// <summary>O nome com o artigo, para as frases: "a Fazenda Sullivan", "o sítio da West Shore", "o lugar de teste".</summary>
        public string NaFrase => Tipo == TipoDoLugarC.Teste ? "o lugar de teste"
            // (11/12/2026, a Parte C, lote 2: o NomeNaTela das bases aliadas e da pedreira já vem com o artigo)
            : Tipo == TipoDoLugarC.BaseAliada || Tipo == TipoDoLugarC.Pedreira ? NomeNaTela
            // (12/12/2026, a Parte C, lote 3) o do forte (os setores e a mãe) e o da usina também
            : Tipo == TipoDoLugarC.FortCrowley || Tipo == TipoDoLugarC.Usina ? NomeNaTela
            : Desenho == DesenhoDaFazenda.SitioAntigo ? "o sítio da West Shore" : "a " + NomeNaTela;

        /// <summary>O estado inicial (a lista dos estados, no primeiro quadro com a Parte C ligada).</summary>
        public EstadoDoLugar EstadoInicial =>
            !Ativo || Tipo == TipoDoLugarC.Teste ? EstadoDoLugar.Fechado
            // (11/12/2026, a Parte C, lote 2: pelo tipo antes do desenho) as bases aliadas amigas, a pedreira hostil
            : Tipo == TipoDoLugarC.BaseAliada ? EstadoDoLugar.Amigo
            : Tipo == TipoDoLugarC.Pedreira ? EstadoDoLugar.Hostil
            // (12/12/2026, a Parte C, lote 3) a usina apagada; o forte hostil (já cairia no Hostil pelo desenho, mas fica escrito)
            : Tipo == TipoDoLugarC.Usina ? EstadoDoLugar.Apagada
            : Tipo == TipoDoLugarC.FortCrowley ? EstadoDoLugar.Hostil
            : Desenho == DesenhoDaFazenda.SitioAntigo ? EstadoDoLugar.Vazio : EstadoDoLugar.Hostil;
    }

    public static class LugaresDaParteC
    {
        /// <summary>O nome (a chave) do sítio antigo da West Shore e do lugar de teste.</summary>
        public const string NomeDoSitio = "Sitio West Shore", NomeDoTeste = "Teste";

        /// <summary>(11/12/2026, a Parte C, lote 2) Os nomes (as chaves do save) dos 3 lugares do lote 2.</summary>
        public const string NomeDaNorthShore = "North Shore", NomeDaSerraria = "Serraria", NomeDaPedreira = "Pedreira";

        /// <summary>
        /// (12/12/2026, a Parte C, lote 3) Os nomes (as chaves do save) dos lugares do lote 3: a mãe do forte ("Fort Crowley"), os
        /// 5 setores ("Fort Crowley 1" … "Fort Crowley 5", pelo <see cref="NomeDoSetor"/>) e a usina; e o nome da cidade do clã nos
        /// lotes (o LoteDoMapa.cidade das 8 casas, fora do mapa.cidades).
        /// </summary>
        public const string NomeDoForte = "Fort Crowley", NomeDaUsina = "Usina", NomeDaCidadeDoCla = "Crowley Quarry";

        /// <summary>(12/12/2026, a Parte C, lote 3) O nome do setor n (1 a 5) do forte: "Fort Crowley n".</summary>
        public static string NomeDoSetor(int n) => NomeDoForte + " " + n;

        /// <summary>(11/12/2026, a Parte C, lote 2) Os nomes dos 2 lotes em código da serraria (o pátio e o galpão da serra).</summary>
        public const string NomeDoLoteDaSerraria = "serraria", NomeDoGalpaoDaSerra = "galpão da serra";

        /// <summary>A folga em volta dos lotes e do milharal na caixa do lugar, m.</summary>
        public const float FolgaDaCaixa = 6f;

        /// <summary>
        /// O lote de prova da etapa 1 (só no Editor). Posto e tirado pelo LakewoodNaCena (Awake/OnDestroy); zerado no
        /// SubsystemRegistration.
        /// </summary>
        public static LoteDoMapa LoteDeProva;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar()
        {
            LoteDeProva = null;
            _serrariaConferida = false;   // (11/12/2026, a Parte C, lote 2: o log das frentes, uma vez por Play)
            _lote3Conferido = false;      // (12/12/2026, a Parte C, lote 3: o log dos 7 lugares, uma vez por Play)
        }

        /// <summary>
        /// Os lotes feitos em código, sempre no fim do TodosOsLotes: (11/12/2026, a Parte C, lote 2) os 2 da serraria, nesta
        /// ordem (o pátio da cidadela, um Acampamento: o acampamento 1 do IMundoDoJogo, depois da North Shore; e o galpão da serra),
        /// e o lote de prova sempre por último.
        /// </summary>
        public static List<LoteDoMapa> LotesEmCodigo(MapaDeLakewood mapa)
        {
            var l = new List<LoteDoMapa>();
            l.Add(LoteDaSerraria());
            l.Add(GalpaoDaSerra());
            l.AddRange(LotesDaCidadeDoCla.Lotes());   // (12/12/2026, a Parte C, lote 3) as 8 casas, sempre; a obra só monta com a Parte C
            // (a feira da onda 2 entra AQUI, depois das casas: o índice de cada casa no TodosOsLotes é a chave do saque dela)
            if (LoteDeProva != null) l.Add(LoteDeProva);
            return l;
        }

        // (11/12/2026, a Parte C, lote 2: o projeto 5.3, com o lugar trocado pelo D0) os 2 lotes da serraria, a SUDOESTE do começo
        // da Sawmill Road ((9500; 6150), seguindo para o ENE): o reservatório (o Lakewood Reservoir) fica a NOROESTE dali, e os
        // números do projeto ((9420; 6150) e (9432; 6236)) punham a beira dos dois lotes dentro d'água. O pátio (x 9372–9468,
        // y 6032–6128) fica a ~39 m da estrada e a ~24 m da água; o galpão (x 9398–9442, y 5980–6008), ao sul do pátio, de
        // frente para ele, a ~150 m da estrada; entre os dois, 24 m para as toras do D8. A estrada da fuga não passa por nenhum.
        // O giro pela convenção do LoteDoMapa (0 a frente para o sul, -90 para o leste, 180 para o norte)
        static LoteDoMapa LoteDaSerraria() => new LoteDoMapa
        {
            cidade = "Woodcreek", tipo = UsoDoLote.Acampamento, nome = NomeDoLoteDaSerraria, rua = "Sawmill Road",
            meio = new Vector2(9420f, 6080f), giro = -90f, largura = 96f, fundo = 96f, semente = 0x5E77A,
        };

        static LoteDoMapa GalpaoDaSerra() => new LoteDoMapa
        {
            cidade = "Woodcreek", tipo = UsoDoLote.Galpao, nome = NomeDoGalpaoDaSerra, rua = "Sawmill Road",
            meio = new Vector2(9420f, 5994f), giro = 180f, largura = 44f, fundo = 28f, semente = 0x5E77B,
        };

        /// <summary>Ordem fixa: as "Farm N" por N; o "Sitio West Shore" se existir; o "Teste" por último. (Sem a usina: ela fica desligada.)</summary>
        public static List<LugarDaParteC> Montar(MapaDeLakewood mapa, IReadOnlyList<LoteDoMapa> lotes) => Montar(mapa, lotes, null);

        /// <summary>
        /// Ordem fixa: as "Farm N" por N; o "Sitio West Shore" se existir; os 3 do lote 2 (a North Shore, a serraria, a pedreira);
        /// (12/12/2026, a Parte C, lote 3) os 7 do lote 3 (o Fort Crowley 1 a 5, o Fort Crowley, a Usina, esta pela casa de força
        /// da 'usina'); o "Teste" por último.
        /// </summary>
        public static List<LugarDaParteC> Montar(MapaDeLakewood mapa, IReadOnlyList<LoteDoMapa> lotes, UsinaDeLakewood usina)
        {
            var lugares = new List<LugarDaParteC>();
            if (lotes != null)
            {
                // os pares: a casa e o celeiro de cada Farm N
                var casas = new int[FazendasDaParteC.Quantas + 1];
                var celeiros = new int[FazendasDaParteC.Quantas + 1];
                for (int n = 0; n <= FazendasDaParteC.Quantas; n++) casas[n] = celeiros[n] = -1;
                int sitio = -1;
                for (int i = 0; i < lotes.Count; i++)
                {
                    var l = lotes[i];
                    if (l == null) continue;
                    int n = FazendasDaParteC.NumeroDe(l);
                    if (n > 0)
                    {
                        if (l.nome == "celeiro") { if (celeiros[n] < 0) celeiros[n] = i; }
                        else if (casas[n] < 0) casas[n] = i;
                    }
                    else if (sitio < 0 && l.nome == "sitio" && l.cidade == "West Shore") sitio = i;
                }
                for (int n = 1; n <= FazendasDaParteC.Quantas; n++)
                {
                    if (casas[n] < 0 && celeiros[n] < 0) continue;
                    lugares.Add(DaFazenda(mapa, lotes, n, casas[n], celeiros[n]));
                }
                if (sitio >= 0) lugares.Add(DoSitio(lotes, sitio));
            }
            // (11/12/2026, a Parte C, lote 2) os 3 lugares do lote 2, antes do Teste (o Teste não é salvo: o índice dele mudar
            // não quebra save nenhum)
            LugaresDoLote2(lugares, lotes);
            // (12/12/2026, a Parte C, lote 3) os 7 lugares do lote 3, depois da pedreira e antes do Teste (os setores antes da
            // mãe: o LugarEm devolve o primeiro que contém o ponto, e dentro de um setor é o setor)
            LugaresDoLote3(lugares, usina);
            lugares.Add(new LugarDaParteC
            {
                Nome = NomeDoTeste, NomeNaTela = "Lugar de teste", Tipo = TipoDoLugarC.Teste, Ativo = false,
                SemFauna = true, SemNascer = true, SemPovoamento = true, FolgaDeNascer = 50f, Unidade = 1010,
                Desenho = DesenhoDaFazenda.Sullivan, MeiaCaixa = new Vector2(20f, 20f), Raio = 30f,
            });
            for (int i = 0; i < lugares.Count; i++) lugares[i].Indice = i;
            return lugares;
        }

        static LugarDaParteC DaFazenda(MapaDeLakewood mapa, IReadOnlyList<LoteDoMapa> lotes, int n, int iCasa, int iCeleiro)
        {
            var casa = iCasa >= 0 ? lotes[iCasa] : null;
            var celeiro = iCeleiro >= 0 ? lotes[iCeleiro] : null;
            var dono = casa ?? celeiro;
            var f = FazendasDaParteC.DoLote(mapa, lotes, dono);
            var medidas = FazendasDaParteC.Medidas(f.Desenho);
            var lugar = new LugarDaParteC
            {
                Nome = $"Farm {n}", NomeNaTela = FazendasDaParteC.NomeNaTela(n), Tipo = TipoDoLugarC.Fazenda, Numero = n,
                Desenho = f.Desenho, EstadoDaFazenda = f.Estado, Semente = casa != null ? casa.semente : dono.semente,
                SemFauna = true, SemNascer = true, SemPovoamento = true, FolgaDeNascer = 150f, Unidade = 1010,
                Ativo = n == 1 || FazendasDaParteC.AsSeteProntas,
                GiroDoPar = dono.giro,
                OrigemDoPar = casa != null && celeiro != null ? (casa.MeioDaFrente + celeiro.MeioDaFrente) * 0.5f : dono.MeioDaFrente,
            };
            var idx = new List<int>(2);
            if (iCasa >= 0) idx.Add(iCasa);
            if (iCeleiro >= 0) idx.Add(iCeleiro);
            lugar.Lotes = idx.ToArray();
            // a caixa no quadro do par: os 2 lotes e o milharal (atrás do lote mais fundo, 4 m depois), mais a folga
            float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
            void Juntar(Vector2 uv)
            {
                u0 = Mathf.Min(u0, uv.x); u1 = Mathf.Max(u1, uv.x);
                v0 = Mathf.Min(v0, uv.y); v1 = Mathf.Max(v1, uv.y);
            }
            foreach (var l in new[] { casa, celeiro })
                if (l != null)
                    foreach (var c in l.Cantos()) Juntar(lugar.NoPar(c));
            if (medidas.Milharal.x > 0f && medidas.Milharal.y > 0f)
            {
                float fundoMaior = v1;
                lugar.Milharal = new Rect(medidas.DeslocamentoDoMilharal - medidas.Milharal.x * 0.5f, fundoMaior + 4f, medidas.Milharal.x, medidas.Milharal.y);
                Juntar(lugar.Milharal.min);
                Juntar(lugar.Milharal.max);
            }
            Caixa(lugar, u0, u1, v0, v1);
            return lugar;
        }

        static LugarDaParteC DoSitio(IReadOnlyList<LoteDoMapa> lotes, int i)
        {
            var l = lotes[i];
            var lugar = new LugarDaParteC
            {
                Nome = NomeDoSitio, NomeNaTela = "Sítio da West Shore", Tipo = TipoDoLugarC.Fazenda, Numero = 0,
                Desenho = DesenhoDaFazenda.SitioAntigo, EstadoDaFazenda = EstadoDaFazenda.Intacta, Semente = l.semente,
                SemFauna = false, SemNascer = false, SemPovoamento = false, FolgaDeNascer = 0f, Unidade = 1010, Ativo = true,
                GiroDoPar = l.giro, OrigemDoPar = l.MeioDaFrente, Lotes = new[] { i },
            };
            float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
            foreach (var c in l.Cantos())
            {
                var uv = lugar.NoPar(c);
                u0 = Mathf.Min(u0, uv.x); u1 = Mathf.Max(u1, uv.x);
                v0 = Mathf.Min(v0, uv.y); v1 = Mathf.Max(v1, uv.y);
            }
            Caixa(lugar, u0, u1, v0, v1);
            return lugar;
        }

        // o centro, a meia caixa e o raio, com a folga
        static void Caixa(LugarDaParteC lugar, float u0, float u1, float v0, float v1)
        {
            u0 -= FolgaDaCaixa; u1 += FolgaDaCaixa; v0 -= FolgaDaCaixa; v1 += FolgaDaCaixa;
            lugar.Centro = lugar.DoPar(new Vector2((u0 + u1) * 0.5f, (v0 + v1) * 0.5f));
            lugar.MeiaCaixa = new Vector2((u1 - u0) * 0.5f, (v1 - v0) * 0.5f);
            lugar.Raio = lugar.MeiaCaixa.magnitude;
        }

        // ------------------------------------------------------------------ (11/12/2026, a Parte C, lote 2: o D0, o projeto 5.2)

        /// <summary>O meio do lote Acampamento da North Shore no asset (o único do asset), no mapa.</summary>
        static readonly Vector2 MeioDaNorthShore = new Vector2(9584f, 7644f);
        /// <summary>O lote da North Shore tem de estar a menos disto do MeioDaNorthShore (m).</summary>
        const float DistanciaDoLoteDaNorthShore = 30f;
        /// <summary>A serraria sem os lotes (a caixa dos 2 lotes de hoje, mais a folga): o centro e a meia caixa, no giro 0.</summary>
        static readonly Vector2 CentroDaSerraria = new Vector2(9420f, 6054f), MeiaCaixaDaSerraria = new Vector2(54f, 80f);
        /// <summary>A pedreira de Crowley (2,4 km a NE do bunker): o centro da cava, o giro 270 (+u para o norte, +v para o
        /// oeste) e a meia caixa (o contorno do casco: o muro sul em u = -69, o alambrado norte em u = +61, os muros em v = ±89;
        /// mais 6 m).</summary>
        static readonly Vector2 CentroDaPedreira = new Vector2(11373f, 8167f), MeiaCaixaDaPedreira = new Vector2(75f, 95f);
        const float GiroDaPedreira = 270f;

        static bool _serrariaConferida;

        /// <summary>Um lugar retangular: o centro (no mapa) é também a origem do par; a caixa e o raio (a meia caixa + 1 m).</summary>
        static LugarDaParteC DoRetangulo(string nome, string naTela, TipoDoLugarC tipo, Vector2 centro, float giro, Vector2 meia) => new LugarDaParteC
        {
            Nome = nome, NomeNaTela = naTela, Tipo = tipo, Centro = centro, OrigemDoPar = centro, GiroDoPar = giro, MeiaCaixa = meia,
            Raio = meia.magnitude + 1f, Ativo = true,
        };

        /// <summary>
        /// O lugar BaseAliada ativo cujo acampamento é o a (o índice no IMundoDoJogo.Acampamentos), ou null (fora do Lakewood: a
        /// lista null). Qualquer thread.
        /// </summary>
        public static LugarDaParteC BaseAliadaDoAcampamento(IReadOnlyList<LugarDaParteC> lugares, int a)
        {
            if (lugares == null || a < 0) return null;
            for (int i = 0; i < lugares.Count; i++)
            {
                var l = lugares[i];
                if (l != null && l.Ativo && l.Tipo == TipoDoLugarC.BaseAliada && l.Acampamento == a) return l;
            }
            return null;
        }

        // o índice do acampamento do lote i: quantos lotes Acampamento vêm antes dele (a mesma conta do
        // LakewoodNaCena.Jogo.cs, IMundoDoJogo.Acampamentos); -1 sem o lote
        static int IndiceDoAcampamento(IReadOnlyList<LoteDoMapa> lotes, int i)
        {
            if (lotes == null || i < 0 || i >= lotes.Count) return -1;
            int n = 0;
            for (int k = 0; k < i; k++)
                if (lotes[k] != null && lotes[k].tipo == UsoDoLote.Acampamento) n++;
            return n;
        }

        // a North Shore (a cidadela aliada), a serraria (a base aliada grande) e a pedreira de Crowley, nesta ordem
        static void LugaresDoLote2(List<LugarDaParteC> lugares, IReadOnlyList<LoteDoMapa> lotes)
        {
            int ns = -1, serraria = -1, galpao = -1;
            float melhor = DistanciaDoLoteDaNorthShore;
            if (lotes != null)
                for (int i = 0; i < lotes.Count; i++)
                {
                    var l = lotes[i];
                    if (l == null) continue;
                    if (l.tipo == UsoDoLote.Acampamento && l.nome == NomeDoLoteDaSerraria)
                    {
                        if (serraria < 0) serraria = i;
                    }
                    else if (l.tipo == UsoDoLote.Galpao && l.nome == NomeDoGalpaoDaSerra)
                    {
                        if (galpao < 0) galpao = i;
                    }
                    else if (l.tipo == UsoDoLote.Acampamento)
                    {
                        float d = Vector2.Distance(l.meio, MeioDaNorthShore);
                        if (d < melhor) { melhor = d; ns = i; }
                    }
                }

            // a North Shore: o lote Acampamento do asset (o raio e o portão continuam os do acampamento de hoje)
            {
                var lote = ns >= 0 ? lotes[ns] : null;
                var meia = lote != null ? new Vector2(lote.largura * 0.5f + FolgaDaCaixa, lote.fundo * 0.5f + FolgaDaCaixa) : new Vector2(38f, 38f);
                var l = DoRetangulo(NomeDaNorthShore, "a cidadela da North Shore", TipoDoLugarC.BaseAliada,
                    lote != null ? lote.meio : MeioDaNorthShore, lote != null ? lote.giro : 0f, meia);
                l.Numero = 1;
                l.SemFauna = l.SemNascer = l.SemPovoamento = true;
                l.FolgaDeNascer = 20f;
                l.Unidade = 0;
                l.Semente = lote != null ? lote.semente : 7121;
                l.Lotes = lote != null ? new[] { ns } : new int[0];
                l.Acampamento = IndiceDoAcampamento(lotes, ns);
                l.Ativo = lote != null;
                if (lote == null)
                    Debug.LogWarning($"[Lugares] A North Shore ficou desligada: nenhum lote Acampamento a menos de {DistanciaDoLoteDaNorthShore:0} m de ({MeioDaNorthShore.x:0}; {MeioDaNorthShore.y:0}).");
                lugares.Add(l);
            }

            // a serraria: os 2 lotes em código (a caixa é a deles, no giro 0, mais a folga; sem eles, a da tabela)
            {
                var l = DoRetangulo(NomeDaSerraria, "a serraria", TipoDoLugarC.BaseAliada, CentroDaSerraria, 0f, MeiaCaixaDaSerraria);
                l.Numero = 2;
                l.SemFauna = l.SemNascer = l.SemPovoamento = true;
                l.FolgaDeNascer = 20f;
                l.Unidade = 0;
                l.Semente = 0x5E77A;
                var idx = new List<int>(2);
                if (serraria >= 0) idx.Add(serraria);
                if (galpao >= 0) idx.Add(galpao);
                l.Lotes = idx.ToArray();
                l.Acampamento = IndiceDoAcampamento(lotes, serraria);
                l.Ativo = serraria >= 0;
                if (idx.Count > 0)
                {
                    float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
                    foreach (int i in idx)
                        foreach (var c in lotes[i].Cantos())
                        {
                            var uv = l.NoPar(c);
                            u0 = Mathf.Min(u0, uv.x); u1 = Mathf.Max(u1, uv.x);
                            v0 = Mathf.Min(v0, uv.y); v1 = Mathf.Max(v1, uv.y);
                        }
                    u0 -= FolgaDaCaixa; u1 += FolgaDaCaixa; v0 -= FolgaDaCaixa; v1 += FolgaDaCaixa;
                    l.Centro = l.OrigemDoPar = l.DoPar(new Vector2((u0 + u1) * 0.5f, (v0 + v1) * 0.5f));
                    l.MeiaCaixa = new Vector2((u1 - u0) * 0.5f, (v1 - v0) * 0.5f);
                    l.Raio = l.MeiaCaixa.magnitude + 1f;
                }
                if (serraria < 0)
                    Debug.LogWarning("[Lugares] A serraria ficou desligada: o lote em código \"serraria\" não está no TodosOsLotes.");
                else if (!_serrariaConferida)
                {
                    // a frente de cada lote aponta para onde deve (o pátio para o leste; o galpão para o norte, para o pátio)
                    _serrariaConferida = true;
                    var fp = lotes[serraria].Frente;
                    string galpaoTxt = "sem o galpão";
                    bool ok = Vector2.Dot(fp, Vector2.right) > 0.99f;
                    if (galpao >= 0)
                    {
                        var fg = lotes[galpao].Frente;
                        ok &= Vector2.Dot(fg, Vector2.up) > 0.99f;
                        galpaoTxt = $"o galpão (lote {galpao}) com a frente ({fg.x:0.00}; {fg.y:0.00}), para o norte";
                    }
                    string msg = $"[Lugares] A serraria: o pátio (lote {serraria}, o acampamento {l.Acampamento}) com a frente ({fp.x:0.00}; {fp.y:0.00}), para o leste; "
                        + $"{galpaoTxt}; a caixa ({l.Centro.x:0}; {l.Centro.y:0}), {l.MeiaCaixa.x * 2f:0} × {l.MeiaCaixa.y * 2f:0} m, raio {l.Raio:0}.";
                    if (ok) Debug.Log(msg);
                    else Debug.LogWarning(msg + " AS FRENTES NÃO BATEM COM O ESPERADO.");
                }
                lugares.Add(l);
            }

            // a pedreira de Crowley: sem lotes (a cava é um pátio do D9a; o casco, peças fora dos lotes)
            {
                var l = DoRetangulo(NomeDaPedreira, "a pedreira", TipoDoLugarC.Pedreira, CentroDaPedreira, GiroDaPedreira, MeiaCaixaDaPedreira);
                l.Numero = 1;
                l.SemFauna = l.SemNascer = l.SemPovoamento = true;
                l.FolgaDeNascer = 30f;
                l.Unidade = 1013;
                l.Semente = 0x7EDE1A;
                lugares.Add(l);
            }
        }

        // ------------------------------------------------------------------ (12/12/2026, a Parte C, lote 3: o F0, o projeto 5.2)

        /// <summary>O nome na tela de cada setor do forte (com o artigo: as frases usam o NaFrase); o índice é o número.</summary>
        static readonly string[] SetoresNaTela =
        {
            "o Fort Crowley", "o portão do Fort Crowley", "os quartéis do Fort Crowley", "a pista do Fort Crowley",
            "o heliponto do Fort Crowley", "o comando do Fort Crowley",
        };
        /// <summary>A semente do forte (a mãe; o setor n soma n) e a da usina.</summary>
        const int SementeDoForte = 0x0F07C0, SementeDaUsina = 0x05141A;
        /// <summary>A folga da caixa da usina em volta da casa de força (m) e a folga do SemNascer do forte e da usina.</summary>
        const float FolgaDaUsina = 2f, FolgaDeNascerDoLote3 = 30f;
        /// <summary>A unidade de saque da usina.</summary>
        const int UnidadeDaUsina = 1012;

        static bool _lote3Conferido;

        // o Fort Crowley (os 5 setores e a mãe, todos em volta do centro único (8900; 9100), sem giro) e a usina (a casa de força,
        // no quadro dela); sem zumbis e sem peças até os módulos deles
        static void LugaresDoLote3(List<LugarDaParteC> lugares, UsinaDeLakewood usina)
        {
            for (int n = 1; n <= DesenhoDoLote3.QuantosSetores; n++)
            {
                var s = DesenhoDoLote3.Setor(n);
                var l = DoRetangulo(NomeDoSetor(n), SetoresNaTela[n], TipoDoLugarC.FortCrowley, s.Centro, 0f, s.Meia);
                l.Numero = n;
                l.SemFauna = l.SemNascer = l.SemPovoamento = true;
                l.FolgaDeNascer = FolgaDeNascerDoLote3;
                l.Unidade = s.Unidade;
                l.Semente = SementeDoForte + n;
                lugares.Add(l);
            }
            // a mãe: o retângulo da gota + 10 m (o SemPovoamento da gota inteira, o rótulo, a silhueta, a cerca); a fauna fica (é mata)
            {
                DesenhoDoLote3.Mae(out var meio, out var meia);
                var l = DoRetangulo(NomeDoForte, SetoresNaTela[0], TipoDoLugarC.FortCrowley, meio, 0f, meia);
                l.Numero = 0;
                l.SemFauna = false;
                l.SemNascer = l.SemPovoamento = true;
                l.FolgaDeNascer = FolgaDeNascerDoLote3;
                l.Unidade = DesenhoDoLote3.UnidadeDoForte;
                l.Semente = SementeDoForte;
                lugares.Add(l);
            }
            // a usina: a casa de força (o retângulo dela no quadro da usina, + 2 m); o par é o da usina (o EixoU = o D dela)
            {
                bool tem = usina != null && usina.Tem;
                var c = UsinaDeLakewood.CasaDeForca;
                var centro = tem ? usina.Mundo(c.center.x, c.center.y) : Vector2.zero;
                var l = DoRetangulo(NomeDaUsina, "a casa de força", TipoDoLugarC.Usina, centro, tem ? usina.Giro : 0f,
                    c.size * 0.5f + new Vector2(FolgaDaUsina, FolgaDaUsina));
                l.Numero = 0;
                l.SemFauna = l.SemNascer = l.SemPovoamento = true;
                l.FolgaDeNascer = FolgaDeNascerDoLote3;
                l.Unidade = UnidadeDaUsina;
                l.Semente = SementeDaUsina;
                l.Ativo = tem;
                if (!tem && Application.isPlaying)
                    Debug.LogWarning("[Lote3] A usina ficou desligada: o mapa não tem a usina (UsinaDeLakewood.Tem falso).");
                lugares.Add(l);
            }
            if (_lote3Conferido || !Application.isPlaying) return;
            _lote3Conferido = true;
            var mae = lugares[lugares.Count - 2];
            var u = lugares[lugares.Count - 1];
            Debug.Log($"[Lote3] 7 lugares: Fort Crowley 1…5, Fort Crowley, Usina (antes do Teste); a mãe ({mae.Centro.x:0.0}; {mae.Centro.y:0.0}) ± "
                + $"({mae.MeiaCaixa.x:0.0}; {mae.MeiaCaixa.y:0.0}); a casa de força em ({u.Centro.x:0}; {u.Centro.y:0}), giro {u.GiroDoPar:0.0}, "
                + $"meia ({u.MeiaCaixa.x:0}; {u.MeiaCaixa.y:0}){(u.Ativo ? "" : " (desligada)")}.");
        }
    }
}
