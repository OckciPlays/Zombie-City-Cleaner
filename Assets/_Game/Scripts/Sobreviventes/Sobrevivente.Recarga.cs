using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A recarga do NPC vista por todos (29/11/2026, a etapa 4 do plano do Mixamo): antes ele recarregava por dentro, parado na
    /// pose de mirar. Agora o anfitrião avisa e o corpo toca o "Reload" (o estado "Recarregar" da camada dos braços, com o clipe
    /// da arma dele) em cada máquina.
    /// </summary>
    public partial class Sobrevivente
    {
        static readonly int ReloadDoCorpoId = Animator.StringToHash("Reload");

        [Rpc(SendTo.Everyone)]
        void RecargaRpc()
        {
            if (corpo != null && !_caido) Player.JogadorRede.DispararNoCorpo(corpo.animador, ReloadDoCorpoId);
        }
    }
}
