using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// O chão das <see cref="CamadasDoChao"/> (06/12/2026): o mesmo da grama, mais a normal (as folhas deitam e sobem pela
    /// normal, nunca no plano do chão) e onde há folhas caídas. A mata do teste do E (<see cref="ChaoDaMataDoTeste"/>) hoje;
    /// o Lakewood depois.
    /// </summary>
    public interface IChaoDasCamadas : IChaoDaGrama
    {
        /// <summary>A altura e a normal do chão num ponto (a normal de tamanho 1).</summary>
        void AlturaENormal(float x, float z, out float altura, out Vector3 normal);
        /// <summary>A densidade das folhas caídas (0 a 1): cheia sob as árvores, rala no aberto, nada na trilha.</summary>
        float Folhas(float x, float z);
    }
}
