using UnityEngine;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2) O gerente das invasões do refúgio, no objeto Mundo (posto pelo SobreviventesDoMundo, no
    /// Awake, como o BasesMilitaresDoMundo; nenhum NetworkBehaviour novo: só o anfitrião age). Esta é só a casca (do D0): o corpo
    /// (o Awake, o Update, o ritmo, a invasão a pé e no papel, o aviso e o sono) fica nos partials do D6b
    /// (InvasoesDoMundo.Ritmo.cs) e do D9b (InvasoesDoMundo.Carro.cs, InvasoesDoMundo.Olheiros.cs).
    /// </summary>
    public partial class InvasoesDoMundo : MonoBehaviour
    {
    }
}
