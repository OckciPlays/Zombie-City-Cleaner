using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Para onde o corpo anda (26/11/2026): a árvore da locomoção do corpo do jogador anda pela direção, "Frente" e "Lado"
    /// (em m/s, no espaço do corpo: <c>MontagemDasArmas.ArvoreComDirecao</c>, as animações do Mixamo de lado e de costas). Quem
    /// usa esse controlador e não é o jogador (os sobreviventes, o Capitão, o corpo das cenas de exemplo) passava só a
    /// velocidade e ficava parado, deslizando; aqui, eles põem também a direção. Só nos controladores que têm os dois
    /// parâmetros (lido uma vez por controlador).
    /// </summary>
    public static class DirecaoDoCorpo
    {
        static readonly int FrenteId = Animator.StringToHash("Frente"), LadoId = Animator.StringToHash("Lado");
        static readonly Dictionary<RuntimeAnimatorController, bool> _temDirecao = new Dictionary<RuntimeAnimatorController, bool>();

        /// <summary>A velocidade no mundo (só o plano conta) vira "Frente" e "Lado" no espaço de quem anda.</summary>
        public static void Por(Animator animador, Transform corpo, Vector3 velocidadeNoMundo)
        {
            if (animador == null || corpo == null || !animador.isActiveAndEnabled || !animador.isInitialized) return;
            var ctrl = animador.runtimeAnimatorController;
            if (ctrl == null) return;
            if (!_temDirecao.TryGetValue(ctrl, out bool tem))
            {
                bool frente = false, lado = false;
                foreach (var p in animador.parameters)
                {
                    if (p.type != AnimatorControllerParameterType.Float) continue;
                    if (p.nameHash == FrenteId) frente = true;
                    else if (p.nameHash == LadoId) lado = true;
                }
                tem = frente && lado;
                _temDirecao[ctrl] = tem;
            }
            if (!tem) return;
            velocidadeNoMundo.y = 0f;
            Vector3 local = corpo.InverseTransformDirection(velocidadeNoMundo);
            animador.SetFloat(FrenteId, local.z);
            animador.SetFloat(LadoId, local.x);
        }
    }
}
