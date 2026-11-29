using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Video;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// As legendas embaixo da tela (28/11/2026, a etapa 1 do Docs/26-O-Ataque-dos-Rebeldes.md: o Capitão "já começa a falar:
    /// São eles, são eles"), no jeito de sempre do Pedro: sem caixa atrás do texto, a cor forte, embaixo, como no cinema. O
    /// nome de quem fala em dourado, a fala em branco, com a sombra; até duas de uma vez (a mais nova embaixo), cada uma
    /// sumindo aos poucos no fim. Em cada máquina (o anfitrião manda pela <see cref="World.MundoDeLakewood.LegendaRpc"/>).
    /// </summary>
    public class LegendasNaTela : MonoBehaviour
    {
        struct Legenda
        {
            public string quem, texto;
            public float desde, ate;
        }

        static LegendasNaTela _instancia;
        readonly List<Legenda> _legendas = new List<Legenda>();
        GUIStyle _estilo, _sombra;
        float _u;

        /// <summary>A última legenda mostrada nesta máquina (para os testes).</summary>
        public static string Ultima { get; private set; } = "";

        /// <summary>Nesta máquina: a legenda embaixo da tela por uns segundos (quem fala pode ser vazio).</summary>
        public static void Mostrar(string quem, string texto, float segundos)
        {
            if (string.IsNullOrEmpty(texto)) return;
            if (_instancia == null)
            {
                var go = new GameObject("Legendas na tela");
                DontDestroyOnLoad(go);
                _instancia = go.AddComponent<LegendasNaTela>();
            }
            var l = _instancia._legendas;
            l.RemoveAll(x => x.quem == quem && x.texto == texto);
            if (l.Count >= 2) l.RemoveAt(0);
            l.Add(new Legenda { quem = quem ?? "", texto = texto, desde = Time.unscaledTime, ate = Time.unscaledTime + Mathf.Max(1.5f, segundos) });
            Ultima = string.IsNullOrEmpty(quem) ? texto : $"{quem}: {texto}";
        }

        /// <summary>Tira as legendas da tela (a partida acabou).</summary>
        public static void Limpar()
        {
            if (_instancia != null) _instancia._legendas.Clear();
        }

        void OnDestroy()
        {
            if (_instancia == this) _instancia = null;
        }

        void Update()
        {
            float agora = Time.unscaledTime;
            _legendas.RemoveAll(x => agora > x.ate);
        }

        void OnGUI()
        {
            if (_legendas.Count == 0 || Event.current.type != EventType.Repaint || ModoVideo.Ligado) return;
            float u = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
            if (_estilo == null || !Mathf.Approximately(u, _u))
            {
                _u = u;
                var fonte = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Arial" }, 32);
                _estilo = new GUIStyle(GUI.skin.label)
                {
                    font = fonte, fontSize = Mathf.RoundToInt(21 * u), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                    wordWrap = true, richText = true,
                };
                _estilo.normal.textColor = Color.white;
                _sombra = new GUIStyle(_estilo) { richText = false };
                _sombra.normal.textColor = Color.black;
            }
            GUI.depth = -6;
            float agora = Time.unscaledTime;
            float altura = 34f * u, largura = Screen.width * 0.72f;
            // (28/11/2026, o teste: a 86% da altura, ela caía em cima do aviso do HUD, o "A perna está sangrando", que fica
            // 60 da barra de itens para cima) logo acima dele: 140 de baixo, na conta do HUD (a altura / 720)
            float y = Screen.height - 140f * (Screen.height / 720f);
            for (int i = _legendas.Count - 1; i >= 0; i--)
            {
                var l = _legendas[i];
                float alfa = Mathf.Clamp01((agora - l.desde) / 0.25f) * Mathf.Clamp01((l.ate - agora) / 0.6f);
                string nome = string.IsNullOrEmpty(l.quem) ? "" : $"<color=#FBDC80>{l.quem}:</color> ";
                string semCor = string.IsNullOrEmpty(l.quem) ? l.texto : $"{l.quem}: {l.texto}";
                var r = new Rect((Screen.width - largura) * 0.5f, y - altura, largura, altura);
                var antes = GUI.color;
                // a sombra (sem as cores), e o texto por cima
                GUI.color = new Color(0f, 0f, 0f, 0.85f * alfa);
                GUI.Label(new Rect(r.x + 2f * u, r.y + 2f * u, r.width, r.height), semCor, _sombra);
                GUI.color = new Color(1f, 1f, 1f, alfa);
                GUI.Label(r, nome + l.texto, _estilo);
                GUI.color = antes;
                y -= altura + 4f * u;
            }
        }
    }
}
