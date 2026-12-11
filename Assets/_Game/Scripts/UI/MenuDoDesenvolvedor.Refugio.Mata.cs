using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A seção MATA da aba "Refúgio" do F1 (10/12/2026, a Parte B do Docs/32: a etapa 5): o resumo dos acampamentos da mata
    /// (quantos, o mais perto, o estado e o pedido) e os botões de teste. As ações 0–9 (o TesteDoRefugioRpc do M0): os
    /// teleportes são feitos aqui mesmo, no dono (a lista chega a todos pela rede), e o pedido só leva o log ao anfitrião; a
    /// fumaça é desta máquina; o resto muda o mundo, no anfitrião.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        int _proximaMata;

        partial void SecaoDaMata(float u, float x, float w, ref float y)
        {
            GUI.Label(new Rect(x, y, w, 22 * u), "MATA", _titulo);
            y += 22 * u;
            var m = AcampamentosDaMata.Instancia;
            int perto = -1;
            float distancia = 0f;
            if (m != null) perto = m.MaisPerto(transform.position, out distancia);
            string resumo;
            if (m == null || m.Quantos == 0) resumo = "Nenhum acampamento da mata (ainda não sorteados, ou desligado).";
            else
            {
                var d = m.Dados(perto);
                resumo = $"{m.Quantos} acampamentos. O mais perto: o {perto}, {AcampamentosDaMata.NomeDoTipo((TipoDaMata)d.tipo)} de {d.pessoas}, " +
                         $"a {distancia:0} m, {AcampamentosDaMata.NomeDoEstado((EstadoDaMata)d.estado)}; pedido {AcampamentosDaMata.TextoDoPedido(d)}" +
                         $"{(d.descoberto != 0 ? "" : " (não descoberto)")}.";
            }
            GUI.Label(new Rect(x, y, w, 52 * u), resumo, _texto);
            y += 56 * u;
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            bool tem = m != null && m.Quantos > 0;
            GUI.enabled = tem;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir ao mais perto", _botao) && tem) IrAoAcampamento(m, perto, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), $"Ir ao próximo ({(tem ? _proximaMata % m.Quantos : 0)})", _botao) && tem)
            {
                int n = _proximaMata % m.Quantos;
                _proximaMata = n + 1;
                IrAoAcampamento(m, n, 1);
            }
            y += 30 * u;
            GUI.enabled = true;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Sortear de novo", _botao)) TesteDoRefugioRpc(2, 0);
            GUI.enabled = tem;
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Dar o pedido", _botao)) TesteDoRefugioRpc(3, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Pedido cumprido", _botao)) TesteDoRefugioRpc(4, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Hostil / amigo", _botao)) TesteDoRefugioRpc(5, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Pedido: limpar", _botao)) TesteDoRefugioRpc(6, 0);
            GUI.enabled = true;
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Noite / dia nas poses", _botao)) TesteDoRefugioRpc(7, 0);
            y += 30 * u;
            GUI.enabled = tem;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Acampamento aqui", _botao)) TesteDoRefugioRpc(8, 0);
            GUI.enabled = true;
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), FumacaDaMata.MostrarTodas ? "Fumaça: normal" : "Mostrar a fumaça", _botao))
            {
                FumacaDaMata.MostrarTodas = !FumacaDaMata.MostrarTodas;
                Avisar(FumacaDaMata.MostrarTodas ? "A fumaça de todos os acampamentos, sem a distância mínima." : "A fumaça como no jogo.");
                TesteDoRefugioRpc(9, FumacaDaMata.MostrarTodas ? 1 : 0);
            }
            y += 40 * u;
        }

        // o teleporte (no dono): a 30 m do centro, na frente do acampamento (o lado do vigia), de frente para a fogueira
        void IrAoAcampamento(AcampamentosDaMata m, int a, byte acao)
        {
            if (m == null || a < 0 || a >= m.Quantos) return;
            var d = m.Dados(a);
            var dir = Quaternion.Euler(0f, d.giro, 0f) * Vector3.forward;
            var ponto = d.centro + dir * 30f;
            var chao = World.LakewoodNaCena.Instancia != null ? World.LakewoodNaCena.Instancia.ChaoNoMundo : null;
            ponto.y = (chao != null ? chao.Altura(ponto.x, ponto.z) : d.centro.y) + 0.2f;
            var movimento = GetComponent<MovimentoPrimeiraPessoa>();
            if (movimento == null) return;
            movimento.Teleportar(ponto, d.giro + 180f);
            Avisar($"A 30 m do acampamento {a} ({AcampamentosDaMata.NomeDoTipo((TipoDaMata)d.tipo)}).");
            TesteDoRefugioRpc(acao, a);
        }

        // no anfitrião (do TesteDoRefugioRpc): as ações 0–19 da mata
        partial void TesteDaMata(byte acao, int n, ulong quem, ref string aviso)
        {
            var m = AcampamentosDaMata.Instancia;
            if (m == null)
            {
                aviso = "Sem os acampamentos da mata neste mundo.";
                return;
            }
            if (acao == 2)
            {
                if (!RegrasDaParteB.Ligada)
                {
                    aviso = "Agora não dá (desligado: o Dia 0, a fuga ou fora do Lakewood).";
                    return;
                }
                m.SortearDeNovo();
                aviso = "Os acampamentos da mata vão ser sorteados de novo.";
                return;
            }
            if (acao == 7)
            {
                aviso = m.TrocarANoiteDasPoses() ? "As poses da noite (dormindo, sentados), mesmo de dia." : "As poses seguem o relógio.";
                return;
            }
            if (acao == 9)
            {
                aviso = null;   // (a fumaça é de cada máquina: o aviso já saiu lá)
                Debug.Log($"[Mata] F1: a fumaça {(n != 0 ? "de todos os acampamentos" : "como no jogo")} na máquina {quem}.");
                return;
            }
            if (m.Quantos == 0)
            {
                aviso = "Nenhum acampamento da mata.";
                return;
            }
            int a = acao <= 1 ? n : m.MaisPerto(transform.position, out _);   // (0 e 1: o índice vem do botão, calculado no dono)
            if (a < 0 || a >= m.Quantos)
            {
                aviso = "Esse acampamento não existe.";
                return;
            }
            var d = m.Dados(a);
            string nome = $"Acampamento {a} ({AcampamentosDaMata.NomeDoTipo((TipoDaMata)d.tipo)})";
            switch (acao)
            {
                case 0:
                case 1:
                    aviso = $"{nome}: {AcampamentosDaMata.NomeDoEstado((EstadoDaMata)d.estado)}, pedido {AcampamentosDaMata.TextoDoPedido(d)}.";
                    break;
                case 3:
                {
                    var inv = GetComponent<InventarioJogador>();
                    if (d.pedido == (byte)TipoDePedido.Limpar || d.item == Item.Nada) aviso = $"{nome}: o pedido é limpar os zumbis (nada para dar).";
                    else if (inv == null) aviso = "Sem a mochila.";
                    else
                    {
                        inv.EntregarItem(d.item, Mathf.Max(1, (int)d.quantos));
                        aviso = $"{nome}: {Itens.ComNumero(d.item, d.quantos)} na sua mochila.";
                    }
                    break;
                }
                case 4:
                    m.Definir(a, EstadoDaMata.Amigos);
                    aviso = $"{nome}: amigos.";
                    break;
                case 5:
                {
                    bool hostil = d.estado == (byte)EstadoDaMata.Hostis;
                    m.Definir(a, hostil ? EstadoDaMata.Pedindo : EstadoDaMata.Hostis);
                    aviso = $"{nome}: {(hostil ? "pedindo" : "hostis")}.";
                    break;
                }
                case 6:
                    m.PedirLimparParaTeste(a, 10);
                    aviso = $"{nome}: o pedido agora é limpar (10 zumbis).";
                    break;
                case 8:
                {
                    var frente = transform.forward;
                    frente.y = 0f;
                    if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
                    string resposta = m.MudarDeLugarParaTeste(a, transform.position + frente.normalized * 30f);
                    aviso = $"{nome}: {resposta}";
                    break;
                }
                default:
                    aviso = $"Ação {acao} da mata não existe.";
                    break;
            }
        }
    }
}
