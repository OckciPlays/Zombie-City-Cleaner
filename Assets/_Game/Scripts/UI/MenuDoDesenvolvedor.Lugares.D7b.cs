using System.Text;
using UnityEngine;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D7b) A parte do D7b na aba "Lugares" do F1: a ação 123 (o pedido da base aliada mais
    /// perto: entrega o aberto sem tirar do inventário; sem pedido, abre um), a 124 (a base mais perto troca entre hostil e
    /// amiga), a linha do resumo e os 2 botões. Só no anfitrião: o TesteDosLugaresRpc manda para cá (o esqueleto do D0).
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoD7b(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao != 123 && acao != 124) return;
            var m = AcampamentosDoMundo.Instancia;
            if (quem == null || m == null)
            {
                aviso = "Sem o jogador que pediu ou sem os acampamentos.";
                return;
            }
            int a = m.BaseAliadaMaisPerto(quem.transform.position, out float d, out var l);
            if (a < 0)
            {
                aviso = "Nenhuma base aliada no mundo (a serraria só conta com a Parte C ligada).";
                return;
            }
            if (acao == 123)
            {
                aviso = m.PedidoPeloF1(a, l, quem);
                return;
            }
            bool hostil = !m.Hostil(a);
            m.DefinirHostil(a, hostil);
            aviso = $"{l.Nome} (a {d:0} m): agora {(hostil ? "hostil" : "amiga")}.";
            Debug.Log($"[Portaria] {l.Nome}: {(hostil ? "hostil" : "amiga")} pelo F1 (ação 124).");
        }

        partial void LinhasDoD7b(StringBuilder sb)
        {
            var m = AcampamentosDoMundo.Instancia;
            var j = JogadorRede.Local;
            if (m == null || j == null) return;
            sb.Append(m.LinhaDaBaseAliada(j.transform.position)).Append('\n');
        }

        partial void SecaoDoD7b(float u, float x, float w, ref float y)
        {
            float meio = (w - 8 * u) / 2f;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Pedido da base (123)", _botao)) TesteDosLugaresRpc(123, NDosLugares);
            if (GUI.Button(new Rect(x + meio + 8 * u, y, meio, 26 * u), "Base hostil/amiga (124)", _botao)) TesteDosLugaresRpc(124, NDosLugares);
            y += 34 * u;
        }
    }
}
