using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A aba PESCA do caderno do P (28/11/2026, a etapa 4 do Docs/25-Os-Peixes.md): uma página por peixe, os 22 e os 8 mutantes,
    /// na ordem das raridades.
    /// <list type="bullet">
    /// <item>Antes de pescar: a silhueta, "???" e a raridade (o "ainda não pescado").</item>
    /// <item>Depois: o desenho a lápis (as 7 formas do círculo da pesca passadas no filtro de lápis do caderno; o mutante,
    /// esverdeado), onde ele vive, quando morde, as iscas (a preferida primeiro), quantos já pegou e o recorde de peso.</item>
    /// </list>
    /// No alto da primeira página, quantos dos 30 já estão no caderno. O que ele pescou vem do ProgressoDoPersonagem (o
    /// anfitrião anota: InventarioJogador.Pesca.cs). As dicas dos lendários por boatos (o pescador velho, os bilhetes) ficam
    /// para depois.
    /// </summary>
    public partial class CadernoDeMissoes
    {
        static readonly Dictionary<FormaDoPeixe, Texture2D> _silhuetas = new Dictionary<FormaDoPeixe, Texture2D>();

        static Texture2D SilhuetaDo(FormaDoPeixe f)
        {
            if (!_silhuetas.TryGetValue(f, out var t))
            {
                t = Resources.Load<Texture2D>("Pesca/Peixe_" + f + "_Cinza");
                _silhuetas[f] = t;
            }
            return t;
        }

        static void OsPeixes(Rect esq, Rect dir, float topo, float margem, float altura, InventarioJogador inv, float u)
        {
            int total = JeitoDoPeixe.Quantos;
            _folhasDaAba = Mathf.Max(1, (total + 1) / 2);
            int a = (int)_abaDoCaderno;
            _folha[a] = Mathf.Clamp(_folha[a], 0, _folhasDaAba - 1);
            bool temProgresso = inv != null && inv.IsSpawned;
            var p = temProgresso ? inv.Progresso.Value : default;
            int pescados = temProgresso ? InventarioJogador.PescadosNoCaderno(p) : 0;
            Cabecalho(esq, margem, $"Pesca ({pescados} de {total})", u);
            for (int lado = 0; lado < 2; lado++)
            {
                int k = _folha[a] * 2 + lado;
                if (k >= total) break;
                var pagina = lado == 0 ? esq : dir;
                PaginaDoPeixe(pagina, topo, margem, altura, JeitoDoPeixe.PeloIndice(k), temProgresso ? p.Pescados(k) : 0, temProgresso ? p.Recorde(k) : 0, u);
            }
        }

        // uma página: o nome (ou "???"), a raridade, o desenho (ou a silhueta) e, pescado, onde, quando, as iscas e os números
        static void PaginaDoPeixe(Rect pagina, float topo, float margem, float altura, JeitoDoPeixe j, int pescados, int recordeDag, float u)
        {
            if (j == null) return;
            bool conhecido = pescados > 0;
            float x = pagina.x + margem, largura = pagina.width - margem - 16f * u;
            float y = pagina.y + topo;
            // o nome sublinhado
            string titulo = conhecido ? Maiuscula(j.nome) : "???";
            GUI.color = Tinta;
            GUI.Label(new Rect(x, y, largura, altura * 1.2f), titulo, _faseDaPagina);
            float l = Mathf.Min(largura, _faseDaPagina.CalcSize(new GUIContent(titulo)).x);
            GUI.color = ComAlfa(Tinta, 0.75f);
            GUI.DrawTexture(new Rect(x, y + altura * 1.2f - 4f * u, l, 3f * u), Risco);
            y += altura * 1.3f;
            // a raridade, na cor dela (a do caderno no Docs/25), na letra das linhas (a do detalhe saía apagada demais)
            GUI.color = Color.Lerp(PeixeNaMochila.CorDa(j.raridade), Tinta, 0.1f);
            GUI.Label(new Rect(x, y, largura, altura), Maiuscula(PeixeNaMochila.NomeDa(j.raridade)) + (j.mutante ? " · mutante" : ""), _linhaDaPagina);
            y += altura * 1.1f;
            // o desenho: a lápis (o mutante, esverdeado) ou a silhueta escura, do tamanho da página (o desenho a lápis é um
            // quadrado com o peixe deitado no meio: só a faixa do meio entra, na proporção dela)
            float alto = Mathf.Min(120f * u, pagina.height * 0.3f);
            var quadro = new Rect(x + largura * 0.04f, y, largura * 0.92f, alto);
            var tex = conhecido ? Desenho("peixe_" + j.forma.ToString().ToLowerInvariant()) : SilhuetaDo(j.forma);
            if (tex != null)
            {
                GUI.color = conhecido ? (j.mutante ? new Color(0.45f, 0.78f, 0.38f, 1f) : new Color(1f, 1f, 1f, 0.95f)) : new Color(0.16f, 0.15f, 0.2f, 0.5f);
                var faixa = conhecido ? new Rect(0f, 0.24f, 1f, 0.52f) : new Rect(0f, 0f, 1f, 1f);
                float proporcao = tex.width * faixa.width / (tex.height * faixa.height);
                float w = Mathf.Min(quadro.width, quadro.height * proporcao), hh = w / proporcao;
                GUI.DrawTextureWithTexCoords(new Rect(quadro.center.x - w / 2f, quadro.center.y - hh / 2f, w, hh), tex, faixa);
            }
            y += alto + 8f * u;
            float fim = pagina.yMax - 38f * u;
            if (!conhecido)
            {
                GUI.color = ComAlfa(Tinta, 0.7f);
                foreach (var linha in Quebrar("Ainda não pescado.", largura, _linhaDaPagina))
                {
                    GUI.Label(new Rect(x, y, largura, altura), linha, _linhaDaPagina);
                    y += altura;
                }
                return;
            }
            Paragrafo(ref y, x, largura, altura, fim, "Onde: " + OndeVive(j.agua) + ".");
            Paragrafo(ref y, x, largura, altura, fim, "Quando: " + QuandoMorde(j) + ".");
            Paragrafo(ref y, x, largura, altura, fim, "Isca: " + IscasDe(j) + ".");
            string numeros = (pescados >= 255 ? "255 ou mais pescados" : pescados == 1 ? "1 pescado" : $"{pescados} pescados")
                             + (recordeDag > 0 ? $" · recorde: {recordeDag / 100f:0.0} kg" : "");
            y += 2f * u;
            GUI.color = ComAlfa(Tinta, 0.75f);
            foreach (var linha in Quebrar(numeros, largura, _detalheDaPagina))
            {
                if (y > fim) break;
                GUI.Label(new Rect(x, y, largura + FolgaDoItalico * u, altura), linha, _detalheDaPagina);
                y += altura * 0.9f;
            }
        }

        static void Paragrafo(ref float y, float x, float largura, float altura, float fim, string texto)
        {
            GUI.color = Tinta;
            foreach (var linha in Quebrar(texto, largura, _linhaDaPagina))
            {
                if (y > fim) return;
                GUI.Label(new Rect(x, y, largura, altura), linha, _linhaDaPagina);
                y += altura;
            }
            y += 2f;
        }

        // ------------------------------------------------------------------ a ficha do peixe em palavras

        /// <summary>Onde ele vive, em palavras ("a parte funda do Pine Ridge Lake", "os lagos e o Lakewood River").</summary>
        public static string OndeVive(AguaDoPeixe a)
        {
            if ((a & AguaDoPeixe.Contaminada) != 0) return "a água contaminada em volta da Ilha Central";
            var l = new List<string>();
            var lagos = a & AguaDoPeixe.Lagos;
            bool pine = (a & AguaDoPeixe.SoPineRidge) != 0, represa = (a & AguaDoPeixe.SoRepresa) != 0;
            if (lagos != 0 || pine || represa)
            {
                string qual = pine ? "o Pine Ridge Lake" : represa ? "a represa" : "os lagos";
                if (lagos == AguaDoPeixe.LagoFundo) qual = "a parte funda " + De(qual);
                else if (lagos == AguaDoPeixe.LagoRaso) qual = "a parte rasa " + De(qual);
                if ((a & AguaDoPeixe.JuntoDaBarragem) != 0) qual += ", junto da barragem";
                l.Add(qual);
            }
            bool pineRiver = (a & AguaDoPeixe.SoPineRiver) != 0, lakewood = (a & AguaDoPeixe.SoLakewoodRiver) != 0;
            if ((a & AguaDoPeixe.Rio) != 0 || pineRiver || lakewood) l.Add(pineRiver ? "o Pine River" : lakewood ? "o Lakewood River" : "os rios");
            bool lookout = (a & AguaDoPeixe.SoLookoutCreek) != 0;
            if ((a & AguaDoPeixe.Riacho) != 0 || lookout) l.Add(lookout ? "o Lookout Creek" : "os riachos");
            if ((a & AguaDoPeixe.AbaixoDaBarragem) != 0) l.Add("abaixo da barragem");
            return l.Count > 0 ? Juntar(l) : "qualquer água";
        }

        // "de" com o artigo: do, da, dos, das
        static string De(string s) => s.StartsWith("os ") ? "dos " + s.Substring(3) : s.StartsWith("as ") ? "das " + s.Substring(3)
                                      : s.StartsWith("o ") ? "do " + s.Substring(2) : s.StartsWith("a ") ? "da " + s.Substring(2) : "de " + s;

        /// <summary>Quando ele morde, em palavras ("De dia, no chuvisco ou na chuva").</summary>
        public static string QuandoMorde(JeitoDoPeixe j)
        {
            string hora = j.hora switch
            {
                HoraDoPeixe.Qualquer => "a qualquer hora",
                HoraDoPeixe.Dia => "de dia",
                HoraDoPeixe.Noite => "à noite",
                HoraDoPeixe.Amanhecer => "ao amanhecer",
                HoraDoPeixe.Entardecer => "ao entardecer",
                HoraDoPeixe.Amanhecer | HoraDoPeixe.Entardecer => "ao amanhecer e ao entardecer",
                HoraDoPeixe.Amanhecer | HoraDoPeixe.Entardecer | HoraDoPeixe.Noite => "ao amanhecer, ao entardecer e à noite",
                _ => "em várias horas",
            };
            if (j.tambemNaChuva) hora += " (ou de dia, com chuva)";
            string tempo = j.tempo switch
            {
                TempoDoPeixe.Qualquer => "",
                TempoDoPeixe.Sol => "com sol",
                TempoDoPeixe.Chuvisco => "no chuvisco",
                TempoDoPeixe.Chuva => "na chuva",
                TempoDoPeixe.Molhado => "no chuvisco ou na chuva",
                TempoDoPeixe.Tempestade => "na tempestade sem raios",
                TempoDoPeixe.Tormenta => "na tempestade",
                TempoDoPeixe.Raios => "com raios",
                TempoDoPeixe.Molhado | TempoDoPeixe.Tormenta => "com chuva ou tempestade",
                _ => "em vários tempos",
            };
            string s = Maiuscula(hora) + (tempo.Length > 0 ? ", " + tempo : "");
            if (j.soNoTornado) s += ", só no dia em que um tornado passou";
            if (j.mestre) s += " (pede o Mestre pescador)";
            return s;
        }

        /// <summary>As iscas dele, a preferida primeiro.</summary>
        public static string IscasDe(JeitoDoPeixe j)
        {
            if (j.iscas == null || j.iscas.Length == 0) return "nenhuma";
            var l = new List<string>();
            for (int i = 0; i < j.iscas.Length; i++)
                l.Add(IscasDaPesca.Nome(j.iscas[i]) + (i == 0 && j.iscas.Length > 1 ? " (a preferida)" : ""));
            return Juntar(l);
        }
    }
}
