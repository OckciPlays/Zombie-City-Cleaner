using UnityEngine;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.Video;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// A falha do ataque dos rebeldes na tela de cada máquina (28/11/2026, a etapa 1 do Docs/26-O-Ataque-dos-Rebeldes.md, a
    /// pedido: "Nosso quadro quebrou, alguém morreu. A missão é fracassada e volta ao último checkpoint"): escurece, "A MISSÃO
    /// FALHOU", o porquê (alguém caiu, ou a caminhonete quebrou) e que o ataque recomeça na casa. Fica enquanto a
    /// <see cref="MundoDeLakewood.AtaqueFalhou"/> durar (o anfitrião monta o checkpoint por baixo dela) e some aos poucos.
    /// Posta pelo <see cref="LakewoodNaCena"/>, como a <see cref="FugaNaTela"/>.
    /// </summary>
    public class AtaqueNaTela : MonoBehaviour
    {
        float _falhaDesde = -1f, _saindoDesde = -1f;
        byte _motivo;
        GUIStyle _grande, _texto;
        float _u;

        void Update()
        {
            var m = MundoDeLakewood.Instancia;
            bool falhou = m != null && m.IsSpawned && m.AtaqueFalhou;
            if (falhou)
            {
                if (_falhaDesde < 0f) _falhaDesde = Time.unscaledTime;
                _motivo = m.MotivoDaFalha;
                _saindoDesde = -1f;
            }
            else if (_falhaDesde >= 0f && _saindoDesde < 0f) _saindoDesde = Time.unscaledTime;
            if (_saindoDesde >= 0f && Time.unscaledTime - _saindoDesde > 1.2f)
            {
                _falhaDesde = -1f;
                _saindoDesde = -1f;
            }
        }

        void OnGUI()
        {
            if (_falhaDesde < 0f || ModoVideo.Ligado || TelaDeMorte.Aberta) return;
            float u = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
            if (_grande == null || !Mathf.Approximately(u, _u))
            {
                _u = u;
                var fonte = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Arial" }, 32);
                _grande = new GUIStyle(GUI.skin.label) { font = fonte, fontSize = Mathf.RoundToInt(60 * u), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                _grande.normal.textColor = Color.white;
                _texto = new GUIStyle(GUI.skin.label) { font = fonte, fontSize = Mathf.RoundToInt(17 * u), alignment = TextAnchor.MiddleCenter, wordWrap = true };
                _texto.normal.textColor = new Color(0.95f, 0.93f, 0.88f);
            }
            GUI.depth = -21;
            float a = Mathf.Clamp01((Time.unscaledTime - _falhaDesde) / 0.8f);
            if (_saindoDesde >= 0f) a *= 1f - Mathf.Clamp01((Time.unscaledTime - _saindoDesde) / 1.2f);
            var c = GUI.color;
            GUI.color = new Color(0.02f, 0.02f, 0.02f, a * 0.92f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.85f, 0.18f, 0.14f, a);
            GUI.Label(new Rect(0, Screen.height * 0.38f, Screen.width, 80 * u), "A MISSÃO FALHOU", _grande);
            GUI.color = new Color(1f, 1f, 1f, a);
            string porque = MundoDeLakewood.TextoDaFalha(_motivo);   // (28/11/2026: como a caminhonete quebrou)
            GUI.Label(new Rect(Screen.width * 0.2f, Screen.height * 0.38f + 84 * u, Screen.width * 0.6f, 50 * u),
                      porque + " O ataque recomeça na casa da família, com a caminhonete consertada.", _texto);
            GUI.color = c;
        }
    }
}
