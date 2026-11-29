using UnityEngine;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>(29/11/2026, a etapa 5 do plano do Mixamo) Onde está o corpo do NPC (o quadril): o Oco que devora vai até ele.</summary>
    public partial class Sobrevivente
    {
        Transform _quadrilDoCorpo;

        /// <summary>O quadril do corpo (caído: onde a física o deixou em cada máquina), ou a posição do NPC.</summary>
        public Vector3 PontoDoCorpo
        {
            get
            {
                if (_quadrilDoCorpo == null && corpo != null)
                    foreach (var t in corpo.GetComponentsInChildren<Transform>(true))
                        if (t.name == "hips")
                        {
                            _quadrilDoCorpo = t;
                            break;
                        }
                return _quadrilDoCorpo != null ? _quadrilDoCorpo.position : transform.position;
            }
        }
    }
}
