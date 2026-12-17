using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// De onde vem uma invasão (11/12/2026, a Parte C, lote 2: o contrato 6.2 para o lote 3). Hoje só a Pedreira.
    /// </summary>
    public struct OrigemDaInvasao
    {
        /// <summary>O índice do lugar no registro (a Pedreira; o lote 3 põe o Fort Crowley).</summary>
        public int lugar;
        /// <summary>No mundo: o ponto de onde eles vêm (o meio do lugar). Os invasores a pé nascem do lado dele.</summary>
        public Vector3 rumo;
        /// <summary>No mundo: o portão do lugar (a ponta da Quarry Road), a origem da rota da perua (o D9b).</summary>
        public Vector3 portao;
        /// <summary>A base do grupo da identidade (GruposDaParteC.Invasores = 9000; o lote 3 põe 10000).</summary>
        public ushort grupoBase;
    }

    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D6b, a seção 8.1 do projeto) O gerente das invasões do refúgio: o ritmo, a invasão a pé
    /// (na vista), o aviso e o sono, o fim e o relatório; a invasão no papel fica no RefugioDoMundo.Invasao.cs, o dano nas
    /// construções no ConstrucoesNoMundo.Invasao.cs e o relatório no caderno no CadernoDeMissoes.Invasao.cs. Só o anfitrião age;
    /// nenhum NetworkBehaviour novo (o relatório vai pela lista do SobreviventesDoMundo.Lote2.cs).
    /// <para>
    /// O ritmo (a cada 5 s): só com a Parte C ligada e a Pedreira Hostil. O dia marcado (o save: o LugarSalvo.diaDaInvasao da
    /// Pedreira, pelo GanchosDoLote2.DiaDaInvasao) fica −1 sem núcleo; a primeira, 4 dias depois do núcleo (na sobrevivência, nunca
    /// antes do dia 6); as seguintes, 3 a 6 dias depois da última. "O dia d" é a noite das 22h do dia d às 4h do d + 1. Nessa
    /// janela, com um jogador a ≤ 250 m do núcleo, ela vem na vista; sem ninguém, no papel (na próxima hora inteira).
    /// </para>
    /// <para>
    /// Na vista: a âncora do NavMesh (220 m) antes; o ponto a 85–100 m do núcleo, do lado da pedreira, fora da vista; um por
    /// quadro; o aviso (o guarda grita, a tela, quem dorme acorda) quando o primeiro chega a 60 m ou um guarda o vê; o fim
    /// (todos mortos ou sumidos, ou 360 s); o relatório; a próxima marcada.
    /// </para>
    /// Os ganchos do D9b (a perua e os olheiros, InvasoesDoMundo.Carro.cs e .Olheiros.cs) são os 2 métodos parciais do fim deste
    /// arquivo (o juntar do lote 2: a perua e os olheiros têm a rotina própria do D9b; daqui só o pedido "de carro" e o recolher);
    /// a cabeça do invasor (ir ao núcleo, bater no muro, fugir) é do D6a (Sobrevivente.Invasao.cs).
    /// </summary>
    public partial class InvasoesDoMundo
    {
        public static InvasoesDoMundo Instancia { get; private set; }

        /// <summary>Os textos do guarda (a seção 16 do projeto): o rumo do núcleo ao primeiro invasor entra no {0}.</summary>
        static readonly string[] GritosDoGuarda =
        {
            "Gente vindo do {0}! Todo mundo pra dentro!", "Lá no {0}! Estão armados!", "Invasores! Do lado {0}!",
        };
        const string GritoDoSono = "Acorda! Tem gente lá fora!";
        const string AvisoNaTela = "O refúgio está sendo invadido!";

        /// <summary>A ponta da Quarry Road no mundo (o portão da pedreira; a origem da rota da perua, 14.1).</summary>
        public static readonly Vector3 PortaoDaPedreira = new Vector3(5280f, 0f, 3100f);
        /// <summary>O meio da pedreira no mundo, se o registro não tiver o lugar (11373; 8167 no mapa).</summary>
        static readonly Vector3 PedreiraSemRegistro = new Vector3(5373f, 0f, 3167f);

        /// <summary>Longe disto do núcleo (m), sem ninguém vendo, o invasor some (7.9.3).</summary>
        const float SomeLonge = 110f;
        /// <summary>A ≤ 8 m do núcleo por 20 s: "eles chegaram ao núcleo".</summary>
        const float NoNucleo = 8f, TempoNoNucleo = 20f;
        /// <summary>A âncora: espera no mínimo isto (s) e desiste depois disto sem NavMesh (conta uma falha).</summary>
        const float AncoraMinima = 5f, AncoraMaxima = 45f;
        /// <summary>Sem ponto: tenta de novo depois disto (s); 3 falhas → no papel.</summary>
        const float DeNovoEm = 20f;
        const int FalhasAteOPapel = 3;
        /// <summary>Os corpos dos invasores saem depois disto (s), como os do F1 de hoje.</summary>
        const float CorposSaemEm = 90f;
        /// <summary>Acabado o tempo, quem sobra some fora da vista; depois disto (s) some de qualquer jeito.</summary>
        const float SomeDeQualquerJeito = 60f;

        // ------------------------------------------------------------------ o estado (só no anfitrião)

        /// <summary>Uma invasão na vista (só no anfitrião). O D9b recebe esta classe nos ganchos da perua.</summary>
        internal sealed class InvasaoNaVista
        {
            public int numero, dia, hora, forca, quantos;
            public ComoFoiAInvasao como = ComoFoiAInvasao.APe;
            public OrigemDaInvasao origem;
            public Vector3 nucleo, rumo, ponto;
            public GrupoDeSobreviventes grupo;
            public Etapa etapa;
            public float comecouEm, nasceuEm = -1f, acabandoEm = -1f, proximaTentativa, ultimoGrupo, ultimaOlhada;
            public int falhas, nascidos, semente;
            public bool avisou, entraram, fugiram, recolhendo, porAcao;
            public int sementeDoLider;
            public bool liderMulher;
            public Sobrevivente lider;
            /// <summary>A vida das fichas na base no começo (o id → a vida), para os feridos e o morto.</summary>
            public readonly Dictionary<ushort, int> vidaNoComeco = new Dictionary<ushort, int>();
            /// <summary>As fichas que lutaram (miraram) durante a invasão.</summary>
            public readonly HashSet<ushort> lutaram = new HashSet<ushort>();
            /// <summary>Desde quando cada invasor está a ≤ 8 m do núcleo.</summary>
            public readonly Dictionary<Sobrevivente, float> pertoDoNucleoDesde = new Dictionary<Sobrevivente, float>();
        }

        internal enum Etapa : byte { Ancorando, Nascendo, EmCurso, Acabando }

        InvasaoNaVista _atual;
        int _diaDaInvasao = -1;
        int _numero;
        bool _papelPendente;
        int _forcaDoPapel, _diaDoPapel;
        // a hora absoluta forçada pela ação 108 (−1: nenhuma)
        float _horaForcada = -1f;
        float _proximoRitmo, _proximoGrupo, _proximaLegenda = -1f;
        string _legendaDepois;
        bool _rodando;
        string _ultimoMotivo;
        // os grupos acabados (os corpos saem em 90 s) e os rivais de teste do F1 (a ação 103)
        readonly List<(GrupoDeSobreviventes grupo, float sairEm)> _paraRecolher = new List<(GrupoDeSobreviventes, float)>();
        readonly List<GrupoDeSobreviventes> _deTeste = new List<GrupoDeSobreviventes>();
        readonly List<Sobrevivente> _paraTirar = new List<Sobrevivente>();
        readonly Dictionary<ushort, int> _vidaAgora = new Dictionary<ushort, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar() => Instancia = null;

        void Awake() => Instancia = this;

        void OnEnable()
        {
            Instancia = this;
            GanchosDoLote2.DiaDaInvasao = DiaParaOSave;
            GanchosDoLote2.AoRestaurar += AoRestaurar;
            GanchosDaParteC.AoComecarAPartida += AoComecarAPartida;
            GanchosDaParteC.AoMudarOEstado += AoMudarOEstado;
        }

        void OnDisable()
        {
            if (GanchosDoLote2.DiaDaInvasao == (System.Func<int>)DiaParaOSave) GanchosDoLote2.DiaDaInvasao = null;
            GanchosDoLote2.AoRestaurar -= AoRestaurar;
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartida;
            GanchosDaParteC.AoMudarOEstado -= AoMudarOEstado;
            if (Instancia == this) Instancia = null;
        }

        int DiaParaOSave() => _diaDaInvasao;

        // ------------------------------------------------------------------ a leitura (qualquer máquina; só o anfitrião tem o estado)

        /// <summary>
        /// O núcleo para onde os invasores vão (o D6a, o PensarComoInvasor): o da invasão de agora; sem ela, o núcleo do refúgio;
        /// sem núcleo, o zero.
        /// </summary>
        public static Vector3 Nucleo
        {
            get
            {
                var i = Instancia;
                if (i != null && i._atual != null) return i._atual.nucleo;
                return ConstrucoesNoMundo.NucleoDoRefugio(out var n) ? n.pos : Vector3.zero;
            }
        }

        /// <summary>
        /// Só no anfitrião (o VidaJogador.Sono e o F1): há uma invasão na vista, já avisada, com o núcleo a ≤ <paramref name="raio"/>
        /// m do ponto (no plano).
        /// </summary>
        public static bool EmAndamento(Vector3 perto, float raio)
        {
            var i = Instancia;
            var a = i != null ? i._atual : null;
            if (a == null || !a.avisou || a.etapa < Etapa.EmCurso) return false;
            float dx = a.nucleo.x - perto.x, dz = a.nucleo.z - perto.z;
            return dx * dx + dz * dz <= raio * raio;
        }

        /// <summary>O dia marcado da próxima (−1: nenhum). Só no anfitrião.</summary>
        internal int DiaMarcado => _diaDaInvasao;
        /// <summary>A invasão na vista de agora (null: nenhuma). Só no anfitrião (o D9b).</summary>
        internal InvasaoNaVista Atual => _atual;
        /// <summary>Uma invasão no papel espera a próxima hora inteira (o RefugioDoMundo).</summary>
        internal bool PapelPendente => _papelPendente;

        // ------------------------------------------------------------------ o ciclo (só no anfitrião)

        void Update()
        {
            var s = SobreviventesDoMundo.Instancia;
            bool servidor = s != null && s.IsSpawned && s.IsServer;
            if (!servidor)
            {
                if (_rodando) Parar("o anfitrião saiu da rede");
                _rodando = false;
                return;
            }
            _rodando = true;
            float agora = Time.time;
            if (_legendaDepois != null && agora >= _proximaLegenda)
            {
                Legenda(_legendaDepois);
                _legendaDepois = null;
            }
            if (agora >= _proximoGrupo)
            {
                _proximoGrupo = agora + 0.2f;
                PensarOsGrupos(agora);
            }
            if (_atual != null) PensarNaInvasao(_atual, agora);
            if (agora < _proximoRitmo) return;
            _proximoRitmo = agora + 5f;
            Ritmo(s);
        }

        // os grupos (o combate vence em 30 s): o de agora, os de teste; os corpos dos acabados saem em 90 s
        void PensarOsGrupos(float agora)
        {
            for (int i = _deTeste.Count - 1; i >= 0; i--)
            {
                var g = _deTeste[i];
                g.Pensar();
                if (g.Vivos == 0)
                {
                    _paraRecolher.Add((g, agora + CorposSaemEm));
                    _deTeste.RemoveAt(i);
                }
            }
            for (int i = _paraRecolher.Count - 1; i >= 0; i--)
            {
                if (agora < _paraRecolher[i].sairEm) continue;
                Recolher(_paraRecolher[i].grupo);
                _paraRecolher.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ o ritmo (a cada 5 s)

        void Ritmo(SobreviventesDoMundo s)
        {
            if (!RegrasDaParteC.Ligada) { Parado("a Parte C desligada"); return; }
            int pedreira = SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira);
            if (pedreira < 0) { Parado("a Pedreira não está no registro"); return; }
            if (!s.Lote2Aplicado) { Parado("o save do lote 2 ainda não entrou"); return; }
            var estado = SobreviventesDoMundo.EstadoDe(pedreira);
            if (estado != EstadoDoLugar.Hostil) { Parado($"a Pedreira está {estado}"); return; }
            if (_ultimoMotivo != "") Debug.Log("[Invasão] O ritmo está rodando (a Pedreira Hostil).");
            _ultimoMotivo = "";
            bool temNucleo = ConstrucoesNoMundo.NucleoDoRefugio(out var n);
            int hoje = RegrasDaParteB.Hoje;
            float hora = CicloDoDia.Hora;
            if (_diaDaInvasao < 0)
            {
                if (!temNucleo) return;
                bool sobrevivencia = MundoDeLakewood.Instancia != null && MundoDeLakewood.Instancia.NaSobrevivencia;
                Marcar(Mathf.Max(hoje + RegrasDoLote2.PrimeiraDepoisDe, sobrevivencia ? RegrasDoLote2.PrimeiraNaSobrevivenciaNuncaAntesDo : 0));
                return;
            }
            if (_atual != null || _papelPendente) return;
            if (_horaForcada >= 0f)
            {
                if (RegrasDaParteB.HorasAgora < _horaForcada || !temNucleo) return;
                _horaForcada = -1f;
                Decidir(n.pos, hoje, false);
                return;
            }
            int d = _diaDaInvasao;
            bool naJanela = (hoje == d && hora >= RegrasDoLote2.HoraDeComecar) || (hoje == d + 1 && hora < RegrasDoLote2.HoraDeAcabar);
            bool passou = hoje > d + 1 || (hoje == d + 1 && hora >= RegrasDoLote2.HoraDeAcabar);
            if (naJanela)
            {
                if (temNucleo) Decidir(n.pos, d, false);
                return;
            }
            if (!passou) return;
            if (temNucleo)
            {
                // (o relógio pulou a janela inteira entre duas olhadas, ou o save voltou com o dia para trás: no papel, agora)
                Debug.Log($"[Invasão] A janela do dia {d} passou sem a olhada do ritmo: no papel.");
                MarcarOPapel(d);
                return;
            }
            var r = new System.Random(unchecked(SementeDaPartida * 31 + hoje));
            int novo = hoje + 1 + r.Next(2);
            Debug.Log($"[Invasão] A noite do dia {d} passou sem núcleo: a invasão vai para o dia {novo}.");
            _diaDaInvasao = novo;
        }

        void Parado(string motivo)
        {
            if (motivo == _ultimoMotivo) return;
            _ultimoMotivo = motivo;
            Debug.Log($"[Invasão] O ritmo está parado: {motivo}.");
        }

        void Marcar(int dia)
        {
            _diaDaInvasao = dia;
            Debug.Log($"[Invasão] A {_numero + 1}ª está marcada para o dia {dia}, {RegrasDoLote2.HoraDeComecar}h–{RegrasDoLote2.HoraDeAcabar}h (força {Forca()}).");
        }

        // a próxima depois da do dia d: d + 3 a 6 (a semente da partida e o número), nunca antes de amanhã
        void MarcarAProxima(int d)
        {
            _numero++;
            var r = new System.Random(unchecked(SementeDaPartida * 7919 + _numero * 104729));
            Marcar(Mathf.Max(d + r.Next(RegrasDoLote2.IntervaloMin, RegrasDoLote2.IntervaloMax + 1), RegrasDaParteB.Hoje + 1));
        }

        static int SementeDaPartida => MundoDeLakewood.Instancia != null ? MundoDeLakewood.Instancia.Semente : 0;

        /// <summary>A força de agora: 3 + o nível do núcleo / 2, +1 depois do dia 30, no máximo 6.</summary>
        internal static int Forca()
        {
            int f = RegrasDoLote2.ForcaMinima + ConstrucoesNoMundo.NivelDoRefugio() / 2;
            if (RegrasDaParteB.Hoje > 30) f++;
            return Mathf.Clamp(f, RegrasDoLote2.ForcaMinima, RegrasDoLote2.ForcaMaxima);
        }

        // quem está perto decide: alguém a ≤ 250 m, na vista; ninguém, no papel
        void Decidir(Vector3 nucleo, int dia, bool porAcao)
        {
            float perto = JogadorMaisPerto(nucleo);
            if (perto <= RegrasDoLote2.PertoDoRefugio)
            {
                string porque = ComecarNaVista(OrigemDaPedreira(), ComoFoiAInvasao.APe, Forca(), dia, porAcao);
                if (porque != null) Debug.Log($"[Invasão] Na vista não deu ({porque}): no papel.");
                else return;
            }
            MarcarOPapel(dia);
        }

        void MarcarOPapel(int dia)
        {
            _papelPendente = true;
            _forcaDoPapel = Forca();
            _diaDoPapel = dia;
            Debug.Log($"[Invasão] A do dia {dia} vai ser no papel (ninguém a {RegrasDoLote2.PertoDoRefugio:0} m do núcleo), força {_forcaDoPapel}.");
        }

        /// <summary>A origem de hoje: a Pedreira (o meio dela no mundo, o portão da Quarry Road, o grupo 9000).</summary>
        internal static OrigemDaInvasao OrigemDaPedreira()
        {
            int p = SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira);
            var reg = SobreviventesDoMundo.RegistroDosLugares;
            Vector3 meio = PedreiraSemRegistro;
            if (reg != null && p >= 0 && p < reg.Count)
            {
                var c = OrigemDeLakewood.NoMundo(reg[p].Centro);
                meio = new Vector3(c.x, 0f, c.y);
            }
            return new OrigemDaInvasao { lugar = p, rumo = meio, portao = PortaoDaPedreira, grupoBase = GruposDaParteC.Invasores };
        }

        /// <summary>O rumo no plano, do núcleo para a origem (normalizado; sem rumo, o leste).</summary>
        static Vector3 RumoDe(Vector3 nucleo, Vector3 origem)
        {
            var d = origem - nucleo;
            d.y = 0f;
            return d.sqrMagnitude > 1f ? d.normalized : Vector3.right;
        }

        /// <summary>O nome do rumo no plano: norte (+z), sul, leste (+x), oeste.</summary>
        internal static string NomeDoRumo(Vector3 dir) =>
            Mathf.Abs(dir.x) > Mathf.Abs(dir.z) ? (dir.x > 0f ? "leste" : "oeste") : (dir.z > 0f ? "norte" : "sul");

        static float JogadorMaisPerto(Vector3 p)
        {
            float menor = float.MaxValue;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned) continue;
                var q = j.transform.position;
                float dx = q.x - p.x, dz = q.z - p.z;
                menor = Mathf.Min(menor, dx * dx + dz * dz);
            }
            return menor < float.MaxValue ? Mathf.Sqrt(menor) : float.MaxValue;
        }

        // ------------------------------------------------------------------ o contrato 6.2 (o lote 3 e o F1)

        /// <summary>
        /// Só no anfitrião: uma invasão agora, de <paramref name="o"/>, com <paramref name="quantos"/> (0: a força da regra).
        /// NoPapel marca a do papel; APe e DeCarro começam na vista (DeCarro só com o D9b; sem ele, a pé). Falso: não começou.
        /// </summary>
        public bool Invadir(in OrigemDaInvasao o, ComoFoiAInvasao como, int quantos)
        {
            var s = SobreviventesDoMundo.Instancia;
            if (s == null || !s.IsSpawned || !s.IsServer) return false;
            if (como == ComoFoiAInvasao.NoPapel)
            {
                if (_atual != null || _papelPendente) return false;
                MarcarOPapel(RegrasDaParteB.Hoje);
                if (quantos > 0) _forcaDoPapel = Mathf.Clamp(quantos, 1, RegrasDoLote2.ForcaMaxima);
                return true;
            }
            return ComecarNaVista(o, como, quantos > 0 ? quantos : Forca(), RegrasDaParteB.Hoje, true) == null;
        }

        // começa a invasão na vista (a âncora antes); devolve o porquê de não ter começado, ou null
        string ComecarNaVista(in OrigemDaInvasao o, ComoFoiAInvasao como, int forca, int dia, bool porAcao)
        {
            if (_atual != null) return "já há uma invasão na vista";
            var s = SobreviventesDoMundo.Instancia;
            if (s == null || s.prefab == null) return "sem o mundo dos sobreviventes";
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return "sem núcleo do refúgio";
            int vivos = 0;
            foreach (var x in Sobrevivente.Todos) if (x != null && !x.Morto) vivos++;
            int quantos = Mathf.Min(forca, Mathf.Max(RegrasDoLote2.ForcaMinima, RegrasDoLote2.TetoDeNpcs - vivos));
            var a = new InvasaoNaVista
            {
                numero = _numero + 1, dia = dia, hora = Mathf.FloorToInt(CicloDoDia.Hora), forca = forca, quantos = Mathf.Max(1, quantos),
                como = como, origem = o, nucleo = n.pos, rumo = RumoDe(n.pos, o.rumo), etapa = Etapa.Ancorando, comecouEm = Time.time,
                porAcao = porAcao, semente = unchecked(SementeDaPartida * 486187739 + (_numero + 1) * 16777619 + dia),
            };
            a.grupo = new GrupoDeSobreviventes { cidade = -1, quantos = a.quantos, nascendo = a.quantos };
            a.grupo.invasao = a.numero;   // (os campos do D6a, 7.7)
            a.grupo.lugar = o.lugar;
            _atual = a;
            NavMeshDoMundo.Ancorar(this, n.pos, RegrasDoLote2.LadoDaAncora);
            Debug.Log($"[Invasão] A {a.numero}ª começa (dia {dia}, {a.hora}h, força {forca}, {a.quantos} homens, rumo {NomeDoRumo(a.rumo)}): "
                      + $"a âncora de {RegrasDoLote2.LadoDaAncora:0} m no núcleo em {n.pos:F0}.");
            return null;
        }

        // ------------------------------------------------------------------ a invasão na vista (a cada quadro)

        void PensarNaInvasao(InvasaoNaVista a, float agora)
        {
            switch (a.etapa)
            {
                case Etapa.Ancorando: Ancorando(a, agora); break;
                case Etapa.Nascendo: NascerUm(a, agora); break;
                default:
                    if (agora - a.ultimoGrupo >= 0.2f)
                    {
                        a.ultimoGrupo = agora;
                        a.grupo.Pensar();
                    }
                    if (agora - a.ultimaOlhada >= 0.5f)
                    {
                        a.ultimaOlhada = agora;
                        Olhar(a, agora);
                    }
                    break;
            }
        }

        void Ancorando(InvasaoNaVista a, float agora)
        {
            float passou = agora - a.comecouEm;
            if (passou < AncoraMinima || agora < a.proximaTentativa) return;
            a.proximaTentativa = agora + 1f;
            // (12/12/2026, o TB: o NavMesh no núcleo já vinha da área do jogador e da âncora do refúgio; a de 220 m da invasão
            // podia nem estar montada, e o AcharOPonto, a 85–100 m, não achava NavMesh nenhum. Pronta só com ela montada)
            bool pronta = NavMesh.SamplePosition(a.nucleo, out _, 3f, NavMesh.AllAreas) && NavMeshDoMundo.AncoraMontada(this);
            if (!pronta)
            {
                if (passou < AncoraMaxima) return;
                Falhou(a, agora, $"a âncora não ficou pronta em {AncoraMaxima:0} s");
                return;
            }
            // (14.1) a invasão pedida "de carro" (o Invadir): o D9b pede a perua para a turma que vai nascer. O sorteio da metade
            // é do D9b (a rotina dele senta quem nasce na perua; o SorteioDaPerua daqui é o mesmo). Com veio = true, o D9b já pôs
            // a turma e a invasão segue em curso
            bool veio = false;
            if (a.como == ComoFoiAInvasao.DeCarro) TentarAPerua(a, ref veio);
            if (veio)
            {
                a.como = ComoFoiAInvasao.DeCarro;
                Debug.Log($"[Invasão] A âncora pronta em {passou:0.0} s; a {a.numero}ª vem de perua.");
                ComecouEmCurso(a, agora);
                return;
            }
            if (a.como == ComoFoiAInvasao.DeCarro) a.como = ComoFoiAInvasao.APe;
            if (!AcharOPonto(a, out var ponto))
            {
                Falhou(a, agora, "nenhum ponto no NavMesh, fora d'água e fora da vista");
                return;
            }
            a.ponto = ponto;
            a.etapa = Etapa.Nascendo;
            Debug.Log($"[Invasão] A âncora pronta em {passou:0.0} s.");
        }

        void Falhou(InvasaoNaVista a, float agora, string porque)
        {
            a.falhas++;
            if (a.falhas < FalhasAteOPapel)
            {
                a.proximaTentativa = agora + DeNovoEm;
                Debug.Log($"[Invasão] Sem ponto para nascer ({porque}; {a.falhas}ª falha): de novo em {DeNovoEm:0} s.");
                return;
            }
            Debug.Log($"[Invasão] {FalhasAteOPapel} falhas ({porque}): a {a.numero}ª vai para o papel.");
            NavMeshDoMundo.Soltar(this);
            _atual = null;
            if (a.porAcao) return;
            MarcarOPapel(a.dia);
        }

        /// <summary>
        /// (12/12/2026, a Parte C, lote 2: o TB) No anfitrião: as âncoras da invasão e dos olheiros (no mundo: o meio e o raio do
        /// chão pronto), para as obras do Lakewood montarem em volta delas. Sem isso, num refúgio da cidade a área de 220 m
        /// nunca ficava pronta (as casas a mais de 95 m da câmera não montam e o Pronto dela pede todas a 154 m), nem a dos
        /// olheiros a 120 m: a invasão ia para o papel depois de 3 falhas e os olheiros não vinham.
        /// </summary>
        public static void AncorasParaAsObras(List<(Vector3 centro, float raio)> saida)
        {
            var i = Instancia;
            if (i == null) return;
            if (NavMeshDoMundo.AncoraDe(i, out var c, out var r)) saida.Add((c, r));
            if (NavMeshDoMundo.AncoraDe(i._ancoraDosOlheirosD9b, out c, out r)) saida.Add((c, r));
        }

        // 85–100 m do núcleo, no rumo da origem ±40°: o primeiro de 12 no NavMesh, fora d'água, com caminho e fora da vista
        bool AcharOPonto(InvasaoNaVista a, out Vector3 ponto)
        {
            ponto = default;
            var chao = LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.ChaoNoMundo : null;
            var mundo = MundoDoJogo.Pronto;
            var caminho = new NavMeshPath();
            // (12/12/2026, o TA: o núcleo tira o NavMesh embaixo dele, o mais perto fica a 1–2 m; o CalculatePath até o ponto do
            // núcleo dava sempre PathInvalid e nenhuma invasão nascia: o caminho vai até o NavMesh perto dele, como o Ancorando)
            var alvo = NavMesh.SamplePosition(a.nucleo, out var noNucleo, 3f, NavMesh.AllAreas) ? noNucleo.position : a.nucleo;
            for (int t = 0; t < 12; t++)
            {
                float giro = Random.Range(-40f, 40f), dist = Random.Range(RegrasDoLote2.NasceDe, RegrasDoLote2.NasceAte);
                var p = a.nucleo + Quaternion.Euler(0f, giro, 0f) * a.rumo * dist;
                // (12/12/2026, o TB: o ponto ficava na altura do núcleo; com o chão a mais de 4 m acima ou abaixo dele (a encosta
                // ao norte da casa da partida, a cidade em morro) o SamplePosition de 4 m não achava nada e a invasão ia para o
                // papel. Agora no chão, como o dos olheiros)
                if (mundo != null) p.y = mundo.Altura(p.x, p.z);
                if (!NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas)) continue;
                p = hit.position;
                if (chao != null && chao.Agua(p.x, p.z, out _)) continue;
                if (!Sobrevivente.NinguemVe(p + Vector3.up * 1.2f, 60f)) continue;
                if (!NavMesh.CalculatePath(p, alvo, NavMesh.AllAreas, caminho) || caminho.status == NavMeshPathStatus.PathInvalid) continue;
                ponto = p;
                return true;
            }
            return false;
        }

        // um por quadro, em volta do ponto
        void NascerUm(InvasaoNaVista a, float agora)
        {
            if (a.nascidos >= a.quantos)
            {
                a.grupo.nascendo = 0;
                float dist = Vector3.Distance(new Vector3(a.ponto.x, 0f, a.ponto.z), new Vector3(a.nucleo.x, 0f, a.nucleo.z));
                Debug.Log($"[Invasão] {a.grupo.membros.Count} nasceram a {dist:0} m, rumo {NomeDoRumo(a.rumo)}.");
                ComecouEmCurso(a, agora);
                return;
            }
            int i = a.nascidos++;
            var p = a.ponto + Quaternion.Euler(0f, i * 72f, 0f) * Vector3.right * (i == 0 ? 0f : 1.8f);
            if (NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas)) p = h.position;
            var olhar = a.nucleo - p;
            olhar.y = 0f;
            NovoInvasor(a, i, p, Quaternion.LookRotation(olhar.sqrMagnitude > 0.01f ? olhar : Vector3.forward));
            a.grupo.nascendo = Mathf.Max(0, a.quantos - a.nascidos);
        }

        /// <summary>
        /// Só no anfitrião (o NascerUm e o D9b): um invasor da invasão <paramref name="a"/> (o índice i; o 0 é o líder), com a arma
        /// de sucata (40% rifle, 35% submetralhadora, 25% espingarda, pelo ArmaDoCivil), no grupo dela. Null se não nasceu.
        /// </summary>
        internal Sobrevivente NovoInvasor(InvasaoNaVista a, int i, Vector3 p, Quaternion giro)
        {
            var s = SobreviventesDoMundo.Instancia;
            if (s == null || s.prefab == null || a == null) return null;
            var go = Instantiate(s.prefab, p, giro);
            var sob = go.GetComponent<Sobrevivente>();
            var no = go.GetComponent<NetworkObject>();
            if (sob == null || no == null)
            {
                Destroy(go);
                return null;
            }
            var r = new System.Random(unchecked(a.semente + i * 7349));
            int sorte = r.Next(100);
            var real = sorte < 40 ? TipoDeArma.Rifle : sorte < 75 ? TipoDeArma.Submetralhadora : TipoDeArma.Espingarda;
            var arma = SobreviventesDoMundo.ArmaDoCivil(real);
            int semente = r.Next(1, int.MaxValue);
            sob.Preparar(new IdentidadeDoSobrevivente
            {
                semente = semente, arma = arma, roupa = 0, grupo = (ushort)(a.origem.grupoBase + a.numero % 1000),
                papel = i == 0 ? PapelDoSobrevivente.Lider : PapelDoSobrevivente.Busca, indice = (byte)Mathf.Clamp(i, 0, 255), branca = Item.Nada,
            });
            sob.grupo = a.grupo;
            SobreviventesDoMundo.Encher(sob, arma);
            no.Spawn(true);
            if (sob.agente != null && sob.agente.isOnNavMesh) sob.agente.Warp(p);
            a.grupo.membros.Add(sob);
            if (i == 0)
            {
                a.lider = sob;
                a.sementeDoLider = semente;
            }
            return sob;
        }

        void ComecouEmCurso(InvasaoNaVista a, float agora)
        {
            a.etapa = Etapa.EmCurso;
            a.nasceuEm = agora;
            a.grupo.nascendo = 0;
            if (a.lider != null) a.liderMulher = a.lider.Mulher;
            ConstrucoesNoMundo.Instancia?.ComecarAContarAsPerdas();
            a.vidaNoComeco.Clear();
            RefugioDoMundo.Instancia?.VidaDasFichasNaBase(a.vidaNoComeco);
        }

        // a cada meio segundo: o aviso, o núcleo, quem lutou, quem fugiu ou sumiu, o fim
        void Olhar(InvasaoNaVista a, float agora)
        {
            var g = a.grupo;
            var refugio = RefugioDoMundo.Instancia;
            var doRefugio = refugio != null ? refugio.GrupoDoRefugio : null;
            // quem do refúgio está mirando lutou
            if (refugio != null)
                foreach (var kv in refugio.CorposDoRefugio)
                    if (kv.Value != null && kv.Value.IsSpawned && !kv.Value.Morto && kv.Value.Mirando) a.lutaram.Add(kv.Key);
            Sobrevivente primeiro = null;
            float maisPerto = float.MaxValue;
            for (int i = g.membros.Count - 1; i >= 0; i--)
            {
                var m = g.membros[i];
                if (m == null || m.Morto) continue;
                var p = m.transform.position;
                float dx = p.x - a.nucleo.x, dz = p.z - a.nucleo.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < maisPerto) { maisPerto = d; primeiro = m; }
                // no núcleo por 20 s: entraram
                if (d <= NoNucleo)
                {
                    if (!a.pertoDoNucleoDesde.TryGetValue(m, out float desde)) a.pertoDoNucleoDesde[m] = agora;
                    else if (!a.entraram && agora - desde >= TempoNoNucleo)
                    {
                        a.entraram = true;
                        Debug.Log("[Invasão] Eles chegaram ao núcleo (20 s a 8 m).");
                    }
                }
                else a.pertoDoNucleoDesde.Remove(m);
                // some sem ninguém vendo: longe do núcleo na fuga (7.9.3; o juntar: só na fuga e fora do carro, senão a turma
                // sentada na perua do D9b, a 120–150 m e fora da vista de propósito, sumia antes de a perua sair), no fim do
                // tempo; com a Pedreira fora de Hostil, quem não está brigando (quem briga termina a briga)
                bool some = a.recolhendo ? !(g.estado == EstadoDoGrupo.Combate && !g.Fugindo)
                                         : (d >= SomeLonge && g.Fugindo && !m.NoBanco) || a.etapa == Etapa.Acabando;
                if (some && Sobrevivente.NinguemVe(p + Vector3.up * 1.2f, 40f)) Despawnar(m);
            }
            if (g.Fugindo && !a.fugiram)
            {
                a.fugiram = true;
                Debug.Log("[Invasão] Eles estão fugindo (metade caiu).");
            }
            // o aviso: o primeiro a 60 m, ou um guarda do refúgio viu um deles
            if (!a.avisou && primeiro != null)
            {
                bool viram = doRefugio != null && doRefugio.inimigo is Sobrevivente visto && g.membros.Contains(visto);
                if (maisPerto <= RegrasDoLote2.AvisoA || viram) Avisar(a, primeiro, viram);
            }
            // o fim
            bool ninguem = g.Vivos == 0;
            if (a.etapa == Etapa.EmCurso && !ninguem && agora - a.nasceuEm >= RegrasDoLote2.DuracaoMaxima)
            {
                a.etapa = Etapa.Acabando;
                a.acabandoEm = agora;
                Debug.Log($"[Invasão] {RegrasDoLote2.DuracaoMaxima:0} s: quem sobrou some fora da vista.");
            }
            if (a.etapa == Etapa.Acabando && !a.recolhendo && !ninguem && agora - a.acabandoEm >= SomeDeQualquerJeito)
            {
                for (int i = g.membros.Count - 1; i >= 0; i--)
                    if (g.membros[i] != null && !g.membros[i].Morto) Despawnar(g.membros[i]);
                ninguem = true;
            }
            if (ninguem) Acabar(a, agora);
        }

        void Avisar(InvasaoNaVista a, Sobrevivente primeiro, bool viram)
        {
            a.avisou = true;
            var dir = primeiro.transform.position - a.nucleo;
            dir.y = 0f;
            string rumo = NomeDoRumo(dir);
            var guarda = GuardaMaisPerto(primeiro.transform.position);
            if (guarda != null) Legenda(string.Format(GritosDoGuarda[Random.Range(0, GritosDoGuarda.Length)], rumo));
            RefugioDoMundo.AvisarTodos(AvisoNaTela);
            bool acordou = false;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned || j.Vida == null || !j.Vida.Dormindo.Value) continue;
                var p = j.transform.position;
                float d = new Vector2(p.x - a.nucleo.x, p.z - a.nucleo.z).magnitude;
                if (d > RegrasDoLote2.PertoDoRefugio) continue;
                j.Vida.AcordarDoSono(true);
                acordou = true;
                Debug.Log($"[Invasão] Acordou {j.NomeNoMapa} (dormindo a {d:0} m).");
            }
            if (acordou && guarda != null)
            {
                _legendaDepois = GritoDoSono;
                _proximaLegenda = Time.time + 4f;
            }
            Debug.Log($"[Invasão] O aviso: {(viram ? "um guarda viu" : $"o primeiro a {RegrasDoLote2.AvisoA:0} m")}, rumo {rumo}"
                      + $"{(guarda != null ? "" : " (sem guarda perto: só a tela)")}.");
        }

        // o corpo do refúgio mais perto do ponto (o guarda primeiro), a ≤ 250 m
        static Sobrevivente GuardaMaisPerto(Vector3 ponto)
        {
            var r = RefugioDoMundo.Instancia;
            if (r == null) return null;
            Sobrevivente melhor = null;
            float menor = float.MaxValue;
            foreach (var kv in r.CorposDoRefugio)
            {
                var s = kv.Value;
                if (s == null || !s.IsSpawned || s.Morto) continue;
                float d = (s.transform.position - ponto).sqrMagnitude * (s.EhGuarda ? 0.25f : 1f);
                if (d < menor && (s.transform.position - ponto).sqrMagnitude <= RegrasDoLote2.PertoDoRefugio * RegrasDoLote2.PertoDoRefugio)
                {
                    menor = d;
                    melhor = s;
                }
            }
            return melhor;
        }

        static void Legenda(string texto)
        {
            var m = MundoDeLakewood.Instancia;
            if (m != null && m.IsSpawned) m.LegendaRpc("Guarda", texto, 4f);
        }

        // o fim: o relatório, a âncora sai, os corpos em 90 s, a próxima marcada
        void Acabar(InvasaoNaVista a, float agora)
        {
            _atual = null;
            NavMeshDoMundo.Soltar(this);
            var g = a.grupo;
            if (a.lider != null) a.liderMulher = a.lider.Mulher;
            int mortos = 0;
            bool liderMorto = false;
            foreach (var m in g.membros)
            {
                if (m == null || !m.Morto) continue;
                mortos++;
                if (m == a.lider) liderMorto = true;
            }
            var rel = new RelatorioDaInvasao
            {
                dia = (ushort)Mathf.Clamp(a.dia, 0, ushort.MaxValue), hora = (byte)Mathf.Clamp(a.hora, 0, 23), como = (byte)a.como,
                invasores = (byte)Mathf.Clamp(a.quantos, 0, 255), mortosDeles = (byte)Mathf.Clamp(mortos, 0, 255),
                fim = (byte)(a.entraram ? FimDaInvasao.Entraram : a.fugiram ? FimDaInvasao.Fugiram : FimDaInvasao.Aguentou),
                // (o nome do líder morto: a semente com o bit 0 = mulher, para o caderno montar o nome igual em toda máquina)
                semente = liderMorto ? (a.sementeDoLider & ~1) | (a.liderMulher ? 1 : 0) : 0,
            };
            if (liderMorto && rel.semente == 0) rel.semente = 2;
            OsDoRefugio(a, ref rel);
            var c = ConstrucoesNoMundo.Instancia;
            if (c != null)
            {
                c.PararDeContarAsPerdas(out float perdido, out bool portao);
                rel.muroPerdido = (byte)Mathf.Clamp(Mathf.RoundToInt(perdido * 100f), 0, 100);
                rel.eraPortao = (byte)(portao ? 1 : 0);
            }
            _paraRecolher.Add((g, agora + CorposSaemEm));
            Debug.Log($"[Invasão] Acabou: {(FimDaInvasao)rel.fim}, {mortos} mortos deles, {(rel.eraPortao != 0 ? "portão" : "muro")} {100 - rel.muroPerdido}%"
                      + $"{(rel.ferido1 != 0 ? $", feridos {rel.ferido1}{(rel.ferido2 != 0 ? $" e {rel.ferido2}" : "")}" : "")}{(rel.morto != 0 ? $", morreu {rel.morto}" : "")}"
                      + $"{(rel.heroi != 0 ? $", herói {rel.heroi}" : "")}.");
            Entregar(rel);
            MarcarAProxima(a.dia);
        }

        // os feridos, o morto e o herói, pelas fichas (a vida do começo × a de agora)
        void OsDoRefugio(InvasaoNaVista a, ref RelatorioDaInvasao rel)
        {
            var r = RefugioDoMundo.Instancia;
            if (r == null) return;
            _vidaAgora.Clear();
            r.VidaDasFichasNaBase(_vidaAgora);
            ushort f1 = 0, f2 = 0, morto = 0;
            int p1 = 0, p2 = 0;
            foreach (var kv in a.vidaNoComeco)
            {
                if (r.FichaMorta(kv.Key))
                {
                    if (morto == 0) morto = kv.Key;
                    continue;
                }
                if (!_vidaAgora.TryGetValue(kv.Key, out int agora)) continue;
                int perdeu = kv.Value - agora;
                if (perdeu <= 0) continue;
                if (perdeu > p1) { f2 = f1; p2 = p1; f1 = kv.Key; p1 = perdeu; }
                else if (perdeu > p2) { f2 = kv.Key; p2 = perdeu; }
            }
            rel.ferido1 = f1;
            rel.ferido2 = f2;
            rel.morto = morto;
            // o herói: um guarda vivo que lutou (sem guarda, qualquer um que lutou)
            var guardas = new List<ushort>();
            var outros = new List<ushort>();
            foreach (var id in a.lutaram)
            {
                if (r.FichaMorta(id)) continue;
                bool guarda = r.CorposDoRefugio.TryGetValue(id, out var corpo) && corpo != null && corpo.EhGuarda;
                (guarda ? guardas : outros).Add(id);
            }
            var lista = guardas.Count > 0 ? guardas : outros;
            if (lista.Count > 0) rel.heroi = lista[Random.Range(0, lista.Count)];
        }

        /// <summary>Só no anfitrião: o relatório entra na lista (o D0) e o gancho do lote 3 ouve.</summary>
        internal void Entregar(in RelatorioDaInvasao rel)
        {
            SobreviventesDoMundo.Instancia?.NovoRelatorio(rel);
            try { GanchosDoLote2.AoAcabarAInvasao?.Invoke(rel); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // ------------------------------------------------------------------ o papel (o RefugioDoMundo pega e devolve)

        /// <summary>
        /// Só no anfitrião (o RefugioDoMundo, na virada da hora): pega a invasão no papel pendente (a força, o rumo e o número).
        /// Falso: nenhuma (ou sem núcleo: ela espera).
        /// </summary>
        internal bool PegarOPapel(out int forca, out Vector3 rumo, out int dia)
        {
            forca = 0;
            rumo = Vector3.right;
            dia = _diaDoPapel;
            if (!_papelPendente) return false;
            _papelPendente = false;
            forca = Mathf.Clamp(_forcaDoPapel, 1, RegrasDoLote2.ForcaMaxima);
            if (ConstrucoesNoMundo.NucleoDoRefugio(out var n)) rumo = RumoDe(n.pos, OrigemDaPedreira().rumo);
            return true;
        }

        /// <summary>Só no anfitrião (o RefugioDoMundo): a do papel acabou; o relatório entra e a próxima é marcada.</summary>
        internal void AcabouNoPapel(in RelatorioDaInvasao rel, int dia)
        {
            Entregar(rel);
            MarcarAProxima(dia);
        }

        // ------------------------------------------------------------------ o D9b (a perua)
        // (o juntar do lote 2: o adiamento pelos olheiros mortos é do D9b, que mexe no _diaDaInvasao direto e põe o relatório
        // Adiada pelo NovoRelatorio, sem o AoAcabarAInvasao: a invasão não acabou; o Adiar que estava aqui saiu)

        /// <summary>
        /// Metade das invasões na vista vem de perua (o sorteio pela semente da partida e o número; 14.1). O único sorteio: o D9b
        /// (o PlanejarAPerua) e a linha do F1 108 usam este.
        /// </summary>
        internal static bool SorteioDaPerua(int numero) => (unchecked((uint)(SementeDaPartida * 2654435761u) ^ (uint)numero * 40503u) & 1u) == 0u;

        // ------------------------------------------------------------------ o fim da partida, o estado da pedreira, o save

        void AoComecarAPartida()
        {
            var s = SobreviventesDoMundo.Instancia;
            bool naRede = s != null && s.IsSpawned && s.IsServer;
            Zerar(naRede, "a partida começou");
        }

        void Parar(string porque) => Zerar(false, porque);

        // tudo do começo; na rede, os invasores e os rivais de teste saem
        void Zerar(bool naRede, string porque)
        {
            if (naRede) TirarTodos();
            else
            {
                _atual = null;
                _deTeste.Clear();
                _paraRecolher.Clear();
            }
            NavMeshDoMundo.Soltar(this);
            ConstrucoesNoMundo.Instancia?.PararDeContarAsPerdas(out _, out _);
            _diaDaInvasao = -1;
            _numero = 0;
            _papelPendente = false;
            _horaForcada = -1f;
            _legendaDepois = null;
            _ultimoMotivo = null;
            _proximoRitmo = 0f;
            _proximoGrupo = 0f;
            RecolherOD9b();
            Debug.Log($"[Invasão] O gerente voltou ao começo ({porque}).");
        }

        // o que veio do save (no primeiro quadro com a Parte C ligada)
        void AoRestaurar(int diaDaInvasao, int guardasMortos, int diaDosGuardas)
        {
            _diaDaInvasao = diaDaInvasao;
            int n = 0;
            foreach (var r in SobreviventesDoMundo.Relatorios) if (r.Fim != FimDaInvasao.Adiada) n++;
            _numero = n;
            Debug.Log(diaDaInvasao >= 0 ? $"[Invasão] Do save: a próxima no dia {diaDaInvasao} ({n} já contadas)." : "[Invasão] Do save: nenhuma marcada.");
        }

        // a Pedreira fora de Hostil: param as invasões; quem não está brigando some fora da vista
        void AoMudarOEstado(int lugar, EstadoDoLugar antes, EstadoDoLugar depois)
        {
            if (lugar != SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira)) return;
            if (depois == EstadoDoLugar.Hostil) return;
            _papelPendente = false;
            _horaForcada = -1f;
            if (_atual != null)
            {
                _atual.recolhendo = true;
                _atual.etapa = _atual.etapa < Etapa.EmCurso ? _atual.etapa : Etapa.Acabando;
                _atual.acabandoEm = Time.time;
                if (_atual.etapa < Etapa.EmCurso)
                {
                    // (ainda não nasceu ninguém: só sai)
                    TirarOsDaInvasao(_atual);
                    NavMeshDoMundo.Soltar(this);
                    _atual = null;
                }
            }
            // (o juntar: os olheiros e a perua do D9b saem sozinhos, fora da vista, pelas regras dele: aqui não se recolhe)
            Debug.Log($"[Invasão] A Pedreira ficou {depois}: as invasões param.");
        }

        // ------------------------------------------------------------------ tirar (o F1, o fim da partida)

        static void Despawnar(Sobrevivente s)
        {
            if (s == null) return;
            var no = s.NetworkObject;
            if (no != null && no.IsSpawned) no.Despawn(true);
        }

        void Recolher(GrupoDeSobreviventes g)
        {
            if (g == null) return;
            _paraTirar.Clear();
            _paraTirar.AddRange(g.membros);
            foreach (var s in _paraTirar) Despawnar(s);
            _paraTirar.Clear();
            g.membros.Clear();
        }

        void TirarOsDaInvasao(InvasaoNaVista a)
        {
            if (a == null) return;
            Recolher(a.grupo);
        }

        /// <summary>
        /// Só no anfitrião (a ação 105 e o fim da partida): os invasores, os rivais de teste, os corpos, a perua e os olheiros do
        /// D9b (a 146) saem. Quantos saíram (sem os do D9b).
        /// </summary>
        internal int TirarTodos()
        {
            int n = 0;
            RecolherOD9b();
            if (_atual != null)
            {
                foreach (var m in _atual.grupo.membros) if (m != null && !m.Morto) n++;
                TirarOsDaInvasao(_atual);
                _atual = null;
                NavMeshDoMundo.Soltar(this);
                ConstrucoesNoMundo.Instancia?.PararDeContarAsPerdas(out _, out _);
            }
            foreach (var g in _deTeste)
            {
                n += g.Vivos;
                Recolher(g);
            }
            _deTeste.Clear();
            foreach (var (g, _) in _paraRecolher) Recolher(g);
            _paraRecolher.Clear();
            return n;
        }

        // ------------------------------------------------------------------ o F1 (MenuDoDesenvolvedor.Lugares.D6b.cs)

        /// <summary>F1 100: uma invasão na vista agora, a pé (n &gt; 0: quantos), ignorando o dia e a hora.</summary>
        internal string InvasaoDoF1(int n)
        {
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out _)) return "Sem núcleo do refúgio.";
            // (16/12/2026, o conserto do Play, TD1-4) com a pedreira fora de Hostil (conquistada), nenhuma invasão sai, nem pelo F1
            int pedreira = SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira);
            if (RegrasDaParteC.Ligada && pedreira >= 0 && SobreviventesDoMundo.EstadoDe(pedreira) != EstadoDoLugar.Hostil)
                return $"Nenhuma invasão: a Pedreira está {SobreviventesDoMundo.EstadoDe(pedreira)}.";
            string porque = ComecarNaVista(OrigemDaPedreira(), ComoFoiAInvasao.APe, n > 0 ? Mathf.Clamp(n, 1, 12) : Forca(), RegrasDaParteB.Hoje, true);
            return porque ?? $"A invasão começou: a âncora primeiro, {_atual.quantos} homens, rumo {NomeDoRumo(_atual.rumo)}.";
        }

        /// <summary>F1 103: 4 rivais (o grupo 9999, invasao 999) a 40 m do jogador, do lado da pedreira.</summary>
        internal string RivaisDoF1(JogadorRede quem)
        {
            var s = SobreviventesDoMundo.Instancia;
            if (quem == null || s == null || s.prefab == null) return "Sem o jogador ou sem o mundo dos sobreviventes.";
            var rumo = RumoDe(quem.transform.position, OrigemDaPedreira().rumo);
            var lugar = quem.transform.position + rumo * 40f;
            if (!NavMesh.SamplePosition(lugar, out var hit, 8f, NavMesh.AllAreas)) return "Sem NavMesh a 40 m do lado da pedreira.";
            lugar = hit.position;
            var g = new GrupoDeSobreviventes { cidade = -1, quantos = 4 };
            g.invasao = 999;   // (o D6a: o lado Rival)
            var a = new InvasaoNaVista { numero = 999, grupo = g, origem = new OrigemDaInvasao { grupoBase = 9000 }, semente = Random.Range(1, int.MaxValue) };
            for (int i = 0; i < 4; i++)
            {
                var p = lugar + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.right * 1.5f;
                if (NavMesh.SamplePosition(p, out var h2, 2f, NavMesh.AllAreas)) p = h2.position;
                var olhar = quem.transform.position - p;
                olhar.y = 0f;
                NovoInvasor(a, i, p, Quaternion.LookRotation(olhar.sqrMagnitude > 0.01f ? olhar : Vector3.forward));
            }
            if (g.membros.Count == 0) return "Os rivais não nasceram.";
            _deTeste.Add(g);
            Debug.Log($"[Invasão] F1: {g.membros.Count} rivais (grupo 9999) a 40 m de {quem.NomeNoMapa}, do lado da pedreira ({lugar:F0}).");
            return $"{g.membros.Count} rivais a 40 m, do lado da pedreira.";
        }

        /// <summary>F1 108: o ritmo (o dia, a força e como viria); com n &gt; 0, marca para daqui a n horas.</summary>
        internal string RitmoDoF1(int n)
        {
            if (n > 0)
            {
                _horaForcada = RegrasDaParteB.HorasAgora + n;
                _diaDaInvasao = Mathf.FloorToInt(_horaForcada / 24f);
                _proximoRitmo = 0f;
            }
            bool nucleo = ConstrucoesNoMundo.NucleoDoRefugio(out var c);
            string como = !nucleo ? "sem núcleo" : JogadorMaisPerto(c.pos) > RegrasDoLote2.PertoDoRefugio ? "papel"
                : SorteioDaPerua(_numero + 1) ? "carro (se o D9b achar a rota)" : "a pé";
            string quando = _horaForcada >= 0f ? $"forçada para a hora {_horaForcada:0} (dia {Mathf.FloorToInt(_horaForcada / 24f)}, {Mathf.FloorToInt(_horaForcada % 24f)}h)"
                : _diaDaInvasao >= 0 ? $"dia {_diaDaInvasao}, {RegrasDoLote2.HoraDeComecar}h–{RegrasDoLote2.HoraDeAcabar}h" : "nenhuma marcada";
            string texto = $"Invasão: {quando}; força {Forca()}; agora seria {como}{(_atual != null ? $"; a {_atual.numero}ª em curso ({_atual.etapa})" : "")}"
                           + $"{(_papelPendente ? "; uma no papel esperando a hora" : "")}{(_ultimoMotivo is string m && m.Length > 0 ? $"; parado: {m}" : "")}.";
            Debug.Log($"[Invasão] F1 108: {texto}");
            return texto;
        }

        /// <summary>F1 109: zera o dia marcado (−1).</summary>
        internal string ZerarORitmo()
        {
            _diaDaInvasao = -1;
            _horaForcada = -1f;
            _papelPendente = false;
            Debug.Log("[Invasão] F1 109: o dia marcado voltou a −1.");
            return "O dia da invasão voltou a −1 (sorteia de novo com o núcleo).";
        }

        /// <summary>A linha do F1.</summary>
        internal string Resumo()
        {
            string atual = _atual == null ? "nenhuma na vista"
                : $"a {_atual.numero}ª {_atual.etapa}, {_atual.grupo.Vivos}/{_atual.quantos} vivos{(_atual.avisou ? ", avisada" : "")}{(_atual.entraram ? ", no núcleo" : "")}";
            return $"Invasões: próxima {(_diaDaInvasao >= 0 ? $"dia {_diaDaInvasao}" : "−1")}, força {Forca()}, {atual}{(_papelPendente ? ", papel pendente" : "")}"
                   + $"{(_deTeste.Count > 0 ? $", {_deTeste.Count} grupo(s) de teste" : "")}; {SobreviventesDoMundo.Relatorios.Count} relatório(s)";
        }

        // ------------------------------------------------------------------ os ganchos do D9b (a perua e os olheiros)

        // (o juntar do lote 2: o D9b tem a rotina própria, ligada pelo AoComecarAPartida, que olha quem nasce num grupo de
        // invasão e o senta na perua; os ganchos PensarAPerua, RecolherAPerua e PensarNoD9b que estavam aqui saíram, sem dono)

        /// <summary>
        /// D9b (InvasoesDoMundo.Carro.cs): a âncora de uma invasão pedida "de carro" (o <see cref="Invadir"/>) está pronta. O D9b
        /// pede a perua obrigatória para a turma que vai nascer e deixa veio = false (ela nasce a pé e a rotina dele a senta na
        /// perua); se um dia ele puser a turma sozinho, diz veio = true e a invasão segue em curso. Sem o D9b, ela vem a pé.
        /// </summary>
        partial void TentarAPerua(InvasaoNaVista a, ref bool veio);
        /// <summary>D9b: tudo do D9b sai já (o começo da partida, o anfitrião saiu da rede, a ação 105): a perua e os olheiros.</summary>
        partial void RecolherOD9b();
    }
}
