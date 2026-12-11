using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// As camadas do chão da mata (06/12/2026, Docs/31-A-Vegetacao-Nova.md, "Etapa 4"): as folhas caídas, o mato e as flores
    /// do catálogo (<see cref="VegetacaoDaMata.camadas"/>), desenhados em instâncias como a <see cref="GramaDensa"/> (que não
    /// muda): células de 8 m sorteadas quando a câmera chega perto e esquecidas quando se afasta, montadas fora da thread
    /// principal quando o chão é seguro, listas reaproveitadas, revisão a cada 2 m ou meio segundo, o teste da vista por
    /// célula e o Graphics.RenderMeshInstanced em lotes de 1023.
    /// O que muda da grama:
    /// <list type="bullet">
    /// <item>todas as camadas numa passada só por célula; por camada e por peça uma lista de matrizes, e cada submalha da
    /// peça com o seu material (o alho tem as folhas e o caule);</item>
    /// <item>cada camada sorteia as suas posições: a semente é a do chão ^ (o sal da camada x 104729), sem repetir os tufos da
    /// grama nem as outras camadas; cada candidato tem o seu próprio sorteio, e a densidade menor (a Média e a Baixa)
    /// só tira peças: a Baixa mostra uma parte das peças da Alta, nos mesmos lugares;</item>
    /// <item>a densidade vem da fonte da camada (<see cref="FonteDaCamada"/>: a grama, as folhas, a mata ou o aberto), com o
    /// mínimo, e as manchas (um ruído de valor do tamanho da mancha) juntam as flores em grupos;</item>
    /// <item>o piscar das folhas (o z-fighting das peças chatas no plano do chão): a peça deita na normal do chão
    /// (<see cref="CamadaRasteira.deitaNaNormal"/>) e SOBE por ela o <see cref="CamadaRasteira.ergue"/> mais o degrau x
    /// (i % 4), para nenhuma folha ficar no plano do chão nem no da vizinha. NUNCA afunda (a grama afunda 3 cm; aqui não).
    /// A normal vem de uma grade de 5x5 por célula (o <see cref="IChaoDasCamadas.AlturaENormal"/> só 25 vezes por célula),
    /// interpolada; a altura, pelo <see cref="IChaoDaGrama.Altura"/> de cada peça (a grade erraria nas lombadas);</item>
    /// <item>o alcance e a densidade da qualidade (<see cref="fatorDeAlcance"/> e <see cref="fatorDeDensidade"/>, postos por
    /// quem é dono da cena com o UI.Graficos.Rasteiras: este assembly não enxerga o UI), e <see cref="soPerto"/> no carro
    /// (as folhas só até 10 m);</item>
    /// <item><see cref="semCorrecao"/>, para comparar o piscar: sem subir, sem degrau e sem o Offset do shader.</item>
    /// </list>
    /// O vento vem do global _ZccVento do shader (quem escreve é a mata/o clima): aqui não se mexe nele.
    /// </summary>
    [ExecuteAlways]
    public class CamadasDoChao : MonoBehaviour
    {
        [Tooltip("O catálogo da vegetação nova (as camadas, as peças e os materiais).")] public VegetacaoDaMata catalogo;
        [Tooltip("O alcance da qualidade (vezes o de cada camada): 1 na Alta e na Ultra, 0,65 na Média, 0,4 na Baixa.")]
        public float fatorDeAlcance = 1f;
        [Tooltip("A densidade da qualidade (vezes a de cada camada): 1 na Alta e na Ultra, 0,75 na Média, 0,5 na Baixa.")]
        public float fatorDeDensidade = 1f;
        [Tooltip("No carro: as camadas que sobem do chão (as folhas) só até 10 m.")] public bool soPerto;
        [Tooltip("O teste do piscar: as peças no plano do chão (sem subir, sem degrau, sem o Offset do shader).")] public bool semCorrecao;
        [Tooltip("Mostra as instâncias e as células no canto da tela (no Play).")] public bool resumoNaTela;

        /// <summary>O lado da célula (m), o mesmo da grama.</summary>
        public const float LadoDaCelula = 8f;
        /// <summary>No carro (<see cref="soPerto"/>), até onde vão as camadas que sobem do chão (m).</summary>
        public const float AlcanceNoCarro = 10f;
        const int MaxMontando = 12, MaxMontarPorQuadro = 16, PassosDaGrade = 4;
        const float PassoDaGrade = LadoDaCelula / PassosDaGrade;
        /// <summary>A inclinação sorteada de cada peça (tan 3°), menor nas que deitam na normal.</summary>
        const float Inclinacao = 0.0524f;

        // ------------------------------------------------------------------ a receita (o catálogo em números)

        /// <summary>
        /// As camadas do catálogo copiadas em números, para a montagem fora da thread principal (sem tocar nos objetos da
        /// Unity) e para os testes sem cena. Cada peça de cada camada é um "lugar" (a lista de matrizes dela na célula); as
        /// peças sem malha ou sem material ficam com peso 0 (nunca sorteadas).
        /// </summary>
        public sealed class Receita
        {
            /// <summary>Quantas camadas.</summary>
            public readonly int Camadas;
            /// <summary>Quantos lugares (as peças de todas as camadas).</summary>
            public readonly int Lugares;
            /// <summary>O primeiro lugar de cada camada (o lugar da peça p da camada k é Inicio[k] + p).</summary>
            public readonly int[] Inicio;
            /// <summary>A camada de cada lugar.</summary>
            public readonly int[] CamadaDoLugar;
            /// <summary>A malha e os materiais de cada lugar (só na thread principal, para o desenho).</summary>
            public readonly Mesh[] Malhas;
            public readonly Material[][] Materiais;
            /// <summary>Até onde cada camada aparece (m), sem o fator da qualidade.</summary>
            public readonly float[] Alcance;
            /// <summary>Se a camada sobe do chão (as folhas: o <see cref="soPerto"/> vale para ela).</summary>
            public readonly bool[] Sobe;
            /// <summary>Se a camada faz sombra.</summary>
            public readonly bool[] Sombra;
            /// <summary>Se veio sem a correção do piscar.</summary>
            public readonly bool SemCorrecao;
            /// <summary>O fator de densidade com que foi feita.</summary>
            public readonly float FatorDeDensidade;

            internal readonly int[] Candidatos;
            internal readonly FonteDaCamada[] Fonte;
            internal readonly float[] Minimo, TamanhoDaMancha, Deita, ErgueDe, ErgueAte, Degrau, Extensao;
            internal readonly bool[] Manchas;
            internal readonly int[] Sal;
            internal readonly float[] PesoAcumulado;   // por lugar, de 0 a 1 dentro da camada (0 em toda a camada: nada)
            internal readonly Vector2[] Escala;        // por lugar
            internal readonly bool[] Ativa;

            /// <summary>
            /// A receita das camadas. <paramref name="exigirMalha"/>: as peças sem malha ou sem material não entram (no jogo;
            /// nos testes, sem malhas, entram todas). Chamar na thread principal quando <paramref name="exigirMalha"/>.
            /// </summary>
            public Receita(CamadaRasteira[] camadas, float fatorDeDensidade, bool semCorrecao, bool exigirMalha)
            {
                camadas ??= System.Array.Empty<CamadaRasteira>();
                Camadas = camadas.Length;
                SemCorrecao = semCorrecao;
                FatorDeDensidade = Mathf.Max(fatorDeDensidade, 0f);
                Inicio = new int[Camadas + 1];
                int lugares = 0;
                for (int k = 0; k < Camadas; k++)
                {
                    Inicio[k] = lugares;
                    lugares += camadas[k]?.pecas?.Length ?? 0;
                }
                Inicio[Camadas] = lugares;
                Lugares = lugares;
                CamadaDoLugar = new int[lugares];
                Malhas = new Mesh[lugares];
                Materiais = new Material[lugares][];
                PesoAcumulado = new float[lugares];
                Escala = new Vector2[lugares];
                Alcance = new float[Camadas];
                Sobe = new bool[Camadas];
                Sombra = new bool[Camadas];
                Candidatos = new int[Camadas];
                Fonte = new FonteDaCamada[Camadas];
                Minimo = new float[Camadas];
                TamanhoDaMancha = new float[Camadas];
                Deita = new float[Camadas];
                ErgueDe = new float[Camadas];
                ErgueAte = new float[Camadas];
                Degrau = new float[Camadas];
                Extensao = new float[Camadas];
                Manchas = new bool[Camadas];
                Sal = new int[Camadas];
                Ativa = new bool[Camadas];
                for (int k = 0; k < Camadas; k++)
                {
                    var c = camadas[k];
                    if (c == null) continue;
                    Alcance[k] = Mathf.Max(c.alcance, 0f);
                    float de = Mathf.Max(c.ergue.x, 0f), ate = Mathf.Max(c.ergue.y, de);
                    Sobe[k] = ate > 0f;
                    Sombra[k] = c.sombra;
                    Fonte[k] = c.fonte;
                    Minimo[k] = c.minimo;
                    Manchas[k] = c.manchas;
                    TamanhoDaMancha[k] = Mathf.Max(c.tamanhoDaMancha, 0.5f);
                    Deita[k] = Mathf.Clamp01(c.deitaNaNormal);
                    ErgueDe[k] = semCorrecao ? 0f : de;
                    ErgueAte[k] = semCorrecao ? 0f : ate;
                    Degrau[k] = semCorrecao ? 0f : Mathf.Max(c.degrau, 0f);
                    Sal[k] = c.sal;
                    // os candidatos com a densidade cheia: o fator só tira (a Baixa é uma parte da Alta)
                    Candidatos[k] = Mathf.RoundToInt(LadoDaCelula * LadoDaCelula * Mathf.Max(c.densidade, 0f));
                    float total = 0f, extensao = 0f;
                    int n = c.pecas?.Length ?? 0;
                    for (int p = 0; p < n; p++)
                    {
                        int l = Inicio[k] + p;
                        var peca = c.pecas[p];
                        CamadaDoLugar[l] = k;
                        if (peca == null) continue;
                        Malhas[l] = peca.malha;
                        Materiais[l] = peca.materiais ?? System.Array.Empty<Material>();
                        Escala[l] = peca.escala;
                        bool serve = peca.peso > 0f;
                        if (exigirMalha) serve &= peca.malha != null && TemMaterial(peca.materiais);
                        if (!serve) continue;
                        total += peca.peso;
                        PesoAcumulado[l] = total;
                        // o tamanho da peça para a caixa da célula (sem a malha, nos testes: 1,5 m)
                        float tam = 1.5f;
                        if (exigirMalha) { var b = peca.malha.bounds; tam = Mathf.Max(b.extents.magnitude + b.center.magnitude, 0.05f); }
                        extensao = Mathf.Max(extensao, tam * Mathf.Max(Mathf.Max(peca.escala.x, peca.escala.y), 0.01f));
                    }
                    Extensao[k] = extensao + ate + Mathf.Max(c.degrau, 0f) * 3f;
                    Ativa[k] = total > 0f && Candidatos[k] > 0;
                    if (total > 0f)
                        for (int p = 0; p < n; p++)
                        {
                            int l = Inicio[k] + p;
                            PesoAcumulado[l] = PesoAcumulado[l] > 0f ? PesoAcumulado[l] / total : 0f;
                        }
                }
            }

            static bool TemMaterial(Material[] m)
            {
                if (m == null) return false;
                foreach (var x in m)
                    if (x != null) return true;
                return false;
            }
        }

        /// <summary>Uma célula montada: as matrizes de cada lugar (peça) e a caixa de todas.</summary>
        public sealed class CelulaMontada
        {
            /// <summary>As matrizes de cada lugar da <see cref="Receita"/> (a lista vazia compartilhada quando não há peça).</summary>
            public List<Matrix4x4>[] Listas;
            /// <summary>Quantas peças de cada camada.</summary>
            public int[] PorCamada;
            /// <summary>A caixa de todas as peças (para o teste da vista).</summary>
            public Bounds Caixa;
            public int Cx, Cz;
            internal int QuadroVisto = -1;
            internal bool Visivel;

            /// <summary>Quantas peças ao todo.</summary>
            public int Total
            {
                get
                {
                    int n = 0;
                    if (PorCamada != null) foreach (var x in PorCamada) n += x;
                    return n;
                }
            }
        }

        // ------------------------------------------------------------------ as listas reaproveitadas (como na grama)

        static readonly Stack<List<Matrix4x4>> _monte = new Stack<List<Matrix4x4>>();
        static readonly List<Matrix4x4> Vazia = new List<Matrix4x4>(0);

        static List<Matrix4x4> PegarLista()
        {
            List<Matrix4x4> l = null;
            lock (_monte)
                if (_monte.Count > 0) l = _monte.Pop();
            if (l == null) return new List<Matrix4x4>(64);
            l.Clear();
            return l;
        }

        static void DevolverLista(List<Matrix4x4> l)
        {
            if (l == null || ReferenceEquals(l, Vazia)) return;
            lock (_monte)
                if (_monte.Count < 8192) _monte.Push(l);
        }

        static void Devolver(CelulaMontada c)
        {
            if (c?.Listas == null) return;
            foreach (var l in c.Listas) DevolverLista(l);
            c.Listas = null;
        }

        // ------------------------------------------------------------------ a montagem (pura, segura em threads)

        /// <summary>
        /// As peças de uma célula (cx, cz) de todas as camadas da receita, sempre as mesmas para o mesmo chão e a mesma
        /// receita. Pura: só lê o chão e a receita (roda nas threads quando o chão é seguro). Para os testes, também.
        /// </summary>
        public static CelulaMontada MontarCelula(IChaoDasCamadas chao, Receita receita, int cx, int cz)
        {
            var cel = new CelulaMontada
            {
                Cx = cx,
                Cz = cz,
                Listas = new List<Matrix4x4>[receita.Lugares],
                PorCamada = new int[receita.Camadas],
            };
            for (int l = 0; l < receita.Lugares; l++) cel.Listas[l] = Vazia;
            float x0 = cx * LadoDaCelula, z0 = cz * LadoDaCelula;
            var limites = chao.Limites;
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            // a grade das normais (5x5, de 2 em 2 m), só se alguma camada tiver candidatos
            Vector3[] grade = null;
            for (int k = 0; k < receita.Camadas; k++)
            {
                if (!receita.Ativa[k]) continue;
                if (grade == null)
                {
                    grade = new Vector3[(PassosDaGrade + 1) * (PassosDaGrade + 1)];
                    for (int j = 0; j <= PassosDaGrade; j++)
                    for (int i = 0; i <= PassosDaGrade; i++)
                    {
                        chao.AlturaENormal(x0 + i * PassoDaGrade, z0 + j * PassoDaGrade, out _, out var nn);
                        grade[j * (PassosDaGrade + 1) + i] = nn.sqrMagnitude > 1e-8f ? nn.normalized : Vector3.up;
                    }
                }
                uint semeCamada = (uint)(chao.Semente ^ (receita.Sal[k] * 104729));
                uint semeCelula = Misturar(semeCamada, (uint)cx, (uint)cz);
                float fator = receita.FatorDeDensidade, deita = receita.Deita[k];
                float inclina = Inclinacao * (1f - 0.7f * deita);
                int ini = receita.Inicio[k], fim = receita.Inicio[k + 1], postas = 0;
                float extensao = receita.Extensao[k];
                for (int i = 0; i < receita.Candidatos[k]; i++)
                {
                    // um sorteio por candidato: a densidade menor só tira peças, sem mexer nas outras
                    var r = new Sorteio(Misturar(semeCelula, (uint)i, 0x68E31DA4u));
                    float x = x0 + r.Proximo() * LadoDaCelula, z = z0 + r.Proximo() * LadoDaCelula;
                    float aceita = r.Proximo();
                    if (!limites.Contains(new Vector2(x, z))) continue;
                    float fonte = Mathf.Clamp01(Fonte(chao, receita.Fonte[k], x, z));
                    if (fonte <= 0f || fonte < receita.Minimo[k]) continue;
                    float chance = fonte * fator;
                    if (receita.Manchas[k]) chance *= Mancha(semeCamada, x, z, receita.TamanhoDaMancha[k]);
                    if (aceita >= chance) continue;
                    // a peça (pelo peso)
                    float qual = r.Proximo();
                    int lugar = -1;
                    for (int l = ini; l < fim; l++)
                        if (receita.PesoAcumulado[l] > 0f && qual <= receita.PesoAcumulado[l]) { lugar = l; break; }
                    if (lugar < 0)
                        for (int l = fim - 1; l >= ini; l--)
                            if (receita.PesoAcumulado[l] > 0f) { lugar = l; break; }
                    if (lugar < 0) continue;
                    var esc = receita.Escala[lugar];
                    float s = esc.x + r.Proximo() * (esc.y - esc.x);
                    float sy = s * (1f + (r.Proximo() - 0.5f) * 0.2f * (1f - deita));
                    float giro = r.Proximo() * Mathf.PI * 2f;
                    float tx = (r.Proximo() * 2f - 1f) * inclina, tz = (r.Proximo() * 2f - 1f) * inclina;
                    float ergue = receita.ErgueDe[k] + r.Proximo() * (receita.ErgueAte[k] - receita.ErgueDe[k]);
                    // sobe pela normal (nunca afunda): o ergue mais o degrau entre as que se cruzam
                    ergue += receita.Degrau[k] * (postas & 3);
                    var n = NormalNaGrade(grade, x0, z0, x, z);
                    float h = chao.Altura(x, z);
                    var pos = new Vector3(x, h, z) + n * ergue;
                    // o "cima" da peça: entre o do mundo e a normal, com a inclinação sorteada
                    var cima = Vector3.Lerp(Vector3.up, n, deita) + new Vector3(tx, 0f, tz);
                    cima.Normalize();
                    var frente = new Vector3(Mathf.Sin(giro), 0f, Mathf.Cos(giro));
                    frente -= cima * Vector3.Dot(frente, cima);
                    if (frente.sqrMagnitude < 1e-6f) frente = Vector3.forward;
                    frente.Normalize();
                    var direita = Vector3.Cross(cima, frente);
                    var m = new Matrix4x4();
                    m.SetColumn(0, new Vector4(direita.x * s, direita.y * s, direita.z * s, 0f));
                    m.SetColumn(1, new Vector4(cima.x * sy, cima.y * sy, cima.z * sy, 0f));
                    m.SetColumn(2, new Vector4(frente.x * s, frente.y * s, frente.z * s, 0f));
                    m.SetColumn(3, new Vector4(pos.x, pos.y, pos.z, 1f));
                    var lista = cel.Listas[lugar];
                    if (ReferenceEquals(lista, Vazia)) cel.Listas[lugar] = lista = PegarLista();
                    lista.Add(m);
                    postas++;
                    float e = extensao * Mathf.Max(s, sy);
                    min = Vector3.Min(min, pos - new Vector3(e, 0.1f, e));
                    max = Vector3.Max(max, pos + new Vector3(e, e, e));
                }
                cel.PorCamada[k] = postas;
            }
            if (min.x <= max.x) cel.Caixa = new Bounds((min + max) * 0.5f, max - min);
            else cel.Caixa = new Bounds(new Vector3(x0 + LadoDaCelula * 0.5f, 0f, z0 + LadoDaCelula * 0.5f), new Vector3(LadoDaCelula, 1f, LadoDaCelula));
            return cel;
        }

        /// <summary>Atalho dos testes: a célula das camadas (sem exigir malhas).</summary>
        public static CelulaMontada MontarCelula(IChaoDasCamadas chao, CamadaRasteira[] camadas, int cx, int cz, float fatorDeDensidade = 1f, bool semCorrecao = false)
            => MontarCelula(chao, new Receita(camadas, fatorDeDensidade, semCorrecao, false), cx, cz);

        static float Fonte(IChaoDasCamadas chao, FonteDaCamada fonte, float x, float z)
        {
            switch (fonte)
            {
                case FonteDaCamada.Grama: return chao.Grama(x, z);
                case FonteDaCamada.Folhas: return chao.Folhas(x, z);
                case FonteDaCamada.Mata: return 1f - chao.Clareira(x, z);
                case FonteDaCamada.Clareira: return chao.Clareira(x, z);
                default: return 0f;
            }
        }

        // a normal interpolada na grade de 5x5 da célula (sem grade: para cima)
        static Vector3 NormalNaGrade(Vector3[] grade, float x0, float z0, float x, float z)
        {
            if (grade == null) return Vector3.up;
            float u = Mathf.Clamp((x - x0) / PassoDaGrade, 0f, PassosDaGrade), v = Mathf.Clamp((z - z0) / PassoDaGrade, 0f, PassosDaGrade);
            int iu = Mathf.Min((int)u, PassosDaGrade - 1), iv = Mathf.Min((int)v, PassosDaGrade - 1);
            float fu = u - iu, fv = v - iv;
            const int L = PassosDaGrade + 1;
            var a = Vector3.LerpUnclamped(grade[iv * L + iu], grade[iv * L + iu + 1], fu);
            var b = Vector3.LerpUnclamped(grade[(iv + 1) * L + iu], grade[(iv + 1) * L + iu + 1], fu);
            var n = Vector3.LerpUnclamped(a, b, fv);
            return n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
        }

        /// <summary>
        /// As manchas (0 a 1): um ruído de valor do tamanho da mancha, puro (seguro em threads), afiado para as flores saírem
        /// em grupos (uns 40% do chão com alguma mancha) e não espalhadas por igual.
        /// </summary>
        public static float Mancha(uint semente, float x, float z, float tamanho)
        {
            float u = x / tamanho, v = z / tamanho;
            int iu = Mathf.FloorToInt(u), iv = Mathf.FloorToInt(v);
            float fu = u - iu, fv = v - iv;
            fu = fu * fu * (3f - 2f * fu);
            fv = fv * fv * (3f - 2f * fv);
            float a = Ruido(semente, iu, iv), b = Ruido(semente, iu + 1, iv);
            float c = Ruido(semente, iu, iv + 1), d = Ruido(semente, iu + 1, iv + 1);
            float n = Mathf.Lerp(Mathf.Lerp(a, b, fu), Mathf.Lerp(c, d, fu), fv);
            float m = Mathf.Clamp01((n - 0.45f) / 0.3f);
            return m * m * (3f - 2f * m);
        }

        static float Ruido(uint semente, int i, int j) => (Misturar(semente ^ 0x2545F491u, (uint)i, (uint)j) >> 8) * (1f / 16777216f);

        static uint Misturar(uint a, uint b, uint c)
        {
            uint h = a * 0x9E3779B1u;
            h ^= b * 0x85EBCA77u;
            h = (h << 13) | (h >> 19);
            h ^= c * 0xC2B2AE3Du;
            h ^= h >> 16;
            h *= 0x7FEB352Du;
            h ^= h >> 15;
            h *= 0x846CA68Bu;
            h ^= h >> 16;
            return h;
        }

        // o sorteio de cada candidato (xorshift, sem alocar: o System.Random da grama cria um array a cada célula)
        struct Sorteio
        {
            uint _s;
            public Sorteio(uint semente) { _s = semente != 0 ? semente : 0x9E3779B9u; }
            public float Proximo()
            {
                _s ^= _s << 13;
                _s ^= _s >> 17;
                _s ^= _s << 5;
                return (_s >> 8) * (1f / 16777216f);
            }
        }

        // ------------------------------------------------------------------ o componente

        readonly Dictionary<long, CelulaMontada> _celulas = new Dictionary<long, CelulaMontada>();
        readonly Dictionary<long, Task<CelulaMontada>> _montando = new Dictionary<long, Task<CelulaMontada>>();
        readonly List<long> _prontas = new List<long>();
        readonly List<long> _sobra = new List<long>();
        readonly Plane[] _planos = new Plane[6];
        Receita _receita;
        VegetacaoDaMata _catalogoDaReceita;
        CamadaRasteira[] _camadasDaReceita;
        // por camada: as células com peças dela dentro do alcance (revistas como na grama), o alcance do quadro, o bloco
        List<CelulaMontada>[] _ativas = System.Array.Empty<List<CelulaMontada>>();
        float[] _alcances = System.Array.Empty<float>();
        MaterialPropertyBlock[] _blocos = System.Array.Empty<MaterialPropertyBlock>();
        int[] _instanciasPorCamada = System.Array.Empty<int>();
        // por lugar: a lista do quadro
        List<Matrix4x4>[] _desenho = System.Array.Empty<List<Matrix4x4>>();
        Vector3 _onde = new Vector3(1e9f, 0f, 0f);
        float _quando = -1f, _fatorDoAlcance = -1f;
        bool _mudou = true, _soPertoAntes, _blocosSemCorrecao;
        IChaoDasCamadas _chao;
        [System.NonSerialized] GUIStyle _estilo;
        // o teste do piscar: as cópias dos materiais com o Offset zerado (o Offset é estado de render e só vem do material,
        // nunca do MaterialPropertyBlock), criadas uma vez por material e destruídas com o componente
        readonly Dictionary<Material, Material> _semDesvio = new Dictionary<Material, Material>();
        static readonly int SomeId = Shader.PropertyToID("_Some");
        static readonly int ApareceId = Shader.PropertyToID("_Aparece");
        static readonly int DesbotaId = Shader.PropertyToID("_Desbota");
        static readonly int DesvioFatorId = Shader.PropertyToID("_DesvioFator");
        static readonly int DesvioUnidadesId = Shader.PropertyToID("_DesvioUnidades");

        /// <summary>Quantas peças foram desenhadas no último quadro (todas as camadas).</summary>
        public int Instancias { get; private set; }
        /// <summary>Quantos desenhos (lotes de até 1023, por submalha) no último quadro.</summary>
        public int Lotes { get; private set; }
        /// <summary>Quantas células montadas.</summary>
        public int Celulas => _celulas.Count;
        /// <summary>Quantas células sendo montadas nas threads.</summary>
        public int CelulasMontando => _montando.Count;
        /// <summary>Quantas camadas (as da receita em uso).</summary>
        public int Camadas => _receita?.Camadas ?? 0;
        /// <summary>Quantas peças da camada k foram desenhadas no último quadro.</summary>
        public int InstanciasDaCamada(int k) => k >= 0 && k < _instanciasPorCamada.Length ? _instanciasPorCamada[k] : 0;
        /// <summary>Quantas peças da camada (pelo nome) foram desenhadas no último quadro (-1 se não houver).</summary>
        public int InstanciasDaCamada(string nome)
        {
            var camadas = _camadasDaReceita;
            if (camadas == null) return -1;
            for (int k = 0; k < camadas.Length; k++)
                if (camadas[k] != null && camadas[k].nome == nome) return InstanciasDaCamada(k);
            return -1;
        }
        /// <summary>Até onde a camada k aparece agora (m), com a qualidade e o carro.</summary>
        public float AlcanceDaCamada(int k) => k >= 0 && k < _alcances.Length ? _alcances[k] : 0f;

        /// <summary>O chão das camadas (sem pôr, o do próprio objeto). Mudar esquece as células.</summary>
        public IChaoDasCamadas Chao
        {
            get => _chao;
            set
            {
                _chao = value;
                Limpar();
            }
        }

        /// <summary>Esquece as células e refaz a receita (depois de mexer no catálogo).</summary>
        public void Refazer()
        {
            _receita = null;
            Limpar();
        }

        void OnEnable()
        {
            if (_chao == null) _chao = GetComponent<IChaoDasCamadas>();
            Limpar();
        }

        void OnDisable() => Limpar();

        void OnDestroy()
        {
            foreach (var m in _semDesvio.Values)
                if (m != null)
                {
                    if (Application.isPlaying) Destroy(m);
                    else DestroyImmediate(m);
                }
            _semDesvio.Clear();
        }

        /// <summary>
        /// O material sem o desvio da profundidade (o teste do piscar, <see cref="semCorrecao"/>): uma cópia com o
        /// _DesvioFator e o _DesvioUnidades em 0, feita na primeira vez e guardada (sem alocar nos quadros seguintes).
        /// </summary>
        Material SemDesvio(Material mat)
        {
            if (_semDesvio.TryGetValue(mat, out var copia) && copia != null) return copia;
            copia = new Material(mat) { name = mat.name + " (sem desvio)", hideFlags = HideFlags.DontSave };
            copia.SetFloat(DesvioFatorId, 0f);
            copia.SetFloat(DesvioUnidadesId, 0f);
            copia.enableInstancing = true;
            _semDesvio[mat] = copia;
            return copia;
        }

        void OnValidate() => _receita = null;

        void Limpar()
        {
            foreach (var c in _celulas.Values) Devolver(c);
            _celulas.Clear();
            _montando.Clear();
            foreach (var l in _ativas) l?.Clear();
            foreach (var l in _desenho) l?.Clear();
            _mudou = true;
        }

        static long Chave(int cx, int cz) => ((long)(cx + 1000000) << 32) | (uint)(cz + 1000000);

        // a receita segue o catálogo, a densidade e o teste do piscar; quando muda, as células são esquecidas
        void ConferirReceita()
        {
            var camadas = catalogo.camadas;
            if (_receita != null && ReferenceEquals(_catalogoDaReceita, catalogo) && ReferenceEquals(_camadasDaReceita, camadas)
                && Mathf.Approximately(_receita.FatorDeDensidade, Mathf.Max(fatorDeDensidade, 0f)) && _receita.SemCorrecao == semCorrecao)
                return;
            Limpar();
            _receita = new Receita(camadas, fatorDeDensidade, semCorrecao, true);
            _catalogoDaReceita = catalogo;
            _camadasDaReceita = camadas;
            int nc = _receita.Camadas, nl = _receita.Lugares;
            if (_ativas.Length != nc)
            {
                _ativas = new List<CelulaMontada>[nc];
                for (int k = 0; k < nc; k++) _ativas[k] = new List<CelulaMontada>(64);
                _alcances = new float[nc];
                _blocos = new MaterialPropertyBlock[nc];
                _instanciasPorCamada = new int[nc];
            }
            if (_desenho.Length != nl)
            {
                _desenho = new List<Matrix4x4>[nl];
                for (int l = 0; l < nl; l++) _desenho[l] = new List<Matrix4x4>(1024);
            }
            _blocosSemCorrecao = !semCorrecao;   // os blocos são refeitos no desenho
            _fatorDoAlcance = -1f;
        }

        void Update()
        {
            Instancias = 0;
            Lotes = 0;
            if (catalogo == null || _chao == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            ConferirReceita();
            if (_receita.Camadas == 0) return;
            Vector3 c = cam.transform.position;
            // o alcance de cada camada (a qualidade e o carro); mudou: revê as células
            float maior = 0f;
            for (int k = 0; k < _receita.Camadas; k++)
            {
                float a = _receita.Ativa[k] ? _receita.Alcance[k] * Mathf.Max(fatorDeAlcance, 0f) : 0f;
                if (soPerto && _receita.Sobe[k]) a = Mathf.Min(a, AlcanceNoCarro);
                _alcances[k] = a;
                maior = Mathf.Max(maior, a);
            }
            if (!Mathf.Approximately(_fatorDoAlcance, fatorDeAlcance) || _soPertoAntes != soPerto)
            {
                _fatorDoAlcance = fatorDeAlcance;
                _soPertoAntes = soPerto;
                _mudou = true;
            }
            if (maior <= 0f) return;
            GeometryUtility.CalculateFrustumPlanes(cam, _planos);
            Juntar(c, maior);
            Desenhar(cam, c, maior);
        }

        // as células prontas nas threads entram; revê a cada 2 m, meio segundo ou célula nova; por quadro, só o teste da
        // vista nas células ativas de cada camada
        void Juntar(Vector3 c, float maior)
        {
            if (_montando.Count > 0)
            {
                _prontas.Clear();
                foreach (var par in _montando) if (par.Value.IsCompleted) _prontas.Add(par.Key);
                foreach (var k in _prontas)
                {
                    var t = _montando[k];
                    _montando.Remove(k);
                    if (t.IsFaulted) Debug.LogException(t.Exception);
                    else if (t.Status == TaskStatus.RanToCompletion)
                    {
                        if (_celulas.TryGetValue(k, out var velha)) Devolver(velha);
                        _celulas[k] = t.Result;
                    }
                    _mudou = true;
                }
            }
            float agora = Time.realtimeSinceStartup;
            if (_mudou || (c - _onde).sqrMagnitude > 4f || agora - _quando > 0.5f)
            {
                _mudou = false;
                _onde = c;
                _quando = agora;
                Rever(c, maior);
            }
            int quadro = Time.frameCount;
            for (int l = 0; l < _desenho.Length; l++) _desenho[l].Clear();
            for (int k = 0; k < _receita.Camadas; k++)
            {
                int ini = _receita.Inicio[k], fim = _receita.Inicio[k + 1];
                foreach (var cel in _ativas[k])
                {
                    if (cel.QuadroVisto != quadro)
                    {
                        cel.QuadroVisto = quadro;
                        cel.Visivel = GeometryUtility.TestPlanesAABB(_planos, cel.Caixa);
                    }
                    if (!cel.Visivel) continue;
                    for (int l = ini; l < fim; l++)
                    {
                        var lista = cel.Listas[l];
                        if (lista.Count > 0) _desenho[l].AddRange(lista);
                    }
                }
            }
        }

        // as células até o maior alcance: as que faltam começam a ser montadas, as de cada camada dentro do alcance dela
        // vão para as ativas, e as que ficaram longe saem
        void Rever(Vector3 c, float maior)
        {
            for (int k = 0; k < _ativas.Length; k++) _ativas[k].Clear();
            float raio = maior + LadoDaCelula;
            int cx0 = Mathf.FloorToInt((c.x - raio) / LadoDaCelula), cx1 = Mathf.FloorToInt((c.x + raio) / LadoDaCelula);
            int cz0 = Mathf.FloorToInt((c.z - raio) / LadoDaCelula), cz1 = Mathf.FloorToInt((c.z + raio) / LadoDaCelula);
            var limites = _chao.Limites;
            int montadasAqui = 0;
            for (int cz = cz0; cz <= cz1; cz++)
            for (int cx = cx0; cx <= cx1; cx++)
            {
                float x0 = cx * LadoDaCelula, z0 = cz * LadoDaCelula;
                if (x0 + LadoDaCelula < limites.xMin || x0 > limites.xMax || z0 + LadoDaCelula < limites.yMin || z0 > limites.yMax) continue;
                // a distância da câmera à célula (no plano), sem o Mathf.Max de três números (aloca um array)
                float dx = Mathf.Max(Mathf.Max(x0 - c.x, 0f), c.x - x0 - LadoDaCelula), dz = Mathf.Max(Mathf.Max(z0 - c.z, 0f), c.z - z0 - LadoDaCelula);
                float d2 = dx * dx + dz * dz;
                if (d2 > maior * maior) continue;
                long chave = Chave(cx, cz);
                if (!_celulas.TryGetValue(chave, out var cel))
                {
                    if (!_chao.SeguroEmThreads)
                    {
                        // na thread principal, até 16 por revisão (a primeira vista não trava): as outras na próxima
                        if (montadasAqui >= MaxMontarPorQuadro) { _mudou = true; continue; }
                        montadasAqui++;
                        _celulas[chave] = cel = MontarCelula(_chao, _receita, cx, cz);
                    }
                    else
                    {
                        if (!_montando.ContainsKey(chave) && _montando.Count < MaxMontando)
                        {
                            var chao = _chao;
                            var receita = _receita;
                            int a = cx, b = cz;
                            _montando[chave] = Task.Run(() => MontarCelula(chao, receita, a, b));
                        }
                        continue;
                    }
                }
                for (int k = 0; k < _receita.Camadas; k++)
                {
                    float a = _alcances[k];
                    if (cel.PorCamada[k] > 0 && d2 <= a * a) _ativas[k].Add(cel);
                }
            }
            float sai = raio + 2f * LadoDaCelula;
            _sobra.Clear();
            foreach (var par in _celulas)
            {
                float x0 = par.Value.Cx * LadoDaCelula, z0 = par.Value.Cz * LadoDaCelula;
                float dx = Mathf.Max(Mathf.Max(x0 - c.x, 0f), c.x - x0 - LadoDaCelula), dz = Mathf.Max(Mathf.Max(z0 - c.z, 0f), c.z - z0 - LadoDaCelula);
                if (dx * dx + dz * dz > sai * sai) _sobra.Add(par.Key);
            }
            foreach (var k in _sobra)
            {
                if (_celulas.TryGetValue(k, out var saindo)) Devolver(saindo);
                _celulas.Remove(k);
            }
        }

        void Desenhar(Camera cam, Vector3 c, float maior)
        {
            // o teste do piscar mudou: os blocos começam de novo (sem o Offset zerado, vale o do material)
            if (_blocosSemCorrecao != semCorrecao)
            {
                _blocosSemCorrecao = semCorrecao;
                foreach (var b in _blocos) b?.Clear();
            }
            var caixa = new Bounds(c, Vector3.one * (maior * 2f + 20f));
            bool jogando = Application.isPlaying;
            int instancias = 0, lotes = 0;
            for (int k = 0; k < _receita.Camadas; k++)
            {
                _instanciasPorCamada[k] = 0;
                int ini = _receita.Inicio[k], fim = _receita.Inicio[k + 1];
                float alcance = _alcances[k];
                if (alcance <= 0f) continue;
                var bloco = _blocos[k] ??= new MaterialPropertyBlock();
                // no fim do alcance, a peça encolhe para o pé (o _Some) e vai para a cor do chão (o _Desbota), como a grama
                bloco.SetVector(SomeId, new Vector4(alcance * 0.72f, alcance, 0f, 0f));
                bloco.SetVector(ApareceId, Vector4.zero);
                bloco.SetVector(DesbotaId, new Vector4(alcance * 0.45f, alcance * 0.92f, 0f, 0f));
                if (semCorrecao)
                {
                    bloco.SetFloat(DesvioFatorId, 0f);
                    bloco.SetFloat(DesvioUnidadesId, 0f);
                }
                for (int l = ini; l < fim; l++)
                {
                    var lista = _desenho[l];
                    int n = lista.Count;
                    if (n == 0) continue;
                    var malha = _receita.Malhas[l];
                    var materiais = _receita.Materiais[l];
                    if (malha == null || materiais == null) continue;
                    instancias += n;
                    _instanciasPorCamada[k] += n;
                    int sub = Mathf.Min(malha.subMeshCount, materiais.Length);
                    for (int s = 0; s < sub; s++)
                    {
                        var mat = materiais[s];
                        if (mat == null) continue;
                        if (semCorrecao) mat = SemDesvio(mat);
                        var rp = new RenderParams(mat)
                        {
                            layer = gameObject.layer,
                            receiveShadows = true,
                            shadowCastingMode = _receita.Sombra[k] ? ShadowCastingMode.On : ShadowCastingMode.Off,
                            worldBounds = caixa,
                            lightProbeUsage = LightProbeUsage.Off,
                            reflectionProbeUsage = ReflectionProbeUsage.Off,
                            matProps = bloco,
                            // só na câmera do jogador (no Editor parado, em todas: a vista da cena também mostra)
                            camera = jogando ? cam : null,
                        };
                        for (int i = 0; i < n; i += 1023)
                        {
                            Graphics.RenderMeshInstanced(rp, malha, s, lista, Mathf.Min(1023, n - i), i);
                            lotes++;
                        }
                    }
                }
            }
            Instancias = instancias;
            Lotes = lotes;
        }

        void OnGUI()
        {
            if (!Application.isPlaying || !resumoNaTela || _receita == null) return;
            if (_estilo == null) _estilo = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.UpperRight };
            _estilo.normal.textColor = Color.white;
            GUI.Label(new Rect(Screen.width - 620, 68, 610, 20), $"Camadas do chão: {Instancias} peças na vista, {Lotes} desenhos, {Celulas} células ({CelulasMontando} montando)" + (soPerto ? ", no carro" : "") + (semCorrecao ? ", SEM a correção do piscar" : ""), _estilo);
            var camadas = _camadasDaReceita;
            for (int k = 0; k < _receita.Camadas; k++)
            {
                string nome = camadas != null && k < camadas.Length && camadas[k] != null ? camadas[k].nome : "?";
                GUI.Label(new Rect(Screen.width - 620, 88 + k * 18, 610, 20), $"{nome}: {InstanciasDaCamada(k)} até {AlcanceDaCamada(k):0} m", _estilo);
            }
        }
    }
}
