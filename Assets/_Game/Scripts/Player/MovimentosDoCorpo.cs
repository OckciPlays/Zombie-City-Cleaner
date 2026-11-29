using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Os movimentos do corpo que o código toca (29/11/2026, a etapa 4 do plano do Mixamo), em cada máquina, pelo que já chega
    /// ao Animator do corpo (o giro do próprio corpo, o "Speed" e o "Agachado"), sem nada novo na rede:
    ///  - <b>girar no lugar:</b> parado e girando, os pés dão os passos ("Rifle Turn 45", sem o giro do corpo, que a raiz já
    ///    faz: o retarget.py, o modo "-semgiro"), no ritmo do giro; vale para o jogador e para os NPCs;
    ///  - <b>agachar e levantar parado</b> (o jogador): o pedaço do "Agachar" e do "Levantar" do Mixamo, apertado nos 0,25 s
    ///    de sempre, no lugar da mistura das poses;
    ///  - <b>a proteção baixa</b> (o jogador): ao mirar, o subir do "Cover To Shooting"; ao soltar, o descer (0,33 s).
    /// Cada um entra no seu estado da camada de baixo (sem transição: o estado vem do código, como as ações do Brutamonte) e
    /// volta para a "Locomoção" no fim. Só a partir da locomoção (sentado no carro, pulando ou nadando, nada muda). Os NPCs
    /// não sobem inteiros da proteção (espiam meio agachados), e o agachar deles continua a mistura.
    /// Posto no corpo pelo <see cref="CorpoDoPersonagem"/>. Os estados e o "RitmoDoGiro" são da
    /// MontagemDosMovimentosDoCorpo (Editor); sem eles no controlador, não faz nada.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class MovimentosDoCorpo : MonoBehaviour
    {
        // os estados (os nomes são os da montagem) e os pedaços dos clipes: de onde (s do clipe), até onde e o ritmo
        public const string EstadoGirarD = "Girando_D", EstadoGirarE = "Girando_E", EstadoAgachando = "Agachando",
            EstadoLevantando = "Levantando", EstadoSubindo = "SubindoDaProtecao", EstadoDescendo = "DescendoParaAProtecao";
        public const float AgacharDe = 0.10f, AgacharAte = 0.72f, RitmoDoAgachar = 2.5f;
        public const float LevantarDe = 0.08f, LevantarAte = 0.52f, RitmoDoLevantar = 1.75f;
        public const float SubirDe = 0.27f, SubirAte = 0.82f, DescerDe = 1.47f, DescerAte = 2.02f, RitmoDaProtecao = 1.65f;
        /// <summary>O giro de um ciclo dos passos no ritmo 1 (°/s): 45° em 1,57 s.</summary>
        public const float GiroDoClipe = 28f;
        const float GiroQueAnda = 35f, GiroQuePara = 15f, ParadoAte = 0.35f;

        static readonly int LocomocaoId = Animator.StringToHash("Locomoção"),
            GirarDId = Animator.StringToHash(EstadoGirarD), GirarEId = Animator.StringToHash(EstadoGirarE),
            AgachandoId = Animator.StringToHash(EstadoAgachando), LevantandoId = Animator.StringToHash(EstadoLevantando),
            SubindoId = Animator.StringToHash(EstadoSubindo), DescendoId = Animator.StringToHash(EstadoDescendo),
            AgachadoId = Animator.StringToHash("Agachado"), SpeedId = Animator.StringToHash("Speed"),
            RitmoDoGiroId = Animator.StringToHash("RitmoDoGiro");

        Animator _a;
        JogadorRede _jogador;
        RuntimeAnimatorController _visto;
        bool _temGiro, _temAgachar, _temProtecao, _temYaw;
        float _yawAntes, _giro, _agachadoAntes = -1f, _acaoAte;
        int _acao;

        /// <summary>Para os testes: o giro medido (°/s) e o estado de agora (0: a locomoção ou outro).</summary>
        public float Giro => _giro;

        void Awake()
        {
            _a = GetComponent<Animator>();
            _jogador = GetComponentInParent<JogadorRede>();
        }

        bool Meu(int s) => s == GirarDId || s == GirarEId || s == AgachandoId || s == LevantandoId || s == SubindoId || s == DescendoId;

        void LateUpdate()
        {
            if (_a == null || !_a.isActiveAndEnabled || _a.runtimeAnimatorController == null) return;
            if (_a.runtimeAnimatorController != _visto)
            {
                _visto = _a.runtimeAnimatorController;
                _temGiro = _a.HasState(0, GirarDId) && _a.HasState(0, GirarEId) && _a.HasState(0, LocomocaoId);
                _temAgachar = _a.HasState(0, AgachandoId) && _a.HasState(0, LevantandoId);
                _temProtecao = _a.HasState(0, SubindoId) && _a.HasState(0, DescendoId);
                _acao = 0;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            // o giro do corpo (°/s, suave): o dono gira a raiz na hora; os outros, pela rede
            float yaw = transform.eulerAngles.y;
            float agora = _temYaw ? Mathf.DeltaAngle(_yawAntes, yaw) / dt : 0f;
            _yawAntes = yaw;
            _temYaw = true;
            _giro = Mathf.Lerp(_giro, Mathf.Clamp(agora, -720f, 720f), 1f - Mathf.Exp(-10f * dt));
            if (!_temGiro) return;

            var info = _a.GetCurrentAnimatorStateInfo(0);
            int atual = info.shortNameHash;
            if (_a.IsInTransition(0))
            {
                int proximo = _a.GetNextAnimatorStateInfo(0).shortNameHash;
                if (proximo != LocomocaoId && !Meu(proximo)) { _acao = 0; return; }
                atual = proximo;
            }
            else if (atual != LocomocaoId && !Meu(atual))
            {
                _acao = 0;   // (no carro, pulando, nadando: o estado é de outro)
                _agachadoAntes = -1f;
                return;
            }
            float agachado = _a.GetFloat(AgachadoId), vel = _a.GetFloat(SpeedId);

            // o agachar, o levantar e a proteção baixa (o jogador): quando o "Agachado" começa a mudar, parado
            if (_jogador != null && _agachadoAntes >= 0f && _acao == 0 && vel < ParadoAte)
            {
                bool naBaixa = _temProtecao && _jogador.NaProtecao.Value == 2;
                if (_agachadoAntes < 0.02f && agachado > _agachadoAntes + 0.0005f)
                {
                    if (naBaixa) Tocar(DescendoId, DescerDe, DescerAte, RitmoDaProtecao);
                    else if (_temAgachar) Tocar(AgachandoId, AgacharDe, AgacharAte, RitmoDoAgachar);
                }
                else if (_agachadoAntes > 0.98f && agachado < _agachadoAntes - 0.0005f)
                {
                    if (naBaixa) Tocar(SubindoId, SubirDe, SubirAte, RitmoDaProtecao);
                    else if (_temAgachar) Tocar(LevantandoId, LevantarDe, LevantarAte, RitmoDoLevantar);
                }
            }
            _agachadoAntes = agachado;
            if (_acao != 0)
            {
                if (Time.time < _acaoAte && vel < ParadoAte * 2f) return;
                _acao = 0;
                _a.CrossFadeInFixedTime(LocomocaoId, 0.1f, 0);
                return;
            }

            // girar no lugar: parado, em pé, girando
            bool parado = vel < ParadoAte && agachado < 0.5f;
            bool girando = atual == GirarDId || atual == GirarEId;
            if (parado && Mathf.Abs(_giro) > (girando ? GiroQuePara : GiroQueAnda))
            {
                int alvo = _giro > 0f ? GirarDId : GirarEId;
                _a.SetFloat(RitmoDoGiroId, Mathf.Clamp(Mathf.Abs(_giro) / GiroDoClipe, 0.6f, 3f));
                if (atual != alvo) _a.CrossFadeInFixedTime(alvo, 0.15f, 0);
            }
            else if (girando) _a.CrossFadeInFixedTime(LocomocaoId, 0.2f, 0);
        }

        void Tocar(int estado, float de, float ate, float ritmo)
        {
            _acao = estado;
            _acaoAte = Time.time + (ate - de) / ritmo;
            _a.CrossFadeInFixedTime(estado, 0.06f, 0, de);
        }
    }
}
