using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Os detalhes do peixe pescado na mochila (28/11/2026, a etapa 5 do Docs/25-Os-Peixes.md): a raridade, a versão (mutante,
    /// albino, escuro), o tamanho com o peso (na pilha, o do maior) e quanto o comerciante de comida paga por ele.
    /// </summary>
    public partial class TelaDoInventario
    {
        /// <summary>O nome do item da mochila: o místico novo com o da espécie dele ("o Abismo"), o resto pelo item.</summary>
        static string NomeNaMochila(ItemNaMochila it) => it.item == Loot.Item.PeixeMistico ? JeitoDoPeixe.Do(it.item, it.cores).nome : Loot.Itens.Nome(it.item);

        static void LinhasDoPeixe(ItemNaMochila it, System.Action<string, string> Linha)
        {
            if (!JeitoDoPeixe.EhDaVara(it.item)) return;
            ulong c = it.cores;
            var ficha = JeitoDoPeixe.Do(it.item, c);   // (16/12/2026: o mutante e a espécie do místico novo)
            if (it.item == Loot.Item.PeixeMistico) Linha("Qual", Maiuscula(ficha.nome));
            Linha("Raridade", PeixeNaMochila.NomeDa(ficha.raridade));
            string versao = (PeixeNaMochila.Mutante(c) ? "mutante" : "")
                            + (PeixeNaMochila.Cor(c) != PeixeNaMochila.CorRara.Nenhuma ? (PeixeNaMochila.Mutante(c) ? ", " : "") + PeixeNaMochila.NomeDa(PeixeNaMochila.Cor(c)) : "");
            if (versao.Length > 0) Linha("Versão", versao);
            if (PeixeNaMochila.TemDados(c))
            {
                int n = Loot.Itens.Quantos(it.item, it.qtd);
                string peso = $"{PeixeNaMochila.Kg(c):0.0} kg";
                Linha("Tamanho", $"{PeixeNaMochila.NomeDa(PeixeNaMochila.FaixaDe(c))} ({(n > 1 ? "o maior, " : "")}{peso})");
            }
            int venda = PrecosDosSobreviventes.PrecoDeVenda(it);
            if (venda > 0) Linha("O comerciante paga", $"$ {venda}");
        }
    }
}
