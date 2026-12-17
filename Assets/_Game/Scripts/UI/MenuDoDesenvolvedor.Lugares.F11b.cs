using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A aba "Lugares" do F1, o F11b (12/12/2026, a Parte C, lote 3: a gente das casas e a conquista; a tabela da seção 19 do
    /// projeto): 192 os moradores (cada casa no log e o teto), 193 a hora n (o atalho da 80), 194 matar a casa n (0 a 7: a Casa n+1), 195
    /// matar os 8 guardas do lote 2, 197 conquistar (os guardas e um de cada casa; a regra decide) e 198 desconquistar (só o
    /// teste: volta a Hostil e loga "TESTE"). Tudo no anfitrião (o TesteDosLugaresRpc).
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoF11b(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            var m = MoradoresDaPedreira.Instancia;
            var p = PedreiraDoMundo.Instancia;
            switch (acao)
            {
                case 192:
                    aviso = m != null ? m.Relatorio() : "Sem o gerente dos moradores (a partida começou?).";
                    break;
                case 193:
                {
                    var c = CicloDoDia.Instancia;
                    if (c == null) { aviso = "Sem o relógio do mundo."; break; }
                    float h = CicloDoDia.Hora;
                    int d = CicloDoDia.Dia;
                    n = Mathf.Clamp(n, 0, 23);
                    if (h >= n) d++;
                    c.Definir(n, d);
                    m?.RefazerAsAgendas();
                    aviso = $"Agora: dia {d}, {n:00} h (a faixa {MoradoresDaPedreira.FaixaDaHora(n)} da agenda).";
                    break;
                }
                case 194:
                {
                    if (m == null) { aviso = "Sem o gerente dos moradores (a partida começou?)."; break; }
                    int h = Mathf.Clamp(n, 0, LotesDaCidadeDoCla.Casas - 1);   // (n de 0 a 7: a "Casa h+1")
                    int mortos = m.MatarNoTeste(h, false);
                    aviso = mortos > 0 ? $"{LotesDaCidadeDoCla.NomeDaCasa(h)} (n {h}): {mortos} morto(s) agora." : $"{LotesDaCidadeDoCla.NomeDaCasa(h)} (n {h}): ninguém vivo (ou a casa do chefe, ou as casas ainda não prontas).";
                    break;
                }
                case 195:
                    if (p == null) { aviso = "Sem a pedreira."; break; }
                    p.MatarOsGuardasNoTeste();
                    aviso = $"Os 8 guardas mortos (voltam no dia {p.DiaDosGuardas}).";
                    break;
                case 197:
                    aviso = p != null ? p.ConquistarNoTeste() : "Sem a pedreira.";
                    break;
                case 198:
                    aviso = p != null ? p.DesconquistarNoTeste() : "Sem a pedreira.";
                    break;
            }
        }

        partial void LinhasDoF11b(StringBuilder sb)
        {
            var m = MoradoresDaPedreira.Instancia;
            if (m != null && IsServer) sb.Append(m.Linha()).Append('\n');
        }

        partial void SecaoDoF11b(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Os moradores (192)", _botao)) TesteDosLugaresRpc(192, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Hora n (193)", _botao)) TesteDosLugaresRpc(193, NDosLugares);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Matar a casa n (194)", _botao)) TesteDosLugaresRpc(194, NDosLugares);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Matar os guardas (195)", _botao)) TesteDosLugaresRpc(195, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Conquistar (197)", _botao)) TesteDosLugaresRpc(197, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Desconquistar, teste (198)", _botao)) TesteDosLugaresRpc(198, 0);
            y += 34 * u;
        }
    }
}
