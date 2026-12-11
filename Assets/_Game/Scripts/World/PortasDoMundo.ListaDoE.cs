using System.Collections.Generic;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;
using A = ZombieCityCleaner.Player.ArmadilhasDoJogador;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// As portas e janelas das casas na lista do E (04/12/2026, a etapa 2 do Docs/28): em vez de uma linha só com tudo
    /// ("[E] Abrir a porta · [segure E] Barricar com as tábuas"), uma opção por ação, e a roda escolhe:
    /// - a principal: "Abrir a porta", "Fechar a porta", "Destrancar e abrir a porta" (por dentro), "Segure E - Arrombar com a
    ///   gazua (sem barulho)" (a trancada sabida, com a ferramenta) ou o porquê de não abrir (a trancada sem ferramenta, a
    ///   barricada do outro lado);
    /// - "Segure E - Barricar com as tábuas" (com as tábuas e o nó), embaixo.
    /// Nada muda na rede: cada opção chama os pedidos de antes (abrir, arrombar, pregar).
    /// </summary>
    public partial class PortasDoMundo
    {
        /// <summary>Os ids das opções das portas e janelas.</summary>
        internal const int OpcaoAbrir = 0, OpcaoArrombar = 1, OpcaoPregar = 2;

        /// <summary>As opções de um vão (a porta ou a janela 'vao', da chave), do jeito de quem pede.</summary>
        internal void OpcoesDoVao(Interagivel vao, ulong chave, bool janela, bool aberta, bool trancada, bool porDentro,
                                  float arrombar, ArmaJogador quem, List<OpcaoDoE> lista)
        {
            string o = janela ? "a janela" : "a porta";
            // a barricada de tábuas: não abre, dos dois lados (o toque treme a folha, como antes)
            string barricada = DicaDaBarricada(chave, quem, janela);
            if (barricada != null)
            {
                lista.Add(new OpcaoDoE { texto = barricada, pronto = true, dono = vao, id = OpcaoAbrir });
                return;
            }
            if (aberta) lista.Add(new OpcaoDoE { texto = "Fechar " + o, dono = vao, id = OpcaoAbrir });
            else if (trancada && porDentro) lista.Add(new OpcaoDoE { texto = "Destrancar e abrir " + o, dono = vao, id = OpcaoAbrir });
            else if (trancada && SabidaTrancada(chave))
            {
                if (arrombar > 0f)
                    lista.Add(new OpcaoDoE { texto = OpcaoDeArrombar(FerramentaDe(quem.Inventario)), segurar = arrombar, dono = vao, id = OpcaoArrombar });
                else
                    // sem a ferramenta: o porquê (o toque treme a folha, como antes)
                    lista.Add(new OpcaoDoE { texto = "Trancada: uma gazua ou um pé de cabra arromba", pronto = true, dono = vao, id = OpcaoAbrir });
            }
            // (a trancada que ainda não se sabe: "Abrir", e ela treme; daí em diante, é sabida)
            else lista.Add(new OpcaoDoE { texto = "Abrir " + o, dono = vao, id = OpcaoAbrir });
            if (arrombar <= 0f && PodePregar(chave, quem))
                lista.Add(new OpcaoDoE { texto = "Barricar com as tábuas", segurar = A.SegundosDePregar, dono = vao, id = OpcaoPregar });
        }

        // o texto da opção de arrombar, pela ferramenta que se tem
        static string OpcaoDeArrombar(Item ferramenta) => ferramenta switch
        {
            Item.Gazua => "Arrombar com a gazua (sem barulho)",
            Item.PeDeCabra => "Arrombar com o pé de cabra (faz barulho)",
            Grampo => "Abrir com um grampo (o Chaveiro, sem barulho)",
            _ => "Arrombar",
        };

        /// <summary>O jogador local segurou o E o tempo de pregar a barricada de tábuas no vão da chave.</summary>
        internal void PedirPregar(ulong chave)
        {
            if (IsSpawned) PregarRpc(chave);
        }
    }
}
