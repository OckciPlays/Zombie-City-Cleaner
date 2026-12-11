using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A aba "Refúgio" do F1 (10/12/2026, a Parte B do Docs/32: os acampamentos da mata, as construções do refúgio, o convite
    /// e os recrutados). O esqueleto é do M0: o painel, o relógio (pular horas e dias sem esperar 24 min reais por dia) e o
    /// Rpc único das ações; cada módulo põe a sua seção e os seus testes pelos métodos parciais, nos seus arquivos
    /// (MenuDoDesenvolvedor.Refugio.Mata.cs, .Construcoes.cs, .Recrutamento.cs e .Recrutados.cs). As ações: 0–19 a mata,
    /// 20–39 as construções, 40–59 o recrutamento, 60–79 os recrutados, 80–89 o relógio. Os pedidos vão para o anfitrião.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        bool _abaDoRefugio;
        float _alturaDoRefugio = 400f;   // medida no quadro anterior (em unidades de u)

        Rect PainelDoRefugio(float u, Rect aoLado)
        {
            float x0 = aoLado.xMax + 8 * u, largura = 250 * u, x = x0 + 12 * u, w = largura - 24 * u;
            var area = new Rect(x0, aoLado.y, largura, _alturaDoRefugio * u);
            // o fundo e a faixa como no PainelDosSobreviventes (a faixa em laranja, a cor do anel da área do núcleo)
            var antes = GUI.color;
            GUI.color = new Color(0.08f, 0.08f, 0.075f, 0.92f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = new Color(0.9f, 0.55f, 0.18f, 0.9f);
            GUI.DrawTexture(new Rect(area.x, area.y, area.width, 2 * u), Texture2D.whiteTexture);
            GUI.color = antes;

            float y = area.y + 8 * u;
            GUI.Label(new Rect(x, y, w, 22 * u), "REFÚGIO (PARTE B)", _titulo);
            y += 28 * u;
            if (!Sobreviventes.RegrasDaParteB.Ligada)
            {
                GUI.Label(new Rect(x, y, w, 40 * u), "Desligado: só no Lakewood, fora do Dia 0 e da fuga.", _texto);
                y += 44 * u;
            }
            SecaoDoRelogio(u, x, w, ref y);   // M0, aqui mesmo (abaixo)
            SecaoDaMata(u, x, w, ref y);
            SecaoDasConstrucoes(u, x, w, ref y);
            SecaoDoRecrutamento(u, x, w, ref y);
            SecaoDosRecrutados(u, x, w, ref y);
            _alturaDoRefugio = Mathf.Max(60f, (y - area.y) / u + 8f);
            return area;
        }

        partial void SecaoDaMata(float u, float x, float w, ref float y);           // M5
        partial void SecaoDasConstrucoes(float u, float x, float w, ref float y);   // M7
        partial void SecaoDoRecrutamento(float u, float x, float w, ref float y);   // M6
        partial void SecaoDosRecrutados(float u, float x, float w, ref float y);    // M8

        /// <summary>0–19 a mata, 20–39 as construções, 40–59 o recrutamento, 60–79 os recrutados, 80–89 o relógio (M0).</summary>
        [Rpc(SendTo.Server)]
        void TesteDoRefugioRpc(byte acao, int n, RpcParams parametros = default)
        {
            if (!Aceita(parametros)) return;
            string aviso = null;
            var quem = parametros.Receive.SenderClientId;
            if (acao < 20) TesteDaMata(acao, n, quem, ref aviso);
            else if (acao < 40) TesteDasConstrucoes(acao, n, quem, ref aviso);
            else if (acao < 60) TesteDoRecrutamento(acao, n, quem, ref aviso);
            else if (acao < 80) TesteDosRecrutados(acao, n, quem, ref aviso);
            else TesteDoRelogio(acao, n, ref aviso);
            if (aviso != null) AvisoDoTesteRpc(aviso, RpcTarget.Single(quem, RpcTargetUse.Temp));
            Debug.Log($"[F1 Refúgio] ação {acao} ({n}): {aviso ?? "sem aviso"}");
        }

        partial void TesteDaMata(byte acao, int n, ulong quem, ref string aviso);
        partial void TesteDasConstrucoes(byte acao, int n, ulong quem, ref string aviso);
        partial void TesteDoRecrutamento(byte acao, int n, ulong quem, ref string aviso);
        partial void TesteDosRecrutados(byte acao, int n, ulong quem, ref string aviso);

        // o relógio (os testes de "amanhã", de "às 8 h" e de "5 dias depois" sem esperar 24 min reais por dia). Os tiques da
        // Parte B usam horas absolutas (Dia*24+Hora): pular o relógio dispara de uma vez o que venceu no meio
        void SecaoDoRelogio(float u, float x, float w, ref float y)
        {
            GUI.Label(new Rect(x, y, w, 20 * u), $"RELÓGIO: dia {World.CicloDoDia.Dia}, {World.CicloDoDia.Hora:00.0} h", _texto);
            y += 22 * u;
            float meio = (w - 6 * u) / 2f;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "+1 hora", _botao)) TesteDoRefugioRpc(80, 1);
            if (GUI.Button(new Rect(x + meio + 6 * u, y, meio, 26 * u), "+6 horas", _botao)) TesteDoRefugioRpc(80, 6);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Passar um dia", _botao)) TesteDoRefugioRpc(81, 1);
            if (GUI.Button(new Rect(x + meio + 6 * u, y, meio, 26 * u), "Ir para as 7 h", _botao)) TesteDoRefugioRpc(82, 7);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir para as 8 h", _botao)) TesteDoRefugioRpc(82, 8);
            if (GUI.Button(new Rect(x + meio + 6 * u, y, meio, 26 * u), "Ir para as 22 h", _botao)) TesteDoRefugioRpc(82, 22);
            y += 34 * u;
        }

        // no anfitrião (do TesteDoRefugioRpc): 80 soma n horas, 81 soma n dias, 82 vai para a hora n (de amanhã, se já passou)
        void TesteDoRelogio(byte acao, int n, ref string aviso)
        {
            var c = World.CicloDoDia.Instancia;
            if (c == null) { aviso = "Sem o relógio do mundo"; return; }
            float h = World.CicloDoDia.Hora;
            int d = World.CicloDoDia.Dia;
            if (acao == 80) { h += Mathf.Clamp(n, 0, 240); while (h >= 24f) { h -= 24f; d++; } }
            else if (acao == 81) d += Mathf.Clamp(n, 0, 60);
            else if (acao == 82) { n = Mathf.Clamp(n, 0, 23); if (h >= n) d++; h = n; }
            else { aviso = $"Ação {acao} desconhecida"; return; }
            c.Definir(h, d);
            aviso = $"Agora: dia {d}, {h:00.0} h";
        }
    }
}
