using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.Video;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O que o jogador local tem na mão: o item do atalho escolhido do <see cref="InventarioJogador"/> (uma arma, a lata
    /// de comida, a garrafa de água ou nada). Os números de cada arma estão em <see cref="Armas"/>; cada arma da mochila
    /// guarda o pente dela (trocar de arma não recarrega), e o anfitrião guarda uma cópia (largada ou guardada no painel,
    /// ela leva as balas que tinha).
    /// A recarga tira as balas das caixas de munição do calibre da arma que estão na mochila (<see cref="Calibre"/>); sem
    /// caixa, não recarrega ("sem munição 9mm"). O robô de teste não gasta munição.
    /// Com arma: clique atira (raycast do centro da tela; as automáticas atiram com o gatilho apertado e a espingarda solta
    /// vários chumbos), R recarrega (a espingarda põe cartucho a cartucho, e atirar interrompe) e o botão direito mira
    /// (aproxima a câmera e os outros veem o corpo mirando). Sem bala, o gatilho só faz clique.
    /// Com comida ou água: clique come ou bebe (o clipe Usar, com o som); no fim o item acaba e a mão volta para a última
    /// arma. Enquanto isso, nada de trocar, largar ou usar outra coisa.
    /// Com a mão vazia: os punhos em guarda, e o clique soca (<see cref="Socar"/>).
    /// Com uma arma branca (a faca e o machado; 31/10/2026, o sistema básico): o clique golpeia
    /// (<see cref="GolpearComBranca"/>), com os números dela (<see cref="Itens.Branca"/>).
    /// Mirando de perto uma coisa que se usa (<see cref="Interagivel"/>: um item no chão, uma arma do painel, a porta do
    /// bunker, um interruptor), a dica aparece e E usa.
    /// A sniper tem luneta: mirando, a câmera fecha até o campo de visão dela, os braços somem e a tela mostra a luneta
    /// (o preto em volta e o retículo); o mouse fica mais lento na proporção do aumento. Sem a luneta, ela espalha muito.
    /// Acertar um zumbi: o sangue sai na hora aqui, e o acerto (zumbi, região e ponto) vai para o anfitrião, que tira a
    /// vida. O tiro atravessa até dois braços ou mãos e segue para o que estiver atrás. No cenário, faíscas e a marca do
    /// tiro.
    /// </summary>
    public partial class ArmaJogador : MonoBehaviour
    {
        public JogadorRede rede;
        public MovimentoPrimeiraPessoa movimento;

        [Header("Primeira pessoa (um modelo por coisa na mão, na ordem de Itens.Modelos: as armas, a lata e a garrafa; e os punhos)")]
        public GameObject[] modelos;
        public Animator[] animadores;
        public Transform[] bocas;

        [Header("Mira")]
        public float fovNormal = 70f;
        public float fovMirando = 58f;
        [Tooltip("Até onde a mira pega o que se usa com E: uma arma do painel, a porta, um interruptor (m).")]
        public float alcanceDaMao = 2.2f;

        [Header("Soco (a mão vazia)")]
        [Tooltip("Tempo entre um soco e o próximo (s); o clipe tem 0,42 s.")]
        public float intervaloDoSoco = 0.42f;
        [Tooltip("Até onde o punho chega, do olho (m).")]
        public float alcanceDoSoco = 1.15f;
        [Tooltip("A grossura do golpe (o raio da esfera que procura o alvo, m).")]
        public float raioDoSoco = 0.16f;
        [Tooltip("Dano de um soco (a vida do Oco é 100; a cabeça vale 3 vezes): 6, 17 socos no corpo e 6 na cabeça.")]
        public float danoDoSoco = 6f;

        public int Municao { get; private set; }
        /// <summary>Olhando pela luneta (a câmera já fechou): os braços somem e a tela mostra a luneta.</summary>
        public bool NaLuneta { get; private set; }
        public bool Recarregando { get; private set; }
        /// <summary>A última arma que esteve na mão (a da mão, com arma).</summary>
        public TipoDeArma Atual { get; private set; }
        /// <summary>Os números da arma da mão, com as melhorias postas nela (as de sucata, 10/11/2026: ArmaJogador.Melhorias.cs).</summary>
        public DadosDaArma Dados => DadosCom(Atual, MelhoriasNaMao);
        public Item NaMao { get; private set; }

        /// <summary>
        /// A chama da tocha nos braços: some com a tocha apagada pela chuva (05/11/2026) e volta quando ela reacende.
        /// </summary>
        void FogoDaTocha()
        {
            if (NaMao != Item.Tocha || bocas == null) return;
            int m = Itens.ModeloNaMao(Item.Tocha);
            if (m < 0 || m >= bocas.Length || bocas[m] == null) return;
            var fogo = bocas[m].Find("Fogo");
            bool acesa = Inventario == null || !Inventario.TochaDaMaoApagada;
            if (fogo != null && fogo.gameObject.activeSelf != acesa) fogo.gameObject.SetActive(acesa);
        }
        public bool ComArma => Itens.EhArma(NaMao);
        /// <summary>Comendo ou bebendo (o clipe Usar).</summary>
        public bool Usando { get; private set; }
        /// <summary>
        /// Montando uma construção (<see cref="MontadorDeConstrucao"/>): o clique é dele, a arma não atira nem recarrega e a
        /// mochila não troca nem larga. Vale até o quadro seguinte ao que parou (o clique que montou não atira).
        /// </summary>
        public bool Montando
        {
            get => _montando || Time.frameCount <= _montandoAte;
            set
            {
                if (_montando && !value) _montandoAte = Time.frameCount + 1;
                _montando = value;
            }
        }
        bool _montando;
        int _montandoAte = -1;
        public InventarioJogador Inventario { get; private set; }
        /// <summary>As mãos estão ocupadas com um pneu: sem arma, sem soco, sem comer (o E ainda funciona).</summary>
        public bool MaosOcupadas => Inventario != null && Inventario.MaosCheias;   // (16/12/2026: o pneu ou o peixe grande)

        /// <summary>Nadando (07/11/2026): o que estava na mão fica guardado, e os braços nadam.</summary>
        bool NaAgua => movimento != null && movimento.Nadando;

        /// <summary>Os modelos da mão somem: com o pneu nas mãos e nadando.</summary>
        bool BracosEscondidos => MaosOcupadas || NaAgua;
        bool _ocupadasAntes;
        /// <summary>O Id da última arma que esteve na mão (a mão volta para ela depois de comer ou de se tratar).</summary>
        public ushort UltimaArma => _ultimaArma;

        /// <summary>
        /// Fazendo um curativo (<see cref="Tratamento"/>, 05/11/2026): nada de atirar, recarregar, golpear, socar, mirar,
        /// usar o E nem trocar de item.
        /// </summary>
        static bool Tratando => Tratamento.Local != null && Tratamento.Local.Ativo;

        /// <summary>O corpo do jogador (o braço quebrado, a mira que treme).</summary>
        EstadoDoCorpo Corpo => rede != null && rede.Vida != null ? rede.Vida.Corpo.Value : default;

        /// <summary>
        /// A arma de duas mãos (as longas, o machado, o bastão e a lança) com um braço quebrado ou inutilizado (05/11/2026):
        /// ela fica na mão, mas não mira, não atira nem golpeia.
        /// </summary>
        bool SemOsDoisBracos => (Itens.EhArma(NaMao) || Itens.EhBranca(NaMao)) && PartesDoCorpo.DuasMaos(NaMao) && Corpo.AlgumBracoImpede;

        float _avisoDoBracoAte;

        // o aviso do braço ruim, no máximo a cada 3 s
        void AvisarDoBraco()
        {
            if (Time.time < _avisoDoBracoAte) return;
            _avisoDoBracoAte = Time.time + 3f;
            InventarioJogador.AvisoLocal($"Com o braço assim, não dá para usar {Itens.NomeComArtigo(NaMao)}");
        }

        Animator Animador
        {
            get
            {
                int m = ModeloDaMao(NaMao);
                return m >= 0 && m < animadores.Length ? animadores[m] : null;
            }
        }
        FumoJogador _fumo;

        Transform Boca => bocas[(int)Atual];

        // os estados da camada "Ações" do Jogador_FP.controller: o código toca cada um do começo (no automático, um
        // tiro recomeça o anterior)
        const int CamadaAcoes = 1;
        static readonly int FireId = Animator.StringToHash("Fire");
        static readonly int DryFireId = Animator.StringToHash("DryFire");
        static readonly int ReloadId = Animator.StringToHash("Reload");
        static readonly int SacarId = Animator.StringToHash("Sacar");
        static readonly int VazioId = Animator.StringToHash("Vazio");
        static readonly int SpeedId = Animator.StringToHash("Speed");
        // o peso da camada "Ações": inteiro durante uma ação, e descendo até zero depois (veja PesoDasAcoes)
        float _pesoDasAcoes;
        // o tiro não pega a cápsula do zumbi de perto (camada Ignore Raycast; quem leva o tiro são as hitboxes) nem os
        // corpos caídos
        // (18/11/2026) o tiro passa pela grade (o alambrado e os portões de grade)
        const int MascaraDoTiro = ~((1 << 2) | (1 << CorpoDeZumbi.Camada) | (1 << ZombieCityCleaner.Mundo.ModelosDaEstrada.CamadaDaGrade)
                                    | (1 << JogadorRede.CamadaDaCabeca));

        /// <summary>
        /// Encostado na proteção sem mirar (ProtecaoDoJogador, 18/11/2026): de onde sai o tiro às cegas (a beira dela: por
        /// cima da baixa, pela quina da alta). Null: o tiro normal.
        /// </summary>
        public Vector3? OrigemAsCegas { get; set; }
        /// <summary>Atirando às cegas agora (encostado, sem mirar, com a beira de onde sair).</summary>
        public bool AtirandoAsCegas => OrigemAsCegas.HasValue && rede != null && !rede.Mirando.Value;
        float _cegaRajadaAte, _cegaPausaAte;
        /// <summary>Quando foi o último tiro às cegas (a proteção inclina o tronco um pouco logo depois).</summary>
        public float UltimoTiroAsCegas { get; private set; } = -9f;
        static readonly Collider[] _encostados = new Collider[8];

        InputAction _atirar, _recarregar, _mirar, _interagir;
        MusicaDoJogador _musica;   // (os instrumentos, 18/11/2026)
        CharacterController _corpo;
        Coroutine _recarga;
        float _proximoTiro, _marcaAte;
        bool _marcaNaCabeca, _mirandoAntes, _socoDireito = true;
        // (05/12/2026) o clique do direito: quando ele foi apertado, e a luneta aberta por ele
        float _mirarDesde = -99f;
        bool _lunetaPorClique;
        /// <summary>Até este tempo (s) apertado, o direito é um clique (abre ou fecha a luneta); mais, é segurar (o zoom).</summary>
        public const float CliqueDaMira = 0.22f;
        /// <summary>Os testes: um clique do direito no próximo quadro (abre ou fecha a luneta).</summary>
        public static bool CliqueDaMiraNoTeste;
        /// <summary>A luneta aberta pelo clique do direito (05/12/2026).</summary>
        public bool LunetaPorClique => _lunetaPorClique;
        static Texture2D _texturaDaLuneta;
        Interagivel _alvo;
        string _dica;
        readonly GUIContent _conteudoDoPneu = new GUIContent();
        /// <summary>
        /// No dono, a cada tiro (06/11/2026, a mente: o zumbi falso na linha vira fantasma, o Player/Alucinacoes): de onde e
        /// para onde a câmera apontava.
        /// </summary>
        public static event System.Action<Vector3, Vector3> AtirouLocal;
        /// <summary>O E tem um alvo agora (a porta, o item, a janela, o amigo machucado: o AmigoNaMira).</summary>
        public bool TemAlvoDoE => _alvo != null;
        /// <summary>O que o E usa agora e a dica dele embaixo da mira (26/11/2026: para os testes no Play conferirem a mira).</summary>
        public Interagivel AlvoDoE => _alvo;
        public string DicaAgora => _dica;
        // o pente de cada arma da mochila, pelo Id dela (a que nunca esteve na mão: o que o anfitrião guardou)
        readonly System.Collections.Generic.Dictionary<ushort, int> _pentes = new System.Collections.Generic.Dictionary<ushort, int>();
        ushort _id, _ultimaArma;
        // o aviso de sem munição, embaixo das balas
        float _semMunicaoAte, _emperrouAte;

        void Awake()
        {
            Municao = Dados.capacidade;
            Inventario = GetComponent<InventarioJogador>();
            _fumo = GetComponent<FumoJogador>();
            _corpo = GetComponent<CharacterController>();
            var acoes = InputSystem.actions;
            _atirar = acoes.FindAction("Player/Attack", true);
            _recarregar = acoes.FindAction("Player/Reload", true);
            _mirar = acoes.FindAction("Player/Aim", true);
            _interagir = acoes.FindAction("Player/Interact", true);
            AcoesDaLista(acoes);   // (as setas do controle andam na lista do E, 04/12/2026)
        }

        void OnDisable()
        {
            DesligouComOPreso();   // (05/12/2026, Docs/30: o machado preso na madeira fica cravado nela)
            if (Recarregando && rede != null) rede.CancelarRecargaDoCorpo();   // (08/12/2026: o corpo sai da recarga também)
            StopAllCoroutines();
            Recarregando = false;
            VoltarVelocidadeDosBracos();
            Usando = false;
            // (05/12/2026, a revisão) desligada com a luneta do clique aberta ou mirando (o pulo da janela, o colapso, o banco da
            // frente do caiaque, o carro, as mãos do passageiro deixando de estar livres): o campo de visão volta ao normal (só o
            // Update daqui o mexe a pé, e ele para), e a luneta sai da rede (o anfitrião dava aos zumbis no cone do olhar o
            // detalhe de perto até ela voltar)
            if (rede != null && rede.IsOwner)
            {
                if (rede.cameraMundo != null) rede.cameraMundo.fieldOfView = fovNormal;
                if (rede.IsSpawned && rede.Luneta.Value) rede.Luneta.Value = false;
            }
            _mirandoAntes = false;
            // (05/12/2026, a revisão) o zoom das mãos (o direito segurado de mãos livres) também solta: só o Update daqui o
            // recalcula, e a câmera de terceira pessoa seguia no ombro de mirar (o banco do caiaque, o pulo da janela)
            ZoomDasMaos = false;
            SairDaLuneta();
            // desligada mirando (no veículo, as mãos deixando de estar livres), a mira solta: senão os outros o viam com a arma
            // levantada até ela voltar (16/11/2026)
            if (rede != null && rede.IsSpawned && rede.IsOwner && rede.Mirando.Value) rede.Mirando.Value = false;
        }

        void SairDaLuneta()
        {
            NaLuneta = false;
            _lunetaPorClique = false;   // (05/12/2026: trocando ou guardando a arma, a luneta do clique fecha)
            if (rede != null && rede.IsOwner) AmbienteDoDia.NaLuneta = false;   // a neblina é da máquina de quem joga
            if (rede != null && rede.cameraBracos != null) rede.cameraBracos.enabled = rede.IsOwner;
            if (movimento != null) movimento.MultiplicadorDoOlhar = 1f;
        }

        /// <summary>
        /// O que está na mão mudou (no começo, trocando de atalho, pegando ou largando): mostra o modelo dele, sacando. A
        /// arma que sai guarda o pente; a que entra volta com o pente que tinha (ou cheia, se nunca esteve na mão).
        /// </summary>
        public void Trocar(Item novo, ushort id)
        {
            TrocouComOPreso(novo, id);   // (05/12/2026, Docs/30: a mão mudou, o machado preso solta)
            if (ComArma && _id != 0)
            {
                _pentes[_id] = Municao;
                Inventario.GuardarPente(_id, Municao);   // a cópia do anfitrião (vai junto se ela for largada ou guardada)
            }
            // o cigarro aceso que sai da mão vai para o chão (o peteleco), e o acender pela metade para
            if (_fumo != null) _fumo.AoTrocar(novo, id);
            BracosDoFogo();   // o lampião e o molotov (11/11/2026, a etapa 4: ArmaJogador.Fogo.cs), na primeira vez
            StopAllCoroutines();
            Recarregando = false;
            Usando = false;
            _recarga = null;
            SairDaLuneta();
            NaMao = novo;
            _id = id;
            int m = ModeloDaMao(novo);   // a mão vazia mostra os punhos
            bool ocupadas = BracosEscondidos;   // com o pneu nas mãos (e nadando), os braços somem
            for (int i = 0; i < modelos.Length; i++) modelos[i].SetActive(i == m && !ocupadas);
            VaraNosBracos(Varas.EhVara(novo) && !ocupadas, m, true);
            // os do saque vão com a malha deles no lugar da lata ou da garrafa
            if (m >= 0 && m < modelos.Length) ItemNaMaoProprio.Aplicar(modelos[m], novo);
            // a tocha: a chama na ponta (a boca dos braços dela), só as chamas (a luz é a do corpo)
            // e, no dono, a luz dela ali, na frente dos braços (a do corpo, perto do rosto, estourava os braços de laranja)
            if (novo == Item.Tocha && m >= 0 && m < bocas.Length && bocas[m] != null && bocas[m].Find("Fogo") == null && Loot.ConstrucoesNoMundo.Instancia != null)
            {
                var fogo = Loot.ConstrucoesNoMundo.Fogo(bocas[m], Vector3.zero, Loot.ConstrucoesNoMundo.Instancia.materialDoFogo, 0.28f, 14f, false, JogadorRede.CamadaBracos);   // a luz maior (01/11/2026: era 8 m)
                fogo.GetComponent<Light>().intensity = 2.1f;
            }
            FogoDaTocha();
            ChamaDoFogoNosBracos(novo, m);   // a chama do lampião e o pano aceso do molotov (11/11/2026)
            _molotovNaMao = true;
            if (ComArma)
            {
                Atual = Itens.Arma(novo);
                _ultimaArma = id;
                Municao = PenteGuardado(id, novo);
            }
            if (m >= 0 && !ocupadas) Acao(SacarId);
            _proximoTiro = Time.time + 0.4f;
        }

        // ------------------------------------------------------------------ nadando (07/11/2026)

        bool _nadandoAntes;
        GameObject _bracosNadando;
        Animator _animadorNadando;
        readonly System.Collections.Generic.Dictionary<string, GameObject> _extras = new System.Collections.Generic.Dictionary<string, GameObject>();

        /// <summary>
        /// Entrando na água funda, a arma (ou o que estava na mão) é guardada sozinha e os braços nadam: o modelo de
        /// primeira pessoa "BracosNadando" (Resources, montado do Jogador_FP_Nadar.fbx), no ritmo do nado. Saindo, a mão
        /// volta para o que estava, sacando. Sem o modelo, os braços só somem.
        /// </summary>
        void BracosNaAgua()
        {
            bool nadando = NaAgua;
            if (nadando != _nadandoAntes)
            {
                _nadandoAntes = nadando;
                if (nadando)
                {
                    if (ComArma && _id != 0) _pentes[_id] = Municao;
                    if (Recarregando && rede != null) rede.CancelarRecargaDoCorpo();   // (08/12/2026)
                    StopAllCoroutines();
                    Recarregando = false;
                    VoltarVelocidadeDosBracos();
                    Usando = false;
                    _recarga = null;
                    SairDaLuneta();
                    foreach (var mo in modelos) mo.SetActive(false);
                    VaraNosBracos(false, -1, false);
                    MostrarBracosNadando(true);
                }
                else
                {
                    MostrarBracosNadando(false);
                    if (!MaosOcupadas) Trocar(NaMao, _id);
                }
            }
            // (a árvore dos braços nadando vai pela velocidade: boiando, a braçada e, no nado rápido, a braçada rápida)
            if (nadando && _animadorNadando != null && _animadorNadando.isActiveAndEnabled)
                _animadorNadando.SetFloat(SpeedId, rede.Velocidade);
        }

        void MostrarBracosNadando(bool mostrar)
        {
            if (mostrar && _bracosNadando == null)
            {
                _bracosNadando = ModeloExtra("BracosNadando");
                if (_bracosNadando != null) _animadorNadando = _bracosNadando.GetComponentInChildren<Animator>(true);
            }
            if (_bracosNadando == null) return;
            if (mostrar) PintarComoOsPunhos(_bracosNadando);
            _bracosNadando.SetActive(mostrar);
        }

        /// <summary>
        /// Os braços de fora da mão que estão à mostra agora (os nadando ou os da vara), ou null. O
        /// <see cref="RoupasNosBracos"/> veste estes também (27/11/2026, a pedido: "você está usando a mão antiga para fazer a
        /// animação da vara de pesca e não a mão nova. Também para nadar"): antes ele só olhava os <see cref="modelos"/>, e
        /// com um extra à mostra nenhum deles fica ligado.
        /// </summary>
        public GameObject ExtraAMostra
        {
            get
            {
                foreach (var extra in _extras.Values)
                    if (extra != null && extra.activeSelf) return extra;
                return null;
            }
        }

        /// <summary>
        /// Os braços de primeira pessoa de fora da mão (07/11/2026: os nadando e os remando, Resources/&lt;recurso&gt;): criados
        /// uma vez junto dos outros (na camada deles), com a pele e a luva do personagem, desligados. Null sem o prefab.
        /// </summary>
        public GameObject ModeloExtra(string recurso)
        {
            if (_extras.TryGetValue(recurso, out var feito)) return feito;
            GameObject go = null;
            var prefab = Resources.Load<GameObject>(recurso);
            int punhos = Itens.Punhos;
            if (prefab != null && modelos != null && punhos < modelos.Length && modelos[punhos] != null)
            {
                go = Instantiate(prefab, modelos[punhos].transform.parent, false);
                go.name = recurso;
                int camada = modelos[punhos].layer;
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camada;
                PintarComoOsPunhos(go);
                go.SetActive(false);
            }
            _extras[recurso] = go;
            return go;
        }

        // ------------------------------------------------------------------ a vara de pesca (07/11/2026)

        /// <summary>Os braços de primeira pessoa com a vara nova (Resources, montados do Jogador_FP_Vara.fbx pela MontagemDaVara).</summary>
        public const string RecursoDosBracosDaVara = "BracosVara";
        static bool _procurouAVara, _temBracosDaVara;
        Transform _pontaDosBracos;
        GameObject _bracosDaPonta;

        /// <summary>O prefab dos braços com a vara nova existe (sem ele, a lata com a vara, como antes).</summary>
        public static bool TemBracosDaVara
        {
            get
            {
                if (!_procurouAVara)
                {
                    _procurouAVara = true;
                    _temBracosDaVara = Resources.Load<GameObject>(RecursoDosBracosDaVara) != null;
                }
                return _temBracosDaVara;
            }
        }

        /// <summary>Os braços com a vara, à mostra agora (null: não estão).</summary>
        public GameObject BracosDaVara => _extras.TryGetValue(RecursoDosBracosDaVara, out var b) && b != null && b.activeInHierarchy ? b : null;

        /// <summary>A ponta da vara dos braços (o osso "ponta"), com eles à mostra.</summary>
        public bool PontaDaVaraNosBracos(out Vector3 ponta)
        {
            ponta = default;
            var b = BracosDaVara;
            if (b == null) return false;
            if (_bracosDaPonta != b)
            {
                _bracosDaPonta = b;
                _pontaDosBracos = null;
                // (27/11/2026) com a vara que entorta, a ponta no último osso dela; sem, a de antes
                foreach (var t in b.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == VaraQueEntorta.NomeDaPonta) { _pontaDosBracos = t; break; }
                    if (_pontaDosBracos == null && (t.name == "ponta" || t.name == "Ponta")) _pontaDosBracos = t;
                }
            }
            if (_pontaDosBracos == null) return false;
            ponta = _pontaDosBracos.position;
            return true;
        }

        /// <summary>
        /// A vara de pesca na mão (07/11/2026, a pedido: "deveria segurar a carretilha com a mão esquerda e a base da vara de
        /// pesca com a mão direita"): os braços dela (<see cref="RecursoDosBracosDaVara"/>) no lugar dos da lata, sacando. O
        /// que eles fazem (segurar, lançar, recolher, puxar) vem do <see cref="PescaJogador"/>. Sem o prefab, a lata com a
        /// vara, como antes.
        /// </summary>
        void VaraNosBracos(bool comVara, int m, bool sacar)
        {
            if (!TemBracosDaVara) return;
            var b = comVara || _extras.ContainsKey(RecursoDosBracosDaVara) ? ModeloExtra(RecursoDosBracosDaVara) : null;
            if (b == null) return;
            if (!comVara)
            {
                if (b.activeSelf) b.SetActive(false);
                return;
            }
            if (m >= 0 && m < modelos.Length && modelos[m] != null) modelos[m].SetActive(false);
            // (16/12/2026) a vara de cada nível: só a malha troca (VarasDePesca.cs)
            var malhasDasVaras = b.GetComponent<MalhasDasVaras>();
            if (malhasDasVaras != null) malhasDasVaras.Usar(Varas.Nivel(NaMao));
            if (!b.activeSelf) b.SetActive(true);   // (ligando, o controlador começa no Sacar)
            else if (sacar)
            {
                var a = b.GetComponentInChildren<Animator>(true);
                if (a != null && a.isActiveAndEnabled) a.Play(SacarId, 0, 0f);
            }
        }

        /// <summary>Os braços da mão (e os de fora dela, como os nadando) somem (07/11/2026: o remo na mão, no caiaque).</summary>
        public void EsconderAMao()
        {
            foreach (var mo in modelos) if (mo != null) mo.SetActive(false);
            foreach (var extra in _extras.Values) if (extra != null) extra.SetActive(false);
            _nadandoAntes = false;
        }

        // os braços novos com a pele e a luva do personagem (o material que o JogadorRede pôs nos punhos)
        public void PintarComoOsPunhos(GameObject bracos)
        {
            int punhos = Itens.Punhos;
            if (modelos == null || punhos >= modelos.Length || modelos[punhos] == null) return;
            var modelo = modelos[punhos].GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (modelo == null || modelo.sharedMaterials.Length == 0) return;
            var material = modelo.sharedMaterials[0];
            foreach (var r in bracos.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                if (mats.Length == 0 || mats[0] == material) continue;
                mats[0] = material;
                r.sharedMaterials = mats;
            }
        }

        /// <summary>
        /// O modelo de primeira pessoa do item: o de <see cref="Itens.ModeloNaMao"/> ou, com o maço e o cigarro aceso na
        /// mão, o do cigarro (o FumoJogador).
        /// </summary>
        int ModeloDaMao(Item item)
        {
            int m = Itens.ModeloNaMao(item);
            return m == Itens.MacoFP && _fumo != null && _fumo.ComOCigarroNaMao ? Itens.CigarroFP : m;
        }

        // ------------------------------------------------------------------ para o fumo (o FumoJogador, 03/11/2026)

        /// <summary>A mão ocupada (acendendo o cigarro): como comendo, nada troca, nem larga.</summary>
        public void Ocupar(bool ocupada) => Usando = ocupada;

        /// <summary>Toca uma ação no modelo da mão: 0 o tiro (acender ou tragar), 1 a recarga (o peteleco), 2 o sacar.</summary>
        public void TocarAcao(int qual) => Acao(qual == 1 ? ReloadId : qual == 2 ? SacarId : FireId);

        /// <summary>Mostra o modelo de primeira pessoa da mão de novo (o fumo mudou: o maço ou o cigarro), sacando ou não.</summary>
        public void MostrarModeloDaMao(bool sacar)
        {
            int m = ModeloDaMao(NaMao);
            bool ocupadas = BracosEscondidos;
            for (int i = 0; i < modelos.Length; i++) modelos[i].SetActive(i == m && !ocupadas);
            VaraNosBracos(Varas.EhVara(NaMao) && !ocupadas, m, sacar);
            if (sacar && m >= 0 && !ocupadas) Acao(SacarId);
        }

        /// <summary>O id do que está na mão (o do maço, para o fumo).</summary>
        public ushort IdNaMao => _id;

        /// <summary>
        /// As balas no pente de uma arma da mochila (a que nunca esteve na mão nesta máquina: o que o anfitrião guardou).
        /// </summary>
        public int MunicaoDe(ushort id, Item arma)
        {
            if (!Itens.EhArma(arma)) return 0;
            return id == _id && ComArma && NaMao == arma ? Municao : PenteGuardado(id, arma);
        }

        // o pente de uma arma que não está na mão: o que esta máquina guardou, ou a cópia do anfitrião
        int PenteGuardado(ushort id, Item arma)
        {
            // (com o carregador estendido da arma de sucata, 10/11/2026, cabe mais)
            int cap = DadosCom(Itens.Arma(arma), Inventario != null ? Inventario.MelhoriasDe(id) : 0UL).capacidade;
            if (_pentes.TryGetValue(id, out int pente)) return Mathf.Min(pente, cap);
            return Inventario != null && Inventario.Achar(id, out var it) ? Mathf.Min(it.qtd, cap) : cap;
        }

        /// <summary>As balas do calibre da arma da mão nas caixas da mochila (o robô de teste e o vídeo das armas têm munição sem fim).</summary>
        public int Reserva => SemFim ? 999 : Inventario != null ? Inventario.BalasDe(Dados.calibre) : 0;

        static bool SemFim => MenuOnline.Bot || ModoVideo.MunicaoInfinita;

        // tira as balas das caixas (no anfitrião); o robô não gasta
        void GastarDaReserva(int balas)
        {
            if (!SemFim && Inventario != null) Inventario.Gastar(Dados.calibre, balas);
        }

        void Update()
        {
            if (_recargaAcelerada && !Recarregando) VoltarVelocidadeDosBracos();   // (a recarga parou no meio)
            bool bot = MenuOnline.Bot;
            bool controla = bot || MenuOnline.Controla;
            // o pneu nas mãos: os braços somem (e voltam sacando quando ele sai)
            bool ocupadas = MaosOcupadas;
            if (ocupadas != _ocupadasAntes)
            {
                _ocupadasAntes = ocupadas;
                if (ocupadas)
                {
                    if (ComArma && _id != 0) _pentes[_id] = Municao;
                    if (Recarregando && rede != null) rede.CancelarRecargaDoCorpo();   // (08/12/2026)
                    StopAllCoroutines();
                    Recarregando = false;
                    VoltarVelocidadeDosBracos();
                    Usando = false;
                    _recarga = null;
                    foreach (var mo in modelos) mo.SetActive(false);
                    VaraNosBracos(false, -1, false);
                    // (05/12/2026, Docs/29) tocando um instrumento, o pneu nas mãos para a música
                    if (!bot && rede != null && rede.IsOwner) (_musica ??= rede.GetComponent<MusicaDoJogador>())?.Parar();
                    // (a revisão) e o cigarro: aceso, a bituca cai; acendendo, ele volta ao maço (como ao trocar de item; o
                    // Item.Nada, porque o mesmo maço não conta como troca)
                    if (_fumo != null) _fumo.AoTrocar(Item.Nada, 0);
                }
                else Trocar(NaMao, _id);
            }
            BracosNaAgua();
            bool nadando = NaAgua;
            // sentado num veículo com as mãos livres (08/11/2026; PassageiroDoCarro.MaosLivres): o garupa da moto atira e
            // golpeia, e, desde 10/11/2026, os passageiros do carro também (o motorista, não: PassageiroDoCarro.PodeAtacar)
            var passageiro = rede != null ? rede.Passageiro : null;
            bool noVeiculo = passageiro != null && passageiro.NoCarro;
            bool semAtaque = noVeiculo && !passageiro.PodeAtacar;
            bool comArma = ComArma && !ocupadas && !nadando && !semAtaque;
            // o braço quebrado não segura a arma de duas mãos (05/11/2026); fazendo um curativo, as mãos estão nele
            bool semBraco = !bot && SemOsDoisBracos, tratando = !bot && Tratando;
            var dados = Dados;
            bool luneta = comArma && dados.fovLuneta > 0f;
            // (05/12/2026, a decisão do Pedro: "Tudo em 3ª") o direito: segurar mira com o zoom por cima do ombro, com qualquer
            // arma (a sniper também: segurando, só o zoom); um clique (soltar antes de CliqueDaMira) na arma com luneta abre a
            // luneta na tela, vista da própria câmera de terceira pessoa, sem voltar à primeira pessoa; outro clique, recarregar,
            // trocar ou guardar a arma fecha. Com a primeira pessoa a pé religada (CameraTerceiraPessoa.PrimeiraPessoaAPe), como
            // antes: segurar = a luneta
            bool porClique = !bot && !CameraTerceiraPessoa.PrimeiraPessoaAPe;
            bool segurando = controla && (_mirar.IsPressed() || MirarNoTeste);
            if (porClique)
            {
                if (controla && _mirar.WasPressedThisFrame()) _mirarDesde = Time.time;
                bool clique = controla && (CliqueDaMiraNoTeste || (_mirar.WasReleasedThisFrame() && Time.time - _mirarDesde < CliqueDaMira));
                if (clique && luneta) _lunetaPorClique = !_lunetaPorClique;
                if (!luneta || !controla || Recarregando || semBraco || tratando) _lunetaPorClique = false;
                CliqueDaMiraNoTeste = false;
            }
            else _lunetaPorClique = false;
            // recarregando, a sniper sai da luneta (a mão está no carregador). O robô de teste, com a sniper, fica na luneta
            // (testa o nível de detalhe dos zumbis pela luneta, na rede)
            bool mirar = comArma && controla && (bot ? luneta : segurando || _lunetaPorClique) && !(luneta && Recarregando) && !semBraco && !tratando;
            // a luneta (o zoom dela e a tela): mirando com a arma dela; desde 05/12/2026, só pelo clique
            bool comLuneta = luneta && mirar && (!porClique || _lunetaPorClique);
            if (rede.Mirando.Value != mirar) rede.Mirando.Value = mirar;
            // (04/12/2026, a etapa 2 do Docs/28) de mãos livres, o direito segurado dá o zoom da terceira pessoa, para escolher
            // o armário ou a gaveta certa (o alvo do E fica só o da mira); os outros não veem nada (não é mirar)
            ZoomDasMaos = !bot && controla && NaMao == Item.Nada && !ocupadas && !nadando && !noVeiculo && !tratando
                          && rede.EmTerceiraPessoa && (_mirar.IsPressed() || MirarNoTeste);   // (05/12/2026: o teste também)
            var cam = rede.cameraMundo;
            float fovAlvo = mirar ? (comLuneta ? dados.fovLuneta : fovMirando) : ZoomDasMaos ? fovMirando : fovNormal;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovAlvo, 1f - Mathf.Exp(-(luneta ? 20f : 12f) * Time.deltaTime));
            if (luneta && comLuneta != _mirandoAntes) Efeitos.Som(comLuneta ? Efeitos.LunetaEntra : Efeitos.LunetaSai, cam.transform.position, 0.6f, false);
            _mirandoAntes = comLuneta;
            // os braços somem quando a câmera já fechou quase toda (antes disso, a arma sobe para o rosto)
            bool naLuneta = comLuneta && cam.fieldOfView < dados.fovLuneta + 8f;
            if (naLuneta != NaLuneta)
            {
                NaLuneta = naLuneta;
                rede.cameraBracos.enabled = !naLuneta;
                AmbienteDoDia.NaLuneta = naLuneta;   // a neblina afina para quem olha pela luneta
            }
            if (rede.Luneta.Value != naLuneta) rede.Luneta.Value = naLuneta;
            movimento.MultiplicadorDoOlhar = luneta && mirar
                ? Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(fovNormal * 0.5f * Mathf.Deg2Rad) : 1f;
            var animador = Animador;
            if (animador != null && animador.isActiveAndEnabled)
            {
                animador.SetFloat(SpeedId, rede.Velocidade);
                PesoDasAcoes(animador);
            }
            // o alvo do E (a mira ou, sem nada nela, o que está por perto), as opções dele e a roda (04/12/2026, a etapa 2 do
            // Docs/28: ArmaJogador.ListaDoE.cs)
            EscolherAlvoDoE(rede.Olho, bot, controla);
            // segurando o E na opção "Segure E - …" da lista (arrombar, barricar, consertar e desmontar a barricada de tábuas;
            // desde 04/12/2026 o clique não usa mais as coisas): cancela se soltou, a mira saiu ou outra opção foi escolhida na
            // lista; no tempo, faz. Soltar o E logo (um toque, 11/11/2026, a etapa 5b) usa a coisa, se a opção deixa
            // (OpcaoDoE.toqueUsa: a mesa de oficina, a fogueira, o núcleo, o portão)
            if (_segurando != null)
            {
                bool apertado = _interagir.IsPressed();
                bool mesma = SeguraAMesma;
                if (!bot && controla && mesma && !apertado
                    && Time.time - _segurarDesde < ToqueCurto && _segurarComToque)
                {
                    var s = _segurando;
                    _segurando = null;
                    s.UsarOpcao(this, _segurandoId);
                }
                else if (bot || !controla || !mesma || !apertado) _segurando = null;
                else if (Time.time - _segurarDesde >= _segurarTempo)
                {
                    var s = _segurando;
                    _segurando = null;
                    s.SeguradoOpcao(this, _segurandoId);
                }
            }
            // a tocha acesa na mão queima: o desgaste sobe com o tempo (100: ela se apaga e some); a apagada pela chuva, não
            FogoDaTocha();
            FogoNaMaoAgora();
            // (11/11/2026, a etapa 4: a Tocha duradoura e o Fogo que pega a fazem durar mais)
            // (05/12/2026, a revisão do Docs/29) com o pneu nas mãos, a tocha está guardada (sem a luz): não se gasta
            if (NaMao == Item.Tocha && !bot && !MaosOcupadas && Inventario != null && !Inventario.TochaDaMaoApagada)
                Inventario.Desgastar(_id, Time.deltaTime / FogoDoJogador.SegundosDaTochaPorDesgaste(rede));
            // (05/12/2026, Docs/30) o machado preso na madeira: o clique puxa; andar, pular, a água, o carro ou cair largam o cabo;
            // nada de golpe nem do E enquanto isso (ArmaJogador.Preso.cs)
            if (MachadoPreso && CuidarDoPreso(bot, controla, nadando, noVeiculo, ocupadas)) return;
            if (!controla || Montando) return;
            // nadando (06/11/2026): as mãos nadam, nada de atirar nem golpear; o E continua (08/11/2026, a pedido: "não dá pra
            // entrar na canoa nadando": a dica do caiaque aparecia, mas o E era ignorado)
            if (movimento != null && movimento.Nadando)
            {
                if (_alvo != null && !bot && !Usando && _interagir.WasPressedThisFrame()) ApertouE();
                return;
            }
            // fazendo um curativo: nada de atirar, recarregar, golpear, socar nem usar o E (a troca e o largar, no inventário)
            if (tratando)
            {
                _segurando = null;
                return;
            }
            // o salmão preso na ponta da lança (18/11/2026, Player/SalmaoNaLanca.cs): o clique tira e guarda, e não golpeia
            // (05/12/2026, Docs/29: com o pneu nas mãos, nem o salmão nem os instrumentos; as mãos estão ocupadas)
            if (!bot && rede != null && !ocupadas && rede.SalmaoNaLanca.Value && NaMao == Item.Lanca)
            {
                if (_atirar.WasPressedThisFrame()) rede.PedirTirarSalmao();
                if (_alvo != null && !Usando && _interagir.WasPressedThisFrame()) ApertouE();
                return;
            }
            // os instrumentos (18/11/2026, Player/MusicaDoJogador.cs): o clique começa e para de tocar; o botão direito, tocando,
            // troca a música
            if (!bot && rede != null && !ocupadas && MusicaDoJogador.EhInstrumento(NaMao))
            {
                _musica ??= rede.GetComponent<MusicaDoJogador>();
                if (_musica != null && controla && _atirar.WasPressedThisFrame()) _musica.Alternar();
                if (_musica != null && controla && _mirar.WasPressedThisFrame()) _musica.OutraMusica();
                if (_alvo != null && !Usando && _interagir.WasPressedThisFrame()) ApertouE();
                return;
            }
            // (04/12/2026, a etapa 2 do Docs/28: "tudo pelo E") o clique esquerdo não é mais das coisas (o macaco apoiado subia
            // e descia o carro no clique, e a barricada se consertava segurando o clique): agora é opção da lista do E, e o
            // botão esquerdo fica só para a arma e o item na mão
            if (ocupadas)
            {
                if (_alvo != null && !bot && _interagir.WasPressedThisFrame()) ApertouE();
                return;
            }

            if (comArma)
            {
                var d = Dados;
                bool apertou = bot ? Mathf.Repeat(Time.time, 1.5f) < Time.deltaTime : _atirar.WasPressedThisFrame() || CliqueDoTeste();
                bool atirar = apertou || (!bot && d.automatica && _atirar.IsPressed());
                // (18/11/2026, a pedido: "atirar sem mirar, então somente a arma atira, em rajadas aleatórias") às cegas na
                // proteção, a automática segurada sai em rajadas soltas
                if (atirar && AtirandoAsCegas && d.automatica)
                {
                    float agora = Time.time;
                    if (apertou || (agora >= _cegaPausaAte && agora > _cegaRajadaAte))
                    {
                        _cegaRajadaAte = agora + Random.Range(0.25f, 0.6f);
                        _cegaPausaAte = _cegaRajadaAte + Random.Range(0.15f, 0.4f);
                    }
                    if (agora > _cegaRajadaAte) atirar = false;
                }
                bool recarregar = bot ? Municao == 0 : _recarregar.WasPressedThisFrame() || RecargaDoTeste();
                if (recarregar && !Recarregando && Municao < d.capacidade)
                {
                    if (Reserva > 0) _recarga = StartCoroutine(Recarregar());
                    else
                    {
                        _semMunicaoAte = Time.time + 1.8f;
                        Efeitos.Som(Efeitos.Clique, Boca.position, 0.5f, false);
                    }
                }
                // com o braço quebrado, a arma longa não atira (ela fica na mão, e a recarga ainda dá)
                if (semBraco && atirar)
                {
                    if (apertou) AvisarDoBraco();
                    atirar = false;
                }
                // a espingarda para de pôr cartucho para atirar
                if (atirar && Recarregando && d.cartuchoACartucho && Municao > 0) PararRecarga();
                if (atirar && !Recarregando && Time.time >= _proximoTiro)
                {
                    // no automático, o próximo tiro conta do anterior (sem perder a cadência com o tempo do quadro)
                    _proximoTiro = (Time.time - _proximoTiro > Time.deltaTime ? Time.time : _proximoTiro) + d.intervalo;
                    // a arma gasta: quebrada, não atira; muito gasta, emperra às vezes (o clique sem tiro; as de sucata, 09/11/2026,
                    // emperram mais: o DadosDaArma.emperra)
                    int desgaste = bot ? 0 : Inventario.DesgasteDe(_id);
                    if (desgaste >= 100 || (Municao > 0 && desgaste >= Itens.DesgasteQueEmperra && !Habilidades.Tem(rede, Habilidade.Remendao)
                                            && Random.value < (desgaste - Itens.DesgasteQueEmperra) / (100f - Itens.DesgasteQueEmperra) * 0.3f * d.emperra))
                    {
                        Acao(DryFireId);
                        Efeitos.Som(Efeitos.ArmaEmperrada, Boca.position, 0.8f, false);
                        _emperrouAte = Time.time + 1.4f;
                        _proximoTiro = Time.time + Mathf.Max(d.intervalo, 0.35f);
                    }
                    else if (Municao > 0)
                    {
                        Atirar();
                        // (o cano reforçado, 10/11/2026: a arma gasta mais)
                        if (!bot) Inventario.Desgastar(_id, Itens.DesgastePorUso(NaMao) * Melhorias.FatorDoDesgaste(MelhoriasNaMao));
                    }
                    else if (apertou)
                    {
                        Acao(DryFireId);
                        Efeitos.Som(Efeitos.Clique, Boca.position, 0.8f, false);
                        if (Reserva == 0) _semMunicaoAte = Time.time + 1.8f;
                    }
                }
            }
            // um tratamento do corpo (05/11/2026): o clique começa o curativo com tempo, na parte escolhida sozinha
            else if (PartesDoCorpo.EhTratamento(NaMao) && !Usando && !bot && Time.time >= _proximoTiro && _atirar.WasPressedThisFrame())
            {
                if (Tratamento.Local != null) Tratamento.Local.Comecar(_id, PartesDoCorpo.Sortear);
            }
            // a vara de pesca (06/11/2026): o botão lança (segurando, a força), fisga e puxa (segurando, recolhe; PescaJogador)
            else if (Varas.EhVara(NaMao) && !bot && !noVeiculo)
            {
                if (PescaJogador.Local != null) PescaJogador.Local.Botao(_atirar.WasPressedThisFrame(), _atirar.IsPressed(), _atirar.WasReleasedThisFrame());
                // (28/11/2026, a etapa 3 da pesca) o R troca a isca (com a linha recolhida)
                if (PescaJogador.Local != null && (_recarregar.WasPressedThisFrame() || RecargaDoTeste())) PescaJogador.Local.TrocarIsca();
            }
            else if (Itens.EhConsumivel(NaMao) && !Usando && !bot && Time.time >= _proximoTiro && _atirar.WasPressedThisFrame())
                StartCoroutine(Usar());
            // o maço na mão (03/11/2026): o clique acende um cigarro ou, aceso, traga; o R joga fora (o FumoJogador)
            else if (Itens.EhFumo(NaMao) && _fumo != null && !bot && Time.time >= _proximoTiro)
            {
                if (_atirar.WasPressedThisFrame()) _fumo.Clicar();
                else if (_recarregar.WasPressedThisFrame()) _fumo.JogarFora();
            }
            // a mão vazia soca (segurando o botão, um soco atrás do outro)
            else if (NaMao == Item.Nada && !bot && !semAtaque && Time.time >= _proximoTiro && (_atirar.IsPressed() || CliqueDoTeste()))
                StartCoroutine(Socar());
            // o lampião e o molotov (11/11/2026, a etapa 4: ArmaJogador.Fogo.cs): o clique balança o lampião ou arremessa a garrafa
            else if (Itens.EhFogoDeMao(NaMao))
            {
                if (!bot && !semAtaque && !semBraco) CliqueDoFogo(_atirar.WasPressedThisFrame() || CliqueDoTeste());
            }
            // a arma branca de duas mãos, com o braço quebrado, não golpeia
            else if (Itens.EhBranca(NaMao) && semBraco)
            {
                if (_atirar.WasPressedThisFrame()) AvisarDoBraco();
            }
            // a arma branca golpeia (segurando o botão, um golpe atrás do outro)
            else if (Itens.EhBranca(NaMao) && !bot && !semAtaque && Time.time >= _proximoTiro && (_atirar.IsPressed() || CliqueDoTeste()))
                StartCoroutine(GolpearComBranca());   // (o clique do teste também, 12/11/2026: o vigor do golpe)
            if (_alvo != null && !bot && !Usando && _interagir.WasPressedThisFrame()) ApertouE();
        }

        /// <summary>Toca uma ação (sacar, tiro, gatilho sem bala, recarga, comer ou beber) do começo, na camada "Ações".</summary>
        void Acao(int estado)
        {
            var animador = Animador;
            if (animador == null || !animador.isActiveAndEnabled) return;
            _pesoDasAcoes = 1f;
            animador.SetLayerWeight(CamadaAcoes, 1f);
            animador.Play(estado, CamadaAcoes, 0f);
        }

        /// <summary>
        /// A camada "Ações" fica por cima da locomoção (parado, andando, correndo) só durante uma ação. Parada no estado
        /// vazio, com o Write Defaults desligado, ela segurava a última pose da ação para sempre: os braços ficavam
        /// congelados no fim do sacar, e a arma não respirava, não balançava andando nem baixava correndo. Agora, quando
        /// a ação acaba, o peso desce até zero em 0,15 s (sem pulo da pose da ação para a da locomoção).
        /// </summary>
        void PesoDasAcoes(Animator animador)
        {
            bool parada = animador.GetCurrentAnimatorStateInfo(CamadaAcoes).shortNameHash == VazioId && !animador.IsInTransition(CamadaAcoes);
            _pesoDasAcoes = parada ? Mathf.MoveTowards(_pesoDasAcoes, 0f, Time.deltaTime / 0.15f) : 1f;
            animador.SetLayerWeight(CamadaAcoes, _pesoDasAcoes);
        }

        /// <summary>
        /// O soco, com a mão vazia: um punho de cada vez (o direito no estado do tiro, o esquerdo no do gatilho sem bala),
        /// com o vento do braço. No quadro do golpe, uma esfera curta sai do olho, na direção da mira: o primeiro zumbi
        /// que ela pega leva o dano no corpo ou, na cabeça, 3 vezes (sem arrancar membro), com a pancada, um pouco de
        /// sangue e a marca na mira; uma parede faz o barulho dos nós dos dedos. Os outros veem o soco no corpo e ouvem tudo.
        /// </summary>
        IEnumerator Socar()
        {
            // o vigor (12/11/2026): o soco gasta pouco; sem vigor, ele sai fraco e lento
            bool forte = VigorDoJogador.Local == null || VigorDoJogador.Local.Golpe(Item.Nada);
            _proximoTiro = Time.time + intervaloDoSoco * PartesDoCorpo.LentidaoDoGolpe(Corpo) * (forte ? 1f : VigorDoJogador.LentidaoSemVigor);
            // (27/11/2026, a pedido: "talvez uma animação de soco, jeb para a esquerda e direita") com a mira de um lado do
            // corpo, o soco sai com o punho daquele lado; de frente, um de cada vez
            float mira = MiraDoSoco();
            bool direito = mira > 15f || (mira >= -15f && _socoDireito);
            _socoDireito = !direito;
            Acao(direito ? FireId : DryFireId);
            Efeitos.Som(Efeitos.SocoVento, rede.cameraMundo.transform.position, 0.45f, false);
            if (Random.value < 0.3f) rede.Voz(TipoDeVoz.Esforco, 0.7f);   // (19/11/2026: a voz)
            rede.AnunciarSoco(mira);
            yield return new WaitForSeconds(SomDoSoco.Impacto);
            Golpear(alcanceDoSoco, raioDoSoco, danoDoSoco * (forte ? 1f : VigorDoJogador.DanoSemVigor), false, false, 0f);   // o punho não tem fio: não explode a cabeça
        }

        /// <summary>
        /// Para onde o golpe vai, em graus para o lado do corpo (+ direita): do olho para a mira (na terceira pessoa, o que está
        /// no meio da tela), no chão. Na primeira pessoa, quase zero.
        /// </summary>
        float MiraDoGolpe()
        {
            Vector3 corpo = Vector3.ProjectOnPlane(rede.transform.forward, Vector3.up), olho = Vector3.ProjectOnPlane(rede.Olho.forward, Vector3.up);
            if (corpo.sqrMagnitude < 0.0001f || olho.sqrMagnitude < 0.0001f) return 0f;
            return Vector3.SignedAngle(corpo, olho, Vector3.up);
        }

        /// <summary>
        /// A <see cref="MiraDoGolpe"/> do soco e das armas brancas (menos o machado, que escolhe o golpe por ela), perdendo a força
        /// quando o olhar fica quase vertical (06/12/2026, a pedido do Pedro: "quando eu miro totalmente para o chão e dou os
        /// socos, ele faz uma animação bugada"). Olhando para o chão na terceira pessoa, o ponto mirado fica embaixo da câmera,
        /// que está 0,5 m à direita da cabeça: a linha do olho até ele descia quase reta, e o pouco que sobrava no chão apontava
        /// para a direita (a ~60°). O soco girava o peito 60° para a direita (já dobrado para a frente pelo olhar) e sempre com o
        /// punho direito. De 49° para baixo (ou para cima), a mesma de antes; a partir dali, cai até zero, aos 72°.
        /// </summary>
        float MiraDoSoco()
        {
            Vector3 frente = rede.Olho.forward;
            float noChao = new Vector2(frente.x, frente.z).magnitude;   // (o cosseno do quanto o olhar desce ou sobe)
            return MiraDoGolpe() * Mathf.InverseLerp(0.3f, 0.65f, noChao);
        }

        /// <summary>
        /// O golpe de uma arma branca (o básico, 31/10/2026: "um sistema básico de atacar e segurar, vou arrumar
        /// posteriormente"): o clipe de golpe dos braços dela (a faca: o soco direito com ela no punho; o machado: a
        /// machadada nas duas mãos), o vento do braço e, quando o golpe pega (DadosDaBranca.impacto), a esfera do soco com
        /// o alcance, a grossura e o dano dela; a cabeça vale 3 vezes em todas; o machado e a lança acertam o braço ou a
        /// perna onde pegam (o machado corta em dobro: decepa com um golpe). Os outros veem o soco direito no corpo, com
        /// ela na mão.
        /// </summary>
        IEnumerator GolpearComBranca()
        {
            var b = Itens.Branca(NaMao);
            // o vigor (12/11/2026, a pedido: "golpe com armas brancas gastam stamina a depender do peso da arma (faca gasta
            // menos, machado gasta mais)"): sem o bastante, o golpe sai fraco e lento
            bool forte = VigorDoJogador.Local == null || VigorDoJogador.Local.Golpe(NaMao);
            _golpeForte = forte;   // (05/12/2026, Docs/30: sem vigor, o machado prende mais na madeira)
            _proximoTiro = Time.time + b.intervalo * PartesDoCorpo.LentidaoDoGolpe(Corpo) * (forte ? 1f : VigorDoJogador.LentidaoSemVigor);   // (o braço quebrado com a tala: mais lento)
            Acao(FireId);
            Efeitos.Som(Efeitos.SocoVento, rede.cameraMundo.transform.position, 0.55f, false);
            if (Random.value < 0.35f) rede.Voz(TipoDeVoz.Esforco, 0.75f);   // (19/11/2026: a voz)
            // (06/12/2026, Docs/30) o machado em 3ª pessoa: o golpe escolhido pela mira (ArmaJogador.GolpesDoMachado.cs)
            if (!ComecarOGolpeDoMachado(b)) rede.AnunciarSoco(MiraDoSoco());   // (06/12/2026: a faca, o bastão e a lança olhando para o chão)
            yield return new WaitForSeconds(b.impacto);
            Golpear(b.alcance, b.raio, b.dano * (1f + 0.05f * Habilidades.Pontos(rede, Habilidade.BracoForte)) * (forte ? 1f : VigorDoJogador.DanoSemVigor), true, b.porRegiao, b.corte);
            if (NaMao == Item.Machado && _bateuNaMadeira && movimento != null) movimento.Tremer(0.18f);   // (o tranco na madeira)
        }

        // o golpe: na cabeça (todas as armas, o soco também), o dano vale 3 vezes no zumbi, e o golpe que mata só explode a
        // cabeça se tiver corte (o soco, o bastão e a tocha, 0, derrubam com ela no lugar); num braço ou numa perna, só as
        // que acertam o membro (porRegiao: o machado e a lança) o levam, com o corte; o resto conta como o tronco
        /// <summary>
        /// O dano do golpe pesado na estátua (25/11/2026, a etapa 7): um terço da vida do Oco (100) depois do que a pedra tira
        /// (<see cref="AjustesDeZumbi.danoNaPedra"/>, 25% do acerto passa): 3 golpes quebram a casca inteira.
        /// </summary>
        public static float DanoQueQuebraAEstatua
        {
            get
            {
                var zm = ZombieManager.Instancia;
                float passa = zm != null ? zm.ajustes.danoNaPedra : 0.25f;
                return (100f / 3f + 0.5f) / Mathf.Max(0.05f, passa);
            }
        }

        void Golpear(float alcance, float raio, float dano, bool faca, bool porRegiao, float corte)
        {
            var cam = rede.Olho;
            Vector3 origem = OrigemDaMira(cam);
            var madeiraDaEscolha = _madeiraDaEscolha;   // (06/12/2026: a madeira que o Vertical ou o Lateral escolheu; vale só neste golpe)
            _madeiraDaEscolha = null;
            _bateuNaMadeira = false;
            Physics.SyncTransforms();   // as hitboxes andam com a animação
            // (06/12/2026, a rodada 7 das árvores do teste e a revisão) a madeira que a escolha viu vale no acerto se ainda estiver ao
            // alcance de verdade (sem a folga da escolha) e, na tora, se o ponto ainda estiver nela (uma tora pode ter saído do
            // tronco nesses 0,4 s: o colisor encurta pelo começo)
            bool comEscolha = faca && NaMao == Item.Machado && madeiraDaEscolha != null && madeiraDaEscolha.enabled && madeiraDaEscolha.gameObject.activeInHierarchy
                              && (_pontoDaEscolha - origem).sqrMagnitude <= (alcance + raio) * (alcance + raio)
                              && (madeiraDaEscolha.GetComponent<World.TroncoDeitado>() == null
                                  || (madeiraDaEscolha.ClosestPoint(_pontoDaEscolha) - _pontoDaEscolha).sqrMagnitude <= 0.05f * 0.05f);
            float ateAEscolha = comEscolha ? (_pontoDaEscolha - origem).sqrMagnitude : float.MaxValue;
            int n = Physics.SphereCastNonAlloc(origem, raio, cam.forward, _acertos, alcance, MascaraDoTiro, QueryTriggerInteraction.Ignore);
            System.Array.Sort(_acertos, 0, n, PorDistancia);
            var meuVeiculo = MeuVeiculo;
            // (29/11/2026) o morador do bunker no golpe (fora dos raios: ArmaJogador.Moradores.cs)
            float naMorador = MoradorNoRaio(origem, cam.forward, alcance, raio, out var morador);
            for (int i = 0; i < n; i++)
            {
                var hit = _acertos[i];
                if (hit.collider == _corpo) continue;
                if (meuVeiculo != null && hit.collider.transform.IsChildOf(meuVeiculo)) continue;   // (o garupa e os passageiros: o próprio veículo)
                if (morador != null && naMorador < hit.distance)
                {
                    GolpeNoMorador(morador, origem + cam.forward * naMorador, faca);
                    return;
                }
                // uma esfera que já começa encostada não tem ponto: o mais perto do olho, no colisor
                Vector3 ponto = hit.distance <= 0f ? hit.collider.ClosestPoint(origem) : hit.point;
                // (a revisão de 06/12/2026) o que a esfera pegou fica atrás da madeira que a escolha viu (no morro, ela passa por cima
                // da tora e pega o chão): o golpe é na madeira, lá embaixo
                if (comEscolha && hit.collider != madeiraDaEscolha && (ponto - origem).sqrMagnitude > ateAEscolha) break;
                if (GolpeNoBicho(hit, ponto, dano, faca, cam)) return;   // um bicho (12/11/2026, a fauna: ArmaJogador.Fauna.cs)
                var hitbox = hit.collider.GetComponent<Hitbox>();
                // um sobrevivente: o golpe na cabeça vale mais (sem matar na hora), nos membros vale metade
                var parte = hitbox == null ? hit.collider.GetComponent<Sobreviventes.ParteDoSobrevivente>() : null;
                if (hit.collider.gameObject.layer == Sobreviventes.Sobrevivente.Camada && (parte == null || parte.sobrevivente == null || parte.sobrevivente.Morto)) continue;   // os corpos no chão
                if (parte != null && parte.sobrevivente != null)
                {
                    Efeitos.Som(faca ? Efeitos.GolpeDaArma(NaMao) : Efeitos.SocoCarne, ponto, faca ? 0.9f : 0.8f, false);
                    if (!parte.sobrevivente.Imortal) Sangue.Respingo(ponto, -cam.forward);   // (25/11/2026: o Capitão não sangra)
                    _marcaAte = Time.time + 0.18f;
                    _marcaNaCabeca = parte.regiao == Sobreviventes.RegiaoDoSobrevivente.Cabeca;
                    rede.AcertarSobrevivente(parte.sobrevivente, parte.regiao, dano, ponto, false);
                    rede.AnunciarPancada(ponto, true);
                    if (faca) Inventario.Desgastar(_id, Itens.DesgastePorUso(NaMao));
                    return;
                }
                if (hitbox != null && hitbox.zumbi != null)
                {
                    if (hitbox.zumbi.Morto) continue;
                    // a estátua do sol: soco em pedra (o som da parede e poeira, sem sangue)
                    bool pedra = DePedra(hitbox);
                    if (pedra)
                    {
                        Efeitos.Som(Efeitos.SocosNaParede, ponto, 0.8f, false);
                        Efeitos.Impacto(ponto, -cam.forward);
                    }
                    else
                    {
                        Efeitos.Som(Efeitos.SocoCarne, ponto, faca ? 0.9f : 0.8f, false);
                        Sangue.Respingo(ponto, -cam.forward);
                        if (faca) Sangue.Respingo(ponto, cam.forward);
                    }
                    _marcaAte = Time.time + 0.18f;
                    // Pelas costas (06/11/2026, o Assassino): a arma branca nas costas de um Oco que não caça você mata
                    if (faca && !pedra && PelasCostas(hitbox.zumbi)) dano = 1000f;
                    // (25/11/2026, a etapa 7, a pedido: "o machado e as armas brancas pesadas quebram a casca em uns 3 golpes") na
                    // estátua, o machado e o bastão com pregos batem como marreta: 3 golpes quebram a casca, onde pegar
                    // (25/11/2026, a revisão: só na estátua de verdade, a do sol, já parada. O DePedra também vale no casco do
                    // Brutamonte e no Blindado agachado, e ali o golpe de marreta tirava uns 40 por machadada em vez de 7,5: o
                    // olho perdia o sentido. E o golpe respeita o vigor: sem fôlego, ele sai fraco também na pedra)
                    var z = hitbox.zumbi;
                    bool quebra = pedra && Itens.QuebraPedra(NaMao) && z.Petrificado && z.tipo != TipoDeZumbi.Brutamonte && z.tipo != TipoDeZumbi.Chefe;
                    if (quebra)
                    {
                        var branca = Itens.Branca(NaMao);
                        dano = DanoQueQuebraAEstatua * (branca != null && branca.dano > 0f ? Mathf.Min(1f, dano / branca.dano) : 1f);
                    }
                    bool naCabeca = !quebra && hitbox.regiao == RegiaoDoCorpo.Cabeca;
                    _marcaNaCabeca = naCabeca;
                    if (naCabeca) rede.AcertarZumbi(hitbox.zumbi, RegiaoDoCorpo.Cabeca, Membro.Nenhum, dano, ponto, false, corte);
                    // o olho do Brutamonte e o papo do Long (os especiais) contam como eles mesmos
                    else if (!quebra && (hitbox.regiao == RegiaoDoCorpo.Olho || hitbox.regiao == RegiaoDoCorpo.Papo)) rede.AcertarZumbi(hitbox.zumbi, hitbox.regiao, Membro.Nenhum, dano, ponto, false, corte);
                    else if (porRegiao && !quebra) rede.AcertarZumbi(hitbox.zumbi, hitbox.regiao, hitbox.membro, dano, ponto, false, corte);
                    else rede.AcertarZumbi(hitbox.zumbi, RegiaoDoCorpo.Tronco, Membro.Nenhum, dano, ponto, false);
                    rede.AnunciarPancada(ponto, !pedra);
                    // (05/12/2026, Docs/30: "Vivo, e ele leva") às vezes o machado fica cravado na barriga do zumbi, e ele sai andando
                    // (09/12/2026, o teste no Play) a cápsula do corpo inteiro também fica ligada de perto e pega boa parte dos golpes:
                    // ali, vale o tronco se o ponto estiver encostado na hitbox dele (a barriga atrás da cápsula)
                    ParteNoTeste = hitbox.regiao + "/" + hitbox.membro;
                    if (NaMao == Item.Machado && !pedra && !quebra)
                    {
                        var noTronco = hitbox.regiao == RegiaoDoCorpo.Tronco ? hitbox : hitbox.regiao == RegiaoDoCorpo.Corpo ? TroncoPerto(hitbox.zumbi, ponto) : null;
                        if (noTronco != null) TalvezCravarNoZumbi(noTronco, ponto);
                    }
                    if (faca) Inventario.Desgastar(_id, Itens.DesgastePorUso(NaMao));   // a arma branca gasta a cada golpe que pega
                    return;
                }
                // outro jogador, com o fogo amigo ligado (03/11/2026): o dano da arma, sem a cabeça
                var outro = OutroJogador(hit.collider);
                if (outro != null)
                {
                    Efeitos.Som(faca ? Efeitos.GolpeDaArma(NaMao) : Efeitos.SocoCarne, ponto, faca ? 0.9f : 0.8f, false);
                    Sangue.Respingo(ponto, -cam.forward);
                    _marcaAte = Time.time + 0.18f;
                    _marcaNaCabeca = false;
                    // o jeito do golpe (05/11/2026): o que tem fio corta (a faca, o machado, a lança); o resto é pancada
                    // (o soco, o bastão, a tocha); na parte do ponto
                    rede.AcertarJogador(outro, dano, ponto, corte > 0f ? TipoDeGolpe.Corte : TipoDeGolpe.Pancada, PartesDoCorpo.PeloPonto(outro.transform, ponto));
                    rede.AnunciarPancada(ponto, true);
                    if (faca) Inventario.Desgastar(_id, Itens.DesgastePorUso(NaMao));
                    return;
                }
                // o machado na madeira (18/11/2026): o pinheiro em pé ou o tronco caído tocam o som da madeira e soltam as
                // lascas (pelo anfitrião, para todos), sem a batida na parede e sem as faíscas
                bool madeira = NaMao == Item.Machado && GolpeNaArvore(hit.collider, ponto);
                if (!madeira)
                {
                    Efeitos.Som(Efeitos.SocosNaParede, ponto, 0.6f, false);
                    if (faca) Efeitos.Impacto(ponto, -cam.forward);   // a lâmina na parede: faíscas e poeira
                }
                else TalvezPrender();   // (05/12/2026, Docs/30: às vezes o machado fica preso na madeira; ArmaJogador.Preso.cs)
                // a arma branca numa barricada de tábuas (11/11/2026, a etapa 5b: as tábuas, ou a porta e a janela barricadas do
                // outro lado): o anfitrião tira metade do dano da arma da vida dela
                if (faca) Loot.ConstrucoesNoMundo.Instancia?.GolpeNaBarricada(hit.collider, ponto, dano);
                rede.AnunciarPancada(ponto, false);
                if (faca) Inventario.Desgastar(_id, Itens.DesgastePorUso(NaMao));
                return;
            }
            if (morador != null && (!comEscolha || naMorador * naMorador <= ateAEscolha)) { GolpeNoMorador(morador, origem + cam.forward * naMorador, faca); return; }   // (29/11/2026: nada antes dele)
            // (06/12/2026, a rodada 7 das árvores do teste) o Vertical e o Lateral foram escolhidos pela madeira na mira, e o ajuste
            // levou o corpo até 15 cm para a frente: com o olhar raso (uns 40°), a linha da mira passava por cima da tora no
            // acerto, e o golpe certo não fazia nada. Sem nada na frente, ele bate na madeira que a escolha viu
            if (comEscolha && GolpeNaArvore(madeiraDaEscolha, _pontoDaEscolha))
            {
                TalvezPrender();
                rede.AnunciarPancada(_pontoDaEscolha, false);
                Inventario.Desgastar(_id, Itens.DesgastePorUso(NaMao));
            }
        }

        /// <summary>
        /// Comer ou beber: o clipe Usar (o item vem até a boca e deita), com o som de abrir e as mordidas ou os goles. No
        /// fim, o anfitrião tira o item do lugar e enche a fome e a sede; a mão volta para a última arma.
        /// </summary>
        IEnumerator Usar()
        {
            Usando = true;
            var item = NaMao;
            ushort id = _id;
            var dados = Itens.Consumivel(item);
            bool bebe = dados.tipo == TipoDeLoot.Bebida, remedio = dados.tipo == TipoDeLoot.Remedio;
            float inicio = Time.time;
            Acao(FireId);   // o estado do tiro toca o clipe Usar (o override do item)
            Efeitos.Som(bebe || remedio ? Efeitos.AbrirTampa : Efeitos.AbrirLata, rede.cameraMundo.transform.position, 0.45f, false);
            // as mordidas e os goles, nos quadros 14, 20 e 26 do clipe (itens.py); o remédio, sem
            foreach (float quando in new[] { 14 / 24f, 20 / 24f, 26 / 24f })
            {
                yield return new WaitForSeconds(Mathf.Max(0f, quando - (Time.time - inicio)));
                if (!remedio) Efeitos.Som(bebe ? Efeitos.GoleDe(item) : Efeitos.MastigarDe(item), rede.cameraMundo.transform.position, 0.5f, false);
            }
            yield return new WaitForSeconds(Mathf.Max(0f, Itens.Consumivel(item).tempoDeUso - (Time.time - inicio)));
            Usando = false;
            if (NaMao == item && _id == id) Inventario.Consumir(id, _ultimaArma);
        }

        void Atirar()
        {
            var d = Dados;
            Municao--;
            Acao(FireId);
            // na terceira pessoa, o clarão é o da arma do corpo, na camada de todo mundo
            // (e no piloto da moto, que vê a arma do próprio corpo, sem os braços de primeira pessoa: 16/11/2026)
            if (rede.EmTerceiraPessoa || (rede.Passageiro != null && rede.Passageiro.ArmaNoCorpo)) Efeitos.Clarao(rede.bocasCorpo[(int)Atual], 0);
            else
            {
                // os braços ficam perto da origem (BracosNaOrigem): o clarão deles ilumina os braços, e a luz no mundo vai
                // para onde a boca estaria, na frente da câmera
                Efeitos.Clarao(Boca, JogadorRede.CamadaBracos, rede.cameraBracos);
                Efeitos.LuzDoClarao(rede.NoMundo(Boca.position));
            }
            Efeitos.Som(Efeitos.Tiros[(int)Atual], Boca.position, Melhorias.VolumeDoTiro(MelhoriasNaMao), false);   // (o silenciador, 10/11/2026)
            // o eco do lugar e a cápsula caindo (19/11/2026, a repaginada dos sons; a espingarda e a sniper soltam a delas na
            // bomba e no ferrolho)
            EcoDoTiro.Tocar(Atual, transform.position + Vector3.up * 1.5f, Melhorias.VolumeDoTiro(MelhoriasNaMao), false, 0f);
            if (Efeitos.Capsulas != null && Atual != TipoDeArma.Espingarda && !d.ferrolho)
                StartCoroutine(SomDepois(Efeitos.Capsulas[Random.Range(0, Efeitos.Capsulas.Length)], Random.Range(0.35f, 0.6f), 0.22f));
            if (Atual == TipoDeArma.Espingarda) StartCoroutine(SomDepois(Efeitos.Bomba, 0.33f, 0.8f));
            if (d.ferrolho) StartCoroutine(SomDepois(Efeitos.Ferrolho, 0.42f, 0.7f));
            movimento.Coice(d.coiceGraus * (AtirandoAsCegas ? 0.4f : 1f) * (Corpo.AlgumBracoRuim ? 1.35f : 1f)   // (o braço quebrado segura mal o coice)
                            * (1f - 0.12f * Habilidades.Pontos(rede, Habilidade.MaoFirme)));   // (a Mão firme, 06/11/2026: 12% por ponto)

            var cam = rede.Olho;
            AtirouLocal?.Invoke(cam.position, cam.forward);
            _marcaNaCabeca = false;
            // correndo (só acima de 3 m/s: a perna quebrada que "corre" mancando não conta), e o braço machucado ou quebrado
            // (05/11/2026: a mira treme)
            // (o rifle de sucata, 09/11/2026, não tem luneta: mirando pela mira de ferro, a dispersão; sem mirar, a de sem luneta;
            // as miras postas nas de sucata, 10/11/2026, espalham menos: o Abertura, no ArmaJogador.Melhorias.cs)
            float abertura = Abertura();
            // (18/11/2026) às cegas na proteção: da beira dela para onde a câmera aponta, bem aberto
            bool cego = AtirandoAsCegas;
            Vector3 origemCega = cego ? OrigemAsCegas.Value : Vector3.zero;
            Quaternion miraCega = cego ? Quaternion.LookRotation(cam.position + cam.forward * 40f - origemCega) : Quaternion.identity;
            if (cego)
            {
                abertura = abertura * 2.5f + 4f;
                UltimoTiroAsCegas = Time.time;
            }
            // as hitboxes andam com a animação: sincroniza a física antes do raio, para acertar onde o zumbi está agora
            Physics.SyncTransforms();
            var impactos = new JogadorRede.Impacto[d.chumbos];
            _carne.Clear();
            _gente.Clear();
            _bichos.Clear();
            _jogadores.Clear();
            for (int k = 0; k < d.chumbos; k++)
            {
                // na espingarda um chumbo sai bem no meio da mira: é a parte que ele pega que conta (veja MandarAcertos)
                _chumboDoCentro = k == 0 && d.chumbos > 1;
                Vector2 desvio = _chumboDoCentro ? Vector2.zero : Random.insideUnitCircle * abertura;
                // (na terceira pessoa a câmera não treme: o tremor do braço e o calafrio entram aqui, no tiro)
                var mira = cego ? miraCega : rede.EmTerceiraPessoa && EfeitosDoCorpo.Local != null ? cam.rotation * EfeitosDoCorpo.Local.DesvioDaMira : cam.rotation;
                Vector3 direcao = mira * (Quaternion.Euler(desvio.y, desvio.x, 0f) * Vector3.forward);
                Vector3 origemDoTiro = cego ? origemCega : OrigemDaMira(cam);
                impactos[k] = Disparar(origemDoTiro, direcao, d);
                // o galão e o rastro da cerca de fogo (12/11/2026): o galão é um gatilho que o raio atravessa, e o rastro
                // não tem colisor (a bala para no chão em cima dele)
                var cercas = Loot.ConstrucoesNoMundo.Instancia;
                if (cercas != null)
                {
                    var imp = impactos[k];
                    bool parou = imp.tipo != JogadorRede.TipoDeAcerto.Nada;
                    cercas.ConferirTiroNasCercas(cam.position, direcao, parou ? Vector3.Distance(cam.position, imp.ponto) : d.alcance, imp.ponto,
                                                 imp.tipo == JogadorRede.TipoDeAcerto.Cenario);
                }
                // o trajeto da bala (23/11/2026, Combat/RastroDaBala): do cano até onde bateu; o tiro que não pegou nada leva o
                // ponto lá longe no anúncio, para os outros desenharem o mesmo risco
                if (impactos[k].tipo == JogadorRede.TipoDeAcerto.Nada) impactos[k].ponto = origemDoTiro + direcao * Mathf.Min(d.alcance, 150f);
                bool corpo = rede.EmTerceiraPessoa || (rede.Passageiro != null && rede.Passageiro.ArmaNoCorpo);
                Vector3 cano = corpo ? rede.bocasCorpo[(int)Atual].position : rede.NoMundo(Boca.position);
                RastroDaBala.Mostrar(cano, impactos[k].ponto, corpo ? 0.3f : 1.2f);
            }
            _chumboDoCentro = false;
            MandarAcertos(d);
            MandarAcertosNaGente(d);
            MandarAcertosNosBichos(d);
            MandarAcertosNosJogadores(d);
            Loot.ConstrucoesNoMundo.Instancia?.MandarTirosNasCercas();
            rede.AnunciarTiro(Atual, impactos);
        }

        // ------------------------------------------------------------------ o fogo amigo (03/11/2026)

        /// <summary>O fogo amigo está ligado neste mundo (escolhido ao criar: World/MundoDaPartida.FogoAmigo).</summary>
        static bool FogoAmigo => World.MundoDaPartida.Instancia != null && World.MundoDaPartida.Instancia.FogoAmigo;

        /// <summary>Outro jogador que o tiro (ou um chumbo) pegou, com o fogo amigo ligado.</summary>
        readonly System.Collections.Generic.List<(JogadorRede alvo, Vector3 ponto, float distancia)> _jogadores =
            new System.Collections.Generic.List<(JogadorRede, Vector3, float)>();

        // o jogador que o raio pegou (o colisor dele, o CharacterController da raiz), se o fogo amigo estiver ligado
        JogadorRede OutroJogador(Collider c)
        {
            if (!FogoAmigo || c == null || c == _corpo) return null;
            var j = c.GetComponent<JogadorRede>();
            return j != null && j != rede && j.AlvoValido ? j : null;
        }

        /// <summary>
        /// Os acertos nos outros jogadores (o fogo amigo): um por jogador a cada disparo (na espingarda, os chumbos contam
        /// juntos), com o dano da arma na distância mais perto. Sem tiro na cabeça entre jogadores (a pedido do plano).
        /// </summary>
        void MandarAcertosNosJogadores(DadosDaArma d)
        {
            for (int i = 0; i < _jogadores.Count; i++)
            {
                var alvo = _jogadores[i].alvo;
                bool repetido = false;
                for (int k = 0; k < i && !repetido; k++) repetido = _jogadores[k].alvo == alvo;
                if (repetido) continue;
                float perto = _jogadores[i].distancia;
                for (int k = i; k < _jogadores.Count; k++) if (_jogadores[k].alvo == alvo) perto = Mathf.Min(perto, _jogadores[k].distancia);
                // o tiro pega na parte do ponto (05/11/2026: sempre abre uma ferida)
                rede.AcertarJogador(alvo, Armas.Dano(d, perto) * DanoDeFogo, _jogadores[i].ponto, TipoDeGolpe.Tiro, PartesDoCorpo.PeloPonto(alvo.transform, _jogadores[i].ponto));
            }
        }

        /// <summary>Uma parte de um sobrevivente que o tiro (ou um chumbo) pegou.</summary>
        struct NaGente
        {
            public Sobreviventes.ParteDoSobrevivente parte;
            public Vector3 ponto;
            public float distancia;
        }

        readonly System.Collections.Generic.List<NaGente> _gente = new System.Collections.Generic.List<NaGente>();

        /// <summary>
        /// Os acertos nos sobreviventes: um por pessoa a cada disparo (na espingarda, os chumbos contam juntos), na melhor
        /// parte que foi pega (a cabeça, depois o tronco, depois um membro), com o dano da distância mais perto.
        /// </summary>
        void MandarAcertosNaGente(DadosDaArma d)
        {
            for (int i = 0; i < _gente.Count; i++)
            {
                var s = _gente[i].parte.sobrevivente;
                bool repetido = false;
                for (int k = 0; k < i && !repetido; k++) repetido = _gente[k].parte.sobrevivente == s;
                if (repetido) continue;
                int melhor = i;
                float perto = _gente[i].distancia;
                for (int k = i; k < _gente.Count; k++)
                {
                    if (_gente[k].parte.sobrevivente != s) continue;
                    perto = Mathf.Min(perto, _gente[k].distancia);
                    if (Peso(_gente[k].parte.regiao) > Peso(_gente[melhor].parte.regiao)) melhor = k;
                }
                // o dano da distância (na espingarda, o do tiro inteiro, como nos zumbis)
                rede.AcertarSobrevivente(s, _gente[melhor].parte.regiao, Armas.Dano(d, perto) * DanoDeFogo, _gente[melhor].ponto, true);
            }
        }

        static int Peso(Sobreviventes.RegiaoDoSobrevivente r) =>
            r == Sobreviventes.RegiaoDoSobrevivente.Cabeca ? 2 : r == Sobreviventes.RegiaoDoSobrevivente.Tronco ? 1 : 0;

        /// <summary>Um pedaço de zumbi que o tiro (ou um chumbo) pegou, e a que distância do olho.</summary>
        struct NaCarne
        {
            public Hitbox hitbox;
            public Vector3 ponto;
            public float distancia;
            /// <summary>Do chumbo do meio da mira (na espingarda).</summary>
            public bool centro;
        }

        bool _chumboDoCentro;

        readonly System.Collections.Generic.List<NaCarne> _carne = new System.Collections.Generic.List<NaCarne>();

        /// <summary>
        /// Os acertos do disparo vão para o anfitrião, com o dano da distância (no tronco ou no membro). Na espingarda os
        /// chumbos contam juntos: cada zumbi leva um acerto só, na parte onde se mirou (a que o chumbo do meio pegou). De
        /// perto, um chumbo na cabeça já basta para explodir a cabeça; de longe não (um chumbo perdido matava na média
        /// distância, e lá a espingarda precisa de dois tiros). Se o chumbo do meio não pegou este zumbi, conta a parte que
        /// mais levou chumbo (o tronco, se empatar com um membro; a cabeça, se empatar com qualquer uma).
        /// </summary>
        void MandarAcertos(DadosDaArma d)
        {
            if (!d.chumbosJuntos)
            {
                foreach (var c in _carne) Mandar(c, d);
                return;
            }
            for (int i = 0; i < _carne.Count; i++)
            {
                var zumbi = _carne[i].hitbox.zumbi;
                bool repetido = false;
                for (int k = 0; k < i && !repetido; k++) repetido = _carne[k].hitbox.zumbi == zumbi;
                if (repetido) continue;
                float perto = float.MaxValue;
                for (int k = i; k < _carne.Count; k++)
                    if (_carne[k].hitbox.zumbi == zumbi) perto = Mathf.Min(perto, _carne[k].distancia);
                bool dePerto = perto <= d.arremessoAte;
                int melhor = -1, maisChumbos = 0, doCentro = -1;
                bool naCabeca = false;
                for (int k = i; k < _carne.Count; k++)
                {
                    if (_carne[k].hitbox.zumbi != zumbi) continue;
                    if (_carne[k].centro && doCentro < 0) doCentro = k;
                    naCabeca |= _carne[k].hitbox.regiao == RegiaoDoCorpo.Cabeca || _carne[k].hitbox.regiao == RegiaoDoCorpo.Olho;
                }
                for (int k = i; k < _carne.Count; k++)
                {
                    var h = _carne[k].hitbox;
                    if (h.zumbi != zumbi) continue;
                    int chumbos = 0;
                    for (int j = i; j < _carne.Count; j++)
                        if (_carne[j].hitbox.zumbi == zumbi && _carne[j].hitbox.regiao == h.regiao && _carne[j].hitbox.membro == h.membro) chumbos++;
                    // a conta vale o dobro mais o desempate: cabeça, depois tronco, depois membro
                    if (h.regiao == RegiaoDoCorpo.Cabeca || h.regiao == RegiaoDoCorpo.Olho) chumbos = dePerto ? 1000 : chumbos * 3 + 2;
                    else if (!EhMembro(h.regiao)) chumbos = chumbos * 3 + 1;
                    else chumbos *= 3;
                    if (chumbos > maisChumbos) { maisChumbos = chumbos; melhor = k; }
                }
                if (doCentro >= 0 && !(dePerto && naCabeca)) melhor = doCentro;
                var escolhido = _carne[melhor];
                escolhido.distancia = perto;
                Mandar(escolhido, d);
            }
        }

        // Pelas costas (06/11/2026): o Oco de costas para quem golpeia (a frente dele a mais de ~110° de quem bate), sem
        // estar perseguindo nem atacando
        bool PelasCostas(Zumbi z)
        {
            if (z == null || z.tipo != TipoDeZumbi.Oco || !Habilidades.Tem(rede, Habilidade.PelasCostas)) return false;
            if (z.Atual == Zumbi.Estado.Perseguindo || z.Atual == Zumbi.Estado.Atacando) return false;
            Vector3 deMim = transform.position - z.transform.position;
            deMim.y = 0f;
            Vector3 frente = z.transform.forward;
            frente.y = 0f;
            return deMim.sqrMagnitude > 0.01f && Vector3.Dot(frente.normalized, deMim.normalized) < -0.35f;
        }

        // o machado na árvore (06/11/2026, a pedido: "o machado cortar árvore"; 07/11/2026, os cortes dos lados): cada golpe
        // vai para o lado do tronco onde pegou, e o anfitrião conta e derruba (MundoDaPartida.Arvores.cs)
        // (18/11/2026) devolve se pegou numa árvore (em pé ou caída)
        bool GolpeNaArvore(Collider c, Vector3 ponto)
        {
            _naMadeira = false;
            // a árvore caída no chão (World/LakewoodNaCena.Troncos.cs): o anfitrião conta os golpes e solta as toras
            var deitado = c != null ? c.GetComponent<World.TroncoDeitado>() : null;
            if (deitado != null)
            {
                // (05/12/2026, Docs/30: "onde você bate") a tora se separa onde o fio do golpe cai no tronco (FioDoMachado.cs)
                var fio = FioDoMachado.NaTora(transform);
                var lw = World.MundoDeLakewood.DasArvores;
                float antes = 0f;
                if (lw != null) lw.InicioDoTronco(deitado.chave, out antes);   // (antes do golpe: ArmaJogador.Preso.cs)
                lw?.PedirGolpeNoTronco(deitado.chave, fio);
                // (o machado pode ficar preso ali: ArmaJogador.Preso.cs; no ponto do acerto na casca, e não no fio, que fica na
                // altura do chão: o tronco deitado pode estar apoiado no toco, a quase 1 m)
                MarcarMadeira(deitado.chave, true, ponto, Vector3.down, antes);
                return true;
            }
            var floresta = World.FlorestaDoMundo.Instancia;
            var mundo = World.MundoDaPartida.Instancia;
            long chave;
            Vector3 pe;
            // (12/11/2026) no Lakewood, os pinheiros dele (LakewoodNaCena.Arvores.cs e MundoDeLakewood.Arvores.cs)
            var lakewood = World.LakewoodNaCena.DasArvores;
            var redeDoLakewood = World.MundoDeLakewood.DasArvores;
            bool noLakewood = mundo == null && lakewood != null && redeDoLakewood != null;
            if (noLakewood)
            {
                if (!lakewood.TroncoEm(c, ponto, out chave, out pe)) return false;
            }
            else if (floresta == null || mundo == null || !floresta.TroncoEm(c, ponto, out chave, out pe)) return false;
            if (noLakewood)
            {
                // (05/12/2026, Docs/30-O-Machado-na-Madeira.md: "a árvore vai se quebrar onde batemos realmente") o entalhe vai
                // onde o fio do golpe encosta na casca (FioDoMachado.cs: o caminho da lâmina no clipe, a partir da raiz do
                // jogador), no lado e na altura de verdade, e a árvore se parte ali. Quem confere e conta é o anfitrião
                float raio = -1f;
                if (ArvoresDoMundo.Planta(chave, out var planta))
                {
                    float naAltura = transform.position.y + FioDoMachado.AlturaNaArvore - pe.y;
                    pe += lakewood.CentroDaCasca(planta, naAltura);   // (10/12/2026: o centro do tronco nessa altura, sem mudar o y)
                    raio = lakewood.RaioDaCasca(planta, naAltura, FioDoMachado.Angulo(pe, transform.position) * Mathf.Deg2Rad);
                    if (raio <= 0.01f || raio > ArvoresDoMundo.RaioDoTronco(planta) * 1.5f) raio = ArvoresDoMundo.RaioDoTronco(planta) * 0.8f;   // (10/12/2026: a trava)
                }
                if (raio <= 0.01f) raio = 0.15f;
                var contato = FioDoMachado.NoTronco(transform, pe, raio, out _);
                redeDoLakewood.PedirGolpeNaArvore(chave, FioDoMachado.Angulo(pe, contato), contato.y - pe.y);
                MarcarMadeira(chave, false, contato, new Vector3(pe.x - contato.x, 0f, pe.z - contato.z));   // (ArmaJogador.Preso.cs)
                return true;
            }
            // o lado do tronco onde o machado pegou (07/11/2026: os cortes dos lados; um dos 4, de 90 em 90° a partir do
            // norte); quem confere e conta é o anfitrião (MundoDaPartida.Arvores.cs)
            Vector3 d = ponto - pe;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-4f)
            {
                d = transform.position - pe;
                d.y = 0f;
            }
            int lado = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f) / 90f) & 3;
            mundo.PedirGolpeNaArvore(chave, (byte)lado, ponto.y - pe.y);
            // (no mundo sorteado, o som e as lascas daqui mesmo: só o Lakewood os manda pela rede)
            Efeitos.Som(Combat.SomDaMadeira.Golpes, ponto, 1f, true, 45f);
            Efeitos.Lascas(ponto, -rede.cameraMundo.transform.forward);
            return true;
        }

        // o Tiro forte (06/11/2026, a árvore de habilidades): +4% por ponto no dano da arma de fogo (o dono conta o dano)
        float DanoDeFogo => 1f + 0.04f * Habilidades.Pontos(rede, Habilidade.TiroForte);

        void Mandar(in NaCarne c, DadosDaArma d)
        {
            // o dano da distância; a parte do corpo (a cabeça 3 vezes, o membro metade) multiplica no zumbi
            float dano = Armas.Dano(d, c.distancia) * DanoDeFogo;
            bool arremesso = d.arremessoAte > 0f && c.distancia <= d.arremessoAte;
            rede.AcertarZumbi(c.hitbox.zumbi, c.hitbox.regiao, c.hitbox.membro, dano, c.ponto, arremesso);
        }

        static bool EhMembro(RegiaoDoCorpo r) => r == RegiaoDoCorpo.Braco || r == RegiaoDoCorpo.Perna;

        /// <summary>
        /// De onde sai o tiro e o golpe: do olho; sentado com a câmera de trás (16/11/2026, a pedido: atirar na terceira pessoa
        /// do veículo), da linha do meio da tela, mas a partir da altura do peito (o que está entre a câmera e o veículo não leva
        /// o tiro, e o golpe alcança de perto como na primeira pessoa).
        /// </summary>
        Vector3 OrigemDaMira(Transform cam)
        {
            var passageiro = rede != null ? rede.Passageiro : null;
            if (passageiro == null || !passageiro.NaCameraDeTras) return cam.position;
            var peito = passageiro.Peito;
            Vector3 corpo = peito != null ? peito.position : rede.transform.position + Vector3.up * 1.2f;
            float t = Vector3.Dot(corpo - cam.position, cam.forward);
            return t > 0f ? cam.position + cam.forward * t : cam.position;
        }

        /// <summary>Um raio (o tiro, ou um chumbo): o efeito aqui, o acerto ao anfitrião e o que os outros devem ver.</summary>
        JogadorRede.Impacto Disparar(Vector3 origem, Vector3 direcao, DadosDaArma d)
        {
            var impacto = new JogadorRede.Impacto { tipo = JogadorRede.TipoDeAcerto.Nada, normal = Vector3.up };
            int bracos = 0;
            // a bala que atravessa o antebraço e pega o braço logo atrás conta uma vez só naquele membro (senão o braço
            // caía com metade dos tiros: dois de pistola em vez de quatro)
            Zumbi ultimoZumbi = null;
            int ultimoMembro = -1;
            // à queima-roupa, a hitbox colada na câmera leva o tiro primeiro
            var encostada = Encostada(origem, direcao, out Vector3 pontoEncostado);
            if (encostada != null)
            {
                impacto = new JogadorRede.Impacto { tipo = TipoNoZumbi(encostada), ponto = pontoEncostado, normal = -direcao };
                Carne(encostada, pontoEncostado, -direcao, 0f);
                if (!EhBraco(encostada.regiao)) return impacto;
                bracos++;
                ultimoZumbi = encostada.zumbi;
                ultimoMembro = Membros.Limbo(encostada.membro);
            }
            // o tiro atravessa braços e mãos (até dois): numa multidão, as mãos de quem ataca ficam na frente da mira e
            // comiam o tiro que era do zumbi de trás
            int n = Physics.RaycastNonAlloc(origem, direcao, _acertos, d.alcance, MascaraDoTiro, QueryTriggerInteraction.Ignore);
            System.Array.Sort(_acertos, 0, n, PorDistancia);
            // as rodas dos carros não têm colisor: o raio é conferido contra elas à parte
            float naRoda = Vehicles.Carro.TiroNasRodas(origem, direcao, d.alcance, out var carroDaRoda, out int roda, out var normalDaRoda);
            var meuVeiculo = MeuVeiculo;
            if (carroDaRoda != null && meuVeiculo != null && carroDaRoda.transform == meuVeiculo) carroDaRoda = null;
            // (29/11/2026) o morador do bunker no tiro (fora dos raios: ArmaJogador.Moradores.cs)
            float naMorador = MoradorNoRaio(origem, direcao, d.alcance, 0f, out var morador);
            bool parou = false;
            for (int i = 0; i < n; i++)
            {
                var hit = _acertos[i];
                if (meuVeiculo != null && hit.collider.transform.IsChildOf(meuVeiculo)) continue;   // (o garupa e os passageiros: o próprio veículo)
                if (morador != null && naMorador < hit.distance) return TiroNoMorador(morador, origem + direcao * naMorador, -direcao);
                // a roda antes do que o raio pegou (ou logo atrás da lataria do mesmo carro: a caixa de colisão de baixo
                // passa um pouco da roda)
                if (carroDaRoda != null && (naRoda < hit.distance
                    || (hit.rigidbody != null && hit.rigidbody.gameObject == carroDaRoda.gameObject && naRoda - hit.distance < 0.35f)))
                    return NaRoda(carroDaRoda, roda, origem + direcao * naRoda, normalDaRoda);
                // o olho fica bem no topo da cápsula do próprio jogador: o tiro para baixo (na cabeça de um zumbi perto,
                // por exemplo) batia nela, a distância zero, e soltava faíscas em cima da cabeça
                if (hit.collider == _corpo) continue;
                // um bicho (12/11/2026, a fauna): o sangue aqui, e o acerto vai ao anfitrião no fim do disparo
                if (TiroNoBicho(hit))
                {
                    impacto = new JogadorRede.Impacto { tipo = JogadorRede.TipoDeAcerto.Carne, ponto = hit.point, normal = hit.normal };
                    parou = true;
                    break;
                }
                var hitbox = hit.collider.GetComponent<Hitbox>();
                if (hitbox != null && hitbox == encostada) continue;
                // um sobrevivente: o sangue aqui, a marca na mira, e o acerto vai ao anfitrião no fim do disparo
                var parte = hitbox == null ? hit.collider.GetComponent<Sobreviventes.ParteDoSobrevivente>() : null;
                if (hit.collider.gameObject.layer == Sobreviventes.Sobrevivente.Camada && (parte == null || parte.sobrevivente == null || parte.sobrevivente.Morto)) continue;   // os corpos no chão
                if (parte != null && parte.sobrevivente != null)
                {
                    // (25/11/2026) o Capitão não sangra: o tiro para nele como num colete (ele reclama, sem perder vida)
                    bool imortal = parte.sobrevivente.Imortal;
                    if (!imortal) Sangue.Respingo(hit.point, hit.normal);
                    _gente.Add(new NaGente { parte = parte, ponto = hit.point, distancia = hit.distance });
                    _marcaAte = Time.time + 0.18f;
                    _marcaNaCabeca |= parte.regiao == Sobreviventes.RegiaoDoSobrevivente.Cabeca;
                    impacto = new JogadorRede.Impacto { tipo = imortal ? JogadorRede.TipoDeAcerto.Outro : JogadorRede.TipoDeAcerto.Carne, ponto = hit.point, normal = hit.normal };
                    parou = true;
                    break;
                }
                if (hitbox != null && hitbox.zumbi != null)
                {
                    int membro = Membros.Limbo(hitbox.membro);
                    if (membro >= 0 && hitbox.zumbi == ultimoZumbi && membro == ultimoMembro) continue;
                    ultimoZumbi = hitbox.zumbi;
                    ultimoMembro = membro;
                    Carne(hitbox, hit.point, hit.normal, hit.distance);
                    impacto = new JogadorRede.Impacto { tipo = TipoNoZumbi(hitbox), ponto = hit.point, normal = hit.normal };
                    if (EhBraco(hitbox.regiao) && ++bracos <= 2) continue;
                    parou = true;
                    break;
                }
                // outro jogador, com o fogo amigo ligado: o sangue aqui; o acerto vai ao anfitrião no fim do disparo
                var outro = OutroJogador(hit.collider);
                if (outro != null)
                {
                    Sangue.Respingo(hit.point, hit.normal);
                    _jogadores.Add((outro, hit.point, hit.distance));
                    _marcaAte = Time.time + 0.18f;
                    impacto = new JogadorRede.Impacto { tipo = JogadorRede.TipoDeAcerto.Carne, ponto = hit.point, normal = hit.normal };
                    parou = true;
                    break;
                }
                // (28/11/2026, a etapa 3 do ataque dos rebeldes) o vidro do carro com gente dentro deixa a bala passar (pega o
                // rebelde sentado); a porta e a lataria seguram
                var carroNoTiro = hit.rigidbody != null ? hit.rigidbody.GetComponent<Vehicles.Carro>() : null;
                if (carroNoTiro != null && carroNoTiro.VidroDeixaPassar(hit.point)) continue;
                // furo só no cenário (em gente e em coisas que se mexem, só as faíscas)
                var tipo = hit.collider is CharacterController || hit.rigidbody != null ? JogadorRede.TipoDeAcerto.Outro : JogadorRede.TipoDeAcerto.Cenario;
                impacto = new JogadorRede.Impacto { tipo = tipo, ponto = hit.point, normal = hit.normal };
                Efeitos.Impacto(hit.point, hit.normal);
                if (tipo == JogadorRede.TipoDeAcerto.Cenario) Sangue.FuroDeTiro(hit.point, hit.normal);
                parou = true;
                break;
            }
            if (!parou && carroDaRoda != null) return NaRoda(carroDaRoda, roda, origem + direcao * naRoda, normalDaRoda);
            if (!parou && morador != null && impacto.tipo == JogadorRede.TipoDeAcerto.Nada) return TiroNoMorador(morador, origem + direcao * naMorador, -direcao);
            return impacto;
        }

        // o tiro pegou o pneu: as faíscas (o aro) e o pedido de furar ao anfitrião
        JogadorRede.Impacto NaRoda(Vehicles.Carro carro, int roda, Vector3 ponto, Vector3 normal)
        {
            Efeitos.Impacto(ponto, normal);
            carro.Furar(roda);
            return new JogadorRede.Impacto { tipo = JogadorRede.TipoDeAcerto.Outro, ponto = ponto, normal = normal };
        }

        // folgado: com o buffer cheio, o Unity não garante que vieram os acertos mais perto (numa multidão, o raio cruza
        // várias hitboxes)
        static readonly RaycastHit[] _acertos = new RaycastHit[64];
        static readonly System.Collections.Generic.IComparer<RaycastHit> PorDistancia =
            System.Collections.Generic.Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

        static bool EhBraco(RegiaoDoCorpo r) => r == RegiaoDoCorpo.Braco;

        // um acerto num zumbi: sangue aqui na hora e a marca na mira; o acerto vai para o anfitrião no fim do disparo
        // o Oco de pedra (o sol): o tiro solta faíscas e poeira, não sangue (os outros veem um impacto "outro")
        // a pedra do sol, e o casco do Brutamonte (fora do olho): o acerto faz poeira e faíscas, sem sangue
        // (e o Blindado agachado absorvendo, 15/11/2026: Zumbi.Chefes.cs)
        static bool DePedra(Hitbox hitbox) => hitbox.zumbi != null && (hitbox.zumbi.Pedra >= 0.5f || (hitbox.zumbi.tipo == TipoDeZumbi.Brutamonte && hitbox.regiao != RegiaoDoCorpo.Olho)
                                                                     || hitbox.zumbi.Absorvendo);
        static JogadorRede.TipoDeAcerto TipoNoZumbi(Hitbox hitbox) => DePedra(hitbox) ? JogadorRede.TipoDeAcerto.Outro : JogadorRede.TipoDeAcerto.Carne;

        void Carne(Hitbox hitbox, Vector3 ponto, Vector3 normal, float distancia)
        {
            if (DePedra(hitbox)) Efeitos.Impacto(ponto, normal);
            else Sangue.Respingo(ponto, normal);
            _carne.Add(new NaCarne { hitbox = hitbox, ponto = ponto, distancia = distancia, centro = _chumboDoCentro });
            _marcaAte = Time.time + 0.18f;
            _marcaNaCabeca |= hitbox.regiao == RegiaoDoCorpo.Cabeca || hitbox.regiao == RegiaoDoCorpo.Olho;
        }

        // À queima-roupa a cabeça do zumbi (no bote) pode chegar até a câmera, e um raio que começa dentro de um colisor
        // não o acerta. Os primeiros 35 cm do tiro são conferidos à parte: a hitbox que estiver ali leva o tiro.
        Hitbox Encostada(Vector3 origem, Vector3 direcao, out Vector3 ponto)
        {
            ponto = origem;
            int n = Physics.OverlapCapsuleNonAlloc(origem, origem + direcao * 0.35f, 0.03f, _encostados, 1 << Zumbi.CamadaZumbi, QueryTriggerInteraction.Ignore);
            Hitbox melhor = null;
            float menor = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var hitbox = _encostados[i].GetComponent<Hitbox>();
                if (hitbox == null || hitbox.regiao == RegiaoDoCorpo.Corpo) continue;
                Vector3 p = _encostados[i].ClosestPoint(origem);
                float dist = (p - origem).sqrMagnitude;
                if (dist < menor) { menor = dist; melhor = hitbox; ponto = p; }
            }
            return melhor;
        }

        IEnumerator Recarregar()
        {
            Recarregando = true;
            var d = Dados;
            // a Recarga rápida (06/11/2026): as esperas e a animação dos braços 8% mais rápidas por ponto (a velocidade volta
            // no fim, ou no Update, se a recarga parar no meio)
            float rapido = 1f - 0.08f * Habilidades.Pontos(rede, Habilidade.RecargaRapida);
            // (08/12/2026) o rifle e a submetralhadora recarregam mais devagar que o Reload dos braços: ele toca mais devagar
            float velocidadeDosBracos = (d.recargaDosBracos > 0f && !d.cartuchoACartucho ? d.recargaDosBracos / d.tempoRecarga : 1f) / rapido;
            var animadorDosBracos = Animador;
            if (Mathf.Abs(velocidadeDosBracos - 1f) > 0.001f && animadorDosBracos != null)
            {
                animadorDosBracos.speed = velocidadeDosBracos;
                _animadorAcelerado = animadorDosBracos;   // (a velocidade volta nele, mesmo se a arma da mão mudar no meio)
                _recargaAcelerada = true;
            }
            bool vazia = Municao == 0;   // (19/11/2026: vazia, no fim puxa a alavanca, ou a bomba da espingarda)
            if (d.cartuchoACartucho)
            {
                // um cartucho por vez (cada um sai de uma caixa); o cartucho entra perto do fim da animação (quadro 9 a 10
                // de 13). Acabaram os cartuchos, a recarga para
                while (Municao < d.capacidade && Reserva > 0)
                {
                    Acao(ReloadId);
                    rede?.MostrarRecarga();   // (29/11/2026: o corpo recarrega para todos, JogadorRede.Recarga.cs)
                    yield return new WaitForSeconds(d.tempoRecarga * 0.72f * rapido);
                    if (Reserva <= 0) break;
                    Efeitos.Som(Efeitos.Cartucho, Boca.position, 0.7f, false);
                    Municao++;
                    GastarDaReserva(1);
                    yield return new WaitForSeconds(d.tempoRecarga * 0.28f * rapido);
                }
            }
            else
            {
                Acao(ReloadId);
                rede?.MostrarRecarga();
                // (08/12/2026) os sons do pente no tempo do que o dono vê: o corpo (a recarga nova, 1,15 e 1,88 s) ou os
                // braços da 1ª pessoa, que tocam mais devagar (os quadros do Reload deles, esticados)
                float sai = d.carregadorSai, entra = d.carregadorEntra;
                bool corpoAparece = rede != null && (rede.EmTerceiraPessoa || (rede.Passageiro != null && rede.Passageiro.ArmaNoCorpo));
                if (!corpoAparece && d.recargaDosBracos > 0f)
                {
                    sai = d.carregadorSaiDosBracos * d.tempoRecarga / d.recargaDosBracos;
                    entra = d.carregadorEntraDosBracos * d.tempoRecarga / d.recargaDosBracos;
                }
                yield return new WaitForSeconds(sai * rapido);
                Efeitos.Som(Efeitos.CarregadorSai(Atual), Boca.position, 0.6f, false);
                yield return new WaitForSeconds((entra - sai) * rapido);
                Efeitos.Som(Efeitos.CarregadorEntra(Atual), Boca.position, 0.8f, false);
                yield return new WaitForSeconds((d.tempoRecarga - entra) * rapido);
                // o pente é completado com o que houver nas caixas (o que sobrou nele continua)
                int balas = Mathf.Min(d.capacidade - Municao, Reserva);
                Municao += balas;
                GastarDaReserva(balas);
                var alavanca = vazia && balas > 0 && !d.ferrolho ? Efeitos.Engatilhar(Atual) : null;
                if (alavanca != null) Efeitos.Som(alavanca, Boca.position, 0.7f, false);
            }
            if (vazia && d.cartuchoACartucho && Municao > 0) Efeitos.Som(Efeitos.Bomba, Boca.position, 0.7f, false);
            Recarregando = false;
            _recarga = null;
            VoltarVelocidadeDosBracos();
        }

        bool _recargaAcelerada;
        Animator _animadorAcelerado;

        void VoltarVelocidadeDosBracos()
        {
            if (!_recargaAcelerada) return;
            _recargaAcelerada = false;
            if (_animadorAcelerado != null) _animadorAcelerado.speed = 1f;
            _animadorAcelerado = null;
        }

        void PararRecarga()
        {
            if (_recarga != null) StopCoroutine(_recarga);
            _recarga = null;
            Recarregando = false;
        }

        IEnumerator SomDepois(AudioClip clip, float espera, float volume)
        {
            yield return new WaitForSeconds(espera);
            Efeitos.Som(clip, Boca.position, volume, false);
        }

        // a mira numa coisa que se usa, de perto: a mais perto na linha do olhar que tem o que fazer agora (um gatilho sem
        // dica, como o da roda sem o macaco, deixa a mira passar para a porta atrás dele; gatilhos de outras coisas, como
        // as áreas internas, não contam). Um colisor sólido para a busca.
        void ProcurarAlvo(Transform cam)
        {
            _alvo = null;
            _dica = null;
            // sentado num carro ou numa moto (08/11/2026, as mãos livres): o E é de quem senta (sair), não das coisas em volta;
            // na mão de um chefe (15/11/2026): nada de E (entrar no carro ou no caiaque dali escapava da mão e deixava a cápsula
            // ligada); (05/12/2026) preso na gosma, sentado no caiaque e montando (ArmaJogador.ListaDoE.cs, SemAlvoDoE)
            if (SemAlvoDoE) return;
            // (04/12/2026) na terceira pessoa, o raio sai da câmera, pelo meio da tela (onde está a mira), e não da cabeça: a
            // gaveta do E é a que está debaixo da mira. Conta só o que fica depois da cabeça (nada entre a câmera e ela) e a
            // até o alcance da mão da cabeça. Antes, colado num armário, o raio da cabeça corria paralelo à mira, uns 50 cm
            // ao lado, e o E pegava a porta ou a gaveta vizinha
            Vector3 cabeca = cam.position, origem = cam.position, direcao = cam.forward;
            float alcance = alcanceDaMao, comeco = 0f;
            bool pelaTela = rede != null && rede.EmTerceiraPessoa && rede.cameraMundo != null;
            if (pelaTela)
            {
                var tela = rede.cameraMundo.transform;
                origem = tela.position;
                direcao = tela.forward;
                comeco = Mathf.Max(0f, Vector3.Dot(cabeca - origem, direcao));
                alcance = comeco + alcanceDaMao;
            }
            int n = Physics.RaycastNonAlloc(origem, direcao, _acertos, alcance, ~0, QueryTriggerInteraction.Collide);
            // em ordem de distância (o RaycastNonAlloc não ordena)
            for (int i = 1; i < n; i++)
            {
                var h = _acertos[i];
                int j = i - 1;
                while (j >= 0 && _acertos[j].distance > h.distance)
                {
                    _acertos[j + 1] = _acertos[j];
                    j--;
                }
                _acertos[j + 1] = h;
            }
            for (int i = 0; i < n; i++)
            {
                var hit = _acertos[i];
                if (hit.collider == _corpo) continue;
                if (pelaTela)
                {
                    // atrás da cabeça (entre a câmera e ela) ou o próprio corpo: não conta; longe demais da mão: acabou
                    if (hit.distance < comeco - 0.05f || hit.collider.transform.IsChildOf(transform)) continue;
                    if (Vector3.Distance(hit.point, cabeca) > alcanceDaMao + 0.15f) return;
                }
                var alvo = hit.collider.GetComponent<Interagivel>();
                if (alvo == null)
                {
                    // as partes dos sobreviventes (e os corpos no chão) não tapam a mochila do lado, nem o móvel o item
                    // do saque dentro dele
                    // (24/11/2026) nem o corpo caído do zumbi (as partes do boneco): o E revista o que ele deixou ali
                    // (04/12/2026) nem a cabeça do amigo encostado na proteção (a esfera do tiro sai da cápsula dele e
                    // tapava o AmigoNaMira, o curativo pela lista do E)
                    int camada = hit.collider.gameObject.layer;
                    if (hit.collider.isTrigger || camada == Sobreviventes.Sobrevivente.Camada || camada == Zombies.CorpoDeZumbi.Camada
                        || camada == JogadorRede.CamadaDaCabeca || DeDentro(i, n, hit.point, null)) continue;
                    return;
                }
                string dica = alvo.Dica(this);
                if (dica == null)
                {
                    if (hit.collider.isTrigger) continue;
                    return;
                }
                if (DeDentro(i, n, hit.point, alvo)) continue;
                if (alvo is World.ParteDoMovel primeira && hit.collider.isTrigger)
                {
                    var certa = PelaMalha(i, n, primeira, origem, direcao);
                    if (certa != alvo) { alvo = certa; dica = certa.Dica(this); }
                }
                _alvo = alvo;
                _dica = dica;
                return;
            }
        }

        // (04/12/2026) duas partes do mesmo móvel juntas no raio (a gaveta em cima da porta): as caixas delas são um pouco maiores
        // que elas, e de cima, colado no armário, o raio para a porta passava antes pela caixa da gaveta. Vale a parte que o raio
        // pega de verdade (a malha dela) primeiro; se o raio não pega a malha de nenhuma, a primeira caixa
        // (05/12/2026, a revisão da etapa 2 do Docs/28) no fogão, olhando de lado, a mira na gaveta passava antes pela caixa da
        // porta do forno (o puxador a deixa 4 cm mais funda que a porta) e o gatilho da gaveta começava até 35 cm depois do
        // dele: a janela vai a 60 cm, e o raio é medido nos triângulos de cada parte (as 153 malhas das partes que abrem são
        // legíveis e pequenas: a porta do forno tem 124 triângulos)
        // (05/12/2026, a segunda revisão) a janela acaba no primeiro sólido depois da parte (a parede): o raio que passava
        // pela sobra do gatilho do espelho-armário, sem tocar nele, atravessava a parede e abria o armário do banheiro vizinho
        // (o do outro lado dela, na mesma altura); a parte vale só se o raio pega a malha dela antes desse sólido
        World.ParteDoMovel PelaMalha(int i, int n, World.ParteDoMovel primeira, Vector3 origem, Vector3 direcao)
        {
            float limite = _acertos[i].distance + 0.6f, parede = float.MaxValue;
            int fim = i + 1;
            while (fim < n && _acertos[fim].distance <= limite)
            {
                if (TapaOE(_acertos[fim].collider)) { parede = _acertos[fim].distance + 0.01f; break; }
                fim++;
            }
            World.ParteDoMovel melhor = null;
            float menor = float.MaxValue;
            for (int j = i; j < fim; j++)
            {
                if (!(_acertos[j].collider.GetComponent<Interagivel>() is World.ParteDoMovel p) || p.Dica(this) == null) continue;
                if (NaMalha(p, origem, direcao, out float d) && d <= parede && d < menor) { menor = d; melhor = p; }
            }
            return melhor != null ? melhor : primeira;
        }

        // um sólido que para o raio do E (como no laço do ProcurarAlvo): não o próprio corpo, nem as partes dos sobreviventes,
        // dos zumbis caídos e a cabeça do amigo
        bool TapaOE(Collider c)
        {
            if (c == null || c.isTrigger || c == _corpo || c.transform.IsChildOf(transform)) return false;
            int camada = c.gameObject.layer;
            return camada != Sobreviventes.Sobrevivente.Camada && camada != Zombies.CorpoDeZumbi.Camada && camada != JogadorRede.CamadaDaCabeca;
        }

        // onde o raio pega a malha da parte: nos triângulos dela (a malha legível) ou, sem poder ler, na caixa dela (nas
        // coordenadas dela, sem a sobra do gatilho)
        static bool NaMalha(World.ParteDoMovel p, Vector3 origem, Vector3 direcao, out float distancia)
        {
            distancia = 0f;
            var filtro = p.parte != null ? p.parte.GetComponent<MeshFilter>() : null;
            var malha = filtro != null ? filtro.sharedMesh : null;
            if (malha == null) return false;
            var t = filtro.transform;
            Vector3 o = t.InverseTransformPoint(origem), d = t.InverseTransformVector(direcao);
            var local = new Ray(o, d);
            if (!malha.bounds.IntersectRay(local, out float dl)) return false;
            if (!malha.isReadable)
            {
                distancia = Vector3.Distance(t.TransformPoint(local.GetPoint(dl)), origem);
                return true;
            }
            var (v, ix) = TriangulosDa(malha);
            float k = float.MaxValue;
            for (int a = 0; a + 2 < ix.Length; a += 3)
                if (NoTriangulo(o, d, v[ix[a]], v[ix[a + 1]], v[ix[a + 2]], out float s) && s < k) k = s;
            if (k == float.MaxValue) return false;
            distancia = Vector3.Distance(t.TransformPoint(o + d * k), origem);
            return true;
        }

        // os vértices e os triângulos das malhas das partes (lidos uma vez; as malhas pintadas são do mundo e somem com ele:
        // a lista recomeça se crescer demais)
        static readonly System.Collections.Generic.Dictionary<Mesh, (Vector3[], int[])> _triangulosDasPartes = new System.Collections.Generic.Dictionary<Mesh, (Vector3[], int[])>();
        static (Vector3[], int[]) TriangulosDa(Mesh malha)
        {
            if (_triangulosDasPartes.TryGetValue(malha, out var tri)) return tri;
            if (_triangulosDasPartes.Count > 256) _triangulosDasPartes.Clear();
            tri = (malha.vertices, malha.triangles);
            _triangulosDasPartes[malha] = tri;
            return tri;
        }

        // o raio o + d·s no triângulo abc (Möller–Trumbore, dos dois lados): o s do encontro (s > 0)
        static bool NoTriangulo(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float s)
        {
            s = 0f;
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
            float det = Vector3.Dot(e1, p);
            if (det > -1e-12f && det < 1e-12f) return false;
            float inv = 1f / det;
            Vector3 q = o - a;
            float u = Vector3.Dot(q, p) * inv;
            if (u < 0f || u > 1f) return false;
            Vector3 r = Vector3.Cross(q, e1);
            float w = Vector3.Dot(d, r) * inv;
            if (w < 0f || u + w > 1f) return false;
            s = Vector3.Dot(e2, r) * inv;
            return s > 0f;
        }

        // o E na coisa da mira: aperta (Usar) ou começa a segurar (Segurar mais que 0: arrombar a porta trancada)
        /// <summary>O veículo em que ele está sentado (o tiro e o golpe do garupa e dos passageiros não pegam nele), ou null.</summary>
        Transform MeuVeiculo => rede != null && rede.Passageiro != null && rede.Passageiro.Carro != null ? rede.Passageiro.Carro.transform : null;

        // (04/12/2026, a etapa 2 do Docs/28) o E vale para a opção escolhida na lista: um toque usa; com tempo, começa a segurar
        // (e outra opção escolhida no meio cancela)
        void ApertouE()
        {
            if (_opcoes.Count == 0) return;
            var o = _opcoes[Mathf.Clamp(_escolha, 0, _opcoes.Count - 1)];
            if (o.dono == null) return;
            if (o.segurar <= 0f)
            {
                o.dono.UsarOpcao(this, o.id);
                return;
            }
            _segurando = o.dono;
            _segurandoId = o.id;
            _segurandoAlvo = _alvo;
            _segurarDesde = Time.time;
            _segurarTempo = o.segurar;
            _segurarComToque = o.toqueUsa;
        }

        // (04/12/2026, a etapa 2 do Docs/28: "tudo pelo E") saiu o segurar do clique (o conserto da barricada de tábuas, desde
        // 11/11/2026): o conserto é a opção "Consertar a barricada", segurando o E
        Interagivel _segurando;
        float _segurarDesde, _segurarTempo;
        // um toque no E (soltar antes disto, em s) usa a coisa que deixa (Interagivel.ToqueUsa)
        const float ToqueCurto = 0.3f;

        // (26/11/2026, a pedido do Pedro: "toda vez ela aparece um breve momento a barrinha como se fosse tirar") no que
        // também usa o toque curto (a mesa de oficina, a fogueira, o núcleo, o portão, a porta com as tábuas), o segurar só
        // aparece (a barra, o texto e o som) depois do tempo do toque: antes disso, ainda pode ser só um toque
        bool _segurarComToque;
        bool AindaPodeSerToque => _segurando != null && _segurarComToque && Time.time - _segurarDesde < ToqueCurto;

        /// <summary>A coisa em que o jogador está segurando o E agora (null: nenhuma, ou ainda pode ser um toque).</summary>
        public Interagivel SegurandoAgora => AindaPodeSerToque ? null : _segurando;

        // uma coisa mais adiante no raio que ganha da do acerto i (o saque dentro do móvel: veja Interagivel.GanhaDe)
        bool DeDentro(int i, int n, Vector3 ponto, Interagivel antes)
        {
            for (int j = i + 1; j < n; j++)
            {
                var outra = _acertos[j].collider.GetComponent<Interagivel>();
                if (outra != null && outra != antes && outra.GanhaDe(ponto, antes) && outra.Dica(this) != null) return true;
            }
            return false;
        }

        void OnGUI()
        {
            // com o inventário ou o menu do desenvolvedor, sem mira; gravando um vídeo, só no das armas (e, no mundo, com "a mira")
            if (MenuOnline.Aberto || MenuOnline.ComTela || MenuOnline.Cinema || (ModoVideo.Ligado && !ModoVideo.MostrarMira) || GravacaoNoMundo.SemMira) return;
            float u = Screen.height / 720f, cx = Screen.width / 2f, cy = Screen.height / 2f;
            float t = Mathf.Max(1f, Mathf.Round(2 * u));
            if (NaLuneta)
            {
                // (05/12/2026, a revisão) a luneta vista da terceira pessoa (o clique do direito): a câmera não treme (só a primeira
                // pessoa treme, EfeitosDoCorpo), e o tremor do braço e o calafrio iam só no tiro, com a cruz parada; agora a
                // cruz anda com eles, para onde o tiro vai. E o que fica no caminho do tiro perto da cabeça (a beira da porta, a
                // coluna), fora do que a luneta mostra, deixa a cruz laranja, como a mira de fora
                float rx = cx, ry = cy;
                bool bloqueada = false;
                if (rede != null && rede.EmTerceiraPessoa && rede.cameraMundo != null)
                {
                    var camL = rede.cameraMundo;
                    if (EfeitosDoCorpo.Local != null)
                    {
                        var desvio = EfeitosDoCorpo.Local.DesvioDaMira;
                        if (Quaternion.Angle(desvio, Quaternion.identity) > 0.01f)
                        {
                            Vector3 sp = camL.WorldToScreenPoint(camL.transform.position + camL.transform.rotation * (desvio * Vector3.forward) * 100f);
                            if (sp.z > 0f)
                            {
                                float escala = (float)Screen.width / Mathf.Max(1, camL.pixelWidth);
                                rx = sp.x * escala;
                                ry = Screen.height - sp.y * escala;
                            }
                        }
                    }
                    bloqueada = CameraTerceiraPessoa.MiraBloqueada.HasValue;
                }
                Luneta(cx, cy, u, rx, ry, bloqueada);
                // (05/12/2026, a revisão) a marca de acerto vai na cruz (para onde o tiro foi), não no meio da tela
                cx = rx;
                cy = ry;
            }
            else
            {
                // mira: um ponto com quatro tracinhos
                Color cor = new Color(0.95f, 0.93f, 0.85f, 0.85f);
                float g = 6 * u, l = 7 * u;
                // (18/11/2026) na terceira pessoa, com algo entre a cabeça e o alvo, a mira vai para onde o tiro bate (laranja),
                // e o meio da tela fica com um pontinho apagado
                var bloqueio = CameraTerceiraPessoa.MiraBloqueada;
                if (bloqueio.HasValue && rede != null && rede.EmTerceiraPessoa && rede.cameraMundo != null && !MaosOcupadas)
                {
                    Vector3 sp = rede.cameraMundo.WorldToScreenPoint(bloqueio.Value);
                    if (sp.z > 0f)
                    {
                        Retangulo(cx - t / 2, cy - t / 2, t, t, new Color(0.95f, 0.93f, 0.85f, 0.35f));
                        float escala = (float)Screen.width / Mathf.Max(1, rede.cameraMundo.pixelWidth);
                        cx = sp.x * escala;
                        cy = Screen.height - sp.y * escala;
                        cor = new Color(1f, 0.55f, 0.2f, 0.95f);
                    }
                }
                Retangulo(cx - t / 2, cy - t / 2, t, t, cor);
                Retangulo(cx - g - l, cy - t / 2, l, t, cor); Retangulo(cx + g, cy - t / 2, l, t, cor);
                Retangulo(cx - t / 2, cy - g - l, t, l, cor); Retangulo(cx - t / 2, cy + g, t, l, cor);
            }
            // acertou carne: quatro tracinhos diagonais (vermelhos na cabeça)
            if (Time.time < _marcaAte)
            {
                var marca = _marcaNaCabeca ? new Color(0.9f, 0.2f, 0.15f, 0.95f) : new Color(0.95f, 0.93f, 0.85f, 0.95f);
                var antes = GUI.matrix;
                GUIUtility.RotateAroundPivot(45f, new Vector2(cx, cy));
                float m = 9 * u, ml = 6 * u;
                Retangulo(cx - m - ml, cy - t / 2, ml, t, marca); Retangulo(cx + m, cy - t / 2, ml, t, marca);
                Retangulo(cx - t / 2, cy - m - ml, t, ml, marca); Retangulo(cx - t / 2, cy + m, t, ml, marca);
                GUI.matrix = antes;
            }
            if (MaosOcupadas)
            {
                var pesado = EstilosDoHud.Rotulo(Mathf.RoundToInt(15 * u), FontStyle.Bold, TextAnchor.LowerRight);
                pesado.normal.textColor = new Color(0.9f, 0.88f, 0.8f);
                // (26/11/2026, a pedido do Pedro: os textos cortados pela metade) o do pneu furado (484u) e o do rasgado (446u)
                // não cabiam nos 400u (à esquerda fica a barra de atalhos): quebravam numa caixa de uma linha só, e a de cima
                // saía cortada no alto. Agora em duas linhas de propósito, o que fazer embaixo, com a altura delas, subindo a
                // partir do fundo de antes (altura − 20u; em cima, nada até os símbolos dos estados, em altura − 132u)
                // (a segunda revisão de 05/12/2026) nadando, o G não larga: sair da água, em vez do "G: LARGAR"
                bool naAgua = NaAgua;
                string largar = naAgua ? "SAIA DA ÁGUA PARA LARGAR" : "G: LARGAR";
                _conteudoDoPneu.text = Inventario.CarregandoPeixe   // (16/12/2026: o peixe grande)
                    ? $"{Inventario.TextoDoPeixeNasMaos}  ·  PESADO{(naAgua ? "\n" : "  ·  ")}{largar}"
                    : Inventario.PneuDasMaosFurado
                    ? $"PNEU FURADO NAS MÃOS ({Inventario.EstadoDoPneuNasMaos}%)\nR: REMENDAR  ·  {largar}"
                    : Inventario.EstadoDoPneuNasMaos == 0 ? $"PNEU RASGADO NAS MÃOS (SEM REMENDO)\n{largar}"
                    : naAgua ? $"PNEU NAS MÃOS ({Inventario.EstadoDoPneuNasMaos}%)  ·  PESADO\n{largar}"
                    : $"PNEU NAS MÃOS ({Inventario.EstadoDoPneuNasMaos}%)  ·  PESADO  ·  {largar}";
                float altoDoPneu = Mathf.Max(30f * u, pesado.CalcHeight(_conteudoDoPneu, 400f * u));
                GUI.Label(new Rect(Screen.width - 420 * u, Screen.height - 20 * u - altoDoPneu, 400 * u, altoDoPneu), _conteudoDoPneu, pesado);
            }
            else if (ComArma)
            {
                var d = Dados;
                var estilo = EstilosDoHud.Rotulo(Mathf.RoundToInt(22 * u), FontStyle.Bold, TextAnchor.LowerRight, true);
                estilo.normal.textColor = Municao == 0 ? new Color(1f, 0.45f, 0.4f) : new Color(0.9f, 0.88f, 0.8f);
                // o pente e, menor, as balas do calibre dela nas caixas da mochila (o texto só é refeito quando muda)
                GUI.Label(new Rect(Screen.width - 260 * u, Screen.height - 50 * u, 240 * u, 36 * u), TextoDaMunicao(d, Mathf.RoundToInt(15 * u)), estilo);
                var nome = EstilosDoHud.Rotulo(Mathf.RoundToInt(14 * u), FontStyle.Bold, TextAnchor.LowerRight, true);
                nome.normal.textColor = new Color(0.75f, 0.73f, 0.66f);
                int desgaste = Inventario != null ? Inventario.DesgasteDe(_id) : 0;
                // (mais largo desde o rifle de precisão de sucata, 09/11/2026: o nome comprido quebrava a linha)
                GUI.Label(new Rect(Screen.width - 560 * u, Screen.height - 74 * u, 540 * u, 24 * u), NomeDaArma(d, desgaste), nome);
                if (desgaste >= 100 || Time.time < _emperrouAte)
                {
                    var aviso = EstilosDoHud.Rotulo(Mathf.RoundToInt(15 * u), FontStyle.Bold, TextAnchor.LowerRight, true);
                    aviso.normal.textColor = new Color(1f, 0.5f, 0.42f);
                    // (26/11/2026, a pedido do Pedro: os textos cortados pela metade) 420u: o "ARMA QUEBRADA: USE UM KIT DE
                    // REPARO" (328u) ficava a 2% do fim dos 340u, e qualquer diferença no desenho da letra o quebrava numa
                    // segunda linha cortada (à esquerda, nessa altura, não há nada)
                    GUI.Label(new Rect(Screen.width - 440 * u, Screen.height - 122 * u, 420 * u, 24 * u),
                        desgaste >= 100 ? "ARMA QUEBRADA: USE UM KIT DE REPARO" : "EMPERROU", aviso);
                }
                if (Time.time < _semMunicaoAte)
                {
                    var aviso = EstilosDoHud.Rotulo(Mathf.RoundToInt(15 * u), FontStyle.Bold, TextAnchor.LowerRight, true);
                    aviso.normal.textColor = new Color(1f, 0.5f, 0.42f);
                    GUI.Label(new Rect(Screen.width - 360 * u, Screen.height - 98 * u, 340 * u, 24 * u), $"SEM {(Itens.NomeDaMunicao(d.calibre).StartsWith("munição") ? "" : "MUNIÇÃO ")}{Itens.NomeDaMunicao(d.calibre).ToUpperInvariant()}", aviso);
                }
            }
            // o que se usa com E (pegar um item ou uma arma do painel, abrir a porta, acender a luz): desde 04/12/2026 (a etapa 2
            // do Docs/28), as bolinhas e a lista de opções presa à coisa, com a barra do segurar embaixo (ArmaJogador.ListaDoE.cs)
            DesenharOE(cx, cy, u);
        }

        // o texto sem as marcas de cor do texto rico (<color=...> e </color>)
        static string SemCor(string t)
        {
            if (t.IndexOf('<') < 0) return t;
            var sb = new System.Text.StringBuilder(t.Length);
            for (int i = 0; i < t.Length; i++)
            {
                if (t[i] == '<')
                {
                    int f = t.IndexOf('>', i);
                    if (f > i && (string.CompareOrdinal(t, i, "<color", 0, 6) == 0 || string.CompareOrdinal(t, i, "</color", 0, 7) == 0))
                    {
                        i = f;
                        continue;
                    }
                }
                sb.Append(t[i]);
            }
            return sb.ToString();
        }

        // os textos do HUD da arma, refeitos só quando o que eles mostram muda (eram novos a cada quadro)
        string _textoDaMunicao, _nomeDaArma;
        int _municaoNoTexto = int.MinValue, _reservaNoTexto, _tamanhoNoTexto, _desgasteNoNome = -1;
        object _armaNoNome;

        string TextoDaMunicao(DadosDaArma d, int tamanho)
        {
            if (Recarregando && !d.cartuchoACartucho) return "RECARREGANDO";
            int reserva = SemFim ? -1 : Reserva;
            if (_textoDaMunicao == null || Municao != _municaoNoTexto || reserva != _reservaNoTexto || tamanho != _tamanhoNoTexto)
            {
                _municaoNoTexto = Municao;
                _reservaNoTexto = reserva;
                _tamanhoNoTexto = tamanho;
                _textoDaMunicao = $"{Municao}<size={tamanho}> / {(reserva < 0 ? "∞" : reserva.ToString())}</size>";
            }
            return _textoDaMunicao;
        }

        string NomeDaArma(DadosDaArma d, int desgaste)
        {
            if (_nomeDaArma == null || !ReferenceEquals(d, _armaNoNome) || desgaste != _desgasteNoNome)
            {
                _armaNoNome = d;
                _desgasteNoNome = desgaste;
                _nomeDaArma = $"{(d.nomeNoHud ?? d.nome).ToUpperInvariant()}  ·  {Itens.NomeDoCalibre(d.calibre).ToUpperInvariant()}{(desgaste > 0 ? $"  ·  {100 - desgaste}%" : "")}";
            }
            return _nomeDaArma;
        }

        /// <summary>
        /// A luneta na tela: o círculo do tamanho da altura da tela, preto em volta (com a borda escurecendo para dentro)
        /// e o retículo: as linhas grossas vêm da borda e afinam perto do meio, com um ponto vermelho no centro.
        /// </summary>
        /// <summary>
        /// (05/12/2026, os textos sobrepostos) até onde sobe, no canto de baixo à direita, o que o <see cref="OnGUI"/> desenha da
        /// arma na mão: a munição, o nome dela e os avisos (sem munição, emperrou, quebrada); <see cref="Screen.height"/> sem
        /// nada (o script desligado, a tela aberta, sem arma). O velocímetro do piloto armado da moto sobe para cima disto.
        /// </summary>
        public float TopoDoHudDaArma(float u)
        {
            if (!isActiveAndEnabled || MenuOnline.Aberto || MenuOnline.ComTela || MenuOnline.Cinema || (ModoVideo.Ligado && !ModoVideo.MostrarMira)
                || GravacaoNoMundo.SemMira || MaosOcupadas || !ComArma) return Screen.height;   // (o pneu nas mãos não entra no veículo)
            int desgaste = Inventario != null ? Inventario.DesgasteDe(_id) : 0;
            if (desgaste >= 100 || Time.time < _emperrouAte) return Screen.height - 122f * u;
            if (Time.time < _semMunicaoAte) return Screen.height - 98f * u;
            return Screen.height - 74f * u;
        }

        // o círculo fica no meio da tela; a cruz, em (rx, ry): para onde o tiro vai (com o tremor, um pouco fora do meio).
        // 'bloqueada': algo perto da cabeça no caminho do tiro, a cruz laranja (05/12/2026)
        static void Luneta(float cx, float cy, float u, float rx, float ry, bool bloqueada)
        {
            if (_texturaDaLuneta == null) _texturaDaLuneta = TexturaDaLuneta();
            float lado = Screen.height;
            var r = new Rect(cx - lado / 2f, cy - lado / 2f, lado, lado);
            GUI.DrawTexture(r, _texturaDaLuneta);
            Retangulo(0f, 0f, r.x + 1f, Screen.height, Color.black);
            Retangulo(r.xMax - 1f, 0f, Screen.width - r.xMax + 1f, Screen.height, Color.black);
            var preto = bloqueada ? new Color(0.95f, 0.5f, 0.15f, 0.92f) : new Color(0f, 0f, 0f, 0.92f);
            float fino = Mathf.Max(1f, Mathf.Round(1.5f * u)), grosso = Mathf.Round(5f * u), raio = lado * 0.47f, vao = lado * 0.15f;
            // (05/12/2026, a revisão) as linhas vão de borda a borda do círculo (preso no meio da tela) na altura e na coluna
            // da cruz: com a cruz fora do meio, elas não entram mais na moldura preta (laranja, apareciam por cima dela)
            float hx = Mathf.Sqrt(Mathf.Max(0f, raio * raio - (ry - cy) * (ry - cy)));
            float hy = Mathf.Sqrt(Mathf.Max(0f, raio * raio - (rx - cx) * (rx - cx)));
            float esq = cx - hx, dir = cx + hx, cima = cy - hy, baixo = cy + hy;
            Retangulo(esq, ry - fino / 2f, dir - esq, fino, preto);
            Retangulo(rx - fino / 2f, cima, fino, baixo - cima, preto);
            Retangulo(esq, ry - grosso / 2f, Mathf.Max(0f, rx - vao - esq), grosso, preto);
            Retangulo(rx + vao, ry - grosso / 2f, Mathf.Max(0f, dir - rx - vao), grosso, preto);
            Retangulo(rx - grosso / 2f, ry + vao, grosso, Mathf.Max(0f, baixo - ry - vao), preto);
            Retangulo(rx - grosso / 2f, cima, grosso, Mathf.Max(0f, ry - vao - cima), preto);
            float ponto = Mathf.Max(2f, Mathf.Round(3f * u));
            Retangulo(rx - ponto / 2f, ry - ponto / 2f, ponto, ponto, bloqueada ? new Color(1f, 0.6f, 0.2f, 0.95f) : new Color(0.85f, 0.12f, 0.08f, 0.95f));
        }

        // o círculo da luneta: transparente no meio, escurecendo perto da borda e preto fora
        static Texture2D TexturaDaLuneta()
        {
            const int n = 512;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.33f, 0.47f, d)) * 0.7f, Mathf.InverseLerp(0.465f, 0.475f, d));
                    px[y * n + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Luneta", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static void Retangulo(float x, float y, float w, float h, Color c)
        {
            var antes = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = antes;
        }
    }
}
