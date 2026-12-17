using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    // (11/12/2026, a Parte C, lote 1: o módulo K) O kit da fazenda: os modelos em código (o celeiro com o telhado holandês, o
    // galpão do feno, o silo, o moinho e o rotor dele, a cerca, o cocho, o trator, os fardos, o poste do espantalho, o chapéu,
    // o espantalho de palha do Antes, o baú, o caixote, a caixa de correio, a banca, a ruína, o pé de milho de reserva, o
    // milharal de longe e as silhuetas de longe), no estilo do kit da cidade: caixas, cilindros e faces nas cores da Paleta
    // (o atlas do materialDasCasas), sombreado plano. Funções puras: não usam nada da cena e cada chamada só mexe na malha e na
    // lista que recebe, então dá para montar numa Task e só fazer o Mesh (ParaMesh) na thread principal.

    /// <summary>
    /// Onde cada coisa de uma fazenda fica, no quadro do par (o projeto, 5.2): a origem no meio das duas frentes, x (o "u") ao
    /// longo da estrada, com a casa à esquerda de quem olha da estrada (x negativo), z (o "v") da frente para os fundos, y para
    /// cima (0 = o chão da origem). Os eixos são os dos lotes (o x do lote e o z da frente para os fundos), então o par vai para
    /// o mundo com o mesmo giro dos lotes (<see cref="LoteDoMapa.giro"/>). Feito por <see cref="KitDaFazenda.Arranjo"/>.
    /// </summary>
    public struct ArranjoDaFazenda
    {
        public DesenhoDaFazenda Desenho;
        public MedidasDoDesenho Medidas;
        /// <summary>O meio de cada lote no quadro do par (pelo <see cref="FazendasDaParteC.MeioDoLote"/>; as frentes em z = 0).</summary>
        public Vector2 MeioDoLoteDaCasa, MeioDoLoteDoCeleiro;
        /// <summary>A casa (a Planta da Casa, do C3/C5): o meio da pegada, a largura × o fundo, a altura das paredes e os andares.</summary>
        public Vector2 Casa, TamanhoDaCasa;
        public float ParedesDaCasa;
        public int AndaresDaCasa;
        /// <summary>O celeiro (ou o galpão do feno): o meio da pegada no chão (a origem do quadro do celeiro, a frente em -z).</summary>
        public Vector2 Celeiro, TamanhoDoCeleiro;
        public float ParedeDoCeleiro;
        public bool Galpao;
        /// <summary>O meio de cada silo (0, 1 ou 2).</summary>
        public Vector2[] Silos;
        public bool TemMoinho;
        /// <summary>O pé da torre do moinho (o rotor fica de frente para -z, como o celeiro).</summary>
        public Vector2 Moinho;
        public bool TemTrator;
        public Vector2 Trator;
        public float GiroDoTrator;
        /// <summary>O retângulo do milharal (largura 0 = sem milharal).</summary>
        public Rect Milharal;

        /// <summary>Um ponto do par nas coordenadas do lote da casa (o meio do lote na origem, a frente em z = -fundo/2).</summary>
        public Vector2 NoLoteDaCasa(Vector2 noPar) => noPar - MeioDoLoteDaCasa;

        /// <summary>Um ponto do par nas coordenadas do lote do celeiro.</summary>
        public Vector2 NoLoteDoCeleiro(Vector2 noPar) => noPar - MeioDoLoteDoCeleiro;

        /// <summary>Um ponto do par no quadro do celeiro (o meio dele no chão, a frente em -z): o quadro da obra do celeiro.</summary>
        public Vector2 NoCeleiro(Vector2 noPar) => noPar - Celeiro;
    }

    /// <summary>
    /// Uma silhueta de longe (o projeto, 9.4): uma malha própria com a cor nos vértices (Color32, já no espaço linear) e o UV no
    /// meio (0,5; 0,5), para o shader ZombieCityCleaner/ClimaParticula (com o _Forma em Ponto, Liso ou Linha, o alfa sai 1 no
    /// meio do UV). Sem normais (o ClimaParticula não as usa): a luz de cada face já vai na cor, pela normal. Montada em
    /// qualquer thread; o <see cref="ParaMesh"/> só na principal.
    /// </summary>
    public sealed class SilhuetaDeLonge
    {
        public readonly List<Vector3> Vertices = new List<Vector3>(256);
        public readonly List<Color32> Cores = new List<Color32>(256);
        public readonly List<int> Indices = new List<int>(512);
        readonly List<Vector3> _p = new List<Vector3>(16);

        public int Triangulos => Indices.Count / 3;

        /// <summary>A caixa de tudo (nas coordenadas da silhueta).</summary>
        public Bounds Limites
        {
            get
            {
                if (Vertices.Count == 0) return new Bounds();
                var b = new Bounds(Vertices[0], Vector3.zero);
                for (int i = 1; i < Vertices.Count; i++) b.Encapsulate(Vertices[i]);
                return b;
            }
        }

        /// <summary>Um polígono plano e convexo (os pontos em volta, em qualquer sentido); 'fora' diz para que lado ele olha.</summary>
        public void Face(IList<Vector3> p, Vector3 fora, Color32 cor)
        {
            int k = p.Count;
            if (k < 3) return;
            // a normal pelo método de Newell, como a MalhaDeObra.Face
            Vector3 n = Vector3.zero;
            for (int i = 0; i < k; i++)
            {
                Vector3 a = p[i], b = p[(i + 1) % k];
                n.x += (a.y - b.y) * (a.z + b.z);
                n.y += (a.z - b.z) * (a.x + b.x);
                n.z += (a.x - b.x) * (a.y + b.y);
            }
            if (n.sqrMagnitude < 1e-14f) return;
            bool inverter = Vector3.Dot(n, fora) < 0f;
            if (inverter) n = -n;
            n.Normalize();
            var c = Sombra(cor, n);
            int b0 = Vertices.Count;
            for (int i = 0; i < k; i++)
            {
                Vertices.Add(p[inverter ? k - 1 - i : i]);
                Cores.Add(c);
            }
            for (int i = 1; i < k - 1; i++) { Indices.Add(b0); Indices.Add(b0 + i); Indices.Add(b0 + i + 1); }
        }

        // a luz da face na cor: em cima inteira, dos lados um pouco mais escura (e um lado mais que o outro)
        static Color32 Sombra(Color32 c, Vector3 n)
        {
            float f = Mathf.Clamp(0.78f + 0.22f * Mathf.Max(0f, n.y) + 0.06f * n.x - 0.12f * Mathf.Max(0f, -n.y), 0.5f, 1f);
            return new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), c.a);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 fora, Color32 cor)
        {
            _p.Clear(); _p.Add(a); _p.Add(b); _p.Add(c); _p.Add(d);
            Face(_p, fora, cor);
        }

        /// <summary>Uma caixa alinhada aos eixos (sem o fundo, que fica no chão).</summary>
        public void Caixa(Vector3 meio, Vector3 tam, Color32 cor, bool fundo = false)
        {
            Vector3 h = tam * 0.5f;
            Vector3 P(float x, float y, float z) => meio + new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), Vector3.right, cor);
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Vector3.left, cor);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), Vector3.up, cor);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), Vector3.forward, cor);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), Vector3.back, cor);
            if (fundo) Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), Vector3.down, cor);
        }

        /// <summary>Um cilindro em pé (r0 embaixo, r1 em cima; r1 = 0 faz um cone), sem o fundo; com a tampa de cima se pedir.</summary>
        public void Cilindro(Vector3 pe, float r0, float r1, float h, int lados, Color32 cor, bool tampa = false)
        {
            for (int i = 0; i < lados; i++)
            {
                float a0 = i * Mathf.PI * 2f / lados, a1 = (i + 1) * Mathf.PI * 2f / lados, am = (a0 + a1) * 0.5f;
                var fora = new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am));
                Vector3 b0 = pe + new Vector3(Mathf.Cos(a0) * r0, 0f, Mathf.Sin(a0) * r0), b1 = pe + new Vector3(Mathf.Cos(a1) * r0, 0f, Mathf.Sin(a1) * r0);
                if (r1 <= 0f)
                {
                    _p.Clear(); _p.Add(b0); _p.Add(b1); _p.Add(pe + Vector3.up * h);
                    Face(_p, fora + Vector3.up * (r0 / Mathf.Max(h, 0.01f)), cor);
                }
                else
                {
                    Vector3 t0 = pe + new Vector3(Mathf.Cos(a0) * r1, h, Mathf.Sin(a0) * r1), t1 = pe + new Vector3(Mathf.Cos(a1) * r1, h, Mathf.Sin(a1) * r1);
                    Quad(b0, b1, t1, t0, fora, cor);
                }
            }
            if (!tampa || r1 <= 0f) return;
            _p.Clear();
            for (int i = 0; i < lados; i++)
            {
                float a = i * Mathf.PI * 2f / lados;
                _p.Add(pe + new Vector3(Mathf.Cos(a) * r1, h, Mathf.Sin(a) * r1));
            }
            Face(_p, Vector3.up, cor);
        }

        /// <summary>Uma haste de a até b: um prisma fino de 3 lados, sem as pontas.</summary>
        public void Haste(Vector3 a, Vector3 b, float raio, Color32 cor)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            var eixo = d.normalized;
            var u = Vector3.Cross(eixo, Mathf.Abs(eixo.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var w = Vector3.Cross(eixo, u);
            for (int i = 0; i < 3; i++)
            {
                float a0 = i * Mathf.PI * 2f / 3f, a1 = (i + 1) * Mathf.PI * 2f / 3f, am = (a0 + a1) * 0.5f;
                Vector3 o0 = (u * Mathf.Cos(a0) + w * Mathf.Sin(a0)) * raio, o1 = (u * Mathf.Cos(a1) + w * Mathf.Sin(a1)) * raio;
                Quad(a + o0, a + o1, b + o1, b + o0, u * Mathf.Cos(am) + w * Mathf.Sin(am), cor);
            }
        }

        /// <summary>O Mesh da Unity (só na thread principal).</summary>
        public Mesh ParaMesh(string nome)
        {
            var m = new Mesh { name = nome };
            var uv = new List<Vector2>(Vertices.Count);
            for (int i = 0; i < Vertices.Count; i++) uv.Add(new Vector2(0.5f, 0.5f));
            EscritaDaMalha.Escrever(m, Vertices, null, uv, Indices, cor32: Cores);
            return m;
        }
    }

    /// <summary>Uma peça do kit pronta para a vitrine (<see cref="KitDaFazenda.Catalogo"/>).</summary>
    public sealed class PecaDoKit
    {
        public string Nome;
        /// <summary>A fileira da vitrine.</summary>
        public string Fila;
        /// <summary>O teto de triângulos do projeto (seção 11); 0 = sem teto.</summary>
        public int Teto;
        /// <summary>A malha (null nas silhuetas) e as caixas de colisão (no quadro da peça).</summary>
        public MalhaDeObra Malha;
        public readonly List<(Vector3 meio, Vector3 tam, float giro)> Colisao = new List<(Vector3 meio, Vector3 tam, float giro)>();
        /// <summary>A silhueta (null nas peças).</summary>
        public SilhuetaDeLonge Silhueta;
        /// <summary>Uma peça a mais, só para mostrar junto (o rotor no moinho, o chapéu no poste), no quadro da peça.</summary>
        public MalhaDeObra Extra;
        public Matrix4x4 ExtraEm = Matrix4x4.identity;
        /// <summary>O que a peça deve medir (para conferir na foto), em texto.</summary>
        public string Medida;

        public int Triangulos => Malha != null ? Malha.Triangulos : Silhueta != null ? Silhueta.Triangulos : 0;
        public int Vertices => Malha != null ? Malha.Vertices : Silhueta != null ? Silhueta.Vertices.Count : 0;
    }

    /// <summary>
    /// O kit da fazenda (o projeto da Parte C, lote 1, seção 11). A assinatura comum: <c>X(vis, col, M, r)</c>, com a malha onde
    /// desenhar, as caixas de colisão (pode ser null; o meio e o tamanho no quadro de saída, o giro em graus em volta do y),
    /// a matriz da peça (só posição e giro, sem escala) e o sorteio (null usa um fixo). Nas coordenadas de cada peça: o chão em
    /// y = 0, a frente em -z (como as obras: a porta do celeiro, o rosto do espantalho, a boca do baú olham para -z).
    /// As cores, todas da <see cref="Paleta"/>. "antes" = o Antes (o Dia 0): tudo novo, sem o desgaste dos 5 anos.
    /// </summary>
    public static class KitDaFazenda
    {
        // ------------------------------------------------------------------ as medidas que os outros módulos leem

        /// <summary>O telhado holandês: a cumeeira fica a parede + 5 m.</summary>
        public const float CumeeiraDoCeleiro = 5f;
        /// <summary>A espessura das paredes do celeiro e a altura do piso dele (o chão de dentro).</summary>
        public const float ParedeDoCeleiro = 0.2f, PisoDoCeleiro = 0.12f;
        /// <summary>O fundo das baias (de cada lado do corredor) e o comprimento de cada uma, m.</summary>
        public const float FundoDaBaia = 3f, ComprimentoDaBaia = 3f;
        /// <summary>O silo: o raio, a altura do corpo (o topo da cúpula a ~18,1 m) e o raio da base de concreto.</summary>
        public const float RaioDoSilo = 3f, AlturaDoSilo = 16f, TopoDoSilo = 18.1f;
        /// <summary>A torre do moinho (11 m) e o meio do cubo do rotor, no quadro do moinho (o rotor gira em volta do z dele).</summary>
        public const float AlturaDoMoinho = 11f;
        public static readonly Vector3 CuboDoMoinho = new Vector3(0f, 11.45f, -0.85f);
        /// <summary>O raio do rotor (18 pás de 1,1 m).</summary>
        public const float RaioDoRotor = 1.2f;
        /// <summary>O vão da cerca (de mourão a mourão).</summary>
        public const float VaoDaCerca = 2.4f;
        /// <summary>
        /// O poste do espantalho: a altura da travessa, onde ficam os pés do Oco (de costas para o poste, olhando para -z) e os
        /// pulsos dele na travessa (os nós das cordas), no quadro do poste.
        /// </summary>
        public const float AlturaDaTravessa = 1.5f;
        public static readonly Vector3 PeDoOcoNoPoste = new Vector3(0f, 0f, -0.2f);
        public static readonly Vector3 PulsoEsquerdoNoPoste = new Vector3(-0.75f, AlturaDaTravessa, -0.11f),
                                       PulsoDireitoNoPoste = new Vector3(0.75f, AlturaDaTravessa, -0.11f);
        /// <summary>O baú e o caixote: largura (x) × altura (y) × fundo (z), m.</summary>
        public static readonly Vector3 TamanhoDoBau = new Vector3(1.0f, 0.6f, 0.55f), TamanhoDoCaixote = new Vector3(0.7f, 0.5f, 0.45f);
        /// <summary>
        /// A caixa de correio: o meio do lado onde vai o nome (o -x; a bandeira fica no +x), para o c.Letreiro: 'fora' = -x e a
        /// leitura (o u) = -z. O meio do outro lado: +x, com o u = +z.
        /// </summary>
        public static readonly Vector3 NomeNaCaixaDeCorreio = new Vector3(-0.116f, 1.2f, -0.05f), NomeNaCaixaDeCorreioDoOutroLado = new Vector3(0.116f, 1.2f, -0.05f);
        /// <summary>A placa da banca (2,4 × 0,4 m, de frente para -z, em cima dos postes de trás): o meio da frente dela.</summary>
        public static readonly Vector3 PlacaDaBanca = new Vector3(0f, 2.62f, 0.478f);
        public const float LarguraDaPlacaDaBanca = 2.4f, AlturaDaPlacaDaBanca = 0.4f;
        /// <summary>A casa da fazenda recua 8 m da frente do lote (o projeto, 12.2); o celeiro, 6 m (12.1).</summary>
        public const float RecuoDaCasa = 8f, RecuoDoCeleiro = 6f;
        /// <summary>O silo e o moinho ficam a 4 m do fundo do celeiro, 5 m para cada lado do meio dele.</summary>
        public const float AtrasDoCeleiro = 4f, AoLadoDoCeleiro = 5f;
        /// <summary>O milharal de longe: a grade (m) e a altura da tampa sobre o relevo.</summary>
        public const float PassoDoMilharalDeLonge = 10f, AlturaDoMilharalDeLonge = 1.9f;

        // ------------------------------------------------------------------ as ferramentas

        static System.Random Sorte(System.Random r) => r ?? new System.Random(7);

        static float Chance(System.Random r) => (float)r.NextDouble();

        static float Entre(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        /// <summary>O giro (graus, em volta do y) da matriz: para onde o +z dela aponta.</summary>
        public static float GiroDe(Matrix4x4 M)
        {
            var f = M.MultiplyVector(Vector3.forward);
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        static void Colide(List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector3 meio, Vector3 tam, float giro = 0f)
        {
            if (col == null) return;
            float g = Mathf.Repeat(giro + GiroDe(M) + 180f, 360f) - 180f;
            col.Add((M.MultiplyPoint3x4(meio), tam, g));
        }

        static void Bloco(MalhaDeObra vis, Matrix4x4 M, Vector3 meio, Vector3 tam, Cor cor) =>
            vis.Caixa(M * Matrix4x4.Translate(meio), tam, cor);

        static void Bloco(MalhaDeObra vis, Matrix4x4 M, Vector3 meio, Quaternion giro, Vector3 tam, Cor cor) =>
            vis.Caixa(M * Matrix4x4.TRS(meio, giro, Vector3.one), tam, cor);

        static void Quad(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 fora, Cor cor) =>
            vis.Face(new[] { M.MultiplyPoint3x4(a), M.MultiplyPoint3x4(b), M.MultiplyPoint3x4(c), M.MultiplyPoint3x4(d) }, M.MultiplyVector(fora), cor);

        // um retângulo no plano de 'u' e 'v' (unitários), de lu × lv, com o meio em 'meio'
        static void Retangulo(MalhaDeObra vis, Matrix4x4 M, Vector3 meio, Vector3 u, Vector3 v, float lu, float lv, Vector3 fora, Cor cor)
        {
            Vector3 hu = u * (lu * 0.5f), hv = v * (lv * 0.5f);
            Quad(vis, M, meio - hu - hv, meio + hu - hv, meio + hu + hv, meio - hu + hv, fora, cor);
        }

        static void RetanguloDuplo(MalhaDeObra vis, Matrix4x4 M, Vector3 meio, Vector3 u, Vector3 v, float lu, float lv, Vector3 fora, Cor cor)
        {
            Retangulo(vis, M, meio, u, v, lu, lv, fora, cor);
            Retangulo(vis, M, meio, u, v, lu, lv, -fora, cor);
        }

        // uma haste de a até b (um cilindro sem as tampas)
        static void Haste(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, float raio, int lados, Cor cor)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-8f) return;
            vis.Cilindro(M * Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d.normalized), Vector3.one), raio, raio, d.magnitude, lados, cor, tampas: false);
        }

        // uma ripa na parede (a frente e os dois lados; o fundo fica encostado na parede e as pontas não aparecem)
        static void Ripa(MalhaDeObra vis, Matrix4x4 M, Vector3 pe, Vector3 fora, Vector3 lado, float altura, float largura, float sai, Cor cor)
        {
            Vector3 up = Vector3.up * altura, l = lado * (largura * 0.5f), f = fora * sai;
            Quad(vis, M, pe - l + f, pe + l + f, pe + l + f + up, pe - l + f + up, fora, cor);
            Quad(vis, M, pe + l, pe + l + f, pe + l + f + up, pe + l + up, lado, cor);
            Quad(vis, M, pe - l, pe - l + f, pe - l + f + up, pe - l + up, -lado, cor);
        }

        // uma caixa aberta em cima (as 4 paredes por fora e por dentro, sem espessura, e o fundo por dentro): a caixa de feira
        static void CaixaAberta(MalhaDeObra vis, Matrix4x4 M, Vector3 pe, Vector3 tam, Cor fora, Cor dentro)
        {
            float hx = tam.x * 0.5f, hz = tam.z * 0.5f, y0 = pe.y, y1 = pe.y + tam.y, yf = pe.y + Mathf.Min(0.04f, tam.y * 0.2f);
            Vector3 P(float x, float y, float z) => new Vector3(pe.x + x, y, pe.z + z);
            Quad(vis, M, P(-hx, y0, -hz), P(hx, y0, -hz), P(hx, y1, -hz), P(-hx, y1, -hz), Vector3.back, fora);
            Quad(vis, M, P(-hx, y0, hz), P(hx, y0, hz), P(hx, y1, hz), P(-hx, y1, hz), Vector3.forward, fora);
            Quad(vis, M, P(-hx, y0, -hz), P(-hx, y0, hz), P(-hx, y1, hz), P(-hx, y1, -hz), Vector3.left, fora);
            Quad(vis, M, P(hx, y0, -hz), P(hx, y0, hz), P(hx, y1, hz), P(hx, y1, -hz), Vector3.right, fora);
            Quad(vis, M, P(-hx, yf, -hz), P(hx, yf, -hz), P(hx, y1, -hz), P(-hx, y1, -hz), Vector3.forward, dentro);
            Quad(vis, M, P(-hx, yf, hz), P(hx, yf, hz), P(hx, y1, hz), P(-hx, y1, hz), Vector3.back, dentro);
            Quad(vis, M, P(-hx, yf, -hz), P(-hx, yf, hz), P(-hx, y1, hz), P(-hx, y1, -hz), Vector3.right, dentro);
            Quad(vis, M, P(hx, yf, -hz), P(hx, yf, hz), P(hx, y1, hz), P(hx, y1, -hz), Vector3.left, dentro);
            Quad(vis, M, P(-hx, yf, -hz), P(hx, yf, -hz), P(hx, yf, hz), P(-hx, yf, hz), Vector3.up, dentro);
        }

        /// <summary>
        /// As caixas de colisão numa malha de colisão (a CasaPronta.Colisao das obras é uma MalhaDeObra): cada caixa vira uma
        /// caixa da malha, no mesmo quadro.
        /// </summary>
        public static void ParaMalhaDeColisao(List<(Vector3 meio, Vector3 tam, float giro)> col, MalhaDeObra destino)
        {
            if (col == null || destino == null) return;
            foreach (var (meio, tam, giro) in col) destino.Caixa(Matrix4x4.TRS(meio, Quaternion.Euler(0f, giro, 0f), Vector3.one), tam, "Concreto");
        }

        // ------------------------------------------------------------------ o arranjo da fazenda

        /// <summary>
        /// Onde fica cada coisa de uma fazenda do desenho dado, no quadro do par (ver <see cref="ArranjoDaFazenda"/>): os lotes
        /// pelo <see cref="FazendasDaParteC.MeioDoLote"/> (o mesmo do menu do asset), a casa recuada 8 m, o celeiro 6 m, o silo e o
        /// moinho a 4 m do fundo do celeiro (o silo para fora, longe da casa, e o moinho para dentro), o trator na frente do
        /// portão e o milharal a 4 m do fundo do lote mais fundo. O C3 (e o C5) põem as peças por aqui, e a silhueta também.
        /// </summary>
        public static ArranjoDaFazenda Arranjo(DesenhoDaFazenda d)
        {
            var m = FazendasDaParteC.Medidas(d);
            var a = new ArranjoDaFazenda { Desenho = d, Medidas = m };
            a.MeioDoLoteDaCasa = new Vector2(FazendasDaParteC.MeioDoLote(d, false), m.LoteDaCasa.y * 0.5f);
            a.MeioDoLoteDoCeleiro = new Vector2(FazendasDaParteC.MeioDoLote(d, true), m.LoteDoCeleiro.y * 0.5f);
            // a casa (a Planta do C3/C5: o projeto, 12.2 e 13.1)
            switch (d)
            {
                case DesenhoDaFazenda.Leiteira: a.TamanhoDaCasa = new Vector2(11f, 9f); a.AndaresDaCasa = 2; break;
                case DesenhoDaFazenda.DoMilho: a.TamanhoDaCasa = new Vector2(10f, 8f); a.AndaresDaCasa = 1; break;
                case DesenhoDaFazenda.SitioDeFeno: a.TamanhoDaCasa = new Vector2(8f, 7f); a.AndaresDaCasa = 1; break;
                case DesenhoDaFazenda.SitioAntigo: a.TamanhoDaCasa = new Vector2(10f, 9f); a.AndaresDaCasa = 1; break;
                default: a.TamanhoDaCasa = new Vector2(12f, 9f); a.AndaresDaCasa = 2; break;
            }
            a.ParedesDaCasa = a.AndaresDaCasa * 2.9f + 0.3f;
            a.Casa = new Vector2(a.MeioDoLoteDaCasa.x, RecuoDaCasa + a.TamanhoDaCasa.y * 0.5f);
            // o celeiro (ou o galpão)
            a.Galpao = d == DesenhoDaFazenda.SitioDeFeno;
            a.TamanhoDoCeleiro = m.Celeiro;
            a.ParedeDoCeleiro = m.AlturaDoCeleiro;
            a.Celeiro = new Vector2(a.MeioDoLoteDoCeleiro.x, RecuoDoCeleiro + m.Celeiro.y * 0.5f);
            // o silo e o moinho, atrás do celeiro
            float zAtras = RecuoDoCeleiro + m.Celeiro.y + AtrasDoCeleiro + RaioDoSilo;
            if (m.Silos >= 2) a.Silos = new[] { new Vector2(a.Celeiro.x - 4f, zAtras), new Vector2(a.Celeiro.x + 4f, zAtras) };
            else if (m.Silos == 1) a.Silos = new[] { new Vector2(a.Celeiro.x + AoLadoDoCeleiro, zAtras) };
            else a.Silos = new Vector2[0];
            a.TemMoinho = m.Moinho;
            a.Moinho = new Vector2(a.Celeiro.x - AoLadoDoCeleiro, m.Silos > 0 ? zAtras : RecuoDoCeleiro + m.Celeiro.y + AtrasDoCeleiro + 1.3f);
            // o trator, na frente do portão, virado 20°
            a.TemTrator = m.Trator;
            a.Trator = new Vector2(a.Celeiro.x + 3.5f, Mathf.Max(2.5f, RecuoDoCeleiro - 3.2f));
            a.GiroDoTrator = 20f;
            // o milharal, atrás do par
            if (m.Milharal.x > 0f && m.Milharal.y > 0f)
            {
                float z0 = Mathf.Max(m.LoteDaCasa.y, m.LoteDoCeleiro.y) + 4f;
                a.Milharal = new Rect(m.DeslocamentoDoMilharal - m.Milharal.x * 0.5f, z0, m.Milharal.x, m.Milharal.y);
            }
            return a;
        }

        /// <summary>Um ponto do par no mapa, a partir do lote da casa (o par tem os eixos dos lotes).</summary>
        public static Vector2 DoParParaOMapa(LoteDoMapa loteDaCasa, ArranjoDaFazenda a, Vector2 noPar) =>
            loteDaCasa.NoMapa(noPar.x - a.MeioDoLoteDaCasa.x, noPar.y - a.MeioDoLoteDaCasa.y);

        /// <summary>A origem do par no mapa (o giro do par é o <see cref="LoteDoMapa.giro"/> dos lotes).</summary>
        public static Vector2 OrigemDoParNoMapa(LoteDoMapa loteDaCasa, DesenhoDaFazenda d) => DoParParaOMapa(loteDaCasa, Arranjo(d), Vector2.zero);

        // ------------------------------------------------------------------ o celeiro

        /// <summary>
        /// A largura do corredor do celeiro (o meio, de concreto), com as baias de <see cref="FundoDaBaia"/> m de cada lado (menos
        /// num celeiro estreito).
        /// </summary>
        static float BaiaDe(float W) => Mathf.Clamp((W - 2f * ParedeDoCeleiro - 4f) * 0.5f, 0f, FundoDaBaia);

        /// <summary>Quantas baias de cada lado e onde começam (o z da primeira divisória, a 3 m da parede da frente).</summary>
        static int Baias(float D, out float zIni)
        {
            zIni = -D * 0.5f + ParedeDoCeleiro + 3f;
            return Mathf.Max(0, Mathf.FloorToInt((D - 2f * ParedeDoCeleiro - 6.5f) / ComprimentoDaBaia));
        }

        /// <summary>O meio do tampo da bancada do celeiro (encostada na parede do fundo, do lado +x), no quadro do celeiro.</summary>
        public static Vector3 BancadaDoCeleiro(float W, float D) =>
            new Vector3(W * 0.5f - ParedeDoCeleiro - 1.3f, PisoDoCeleiro + 0.93f, D * 0.5f - ParedeDoCeleiro - 0.42f);

        /// <summary>
        /// O depósito do celeiro: o canto do fundo do lado -x, livre (para os baús do C3), no quadro do celeiro (x, z do chão; o
        /// piso em y = <see cref="PisoDoCeleiro"/>).
        /// </summary>
        public static Rect DepositoDoCeleiro(float W, float D)
        {
            int n = Baias(D, out float zIni);
            float z0 = zIni + n * ComprimentoDaBaia + 0.4f, z1 = D * 0.5f - ParedeDoCeleiro - 0.3f;
            float x0 = -W * 0.5f + ParedeDoCeleiro + 0.3f, x1 = -0.6f;
            if (z1 - z0 < 1f) z0 = z1 - 1f;
            return Rect.MinMaxRect(x0, z0, x1, z1);
        }

        /// <summary>O meio do chão de cada baia (o caixote do C3 vai numa delas), no quadro do celeiro.</summary>
        public static List<Vector3> BaiasDoCeleiro(float W, float D)
        {
            var lista = new List<Vector3>();
            float baia = BaiaDe(W);
            if (baia < 1f) return lista;
            int n = Baias(D, out float zIni);
            float a = W * 0.5f - ParedeDoCeleiro - baia;
            foreach (int s in new[] { -1, 1 })
                for (int k = 0; k < n; k++)
                    lista.Add(new Vector3(s * (a + baia * 0.5f), PisoDoCeleiro, zIni + (k + 0.5f) * ComprimentoDaBaia));
            return lista;
        }

        /// <summary>
        /// A perua no celeiro do desenho (no quadro do celeiro): no corredor, no meio das baias, de ré para o portão (a frente
        /// para o fundo do celeiro: o giro 0; o veículo olha para o +z dele). No galpão aberto, no meio dele.
        /// </summary>
        public static (Vector3 lugar, float giro) PeruaNoCeleiro(DesenhoDaFazenda d)
        {
            if (d == DesenhoDaFazenda.SitioDeFeno) return (new Vector3(0f, 0.2f, 0.3f), 0f);
            return (new Vector3(0f, PisoDoCeleiro + 0.03f, 0.4f), 0f);
        }

        /// <summary>A chave da perua: em cima da bancada (no quadro do celeiro); no galpão aberto, no chão do fundo.</summary>
        public static Vector3 ChaveNoCeleiro(DesenhoDaFazenda d)
        {
            var m = FazendasDaParteC.Medidas(d);
            if (d == DesenhoDaFazenda.SitioDeFeno) return new Vector3(m.Celeiro.x * 0.5f - 1.2f, 0.22f, m.Celeiro.y * 0.5f - 0.6f);
            return BancadaDoCeleiro(m.Celeiro.x, m.Celeiro.y) + new Vector3(0.45f, 0.01f, 0.05f);
        }

        /// <summary>
        /// O perfil do telhado holandês (gambrel): a parede em h, o joelho (onde a água de baixo, mais em pé, encontra a de cima,
        /// mais deitada) e a cumeeira em h + cume. A água de cima tem ~25°.
        /// </summary>
        public static void PerfilHolandes(float W, float h, float cume, out float joelhoX, out float joelhoY)
        {
            joelhoX = 0.68f * W * 0.5f;
            joelhoY = h + cume - joelhoX * Mathf.Tan(25f * Mathf.Deg2Rad);
            joelhoY = Mathf.Clamp(joelhoY, h + cume * 0.3f, h + cume * 0.8f);
        }

        // a meia largura do telhado holandês na altura y (da parede à cumeeira)
        static float MeiaLarguraDoHolandes(float W, float h, float cume, float y)
        {
            PerfilHolandes(W, h, cume, out float kx, out float ky);
            if (y <= ky) return Mathf.Lerp(W * 0.5f, kx, Mathf.InverseLerp(h, ky, y));
            return Mathf.Lerp(kx, 0f, Mathf.InverseLerp(ky, h + cume, y));
        }

        /// <summary>
        /// Só o telhado holandês (as 4 águas de chapa, em faixas de Metal e Ferrugem; a cumeeira), sobre paredes de W × D com a
        /// altura h, o meio no chão. ~60–80 triângulos. A colisão: 4 caixas em degraus (o volume debaixo do telhado).
        /// </summary>
        public static void TelhadoHolandes(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r,
                                           float W, float D, float h, float cume = CumeeiraDoCeleiro, bool antes = false)
        {
            r = Sorte(r);
            const float beiral = 0.35f, meia = 0.03f;
            PerfilHolandes(W, h, cume, out float kx, out float ky);
            float topo = h + cume;
            // a água de baixo passa da parede pelo beiral
            var beira = new Vector2(W * 0.5f, h);
            var joelho = new Vector2(kx, ky);
            var desce = (beira - joelho).normalized;
            var beiraFora = beira + desce * (beiral / Mathf.Max(0.2f, desce.x));
            float z0 = -D * 0.5f - beiral, z1 = D * 0.5f + beiral;
            int faixas = Mathf.Max(3, Mathf.RoundToInt((z1 - z0) / 4.5f));
            foreach (int s in new[] { -1, 1 })
            {
                var aguas = new[] { (beiraFora, joelho, false), (joelho, new Vector2(0f, topo), true) };
                foreach (var (pa, pb, deCima) in aguas)
                {
                    Vector3 A = new Vector3(s * pa.x, pa.y, 0f), B = new Vector3(s * pb.x, pb.y, 0f);
                    var d = B - A;
                    var n = new Vector3(-d.y, d.x, 0f).normalized;
                    if (Vector3.Dot(n, new Vector3(s, 1f, 0f)) < 0f) n = -n;
                    for (int k = 0; k < faixas; k++)
                    {
                        // (11/12/2026) fora do Antes, uma ou outra chapa de cima falta (o buraco no telhado)
                        if (!antes && deCima && Chance(r) < 0.04f) continue;
                        string cor = antes ? "Metal" : (Chance(r) < 0.4f ? "Ferrugem" : "Metal");
                        float za = Mathf.Lerp(z0, z1, k / (float)faixas), zb = Mathf.Lerp(z0, z1, (k + 1) / (float)faixas);
                        Vector3 ze = new Vector3(0f, 0f, za), zd = new Vector3(0f, 0f, zb);
                        Quad(vis, M, A + n * meia + ze, B + n * meia + ze, B + n * meia + zd, A + n * meia + zd, n, cor);
                        Quad(vis, M, A - n * meia + ze, B - n * meia + ze, B - n * meia + zd, A - n * meia + zd, -n, cor);
                    }
                }
            }
            // a cumeeira
            Bloco(vis, M, new Vector3(0f, topo + 0.02f, 0f), new Vector3(0.45f, 0.08f, z1 - z0), "Metal");
            // a colisão: o volume debaixo do telhado em 4 degraus
            float[] ys = { h, (h + ky) * 0.5f, ky, (ky + topo) * 0.5f, topo };
            for (int i = 0; i < 4; i++)
            {
                float meio = (ys[i] + ys[i + 1]) * 0.5f;
                Colide(col, M, new Vector3(0f, meio, 0f), new Vector3(2f * MeiaLarguraDoHolandes(W, h, cume, meio), ys[i + 1] - ys[i], D + 2f * beiral));
            }
        }

        /// <summary>
        /// O celeiro inteiro (o projeto, 11), no molde do MontarGalpao (ObrasDeLakewood): o piso de concreto no corredor e de terra
        /// nas baias, as paredes de tábua (vermelhas por fora, a madeira velha por dentro) com as ripas na vertical, o telhado
        /// holandês, os oitões fechados, as quinas, os batentes e as molduras em branco, o portão de correr de duas folhas com o
        /// "X" branco (aberto pela metade; os dois abertos e um caído na saqueada; fechado e pregado com tábuas na fortificada), a
        /// porta do palheiro no oitão da frente com a viga da roldana, as janelas dos lados, as baias de tábua dos dois lados do
        /// corredor e a bancada no fundo. W × D (m) e a parede (a altura, m); o meio no chão, o portão em -z. Na queimada (fora
        /// do Antes) é a <see cref="Ruina"/>. ≤ 1.500 triângulos.
        /// </summary>
        public static void Celeiro(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r,
                                   float W, float D, float parede, EstadoDaFazenda estado, bool antes = false)
        {
            r = Sorte(r);
            if (!antes && estado == EstadoDaFazenda.Queimada) { Ruina(vis, col, M, r, W, D, false); return; }
            if (antes) estado = EstadoDaFazenda.Intacta;
            float h = parede;
            const float t = ParedeDoCeleiro, piso = PisoDoCeleiro;
            var centroM = M.MultiplyPoint3x4(new Vector3(0f, h * 0.5f, 0f));
            // as tábuas pintadas de vermelho por fora; por dentro, a madeira velha
            Cor pintada = Cor.Por((n, c) => Vector3.Dot(n, c - centroM) > 0f ? "CarroVinho" : "MadeiraVelha");
            float baia = BaiaDe(W), a = W * 0.5f - t - baia;

            // o piso: o concreto no corredor e a terra nas baias
            Bloco(vis, M, new Vector3(0f, piso * 0.5f - 0.1f, 0f), new Vector3(2f * a, piso + 0.2f, D - 2f * t), "Concreto");
            if (baia > 0.1f)
                foreach (int s in new[] { -1, 1 })
                    Bloco(vis, M, new Vector3(s * (a + baia * 0.5f), piso * 0.5f - 0.12f, 0f), new Vector3(baia, piso + 0.16f, D - 2f * t), "Terra");
            Colide(col, M, new Vector3(0f, piso * 0.5f - 0.1f, 0f), new Vector3(W, piso + 0.2f, D));

            // as paredes (o fundo, os lados e a frente com o vão do portão)
            void Parede(Vector3 meio, Vector3 tam)
            {
                Bloco(vis, M, meio, tam, pintada);
                Colide(col, M, meio, tam);
            }
            Parede(new Vector3(0f, h * 0.5f, D * 0.5f - t * 0.5f), new Vector3(W, h, t));
            Parede(new Vector3(-W * 0.5f + t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, D - 2f * t));
            Parede(new Vector3(W * 0.5f - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, D - 2f * t));
            float Lp = Mathf.Clamp(W * 0.38f, 3.6f, 6f), Hp = Mathf.Min(h - 0.8f, 4.2f), zf = -D * 0.5f + t * 0.5f, ladoDoVao = (W - Lp) * 0.5f;
            Parede(new Vector3(-(Lp * 0.5f + ladoDoVao * 0.5f), h * 0.5f, zf), new Vector3(ladoDoVao, h, t));
            Parede(new Vector3(Lp * 0.5f + ladoDoVao * 0.5f, h * 0.5f, zf), new Vector3(ladoDoVao, h, t));
            Parede(new Vector3(0f, (Hp + h) * 0.5f, zf), new Vector3(Lp, h - Hp, t));

            // os oitões (o perfil do holandês, fechados) e o telhado
            PerfilHolandes(W, h, CumeeiraDoCeleiro, out float kx, out float ky);
            float topo = h + CumeeiraDoCeleiro;
            foreach (int lado in new[] { -1, 1 })
            {
                float zo = lado * D * 0.5f, zi = lado * (D * 0.5f - t);
                Vector3[] Perfil(float z) => new[]
                {
                    M.MultiplyPoint3x4(new Vector3(-W * 0.5f, h, z)), M.MultiplyPoint3x4(new Vector3(-kx, ky, z)), M.MultiplyPoint3x4(new Vector3(0f, topo, z)),
                    M.MultiplyPoint3x4(new Vector3(kx, ky, z)), M.MultiplyPoint3x4(new Vector3(W * 0.5f, h, z)),
                };
                vis.Solido(Perfil(zo), Perfil(zi), pintada);
            }
            TelhadoHolandes(vis, col, M, r, W, D, h, CumeeiraDoCeleiro, antes);

            // as quinas e os batentes do portão (em branco)
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Bloco(vis, M, new Vector3(sx * (W * 0.5f - 0.07f), h * 0.5f, sz * (D * 0.5f - 0.07f)), new Vector3(0.26f, h, 0.26f), "PlacaBranca");
            foreach (int s in new[] { -1, 1 })
                Bloco(vis, M, new Vector3(s * (Lp * 0.5f + 0.08f), Hp * 0.5f, -D * 0.5f + 0.08f), new Vector3(0.18f, Hp, 0.3f), "PlacaBranca");
            Bloco(vis, M, new Vector3(0f, Hp + 0.08f, -D * 0.5f + 0.08f), new Vector3(Lp + 0.34f, 0.18f, 0.3f), "PlacaBranca");

            // as ripas (as tábuas na vertical), a cada 1,5 m, nas paredes de fora
            const float passo = 1.5f, larguraDaRipa = 0.09f, saiDaRipa = 0.03f;
            float alturaDaRipa = h - 0.2f;
            for (float x = -W * 0.5f + 0.9f; x <= W * 0.5f - 0.9f; x += passo)
            {
                Ripa(vis, M, new Vector3(x, 0.15f, D * 0.5f), Vector3.forward, Vector3.right, alturaDaRipa, larguraDaRipa, saiDaRipa, "CarroVinho");
                if (Mathf.Abs(x) > Lp * 0.5f + 0.35f)
                    Ripa(vis, M, new Vector3(x, 0.15f, -D * 0.5f), Vector3.back, Vector3.right, alturaDaRipa, larguraDaRipa, saiDaRipa, "CarroVinho");
                else if (h - Hp - 0.6f > 0.4f)
                    Ripa(vis, M, new Vector3(x, Hp + 0.45f, -D * 0.5f), Vector3.back, Vector3.right, h - Hp - 0.6f, larguraDaRipa, saiDaRipa, "CarroVinho");
            }
            float[] janelas = { -D * 0.25f, D * 0.25f };
            for (float z = -D * 0.5f + 0.9f; z <= D * 0.5f - 0.9f; z += passo)
            {
                bool naJanela = Mathf.Abs(z - janelas[0]) < 0.75f || Mathf.Abs(z - janelas[1]) < 0.75f;
                if (naJanela) continue;
                foreach (int s in new[] { -1, 1 })
                    Ripa(vis, M, new Vector3(s * W * 0.5f, 0.15f, z), new Vector3(s, 0f, 0f), Vector3.forward, alturaDaRipa, larguraDaRipa, saiDaRipa, "CarroVinho");
            }

            // as janelas dos lados (o vidro sujo por fora e por dentro, a moldura branca)
            if (h >= 3.5f)
                foreach (int s in new[] { -1, 1 })
                    foreach (float zj in janelas)
                    {
                        var fora = new Vector3(s, 0f, 0f);
                        var meio = new Vector3(s * (W * 0.5f + 0.012f), Mathf.Min(2.4f, h - 1f), zj);
                        Retangulo(vis, M, meio, Vector3.forward, Vector3.up, 0.9f, 0.9f, fora, "VidroSujo");
                        Retangulo(vis, M, new Vector3(s * (W * 0.5f - t - 0.012f), meio.y, zj), Vector3.forward, Vector3.up, 0.9f, 0.9f, -fora, "VidroSujo");
                        var mm = meio + fora * 0.004f;
                        Retangulo(vis, M, mm + Vector3.up * 0.5f, Vector3.forward, Vector3.up, 1.1f, 0.1f, fora, "PlacaBranca");
                        Retangulo(vis, M, mm - Vector3.up * 0.5f, Vector3.forward, Vector3.up, 1.1f, 0.1f, fora, "PlacaBranca");
                        Retangulo(vis, M, mm + Vector3.forward * 0.5f, Vector3.forward, Vector3.up, 0.1f, 0.9f, fora, "PlacaBranca");
                        Retangulo(vis, M, mm - Vector3.forward * 0.5f, Vector3.forward, Vector3.up, 0.1f, 0.9f, fora, "PlacaBranca");
                    }

            // o trilho e o portão de correr: duas folhas vermelhas com a moldura e o "X" brancos, por fora
            Bloco(vis, M, new Vector3(0f, Hp + 0.32f, -D * 0.5f - 0.12f), new Vector3(2f * Lp + 0.4f, 0.1f, 0.1f), "Metal");
            float Lw = Lp * 0.5f + 0.1f, Hw = Hp + 0.12f, zl = -D * 0.5f - 0.1f;
            void Folha(float x, float caida)
            {
                var F = M * Matrix4x4.TRS(new Vector3(x, Hw * 0.5f - Mathf.Abs(caida) * 0.02f, zl), Quaternion.Euler(0f, 0f, caida), Vector3.one);
                vis.Caixa(F, new Vector3(Lw, Hw, 0.06f), "CarroVinho");
                float hw = Lw * 0.5f, hh = Hw * 0.5f, b = 0.13f, zq = -0.036f;
                Retangulo(vis, F, new Vector3(0f, hh - b * 0.5f, zq), Vector3.right, Vector3.up, Lw, b, Vector3.back, "PlacaBranca");
                Retangulo(vis, F, new Vector3(0f, -hh + b * 0.5f, zq), Vector3.right, Vector3.up, Lw, b, Vector3.back, "PlacaBranca");
                Retangulo(vis, F, new Vector3(-hw + b * 0.5f, 0f, zq), Vector3.right, Vector3.up, b, Hw - 2f * b, Vector3.back, "PlacaBranca");
                Retangulo(vis, F, new Vector3(hw - b * 0.5f, 0f, zq), Vector3.right, Vector3.up, b, Hw - 2f * b, Vector3.back, "PlacaBranca");
                float dx = Lw - 2f * b, dy = Hw - 2f * b, diag = Mathf.Sqrt(dx * dx + dy * dy);
                foreach (int sd in new[] { -1, 1 })
                {
                    var u = new Vector3(dx, sd * dy, 0f) / diag;
                    var v = Vector3.Cross(Vector3.forward, u);
                    Retangulo(vis, F, new Vector3(0f, 0f, zq - 0.002f), u, v, diag, b, Vector3.back, "PlacaBranca");
                }
                if (col != null) col.Add((F.MultiplyPoint3x4(Vector3.zero), new Vector3(Lw, Hw, 0.08f), GiroDe(F)));
            }
            float fechadaE = -(Lw * 0.5f) + 0.05f, fechadaD = Lw * 0.5f - 0.05f, abertaE = -(Lp * 0.5f + Lw * 0.5f), abertaD = Lp * 0.5f + Lw * 0.5f;
            switch (estado)
            {
                case EstadoDaFazenda.Saqueada:
                    Folha(abertaE, 0f);
                    Folha(abertaD + 0.15f, Entre(r, 5f, 9f));   // a folha da direita saiu do trilho
                    break;
                case EstadoDaFazenda.Fortificada:
                    Folha(fechadaE, 0f);
                    Folha(fechadaD, 0f);
                    // as tábuas pregadas por cima
                    for (float y = 1.0f; y < Hp - 0.3f; y += 1.1f)
                    {
                        var giro = Quaternion.Euler(0f, 0f, Entre(r, -4f, 4f));
                        Bloco(vis, M, new Vector3(Entre(r, -0.2f, 0.2f), y, -D * 0.5f - 0.17f), giro, new Vector3(Lp + 0.8f, 0.22f, 0.05f), "MadeiraVelha");
                    }
                    break;
                default:
                    Folha(abertaE, 0f);
                    Folha(fechadaD, 0f);
                    break;
            }

            // a porta do palheiro no oitão da frente (o vão escuro, a moldura branca, as duas folhas) e a viga da roldana
            float pw = 1.7f, py0 = h + 0.35f;
            float ph = Mathf.Min(1.8f, h + MeiaAltura(W, h, kx, ky, topo, pw * 0.5f + 0.15f) - py0 - 0.2f);
            if (ph > 0.8f)
            {
                float zg = -D * 0.5f - 0.012f;
                var meioDaPorta = new Vector3(0f, py0 + ph * 0.5f, zg);
                Retangulo(vis, M, meioDaPorta, Vector3.right, Vector3.up, pw, ph, Vector3.back, "Oleo");
                var mm = meioDaPorta + Vector3.back * 0.004f;
                Retangulo(vis, M, mm + Vector3.up * (ph * 0.5f + 0.06f), Vector3.right, Vector3.up, pw + 0.24f, 0.12f, Vector3.back, "PlacaBranca");
                Retangulo(vis, M, mm - Vector3.up * (ph * 0.5f + 0.06f), Vector3.right, Vector3.up, pw + 0.24f, 0.12f, Vector3.back, "PlacaBranca");
                Retangulo(vis, M, mm + Vector3.right * (pw * 0.5f + 0.06f), Vector3.right, Vector3.up, 0.12f, ph, Vector3.back, "PlacaBranca");
                Retangulo(vis, M, mm - Vector3.right * (pw * 0.5f + 0.06f), Vector3.right, Vector3.up, 0.12f, ph, Vector3.back, "PlacaBranca");
                bool abertaEsq = estado != EstadoDaFazenda.Fortificada, abertaDir = estado == EstadoDaFazenda.Saqueada;
                foreach (int s in new[] { -1, 1 })
                {
                    bool aberta = s < 0 ? abertaEsq : abertaDir;
                    // a dobradiça na beira de fora do vão; aberta, a folha gira 100° para fora
                    var D0 = M * Matrix4x4.TRS(new Vector3(s * pw * 0.5f, py0 + ph * 0.5f, -D * 0.5f - 0.04f), Quaternion.Euler(0f, aberta ? -s * 100f : 0f, 0f), Vector3.one);
                    vis.Caixa(D0 * Matrix4x4.Translate(new Vector3(-s * pw * 0.25f, 0f, 0f)), new Vector3(pw * 0.5f, ph, 0.05f), "CarroVinho");
                }
            }
            Bloco(vis, M, new Vector3(0f, topo - 0.3f, -D * 0.5f - 0.55f), new Vector3(0.2f, 0.25f, 1.3f), "MadeiraVelha");
            vis.Cilindro(M * Matrix4x4.TRS(new Vector3(0.04f, topo - 0.62f, -D * 0.5f - 1.05f), Quaternion.Euler(0f, 0f, 90f), Vector3.one), 0.14f, 0.14f, 0.08f, 6, "Metal");
            Bloco(vis, M, new Vector3(0f, topo - 0.62f - 1.25f, -D * 0.5f - 1.19f), new Vector3(0.03f, 2.4f, 0.03f), "Saco");

            // as baias: as divisórias de tábua dos dois lados do corredor e a frente de cada uma (duas tábuas e o mourão do
            // portãozinho, que fica aberto: 1 m sem tábua na ponta da frente)
            int nBaias = Baias(D, out float zIni);
            if (baia >= 1f && nBaias > 0)
                foreach (int s in new[] { -1, 1 })
                {
                    for (int k = 0; k <= nBaias; k++)
                    {
                        var meio = new Vector3(s * (a + baia * 0.5f), piso + 0.675f, zIni + k * ComprimentoDaBaia);
                        var tam = new Vector3(baia, 1.35f, 0.06f);
                        Bloco(vis, M, meio, tam, "MadeiraVelha");
                        Colide(col, M, meio, tam);
                    }
                    for (int k = 0; k < nBaias; k++)
                    {
                        float zk = zIni + k * ComprimentoDaBaia, comp = ComprimentoDaBaia - 1f, zm = zk + 1f + comp * 0.5f;
                        Bloco(vis, M, new Vector3(s * a, piso + 0.55f, zm), new Vector3(0.06f, 0.12f, comp), "MadeiraVelha");
                        Bloco(vis, M, new Vector3(s * a, piso + 1.15f, zm), new Vector3(0.06f, 0.12f, comp), "MadeiraVelha");
                        Bloco(vis, M, new Vector3(s * a, piso + 0.68f, zk + 1f), new Vector3(0.1f, 1.36f, 0.1f), "TroncoEscuro");
                        Colide(col, M, new Vector3(s * a, piso + 0.68f, zm), new Vector3(0.08f, 1.36f, comp));
                    }
                }

            // a bancada no fundo (do lado +x) e a prateleira em cima dela
            var tampo = BancadaDoCeleiro(W, D);
            Bloco(vis, M, tampo + new Vector3(0f, -0.03f, 0f), new Vector3(2.2f, 0.06f, 0.8f), "Madeira");
            foreach (int s in new[] { -1, 1 })
                Bloco(vis, M, new Vector3(tampo.x + s * 1.02f, piso + 0.45f, tampo.z), new Vector3(0.08f, 0.9f, 0.7f), "MadeiraVelha");
            Bloco(vis, M, new Vector3(tampo.x, piso + 1.65f, D * 0.5f - t - 0.17f), new Vector3(2.0f, 0.04f, 0.3f), "MadeiraVelha");
            Colide(col, M, new Vector3(tampo.x, piso + 0.47f, tampo.z), new Vector3(2.2f, 0.95f, 0.8f));
        }

        // a meia altura do oitão (acima de h) numa distância x do meio
        static float MeiaAltura(float W, float h, float kx, float ky, float topo, float x)
        {
            x = Mathf.Abs(x);
            if (x >= W * 0.5f) return 0f;
            float y = x <= kx ? Mathf.Lerp(topo, ky, x / Mathf.Max(kx, 0.01f)) : Mathf.Lerp(ky, h, (x - kx) / Mathf.Max(W * 0.5f - kx, 0.01f));
            return y - h;
        }

        /// <summary>
        /// O galpão do feno (o sítio de feno): 3 paredes de tábua (o fundo e os lados), a frente aberta com os pilares e a viga,
        /// o telhado de uma água de chapa (alto na frente, baixo no fundo) e os caibros. W × D × h (a altura da frente); o meio
        /// no chão, a boca em -z. ≤ 400 triângulos.
        /// </summary>
        public static void GalpaoAberto(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r,
                                        float W, float D, float h, bool antes = false)
        {
            r = Sorte(r);
            float hb = Mathf.Max(2.4f, h - 1.2f);
            const float t = 0.15f;
            // o chão de terra batida
            Bloco(vis, M, new Vector3(0f, 0f, 0f), new Vector3(W, 0.2f, D), "Terra");
            Colide(col, M, Vector3.zero, new Vector3(W, 0.2f, D));
            // o fundo e os lados (os lados acompanham o telhado)
            Bloco(vis, M, new Vector3(0f, hb * 0.5f, D * 0.5f - t * 0.5f), new Vector3(W, hb, t), "MadeiraVelha");
            Colide(col, M, new Vector3(0f, hb * 0.5f, D * 0.5f - t * 0.5f), new Vector3(W, hb, t));
            foreach (int s in new[] { -1, 1 })
            {
                float xo = s * W * 0.5f, xi = s * (W * 0.5f - t);
                Vector3[] Lado(float x) => new[]
                {
                    M.MultiplyPoint3x4(new Vector3(x, 0.1f, -D * 0.5f + 0.2f)), M.MultiplyPoint3x4(new Vector3(x, 0.1f, D * 0.5f)),
                    M.MultiplyPoint3x4(new Vector3(x, hb, D * 0.5f)), M.MultiplyPoint3x4(new Vector3(x, h, -D * 0.5f + 0.2f)),
                };
                vis.Solido(Lado(xo), Lado(xi), "MadeiraVelha");
                Colide(col, M, new Vector3((xo + xi) * 0.5f, (h + hb) * 0.25f, 0.1f), new Vector3(t, (h + hb) * 0.5f, D - 0.2f));
            }
            // os pilares da frente e a viga em cima deles
            int pilares = Mathf.Max(2, Mathf.CeilToInt(W / 4f) + 1);
            for (int k = 0; k < pilares; k++)
            {
                float x = Mathf.Lerp(-W * 0.5f + 0.12f, W * 0.5f - 0.12f, k / (float)(pilares - 1));
                var meio = new Vector3(x, h * 0.5f, -D * 0.5f + 0.12f);
                Bloco(vis, M, meio, new Vector3(0.2f, h, 0.2f), "TroncoEscuro");
                Colide(col, M, meio, new Vector3(0.22f, h, 0.22f));
            }
            Bloco(vis, M, new Vector3(0f, h - 0.125f, -D * 0.5f + 0.12f), new Vector3(W, 0.25f, 0.22f), "TroncoEscuro");
            // os caibros, do alto da frente ao baixo do fundo
            foreach (float x in new[] { -W * 0.25f, 0f, W * 0.25f })
            {
                var a = new Vector3(x, h - 0.1f, -D * 0.5f + 0.12f);
                var b = new Vector3(x, hb - 0.1f, D * 0.5f - 0.1f);
                Bloco(vis, M, (a + b) * 0.5f, Quaternion.LookRotation(b - a), new Vector3(0.12f, 0.16f, (b - a).magnitude), "Madeira");
            }
            // o telhado de uma água (as chapas em faixas: por cima e por baixo)
            var A = new Vector3(0f, h + 0.08f, -D * 0.5f - 0.5f);
            var B = new Vector3(0f, hb + 0.08f, D * 0.5f + 0.4f);
            var desce = B - A;
            var n = new Vector3(0f, -desce.z, desce.y).normalized;
            if (n.y < 0f) n = -n;
            int faixas = Mathf.Max(3, Mathf.RoundToInt(W / 3f));
            for (int k = 0; k < faixas; k++)
            {
                if (!antes && Chance(r) < 0.05f) continue;
                string cor = antes ? "Metal" : (Chance(r) < 0.45f ? "Ferrugem" : "Metal");
                float x0 = Mathf.Lerp(-W * 0.5f - 0.3f, W * 0.5f + 0.3f, k / (float)faixas), x1 = Mathf.Lerp(-W * 0.5f - 0.3f, W * 0.5f + 0.3f, (k + 1) / (float)faixas);
                Vector3 X0 = new Vector3(x0, 0f, 0f), X1 = new Vector3(x1, 0f, 0f), e = n * 0.03f;
                Quad(vis, M, A + X0 + e, A + X1 + e, B + X1 + e, B + X0 + e, n, cor);
                Quad(vis, M, A + X0 - e, A + X1 - e, B + X1 - e, B + X0 - e, -n, cor);
            }
            Colide(col, M, new Vector3(0f, (h + hb) * 0.5f + 0.1f, 0f), new Vector3(W + 0.6f, h - hb + 0.25f, D + 0.9f));
        }

        // ------------------------------------------------------------------ a ruína

        /// <summary>
        /// A ruína (a casa ou o celeiro queimados): o piso queimado, a chaminé de tijolo em pé (se pedir), os tocos das 4 paredes
        /// (de 0,4 a 1,4 m, a madeira queimada), as 3 vigas caídas, os esteios queimados de pé e o entulho. W × D, o meio no chão,
        /// a frente em -z. ≤ 400 triângulos.
        /// </summary>
        public static void Ruina(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r,
                                 float W, float D, bool chamine, float alturaDaChamine = 7f)
        {
            r = Sorte(r);
            // o piso
            Bloco(vis, M, new Vector3(0f, 0.05f, 0f), new Vector3(W, 0.3f, D), Cor.PorNormal("Oleo", "Concreto"));
            Colide(col, M, new Vector3(0f, 0.05f, 0f), new Vector3(W, 0.3f, D));
            // os tocos das paredes
            const float t = 0.25f;
            var paredes = new[]
            {
                (new Vector3(-W * 0.5f, 0f, -D * 0.5f), new Vector3(W * 0.5f, 0f, -D * 0.5f)),
                (new Vector3(-W * 0.5f, 0f, D * 0.5f), new Vector3(W * 0.5f, 0f, D * 0.5f)),
                (new Vector3(-W * 0.5f, 0f, -D * 0.5f), new Vector3(-W * 0.5f, 0f, D * 0.5f)),
                (new Vector3(W * 0.5f, 0f, -D * 0.5f), new Vector3(W * 0.5f, 0f, D * 0.5f)),
            };
            foreach (var (pa, pb) in paredes)
            {
                float comp = Vector3.Distance(pa, pb);
                int k = comp > 12f ? 4 : 3;
                var dir = (pb - pa) / comp;
                float giro = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                for (int i = 0; i < k; i++)
                {
                    if (Chance(r) < 0.2f) continue;
                    float alto = Entre(r, 0.4f, 1.4f);
                    var meio = Vector3.Lerp(pa, pb, (i + 0.5f) / k) + Vector3.up * (0.2f + alto * 0.5f);
                    var tam = new Vector3(t, alto, comp / k - 0.15f);
                    Bloco(vis, M, meio, Quaternion.Euler(0f, giro, 0f), tam, "TroncoEscuro");
                    Colide(col, M, meio, tam, giro);
                }
            }
            // a chaminé de tijolo, de pé, encostada num lado
            if (chamine)
            {
                float x = -W * 0.5f + 0.9f, z = D * 0.15f, hc = Mathf.Max(3f, alturaDaChamine);
                Bloco(vis, M, new Vector3(x, 0.2f + 0.7f, z), new Vector3(1.6f, 1.4f, 1.0f), "Tijolo");
                Bloco(vis, M, new Vector3(x, 0.2f + hc * 0.5f, z), new Vector3(0.9f, hc, 0.7f), "Tijolo");
                Bloco(vis, M, new Vector3(x, 0.2f + hc + 0.07f, z), new Vector3(1.05f, 0.15f, 0.85f), "TijoloEscuro");
                Colide(col, M, new Vector3(x, 0.2f + 0.7f, z), new Vector3(1.6f, 1.4f, 1.0f));
                Colide(col, M, new Vector3(x, 0.2f + hc * 0.5f, z), new Vector3(0.9f, hc, 0.7f));
            }
            // as vigas caídas (uma ponta no chão, a outra num toco)
            for (int i = 0; i < 3; i++)
            {
                float comp = W * Entre(r, 0.5f, 0.8f), giro = Entre(r, 0f, 180f), inclina = Entre(r, 8f, 20f);
                var meio = new Vector3(Entre(r, -W * 0.25f, W * 0.25f), 0.2f + comp * 0.5f * Mathf.Sin(inclina * Mathf.Deg2Rad) + 0.12f, Entre(r, -D * 0.25f, D * 0.25f));
                Bloco(vis, M, meio, Quaternion.Euler(-inclina, giro, 0f), new Vector3(0.22f, 0.22f, comp), "TroncoEscuro");
                Colide(col, M, meio, new Vector3(0.3f, 0.3f + comp * Mathf.Sin(inclina * Mathf.Deg2Rad), comp * Mathf.Cos(inclina * Mathf.Deg2Rad)), giro);
            }
            // os esteios queimados de pé (o que se vê de longe)
            for (int i = 0; i < 3; i++)
            {
                float alto = Entre(r, 1.6f, 3.4f);
                var meio = new Vector3((i == 1 ? 1 : -1) * (W * 0.5f - 0.3f) * Entre(r, 0.4f, 1f), 0.2f + alto * 0.5f, (i == 2 ? 1 : -1) * (D * 0.5f - 0.3f) * Entre(r, 0.3f, 1f));
                Bloco(vis, M, meio, Quaternion.Euler(Entre(r, -6f, 6f), 0f, Entre(r, -6f, 6f)), new Vector3(0.2f, alto, 0.2f), "TroncoEscuro");
                Colide(col, M, meio, new Vector3(0.24f, alto, 0.24f));
            }
            // o entulho
            for (int i = 0; i < 4; i++)
            {
                var tam = new Vector3(Entre(r, 0.8f, 2f), Entre(r, 0.2f, 0.55f), Entre(r, 0.8f, 2f));
                var meio = new Vector3(Entre(r, -W * 0.35f, W * 0.35f), 0.2f + tam.y * 0.5f, Entre(r, -D * 0.35f, D * 0.35f));
                float giro = Entre(r, 0f, 90f);
                Bloco(vis, M, meio, Quaternion.Euler(0f, giro, 0f), tam, i % 2 == 0 ? "Entulho" : "Oleo");
                if (tam.y > 0.35f) Colide(col, M, meio, tam, giro);
            }
        }

        // ------------------------------------------------------------------ o silo e o moinho

        /// <summary>
        /// O silo: o cilindro de r 3 × 16 m (16 lados; fora do Antes, umas chapas enferrujadas), a cúpula de 4 anéis (o topo a
        /// ~18 m), as 4 cintas de ferrugem, a escada do lado da frente (-z: 2 trilhos e 16 degraus) e a base de concreto
        /// (r 3,3 × 0,3). Na queimada, todo em FerrugemEscura. A colisão: 2 caixas 6 × 16 × 6 (0° e 45°). &lt; 800 triângulos.
        /// </summary>
        public static void Silo(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r,
                                EstadoDaFazenda estado = EstadoDaFazenda.Intacta, bool antes = false)
        {
            r = Sorte(r);
            const int lados = 16;
            bool queimado = !antes && estado == EstadoDaFazenda.Queimada;
            string chapa = queimado ? "FerrugemEscura" : "Metal";
            Cor corpo = chapa;
            if (!antes && !queimado)
            {
                var ferrugem = new bool[lados];
                for (int i = 0; i < lados; i++) ferrugem[i] = Chance(r) < 0.25f;
                var volta = M.inverse;
                corpo = Cor.Por((n, c) =>
                {
                    var l = volta.MultiplyVector(n);
                    if (Mathf.Abs(l.y) > 0.7f) return "Metal";
                    float angulo = Mathf.Repeat(Mathf.Atan2(l.z, l.x), Mathf.PI * 2f);
                    int lado = Mathf.Clamp(Mathf.FloorToInt(angulo / (Mathf.PI * 2f / lados)), 0, lados - 1);
                    return ferrugem[lado] ? "Ferrugem" : "Metal";
                });
            }
            vis.Cilindro(M, RaioDoSilo + 0.3f, RaioDoSilo + 0.3f, 0.3f, lados, "Concreto");
            vis.Cilindro(M * Matrix4x4.Translate(new Vector3(0f, 0.3f, 0f)), RaioDoSilo, RaioDoSilo, AlturaDoSilo - 0.3f, lados, corpo, tampas: false);
            // a cúpula: 4 anéis (0°, 25°, 50°, 72°) e a ponta
            float[] ang = { 0f, 25f, 50f, 72f };
            float alturaDaCupula = TopoDoSilo - AlturaDoSilo;
            float R(int k) => RaioDoSilo * Mathf.Cos(ang[k] * Mathf.Deg2Rad);
            float Y(int k) => AlturaDoSilo + alturaDaCupula * Mathf.Sin(ang[k] * Mathf.Deg2Rad);
            for (int k = 0; k < 3; k++)
                vis.Cilindro(M * Matrix4x4.Translate(new Vector3(0f, Y(k), 0f)), R(k), R(k + 1), Y(k + 1) - Y(k), lados, chapa, tampas: false);
            vis.Cilindro(M * Matrix4x4.Translate(new Vector3(0f, Y(3), 0f)), R(3), 0f, TopoDoSilo - Y(3), lados, chapa, tampas: false);
            // as cintas
            foreach (float y in new[] { 3.2f, 6.8f, 10.4f, 14f })
                vis.Cilindro(M * Matrix4x4.Translate(new Vector3(0f, y, 0f)), RaioDoSilo + 0.05f, RaioDoSilo + 0.05f, 0.22f, lados, queimado ? "FerrugemEscura" : "Ferrugem", tampas: false);
            // a escada (do lado -z)
            float ze = -(RaioDoSilo + 0.28f);
            string ferro = queimado ? "FerrugemEscura" : antes ? "Metal" : "Ferrugem";
            foreach (int s in new[] { -1, 1 })
                Bloco(vis, M, new Vector3(s * 0.22f, 0.3f + 8.05f, ze), new Vector3(0.06f, 16.1f, 0.06f), ferro);
            for (int k = 0; k < 16; k++)
            {
                float y = 0.8f + k;
                Haste(vis, M, new Vector3(-0.22f, y, ze), new Vector3(0.22f, y, ze), 0.02f, 4, ferro);
            }
            Colide(col, M, new Vector3(0f, AlturaDoSilo * 0.5f, 0f), new Vector3(2f * RaioDoSilo, AlturaDoSilo, 2f * RaioDoSilo), 0f);
            Colide(col, M, new Vector3(0f, AlturaDoSilo * 0.5f, 0f), new Vector3(2f * RaioDoSilo, AlturaDoSilo, 2f * RaioDoSilo), 45f);
        }

        /// <summary>
        /// O moinho americano (sem o rotor): a torre de treliça de 4 pés (tubos de 6 lados, 11 m, a base de 2,6 m e o topo de
        /// 0,8 m), 5 níveis de travessas e as diagonais, a haste da bomba, a plataforma, a cabeça e o leme (para +z: o rotor,
        /// à parte, vai no <see cref="CuboDoMoinho"/>, de frente para -z). A colisão: 4 caixas finas nos pés (até a metade).
        /// ≤ 500 triângulos.
        /// </summary>
        public static void Moinho(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r,
                                  EstadoDaFazenda estado = EstadoDaFazenda.Intacta, bool antes = false)
        {
            r = Sorte(r);
            bool queimado = !antes && estado == EstadoDaFazenda.Queimada;
            string ferro = queimado ? "FerrugemEscura" : "Metal", travessa = queimado ? "FerrugemEscura" : antes ? "Metal" : "Ferrugem";
            const float H = AlturaDoMoinho, embaixo = 1.3f, emCima = 0.4f;
            Vector3 Pe(int sx, int sz, float y)
            {
                float s = Mathf.Lerp(embaixo, emCima, y / H);
                return new Vector3(sx * s, y, sz * s);
            }
            var cantos = new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) };
            foreach (var (sx, sz) in cantos)
            {
                Haste(vis, M, Pe(sx, sz, 0f), Pe(sx, sz, H), 0.06f, 6, ferro);
                var p = Pe(sx, sz, 2.75f);
                Colide(col, M, p, new Vector3(0.55f, 5.5f, 0.55f));
            }
            float[] niveis = { 1.2f, 3.3f, 5.4f, 7.5f, 9.6f };
            for (int k = 0; k < niveis.Length; k++)
                for (int c = 0; c < 4; c++)
                {
                    var (ax, az) = cantos[c];
                    var (bx, bz) = cantos[(c + 1) % 4];
                    Haste(vis, M, Pe(ax, az, niveis[k]), Pe(bx, bz, niveis[k]), 0.03f, 4, travessa);
                    if (k + 1 < niveis.Length)
                    {
                        // a diagonal, em zigue-zague
                        if ((k + c) % 2 == 0) Haste(vis, M, Pe(ax, az, niveis[k]), Pe(bx, bz, niveis[k + 1]), 0.02f, 4, travessa);
                        else Haste(vis, M, Pe(bx, bz, niveis[k]), Pe(ax, az, niveis[k + 1]), 0.02f, 4, travessa);
                    }
                }
            // a haste da bomba, no meio
            Haste(vis, M, new Vector3(0f, 0f, 0f), new Vector3(0f, H, 0f), 0.025f, 4, ferro);
            // a plataforma e a cabeça (o pino, a caixa das engrenagens, o eixo até o cubo e o leme)
            Bloco(vis, M, new Vector3(0f, H - 0.4f, 0f), new Vector3(1.3f, 0.06f, 1.3f), antes ? "Madeira" : "MadeiraVelha");
            Haste(vis, M, new Vector3(0f, H, 0f), new Vector3(0f, CuboDoMoinho.y - 0.15f, 0f), 0.08f, 6, ferro);
            Bloco(vis, M, new Vector3(0f, CuboDoMoinho.y, -0.1f), new Vector3(0.45f, 0.42f, 0.9f), ferro);
            Haste(vis, M, new Vector3(0f, CuboDoMoinho.y, -0.55f), CuboDoMoinho, 0.04f, 6, ferro);
            Haste(vis, M, new Vector3(0f, CuboDoMoinho.y, 0.35f), new Vector3(0f, CuboDoMoinho.y + 0.1f, 2.1f), 0.03f, 4, ferro);
            Bloco(vis, M, new Vector3(0f, CuboDoMoinho.y + 0.15f, 2.3f), new Vector3(0.03f, 0.8f, 1.2f), ferro);
        }

        /// <summary>
        /// O rotor do moinho (uma malha à parte, que gira em volta do z dela): 18 pás de 1,1 m (as duas faces, com o passo de
        /// 25°) e o cubo; o diâmetro de 2,4 m. A origem no meio do cubo; vai no <see cref="CuboDoMoinho"/> do moinho, com o
        /// mesmo giro dele. ≤ 120 triângulos.
        /// </summary>
        public static void RotorDoMoinho(MalhaDeObra vis, Matrix4x4 M, System.Random r = null, bool antes = false)
        {
            r = Sorte(r);
            const int pas = 18;
            const float r0 = RaioDoRotor - 1.1f + 0.02f, r1 = RaioDoRotor, w0 = 0.06f, w1 = 0.14f, passoDaPa = 25f * Mathf.Deg2Rad;
            for (int i = 0; i < pas; i++)
            {
                float a = i * Mathf.PI * 2f / pas;
                var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                var tangente = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                var largura = tangente * Mathf.Cos(passoDaPa) + Vector3.forward * Mathf.Sin(passoDaPa);
                var n = Vector3.Cross(radial, largura).normalized;
                string cor = antes ? "Metal" : (Chance(r) < 0.2f ? "Ferrugem" : "Metal");
                Vector3 p0 = radial * r0 - largura * w0, p1 = radial * r1 - largura * w1, p2 = radial * r1 + largura * w1, p3 = radial * r0 + largura * w0;
                Quad(vis, M, p0, p1, p2, p3, n, cor);
                Quad(vis, M, p0, p1, p2, p3, -n, cor);
            }
            vis.Cilindro(M * Matrix4x4.TRS(new Vector3(0f, 0f, -0.15f), Quaternion.Euler(90f, 0f, 0f), Vector3.one), 0.15f, 0.15f, 0.3f, 8, "Metal");
        }

        // ------------------------------------------------------------------ as peças do campo

        /// <summary>
        /// A cerca de a até b (no quadro de M; a altura de cada ponta vai no y): mourões a cada 2,4 m (0,14 × 1,3) e 3 tábuas de
        /// madeira velha em cada vão (fora do Antes, uma ou outra falta ou pende). A colisão: 1 caixa por trecho. 48 por vão.
        /// </summary>
        public static void Cerca(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r,
                                 Vector3 a, Vector3 b, bool antes = false)
        {
            r = Sorte(r);
            var d = b - a;
            var dh = new Vector3(d.x, 0f, d.z);
            float comp = dh.magnitude;
            if (comp < 0.3f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(comp / VaoDaCerca));
            var giro = Quaternion.LookRotation(dh / comp);
            var lado = giro * Vector3.left * 0.09f;
            var postes = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                postes[i] = Vector3.Lerp(a, b, i / (float)n);
                var torto = antes ? Quaternion.identity : Quaternion.Euler(Entre(r, -3f, 3f), 0f, Entre(r, -3f, 3f));
                Bloco(vis, M, postes[i] + Vector3.up * 0.6f, giro * torto, new Vector3(0.14f, 1.3f, 0.14f), "TroncoEscuro");
            }
            float[] alturas = { 0.3f, 0.68f, 1.06f };
            for (int i = 0; i < n; i++)
                foreach (float y in alturas)
                {
                    if (!antes && Chance(r) < 0.07f) continue;
                    var q0 = postes[i] + Vector3.up * y + lado;
                    var q1 = postes[i + 1] + Vector3.up * y + lado;
                    if (!antes && Chance(r) < 0.05f) q1.y = Mathf.Max(postes[i + 1].y + 0.05f, q1.y - 0.55f);   // pendendo
                    var dir = q1 - q0;
                    Bloco(vis, M, (q0 + q1) * 0.5f, Quaternion.LookRotation(dir), new Vector3(0.03f, 0.12f, dir.magnitude + 0.1f), "MadeiraVelha");
                }
            Colide(col, M, (a + b) * 0.5f + Vector3.up * 0.62f, new Vector3(0.2f, 1.3f + Mathf.Abs(d.y), comp), Mathf.Atan2(dh.x, dh.z) * Mathf.Rad2Deg);
        }

        /// <summary>O cocho: 2,4 × 0,5 × 0,6 m, 5 tábuas (as cabeceiras são os pés). 1 caixa. 60 triângulos.</summary>
        public static void Cocho(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            const string cor = "MadeiraVelha";
            Bloco(vis, M, new Vector3(0f, 0.38f, -0.22f), new Vector3(2.4f, 0.44f, 0.05f), cor);
            Bloco(vis, M, new Vector3(0f, 0.38f, 0.22f), new Vector3(2.4f, 0.44f, 0.05f), cor);
            Bloco(vis, M, new Vector3(-1.17f, 0.3f, 0f), new Vector3(0.06f, 0.6f, 0.5f), cor);
            Bloco(vis, M, new Vector3(1.17f, 0.3f, 0f), new Vector3(0.06f, 0.6f, 0.5f), cor);
            Bloco(vis, M, new Vector3(0f, 0.17f, 0f), new Vector3(2.28f, 0.05f, 0.4f), cor);
            Colide(col, M, new Vector3(0f, 0.3f, 0f), new Vector3(2.4f, 0.6f, 0.5f));
        }

        /// <summary>
        /// O trator largado: o chassi, o capô, a cabine aberta (4 colunas e o teto), as rodas de trás (r 0,8 × 0,45) e as da frente
        /// (r 0,45), de 12 lados, com os aros, o escapamento, o banco e o volante; CarroVinho, Ferrugem e Pneu. A frente em -z.
        /// 2 caixas. ~600 triângulos.
        /// </summary>
        public static void Trator(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r, bool antes = false)
        {
            r = Sorte(r);
            string vinho = "CarroVinho", ferr = "Ferrugem";
            string capo = !antes && Chance(r) < 0.35f ? "Ferrugem" : vinho;
            void Roda(Vector3 c, float raio, float largura)
            {
                vis.Cilindro(M * Matrix4x4.TRS(c + Vector3.right * (largura * 0.5f), Quaternion.Euler(0f, 0f, 90f), Vector3.one), raio, raio, largura, 12, "Pneu");
                vis.Cilindro(M * Matrix4x4.TRS(c + Vector3.right * (largura * 0.5f + 0.01f), Quaternion.Euler(0f, 0f, 90f), Vector3.one), raio * 0.55f, raio * 0.55f, largura + 0.02f, 8, ferr);
            }
            foreach (int s in new[] { -1, 1 })
            {
                Roda(new Vector3(s * 0.845f, 0.8f, 0.75f), 0.8f, 0.45f);
                Roda(new Vector3(s * 0.62f, 0.45f, -1.35f), 0.45f, 0.25f);
            }
            // o chassi, os eixos, o capô com a grade e o corpo de trás
            Bloco(vis, M, new Vector3(0f, 0.62f, -0.35f), new Vector3(0.62f, 0.32f, 2.5f), ferr);
            Bloco(vis, M, new Vector3(0f, 0.45f, -1.35f), new Vector3(1.1f, 0.12f, 0.12f), ferr);
            Bloco(vis, M, new Vector3(0f, 0.8f, 0.75f), new Vector3(1.3f, 0.18f, 0.18f), ferr);
            Bloco(vis, M, new Vector3(0f, 1.05f, -0.95f), new Vector3(0.7f, 0.62f, 1.5f), capo);
            Retangulo(vis, M, new Vector3(0f, 1.05f, -1.705f), Vector3.right, Vector3.up, 0.6f, 0.5f, Vector3.back, "Grade");
            Bloco(vis, M, new Vector3(0f, 1.0f, 0.7f), new Vector3(0.95f, 0.65f, 1.0f), vinho);
            // os paralamas de trás
            foreach (int s in new[] { -1, 1 })
            {
                Bloco(vis, M, new Vector3(s * 0.845f, 1.68f, 0.75f), new Vector3(0.55f, 0.05f, 1.35f), vinho);
                Bloco(vis, M, new Vector3(s * 0.57f, 1.35f, 0.75f), new Vector3(0.04f, 0.7f, 1.0f), vinho);
            }
            // o banco, o volante e o escapamento
            Bloco(vis, M, new Vector3(0f, 1.5f, 0.95f), new Vector3(0.5f, 0.1f, 0.45f), "Pneu");
            Bloco(vis, M, new Vector3(0f, 1.75f, 1.2f), new Vector3(0.5f, 0.45f, 0.07f), "Pneu");
            Haste(vis, M, new Vector3(0f, 1.3f, 0.15f), new Vector3(0f, 1.8f, 0.5f), 0.03f, 4, "Poste");
            vis.Cilindro(M * Matrix4x4.TRS(new Vector3(0f, 1.8f, 0.5f), Quaternion.Euler(-35f, 0f, 0f), Vector3.one), 0.2f, 0.2f, 0.03f, 10, "Pneu");
            Haste(vis, M, new Vector3(0.22f, 1.35f, -1.25f), new Vector3(0.22f, 2.35f, -1.25f), 0.045f, 6, "Oleo");
            // a cabine aberta: as 4 colunas e o teto
            foreach (int s in new[] { -1, 1 })
            {
                Bloco(vis, M, new Vector3(s * 0.6f, 2.22f, 1.4f), new Vector3(0.07f, 1.05f, 0.07f), vinho);
                Bloco(vis, M, new Vector3(s * 0.6f, 2.05f, 0.35f), new Vector3(0.07f, 1.4f, 0.07f), vinho);
            }
            Bloco(vis, M, new Vector3(0f, 2.78f, 0.88f), new Vector3(1.35f, 0.05f, 1.4f), antes ? vinho : (Chance(r) < 0.5f ? ferr : vinho));
            Colide(col, M, new Vector3(0f, 0.75f, -0.85f), new Vector3(1.4f, 1.5f, 1.9f));
            Colide(col, M, new Vector3(0f, 1.4f, 0.75f), new Vector3(2.2f, 2.8f, 1.7f));
        }

        /// <summary>O fardo redondo: r 0,7 × 1,2 deitado (o eixo em x), 10 lados, Feno com as pontas em FenoEscuro; fora do Antes, achatado e mais escuro. 1 caixa. 36 triângulos.</summary>
        public static void FardoRedondo(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r, bool antes = false)
        {
            r = Sorte(r);
            float achata = antes ? 1f : Entre(r, 0.88f, 0.96f);
            string lados = !antes && Chance(r) < 0.5f ? "FenoEscuro" : "Feno";
            var eixo = M.MultiplyVector(Vector3.right).normalized;
            Cor cor = Cor.Por((n, c) => Mathf.Abs(Vector3.Dot(n, eixo)) > 0.7f ? "FenoEscuro" : lados);
            vis.Cilindro(M * Matrix4x4.TRS(new Vector3(0.6f, 0.7f * achata, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(achata, 1f, 1f)), 0.7f, 0.7f, 1.2f, 10, cor);
            Colide(col, M, new Vector3(0f, 0.7f * achata, 0f), new Vector3(1.2f, 1.4f * achata, 1.4f));
        }

        /// <summary>O fardo quadrado: 0,5 (x) × 0,45 (y) × 1,0 (z), de palha. 1 caixa. 12 triângulos.</summary>
        public static void FardoQuadrado(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            Bloco(vis, M, new Vector3(0f, 0.225f, 0f), new Vector3(0.5f, 0.45f, 1.0f), "Palha");
            Colide(col, M, new Vector3(0f, 0.225f, 0f), new Vector3(0.5f, 0.45f, 1.0f));
        }

        /// <summary>
        /// O poste do espantalho (o do Oco preso): o poste de 2,6 m (0,12) e a travessa de 1,8 m na <see cref="AlturaDaTravessa"/>,
        /// de madeira velha; as cordas de saco nos pulsos (com as pontas pendendo) e uma na cintura (o laço em volta do poste e do
        /// Oco). Sem o chapéu (é do Oco). O Oco fica em <see cref="PeDoOcoNoPoste"/>, olhando para -z. Só o poste colide. ≤ 120.
        /// </summary>
        public static void PosteDoEspantalho(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            Bloco(vis, M, new Vector3(0f, 1.25f, 0f), new Vector3(0.12f, 2.6f, 0.12f), "MadeiraVelha");
            Bloco(vis, M, new Vector3(0f, AlturaDaTravessa, -0.11f), new Vector3(1.8f, 0.1f, 0.1f), "MadeiraVelha");
            foreach (var p in new[] { PulsoEsquerdoNoPoste, PulsoDireitoNoPoste })
            {
                vis.Cilindro(M * Matrix4x4.TRS(p + Vector3.right * 0.05f, Quaternion.Euler(0f, 0f, 90f), Vector3.one), 0.07f, 0.07f, 0.1f, 6, "Saco", tampas: false);
                Bloco(vis, M, p + new Vector3(Mathf.Sign(p.x) * 0.03f, -0.17f, -0.06f), new Vector3(0.025f, 0.3f, 0.025f), "Saco");
            }
            vis.Cilindro(M * Matrix4x4.Translate(new Vector3(0f, 1.0f, -0.13f)), 0.24f, 0.24f, 0.06f, 8, "Saco", tampas: false);
            Colide(col, M, new Vector3(0f, 1.25f, 0f), new Vector3(0.14f, 2.6f, 0.14f));
        }

        /// <summary>O chapéu de palha (uma malha pequena à parte): a aba (um disco de 10 lados, as duas faces) e a copa (um cone). A origem na base da copa. 26 triângulos.</summary>
        public static void ChapeuDePalha(MalhaDeObra vis, Matrix4x4 M, System.Random r = null)
        {
            const int lados = 10;
            var aba = new Vector3[lados];
            for (int i = 0; i < lados; i++)
            {
                float a = i * Mathf.PI * 2f / lados;
                aba[i] = M.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * 0.36f, 0f, Mathf.Sin(a) * 0.36f));
            }
            var cima = M.MultiplyVector(Vector3.up);
            vis.Face(aba, cima, "Palha");
            vis.Face(aba, -cima, "Palha");
            vis.Cilindro(M, 0.15f, 0f, 0.17f, lados, "Palha", tampas: false);
        }

        /// <summary>
        /// O espantalho de palha do Antes (sem Oco): o poste e a travessa, a camisa xadrez (PersianaVinho) com as mangas na
        /// travessa e a palha saindo dos punhos e do pescoço, a calça, a cabeça de saco com o rosto e o chapéu. Só o poste
        /// colide. ≤ 200 triângulos.
        /// </summary>
        public static void EspantalhoDePalha(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            Bloco(vis, M, new Vector3(0f, 1.25f, 0f), new Vector3(0.12f, 2.6f, 0.12f), "MadeiraVelha");
            Bloco(vis, M, new Vector3(0f, AlturaDaTravessa, -0.11f), new Vector3(1.8f, 0.1f, 0.1f), "MadeiraVelha");
            Bloco(vis, M, new Vector3(0f, 1.22f, -0.15f), new Vector3(0.42f, 0.56f, 0.2f), "PersianaVinho");
            foreach (int s in new[] { -1, 1 })
            {
                Bloco(vis, M, new Vector3(s * 0.5f, AlturaDaTravessa, -0.12f), new Vector3(0.62f, 0.17f, 0.17f), "PersianaVinho");
                Bloco(vis, M, new Vector3(s * 0.85f, AlturaDaTravessa, -0.12f), new Vector3(0.1f, 0.12f, 0.12f), "Palha");
                Bloco(vis, M, new Vector3(s * 0.1f, 0.66f, -0.15f), new Vector3(0.16f, 0.56f, 0.16f), "ParedeAzulEscura");
            }
            Bloco(vis, M, new Vector3(0f, 1.54f, -0.14f), new Vector3(0.14f, 0.1f, 0.14f), "Palha");
            // a cabeça de saco (um lado de frente para -z) e o rosto
            vis.Cilindro(M * Matrix4x4.TRS(new Vector3(0f, 1.58f, -0.14f), Quaternion.Euler(0f, 22.5f, 0f), Vector3.one), 0.14f, 0.13f, 0.3f, 8, "Saco");
            float zr = -0.14f - 0.14f * Mathf.Cos(22.5f * Mathf.Deg2Rad) - 0.006f;
            foreach (int s in new[] { -1, 1 })
                Retangulo(vis, M, new Vector3(s * 0.045f, 1.77f, zr), Vector3.right, Vector3.up, 0.04f, 0.04f, Vector3.back, "Oleo");
            Retangulo(vis, M, new Vector3(0f, 1.67f, zr), Vector3.right, Vector3.up, 0.09f, 0.02f, Vector3.back, "Oleo");
            ChapeuDePalha(vis, M * Matrix4x4.TRS(new Vector3(0f, 1.88f, -0.14f), Quaternion.Euler(-8f, 0f, Entre(r, -6f, 6f)), Vector3.one));
            Colide(col, M, new Vector3(0f, 1.25f, 0f), new Vector3(0.14f, 2.6f, 0.14f));
        }

        /// <summary>O baú fechado: 1,0 × 0,6 × 0,55 m de madeira (o corpo e a tampa) com 2 cintas de ferrugem. A boca para -z. 1 caixa. 36 triângulos.</summary>
        public static void Bau(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            Bloco(vis, M, new Vector3(0f, 0.21f, 0f), new Vector3(1.0f, 0.42f, 0.55f), "Madeira");
            Bloco(vis, M, new Vector3(0f, 0.51f, 0f), new Vector3(1.02f, 0.18f, 0.57f), "Madeira");
            foreach (float x in new[] { -0.3f, 0.3f })
            {
                Retangulo(vis, M, new Vector3(x, 0.3f, -0.29f), Vector3.right, Vector3.up, 0.06f, 0.6f, Vector3.back, "Ferrugem");
                Retangulo(vis, M, new Vector3(x, 0.604f, 0f), Vector3.right, Vector3.forward, 0.06f, 0.58f, Vector3.up, "Ferrugem");
                Retangulo(vis, M, new Vector3(x, 0.3f, 0.29f), Vector3.right, Vector3.up, 0.06f, 0.6f, Vector3.forward, "Ferrugem");
            }
            Colide(col, M, new Vector3(0f, 0.3f, 0f), TamanhoDoBau);
        }

        /// <summary>
        /// O baú aberto (revirado): o corpo oco (as paredes por fora e por dentro, o fundo por dentro) e a tampa aberta para trás,
        /// a 70° do chão (110° da fechada). 1 caixa (só o corpo). ~38 triângulos.
        /// </summary>
        public static void BauAberto(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            CaixaAberta(vis, M, Vector3.zero, new Vector3(1.0f, 0.42f, 0.55f), "Madeira", "MadeiraVelha");
            var T = M * Matrix4x4.TRS(new Vector3(0f, 0.42f, 0.285f), Quaternion.Euler(110f, 0f, 0f), Vector3.one);
            vis.Caixa(T * Matrix4x4.Translate(new Vector3(0f, 0.09f, -0.285f)), new Vector3(1.02f, 0.18f, 0.57f), "Madeira");
            foreach (float x in new[] { -0.3f, 0.3f })
            {
                Retangulo(vis, T, new Vector3(x, 0.184f, -0.285f), Vector3.right, Vector3.forward, 0.06f, 0.57f, Vector3.up, "Ferrugem");
                Retangulo(vis, M, new Vector3(x, 0.21f, -0.279f), Vector3.right, Vector3.up, 0.06f, 0.42f, Vector3.back, "Ferrugem");
            }
            Colide(col, M, new Vector3(0f, 0.21f, 0f), new Vector3(1.0f, 0.42f, 0.55f));
        }

        /// <summary>O caixote fechado: 0,7 × 0,5 × 0,45 m, as tábuas de madeira com frestas e o papelão por dentro. 1 caixa. 30 triângulos.</summary>
        public static void Caixote(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            const float hx = 0.34f, hz = 0.215f, alto = 0.48f;
            // o papelão (os 4 lados e a tampa)
            Quad(vis, M, new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz), new Vector3(hx, alto, -hz), new Vector3(-hx, alto, -hz), Vector3.back, "Papelao");
            Quad(vis, M, new Vector3(-hx, 0f, hz), new Vector3(hx, 0f, hz), new Vector3(hx, alto, hz), new Vector3(-hx, alto, hz), Vector3.forward, "Papelao");
            Quad(vis, M, new Vector3(-hx, 0f, -hz), new Vector3(-hx, 0f, hz), new Vector3(-hx, alto, hz), new Vector3(-hx, alto, -hz), Vector3.left, "Papelao");
            Quad(vis, M, new Vector3(hx, 0f, -hz), new Vector3(hx, 0f, hz), new Vector3(hx, alto, hz), new Vector3(hx, alto, -hz), Vector3.right, "Papelao");
            Quad(vis, M, new Vector3(-hx, alto, -hz), new Vector3(hx, alto, -hz), new Vector3(hx, alto, hz), new Vector3(-hx, alto, hz), Vector3.up, "Papelao");
            TabuasDoCaixote(vis, M, true, true);
            Colide(col, M, new Vector3(0f, 0.25f, 0f), TamanhoDoCaixote);
        }

        /// <summary>O caixote aberto (revirado): o papelão por fora e por dentro, sem a tampa. 1 caixa. 30 triângulos.</summary>
        public static void CaixoteAberto(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            CaixaAberta(vis, M, Vector3.zero, new Vector3(0.68f, 0.48f, 0.43f), "Papelao", "Papelao");
            TabuasDoCaixote(vis, M, false, false);
            Colide(col, M, new Vector3(0f, 0.25f, 0f), TamanhoDoCaixote);
        }

        // as tábuas do caixote (1 cm por fora do papelão): 2 na frente e 2 atrás; nos lados, 2 (ou 1); em cima, 2 (se tiver tampa)
        static void TabuasDoCaixote(MalhaDeObra vis, Matrix4x4 M, bool ladosDuplos, bool tampa)
        {
            const float hx = 0.35f, hz = 0.225f;
            foreach (float y in new[] { 0.12f, 0.37f })
            {
                Retangulo(vis, M, new Vector3(0f, y, -hz), Vector3.right, Vector3.up, 2f * hx, 0.16f, Vector3.back, "Madeira");
                Retangulo(vis, M, new Vector3(0f, y, hz), Vector3.right, Vector3.up, 2f * hx, 0.16f, Vector3.forward, "Madeira");
            }
            foreach (int s in new[] { -1, 1 })
            {
                if (ladosDuplos)
                    foreach (float y in new[] { 0.12f, 0.37f })
                        Retangulo(vis, M, new Vector3(s * hx, y, 0f), Vector3.forward, Vector3.up, 2f * hz, 0.16f, new Vector3(s, 0f, 0f), "Madeira");
                else
                    Retangulo(vis, M, new Vector3(s * hx, 0.25f, 0f), Vector3.forward, Vector3.up, 2f * hz, 0.2f, new Vector3(s, 0f, 0f), "Madeira");
            }
            if (tampa)
                foreach (float z in new[] { -0.125f, 0.125f })
                    Retangulo(vis, M, new Vector3(0f, 0.49f, z), Vector3.right, Vector3.forward, 2f * hx, 0.17f, Vector3.up, "Madeira");
        }

        /// <summary>
        /// A caixa de correio: o poste de madeira e a caixa de metal (a boca para -z, a estrada) com a bandeira vermelha no +x.
        /// O nome vai pelo c.Letreiro, na obra (<see cref="NomeNaCaixaDeCorreio"/>). Sem colisão. 28 triângulos.
        /// </summary>
        public static void CaixaDeCorreio(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            Bloco(vis, M, new Vector3(0f, 0.55f, 0f), new Vector3(0.1f, 1.1f, 0.1f), "MadeiraVelha");
            Bloco(vis, M, new Vector3(0f, 1.2f, -0.05f), new Vector3(0.22f, 0.2f, 0.5f), "Metal");
            RetanguloDuplo(vis, M, new Vector3(0.125f, 1.33f, 0.12f), Vector3.forward, Vector3.up, 0.1f, 0.22f, Vector3.right, "PlacaVermelha");
        }

        /// <summary>
        /// A banca vazia da beira da estrada: a bancada de 3 × 0,9 × 0,9 m (o freguês do lado -z), os 2 postes de trás, o toldo
        /// listrado de vermelho e branco (fora do Antes, uma listra rasgada), a placa em cima (o texto pelo c.Letreiro, na
        /// <see cref="PlacaDaBanca"/>) e duas caixas de feira vazias. 1 caixa. ≤ 160 triângulos.
        /// </summary>
        public static void BancaVazia(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r, bool antes = false)
        {
            r = Sorte(r);
            const string madeira = "MadeiraVelha";
            Bloco(vis, M, new Vector3(0f, 0.9f, 0f), new Vector3(3.1f, 0.05f, 1.0f), madeira);
            Bloco(vis, M, new Vector3(0f, 0.44f, -0.45f), new Vector3(3.0f, 0.86f, 0.04f), madeira);
            foreach (int s in new[] { -1, 1 })
            {
                Bloco(vis, M, new Vector3(s * 1.5f, 0.44f, 0f), new Vector3(0.04f, 0.86f, 0.9f), madeira);
                Bloco(vis, M, new Vector3(s * 1.45f, 1.2f, 0.5f), new Vector3(0.09f, 2.4f, 0.09f), madeira);
            }
            // o toldo: de trás (2,3 m) para a frente (1,95 m), 6 listras
            Vector3 tras = new Vector3(0f, 2.3f, 0.5f), frente = new Vector3(0f, 1.95f, -0.85f);
            var desce = frente - tras;
            var n = new Vector3(0f, -desce.z, desce.y).normalized;
            if (n.y < 0f) n = -n;
            int rasgada = antes ? -1 : r.Next(6);
            for (int k = 0; k < 6; k++)
            {
                if (k == rasgada) continue;
                float x0 = -1.55f + k * (3.1f / 6f), x1 = x0 + 3.1f / 6f;
                string cor = k % 2 == 0 ? "PlacaVermelha" : "PlacaBranca";
                Vector3 X0 = new Vector3(x0, 0f, 0f), X1 = new Vector3(x1, 0f, 0f);
                Quad(vis, M, tras + X0, tras + X1, frente + X1, frente + X0, n, cor);
                Quad(vis, M, tras + X0, tras + X1, frente + X1, frente + X0, -n, cor);
            }
            // a placa
            Bloco(vis, M, new Vector3(0f, PlacaDaBanca.y, 0.5f), antes ? Quaternion.identity : Quaternion.Euler(0f, 0f, Entre(r, -4f, 4f)),
                  new Vector3(LarguraDaPlacaDaBanca, AlturaDaPlacaDaBanca, 0.04f), "PlacaBranca");
            // as caixas de feira vazias (uma na bancada, outra no chão, ao lado)
            CaixaAberta(vis, M, new Vector3(0.8f, 0.925f, 0.05f), new Vector3(0.6f, 0.28f, 0.4f), "Madeira", "MadeiraVelha");
            CaixaAberta(vis, M * Matrix4x4.TRS(new Vector3(1.95f, 0f, 0.2f), Quaternion.Euler(0f, 15f, 0f), Vector3.one), Vector3.zero, new Vector3(0.6f, 0.28f, 0.4f), "Madeira", "MadeiraVelha");
            Colide(col, M, new Vector3(0f, 0.47f, 0f), new Vector3(3.1f, 0.95f, 1.0f));
        }

        // ------------------------------------------------------------------ o milho

        /// <summary>
        /// O pé de milho de reserva (sem as malhas do Milho_A/B do FBX), em 3 níveis: 0 (perto: o caule de 2,2 m de 4 lados, 4
        /// folhas de duas faces, a espiga e o pendão; 36 triângulos), 1 (o caule de 3 lados e 2 folhas; 14) e 2 (longe: uma
        /// pirâmide fina de 3 faces; 3). A origem no pé; para o desenho por instâncias.
        /// </summary>
        public static void PeDeMilho(MalhaDeObra vis, Matrix4x4 M, int nivel, System.Random r = null)
        {
            const float alto = 2.2f;
            if (nivel >= 2)
            {
                var pts = new Vector3[3];
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2f / 3f;
                    pts[i] = new Vector3(Mathf.Cos(a) * 0.25f, 0f, Mathf.Sin(a) * 0.25f);
                }
                var topo = new Vector3(0f, alto, 0f);
                for (int i = 0; i < 3; i++)
                {
                    var p0 = pts[i];
                    var p1 = pts[(i + 1) % 3];
                    var fora = (p0 + p1) * 0.5f;
                    vis.Face(new[] { M.MultiplyPoint3x4(p0), M.MultiplyPoint3x4(p1), M.MultiplyPoint3x4(topo) }, M.MultiplyVector(fora), "MilhoSeco");
                }
                return;
            }
            Haste(vis, M, Vector3.zero, new Vector3(0f, alto, 0f), 0.025f, nivel == 0 ? 4 : 3, "MilhoEscuro");
            float[] alturas = nivel == 0 ? new[] { 0.7f, 1.0f, 1.3f, 1.6f } : new[] { 0.85f, 1.45f };
            float[] giros = nivel == 0 ? new[] { 0f, 110f, 200f, 300f } : new[] { 30f, 210f };
            for (int i = 0; i < alturas.Length; i++)
            {
                float g = giros[i] * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g));
                var lado = new Vector3(-dir.z, 0f, dir.x);
                var b = new Vector3(0f, alturas[i], 0f);
                var ponta = b + dir * 0.65f + Vector3.up * 0.1f;
                var p0 = b + lado * 0.045f;
                var p1 = b - lado * 0.045f;
                var p2 = ponta - lado * 0.012f;
                var p3 = ponta + lado * 0.012f;
                var n = Vector3.Cross(ponta - b, lado);
                Quad(vis, M, p0, p1, p2, p3, n, "MilhoSeco");
                Quad(vis, M, p0, p1, p2, p3, -n, "MilhoSeco");
            }
            if (nivel == 0)
            {
                vis.Cilindro(M * Matrix4x4.TRS(new Vector3(0.05f, 1.15f, 0f), Quaternion.Euler(0f, 0f, -20f), Vector3.one), 0.045f, 0.02f, 0.24f, 4, "Palha", tampas: false);
                RetanguloDuplo(vis, M, new Vector3(0f, alto + 0.12f, 0f), Vector3.right, Vector3.up, 0.12f, 0.25f, Vector3.forward, "Palha");
            }
        }

        /// <summary>A grade do milharal de longe sobre um retângulo: nx × nz células de até 'passo' m (as alturas vão em [nx + 1, nz + 1]).</summary>
        public static void GradeDoMilharal(Rect rect, float passo, out int nx, out int nz)
        {
            nx = Mathf.Max(1, Mathf.CeilToInt(rect.width / Mathf.Max(1f, passo) - 0.001f));
            nz = Mathf.Max(1, Mathf.CeilToInt(rect.height / Mathf.Max(1f, passo) - 0.001f));
        }

        /// <summary>O ponto (i, j) da grade (o x e o z), para quem enche as alturas.</summary>
        public static Vector2 PontoDaGrade(Rect rect, int nx, int nz, int i, int j) =>
            new Vector2(rect.xMin + rect.width * i / nx, rect.yMin + rect.height * j / nz);

        // a altura do chão num ponto (fx, fz ∈ [0, 1]) da grade dada (null = 0), pela interpolação das 4 em volta
        static float AlturaNaGrade(float[,] alturas, float fx, float fz)
        {
            if (alturas == null) return 0f;
            int ax = alturas.GetLength(0) - 1, az = alturas.GetLength(1) - 1;
            if (ax < 0 || az < 0) return 0f;
            float x = Mathf.Clamp01(fx) * ax, z = Mathf.Clamp01(fz) * az;
            int i0 = Mathf.Min(Mathf.FloorToInt(x), ax), j0 = Mathf.Min(Mathf.FloorToInt(z), az);
            int i1 = Mathf.Min(i0 + 1, ax), j1 = Mathf.Min(j0 + 1, az);
            float tx = x - i0, tz = z - j0;
            return Mathf.Lerp(Mathf.Lerp(alturas[i0, j0], alturas[i1, j0], tx), Mathf.Lerp(alturas[i0, j1], alturas[i1, j1], tx), tz);
        }

        // a altura, a cor de cima (e a mais escura) e a dos lados do milharal em cada estado
        static void CoresDoMilharal(EstadoDoMilharal e, out float alto, out string cima, out string cimaEscura, out string lados)
        {
            switch (e)
            {
                case EstadoDoMilharal.Colhido: alto = 0.45f; cima = "Palha"; cimaEscura = "GramaSeca"; lados = "GramaSeca"; break;
                case EstadoDoMilharal.Queimado: alto = 0.3f; cima = "Oleo"; cimaEscura = "TroncoEscuro"; lados = "TroncoEscuro"; break;
                default: alto = AlturaDoMilharalDeLonge; cima = "MilhoSeco"; cimaEscura = "MilhoEscuro"; lados = "MilhoEscuro"; break;
            }
        }

        /// <summary>
        /// O milharal de longe: a tampa a 1,9 m sobre o relevo (a grade de <see cref="PassoDoMilharalDeLonge"/> m, com as alturas
        /// do chão dadas em [nx + 1, nz + 1] pelo <see cref="GradeDoMilharal"/>, relativas ao y = 0 de M; null = plano) e as 4
        /// bordas até o chão. O retângulo no plano x-z de M. Colhido e queimado ficam baixos. ~40 + 2 triângulos por célula.
        /// </summary>
        public static void MilharalDeLonge(MalhaDeObra vis, Matrix4x4 M, Rect rect, float[,] alturas,
                                           EstadoDoMilharal estado = EstadoDoMilharal.Alto, System.Random r = null)
        {
            r = Sorte(r);
            GradeDoMilharal(rect, PassoDoMilharalDeLonge, out int nx, out int nz);
            CoresDoMilharal(estado, out float alto, out string cima, out string cimaEscura, out string lados);
            Vector3 P(int i, int j, float sobe)
            {
                var q = PontoDaGrade(rect, nx, nz, i, j);
                return new Vector3(q.x, AlturaNaGrade(alturas, i / (float)nx, j / (float)nz) + sobe, q.y);
            }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    Quad(vis, M, P(i, j, alto), P(i + 1, j, alto), P(i + 1, j + 1, alto), P(i, j + 1, alto), Vector3.up, Chance(r) < 0.18f ? cimaEscura : cima);
            const float enterra = -0.3f;
            for (int i = 0; i < nx; i++)
            {
                Quad(vis, M, P(i, 0, enterra), P(i + 1, 0, enterra), P(i + 1, 0, alto), P(i, 0, alto), Vector3.back, lados);
                Quad(vis, M, P(i, nz, enterra), P(i + 1, nz, enterra), P(i + 1, nz, alto), P(i, nz, alto), Vector3.forward, lados);
            }
            for (int j = 0; j < nz; j++)
            {
                Quad(vis, M, P(0, j, enterra), P(0, j + 1, enterra), P(0, j + 1, alto), P(0, j, alto), Vector3.left, lados);
                Quad(vis, M, P(nx, j, enterra), P(nx, j + 1, enterra), P(nx, j + 1, alto), P(nx, j, alto), Vector3.right, lados);
            }
        }

        // ------------------------------------------------------------------ as silhuetas de longe (o projeto, 9.4)

        /// <summary>As 6 cores das silhuetas (a tabela da 9.4).</summary>
        public enum CorDaSilhueta { MetalDoSilo = 0, Moinho = 1, Celeiro = 2, Casa = 3, Telhado = 4, Milho = 5 }

        /// <summary>
        /// As 6 cores (no espaço linear, como os vértices chegam ao shader): as da Paleta (o Metal, o Poste, o CarroVinho, o
        /// CarroBranco, o telhado entre o TelhadoEscuro e as chapas de Ferrugem, o MilhoSeco). A conferir na foto da obra a 90 m.
        /// </summary>
        public static readonly Color32[] CoresDaSilhueta =
        {
            Linear(94, 98, 102), Linear(70, 74, 78), Linear(107, 52, 52), Linear(180, 178, 166), Linear(84, 68, 62), Linear(143, 127, 87),
        };
        // a queimada: o silo em FerrugemEscura e a ruína e o milho queimado quase pretos
        static readonly Color32 SiloQueimado = Linear(90, 52, 36), Queimado = Linear(44, 38, 34);

        // de sRGB (a Paleta.png) para linear (o projeto está no espaço linear), sem nada da Unity (seguro em qualquer thread)
        static Color32 Linear(int r, int g, int b)
        {
            byte L(int c)
            {
                double s = c / 255.0;
                double l = s <= 0.04045 ? s / 12.92 : System.Math.Pow((s + 0.055) / 1.055, 2.4);
                return (byte)System.Math.Round(l * 255.0);
            }
            return new Color32(L(r), L(g), L(b), 255);
        }

        static Color32 CorS(CorDaSilhueta c) => CoresDaSilhueta[(int)c];

        // o silo e o moinho da silhueta (o que a caixa de longe das obras não mostra)
        static void SiloEMoinhoDeLonge(SilhuetaDeLonge s, ArranjoDaFazenda a, bool queimada)
        {
            foreach (var p in a.Silos)
            {
                var pe = new Vector3(p.x, 0f, p.y);
                var cor = queimada ? SiloQueimado : CorS(CorDaSilhueta.MetalDoSilo);
                s.Cilindro(pe, RaioDoSilo, RaioDoSilo, AlturaDoSilo, 8, cor);
                s.Cilindro(pe + Vector3.up * AlturaDoSilo, RaioDoSilo, 0f, TopoDoSilo - AlturaDoSilo, 8, cor);
            }
            if (a.TemMoinho)
            {
                var pe = new Vector3(a.Moinho.x, 0f, a.Moinho.y);
                var cor = queimada ? SiloQueimado : CorS(CorDaSilhueta.Moinho);
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                    s.Haste(pe + new Vector3(sx * 1.3f, 0f, sz * 1.3f), pe + new Vector3(sx * 0.4f, AlturaDoMoinho, sz * 0.4f), 0.16f, cor);
                if (!queimada)
                {
                    // o disco do rotor (8 lados, as duas faces), de frente para -z
                    var c = pe + CuboDoMoinho;
                    var pts = new Vector3[8];
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = i * Mathf.PI * 2f / 8f;
                        pts[i] = c + new Vector3(Mathf.Cos(ang) * RaioDoRotor, Mathf.Sin(ang) * RaioDoRotor, 0f);
                    }
                    s.Face(pts, Vector3.back, cor);
                    s.Face(pts, Vector3.forward, cor);
                }
            }
        }

        /// <summary>
        /// A silhueta de perto (o projeto, 9.4): só o silo (8 lados e o cone) e o moinho (4 pés e o disco de 8 lados), no quadro
        /// do par. Na queimada, o silo enferrujado e o moinho sem o rotor. No Antes, passe Intacta. ≤ 300 triângulos.
        /// </summary>
        public static SilhuetaDeLonge SilhuetaPerto(DesenhoDaFazenda d, EstadoDaFazenda estado)
        {
            var s = new SilhuetaDeLonge();
            SiloEMoinhoDeLonge(s, Arranjo(d), estado == EstadoDaFazenda.Queimada);
            return s;
        }

        /// <summary>
        /// A silhueta inteira (o projeto, 9.4): o silo, o moinho, a casa e o celeiro como prismas com o telhado (a queimada sem a
        /// casa e com o celeiro baixo) e a tampa do milharal (grossa: ~4 células no lado maior; as alturas do chão como as do
        /// <see cref="MilharalDeLonge"/>, pela grade de 10 m do <see cref="GradeDoMilharal"/>; null = plano). No quadro do par;
        /// o milharal pelo estado (o padrão: o <see cref="FazendasDaParteC.Milharal"/> fora do Antes). ≤ 1.000 triângulos.
        /// </summary>
        public static SilhuetaDeLonge SilhuetaInteira(DesenhoDaFazenda d, EstadoDaFazenda estado, float[,] alturasDoMilharal = null, EstadoDoMilharal? milharal = null)
        {
            var a = Arranjo(d);
            var s = new SilhuetaDeLonge();
            bool queimada = estado == EstadoDaFazenda.Queimada;
            SiloEMoinhoDeLonge(s, a, queimada);
            // a casa: o prisma e o telhado de duas águas (a cumeeira ao longo de x)
            if (!queimada)
            {
                var c = new Vector3(a.Casa.x, 0f, a.Casa.y);
                float w = a.TamanhoDaCasa.x * 0.5f, dd = a.TamanhoDaCasa.y * 0.5f, hp = a.ParedesDaCasa, cume = hp + 2.4f;
                var parede = CorS(CorDaSilhueta.Casa);
                var telhado = CorS(CorDaSilhueta.Telhado);
                Vector3 P(float x, float y, float z) => c + new Vector3(x, y, z);
                s.Quad(P(-w, 0, -dd), P(w, 0, -dd), P(w, hp, -dd), P(-w, hp, -dd), Vector3.back, parede);
                s.Quad(P(-w, 0, dd), P(w, 0, dd), P(w, hp, dd), P(-w, hp, dd), Vector3.forward, parede);
                s.Face(new[] { P(-w, 0, -dd), P(-w, 0, dd), P(-w, hp, dd), P(-w, cume, 0), P(-w, hp, -dd) }, Vector3.left, parede);
                s.Face(new[] { P(w, 0, -dd), P(w, 0, dd), P(w, hp, dd), P(w, cume, 0), P(w, hp, -dd) }, Vector3.right, parede);
                s.Quad(P(-w - 0.4f, hp - 0.2f, -dd - 0.5f), P(w + 0.4f, hp - 0.2f, -dd - 0.5f), P(w + 0.4f, cume, 0), P(-w - 0.4f, cume, 0), new Vector3(0, 1, -1), telhado);
                s.Quad(P(-w - 0.4f, hp - 0.2f, dd + 0.5f), P(w + 0.4f, hp - 0.2f, dd + 0.5f), P(w + 0.4f, cume, 0), P(-w - 0.4f, cume, 0), new Vector3(0, 1, 1), telhado);
            }
            // o celeiro: o holandês (a cumeeira ao longo de z, o portão em -z) ou o galpão; na queimada, baixo e escuro
            {
                var c = new Vector3(a.Celeiro.x, 0f, a.Celeiro.y);
                float W = a.TamanhoDoCeleiro.x, w = W * 0.5f, dd = a.TamanhoDoCeleiro.y * 0.5f, h = a.ParedeDoCeleiro;
                Vector3 P(float x, float y, float z) => c + new Vector3(x, y, z);
                if (queimada) s.Caixa(c + Vector3.up * 0.75f, new Vector3(W, 1.5f, 2f * dd), Queimado);
                else if (a.Galpao)
                {
                    float hb = Mathf.Max(2.4f, h - 1.2f);
                    var cor = CorS(CorDaSilhueta.Celeiro);
                    s.Face(new[] { P(-w, 0, -dd), P(-w, 0, dd), P(-w, hb, dd), P(-w, h, -dd) }, Vector3.left, Linear(110, 94, 76));
                    s.Face(new[] { P(w, 0, -dd), P(w, 0, dd), P(w, hb, dd), P(w, h, -dd) }, Vector3.right, Linear(110, 94, 76));
                    s.Quad(P(-w, 0, dd), P(w, 0, dd), P(w, hb, dd), P(-w, hb, dd), Vector3.forward, Linear(110, 94, 76));
                    s.Quad(P(-w - 0.3f, h, -dd - 0.5f), P(w + 0.3f, h, -dd - 0.5f), P(w + 0.3f, hb, dd + 0.4f), P(-w - 0.3f, hb, dd + 0.4f), Vector3.up, CorS(CorDaSilhueta.Telhado));
                    _ = cor;
                }
                else
                {
                    var cor = CorS(CorDaSilhueta.Celeiro);
                    var telhado = CorS(CorDaSilhueta.Telhado);
                    PerfilHolandes(W, h, CumeeiraDoCeleiro, out float kx, out float ky);
                    float topo = h + CumeeiraDoCeleiro;
                    s.Quad(P(-w, 0, -dd), P(-w, 0, dd), P(-w, h, dd), P(-w, h, -dd), Vector3.left, cor);
                    s.Quad(P(w, 0, -dd), P(w, 0, dd), P(w, h, dd), P(w, h, -dd), Vector3.right, cor);
                    foreach (int sz in new[] { -1, 1 })
                    {
                        float z = sz * dd;
                        s.Face(new[] { P(-w, 0, z), P(w, 0, z), P(w, h, z), P(kx, ky, z), P(0, topo, z), P(-kx, ky, z), P(-w, h, z) }, new Vector3(0, 0, sz), cor);
                    }
                    foreach (int sx in new[] { -1, 1 })
                    {
                        s.Quad(P(sx * (w + 0.3f), h - 0.25f, -dd - 0.3f), P(sx * kx, ky, -dd - 0.3f), P(sx * kx, ky, dd + 0.3f), P(sx * (w + 0.3f), h - 0.25f, dd + 0.3f), new Vector3(sx, 0.6f, 0), telhado);
                        s.Quad(P(sx * kx, ky, -dd - 0.3f), P(0, topo, -dd - 0.3f), P(0, topo, dd + 0.3f), P(sx * kx, ky, dd + 0.3f), new Vector3(sx * 0.4f, 1f, 0), telhado);
                    }
                }
            }
            // a tampa do milharal (grossa)
            if (a.Milharal.width > 0f)
            {
                var e = milharal ?? (estado == EstadoDaFazenda.Fortificada ? EstadoDoMilharal.Colhido : queimada ? EstadoDoMilharal.Queimado : EstadoDoMilharal.Alto);
                CoresDoMilharal(e, out float alto, out _, out _, out _);
                var cor = e == EstadoDoMilharal.Alto ? CorS(CorDaSilhueta.Milho) : e == EstadoDoMilharal.Colhido ? Linear(176, 157, 110) : Queimado;
                var rect = a.Milharal;
                GradeDoMilharal(rect, Mathf.Max(rect.width, rect.height) / 4f, out int nx, out int nz);
                Vector3 P(int i, int j, float sobe)
                {
                    var q = PontoDaGrade(rect, nx, nz, i, j);
                    return new Vector3(q.x, AlturaNaGrade(alturasDoMilharal, i / (float)nx, j / (float)nz) + sobe, q.y);
                }
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                        s.Quad(P(i, j, alto), P(i + 1, j, alto), P(i + 1, j + 1, alto), P(i, j + 1, alto), Vector3.up, cor);
                for (int i = 0; i < nx; i++)
                {
                    s.Quad(P(i, 0, -0.3f), P(i + 1, 0, -0.3f), P(i + 1, 0, alto), P(i, 0, alto), Vector3.back, cor);
                    s.Quad(P(i, nz, -0.3f), P(i + 1, nz, -0.3f), P(i + 1, nz, alto), P(i, nz, alto), Vector3.forward, cor);
                }
                for (int j = 0; j < nz; j++)
                {
                    s.Quad(P(0, j, -0.3f), P(0, j + 1, -0.3f), P(0, j + 1, alto), P(0, j, alto), Vector3.left, cor);
                    s.Quad(P(nx, j, -0.3f), P(nx, j + 1, -0.3f), P(nx, j + 1, alto), P(nx, j, alto), Vector3.right, cor);
                }
            }
            return s;
        }

        // ------------------------------------------------------------------ a vitrine (o catálogo)

        /// <summary>
        /// Todas as peças do kit montadas nas medidas do projeto (as da 5.2 e da 11), para a vitrine do Editor e para o teste das
        /// cores: uma cor que a Paleta não tem para tudo com a KeyNotFoundException com o nome dela. Puro (em qualquer thread).
        /// </summary>
        public static List<PecaDoKit> Catalogo(int semente = 11)
        {
            var lista = new List<PecaDoKit>();
            var I = Matrix4x4.identity;
            PecaDoKit Nova(string fila, string nome, int teto, string medida)
            {
                var p = new PecaDoKit { Fila = fila, Nome = nome, Teto = teto, Medida = medida, Malha = new MalhaDeObra(2048) };
                lista.Add(p);
                return p;
            }
            System.Random R(int k) => new System.Random(semente * 7919 + k);

            // os celeiros
            foreach (var d in new[] { DesenhoDaFazenda.Sullivan, DesenhoDaFazenda.Leiteira })
            {
                var m = FazendasDaParteC.Medidas(d);
                var p = Nova("celeiros", $"celeiro ({d})", 1500, $"{m.Celeiro.x:0.#} × {m.Celeiro.y:0.#} × parede {m.AlturaDoCeleiro:0.#} (cumeeira {m.AlturaDoCeleiro + CumeeiraDoCeleiro:0.#})");
                Celeiro(p.Malha, p.Colisao, I, R(1), m.Celeiro.x, m.Celeiro.y, m.AlturaDoCeleiro, EstadoDaFazenda.Intacta);
            }
            var ms = FazendasDaParteC.Medidas(DesenhoDaFazenda.Sullivan);
            foreach (var (e, antes) in new[] { (EstadoDaFazenda.Saqueada, false), (EstadoDaFazenda.Fortificada, false), (EstadoDaFazenda.Intacta, true) })
            {
                var p = Nova("celeiros", antes ? "celeiro (Antes)" : $"celeiro ({e})", 1500, "14 × 18 × parede 5,5");
                Celeiro(p.Malha, p.Colisao, I, R(2), ms.Celeiro.x, ms.Celeiro.y, ms.AlturaDoCeleiro, e, antes);
            }
            {
                var mf = FazendasDaParteC.Medidas(DesenhoDaFazenda.SitioDeFeno);
                var p = Nova("celeiros", "galpão aberto (SitioDeFeno)", 400, $"{mf.Celeiro.x:0.#} × {mf.Celeiro.y:0.#} × {mf.AlturaDoCeleiro:0.#}");
                GalpaoAberto(p.Malha, p.Colisao, I, R(3), mf.Celeiro.x, mf.Celeiro.y, mf.AlturaDoCeleiro);
            }
            {
                var p = Nova("celeiros", "ruína da casa (com a chaminé)", 400, "12 × 9, a chaminé ~7,2");
                Ruina(p.Malha, p.Colisao, I, R(4), 12f, 9f, true);
                var q = Nova("celeiros", "ruína do celeiro (Queimada)", 400, "14 × 18");
                Celeiro(q.Malha, q.Colisao, I, R(5), ms.Celeiro.x, ms.Celeiro.y, ms.AlturaDoCeleiro, EstadoDaFazenda.Queimada);
                var t = Nova("celeiros", "telhado holandês (só)", 100, "14 × 18, parede 5,5, cumeeira 10,5");
                TelhadoHolandes(t.Malha, t.Colisao, I, R(6), ms.Celeiro.x, ms.Celeiro.y, ms.AlturaDoCeleiro);
            }
            // as torres
            {
                var p = Nova("torres", "silo", 800, "r 3 × 16, o topo a 18,1");
                Silo(p.Malha, p.Colisao, I, R(7));
                var q = Nova("torres", "silo (Queimada)", 800, "r 3 × 16");
                Silo(q.Malha, q.Colisao, I, R(8), EstadoDaFazenda.Queimada);
                var mo = Nova("torres", "moinho (com o rotor)", 500, "a torre 11, a base 2,6, o topo 0,8");
                Moinho(mo.Malha, mo.Colisao, I, R(9));
                mo.Extra = new MalhaDeObra(256);
                RotorDoMoinho(mo.Extra, I, R(10));
                mo.ExtraEm = Matrix4x4.Translate(CuboDoMoinho);
                var ro = Nova("torres", "rotor do moinho", 120, "18 pás, o diâmetro 2,4");
                RotorDoMoinho(ro.Malha, I, R(10));
            }
            // as peças do campo
            {
                var p = Nova("campo", "trator", 650, "~3,6 × 2,8 (as rodas de trás r 0,8)");
                Trator(p.Malha, p.Colisao, I, R(11));
                var p2 = Nova("campo", "trator (Antes)", 650, "~3,6 × 2,8");
                Trator(p2.Malha, p2.Colisao, I, R(11), true);
                var c = Nova("campo", "cerca (12 m, 5 vãos)", 5 * 48 + 12, "o vão 2,4, o mourão 1,3");
                Cerca(c.Malha, c.Colisao, I, R(12), new Vector3(-6f, 0f, 0f), new Vector3(6f, 0.4f, 0f));
                var co = Nova("campo", "cocho", 60, "2,4 × 0,5 × 0,6");
                Cocho(co.Malha, co.Colisao, I);
                var fr = Nova("campo", "fardo redondo", 44, "r 0,7 × 1,2");
                FardoRedondo(fr.Malha, fr.Colisao, I, R(13));
                var fq = Nova("campo", "fardo quadrado", 12, "0,5 × 0,45 × 1,0");
                FardoQuadrado(fq.Malha, fq.Colisao, I);
                var b = Nova("campo", "banca vazia", 160, "a bancada 3 × 0,9 × 0,9");
                BancaVazia(b.Malha, b.Colisao, I, R(14));
                var cc = Nova("campo", "caixa de correio", 30, "o poste 1,1, a caixa 0,22 × 0,2 × 0,5");
                CaixaDeCorreio(cc.Malha, cc.Colisao, I);
            }
            // o espantalho, os baús e os caixotes
            {
                var p = Nova("pequenas", "poste do espantalho (com o chapéu)", 120, "o poste 2,6, a travessa 1,8 a 1,5");
                PosteDoEspantalho(p.Malha, p.Colisao, I);
                p.Extra = new MalhaDeObra(128);
                ChapeuDePalha(p.Extra, I);
                p.ExtraEm = Matrix4x4.TRS(PeDoOcoNoPoste + new Vector3(0f, 1.82f, 0f), Quaternion.Euler(-8f, 0f, 5f), Vector3.one);
                var ch = Nova("pequenas", "chapéu de palha", 40, "a aba r 0,36");
                ChapeuDePalha(ch.Malha, I);
                var e = Nova("pequenas", "espantalho de palha (Antes)", 200, "o poste 2,6");
                EspantalhoDePalha(e.Malha, e.Colisao, I, R(15));
                var b1 = Nova("pequenas", "baú", 36, "1,0 × 0,6 × 0,55");
                Bau(b1.Malha, b1.Colisao, I);
                var b2 = Nova("pequenas", "baú aberto", 40, "1,0 × 0,42 × 0,55, a tampa a 70° do chão");
                BauAberto(b2.Malha, b2.Colisao, I);
                var c1 = Nova("pequenas", "caixote", 30, "0,7 × 0,5 × 0,45");
                Caixote(c1.Malha, c1.Colisao, I);
                var c2 = Nova("pequenas", "caixote aberto", 30, "0,7 × 0,5 × 0,45");
                CaixoteAberto(c2.Malha, c2.Colisao, I);
            }
            // o milho
            {
                int[] tetos = { 40, 16, 4 };
                for (int n = 0; n < 3; n++)
                {
                    var p = Nova("milho", $"pé de milho (nível {n})", tetos[n], "o caule 2,2");
                    PeDeMilho(p.Malha, I, n);
                }
                var rect = new Rect(-25f, 0f, 50f, 70f);
                GradeDoMilharal(rect, PassoDoMilharalDeLonge, out int nx, out int nz);
                var alturas = new float[nx + 1, nz + 1];
                for (int i = 0; i <= nx; i++)
                    for (int j = 0; j <= nz; j++)
                        alturas[i, j] = 1.5f * Mathf.Sin(i * 0.7f) + 1.0f * Mathf.Cos(j * 0.5f);
                foreach (var e in new[] { EstadoDoMilharal.Alto, EstadoDoMilharal.Colhido, EstadoDoMilharal.Queimado })
                {
                    var p = Nova("milho", $"milharal de longe ({e}, 50 × 70)", 40 + 2 * nx * nz + 2 * (nx + nz) * 2, "50 × 70, a tampa a 1,9 (alto)");
                    MilharalDeLonge(p.Malha, Matrix4x4.Translate(new Vector3(0f, 0f, -35f)), rect, alturas, e, R(16));
                }
            }
            // as silhuetas
            foreach (var d in new[] { DesenhoDaFazenda.Sullivan, DesenhoDaFazenda.Leiteira, DesenhoDaFazenda.DoMilho, DesenhoDaFazenda.SitioDeFeno })
            {
                lista.Add(new PecaDoKit { Fila = "silhuetas", Nome = $"silhueta perto ({d})", Teto = 300, Medida = "o silo e o moinho", Silhueta = SilhuetaPerto(d, EstadoDaFazenda.Intacta) });
                lista.Add(new PecaDoKit { Fila = "silhuetas", Nome = $"silhueta inteira ({d})", Teto = 1000, Medida = "o par inteiro com o milharal", Silhueta = SilhuetaInteira(d, EstadoDaFazenda.Intacta) });
            }
            lista.Add(new PecaDoKit { Fila = "silhuetas", Nome = "silhueta inteira (DoMilho, Queimada)", Teto = 1000, Medida = "sem a casa, o celeiro baixo", Silhueta = SilhuetaInteira(DesenhoDaFazenda.DoMilho, EstadoDaFazenda.Queimada) });
            lista.Add(new PecaDoKit { Fila = "silhuetas", Nome = "silhueta inteira (Leiteira, Fortificada)", Teto = 1000, Medida = "o milharal colhido", Silhueta = SilhuetaInteira(DesenhoDaFazenda.Leiteira, EstadoDaFazenda.Fortificada) });
            return lista;
        }
    }
}
