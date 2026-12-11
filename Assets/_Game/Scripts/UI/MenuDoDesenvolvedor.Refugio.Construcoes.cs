using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A seção "CONSTRUÇÕES" da aba Refúgio do F1 (10/12/2026, a etapa 7 da Parte B do Docs/32: ConstrucoesNoMundo.Refugio.cs):
    /// o resumo do refúgio (o nível, as vagas, as camas de morador, os depósitos e o gerador) e as ações 20 a 27: o núcleo num
    /// nível escolhido, os kits, o material das receitas, o gerador com 10 L, a horta pronta, o depósito cheio, ir ao refúgio
    /// e as ataduras da enfermaria. Os pedidos vão ao anfitrião pelo TesteDoRefugioRpc (o "Ir ao refúgio" roda aqui mesmo:
    /// a lista das construções já chega a todos pela rede).
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        int _nivelDoNucleoDeTeste = 1;
        string _resumoDasConstrucoes;
        float _resumoDasConstrucoesEm = -1f;
        readonly GUIContent _conteudoDasConstrucoes = new GUIContent();
        static readonly List<Construcao> _construcoesDoTeste = new List<Construcao>();
        static readonly List<int> _depositosDoTeste = new List<int>();

        partial void SecaoDasConstrucoes(float u, float x, float w, ref float y)
        {
            GUI.Label(new Rect(x, y, w, 22 * u), "CONSTRUÇÕES", _titulo);
            y += 26 * u;
            // o resumo, refeito no máximo a cada meio segundo (o OnGUI roda várias vezes por quadro)
            if (_resumoDasConstrucoes == null || Time.unscaledTime - _resumoDasConstrucoesEm > 0.5f)
            {
                _resumoDasConstrucoes = ResumoDasConstrucoes();
                _resumoDasConstrucoesEm = Time.unscaledTime;
            }
            _conteudoDasConstrucoes.text = _resumoDasConstrucoes;
            float alto = Mathf.Max(40 * u, _texto.CalcHeight(_conteudoDasConstrucoes, w));
            GUI.Label(new Rect(x, y, w, alto), _conteudoDasConstrucoes, _texto);
            y += alto + 4 * u;

            float meio = (w - 6 * u) / 2f, seta = 28 * u;
            // 20: o núcleo no nível escolhido (< e > mudam o nível)
            if (GUI.Button(new Rect(x, y, seta, 26 * u), "<", _botao)) _nivelDoNucleoDeTeste = Mathf.Max(1, _nivelDoNucleoDeTeste - 1);
            string nucleo = $"Núcleo nível {_nivelDoNucleoDeTeste} aqui";
            float larguraDoNucleo = w - 2 * seta - 12 * u;
            if (GUI.Button(new Rect(x + seta + 6 * u, y, larguraDoNucleo, 26 * u), nucleo, BotaoQueCabe(nucleo, larguraDoNucleo)))
                TesteDoRefugioRpc(20, _nivelDoNucleoDeTeste);
            if (GUI.Button(new Rect(x + w - seta, y, seta, 26 * u), ">", _botao))
                _nivelDoNucleoDeTeste = Mathf.Min(ConstrucoesNoMundo.NivelMaximoDoNucleo, _nivelDoNucleoDeTeste + 1);
            y += 30 * u;
            BotoesDasConstrucoes(u, x, meio, y, "Kits do refúgio", 21, "Material das receitas", 22);
            y += 30 * u;
            BotoesDasConstrucoes(u, x, meio, y, "Gerador com 10 L", 23, "Horta pronta", 24);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Encher o depósito", BotaoQueCabe("Encher o depósito", meio))) TesteDoRefugioRpc(25, 0);
            if (GUI.Button(new Rect(x + meio + 6 * u, y, meio, 26 * u), "Ir ao refúgio", BotaoQueCabe("Ir ao refúgio", meio))) IrAoRefugio();
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Atadura", _botao)) TesteDoRefugioRpc(27, 3);
            y += 34 * u;
        }

        void BotoesDasConstrucoes(float u, float x, float meio, float y, string a, byte acaoA, string b, byte acaoB)
        {
            if (GUI.Button(new Rect(x, y, meio, 26 * u), a, BotaoQueCabe(a, meio))) TesteDoRefugioRpc(acaoA, 0);
            if (GUI.Button(new Rect(x + meio + 6 * u, y, meio, 26 * u), b, BotaoQueCabe(b, meio))) TesteDoRefugioRpc(acaoB, 0);
        }

        // o resumo (em qualquer máquina: a lista das construções chega a todos)
        static string ResumoDasConstrucoes()
        {
            if (ConstrucoesNoMundo.Instancia == null || !ConstrucoesNoMundo.Instancia.IsSpawned) return "Sem o mundo das construções.";
            int nivel = ConstrucoesNoMundo.NivelDoRefugio();
            if (nivel == 0) return "Sem núcleo da base: o refúgio não existe ainda.";
            var s = new System.Text.StringBuilder();
            s.Append($"Refúgio no nível {nivel}: {ConstrucoesNoMundo.VagasDoRefugio()} vagas");
            var lotacao = Sobreviventes.GanchosDoRefugio.Lotacao;
            if (lotacao != null)
            {
                var (moradores, limite) = lotacao();
                s.Append($" ({moradores} de {limite} moradores)");
            }
            ConstrucoesNoMundo.CamasDosMoradores(_construcoesDoTeste);
            s.Append($"\nCamas de morador: {_construcoesDoTeste.Count}");
            ConstrucoesNoMundo.DepositosDoRefugio(_depositosDoTeste);
            var estantes = World.EstantesDoBunker.Instancia;
            int itens = 0;
            if (estantes != null && estantes.IsSpawned)
                foreach (int e in _depositosDoTeste) itens += estantes.Quantos(e);
            s.Append($"\nDepósitos: {_depositosDoTeste.Count} ({itens} itens)");
            ConstrucoesNoMundo.DoRefugio(Item.Gerador, _construcoesDoTeste);
            if (_construcoesDoTeste.Count == 0) s.Append("\nGerador: nenhum");
            else
            {
                var g = _construcoesDoTeste[0];
                string litros = g.largura.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');
                bool ligado = (g.extra & ConstrucoesNoMundo.BitLigado) != 0;
                s.Append($"\nGerador: {litros}/20 L, {(ligado ? "ligado" : "desligado")}{(ConstrucoesNoMundo.GeradorLigado() && Sobreviventes.RegrasDaParteB.Escuro ? " (luz acesa)" : "")}");
            }
            return s.ToString();
        }

        // 26: ir a 6 m do núcleo do refúgio, de frente para ele (aqui mesmo, no dono: o teleporte só vale nele)
        void IrAoRefugio()
        {
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n))
            {
                Avisar("Sem núcleo da base: monte um primeiro (Núcleo nível N aqui)");
                return;
            }
            var frente = Quaternion.Euler(0f, n.giro, 0f) * Vector3.forward;
            var ponto = n.pos + frente * 6f;
            if (Physics.Raycast(ponto + Vector3.up * 5f, Vector3.down, out var chao, 20f, ~0, QueryTriggerInteraction.Ignore)) ponto = chao.point;
            float yaw = Quaternion.LookRotation(-frente).eulerAngles.y;
            var movimento = GetComponent<MovimentoPrimeiraPessoa>();
            if (movimento == null)
            {
                Avisar("Sem o movimento do jogador");
                return;
            }
            movimento.Teleportar(ponto + Vector3.up * 0.05f, yaw);
            Avisar($"No refúgio (núcleo nível {ConstrucoesNoMundo.NivelDoNucleo(n)})");
            Debug.Log($"[F1 Refúgio] ação 26: ir ao refúgio ({ponto}).");
        }

        // no anfitrião (do TesteDoRefugioRpc): as ações 20 a 39 das construções
        partial void TesteDasConstrucoes(byte acao, int n, ulong quem, ref string aviso)
        {
            var mundo = ConstrucoesNoMundo.Instancia;
            var inv = GetComponent<InventarioJogador>();
            if (mundo == null || !mundo.IsSpawned) { aviso = "Sem o mundo das construções"; return; }
            switch (acao)
            {
                case 20:
                {
                    var rede = GetComponent<JogadorRede>();
                    ulong dono = rede != null && rede.Chave.Value != 0 ? rede.Chave.Value : quem;
                    var frente = transform.forward;
                    frente.y = 0f;
                    if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward;
                    frente.Normalize();
                    float giro = Quaternion.LookRotation(-frente).eulerAngles.y;
                    aviso = mundo.TesteDoNucleo(transform.position + frente * 4f, giro, n, dono);
                    break;
                }
                case 21:
                    if (inv == null) { aviso = "Sem a mochila"; return; }
                    for (var k = Item.Gerador; k <= Item.BancadaDeConserto; k++) inv.EntregarItem(k, 1);
                    inv.EntregarItem(Item.Cama, 3);
                    aviso = "Os 6 kits do refúgio e 3 camas (o que não coube caiu aos pés)";
                    break;
                case 22:
                {
                    if (inv == null) { aviso = "Sem a mochila"; return; }
                    var soma = new Dictionary<Item, int>();
                    foreach (var r in Receitas.Todas)
                    {
                        if (r == null || !Itens.EhDoRefugio(r.resultado) || r.gasta == null) continue;
                        foreach (var p in r.gasta) soma[p.item] = (soma.TryGetValue(p.item, out int ja) ? ja : 0) + p.qtd;
                    }
                    foreach (var kv in soma) inv.EntregarItem(kv.Key, kv.Value);
                    inv.EntregarItem(Item.MesaDeFerramentas, 1);
                    aviso = $"O material das 6 receitas do refúgio ({soma.Count} itens diferentes) e a mesa de oficina";
                    break;
                }
                case 23:
                {
                    int g = mundo.TesteDoGerador();
                    aviso = g == 0 ? "Nenhum gerador na área do refúgio" : $"{g} gerador(es) com 10 L, ligado(s)";
                    break;
                }
                case 24:
                {
                    int h = mundo.TesteDaHorta();
                    aviso = h == 0 ? "Nenhuma horta na área do refúgio" : $"{h} horta(s) pronta(s) para colher";
                    break;
                }
                case 25:
                {
                    var estantes = World.EstantesDoBunker.Instancia;
                    var depositos = new List<int>();
                    ConstrucoesNoMundo.DepositosDoRefugio(depositos);
                    if (estantes == null || !estantes.IsSpawned) { aviso = "Sem as estantes do mundo"; return; }
                    if (depositos.Count == 0) { aviso = "Nenhum depósito na área do refúgio"; return; }
                    bool tudo = estantes.GuardarNasEstantes(depositos, Item.Sopa, 6, 0, 0)
                                & estantes.GuardarNasEstantes(depositos, Item.Feijao, 6, 0, 0)
                                & estantes.GuardarNasEstantes(depositos, Item.Milho, 6, 0, 0);
                    aviso = tudo ? "6 sopas, 6 feijões e 6 milhos no depósito" : "O depósito encheu: nem tudo coube";
                    break;
                }
                case 26:
                    // (o botão roda no cliente, sem Rpc; pelo Rpc, como no harness do anfitrião, só vale para o jogador do
                    // anfitrião, que é o dono aqui: o teleporte só vale no dono)
                    if (IsOwner) IrAoRefugio();
                    else aviso = "Use o botão \"Ir ao refúgio\": o teleporte roda em quem clica";
                    break;
                case 27:
                    if (inv == null) { aviso = "Sem a mochila"; return; }
                    inv.EntregarItem(Item.Atadura, Mathf.Clamp(n, 1, 20));
                    aviso = $"{Itens.ComNumero(Item.Atadura, Mathf.Clamp(n, 1, 20))} na mochila";
                    break;
                default:
                    aviso = $"Ação {acao} desconhecida";
                    break;
            }
        }
    }
}
