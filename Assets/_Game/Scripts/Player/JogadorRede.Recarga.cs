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
