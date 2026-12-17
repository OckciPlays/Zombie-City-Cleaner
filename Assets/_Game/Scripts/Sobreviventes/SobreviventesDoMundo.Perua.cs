namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D9b) O relatório da invasão que veio de perua: o D6b o põe na lista como "a pé" (ele não
    /// sabe da perua, que o D9b põe por fora); o D9b, ouvindo o <see cref="GanchosDoLote2.AoAcabarAInvasao"/>, troca o
    /// <see cref="RelatorioDaInvasao.como"/> dele para <see cref="ComoFoiAInvasao.DeCarro"/> (a seção 14.1, o item 5). Só o
    /// anfitrião; a lista e o resto do relatório são do D0 (SobreviventesDoMundo.Lote2.cs).
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        /// <summary>Só no anfitrião: o relatório igual a 'r' (o mais novo) passa a dizer 'como'. Falso se ele não está na lista.</summary>
        internal bool TrocarOComoDoRelatorio(in RelatorioDaInvasao r, ComoFoiAInvasao como)
        {
            if (!IsServer || !IsSpawned || _relatorios == null) return false;
            for (int i = _relatorios.Count - 1; i >= 0; i--)
            {
                var x = _relatorios[i];
                if (!x.Equals(r)) continue;
                x.como = (byte)como;
                _relatorios[i] = x;
                return true;
            }
            return false;
        }
    }
}
