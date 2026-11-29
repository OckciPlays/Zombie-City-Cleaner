using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// As mortes do Mixamo no corpo do jogador e dos NPCs (29/11/2026, a etapa 3 do plano do Mixamo): os clipes passados para o
    /// esqueleto do corpo no Blender (Trabalho-Claude/retarget/retarget.py, com o quadril andando) e copiados para
    /// Personagens/Mixamo. Este asset fica em Resources ("MortesDoCorpo"), montado pela MontagemDoMixamoNoJogador. Quem toca
    /// é o <see cref="MorteDoCorpo"/>.
    /// </summary>
    public class MortesDoCorpo : ScriptableObject
    {
        [Tooltip("O golpe pelas costas (ou sem direção: a fome, a sede, a infecção): cai para a frente.")]
        public AnimationClip frente;
        [Tooltip("O golpe pela frente: cai de costas.")]
        public AnimationClip costas;
        [Tooltip("O golpe pela direita: cai para a esquerda.")]
        public AnimationClip direita;
        [Tooltip("O golpe pela esquerda: cai para a direita (a da direita espelhada no Blender).")]
        public AnimationClip esquerda;

        public const string NoResources = "MortesDoCorpo";
        static MortesDoCorpo _carregado;
        static bool _tentou;

        /// <summary>O asset (ou null, se a montagem ainda não o fez).</summary>
        public static MortesDoCorpo Carregar()
        {
            if (!_tentou)
            {
                _tentou = true;
                _carregado = Resources.Load<MortesDoCorpo>(NoResources);
            }
            return _carregado;
        }

        public AnimationClip Clipe(MorteDoCorpo.Lado lado) => lado switch
        {
            MorteDoCorpo.Lado.Frente => frente,
            MorteDoCorpo.Lado.Costas => costas,
            MorteDoCorpo.Lado.Direita => direita,
            _ => esquerda,
        };
    }
}
