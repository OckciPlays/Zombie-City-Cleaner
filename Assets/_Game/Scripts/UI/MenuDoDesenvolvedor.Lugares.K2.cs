using System.Text;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o K2) A parte do K2 na aba "Lugares" do F1: a ação 151 (a vitrine do kit: põe ou tira) e a
    /// linha do resumo. O botão é do D0 (o SecaoDoLote2). Só no anfitrião: o TesteDosLugaresRpc manda para cá.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoK2(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao != 151) return;
            if (quem == null)
            {
                aviso = "Sem o jogador que pediu.";
                return;
            }
            aviso = VitrineDoK2.Alternar(quem.transform.position, quem.transform.forward);
        }

        partial void LinhasDoK2(StringBuilder sb)
        {
            sb.Append($"Vitrine do K2: {(VitrineDoK2.Posta ? "posta (151 tira)" : "fora (151 põe)")}\n");
        }
    }
}
