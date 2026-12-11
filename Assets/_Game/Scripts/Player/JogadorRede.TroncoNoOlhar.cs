using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O tronco olha para onde o mouse manda, e não para onde as teclas andam (08/12/2026, a pedido do Pedro: "precisamos tirar
    /// essa parte de animar a cabeça pela tecla A e D ... o que deve mexer a cabeça é o mouse e não a tecla").
    /// <para>
    /// As animações do Mixamo de andar de lado (e na diagonal e de costas) giram a coluna inteira para o lado do passo, e o
    /// peito, os braços, a arma e a cabeça vão junto: apertando A ou D, a cabeça virava uns 76° sem o mouse mexer (medido no
    /// Play: Trabalho-Claude/braco_andando/antes), e, com o rifle, a pegada dos braços era refeita a cada quadro em cima de um
    /// tronco virado de lado (o braço direito "se mexendo bugado"). O giro do corpo inteiro já vem só do mouse
    /// (<see cref="MovimentoPrimeiraPessoa"/>).
    /// </para>
    /// <para>
    /// Agora, logo depois da animação e antes de tudo o que o LateUpdate faz por cima dela, o giro da coluna (em volta do alto,
    /// contra a frente do corpo) é desfeito por inteiro: metade na coluna, metade no peito, e as pernas continuam andando de
    /// lado. O jeito do peito na pose do rifle (os ~28° da guarda) não muda, porque é do peito, não da coluna. Só na locomoção
    /// (andar, correr, agachado e girando no lugar): pulos, machado, carro, remo e quedas ficam como a animação manda. Entra e
    /// sai aos poucos. Em todas as máquinas.
    /// </para>
    /// </summary>
    public partial class JogadorRede
    {
        /// <summary>O tempo de entrar e de sair do conserto (s).</summary>
        const float TroncoTempo = 0.15f;
        /// <summary>O quanto do conserto vai na coluna (o resto vai no peito).</summary>
        const float TroncoNaColuna = 0.5f;

        static readonly int LocomocaoId = Animator.StringToHash("Locomoção"),
                            GirandoDId = Animator.StringToHash("Girando_D"), GirandoEId = Animator.StringToHash("Girando_E"),
                            AgachandoId = Animator.StringToHash("Agachando"), LevantandoId = Animator.StringToHash("Levantando");

        float _tronco;

        /// <summary>Para os testes: desliga o conserto (a coluna gira com A e D, como antes), para as medidas de antes e depois.</summary>
        public static bool TroncoDesligadoNoTeste;
        /// <summary>Para os testes: o quanto o conserto vale agora (0 a 1).</summary>
        public float TroncoAgora => _tronco;
        /// <summary>Para os testes: quantos graus o conserto desfez no último quadro.</summary>
        public float TroncoDesfeitoAgora { get; private set; }

        // no LateUpdate, logo depois da animação (antes do olhar, da pose do rifle, da pegada e da arma na mira)
        void TroncoNoOlhar()
        {
            TroncoDesfeitoAgora = 0f;
            Transform coluna = ossoPeito != null ? ossoPeito.parent : null;
            bool querer = !TroncoDesligadoNoTeste && coluna != null && NaLocomocao();
            _tronco = Mathf.MoveTowards(_tronco, querer ? 1f : 0f, Time.deltaTime / TroncoTempo);
            if (_tronco <= 0.001f || coluna == null) return;

            // o giro da coluna contra a frente do corpo (em volta do alto)
            Vector3 frente = Vector3.ProjectOnPlane(coluna.forward, Vector3.up);
            if (frente.sqrMagnitude < 1e-6f) return;
            float desfaz = Vector3.SignedAngle(transform.forward, frente, Vector3.up) * _tronco;
            if (Mathf.Abs(desfaz) < 0.01f) return;
            TroncoDesfeitoAgora = desfaz;
            // metade na coluna (o peito vai junto, é filho dela), metade no peito
            coluna.rotation = Quaternion.AngleAxis(-desfaz * TroncoNaColuna, Vector3.up) * coluna.rotation;
            ossoPeito.rotation = Quaternion.AngleAxis(-desfaz * (1f - TroncoNaColuna), Vector3.up) * ossoPeito.rotation;
        }

        // a camada de baixo (a do corpo) num estado de andar (ou passando para um)
        bool NaLocomocao()
        {
            if (animadorCorpo == null || !animadorCorpo.isActiveAndEnabled || animadorCorpo.runtimeAnimatorController == null) return false;
            if (Passageiro != null && Passageiro.NoCarro) return false;
            if (SentadoNoChao.Value || Morto || (Vida != null && Vida.Caido.Value)) return false;
            // passando de um estado para outro, vale o de destino: voltando de um pulo, do machado, da água ou do carro para o
            // andar, o conserto já entra junto com a mistura (senão a coluna girava de lado até a passagem terminar)
            return animadorCorpo.IsInTransition(0)
                ? EhDeAndar(animadorCorpo.GetNextAnimatorStateInfo(0).shortNameHash)
                : EhDeAndar(animadorCorpo.GetCurrentAnimatorStateInfo(0).shortNameHash);
        }

        static bool EhDeAndar(int h) => h == LocomocaoId || h == GirandoDId || h == GirandoEId || h == AgachandoId || h == LevantandoId;
    }
}
