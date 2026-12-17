using System.Text;
using UnityEngine;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D6a) A parte do D6a na aba "Lugares" do F1 (a seção 19 do projeto): 104 (os sentados:
    /// n NPCs do lado Nosso sentados à frente, 20 sem n), 105 (tirar o teste: os sentados daqui; os invasores e os rivais são
    /// do D6b, que responde à mesma ação) e 106 (o contador do cérebro lento: a linha e o log de 10 s). Só no anfitrião: o
    /// TesteDosLugaresRpc manda para cá pelo AcaoDoLote2 (o D0).
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoD6a(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            string meu;
            switch (acao)
            {
                case 104:
                    if (quem == null)
                    {
                        meu = "Sem o jogador que pediu.";
                        break;
                    }
                    meu = Sobrevivente.PorSentadosDoTeste(quem.transform.position, quem.transform.forward, n);
                    break;
                case 105:
                    meu = $"{Sobrevivente.TirarOsSentadosDoTeste()} sentados saíram.";
                    break;
                case 106:
                    meu = Sobrevivente.AlternarOContador() ? "Contador do cérebro ligado (o log a cada 10 s)." : "Contador do cérebro desligado.";
                    Debug.Log($"[Cérebro] {meu}");
                    break;
                default:
                    return;
            }
            // (a 105 também é do D6b: os dois avisos juntos)
            aviso = aviso == null ? meu : $"{aviso} {meu}";
        }

        partial void LinhasDoD6a(StringBuilder sb)
        {
            // (os números são do anfitrião: num cliente, zeros)
            sb.Append($"Facção: {Sobrevivente.Nossos.Count} do nosso lado, {Sobrevivente.Rivais.Count} do clã; sentados do teste: {Sobrevivente.SentadosDoTeste}\n");
            if (Sobrevivente.ContadorDoCerebro)
                sb.Append($"Cérebro: pensaram {Sobrevivente.PensaramPorSegundo:0.0}, devagar {Sobrevivente.DevagarPorSegundo:0.0} por segundo\n");
        }

        partial void SecaoDoD6a(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"{(n > 0 ? Mathf.Clamp(n, 1, 40) : 20)} sentados (104)", _botao)) TesteDosLugaresRpc(104, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Tirar o teste (105)", _botao)) TesteDosLugaresRpc(105, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"Cérebro lento: {(Sobrevivente.ContadorDoCerebro ? "desligar" : "contar")} (106)", _botao))
                TesteDosLugaresRpc(106, 0);
            y += 34 * u;
        }
    }
}
