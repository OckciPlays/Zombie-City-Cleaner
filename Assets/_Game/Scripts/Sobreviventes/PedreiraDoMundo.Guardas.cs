using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D9a, o projeto 13.3 e 13.5) O corpo do gerente da pedreira de Crowley (a casca é do D0).
    /// Nas duas máquinas, local: o farol preto (a fumaça preta de dia, o feixe de noite) e os 2 holofotes de perto, que varrem
    /// o chão em volta do muro de noite. Só no anfitrião, a cada 1 s: os 8 guardas do clã (4 nas torres, 2 no portão, 2 no
    /// pátio; aparecem com alguém a 320 m e saem com todos a mais de 400 m), os mortos (um bit por posto; voltam 3 dias depois
    /// do primeiro) e o alto-falante: o aviso pela distância ao contorno, o tiro pela distância ao muro (e na hora, dentro do
    /// contorno), o fogo segurado de novo com todos longe.
    /// </summary>
    public partial class PedreiraDoMundo
    {
        public static PedreiraDoMundo Instancia { get; private set; }

        /// <summary>O holofote de perto: o alcance (m), a abertura (°), a força, a varredura (±°), a velocidade (°/s) e o quanto aponta para baixo (°).</summary>
        public const float AlcanceDoHolofote = 60f, AberturaDoHolofote = 35f, ForcaDoHolofote = 40f, VarreduraDoHolofote = 50f, GiroDoHolofote = 12f, InclinacaoDoHolofote = 18f;
        /// <summary>A ação 142 do F1: o fogo segurado por este tempo (s), com as regras do aviso suspensas.</summary>
        public const float FogoSeguradoNoTeste = 30f;
        /// <summary>O alto-falante (a legenda): quem fala, o aviso e o tiro.</summary>
        public const string QuemFala = "Alto-falante", TextoDoAviso = "Volta por onde veio. É o único aviso.", TextoDoTiro = "Avisamos.";
        /// <summary>O nome dos guardas (o "Sobrevivente.nome").</summary>
        public const string NomeDoGuarda = "Guarda do clã";
        /// <summary>Os postos: 0–3 nas torres (a ordem do KitDaPedreira.Torres), 4–5 no portão, 6–7 no pátio.</summary>
        public const int PostosNasTorres = 4;
        /// <summary>Os postos no chão (no quadro do lugar), a ronda de cada um e para onde olham (u, v).</summary>
        public static readonly Vector2[] PostosNoChao = { new Vector2(-63.5f, 84f), new Vector2(-58.5f, 84f), new Vector2(-12f, -51f), new Vector2(13f, -51f) };
        public static readonly Vector2[] RondasNoChao = { new Vector2(-67f, 84f), new Vector2(-55f, 84f), new Vector2(-12f, -45f), new Vector2(13f, -57f) };
        public static readonly Vector2[] OlharNoChao = { new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f) };
        /// <summary>O contorno (o retângulo dos muros e do alambrado) no quadro do lugar: u de −69 a 61, v de −89 a 89.</summary>
        public static readonly Rect Contorno = Rect.MinMaxRect(KitDaPedreira.MuroSul, KitDaPedreira.MuroLeste, KitDaPedreira.AlambradoNorte, KitDaPedreira.MuroOeste);

        static readonly List<Sobrevivente> _semGuardas = new List<Sobrevivente>();

        int _lugar = -1;
        GrupoDeSobreviventes _grupo;
        readonly Sobrevivente[] _guardas = new Sobrevivente[RegrasDoLote2.GuardasDaPedreira];
        readonly bool[] _naFila = new bool[RegrasDoLote2.GuardasDaPedreira];
        readonly List<int> _fila = new List<int>();
        readonly List<Sobrevivente> _vivos = new List<Sobrevivente>();
        int _guardasMortos, _diaDosGuardas = -1, _geracao;
        float _proximaConferencia, _proximoPensar, _ultimoAviso = -999f, _suspensoAte, _proximoFarol;
        readonly Dictionary<ulong, float> _avisadoEm = new Dictionary<ulong, float>();
        int _holofotesAcesos = -1;

        static bool Servidor => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.IsServer;

        /// <summary>Os guardas vivos agora (no anfitrião; vazio no cliente).</summary>
        public static IReadOnlyList<Sobrevivente> Guardas => Instancia != null ? Instancia._vivos : _semGuardas;

        /// <summary>No anfitrião: os guardas saem (os mortos continuam mortos; voltam com alguém perto, se a pedreira ainda for hostil).</summary>
        public static void Recolher()
        {
            if (Instancia != null) Instancia.RecolherOsGuardas("pedido de fora");
        }

        /// <summary>
        /// (16/12/2026, o conserto do Play, TD1-3) Os guardas que contam no teto do clã (os guardas + os moradores ≤ 14): com a pedreira
        /// hostil, os vivos que ainda vão aparecer também (os das torres esperam a torre montada; com o jogador longe, os moradores
        /// enchiam o teto antes, e os guardas chegavam por cima: 15 e 16 de 14); fora dela, só os que estão na cena.
        /// </summary>
        public static int GuardasNoTeto
        {
            get
            {
                var i = Instancia;
                if (i == null) return 0;
                if (!i.Hostil(out _)) return i._vivos.Count;
                // (16/12/2026, o conserto do Play, rodada 2: o T198) com o grupo fora e o dia do reforço chegado, os mortos já
                // contam como os outros que vão aparecer (a próxima conferência os troca; antes, as casas enchiam nesse meio segundo)
                bool reforco = i._grupo == null && i._diaDosGuardas >= 0 && CicloDoDia.Dia >= i._diaDosGuardas;
                return Mathf.Max(i._vivos.Count, RegrasDoLote2.GuardasDaPedreira - (reforco ? 0 : Bits(i._guardasMortos)));
            }
        }

        /// <summary>Os bits dos postos mortos e o dia em que voltam (−1: nenhum); o F1 e o save.</summary>
        public int GuardasMortos => _guardasMortos;
        public int DiaDosGuardas => _diaDosGuardas;
        /// <summary>O fogo do grupo está segurado agora (sem grupo: falso).</summary>
        public bool FogoSegurado => _grupo != null && Time.time < _grupo.segurarFogoAte;

        // (12/12/2026, a revisão R2) o Play sem recarregar o domínio (EnterPlayModeOptions 3): a instância da partida de antes sai
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAInstancia() => Instancia = null;

        void Awake() => Instancia = this;

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        void OnEnable()
        {
            GanchosDoLote2.GuardasDaPedreira = ParaOSave;
            GanchosDoLote2.AoRestaurar -= AoRestaurar;
            GanchosDoLote2.AoRestaurar += AoRestaurar;
            GanchosDaParteC.AoMudarOEstado -= AoMudarOEstado;
            GanchosDaParteC.AoMudarOEstado += AoMudarOEstado;
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartida;
            GanchosDaParteC.AoComecarAPartida += AoComecarAPartida;
        }

        void OnDisable()
        {
            if (GanchosDoLote2.GuardasDaPedreira != null && ReferenceEquals(GanchosDoLote2.GuardasDaPedreira.Target, this)) GanchosDoLote2.GuardasDaPedreira = null;
            GanchosDoLote2.AoRestaurar -= AoRestaurar;
            GanchosDaParteC.AoMudarOEstado -= AoMudarOEstado;
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartida;
        }

        (int guardasMortos, int diaDosGuardas) ParaOSave() => (_guardasMortos, _diaDosGuardas);

        // (só no anfitrião, no primeiro quadro com a Parte C ligada) o que veio do save
        void AoRestaurar(int diaDaInvasao, int guardasMortos, int diaDosGuardas)
        {
            _guardasMortos = guardasMortos & ((1 << RegrasDoLote2.GuardasDaPedreira) - 1);
            _diaDosGuardas = _guardasMortos != 0 ? diaDosGuardas : -1;
            Debug.Log($"[Pedreira] Do save: {Bits(_guardasMortos)} guarda(s) morto(s){(_diaDosGuardas >= 0 ? $", voltam no dia {_diaDosGuardas}" : "")}.");
        }

        // o estado de partida volta ao começo (as duas máquinas; a cena do Lakewood não recarrega entre as partidas)
        void AoComecarAPartida()
        {
            _lugar = -1;
            _grupo = null;
            for (int i = 0; i < _guardas.Length; i++)
            {
                _guardas[i] = null;
                _naFila[i] = false;
            }
            _fila.Clear();
            _vivos.Clear();
            _guardasMortos = 0;
            _diaDosGuardas = -1;
            _geracao = 0;
            _proximaConferencia = _proximoPensar = _proximoFarol = 0f;
            _ultimoAviso = -999f;
            _suspensoAte = 0f;
            _avisadoEm.Clear();
            _holofotesAcesos = -1;
            ZerarAArenaDaPartida();   // (15/12/2026, a Parte C, lote 3: o F12; PedreiraDoMundo.Arena.cs)
        }

        // (no anfitrião) a pedreira deixou de ser hostil: os guardas saem (o farol apaga no próximo segundo, nas duas máquinas)
        void AoMudarOEstado(int lugar, EstadoDoLugar antes, EstadoDoLugar depois)
        {
            if (lugar != IndiceDaPedreira() || depois == EstadoDoLugar.Hostil) return;
            RecolherOsGuardas($"a pedreira ficou {depois}");
            _proximoFarol = 0f;
        }

        void Update()
        {
            float agora = Time.time;
            Holofotes();
            if (agora >= _proximoFarol)
            {
                _proximoFarol = agora + 1f;
                Farol();
            }
            try { ArenaNoQuadro(agora); }   // (15/12/2026, a Parte C, lote 3: o F12, a arena; PedreiraDoMundo.Arena.cs)
            catch (System.Exception e) { Debug.LogException(e); }
            if (!Servidor) return;
            if (_fila.Count > 0)
            {
                int i = _fila[0];
                _fila.RemoveAt(0);
                _naFila[i] = false;
                if (_grupo != null)
                {
                    _grupo.nascendo = Mathf.Max(0, _grupo.nascendo - 1);
                    try { Criar(i); }
                    catch (System.Exception e) { Debug.LogException(e); }
                }
            }
            if (_grupo != null && agora >= _proximoPensar)
            {
                _proximoPensar = agora + 0.2f;
                _grupo.Pensar();
            }
            if (agora < _proximaConferencia) return;
            _proximaConferencia = agora + 1f;
            try { Conferir(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // ------------------------------------------------------------------ o lugar

        int IndiceDaPedreira()
        {
            if (_lugar >= 0) return _lugar;
            _lugar = SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira);
            return _lugar;
        }

        static LugarDaParteC LugarDe(int indice)
        {
            var lw = LakewoodNaCena.Instancia;
            var lugares = lw != null && lw.ChaoNoMapa != null ? lw.ChaoNoMapa.Lugares : null;
            return lugares != null && indice >= 0 && indice < lugares.Count ? lugares[indice] : null;
        }

        /// <summary>A pedreira (o lugar do registro) e o estado dela; falso sem ela.</summary>
        public bool Pedreira(out LugarDaParteC l, out EstadoDoLugar estado)
        {
            int i = IndiceDaPedreira();
            l = LugarDe(i);
            estado = i >= 0 ? SobreviventesDoMundo.EstadoDe(i) : EstadoDoLugar.Fechado;
            return l != null && l.Ativo;
        }

        bool Hostil(out LugarDaParteC l) => Pedreira(out l, out var estado) && RegrasDaParteC.Ligada && estado == EstadoDoLugar.Hostil;

        // um ponto (u, v) do quadro do lugar no mundo, no chão (mais a altura dada)
        static Vector3 NoMundo(LugarDaParteC l, Vector2 uv, float acima = 0f)
        {
            var q = l.DoPar(uv);
            var lw = LakewoodNaCena.Instancia;
            float h = lw != null && lw.ChaoNoMapa != null ? lw.ChaoNoMapa.Altura(q.x, q.y) : 0f;
            return OrigemDeLakewood.NoMundo(new Vector3(q.x, h + acima, q.y));
        }

        /// <summary>Um ponto do mundo no quadro do lugar (u, v).</summary>
        public static Vector2 NoPar(LugarDaParteC l, Vector3 mundo) => l.NoPar(OrigemDeLakewood.NoMapa(new Vector2(mundo.x, mundo.z)));

        /// <summary>A distância (m) de um ponto (u, v) ao contorno: 0 dentro.</summary>
        public static float DoContorno(Vector2 uv)
        {
            float du = Mathf.Max(Contorno.xMin - uv.x, 0f, uv.x - Contorno.xMax);
            float dv = Mathf.Max(Contorno.yMin - uv.y, 0f, uv.y - Contorno.yMax);
            return Mathf.Sqrt(du * du + dv * dv);
        }

        /// <summary>A distância (m) de um ponto (u, v) ao muro de T-wall (o sul, o oeste e o leste; o alambrado do norte não conta).</summary>
        public static float DoMuro(Vector2 uv)
        {
            float s = DistanciaAoTrecho(uv, new Vector2(KitDaPedreira.MuroSul, KitDaPedreira.MuroLeste), new Vector2(KitDaPedreira.MuroSul, KitDaPedreira.MuroOeste));
            float o = DistanciaAoTrecho(uv, new Vector2(KitDaPedreira.MuroSul, KitDaPedreira.MuroOeste), new Vector2(KitDaPedreira.AlambradoNorte, KitDaPedreira.MuroOeste));
            float le = DistanciaAoTrecho(uv, new Vector2(KitDaPedreira.MuroSul, KitDaPedreira.MuroLeste), new Vector2(KitDaPedreira.AlambradoNorte, KitDaPedreira.MuroLeste));
            return Mathf.Min(s, Mathf.Min(o, le));
        }

        static float DistanciaAoTrecho(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude));
            return Vector2.Distance(p, a + d * t);
        }

        // ------------------------------------------------------------------ o farol e os holofotes (as duas máquinas)

        void Farol()
        {
            var lnc = LugaresNaCena.Instancia;
            var farol = lnc != null ? lnc.Farol : null;
            if (farol == null) return;
            int i = IndiceDaPedreira();
            if (i < 0) return;
            if (Hostil(out var l))
            {
                if (!farol.Querido(i) && LugaresNaCena.FarolDaPedreira(l, out var ponto)) farol.Querer(l, ponto, EstiloDoFarol.Preto);
            }
            else if (farol.Querido(i)) farol.Largar(i);
        }

        // de noite, com a pedreira hostil, os holofotes das torres montadas acendem e varrem ±50° em volta do giro de base
        void Holofotes()
        {
            var lista = LugaresNaCena.HolofotesDaPedreira;
            if (lista.Count == 0)
            {
                if (_holofotesAcesos > 0) _holofotesAcesos = 0;
                return;
            }
            bool acesos = RegrasDaParteB.Escuro && HolofotesDasTorres && Hostil(out _);   // (15/12/2026, o F12: apagam na chamada e na luta)
            int n = 0;
            for (int k = lista.Count - 1; k >= 0; k--)
            {
                var (luz, giroDeBase) = lista[k];
                if (luz == null)
                {
                    lista.RemoveAt(k);
                    continue;
                }
                if (luz.enabled != acesos) luz.enabled = acesos;
                if (!acesos) continue;
                n++;
                float varre = Mathf.PingPong(Time.time * GiroDoHolofote + k * 37f, 2f * VarreduraDoHolofote) - VarreduraDoHolofote;
                luz.transform.rotation = Quaternion.Euler(InclinacaoDoHolofote, giroDeBase + varre, 0f);
            }
            if (n != _holofotesAcesos)
            {
                if (n > 0) Debug.Log($"[Holofote] Aceso (noite, {n} luz(es) de perto).");
                else if (_holofotesAcesos > 0) Debug.Log("[Holofote] Apagado.");
                _holofotesAcesos = n;
            }
        }

        // ------------------------------------------------------------------ os guardas (no anfitrião)

        void Conferir()
        {
            bool hostil = Hostil(out var l);
            if (l == null) return;
            // (12/12/2026, a revisão R2) quem morreu agora conta antes de o grupo sair (antes, o recolher do mesmo segundo tirava o
            // corpo sem marcar o bit, e o guarda voltava vivo)
            if (_grupo != null) ContarOsMortos();
            // (12/12/2026, a revisão R2) o save do lote 2 ainda não entrou (o AoRestaurar): nada nasce nem volta, senão um guarda
            // morto no save podia nascer no quadro antes dele (um save feito perto da pedreira)
            var sdm = SobreviventesDoMundo.Instancia;
            bool salvoAplicado = sdm != null && sdm.Lote2Aplicado;
            // o reforço: no dia marcado, com o grupo fora (ninguém perto), os mortos voltam a ser outros
            if (salvoAplicado && _grupo == null && _guardasMortos != 0 && _diaDosGuardas >= 0 && CicloDoDia.Dia >= _diaDosGuardas)
            {
                Debug.Log($"[Pedreira] Os {Bits(_guardasMortos)} guarda(s) morto(s) foram substituídos (o dia {_diaDosGuardas}).");
                _guardasMortos = 0;
                _diaDosGuardas = -1;
                _geracao++;
            }
            float perto = GrupoDeSobreviventes.PertoDeUmJogador(NoMundo(l, Vector2.zero));
            if (_grupo == null && hostil && salvoAplicado && perto <= RegrasDoLote2.PedreiraAparece) Povoar(l);
            else if (_grupo != null && (!hostil || perto > RegrasDoLote2.PedreiraSai))
                RecolherOsGuardas(!hostil ? "a pedreira não está hostil (ou a Parte C desligou)" : $"ninguém a {RegrasDoLote2.PedreiraSai:0} m");
            if (_grupo == null) return;
            // os que faltam: os das torres só com a torre montada (a torre que sai leva o vigia junto, vivo)
            for (int i = 0; i < _guardas.Length; i++)
            {
                if ((_guardasMortos & (1 << i)) != 0 || _naFila[i]) continue;
                bool podeEstar = i >= PostosNasTorres || TorreMontada(l, i);
                if (_guardas[i] != null && !podeEstar)
                {
                    Tirar(_guardas[i]);
                    _vivos.Remove(_guardas[i]);
                    _guardas[i] = null;
                    continue;
                }
                if (_guardas[i] == null && podeEstar)
                {
                    _naFila[i] = true;
                    _fila.Add(i);
                    _grupo.nascendo++;
                }
            }
            if (_grupo.membros.Count > 0 || _vivos.Count > 0) AltoFalante(l);
        }

        // os mortos (o bit do posto; o primeiro marca a volta) e a lista dos vivos; quem saiu da rede deixa o posto vazio
        void ContarOsMortos()
        {
            _vivos.Clear();
            for (int i = 0; i < _guardas.Length; i++)
            {
                var s = _guardas[i];
                if (s == null) continue;
                if (!s.IsSpawned)
                {
                    _guardas[i] = null;
                    continue;
                }
                if (s.Morto)
                {
                    _guardas[i] = null;
                    _guardasMortos |= 1 << i;
                    if (_diaDosGuardas < 0) _diaDosGuardas = CicloDoDia.Dia + RegrasDoLote2.ReforcoDaPedreira;
                    Debug.Log($"[Pedreira] Morreu o guarda do posto {i} ({NomeDoPosto(i)}); {Bits(_guardasMortos)} morto(s), voltam no dia {_diaDosGuardas}.");
                    continue;
                }
                _vivos.Add(s);
            }
        }

        void Povoar(LugarDaParteC l)
        {
            _grupo = new GrupoDeSobreviventes
            {
                cidade = -1, quantos = RegrasDoLote2.GuardasDaPedreira, lugar = IndiceDaPedreira(),
                segurarFogoAte = float.MaxValue,   // (a suspensão da ação 142 é o _suspensoAte, no AltoFalante)
            };
            _avisadoEm.Clear();
            int vivos = RegrasDoLote2.GuardasDaPedreira - Bits(_guardasMortos);
            Debug.Log($"[Pedreira] {vivos} guardas vão aparecer ({Bits(_guardasMortos)} mortos); os das torres, com a torre montada.");
        }

        void RecolherOsGuardas(string porque)
        {
            if (!Servidor || _grupo == null) return;
            ContarOsMortos();   // (12/12/2026, a revisão R2: quem morreu e ainda não foi contado fica morto depois)
            var g = _grupo;
            _fila.Clear();
            for (int i = 0; i < _naFila.Length; i++) _naFila[i] = false;
            g.nascendo = 0;
            foreach (var m in g.membros.ToArray()) Tirar(m);
            g.membros.Clear();
            for (int i = 0; i < _guardas.Length; i++) _guardas[i] = null;
            _vivos.Clear();
            _grupo = null;
            Debug.Log($"[Pedreira] Os guardas saíram ({porque}).");
        }

        static void Tirar(Sobrevivente m)
        {
            if (m == null) return;
            var no = m.GetComponent<NetworkObject>();
            if (no != null && no.IsSpawned) no.Despawn(true);
        }

        static string NomeDoPosto(int i) => i < PostosNasTorres ? KitDaPedreira.Torres[i].nome : i < PostosNasTorres + 2 ? "o portão" : "o pátio";

        static int Bits(int m)
        {
            int n = 0;
            for (; m != 0; m &= m - 1) n++;
            return n;
        }

        // a torre do posto i está na cena (a peça montada, com a colisão)
        static bool TorreMontada(LugarDaParteC l, int i)
        {
            var lnc = LugaresNaCena.Instancia;
            if (lnc == null || i < 0 || i >= KitDaPedreira.Torres.Length) return false;
            string nome = KitDaPedreira.Torres[i].nome;
            foreach (var m in lnc.Montadores)
            {
                if (m == null || m.Lugar != l) continue;
                foreach (var p in m.Pecas)
                    if (p.Nome == nome) return p.Objeto != null;
            }
            return false;
        }

        // o posto i no mundo, a ronda e o giro (olhando para fora)
        void Posto(LugarDaParteC l, int i, out Vector3 pos, out Vector3 ronda, out float giro)
        {
            if (i < PostosNasTorres)
            {
                var (_, noPar, giroNoPar, _) = KitDaPedreira.Torres[i];
                var local = Quaternion.Euler(0f, giroNoPar, 0f) * KitDaPedreira.PostoNaTorre;
                pos = NoMundo(l, noPar + new Vector2(local.x, local.z), local.y);
                // (o chão da torre é o do meio dela, não o do posto: a peça monta no chão do meio)
                pos.y = NoMundo(l, noPar).y + local.y;
                ronda = pos;
                giro = l.GiroDoPar + giroNoPar + 180f;   // (o vigia olha para o −z da torre: para fora)
                return;
            }
            int k = i - PostosNasTorres;
            pos = NoChao(NoMundo(l, PostosNoChao[k]));
            ronda = NoChao(NoMundo(l, RondasNoChao[k]));
            var olhar = l.EixoU * OlharNoChao[k].x + l.EixoV * OlharNoChao[k].y;
            giro = Mathf.Atan2(olhar.x, olhar.y) * Mathf.Rad2Deg;
        }

        static Vector3 NoChao(Vector3 pos) =>
            NavMesh.SamplePosition(pos, out var hit, 1.5f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - pos.y) < 0.8f ? hit.position : pos;

        void Criar(int i)
        {
            var prefab = SobreviventesDoMundo.Instancia != null ? SobreviventesDoMundo.Instancia.prefab : null;
            if (prefab == null || !Hostil(out var l) || _guardas[i] != null || (_guardasMortos & (1 << i)) != 0) return;
            if (i < PostosNasTorres && !TorreMontada(l, i)) return;
            Posto(l, i, out var pos, out var ronda, out float giro);
            var mundo = MundoDoJogo.Pronto;
            var s = new System.Random(unchecked((mundo != null ? mundo.SementeDaPartida : 0) * 7001 + _geracao * 7919 + i * 104729 + 7));
            int semente = s.Next();
            // (as armas de sucata: o rifle nas torres; a submetralhadora e a espingarda, que vira o rifle de sucata, no chão)
            var real = i < PostosNasTorres ? TipoDeArma.Rifle : (i % 2 == 0 ? TipoDeArma.Submetralhadora : TipoDeArma.Espingarda);
            var arma = SobreviventesDoMundo.ArmaDoCivil(real);
            var go = Instantiate(prefab, pos, Quaternion.Euler(0f, giro, 0f));
            var sob = go.GetComponent<Sobrevivente>();
            sob.Preparar(new IdentidadeDoSobrevivente
            {
                semente = semente, arma = arma, roupa = 0, grupo = GruposDaParteC.Pedreira, papel = PapelDoSobrevivente.Guarda, indice = (byte)i,
            });
            sob.grupo = _grupo;
            sob.nome = NomeDoGuarda;
            sob.posto = pos;
            sob.ronda = ronda;
            sob.giroDoPosto = giro;
            sob.vida = 100f;
            SobreviventesDoMundo.Encher(sob, arma, false);
            go.GetComponent<NetworkObject>().Spawn(true);
            _grupo.membros.Add(sob);
            _guardas[i] = sob;
            _vivos.Add(sob);
        }

        // ------------------------------------------------------------------ o alto-falante (no anfitrião)

        void AltoFalante(LugarDaParteC l)
        {
            var g = _grupo;
            if (g == null) return;
            float agora = Time.time;
            // (o risco 22: o Combater com um inimigo que veio de outro lugar) enquanto segurado, nenhum jogador é o inimigo
            if (agora < g.segurarFogoAte && g.inimigo is JogadorRede)
            {
                g.inimigo = null;
                g.estado = EstadoDoGrupo.Explorando;
            }
            if (agora < _suspensoAte) return;   // (a ação 142 do F1)
            float noite = CicloDoDia.Noite;
            float tiro = Mathf.Lerp(RegrasDoLote2.TiroDeDia, RegrasDoLote2.TiroDeNoite, noite);
            bool algumPerto = false;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned || !j.Criado || !j.AlvoValido) continue;
                var uv = NoPar(l, j.transform.position);
                float dc = DoContorno(uv), dm = DoMuro(uv);
                bool lanterna = j.Lanterna != null && j.Lanterna.Ligada.Value;
                float aviso = lanterna ? RegrasDoLote2.AvisoDeDia : Mathf.Lerp(RegrasDoLote2.AvisoDeDia, RegrasDoLote2.AvisoDeNoite, noite);
                if (dc <= aviso + 20f) algumPerto = true;
                else
                {
                    _avisadoEm.Remove(j.OwnerClientId);
                    continue;
                }
                if (dc <= 0f)
                {
                    Atirar(j, $"dentro do contorno ({uv.x:0}; {uv.y:0})", false);
                    FogoDoCla(j, true);   // (12/12/2026, a Parte C, lote 3: o F11b, as casas do clã; PedreiraDoMundo.Moradores.cs)
                    continue;
                }
                if (dc > aviso) continue;
                if (!_avisadoEm.TryGetValue(j.OwnerClientId, out float em))
                {
                    em = agora;
                    _avisadoEm[j.OwnerClientId] = em;
                    if (agora - _ultimoAviso >= RegrasDoLote2.AvisoRepete)
                    {
                        _ultimoAviso = agora;
                        Legenda(TextoDoAviso, RegrasDoLote2.TempoDoAviso);
                        Debug.Log($"[Pedreira] O alto-falante avisou {j.NomeNoMapa} a {dc:0} m do contorno (o aviso a {aviso:0} m{(lanterna ? ", a lanterna acesa" : "")}).");
                    }
                }
                if (agora - em >= RegrasDoLote2.TempoDoAviso && dm <= tiro) Atirar(j, $"a {dm:0} m do muro", true);
            }
            // todos longe de novo (além do aviso + 20 m): o fogo volta a ficar segurado e o grupo sai do combate
            if (!algumPerto && g.segurarFogoAte < agora)
            {
                g.segurarFogoAte = float.MaxValue;
                if (g.inimigo is JogadorRede)
                {
                    g.inimigo = null;
                    g.estado = EstadoDoGrupo.Explorando;
                }
                _avisadoEm.Clear();
                FogoDoCla(null, false);   // (12/12/2026, a Parte C, lote 3: o F11b, as casas do clã também)
                Debug.Log("[Pedreira] Todos longe: o fogo voltou a ficar segurado.");
            }
        }

        // o jogador vira o inimigo: o fogo solto e o grupo vendo ele (sem trocar de alvo no meio de uma briga com outro)
        void Atirar(JogadorRede j, string onde, bool avisamos)
        {
            var g = _grupo;
            bool estavaSegurado = Time.time < g.segurarFogoAte;
            if (estavaSegurado)
            {
                g.segurarFogoAte = 0f;
                if (avisamos) Legenda(TextoDoTiro, 3f);
                Debug.Log($"[Pedreira] Tiro: {j.NomeNoMapa} {onde}.");
            }
            if (g.estado != EstadoDoGrupo.Combate || g.inimigo == null || !g.inimigo.AlvoValido || ReferenceEquals(g.inimigo, j))
            {
                Sobrevivente quemViu = _vivos.Count > 0 ? _vivos[0] : null;
                g.Ver(j, j.transform.position, estavaSegurado ? quemViu : null);
            }
        }

        static void Legenda(string texto, float segundos)
        {
            var mundo = MundoDeLakewood.Instancia;
            if (mundo != null && mundo.IsSpawned) mundo.LegendaRpc(QuemFala, texto, segundos);
        }

        // ------------------------------------------------------------------ o F1 (a aba Lugares, as ações 142 e 147)

        /// <summary>No anfitrião (a ação 142): o fogo segurado e as regras do aviso suspensas por <paramref name="segundos"/>.</summary>
        public void SegurarOFogo(float segundos)
        {
            _suspensoAte = Time.time + segundos;
            if (_grupo != null)
            {
                // (12/12/2026, o TB: era o _suspensoAte; passados os 30 s o fogo já estava solto, o Atirar não via "segurado" e o
                // jogador dentro do contorno levava tiro sem o log "[Pedreira] Tiro" nem a legenda. Segurado até as regras soltarem)
                _grupo.segurarFogoAte = float.MaxValue;
                if (_grupo.inimigo is JogadorRede)
                {
                    _grupo.inimigo = null;
                    _grupo.estado = EstadoDoGrupo.Explorando;
                }
            }
            _avisadoEm.Clear();
            Debug.Log($"[Pedreira] O fogo segurado por {segundos:0} s (o F1).");
        }

        /// <summary>A linha do F1: o estado, os guardas, os mortos, o fogo, os holofotes e o farol.</summary>
        public string Resumo()
        {
            if (!Pedreira(out var l, out var estado)) return "Pedreira: sem o lugar no registro.";
            int i = IndiceDaPedreira();
            var lnc = LugaresNaCena.Instancia;
            bool farol = lnc != null && lnc.Farol != null && lnc.Farol.Querido(i);
            string grupo = _grupo == null ? "fora" : $"{_vivos.Count} vivos, {_fila.Count} na fila, o fogo {(FogoSegurado ? "segurado" : "solto")}"
                                                  + (_grupo.estado == EstadoDoGrupo.Combate ? " (em combate)" : "");
            return $"Pedreira: {estado}; guardas {grupo}; mortos {Bits(_guardasMortos)}{(_diaDosGuardas >= 0 ? $" (voltam no dia {_diaDosGuardas})" : "")}; "
                   + $"holofotes {Mathf.Max(0, _holofotesAcesos)}/{LugaresNaCena.HolofotesDaPedreira.Count}; farol {(farol ? "preto" : "apagado")}.";
        }
    }
}
