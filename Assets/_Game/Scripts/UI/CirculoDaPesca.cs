using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// O círculo da briga com o peixe (27/11/2026, a pesca nova, a etapa 3, a pedido: "um circulo pequeno ... seria tipo uma
    /// representação do rio, então poderia ser azul da cor da agua, poderia ter um ícone do peixe ... um ícone da boia"), no
    /// jeito do HUD (OnGUI e texturas feitas aqui), sem texto nenhum, embaixo da mira:
    /// <list type="bullet">
    /// <item>o disco azul da água, com ondinhas andando;</item>
    /// <item>o peixe: uma silhueta virada para onde ele nada, na cor da espécie, maior no peixe maior;</item>
    /// <item>a boia: vermelha e branca, com o anel da área dela (onde ela pega o peixe);</item>
    /// <item>a barra de captura: um anel de contas na borda, do alto no sentido do relógio, verde enchendo (a boia em cima do
    /// peixe) e vermelho esvaziando.</item>
    /// </list>
    /// No fim: pegou, o peixe salta para fora do círculo com o respingo; escapou, ele foge para a borda e some. Quem chama é o
    /// <see cref="PescaJogador"/> (o OnGUI dele).
    /// <para>A arte (27/11/2026, a imagem do Pedro: "podemos dar uma melhorada nos graficos da pesca"): a água com manchas e
    /// fios de luz, as bolhas subindo, a linha descendo até a boia, a boia vermelha e branca com a onda em volta, o peixe
    /// desenhado (tingido pela espécie) com o rastro do rabo e as contas com brilho. As peças são PNGs em
    /// Art/UI/Pesca/Resources/Pesca, feitas pelo D:\Zombiegame\Trabalho-Claude\pesca_arte\gerar.py.</para>
    /// </summary>
    public static class CirculoDaPesca
    {
        /// <summary>O raio do círculo e o quanto o centro fica abaixo da mira (pontos de uma tela de 720).</summary>
        const float Raio = 100f, AbaixoDaMira = 150f;
        /// <summary>Quanto dura o fim (o salto ou a fuga), em s.</summary>
        const float DuracaoDoFim = 0.9f;
        const int Contas = 60, Bolhas = 9;

        static Texture2D _agua, _bolha, _boia, _peixe, _rastro, _conta, _halo, _anel, _ponto;
        // (27/11/2026, os 22 peixes) um desenho por forma (FormaDoPeixe), em cinza para tingir
        static readonly Texture2D[] _formas = new Texture2D[7];
        static readonly Color Verde = new Color(0.42f, 1f, 0.5f, 1f), Vermelho = new Color(1f, 0.4f, 0.3f, 1f);
        static readonly Color BrilhoDoMutante = new Color(0.55f, 1f, 0.45f, 1f);

        // o fim (a foto da briga no último quadro)
        static float _fimDesde = -10f;
        static bool _fimPegou, _fimMutante;
        static Vector2 _fimPeixe;
        static float _fimRumo, _fimTamanho;
        static Color _fimCor;
        static FormaDoPeixe _fimForma;
        // o respingo do salto (onde ele caiu, no disco, e quando)
        static float _ultimoNoAr, _caiuEm = -10f;
        static Vector2 _ondeCaiu;

        /// <summary>O fim ainda está na tela.</summary>
        public static bool Mostrando => Time.unscaledTime - _fimDesde < DuracaoDoFim;

        /// <summary>A briga acabou: guarda o último quadro para o salto (pegou) ou a fuga (escapou).</summary>
        public static void Acabou(BrigaDoPeixe b)
        {
            _fimDesde = Time.unscaledTime;
            _fimPegou = b.Pegou;
            _fimPeixe = b.Peixe;
            _fimRumo = b.Rumo;
            _fimTamanho = b.Jeito.tamanho;
            _fimCor = b.Cor;
            _fimForma = b.Jeito.forma;
            _fimMutante = b.Jeito.mutante;
            _ultimoNoAr = 0f;
        }

        /// <summary>A briga, a cada OnGUI (Repaint).</summary>
        public static void Desenhar(BrigaDoPeixe b)
        {
            if (!Preparar()) return;
            float u = Screen.height / 720f, R = Raio * u;
            Vector2 c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f + AbaixoDaMira * u);
            // na fúria, o círculo treme
            if (b.Furia) c += new Vector2(Mathf.PerlinNoise(Time.unscaledTime * 22f, 0.1f) - 0.5f, Mathf.PerlinNoise(0.7f, Time.unscaledTime * 22f) - 0.5f) * (4f * u);
            var antes = GUI.color;
            Agua(c, R, 1f);
            if (b.Correnteza.sqrMagnitude > 0.0001f) Correnteza(c, R, b.Correnteza);
            if (b.Furia)
            {
                GUI.color = new Color(1f, 0.3f, 0.2f, 0.25f + 0.2f * Mathf.Sin(Time.unscaledTime * 9f));
                GUI.DrawTexture(Quadrado(c, R * 2.12f), _anel);
            }
            // a linha descendo de cima (da vara) até a boia
            Vector2 boia = c + new Vector2(b.Boia.x, -b.Boia.y) * R;
            float rb = BrigaDoPeixe.RaioDaBoia * R;
            Linha(c + new Vector2(0.18f * R, -1.38f * R), boia + new Vector2(0f, -rb * 0.7f), new Color(0.88f, 0.94f, 1f, 0.6f), 1.2f * u);
            // a área da boia (onde ela pega o peixe): o anel, verde em cima dele, e uma onda saindo
            GUI.color = b.NoPeixe ? new Color(0.55f, 1f, 0.6f, 0.85f) : new Color(0.85f, 0.95f, 1f, 0.45f);
            GUI.DrawTexture(Quadrado(boia, rb * 2.2f), _anel);
            float onda = Mathf.Repeat(Time.unscaledTime * 0.9f, 1f);
            GUI.color = new Color(0.85f, 0.95f, 1f, (1f - onda) * 0.35f);
            GUI.DrawTexture(Quadrado(boia, rb * (2.2f + 1.8f * onda)), _anel);
            // o peixe (o rastro do rabo mais forte no arranco): no salto, maior e com a sombra na água; no mergulho, escuro; o
            // fantasma some; o mutante com o brilho doente em volta
            Vector2 peixe = c + new Vector2(b.Peixe.x, -b.Peixe.y) * R;
            float raio = b.Jeito.tamanho * R;
            if (b.NoAr > 0f)
            {
                GUI.color = new Color(0f, 0.05f, 0.1f, 0.3f);
                GUI.DrawTexture(Quadrado(peixe, raio * 2.2f * (1f - 0.3f * b.NoAr)), _halo);
            }
            else if (_ultimoNoAr > 0f) { _caiuEm = Time.unscaledTime; _ondeCaiu = b.Peixe; }
            _ultimoNoAr = b.NoAr;
            float caiu = (Time.unscaledTime - _caiuEm) / 0.5f;
            if (caiu < 1f)
            {
                Vector2 onde = c + new Vector2(_ondeCaiu.x, -_ondeCaiu.y) * R;
                GUI.color = new Color(0.9f, 0.97f, 1f, (1f - caiu) * 0.7f);
                GUI.DrawTexture(Quadrado(onde, raio * (1.5f + 2.5f * caiu)), _anel);
                GUI.DrawTexture(Quadrado(onde, raio * (0.8f + 1.6f * caiu)), _anel);
            }
            if (b.Jeito.mutante && b.Visivel > 0.05f)
            {
                GUI.color = new Color(BrilhoDoMutante.r, BrilhoDoMutante.g, BrilhoDoMutante.b, (0.28f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f)) * b.Visivel);
                GUI.DrawTexture(Quadrado(peixe, raio * 4.2f), _halo);
            }
            var cor = b.Mergulhado ? Color.Lerp(new Color(0.04f, 0.12f, 0.2f), b.Cor, 0.3f) : b.Cor;
            Peixe(peixe + new Vector2(0f, -b.NoAr * 0.1f * R), b.Rumo, raio * (1f + 0.45f * b.NoAr), cor, b.Visivel,
                  b.NoAr > 0f ? 0f : Mathf.Clamp01(0.3f + b.Arranco), b.Jeito.forma);
            GUI.color = Color.white;
            GUI.DrawTexture(Quadrado(boia, rb * 1.7f), _boia);
            // a barra de captura
            Contas_(c, R, b.Captura, b.NoPeixe ? Verde : Vermelho, 1f);
            GUI.color = antes;
        }

        /// <summary>O fim, depois da briga, enquanto <see cref="Mostrando"/>.</summary>
        public static void DesenharFim()
        {
            if (!Mostrando || !Preparar()) return;
            float k = Mathf.Clamp01((Time.unscaledTime - _fimDesde) / DuracaoDoFim);
            float u = Screen.height / 720f, R = Raio * u;
            Vector2 c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f + AbaixoDaMira * u);
            var antes = GUI.color;
            float some = 1f - Mathf.SmoothStep(0.45f, 1f, k);
            Agua(c, R, some);
            Vector2 p = c + new Vector2(_fimPeixe.x, -_fimPeixe.y) * R;
            if (_fimPegou)
            {
                // salta para cima, para fora do círculo, girando, e o respingo
                Vector2 salto = p + new Vector2(0f, -(R * 1.5f) * Mathf.Sin(k * Mathf.PI * 0.6f) + R * 0.4f * k * k);
                if (_fimMutante)
                {
                    GUI.color = new Color(BrilhoDoMutante.r, BrilhoDoMutante.g, BrilhoDoMutante.b, 0.3f * (1f - k));
                    GUI.DrawTexture(Quadrado(salto, _fimTamanho * R * 4.2f), _halo);
                }
                Peixe(salto, _fimRumo + 200f * k, _fimTamanho * R * (1f + 0.5f * k), _fimCor, 1f - k * k, 0f, _fimForma);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f * Mathf.Deg2Rad + 0.3f;
                    Vector2 gota = p + new Vector2(Mathf.Cos(a) * 0.55f, -Mathf.Abs(Mathf.Sin(a)) * 0.9f) * (R * 0.5f * k) + new Vector2(0f, R * 0.9f * k * k);
                    GUI.color = new Color(0.85f, 0.95f, 1f, (1f - k) * 0.9f);
                    GUI.DrawTexture(Quadrado(gota, 5f * u), _ponto);
                }
                Contas_(c, R, 1f, Verde, some);
            }
            else
            {
                // foge pelo rumo dele até a borda e some
                Vector2 rumo = new Vector2(Mathf.Cos(_fimRumo * Mathf.Deg2Rad), -Mathf.Sin(_fimRumo * Mathf.Deg2Rad));
                Peixe(p + rumo * (R * 1.1f * k), _fimRumo, _fimTamanho * R, _fimCor, 1f - k, 0f, _fimForma);
                Contas_(c, R, 0f, Color.clear, some);
            }
            GUI.color = antes;
        }

        // ------------------------------------------------------------------ as partes

        static void Agua(Vector2 c, float R, float alfa)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.96f * alfa);
            GUI.DrawTexture(Quadrado(c, R * 2f), _agua);
            // as ondinhas: anéis que nascem dentro do disco, crescem e somem (cada um num lugar a cada volta)
            for (int i = 0; i < 4; i++)
            {
                float t = Time.unscaledTime * 0.3f + i / 4f;
                int volta = Mathf.FloorToInt(t);
                float f = t - volta;
                float a = Hash(volta * 7 + i * 131) * Mathf.PI * 2f, d = Mathf.Sqrt(Hash(volta * 13 + i * 71)) * 0.55f;
                Vector2 centro = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (d * R);
                GUI.color = new Color(0.8f, 0.92f, 1f, (1f - f) * 0.22f * alfa);
                GUI.DrawTexture(Quadrado(centro, R * (0.12f + 0.55f * f)), _anel);
                GUI.color = new Color(0.8f, 0.92f, 1f, (1f - f) * 0.14f * alfa);
                GUI.DrawTexture(Quadrado(centro, R * (0.06f + 0.3f * f)), _anel);
            }
            // as bolhas: sobem devagar, balançando, e somem perto da beira
            for (int i = 0; i < Bolhas; i++)
            {
                float t = Time.unscaledTime * (0.05f + 0.06f * Hash(i * 31 + 7)) + Hash(i * 17 + 3) * 2f;
                int volta = Mathf.FloorToInt(t / 2f);
                float y = Mathf.Repeat(t, 2f) - 1f;
                float x = (Hash(i * 53 + volta * 11) * 1.5f - 0.75f) + Mathf.Sin(Time.unscaledTime * 0.8f + i * 1.7f) * 0.04f;
                float d = Mathf.Sqrt(x * x + y * y);
                float a = (1f - Mathf.SmoothStep(0.72f, 0.92f, d)) * 0.85f * alfa;
                if (a <= 0.01f) continue;
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(Quadrado(c + new Vector2(x, -y) * R, R * (0.07f + 0.1f * Hash(i * 5 + 1))), _bolha);
            }
        }

        // o peixe, virado para o rumo dele (a cabeça do desenho é para a direita); nadando para a esquerda, o desenho vira de
        // cabeça para baixo (para a barriga continuar embaixo); atrás do rabo, o rastro
        static void Peixe(Vector2 centro, float rumo, float raio, Color cor, float alfa, float rastro, FormaDoPeixe forma)
        {
            if (alfa <= 0.01f) return;
            var desenho = _formas[(int)forma] != null ? _formas[(int)forma] : _peixe;
            var matriz = GUI.matrix;
            GUIUtility.RotateAroundPivot(-rumo, centro);
            float w = raio * 3.2f, h = w * 0.5f;
            if (rastro > 0.01f)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.8f * rastro * alfa);
                GUI.DrawTexture(Quadrado(centro + new Vector2(-w * 0.62f, 0f), w * 0.5f), _rastro);
            }
            bool virado = Mathf.Cos(rumo * Mathf.Deg2Rad) < 0f;
            GUI.color = new Color(cor.r, cor.g, cor.b, cor.a * alfa);
            GUI.DrawTextureWithTexCoords(new Rect(centro.x - w * 0.5f, centro.y - h * 0.5f, w, h), desenho, virado ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f));
            GUI.matrix = matriz;
        }

        // a correnteza dos rios e dos riachos: riscos claros correndo pela água, para o lado dela
        static void Correnteza(Vector2 c, float R, Vector2 correnteza)
        {
            float forca = Mathf.Clamp01(correnteza.magnitude / 0.25f);
            Vector2 rumo = correnteza.normalized, lado = new Vector2(-rumo.y, rumo.x);
            for (int i = 0; i < 7; i++)
            {
                float f = Mathf.Repeat(Time.unscaledTime * (0.35f + 0.25f * forca) + Hash(i * 19 + 5), 1f);
                float l = (Hash(i * 37 + 11) * 1.4f - 0.7f);
                Vector2 meio = lado * l + rumo * (f * 1.8f - 0.9f);
                if (meio.magnitude > 0.85f) continue;
                Vector2 a = c + new Vector2(meio.x, -meio.y) * R, b = a + new Vector2(rumo.x, -rumo.y) * (R * 0.18f);
                Linha(a, b, new Color(0.85f, 0.95f, 1f, 0.22f * Mathf.Sin(f * Mathf.PI) * (0.5f + 0.5f * forca)), 1.5f * Screen.height / 720f);
            }
        }

        // a linha da vara: um traço fino de a até b
        static void Linha(Vector2 a, Vector2 b, Color cor, float largura)
        {
            Vector2 d = b - a;
            float comprimento = d.magnitude;
            if (comprimento < 1f) return;
            var matriz = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.color = cor;
            GUI.DrawTexture(new Rect(a.x, a.y - largura * 0.5f, comprimento, largura), Texture2D.whiteTexture);
            GUI.matrix = matriz;
        }

        // a barra de captura: contas na borda, do alto no sentido do relógio; as cheias com um brilho em volta
        static void Contas_(Vector2 c, float R, float cheio, Color cor, float alfa)
        {
            float u = Screen.height / 720f, rc = R + 11f * u, lado = 9f * u;
            int n = Mathf.RoundToInt(Mathf.Clamp01(cheio) * Contas);
            GUI.color = new Color(cor.r, cor.g, cor.b, 0.38f * alfa);
            for (int i = 0; i < n; i++) GUI.DrawTexture(Quadrado(Conta(c, rc, i), lado * 2.2f), _halo);
            for (int i = 0; i < Contas; i++)
            {
                GUI.color = i < n ? new Color(cor.r, cor.g, cor.b, alfa) : new Color(0.3f, 0.32f, 0.35f, 0.9f * alfa);
                GUI.DrawTexture(Quadrado(Conta(c, rc, i), lado), _conta);
            }
        }

        static Vector2 Conta(Vector2 c, float rc, int i)
        {
            float a = (i + 0.5f) / Contas * Mathf.PI * 2f;
            return c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * rc;
        }

        static Rect Quadrado(Vector2 c, float lado) => new Rect(c.x - lado * 0.5f, c.y - lado * 0.5f, lado, lado);

        static float Hash(int n)
        {
            n = (n << 13) ^ n;
            return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483647f;
        }

        // ------------------------------------------------------------------ as texturas (feitas uma vez)

        // as peças desenhadas (os PNGs) e as feitas aqui (o anel e o ponto); sem os PNGs, nada (não quebra a pesca)
        static bool Preparar()
        {
            if (_agua != null) return true;
            _agua = Resources.Load<Texture2D>("Pesca/Agua");
            _bolha = Resources.Load<Texture2D>("Pesca/Bolha");
            _boia = Resources.Load<Texture2D>("Pesca/Boia");
            _peixe = Resources.Load<Texture2D>("Pesca/Peixe_Cinza");
            for (int i = 0; i < _formas.Length; i++) _formas[i] = Resources.Load<Texture2D>("Pesca/Peixe_" + (FormaDoPeixe)i + "_Cinza");
            _rastro = Resources.Load<Texture2D>("Pesca/Rastro");
            _conta = Resources.Load<Texture2D>("Pesca/Conta");
            _halo = Resources.Load<Texture2D>("Pesca/Halo");
            if (_agua == null || _bolha == null || _boia == null || _peixe == null || _rastro == null || _conta == null || _halo == null)
            {
                _agua = null;
                return false;
            }
            _anel = Fazer(128, 128, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) * 22f);
                return new Color(1f, 1f, 1f, a);
            });
            _ponto = Fazer(32, 32, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                return new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 6f));
            });
            return true;
        }

        // uma textura de w x h pela cor em cada ponto (x e y de -1 a 1, y para cima)
        static Texture2D Fazer(int w, int h, System.Func<float, float, Color> cor)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    px[j * w + i] = cor((i + 0.5f) / w * 2f - 1f, (j + 0.5f) / h * 2f - 1f);
            t.SetPixels(px);
            t.Apply();
            return t;
        }
    }
}
