using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F0, o projeto 5.1, 5.2 e 7.1) A geometria do Fort Crowley, no assembly do Mundo (o
    /// LugaresDaParteC, o ChaoDeLakewood e os kits não veem o Assembly-CSharp, onde fica o RegrasDoLote3): a gota da cerca (24
    /// vértices em volta do centro único, o portão como um deles), os 6 rombos, os 5 setores e a mãe (o retângulo da gota + 10 m).
    /// Tudo no espaço do MAPA. Puro e seguro em thread (o Fazer das peças roda numa Task): cada conta refaz tudo a partir das
    /// tabelas, sem nada guardado entre as chamadas.
    /// Os números são os do conferir_forte.py do acerto (12/12/2026): o contorno de 3.456 m, seguido do portão no sentido
    /// anti-horário (o lado de fora à direita de quem anda, como a Cerca e a Concertina do K3), sem o vão do portão (9 m), em 32
    /// pedaços de 107,7 m; a mãe (8870,0; 9198,6) ± (580,0; 511,4); o rombo de 80° a 9,0 m da ponta de pedaço mais perto.
    /// </summary>
    public static class DesenhoDoLote3
    {
        /// <summary>O centro único do forte (o do asset): a gota, os setores e a mãe partem dele.</summary>
        public static readonly Vector2 Centro = new Vector2(8900f, 9100f);
        /// <summary>O portão: o ponto da Crowley Road, 306 m do centro (o vértice 14 da gota).</summary>
        public static readonly Vector2 Portao = new Vector2(8742f, 8838f);
        /// <summary>A junção da Quarry Road com a Crowley Road (a fila de carros para antes dela).</summary>
        public static readonly Vector2 JuncaoDaQuarryRoad = new Vector2(8716f, 8777f);

        // a tabela da seção 7.1: (o ângulo a partir do norte, no sentido horário, em graus; o raio em m), na ordem do horário
        static readonly Vector2[] _gota =
        {
            new Vector2(0f, 600f), new Vector2(15f, 600f), new Vector2(30f, 600f), new Vector2(45f, 580f), new Vector2(60f, 560f),
            new Vector2(75f, 540f), new Vector2(90f, 540f), new Vector2(105f, 540f), new Vector2(120f, 540f), new Vector2(135f, 500f),
            new Vector2(150f, 465f), new Vector2(165f, 370f), new Vector2(180f, 330f), new Vector2(-165f, 335f),
            new Vector2(-148.9f, 306f), new Vector2(-135f, 420f), new Vector2(-120f, 540f), new Vector2(-105f, 600f),
            new Vector2(-90f, 600f), new Vector2(-75f, 600f), new Vector2(-60f, 600f), new Vector2(-45f, 600f),
            new Vector2(-30f, 600f), new Vector2(-15f, 600f),
        };

        /// <summary>Quantos vértices a gota tem (23 da tabela e o portão).</summary>
        public const int QuantosVertices = 24;
        /// <summary>O índice do portão na tabela (o vértice que é o ponto da Crowley Road).</summary>
        public const int IndiceDoPortao = 14;

        /// <summary>O vértice k da tabela: x = o ângulo (graus do norte, horário), y = o raio (m).</summary>
        public static Vector2 AnguloERaio(int k) => _gota[k];

        // os rombos: os ângulos (graus do norte, horário); o de 75 caía em cima do vértice de 75 (o acerto: 80)
        static readonly float[] _rombos = { 20f, 80f, 110f, -40f, -95f, -125f };

        /// <summary>Quantos rombos a cerca tem.</summary>
        public const int QuantosRombos = 6;

        /// <summary>O ângulo do rombo k (graus do norte, horário).</summary>
        public static float AnguloDoRombo(int k) => _rombos[k];

        /// <summary>A largura do rombo: de 6 a 10 m, pela semente.</summary>
        public const float LarguraMinimaDoRombo = 6f, LarguraMaximaDoRombo = 10f;
        /// <summary>As pontas dos pedaços ficam a pelo menos isto do meio de cada rombo (o vão maior + 2 m).</summary>
        public const float FolgaDoRombo = LarguraMaximaDoRombo * 0.5f + 2f;
        /// <summary>O vão do portão (fora dos pedaços), o pedaço maior da cerca (m por peça), a folga da mãe e o aceiro (m).</summary>
        public const float VaoDoPortao = 9f, PedacoDaCerca = 110f, FolgaDaMae = 10f, Aceiro = 10f;
        /// <summary>A semente das larguras dos rombos.</summary>
        public const int SementeDosRombos = 0x0F07C0;

        /// <summary>O ponto do mapa no ângulo (graus do norte, horário) e no raio, a partir do centro.</summary>
        public static Vector2 NoMapa(float angulo, float raio)
        {
            float g = angulo * Mathf.Deg2Rad;
            return Centro + new Vector2(Mathf.Sin(g), Mathf.Cos(g)) * raio;
        }

        /// <summary>O ângulo (graus do norte, horário, de -180 a 180) do ponto do mapa, visto do centro.</summary>
        public static float AnguloDe(Vector2 p) => Mathf.Atan2(p.x - Centro.x, p.y - Centro.y) * Mathf.Rad2Deg;

        /// <summary>Os 24 vértices da gota no mapa, na ordem da tabela (o horário). Um vetor novo a cada chamada.</summary>
        public static Vector2[] Vertices()
        {
            var v = new Vector2[QuantosVertices];
            for (int k = 0; k < QuantosVertices; k++) v[k] = NoMapa(_gota[k].x, _gota[k].y);
            return v;
        }

        /// <summary>
        /// A mãe (o lugar "Fort Crowley"): o retângulo (sem giro) que contém os 24 vértices, mais <see cref="FolgaDaMae"/> de cada
        /// lado. Pela conta: o meio (8870,0; 9198,6), a meia (580,0; 511,4).
        /// </summary>
        public static void Mae(out Vector2 meio, out Vector2 meia)
        {
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var p in Vertices())
            {
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
                y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
            }
            x0 -= FolgaDaMae; x1 += FolgaDaMae; y0 -= FolgaDaMae; y1 += FolgaDaMae;
            meio = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
            meia = new Vector2((x1 - x0) * 0.5f, (y1 - y0) * 0.5f);
        }

        /// <summary>Se o ponto do mapa fica dentro da gota (a linha da cerca; sem folga).</summary>
        public static bool Dentro(Vector2 p)
        {
            var v = Vertices();
            bool dentro = false;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
                if ((v[i].y > p.y) != (v[j].y > p.y) && p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x)
                    dentro = !dentro;
            return dentro;
        }

        // ------------------------------------------------------------------ os setores (a seção 5.2)

        /// <summary>Um setor do forte: o número (1 a 5), o apelido (para os logs), o centro e a meia caixa (no mapa, sem giro) e a unidade de saque.</summary>
        public readonly struct SetorDoForte
        {
            public readonly int Numero;
            public readonly string Apelido;
            public readonly Vector2 Centro, Meia;
            public readonly int Unidade;

            public SetorDoForte(int numero, string apelido, Vector2 centro, Vector2 meia, int unidade)
            {
                Numero = numero;
                Apelido = apelido;
                Centro = centro;
                Meia = meia;
                Unidade = unidade;
            }
        }

        /// <summary>As unidades de saque: a base militar (1011) e o comando do forte (1014, a do F10b).</summary>
        public const int UnidadeDoForte = 1011, UnidadeDoComando = 1014;
        /// <summary>Quantos setores.</summary>
        public const int QuantosSetores = 5;

        static readonly SetorDoForte[] _setores =
        {
            new SetorDoForte(1, "portão e triagem", new Vector2(8797f, 8929f), new Vector2(55f, 55f), UnidadeDoForte),
            new SetorDoForte(2, "quartéis", new Vector2(8740f, 9140f), new Vector2(55f, 55f), UnidadeDoForte),
            new SetorDoForte(3, "pista e hangar", new Vector2(8920f, 9290f), new Vector2(60f, 55f), UnidadeDoForte),
            new SetorDoForte(4, "heliponto e tanques", new Vector2(9070f, 9110f), new Vector2(55f, 55f), UnidadeDoForte),
            new SetorDoForte(5, "comando e depósito", new Vector2(8900f, 9100f), new Vector2(60f, 60f), UnidadeDoComando),
        };

        /// <summary>O setor n (1 a 5).</summary>
        public static SetorDoForte Setor(int n) => _setores[Mathf.Clamp(n, 1, QuantosSetores) - 1];

        // ------------------------------------------------------------------ o contorno seguido (a seção 7.1)

        /// <summary>
        /// Um pedaço da cerca (uma peça do F10a): o trecho [De, Ate] do contorno seguido (m a partir do portão, no sentido
        /// anti-horário), os pontos no mapa (a ponta de cá, os vértices em que ele vira e a ponta de lá; o lado de fora à direita
        /// de quem anda do primeiro para o último) e, se um rombo cai nele, o vão em metros ao longo do pedaço (o vaoDe e o vaoAte
        /// da Cerca e da Concertina do K3); sem rombo, -1 e -1.
        /// </summary>
        public sealed class TrechoDaCerca
        {
            public int Indice;
            public float De, Ate;
            public Vector2[] Pontos;
            /// <summary>Os índices (na tabela) dos vértices em que o pedaço vira.</summary>
            public int[] Vira;
            /// <summary>O índice do rombo que cai neste pedaço (-1: nenhum).</summary>
            public int Rombo = -1;
            public float VaoDe = -1f, VaoAte = -1f;

            public float Comprimento => Ate - De;
        }

        /// <summary>Um rombo no contorno: o índice, o ângulo, o ponto no mapa, o s (m do portão), a largura, o pedaço e o lado da tabela (o vértice de cá, no horário).</summary>
        public struct RomboDaCerca
        {
            public int Indice;
            public float Angulo;
            public Vector2 Ponto;
            public float S, Largura;
            public int Pedaco, Lado;
        }

        // o contorno seguido: os 25 pontos (o portão no começo e no fim), os índices da tabela e o s de cada um
        sealed class Seguido
        {
            public Vector2[] Pontos;
            public int[] Indices;
            public float[] S;
            public float Total;

            public Seguido()
            {
                var v = Vertices();
                int n = v.Length;
                Pontos = new Vector2[n + 1];
                Indices = new int[n + 1];
                S = new float[n + 1];
                for (int k = 0; k <= n; k++)
                {
                    int i = ((IndiceDoPortao - k) % n + n) % n;   // (do portão para trás na tabela: o anti-horário)
                    Indices[k] = i;
                    Pontos[k] = v[i];
                    S[k] = k == 0 ? 0f : S[k - 1] + Vector2.Distance(Pontos[k - 1], Pontos[k]);
                }
                Total = S[n];
            }

            public Vector2 Ponto(float s)
            {
                for (int k = 1; k < Pontos.Length; k++)
                    if (s <= S[k] + 1e-4f)
                    {
                        float f = (s - S[k - 1]) / Mathf.Max(1e-6f, S[k] - S[k - 1]);
                        return Vector2.Lerp(Pontos[k - 1], Pontos[k], Mathf.Clamp01(f));
                    }
                return Pontos[Pontos.Length - 1];
            }

            // o s do ponto do contorno mais perto
            public float SDe(Vector2 p)
            {
                float melhor = float.MaxValue, sm = 0f;
                for (int k = 1; k < Pontos.Length; k++)
                {
                    var a = Pontos[k - 1];
                    var ab = Pontos[k] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                    float d = (a + ab * t - p).sqrMagnitude;
                    if (d < melhor)
                    {
                        melhor = d;
                        sm = S[k - 1] + t * (S[k] - S[k - 1]);
                    }
                }
                return sm;
            }
        }

        /// <summary>O comprimento do contorno inteiro (m; 3.456 pela conta), com o vão do portão.</summary>
        public static float Contorno() => new Seguido().Total;

        /// <summary>O ponto do contorno seguido no s (m a partir do portão, no sentido anti-horário).</summary>
        public static Vector2 NoContorno(float s) => new Seguido().Ponto(s);

        /// <summary>As duas pontas do vão do portão: a do fim do contorno (s = total - 4,5) e a do começo (s = 4,5).</summary>
        public static void PontasDoPortao(out Vector2 antes, out Vector2 depois)
        {
            var c = new Seguido();
            antes = c.Ponto(c.Total - VaoDoPortao * 0.5f);
            depois = c.Ponto(VaoDoPortao * 0.5f);
        }

        /// <summary>A largura do rombo k (6 a 10 m pela <see cref="SementeDosRombos"/>; a mesma em toda máquina).</summary>
        public static float LarguraDoRombo(int k)
        {
            unchecked
            {
                uint h = (uint)(SementeDosRombos + k * 7919);
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return LarguraMinimaDoRombo + (LarguraMaximaDoRombo - LarguraMinimaDoRombo) * ((h & 0xFFFF) / 65535f);
            }
        }

        // o rombo k no contorno: o raio do centro no ângulo dele cruzando um lado da gota
        static bool RomboNoContorno(Seguido c, Vector2[] v, int k, out RomboDaCerca r)
        {
            r = default;
            float ang = _rombos[k];
            var longe = NoMapa(ang, 2000f);
            for (int i = 0; i < v.Length; i++)
            {
                if (!Cruza(Centro, longe, v[i], v[(i + 1) % v.Length], out var p)) continue;
                r = new RomboDaCerca { Indice = k, Angulo = ang, Ponto = p, S = c.SDe(p), Largura = LarguraDoRombo(k), Pedaco = -1, Lado = i };
                return true;
            }
            return false;
        }

        static bool Cruza(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 p)
        {
            p = default;
            var r = b - a;
            var s = d - c;
            float den = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(den) < 1e-9f) return false;
            var q = c - a;
            float t = (q.x * s.y - q.y * s.x) / den, u = (q.x * r.y - q.y * r.x) / den;
            if (t < 0f || t > 1f || u < 0f || u > 1f) return false;
            p = a + r * t;
            return true;
        }

        // as pontas dos pedaços: iguais (≤ 110 m), do fim do vão do portão até o começo dele; a ponta que cai num rombo anda
        // para longe dele (os vizinhos continuam ≤ 110 m), em 4 passadas (o mesmo do conferir_forte.py)
        static float[] Cortes(Seguido c, List<RomboDaCerca> rombos)
        {
            float s0 = VaoDoPortao * 0.5f, s1 = c.Total - VaoDoPortao * 0.5f;
            int n = Mathf.CeilToInt((s1 - s0) / PedacoDaCerca - 1e-6f);
            float passo = (s1 - s0) / n;
            var cortes = new float[n + 1];
            for (int k = 0; k <= n; k++) cortes[k] = s0 + k * passo;
            cortes[n] = s1;
            for (int passada = 0; passada < 4; passada++)
                for (int i = 1; i < n; i++)
                    foreach (var r in rombos)
                    {
                        if (Mathf.Abs(cortes[i] - r.S) >= FolgaDoRombo) continue;
                        float novo = cortes[i] < r.S ? r.S - FolgaDoRombo : r.S + FolgaDoRombo;
                        if (novo - cortes[i - 1] <= PedacoDaCerca && cortes[i + 1] - novo <= PedacoDaCerca) cortes[i] = novo;
                    }
            return cortes;
        }

        /// <summary>Os 6 rombos no contorno (com o pedaço de cada um), na ordem da tabela dos rombos.</summary>
        public static List<RomboDaCerca> Rombos()
        {
            var c = new Seguido();
            var v = Vertices();
            var rombos = new List<RomboDaCerca>(QuantosRombos);
            for (int k = 0; k < QuantosRombos; k++)
                if (RomboNoContorno(c, v, k, out var r)) rombos.Add(r);
            var cortes = Cortes(c, rombos);
            for (int i = 0; i < rombos.Count; i++)
            {
                var r = rombos[i];
                for (int p = 0; p < cortes.Length - 1; p++)
                    if (r.S > cortes[p] && r.S < cortes[p + 1]) { r.Pedaco = p; break; }
                rombos[i] = r;
            }
            return rombos;
        }

        /// <summary>
        /// Os pedaços da cerca (32 pela conta, de 107,7 m): o contorno seguido do portão no sentido anti-horário, sem o vão do
        /// portão, cortado em pedaços iguais de no máximo <see cref="PedacoDaCerca"/>; um pedaço pode virar num vértice. Uma lista
        /// nova a cada chamada.
        /// </summary>
        public static List<TrechoDaCerca> Pedacos()
        {
            var c = new Seguido();
            var v = Vertices();
            var rombos = new List<RomboDaCerca>(QuantosRombos);
            for (int k = 0; k < QuantosRombos; k++)
                if (RomboNoContorno(c, v, k, out var r)) rombos.Add(r);
            var cortes = Cortes(c, rombos);
            var saida = new List<TrechoDaCerca>(cortes.Length - 1);
            var pontos = new List<Vector2>(4);
            var vira = new List<int>(2);
            for (int p = 0; p < cortes.Length - 1; p++)
            {
                float a = cortes[p], b = cortes[p + 1];
                pontos.Clear();
                vira.Clear();
                pontos.Add(c.Ponto(a));
                for (int k = 1; k < c.Pontos.Length - 1; k++)
                    if (c.S[k] > a && c.S[k] < b)
                    {
                        pontos.Add(c.Pontos[k]);
                        vira.Add(c.Indices[k]);
                    }
                pontos.Add(c.Ponto(b));
                var t = new TrechoDaCerca { Indice = p, De = a, Ate = b, Pontos = pontos.ToArray(), Vira = vira.ToArray() };
                foreach (var r in rombos)
                {
                    if (r.S <= a || r.S >= b) continue;
                    float no = r.S - a;
                    t.Rombo = r.Indice;
                    t.VaoDe = no - r.Largura * 0.5f;
                    t.VaoAte = no + r.Largura * 0.5f;
                    break;
                }
                saida.Add(t);
            }
            return saida;
        }
    }
}
