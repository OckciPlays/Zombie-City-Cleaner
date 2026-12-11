using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// A árvore se parte no corte do machado (05/12/2026, a pedido: "a árvore vai se quebrar onde batemos realmente";
    /// Docs/30-O-Machado-na-Madeira.md). A malha do pinheiro (a do LOD0 e a do LOD1, legíveis, numa submalha só: a casca e as
    /// cartas dos galhos, Mundo/Floresta/PinheiroRealista.cs) é cortada num plano em pé no eixo dela (y = h, no espaço da
    /// malha), sem mexer no asset (que todos os pinheiros usam):
    /// <list type="bullet">
    /// <item>fica a parte de baixo (o toco, com a casca e o tom da própria árvore) ou a de cima (a que cai e vira toras);</item>
    /// <item>os triângulos que atravessam o plano são aparados (a cor, a UV e a normal no meio);</item>
    /// <item>onde a casca (a cor A = 0) cruza o plano, a borda vira uma tampa de madeira (a submalha 1), com os anéis, num
    /// material à parte; as cartas dos galhos (A = 1) são só aparadas.</item>
    /// </list>
    /// </summary>
    public static class CorteNoPinheiro
    {
        // os tocos de cada malha e altura (de 2 em 2 cm): muitas árvores iguais cortadas na mesma altura usam o mesmo
        static readonly Dictionary<(Mesh, int), Mesh> _tocos = new Dictionary<(Mesh, int), Mesh>();
        static Material _tampa;
        static Texture2D _aneis;

        /// <summary>O toco (a parte de baixo, com a tampa em cima) da malha cortada a 'h' m do pé (no espaço da malha), do cache.</summary>
        public static Mesh Toco(Mesh fonte, float h)
        {
            if (fonte == null) return null;
            var chave = (fonte, Mathf.RoundToInt(h * 50f));
            if (_tocos.TryGetValue(chave, out var m) && m != null) return m;
            m = Cortar(fonte, chave.Item2 / 50f, false, fonte.name + " (toco)");
            if (m != null)
            {
                SemBalanco(m, true);   // (o toco não balança no vento)
                m.UploadMeshData(true);
            }
            _tocos[chave] = m;
            return m;
        }

        /// <summary>
        /// Tira o balanço do vento da malha (Shaders/ArvoreRealista.shader: o R da cor do vértice é o balanço da árvore pela
        /// altura, o B o tremor das pontas das cartas): o toco não balança, e a árvore deitada também não (o tremor das pontas
        /// fica, se 'tremor' for falso).
        /// </summary>
        public static void SemBalanco(Mesh m, bool tremor)
        {
            if (m == null) return;
            var cores = m.colors32;
            for (int i = 0; i < cores.Length; i++)
            {
                cores[i].r = 0;
                if (tremor) cores[i].b = 0;
            }
            m.colors32 = cores;
        }

        /// <summary>
        /// A malha cortada no plano y = h (no espaço da malha): a parte de cima ('ficaEmCima') ou a de baixo, com a tampa de
        /// madeira na submalha 1. Nova a cada chamada: quem pede destrói. Null se a malha não puder ser lida.
        /// </summary>
        public static Mesh Cortar(Mesh fonte, float h, bool ficaEmCima, string nome)
        {
            if (fonte == null || !fonte.isReadable) return null;
            var pos = fonte.vertices;
            int nv = pos.Length;
            if (nv == 0) return null;
            var nor = fonte.normals;
            var tan = fonte.tangents;
            var cor = fonte.colors32;
            var uv = fonte.uv;
            bool temN = nor.Length == nv, temT = tan.Length == nv, temC = cor.Length == nv, temU = uv.Length == nv;
            var tri = fonte.triangles;
            float lado = ficaEmCima ? 1f : -1f;
            float S(int i) => (pos[i].y - h) * lado;   // >= 0: fica

            var v = new List<Vector3>(nv);
            var n = new List<Vector3>(nv);
            var t = new List<Vector4>(nv);
            var c = new List<Color32>(nv);
            var u = new List<Vector2>(nv);
            var arvore = new List<int>(tri.Length);
            var mapa = new int[nv];
            for (int i = 0; i < nv; i++) mapa[i] = -1;
            var noMeio = new Dictionary<long, int>();
            var bordas = new List<(Vector3, Vector3)>();

            int Original(int i)
            {
                if (mapa[i] >= 0) return mapa[i];
                mapa[i] = v.Count;
                v.Add(pos[i]);
                n.Add(temN ? nor[i] : Vector3.up);
                t.Add(temT ? tan[i] : new Vector4(1f, 0f, 0f, 1f));
                c.Add(temC ? cor[i] : new Color32(0, 0, 0, 255));
                u.Add(temU ? uv[i] : Vector2.zero);
                return mapa[i];
            }
            // o ponto do plano na aresta a-b (o mesmo para os dois triângulos que dividem a aresta)
            int Meio(int a, int b)
            {
                long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (noMeio.TryGetValue(k, out int j)) return j;
                float sa = pos[a].y - h, sb = pos[b].y - h;
                float f = Mathf.Abs(sa - sb) > 1e-9f ? sa / (sa - sb) : 0.5f;
                j = v.Count;
                v.Add(Vector3.Lerp(pos[a], pos[b], f));
                n.Add(temN ? Vector3.Lerp(nor[a], nor[b], f).normalized : Vector3.up);
                t.Add(temT ? Vector4.Lerp(tan[a], tan[b], f) : new Vector4(1f, 0f, 0f, 1f));
                c.Add(temC ? Color32.Lerp(cor[a], cor[b], f) : new Color32(0, 0, 0, 255));
                u.Add(temU ? Vector2.Lerp(uv[a], uv[b], f) : Vector2.zero);
                noMeio[k] = j;
                return j;
            }

            var poli = new List<int>(4);
            var cortes = new List<int>(2);
            for (int k = 0; k + 2 < tri.Length; k += 3)
            {
                int i0 = tri[k], i1 = tri[k + 1], i2 = tri[k + 2];
                bool d0 = S(i0) >= 0f, d1 = S(i1) >= 0f, d2 = S(i2) >= 0f;
                if (d0 && d1 && d2)
                {
                    arvore.Add(Original(i0));
                    arvore.Add(Original(i1));
                    arvore.Add(Original(i2));
                    continue;
                }
                if (!d0 && !d1 && !d2) continue;
                // aparado (Sutherland-Hodgman no triângulo): os cantos que ficam e os pontos do plano, na ordem
                poli.Clear();
                cortes.Clear();
                int[] ids = { i0, i1, i2 };
                bool[] dentro = { d0, d1, d2 };
                for (int e = 0; e < 3; e++)
                {
                    int a = ids[e], b = ids[(e + 1) % 3];
                    if (dentro[e]) poli.Add(Original(a));
                    if (dentro[e] != dentro[(e + 1) % 3])
                    {
                        int m = Meio(a, b);
                        poli.Add(m);
                        cortes.Add(m);
                    }
                }
                for (int e = 1; e + 1 < poli.Count; e++)
                {
                    arvore.Add(poli[0]);
                    arvore.Add(poli[e]);
                    arvore.Add(poli[e + 1]);
                }
                // a borda da casca (a cor A = 0: o tronco e os tocos dos galhos) vira a tampa
                bool casca = !temC || (cor[i0].a < 128 && cor[i1].a < 128 && cor[i2].a < 128);
                if (casca && cortes.Count == 2) bordas.Add((v[cortes[0]], v[cortes[1]]));
            }

            var tampa = new List<int>();
            Tampas(bordas, ficaEmCima ? Vector3.down : Vector3.up, v, n, t, c, u, tampa);

            var malha = new Mesh { name = nome };
            if (v.Count > 65000) malha.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            malha.SetVertices(v);
            malha.SetNormals(n);
            malha.SetTangents(t);
            malha.SetColors(c);
            malha.SetUVs(0, u);
            malha.subMeshCount = 2;
            malha.SetTriangles(arvore, 0);
            malha.SetTriangles(tampa, 1);
            malha.RecalculateBounds();
            return malha;
        }

        // as tampas: as bordas soltas viram laços (os pontos iguais grudados), e cada laço vira um leque a partir do meio dele,
        // virado para 'normal'; a UV é a do plano, com o meio no centro da textura dos anéis
        static void Tampas(List<(Vector3, Vector3)> bordas, Vector3 normal, List<Vector3> v, List<Vector3> n, List<Vector4> t,
                           List<Color32> c, List<Vector2> u, List<int> tampa)
        {
            if (bordas.Count < 3) return;
            long Chave(Vector3 p) => ((long)Mathf.RoundToInt(p.x * 5000f) & 0xFFFFF) << 40 | ((long)Mathf.RoundToInt(p.z * 5000f) & 0xFFFFF) << 20 | ((long)Mathf.RoundToInt(p.y * 5000f) & 0xFFFFF);
            var pontos = new Dictionary<long, Vector3>();
            var vizinhos = new Dictionary<long, List<long>>();
            void Ligar(long a, long b)
            {
                if (!vizinhos.TryGetValue(a, out var l)) vizinhos[a] = l = new List<long>(2);
                if (!l.Contains(b)) l.Add(b);
            }
            foreach (var (a, b) in bordas)
            {
                long ka = Chave(a), kb = Chave(b);
                if (ka == kb) continue;
                pontos[ka] = a;
                pontos[kb] = b;
                Ligar(ka, kb);
                Ligar(kb, ka);
            }
            var visto = new HashSet<long>();
            var laco = new List<Vector3>();
            foreach (var inicio in vizinhos.Keys)
            {
                if (visto.Contains(inicio)) continue;
                // anda pelo laço (ou pela corrente, se ficar aberto)
                laco.Clear();
                long atual = inicio, antes = long.MinValue;
                while (atual != long.MinValue && visto.Add(atual))
                {
                    laco.Add(pontos[atual]);
                    long proximo = long.MinValue;
                    foreach (var k in vizinhos[atual])
                        if (k != antes && !visto.Contains(k)) { proximo = k; break; }
                    antes = atual;
                    atual = proximo;
                }
                if (laco.Count < 3) continue;
                var meio = Vector3.zero;
                foreach (var p in laco) meio += p;
                meio /= laco.Count;
                float raio = 0.01f;
                foreach (var p in laco) raio = Mathf.Max(raio, new Vector2(p.x - meio.x, p.z - meio.z).magnitude);
                Vector2 Uv(Vector3 p) => new Vector2(0.5f + (p.x - meio.x) / (2f * raio), 0.5f + (p.z - meio.z) / (2f * raio));
                int m0 = v.Count;
                v.Add(meio); n.Add(normal); t.Add(new Vector4(1f, 0f, 0f, 1f)); c.Add(new Color32(0, 0, 0, 0)); u.Add(Uv(meio));
                foreach (var p in laco)
                {
                    v.Add(p); n.Add(normal); t.Add(new Vector4(1f, 0f, 0f, 1f)); c.Add(new Color32(0, 0, 0, 0)); u.Add(Uv(p));
                }
                for (int i = 0; i < laco.Count; i++)
                {
                    int a = m0 + 1 + i, b = m0 + 1 + (i + 1) % laco.Count;
                    // virado para a normal (para quem olha de fora do toco, ou de baixo da parte que cai)
                    if (Vector3.Dot(Vector3.Cross(v[a] - v[m0], v[b] - v[m0]), normal) >= 0f) tampa.AddRange(new[] { m0, a, b });
                    else tampa.AddRange(new[] { m0, b, a });
                }
            }
        }

        /// <summary>O material da madeira do corte (a tampa do toco e da parte de cima): os anéis, dos dois lados.</summary>
        public static Material Tampa
        {
            get
            {
                if (_tampa != null) return _tampa;
                _tampa = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Madeira do corte (anéis)" };
                _tampa.SetTexture("_BaseMap", Aneis());
                _tampa.SetColor("_BaseColor", Color.white);
                _tampa.SetFloat("_Smoothness", 0.06f);
                _tampa.SetFloat("_Cull", 0f);
                _tampa.doubleSidedGI = true;
                return _tampa;
            }
        }

        // os anéis da madeira nova (o pinheiro por dentro: um creme amarelado), com o miolo mais escuro, os anéis tortos de
        // leve e a casca escura na borda; feita uma vez, no jogo
        static Texture2D Aneis()
        {
            if (_aneis != null) return _aneis;
            const int N = 256;
            _aneis = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Anéis da madeira", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            var clara = new Color(0.86f, 0.71f, 0.49f);
            var anel = new Color(0.70f, 0.53f, 0.33f);
            var casca = new Color(0.30f, 0.21f, 0.14f);
            var rnd = new System.Random(1205);
            float f1 = (float)rnd.NextDouble() * 6.28f, f2 = (float)rnd.NextDouble() * 6.28f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Atan2(dy, dx);
                    float torto = d * (1f + 0.035f * Mathf.Sin(a * 3f + f1) + 0.02f * Mathf.Sin(a * 7f + f2));
                    float r = torto * 11f;
                    float k = Mathf.Repeat(r, 1f);
                    float faixa = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.95f, k)) * (1f - Mathf.InverseLerp(0.95f, 1f, k));
                    var col = Color.Lerp(clara, anel, faixa * 0.75f);
                    col *= Mathf.Lerp(0.82f, 1f, Mathf.InverseLerp(0f, 0.25f, d));   // o miolo mais escuro
                    // a casca na borda (o laço é um polígono: no meio dos lados ele fica a ~0,87 do canto)
                    col = Color.Lerp(col, casca, Mathf.InverseLerp(0.82f, 0.93f, d));
                    // um pouco de fibra (o ruído fino)
                    float ruido = Mathf.PerlinNoise(x * 0.35f, y * 0.06f) * 0.08f - 0.04f;
                    col.r += ruido; col.g += ruido; col.b += ruido * 0.7f;
                    px[y * N + x] = col;
                }
            _aneis.SetPixels32(px);
            _aneis.Apply(true, true);
            return _aneis;
        }
    }
}
