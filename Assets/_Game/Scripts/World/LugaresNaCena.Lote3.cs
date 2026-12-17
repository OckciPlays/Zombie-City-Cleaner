using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F0) As peças fora dos lotes dos lugares do lote 3, no montador de cada um (o
    /// ConferirOsLugares chama o PecasDoLote3 logo depois do PecasDoLote2). Cada módulo põe as suas peças pelo seu método
    /// parcial, no seu arquivo; a regra de cada peça vai no PecaDoLugar.Vale (todas com a Parte C ligada):
    ///  - o Fort Crowley, a mãe (Numero 0): a cerca, a concertina, o portão, a fila e os urubus (o F10a, LugaresNaCena.Forte.cs);
    ///  - os 5 setores do forte (Numero 1 a 5): o casco e o miúdo de cada um (o F10a, LugaresNaCena.Forte.Setores.cs);
    ///  - a pedreira: a rua, as escadas, o rombo do alambrado e as lamparinas da cidade do clã (o F11a,
    ///    LugaresNaCena.CidadeDoCla.cs); na onda 2, a arena (o F12, LugaresNaCena.Arena.cs) e a feira (o F11c);
    ///  - a usina (a casa de força): as peças de dentro (o F13, LugaresNaCena.Usina.cs, onda 2).
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        void PecasDoLote3(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null) return;
            switch (l.Tipo)
            {
                case TipoDoLugarC.FortCrowley:
                    if (l.Numero == 0) PecasDoForte(l, m);
                    else PecasDoSetor(l, m);
                    break;
                case TipoDoLugarC.Pedreira:
                    PecasDaCidadeDoCla(l, m);
                    PecasDaArena(l, m);
                    PecasDaFeira(l, m);
                    break;
                case TipoDoLugarC.Usina:
                    PecasDaUsina(l, m);
                    break;
            }
        }

        /// <summary>F10a (LugaresNaCena.Forte.cs): as peças da mãe (a cerca em 32 pedaços, a concertina, o portão, a fila, os urubus).</summary>
        partial void PecasDoForte(LugarDaParteC l, MontadorDeLugar m);
        /// <summary>F10a (LugaresNaCena.Forte.Setores.cs): o casco e o miúdo do setor l.Numero (1 a 5).</summary>
        partial void PecasDoSetor(LugarDaParteC l, MontadorDeLugar m);
        /// <summary>F11a (LugaresNaCena.CidadeDoCla.cs): a rua, as escadas, o rombo do alambrado e as lamparinas da cidade do clã.</summary>
        partial void PecasDaCidadeDoCla(LugarDaParteC l, MontadorDeLugar m);
        /// <summary>F12 (onda 2, LugaresNaCena.Arena.cs): a arena (a jaula, o mirante, a luneta, a fogueira).</summary>
        partial void PecasDaArena(LugarDaParteC l, MontadorDeLugar m);
        /// <summary>F11c (onda 2): a feira da praça.</summary>
        partial void PecasDaFeira(LugarDaParteC l, MontadorDeLugar m);
        /// <summary>F13 (onda 2, LugaresNaCena.Usina.cs): as peças de dentro da casa de força.</summary>
        partial void PecasDaUsina(LugarDaParteC l, MontadorDeLugar m);
    }
}
