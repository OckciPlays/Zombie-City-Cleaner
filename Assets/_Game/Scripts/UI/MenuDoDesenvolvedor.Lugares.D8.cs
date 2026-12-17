using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D8) A parte do D8 na aba "Lugares" do F1 (a seção 19 do projeto): a linha da serraria
    /// e as ações 130 (ir ao portão da cidadela da serraria, na frente do pátio), 131 (dentro do galpão da serra), 132 (a época
    /// só nas peças da serraria: n = 1 o antes, 2 o depois, outro a de verdade; nesta máquina, para as fotos) e 133 (a
    /// conferência dos lotes e das peças: o log "[Serraria] …"). Os teleportes valem para o jogador do anfitrião.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void LinhasDoD8(StringBuilder sb)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null || LugaresNaCena.LugarDaSerraria(chao) == null) return;
            var (montadas, total) = LugaresNaCena.PecasDaSerrariaNaCena();
            int f = LugaresNaCena.EpocaForcadaDaSerraria;
            string epoca = f == 1 ? "forçada no antes" : f == 2 ? "forçada no depois" : LakewoodNaCena.NoAntes ? "a de verdade (antes)" : "a de verdade (depois)";
            sb.Append($"Serraria: peças {montadas}/{total} na cena; a época {epoca}\n");
        }

        partial void SecaoDoD8(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir à serraria (130)", _botao)) TesteDosLugaresRpc(130, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "O galpão (131)", _botao)) TesteDosLugaresRpc(131, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Serraria: antes", _botao)) TesteDosLugaresRpc(132, 1);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Serraria: depois", _botao)) TesteDosLugaresRpc(132, 2);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Serraria: a de verdade", _botao)) TesteDosLugaresRpc(132, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Conferir os lotes (133)", _botao)) TesteDosLugaresRpc(133, 0);
            y += 34 * u;
        }

        partial void AcaoDoD8(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            string meu;
            switch (acao)
            {
                case 130: meu = IrASerrariaDoD8(chao, false); break;
                case 131: meu = IrASerrariaDoD8(chao, true); break;
                case 132:
                {
                    LugaresNaCena.ForcarAEpocaDaSerraria(n);
                    int f = LugaresNaCena.EpocaForcadaDaSerraria;
                    meu = f == 1 ? "As peças da serraria no antes (forçado; o material continua o da época de verdade)."
                        : f == 2 ? "As peças da serraria no depois (forçado)."
                        : "As peças da serraria na época de verdade.";
                    Debug.Log($"[Serraria] A época das peças: {(f == 1 ? "o antes (forçado)" : f == 2 ? "o depois (forçado)" : "a de verdade")}.");
                    break;
                }
                case 133:
                    meu = chao != null ? LugaresNaCena.ConferirASerraria(chao) : "Sem o Lakewood nesta cena.";
                    break;
                default: return;
            }
            aviso = string.IsNullOrEmpty(aviso) ? meu : $"{aviso}; {meu}";
        }

        // a 130: 8 m fora do meio da frente do pátio (o portão da cidadela), olhando para dentro; a 131: o meio do corpo do
        // galpão da serra, olhando para a porta (a frente, para o pátio)
        string IrASerrariaDoD8(ChaoDeLakewood chao, bool galpao)
        {
            var l = LugaresNaCena.LugarDaSerraria(chao);
            if (l == null) return "Sem o lugar \"Serraria\" no registro.";
            if (!LugaresNaCena.QuadroDaSerraria(chao, l, out _, out _, out _, out _, out var patio, out var galpaoDaSerra))
                return "A serraria sem o pátio ou sem o galpão da serra.";
            string aviso = null;
            if (!galpao)
            {
                var ponto = patio.MeioDaFrente + patio.Frente * 8f;
                if (!IrNoMapaDosLugares(ponto, patio.meio, ref aviso)) return aviso;
                return $"Na frente do portão da serraria, em ({ponto.x:0}; {ponto.y:0}) do mapa.";
            }
            int i = chao.TodosOsLotes.IndexOf(galpaoDaSerra);
            var noChao = i >= 0 && i < chao.Lotes.Count ? chao.Lotes[i] : null;
            var c = noChao != null && noChao.Plano != null ? noChao.Plano.Pegada.center
                  : noChao != null ? noChao.Construcao.center : Vector2.zero;
            var dentro = galpaoDaSerra.NoMapa(c.x, c.y);
            if (!IrNoMapaDosLugares(dentro, galpaoDaSerra.MeioDaFrente, ref aviso)) return aviso;
            return $"Dentro do galpão da serra (o lote {i}{(noChao != null && noChao.Plano == null ? ", sem a obra" : "")}), em ({dentro.x:0}; {dentro.y:0}) do mapa.";
        }
    }
}
