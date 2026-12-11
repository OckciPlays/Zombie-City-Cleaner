using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (10/12/2026, a Parte B do Docs/32: a etapa 8, o M8) Os moradores do refúgio na folha da direita das anotações, embaixo
    /// do texto da vez: "Refúgio: 4 moradores (cabem 8)." e uma linha por ficha viva ("Ana Souza: coletora, fora até as 17 h"),
    /// até 6 linhas e "... e mais N". Em qualquer máquina (as fichas e as construções chegam pela rede). O texto e a quebra
    /// ficam guardados e são refeitos no máximo a cada meio segundo (o OnGUI roda várias vezes por quadro).
    /// </summary>
    public partial class CadernoDeMissoes
    {
        const int LinhasDeMoradores = 6;

        static readonly List<string> _linhasDoRefugio = new List<string>();
        static readonly List<string> _linhasNovasDoRefugio = new List<string>();
        static readonly List<string> _quebraDoRefugio = new List<string>();
        static bool _refugioMudou = true;
        static float _textoDoRefugioEm = -1f, _larguraDoRefugio = -1f;
        static GUIStyle _estiloDoRefugio;

        // (10/12/2026, a Parte B do Docs/32) os moradores do refúgio, na página das anotações
        static void LinhasDoRefugio(float x, float largura, float altura, ref float y)
        {
            if (!RegrasDaParteB.Ligada || _linhaDaPagina == null) return;
            var s = SobreviventesDoMundo.Instancia;
            var fichas = s != null && s.IsSpawned ? s.Fichas : null;
            if (fichas == null || fichas.Count == 0) return;
            if (Time.unscaledTime - _textoDoRefugioEm > 0.5f || _textoDoRefugioEm < 0f)
            {
                _textoDoRefugioEm = Time.unscaledTime;
                MontarAsLinhasDoRefugio(fichas);
            }
            if (_linhasDoRefugio.Count == 0) return;
            // a quebra muda só com o texto, a largura ou a escala (o estilo novo)
            if (_refugioMudou || !Mathf.Approximately(largura, _larguraDoRefugio) || _estiloDoRefugio != _linhaDaPagina)
            {
                _refugioMudou = false;
                _larguraDoRefugio = largura;
                _estiloDoRefugio = _linhaDaPagina;
                _quebraDoRefugio.Clear();
                foreach (var linha in _linhasDoRefugio) Quebrar(linha, largura, _linhaDaPagina, _quebraDoRefugio, false);
            }
            y += altura;
            foreach (var l in _quebraDoRefugio)
            {
                GUI.color = Tinta;
                GUI.Label(new Rect(x, y, largura, altura), l, _linhaDaPagina);
                y += altura;
            }
        }

        // as linhas de agora; só marcam a quebra para refazer se mudaram
        static void MontarAsLinhasDoRefugio(Unity.Netcode.NetworkList<FichaNaRede> fichas)
        {
            LinhasNovasDoRefugio(fichas);
            bool iguais = _linhasNovasDoRefugio.Count == _linhasDoRefugio.Count;
            for (int i = 0; iguais && i < _linhasDoRefugio.Count; i++) iguais = _linhasNovasDoRefugio[i] == _linhasDoRefugio[i];
            if (iguais) return;
            _linhasDoRefugio.Clear();
            _linhasDoRefugio.AddRange(_linhasNovasDoRefugio);
            _refugioMudou = true;
        }

        static void LinhasNovasDoRefugio(Unity.Netcode.NetworkList<FichaNaRede> fichas)
        {
            var linhas = _linhasNovasDoRefugio;
            linhas.Clear();
            int vivos = 0;
            for (int i = 0; i < fichas.Count; i++)
                if (fichas[i].estado != (byte)EstadoDoRecrutado.Morto) vivos++;
            if (vivos == 0) return;
            var r = RefugioDoMundo.Instancia;
            int vagas = r != null ? r.Vagas : 0;
            linhas.Add($"Refúgio: {vivos} {(vivos == 1 ? "morador" : "moradores")} (cabem {vagas}).");
            int postas = 0;
            var sb = new StringBuilder();
            for (int i = 0; i < fichas.Count; i++)
            {
                var f = fichas[i];
                if (f.estado == (byte)EstadoDoRecrutado.Morto) continue;
                if (postas >= LinhasDeMoradores) break;
                sb.Clear();
                sb.Append(NomesDosNpcs.Nome(f.semente, f.mulher != 0)).Append(": ");
                bool mulher = f.mulher != 0;
                switch ((EstadoDoRecrutado)f.estado)
                {
                    case EstadoDoRecrutado.Indo:
                        sb.Append("a caminho do refúgio");
                        break;
                    case EstadoDoRecrutado.Fora:
                        sb.Append(Trabalho((TrabalhoDoRecrutado)f.trabalho, mulher)).Append(", fora até as ")
                          .Append(((Mathf.FloorToInt(f.voltaEm) % 24) + 24) % 24).Append(" h");
                        break;
                    default:
                        sb.Append(Trabalho((TrabalhoDoRecrutado)f.trabalho, mulher));
                        break;
                }
                linhas.Add(sb.ToString());
                postas++;
            }
            if (vivos > postas) linhas.Add($"... e mais {vivos - postas}");
        }

        // o trabalho com o gênero de quem faz
        static string Trabalho(TrabalhoDoRecrutado t, bool mulher) => t switch
        {
            TrabalhoDoRecrutado.Coletor => mulher ? "coletora" : "coletor",
            TrabalhoDoRecrutado.Explorador => mulher ? "exploradora" : "explorador",
            TrabalhoDoRecrutado.Guarda => "de guarda",
            _ => "descansando",
        };
    }
}
