using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Fauna
{
    /// <summary>
    /// A colheita da mata (06/12/2026, Docs/31-A-Vegetacao-Nova.md, a etapa 6): os mirtilos, os cachos de cogumelos nos
    /// troncos caídos e os cogumelos do chão (<see cref="ColheitaDoMundo"/>), no molde do lixo revirado (FaunaDoMundo.Lixo.cs):
    /// <list type="bullet">
    /// <item>segurar E no ponto (<see cref="ColheitaNaMira"/>) pede ao anfitrião (JogadorRede.PedirColher), que confere a chave,
    /// a distância e se alguém já colheu, e dá o que se colhe: o mirtilo, 2 a 4 punhados; o cacho do tronco, 1 ou 2 cogumelos;
    /// o cogumelo do chão, 1; a Amanita, 1 Amanita (o texto não diz que é venenosa). O que não cabe na mochila cai aos pés;</item>
    /// <item>o anfitrião guarda cada colhido com a hora do relógio do jogo (<see cref="HorasDoJogo"/>), para a rebrota que vem
    /// depois; a lista vai aos clientes pela mensagem "ZCC.Colhidos": inteira a quem pede, e só o que mudou a quem já pediu;</item>
    /// <item><b>a entrada tardia.</b> O lixo manda a lista uma vez, pela presença na lista de pessoas, e ela se perde se o
    /// cliente ainda não tem a fauna (a <see cref="VigiaDaFauna"/> a cria depois, quando o mundo dele fica pronto). Aqui é o
    /// cliente que pede (JogadorRede.PedirColhidos), depois de ligar o recebimento, e repete até a lista chegar; o anfitrião
    /// só responde ao pedido e só manda as diferenças a quem já recebeu a lista.</item>
    /// </list>
    /// Sem mudar o FaunaDoMundo.cs: a <see cref="VigiaDaColheita"/> (uma só, de pé o jogo inteiro) liga a colheita em cada
    /// fauna que nasce, desliga na que sai e chama o quadro dela.
    /// </summary>
    public sealed partial class FaunaDoMundo
    {
        const string NomeDosColhidos = "ZCC.Colhidos";
        /// <summary>Até onde (m, no plano) o anfitrião aceita o pedido de colher, e a diferença de altura.</summary>
        public const float AlcanceDaColheita = 2.8f, AlturaDaColheita = 2.5f;
        /// <summary>O XP de colher (o motivo "coleta").</summary>
        public const int XpDaColheita = 1;

        // a mensagem: o que ela traz (a lista inteira, que substitui a de antes; as chaves colhidas agora; as que rebrotaram)
        const byte ColhidosTudo = 0, ColhidosMais = 1, ColhidosMenos = 2;

        // no anfitrião: a chave e a hora do jogo da colheita (para a rebrota)
        readonly Dictionary<uint, double> _colhidosNaHora = new Dictionary<uint, double>();
        // em todas as máquinas: as chaves colhidas (no anfitrião, as mesmas do dicionário)
        readonly HashSet<uint> _colhidos = new HashSet<uint>();
        // no anfitrião: os clientes que já receberam a lista inteira (só eles recebem as diferenças)
        readonly HashSet<ulong> _comOsColhidos = new HashSet<ulong>();
        readonly List<ulong> _saidosDaColheita = new List<ulong>();
        readonly List<uint> _umColhido = new List<uint>(1);
        float _proximaLimpezaDaColheita;
        // no cliente: a lista inteira já chegou; quando pedir de novo
        bool _colhidosRecebidos;
        float _proximoPedidoDosColhidos;
        int _pedidosDosColhidos;
        bool _colheitaLigada;

        /// <summary>
        /// Os colhidos guardados no anfitrião quando a fauna sai (e o que o save trouxer: <see cref="RestaurarColheita"/>),
        /// para voltar com a fauna nova no mesmo Play. A chave e a hora do jogo da colheita.
        /// </summary>
        public static Dictionary<uint, double> ColhidosGuardados;

        /// <summary>
        /// A cena do mundo de onde os <see cref="ColhidosGuardados"/> vieram (06/12/2026, a revisão da Docs/31-A-Vegetacao-Nova.md):
        /// a fauna nova só os pega se nasceu na mesma cena (a mesma partida: o F1, a fauna recriada). Voltar ao menu e carregar
        /// outro save ou outro personagem carrega a cena de novo, com outro handle, e os colhidos da partida anterior são
        /// esquecidos (as chaves são a posição no mapa: marcariam o mesmo lugar em outro mundo). O estático sobrevive ao Play
        /// inteiro numa build (o SubsystemRegistration só roda ao abrir). O default (nenhuma cena) vale para a próxima fauna:
        /// é o que o save trouxe (<see cref="RestaurarColheita"/>) antes de ela nascer. Os colhidos ainda não vão para o save
        /// (o MundoSalvo não tem a lista): fechar e abrir o jogo os perde.
        /// </summary>
        static Scene CenaDosGuardados;
        // a cena desta fauna, guardada ao ligar (ao desligar ela já foi destruída)
        Scene _cenaDaColheita;

        /// <summary>Em cada máquina: os colhidos mudaram (alguém colheu; a lista chegou; a fauna nasceu ou saiu).</summary>
        public static event Action ColheitaMudou;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAColheita()
        {
            ColhidosGuardados = null;
            CenaDosGuardados = default;
            ColheitaMudou = null;
        }

        /// <summary>Este ponto (a chave: <see cref="Mundo.ChaveDaColheita"/>) já foi colhido (em qualquer máquina). Falso sem a fauna.</summary>
        public static bool Colhido(uint chave) => Instancia != null && Instancia._colhidos.Contains(chave);

        /// <summary>Esta máquina já sabe o que foi colhido (o anfitrião, sempre; o cliente, depois que a lista chegou).</summary>
        public static bool ColhidosConhecidos => Instancia != null && (Instancia._servidor || Instancia._colhidosRecebidos);

        /// <summary>Quantos pontos já foram colhidos (o F1).</summary>
        public static int QuantosColhidos => Instancia != null ? Instancia._colhidos.Count : 0;

        // ------------------------------------------------------------------ o save (no anfitrião)

        /// <summary>Os colhidos para o save do mundo (a chave e a hora do jogo). Uma cópia.</summary>
        public static Dictionary<uint, double> ColheitaParaSalvar()
        {
            var f = Instancia;
            if (f == null || !f._servidor)
                return ColhidosGuardados != null ? new Dictionary<uint, double>(ColhidosGuardados) : new Dictionary<uint, double>();
            return new Dictionary<uint, double>(f._colhidosNaHora);
        }

        /// <summary>O save carregou: os colhidos voltam (agora, ou quando a fauna nascer), e a lista nova vai a todos.</summary>
        public static void RestaurarColheita(IDictionary<uint, double> colhidos)
        {
            ColhidosGuardados = colhidos != null ? new Dictionary<uint, double>(colhidos) : null;
            CenaDosGuardados = default;   // (vale para a fauna de agora ou para a próxima que nascer)
            var f = Instancia;
            if (f == null || !f._servidor) return;
            f.RestaurarOsColhidos();
            foreach (ulong c in f._comOsColhidos) f.MandarColhidos(c, ColhidosTudo, f._colhidos);
            ColheitaMudou?.Invoke();
        }

        void RestaurarOsColhidos()
        {
            _colhidosNaHora.Clear();
            _colhidos.Clear();
            if (ColhidosGuardados == null) return;
            foreach (var kv in ColhidosGuardados)
            {
                _colhidosNaHora[kv.Key] = kv.Value;
                _colhidos.Add(kv.Key);
            }
        }

        // ------------------------------------------------------------------ ligar e desligar (pela VigiaDaColheita)

        // a fauna nasceu: no anfitrião, os colhidos guardados; no cliente, o recebimento da lista (antes de pedir)
        void LigarAColheita()
        {
            if (_colheitaLigada) return;
            _colheitaLigada = true;
            var nm = NetworkManager.Singleton;
            _cenaDaColheita = gameObject.scene;
            if (_servidor)
            {
                // os guardados de outra partida (outra cena do mundo) não valem aqui
                if (ColhidosGuardados != null && CenaDosGuardados != default(Scene) && CenaDosGuardados != _cenaDaColheita)
                    ColhidosGuardados = null;
                RestaurarOsColhidos();
            }
            else
            {
                nm?.CustomMessagingManager?.RegisterNamedMessageHandler(NomeDosColhidos, AoReceberColhidos);
                _colhidosRecebidos = false;
                _proximoPedidoDosColhidos = 0f;
                _pedidosDosColhidos = 0;
            }
            ColheitaMudou?.Invoke();
        }

        // a fauna saiu (já destruída: só os campos e a rede, nada da Unity nela)
        void DesligarAColheita()
        {
            if (!_colheitaLigada) return;
            _colheitaLigada = false;
            var nm = NetworkManager.Singleton;
            if (!_servidor) nm?.CustomMessagingManager?.UnregisterNamedMessageHandler(NomeDosColhidos);
            else
            {
                ColhidosGuardados = new Dictionary<uint, double>(_colhidosNaHora);
                CenaDosGuardados = _cenaDaColheita;
            }
            ColheitaMudou?.Invoke();
        }

        // a cada quadro: o cliente pede a lista até ela chegar; o anfitrião esquece quem saiu da partida
        void AtualizarColheita(float agora)
        {
            if (!_servidor)
            {
                if (_colhidosRecebidos || agora < _proximoPedidoDosColhidos) return;
                var eu = JogadorRede.Local;
                if (eu == null || !eu.IsSpawned) return;
                eu.PedirColhidos();
                _pedidosDosColhidos++;
                // (sem resposta: o anfitrião ainda sem a fauna; pede de novo, mais devagar depois das primeiras)
                _proximoPedidoDosColhidos = agora + (_pedidosDosColhidos < 5 ? 1f : 4f);
                return;
            }
            if (agora < _proximaLimpezaDaColheita || _comOsColhidos.Count == 0) return;
            _proximaLimpezaDaColheita = agora + 3f;
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening) return;
            _saidosDaColheita.Clear();
            foreach (ulong c in _comOsColhidos) if (!nm.ConnectedClients.ContainsKey(c)) _saidosDaColheita.Add(c);
            foreach (ulong c in _saidosDaColheita) _comOsColhidos.Remove(c);
        }

        // ------------------------------------------------------------------ a rede

        /// <summary>Só no anfitrião: o cliente pediu a lista inteira dos colhidos (ao conectar, e até receber).</summary>
        internal void MandarColhidosPara(ulong cliente)
        {
            if (!_servidor || cliente == NetworkManager.ServerClientId) return;
            if (MandarColhidos(cliente, ColhidosTudo, _colhidos)) _comOsColhidos.Add(cliente);
        }

        // (a lista inteira vai mesmo vazia: é ela que diz ao cliente que já sabe)
        bool MandarColhidos(ulong cliente, byte op, ICollection<uint> quais)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || nm.CustomMessagingManager == null) return false;
            if (op != ColhidosTudo && quais.Count == 0) return true;
            int tamanho = sizeof(byte) + sizeof(int) + quais.Count * sizeof(uint);
            using var w = new FastBufferWriter(tamanho, Allocator.Temp, tamanho + 64);
            w.WriteValueSafe(op);
            w.WriteValueSafe(quais.Count);
            foreach (uint k in quais) w.WriteValueSafe(k);
            nm.CustomMessagingManager.SendNamedMessage(NomeDosColhidos, cliente, w, NetworkDelivery.ReliableFragmentedSequenced);
            return true;
        }

        void AoReceberColhidos(ulong remetente, FastBufferReader r)
        {
            r.ReadValueSafe(out byte op);
            r.ReadValueSafe(out int n);
            if (n < 0 || n > (r.Length - r.Position) / sizeof(uint)) return;
            if (op == ColhidosTudo) _colhidos.Clear();
            for (int k = 0; k < n; k++)
            {
                r.ReadValueSafe(out uint chave);
                if (op == ColhidosMenos) _colhidos.Remove(chave);
                else _colhidos.Add(chave);
            }
            if (op == ColhidosTudo) _colhidosRecebidos = true;
            ColheitaMudou?.Invoke();
        }

        // no anfitrião: marca e conta a quem já tem a lista
        void MarcarColhido(uint chave)
        {
            _colhidosNaHora[chave] = HorasDoJogo;
            if (!_colhidos.Add(chave)) return;
            _umColhido.Clear();
            _umColhido.Add(chave);
            foreach (ulong c in _comOsColhidos) MandarColhidos(c, ColhidosMais, _umColhido);
            ColheitaMudou?.Invoke();
        }

        /// <summary>
        /// Só no anfitrião: o ponto rebrota (a rebrota pelo tempo vem depois; o F1 pode usar). Os clientes que têm a lista
        /// ficam sabendo.
        /// </summary>
        public void Rebrotar(uint chave)
        {
            if (!_servidor || !_colhidos.Remove(chave)) return;
            _colhidosNaHora.Remove(chave);
            _umColhido.Clear();
            _umColhido.Add(chave);
            foreach (ulong c in _comOsColhidos) MandarColhidos(c, ColhidosMenos, _umColhido);
            ColheitaMudou?.Invoke();
        }

        // ------------------------------------------------------------------ colher (no anfitrião)

        /// <summary>
        /// Só no anfitrião: o jogador colhe o ponto da chave. Confere que ele existe, a distância (até
        /// <see cref="AlcanceDaColheita"/> m no plano e <see cref="AlturaDaColheita"/> m de altura) e se alguém já colheu (o
        /// aviso só para quem pediu); sorteia, entrega (o que não cabe cai aos pés), dá o XP e avisa.
        /// </summary>
        internal void Colher(JogadorRede j, uint chave)
        {
            if (!_servidor || j == null) return;
            if (!ColheitaDoMundo.Achar(chave, out var p)) return;
            Vector3 pes = j.transform.position;
            if (Vector3.Distance(Plano3(pes), Plano3(p.posicao)) > AlcanceDaColheita || Mathf.Abs(pes.y - p.posicao.y) > AlturaDaColheita) return;
            var inv = j.Inventario;
            if (inv == null) return;
            if (_colhidos.Contains(chave))
            {
                inv.AvisarDono("Alguém já colheu aqui.");
                return;
            }
            MarcarColhido(chave);
            Item item;
            int n;
            switch (p.tipo)
            {
                case TipoDeColheita.Mirtilo: item = Item.PunhadoDeMirtilos; n = UnityEngine.Random.Range(2, 5); break;
                case TipoDeColheita.CachoDoTronco: item = Item.Cogumelos; n = UnityEngine.Random.Range(1, 3); break;
                case TipoDeColheita.Amanita: item = Item.Amanita; n = 1; break;
                default: item = Item.Cogumelos; n = 1; break;
            }
            int sobrou = DarDaColheita(inv, j, item, n);
            inv.GanharXp(XpDaColheita, "coleta");
            // (a Amanita não se identifica: "+1 cogumelo", como a do chão)
            string texto = p.tipo == TipoDeColheita.Mirtilo
                ? (n == 1 ? "+1 punhado de mirtilos" : $"+{n} punhados de mirtilos")
                : (n == 1 ? "+1 cogumelo" : $"+{n} cogumelos");
            inv.AvisarDono(texto + (sobrou > 0 ? " (sem lugar: ficou aos seus pés)" : ""));
        }

        // entrega (em pilha, ou um a um se o item não empilha); devolve quantos caíram aos pés
        static int DarDaColheita(InventarioJogador inv, JogadorRede quem, Item item, int qtd)
        {
            if (qtd <= 0) return 0;
            if (Itens.EmPilha(item)) return Dar(inv, quem, item, qtd);
            int sobra = 0;
            for (int k = 0; k < qtd; k++)
            {
                if (inv != null && inv.Receber(item)) continue;
                sobra++;
                ItensNoMundo.Instancia?.Criar(item, quem.transform.position + quem.transform.forward * 0.6f, quem.transform.eulerAngles.y + 30f + 25f * k);
            }
            return sobra;
        }

        // ------------------------------------------------------------------ a vigia

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void PorAVigiaDaColheita()
        {
            if (UnityEngine.Object.FindAnyObjectByType<VigiaDaColheita>() != null) return;
            var go = new GameObject("Colheita (vigia)");
            DontDestroyOnLoad(go);
            go.AddComponent<VigiaDaColheita>();
        }

        /// <summary>
        /// Liga a colheita em cada <see cref="FaunaDoMundo"/> que nasce e desliga na que sai (sem mexer no Awake, no OnDestroy
        /// e no Update dela, no FaunaDoMundo.cs), e chama o quadro da colheita. Uma só, de pé o jogo inteiro (como a
        /// <see cref="VigiaDaFauna"/>).
        /// </summary>
        public sealed class VigiaDaColheita : MonoBehaviour
        {
            FaunaDoMundo _ligada;

            void Update()
            {
                var f = Instancia;
                // (a comparação de referência: a fauna destruída é "== null" para a Unity, mas ainda é outra)
                if (!ReferenceEquals(f, _ligada))
                {
                    if (!ReferenceEquals(_ligada, null)) _ligada.DesligarAColheita();
                    _ligada = f;
                    if (f != null) f.LigarAColheita();
                }
                else if (!ReferenceEquals(_ligada, null) && _ligada == null)
                {
                    // destruída e sem outra no lugar
                    _ligada.DesligarAColheita();
                    _ligada = null;
                }
                if (f != null) f.AtualizarColheita(Time.time);
            }

            void OnDestroy()
            {
                if (!ReferenceEquals(_ligada, null)) _ligada.DesligarAColheita();
                _ligada = null;
            }
        }
    }
}
