using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A recarga vista de fora (29/11/2026, a etapa 4 do plano do Mixamo): antes, só os braços da primeira pessoa recarregavam
    /// (ninguém via o outro recarregar). Agora cada recarga do dono (cada cartucho, na espingarda) dispara o "Reload" do corpo
    /// em todas as máquinas: o estado "Recarregar" da camada dos braços, com o clipe da arma (o do Blender, que segura a arma
    /// certa). O <see cref="ArmaJogador"/> chama, no começo de cada recarga.
    /// </summary>
    public partial class JogadorRede
    {
        static readonly int ReloadDoCorpoId = Animator.StringToHash("Reload");

        /// <summary>No dono: a recarga começou (o corpo dele, a sombra, e o dos outros).</summary>
        public void MostrarRecarga()
        {
            if (!IsSpawned || !IsOwner) return;
            RecargaNoCorpo();
            RecargaRpc();
        }

        [Rpc(SendTo.NotMe)]
        void RecargaRpc() => RecargaNoCorpo();

        void RecargaNoCorpo() => DispararNoCorpo(animadorCorpo, ReloadDoCorpoId);

        static readonly int SegurarDoCorpoId = Animator.StringToHash("Segurar");

        /// <summary>
        /// (08/12/2026, a rodada 2 do teste da recarga nova) trocou o que está na mão no meio da recarga: a do código para
        /// (ArmaJogador.Trocar), e a do corpo seguia até o fim do clipe, mais 1,4 s com o pente novo na mão esquerda por cima
        /// da outra arma. Agora a camada dos braços volta ao Segurar. Em todas as máquinas (cada uma vê a mão mudar).
        /// </summary>
        /// <summary>
        /// (08/12/2026, a revisão) No dono: a recarga do código parou sem trocar o que está na mão (o pulo da janela, o colapso,
        /// o carro, a água, o pneu nas mãos: o ArmaJogador desligado ou com os braços guardados). O corpo dele e o dos outros
        /// saem do Recarregar (sem isso, o clipe seguia até o fim com o pente novo na mão, e o próximo R ficava preso no gatilho).
        /// </summary>
        public void CancelarRecargaDoCorpo()
        {
            if (!IsSpawned || !IsOwner) return;
            SairDaRecargaDoCorpo();
            CancelarRecargaRpc();
        }

        [Rpc(SendTo.NotMe)]
        void CancelarRecargaRpc() => SairDaRecargaDoCorpo();

        void SairDaRecargaDoCorpo()
        {
            if (animadorCorpo == null || !animadorCorpo.isActiveAndEnabled || !Recarregando()) return;
            animadorCorpo.ResetTrigger(ReloadDoCorpoId);
            if (animadorCorpo.HasState(_camadaDosBracos, SegurarDoCorpoId))
                animadorCorpo.CrossFadeInFixedTime(SegurarDoCorpoId, 0.15f, _camadaDosBracos);
        }

        /// <summary>Um gatilho no Animator do corpo, se ele estiver ligado e tiver o gatilho (os controladores antigos não têm).</summary>
        internal static void DispararNoCorpo(Animator a, int gatilho)
        {
            if (a == null || !a.isActiveAndEnabled || a.runtimeAnimatorController == null) return;
            foreach (var p in a.parameters)
                if (p.nameHash == gatilho && p.type == AnimatorControllerParameterType.Trigger)
                {
                    a.SetTrigger(gatilho);
                    return;
                }
        }
    }
}
