using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Um dos corpos do jogador ("Corpo_&lt;modelo&gt;", um por personagem, todos no prefab e só o escolhido ligado): o que o
    /// <see cref="JogadorRede"/> usa dele (o Animator, os renderers, os ossos que acompanham o olhar, o que está na mão e
    /// os controladores de cada arma) e as medidas do corpo em repouso para o <see cref="EquipamentoNoCorpo"/> (a mochila,
    /// o coldre e as armas penduradas), tiradas da malha no Blender (personagens.py, "equipamento"). Montado pela
    /// montagem do jogador.
    /// </summary>
    public class CorpoDoPersonagem : MonoBehaviour
    {
        public Animator animador;
        [Tooltip("O corpo (o NPC_Corpo e as peças das roupas) e o que está na mão (as armas e os itens dentro do Arma_TP).")]
        public Renderer[] renderers;
        [Tooltip("As roupas do corpo (o corpo das roupas e as peças, presos aos ossos deste corpo): a aparência do jogador.")]
        public ZombieCityCleaner.Roupas.Vestimenta vestimenta;
        public Transform ossoPeito;
        public Transform ossoCabeca;
        [Tooltip("As armas e os itens dentro do Arma_TP (na ordem de Itens.Modelos).")]
        public GameObject[] naMao;
        [Tooltip("A boca do cano de cada arma (na ordem de TipoDeArma).")]
        public Transform[] bocas;
        [Tooltip("O controlador do corpo com cada arma (os override com as animações deste personagem).")]
        public RuntimeAnimatorController[] controladores;
        public RuntimeAnimatorController controladorDasMaos;
        [Tooltip("O corpo com a lata e com a garrafa na mão (na ordem de Itens.Modelos, a partir de Armas.Quantas); vazio: o dos punhos.")]
        public RuntimeAnimatorController[] controladoresDosItens;
        [Tooltip("O corpo com o taco de sinuca em pé na mão direita.")]
        public RuntimeAnimatorController controladorDoTaco;
        [Tooltip("O taco na mão (o vazio Arma_Taco, no weapon.R: a pegada) e a ponta dele (Boca_Taco); o TacoNaMao põe o taco de cada cor entre os dois.")]
        public Transform taco, pontaDoTaco;
        [Tooltip("O corpo com o maço de cigarros (segurar e acender) e com o cigarro aceso (segurar, tragar e o peteleco).")]
        public RuntimeAnimatorController controladorDoMaco, controladorDoCigarro;
        [Tooltip("Os vazios das peças do fumo nos ossos delas (Fumo_Maco, _Tampa, _Cigarro, _Brasa, _Isqueiro e _Chama), com as malhas dentro.")]
        public Transform[] fumo;
        [Tooltip("As malhas das peças do fumo (nos vazios).")]
        public Renderer[] renderersDoFumo;
        [Tooltip("A recarga nova do rifle e da submetralhadora (08/12/2026): o pente novo na mão esquerda (o vazio \"pente2\" no " +
                 "hand.L) e o pente na arma (o osso \"mag\"). Fora da recarga, o pente2 fica escondido e o mag inteiro.")]
        public Transform pente2, mag;

        [Header("Medidas do corpo em repouso (no espaço do corpo, olhando para +Z)")]
        [Tooltip("A superfície das costas na altura do peito (z negativo).")]
        public float costas = -0.115f;
        [Tooltip("Onde fica o topo da mochila: a base do pescoço.")]
        public float topoDaMochila = 1.45f;
        [Tooltip("Onde a arma da alça cruza as costas: o começo do peito.")]
        public float centroDasCostas = 1.15f;
        public float cinto = 0.97f;
        [Tooltip("A largura do quadril na altura do cinto, de um lado.")]
        public float ladoDoQuadril = 0.18f;
        public float topoDaCabeca = 1.81f;

        // (29/11/2026, a etapa 4 do Mixamo) os movimentos tocados pelo código (girar no lugar, agachar, a proteção baixa)
        void Awake()
        {
            if (animador != null && !animador.TryGetComponent<MovimentosDoCorpo>(out _)) animador.gameObject.AddComponent<MovimentosDoCorpo>();
        }

        // (08/12/2026) A recarga nova esconde o pente na arma e mostra o pente2 pela escala, e a camada dos braços não escreve
        // o que o estado não anima (Write Defaults desligado): se a recarga é cortada (a troca de arma, o tiro de um NPC, a
        // camada sem peso), um pente ficaria sumido ou sobrando. Fora do estado Recarregar, o pente2 some e o mag volta inteiro.
        static readonly int RecarregarId = Animator.StringToHash("Recarregar");
        RuntimeAnimatorController _controladorVisto;
        int _camadaDosBracos = -1;

        void LateUpdate()
        {
            if (pente2 == null) return;
            // (08/12/2026, a revisão) com o Animator desligado (a garupa da moto, a caçamba, sentado, a morte), ninguém anima a
            // escala: o pente2 ficava como estava, às vezes na mão a viagem inteira
            if (animador != null && animador.isActiveAndEnabled && animador.runtimeAnimatorController != null)
            {
                if (_controladorVisto != animador.runtimeAnimatorController)
                {
                    _controladorVisto = animador.runtimeAnimatorController;
                    _camadaDosBracos = animador.GetLayerIndex("Braços");
                }
                // na recarga: no Recarregar, ou entrando nele; saindo dele (a troca de arma, o tiro, o fim), já não
                if (_camadaDosBracos >= 0 && animador.GetLayerWeight(_camadaDosBracos) > 0.5f
                    && (animador.IsInTransition(_camadaDosBracos)
                        ? animador.GetNextAnimatorStateInfo(_camadaDosBracos).shortNameHash == RecarregarId
                        : animador.GetCurrentAnimatorStateInfo(_camadaDosBracos).shortNameHash == RecarregarId))
                    return;
            }
            if (pente2.localScale.sqrMagnitude > 0f) pente2.localScale = Vector3.zero;
            if (mag != null && mag.localScale.x < 0.5f) mag.localScale = Vector3.one;
        }
    }
}
