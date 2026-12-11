using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// O chão da mata do teste do E (06/12/2026, Docs/31-A-Vegetacao-Nova.md, "A mata na TesteDoE"): um retângulo plano atrás
    /// da casa, numa moldura própria (a <see cref="origem"/> e o <see cref="giro"/> da casa: o x para o lado, o z para longe
    /// da parede de trás), com uma clareira redonda, uma trilha (uma linha quebrada) e os pinheiros e os troncos caídos, que
    /// enchem o chão de folhas. Diz às <see cref="CamadasDoChao"/> e à <see cref="GramaDensa"/> onde vai cada coisa:
    /// <list type="bullet">
    /// <item><b>as folhas</b> (<see cref="Folhas"/>): cheias embaixo das copas e na volta dos troncos, ralas na clareira,
    /// nada no meio da trilha, e somem nos 2 m da borda;</item>
    /// <item><b>a clareira</b> (<see cref="Clareira"/>): 1 na clareira, 0,8 no meio da trilha (o mato da camada "Mato", que
    /// vem de 1 - clareira, não nasce nela; as flores, sim, como o dente-de-leão na beira dos caminhos), quase 0 no resto;</item>
    /// <item><b>a grama</b> (<see cref="Grama"/>): só na clareira (a grama densa do jogo);</item>
    /// <item><b>a altura</b>: o plano em <see cref="altura"/>, a normal sempre para cima.</item>
    /// </list>
    /// Só matemática nos campos (nada da Unity nas funções): <see cref="IChaoDaGrama.SeguroEmThreads"/> é verdade, e as
    /// células são montadas fora da thread principal. Quem configura (a CenaDeTesteDoE) muda os campos e chama
    /// <see cref="Ajustar"/> ANTES de entregar o chão às camadas; depois, não mexe mais (as threads leem os campos).
    /// <see cref="PesosDoChao"/> dá as cores do vértice do Chao.shader (a mesma máscara), para a malha do chão da mata.
    /// </summary>
    public class ChaoDaMataDoTeste : MonoBehaviour, IChaoDasCamadas
    {
        [Tooltip("A semente das camadas e da grama.")] public int semente = 0x0612;
        [Tooltip("A altura do chão (m, no mundo).")] public float altura;
        [Tooltip("O ponto (0, 0) da moldura da mata, no mundo (o meio da parede de trás da casa).")] public Vector3 origem;
        [Tooltip("O giro da moldura (graus no Y): o da casa.")] public float giro;
        [Tooltip("A mata na moldura (x, z, largura, fundo), em m.")] public Rect area = new Rect(-20f, 4f, 40f, 34f);
        [Tooltip("O meio da clareira na moldura (x, z).")] public Vector2 clareira = new Vector2(2f, 18f);
        [Tooltip("O raio da clareira (m): dali a mais 2 m, a mata volta.")] public float raioDaClareira = 4.5f;
        [Tooltip("A trilha na moldura: os pontos da linha quebrada (x, z).")] public Vector2[] trilha = System.Array.Empty<Vector2>();
        [Tooltip("A largura da trilha (m).")] public float larguraDaTrilha = 1.4f;
        [Tooltip("Os pés das árvores na moldura (x, z): as folhas enchem embaixo das copas.")] public Vector2[] arvores = System.Array.Empty<Vector2>();
        [Tooltip("O raio das copas (m).")] public float raioDaCopa = 4.5f;
        [Tooltip("Os troncos caídos na moldura: (x0, z0, x1, z1) as pontas.")] public Vector4[] troncos = System.Array.Empty<Vector4>();
        [Tooltip("A borda da mata em que as folhas e o mato somem (m).")] public float borda = 2f;

        float _cos = 1f, _sin;
        Rect _limites;

        /// <summary>Recalcula o giro e os limites no mundo (depois de mudar os campos).</summary>
        public void Ajustar()
        {
            float g = giro * Mathf.Deg2Rad;
            _cos = Mathf.Cos(g);
            _sin = Mathf.Sin(g);
            // a caixa no mundo do retângulo girado (os 4 cantos)
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                var p = NoMundo((i & 1) == 0 ? area.xMin : area.xMax, (i & 2) == 0 ? area.yMin : area.yMax);
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
                z0 = Mathf.Min(z0, p.y); z1 = Mathf.Max(z1, p.y);
            }
            _limites = Rect.MinMaxRect(x0, z0, x1, z1);
        }

        void OnEnable() => Ajustar();
        void OnValidate() => Ajustar();

        /// <summary>Um ponto da moldura (x, z) no mundo (x, z). O mesmo que Casa.TransformPoint(x, 0, D/2 + z).</summary>
        public Vector2 NoMundo(float x, float z) => new Vector2(origem.x + x * _cos + z * _sin, origem.z - x * _sin + z * _cos);

        /// <summary>Um ponto do mundo (x, z) na moldura da mata (x, z).</summary>
        public Vector2 NaMoldura(float x, float z)
        {
            float dx = x - origem.x, dz = z - origem.z;
            return new Vector2(dx * _cos - dz * _sin, dx * _sin + dz * _cos);
        }

        /// <summary>O ponto do mundo está na mata (no retângulo).</summary>
        public bool NaMata(float x, float z) => area.Contains(NaMoldura(x, z));

        // ------------------------------------------------------------------ as máscaras (na moldura)

        // 1 no meio da mata, 0 na beira do retângulo (some em "borda" m)
        float Borda(Vector2 m)
        {
            float e = Mathf.Min(Mathf.Min(m.x - area.xMin, area.xMax - m.x), Mathf.Min(m.y - area.yMin, area.yMax - m.y));
            return borda > 0f ? Mathf.Clamp01(e / borda) : (e >= 0f ? 1f : 0f);
        }

        float NaClareira(Vector2 m) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(((m - clareira).magnitude - raioDaClareira) / 2f));

        float NaTrilha(Vector2 m)
        {
            if (trilha == null || trilha.Length < 2) return 0f;
            float d2 = float.MaxValue;
            for (int i = 0; i + 1 < trilha.Length; i++) d2 = Mathf.Min(d2, DistanciaAoSegmento2(m, trilha[i], trilha[i + 1]));
            float meia = larguraDaTrilha * 0.5f, d = Mathf.Sqrt(d2);
            // o miolo inteiro, a beira de meio metro
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - meia * 0.5f) / (meia * 0.5f + 0.5f)));
        }

        float SobAsCopas(Vector2 m)
        {
            float maior = 0f, r = Mathf.Max(raioDaCopa, 0.5f);
            if (arvores != null)
                foreach (var a in arvores)
                {
                    float d = (m - a).magnitude;
                    if (d < r) maior = Mathf.Max(maior, 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - r * 0.35f) / (r * 0.65f))));
                }
            if (troncos != null)
                foreach (var t in troncos)
                {
                    float d = Mathf.Sqrt(DistanciaAoSegmento2(m, new Vector2(t.x, t.y), new Vector2(t.z, t.w)));
                    if (d < 1.5f) maior = Mathf.Max(maior, 0.8f * (1f - d / 1.5f));
                }
            return maior;
        }

        static float DistanciaAoSegmento2(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (p - (a + ab * t)).sqrMagnitude;
        }

        /// <summary>
        /// Os pesos do Chao.shader num ponto do mundo (a cor do vértice: R a grama seca, G a terra, B o cascalho, A as folhas
        /// mortas; o shader divide pela soma): as folhas embaixo das copas, a grama seca na clareira e na borda (para
        /// emendar com o chão de grama de fora), a terra na trilha.
        /// </summary>
        public Color PesosDoChao(float x, float z)
        {
            var m = NaMoldura(x, z);
            float borda = Borda(m), clar = NaClareira(m), trilhaAqui = NaTrilha(m), copas = SobAsCopas(m);
            float r = 0.08f + clar * 1.1f + (1f - borda) * 0.9f;
            float g = 0.22f + trilhaAqui * 2.2f + (1f - clar) * 0.1f;
            float a = (0.25f + 0.85f * copas) * (1f - 0.85f * clar) * (1f - trilhaAqui);
            return new Color(r, g, 0.03f, a);
        }

        // ------------------------------------------------------------------ o IChaoDasCamadas

        int IChaoDaGrama.Semente => semente;
        Rect IChaoDaGrama.Limites => _limites;
        bool IChaoDaGrama.SeguroEmThreads => true;

        /// <summary>A grama densa do jogo: só na clareira (rala onde a trilha passa).</summary>
        public float Grama(float x, float z)
        {
            var m = NaMoldura(x, z);
            if (!area.Contains(m)) return 0f;
            return NaClareira(m) * (1f - 0.75f * NaTrilha(m)) * Borda(m);
        }

        /// <summary>
        /// O aberto: 1 na clareira, 0,8 no meio da trilha, 0,08 na mata, e volta a 1 nos <see cref="borda"/> m da beira do
        /// retângulo (06/12/2026, a revisão: o mato, que vem de 1 - clareira, sumia numa linha reta seca na beira, inclusive a
        /// 4 m da parede de trás da casa; agora some aos poucos, como as folhas). As flores (a fonte Clareira) passam a
        /// poder nascer na orla, como o dente-de-leão na beira da mata.
        /// </summary>
        public float Clareira(float x, float z)
        {
            var m = NaMoldura(x, z);
            if (!area.Contains(m)) return 1f;
            float c = 0.08f + 0.92f * NaClareira(m);
            c = Mathf.Lerp(1f, c, Borda(m));
            return Mathf.Max(c, 0.8f * NaTrilha(m));
        }

        public float Altura(float x, float z) => altura;

        public void AlturaENormal(float x, float z, out float alturaAqui, out Vector3 normal)
        {
            alturaAqui = altura;
            normal = Vector3.up;
        }

        /// <summary>As folhas caídas: cheias embaixo das copas e na volta dos troncos, ralas na clareira, nada na trilha.</summary>
        public float Folhas(float x, float z)
        {
            var m = NaMoldura(x, z);
            if (!area.Contains(m)) return 0f;
            float base_ = Mathf.Lerp(0.45f, 1f, SobAsCopas(m));
            return Mathf.Clamp01(base_ * (1f - 0.8f * NaClareira(m)) * (1f - NaTrilha(m)) * Borda(m));
        }
    }
}
