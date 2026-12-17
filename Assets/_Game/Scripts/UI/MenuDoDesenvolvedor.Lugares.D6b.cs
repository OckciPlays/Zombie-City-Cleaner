using System.Text;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D6b) A parte do D6b na aba "Lugares" do F1 (a seção 19 do projeto): 100 a invasão na
    /// vista, 101 uma no papel (aplicada), 102 vinte no papel (sem aplicar), 103 os rivais contra os guardas, 105 tirar os
    /// invasores (junto com o D6a), 107 o galão no muro, 108 o ritmo (com n &gt; 0, marca para daqui a n horas) e 109 zerar o
    /// ritmo. O TesteDosLugaresRpc (no anfitrião) manda para cá; o botão chama o Rpc.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoD6b(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            var inv = InvasoesDoMundo.Instancia;
            var refugio = RefugioDoMundo.Instancia;
            string meu;
            switch (acao)
            {
                case 100: meu = inv != null ? inv.InvasaoDoF1(n) : "Sem o gerente das invasões."; break;
                case 101: meu = refugio != null ? refugio.InvasaoNoPapelAgora(n) : "Sem o refúgio."; break;
                case 102: meu = refugio != null ? refugio.VinteNoPapel(n) : "Sem o refúgio."; break;
                case 103: meu = inv != null ? inv.RivaisDoF1(quem) : "Sem o gerente das invasões."; break;
                case 105: meu = inv != null ? $"{inv.TirarTodos()} invasor(es) e rival(is) de teste saíram." : "Sem o gerente das invasões."; break;
                case 107: meu = GalaoNoMuro(quem); break;
                case 108: meu = inv != null ? inv.RitmoDoF1(n) : "Sem o gerente das invasões."; break;
                case 109: meu = inv != null ? inv.ZerarORitmo() : "Sem o gerente das invasões."; break;
                default: return;
            }
            aviso = string.IsNullOrEmpty(aviso) ? meu : $"{aviso}; {meu}";
        }

        // 107: um galão estoura a 1 m do muro de toras mais perto (a 30 m de quem pediu)
        static string GalaoNoMuro(JogadorRede quem)
        {
            var c = ConstrucoesNoMundo.Instancia;
            if (quem == null || c == null || !c.IsSpawned) return "Sem o jogador ou sem as construções.";
            var aqui = quem.transform.position;
            if (!ConstrucoesNoMundo.MaisPerto(Item.MuroDeToras, aqui, 30f, out var muro)) return "Nenhum muro de toras a 30 m.";
            var antes = muro.valor;
            var ponto = c.UmMetroDa(muro, aqui);
            c.Explodir(ponto, new Vector3(ponto.x, muro.pos.y, ponto.z), ConstrucoesNoMundo.DoGalao, null);
            var depois = c.Dados(muro.id);
            string resto = depois.HasValue ? $"ficou com {depois.Value.valor:0} de {ConstrucoesNoMundo.MaximoDe(depois.Value):0} (antes {antes:0})" : "quebrou (deixou a tora)";
            return $"O galão estourou a 1 m do muro {muro.id}: {resto}.";
        }

        partial void LinhasDoD6b(StringBuilder sb)
        {
            var inv = InvasoesDoMundo.Instancia;
            if (inv == null) return;
            sb.Append(IsServer ? inv.Resumo() : $"Invasões: {SobreviventesDoMundo.Relatorios.Count} relatório(s) (o ritmo só no anfitrião)").Append('\n');
        }

        partial void SecaoDoD6b(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), n > 0 ? $"Invasão na vista ({n}) (100)" : "Invasão na vista (100)", _botao)) TesteDosLugaresRpc(100, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Invasão no papel (101)", _botao)) TesteDosLugaresRpc(101, n);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "20 no papel, só o log (102)", _botao)) TesteDosLugaresRpc(102, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Rivais contra guardas (103)", _botao)) TesteDosLugaresRpc(103, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Tirar os invasores (105)", _botao)) TesteDosLugaresRpc(105, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Galão no muro (107)", _botao)) TesteDosLugaresRpc(107, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), n > 0 ? $"O ritmo: marcar em {n} h (108)" : "O ritmo (108)", _botao)) TesteDosLugaresRpc(108, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Zerar o ritmo (109)", _botao)) TesteDosLugaresRpc(109, 0);
            y += 34 * u;
        }
    }
}
