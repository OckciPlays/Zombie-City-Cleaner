using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F11a, o projeto 19) As ações 190 e 191 da aba "Lugares" do F1: ir à cidade do clã (n = 0 a
    /// praça, 1 fora do rombo do alambrado, 2 o pé da escada funda, 3 o topo da escada rasa) e os lotes da cidade no log (a altura de
    /// cada lote contra o degrau da cava, o NoCorte, a planta e a volta da semente, a obra montada, a trilha que não cruza a rua, as
    /// escadas e a escada do rombo). A linha do resumo é guardada e refeita a cada segundo.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoF11a(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            switch (acao)
            {
                case 190: aviso = IrACidadeDoCla(n); break;
                case 191: aviso = LotesDaCidadeDoClaNoLog(); break;
            }
        }

        // 190: os 4 pontos da cidade (no quadro da cava), olhando para onde se testa
        string IrACidadeDoCla(int n)
        {
            Vector2 ponto, olhar;
            string nome;
            switch (Mathf.Clamp(n, 0, 3))
            {
                case 1:
                    ponto = new Vector2(LotesDaCidadeDoCla.UDoAlambrado + 3f, LotesDaCidadeDoCla.VDaEscadaDeServico);
                    olhar = new Vector2(40f, LotesDaCidadeDoCla.VDaEscadaDeServico);
                    nome = "fora do rombo do alambrado, olhando a escada de serviço e a cidade";
                    break;
                case 2:
                    ponto = LotesDaCidadeDoCla.PeDaEscadaFunda + new Vector2(0f, 2f);
                    olhar = LotesDaCidadeDoCla.TopoDaEscadaFunda;
                    nome = "o pé da escada funda (a faixa do fosso), olhando a escada";
                    break;
                case 3:
                    ponto = LotesDaCidadeDoCla.TopoDaEscadaRasa + new Vector2(0f, -2f);
                    olhar = LotesDaCidadeDoCla.PeDaEscadaRasa;
                    nome = "o topo da escada rasa (o pátio do clã), olhando a cidade";
                    break;
                default:
                    ponto = new Vector2(40f, (LotesDaCidadeDoCla.RuaDeV + LotesDaCidadeDoCla.RuaAteV) * 0.5f);
                    olhar = new Vector2(0f, ponto.y);
                    nome = "a praça, olhando a rua";
                    break;
            }
            string aviso = null;
            return IrNoMapaDosLugares(LotesDaCidadeDoCla.NoMapa(ponto), LotesDaCidadeDoCla.NoMapa(olhar), ref aviso)
                ? $"Cidade do clã ({Mathf.Clamp(n, 0, 3)}): {nome}. As peças só com a Parte C {RegrasDaParteC.PorQue}." : aviso;
        }

        // 191: os 8 lotes, as escadas e a escada do rombo, no log; o resumo no aviso
        string LotesDaCidadeDoClaNoLog()
        {
            var lw = Lakewood;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return "Sem o Lakewood nesta cena.";
            int lotes = 0, noCorte = 0, foraDoDegrau = 0, planos = 0, naVolta = 0, semPlano = 0, montadas = 0, naRua = 0;
            var sb = new StringBuilder();
            foreach (var lote in chao.Lotes)
            {
                int h = LotesDaCidadeDoCla.CasaDe(lote.Lote);
                if (h < 0) continue;
                lotes++;
                bool temDegrau = chao.DegrauDaCidade(lote.Lote, out float degrau, out float pior);
                if (lote.NoCorte) noCorte++;
                if (!temDegrau || Mathf.Abs(lote.Altura - degrau) > 0.1f || pior > ChaoDeLakewood.FolgaDoDegrauDoLote) foraDoDegrau++;
                int volta = ObrasDeLakewood.VoltaDaCasaDoCla(lote.Lote);
                string plano;
                if (lote.Plano != null)
                {
                    planos++;
                    if (volta > 0) naVolta++;
                    var pg = lote.Plano.Pegada;
                    plano = $"{lote.Plano.Nome} {pg.width:0.0} × {pg.height:0.0}" + (volta > 0 ? $" (na volta {volta})" : "")
                            + (h == LotesDaCidadeDoCla.CasaDoChefe ? ", a casa do chefe (a frente trancada)" : "");
                }
                else
                {
                    semPlano++;
                    plano = "SEM PLANO (nenhuma volta coube)";
                }
                bool montada = lw.ObraDoLote(lote.Indice) != null;
                if (montada) montadas++;
                // a trilha da porta vai só 1 m além da frente do lote (a rua de cascalho tem 6 m)
                float alem = 0f;
                if (lote.Trilha != null)
                    foreach (var q in lote.Trilha) alem = Mathf.Max(alem, -lote.Lote.fundo * 0.5f - q.y);
                if (alem > 1.05f) naRua++;
                string linha = $"[Cidade] lote {lote.Lote.nome}: altura {lote.Altura:0.0} (degrau {(temDegrau ? degrau.ToString("0.0") : "sem a cava")}"
                               + $"{(pior > 0.01f ? $", os cantos até {pior:0.00} m" : "")}), {(lote.NoCorte ? "NoCorte" : "FORA DO CORTE")}, {plano}; "
                               + $"a trilha {alem:0.0} m além da frente{(alem > 1.05f ? " (CRUZA A RUA)" : "")}; a obra {(montada ? "montada" : "não montada")}.";
                Debug.Log(linha);
            }
            // as escadas: o chão no pé e no topo (a diferença é a altura da escada, 4 m)
            string Escada(string nome, Vector2 pe, Vector2 topo, Vector2 alem)
            {
                var a = LotesDaCidadeDoCla.NoMapa(pe);
                var b = LotesDaCidadeDoCla.NoMapa(alem);
                float hp = chao.Altura(a.x, a.y), ht = chao.Altura(b.x, b.y);
                return $"[Cidade] escada {nome}: o pé ({pe.x:0.0}; {pe.y:0.0}) a {hp:0.0} m, depois do topo ({topo.x:0.0}; {topo.y:0.0}) o chão a {ht:0.0} m: "
                       + $"{ht - hp:0.00} m (a escada tem {LotesDaCidadeDoCla.AlturaDasEscadas:0.0}).";
            }
            var funda = LotesDaCidadeDoCla.TopoDaEscadaFunda;
            var rasa = LotesDaCidadeDoCla.TopoDaEscadaRasa;
            Debug.Log(Escada("funda", LotesDaCidadeDoCla.PeDaEscadaFunda, funda, funda + new Vector2(0f, -0.5f)));
            Debug.Log(Escada("rasa", LotesDaCidadeDoCla.PeDaEscadaRasa, rasa, rasa + new Vector2(0f, -0.5f)));
            // a escada do rombo
            string rombo = "sem a pedreira";
            foreach (var l in chao.Lugares)
            {
                if (l.Tipo != TipoDoLugarC.Pedreira) continue;
                LugaresNaCena.MedirAEscadaDoRombo(l, chao, out float queda, out float piso, out float peU);
                int degraus = KitDaCidadeDoCla.DegrausPara(queda);
                rombo = $"queda {queda:0.0} m, {degraus} degraus, o pé em u {peU:0.0}";
                Debug.Log($"[Cidade] escada do rombo: {rombo} (o chão da cidade a {piso:0.0} m; {KitDaCidadeDoCla.ComprimentoDaEscada(queda):0.0} m de comprido).");
                break;
            }
            bool certo = lotes == LotesDaCidadeDoCla.Casas && noCorte == lotes && foraDoDegrau == 0 && semPlano == 0 && naRua == 0;
            return $"Cidade do clã: {lotes} lotes, {noCorte} no corte, {foraDoDegrau} fora do degrau, {planos} planos ({naVolta} na volta, {semPlano} sem), "
                   + $"{montadas} obras montadas, {naRua} trilhas na rua; o rombo: {rombo}. {(certo ? "TUDO CERTO." : "CONFIRA O LOG.")}";
        }

        // ------------------------------------------------------------------ o painel

        // a linha guardada (o painel é refeito a cada OnGUI) e os índices dos 8 lotes (achados uma vez)
        string _linhaDoF11a;
        float _linhaDoF11aEm = -10f;
        readonly List<int> _lotesDoF11a = new List<int>();

        partial void LinhasDoF11a(StringBuilder sb)
        {
            if (Time.unscaledTime - _linhaDoF11aEm >= 1f || _linhaDoF11a == null)
            {
                _linhaDoF11aEm = Time.unscaledTime;
                _linhaDoF11a = LinhaDoF11a();
            }
            if (_linhaDoF11a != null) sb.Append(_linhaDoF11a).Append('\n');
        }

        string LinhaDoF11a()
        {
            var lw = Lakewood;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return null;
            if (_lotesDoF11a.Count == 0)
                for (int i = 0; i < chao.Lotes.Count; i++)
                    if (LotesDaCidadeDoCla.CasaDe(chao.Lotes[i].Lote) >= 0) _lotesDoF11a.Add(i);
            int noCorte = 0, montadas = 0;
            foreach (int i in _lotesDoF11a)
            {
                if (i >= chao.Lotes.Count) continue;
                if (chao.Lotes[i].NoCorte) noCorte++;
                if (lw.ObraDoLote(i) != null) montadas++;
            }
            var lote3 = SobreviventesDoMundo.Lote3;
            int vivas = 0;
            for (int h = 0; h < LotesDaCidadeDoCla.Casas; h++)
                if (h != LotesDaCidadeDoCla.CasaDoChefe && lote3.CasaViva(h)) vivas++;
            float hora = CicloDoDia.Hora;
            bool noite = hora >= LugaresNaCena.NoiteDaCidadeDe || hora < LugaresNaCena.NoiteDaCidadeAte;
            return $"Cidade do clã: {noCorte}/{_lotesDoF11a.Count} lotes no corte, {montadas} casas montadas, {vivas} com gente "
                   + $"({(noite && RegrasDaParteC.Ligada ? "as lamparinas acesas" : "as lamparinas apagadas")}); a Parte C {RegrasDaParteC.PorQue}.";
        }

        partial void SecaoDoF11a(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir à cidade do clã n (190)", _botao)) TesteDosLugaresRpc(190, NDosLugares);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Os lotes da cidade (191)", _botao)) TesteDosLugaresRpc(191, 0);
            y += 34 * u;
        }
    }
}
