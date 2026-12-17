using UnityEngine;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (15/12/2026, a Parte C, lote 3, onda 2: o F12, o projeto 11.5) A plateia e o gladiador da arena da pedreira, no anfitrião.
    /// Quem nasce, sai e diz onde cada um fica é o evento (PedreiraDoMundo.Arena.cs); aqui fica o que ele faz:
    ///  - <see cref="PensarNaArena"/> (na corrente do Pensar, uma linha antes da agenda dos moradores, e só fora do combate): vai
    ///    até o <see cref="pontoNaArena"/> e fica nele, virado para o <see cref="giroNaArena"/>, na pose dada (sentado na
    ///    arquibancada, de pé; o gladiador de pé no fundo). O zumbi colado e o combate vêm antes na corrente (a briga de hoje:
    ///    o gladiador com a arma branca contra os presos);
    ///  - <see cref="SemAgenteNaArena"/>: o gladiador na escada (sem NavMesh: o SemPassagem) anda pelo transform, que o evento
    ///    move; o LigarOAgente espera.
    /// </summary>
    public partial class Sobrevivente
    {
        /// <summary>No anfitrião: o papel no evento da arena (0 nenhum, 1 a plateia, 2 o gladiador).</summary>
        internal byte papelNaArena;
        /// <summary>No anfitrião: onde ele fica agora no evento (no mundo), o giro e a pose ao chegar.</summary>
        internal Vector3 pontoNaArena;
        internal float giroNaArena;
        internal AtividadeDoNpc poseNaArena;
        /// <summary>No anfitrião: o agente fica desligado (o gladiador na escada; o evento move o transform).</summary>
        internal bool SemAgenteNaArena;

        public const byte PlateiaDaArena = 1, GladiadorDaArena = 2;

        /// <summary>No anfitrião: desliga o agente (sem caminho) para o evento mover o transform; o LigarOAgente espera.</summary>
        internal void DesligarOAgenteNaArena()
        {
            SemAgenteNaArena = true;
            if (agente != null && agente.enabled)
            {
                if (agente.isOnNavMesh) agente.ResetPath();
                agente.enabled = false;
            }
        }

        // na corrente do Pensar (Sobrevivente.Cabeca.cs): falso para quem não está no evento e em combate
        bool PensarNaArena(float agora)
        {
            if (papelNaArena == 0 || grupo == null || grupo.estado == EstadoDoGrupo.Combate) return false;
            _temProtecao = false;
            if (_mirando.Value) _mirando.Value = false;
            FicarNoPostoDaBase(pontoNaArena, giroNaArena, poseNaArena, 0.8f);
            return true;
        }
    }
}
