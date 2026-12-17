using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (15/12/2026, a Parte C, lote 3, onda 2: o F12, o projeto 11.4 e 11.5) O que a arena da pedreira guarda entre as lutas (o
    /// save: a cabeça-troféu do chefe, a noite da última luta e quantas lutas já houve), os nomes e os textos do evento. O evento
    /// em si fica no <see cref="PedreiraDoMundo"/> (este arquivo, mais abaixo): só o anfitrião age; as legendas saem, em cada
    /// máquina, da fase e do faseDesde do <see cref="SobreviventesDoMundo.Lote3"/>.
    /// </summary>
    public static class ArenaDaPedreira
    {
        /// <summary>O grupo (a identidade) do gladiador e o da plateia (na faixa do clã: 7960 e 7961).</summary>
        public const ushort GrupoDoGladiador = GruposDaParteC.Pedreira + 960, GrupoDaPlateia = GruposDaParteC.Pedreira + 961;
        public const string NomeDoGladiador = "Gladiador", NomeDaPlateia = "Plateia do clã";
        /// <summary>No armaDoGladiador da rede, no Fim: o bit do gladiador caído (a legenda do resultado em cada máquina).</summary>
        public const byte GladiadorCaiu = 0x80;
        /// <summary>Uma legenda a cada tantos segundos (o alto-falante) e quanto tempo cada uma fica.</summary>
        public const float LegendaACada = 20f, TempoDaLegenda = 5f;
        /// <summary>A descida (e a subida) do gladiador pela escada, com o agente desligado (s).</summary>
        public const float SegundosNaEscada = 10f;

        public static readonly string[] TextosDaChamada = { "Boa noite, Crowley Quarry!", "Hoje tem sangue no buraco!", "Desçam, desçam, que o espetáculo vai começar!" };
        public static readonly string[] TextosDaLuta = { "Soltem os bichos!", "Olha ele! Olha ele!" };
        public const string TextoDeEmPe = "O homem ainda está de pé!", TextoDoBuraco = "Mais um que o buraco engoliu.",
                            TextoDaVolta = "Voltem para casa. Amanhã tem trabalho.", TextoDaCorrente = "A corrente! A CORRENTE!";

        /// <summary>No anfitrião (o save): a cabeça-troféu do chefe da arena já caiu uma vez.</summary>
        public static bool TrofeuDaArena;
        /// <summary>No anfitrião (o save): o dia da última luta (-1: nenhuma) e quantas lutas já houve.</summary>
        public static int NoiteDaUltimaLuta = -1, Lutas;
        /// <summary>No anfitrião: o gladiador de agora foi ferido por um jogador (o lado dele vira Rival; Sobrevivente.Faccao.cs).</summary>
        public static bool GladiadorRival;

        /// <summary>A arma branca do gladiador pelo byte da rede (0 faca, 1 machado, 2 bastão; o bit 0x80 fora).</summary>
        public static Item BrancaDe(byte arma) => (arma & 0x7F) switch { 0 => Item.Faca, 1 => Item.Machado, _ => Item.Bastao };
        public static string NomeDaArma(byte arma) => (arma & 0x7F) switch { 0 => "faca", 1 => "machado", _ => "bastão" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            TrofeuDaArena = false;
            NoiteDaUltimaLuta = -1;
            Lutas = 0;
            GladiadorRival = false;
        }

        // (os ganchos zeram no SubsystemRegistration; a inscrição vem depois, como a do MoradoresDaPedreira)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Inscrever()
        {
            GanchosDaParteC.AoComecarAPartida -= Zerar;
            GanchosDaParteC.AoComecarAPartida += Zerar;
            GanchosDoLote3.Preencher -= Preencher;
            GanchosDoLote3.Preencher += Preencher;
            GanchosDoLote3.AoRestaurar -= AoRestaurar;
            GanchosDoLote3.AoRestaurar += AoRestaurar;
        }

        // o save, campo a campo (só os 3 campos da arena)
        static void Preencher(Salvar.Lote3Salvo s)
        {
            if (s == null) return;
            s.trofeuDaArena = TrofeuDaArena;
            s.noiteDaUltimaLuta = NoiteDaUltimaLuta;
            s.lutas = Lutas;
        }

        static void AoRestaurar(Salvar.Lote3Salvo s)
        {
            if (s == null) return;
            TrofeuDaArena = s.trofeuDaArena;
            NoiteDaUltimaLuta = s.noiteDaUltimaLuta;
            Lutas = Mathf.Max(0, s.lutas);
            Debug.Log($"[Arena] do save: o troféu {(TrofeuDaArena ? "já caiu" : "ainda não")}, {Lutas} luta(s), a última na noite {NoiteDaUltimaLuta}.");
        }

        /// <summary>No anfitrião (Zumbi.Acorrentado.cs): a corrente do chefe da arena arrebentou agora.</summary>
        internal static void AoArrebentarACorrente(Zumbi chefe, string porque) => PedreiraDoMundo.Instancia?.CorrenteArrebentou(porque);
    }

    /// <summary>
    /// (15/12/2026, a Parte C, lote 3, onda 2: o F12, o projeto 11.5) O evento da arena: Calma → Chamando (90 s) → Luta (até 4 min)
    /// → Fim (60 s) → Calma. Só o anfitrião age (a fase vai pela rede no Lote3NaRede); em cada máquina, as legendas do
    /// alto-falante (a ≤ 300 m; a primeira a ≤ 600 m) e os holofotes (o HolofoteDaArena e o <see cref="HolofotesDasTorres"/>).
    /// No anfitrião: a plateia (até 6, dos moradores vivos que não estão na cena) desce para as arquibancadas; o gladiador (o
    /// grupo 7960, Neutro, a arma branca pela semente) desce a escada pelo transform e espera na jaula 2; na luta, os presos
    /// soltam, o barulho a cada 20 s e uma horda pelo portão de aço; no fim, todos voltam e somem fora da vista.
    /// </summary>
    public partial class PedreiraDoMundo
    {
        /// <summary>Os 2 holofotes das torres do lote 2 acesos (falso na chamada e na luta: a arena acende os dela).</summary>
        public static bool HolofotesDasTorres
        {
            get
            {
                var f = SobreviventesDoMundo.Lote3.Fase;
                return f != FaseDaArena.Chamando && f != FaseDaArena.Luta;
            }
        }

        static readonly float[] AtrasDaArquibancada = { 6f, 14f, 22f };
        const float ConferirAArenaACada = 0.5f, SumirForcadoDepois = 120f, VistaDeQuemSome = 80f, NasceLongeDeQuemVe = 6f;

        // o anfitrião: o evento de agora
        float _proximaArena, _proximoBarulhoDaArena, _arenaLimparDesde = -1f, _proximaPlateia;
        int _diaDaLuta = -1, _plateiaQuer, _soltosNaLuta;
        bool _hordaFeita, _arenaComecou;
        // (16/12/2026, o conserto do Play, D3 da arena) a âncora do NavMesh da horda (do lugar onde ela nasce até o portão), posta na
        // Chamando e solta na Calma: sem ela, a 150–200 m do portão não havia NavMesh (só 120 × 120 m em volta dos jogadores)
        readonly object _donoDaHorda = new object();
        bool _hordaAncorada;
        Vector3 _ondeAHordaNasce;
        Sobrevivente _gladiador;
        GrupoDeSobreviventes _grupoDoGladiador, _grupoDaPlateia;
        readonly List<Sobrevivente> _plateia = new List<Sobrevivente>();
        readonly List<int> _lugarDaPlateia = new List<int>();
        readonly List<Zumbi> _presosDaArena = new List<Zumbi>();
        // a escada: os pontos (no mundo), o sentido (1 desce, -1 sobe), quando começou; -2: fora dela
        readonly List<Vector3> _escada = new List<Vector3>();
        int _naEscada = -2;
        float _escadaDesde, _proximoPensarDaArena;
        // a ação 205: a conta dos Ocos no fosso a cada 10 s, até quando
        float _contarOFossoAte = -1f, _proximaContaDoFosso;
        // cada máquina: a última legenda mostrada (a fase * 100 + o índice) e a corrente vista
        int _legendaVista = -1;
        byte _correnteVista;
        float _proximaLegenda;

        // ------------------------------------------------------------------ o quadro (o Update do PedreiraDoMundo.Guardas.cs)

        void ArenaNoQuadro(float agora)
        {
            if (agora >= _proximaLegenda)
            {
                _proximaLegenda = agora + 0.25f;
                LegendasDaArena();
            }
            if (!Servidor) return;
            if (_naEscada != -2) AndarNaEscada(agora);
            if (agora >= _proximoPensarDaArena)
            {
                _proximoPensarDaArena = agora + 0.2f;
                _grupoDoGladiador?.Pensar();
                _grupoDaPlateia?.Pensar();
            }
            if (_contarOFossoAte > 0f && agora >= _proximaContaDoFosso) ContarOFosso(agora);
            if (agora < _proximaArena) return;
            _proximaArena = agora + ConferirAArenaACada;
            ConferirAArena(agora);
        }

        // ------------------------------------------------------------------ as legendas (cada máquina)

        void LegendasDaArena()
        {
            var x = SobreviventesDoMundo.Lote3;
            var f = x.Fase;
            var j = JogadorRede.Local;
            if (f == FaseDaArena.Calma || j == null || !Pedreira(out var l, out _))
            {
                if (f == FaseDaArena.Calma) _legendaVista = -1;
                _correnteVista = x.correnteSolta;
                return;
            }
            float d = Vector3.Distance(j.transform.position, DesenhoDaArena.EstacaNoMundo(l));
            double desde = System.Math.Max(0d, SobreviventesDoMundo.TempoDaRede - x.faseDesde);
            int i = (int)(desde / ArenaDaPedreira.LegendaACada);
            int chave = (int)f * 100 + i;
            if (chave != _legendaVista)
            {
                _legendaVista = chave;
                string texto = TextoDaArena(f, i, x, out bool longe);
                if (texto != null && d <= (longe ? RegrasDoLote3.PistaDaLutaAte : RegrasDoLote3.LutaPertoDe))
                    UI.LegendasNaTela.Mostrar(QuemFala, texto, ArenaDaPedreira.TempoDaLegenda);
            }
            if (x.correnteSolta != 0 && _correnteVista == 0 && d <= RegrasDoLote3.LutaPertoDe)
                UI.LegendasNaTela.Mostrar(QuemFala, ArenaDaPedreira.TextoDaCorrente, ArenaDaPedreira.TempoDaLegenda);
            _correnteVista = x.correnteSolta;
        }

        // a fala da fase f no índice i (uma a cada 20 s); 'longe': a que vai a 600 m (a primeira da chamada)
        static string TextoDaArena(FaseDaArena f, int i, in Lote3NaRede x, out bool longe)
        {
            longe = false;
            switch (f)
            {
                case FaseDaArena.Chamando:
                    if (i == 0)
                    {
                        longe = true;
                        return ArenaDaPedreira.TextosDaChamada[0];
                    }
                    return ArenaDaPedreira.TextosDaChamada[1 + (i - 1) % 2];
                case FaseDaArena.Luta:
                    return i == 0 ? ArenaDaPedreira.TextosDaLuta[0] : i % 2 == 1 ? ArenaDaPedreira.TextosDaLuta[1] : null;
                case FaseDaArena.Fim:
                    if (i == 0) return (x.armaDoGladiador & ArenaDaPedreira.GladiadorCaiu) != 0 ? ArenaDaPedreira.TextoDoBuraco : ArenaDaPedreira.TextoDeEmPe;
                    return i == 1 ? ArenaDaPedreira.TextoDaVolta : null;
            }
            return null;
        }

        // ------------------------------------------------------------------ o evento (no anfitrião)

        void ConferirAArena(float agora)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || !sdm.IsSpawned) return;
            var x = SobreviventesDoMundo.Lote3;
            var fase = x.Fase;
            bool temPedreira = Pedreira(out var l, out var estado);
            if (!temPedreira || !RegrasDaParteC.Ligada)
            {
                if (fase != FaseDaArena.Calma) IrParaACalma("sem a pedreira ou sem a Parte C");
                LimparOEvento(agora, l);
                return;
            }
            double desde = System.Math.Max(0d, SobreviventesDoMundo.TempoDaRede - x.faseDesde);
            int indice = IndiceDaPedreira();
            var zm = ZombieManager.Instancia;
            var chefe = zm != null && zm.IsSpawned ? zm.ChefeDaArena(indice) : null;
            // a corrente na rede: o chefe na cena e solto (volta a 0 quando ele nasce de novo na estaca)
            byte solta = (byte)(chefe != null && !(chefe.Preso && chefe.ModoPreso == Zumbi.Acorrentado) ? 1 : 0);
            if (solta == 0 && x.correnteSolta != 0 && chefe != null) sdm.MudarOLote3(v => { v.correnteSolta = 0; return v; });
            switch (fase)
            {
                case FaseDaArena.Calma:
                    LimparOEvento(agora, l);
                    if (DeveComecarALuta(l, estado, zm, indice, chefe, out _)) ComecarALuta(ArenaDaPedreira.Lutas + 1, ArmaDaLuta(ArenaDaPedreira.Lutas + 1));
                    break;
                case FaseDaArena.Chamando:
                    if (!_arenaComecou) PrepararOEventoDepoisDoSave(l);
                    if (Interrompido(l, estado, zm, indice, out string porque)) { IrParaOFim(l, porque); break; }
                    NascerAPlateia(l, agora, desde);
                    if (_gladiador == null && _naEscada == -2) NascerOGladiador(l, x.armaDoGladiador);
                    if (!_hordaAncorada) AncorarAHorda(l);   // (16/12/2026, o conserto do Play, D3 da arena)
                    if (desde >= RegrasDoLote3.SegundosChamando) IrParaALuta(l, zm, indice);
                    break;
                case FaseDaArena.Luta:
                    if (!_arenaComecou) PrepararOEventoDepoisDoSave(l);
                    if (Interrompido(l, estado, zm, indice, out porque)) { IrParaOFim(l, porque); break; }
                    SoltarOsPresos(zm, indice);
                    if (agora >= _proximoBarulhoDaArena)
                    {
                        _proximoBarulhoDaArena = agora + RegrasDoLote3.BarulhoACada;
                        ZombieManager.Barulho(DesenhoDaArena.EstacaNoMundo(l), null, RegrasDoLote3.BarulhoDaLuta);
                    }
                    if (GladiadorCaido) IrParaOFim(l, "o gladiador caiu");
                    else if (_soltosNaLuta > 0 && desde > 20d && _presosDaArena.Count == 0) IrParaOFim(l, "os presos soltos morreram");
                    else if (desde >= RegrasDoLote3.SegundosDeLuta) IrParaOFim(l, "o tempo");
                    break;
                case FaseDaArena.Fim:
                    if (!_arenaComecou) PrepararOEventoDepoisDoSave(l);
                    VoltarParaCasa(l, agora, desde);
                    if (desde >= RegrasDoLote3.SegundosDoFim) IrParaACalma("o fim");
                    break;
            }
        }

        /// <summary>No anfitrião: a luta começaria agora (o porquê de não, para o F1).</summary>
        bool DeveComecarALuta(LugarDaParteC l, EstadoDoLugar estado, ZombieManager zm, int indice, Zumbi chefe, out string porque)
        {
            porque = null;
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || !sdm.Lote3Aplicado) porque = "o save do lote 3 ainda não foi aplicado";
            else if (estado != EstadoDoLugar.Hostil) porque = $"a pedreira está {estado}";
            else if (zm == null || zm.ChefeDaArenaMorto(indice)) porque = "o chefe da arena está morto";
            else if (chefe != null && !(chefe.Preso && chefe.ModoPreso == Zumbi.Acorrentado)) porque = "o chefe da arena está solto";
            else if (CicloDoDia.Hora < RegrasDoLote3.LutaDas || CicloDoDia.Hora >= RegrasDoLote3.LutaAte) porque = $"fora da hora ({CicloDoDia.Hora:0.0} h)";
            else if (ArenaDaPedreira.NoiteDaUltimaLuta >= 0 && CicloDoDia.Dia < ArenaDaPedreira.NoiteDaUltimaLuta + RegrasDoLote3.NoitesEntreLutas)
                porque = $"a última luta foi na noite {ArenaDaPedreira.NoiteDaUltimaLuta}";
            else if (GrupoDeSobreviventes.PertoDeUmJogador(DesenhoDaArena.EstacaNoMundo(l)) > RegrasDoLote3.LutaPertoDe) porque = "ninguém perto";
            return porque == null;
        }

        static byte ArmaDaLuta(int luta)
        {
            var mundo = MundoDoJogo.Atual;
            var r = new System.Random(unchecked((mundo != null ? mundo.SementeDaPartida : 0) * 7960 + luta * 104729 + 13));
            return (byte)r.Next(3);
        }

        /// <summary>
        /// No anfitrião: a luta começa agora (o F1, a ação 200, e o capítulo 3; ignora a hora e as noites). Falso (com o porquê no
        /// log) se a arena já tem um evento ou a pedreira não é do clã.
        /// </summary>
        public bool ComecarALuta(int luta, byte arma)
        {
            if (!Servidor) return false;
            var sdm = SobreviventesDoMundo.Instancia;
            var x = SobreviventesDoMundo.Lote3;
            if (sdm == null || !sdm.IsSpawned || x.Fase != FaseDaArena.Calma || !Hostil(out var l))
            {
                Debug.Log($"[Arena] a luta {luta} não começou ({(x.Fase != FaseDaArena.Calma ? $"a arena está em {x.Fase}" : "a pedreira não é do clã")}).");
                return false;
            }
            LimparOEvento(Time.time, l, true);
            _diaDaLuta = CicloDoDia.Dia;
            ArenaDaPedreira.GladiadorRival = false;
            _hordaFeita = false;
            _soltosNaLuta = 0;
            _arenaComecou = true;
            _proximaPlateia = 0f;
            var moradores = MoradoresDaPedreira.Instancia;
            int presentes = 0;
            int vivos = moradores != null ? moradores.VivosParaAPlateia(out presentes) : 0;
            _plateiaQuer = Mathf.Clamp(vivos - presentes, 0, RegrasDoLote3.PlateiaMaxima);
            byte b = (byte)(arma % 3);
            sdm.MudarOLote3(v =>
            {
                v.faseDaArena = (byte)FaseDaArena.Chamando;
                v.luta = (byte)Mathf.Clamp(luta, 0, 255);
                v.armaDoGladiador = b;
                v.faseDesde = SobreviventesDoMundo.TempoDaRede;
                return v;
            });
            Debug.Log($"[Arena] Chamando (luta {luta}, {ArenaDaPedreira.NomeDaArma(b)}); a plateia: {_plateiaQuer} (dos {vivos} moradores vivos, {presentes} na cena).");
            return true;
        }

        // (o anfitrião que carregou no meio não chega aqui: a rede volta Calma; isto é para o evento sem o ComecarALuta desta
        // máquina, como a fase escrita antes de um recarregar do domínio) o estado de partida do evento
        void PrepararOEventoDepoisDoSave(LugarDaParteC l)
        {
            _arenaComecou = true;
            _diaDaLuta = CicloDoDia.Dia;
            _plateiaQuer = 0;
        }

        bool GladiadorCaido => _gladiador != null && _gladiador.Morto;

        // a chamada e a luta acabam antes: a pedreira deixou de ser do clã, o chefe morreu, o gladiador ou a plateia levaram tiro
        bool Interrompido(LugarDaParteC l, EstadoDoLugar estado, ZombieManager zm, int indice, out string porque)
        {
            porque = null;
            if (estado != EstadoDoLugar.Hostil) porque = $"a pedreira ficou {estado}";
            else if (zm != null && zm.ChefeDaArenaMorto(indice)) porque = "o chefe da arena morreu";
            else if (_grupoDoGladiador != null && _grupoDoGladiador.segurarFogoAte < float.MaxValue)
            {
                ArenaDaPedreira.GladiadorRival = true;
                porque = "um jogador feriu o gladiador (agora Rival)";
            }
            else if (_grupoDaPlateia != null && _grupoDaPlateia.segurarFogoAte < float.MaxValue) porque = "um jogador atirou na plateia (ela briga)";
            return porque != null;
        }

        // (Zumbi.Acorrentado.cs, pelo ArenaDaPedreira) a corrente arrebentou: a rede, e o evento vai ao Fim
        internal void CorrenteArrebentou(string porque)
        {
            if (!Servidor) return;
            SobreviventesDoMundo.Instancia?.MudarOLote3(v => { v.correnteSolta = 1; return v; });
            var f = SobreviventesDoMundo.Lote3.Fase;
            if ((f == FaseDaArena.Chamando || f == FaseDaArena.Luta) && Pedreira(out var l, out _)) IrParaOFim(l, $"a corrente arrebentou ({porque})");
        }

        void IrParaALuta(LugarDaParteC l, ZombieManager zm, int indice)
        {
            _proximoBarulhoDaArena = 0f;
            SobreviventesDoMundo.Instancia?.MudarOLote3(v =>
            {
                v.faseDaArena = (byte)FaseDaArena.Luta;
                v.faseDesde = SobreviventesDoMundo.TempoDaRede;
                return v;
            });
            // o gladiador: da escada (se ainda nela) para o fundo, com o agente, até o meio do caminho entre a jaula 2 e a estaca
            if (_gladiador != null && !_gladiador.Morto)
            {
                if (_naEscada != -2) PularAEscada();
                _gladiador.SemAgenteNaArena = false;
                _gladiador.pontoNaArena = DesenhoDaArena.NoMundo(l, DesenhoDaArena.LugarDaLuta);
                _gladiador.giroNaArena = GiroPara(_gladiador.pontoNaArena, DesenhoDaArena.EstacaNoMundo(l));
                _gladiador.poseNaArena = AtividadeDoNpc.Nada;
            }
            SoltarOsPresos(zm, indice);
            int horda = HordaDaLuta(l, zm);
            Debug.Log($"[Arena] Luta: {_soltosNaLuta} presos soltos, horda de {horda}{(_gladiador != null ? $"; o gladiador com {ArenaDaPedreira.NomeDaArma(SobreviventesDoMundo.Lote3.armaDoGladiador)}" : "; sem gladiador")}.");
        }

        // a jaula 1 abre: os presos na cena soltam (os que nascerem depois, na próxima conferência)
        void SoltarOsPresos(ZombieManager zm, int indice)
        {
            if (zm == null || !zm.IsSpawned) return;
            zm.PresosDaArena(indice, _presosDaArena);
            foreach (var z in _presosDaArena)
            {
                if (z == null || !z.Preso) continue;
                z.SoltarSePreso("luta");
                if (!z.Preso) _soltosNaLuta++;
            }
        }

        // uma vez, no começo da luta: 8 a 12 Ocos a 150–200 m, de fora do portão de aço, rumo a ele (só com menos de 30 na região)
        int HordaDaLuta(LugarDaParteC l, ZombieManager zm)
        {
            if (_hordaFeita || zm == null || !zm.IsSpawned) return 0;
            _hordaFeita = true;
            var centro = DesenhoDaArena.EstacaNoMundo(l);
            int perto = zm.OcosPerto(centro, 250f);
            if (perto >= RegrasDoLote3.OcosQueImpedemAHorda)
            {
                Debug.Log($"[Arena] sem a horda: {perto} Ocos já na região.");
                return 0;
            }
            var r = new System.Random(unchecked(SobreviventesDoMundo.Lote3.luta * 7919 + 5));
            int quantos = RegrasDoLote3.HordaDaLutaDe + r.Next(RegrasDoLote3.HordaDaLutaAte - RegrasDoLote3.HordaDaLutaDe + 1);
            var fora = (KitDaPedreira.Entradas.ForaDoPortao - KitDaPedreira.Entradas.Portao).normalized;
            var lado = new Vector2(-fora.y, fora.x);
            var onde = NoMundo(l, KitDaPedreira.Entradas.ForaDoPortao);
            // (16/12/2026, o conserto do Play, D3 da arena) primeiro no ponto da âncora (o NavMesh feito na Chamando)
            if (_hordaAncorada)
            {
                int n0 = zm.CriarHordaPeloBarulho(_ondeAHordaNasce, onde, null, quantos, 60f);
                if (n0 > 0) return n0;
            }
            for (int t = 0; t < 6; t++)
            {
                float dist = 150f + (float)r.NextDouble() * 50f, desvio = ((float)r.NextDouble() - 0.5f) * 60f;
                var nasce = NoMundo(l, KitDaPedreira.Entradas.Portao + fora * dist + lado * desvio);
                int n = zm.CriarHordaPeloBarulho(nasce, onde, null, quantos, 60f);
                if (n > 0) return n;
            }
            Debug.Log("[Arena] a horda não nasceu (sem NavMesh a 150–200 m do portão).");
            return 0;
        }

        void IrParaOFim(LugarDaParteC l, string porque)
        {
            bool caiu = _gladiador == null || _gladiador.Morto;
            SobreviventesDoMundo.Instancia?.MudarOLote3(v =>
            {
                v.faseDaArena = (byte)FaseDaArena.Fim;
                v.faseDesde = SobreviventesDoMundo.TempoDaRede;
                v.armaDoGladiador = (byte)((v.armaDoGladiador & 0x7F) | (caiu ? ArenaDaPedreira.GladiadorCaiu : 0));
                return v;
            });
            Debug.Log($"[Arena] Fim ({porque}): {(caiu ? "o gladiador caiu" : "o gladiador de pé")}{(ArenaDaPedreira.GladiadorRival ? ", Rival" : "")}.");
        }

        /// <summary>
        /// (16/12/2026, o conserto do Play, D3 da arena) Na Chamando: o lugar onde a horda vai nascer (175 m fora do portão, pela
        /// semente da luta) e a âncora do NavMesh em volta dele e do portão (o quadrado que cobre os dois, com 25 m de folga), para a
        /// horda nascer e andar até o portão com o jogador longe dali (no mirante).
        /// </summary>
        void AncorarAHorda(LugarDaParteC l)
        {
            _hordaAncorada = true;
            var r = new System.Random(unchecked(SobreviventesDoMundo.Lote3.luta * 7919 + 11));
            var fora = (KitDaPedreira.Entradas.ForaDoPortao - KitDaPedreira.Entradas.Portao).normalized;
            var lado = new Vector2(-fora.y, fora.x);
            float desvio = ((float)r.NextDouble() - 0.5f) * 40f;
            _ondeAHordaNasce = NoMundo(l, KitDaPedreira.Entradas.Portao + fora * 175f + lado * desvio);
            var onde = NoMundo(l, KitDaPedreira.Entradas.ForaDoPortao);
            var meio = (_ondeAHordaNasce + onde) * 0.5f;
            var d = _ondeAHordaNasce - onde;
            d.y = 0f;
            float ladoDaAncora = Mathf.Min(260f, d.magnitude + 50f);
            NavMeshDoMundo.Ancorar(_donoDaHorda, meio, ladoDaAncora);
            Debug.Log($"[Arena] a âncora da horda: {ladoDaAncora:0} m em volta de {meio:F0} (a horda nasce em {_ondeAHordaNasce:F0}).");
        }

        void SoltarAHorda()
        {
            if (!_hordaAncorada) return;
            _hordaAncorada = false;
            NavMeshDoMundo.Soltar(_donoDaHorda);
        }

        void IrParaACalma(string porque)
        {
            SoltarAHorda();   // (16/12/2026, o conserto do Play, D3 da arena)
            int luta = SobreviventesDoMundo.Lote3.luta;
            int dia = _diaDaLuta >= 0 ? _diaDaLuta : CicloDoDia.Dia;
            SobreviventesDoMundo.Instancia?.MudarOLote3(v =>
            {
                v.faseDaArena = (byte)FaseDaArena.Calma;
                v.faseDesde = SobreviventesDoMundo.TempoDaRede;
                v.armaDoGladiador &= 0x7F;
                return v;
            });
            ArenaDaPedreira.NoiteDaUltimaLuta = dia;
            ArenaDaPedreira.Lutas++;
            _arenaComecou = false;
            _arenaLimparDesde = Time.time;
            foreach (var s in _plateia) if (s != null) s.papelNaArena = 0;
            if (_gladiador != null) _gladiador.papelNaArena = 0;
            Debug.Log($"[Arena] Calma ({porque}): a luta {luta} acabou na noite {dia}; {ArenaDaPedreira.Lutas} luta(s) até hoje.");
            try { GanchosDoLote3.AoAcabarALuta?.Invoke(luta); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // ------------------------------------------------------------------ a plateia

        // uma por vez (a cada 1 s), longe de quem vê: atrás da arquibancada (a 6, 14 ou 22 m dela, o primeiro ponto com NavMesh
        // que ninguém vê; passados 30 s da chamada, no mais longe mesmo à vista: a noite esconde), e desce até o lugar dela
        void NascerAPlateia(LugarDaParteC l, float agora, double desde)
        {
            if (_plateia.Count >= _plateiaQuer || agora < _proximaPlateia) return;
            _proximaPlateia = agora + 1f;
            var prefab = SobreviventesDoMundo.Instancia != null ? SobreviventesDoMundo.Instancia.prefab : null;
            if (prefab == null) return;
            var lugares = DesenhoDaArena.LugaresDaPlateia();
            int i = _plateia.Count;
            if (i >= lugares.Count) return;
            var (local, giroLocal, sentado) = lugares[i];
            var fora = new Vector3(local.x, 0f, local.z);
            fora = fora.sqrMagnitude > 0.01f ? fora.normalized : Vector3.forward;
            Vector3 nasce = default;
            bool achou = false, temChao = false;
            foreach (float atras in AtrasDaArquibancada)
            {
                var ponto = DesenhoDaArena.NoMundo(l, local + fora * atras);
                if (!NavMesh.SamplePosition(ponto, out var hit, 3f, NavMesh.AllAreas)) continue;
                nasce = hit.position;
                temChao = true;
                if (AlguemVeAArena(nasce + Vector3.up * 1.2f, VistaDeQuemSome)) continue;
                achou = true;
                break;
            }
            if (!temChao || (!achou && desde < 30d)) return;   // (espera: nasce fora da vista, ou o NavMesh de lá)
            if (_grupoDaPlateia == null)
                _grupoDaPlateia = new GrupoDeSobreviventes { cidade = -1, quantos = _plateiaQuer, lugar = IndiceDaPedreira(), segurarFogoAte = float.MaxValue };
            var r = new System.Random(unchecked(SobreviventesDoMundo.Lote3.luta * 7961 + i * 104729 + 3));
            int semente = r.Next();
            var arma = SobreviventesDoMundo.ArmaDoCivil(i % 2 == 0 ? TipoDeArma.Pistola : TipoDeArma.Espingarda);
            float giro = l.GiroDoPar + giroLocal;
            var go = Instantiate(prefab, nasce, Quaternion.Euler(0f, giro + 180f, 0f));
            var sob = go.GetComponent<Sobrevivente>();
            var no = go.GetComponent<NetworkObject>();
            if (sob == null || no == null)
            {
                Destroy(go);
                return;
            }
            sob.Preparar(new IdentidadeDoSobrevivente
            {
                semente = semente, arma = arma, roupa = 0, grupo = ArenaDaPedreira.GrupoDaPlateia, papel = PapelDoSobrevivente.Rival, indice = (byte)i,
            });
            sob.grupo = _grupoDaPlateia;
            sob.nome = ArenaDaPedreira.NomeDaPlateia;
            sob.posto = sob.ronda = nasce;
            sob.giroDoPosto = giro;
            sob.vida = 100f;
            sob.papelNaArena = Sobrevivente.PlateiaDaArena;
            sob.pontoNaArena = DesenhoDaArena.NoMundo(l, local);
            sob.giroNaArena = giro;
            sob.poseNaArena = sentado ? AtividadeDoNpc.Sentado : AtividadeDoNpc.Nada;
            SobreviventesDoMundo.Encher(sob, arma, false);
            no.Spawn(true);
            _grupoDaPlateia.membros.Add(sob);
            _plateia.Add(sob);
            _lugarDaPlateia.Add(i);
            Debug.Log($"[Arena] a plateia: {_plateia.Count}/{_plateiaQuer} ({(sentado ? "sentado" : "de pé")} na arquibancada {(i % 2 == 0 ? "leste" : "sul")}{(achou ? "" : "; nasceu à vista: 30 s sem um lugar escondido")}).");
        }

        // ------------------------------------------------------------------ o gladiador

        void NascerOGladiador(LugarDaParteC l, byte arma)
        {
            var prefab = SobreviventesDoMundo.Instancia != null ? SobreviventesDoMundo.Instancia.prefab : null;
            if (prefab == null) return;
            _escada.Clear();
            foreach (var p in DesenhoDaArena.CaminhoDoGladiador()) _escada.Add(DesenhoDaArena.NoMundo(l, p));
            if (_escada.Count < 2) return;
            var r = new System.Random(unchecked(SobreviventesDoMundo.Lote3.luta * 7960 + 17));
            int semente = r.Next();
            var branca = ArenaDaPedreira.BrancaDe(arma);
            var guardada = SobreviventesDoMundo.ArmaDoCivil(TipoDeArma.Pistola);   // (guardada: o Encher precisa de uma)
            var go = Instantiate(prefab, _escada[0], Quaternion.Euler(0f, GiroPara(_escada[0], _escada[1]), 0f));
            var sob = go.GetComponent<Sobrevivente>();
            var no = go.GetComponent<NetworkObject>();
            if (sob == null || no == null)
            {
                Destroy(go);
                return;
            }
            _grupoDoGladiador = new GrupoDeSobreviventes { cidade = -1, quantos = 1, lugar = IndiceDaPedreira(), segurarFogoAte = float.MaxValue };
            sob.Preparar(new IdentidadeDoSobrevivente
            {
                semente = semente, arma = guardada, roupa = 0, grupo = ArenaDaPedreira.GrupoDoGladiador, papel = PapelDoSobrevivente.Rival, indice = 0, branca = branca,
            });
            sob.grupo = _grupoDoGladiador;
            sob.nome = ArenaDaPedreira.NomeDoGladiador;
            sob.posto = sob.ronda = _escada[_escada.Count - 1];
            sob.giroDoPosto = GiroPara(_escada[_escada.Count - 1], DesenhoDaArena.EstacaNoMundo(l));
            sob.vida = 100f;
            sob.papelNaArena = Sobrevivente.GladiadorDaArena;
            sob.pontoNaArena = sob.posto;
            sob.giroNaArena = sob.giroDoPosto;
            sob.poseNaArena = AtividadeDoNpc.Nada;
            sob.DesligarOAgenteNaArena();
            SobreviventesDoMundo.Encher(sob, guardada, false, branca);
            no.Spawn(true);
            _grupoDoGladiador.membros.Add(sob);
            _gladiador = sob;
            _naEscada = 1;
            _escadaDesde = Time.time;
            Debug.Log($"[Arena] o gladiador nasceu no alto da escada ({ArenaDaPedreira.NomeDaArma(arma)}) e desce em {ArenaDaPedreira.SegundosNaEscada:0} s.");
        }

        // a cada quadro: o gladiador na escada (pelo transform, com velocidade constante pelo comprimento do caminho)
        void AndarNaEscada(float agora)
        {
            var g = _gladiador;
            if (g == null || g.Morto || !g.IsSpawned || _escada.Count < 2)
            {
                _naEscada = -2;
                if (g != null) g.SemAgenteNaArena = false;
                return;
            }
            float t = Mathf.Clamp01((agora - _escadaDesde) / ArenaDaPedreira.SegundosNaEscada);
            float total = 0f;
            for (int i = 1; i < _escada.Count; i++) total += Vector3.Distance(_escada[i - 1], _escada[i]);
            float falta = (_naEscada > 0 ? t : 1f - t) * total;
            Vector3 p = _escada[0], proximo = _escada[1];
            for (int i = 1; i < _escada.Count; i++)
            {
                float d = Vector3.Distance(_escada[i - 1], _escada[i]);
                if (falta <= d || i == _escada.Count - 1)
                {
                    p = Vector3.Lerp(_escada[i - 1], _escada[i], d > 0.001f ? Mathf.Clamp01(falta / d) : 1f);
                    proximo = _naEscada > 0 ? _escada[i] : _escada[i - 1];
                    break;
                }
                falta -= d;
            }
            var dir = proximo - p;
            dir.y = 0f;
            g.transform.SetPositionAndRotation(p, dir.sqrMagnitude > 0.0004f ? Quaternion.LookRotation(dir) : g.transform.rotation);
            if (t < 1f) return;
            if (_naEscada > 0)
            {
                // embaixo: na jaula 2, o agente volta (o LigarOAgente de sempre) e ele espera a luta
                _naEscada = -2;
                g.SemAgenteNaArena = false;
                Debug.Log("[Arena] o gladiador chegou à jaula 2.");
            }
            else
            {
                // em cima: some (fora da vista, ou no fim da limpeza)
                _naEscada = -2;
                g.papelNaArena = 0;
                Debug.Log("[Arena] o gladiador subiu a escada.");
            }
        }

        // a luta começou com ele ainda na escada: vai direto ao pé (o agente liga lá)
        void PularAEscada()
        {
            if (_gladiador != null && _escada.Count > 0) _gladiador.transform.position = _escada[_escada.Count - 1];
            _naEscada = -2;
        }

        // ------------------------------------------------------------------ o fim e a limpeza

        // a plateia volta ao lugar de onde veio; o gladiador vivo volta à jaula 2 e sobe a escada
        void VoltarParaCasa(LugarDaParteC l, float agora, double desde)
        {
            foreach (var s in _plateia)
            {
                if (s == null || s.Morto || s.papelNaArena == 0) continue;
                s.pontoNaArena = s.posto;
                s.poseNaArena = AtividadeDoNpc.Nada;
            }
            var g = _gladiador;
            if (g == null || g.Morto || ArenaDaPedreira.GladiadorRival || _naEscada != -2 || g.papelNaArena == 0 || _escada.Count < 2) return;
            var pe = _escada[_escada.Count - 1];
            g.pontoNaArena = pe;
            var d = g.transform.position - pe;
            d.y = 0f;
            if (d.sqrMagnitude < 1.5f * 1.5f || desde > 25d)
            {
                g.DesligarOAgenteNaArena();
                _naEscada = -1;
                _escadaDesde = agora;
                Debug.Log("[Arena] o gladiador sobe a escada.");
            }
        }

        // na Calma (e antes de uma luta nova): quem ficou do evento some quando ninguém o vê (forçado depois de 2 min ou 'agora')
        void LimparOEvento(float agora, LugarDaParteC l, bool agoraMesmo = false)
        {
            if (_gladiador == null && _plateia.Count == 0)
            {
                _grupoDoGladiador = null;
                _grupoDaPlateia = null;
                _arenaLimparDesde = -1f;
                return;
            }
            if (_arenaLimparDesde < 0f) _arenaLimparDesde = agora;
            bool forcado = agoraMesmo || agora - _arenaLimparDesde >= SumirForcadoDepois;
            for (int k = _plateia.Count - 1; k >= 0; k--)
            {
                var s = _plateia[k];
                if (s != null && s.papelNaArena != 0 && !s.Morto) s.papelNaArena = 0;
                if (s != null && !forcado && s.IsSpawned && AlguemVeAArena(s.transform.position + Vector3.up * 1.2f, VistaDeQuemSome)) continue;
                TirarDaArena(s);
                _plateia.RemoveAt(k);
                _lugarDaPlateia.RemoveAt(k);
            }
            if (_gladiador != null && _naEscada == -2
                && (forcado || !_gladiador.IsSpawned || !AlguemVeAArena(_gladiador.transform.position + Vector3.up * 1.2f, VistaDeQuemSome)))
            {
                TirarDaArena(_gladiador);
                _gladiador = null;
            }
            if (forcado && _naEscada != -2)
            {
                _naEscada = -2;
                TirarDaArena(_gladiador);
                _gladiador = null;
            }
            if (_gladiador == null && _plateia.Count == 0) Debug.Log($"[Arena] o evento saiu da cena{(forcado ? " (forçado)" : "")}.");
        }

        static void TirarDaArena(Sobrevivente s)
        {
            if (s == null) return;
            ZombieManager.OutrosAlvos.Remove(s);
            var no = s.GetComponent<NetworkObject>();
            if (no != null && no.IsSpawned) no.Despawn(true);
        }

        // (as duas máquinas) a partida começou: o estado do evento volta ao começo (os NPCs saem com a partida de antes)
        void ZerarAArenaDaPartida()
        {
            _gladiador = null;
            _grupoDoGladiador = _grupoDaPlateia = null;
            _plateia.Clear();
            _lugarDaPlateia.Clear();
            _presosDaArena.Clear();
            _escada.Clear();
            _naEscada = -2;
            _arenaComecou = _hordaFeita = false;
            SoltarAHorda();   // (16/12/2026, o conserto do Play, D3 da arena)
            _diaDaLuta = -1;
            _plateiaQuer = _soltosNaLuta = 0;
            _proximaArena = _proximoBarulhoDaArena = _proximaPlateia = _proximoPensarDaArena = 0f;
            _arenaLimparDesde = _contarOFossoAte = -1f;
            _legendaVista = -1;
            _correnteVista = 0;
        }

        static bool AlguemVeAArena(Vector3 ponto, float ate)
        {
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned || !j.Criado) continue;
                var olho = j.transform.position + Vector3.up * 1.6f;
                float d = Vector3.Distance(olho, ponto);
                if (d < NasceLongeDeQuemVe) return true;
                if (d > ate) continue;
                if (!Physics.Linecast(olho, ponto, Sobrevivente.MascaraDoCenarioDoMorador, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        static float GiroPara(Vector3 de, Vector3 para)
        {
            var d = para - de;
            return d.x * d.x + d.z * d.z > 0.0001f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : 0f;
        }

        // ------------------------------------------------------------------ o F1 (as ações 200–206; no anfitrião)

        /// <summary>A ação 201: a fase seguinte agora.</summary>
        internal string PularAFaseDaArena()
        {
            if (!Servidor) return "Só no anfitrião.";
            if (!Pedreira(out var l, out _)) return "Sem a pedreira.";
            var f = SobreviventesDoMundo.Lote3.Fase;
            int indice = IndiceDaPedreira();
            switch (f)
            {
                case FaseDaArena.Chamando: IrParaALuta(l, ZombieManager.Instancia, indice); return "A arena: Chamando → Luta (ação 201).";
                case FaseDaArena.Luta: IrParaOFim(l, "ação 201"); return "A arena: Luta → Fim (ação 201).";
                case FaseDaArena.Fim: IrParaACalma("ação 201"); return "A arena: Fim → Calma (ação 201).";
            }
            return "A arena está em Calma: a ação 200 começa uma luta.";
        }

        /// <summary>A ação 200: a luta agora (ignora a hora e as noites).</summary>
        internal string LutaAgora()
        {
            if (!Servidor) return "Só no anfitrião.";
            var f = SobreviventesDoMundo.Lote3.Fase;
            if (f != FaseDaArena.Calma) return $"A arena já está em {f} (a ação 201 passa a fase).";
            int luta = ArenaDaPedreira.Lutas + 1;
            byte arma = ArmaDaLuta(luta);
            return ComecarALuta(luta, arma) ? $"A luta {luta} começou: Chamando ({ArenaDaPedreira.NomeDaArma(arma)}; a plateia {_plateiaQuer})."
                                            : "A luta não começou (a pedreira não é do clã? o log tem o porquê).";
        }

        /// <summary>A ação 205: a conta dos zumbis no fosso a cada 10 s por 3 min (quantos acima de −14 m).</summary>
        internal void ContarOFossoPor(float segundos)
        {
            _contarOFossoAte = Time.time + segundos;
            _proximaContaDoFosso = 0f;
        }

        void ContarOFosso(float agora)
        {
            _proximaContaDoFosso = agora + 10f;
            if (agora > _contarOFossoAte) _contarOFossoAte = -1f;
            var zm = ZombieManager.Instancia;
            if (zm == null || !Pedreira(out var l, out _)) return;
            var centro = DesenhoDaArena.EstacaNoMundo(l);
            // −14 m: 2 m abaixo da beira do fosso (o quadro da arena tem o zero na beira, a −12)
            float acimaDe = DesenhoDaArena.NoMundo(l, new Vector3(0f, -2f, 0f)).y;
            zm.ContarNoFosso(centro, KitDaPedreira.Arena.RaioDaGrade, acimaDe, out int total, out int acima);
            Debug.Log($"[Arena] no fosso: {total} zumbi(s) a até {KitDaPedreira.Arena.RaioDaGrade:0} m, {acima} acima de −14 m{(_contarOFossoAte < 0f ? " (a última conta)" : "")}.");
        }

        /// <summary>A linha da arena no F1 (no anfitrião).</summary>
        internal string LinhaDaArena()
        {
            var x = SobreviventesDoMundo.Lote3;
            if (!Pedreira(out var l, out var estado)) return "Arena: sem a pedreira.";
            double desde = System.Math.Max(0d, SobreviventesDoMundo.TempoDaRede - x.faseDesde);
            var zm = ZombieManager.Instancia;
            int indice = IndiceDaPedreira();
            var chefe = zm != null && zm.IsSpawned ? zm.ChefeDaArena(indice) : null;
            DeveComecarALuta(l, estado, zm, indice, chefe, out string porque);
            string chefeTxt = zm == null ? "?" : zm.ChefeDaArenaMorto(indice) ? "morto" : chefe == null ? "vivo, fora da cena" : chefe.Preso ? "acorrentado" : "SOLTO";
            return $"Arena: {x.Fase}{(x.Fase != FaseDaArena.Calma ? $" há {desde:0} s (luta {x.luta}, {ArenaDaPedreira.NomeDaArma(x.armaDoGladiador)})" : "")}; o chefe {chefeTxt}; "
                + $"a plateia {_plateia.Count}/{_plateiaQuer}; o gladiador {(_gladiador == null ? "—" : _gladiador.Morto ? "caído" : ArenaDaPedreira.GladiadorRival ? "Rival" : "Neutro")}; "
                + $"{ArenaDaPedreira.Lutas} luta(s), a última na noite {ArenaDaPedreira.NoiteDaUltimaLuta}; o troféu {(ArenaDaPedreira.TrofeuDaArena ? "já caiu" : "não")}"
                + (x.Fase == FaseDaArena.Calma ? $"; a próxima: {(porque ?? "agora")}" : "");
        }
    }
}
