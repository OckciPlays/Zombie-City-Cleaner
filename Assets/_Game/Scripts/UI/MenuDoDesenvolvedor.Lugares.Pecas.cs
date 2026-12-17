using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 1: o C2c) A parte do C2c na aba "Lugares" do F1: a linha das peças, do montador e das
    /// silhuetas; as ações 10 (o lugar de teste a 30 m à frente: as 3 peças e o farol; o C2a põe os presos e a zona segura no
    /// mesmo quadro), 11 (apaga o lugar de teste), 12 (vai a n m dele, olhando para ele), 20 (o farol dele liga/desliga) e 21
    /// (as caixas dos lugares e os pátios em linhas no chão, no anfitrião).
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void LinhasDosLugaresPecas(StringBuilder sb)
        {
            var ln = LugaresNaCena.Instancia;
            if (ln == null)
            {
                sb.Append("Peças montadas: — (sem os lugares na cena)\n");
                return;
            }
            var teste = LugaresNaCena.Teste;
            sb.Append($"Peças montadas: {ln.PecasMontadas}; montador {ln.UltimoMs:0.00} ms (máx {ln.MaiorMs:0.00}); silhuetas {ln.SilhuetasDesenhadas} (feitas {ln.SilhuetasFeitas})");
            if (teste != null && teste.Ativo)
                sb.Append($"; teste: unidade {teste.Unidade}, farol {(ln.Farol != null && ln.Farol.Querido(teste.Indice) ? "aceso" : "apagado")}");
            sb.Append('\n');
        }

        partial void SecaoDosLugaresPecas(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            int unidade = UnidadeDoTeste(n);
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"Lugar de teste ({unidade})", _botao)) TesteDosLugaresRpc(10, unidade);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Apagar o teste", _botao)) TesteDosLugaresRpc(11, 0);
            y += 30 * u;
            int dist = n > 0 ? n : 400;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"Ir a {dist} m do teste", _botao)) TesteDosLugaresRpc(12, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Farol do teste", _botao)) TesteDosLugaresRpc(20, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Linhas dos lugares", _botao)) TesteDosLugaresRpc(21, 0);
            y += 34 * u;
        }

        // a unidade do lugar de teste (1010–1013; fora disso, 1010)
        static int UnidadeDoTeste(int n) => n >= 1010 && n <= 1013 ? n : 1010;

        partial void AcaoDosLugaresPecas(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            string meu = null;
            switch (acao)
            {
                case 10: meu = PorOLugarDeTeste(UnidadeDoTeste(n), quem); break;
                case 11: meu = ApagarOLugarDeTeste(); break;
                case 12: meu = IrAoLugarDeTeste(n > 0 ? n : 400); break;
                case 20: meu = FarolDoTeste(); break;
                case 21: meu = LinhasDosLugares(); break;
                default: return;
            }
            // (as ações 10 e 11 são do C2a também: os avisos vão juntos)
            aviso = string.IsNullOrEmpty(aviso) ? meu : $"{aviso}; {meu}";
        }

        // a ação 10
        static string PorOLugarDeTeste(int unidade, JogadorRede quem)
        {
            if (quem == null) return "Sem o jogador que pediu.";
            if (LugaresNaCena.Instancia == null) return "Sem os lugares na cena (o Lakewood).";
            var l = LugaresNaCena.PorOTeste(quem.transform.position, quem.transform.forward, unidade);
            if (l == null) return "Sem o lugar de teste no registro.";
            return $"o lugar de teste a {LugaresNaCena.DistanciaDoTeste:0} m à frente, em ({l.Centro.x:0}; {l.Centro.y:0}) do mapa, unidade {l.Unidade}: a guarita, o muro, a torre e o farol";
        }

        // a ação 11
        static string ApagarOLugarDeTeste()
        {
            var l = LugaresNaCena.Teste;
            if (l == null) return "Sem o lugar de teste no registro.";
            if (!l.Ativo) return "O lugar de teste já estava apagado.";
            LugaresNaCena.TirarOTeste();
            return "o lugar de teste apagado (as peças saíram, o farol apagou)";
        }

        // a ação 12: a n m do centro, na frente dele (do lado de quem o pôs), olhando para ele
        string IrAoLugarDeTeste(int dist)
        {
            var l = LugaresNaCena.Teste;
            if (l == null || !l.Ativo) return "O lugar de teste está apagado (a ação 10 o põe).";
            var ponto = l.Centro - l.EixoV * dist;
            string aviso = null;
            if (!IrNoMapaDosLugares(ponto, l.Centro, ref aviso)) return aviso;
            return $"a {dist} m do lugar de teste, olhando para ele";
        }

        // a ação 20
        static string FarolDoTeste()
        {
            var ln = LugaresNaCena.Instancia;
            var l = LugaresNaCena.Teste;
            if (ln == null || ln.Farol == null || l == null || !l.Ativo) return "O lugar de teste está apagado (a ação 10 o põe).";
            if (ln.Farol.Querido(l.Indice))
            {
                ln.Farol.Largar(l.Indice);
                return "o farol do lugar de teste apagou";
            }
            ln.Farol.Querer(l, LugaresNaCena.NoTeste(LugaresNaCena.GuaritaNoTeste) + Vector3.up * (LugaresNaCena.AlturaDaGuarita + 0.3f));
            return "o farol do lugar de teste acendeu (fumaça de dia, brilho à noite)";
        }

        // a ação 21
        static string LinhasDosLugares()
        {
            var ln = LugaresNaCena.Instancia;
            if (ln == null) return "Sem os lugares na cena (o Lakewood).";
            int n = ln.TrocarAsLinhas();
            return ln.LinhasAVista ? $"{n} linhas no chão (as caixas em amarelo, os milharais em verde, os pátios em azul; só no anfitrião)" : "as linhas dos lugares saíram";
        }
    }
}
