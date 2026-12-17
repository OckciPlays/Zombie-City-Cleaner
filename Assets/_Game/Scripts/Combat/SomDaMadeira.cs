using UnityEngine;

namespace ZombieCityCleaner.Combat
{
    /// <summary>
    /// Os sons da madeira (18/11/2026, o corte com os pinheiros novos: antes o machado na árvore tocava a batida na parede),
    /// todos gravados, em Resources/Arvore:
    /// <list type="bullet">
    /// <item>o golpe do machado no tronco (os do sfxjar que o Pedro aprovou);</item>
    /// <item>os estalos da árvore rachando (os Madeira_01 a 03 do ambiente, copiados como Estalo_01 a 03);</item>
    /// <item>o tombo da árvore no chão.</item>
    /// </list>
    /// (20/11/2026: o golpe e o tombo feitos em código, a reserva dos gravados, saíram; sem a gravação, o som não toca.)
    /// </summary>
    public static class SomDaMadeira
    {
        /// <summary>Os golpes do machado na madeira (os gravados; null sem eles).</summary>
        public static AudioClip[] Golpes => SonsGravados.Varios("Arvore", "machado_");   // (20/11/2026, os do sfxjar que o Pedro aprovou)

        /// <summary>Os estalos da madeira rachando (a árvore começando a cair, os galhos no tombo): os gravados.</summary>
        /// (17/12/2026: os do Pixabay que o Pedro aprovou, Estalo_01 a 10; antes eram 3 e não estavam na pasta)
        public static AudioClip[] Estalos => SonsGravados.Varios("Arvore", "Estalo_");

        /// <summary>A árvore começando a cair, rangendo (o gravado; null sem ele). 17/12/2026.</summary>
        public static AudioClip Queda => SonsGravados.Um("Arvore", "queda_");

        /// <summary>A copa batendo no chão (o gravado; null sem ele). 17/12/2026.</summary>
        public static AudioClip Batida => SonsGravados.Um("Arvore", "batida_");

        /// <summary>A árvore batendo no chão (o gravado, sorteado; null sem ele).</summary>
        public static AudioClip Tombo => SonsGravados.Um("Arvore", "tombo_");   // (20/11/2026: o gravado, sem a motosserra)
    }
}
