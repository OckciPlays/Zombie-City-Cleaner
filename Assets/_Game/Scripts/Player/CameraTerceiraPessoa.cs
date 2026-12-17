using UnityEngine;
using UnityEngine.InputSystem;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.Video;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A visão de terceira pessoa do dono (28/10/2026, a pedido: "para eu poder alternar entre as duas"): a câmera atrás do
    /// ombro direito.
    /// <para>
    /// (05/12/2026, a pedido do Pedro: "esse sistema já deve ficar morto. Eu quero realmente colocar o jogo em terceira
    /// pessoa ... mas não exclua o sistema") a pé, o jogo é sempre em terceira pessoa: sem o V e sem nada que volte para a
    /// primeira pessoa (a luneta abre na tela, vista daqui; a proteção espia pela quina daqui). A primeira pessoa a pé fica
    /// guardada atrás de <see cref="PrimeiraPessoaAPe"/>: ligada, o V volta a trocar as duas vistas, como antes. Ela só
    /// continua nos veículos (o carro e a moto, para dar a partida: <see cref="PassageiroDoCarro.CameraDeTrasNoVeiculo"/>).
    /// </para>
    /// <para>
    /// A cabeça continua sendo o olho do jogo: o tiro, o soco, o E, o largar e a lanterna saem dela (<see cref="Mira"/>, em
    /// <see cref="JogadorRede.Olho"/>), na direção do que está no meio da tela (o primeiro ponto que o raio da câmera pega
    /// depois da cabeça), e a câmera só olha de trás. O corpo do dono aparece inteiro, com o que está na mão, e os braços de
    /// primeira pessoa somem.
    /// </para>
    /// <para>
    /// (04/12/2026, a pedido do Pedro: dentro das casas "fica um pouco difícil de enxergar os objetos para abrir, para pegar")
    /// com teto em cima da cabeça, a câmera fica mais perto e mais alta (<see cref="ombroDentro"/>); e, encostada no corpo,
    /// ele fica meio transparente (o pontilhado do shader das roupas, <see cref="JogadorRede.DesbotarCorpo"/>), em vez de
    /// sumir de uma vez com a arma junto.
    /// </para>
    /// Sai da frente no carro (que tem a câmera dele) e gravando um vídeo; no capô e na sinuca, a câmera deles parte daqui e
    /// volta para cá (05/12/2026).
    /// </summary>
    [DefaultExecutionOrder(100)]   // depois do movimento (a cabeça), do carro e da arma, antes do quadro ser desenhado
    public partial class CameraTerceiraPessoa : MonoBehaviour   // (a primeira pessoa na pesca e no caiaque: CameraTerceiraPessoa.Pesca.cs)
    {
        public JogadorRede rede;
        public MovimentoPrimeiraPessoa movimento;
        public ArmaJogador arma;
        public TelaDoCapo capo;

        [Tooltip("A câmera em relação à cabeça (x para a direita, y para cima, z para a frente).")]
        public Vector3 ombro = new Vector3(0.5f, 0.15f, -2.3f);
        [Tooltip("A mesma, mirando: mais perto do ombro.")]
        public Vector3 ombroMirando = new Vector3(0.55f, 0.08f, -1.2f);
        [Tooltip("Dentro de casa (com teto em cima da cabeça): mais perto e mais alta, e o corpo tapa menos a tela (04/12/2026).")]
        public Vector3 ombroDentro = new Vector3(0.42f, 0.32f, -1.45f);
        [Tooltip("A de dentro de casa, mirando.")]
        public Vector3 ombroDentroMirando = new Vector3(0.5f, 0.2f, -0.9f);
        [Tooltip("O raio da esfera que procura as paredes entre a cabeça e a câmera.")]
        public float raio = 0.2f;
        [Tooltip("A câmera a esta distância (m) da cabeça ou do peito: o corpo começa a ficar transparente (04/12/2026).")]
        public float desbotarDe = 0.9f;
        [Tooltip("A esta distância, o corpo fica no máximo de transparente.")]
        public float desbotarAte = 0.3f;
        [Range(0f, 1f), Tooltip("O máximo de transparente (1: some).")]
        public float desbotarMaximo = 0.78f;
        public float alcanceDaMira = 200f;
        [Tooltip("Até esta distância da cabeça (m), o que fica no caminho do tiro puxa a mira para ele (a parede, a proteção);"
                 + " mais longe, não (as árvores no fundo, perto da linha, faziam a mira pular).")]
        public float bloqueioPerto = 6f;

        /// <summary>
        /// Para religar a primeira pessoa a pé (o V a pé, a luneta segurando o direito e o espiar na primeira pessoa, a câmera
        /// de trás do carro na mesma escolha): true aqui. Desde 05/12/2026, false: a pé, sempre a terceira pessoa.
        /// </summary>
        const bool PrimeiraPessoaAPeDeSaida = false;

        /// <summary>
        /// A primeira pessoa a pé guardada (05/12/2026): false, a pé é sempre a terceira pessoa (sem o V); true, volta o V a pé
        /// e tudo o que a primeira pessoa a pé fazia. Começa cada Play com <see cref="PrimeiraPessoaAPeDeSaida"/>.
        /// </summary>
        public static bool PrimeiraPessoaAPe { get; set; } = PrimeiraPessoaAPeDeSaida;

        static bool _escolhaAPe = true;

        /// <summary>
        /// A pé, a terceira pessoa: sempre, sem <see cref="PrimeiraPessoaAPe"/>; com ela, a escolha do V (e a câmera de trás
        /// do carro é a mesma escolha, como antes de 05/12/2026).
        /// </summary>
        public static bool Ligada { get => !PrimeiraPessoaAPe || _escolhaAPe; set => _escolhaAPe = value; }

        // o domínio não recarrega entre um Play e outro (ProjectSettings/EditorSettings: m_EnterPlayModeOptions 3): as
        // escolhas estáticas voltam ao começo
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            PrimeiraPessoaAPe = PrimeiraPessoaAPeDeSaida;
            _escolhaAPe = true;
            NaProtecao = false;
            NoCraft = false;
            MiraBloqueada = null;
        }

        /// <summary>
        /// (05/12/2026) espiando pela quina da proteção alta, mirando (o ProtecaoDoJogador põe, no espaço da cabeça): o olho do
        /// tiro (<see cref="Mira"/>) e a câmera saem pela quina, como saía o olho da primeira pessoa.
        /// </summary>
        public Vector3 Espiada { get; set; }

        /// <summary>(05/12/2026) o ombro da câmera: 1 o direito; -1 o esquerdo (encostado na proteção alta com a quina da esquerda livre).</summary>
        public float LadoDoOmbro { get; set; } = 1f;

        /// <summary>Encostado numa proteção sem mirar (ProtecaoDoJogador, 18/11/2026): atrás do ombro, mesmo sem o V.</summary>
        public static bool NaProtecao { get; set; }

        /// <summary>No meio da animação do craft (AnimacaoDoCraft, 25/11/2026): atrás do ombro, mesmo sem o V.</summary>
        public static bool NoCraft { get; set; }

        /// <summary>A câmera está atrás do jogador agora (a pé, fora do capô e da luneta).</summary>
        public bool Ativa { get; private set; }

        /// <summary>O olho do jogo na terceira pessoa: na cabeça, olhando para o que está no meio da tela.</summary>
        public Transform Mira { get; private set; }

        /// <summary>
        /// (06/12/2026) da <see cref="Mira"/> até o ponto que ela pega agora (m; sem nada, o alcance): a arma do corpo aponta para
        /// esse ponto (<c>JogadorRede.ArmaNaMira.cs</c>).
        /// </summary>
        public float DistanciaDaMira { get; private set; } = 60f;

        /// <summary>
        /// Na terceira pessoa, o que fica entre a cabeça (de onde sai o tiro) e o que está no meio da tela (18/11/2026, a
        /// pedido: "quando isso ocorrer, deveria trocar a mira e a mira começar a apontar no objeto que está impedindo o
        /// trajeto"): o ponto onde o tiro vai bater; a mira é desenhada nele (ArmaJogador.OnGUI). Null: o caminho está livre.
        /// </summary>
        public static Vector3? MiraBloqueada { get; private set; }

        // ao trocar de câmera, o ponto que a mira marcava: a nova câmera é virada para marcar o mesmo (18/11/2026, a pedido:
        // "eu mirando no mesmo local, sem alterar em nada a mira, o tiro sai diferente")
        Vector3? _realinhar;

        // o que a câmera atravessa: o próprio jogador e os outros, os braços, o retrato, os zumbis e os pedaços deles
        static readonly int MascaraDaCamera = ~((1 << 2) | (1 << JogadorRede.CamadaJogador) | (1 << JogadorRede.CamadaBracos) | (1 << JogadorRede.CamadaDaCabeca)
                                                | (1 << JogadorRede.CamadaRetrato) | (1 << Zumbi.CamadaZumbi) | (1 << CorpoDeZumbi.Camada));
        // o que a mira pega: o mesmo que o tiro (as hitboxes dos zumbis também), sem os jogadores
        static readonly int MascaraDaMira = ~((1 << 2) | (1 << 16) | (1 << JogadorRede.CamadaJogador) | (1 << JogadorRede.CamadaBracos)
                                              | (1 << JogadorRede.CamadaRetrato) | (1 << CorpoDeZumbi.Camada));
        static readonly RaycastHit[] _acertos = new RaycastHit[16];

        Vector3 _ombro;
        float _distancia;
        // dentro de casa (o teto a até 2,4 m da cabeça), olhado a cada 0,2 s; e o quanto o corpo está transparente agora
        bool _dentro;
        float _olharOTeto, _desbotar;
        // o que conta como teto: o mesmo do Tempo.SobTeto (as casas), sem os carros
        const int MascaraDoTeto = (1 << 0) | (1 << 1);

        /// <summary>A posição da câmera em relação à cabeça agora: dentro de casa ou fora, mirando ou não.</summary>
        // (04/12/2026, a etapa 2) de mãos livres, o direito segurado (o zoom para escolher a gaveta) chega a câmera como mirando
        Vector3 OmbroAlvo
        {
            get
            {
                var o = rede.Mirando.Value || (arma != null && arma.ZoomDasMaos)
                    ? (_dentro ? ombroDentroMirando : ombroMirando) : (_dentro ? ombroDentro : ombro);
                o.x *= LadoDoOmbro;   // (05/12/2026: na proteção, o ombro do lado da quina)
                return o;
            }
        }
        // o que foi aplicado (a câmera, o corpo e os braços); o carro mexe em tudo, e na volta aplica de novo
        bool _conhecida, _aplicada;
        // (05/12/2026) saindo do veículo com a câmera de trás: a de terceira pessoa começa já atrás do ombro (sem vir da cabeça)
        bool _doVeiculoDeTras;

        void Awake()
        {
            if (rede == null) rede = GetComponent<JogadorRede>();
            if (movimento == null) movimento = GetComponent<MovimentoPrimeiraPessoa>();
            if (arma == null) arma = GetComponent<ArmaJogador>();
            if (capo == null) capo = GetComponent<TelaDoCapo>();
            Mira = new GameObject("Mira").transform;
            Mira.SetParent(movimento.cabeca, false);
            _ombro = ombro;
        }

        void Update()
        {
            if (!rede.IsSpawned || !rede.IsOwner || !MenuOnline.Controla) return;
            // (05/12/2026) a pé, sem o V: sempre a terceira pessoa (o código abaixo fica guardado para a PrimeiraPessoaAPe);
            // (16/12/2026) menos na pesca e no caiaque, que têm o V deles (CameraTerceiraPessoa.Pesca.cs)
            if (!PrimeiraPessoaAPe) { VNaPesca(); return; }
            // no carro, o V é do carro (a mesma escolha)
            if (rede.Passageiro != null && rede.Passageiro.NoCarro) return;
            var teclado = Keyboard.current;
            if (teclado != null && teclado.vKey.wasPressedThisFrame)
            {
                _realinhar = PontoMirado();
                Ligada = !Ligada;
            }
        }

        void LateUpdate()
        {
            if (!rede.IsSpawned || !rede.IsOwner) return;
            if (rede.Passageiro != null && rede.Passageiro.NoCarro)
            {
                // o carro cuida da câmera, do corpo e dos braços; na saída, esta volta (a pé, a terceira pessoa)
                Ativa = false;
                _conhecida = false;
                _doVeiculoDeTras = PassageiroDoCarro.CameraDeTrasNoVeiculo && !PrimeiraPessoaAPe;
                Mira.localRotation = Quaternion.identity;
                Mira.localPosition = Vector3.zero;
                _desbotar = 0f;
                rede.DesbotarCorpo(0f);
                return;
            }
            // (05/12/2026) a luneta só leva à primeira pessoa com ela religada a pé (segurando o direito, como antes); senão
            // ela abre na tela, vista daqui (o clique do direito, ArmaJogador)
            bool naLuneta = PrimeiraPessoaAPe && arma.ComArma && rede.Mirando.Value && arma.Dados.fovLuneta > 0f;
            // (05/12/2026, a revisão) no capô aberto, esta continua: a tela do capô leva a câmera daqui (de trás do ombro) até o
            // motor e a traz de volta (TelaDoCapo). Antes ela saía da frente, e a câmera pulava para a cabeça, com o corpo escondido
            // e, no último quadro, os braços de primeira pessoa com a arma na mão. Com a primeira pessoa a pé religada, como antes
            bool noCapo = PrimeiraPessoaAPe && capo != null && capo.Aberta;
            // (16/12/2026) a primeira pessoa da pesca e do caiaque, escolhida no V (CameraTerceiraPessoa.Pesca.cs)
            bool pesca = PrimeiraNaPescaAgora;
            bool querer = ((Ligada && !pesca) || NaProtecao || NoCraft) && !noCapo && !naLuneta && !ModoVideo.Ligado;
            AntesDeAplicar(querer, pesca);
            if (!_conhecida || querer != _aplicada) Aplicar(querer);
            if (!querer)
            {
                MiraBloqueada = null;
                if (_realinhar.HasValue) Realinhar(false);
                return;
            }
            // (05/12/2026) o olho do tiro pela quina da proteção (zero fora dela)
            Mira.localPosition = Espiada;
            if (_realinhar.HasValue) Realinhar(true);

            float dt = Time.deltaTime;
            Posicionar(dt);
            Desbotar(dt);
            if (rede.cameraBracos.enabled) rede.cameraBracos.enabled = false;   // a arma (trocando, saindo da luneta) liga de novo
            Apontar();
        }

        void Aplicar(bool terceira)
        {
            _conhecida = true;
            _aplicada = terceira;
            Ativa = terceira;
            var cam = rede.cameraMundo.transform;
            Mira.localRotation = Quaternion.identity;
            Mira.localPosition = Vector3.zero;
            if (terceira)
            {
                // a câmera sai da cabeça para trás, aos poucos; descendo do veículo que estava na câmera de trás, ela já começa
                // atrás do ombro (05/12/2026: da cabeça, parecia um lampejo de primeira pessoa; a parede perto puxa na hora)
                _ombro = OmbroAlvo;
                _distancia = _doVeiculoDeTras ? Mathf.Max(0f, -_ombro.z) : 0f;
                _doVeiculoDeTras = false;
                rede.cameraBracos.enabled = false;
                return;
            }
            cam.localPosition = Vector3.zero;
            cam.localRotation = Quaternion.identity;
            _desbotar = 0f;
            rede.DesbotarCorpo(0f);
            rede.CorpoDoDono(false);
            rede.cameraBracos.enabled = !arma.NaLuneta;
        }

        // a câmera atrás do ombro: primeiro para o lado (sem passar de uma parede ao lado), depois para trás, até a parede;
        // aproxima na hora e afasta devagar
        void Posicionar(float dt)
        {
            var cabeca = movimento.cabeca;
            Quaternion rot = cabeca.rotation;
            // (05/12/2026) espiando pela quina, a câmera sai junto com o olho
            Vector3 olho = Mira.position;
            if (Time.time >= _olharOTeto)
            {
                _olharOTeto = Time.time + 0.2f;
                // só o teto baixo: a AreaInterna do bunker sobe acima do chão e pegava o pátio, a céu aberto; e nos lugares de
                // pé-direito alto (o galpão, a garagem do bunker) a câmera de fora cabe
                _dentro = Physics.Raycast(olho, Vector3.up, 2.4f, MascaraDoTeto, QueryTriggerInteraction.Ignore);
            }
            _ombro = Vector3.Lerp(_ombro, OmbroAlvo, 1f - Mathf.Exp(-10f * dt));

            Vector3 noOmbro = NoOmbro(olho, rot);

            Vector3 tras = rot * Vector3.back;
            float longe = Mathf.Max(0f, -_ombro.z);
            float d = longe;
            if (longe > 0f && Physics.SphereCast(noOmbro, raio, tras, out var atras, longe, MascaraDaCamera, QueryTriggerInteraction.Ignore))
                d = Mathf.Max(0f, atras.distance - 0.02f);
            _distancia = d < _distancia ? d : Mathf.Lerp(_distancia, d, 1f - Mathf.Exp(-4f * dt));
            Vector3 pos = noOmbro + tras * _distancia;
            // (05/12/2026, a revisão) na água, a câmera fica do mesmo lado da superfície que a cabeça: nadando e olhando um pouco
            // para cima, ela descia para baixo da água (a tela azul e o som abafado com a cabeça fora), e o contrário mergulhado.
            // A água não tem colisor (Agua), e a esfera de cima não a pega
            if (Agua.Nivel(pos, out float nivel))
                pos.y = olho.y >= nivel ? Mathf.Max(pos.y, nivel + 0.1f) : Mathf.Min(pos.y, nivel - 0.1f);
            rede.cameraMundo.transform.SetPositionAndRotation(pos, rot);
        }

        // o ponto ao lado da cabeça de onde a câmera vai para trás: o ombro, mas sem passar de uma parede ao lado (nos lugares
        // apertados, ele chega mais perto da cabeça)
        Vector3 NoOmbro(Vector3 olho, Quaternion rot)
        {
            Vector3 lado = rot * new Vector3(_ombro.x, _ombro.y, 0f);
            float l = lado.magnitude;
            if (l > 0.001f && Physics.SphereCast(olho, raio, lado / l, out var aoLado, l, MascaraDaCamera, QueryTriggerInteraction.Ignore))
                return olho + lado / l * Mathf.Max(0f, aoLado.distance - 0.02f);
            return olho + lado;
        }

        // (04/12/2026, a pedido do Pedro: "Corpo transparente de perto") a câmera perto da cabeça ou do peito (encostada numa
        // parede atrás, dentro das casas): o corpo vai ficando transparente (o pontilhado), em vez de sumir de uma vez com a
        // arma; ele só some (a sombra) com a câmera dentro da cabeça. Fica transparente rápido e volta devagar
        void Desbotar(float dt)
        {
            Vector3 camera = rede.cameraMundo.transform.position;
            float perto = Vector3.Distance(camera, movimento.cabeca.position);
            if (rede.ossoPeito != null) perto = Mathf.Min(perto, Vector3.Distance(camera, rede.ossoPeito.position));
            float alvo = Mathf.InverseLerp(desbotarDe, desbotarAte, perto) * desbotarMaximo;
            // (05/12/2026, a revisão) com a luneta aberta (o clique do direito), o corpo some (fica a sombra): de ombro colado
            // numa parede, a câmera fica logo atrás da cabeça, e a cabeça e a arma tapavam boa parte do círculo da luneta. O
            // desbotar fica no valor de agora, para o corpo não voltar opaco por uns quadros quando a luneta fecha
            if (arma != null && arma.NaLuneta)
            {
                _desbotar = alvo;
                rede.DesbotarCorpo(0f);
                rede.CorpoDoDono(false);
                return;
            }
            // (05/12/2026, a revisão) abrindo o capô, a TelaDoCapo (depois daqui) leva a câmera de trás do ombro até o motor, e o
            // caminho passa pelo corpo: ele fica transparente na primeira metade e some (a sombra) antes de a câmera chegar
            // nele; fechando, o contrário, e o desbotar volta devagar daqui. (A segunda revisão) partindo do valor de agora: o
            // corpo que já estava transparente (a câmera na parede) não fica opaco num quadro ao abrir
            if (capo != null && capo.Aberta)
            {
                float s = capo.Progresso;
                float doCapo = desbotarMaximo * Mathf.Clamp01(s * 2f);
                _desbotar = Mathf.Max(Mathf.MoveTowards(_desbotar, alvo, (alvo > _desbotar ? 6f : 2.5f) * dt), doCapo);
                rede.DesbotarCorpo(_desbotar);
                rede.CorpoDoDono(s < 0.6f);
                return;
            }
            _desbotar = Mathf.MoveTowards(_desbotar, alvo, (alvo > _desbotar ? 6f : 2.5f) * dt);
            rede.CorpoDoDono(perto >= 0.12f);
            rede.DesbotarCorpo(_desbotar);
        }

        // a mira: da cabeça para o primeiro ponto que o raio do meio da tela pega depois dela (o que está entre a câmera e
        // a cabeça não conta); sem nada, para longe na direção da câmera
        void Apontar()
        {
            var cam = rede.cameraMundo.transform;
            Vector3 olho = Mira.position;   // (a cabeça; espiando pela quina, a quina: 05/12/2026)
            Vector3 frente = cam.forward;
            float comeco = Mathf.Max(0f, Vector3.Dot(olho - cam.position, frente));
            Vector3 alvo = cam.position + frente * alcanceDaMira;
            int n = Physics.RaycastNonAlloc(cam.position, frente, _acertos, alcanceDaMira, MascaraDaMira, QueryTriggerInteraction.Ignore);
            float perto = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = _acertos[i];
                if (h.distance <= comeco || h.distance >= perto) continue;
                perto = h.distance;
                alvo = h.point;
            }
            Vector3 para = alvo - olho;
            // um alvo colado na cabeça (ou atrás dela) não dá direção: a da câmera
            // (04/12/2026) pelo ângulo, e não pelo comprimento: antes, com o ponto a menos de 0,5 m (colado num armário), a
            // Mira ia reto pela câmera a partir da cabeça, numa linha paralela à mira, uns 50 cm à esquerda (o soco e o tiro
            // de perto pegavam a porta do lado)
            float ateOAlvo = para.magnitude;
            bool peloAlvo = ateOAlvo > 0.05f && Vector3.Dot(para / ateOAlvo, frente) > 0.15f;
            Mira.rotation = peloAlvo ? Quaternion.LookRotation(para, cam.up) : cam.rotation;
            DistanciaDaMira = peloAlvo ? ateOAlvo : alcanceDaMira;
            // o que fica no caminho da cabeça até o alvo (o tiro bate nele): a mira vai para lá, só quando está perto (23/11/2026:
            // só um auxílio; de longe, as árvores perto da linha faziam a mira pular de uma para outra)
            MiraBloqueada = null;
            float ate = para.magnitude;
            if (ate > 0.3f && Physics.Raycast(olho, para / ate, out var bloqueio, Mathf.Min(ate - 0.15f, bloqueioPerto), MascaraDaMira, QueryTriggerInteraction.Ignore))
                MiraBloqueada = bloqueio.point;
        }

        // o ponto que a mira marca agora (o primeiro que o tiro pega): da Mira na terceira pessoa, da cabeça na primeira
        Vector3 PontoMirado()
        {
            var cabeca = movimento.cabeca;
            Vector3 olho = Ativa ? Mira.position : cabeca.position;
            Vector3 dir = Ativa ? Mira.forward : cabeca.forward;
            return Physics.Raycast(olho, dir, out var h, alcanceDaMira, MascaraDaMira, QueryTriggerInteraction.Ignore) ? h.point : olho + dir * 60f;
        }

        // vira o olhar para a câmera de agora marcar o mesmo ponto de antes da troca: na terceira pessoa, a linha do meio da
        // tela sai do ombro (ao lado da cabeça); na primeira, da cabeça
        void Realinhar(bool terceira)
        {
            Vector3 ponto = _realinhar.Value;
            _realinhar = null;
            var cabeca = movimento.cabeca;
            Vector3 olho = cabeca.position;
            Quaternion rot = cabeca.rotation;
            if (terceira) _ombro = OmbroAlvo;
            for (int i = 0; i < 3; i++)
            {
                // (o mesmo ombro da câmera: com uma parede ao lado, mais perto da cabeça)
                Vector3 de = terceira ? NoOmbro(olho, rot) : olho;
                Vector3 d = ponto - de;
                if (d.sqrMagnitude < 0.25f) return;
                rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            }
            Vector3 f = rot * Vector3.forward;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(f.y, new Vector2(f.x, f.z).magnitude) * Mathf.Rad2Deg;
            movimento.Olhar(yaw, pitch);
        }
    }
}
