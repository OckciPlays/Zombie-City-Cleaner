using UnityEngine;
using UnityEngine.InputSystem;
using ZombieCityCleaner.UI;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Movimento em primeira pessoa do jogador local: andar, correr (só para a frente), pular e olhar com o mouse ou
    /// o controle. Usa as ações do projeto (Player/Move, Look, Jump, Sprint). Só fica ligado no dono.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public partial class MovimentoPrimeiraPessoa : MonoBehaviour
    {
        public JogadorRede rede;
        [Tooltip("Pivô da câmera, na altura dos olhos.")]
        public Transform cabeca;

        [Header("Movimento")]
        public float velocidadeAndando = 2.0f;
        public float velocidadeCorrendo = 4.2f;
        public float velocidadeMirando = 1.3f;
        public float aceleracao = 10f;
        public float alturaPulo = 0.8f;
        public float gravidade = -20f;
        [Tooltip("Abaixo desta altura o jogador volta ao ponto de nascimento.")]
        public float alturaMinima = -20f;

        [Header("Olhar")]
        [Tooltip("Graus por pixel do mouse.")]
        public float sensibilidadeMouse = 0.08f;
        [Tooltip("Graus por segundo com o analógico no máximo.")]
        public float sensibilidadeControle = 160f;
        public float pitchMaximo = 85f;

        /// <summary>Quanto o olhar anda por movimento do mouse (a luneta deixa mais lento, na proporção do aumento).</summary>
        public float MultiplicadorDoOlhar { get; set; } = 1f;

        public bool Correndo { get; private set; }

        /// <summary>
        /// O que muda o passo que o jogador quer (no plano, m/s), antes de andar: a proteção (ProtecaoDoJogador, 18/11/2026)
        /// deixa só ao longo dela. Null: nada.
        /// </summary>
        public System.Func<Vector3, Vector3> FiltroDoPasso;

        /// <summary>A altura do olho imposta (sentado no chão perto do fogo, 18/11/2026: SentarNoFogo). Null: a de sempre.</summary>
        [System.NonSerialized] public float? OlhoForcado;

        /// <summary>
        /// Sentado no chão (18/11/2026, a pedido: "quando sentamos e mexemos o mouse, o boneco se mexe também ... deveria
        /// ficar sentado, apenas mudando a visão"): o corpo não gira com o olhar; o mouse vira só a cabeça (a câmera), até
        /// <see cref="GiroSentadoMaximo"/> graus para cada lado, e o giro vai pela rede (<see cref="JogadorRede.GiroSentado"/>)
        /// para a cabeça dele virar para os outros. Ao levantar, o corpo vira para onde ele olhava.
        /// </summary>
        [System.NonSerialized] public bool CorpoParado;
        public const float GiroSentadoMaximo = 110f;
        /// <summary>Os testes (pelo MCP): o olhar a mais a cada quadro (graus: x para os lados, y para cima).</summary>
        public static Vector2 OlharNoTeste;
        /// <summary>Os testes (pelo MCP): o andar (x para os lados, y para a frente), no lugar do teclado quando não é zero (08/12/2026).</summary>
        public static Vector2 MoverNoTeste;
        /// <summary>Os testes (pelo MCP): correndo, junto com o <see cref="MoverNoTeste"/>.</summary>
        public static bool CorrerNoTeste;

        /// <summary>
        /// Na briga com o peixe (27/11/2026, a pesca nova: <see cref="BrigaDoPeixe"/>): a câmera não gira e o corpo não anda; o
        /// olhar deste quadro (o mouse ou o analógico direito, em graus) vai para a boia do círculo, em
        /// <see cref="OlharDaBriga"/>.
        /// </summary>
        [System.NonSerialized] public bool NaBriga;
        /// <summary>O olhar deste quadro na briga (graus: x para a direita, y para cima); zero fora dela.</summary>
        public Vector2 OlharDaBriga { get; private set; }
        float _giroDaCabeca;
        bool _olhoVoltando;

        /// <summary>
        /// Nadando (06/11/2026, a pedido: "conseguir nadar"): com a água acima do peito, ele boia com a cabeça de fora; o
        /// Espaço sobe, o C (ou o Ctrl) mergulha; mais devagar, sem correr nem pular. O fôlego é do anfitrião
        /// (VidaJogador.Agua.cs).
        /// </summary>
        public bool Nadando { get; private set; }
        /// <summary>
        /// Nadando rápido (07/11/2026, a pedido: "atualizar a parte de nadar"): o correr (Shift) para a frente, com fôlego.
        /// O anfitrião gasta o fôlego de quem nada rápido (VidaJogador.Agua.cs); acabando, ele volta ao nado normal.
        /// </summary>
        public bool NadandoRapido { get; private set; }
        /// <summary>A braçada (0 a 1, em volta): a câmera sobe e desce com ela; os braços e o som seguem o mesmo ritmo.</summary>
        public float CicloDaBracada { get; private set; }
        [Header("Nadar")]
        public float velocidadeNadando = 1.9f;
        [Tooltip("Com o correr (Shift) para a frente, enquanto houver fôlego (07/11/2026).")]
        public float velocidadeNadandoRapido = 2.8f;
        public float velocidadeMergulho = 1.6f;
        [Tooltip("Boiando, os pés ficam esta altura abaixo da água (os olhos um pouco acima dela).")]
        public float alturaBoiando = 1.42f;
        [Tooltip("Nadando, a câmera desce isto (m): os olhos ficam rentes à água (07/11/2026).")]
        public float olhoNaAgua = 0.08f;
        [Tooltip("O sobe e desce da câmera em cada braçada (m) e o balanço de lado (graus).")]
        public float balancoDaBracada = 0.045f, rolagemDaBracada = 1.4f;
        /// <summary>A duração de uma braçada (s): a do clipe dos braços e do corpo (Nadar 1,2 s; rápido, 0,8 s).</summary>
        public const float BracadaNormal = 1.2f, BracadaRapida = 0.8f, BoiandoParado = 2f;

        [Header("Abaixar (C)")]
        [Tooltip("Andando abaixado (m/s): a do Andar_Agachado do corpo.")]
        public float velocidadeAgachado = 1.2f;
        [Tooltip("A altura da cápsula abaixado (m; em pé, a do CharacterController).")]
        public float alturaAgachado = 1.4f;
        [Tooltip("A altura do olho abaixado (m; em pé, 1,62): a cabeça do corpo desce 0,35 m no Agachado.")]
        public float olhoAgachado = 1.27f;
        [Tooltip("Quanto a câmera leva para descer ou subir (s).")]
        public float tempoDeAbaixar = 0.22f;

        /// <summary>
        /// Abaixado (03/11/2026, a pedido: "colocar sistema de abaixar no C, já temos a animação"): o C abaixa e levanta
        /// (o B no controle); abaixado, ele anda devagar e não corre. O Espaço e o correr levantam (se houver lugar em cima:
        /// embaixo de uma coisa baixa, ele fica abaixado). A cápsula fica mais baixa e a câmera desce; o corpo de todos toca
        /// o agachado (<see cref="JogadorRede.Agachado"/>).
        /// </summary>
        public bool Agachado { get; private set; }

        /// <summary>
        /// Parado esperando o chão (o save: indo para onde o personagem estava, até a colisão de lá ficar pronta): sem andar,
        /// sem cair e sem pular; o olhar continua. Solta sozinho depois de 75 s (se quem pôs não tirar).
        /// </summary>
        public bool Esperando
        {
            get => _esperando && Time.unscaledTime - _esperandoDesde < 75f;
            set
            {
                _esperando = value;
                _esperandoDesde = Time.unscaledTime;
            }
        }
        bool _esperando;
        float _esperandoDesde;

        [Header("Voar (o F1 do mundo grande)")]
        public float velocidadeVoando = 25f;
        [Tooltip("Quantas vezes mais rápido voando com o correr apertado.")]
        public float multiplicadorVoandoRapido = 6f;

        /// <summary>
        /// Voando (o menu do desenvolvedor, na cena Mundo): sem gravidade nem colisão, para onde a câmera olha; Espaço
        /// sobe, Ctrl (ou C) desce e o correr acelera.
        /// </summary>
        public bool Voando
        {
            get => _voando;
            set
            {
                if (_voando == value) return;
                _voando = value;
                _controle.enabled = !value;
                _velocidade = Vector3.zero;
            }
        }

        CharacterController _controle;
        InputAction _mover, _olhar, _pular, _correr, _interagir, _abaixar;
        // em pé: a cápsula e o olho (lidos no começo); _abaixado vai de 0 (em pé) a 1 (abaixado), a câmera atrás dele
        float _alturaEmPe, _olhoEmPe, _abaixado;
        Vector3 _centroEmPe;
        // o que pode tapar o lugar de levantar (sem o Ignore Raycast, os braços, os corpos caídos, o jogador e o retrato)
        const int MascaraDoTeto = ~((1 << 2) | (1 << 16) | (1 << 6) | (1 << 8) | (1 << 9) | (1 << 10));

        // preso na gosma do Long (01/11/2026): sem andar, correr nem pular até segurar E o bastante
        float _presoPrecisa, _presoFeito;
        /// <summary>Preso na gosma do Long (segurando E por um tempo, ele se solta).</summary>
        public bool PresoNaGosma { get; private set; }

        /// <summary>A gosma prendeu o jogador no chão: segurar E por este tempo (s) o solta.</summary>
        public void PrenderNaGosma(float tempoParaSoltar)
        {
            PresoNaGosma = true;
            _presoPrecisa = Mathf.Max(0.3f, tempoParaSoltar);
            _presoFeito = 0f;
        }

        /// <summary>Solta da gosma na hora (15/11/2026: quem morria preso renascia ainda preso; VidaJogador.VoltarRpc).</summary>
        public void SoltarDaGosma()
        {
            PresoNaGosma = false;
            _presoFeito = 0f;
        }
        InventarioJogador _inventario;
        VigorDoJogador _vigor;

        /// <summary>O vigor do dono (12/11/2026): criado na primeira vez que ele anda.</summary>
        VigorDoJogador Vigor
        {
            get
            {
                if (_vigor == null)
                {
                    _vigor = GetComponent<VigorDoJogador>();
                    if (_vigor == null) _vigor = gameObject.AddComponent<VigorDoJogador>();
                }
                return _vigor;
            }
        }
        PuloDaJanela _janela;
        Vector3 _velocidade;
        float _yaw, _pitch, _coice;
        bool _voando;

        void Awake()
        {
            _controle = GetComponent<CharacterController>();
            _janela = GetComponent<PuloDaJanela>();
            var acoes = InputSystem.actions;
            _mover = acoes.FindAction("Player/Move", true);
            _olhar = acoes.FindAction("Player/Look", true);
            _pular = acoes.FindAction("Player/Jump", true);
            _interagir = acoes.FindAction("Player/Interact", true);
            _correr = acoes.FindAction("Player/Sprint", true);
            _abaixar = acoes.FindAction("Player/Crouch", false);
            _yaw = transform.eulerAngles.y;
            _alturaEmPe = _controle.height;
            _centroEmPe = _controle.center;
            _olhoEmPe = cabeca != null ? cabeca.localPosition.y : 1.62f;
        }

        // o carro e o pulo da janela desligam o movimento e mexem na cabeça (e a põem de volta onde estava): ele sai em pé
        void OnDisable()
        {
            // (07/11/2026: quem sobe no caiaque nadando deixa de nadar; senão a mão continuava "nadando")
            Nadando = NadandoRapido = false;
            _naAgua = 0f;
            _mexeuNaCabeca = false;
            LargarDoChefe(false);   // (desligado na mão de um chefe: quem desligou cuida da cápsula; MovimentoPrimeiraPessoa.Chefes.cs)
            if (_controle == null || cabeca == null) return;
            if (Agachado) Levantar(true);
            if (_abaixado > 0f)
            {
                _abaixado = 0f;
                var p = cabeca.localPosition;
                p.y = _olhoEmPe;
                cabeca.localPosition = p;
            }
        }

        bool EscreveNaRede => rede != null && rede.IsSpawned && rede.IsOwner;

        /// <summary>Abaixa ou levanta, como o C (sem lugar em cima, não levanta). Devolve se ficou como foi pedido.</summary>
        public bool PedirAbaixar(bool abaixar)
        {
            if (_voando) return !abaixar;
            if (abaixar) Abaixar();
            else Levantar();
            return Agachado == abaixar;
        }

        void Abaixar()
        {
            if (Agachado) return;
            Agachado = true;
            _controle.height = alturaAgachado;
            _controle.center = new Vector3(_centroEmPe.x, _centroEmPe.y - (_alturaEmPe - alturaAgachado) * 0.5f, _centroEmPe.z);
            if (EscreveNaRede && !rede.Agachado.Value) rede.Agachado.Value = true;
        }

        /// <summary>Levanta, se houver lugar em cima (com <paramref name="sempre"/>, sem conferir). Devolve se levantou.</summary>
        bool Levantar(bool sempre = false)
        {
            if (!Agachado) return true;
            if (!sempre)
            {
                // a parte da cápsula em pé que fica acima da abaixada
                float r = _controle.radius * 0.95f;
                Vector3 de = transform.TransformPoint(new Vector3(_centroEmPe.x, alturaAgachado - r + 0.02f, _centroEmPe.z));
                Vector3 ate = transform.TransformPoint(new Vector3(_centroEmPe.x, _alturaEmPe - r + 0.02f, _centroEmPe.z));
                if (Physics.CheckCapsule(de, ate, r, MascaraDoTeto, QueryTriggerInteraction.Ignore)) return false;
            }
            Agachado = false;
            _controle.height = _alturaEmPe;
            _controle.center = _centroEmPe;
            if (EscreveNaRede && rede.Agachado.Value) rede.Agachado.Value = false;
            return true;
        }

        // a câmera desce e sobe aos poucos (só mexe na cabeça quando abaixa: em pé e parado, ela fica como está)
        void CameraDoAbaixar(float dt)
        {
            // (sentado no chão: o olho desce até a altura imposta; levantando, volta à de em pé ou agachado)
            if (OlhoForcado.HasValue || _olhoVoltando)
            {
                float y = OlhoForcado ?? Mathf.Lerp(_olhoEmPe, olhoAgachado, Mathf.SmoothStep(0f, 1f, _abaixado));
                var q = cabeca.localPosition;
                q.y = Mathf.MoveTowards(q.y, y, dt * 2.2f);
                cabeca.localPosition = q;
                _olhoVoltando = OlhoForcado.HasValue || Mathf.Abs(q.y - y) > 0.001f;
                return;
            }
            float alvo = Agachado ? 1f : 0f;
            if (_abaixado == alvo) return;
            _abaixado = Mathf.MoveTowards(_abaixado, alvo, dt / Mathf.Max(0.01f, tempoDeAbaixar));
            var p = cabeca.localPosition;
            p.y = Mathf.Lerp(_olhoEmPe, olhoAgachado, Mathf.SmoothStep(0f, 1f, _abaixado));
            cabeca.localPosition = p;
        }

        public void Teleportar(Vector3 posicao, float yaw)
        {
            _controle.enabled = false;
            transform.SetPositionAndRotation(posicao, Quaternion.Euler(0f, yaw, 0f));
            _controle.enabled = !_voando;
            _yaw = yaw;
            _velocidade = Vector3.zero;
            _ajusteResta = Vector3.zero;   // (06/12/2026: o resto do ajuste do golpe do machado não vai junto para o lugar novo)
            _semAndarAte = _semGirarAte = _ajusteAte = -1f;   // (a revisão de 06/12: as travas do golpe também ficam para trás)
            _giroDaCabeca = 0f;   // (e a cabeça olha para o rumo novo)
            _giroResta = _giroDoGolpe = 0f;   // (08/12/2026: o giro do golpe até a madeira também)
        }

        /// <summary>
        /// O vento que leva o jogador (m/s, no mundo), somado ao passo: o tornado puxando quem chega perto (World/ClimaNaTela,
        /// só na máquina do dono). Zero no resto do tempo.
        /// </summary>
        public Vector3 Vento { get; set; }

        /// <summary>Joga o jogador para o ar com esta velocidade (o tornado; o ar freia devagar e a gravidade traz de volta).</summary>
        public void Arremessar(Vector3 velocidade)
        {
            if (_voando) return;
            _velocidade = velocidade;
        }

        /// <summary>Para onde o jogador olha (o giro e a inclinação, positiva para baixo), como se fosse o mouse.</summary>
        public void Olhar(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = Mathf.Clamp(pitch, -pitchMaximo, pitchMaximo);
            // (08/12/2026, a revisão da v2) "olhe para cá" é absoluto: a cabeça desgirada pelo golpe na madeira não fica
            _giroDaCabeca = 0f;
            _giroResta = _giroDoGolpe = 0f;
        }

        /// <summary>Coice do tiro: a mira sobe um pouco e volta sozinha.</summary>
        public void Coice(float graus) => _coice += graus;

        // o tremor da câmera (05/11/2026: o golpe no chão do Brutamonte), de 0 a 1, sumindo sozinho em uns 0,7 s
        float _tremor;

        /// <summary>Sacode a câmera (0 a 1): o chão tremendo perto do jogador. Só nesta máquina, nada pela rede.</summary>
        public void Tremer(float forca) => _tremor = Mathf.Max(_tremor, Mathf.Clamp01(forca));

        // robô: o zumbi vivo mais perto (até 18 m), procurado duas vezes por segundo
        Transform _alvoDoRobo;
        float _proximaBusca;
        Transform AlvoDoRobo()
        {
            if (Time.time < _proximaBusca) return _alvoDoRobo != null && _alvoDoRobo.gameObject.activeInHierarchy ? _alvoDoRobo : null;
            _proximaBusca = Time.time + 0.5f;
            _alvoDoRobo = null;
            float menor = 18f * 18f;
            foreach (var z in FindObjectsByType<Zombies.Zumbi>())
            {
                if (z.Morto) continue;
                float d2 = (z.transform.position - transform.position).sqrMagnitude;
                if (d2 < menor) { menor = d2; _alvoDoRobo = z.transform; }
            }
            return _alvoDoRobo;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool bot = MenuOnline.Bot;
            // quem prende o mouse no jogo é o menu (MenuOnline.Controla)
            bool controla = bot || MenuOnline.Controla;

            Vector2 olhar = Vector2.zero, mover = Vector2.zero;
            bool correr = false, pular = false, abaixar = false;
            if (bot)
            {
                var zumbi = AlvoDoRobo();
                if (zumbi != null)
                {
                    // teste automático com zumbi perto: mira no peito dele e recua devagar (a arma atira sozinha)
                    Vector3 d = zumbi.position + Vector3.up * 1.1f - cabeca.position;
                    float yawAlvo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    float pitchAlvo = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                    float k = Mathf.Min(1f, 8f * dt);
                    olhar = new Vector2(Mathf.DeltaAngle(_yaw, yawAlvo) * k, -(pitchAlvo - _pitch) * k);
                    mover = new Vector2(0f, -0.4f);
                }
                else
                {
                    // teste automático: anda em círculo e olha em volta
                    mover = new Vector2(0f, 1f);
                    olhar = new Vector2(35f * dt, Mathf.Sin(Time.time * 0.7f) * 8f * dt);
                    correr = Mathf.Repeat(Time.time, 8f) > 6f;
                }
            }
            else if (controla)
            {
                Vector2 bruto = _olhar.ReadValue<Vector2>();
                olhar = _olhar.activeControl != null && _olhar.activeControl.device is Gamepad ? bruto * (sensibilidadeControle * dt) : bruto * sensibilidadeMouse;
                olhar *= MultiplicadorDoOlhar;
                if (_vigor != null && _vigor.Letargico) olhar *= VigorDoJogador.CameraLetargica;   // (exausto ou sonolento, 12/11/2026)
                mover = _mover.ReadValue<Vector2>();
                correr = _correr.IsPressed();
                pular = _pular.WasPressedThisFrame();
                abaixar = _abaixar != null && _abaixar.WasPressedThisFrame();
            }

            olhar += OlharNoTeste;
            if (MoverNoTeste != Vector2.zero) { mover = MoverNoTeste; correr |= CorrerNoTeste; }
            // na briga com o peixe, o olhar vai para a boia do círculo; a câmera e o corpo ficam parados
            OlharDaBriga = NaBriga ? olhar : Vector2.zero;
            if (NaBriga)
            {
                olhar = mover = Vector2.zero;
                correr = pular = abaixar = false;
            }
            // sentado no chão, o olhar vira só a cabeça; levantando, o corpo vira para onde ela olhava (18/11/2026)
            // (08/12/2026, a v2 do machado) o giro do golpe até a madeira: o corpo gira e a cabeça desgira (a câmera fica)
            float giroDoGolpe = PassoDoGiro(dt);
            if (giroDoGolpe != 0f)
            {
                _yaw += giroDoGolpe;
                _giroDaCabeca -= giroDoGolpe;
                _giroDoGolpe -= giroDoGolpe;
            }
            if (CorpoParado || SemGirarNoGolpe)
            {
                _giroDaCabeca = Mathf.Clamp(_giroDaCabeca + olhar.x, -GiroSentadoMaximo, GiroSentadoMaximo);   // (06/12/2026: o golpe do machado)
                PrenderOGiroDoGolpe();
            }
            else
            {
                // (08/12/2026) o que a cabeça desgirou no golpe volta devagar (o corpo vira para a câmera em ~0,25 s); o resto,
                // na hora, como antes
                PrenderOGiroDoGolpe();
                float volta = VoltaDoGiro(dt);
                _yaw += olhar.x + (_giroDaCabeca - _giroDoGolpe) + volta;
                _giroDoGolpe -= volta;
                _giroDaCabeca = _giroDoGolpe;
            }
            if (rede != null && rede.IsSpawned && rede.IsOwner && (rede.Passageiro == null || !rede.Passageiro.NoCarro)
                && Mathf.Abs(rede.GiroSentado.Value - _giroDaCabeca) > 1f)
                rede.GiroSentado.Value = _giroDaCabeca;
            _pitch = Mathf.Clamp(_pitch - olhar.y, -pitchMaximo, pitchMaximo);
            _coice = Mathf.Lerp(_coice, 0f, 1f - Mathf.Exp(-10f * dt));
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            float pitchFinal = Mathf.Clamp(_pitch - _coice, -pitchMaximo, pitchMaximo);
            cabeca.localRotation = Quaternion.Euler(pitchFinal, _giroDaCabeca, 0f);
            if (Mathf.Abs(rede.Pitch.Value - pitchFinal) > 0.5f) rede.Pitch.Value = pitchFinal;
            if (_naAgua > 0.001f) cabeca.localRotation *= Quaternion.Euler(0f, 0f, _rolagemAgua * _naAgua);   // (o balanço da braçada)
            if (_tremor > 0.001f)
            {
                // o chão tremendo: só na câmera (a mira e o Pitch da rede ficam onde estavam)
                float a = _tremor * _tremor, t = Time.time * 23f;
                cabeca.localRotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 1.3f) - 0.5f) * 5.2f * a,
                                                         (Mathf.PerlinNoise(t, 7.9f) - 0.5f) * 3.0f * a,
                                                         (Mathf.PerlinNoise(t, 13.1f) - 0.5f) * 5.8f * a);
                _tremor = Mathf.Max(0f, _tremor - dt * 1.5f);
            }

            if (mover.sqrMagnitude > 1f) mover.Normalize();
            // esperando o chão de onde o save o pôs: parado, sem cair (o olhar continua)
            if (Esperando)
            {
                _velocidade = Vector3.zero;
                Correndo = false;
                CameraDoAbaixar(dt);
                return;
            }
            if (_voando)
            {
                if (Agachado) Levantar(true);   // voando, o C desce
                CameraDoAbaixar(dt);
                // voando: para onde a câmera olha, atravessando tudo
                var teclado = Keyboard.current;
                float sobe = 0f;
                if (controla && teclado != null)
                {
                    if (teclado.spaceKey.isPressed) sobe += 1f;
                    if (teclado.leftCtrlKey.isPressed || teclado.cKey.isPressed) sobe -= 1f;
                }
                Vector3 direcao = cabeca.forward * mover.y + transform.right * mover.x + Vector3.up * sobe;
                transform.position += direcao * (velocidadeVoando * (correr ? multiplicadorVoandoRapido : 1f) * dt);
                Correndo = false;
                return;
            }
            // na mão de um chefe (15/11/2026): vai com ela até ser solto (MovimentoPrimeiraPessoa.Chefes.cs); o olhar e a arma seguem
            if (SeguradoPeloChefe(dt)) return;
            // preso na gosma: se debate (segurando E) até soltar
            if (PresoNaGosma)
            {
                mover = Vector2.zero;
                correr = pular = false;
                if (bot || (controla && _interagir.IsPressed())) _presoFeito += dt;
                else _presoFeito = Mathf.Max(0f, _presoFeito - dt * 0.5f);
                if (_presoFeito >= _presoPrecisa) PresoNaGosma = false;
            }
            // (06/12/2026, Docs/30) o golpe do machado na madeira: parado até o fim (MovimentoPrimeiraPessoa.Golpe.cs)
            bool semAndar = SemAndarNoGolpe;
            if (semAndar)
            {
                mover = Vector2.zero;
                correr = pular = false;
            }
            // com o pneu nas mãos (pesado): devagar, sem correr nem pular
            if (_inventario == null) _inventario = GetComponent<InventarioJogador>();
            bool pesado = _inventario != null && _inventario.CarregandoPneu;
            if (pesado) correr = pular = false;
            // abaixar (o C): abaixa e levanta. Abaixado, o Espaço só levanta (sem pular) e o correr levanta e corre; sem
            // lugar em cima para levantar, ele continua abaixado
            if (abaixar)
            {
                if (Agachado) Levantar();
                else Abaixar();
            }
            if (Agachado && (pular || (correr && mover.y > 0.1f)))
            {
                if (!Levantar()) correr = false;
                pular = false;
            }
            CameraDoAbaixar(dt);
            // o vigor (12/11/2026): esgotado, não corre; sem o bastante, não pula
            var vigor = Vigor;
            if (correr && !vigor.PodeCorrer) correr = false;
            if (pular && _controle.isGrounded && !vigor.Pular()) pular = false;
            // de frente para uma janela livre, o pulo é por ela (o PuloDaJanela leva o jogador daqui em diante)
            if (pular && _controle.isGrounded && _janela != null && _janela.Tentar()) return;
            // a água funda (06/11/2026): ele nada
            if (Nadar(mover, correr, pesado, controla, dt)) return;
            Correndo = correr && mover.y > 0.1f && !rede.Mirando.Value && !Agachado;
            vigor.Passo(dt, Correndo, false, false, mover.sqrMagnitude < 0.01f);
            float alvo = Agachado ? velocidadeAgachado : rede.Mirando.Value ? velocidadeMirando : Correndo ? velocidadeCorrendo : velocidadeAndando;
            if (vigor.Letargico) alvo *= VigorDoJogador.LentidaoLetargica;   // (exausto ou sonolento: letárgico)
            if (pesado) alvo *= Habilidades.Tem(rede, Habilidade.Borracheiro) ? 0.8f : InventarioJogador.LentidaoDoPneu;   // (o Borracheiro)
            alvo *= Protecao.FatorDaVelocidade(_inventario);   // (o colete de chapa pesa, 11/11/2026)
            Vector3 desejada = (transform.right * mover.x + transform.forward * mover.y) * alvo;
            if (FiltroDoPasso != null) desejada = FiltroDoPasso(desejada);   // (encostado na proteção, 18/11/2026)
            Vector3 horizontal = new Vector3(_velocidade.x, 0f, _velocidade.z);
            horizontal = Vector3.Lerp(horizontal, desejada, 1f - Mathf.Exp(-(_controle.isGrounded ? aceleracao : aceleracao * 0.2f) * dt));
            if (semAndar && _controle.isGrounded) horizontal = Vector3.zero;   // (o golpe: para de uma vez)
            if (_controle.isGrounded)
            {
                if (_velocidade.y < 0f) _velocidade.y = -2f;
                if (pular) _velocidade.y = Mathf.Sqrt(2f * alturaPulo * -gravidade);
            }
            _velocidade.y += gravidade * dt;
            _velocidade = new Vector3(horizontal.x, _velocidade.y, horizontal.z);
            // o vento de fora (o tornado puxando, World/ClimaNaTela) soma no passo, sem mexer no que o jogador quer; e o ajuste até
            // a madeira no começo do golpe do machado (06/12/2026)
            _controle.Move((_velocidade + Vento) * dt + PassoDoAjuste(dt));

            // Caiu para fora do mapa: volta ao ponto de nascimento.
            if (transform.position.y < alturaMinima)
            {
                var ponto = Network.PontosDeNascimento.Ponto(rede.OwnerClientId);
                Teleportar(ponto.position, ponto.rotation.eulerAngles.y);
            }
        }
    
        // nadando: boia com os olhos rentes à água, anda devagar para onde olha (no plano), o Espaço sobe e o C mergulha;
        // o correr para a frente nada rápido, com fôlego. Entra com a água acima do peito (1,25 m nos pés) e sai abaixo de
        // 1,05 m. Devolve se nadou.
        /// <summary>Sem vigor na água funda, ele afunda a tanto (m/s; 12/11/2026).</summary>
        const float AfundandoSemVigor = 0.35f;

        bool Nadar(Vector2 mover, bool correr, bool pesado, bool controla, float dt)
        {
            bool agua = Agua.Nivel(transform.position, out float nivel);
            float fundo = agua ? nivel - transform.position.y : 0f;
            Nadando = agua && fundo > (Nadando ? 1.05f : 1.25f);
            CameraNaAgua(dt, mover);
            if (!Nadando)
            {
                NadandoRapido = false;
                return false;
            }
            if (Agachado) Levantar(true);
            Correndo = false;
            float sobe = 0f;
            var teclado = Keyboard.current;
            if (controla && teclado != null)
            {
                if (teclado.spaceKey.isPressed) sobe += 1f;
                if (teclado.leftCtrlKey.isPressed || teclado.cKey.isPressed) sobe -= 1f;
            }
            // nadar gasta o vigor (12/11/2026, a pedido: "nadar perde stamina e você pode se afogar se chegar a 0"): boiando
            // parado, devagar; nadando, mais; o nado rápido, muito (esgotado, ele volta ao normal). Sem vigor nenhum, ele não se
            // segura em cima: afunda devagar (o Espaço não sobe), e embaixo da água é o fôlego (o afogamento, do anfitrião)
            var vigor = Vigor;
            NadandoRapido = correr && mover.y > 0.1f && !pesado && vigor.PodeCorrer;
            vigor.Passo(dt, false, true, NadandoRapido, mover.sqrMagnitude < 0.01f && sobe == 0f);
            bool semVigor = vigor.Vigor <= 0.5f;
            if (semVigor && sobe > 0f) sobe = 0f;
            float vel = (NadandoRapido ? velocidadeNadandoRapido : velocidadeNadando) * (pesado ? 0.5f : 1f) * PesoNaAgua() * (semVigor ? 0.6f : 1f);
            Vector3 quer = (transform.right * mover.x + transform.forward * mover.y) * vel;
            Vector3 horizontal = Vector3.Lerp(new Vector3(_velocidade.x, 0f, _velocidade.z), quer, 1f - Mathf.Exp(-3f * dt));
            float alvoY = nivel - alturaBoiando;
            float vy = sobe < 0f ? -velocidadeMergulho
                     : semVigor ? -AfundandoSemVigor
                     : sobe > 0f && transform.position.y < alvoY ? velocidadeMergulho * 1.2f
                     : Mathf.Clamp((alvoY - transform.position.y) * 2.5f, -1.2f, 1.2f);
            _velocidade = new Vector3(horizontal.x, Mathf.Lerp(_velocidade.y, vy, 1f - Mathf.Exp(-4f * dt)), horizontal.z);
            _controle.Move((_velocidade + Vento) * dt);
            return true;
        }

        // a câmera na água (07/11/2026): nadando, desce até os olhos ficarem rentes à água e sobe e desce com a braçada
        // (e balança um pouco de lado); fora dela, volta. A braçada anda no ritmo do nado (parado, só boiando, devagar)
        float _naAgua, _rolagemAgua, _cicloBruto;
        void CameraNaAgua(float dt, Vector2 mover)
        {
            _naAgua = Mathf.MoveTowards(_naAgua, Nadando ? 1f : 0f, dt / 0.35f);
            if (Nadando)
            {
                bool nadando = mover.sqrMagnitude > 0.01f;
                float periodo = !nadando ? BoiandoParado : NadandoRapido ? BracadaRapida : BracadaNormal;
                _cicloBruto += dt / periodo;
            }
            CicloDaBracada = Mathf.Repeat(_cicloBruto, 1f);
            float forca = Mathf.Clamp01(new Vector2(_velocidade.x, _velocidade.z).magnitude / Mathf.Max(0.1f, velocidadeNadando)) * 0.75f + 0.25f;
            // a braçada empurra no meio do ciclo: a cabeça sobe um pouco ali e afunda na volta
            float onda = Mathf.Sin(CicloDaBracada * 2f * Mathf.PI);
            _rolagemAgua = Mathf.Sin(CicloDaBracada * 2f * Mathf.PI + 1.1f) * rolagemDaBracada * forca;
            if (_naAgua <= 0.001f && !_mexeuNaCabeca) return;
            var p = cabeca.localPosition;
            float base_ = Mathf.Lerp(_olhoEmPe, olhoAgachado, Mathf.SmoothStep(0f, 1f, _abaixado));
            p.y = base_ + _naAgua * (-olhoNaAgua + onda * balancoDaBracada * forca);
            cabeca.localPosition = p;
            _mexeuNaCabeca = _naAgua > 0.001f;
        }
        bool _mexeuNaCabeca;

        // a mochila pesa na água (07/11/2026): cheia, a grande deixa o nado 30% mais lento (pelo espaço ocupado, contado de
        // meio em meio segundo)
        float _pesoNaAgua = 1f, _proximoPeso;
        float PesoNaAgua()
        {
            if (Time.time < _proximoPeso) return _pesoNaAgua;
            _proximoPeso = Time.time + 0.5f;
            if (_inventario == null) _inventario = GetComponent<InventarioJogador>();
            if (_inventario == null) return _pesoNaAgua = 1f;
            int ocupadas = 0;
            foreach (var it in _inventario.Mochila)
            {
                var t = it.Tamanho;
                ocupadas += t.x * t.y;
            }
            return _pesoNaAgua = Mathf.Lerp(1f, 0.7f, Mathf.Clamp01(ocupadas / 70f));
        }

        static GUIStyle _estiloDoPreso;

        void OnGUI()
        {
            if (!PresoNaGosma) return;
            if (_estiloDoPreso == null)
                _estiloDoPreso = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            float u = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
            _estiloDoPreso.fontSize = Mathf.RoundToInt(20 * u);
            var r = new Rect(Screen.width / 2f - 260 * u, Screen.height * 0.62f, 520 * u, 30 * u);
            var cor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), "PRESO NA GOSMA!  Segure E para se soltar", _estiloDoPreso);
            GUI.color = new Color(0.95f, 0.9f, 0.85f);
            GUI.Label(r, "PRESO NA GOSMA!  Segure E para se soltar", _estiloDoPreso);
            var barra = new Rect(Screen.width / 2f - 150 * u, r.yMax + 6 * u, 300 * u, 8 * u);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(barra, Texture2D.whiteTexture);
            GUI.color = new Color(0.75f, 0.12f, 0.12f);
            GUI.DrawTexture(new Rect(barra.x, barra.y, barra.width * Mathf.Clamp01(_presoFeito / _presoPrecisa), barra.height), Texture2D.whiteTexture);
            GUI.color = cor;
        }
    }
}
