using UnityEngine;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// Os desenhos dos medidores redondos do HUD (27/11/2026, a imagem do Pedro: "quero dar uma melhorada na imagem da fome,
    /// sanidade"): o cérebro (a mente), a coxa de frango (a fome) e a gota (a sede), recortados da imagem dele
    /// (Art/UI/Medidores/Resources/Medidores; o recorte em D:\Zombiegame\Trabalho-Claude\hud_icones\recortar.py). Cada um tem
    /// três texturas: o desenho cheio, o mesmo em tons de cinza (para tingir: a mente abalada, a fome no fim) e o vazio (a
    /// silhueta escura com o contorno cinza). Como na imagem, eles esvaziam da direita para a esquerda. O
    /// <see cref="Player.MenteNoHud"/> e o <see cref="Player.FomeESede"/> desenham.
    /// </summary>
    public static class IconesDosMedidores
    {
        public enum Icone { Cerebro, Coxa, Gota }

        sealed class Texturas { public Texture2D cheio, cinza, vazio; }
        static readonly Texturas[] _texturas = new Texturas[3];

        // onde a forma começa e acaba na textura (medido no recorte): o cheio vai de uma beira à outra da forma, e não do
        // quadrado. O cérebro e a coxa esvaziam da direita para a esquerda (a faixa na largura); a gota, de cima para baixo
        // (27/11/2026, a pedido: "O símbolo da água deveria descer de cima para baixo, o restante manter"; a faixa na altura,
        // do fundo ao topo, nas coordenadas da textura)
        static readonly Vector2[] Faixa = { new Vector2(0.0391f, 0.9609f), new Vector2(0.0391f, 0.9609f), new Vector2(0.0391f, 0.9609f) };
        static readonly bool[] NaAltura = { false, false, true };

        // o vazio quase opaco (a silhueta já é escura) e o cheio, as cores do desenho
        static readonly Color CorDoVazio = new Color(1f, 1f, 1f, 0.82f), CorDoCheio = new Color(1f, 1f, 1f, 0.96f);

        static Texturas De(Icone i)
        {
            var t = _texturas[(int)i];
            if (t != null && t.cheio != null) return t;
            string nome = "Medidores/" + i;
            return _texturas[(int)i] = new Texturas
            {
                cheio = Resources.Load<Texture2D>(nome),
                cinza = Resources.Load<Texture2D>(nome + "_Cinza"),
                vazio = Resources.Load<Texture2D>(nome + "_Vazio"),
            };
        }

        /// <summary>O desenho cheio (o do cérebro é legível: as rachaduras do colapso ficam dentro da forma dele).</summary>
        public static Texture2D Cheio(Icone i) => De(i).cheio;

        /// <summary>
        /// Desenha o medidor em <paramref name="r"/>: o vazio e, por cima, o cheio da beira esquerda até a fração. Sem
        /// <paramref name="tinta"/>, o desenho nas cores dele; com ela, o cinza tingido. O <paramref name="alerta"/> (0 a 1)
        /// acende a forma inteira de vermelho por cima do vazio (a fome ou a sede no zero, tirando vida).
        /// </summary>
        public static void Desenhar(Rect r, Icone i, float fracao, Color? tinta = null, float alerta = 0f)
        {
            var t = De(i);
            if (t.cheio == null || t.vazio == null) return;
            var antes = GUI.color;
            GUI.color = CorDoVazio;
            GUI.DrawTexture(r, t.vazio);
            if (alerta > 0.001f && t.cinza != null)
            {
                GUI.color = new Color(0.8f, 0.14f, 0.1f, 0.8f * Mathf.Clamp01(alerta));
                GUI.DrawTexture(r, t.cinza);
            }
            fracao = Mathf.Clamp01(fracao);
            if (fracao > 0.001f)
            {
                var faixa = Faixa[(int)i];
                float corte = Mathf.Lerp(faixa.x, faixa.y, fracao);
                bool tingido = tinta.HasValue && t.cinza != null;
                GUI.color = tingido ? tinta.Value : CorDoCheio;
                var tex = tingido ? t.cinza : t.cheio;
                if (NaAltura[(int)i]) GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - r.height * corte, r.width, r.height * corte), tex, new Rect(0f, 0f, 1f, corte));
                else GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, r.width * corte, r.height), tex, new Rect(0f, 0f, corte, 1f));
            }
            GUI.color = antes;
        }
    }
}
