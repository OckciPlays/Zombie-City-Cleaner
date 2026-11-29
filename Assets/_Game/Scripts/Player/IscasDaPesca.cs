using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// As iscas da vara e os itens delas (28/11/2026, a etapa 3 do Docs/25-Os-Peixes.md):
    /// <list type="bullet">
    /// <item>a minhoca (o item Isca de antes), o milho (a lata), a isca viva (uma perca-sol pescada) e a isca viva de black
    /// bass (um black bass pescado, a do Velho da Represa), a carne crua da caça;</item>
    /// <item>as novas: as ovas (nas lojas e nos comerciantes), a colher (feita na mesa; só se perde quando o peixe escapa), a
    /// carne de urso (o urso carneado) e as carnes dos zumbis (o corpo revistado: a do Oco às vezes, a do Long, a do
    /// Brutamonte e a do chefe sempre).</item>
    /// </list>
    /// Com a vara na mão, o R passa para a próxima que estiver na mochila (<see cref="PescaJogador.TrocarIsca"/>), e a isca da
    /// vara aparece só como o desenho dela no canto da tela.
    /// </summary>
    public static class IscasDaPesca
    {
        /// <summary>A ordem do R (a mesma do enum).</summary>
        public static readonly Isca[] Ordem =
        {
            Isca.Minhoca, Isca.Milho, Isca.IscaViva, Isca.IscaVivaDeBass, Isca.CarneCrua, Isca.Ovas, Isca.Colher, Isca.CarneDeUrso,
            Isca.CarneDeOco, Isca.CarneDeLong, Isca.CarneDeBrutamonte, Isca.CarneDeChefe,
        };

        /// <summary>O item da mochila que a isca gasta.</summary>
        public static Item ItemDa(Isca i) => i switch
        {
            Isca.Minhoca => Item.Isca,
            Isca.Milho => Item.Milho,
            Isca.IscaViva => Item.PeixePequeno,
            Isca.IscaVivaDeBass => Item.PeixeGrande,
            Isca.CarneCrua => Item.CarneCrua,
            Isca.Ovas => Item.Ovas,
            Isca.Colher => Item.Colher,
            Isca.CarneDeUrso => Item.CarneDeUrso,
            Isca.CarneDeOco => Item.CarneDeOco,
            Isca.CarneDeLong => Item.CarneDeLong,
            Isca.CarneDeBrutamonte => Item.CarneDeBrutamonte,
            _ => Item.CarneDeChefe,
        };

        /// <summary>O item serve de isca (o anfitrião confere o que o dono mandou)?</summary>
        public static bool EhIsca(Item item)
        {
            foreach (var i in Ordem) if (ItemDa(i) == item) return true;
            return false;
        }

        /// <summary>A isca se gasta quando o peixe é pego (a colher não: ela volta na linha; só se perde quando ele escapa).</summary>
        public static bool GastaAoPegar(Isca i) => i != Isca.Colher;

        /// <summary>O nome da isca (o menu do desenvolvedor e o log dos testes).</summary>
        public static string Nome(Isca i) => Itens.Nome(ItemDa(i)) + (i == Isca.IscaViva || i == Isca.IscaVivaDeBass ? " (viva)" : "");
    }
}
