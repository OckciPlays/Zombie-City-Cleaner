using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Salvar;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F11b, o projeto 10.4) O fogo segurado do clã: o alto-falante dos guardas (o lote 2)
    /// chama aqui no tiro "dentro do contorno" (solto = true) e no "todos longe" (solto = false). Quem cuida das casas é o
    /// <see cref="MoradoresDaPedreira"/>.
    /// </summary>
    public partial class PedreiraDoMundo
    {
        partial void FogoDoCla(JogadorRede j, bool solto);

        partial void FogoDoCla(JogadorRede j, bool solto)
        {
            var m = MoradoresDaPedreira.Instancia;
            if (m == null || !Servidor) return;
            if (solto) m.JogadorNoContorno(j);
            else m.SegurarAsCasas("todos longe (o alto-falante)");
        }
    }

    /// <summary>
    /// A gente das casas da cidade do clã na pedreira (12/12/2026, a Parte C, lote 3: o F11b, o projeto 10.1 a 10.4). Um
    /// MonoBehaviour comum (fora da rede), no objeto do SobreviventesDoMundo, posto no começo de cada partida (o
    /// <see cref="GanchosDaParteC.AoComecarAPartida"/>). Só o anfitrião age, a cada 0,5 s:
    ///  - quantos moram (1 a 3 por casa, pela semente do lote e do mundo; a casa do chefe, ninguém), os mortos (o bit h*4+k, no
    ///    save do lote 3) e o dia em que cada casa enche de novo (4 dias depois da última morte nela);
    ///  - os de dentro nascem com um jogador a 45 m da casa e a obra dela montada (no ponto da agenda, um por quadro, sem ninguém
    ///    vendo); o de fora (o posto 0, das 8h às 18h) nasce no quintal com um jogador a 250 m da praça, sem ninguém vendo a
    ///    120 m; saem sem ninguém a 80 m da casa (os de dentro) ou a 300 m da praça (o de fora; e às 18h), fora da vista, 20 s;
    ///  - o teto do clã: os guardas vivos e os moradores presentes até 14 (a casa mais perto de um jogador primeiro);
    ///  - um grupo por casa (o 7100 + h), o fogo segurado: a casa só entra em combate com quem ela mesma viu ou ouviu (o
    ///    Sobrevivente.Morador.cs marca), com o tiro dado dentro dela, ou levando tiro (o Ferir de hoje). O tiro ouvido a 70 m
    ///    (o OuvirTiro) e o grupo do lado não contam: "a do lado não";
    ///  - a rede (o casasVivas do Lote3NaRede: as lamparinas) e a conquista (PedreiraDoMundo.Conquista.cs).
    /// </summary>
    public sealed partial class MoradoresDaPedreira : MonoBehaviour
    {
        public static MoradoresDaPedreira Instancia { get; private set; }

        // (12/12/2026, a Parte C, lote 3, onda 2: o F11c) os ganchos da feira: de dia (8h–18h), com a pedreira Conquistado, 2
        // moradores vivos vendem nas bancas da praça (PedreiraDoMundo.Feira.cs)
        partial void PovoarAFeira(Casa c, int k, float pracaPerto, ref bool naFeira, ref int teto);
        partial void PontoNaFeira(Casa c, int k, ref bool naFeira, ref Vector3 ponto, ref float giro);
        partial void ParaAFeira(Casa c, ANascer a, ref IdentidadeDoSobrevivente quem);
        partial void NaFeira(Casa c, ANascer a, Sobrevivente sob);
        partial void SairDaFeira(Casa c, float agora, float pracaPerto, bool diaDeFora);
        partial void ZerarAFeira();   // (a revisão da onda 2) o estado dos feirantes de volta no começo da partida

        /// <summary>O grupo (a identidade) da primeira casa: 7100 + h.</summary>
        public const int GrupoDaPrimeiraCasa = GruposDaParteC.Pedreira + 100;
        public const int Casas = LotesDaCidadeDoCla.Casas;
        public const string NomeDoMorador = "Morador do clã";
        /// <summary>A legenda da conquista (a todos; o projeto pede a quem está a 300 m: o LegendaRpc de hoje vai a todos).</summary>
        public const string TextoDaConquista = "A pedreira é nossa.";
        const float Tique = 0.5f, PensarOGrupo = 0.2f, PercebeuHaPouco = 1.5f, ConquistaACada = 5f;

        sealed class Casa
        {
            public int h, moram = -1, geracao;
            public ChaoDeLakewood.LoteNoChao lote;
            public Vector3 meio;                       // o meio do lote, no mundo (a altura do patamar)
            public GameObject obra;
            public ObraPronta pronta;
            public float obraDesde = -1f;
            public GrupoDeSobreviventes grupo;
            public readonly Sobrevivente[] gente = new Sobrevivente[3];
            public readonly List<Sobrevivente> corpos = new List<Sobrevivente>();
            public float longeDesde = -1f, foraLongeDesde = -1f, avistadoLido = -99f;
            public bool emCombate;
            public readonly List<string> nasceram = new List<string>();
            public readonly Dictionary<int, (bool tem, Vector3 ponto, float giro)> pontos = new Dictionary<int, (bool, Vector3, float)>();
        }

        struct ANascer
        {
            public int h, k;
            public bool fora;
        }

        // as obras montadas dos lotes da cidade do clã (o índice em TodosOsLotes): estático, porque a obra pode montar antes de
        // o gerente existir ou de as casas ficarem prontas
        static readonly Dictionary<int, (GameObject go, ObraPronta p, float desde)> _obras = new Dictionary<int, (GameObject, ObraPronta, float)>();

        readonly Casa[] _casas = new Casa[Casas];
        readonly List<ANascer> _fila = new List<ANascer>();
        int _mortos;                                     // o bit h*4+k
        readonly int[] _dias = new int[Casas];           // o dia em que a casa enche de novo (0: nenhum)
        bool _casasProntas;
        int _casasVivasEscritas = -1;
        float _proximoTique, _proximoPensar, _proximaConquista;

        static bool Servidor => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.IsServer;

        // ------------------------------------------------------------------ o ciclo de vida

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAInstancia()
        {
            Instancia = null;
            _obras.Clear();
        }

        // (os ganchos da Parte C zeram no SubsystemRegistration; a inscrição vem depois, como a da CaixaNaMira)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Inscrever()
        {
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartida;
            GanchosDaParteC.AoComecarAPartida += AoComecarAPartida;
            GanchosDaParteC.AoMontarAObra -= AoMontarAObra;
            GanchosDaParteC.AoMontarAObra += AoMontarAObra;
            GanchosDaParteC.AoTirarAObra -= AoTirarAObra;
            GanchosDaParteC.AoTirarAObra += AoTirarAObra;
        }

        // (as duas máquinas) a partida começou: o gerente no objeto do SobreviventesDoMundo, o estado de partida zerado
        static void AoComecarAPartida()
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null) return;
            var m = sdm.GetComponent<MoradoresDaPedreira>();
            if (m == null) m = sdm.gameObject.AddComponent<MoradoresDaPedreira>();
            m.Zerar();
        }

        void Awake() => Instancia = this;

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        void OnEnable()
        {
            Instancia = this;
            GanchosDoLote3.Preencher -= Preencher;
            GanchosDoLote3.Preencher += Preencher;
            GanchosDoLote3.AoRestaurar -= AoRestaurar;
            GanchosDoLote3.AoRestaurar += AoRestaurar;
        }

        void OnDisable()
        {
            GanchosDoLote3.Preencher -= Preencher;
            GanchosDoLote3.AoRestaurar -= AoRestaurar;
        }

        void Zerar()
        {
            for (int h = 0; h < Casas; h++)
            {
                _casas[h] = null;
                _dias[h] = 0;
            }
            _fila.Clear();
            _mortos = 0;
            _casasProntas = false;
            _casasVivasEscritas = -1;
            _proximoTique = _proximoPensar = _proximaConquista = 0f;
            ZerarAFeira();
        }

        // ------------------------------------------------------------------ o save (só no anfitrião)

        void Preencher(Lote3Salvo s)
        {
            if (s == null) return;
            s.mortosDasCasas = _mortos;
            var dias = new int[Casas];
            for (int h = 0; h < Casas; h++) dias[h] = _dias[h];
            s.diaDasCasas = dias;
        }

        void AoRestaurar(Lote3Salvo s)
        {
            if (s == null) return;
            _mortos = s.mortosDasCasas;
            for (int h = 0; h < Casas; h++) _dias[h] = s.diaDasCasas != null && h < s.diaDasCasas.Length ? Mathf.Max(0, s.diaDasCasas[h]) : 0;
            _mortos &= ~(0xF << (LotesDaCidadeDoCla.CasaDoChefe * 4));
            Debug.Log($"[Morador] Do save: {Bits(_mortos)} morto(s) nas casas (0x{_mortos:X}){DiasNoTexto()}.");
        }

        string DiasNoTexto()
        {
            var sb = new StringBuilder();
            for (int h = 0; h < Casas; h++) if (_dias[h] > 0) sb.Append(sb.Length == 0 ? "; enchem de novo: " : ", ").Append($"casa {h + 1} no dia {_dias[h]}");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ as obras (o LakewoodNaCena; as duas máquinas, só o anfitrião guarda)

        static void AoMontarAObra(int lote, GameObject go, ObraPronta p)
        {
            if (go == null || !DaCidadeDoCla(lote)) return;
            _obras[lote] = (go, p, Time.time);
            var c = Instancia != null ? Instancia.CasaDoLote(lote) : null;
            if (c != null) PorAObra(c);
        }

        static void AoTirarAObra(int lote)
        {
            if (!_obras.Remove(lote)) return;
            var m = Instancia;
            var c = m != null ? m.CasaDoLote(lote) : null;
            if (c == null) return;
            PorAObra(c);
            // (sem a obra, os de dentro ficariam no ar: saem; o de fora fica)
            if (Servidor) m.TirarOsDeDentro(c, "a obra saiu");
        }

        // o lote (o índice em TodosOsLotes) é uma casa da cidade do clã
        static bool DaCidadeDoCla(int lote)
        {
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            return chao != null && lote >= 0 && lote < chao.TodosOsLotes.Count && LotesDaCidadeDoCla.CasaDe(chao.TodosOsLotes[lote]) >= 0;
        }

        Casa CasaDoLote(int lote)
        {
            foreach (var c in _casas) if (c != null && c.lote != null && c.lote.Indice == lote) return c;
            return null;
        }

        // a obra registrada do lote da casa (ou nenhuma) entra na casa
        static void PorAObra(Casa c)
        {
            c.pontos.Clear();
            if (c.lote != null && _obras.TryGetValue(c.lote.Indice, out var o) && o.go != null)
            {
                c.obra = o.go;
                c.pronta = o.p;
                c.obraDesde = o.desde;
            }
            else
            {
                c.obra = null;
                c.pronta = null;
                c.obraDesde = -1f;
            }
        }

        // ------------------------------------------------------------------ o quadro (só no anfitrião)

        void Update()
        {
            if (!Servidor) return;
            float agora = Time.time;
            if (_fila.Count > 0)
            {
                var a = _fila[0];
                _fila.RemoveAt(0);
                try { Nascer(a); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
            if (agora >= _proximoPensar)
            {
                _proximoPensar = agora + PensarOGrupo;
                foreach (var c in _casas)
                    if (c != null && c.grupo != null) c.grupo.Pensar();
            }
            if (agora < _proximoTique) return;
            _proximoTique = agora + Tique;
            try { Tiquetaque(agora); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        void Tiquetaque(float agora)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            var ped = PedreiraDoMundo.Instancia;
            if (sdm == null || ped == null || !sdm.IsSpawned || !PrepararAsCasas()) return;
            bool ligada = RegrasDaParteC.Ligada;
            bool temLugar = ped.Pedreira(out var l, out var estado);
            bool hostil = ligada && temLugar && estado == EstadoDoLugar.Hostil;
            bool conquistada = ligada && temLugar && estado == EstadoDoLugar.Conquistado;
            ContarOsMortos();
            if (!sdm.Lote3Aplicado) return;   // (o save do lote 3 entra antes: um morto do save não nasce)
            if (hostil) EncherDeNovo();
            EscreverAsCasasVivas(ligada && temLugar && estado != EstadoDoLugar.Fechado);
            if (!hostil && !conquistada)
            {
                TirarTodos(!ligada ? "a Parte C desligada" : $"a pedreira está {estado}");
                return;
            }
            foreach (var c in _casas)
            {
                if (c == null || c.moram <= 0) continue;
                CuidarDoFogo(c, l, hostil, null);
                OlharOCombate(c);
            }
            Sair(agora);
            Povoar(agora);
            if (hostil && agora >= _proximaConquista)
            {
                _proximaConquista = agora + ConquistaACada;
                ped.ConferirAConquista("a conferência de 5 s");
            }
        }

        // as 8 casas: o lote no chão, o meio no mundo e quantos moram (uma vez por partida, com o chão e o mundo prontos)
        bool PrepararAsCasas()
        {
            if (_casasProntas) return true;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            var mundo = MundoDoJogo.Pronto;
            if (chao == null || mundo == null) return false;
            int achadas = 0;
            foreach (var lc in chao.Lotes)
            {
                int h = LotesDaCidadeDoCla.CasaDe(lc.Lote);
                if (h < 0 || _casas[h] != null) continue;
                var c = new Casa { h = h, lote = lc };
                var q = lc.Lote.meio;
                c.meio = OrigemDeLakewood.NoMundo(new Vector3(q.x, lc.Altura, q.y));
                PorAObra(c);
                if (h == LotesDaCidadeDoCla.CasaDoChefe) c.moram = 0;
                else
                {
                    var s = new System.Random(unchecked(LotesDaCidadeDoCla.SementeDe(h) * 31 + mundo.SementeDaPartida * 7103 + 17));
                    c.moram = RegrasDoLote3.MoradoresPorCasaDe + s.Next(RegrasDoLote3.MoradoresPorCasaAte - RegrasDoLote3.MoradoresPorCasaDe + 1);
                }
                _casas[h] = c;
                achadas++;
            }
            _casasProntas = true;
            var sb = new StringBuilder();
            int total = 0;
            foreach (var c in _casas)
            {
                if (c == null) continue;
                total += c.moram;
                sb.Append(sb.Length == 0 ? "" : ", ").Append($"casa {c.h + 1}: {c.moram}");
            }
            Debug.Log($"[Morador] As casas da cidade do clã: {achadas}/{Casas} lotes no chão; moram {total} ({sb}).");
            return true;
        }

        // ------------------------------------------------------------------ os mortos e o reforço

        static int Bit(int h, int k) => 1 << (h * 4 + k);
        bool Morto(int h, int k) => (_mortos & Bit(h, k)) != 0;

        void ContarOsMortos()
        {
            foreach (var c in _casas)
            {
                if (c == null) continue;
                for (int k = 0; k < c.gente.Length; k++)
                {
                    var s = c.gente[k];
                    if (s == null) continue;
                    if (!s.IsSpawned)
                    {
                        c.gente[k] = null;
                        continue;
                    }
                    if (!s.Morto) continue;
                    c.gente[k] = null;
                    c.corpos.Add(s);
                    MarcarOMorto(c, k, "morreu");
                }
            }
        }

        /// <summary>No anfitrião: as mortes desta casa agora (o F1 também, para quem não nasceu).</summary>
        void MarcarOMorto(Casa c, int k, string como)
        {
            if (Morto(c.h, k)) return;
            _mortos |= Bit(c.h, k);
            _dias[c.h] = CicloDoDia.Dia + RegrasDoLote3.DiasDaCasa;
            int mortos = 0;
            for (int i = 0; i < c.moram; i++) if (Morto(c.h, i)) mortos++;
            Debug.Log($"[Morador] casa {c.h + 1}, posto {k}: {como} ({mortos}/{c.moram} mortos na casa; ela enche de novo no dia {_dias[c.h]}).");
            try { GanchosDoLote3.AoMorrerOMorador?.Invoke(c.h, k); }
            catch (System.Exception e) { Debug.LogException(e); }
            PedreiraDoMundo.Instancia?.ConferirAConquista($"a morte na casa {c.h + 1}");
        }

        // o reforço por casa: no dia marcado, com a pedreira hostil e ninguém da casa presente, os mortos dela voltam a ser outros
        void EncherDeNovo()
        {
            int dia = CicloDoDia.Dia;
            foreach (var c in _casas)
            {
                if (c == null || _dias[c.h] <= 0 || dia < _dias[c.h] || Presentes(c) > 0 || c.corpos.Count > 0) continue;
                _mortos &= ~(0xF << (c.h * 4));
                _dias[c.h] = 0;
                c.geracao++;
                Debug.Log($"[Morador] casa {c.h + 1} cheia de novo (dia {dia}).");
            }
        }

        // o bit h: a casa h tem alguém vivo nos bits (as lamparinas, nas duas máquinas)
        void EscreverAsCasasVivas(bool valem)
        {
            int mascara = 0;
            if (valem)
                foreach (var c in _casas)
                {
                    if (c == null) continue;
                    for (int k = 0; k < c.moram; k++)
                        if (!Morto(c.h, k))
                        {
                            mascara |= 1 << c.h;
                            break;
                        }
                }
            if (mascara == _casasVivasEscritas) return;
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || !sdm.IsSpawned) return;
            _casasVivasEscritas = mascara;
            sdm.MudarOLote3(x =>
            {
                x.casasVivas = (byte)mascara;
                return x;
            });
        }

        // ------------------------------------------------------------------ o fogo segurado (10.4)

        /// <summary>
        /// No anfitrião (o alto-falante viu um jogador dentro do contorno): cada casa confere agora se ela mesma viu ou ouviu
        /// alguém. Só o jogador do contorno não solta casa nenhuma ("cada casa só briga com quem ela vê ou ouve").
        /// </summary>
        internal void JogadorNoContorno(JogadorRede j)
        {
            var ped = PedreiraDoMundo.Instancia;
            if (ped == null || !ped.Pedreira(out var l, out var estado) || estado != EstadoDoLugar.Hostil) return;
            foreach (var c in _casas)
                if (c != null && c.grupo != null) CuidarDoFogo(c, l, true, j);
        }

        /// <summary>No anfitrião: as casas fora do combate voltam a segurar o fogo (todos longe; e a conquista).</summary>
        internal void SegurarAsCasas(string porque)
        {
            int n = 0;
            foreach (var c in _casas)
            {
                var g = c != null ? c.grupo : null;
                if (g == null) continue;
                if (g.estado == EstadoDoGrupo.Combate && Time.time >= g.segurarFogoAte) continue;
                if (Segurar(c)) n++;
            }
            if (n > 0) Debug.Log($"[Morador] {n} casa(s) seguram o fogo de novo ({porque}).");
        }

        bool Segurar(Casa c)
        {
            var g = c.grupo;
            bool mudou = g.segurarFogoAte < float.MaxValue;
            g.segurarFogoAte = float.MaxValue;
            if (g.inimigo is JogadorRede)
            {
                g.inimigo = null;
                g.estado = EstadoDoGrupo.Explorando;
                mudou = true;
            }
            c.emCombate = false;
            return mudou;
        }

        // a cada tique (e na hora, pelo alto-falante): o fogo solto sem combate volta a ficar segurado; com a pedreira hostil, a
        // casa entra em combate com o jogador do contorno que alguém dela viu ou ouviu, ou que atirou dentro dela
        void CuidarDoFogo(Casa c, LugarDaParteC l, bool hostil, JogadorRede doAltoFalante)
        {
            var g = c.grupo;
            if (g == null || l == null) return;
            float agora = Time.time;
            if (agora >= g.segurarFogoAte)
            {
                if (g.estado == EstadoDoGrupo.Combate) return;   // (brigando: o Pensar do grupo larga em 30 s sem ver o inimigo)
                Segurar(c);
            }
            if (!hostil) return;   // (conquistada: os vivos são neutros; só o tiro neles, pelo Ferir de hoje, solta o fogo)
            // 1) alguém da casa viu ou ouviu o jogador há pouco (o Olhar, Sobrevivente.Morador.cs)
            foreach (var s in c.gente)
            {
                if (s == null || s.Morto || s.percebeuOJogador == null || agora - s.percebeuEm > PercebeuHaPouco) continue;
                var j = s.percebeuOJogador;
                if (!j.AlvoValido || !NoContorno(l, j.transform.position)) continue;
                Soltar(c, j, s, s.Atividade == AtividadeDoNpc.Dormindo ? "acordou com ele perto" : "viu ou ouviu");
                return;
            }
            // 2) o tiro dentro da casa (o OuvirTiro passa pelo Ver do grupo, que, segurado, só anota o avistado): conta só com o
            // jogador dentro da casa (ou, para o de fora, a 10 m dele), a 10 m de alguém da casa
            if (g.avistadoEm > c.avistadoLido)
            {
                c.avistadoLido = g.avistadoEm;
                var j = g.avistado as JogadorRede;
                if (j != null && j.AlvoValido && NoContorno(l, j.transform.position))
                {
                    var p = j.transform.position;
                    bool dentro = DentroDaCasa(c, p);
                    foreach (var s in c.gente)
                    {
                        if (s == null || s.Morto) continue;
                        float d = Vector3.Distance(s.transform.position, p);
                        if (d > RegrasDoLote3.AcordaComTiroA || !(dentro || s.moradorDeFora)) continue;
                        Soltar(c, j, s, $"o barulho a {d:0} m{(dentro ? ", dentro da casa" : ", no quintal")}");
                        return;
                    }
                }
            }
        }

        void Soltar(Casa c, JogadorRede j, Sobrevivente quem, string porque)
        {
            var g = c.grupo;
            g.segurarFogoAte = 0f;
            g.Ver(j, j.transform.position, quem);
            if (!c.emCombate)
            {
                c.emCombate = true;
                Debug.Log($"[Morador] casa {c.h + 1} em combate ({porque}: {j.NomeNoMapa}).");
            }
        }

        // o log do combate que veio de outro lado (o tiro no morador, o Ferir de hoje)
        void OlharOCombate(Casa c)
        {
            var g = c.grupo;
            if (g == null) return;
            bool combate = g.estado == EstadoDoGrupo.Combate && g.inimigo != null;
            if (combate && !c.emCombate)
            {
                c.emCombate = true;
                string quem = g.inimigo is JogadorRede jr ? jr.NomeNoMapa : g.inimigo is Sobrevivente sv ? sv.nome : "?";
                Debug.Log($"[Morador] casa {c.h + 1} em combate (com {quem}).");
            }
            else if (!combate && c.emCombate)
            {
                c.emCombate = false;
                Debug.Log($"[Morador] casa {c.h + 1} saiu do combate.");
            }
        }

        static bool NoContorno(LugarDaParteC l, Vector3 p) => PedreiraDoMundo.DoContorno(PedreiraDoMundo.NoPar(l, p)) <= 0f;

        // o ponto dentro das paredes da casa (a caixa de dentro da obra; sem ela, a 6 m do meio dela)
        static bool DentroDaCasa(Casa c, Vector3 p)
        {
            if (c.obra == null || c.pronta == null || c.pronta.Casa == null) return false;
            var casa = c.pronta.Casa;
            var local = c.obra.transform.InverseTransformPoint(p);
            var meio = casa.CentroDeDentro;
            var t = casa.TamanhoDeDentro;
            if (t.x < 0.5f || t.z < 0.5f) return new Vector2(local.x - meio.x, local.z - meio.z).sqrMagnitude < 6f * 6f;
            return Mathf.Abs(local.x - meio.x) <= t.x * 0.5f + 0.2f && Mathf.Abs(local.z - meio.z) <= t.z * 0.5f + 0.2f
                && local.y > meio.y - t.y * 0.5f - 1.5f && local.y < meio.y + t.y * 0.5f + 1.5f;
        }

        // ------------------------------------------------------------------ quem nasce

        void Povoar(float agora)
        {
            // (16/12/2026, o conserto do Play, TD1-3) os guardas que ainda vão aparecer também contam (PedreiraDoMundo.GuardasNoTeto)
            int teto = RegrasDoLote3.TetoDoCla - PedreiraDoMundo.GuardasNoTeto - PresentesNoTotal() - _fila.Count;
            if (teto <= 0) return;
            float hora = CicloDoDia.Hora;
            bool diaDeFora = hora >= 8f && hora < 18f;
            float pracaPerto = GrupoDeSobreviventes.PertoDeUmJogador(PontoDaPraca());
            // as casas pela distância do jogador mais perto (a mais longe espera)
            var ordem = new List<(float d, Casa c)>();
            foreach (var c in _casas)
                if (c != null && c.moram > 0) ordem.Add((GrupoDeSobreviventes.PertoDeUmJogador(c.meio), c));
            ordem.Sort((a, b) => a.d.CompareTo(b.d));
            foreach (var (d, c) in ordem)
            {
                if (teto <= 0) break;
                bool dentro = d <= RegrasDoLote3.PovoarACasaAte && ObraMontada(c, agora);
                for (int k = 0; k < c.moram && teto > 0; k++)
                {
                    if (Morto(c.h, k) || c.gente[k] != null || NaFila(c.h, k)) continue;
                    // (o F11c) na hora da feira, o feirante nasce na banca, e não em casa nem no quintal
                    bool naFeira = false;
                    PovoarAFeira(c, k, pracaPerto, ref naFeira, ref teto);
                    if (naFeira) continue;
                    if (dentro)
                    {
                        if (!PontoDaAgenda(c.h, k, false, FaixaDaHora(hora), out var p, out _, out _) || AlguemVe(p + Vector3.up * 1.2f, 999f)) continue;
                        _fila.Add(new ANascer { h = c.h, k = k, fora = false });
                        teto--;
                    }
                    else if (k == 0 && diaDeFora && pracaPerto <= RegrasDoLote3.OsDeForaAte)
                    {
                        if (!PontoDoQuintal(c, out var p, out _) || AlguemVe(p + Vector3.up * 1.2f, RegrasDoLote3.VistaDosDeFora)) continue;
                        _fila.Add(new ANascer { h = c.h, k = 0, fora = true });
                        teto--;
                    }
                }
            }
        }

        bool NaFila(int h, int k)
        {
            foreach (var a in _fila) if (a.h == h && a.k == k) return true;
            return false;
        }

        // a obra montada há 1 s, com o piso embaixo do meio dela (um raio para baixo)
        static bool ObraMontada(Casa c, float agora)
        {
            if (c.obra == null || c.pronta == null || c.pronta.Casa == null || c.obraDesde < 0f || agora - c.obraDesde < 1f) return false;
            var meio = c.obra.transform.TransformPoint(c.pronta.Casa.CentroDeDentro);
            float chao = c.obra.transform.position.y;
            var de = new Vector3(meio.x, Mathf.Max(meio.y, chao) + 1f, meio.z);
            return Physics.Raycast(de, Vector3.down, out var hit, 6f, MascaraDoChao, QueryTriggerInteraction.Ignore)
                && hit.point.y > chao - 0.5f;
        }

        const int MascaraDoChao = (1 << 0) | (1 << 11);

        void Nascer(ANascer a)
        {
            var c = _casas[a.h];
            var prefab = SobreviventesDoMundo.Instancia != null ? SobreviventesDoMundo.Instancia.prefab : null;
            if (c == null || prefab == null || c.gente[a.k] != null || Morto(a.h, a.k)) return;
            Vector3 pos;
            float giro;
            AtividadeDoNpc pose;
            if (a.fora)
            {
                // (o F11c) o feirante nasce ao lado da banca dele, de pé; o de fora de hoje é só o posto 0
                bool naFeira = false;
                pos = default;
                giro = 0f;
                PontoNaFeira(c, a.k, ref naFeira, ref pos, ref giro);
                if (naFeira) pose = AtividadeDoNpc.Nada;
                else
                {
                    if (a.k != 0 || !PontoDoQuintal(c, out pos, out giro)) return;
                    pose = AtividadeDoNpc.Consertando;
                }
            }
            else if (!PontoDaAgenda(a.h, a.k, false, FaixaDaHora(CicloDoDia.Hora), out pos, out giro, out pose)) return;
            if (c.grupo == null)
            {
                var ped = PedreiraDoMundo.Instancia;
                int lugar = ped != null ? SobreviventesDoMundo.IndiceDoLugar(LugaresDaParteC.NomeDaPedreira) : -1;
                c.grupo = new GrupoDeSobreviventes { cidade = -1, quantos = c.moram, lugar = lugar, segurarFogoAte = float.MaxValue };
                c.emCombate = false;
                c.avistadoLido = Time.time;
            }
            var mundo = MundoDoJogo.Pronto;
            var s = new System.Random(unchecked((mundo != null ? mundo.SementeDaPartida : 0) * 7103 + LotesDaCidadeDoCla.SementeDe(a.h, c.geracao) * 31 + a.k * 104729 + 11));
            int semente = s.Next();
            var real = ((a.h + a.k + c.geracao) % 3) switch { 0 => TipoDeArma.Pistola, 1 => TipoDeArma.Espingarda, _ => TipoDeArma.Submetralhadora };
            var arma = SobreviventesDoMundo.ArmaDoCivil(real);
            var go = Instantiate(prefab, pos, Quaternion.Euler(0f, giro, 0f));
            var sob = go.GetComponent<Sobrevivente>();
            var quem = new IdentidadeDoSobrevivente
            {
                semente = semente, arma = arma, roupa = 0, grupo = (ushort)(GrupoDaPrimeiraCasa + a.h), papel = PapelDoSobrevivente.Rival, indice = (byte)a.k,
            };
            ParaAFeira(c, a, ref quem);   // (o F11c) o feirante: o papel Comerciante e o índice da banca
            sob.Preparar(quem);
            sob.grupo = c.grupo;
            sob.nome = NomeDoMorador;
            sob.posto = pos;
            sob.ronda = pos;
            sob.giroDoPosto = giro;
            sob.vida = 100f;
            sob.casaDoMorador = a.h;
            sob.postoNaCasa = a.k;
            sob.moradorDeFora = a.fora;
            NaFeira(c, a, sob);   // (o F11c) o feirante: sem a agenda da casa
            SobreviventesDoMundo.Encher(sob, arma, false);
            go.GetComponent<NetworkObject>().Spawn(true);
            c.grupo.membros.Add(sob);
            c.gente[a.k] = sob;
            c.longeDesde = c.foraLongeDesde = -1f;
            c.nasceram.Add(a.fora ? $"{pose}, fora" : pose.ToString());
            if (!NaFilaACasa(a.h))
            {
                Debug.Log($"[Morador] casa {a.h + 1}: {c.nasceram.Count} nasceram ({string.Join(", ", c.nasceram)}).");
                c.nasceram.Clear();
            }
        }

        bool NaFilaACasa(int h)
        {
            foreach (var a in _fila) if (a.h == h) return true;
            return false;
        }

        // ------------------------------------------------------------------ quem sai

        void Sair(float agora)
        {
            float hora = CicloDoDia.Hora;
            bool diaDeFora = hora >= 8f && hora < 18f;
            float pracaPerto = GrupoDeSobreviventes.PertoDeUmJogador(PontoDaPraca());
            foreach (var c in _casas)
            {
                if (c == null) continue;
                bool combate = c.grupo != null && c.grupo.estado == EstadoDoGrupo.Combate;
                // os de dentro (e os corpos): ninguém a 80 m da casa por 20 s, fora da vista
                bool temDentro = c.corpos.Count > 0;
                foreach (var s in c.gente) if (s != null && !s.moradorDeFora) temDentro = true;
                if (temDentro)
                {
                    float d = GrupoDeSobreviventes.PertoDeUmJogador(c.meio);
                    bool longe = d > RegrasDoLote3.SairDaCasaAlem && (!combate || d > RegrasDoLote3.OsDeForaSaemAlem);
                    if (!longe) c.longeDesde = -1f;
                    else if (c.longeDesde < 0f) c.longeDesde = agora;
                    else if (agora - c.longeDesde >= RegrasDoLote3.SegundosParaSair && !AlguemVeACasa(c, false))
                        TirarOsDeDentro(c, $"ninguém a {RegrasDoLote3.SairDaCasaAlem:0} m");
                }
                // o de fora: ninguém a 300 m da praça por 20 s; ou, depois das 18h, quando ninguém o vê (entrou em casa)
                var f = c.gente[0];
                if (f != null && f.moradorDeFora)
                {
                    bool longe = pracaPerto > RegrasDoLote3.OsDeForaSaemAlem;
                    if (!longe) c.foraLongeDesde = -1f;
                    else if (c.foraLongeDesde < 0f) c.foraLongeDesde = agora;
                    bool sai = (longe && agora - c.foraLongeDesde >= RegrasDoLote3.SegundosParaSair) || (!diaDeFora && !combate);
                    if (sai && !AlguemVe(f.transform.position + Vector3.up * 1.2f, 999f))
                    {
                        Tirar(f);
                        c.gente[0] = null;
                        Debug.Log($"[Morador] casa {c.h + 1}: o de fora saiu ({(longe ? $"ninguém a {RegrasDoLote3.OsDeForaSaemAlem:0} m da praça" : "entrou em casa")}).");
                    }
                }
                SairDaFeira(c, agora, pracaPerto, diaDeFora);   // (o F11c) os feirantes: a hora, a escolha, a distância
                FecharOGrupo(c);
            }
        }

        bool AlguemVeACasa(Casa c, bool soOsDeFora)
        {
            foreach (var s in c.gente)
                if (s != null && s.moradorDeFora == soOsDeFora && AlguemVe(s.transform.position + Vector3.up * 1.2f, 999f)) return true;
            return false;
        }

        void TirarOsDeDentro(Casa c, string porque)
        {
            int n = 0;
            for (int k = 0; k < c.gente.Length; k++)
            {
                var s = c.gente[k];
                if (s == null || s.moradorDeFora) continue;
                Tirar(s);
                c.gente[k] = null;
                n++;
            }
            int corpos = c.corpos.Count;
            foreach (var s in c.corpos) Tirar(s);
            c.corpos.Clear();
            _fila.RemoveAll(a => a.h == c.h && !a.fora);
            c.longeDesde = -1f;
            if (n + corpos > 0) Debug.Log($"[Morador] casa {c.h + 1}: {n} saíram{(corpos > 0 ? $" ({corpos} corpo(s) também)" : "")} ({porque}).");
            FecharOGrupo(c);
        }

        void TirarTodos(string porque)
        {
            _fila.Clear();
            int n = 0;
            foreach (var c in _casas)
            {
                if (c == null) continue;
                for (int k = 0; k < c.gente.Length; k++)
                {
                    if (c.gente[k] == null) continue;
                    Tirar(c.gente[k]);
                    c.gente[k] = null;
                    n++;
                }
                foreach (var s in c.corpos) Tirar(s);
                c.corpos.Clear();
                FecharOGrupo(c);
            }
            if (n > 0) Debug.Log($"[Morador] {n} morador(es) saíram ({porque}).");
        }

        /// <summary>
        /// (16/12/2026, o conserto do Play, rodada 2: o T198) No anfitrião: os moradores que passam do teto do clã (os guardas que
        /// vão aparecer contam antes, o <see cref="PedreiraDoMundo.GuardasNoTeto"/>) saem, das casas mais longe dos jogadores
        /// primeiro, e a fila esvazia. Só a ação 198 do F1 precisa (a pedreira conquistada, com as casas cheias, volta a Hostil).
        /// </summary>
        internal int TirarOsQuePassamDoTeto(string porque)
        {
            if (!Servidor) return 0;
            _fila.Clear();
            int sobra = PresentesNoTotal() - Mathf.Max(0, RegrasDoLote3.TetoDoCla - PedreiraDoMundo.GuardasNoTeto);
            if (sobra <= 0) return 0;
            var ordem = new List<(float d, Casa c)>();
            foreach (var c in _casas)
                if (c != null) ordem.Add((GrupoDeSobreviventes.PertoDeUmJogador(c.meio), c));
            ordem.Sort((a, b) => b.d.CompareTo(a.d));
            int n = 0;
            foreach (var (_, c) in ordem)
            {
                for (int k = c.gente.Length - 1; k >= 0 && n < sobra; k--)
                {
                    var s = c.gente[k];
                    if (s == null || s.Morto) continue;
                    Tirar(s);
                    c.gente[k] = null;
                    n++;
                }
                FecharOGrupo(c);
                if (n >= sobra) break;
            }
            Debug.Log($"[Morador] {n} morador(es) saíram: passavam do teto de {RegrasDoLote3.TetoDoCla} com os guardas ({porque}).");
            return n;
        }

        // sem ninguém da casa na cena, o grupo acaba (volta novo, segurado, quando alguém nascer)
        static void FecharOGrupo(Casa c)
        {
            if (c.grupo == null || c.corpos.Count > 0) return;
            foreach (var s in c.gente) if (s != null) return;
            c.grupo.membros.Clear();
            c.grupo = null;
            c.emCombate = false;
        }

        static void Tirar(Sobrevivente s)
        {
            if (s == null) return;
            var no = s.GetComponent<NetworkObject>();
            if (no != null && no.IsSpawned) no.Despawn(true);
        }

        static int Presentes(Casa c)
        {
            int n = 0;
            foreach (var s in c.gente) if (s != null && !s.Morto) n++;
            return n;
        }

        int PresentesNoTotal()
        {
            int n = 0;
            foreach (var c in _casas) if (c != null) n += Presentes(c);
            return n;
        }

        // alguém vê o ponto: a menos de 6 m, sempre; até 'ate' metros, com a linha do olho livre (o cenário, os carros, as portas)
        internal static bool AlguemVe(Vector3 ponto, float ate)   // (16/12/2026, a rodada 2 do D.06: o morador preso também pergunta)
        {
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned || !j.Criado) continue;
                var olho = j.transform.position + Vector3.up * 1.6f;
                float d = Vector3.Distance(olho, ponto);
                if (d < 6f) return true;
                if (d > ate) continue;
                if (!Physics.Linecast(olho, ponto, Sobrevivente.MascaraDoCenarioDoMorador, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ a agenda (10.2): a hora, a pose, o ponto

        /// <summary>A faixa da hora: 0 dormir (22h–6h), 1 cozinhar (6h–8h), 2 consertar (8h–12h), 3 comer (12h–13h), 4 vigiar ou consertar (13h–18h), 5 sentar (18h–22h).</summary>
        public static int FaixaDaHora(float hora)
        {
            hora = Mathf.Repeat(hora, 24f);
            if (hora >= 22f || hora < 6f) return 0;
            if (hora < 8f) return 1;
            if (hora < 12f) return 2;
            if (hora < 13f) return 3;
            if (hora < 18f) return 4;
            return 5;
        }

        /// <summary>A pose da faixa (o de fora, consertando no quintal; das 13h às 18h, os postos ímpares vigiam de pé).</summary>
        public static AtividadeDoNpc PoseDa(int faixa, int k, bool fora)
        {
            if (fora) return AtividadeDoNpc.Consertando;
            switch (faixa)
            {
                case 0: return AtividadeDoNpc.Dormindo;
                case 1: return AtividadeDoNpc.Cozinhando;
                case 2: return AtividadeDoNpc.Consertando;
                case 3: return AtividadeDoNpc.Comendo;
                case 4: return k % 2 == 1 ? AtividadeDoNpc.Nada : AtividadeDoNpc.Consertando;
                default: return AtividadeDoNpc.Sentado;
            }
        }

        // os móveis de cada faixa, na ordem (o primeiro grupo que existir na casa vale)
        static readonly string[][][] MoveisDaFaixa =
        {
            new[] { new[] { "cama" }, new[] { "sofa", "poltrona" } },
            new[] { new[] { "fogao", "pia" }, new[] { "ilha", "mesa" } },
            new[] { new[] { "bancada", "mesa" }, new[] { "ilha", "estante" } },
            new[] { new[] { "mesa" }, new[] { "ilha", "cadeira" } },
            new[] { new[] { "bancada", "mesa" }, new[] { "ilha", "estante" } },
            new[] { new[] { "sofa", "poltrona" }, new[] { "cadeira", "mesa" } },
        };

        /// <summary>
        /// No anfitrião: o ponto da agenda do morador (no NavMesh, ao lado do móvel), para onde ele olha e a pose. O de fora, o
        /// quintal. Falso sem a obra da casa (ou sem chão andável perto do móvel nem do meio da casa).
        /// </summary>
        internal bool PontoDaAgenda(int h, int k, bool fora, int faixa, out Vector3 ponto, out float giro, out AtividadeDoNpc pose)
        {
            ponto = default;
            giro = 0f;
            pose = PoseDa(faixa, k, fora);
            var c = h >= 0 && h < Casas ? _casas[h] : null;
            if (c == null) return false;
            if (fora) return PontoDoQuintal(c, out ponto, out giro);
            if (c.obra == null || c.pronta == null || c.pronta.Casa == null) return false;
            int chave = faixa * 4 + k;
            if (c.pontos.TryGetValue(chave, out var guardado))
            {
                ponto = guardado.ponto;
                giro = guardado.giro;
                return true;
            }
            bool tem = faixa == 4 && k % 2 == 1 ? NaJanelaDaFrente(c, out ponto, out giro) : false;
            if (!tem) tem = NoMovel(c, k, faixa, pose, out ponto, out giro);
            // (só o achado fica guardado: sem o NavMesh ainda feito em volta, a próxima pergunta procura de novo)
            if (tem) c.pontos[chave] = (true, ponto, giro);
            return tem;
        }

        bool NoMovel(Casa c, int k, int faixa, AtividadeDoNpc pose, out Vector3 ponto, out float giro)
        {
            ponto = default;
            giro = 0f;
            var casa = c.pronta.Casa;
            var t = c.obra.transform;
            var achados = new List<PontoDeMovel>();
            foreach (var grupoDeTipos in MoveisDaFaixa[faixa])
            {
                foreach (var pm in casa.Moveis)
                {
                    if (pm.andar < 0 || pm.altura > 0.01f || string.IsNullOrEmpty(pm.tipo)) continue;
                    string tipo = pm.tipo.ToLowerInvariant();
                    if (tipo.Contains("banheiro") || tipo.Contains("hospital")) continue;
                    foreach (var quer in grupoDeTipos)
                        if (tipo.Contains(quer))
                        {
                            achados.Add(pm);
                            break;
                        }
                }
                if (achados.Count > 0) break;
            }
            // (16/12/2026, o conserto do Play, rodada 2: o D.06) a semente sem o posto: com o k nela, o "primeiro" mudava de posto
            // para posto, e dois da casa caíam no mesmo móvel (e no mesmo ponto: um não chegava nunca, empurrando o outro)
            var rnd = new System.Random(unchecked(LotesDaCidadeDoCla.SementeDe(c.h, c.geracao) * 17 + faixa * 131));
            // (cada posto num móvel diferente quando há mais de um; o primeiro pela semente)
            int primeiro = achados.Count > 0 ? rnd.Next(achados.Count) : 0;
            // (a rodada 2 do D.06) mais postos que móveis: o posto da segunda volta fica em outro lado do mesmo móvel
            int voltas = achados.Count > 0 ? k / achados.Count : 0;
            for (int i = 0; i < achados.Count; i++)
            {
                var pm = achados[(primeiro + k + i) % achados.Count];
                var alvo = t.TransformPoint(pm.centro);
                // (16/12/2026, o conserto do Play, TD1-6) o ponto no piso ao lado do móvel (o centro é o pé dele, no chão): o mais perto
                // podia cair em cima da cama (0,7 m acima do piso, uma ilha do NavMesh de onde o agente não sai); então, a frente e os lados
                bool direto = NavMesh.SamplePosition(alvo, out var noDireto, 1.6f, NavMesh.AllAreas) && Mathf.Abs(noDireto.position.y - alvo.y) <= 0.3f;
                bool achou = direto && voltas == 0;
                var hit = noDireto;
                if (!achou)
                {
                    var gm = Quaternion.Euler(0f, t.eulerAngles.y + pm.giro, 0f);
                    float fz = pm.tamanho.z * 0.5f + 0.45f, fx = pm.tamanho.x * 0.5f + 0.45f;
                    var lados = new[] { new Vector3(0f, 0f, fz), new Vector3(fx, 0f, 0f), new Vector3(-fx, 0f, 0f), new Vector3(0f, 0f, -fz) };
                    for (int j = 0; j < lados.Length; j++)
                        if (NavMesh.SamplePosition(alvo + gm * lados[(j + voltas) % lados.Length], out hit, 0.8f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - alvo.y) <= 0.3f
                            && (voltas == 0 || !direto || Vector3.Distance(hit.position, noDireto.position) >= 0.7f))
                        {
                            achou = true;
                            break;
                        }
                }
                if (!achou) continue;
                ponto = hit.position;
                giro = GiroPara(ponto, alvo, pose, t.eulerAngles.y + pm.giro);
                return true;
            }
            // sem o móvel: o meio da casa
            var meio = t.TransformPoint(casa.CentroDeDentro);
            meio.y = Mathf.Min(meio.y, t.position.y + 0.5f);
            if (!NavMesh.SamplePosition(meio, out var noMeio, 3f, NavMesh.AllAreas)) return false;
            var desvio = Quaternion.Euler(0f, k * 120f, 0f) * Vector3.forward * 0.9f;
            ponto = NavMesh.SamplePosition(noMeio.position + desvio, out var perto, 1f, NavMesh.AllAreas) ? perto.position : noMeio.position;
            giro = t.eulerAngles.y + 180f + k * 90f;
            return true;
        }

        // de pé virado para o móvel; sentado ou deitado, de costas para ele (sentando na beira)
        static float GiroPara(Vector3 de, Vector3 movel, AtividadeDoNpc pose, float giroDoMovel)
        {
            var d = movel - de;
            d.y = 0f;
            if (d.sqrMagnitude < 0.04f) return giroDoMovel;
            if (pose == AtividadeDoNpc.Sentado || pose == AtividadeDoNpc.Dormindo || pose == AtividadeDoNpc.Conversando) d = -d;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        // a janela da frente (a obra olha para o -z dela), no térreo: de pé, por dentro, olhando a rua
        static bool NaJanelaDaFrente(Casa c, out Vector3 ponto, out float giro)
        {
            ponto = default;
            giro = 0f;
            var casa = c.pronta.Casa;
            var t = c.obra.transform;
            float melhor = 0.5f;
            int achada = -1;
            for (int i = 0; i < casa.Janelas.Count; i++)
            {
                var jn = casa.Janelas[i];
                if (jn.peitoril.y > 2f) continue;   // (o térreo)
                float frente = -jn.fora.normalized.y;
                if (frente > melhor)
                {
                    melhor = frente;
                    achada = i;
                }
            }
            if (achada < 0) return false;
            var j = casa.Janelas[achada];
            var fora = new Vector3(j.fora.x, 0f, j.fora.y).normalized;
            var dentro = t.TransformPoint(new Vector3(j.peitoril.x, 0f, j.peitoril.z) - fora * 0.7f);
            dentro.y = t.TransformPoint(j.peitoril).y - 0.8f;
            if (!NavMesh.SamplePosition(dentro, out var hit, 1.2f, NavMesh.AllAreas)) return false;
            ponto = hit.position;
            var olhar = t.TransformDirection(fora);
            giro = Mathf.Atan2(olhar.x, olhar.z) * Mathf.Rad2Deg;
            return true;
        }

        // o quintal da frente: 1,2 m para o lado do pé da escada e 1,2 m para a rua, olhando a rua
        static bool PontoDoQuintal(Casa c, out Vector3 ponto, out float giro)
        {
            var lote = c.lote.Lote;
            var plano = c.lote.Plano;
            Vector2 entrada = plano != null && plano.Entrada.HasValue ? plano.Entrada.Value : new Vector2(0f, -lote.fundo * 0.5f + 3f);
            float lado = (c.h % 2 == 0 ? 1.2f : -1.2f);
            var noMapa = lote.NoMapa(entrada.x + lado, entrada.y - 1.2f);
            var lw = LakewoodNaCena.Instancia;
            float y = lw != null && lw.ChaoNoMapa != null ? lw.ChaoNoMapa.Altura(noMapa.x, noMapa.y) : c.lote.Altura;
            ponto = OrigemDeLakewood.NoMundo(new Vector3(noMapa.x, y, noMapa.y));
            if (NavMesh.SamplePosition(ponto, out var hit, 1f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - ponto.y) < 0.8f) ponto = hit.position;
            var frente = lote.Frente;
            giro = Mathf.Atan2(frente.x, frente.y) * Mathf.Rad2Deg;
            return true;
        }

        static Vector3 PontoDaPraca()
        {
            var q = LotesDaCidadeDoCla.NoMapa(LotesDaCidadeDoCla.MeioDaPraca);
            var lw = LakewoodNaCena.Instancia;
            float y = lw != null && lw.ChaoNoMapa != null ? lw.ChaoNoMapa.Altura(q.x, q.y) : 0f;
            return OrigemDeLakewood.NoMundo(new Vector3(q.x, y, q.y));
        }

        // ------------------------------------------------------------------ a conquista (PedreiraDoMundo.Conquista.cs pergunta)

        /// <summary>Cada casa com gente tem pelo menos um morto (a casa "caída"); quantas caíram e quantas têm gente.</summary>
        internal bool TodasAsCasasCaidas(out int caidas, out int comGente)
        {
            caidas = comGente = 0;
            if (!_casasProntas) return false;
            foreach (var c in _casas)
            {
                if (c == null || c.moram <= 0) continue;
                comGente++;
                if ((_mortos & (0xF << (c.h * 4))) != 0) caidas++;
            }
            return comGente > 0 && caidas == comGente;
        }

        /// <summary>No anfitrião, na conquista: as casas seguram o fogo e saem do combate; quantos vivos (nos bits) sobram.</summary>
        internal int NeutralizarAsCasas()
        {
            int vivos = 0;
            foreach (var c in _casas)
            {
                if (c == null) continue;
                for (int k = 0; k < c.moram; k++) if (!Morto(c.h, k)) vivos++;
                if (c.grupo == null) continue;
                c.grupo.segurarFogoAte = float.MaxValue;
                c.grupo.inimigo = null;
                c.grupo.estado = EstadoDoGrupo.Explorando;
                c.emCombate = false;
                foreach (var s in c.gente) if (s != null) s.RefazerAAgenda();
            }
            return vivos;
        }

        /// <summary>
        /// (15/12/2026, a Parte C, lote 3, onda 2: o F12) No anfitrião: os moradores vivos (pelos bits) e os presentes na cena agora
        /// (a plateia da arena sai dos vivos que não estão na cena). Zero com as casas ainda não prontas.
        /// </summary>
        internal int VivosParaAPlateia(out int presentes)
        {
            presentes = 0;
            if (!PrepararAsCasas()) return 0;
            ContarOsMortos();
            presentes = PresentesNoTotal();
            int vivos = 0;
            foreach (var c in _casas)
            {
                if (c == null) continue;
                for (int k = 0; k < c.moram; k++) if (!Morto(c.h, k)) vivos++;
            }
            return vivos;
        }

        // ------------------------------------------------------------------ o F1 (as ações 192–198)

        /// <summary>No anfitrião (a ação 192): cada casa no log; o resumo curto de volta.</summary>
        internal string Relatorio()
        {
            if (!PrepararAsCasas()) return "As casas ainda não estão prontas (o chão ou o mundo).";
            ContarOsMortos();
            var sb = new StringBuilder();
            float hora = CicloDoDia.Hora;
            int faixa = FaixaDaHora(hora);
            int presentes = PresentesNoTotal(), guardas = PedreiraDoMundo.Guardas.Count, vivos = 0, moram = 0;
            sb.Append($"[Morador] {hora:00.0} h (a faixa {faixa}), dia {CicloDoDia.Dia}; o teto: {guardas} guarda(s) + {presentes} morador(es) = {guardas + presentes}/{RegrasDoLote3.TetoDoCla}; na fila {_fila.Count}.\n");
            foreach (var c in _casas)
            {
                if (c == null) continue;
                int mortos = 0;
                for (int k = 0; k < c.moram; k++) if (Morto(c.h, k)) mortos++;
                moram += c.moram;
                vivos += c.moram - mortos;
                float d = GrupoDeSobreviventes.PertoDeUmJogador(c.meio);
                string obra = c.obra == null ? "a obra fora" : ObraMontada(c, Time.time) ? "a obra montada" : "a obra montando";
                string grupo = c.grupo == null ? "sem grupo" : $"{(c.grupo.estado == EstadoDoGrupo.Combate ? "em combate" : "calma")}, o fogo {(Time.time < c.grupo.segurarFogoAte ? "segurado" : "solto")}";
                sb.Append($"  casa {c.h + 1}{(c.h == LotesDaCidadeDoCla.CasaDoChefe ? " (o chefe)" : "")}: moram {c.moram}, mortos {mortos}{(_dias[c.h] > 0 ? $" (enche no dia {_dias[c.h]})" : "")}; "
                    + $"o jogador a {d:0} m; {obra}; {grupo}; {c.corpos.Count} corpo(s)\n");
                foreach (var s in c.gente) if (s != null) sb.Append("    ").Append(s.ResumoDoMorador()).Append('\n');
            }
            Debug.Log(sb.ToString().TrimEnd());
            return $"Casas: {vivos}/{moram} vivos, {presentes} presentes; o teto {guardas + presentes}/{RegrasDoLote3.TetoDoCla} (o log tem cada casa).";
        }

        /// <summary>No anfitrião (as ações 194 e 197): mata os vivos da casa h (todos, ou só o primeiro); quantos morreram.</summary>
        internal int MatarNoTeste(int h, bool soUm)
        {
            if (!PrepararAsCasas() || h < 0 || h >= Casas || _casas[h] == null) return 0;
            ContarOsMortos();
            var c = _casas[h];
            int n = 0;
            for (int k = 0; k < c.moram; k++)
            {
                if (Morto(h, k)) continue;
                var s = c.gente[k];
                if (s != null && !s.Morto) s.MatarNoTeste();
                if (s != null && s.Morto)
                {
                    c.gente[k] = null;
                    c.corpos.Add(s);
                }
                MarcarOMorto(c, k, s != null ? "morto pelo F1" : "morto pelo F1 (sem ter nascido)");
                n++;
                if (soUm) break;
            }
            return n;
        }

        /// <summary>No anfitrião (a ação 193): a agenda de todos é refeita (a hora mudou de uma vez).</summary>
        internal void RefazerAsAgendas()
        {
            foreach (var c in _casas)
                if (c != null)
                    foreach (var s in c.gente) if (s != null) s.RefazerAAgenda();
        }

        /// <summary>A linha do painel do F1.</summary>
        internal string Linha()
        {
            if (!_casasProntas) return "Moradores: as casas ainda não prontas.";
            int vivos = 0, moram = 0, combate = 0;
            foreach (var c in _casas)
            {
                if (c == null) continue;
                moram += c.moram;
                for (int k = 0; k < c.moram; k++) if (!Morto(c.h, k)) vivos++;
                if (c.grupo != null && c.grupo.estado == EstadoDoGrupo.Combate) combate++;
            }
            int presentes = PresentesNoTotal();
            return $"Moradores: {vivos}/{moram} vivos, {presentes} presentes (o teto {PedreiraDoMundo.Guardas.Count + presentes}/{RegrasDoLote3.TetoDoCla}); {combate} casa(s) em combate.";
        }

        static int Bits(int m)
        {
            int n = 0;
            for (; m != 0; m &= m - 1) n++;
            return n;
        }
    }
}
