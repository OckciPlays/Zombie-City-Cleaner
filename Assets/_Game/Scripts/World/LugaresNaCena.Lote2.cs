using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D0) As peças fora dos lotes dos 3 lugares do lote 2, no montador de cada um (o
    /// ConferirOsLugares chama o PecasDoLote2 logo depois do PecasDoC5). Cada módulo põe as suas peças pelo seu método parcial,
    /// no seu arquivo: a cidadela das bases aliadas (o D7a, LugaresNaCena.Cidadela.cs), as toras e a placa da serraria (o D8,
    /// LugaresNaCena.Serraria.cs) e o casco da pedreira (o D9a, LugaresNaCena.Pedreira.cs). A regra de cada peça vai no
    /// PecaDoLugar.Vale (a cidadela só com o estilo Cidadela; o casco só com a Parte C ligada).
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        void PecasDoLote2(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null) return;
            switch (l.Tipo)
            {
                case TipoDoLugarC.BaseAliada:
                    PecasDaCidadela(l, m);
                    if (l.Nome == LugaresDaParteC.NomeDaSerraria) PecasDaSerraria(l, m);
                    break;
                case TipoDoLugarC.Pedreira:
                    PecasDaPedreira(l, m);
                    break;
            }
        }

        /// <summary>D7a (LugaresNaCena.Cidadela.cs): as 5 peças da cidadela de uma base aliada (a North Shore e a serraria).</summary>
        partial void PecasDaCidadela(LugarDaParteC l, MontadorDeLugar m);
        /// <summary>D8 (LugaresNaCena.Serraria.cs): as toras de antes e de depois e a placa da serraria.</summary>
        partial void PecasDaSerraria(LugarDaParteC l, MontadorDeLugar m);
        /// <summary>D9a (LugaresNaCena.Pedreira.cs): os setores do casco, as torres, o pátio e a arena da pedreira.</summary>
        partial void PecasDaPedreira(LugarDaParteC l, MontadorDeLugar m);
    }
}
