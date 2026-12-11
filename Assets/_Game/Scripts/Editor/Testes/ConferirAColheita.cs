using System.Text;
using UnityEditor;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// Confere os itens da colheita da mata (06/12/2026, a etapa 5 do Docs/31-A-Vegetacao-Nova.md) sem entrar no Play: o
    /// punhado de mirtilos, os cogumelos e a amanita no saque (os números, a pilha, os nomes, a fome e a sede), com o índice
    /// do loot e o modelo e o ícone provisórios (as caixinhas do ItensDaCaca.Colheita.cs); as chances de cair mal; e que as
    /// roupas, que crescem do 160 para a frente, não encostam no 247. Fica aqui, no Editor, e não no Tests/Editor: aquela
    /// assembly só enxerga o ZombieCityCleaner.Mundo. Pelo menu (Zombie City Cleaner > Testes > Conferir a colheita) ou pelo
    /// RunCommand (<see cref="Conferir"/> devolve o texto).
    /// </summary>
    public static class ConferirAColheita
    {
        [MenuItem("Zombie City Cleaner/Testes/Conferir a colheita")]
        static void PeloMenu() => Conferir();

        /// <summary>Confere tudo, escreve no Console e devolve o texto (a primeira linha diz se passou).</summary>
        public static string Conferir()
        {
            var sb = new StringBuilder();
            int falhas = 0;

            void Ver(bool ok, string oque)
            {
                if (!ok) falhas++;
                sb.AppendLine((ok ? "  ok    " : "  FALHA ") + oque);
            }

            // os números (do fim para trás, depois dos lanches)
            sb.AppendLine("Os números:");
            Ver((int)Item.PunhadoDeMirtilos == 249, $"o punhado de mirtilos é o 249 ({(int)Item.PunhadoDeMirtilos})");
            Ver((int)Item.Cogumelos == 248, $"os cogumelos são o 248 ({(int)Item.Cogumelos})");
            Ver((int)Item.Amanita == 247, $"a amanita é o 247 ({(int)Item.Amanita})");
            int ultimaRoupa = (int)Item.PrimeiraRoupa + Itens.QuantasRoupas - 1;
            Ver(ultimaRoupa < (int)Item.Amanita, $"as roupas vão do {(int)Item.PrimeiraRoupa} ao {ultimaRoupa} ({Itens.QuantasRoupas} peças) e não encostam no 247");
            Ver(!Itens.EhRoupa(Item.Amanita) && !Itens.EhRoupa(Item.Cogumelos) && !Itens.EhRoupa(Item.PunhadoDeMirtilos), "nenhum dos três é visto como roupa");

            // os dados do saque
            sb.AppendLine("O saque:");
            ConferirItem(Item.PunhadoDeMirtilos, "punhado de mirtilos", "o punhado de mirtilos", 10, 5f, 3f, Ver);
            ConferirItem(Item.Cogumelos, "cogumelos", "os cogumelos", 5, 10f, 0f, Ver);
            ConferirItem(Item.Amanita, "amanita", "a amanita", 4, 6f, 0f, Ver);

            // as chances (o sorteio do InventarioJogador.ConsumirRpc)
            sb.AppendLine("As chances de cair mal:");
            Ver(VidaJogador.ChanceDeCairMal(Item.PunhadoDeMirtilos) == 0f, $"o mirtilo nunca ({VidaJogador.ChanceDeCairMal(Item.PunhadoDeMirtilos):0.##})");
            Ver(Mathf.Approximately(VidaJogador.ChanceDeCairMal(Item.Cogumelos), 0.15f), $"os cogumelos, 15% ({VidaJogador.ChanceDeCairMal(Item.Cogumelos):0.##})");
            Ver(Mathf.Approximately(VidaJogador.ChanceDeCairMal(Item.Amanita), 0.8f), $"a amanita, 80% ({VidaJogador.ChanceDeCairMal(Item.Amanita):0.##})");
            Ver(VidaJogador.ChanceDeCairMal(Item.Hamburguer) == 0f && VidaJogador.ChanceDeCairMal(Item.CarneCrua) == 0f,
                "o resto não passa por aqui (o hambúrguer; a carne crua tem o sorteio dela)");
            Ver(!VidaJogador.CogumeloSempreFazMal, "o teste do F1 (sempre faz mal) está desligado");

            sb.Insert(0, falhas == 0 ? "[Colheita] Tudo certo.\n" : $"[Colheita] {falhas} falha(s).\n");
            string texto = sb.ToString();
            if (falhas == 0) Debug.Log(texto);
            else Debug.LogError(texto);
            return texto;
        }

        static void ConferirItem(Item i, string nome, string comArtigo, int pilha, float fome, float sede, System.Action<bool, string> ver)
        {
            var d = Itens.Loot(i);
            ver(d != null, $"{i}: está no saque");
            if (d == null) return;
            ver(d.item == i, $"{i}: os dados são dele");
            ver(d.nome == nome && d.nomeComArtigo == comArtigo, $"{i}: \"{d.nome}\" / \"{d.nomeComArtigo}\"");
            ver(!string.IsNullOrEmpty(d.plural) && !string.IsNullOrEmpty(d.resumo), $"{i}: plural \"{d.plural}\", resumo \"{d.resumo}\"");
            ver(d.pilha == pilha && Itens.Pilha(i) == pilha, $"{i}: pilha de {d.pilha}");
            ver(Mathf.Approximately(d.fome, fome) && Mathf.Approximately(d.sede, sede), $"{i}: fome {d.fome:0.#}, sede {d.sede:0.#}");
            ver(d.tipo == TipoDeLoot.Comida && d.verbo == "comer" && Itens.EhConsumivel(i), $"{i}: comida, verbo \"{d.verbo}\"");
            ver(!string.IsNullOrEmpty(d.modelo), $"{i}: modelo \"{d.modelo}\" (sem ele não há índice nem ícone)");
            int k = Itens.IndiceDoLoot(i);
            ver(k >= 0, $"{i}: índice do loot {k}");
            ver(System.Array.IndexOf(ItensDaCaca.Todos, i) >= 0, $"{i}: no ItensDaCaca.Todos");
            var malha = ItensDaCaca.MalhaDoItem(i);
            ver(malha != null && malha.vertexCount > 0, $"{i}: malha provisória ({(malha != null ? malha.vertexCount : 0)} vértices)");
            var icone = ItensDaCaca.IconeDo(i);
            ver(icone != null, $"{i}: ícone provisório");
        }
    }
}
