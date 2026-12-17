using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (13/12/2026, a Parte C, lote 3, onda 2: o F13, o projeto 19) As ações 210–215 da aba "Lugares" do F1: a casa de força da
    /// usina por dentro. Todas no anfitrião (o TesteDosLugaresRpc); o aviso fica null nas ações que não são deste módulo.
    /// <list type="bullet">
    /// <item>210 ir à usina (na plataforma da porta de enrolar, olhando para ela); 211 ir ao salão (no meio, olhando o mezanino);</item>
    /// <item>212 o estado da usina n (5 Apagada, 3 Vazio); 213 o galão (6 min no gerador, sem galão);</item>
    /// <item>214 os zumbis da usina (as 18 vagas e o Exposto ao meio-dia, no log); 215 limpar a usina (vira Vazio).</item>
    /// </list>
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoF13(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao < 210 || acao > 219) return;
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            var usina = chao != null ? chao.Usina : null;
            var l = ZumbisDoLugarC.AUsina();
            if (usina == null || !usina.Tem || l == null)
            {
                aviso = "Sem a usina neste mapa (ou sem o lugar Usina no registro).";
                return;
            }
            switch (acao)
            {
                case 210:
                {
                    // na plataforma de concreto da porta de enrolar (6 m fora da parede leste), olhando para dentro
                    var c = UsinaDeLakewood.CasaDeForca;
                    var ponto = usina.Mundo(c.xMax + 6f, KitDaUsina.VDaPortaDeEnrolar);
                    var olhar = usina.Mundo(c.xMax - 20f, KitDaUsina.VDaPortaDeEnrolar);
                    if (IrNoMapaDosLugares(ponto, olhar, ref aviso))
                        aviso = $"Na frente da porta de enrolar da casa de força ({(RegrasDaParteC.Ligada ? "meio aberta: a Parte C ligada" : $"fechada: a Parte C desligada, {RegrasDaParteC.PorQue}")}); "
                                + $"a usina {SobreviventesDoMundo.EstadoDe(l.Indice)}.";
                    break;
                }
                case 211:
                {
                    var ponto = usina.Mundo(KitDaUsina.UDaTravessa, 52f);
                    var olhar = usina.Mundo(712f, 30f);
                    if (IrNoMapaDosLugares(ponto, olhar, ref aviso))
                        aviso = $"No meio do salão das turbinas, olhando o mezanino e a sala de controle; a usina {SobreviventesDoMundo.EstadoDe(l.Indice)}"
                                + (RegrasDaParteC.Ligada ? "." : $" (sem a Parte C, {RegrasDaParteC.PorQue}: o salão está vazio e a porta fechada).");
                    break;
                }
                case 212:
                {
                    var sdm = SobreviventesDoMundo.Instancia;
                    if (sdm == null || !sdm.LugaresAplicados) { aviso = $"A lista dos estados ainda está vazia (a Parte C {RegrasDaParteC.PorQue})."; break; }
                    if (n != (int)EstadoDoLugar.Apagada && n != (int)EstadoDoLugar.Vazio) { aviso = "O n da ação 212: 5 (Apagada) ou 3 (Vazio)."; break; }
                    var antes = SobreviventesDoMundo.EstadoDe(l.Indice);
                    bool mudou = sdm.MudarOEstado(l.Indice, (EstadoDoLugar)n);
                    aviso = mudou ? $"A usina: {antes} → {SobreviventesDoMundo.EstadoDe(l.Indice)} (a sala de controle troca com o jogador a mais de 40 m dela)."
                                  : $"A usina: {antes} (não mudou).";
                    break;
                }
                case 213:
                {
                    var sdm = SobreviventesDoMundo.Instancia;
                    aviso = sdm != null ? sdm.GeradorSemGalao(RegrasDoLote3.SegundosPorGalao) : "Sem o SobreviventesDoMundo nesta partida.";
                    break;
                }
                case 214:
                case 215:
                {
                    var zm = ZombieManager.Instancia;
                    if (zm == null || !zm.IsSpawned) { aviso = "Sem os zumbis nesta partida."; break; }
                    aviso = acao == 214 ? zm.VagasDaUsinaNoLog(l) : zm.LimparAUsina(l);
                    break;
                }
                default: aviso = $"A ação {acao} não existe (o F13 tem a 210 a 215)."; break;
            }
        }

        partial void LinhasDoF13(StringBuilder sb)
        {
            var zm = ZombieManager.Instancia;
            if (zm == null || !zm.IsSpawned || !zm.IsServer) return;
            string linha = zm.LinhaDaUsina();
            if (!string.IsNullOrEmpty(linha)) sb.Append(linha).Append('\n');
        }

        partial void SecaoDoF13(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            GUI.Label(new Rect(x, y, w, 20 * u), "Usina: a casa de força por dentro (210–215)", _texto);
            y += 22 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir à usina (210)", _botao)) TesteDosLugaresRpc(210, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Ir ao salão (211)", _botao)) TesteDosLugaresRpc(211, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"Estado {(n == 3 ? "Vazio" : n == 5 ? "Apagada" : "n (5 ou 3)")} (212)", _botao)) TesteDosLugaresRpc(212, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Galão: 6 min (213)", _botao)) TesteDosLugaresRpc(213, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Zumbis da usina (214)", _botao)) TesteDosLugaresRpc(214, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Limpar a usina (215)", _botao)) TesteDosLugaresRpc(215, 0);
            y += 34 * u;
        }
    }
}
