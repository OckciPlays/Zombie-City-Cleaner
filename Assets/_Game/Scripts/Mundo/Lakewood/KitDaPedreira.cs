using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    // (11/12/2026, a Parte C, lote 2: o módulo K2) O kit da pedreira de Crowley: o muro de T-walls de concreto, as torres de
    // aço com o parapeito de sacos, o holofote, o portão de aço, o alto-falante, o alambrado, a grade do fosso da arena com as 2
    // jaulas, a barraca preta do clã e a pilha de pedra; e o desenho do casco no quadro do lugar (os muros, as torres, o portão,
    // as placas) e os pontos que o lote 3 lê (as entradas, a arena, a casa do chefe). Puro e seguro em qualquer thread, como o
    // kit da cidadela (as mesmas FerramentasDoK2).

    /// <summary>
    /// O kit da pedreira (o projeto do lote 2, seções 12.2, 13 e 6). As peças seguem a assinatura do
    /// <see cref="KitDaCidadela"/>: <c>X(vis, col, M, ...)</c>, o chão em y = 0, a frente (o lado de fora) em -z, e devolvem os
    /// triângulos. Os pontos e o desenho do casco estão no QUADRO DO LUGAR (o "par" do <see cref="LugarDaParteC"/>: o centro
    /// (11373; 8167) do mapa, o giro 270): (u, v) com <b>+u para o norte e +v para o oeste</b>; numa peça posta com o giro do
    /// lugar (<c>Giro = l.GiroDoPar + giroNoPar</c>), o x local é o u e o z local é o v (com giroNoPar 0). As alturas dos pontos
    /// da cava (a arena) contam da altura da cava (a "Altura" do pátio "Cava da pedreira", a do chão em volta dela).
    /// </summary>
    public static class KitDaPedreira
    {
        // ------------------------------------------------------------------ o casco no quadro do lugar (seção 13.2)

        /// <summary>O muro sul (u) e o alambrado norte (u, na beira da cava).</summary>
        public const float MuroSul = -69f, AlambradoNorte = 61f;
        /// <summary>O muro oeste (v, o do portão) e o muro leste (v).</summary>
        public const float MuroOeste = 89f, MuroLeste = -89f;
        /// <summary>O T-wall: o bloco (ao longo do muro), a altura e a base (o pé, de um lado ao outro).</summary>
        public const float BlocoDoMuro = 1.2f, AlturaDoMuro = 3.6f, BaseDoBloco = 1.6f;
        /// <summary>A torre: o lado, o piso da plataforma (onde fica o vigia) e o topo (o teto: o topo da silhueta).</summary>
        public const float LadoDaTorre = 3f, PisoDaTorre = 6.4f, AlturaDaTorre = 9f;
        /// <summary>O portão de aço: a largura (de poste a poste, sem eles) e a altura; o vão no muro tem mais 0,4 de cada lado.</summary>
        public const float LarguraDoPortao = 8f, AlturaDoPortao = 4.5f, VaoDoPortaoNoMuro = 8.8f;
        /// <summary>O alambrado: a altura (o tubo de cima) e o vão entre os postes.</summary>
        public const float AlturaDoAlambrado = 2.4f, VaoDoAlambrado = 3f;
        /// <summary>(12/12/2026, a Parte C, lote 3: o F11a, o projeto 9.5) O rombo do alambrado norte (v de 12 a 16 no quadro do
        /// par): a passagem dos fundos da cidade do clã, com a escada de serviço descendo até o degrau da cidade.</summary>
        public const float RomboDoAlambradoDe = 12f, RomboDoAlambradoAte = 16f;

        /// <summary>As 4 torres, nos cantos (o meio delas): os trechos do muro e o alambrado terminam dentro delas.</summary>
        public static readonly Vector2 TorreNO = new Vector2(AlambradoNorte, MuroOeste), TorreNE = new Vector2(AlambradoNorte, MuroLeste),
                                       TorreSO = new Vector2(MuroSul, MuroOeste), TorreSE = new Vector2(MuroSul, MuroLeste);

        /// <summary>
        /// As torres: o nome da peça, o meio (u, v) e o giro no quadro do lugar (o canto do holofote, +x −z da torre, para fora
        /// em diagonal; a escada, +z, para dentro). O holofote vai nas torres NO e SE. A NO troca a silhueta.
        /// </summary>
        public static readonly (string nome, Vector2 noPar, float giroNoPar, bool holofote)[] Torres =
        {
            ("Torre NO", TorreNO, -90f, true), ("Torre NE", TorreNE, 0f, false), ("Torre SO", TorreSO, 180f, false), ("Torre SE", TorreSE, 90f, true),
        };

        /// <summary>
        /// Os trechos do casco no quadro do lugar (de → até): a direita de quem anda de 'de' para 'ate' é o lado de FORA (as
        /// manchas do T-wall, as pontas do arame farpado do alambrado). O muro oeste tem o vão do portão (u −65,4 a −56,6).
        /// 'peca' é o nome da peça do projeto (13.2) que desenha o trecho.
        /// </summary>
        public static readonly (string peca, Vector2 de, Vector2 ate, bool alambrado)[] Trechos =
        {
            ("Muro sul A", new Vector2(MuroSul, 0f), new Vector2(MuroSul, MuroLeste), false),
            ("Muro sul B", new Vector2(MuroSul, MuroOeste), new Vector2(MuroSul, 0f), false),
            ("Muro oeste", new Vector2(AlambradoNorte, MuroOeste), new Vector2(-61f + VaoDoPortaoNoMuro * 0.5f, MuroOeste), false),
            ("Muro oeste", new Vector2(-61f - VaoDoPortaoNoMuro * 0.5f, MuroOeste), new Vector2(MuroSul, MuroOeste), false),
            ("Muro leste", new Vector2(MuroSul, MuroLeste), new Vector2(AlambradoNorte, MuroLeste), false),
            // (12/12/2026, a Parte C, lote 3: o F11a) o alambrado norte em 2 trechos: o rombo (v 12 a 16) é a peça "Rombo do
            // alambrado" (LugaresNaCena.CidadeDoCla.cs)
            ("Alambrado norte", new Vector2(AlambradoNorte, MuroLeste), new Vector2(AlambradoNorte, RomboDoAlambradoDe), true),
            ("Alambrado norte", new Vector2(AlambradoNorte, RomboDoAlambradoAte), new Vector2(AlambradoNorte, MuroOeste), true),
        };

        /// <summary>O portão de aço (o meio, na linha do muro oeste) e o giro no quadro do lugar (a frente, −z, para o oeste: fora).</summary>
        public static readonly Vector2 PortaoDeAcoNoPar = new Vector2(-61f, MuroOeste);
        public const float GiroDoPortaoNoPar = 180f;
        /// <summary>O alto-falante: dentro do muro oeste, ao lado do portão, as cornetas para fora (o oeste).</summary>
        public static readonly Vector2 AltoFalanteNoPar = new Vector2(-54.2f, MuroOeste - 1.6f);
        public const float GiroDoAltoFalanteNoPar = 180f;
        /// <summary>
        /// As placas no muro, pelo lado de fora: o texto, o meio (u, v; o meio da tábua a 0,2 m do eixo do muro, encostada na alma), a altura do meio sobre o
        /// chão e o giro no quadro do lugar (a cara, −z, para fora).
        /// </summary>
        public static readonly (string texto, Vector2 noPar, float altura, float giroNoPar)[] Placas =
        {
            ("CROWLEY QUARRY - KEEP OUT", new Vector2(-50f, MuroOeste + 0.2f), 2.3f, 180f),
            ("PRIVATE PROPERTY", new Vector2(-12f, MuroLeste - 0.2f), 2.3f, 0f),
        };

        /// <summary>O vigia da torre, no quadro dela (no piso, olhando para −z).</summary>
        public static readonly Vector3 PostoNaTorre = new Vector3(0f, PisoDaTorre, -0.3f);
        /// <summary>O pé do holofote no quadro da torre (no canto +x −z do parapeito) e o giro dele (para fora em diagonal).</summary>
        public static readonly Vector3 HolofoteNaTorre = new Vector3(1.3f, PisoDaTorre + 0.85f, -1.3f);
        public const float GiroDoHolofoteNaTorre = -45f;
        /// <summary>A lâmpada do holofote no quadro dele (o meio do vidro, a cara para −z, inclinada 15° para baixo).</summary>
        public static readonly Vector3 LuzDoHolofote = new Vector3(0f, 0.75f, -0.3f);
        /// <summary>As cornetas do alto-falante, no quadro dele.</summary>
        public static readonly Vector3 CornetasDoAltoFalante = new Vector3(0f, 5.75f, -0.35f);

        /// <summary>
        /// Os caminhos para dentro (o contrato do lote 3, seção 6.5), no quadro do lugar: o portão de aço (oeste, na ponta da
        /// Quarry Road) e o alambrado (norte, a trilha pela beira da cava). Fora = do lado de fora, Dentro = do lado de dentro.
        /// </summary>
        public static class Entradas
        {
            public static readonly Vector2 Portao = PortaoDeAcoNoPar;
            public static readonly Vector2 ForaDoPortao = new Vector2(-61f, MuroOeste + 6f);
            public static readonly Vector2 DentroDoPortao = new Vector2(-61f, MuroOeste - 5f);
            /// <summary>O meio do alambrado norte e a trilha de fora (de onde se olha a cava, o projeto 13.5).</summary>
            public static readonly Vector2 Alambrado = new Vector2(AlambradoNorte, 0f);
            public static readonly Vector2 Trilha = new Vector2(AlambradoNorte + 3f, 0f);
            public static readonly Vector2 DentroDoAlambrado = new Vector2(AlambradoNorte - 4f, 0f);
        }

        /// <summary>
        /// A arena (o contrato do lote 3, seção 6.4): o fosso redondo na faixa funda da cava (o pátio "Fosso da arena": o raio
        /// 15 no fundo, o talude de 1 m, 7 m abaixo da faixa funda), a grade na beira e as 2 jaulas. As alturas contam da altura
        /// da cava: a beira (o chão da faixa funda) a −12 m, o fundo a −19 m.
        /// </summary>
        public static class Arena
        {
            public static readonly Vector2 Centro = new Vector2(30f, 45f);
            public const float RaioDoFundo = 15f, Beira = 16f, RaioDaGrade = 17f, AlturaDaGrade = 3f;
            public const float AlturaDaBeira = -12f, AlturaDoFundo = -19f;
            /// <summary>O ângulo (graus, no quadro do lugar: 0 = +u, 90 = +v) do meio de cada jaula: as duas do lado sul.</summary>
            public static readonly float[] AngulosDasJaulas = { 135f, 225f };
            /// <summary>O portão de cada jaula (o meio dele, na linha da grade), no quadro do lugar.</summary>
            public static readonly Vector2[] Jaulas = { PortaoDaJaula(0, RaioDaGrade), PortaoDaJaula(1, RaioDaGrade) };
            /// <summary>A borda de onde se olha (a beira do lado norte, a do alambrado), no quadro do lugar.</summary>
            public static readonly Vector2 Borda = Centro + new Vector2(RaioDaGrade + 1f, 0f);

            /// <summary>O portão da jaula i (o meio, na linha da grade de raio 'raio'), no quadro do lugar.</summary>
            public static Vector2 PortaoDaJaula(int i, float raio)
            {
                float a = AnguloDoSegmento(i, raio) * Mathf.Deg2Rad;
                return Centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * raio;
            }

            // o ângulo do meio do segmento da grade onde fica a jaula i (as jaulas tomam o lugar de um segmento inteiro)
            internal static float AnguloDoSegmento(int i, float raio)
            {
                int n = Segmentos(raio);
                float passo = 360f / n;
                int k = Mathf.FloorToInt(Mathf.Repeat(AngulosDasJaulas[i % AngulosDasJaulas.Length], 360f) / passo);
                return (k + 0.5f) * passo;
            }

            internal static int Segmentos(float raio) => Mathf.Max(12, Mathf.RoundToInt(2f * Mathf.PI * raio / VaoDoAlambrado));
        }

        /// <summary>A casa do chefe (o contrato 6.6: o Cristian, o grupo 7900), no Degrau da cidade, sem casa ainda: o ponto (u, v).</summary>
        public static readonly Vector2 CasaDoChefe = new Vector2(38f, -3f);

        // ------------------------------------------------------------------ o T-wall

        /// <summary>
        /// <paramref name="n"/> T-walls (1,2 m cada, 3,6 m de altura, a base de 1,6 m) ao longo do x, o meio na origem. As
        /// manchas de ferrugem ficam no −z (fora). Colisão: a cada 6 blocos, a alma (0,5 m) e o pé. ≤ 44 triângulos por bloco.
        /// </summary>
        public static int TWall(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, int n, System.Random r = null)
        {
            float meia = Mathf.Max(1, n) * BlocoDoMuro * 0.5f;
            return TWallDeAte(vis, col, M, new Vector3(-meia, 0f, 0f), new Vector3(meia, 0f, 0f), r);
        }

        /// <summary>
        /// Os T-walls de <paramref name="de"/> até <paramref name="ate"/> (no quadro de M), o número de blocos que cabe (cada um
        /// esticado até ±25 cm). A altura do pé de cada bloco: <paramref name="chao"/>(o meio do bloco no quadro de M), ou a
        /// reta entre o y das pontas. O lado de fora (as manchas) é a direita de quem anda de 'de' para 'ate' (os
        /// <see cref="Trechos"/> já vêm assim). Cada bloco entra 0,3 m no chão e gira até ±0,8° (o guindaste). Colisão: a cada 6
        /// blocos, a alma (0,5 m de espessura, a altura toda) e o pé (1,6 × 0,65 m). ≤ 44 triângulos por bloco.
        /// </summary>
        public static int TWallDeAte(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector3 de, Vector3 ate,
                                     System.Random r = null, System.Func<Vector3, float> chao = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            var d = ate - de;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 0.3f) return 0;
            var dir = d / len;
            float giro = Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg;
            var F = M * FerramentasDoK2.Em(new Vector3(de.x, 0f, de.z), giro);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / BlocoDoMuro));
            float w = len / n;
            var ys = new float[n];
            for (int i = 0; i < n; i++)
            {
                float s = (i + 0.5f) * w;
                ys[i] = chao != null ? chao(new Vector3(de.x, 0f, de.z) + dir * s) : Mathf.Lerp(de.y, ate.y, s / len);
            }
            const float pe = 0.65f, enterra = 0.3f, alma0 = 0.2f, alma1 = 0.11f;
            for (int i = 0; i < n; i++)
            {
                float s = (i + 0.5f) * w;
                var B = F * FerramentasDoK2.Em(new Vector3(s, ys[i], 0f), FerramentasDoK2.Entre(r, -0.8f, 0.8f));
                double q = r.NextDouble();
                string cor = q < 0.7 ? "Concreto" : q < 0.85 ? "ConcretoClaro" : "Bunker";
                float hx = w * 0.5f - 0.015f, yPe = pe - enterra;
                // o pé
                vis.Caixa(B * FerramentasDoK2.Em(new Vector3(0f, (yPe - enterra) * 0.5f, 0f)), new Vector3(2f * hx, pe, BaseDoBloco), cor);
                // a alma (afinando para cima)
                var A = new[]
                {
                    B.MultiplyPoint3x4(new Vector3(-hx, yPe, -alma0)), B.MultiplyPoint3x4(new Vector3(-hx, yPe, alma0)),
                    B.MultiplyPoint3x4(new Vector3(-hx, AlturaDoMuro, alma1)), B.MultiplyPoint3x4(new Vector3(-hx, AlturaDoMuro, -alma1)),
                };
                var C = new[]
                {
                    B.MultiplyPoint3x4(new Vector3(hx, yPe, -alma0)), B.MultiplyPoint3x4(new Vector3(hx, yPe, alma0)),
                    B.MultiplyPoint3x4(new Vector3(hx, AlturaDoMuro, alma1)), B.MultiplyPoint3x4(new Vector3(hx, AlturaDoMuro, -alma1)),
                };
                vis.Solido(A, C, cor);
                // as mísulas (a rampa do pé até a alma), dos dois lados
                float yM = yPe + 0.4f, zM = alma0 - (alma0 - alma1) * 0.4f / (AlturaDoMuro - yPe) + 0.01f;
                foreach (int sz in new[] { -1, 1 })
                    FerramentasDoK2.Quad(vis, B, new Vector3(-hx, yPe + 0.005f, sz * BaseDoBloco * 0.34f), new Vector3(hx, yPe + 0.005f, sz * BaseDoBloco * 0.34f),
                                         new Vector3(hx, yM, sz * zM), new Vector3(-hx, yM, sz * zM), new Vector3(0f, 0.8f, sz * 0.6f), cor);
                // a alça de içar
                FerramentasDoK2.Bloco(vis, B, new Vector3(0f, AlturaDoMuro + 0.05f, 0f), new Vector3(0.16f, 0.1f, 0.05f), "FerrugemEscura");
                // a mancha de ferrugem escorrendo da alça (do lado de fora)
                if (r.NextDouble() < 0.5)
                {
                    float x = FerramentasDoK2.Entre(r, -hx + 0.2f, hx - 0.2f), yb = FerramentasDoK2.Entre(r, 1.6f, 2.6f);
                    float Z(float y) => -(alma0 - (alma0 - alma1) * (y - yPe) / (AlturaDoMuro - yPe)) - 0.006f;
                    FerramentasDoK2.Quad(vis, B, new Vector3(x - 0.05f, yb, Z(yb)), new Vector3(x + 0.05f, yb, Z(yb)),
                                         new Vector3(x + 0.07f, AlturaDoMuro - 0.05f, Z(AlturaDoMuro - 0.05f)), new Vector3(x - 0.07f, AlturaDoMuro - 0.05f, Z(AlturaDoMuro - 0.05f)),
                                         Vector3.back, "Ferrugem");
                }
            }
            // a colisão: a cada 6 blocos, a alma e o pé
            for (int i0 = 0; i0 < n; i0 += 6)
            {
                int i1 = Mathf.Min(n, i0 + 6);
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = i0; i < i1; i++) { lo = Mathf.Min(lo, ys[i]); hi = Mathf.Max(hi, ys[i]); }
                float sm = (i0 + i1) * 0.5f * w, larg = (i1 - i0) * w;
                float yb = lo - enterra, yt = hi + AlturaDoMuro;
                FerramentasDoK2.Colide(col, F, new Vector3(sm, (yb + yt) * 0.5f, 0f), new Vector3(larg, yt - yb, 0.5f));
                float yp = hi + pe - enterra;
                FerramentasDoK2.Colide(col, F, new Vector3(sm, (yb + yp) * 0.5f, 0f), new Vector3(larg, yp - yb, BaseDoBloco));
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a torre e o holofote

        /// <summary>
        /// A torre de vigia (3 × 3 m, o teto a 9 m): 4 pernas de aço, os X e a cinta do meio, a plataforma a 6,4 m com o
        /// parapeito de sacos de areia (3 fileiras), as 4 varas e o teto de chapa, a escada de marinheiro atrás (+z, sem colisão).
        /// Com <paramref name="holofote"/>, o <see cref="Holofote"/> no canto +x −z (<see cref="HolofoteNaTorre"/>). O vigia fica em
        /// <see cref="PostoNaTorre"/>. Colisão: as pernas, a plataforma, o parapeito e o teto. ≤ 1.400 triângulos (com o holofote).
        /// </summary>
        public static int Torre(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null, bool holofote = false)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            float h = LadoDaTorre * 0.5f, p = PisoDaTorre;
            // as pernas
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                var pe = new Vector3(sx * (h - 0.11f), (p - 0.3f) * 0.5f, sz * (h - 0.11f));
                FerramentasDoK2.Bloco(vis, M, pe, new Vector3(0.22f, p + 0.3f, 0.22f), "Metal");
                FerramentasDoK2.Colide(col, M, pe, new Vector3(0.22f, p + 0.3f, 0.22f));
            }
            // os X dos 4 lados e a cinta do meio
            float b = h - 0.11f;
            for (int k = 0; k < 4; k++)
            {
                Vector3 c0, c1;
                switch (k)
                {
                    case 0: c0 = new Vector3(-b, 0f, -b); c1 = new Vector3(b, 0f, -b); break;
                    case 1: c0 = new Vector3(b, 0f, -b); c1 = new Vector3(b, 0f, b); break;
                    case 2: c0 = new Vector3(b, 0f, b); c1 = new Vector3(-b, 0f, b); break;
                    default: c0 = new Vector3(-b, 0f, b); c1 = new Vector3(-b, 0f, -b); break;
                }
                FerramentasDoK2.Haste(vis, M, c0 + Vector3.up * 0.3f, c1 + Vector3.up * (p - 0.3f), 0.05f, 5, "Poste");
                FerramentasDoK2.Haste(vis, M, c1 + Vector3.up * 0.3f, c0 + Vector3.up * (p - 0.3f), 0.05f, 5, "Poste");
                FerramentasDoK2.Bloco(vis, M, (c0 + c1) * 0.5f + Vector3.up * (p * 0.5f), c0.x == c1.x ? new Vector3(0.12f, 0.12f, 2f * b) : new Vector3(2f * b, 0.12f, 0.12f), "Metal");
            }
            // a plataforma
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, p - 0.1f, 0f), new Vector3(LadoDaTorre + 0.4f, 0.2f, LadoDaTorre + 0.4f), "FerrugemEscura");
            FerramentasDoK2.Colide(col, M, new Vector3(0f, p - 0.1f, 0f), new Vector3(LadoDaTorre + 0.4f, 0.2f, LadoDaTorre + 0.4f));
            // o parapeito de sacos: 3 fileiras desencontradas de 4 sacos por lado
            float lp = LadoDaTorre + 0.4f, hp = lp * 0.5f - 0.22f;
            for (int lado = 0; lado < 4; lado++)
            {
                for (int f = 0; f < 3; f++)
                {
                    float desloca = (f & 1) == 0 ? 0f : 0.2f;
                    for (int i = 0; i < 4; i++)
                    {
                        float t = -hp + 0.42f + desloca + i * (2f * hp - 0.84f) / 3f;
                        var meio = lado switch
                        {
                            0 => new Vector3(t, 0f, -hp),
                            1 => new Vector3(hp, 0f, -t),
                            2 => new Vector3(-t, 0f, hp),
                            _ => new Vector3(-hp, 0f, t),
                        };
                        meio.y = p + 0.13f + f * 0.25f;
                        float giro = lado * 90f + Mathf.Sin(t * 9.1f + f * 2.3f + lado) * 6f;
                        vis.Caixa(M * FerramentasDoK2.Em(meio, giro), new Vector3(0.86f, 0.24f, 0.42f), "CarroBege");
                    }
                }
                var meioDoLado = lado switch
                {
                    0 => new Vector3(0f, p + 0.4f, -hp),
                    1 => new Vector3(hp, p + 0.4f, 0f),
                    2 => new Vector3(0f, p + 0.4f, hp),
                    _ => new Vector3(-hp, p + 0.4f, 0f),
                };
                FerramentasDoK2.Colide(col, M, meioDoLado, (lado & 1) == 0 ? new Vector3(lp, 0.8f, 0.45f) : new Vector3(0.45f, 0.8f, lp));
            }
            // as varas e o teto de chapa (um pouco caído para trás)
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                FerramentasDoK2.Bloco(vis, M, new Vector3(sx * (hp + 0.05f), (p + AlturaDaTorre - 0.1f) * 0.5f, sz * (hp + 0.05f)), new Vector3(0.09f, AlturaDaTorre - p - 0.1f, 0.09f), "Metal");
            vis.Caixa(M * FerramentasDoK2.Em(new Vector3(0f, AlturaDaTorre - 0.05f, 0f), 4f, 0f, 0f), new Vector3(lp + 0.5f, 0.08f, lp + 0.5f), "Ferrugem");
            FerramentasDoK2.Colide(col, M, new Vector3(0f, AlturaDaTorre - 0.05f, 0f), new Vector3(lp + 0.5f, 0.12f, lp + 0.5f));
            // a escada de marinheiro atrás (+z)
            float ze = h + 0.25f;
            foreach (int s in new[] { -1, 1 })
                FerramentasDoK2.Haste(vis, M, new Vector3(s * 0.25f, 0f, ze), new Vector3(s * 0.25f, p + 0.9f, ze), 0.03f, 4, "Metal");
            for (float y = 0.35f; y < p + 0.6f; y += 0.45f)
                FerramentasDoK2.Haste(vis, M, new Vector3(-0.25f, y, ze), new Vector3(0.25f, y, ze), 0.02f, 3, "Metal");
            if (holofote) Holofote(vis, M * FerramentasDoK2.Em(HolofoteNaTorre, GiroDoHolofoteNaTorre), r);
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O holofote (Ø 0,8 m): a coluna, o garfo e o corpo com o vidro claro para −z, inclinado <paramref name="inclina"/>°
        /// (negativo: para baixo); o meio do vidro em <see cref="LuzDoHolofote"/>. Sem colisão. ≤ 200 triângulos.
        /// </summary>
        public static int Holofote(MalhaDeObra vis, Matrix4x4 M, System.Random r = null, float inclina = -15f)
        {
            int t0 = vis.Triangulos;
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, 0.25f, 0f), new Vector3(0.12f, 0.5f, 0.12f), "Metal");
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, 0.5f, 0f), new Vector3(1.0f, 0.08f, 0.1f), "Metal");
            foreach (int s in new[] { -1, 1 })
                FerramentasDoK2.Bloco(vis, M, new Vector3(s * 0.47f, 0.7f, 0f), new Vector3(0.06f, 0.4f, 0.1f), "Metal");
            // o corpo: o cilindro ao longo do −z (o y do cilindro vira o −z), o aro, o vidro e o fundo
            var L = M * FerramentasDoK2.Em(new Vector3(0f, 0.75f, 0f), inclina, 0f, 0f) * FerramentasDoK2.Em(new Vector3(0f, 0f, 0.28f), -90f, 0f, 0f);
            vis.Cilindro(L, 0.4f, 0.4f, 0.56f, 12, "Poste", tampas: false);
            vis.Cilindro(L * FerramentasDoK2.Em(new Vector3(0f, 0.5f, 0f)), 0.43f, 0.43f, 0.08f, 12, "Metal", tampas: false);
            FerramentasDoK2.Disco(vis, L, new Vector3(0f, 0.57f, 0f), 0.4f, 12, Vector3.up, "Farol");
            FerramentasDoK2.Disco(vis, L, Vector3.zero, 0.4f, 12, Vector3.down, "Poste");
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o portão de aço e o alto-falante

        /// <summary>
        /// O portão de aço (8 × 4,5 m, o meio na origem, ao longo do x): os 2 postes, as 2 folhas (o quadro, a chapa de baixo,
        /// as barras e as pontas em cima), a corrente com o cadeado. Sempre fechado. A frente (−z) é o lado de fora. Colisão: o
        /// portão inteiro e os postes. ≤ 600 triângulos.
        /// </summary>
        public static int PortaoDeAco(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            float hw = LarguraDoPortao * 0.5f, H = AlturaDoPortao;
            foreach (int s in new[] { -1, 1 })
            {
                var poste = new Vector3(s * (hw + 0.2f), 2.4f, 0f);
                FerramentasDoK2.Bloco(vis, M, poste, new Vector3(0.4f, 5f, 0.4f), "Metal");
                FerramentasDoK2.Colide(col, M, poste, new Vector3(0.4f, 5f, 0.4f));
                // a folha: de x = 0 a x = s·hw
                float xm = s * hw * 0.5f;
                FerramentasDoK2.Bloco(vis, M, new Vector3(xm, 0.12f, 0f), new Vector3(hw - 0.04f, 0.14f, 0.12f), "Metal");
                FerramentasDoK2.Bloco(vis, M, new Vector3(xm, H - 0.07f, 0f), new Vector3(hw - 0.04f, 0.14f, 0.12f), "Metal");
                FerramentasDoK2.Bloco(vis, M, new Vector3(xm, 1.75f, 0f), new Vector3(hw - 0.04f, 0.12f, 0.12f), "Metal");
                foreach (float x in new[] { s * 0.09f, s * (hw - 0.09f) })
                    FerramentasDoK2.Bloco(vis, M, new Vector3(x, H * 0.5f + 0.03f, 0f), new Vector3(0.14f, H - 0.06f, 0.12f), "Metal");
                FerramentasDoK2.Bloco(vis, M, new Vector3(xm, 0.95f, 0f), new Vector3(hw - 0.2f, 1.6f, 0.04f), r.NextDouble() < 0.5 ? "Ferrugem" : "FerrugemEscura");
                for (int i = 1; i <= 8; i++)
                {
                    float x = s * (0.09f + i * (hw - 0.18f) / 9f);
                    FerramentasDoK2.Haste(vis, M, new Vector3(x, 1.8f, 0f), new Vector3(x, H + 0.05f, 0f), 0.025f, 4, "Metal");
                    vis.Cilindro(M * FerramentasDoK2.Em(new Vector3(x, H + 0.05f, 0f)), 0.045f, 0f, 0.22f, 4, "Ferrugem", tampas: false);
                }
            }
            // a corrente e o cadeado no meio, do lado de fora
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, 1.3f, -0.1f), new Vector3(0.5f, 0.06f, 0.05f), "Poste");
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, 1.18f, -0.12f), new Vector3(0.1f, 0.14f, 0.05f), "PlacaAmarela");
            FerramentasDoK2.Colide(col, M, new Vector3(0f, H * 0.5f, 0f), new Vector3(LarguraDoPortao, H, 0.3f));
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O alto-falante: o poste de 6 m, a caixa de ligação, a travessa e as 2 cornetas para −z (abertas ±20°, caídas 8°).
        /// Sem colisão. ≤ 150 triângulos.
        /// </summary>
        public static int AltoFalante(MalhaDeObra vis, Matrix4x4 M, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            vis.Cilindro(M, 0.08f, 0.06f, 6f, 8, "Metal", tampas: false);
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, 4.5f, -0.1f), new Vector3(0.26f, 0.32f, 0.14f), "Poste");
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, 5.8f, 0f), new Vector3(1.1f, 0.08f, 0.08f), "Metal");
            foreach (int s in new[] { -1, 1 })
            {
                var C = M * FerramentasDoK2.Em(new Vector3(s * 0.4f, 5.72f, -0.05f), -8f, -s * 20f, 0f) * FerramentasDoK2.Em(Vector3.zero, -90f, 0f, 0f);
                vis.Cilindro(C, 0.07f, 0.3f, 0.55f, 8, "Metal", tampas: false);
                FerramentasDoK2.Disco(vis, C, new Vector3(0f, 0.5f, 0f), 0.27f, 8, Vector3.up, "Oleo");
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o alambrado e a grade do fosso

        /// <summary>
        /// O alambrado de <paramref name="de"/> até <paramref name="ate"/> (no quadro de M): os postes a cada 3 m, o tubo de cima
        /// a 2,4 m, 5 fios (vê-se através) e o arame farpado em 2 fios nos braços que saem para fora (a direita de quem anda de
        /// 'de' para 'ate'). A altura: <paramref name="chao"/>(o ponto no quadro de M) ou a reta entre as pontas. Colisão: uma
        /// caixa fina a cada 6 vãos (o tiro não passa: o montador não tem a camada da grade). ≤ 30 triângulos por metro.
        /// </summary>
        public static int Alambrado(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector3 de, Vector3 ate,
                                    System.Random r = null, System.Func<Vector3, float> chao = null)
        {
            int t0 = vis.Triangulos;
            var d = ate - de;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 0.3f) return 0;
            var dir = d / len;
            float giro = Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg;
            var F = M * FerramentasDoK2.Em(new Vector3(de.x, 0f, de.z), giro);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / VaoDoAlambrado));
            var ys = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float s = len * i / n;
                ys[i] = chao != null ? chao(new Vector3(de.x, 0f, de.z) + dir * s) : Mathf.Lerp(de.y, ate.y, s / len);
            }
            Cerca(vis, F, len, n, ys, AlturaDoAlambrado, 5, -1);
            for (int i0 = 0; i0 < n; i0 += 6)
            {
                int i1 = Mathf.Min(n, i0 + 6);
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = i0; i <= i1; i++) { lo = Mathf.Min(lo, ys[i]); hi = Mathf.Max(hi, ys[i]); }
                float s0 = len * i0 / n, s1 = len * i1 / n;
                FerramentasDoK2.Colide(col, F, new Vector3((s0 + s1) * 0.5f, (lo + hi + AlturaDoAlambrado) * 0.5f, 0f), new Vector3(s1 - s0, hi - lo + AlturaDoAlambrado, 0.1f));
            }
            return vis.Triangulos - t0;
        }

        // os postes, o tubo, os fios e o farpado de um alambrado ao longo do x (n vãos em 'len', o chão de cada poste em ys), no
        // quadro F; o farpado para o lado 'fora' (−1: o −z; +1: o +z)
        static void Cerca(MalhaDeObra vis, Matrix4x4 F, float len, int n, float[] ys, float altura, int fios, int fora)
        {
            for (int i = 0; i <= n; i++)
            {
                float s = len * i / n, y = ys[i];
                FerramentasDoK2.Haste(vis, F, new Vector3(s, y - 0.2f, 0f), new Vector3(s, y + altura + 0.05f, 0f), 0.045f, 6, "Metal");
                FerramentasDoK2.Haste(vis, F, new Vector3(s, y + altura, 0f), new Vector3(s, y + altura + 0.38f, fora * 0.26f), 0.025f, 4, "Metal");
                if (i == n) break;
                float s1 = len * (i + 1) / n, y1 = ys[i + 1];
                FerramentasDoK2.Haste(vis, F, new Vector3(s, y + altura, 0f), new Vector3(s1, y1 + altura, 0f), 0.025f, 5, "Metal");
                for (int k = 0; k < fios; k++)
                {
                    float h = 0.1f + k * (altura - 0.25f) / Mathf.Max(1, fios - 1);
                    FerramentasDoK2.Fita(vis, F, new Vector3(s, y + h, 0f), new Vector3(s1, y1 + h, 0f), Vector3.up, 0.02f, "Grade");
                }
                foreach (float k in new[] { 0.55f, 1f })
                    FerramentasDoK2.Fita(vis, F, new Vector3(s, y + altura + 0.38f * k, fora * 0.26f * k), new Vector3(s1, y1 + altura + 0.38f * k, fora * 0.26f * k), Vector3.up, 0.015f, "Grade");
            }
        }

        /// <summary>
        /// A grade do fosso da arena (o meio na origem, no chão da beira): o anel de alambrado de 3 m de raio
        /// <paramref name="raio"/> (o farpado para dentro, sobre o fosso), em segmentos de ~3 m, e as 2 jaulas (3 × 3 × 2,6 m, de
        /// barras, com o teto de chapa) do lado de fora, cada uma no lugar de um segmento, com o portão gradeado (fechado, com o
        /// cadeado) na linha da grade, de frente para o fosso. A peça vai com o giro do lugar (o x local = o u): as jaulas ficam
        /// nos <see cref="Arena.AngulosDasJaulas"/>. Colisão: uma caixa fina por segmento e as paredes das jaulas. ≤ 3.000.
        /// </summary>
        // (15/12/2026, a Parte C, lote 3: o F12) 'jaulaAberta': a jaula (o índice no Arena.AngulosDasJaulas) com a passagem no
        // meio da frente e do fundo (o caminho do gladiador); -1, nenhuma
        public static int GradeDoFosso(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float raio = Arena.RaioDaGrade, System.Random r = null,
                                       int jaulaAberta = -1)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            int n = Arena.Segmentos(raio);
            float passo = 360f / n;
            var jaulas = new int[Arena.AngulosDasJaulas.Length];
            for (int j = 0; j < jaulas.Length; j++) jaulas[j] = Mathf.FloorToInt(Arena.AnguloDoSegmento(j, raio) / passo);
            Vector3 P(float graus) => new Vector3(Mathf.Cos(graus * Mathf.Deg2Rad), 0f, Mathf.Sin(graus * Mathf.Deg2Rad)) * raio;
            var ys = new float[2];
            for (int k = 0; k < n; k++)
            {
                if (System.Array.IndexOf(jaulas, k) >= 0) continue;
                Vector3 a = P(k * passo), b = P((k + 1) * passo);
                var d = b - a;
                float len = d.magnitude, giro = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg;
                var F = M * FerramentasDoK2.Em(a, giro);
                // (anti-horário visto de cima: a direita, o −z local, é o lado de fora; o farpado vai para dentro, +z)
                bool ultimo = System.Array.IndexOf(jaulas, (k + 1) % n) >= 0;
                CercaDoAnel(vis, F, len, Arena.AlturaDaGrade, 6, ultimo);
                FerramentasDoK2.Colide(col, F, new Vector3(len * 0.5f, Arena.AlturaDaGrade * 0.5f, 0f), new Vector3(len, Arena.AlturaDaGrade, 0.1f));
            }
            for (int j = 0; j < jaulas.Length; j++)
            {
                float am = (jaulas[j] + 0.5f) * passo;
                float corda = 2f * raio * Mathf.Sin(passo * 0.5f * Mathf.Deg2Rad);
                var dirFora = new Vector3(Mathf.Cos(am * Mathf.Deg2Rad), 0f, Mathf.Sin(am * Mathf.Deg2Rad));
                float apotema = raio * Mathf.Cos(passo * 0.5f * Mathf.Deg2Rad);
                // o −z da jaula para o meio do fosso
                float g = Mathf.Atan2(dirFora.x, dirFora.z) * Mathf.Rad2Deg;
                var J = M * FerramentasDoK2.Em(dirFora * (apotema + 1.5f), g);
                Jaula(vis, col, J, corda, r, j == jaulaAberta);
            }
            return vis.Triangulos - t0;
        }

        // um segmento do anel (de x = 0 a x = len, no quadro F): o poste do começo (e o do fim, se o próximo segmento é uma
        // jaula), o tubo, os fios e o farpado para dentro (+z)
        static void CercaDoAnel(MalhaDeObra vis, Matrix4x4 F, float len, float altura, int fios, bool posteNoFim)
        {
            for (int p = 0; p < (posteNoFim ? 2 : 1); p++)
            {
                float s = p * len;
                FerramentasDoK2.Haste(vis, F, new Vector3(s, -0.2f, 0f), new Vector3(s, altura + 0.05f, 0f), 0.05f, 4, "Metal");
                FerramentasDoK2.Haste(vis, F, new Vector3(s, altura, 0f), new Vector3(s, altura + 0.4f, 0.3f), 0.025f, 3, "Metal");
            }
            FerramentasDoK2.Haste(vis, F, new Vector3(0f, altura, 0f), new Vector3(len, altura, 0f), 0.03f, 4, "Ferrugem");
            for (int k = 0; k < fios; k++)
            {
                float h = 0.1f + k * (altura - 0.25f) / Mathf.Max(1, fios - 1);
                FerramentasDoK2.Fita(vis, F, new Vector3(0f, h, 0f), new Vector3(len, h, 0f), Vector3.up, 0.02f, "Grade");
            }
            FerramentasDoK2.Fita(vis, F, new Vector3(0f, altura + 0.4f, 0.3f), new Vector3(len, altura + 0.4f, 0.3f), Vector3.up, 0.015f, "Grade");
        }

        // a jaula: 'largura' no x (o portão em −z, na linha da grade), 3 m de fundo, 2,6 m de altura
        // (15/12/2026, a Parte C, lote 3: o F12) 'aberta': sem as 4 barras do meio na frente e no fundo, sem a travessa do portão
        // e o cadeado; as caixas da frente e do fundo só nas pontas (o vão do meio, ~2,2 m, livre)
        static void Jaula(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 J, float largura, System.Random r, bool aberta = false)
        {
            float hx = largura * 0.5f, hz = 1.5f, H = 2.6f;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                FerramentasDoK2.Bloco(vis, J, new Vector3(sx * hx, H * 0.5f - 0.1f, sz * hz), new Vector3(0.1f, H + 0.2f, 0.1f), "Ferrugem");
            // as travessas de cima e de baixo, nos 4 lados
            foreach (float y in new[] { 0.1f, H - 0.05f })
            {
                FerramentasDoK2.Bloco(vis, J, new Vector3(0f, y, -hz), new Vector3(largura, 0.08f, 0.08f), "Ferrugem");
                FerramentasDoK2.Bloco(vis, J, new Vector3(0f, y, hz), new Vector3(largura, 0.08f, 0.08f), "Ferrugem");
                foreach (int s in new[] { -1, 1 })
                    FerramentasDoK2.Bloco(vis, J, new Vector3(s * hx, y, 0f), new Vector3(0.08f, 0.08f, 2f * hz), "Ferrugem");
            }
            // as barras: os dois lados e o fundo
            for (int i = 1; i < 7; i++)
            {
                float t = -hz + i * 2f * hz / 7f;
                foreach (int s in new[] { -1, 1 })
                    FerramentasDoK2.Haste(vis, J, new Vector3(s * hx, 0.1f, t), new Vector3(s * hx, H - 0.05f, t), 0.02f, 3, "Metal");
                float x = -hx + i * largura / 7f;
                if (aberta && i >= 2 && i <= 5) continue;   // (o F12: o vão do fundo)
                FerramentasDoK2.Haste(vis, J, new Vector3(x, 0.1f, hz), new Vector3(x, H - 0.05f, hz), 0.02f, 3, "Metal");
            }
            // o portão gradeado (fechado) na frente, o cadeado e o teto de chapa
            for (int i = 1; i < 7; i++)
            {
                float x = -hx + i * largura / 7f;
                if (aberta && i >= 2 && i <= 5) continue;   // (o F12: o vão da frente)
                FerramentasDoK2.Haste(vis, J, new Vector3(x, 0.1f, -hz), new Vector3(x, H - 0.05f, -hz), 0.025f, 3, "Ferrugem");
            }
            if (!aberta)
            {
                FerramentasDoK2.Bloco(vis, J, new Vector3(0f, 1.3f, -hz), new Vector3(largura - 0.2f, 0.07f, 0.07f), "Ferrugem");
                FerramentasDoK2.Bloco(vis, J, new Vector3(0.25f, 1.15f, -hz - 0.06f), new Vector3(0.09f, 0.12f, 0.05f), "PlacaAmarela");
            }
            vis.Caixa(J * FerramentasDoK2.Em(new Vector3(0f, H + 0.04f, 0f), -3f, 0f, 0f), new Vector3(largura + 0.3f, 0.05f, 2f * hz + 0.3f), r.NextDouble() < 0.5 ? "Ferrugem" : "FerrugemEscura");
            if (aberta)
            {
                // (o F12) as caixas da frente e do fundo só nas pontas: de ±hx até a barra 1 e a barra 6
                float ponta = largura / 7f * 1.5f;
                foreach (int sz in new[] { -1, 1 })
                foreach (int sx in new[] { -1, 1 })
                    FerramentasDoK2.Colide(col, J, new Vector3(sx * (hx - ponta * 0.5f), H * 0.5f, sz * hz), new Vector3(ponta, H, 0.1f));
            }
            else
            {
                FerramentasDoK2.Colide(col, J, new Vector3(0f, H * 0.5f, -hz), new Vector3(largura, H, 0.1f));
                FerramentasDoK2.Colide(col, J, new Vector3(0f, H * 0.5f, hz), new Vector3(largura, H, 0.1f));
            }
            foreach (int s in new[] { -1, 1 })
                FerramentasDoK2.Colide(col, J, new Vector3(s * hx, H * 0.5f, 0f), new Vector3(0.1f, H, 2f * hz));
            FerramentasDoK2.Colide(col, J, new Vector3(0f, H + 0.04f, 0f), new Vector3(largura + 0.3f, 0.1f, 2f * hz + 0.3f));
        }

        // ------------------------------------------------------------------ a barraca e a pilha de pedra

        /// <summary>
        /// A barraca do clã: a barraca militar de hoje (4 × 6 m, as paredes baixas e o telhado em duas águas) em lona preta, a
        /// porta no −z (a <paramref name="variante"/> par fechada, a ímpar aberta e enrolada), as estacas e os tirantes.
        /// Colisão: uma caixa. ≤ 300 triângulos.
        /// </summary>
        public static int Barraca(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, int variante, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            var perfil = new[] { new Vector2(-2f, 0f), new Vector2(2f, 0f), new Vector2(2f, 1.1f), new Vector2(0f, 2.7f), new Vector2(-2f, 1.1f) };
            var a = new List<Vector3>(5);
            var b = new List<Vector3>(5);
            foreach (var v in perfil)
            {
                a.Add(M.MultiplyPoint3x4(new Vector3(v.x, v.y, -3f)));
                b.Add(M.MultiplyPoint3x4(new Vector3(v.x, v.y, 3f)));
            }
            vis.Solido(a, b, "PlasticoPreto");
            if ((variante & 1) == 0)
                FerramentasDoK2.Bloco(vis, M, new Vector3(0f, 0.95f, -3.02f), new Vector3(1.3f, 1.9f, 0.04f), "PlasticoCinza");
            else
            {
                FerramentasDoK2.Quad(vis, M, new Vector3(-0.65f, 0f, -3.01f), new Vector3(0.65f, 0f, -3.01f), new Vector3(0.65f, 1.9f, -3.01f), new Vector3(-0.65f, 1.9f, -3.01f), Vector3.back, "Oleo");
                vis.Cilindro(M * FerramentasDoK2.Em(new Vector3(-0.7f, 1.95f, -3.05f), 0f, 0f, -90f), 0.13f, 0.13f, 1.4f, 6, "PlasticoCinza", tampas: false);
            }
            // a cumeeira saindo nas pontas, as estacas e os tirantes
            FerramentasDoK2.Haste(vis, M, new Vector3(0f, 2.7f, -3.25f), new Vector3(0f, 2.7f, 3.25f), 0.04f, 4, "MadeiraVelha");
            foreach (float x in new[] { -2.5f, 2.5f })
            foreach (float z in new[] { -2.6f, 2.6f })
            {
                FerramentasDoK2.Bloco(vis, M, new Vector3(x, 0.12f, z), new Vector3(0.06f, 0.3f, 0.06f), "MadeiraVelha");
                FerramentasDoK2.Fita(vis, M, new Vector3(Mathf.Sign(x) * 2f, 1.1f, z), new Vector3(x, 0.25f, z), Vector3.forward, 0.02f, "Grade");
            }
            FerramentasDoK2.Colide(col, M, new Vector3(0f, 1.0f, 0f), new Vector3(4f, 2f, 6f));
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A pilha de pedra (4 × 3 m, ~1,3 m de altura): o monte de cascalho e ~18 blocos de pedra e de concreto quebrado, tortos.
        /// Colisão: 2 caixas. ≤ 400 triângulos.
        /// </summary>
        public static int PilhaDePedra(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            // o monte de cascalho (um tronco de pirâmide de 8 lados, achatado)
            var baixo = new List<Vector3>(8);
            var cima = new List<Vector3>(8);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                baixo.Add(M.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * 2f, -0.05f, Mathf.Sin(a) * 1.5f)));
                cima.Add(M.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * 0.9f, 0.55f, Mathf.Sin(a) * 0.65f)));
            }
            vis.Solido(baixo, cima, "Entulho");
            for (int i = 0; i < 18; i++)
            {
                float a = FerramentasDoK2.Entre(r, 0f, Mathf.PI * 2f), d = Mathf.Sqrt((float)r.NextDouble());
                float x = Mathf.Cos(a) * d * 1.7f, z = Mathf.Sin(a) * d * 1.25f;
                float t = FerramentasDoK2.Entre(r, 0.35f, 1.0f);
                float y = (1f - d * d) * 0.55f + t * 0.3f;
                double q = r.NextDouble();
                vis.Caixa(M * FerramentasDoK2.Em(new Vector3(x, y, z), FerramentasDoK2.Entre(r, -25f, 25f), FerramentasDoK2.Entre(r, 0f, 180f), FerramentasDoK2.Entre(r, -25f, 25f)),
                          new Vector3(t, t * FerramentasDoK2.Entre(r, 0.5f, 0.8f), t * FerramentasDoK2.Entre(r, 0.6f, 0.9f)), q < 0.5 ? "Pedra" : q < 0.8 ? "PedraEscura" : "Concreto");
            }
            FerramentasDoK2.Colide(col, M, new Vector3(0f, 0.45f, 0f), new Vector3(3.6f, 0.9f, 2.6f));
            FerramentasDoK2.Colide(col, M, new Vector3(0f, 1.05f, 0f), new Vector3(2f, 0.5f, 1.4f));
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a vitrine

        /// <summary>
        /// Todas as peças do kit da pedreira (e as silhuetas da <see cref="SilhuetaDaPedreira"/>) nas medidas do projeto (12.2),
        /// para a vitrine (a ação 151 do F1) e para o teste das cores. Puro (em qualquer thread).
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
            System.Random R(int k) => new System.Random(semente * 7919 + 100 + k);
            {
                var t = Nova("muro", "T-wall (10 blocos)", 44 * 10, "12 × 3,6, a base 1,6");
                TWall(t.Malha, t.Colisao, I, 10, R(1));
                var d = Nova("muro", "T-wall no morro (30 m, o chão ondulado)", 44 * 25, "25 blocos de 1,2");
                TWallDeAte(d.Malha, d.Colisao, I, new Vector3(-15f, 0f, 0f), new Vector3(15f, 0f, 0f), R(2), p => 0.6f * Mathf.Sin(p.x * 0.25f) + p.x * 0.04f);
                var g = Nova("muro", "portão de aço", 600, "8 × 4,5, os postes 5");
                PortaoDeAco(g.Malha, g.Colisao, I, R(3));
                var a = Nova("muro", "alto-falante", 150, "o poste 6, as cornetas a 5,75");
                AltoFalante(a.Malha, I, R(4));
                var al = Nova("muro", "alambrado (30 m)", 30 * 30, "2,4, postes a cada 3");
                Alambrado(al.Malha, al.Colisao, I, new Vector3(-15f, 0f, 0f), new Vector3(15f, 0.5f, 0f), R(5));
                foreach (var (texto, _, _, _) in Placas)
                {
                    var p = Nova("muro", $"placa ({texto})", 400, "na cara de fora do muro");
                    KitDaCidadela.PlacaPendurada(p.Malha, I * FerramentasDoK2.Em(new Vector3(0f, 2.3f, 0f)), texto, texto.Length > 20 ? 4.6f : 3.4f, 0.8f, "PlacaBranca", "PlacaVermelha");
                }
            }
            {
                var t = Nova("torres", "torre (sem holofote)", 1400, "3 × 3, o piso a 6,4, o teto a 9");
                Torre(t.Malha, t.Colisao, I, R(10));
                var th = Nova("torres", "torre com o holofote", 1400, "o holofote no canto +x −z");
                Torre(th.Malha, th.Colisao, I, R(11), true);
                var h = Nova("torres", "holofote", 200, "Ø 0,8, caído 15°");
                Holofote(h.Malha, I, R(12));
            }
            {
                var g = Nova("arena", "grade do fosso (r 17, 2 jaulas)", 3000, "o anel de 3 m, as jaulas 3 × 3 × 2,6");
                GradeDoFosso(g.Malha, g.Colisao, I, Arena.RaioDaGrade, R(20));
                var b0 = Nova("pátio", "barraca preta (fechada)", 300, "4 × 6, a cumeeira a 2,7");
                Barraca(b0.Malha, b0.Colisao, I, 0, R(21));
                var b1 = Nova("pátio", "barraca preta (aberta)", 300, "4 × 6");
                Barraca(b1.Malha, b1.Colisao, I, 1, R(22));
                var p = Nova("pátio", "pilha de pedra", 400, "4 × 3, ~1,3 de altura");
                PilhaDePedra(p.Malha, p.Colisao, I, R(23));
            }
            SilhuetaDaPedreira.Montar(null, out var perto, out var inteira, out _);
            lista.Add(new PecaDoKit { Fila = "silhuetas", Nome = "silhueta inteira da pedreira (plana)", Teto = SilhuetaDaPedreira.Teto, Medida = "os muros, o alambrado e as 4 torres", Silhueta = inteira });
            SilhuetaDaPedreira.Montar(uv => 2.5f * Mathf.Sin(uv.x * 0.02f) + 1.5f * Mathf.Cos(uv.y * 0.03f), out _, out var ondulada, out _);
            lista.Add(new PecaDoKit { Fila = "silhuetas", Nome = "silhueta inteira da pedreira (o chão ondulado)", Teto = SilhuetaDaPedreira.Teto, Medida = "a mesma, seguindo o chão", Silhueta = ondulada });
            _ = perto;
            return lista;
        }
    }
}
