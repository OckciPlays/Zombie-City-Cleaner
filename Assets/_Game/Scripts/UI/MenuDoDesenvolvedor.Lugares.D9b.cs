using System.Text;
using UnityEngine;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D9b) A parte do D9b na aba "Lugares" do F1 (a seção 19 do projeto): a ação 145 (a invasão
    /// de carro agora: a ação 100 do D6b com a perua obrigatória; o log diz por que caiu a pé, se cair) e a 146 (os olheiros
    /// agora), as linhas da perua e dos olheiros e os dois botões. Só no anfitrião: o TesteDosLugaresRpc manda para cá.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoD9b(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao != 145 && acao != 146) return;
            var inv = InvasoesDoMundo.DoD9b;
            if (inv == null)
            {
                aviso = "Sem o gerente das invasões (o InvasoesDoMundo).";
                return;
            }
            if (acao == 146)
            {
                aviso = inv.OlheirosAgora();
                return;
            }
            // a 145: a próxima invasão que aparecer vem de perua (sem o sorteio); quem a faz nascer é a ação 100 do D6b
            inv.PedirAPeruaObrigatoria();
            string doD6b = null;
            AcaoDoD6b(100, n, quem, ref doD6b);
            if (doD6b == null)
            {
                inv.CancelarAPeruaObrigatoria();
                aviso = "A invasão de carro usa a ação 100 (do D6b), que ainda não entrou.";
                return;
            }
            if (doD6b.StartsWith("Nenhuma invasão")) inv.CancelarAPeruaObrigatoria();   // (16/12/2026, o conserto do Play, TD1-4)
            aviso = $"Invasão de carro (a perua obrigatória): {doD6b}";
        }

        partial void LinhasDoD9b(StringBuilder sb)
        {
            var inv = InvasoesDoMundo.DoD9b;
            if (inv == null || !IsServer)
            {
                sb.Append("Perua e olheiros: só no anfitrião.\n");
                return;
            }
            sb.Append(inv.ResumoDaPerua()).Append('\n');
            sb.Append(inv.ResumoDosOlheiros()).Append('\n');
        }

        partial void SecaoDoD9b(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Invasão de carro (145)", _botao)) TesteDosLugaresRpc(145, NDosLugares);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Olheiros agora (146)", _botao)) TesteDosLugaresRpc(146, 0);
            y += 34 * u;
        }
    }
}
