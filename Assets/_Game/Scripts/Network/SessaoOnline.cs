using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace ZombieCityCleaner.Network
{
    /// <summary>
    /// Entrada na partida. Hospedar cria uma partida privada de até 4 jogadores pelo Relay da Unity e mostra o
    /// código; entrar usa esse código. O pacote de multiplayer liga o Netcode sozinho (o anfitrião vira host).
    /// O modo local (IP direto, sem Relay) serve para testar sem internet ou jogar em rede local.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public class SessaoOnline : MonoBehaviour
    {
        public const int MaxJogadores = 4;
        public const ushort PortaLocal = 7777;

        public enum Estado { Desconectado, Conectando, Conectado }

        public static SessaoOnline Instancia { get; private set; }

        public Estado Atual { get; private set; }
        public string Codigo { get; private set; }
        public string Erro { get; private set; }
        public bool Local { get; private set; }
        // (no jogo local por IP, sem a sessão online, quem entrava via "0/4": a lista de conectados só existe no anfitrião;
        // ali conta os jogadores que chegaram, 02/11/2026)
        public int Jogadores => _sessao != null ? _sessao.PlayerCount
            : _rede != null && _rede.IsServer ? _rede.ConnectedClientsIds.Count : Player.JogadorRede.Todos.Count;

        NetworkManager _rede;
        ISession _sessao;

        /// <summary>
        /// A versão da rede (05/11/2026, o corpo do jogador: o estado e os RPCs do jogador mudaram). Duas cópias do jogo com
        /// versões diferentes não se conectam (o NGO recusa). Suba a cada mudança no que vai pela rede.
        /// </summary>
        public const ushort VersaoDaRede = 49;   // (49 (16/12/2026): os 6 peixes místicos novos (o item 236, a espécie nas cores e no RPC da pesca, o caderno de 36 e os místicos do dia no CicloDoDia) e o peixe de mais de 40 kg nas duas mãos; 48 (16/12/2026): as 5 varas de pesca (os itens 237 a 240, as receitas novas no fim da lista e o nível da vara no sorteio e na briga do peixe); 47 (16/12/2026): a build v19 do lote 3 da Parte C (o Fort Crowley, a cidade do clã, a casa de força, a arena, a feira e a régua), para não juntar quem tem a v18; 46 (12/12/2026): a Parte C, lote 3: a NetworkVariable do lote 3 no SobreviventesDoMundo (a arena e o gerador), o Rpc do galão, os bits do soldado no especial do Oco; 45 (11/12/2026): a Parte C, lote 2 (os relatórios das invasões e as bases aliadas: as 2 NetworkList e os 2 Rpcs da conversa das bases no SobreviventesDoMundo); 44 (11/12/2026): a Parte C, lote 1: os estados dos lugares e as caixas reviradas no SobreviventesDoMundo; o Rpc da caixa no JogadorRede; a aba Lugares do F1; 43 (10/12/2026): o Docs/32 inteiro (etapas 1 a 4: as regiões, o modo e as vagas dos carros; a Parte B: as listas da mata, dos candidatos e das fichas, _atividade e _partindo no Sobrevivente); 42: o machado em 3ª pessoa, 06/12/2026, Docs/30: o JogadorRede.GolpeDoPreso e o MachadadaRpc; 41: o machado na madeira, 05/12/2026, Docs/30: o entalhe com o ângulo e a altura (o GolpeNaArvoreRpc e o EntalheRpc), a lista dos tocos e a dos machados cravados, o TroncoNoChao com o corte, a dobra, o começo e a divisa (o GolpeNoTroncoRpc com o ponto), o JogadorRede.MachadoPreso e o PuxaoRpc, o RPC de largar o machado preso no InventarioJogador; 40: as mortes do Mixamo, a etapa 3, 29/11/2026: o GolpeQueMatou na vida do jogador; e a etapa 4: a recarga do corpo do jogador e do NPC (os RecargaRpc); e a etapa 5: o estado Devorando do zumbi; 39: o Brutamonte do Mixamo, a etapa 2, 29/11/2026: o byte dele com a fase em 4 bits e a vida em 4 (as fases novas: o salto, o tapa, os músculos e o giro) e o RPC do salto no F1; 38: o ataque dos rebeldes, os ajustes de 29/11/2026: a reação de dor dos NPCs do bunker (o ApanhouRpc no Sobrevivente; o ApanhouDeJogadorRpc e o ApanhouRpc no CorpoDoMorador); a etapa 4: o fogo e a explosão do carro (a NetworkVariable da queima e o RPC da batida forte no Carro) e o tamanho no RPC do estouro (a explosão geral) nas ConstrucoesNoMundo; a etapa 3: o giro do tronco do NPC sentado (atirando pela janela) no Sobrevivente; a etapa 2: o NPC sentado no carro (o carro e o lugar no Sobrevivente), os lugares dos NPCs e o carro dos rebeldes no Carro; a etapa 1: as NetworkVariables da tentativa e da falha e os RPCs da legenda e da volta ao checkpoint na MundoDeLakewood, e a fase nova da campanha, 28/11/2026; 37: o PorMelhoriaRpc e o TirarMelhoriaRpc com a mesa dita pelo cliente, 25/11/2026, a revisão; o CriarRpc do InventarioJogador com a mesa perto, na palavra do cliente (a mesa de uma casa só existe perto dele), 25/11/2026, a revisão; o caderno do P (os zumbis vistos e os bichos caçados no ProgressoDoPersonagem), 25/11/2026; a conversa com os moradores (a FalaDoMorador e o RPC no CorpoDoMorador), 25/11/2026; o tutorial do Gus, os RPCs do machado e da conversa com ele na MundoDeLakewood, e as receitas aprendidas no progresso do personagem, 25/11/2026; o caderno das missões, as NetworkVariables da campanha (a fase, a submissão e os números) e o RPC de concluir pela conversa na MundoDeLakewood, os NPCs do Dia 0 parados na conversa (a lista das pausas e o RPC na DiaZeroDaPartida) e o RPC da conversa com o Capitão, 25/11/2026; 36: a primeira missão depois dos 5 anos, as NetworkVariables da missão e o RPC da escolta do Capitão na MundoDeLakewood, 24/11/2026; e, no mesmo dia, a base (o núcleo, o muro e o portão de toras, os troféus, as receitas novas e o RPC de desmontar), os recipientes do lixo e dos zumbis (o tipo e a origem na MochilaNoChao) e o RPC de abrir o saque no JogadorRede; 35: o lixo revirado e o guaxinim na caçamba, os RPCs de revirar o lixo e do susto do bicho no JogadorRede, a mensagem ZCC.LixoRevirado e os sons da lata tombando e do susto, 23/11/2026; 34: a fuga do Lakewood, as NetworkVariables da fuga na MundoDeLakewood e o RPC do F1, 23/11/2026; 33: o Dia 0 no Lakewood, o DiaZeroDaPartida no Mundo (Lakewood), a NetworkVariable do Dia 0 da MundoDeLakewood e o RPC do F1, 22/11/2026; 32: a época do Lakewood, a NetworkVariable do MundoDeLakewood, e o RPC do F1, 22/11/2026; 31: a fogueira, as etapas 1 e 2: o JogadorRede.SentadoNoChao, o RPC da lenha na portátil e o assar, com a lista e os RPCs dele e os itens Espeto e Panela, e a etapa 3: o JogadorRede.SalmaoNaLanca, o RPC de tirar e o item Salmao, e a etapa 4: o JogadorRede.Tocando e os instrumentos, 18/11/2026; 30: a proteção do jogador, as NetworkVariables NaProtecao e Inclinacao do JogadorRede, 18/11/2026; 29: as árvores caídas (a lista na rede e os RPCs do tronco), os gravetos (o item 139), trocar de lugar no carro e no caiaque (Ctrl+número) e a pose dos sobreviventes na proteção (agachado e inclinado), 18/11/2026; 28: os chefes (o tipo Chefe dos zumbis: a ação no byte do especial, a vida no da pedra, o frenesi no do equilíbrio) e os RPCs do agarrão do chefe, 15/11/2026; 27: a etapa 5 da fauna: o bicho sentado (o urso comendo o salmão, os filhotes junto), 13/11/2026; 26: a represa dos castores na mensagem das casas (o giro e a largura) e os sons do lixo (a sacola, o remexer, a caçamba), 13/11/2026; 25: a noite da fauna (a etapa 4): o cheiro do gambá e o veneno da cascavel nos jogadores (as NetworkVariables) e os sons novos, 12/11/2026; 24: a água da fauna (a etapa 3): as casas dos bichos (ZCC.FaunaCasas), o bit de carregando, os sons novos e o bagre (o item 138), 12/11/2026; 23: os predadores da fauna, o som dos bichos na rede (ZCC.FaunaSom) e o RPC do empurrão do bicho, 12/11/2026; 22: a fauna, os RPCs do acerto no bicho e de carnear e os itens da caça, 12/11/2026; 21: o tiro na cerca de fogo, o RPC do tiro e o do estouro do galão, a roupa molhada (InventarioJogador.Molhado) e o ramo Atleta (5 nós novos na árvore), 12/11/2026; 20: as barricadas de tábuas e a Fortaleza, a etapa 5b: o vão, o tamanho e os bits na Construcao, a receita e os RPCs de pregar, desmontar, consertar e do golpe, 11/11/2026; 19: as armadilhas, a etapa 5a: o nível do Armadilheiro na Construcao, as receitas e o RPC delas, 11/11/2026; 18: o fogo, a etapa 4: as receitas novas, o arremesso do molotov, o reabastecer do lampião e as áreas de fogo, 11/11/2026; 17: a proteção de sucata, a InventarioJogador.Protecao, os RPCs dela e o personagem com ela, 11/11/2026; 16: as melhorias das armas de sucata, os RPCs de pôr e tirar, 10/11/2026; 15: o giro do olhar sentado, JogadorRede.GiroSentado, 10/11/2026; 14: os painéis de metal desmontados, 09/11/2026; 13: as armas de sucata, as munições e a sucata, 09/11/2026; 12: a árvore de habilidades nova, com os níveis, 09/11/2026; 11: os cortes dos lados da árvore, 07/11/2026; 2: a infecção; 3: o curativo no amigo e a pose; 4: a mente; 5: o desmaio; 6: o sono e o calmante; 7: a árvore de habilidades; 8: o fôlego, o caiaque, a pesca e as árvores cortadas, 06/11/2026; 9: a boia da pesca para todos e o remo do caiaque, 07/11/2026; 10: o zumbi sem cabeça que ainda anda, 07/11/2026)

        void Awake()
        {
            Instancia = this;
            _rede = GetComponent<NetworkManager>();
            if (_rede != null && _rede.NetworkConfig != null) _rede.NetworkConfig.ProtocolVersion = VersaoDaRede;
        }

        // chegou a entrar na partida (a conexão foi aceita): sem isso, a queda é a recusa da versão
        bool _entrou;

        void OnEnable()
        {
            _rede.OnClientStopped += AoParar;
            _rede.OnClientConnectedCallback += AoConectar;
        }

        void OnDisable()
        {
            _rede.OnClientStopped -= AoParar;
            _rede.OnClientConnectedCallback -= AoConectar;
        }

        void AoConectar(ulong id)
        {
            if (id == _rede.LocalClientId) _entrou = true;
        }

        void AoParar(bool eraHost)
        {
            // O anfitrião saiu ou a conexão caiu: volta para o menu.
            if (Atual == Estado.Desconectado) return;
            if (!eraHost)
                Erro = !_entrou
                    ? "Não deu para entrar na partida (o anfitrião não respondeu, ou os dois jogos estão em versões diferentes)."
                    : "A partida acabou (o anfitrião saiu ou a conexão caiu).";
            _entrou = false;
            _sessao = null;
            Atual = Estado.Desconectado;
            Codigo = null;
            Local = false;
        }

        // Cada cópia do jogo entra com um perfil anônimo próprio: duas cópias no mesmo PC não podem usar a mesma conta.
        static async Task PrepararServicos()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync(new InitializationOptions().SetProfile("p" + Guid.NewGuid().ToString("N").Substring(0, 10)));
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public async void Hospedar()
        {
            if (Atual != Estado.Desconectado) return;
            await Executar(async () =>
            {
                await PrepararServicos();
                var opcoes = new SessionOptions { MaxPlayers = MaxJogadores, IsPrivate = true }.WithRelayNetwork();
                _sessao = await MultiplayerService.Instance.CreateSessionAsync(opcoes);
                Codigo = _sessao.Code;
            });
        }

        public async void Entrar(string codigo)
        {
            if (Atual != Estado.Desconectado) return;
            codigo = (codigo ?? "").Trim().ToUpperInvariant();
            if (codigo.Length == 0)
            {
                Erro = "Digite o código da partida.";
                return;
            }
            await Executar(async () =>
            {
                await PrepararServicos();
                _sessao = await MultiplayerService.Instance.JoinSessionByCodeAsync(codigo);
                Codigo = _sessao.Code;
            });
        }

        public void HospedarLocal()
        {
            if (Atual != Estado.Desconectado) return;
            _rede.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", PortaLocal, "0.0.0.0");
            Erro = null;
            Local = true;
            Codigo = "LOCAL";
            Atual = _rede.StartHost() ? Estado.Conectado : Estado.Desconectado;
            if (Atual == Estado.Desconectado) Erro = $"Não deu para abrir a porta {PortaLocal}.";
        }

        public void EntrarLocal(string ip)
        {
            if (Atual != Estado.Desconectado) return;
            _rede.GetComponent<UnityTransport>().SetConnectionData(string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim(), PortaLocal);
            Erro = null;
            Local = true;
            Codigo = "LOCAL";
            Atual = _rede.StartClient() ? Estado.Conectado : Estado.Desconectado;
        }

        async Task Executar(Func<Task> acao)
        {
            Atual = Estado.Conectando;
            Erro = null;
            try
            {
                await acao();
                Atual = Estado.Conectado;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Erro = Traduzir(e);
                _sessao = null;
                Atual = Estado.Desconectado;
            }
        }

        static string Traduzir(Exception e)
        {
            if (e is SessionException s)
            {
                switch (s.Error)
                {
                    case SessionError.SessionNotFound: return "Partida não encontrada. Confira o código.";
                    case SessionError.Forbidden: return "A partida está cheia ou fechada.";
                }
            }
            if (e is RequestFailedException) return "Sem conexão com os serviços da Unity. Confira a internet.";
            return "Não deu para conectar: " + e.Message;
        }

        /// <summary>Sai da partida. Com o erro, o menu mostra o porquê (na cena Mundo, a versão do gerador diferente).</summary>
        public async void Sair(string erro = null)
        {
            var sessao = _sessao;
            _sessao = null;
            Erro = erro;
            Atual = Estado.Desconectado;
            Codigo = null;
            Local = false;
            try
            {
                if (sessao != null) await sessao.LeaveAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Erro ao sair da partida: " + e.Message);
            }
            if (_rede.IsListening) _rede.Shutdown();
        }
    }
}
