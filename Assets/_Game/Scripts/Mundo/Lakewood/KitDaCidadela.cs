using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    // (11/12/2026, a Parte C, lote 2: o módulo K2) O kit da cidadela: os modelos em código da cidadela de sucata (a North Shore e
    // a serraria), no estilo do kit da cidade e do kit da fazenda: caixas, cilindros e faces nas cores da Paleta (o atlas do
    // materialDasCasas), sombreado plano. O barraco de chapa (e a lojinha), a cerca de chapa, o portão, a passarela, o andaime,
    // o balcão, o barril com fogo, o varal de lâmpadas, a lona, a praça (a roda de bancos, o poço, o tanque e o canto da reza),
    // as pilhas de toras (arrumadas e espalhadas) e as placas. Funções puras: não usam nada da cena, cada chamada só mexe na
    // malha e na lista que recebe e devolve os triângulos que pôs, então rodam no Fazer do montador (numa Task); só o Mesh
    // (ParaMesh) é feito na thread principal. Os giros são feitos à mão (as FerramentasDoK2), sem o Quaternion e o TRS (contas
    // nativas da Unity): o kit roda até fora dela (o teste do rascunho conta os triângulos assim).

    /// <summary>
    /// O kit da cidadela (o projeto do lote 2, seção 12.1). A assinatura comum: <c>X(vis, col, M, ...)</c>, com a malha onde
    /// desenhar, as caixas de colisão (pode ser null; o meio e o tamanho no quadro de saída, o giro em graus em volta do y, já
    /// somado ao giro de M) e a matriz da peça (só posição e giro, sem escala). Cada função devolve os triângulos que pôs. Nas
    /// coordenadas de cada peça: o chão em y = 0, a frente em -z (a porta do barraco, o balcão da lojinha, a cara da placa, o
    /// lado de fora do portão e da passarela olham para -z). O sorteio 'r' null usa um fixo.
    /// </summary>
    public static class KitDaCidadela
    {
        // ------------------------------------------------------------------ as medidas que os outros módulos leem

        /// <summary>As paredes do barraco (m) e o 2º andar de fachada (a mais, em cima do telhado).</summary>
        public const float AlturaDoBarraco = 2.6f, SegundoAndar = 2.4f;
        /// <summary>A porta do barraco fechado (o vão), m.</summary>
        public const float LarguraDaPorta = 1.0f, AlturaDaPorta = 2.05f;
        /// <summary>A cerca de chapa: a altura, a largura de cada chapa e o vão entre os postes (do lado de dentro).</summary>
        public const float AlturaDaCerca = 2.8f, LarguraDaChapa = 1.2f, VaoDosPostes = 2.4f;
        /// <summary>O vão do portão da cidadela (de poste a poste), m.</summary>
        public const float VaoDoPortao = 5f;
        /// <summary>A passarela sobre o portão: o piso (em cima), a largura e o comprimento (ao longo do x).</summary>
        public const float AlturaDaPassarela = 3f, LarguraDaPassarela = 1.2f, ComprimentoDaPassarela = 7.2f;
        /// <summary>O andaime dos cantos: o lado e o piso.</summary>
        public const float LadoDoAndaime = 2f, AlturaDoAndaime = 2.5f;
        /// <summary>O balcão: a largura (x) × o fundo (z) e a altura do tampo.</summary>
        public const float LarguraDoBalcao = 2.4f, FundoDoBalcao = 0.8f, AlturaDoBalcao = 1.03f;
        /// <summary>O barril com fogo (Ø 0,6 × 0,9 m).</summary>
        public const float RaioDoBarril = 0.3f, AlturaDoBarril = 0.9f;
        /// <summary>A roda de 8 bancos da praça: o raio (do meio da fogueira grande ao meio de cada banco) e a altura do assento.</summary>
        public const int BancosDaRoda = 8;
        public const float RaioDaRoda = 3.4f, AssentoDaRoda = 0.45f;
        /// <summary>A pilha de toras: o comprimento (x) × a largura (z), m.</summary>
        public const float ComprimentoDaPilha = 6f, LarguraDaPilha = 3f;

        /// <summary>O guarda da passarela, no quadro do portão (em cima do piso, olhando para -z, para fora).</summary>
        public static readonly Vector3 GuardaNaPassarela = new Vector3(0f, AlturaDaPassarela, -0.15f);
        /// <summary>O guarda do andaime, no quadro dele (em cima do piso, olhando para -z).</summary>
        public static readonly Vector3 GuardaNoAndaime = new Vector3(0f, AlturaDoAndaime, -0.1f);
        /// <summary>O fogo do barril (o pé da fogueira de hoje na escala 0,4), no quadro dele.</summary>
        public static readonly Vector3 FogoNoBarril = new Vector3(0f, 0.62f, 0f);
        /// <summary>Onde o lenhador fica para bater nas toras da pilha (os 2 serradores), no quadro dela, olhando para +z.</summary>
        public static readonly Vector3[] LenhadorNaPilha = { new Vector3(-1.6f, 0f, -2.35f), new Vector3(1.6f, 0f, -2.35f) };

        // as cores das chapas e dos telhados (por variante do barraco)
        static readonly string[][] ChapasDoBarraco =
        {
            new[] { "Ferrugem", "Ferrugem", "FerrugemEscura", "Metal", "Compensado" },          // 0: a chapa enferrujada
            new[] { "MadeiraVelha", "MadeiraVelha", "Compensado", "Madeira", "Ferrugem" },      // 1: o barraco de tábua
            new[] { "Ferrugem", "PlasticoAzul", "FerrugemEscura", "Metal", "PlasticoAzul" },    // 2: remendado de lona azul
            new[] { "Metal", "Metal", "FerrugemEscura", "Ferrugem", "MadeiraVelha" },           // 3: a chapa cinza
        };
        static readonly string[] Telhados = { "Ferrugem", "FerrugemEscura", "Metal", "Ferrugem" };
        static readonly string[] Mercadorias = { "Papelao", "PlasticoVerde", "PlacaVermelha", "CarroBege", "Lixeira", "PlasticoAzul", "Saco" };

        // ------------------------------------------------------------------ o barraco e a lojinha

        // onde fica a porta do barraco fechado (o meio do vão, no x): de um lado ou do outro, pela variante
        static float XDaPorta(Vector2 tam, int variante)
        {
            float hw = Mathf.Clamp(tam.x, 3f, 8f) * 0.5f;
            return ((variante & 1) == 0 ? -1f : 1f) * Mathf.Max(0f, hw - 1.1f);
        }

        static Vector2 Medidas(Vector2 tam) => new Vector2(Mathf.Clamp(tam.x, 3f, 8f), Mathf.Clamp(tam.y, 3f, 7f));

        /// <summary>O ponto do chão logo fora da porta do barraco fechado (para entrar), no quadro dele.</summary>
        public static Vector3 PortaDoBarraco(Vector2 tam, int variante)
        {
            var m = Medidas(tam);
            return new Vector3(XDaPorta(tam, variante), 0f, -m.y * 0.5f - 0.6f);
        }

        /// <summary>O meio do chão de dentro do barraco (entre a porta e a cama), no quadro dele.</summary>
        public static Vector3 DentroDoBarraco(Vector2 tam, int variante) => new Vector3(XDaPorta(tam, variante) * 0.4f, 0f, -0.2f);

        /// <summary>
        /// A cama do barraco fechado (no canto do fundo, do lado contrário da porta): o meio do colchão em cima (y) e o giro de
        /// quem deita (graus; o corpo ao longo do z, a cabeça para o fundo).
        /// </summary>
        public static (Vector3 pos, float giro) CamaDoBarraco(Vector2 tam, int variante)
        {
            var m = Medidas(tam);
            float lado = XDaPorta(tam, variante) <= 0f ? 1f : -1f;
            return (new Vector3(lado * (m.x * 0.5f - 0.6f), 0.47f, m.y * 0.5f - 1.15f), 0f);
        }

        /// <summary>O comerciante da lojinha: atrás do balcão (no chão), olhando para -z (para a ruela).</summary>
        public static Vector3 AtrasDoBalcao(Vector2 tam)
        {
            var m = Medidas(tam);
            return new Vector3(0f, 0f, -m.y * 0.5f + 0.55f + 0.95f);
        }

        /// <summary>O comerciante arrumando a estante da lojinha (no chão, olhando para +z, para a estante do fundo).</summary>
        public static Vector3 EstanteDaLoja(Vector2 tam)
        {
            var m = Medidas(tam);
            return new Vector3(0f, 0f, m.y * 0.5f - 0.35f - 0.75f);
        }

        /// <summary>A placa da lojinha: o meio da frente dela (as letras no pé, a cara para -z) e a largura.</summary>
        public static (Vector3 meio, float largura) PlacaDaLoja(Vector2 tam)
        {
            var m = Medidas(tam);
            return (new Vector3(0f, AlturaDoBarraco + 0.55f, -m.y * 0.5f - 0.31f), Mathf.Min(m.x - 0.6f, 3.4f));
        }

        /// <summary>
        /// O barraco de chapa (4–6 × 4–5 m, paredes de 2,6 m): os postes dos cantos, as paredes em chapas de cores trocadas
        /// (pela <paramref name="variante"/> 0–3: a chapa enferrujada, a tábua, os remendos de lona azul, a chapa cinza), o
        /// telhado de uma água em 3 chapas onduladas (a frente mais alta) com pneus em cima. Fechado: a porta no -z (de um lado,
        /// pela variante; <see cref="PortaDoBarraco"/>), a janela de lado, a cama no fundo e o caixote. A lojinha
        /// (<paramref name="loja"/>): a frente aberta, o <see cref="Balcao"/> no vão (sem o toldo), a estante no fundo e a placa
        /// em cima da frente com o texto <paramref name="placa"/> (null: "TRADE"; "": a placa sem letras; os acentos saem, a
        /// fonte não os tem). <paramref name="andar"/> ≥ 2: o 2º andar de fachada (2,4 m, fechado, sem entrar) na metade da
        /// frente. Colisão: as paredes (a frente do fechado em 2 caixas e a verga, o vão da porta livre), o telhado, o 2º andar
        /// inteiro; na loja, as 3 paredes, o balcão e a estante. ≤ 1.200 triângulos.
        /// </summary>
        public static int Barraco(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector2 tam,
                                  int andar, int variante, bool loja, System.Random r = null, string placa = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            var m = Medidas(tam);
            float W = m.x, D = m.y, H = AlturaDoBarraco, hw = W * 0.5f, hd = D * 0.5f;
            var cores = ChapasDoBarraco[((variante % 4) + 4) % 4];
            // os postes dos cantos
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                FerramentasDoK2.Bloco(vis, M, new Vector3(sx * (hw - 0.05f), (H - 0.05f) * 0.5f, sz * (hd - 0.05f)), new Vector3(0.1f, H + 0.15f, 0.1f), "MadeiraVelha");
            // o fundo e os lados
            Parede(vis, M, new Vector3(-hw, 0f, hd), new Vector3(hw, 0f, hd), 0f, H, cores, r);
            Parede(vis, M, new Vector3(-hw, 0f, -hd), new Vector3(-hw, 0f, hd), 0f, H, cores, r);
            Parede(vis, M, new Vector3(hw, 0f, -hd), new Vector3(hw, 0f, hd), 0f, H, cores, r);
            FerramentasDoK2.Colide(col, M, new Vector3(0f, H * 0.5f, hd), new Vector3(W, H, 0.15f));
            FerramentasDoK2.Colide(col, M, new Vector3(-hw, H * 0.5f, 0f), new Vector3(0.15f, H, D));
            FerramentasDoK2.Colide(col, M, new Vector3(hw, H * 0.5f, 0f), new Vector3(0.15f, H, D));
            if (!loja)
            {
                // a frente: os dois lados da porta e a verga; a folha aberta para dentro (ou a cortina, na variante 2)
                float dx = XDaPorta(tam, variante), p0 = dx - LarguraDaPorta * 0.5f, p1 = dx + LarguraDaPorta * 0.5f;
                if (p0 > -hw + 0.05f)
                {
                    Parede(vis, M, new Vector3(-hw, 0f, -hd), new Vector3(p0, 0f, -hd), 0f, H, cores, r);
                    FerramentasDoK2.Colide(col, M, new Vector3((-hw + p0) * 0.5f, H * 0.5f, -hd), new Vector3(p0 + hw, H, 0.15f));
                }
                if (p1 < hw - 0.05f)
                {
                    Parede(vis, M, new Vector3(p1, 0f, -hd), new Vector3(hw, 0f, -hd), 0f, H, cores, r);
                    FerramentasDoK2.Colide(col, M, new Vector3((p1 + hw) * 0.5f, H * 0.5f, -hd), new Vector3(hw - p1, H, 0.15f));
                }
                Parede(vis, M, new Vector3(p0, 0f, -hd), new Vector3(p1, 0f, -hd), AlturaDaPorta, H, cores, r);
                FerramentasDoK2.Colide(col, M, new Vector3(dx, (AlturaDaPorta + H) * 0.5f, -hd), new Vector3(LarguraDaPorta, H - AlturaDaPorta, 0.15f));
                // o batente
                FerramentasDoK2.Bloco(vis, M, new Vector3(p0 - 0.04f, AlturaDaPorta * 0.5f, -hd - 0.02f), new Vector3(0.08f, AlturaDaPorta, 0.1f), "Madeira");
                FerramentasDoK2.Bloco(vis, M, new Vector3(p1 + 0.04f, AlturaDaPorta * 0.5f, -hd - 0.02f), new Vector3(0.08f, AlturaDaPorta, 0.1f), "Madeira");
                if ((variante % 4) == 2)
                {
                    // a cortina de pano meio puxada
                    FerramentasDoK2.Bloco(vis, M, new Vector3(p0 + 0.28f, 1.05f, -hd + 0.06f), new Vector3(0.5f, 1.95f, 0.02f), "Cortina");
                }
                else
                {
                    // a folha aberta para dentro, encostada na parede da frente
                    var dobradica = new Vector3(dx < 0f ? p0 : p1, 0f, -hd + 0.08f);
                    float ang = dx < 0f ? -95f : 95f;
                    var folha = M * FerramentasDoK2.Em(dobradica, ang) * FerramentasDoK2.Em(new Vector3((dx < 0f ? 1f : -1f) * LarguraDaPorta * 0.47f, AlturaDaPorta * 0.49f, 0f));
                    vis.Caixa(folha, new Vector3(LarguraDaPorta * 0.92f, AlturaDaPorta * 0.96f, 0.04f), r.NextDouble() < 0.5 ? "Compensado" : "MadeiraVelha");
                }
                // a janela de lado (o vidro sujo e a cruz de ripas), do lado da cama
                float lado = dx <= 0f ? 1f : -1f;
                var janela = new Vector3(lado * (hw + 0.05f), 1.55f, 0.1f);
                FerramentasDoK2.Quad(vis, M, janela + new Vector3(0f, -0.3f, -0.4f), janela + new Vector3(0f, -0.3f, 0.4f), janela + new Vector3(0f, 0.3f, 0.4f),
                                     janela + new Vector3(0f, 0.3f, -0.4f), new Vector3(lado, 0f, 0f), "VidroSujo");
                FerramentasDoK2.Bloco(vis, M, janela + new Vector3(lado * 0.02f, 0f, 0f), new Vector3(0.03f, 0.66f, 0.07f), "MadeiraVelha");
                FerramentasDoK2.Bloco(vis, M, janela + new Vector3(lado * 0.02f, 0f, 0f), new Vector3(0.03f, 0.07f, 0.86f), "MadeiraVelha");
                // a cama e o caixote do lado, com a lamparina
                var (cama, _) = CamaDoBarraco(tam, variante);
                FerramentasDoK2.Bloco(vis, M, new Vector3(cama.x, 0.17f, cama.z), new Vector3(0.9f, 0.34f, 1.9f), "Madeira");
                FerramentasDoK2.Bloco(vis, M, new Vector3(cama.x, 0.4f, cama.z + 0.02f), new Vector3(0.84f, 0.12f, 1.82f), "Cortina");
                var caixote = new Vector3(cama.x - lado * 0.8f, 0.25f, hd - 0.4f);
                FerramentasDoK2.Bloco(vis, M, caixote, new Vector3(0.5f, 0.5f, 0.45f), "Papelao");
                FerramentasDoK2.Bloco(vis, M, caixote + new Vector3(0f, 0.31f, 0f), new Vector3(0.1f, 0.12f, 0.1f), "JanelaAcesa");
                // o balde na porta
                if (r.NextDouble() < 0.6)
                {
                    var balde = new Vector3(dx + (dx < 0f ? 0.85f : -0.85f), 0f, -hd - 0.4f);
                    vis.Cilindro(M * FerramentasDoK2.Em(balde), 0.17f, 0.2f, 0.32f, 8, "Lixeira", tampas: false);
                }
            }
            else
            {
                // a lojinha: a frente aberta, o balcão no vão, a estante no fundo e a placa
                Balcao(vis, col, M * FerramentasDoK2.Em(new Vector3(0f, 0f, -hd + 0.55f)), r, toldo: false);
                float le = Mathf.Min(W - 1.2f, 2.4f);
                var est = new Vector3(0f, 0f, hd - 0.35f);
                foreach (int s in new[] { -1, 1 })
                    FerramentasDoK2.Bloco(vis, M, est + new Vector3(s * le * 0.5f, 0.9f, 0f), new Vector3(0.05f, 1.8f, 0.4f), "MadeiraVelha");
                foreach (float y in new[] { 0.35f, 0.95f, 1.55f })
                {
                    FerramentasDoK2.Bloco(vis, M, est + new Vector3(0f, y, 0f), new Vector3(le, 0.04f, 0.4f), "Madeira");
                    // a mercadoria em cada prateleira (dois volumes de cores do sortimento)
                    float x0 = FerramentasDoK2.Entre(r, -le * 0.4f, -le * 0.1f), x1 = FerramentasDoK2.Entre(r, le * 0.1f, le * 0.4f);
                    FerramentasDoK2.Bloco(vis, M, est + new Vector3(x0, y + 0.16f, 0f), new Vector3(FerramentasDoK2.Entre(r, 0.3f, 0.6f), 0.28f, 0.3f), FerramentasDoK2.Uma(r, Mercadorias));
                    FerramentasDoK2.Bloco(vis, M, est + new Vector3(x1, y + 0.12f, 0f), new Vector3(FerramentasDoK2.Entre(r, 0.25f, 0.5f), 0.2f, 0.28f), FerramentasDoK2.Uma(r, Mercadorias));
                }
                FerramentasDoK2.Colide(col, M, est + new Vector3(0f, 0.9f, 0f), new Vector3(le, 1.8f, 0.42f));
                var (meio, largura) = PlacaDaLoja(tam);
                string texto = placa ?? "TRADE";
                FerramentasDoK2.Bloco(vis, M, meio + new Vector3(0f, 0.1f, 0.04f), new Vector3(largura, 0.6f, 0.05f), "MadeiraVelha");
                foreach (int s in new[] { -1, 1 })
                    FerramentasDoK2.Bloco(vis, M, meio + new Vector3(s * (largura * 0.5f - 0.15f), -0.2f, 0.1f), new Vector3(0.06f, 0.7f, 0.06f), "MadeiraVelha");
                if (texto.Length > 0)
                {
                    texto = FerramentasDoK2.SemAcento(texto);
                    float h = Mathf.Min(0.32f, (largura - 0.3f) / Mathf.Max(0.1f, Letras.Largura(texto, 1f)));
                    FerramentasDoK2.Letreiro(vis, M, texto, meio + new Vector3(0f, 0.1f - h * 0.5f, 0f), Vector3.right, Vector3.back, h, "PlacaBranca");
                }
            }
            // o telhado: 3 chapas onduladas, a frente mais alta (a água corre para o fundo), com 0,3 m de beiral
            float yFrente = H + 0.22f, yFundo = H + 0.04f, z0 = -hd - 0.3f, z1 = hd + 0.3f, x0r = -hw - 0.2f, larg = (W + 0.4f) / 3f;
            for (int k = 0; k < 3; k++)
            {
                float xa = x0r + k * larg - (k > 0 ? 0.05f : 0f), xb = x0r + (k + 1) * larg + 0.02f;
                float sobe = k * 0.012f + FerramentasDoK2.Entre(r, 0f, 0.03f);
                ChapaOndulada(vis, M, xa, xb, z0, z1, yFrente + sobe, yFundo + sobe, 3, FerramentasDoK2.Uma(r, Telhados));
            }
            FerramentasDoK2.Colide(col, M, new Vector3(0f, H + 0.13f, 0f), new Vector3(W + 0.4f, 0.16f, D + 0.6f));
            // os pneus em cima da chapa (segurando o telhado)
            int pneus = 1 + r.Next(2);
            for (int i = 0; i < pneus; i++)
            {
                float px = FerramentasDoK2.Entre(r, -hw + 0.6f, hw - 0.6f), pz = FerramentasDoK2.Entre(r, -hd + 0.5f, hd - 0.5f);
                float py = Mathf.Lerp(yFrente, yFundo, Mathf.InverseLerp(z0, z1, pz)) + 0.05f;
                vis.Cilindro(M * FerramentasDoK2.Em(new Vector3(px, py, pz)), 0.33f, 0.33f, 0.18f, 8, "Pneu");
            }
            // a chaminé de lata (só no barraco fechado de algumas variantes)
            if (!loja && (variante % 4) != 1 && r.NextDouble() < 0.5)
            {
                float cx = -XDaPorta(tam, variante) * 0.6f, cz = hd - 0.7f;
                FerramentasDoK2.Haste(vis, M, new Vector3(cx, H - 0.6f, cz), new Vector3(cx, H + 1.0f, cz), 0.08f, 6, "Metal");
                FerramentasDoK2.Bloco(vis, M, new Vector3(cx, H + 1.05f, cz), new Vector3(0.24f, 0.04f, 0.24f), "FerrugemEscura");
            }
            // o 2º andar de fachada: fechado, na metade da frente, em cima do telhado
            if (andar >= 2)
            {
                float y0 = H + 0.24f, y1 = y0 + SegundoAndar, aw = hw - 0.25f, za = -hd + 0.15f, zb = za + D * 0.5f;
                Parede(vis, M, new Vector3(-aw, 0f, za), new Vector3(aw, 0f, za), y0, y1, cores, r);
                Parede(vis, M, new Vector3(-aw, 0f, zb), new Vector3(aw, 0f, zb), y0, y1, cores, r);
                Parede(vis, M, new Vector3(-aw, 0f, za), new Vector3(-aw, 0f, zb), y0, y1, cores, r);
                Parede(vis, M, new Vector3(aw, 0f, za), new Vector3(aw, 0f, zb), y0, y1, cores, r);
                var jf = new Vector3(0f, y0 + 1.25f, za - 0.05f);
                FerramentasDoK2.Quad(vis, M, jf + new Vector3(-0.5f, -0.35f, 0f), jf + new Vector3(0.5f, -0.35f, 0f), jf + new Vector3(0.5f, 0.35f, 0f),
                                     jf + new Vector3(-0.5f, 0.35f, 0f), Vector3.back, variante % 2 == 0 ? "VidroSujo" : "JanelaAcesa");
                ChapaOndulada(vis, M, -aw - 0.2f, aw + 0.2f, za - 0.25f, zb + 0.25f, y1 + 0.18f, y1 + 0.04f, 3, FerramentasDoK2.Uma(r, Telhados));
                FerramentasDoK2.Colide(col, M, new Vector3(0f, (y0 + y1) * 0.5f, (za + zb) * 0.5f), new Vector3(2f * aw, SegundoAndar, zb - za));
            }
            return vis.Triangulos - t0;
        }

        // uma parede de chapas (horizontal, de 'a' até 'b', no eixo x ou no z), de y0 a y1: as chapas de 1,1–1,6 m, cada uma
        // com a cor do sortimento, um pouco torta e para fora (a de cá, a de lá: sem brigar a face)
        static void Parede(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, float y0, float y1, string[] cores, System.Random r)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.05f || y1 - y0 < 0.05f) return;
            bool aoLongoDeX = Mathf.Abs(d.x) >= Mathf.Abs(d.z);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / FerramentasDoK2.Entre(r, 1.1f, 1.6f)));
            float w = len / n, h = y1 - y0;
            for (int i = 0; i < n; i++)
            {
                var meio = a + d * ((i + 0.5f) / n);
                float torto = FerramentasDoK2.Entre(r, -1.5f, 1.5f), sai = (i & 1) == 0 ? 0f : 0.018f;
                float alto = h + FerramentasDoK2.Entre(r, -0.04f, 0.05f) + (y0 <= 0f ? 0.06f : 0f);
                meio.y = (y0 <= 0f ? y0 - 0.06f : y0) + alto * 0.5f;   // (no chão, a chapa entra 6 cm na terra)
                string cor = FerramentasDoK2.Uma(r, cores);
                if (aoLongoDeX)
                {
                    meio.z += Mathf.Sign(meio.z == 0f ? 1f : meio.z) * sai;
                    vis.Caixa(M * FerramentasDoK2.Em(meio, 0f, 0f, torto), new Vector3(w + 0.04f, alto, 0.05f), cor);
                }
                else
                {
                    meio.x += Mathf.Sign(meio.x == 0f ? 1f : meio.x) * sai;
                    vis.Caixa(M * FerramentasDoK2.Em(meio, torto, 0f, 0f), new Vector3(0.05f, alto, w + 0.04f), cor);
                }
            }
        }

        // uma chapa ondulada de telhado: de xa a xb (as ondas ao longo do x) e de z0 (em yA) a z1 (em yB), com 'ondas' ondas
        // em cima e a face de baixo lisa
        static void ChapaOndulada(MalhaDeObra vis, Matrix4x4 M, float xa, float xb, float z0, float z1, float yA, float yB, int ondas, string cor)
        {
            int seg = ondas * 2;
            const float crista = 0.045f;
            for (int i = 0; i < seg; i++)
            {
                float u0 = Mathf.Lerp(xa, xb, i / (float)seg), u1 = Mathf.Lerp(xa, xb, (i + 1) / (float)seg);
                float h0 = (i & 1) == 0 ? 0f : crista, h1 = (i & 1) == 0 ? crista : 0f;
                FerramentasDoK2.Quad(vis, M, new Vector3(u0, yA + h0, z0), new Vector3(u1, yA + h1, z0), new Vector3(u1, yB + h1, z1), new Vector3(u0, yB + h0, z1), Vector3.up, cor);
            }
            FerramentasDoK2.Quad(vis, M, new Vector3(xa, yA - 0.01f, z0), new Vector3(xb, yA - 0.01f, z0), new Vector3(xb, yB - 0.01f, z1), new Vector3(xa, yB - 0.01f, z1), Vector3.down, cor);
        }

        // ------------------------------------------------------------------ a cerca, o portão, a passarela e o andaime

        /// <summary>
        /// A cerca de chapa de <paramref name="de"/> até <paramref name="ate"/> (no quadro de M; o y de cada ponta é o chão
        /// dela): chapas de 1,2 m e 2,8 m de altura, tortas até ±4° e com as ondas pintadas, nas cores do ferro-velho, com os
        /// postes de madeira a cada 2,4 m e as travessas do lado de DENTRO. O lado de fora (a cara das chapas) é a direita de
        /// quem anda de 'de' para 'ate': percorrendo um contorno no sentido anti-horário visto de cima (x para a direita, z para
        /// cima), a direita fica para fora. Colisão: uma caixa fina a cada ~12 m. ≤ 40 triângulos por metro.
        /// </summary>
        public static int CercaDeChapa(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector3 de, Vector3 ate, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            var d = ate - de;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 0.1f) return 0;
            var dir = d / len;
            float giro = Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg;   // o x local ao longo da cerca, o -z local para fora
            var F = M * FerramentasDoK2.Em(de, giro);
            float Y(float s) => Mathf.Lerp(0f, ate.y - de.y, s / len);
            // as chapas
            int n = Mathf.Max(1, Mathf.CeilToInt(len / (LarguraDaChapa - 0.08f)));
            float passo = len / n;
            for (int i = 0; i < n; i++)
            {
                float s = (i + 0.5f) * passo, alto = AlturaDaCerca + FerramentasDoK2.Entre(r, -0.12f, 0.14f);
                float torto = FerramentasDoK2.Entre(r, -4f, 4f), deita = FerramentasDoK2.Entre(r, -1.2f, 1.2f);
                var meio = new Vector3(s, Y(s) - 0.15f + alto * 0.5f, (i & 1) == 0 ? -0.02f : -0.05f);
                double q = r.NextDouble();
                string cor = q < 0.38 ? "Ferrugem" : q < 0.62 ? "FerrugemEscura" : q < 0.84 ? "Metal" : q < 0.93 ? "Compensado" : "PlasticoAzul";
                var C = F * FerramentasDoK2.Em(meio, deita, 0f, torto);
                vis.Caixa(C, new Vector3(LarguraDaChapa, alto, 0.03f), cor);
                // as ondas: duas faixas mais escuras na cara de fora
                if (cor == "Ferrugem" || cor == "Metal")
                    foreach (float x in new[] { -0.3f, 0.3f })
                        FerramentasDoK2.Quad(vis, C, new Vector3(x - 0.07f, -alto * 0.48f, -0.02f), new Vector3(x + 0.07f, -alto * 0.48f, -0.02f),
                                             new Vector3(x + 0.07f, alto * 0.48f, -0.02f), new Vector3(x - 0.07f, alto * 0.48f, -0.02f), Vector3.back, "FerrugemEscura");
            }
            // os postes e as travessas, do lado de dentro (+z local)
            int np = Mathf.Max(1, Mathf.RoundToInt(len / VaoDosPostes));
            for (int i = 0; i <= np; i++)
            {
                float s = len * i / np;
                FerramentasDoK2.Bloco(vis, F, new Vector3(s, Y(s) + (AlturaDaCerca + 0.1f) * 0.5f - 0.2f, 0.1f), new Vector3(0.12f, AlturaDaCerca + 0.1f, 0.12f), "MadeiraVelha");
                if (i == np) break;
                float s1 = len * (i + 1) / np, sm = (s + s1) * 0.5f;
                float inclina = Mathf.Atan2(Y(s1) - Y(s), s1 - s) * Mathf.Rad2Deg;
                foreach (float y in new[] { 0.55f, 2.15f })
                    vis.Caixa(F * FerramentasDoK2.Em(new Vector3(sm, Y(sm) + y, 0.06f), 0f, 0f, inclina), new Vector3(s1 - s, 0.08f, 0.05f), "MadeiraVelha");
            }
            // a colisão: uma caixa fina por trecho de até ~12 m
            int nc = Mathf.Max(1, Mathf.CeilToInt(len / 12f));
            for (int i = 0; i < nc; i++)
            {
                float s0 = len * i / nc, s1 = len * (i + 1) / nc, sm = (s0 + s1) * 0.5f;
                float yb = Mathf.Min(Y(s0), Y(s1)) - 0.15f, yt = Mathf.Max(Y(s0), Y(s1)) + AlturaDaCerca;
                FerramentasDoK2.Colide(col, F, new Vector3(sm, (yb + yt) * 0.5f, 0f), new Vector3(s1 - s0, yt - yb, 0.25f));
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O portão da cidadela: 5 m de vão (x de -2,5 a 2,5), os dois postes grossos e as duas folhas de chapa em quadro de
        /// madeira (2,45 × 2,6 m), abertas para dentro (+z) quando <paramref name="aberto"/>. A frente (-z) é o lado de fora.
        /// Colisão: os postes e as folhas. ~200 triângulos (o teto da peça com a passarela: 900).
        /// </summary>
        public static int Portao(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null, bool aberto = true)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            float meio = VaoDoPortao * 0.5f;
            foreach (int s in new[] { -1, 1 })
            {
                var poste = new Vector3(s * (meio + 0.14f), 1.6f, 0f);
                FerramentasDoK2.Bloco(vis, M, poste, new Vector3(0.28f, 3.4f, 0.28f), "Madeira");
                FerramentasDoK2.Bloco(vis, M, poste + new Vector3(0f, 1.74f, 0f), new Vector3(0.36f, 0.08f, 0.36f), "FerrugemEscura");
                FerramentasDoK2.Colide(col, M, poste, new Vector3(0.28f, 3.4f, 0.28f));
                // a folha: o quadro, a chapa e a mão-francesa; a dobradiça no poste
                float ang = aberto ? s * 100f + FerramentasDoK2.Entre(r, -6f, 6f) : 0f;
                float lw = meio - 0.05f, lh = 2.6f;
                var noPortao = FerramentasDoK2.Em(new Vector3(s * meio, 0.15f, 0.05f), ang) * FerramentasDoK2.Em(new Vector3(-s * lw * 0.5f, lh * 0.5f, 0f));
                var folha = M * noPortao;
                vis.Caixa(folha, new Vector3(lw, lh, 0.04f), FerramentasDoK2.Uma(r, new[] { "Ferrugem", "Metal", "FerrugemEscura" }));
                foreach (float y in new[] { -lh * 0.5f + 0.06f, lh * 0.5f - 0.06f })
                    vis.Caixa(folha * FerramentasDoK2.Em(new Vector3(0f, y, 0.05f)), new Vector3(lw, 0.12f, 0.06f), "MadeiraVelha");
                foreach (float x in new[] { -lw * 0.5f + 0.06f, lw * 0.5f - 0.06f })
                    vis.Caixa(folha * FerramentasDoK2.Em(new Vector3(x, 0f, 0.05f)), new Vector3(0.12f, lh, 0.06f), "MadeiraVelha");
                float diag = Mathf.Atan2(lh - 0.2f, lw - 0.2f) * Mathf.Rad2Deg;
                vis.Caixa(folha * FerramentasDoK2.Em(new Vector3(0f, 0f, 0.05f), 0f, 0f, s * diag), new Vector3(Mathf.Sqrt(lw * lw + lh * lh) - 0.3f, 0.1f, 0.05f), "MadeiraVelha");
                // a colisão da folha (o meio dela, girada)
                FerramentasDoK2.Colide(col, M, noPortao.MultiplyPoint3x4(Vector3.zero), new Vector3(lw, lh, 0.12f), ang);
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A passarela sobre o portão: o piso a 3 m (1,2 m de largura, 7,2 m ao longo do x, o meio na origem), os 4 postes, o
        /// parapeito de chapa do lado de fora (-z) com a <paramref name="placa"/> (null: sem placa; ex.: "NORTH SHORE"), o
        /// guarda-corpo de dentro e a escada de mão do lado de dentro (+z), na ponta +x. O guarda fica em
        /// <see cref="GuardaNaPassarela"/>. Colisão: o piso, o parapeito, o guarda-corpo e os postes (a escada não tem). ≤ 900.
        /// </summary>
        public static int Passarela(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null, string placa = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            float L = ComprimentoDaPassarela, hl = L * 0.5f, hz = LarguraDaPassarela * 0.5f, piso = AlturaDaPassarela;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                var p = new Vector3(sx * (hl - 0.15f), (piso + 0.9f - 0.1f) * 0.5f, sz * (hz - 0.08f));
                FerramentasDoK2.Bloco(vis, M, p, new Vector3(0.14f, piso + 0.9f + 0.1f, 0.14f), "Madeira");
                FerramentasDoK2.Colide(col, M, p, new Vector3(0.14f, piso + 1f, 0.14f));
            }
            // o piso, as vigas e as tábuas soltas
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, piso - 0.06f, 0f), new Vector3(L, 0.12f, LarguraDaPassarela), "MadeiraVelha");
            foreach (int sz in new[] { -1, 1 })
                FerramentasDoK2.Bloco(vis, M, new Vector3(0f, piso - 0.2f, sz * (hz - 0.08f)), new Vector3(L, 0.16f, 0.12f), "Madeira");
            FerramentasDoK2.Colide(col, M, new Vector3(0f, piso - 0.08f, 0f), new Vector3(L, 0.16f, LarguraDaPassarela));
            // o parapeito de chapa (fora) com dois remendos, e o guarda-corpo (dentro)
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, piso + 0.55f, -hz - 0.02f), new Vector3(L, 1.1f, 0.04f), "Ferrugem");
            for (int i = 0; i < 2; i++)
                FerramentasDoK2.Bloco(vis, M, new Vector3(FerramentasDoK2.Entre(r, -hl + 0.8f, hl - 0.8f), piso + FerramentasDoK2.Entre(r, 0.3f, 0.8f), -hz - 0.05f),
                                      new Vector3(FerramentasDoK2.Entre(r, 0.6f, 1.2f), FerramentasDoK2.Entre(r, 0.4f, 0.6f), 0.02f), FerramentasDoK2.Uma(r, new[] { "Metal", "FerrugemEscura", "Compensado" }));
            FerramentasDoK2.Colide(col, M, new Vector3(0f, piso + 0.55f, -hz - 0.02f), new Vector3(L, 1.1f, 0.1f));
            foreach (float y in new[] { 0.5f, 0.95f })
                FerramentasDoK2.Bloco(vis, M, new Vector3(0f, piso + y, hz - 0.06f), new Vector3(L, 0.07f, 0.07f), "MadeiraVelha");
            FerramentasDoK2.Colide(col, M, new Vector3(0f, piso + 0.5f, hz - 0.06f), new Vector3(L, 1f, 0.08f));
            // a escada de mão, do chão de dentro até o piso, na ponta +x
            var pe = new Vector3(hl - 0.7f, 0f, hz + 1.1f);
            var topo = new Vector3(hl - 0.7f, piso + 0.4f, hz + 0.05f);
            foreach (int s in new[] { -1, 1 })
                FerramentasDoK2.Haste(vis, M, pe + new Vector3(s * 0.25f, 0f, 0f), topo + new Vector3(s * 0.25f, 0f, 0f), 0.04f, 5, "Madeira");
            for (int i = 1; i <= 8; i++)
            {
                var q = Vector3.Lerp(pe, topo, i / 9f);
                FerramentasDoK2.Bloco(vis, M, q, new Vector3(0.5f, 0.05f, 0.06f), "MadeiraVelha");
            }
            // a placa no parapeito
            if (!string.IsNullOrEmpty(placa))
            {
                string texto = FerramentasDoK2.SemAcento(placa);
                float h = 0.38f, larg = Mathf.Min(L - 0.6f, Letras.Largura(texto, h) + 0.5f);
                h = Mathf.Min(h, (larg - 0.4f) / Mathf.Max(0.1f, Letras.Largura(texto, 1f)));
                var meio = new Vector3(0f, piso + 0.55f, -hz - 0.07f);
                FerramentasDoK2.Bloco(vis, M, meio, new Vector3(larg, 0.72f, 0.04f), "MadeiraVelha");
                FerramentasDoK2.Letreiro(vis, M, texto, meio + new Vector3(0f, -h * 0.5f, -0.02f), Vector3.right, Vector3.back, h, "PlacaBranca");
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O andaime de canto (2 × 2 m, o piso a 2,5 m): 4 varas, o piso de tábuas, o guarda-corpo de 3 lados (a frente -z com
        /// a chapa de proteção), os X dos lados e a escada de mão atrás (+z). O guarda fica em <see cref="GuardaNoAndaime"/>.
        /// Colisão: o piso, o guarda-corpo e as varas. ≤ 400 triângulos.
        /// </summary>
        public static int Andaime(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            float h = LadoDoAndaime * 0.5f, piso = AlturaDoAndaime, topo = piso + 1f;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                var p = new Vector3(sx * (h - 0.06f), (topo - 0.1f) * 0.5f, sz * (h - 0.06f));
                FerramentasDoK2.Bloco(vis, M, p, new Vector3(0.1f, topo + 0.1f, 0.1f), "Madeira");
                FerramentasDoK2.Colide(col, M, p, new Vector3(0.1f, topo + 0.1f, 0.1f));
            }
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, piso - 0.05f, 0f), new Vector3(LadoDoAndaime + 0.1f, 0.1f, LadoDoAndaime + 0.1f), "MadeiraVelha");
            FerramentasDoK2.Colide(col, M, new Vector3(0f, piso - 0.05f, 0f), new Vector3(LadoDoAndaime + 0.1f, 0.12f, LadoDoAndaime + 0.1f));
            // o guarda-corpo: a frente, a esquerda e a direita (atrás fica a escada)
            foreach (float y in new[] { 0.5f, 0.95f })
            {
                FerramentasDoK2.Bloco(vis, M, new Vector3(0f, piso + y, -h + 0.04f), new Vector3(LadoDoAndaime, 0.07f, 0.06f), "MadeiraVelha");
                foreach (int s in new[] { -1, 1 })
                    FerramentasDoK2.Bloco(vis, M, new Vector3(s * (h - 0.04f), piso + y, 0f), new Vector3(0.06f, 0.07f, LadoDoAndaime), "MadeiraVelha");
            }
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, piso + 0.5f, -h - 0.03f), new Vector3(LadoDoAndaime, 1f, 0.03f), FerramentasDoK2.Uma(r, new[] { "Ferrugem", "Metal", "Compensado" }));
            FerramentasDoK2.Colide(col, M, new Vector3(0f, piso + 0.5f, -h), new Vector3(LadoDoAndaime, 1f, 0.1f));
            foreach (int s in new[] { -1, 1 })
                FerramentasDoK2.Colide(col, M, new Vector3(s * h, piso + 0.5f, 0f), new Vector3(0.08f, 1f, LadoDoAndaime));
            // os X dos lados
            foreach (int s in new[] { -1, 1 })
            {
                FerramentasDoK2.Haste(vis, M, new Vector3(s * (h - 0.06f), 0.1f, -h + 0.06f), new Vector3(s * (h - 0.06f), piso - 0.15f, h - 0.06f), 0.035f, 5, "Madeira");
                FerramentasDoK2.Haste(vis, M, new Vector3(s * (h - 0.06f), 0.1f, h - 0.06f), new Vector3(s * (h - 0.06f), piso - 0.15f, -h + 0.06f), 0.035f, 5, "Madeira");
            }
            // a escada de mão atrás
            var pe = new Vector3(0f, 0f, h + 0.75f);
            var cima = new Vector3(0f, piso + 0.35f, h + 0.02f);
            foreach (int s in new[] { -1, 1 })
                FerramentasDoK2.Haste(vis, M, pe + new Vector3(s * 0.24f, 0f, 0f), cima + new Vector3(s * 0.24f, 0f, 0f), 0.035f, 5, "Madeira");
            for (int i = 1; i <= 7; i++)
                FerramentasDoK2.Bloco(vis, M, Vector3.Lerp(pe, cima, i / 8f), new Vector3(0.48f, 0.045f, 0.05f), "MadeiraVelha");
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o balcão, o barril, o varal e a lona

        /// <summary>
        /// O balcão (2,4 × 0,8 m, o tampo a 1,03 m): o tampo, a frente de tábua (o -z, para o freguês), os lados, a prateleira de
        /// dentro e uns volumes em cima; com o <paramref name="toldo"/>, o toldo listrado (verde e branco) em 4 varas, caindo para
        /// a frente. O comerciante fica atrás (+z, ~0,95 m). Colisão: o balcão. ≤ 500 triângulos.
        /// </summary>
        public static int Balcao(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null, bool toldo = true)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            float hw = LarguraDoBalcao * 0.5f, hd = FundoDoBalcao * 0.5f, y = AlturaDoBalcao;
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, y - 0.03f, 0f), new Vector3(LarguraDoBalcao + 0.1f, 0.06f, FundoDoBalcao + 0.06f), "Madeira");
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, (y - 0.06f) * 0.5f, -hd + 0.02f), new Vector3(LarguraDoBalcao, y - 0.06f, 0.04f), r.NextDouble() < 0.5 ? "Compensado" : "MadeiraVelha");
            foreach (int s in new[] { -1, 1 })
                FerramentasDoK2.Bloco(vis, M, new Vector3(s * (hw - 0.02f), (y - 0.06f) * 0.5f, 0f), new Vector3(0.04f, y - 0.06f, FundoDoBalcao - 0.04f), "MadeiraVelha");
            FerramentasDoK2.Bloco(vis, M, new Vector3(0f, 0.4f, 0.02f), new Vector3(LarguraDoBalcao - 0.1f, 0.04f, FundoDoBalcao - 0.12f), "MadeiraVelha");
            // o que fica em cima do balcão
            FerramentasDoK2.Bloco(vis, M, new Vector3(FerramentasDoK2.Entre(r, -hw + 0.3f, -0.3f), y + 0.12f, 0.05f), new Vector3(0.4f, 0.24f, 0.3f), FerramentasDoK2.Uma(r, Mercadorias));
            FerramentasDoK2.Bloco(vis, M, new Vector3(FerramentasDoK2.Entre(r, 0.2f, hw - 0.3f), y + 0.08f, -0.05f), new Vector3(0.3f, 0.16f, 0.22f), FerramentasDoK2.Uma(r, Mercadorias));
            vis.Cilindro(M * FerramentasDoK2.Em(new Vector3(FerramentasDoK2.Entre(r, -0.2f, 0.2f), y, 0.15f)), 0.07f, 0.07f, 0.2f, 6, "VidroSujo");
            FerramentasDoK2.Colide(col, M, new Vector3(0f, y * 0.5f, 0f), new Vector3(LarguraDoBalcao + 0.1f, y, FundoDoBalcao + 0.06f));
            if (!toldo) return vis.Triangulos - t0;
            // o toldo: 4 varas (as de trás mais altas), as listras e a barra caída na frente
            float zf = -hd - 0.45f, zt = hd + 0.35f, yf = 2.15f, yt = 2.45f, xw = hw + 0.15f;
            foreach (int s in new[] { -1, 1 })
            {
                FerramentasDoK2.Bloco(vis, M, new Vector3(s * xw, yf * 0.5f, zf), new Vector3(0.06f, yf, 0.06f), "MadeiraVelha");
                FerramentasDoK2.Bloco(vis, M, new Vector3(s * xw, yt * 0.5f, zt), new Vector3(0.06f, yt, 0.06f), "MadeiraVelha");
            }
            const int listras = 4;
            for (int i = 0; i < listras; i++)
            {
                float x0 = Mathf.Lerp(-xw - 0.1f, xw + 0.1f, i / (float)listras), x1 = Mathf.Lerp(-xw - 0.1f, xw + 0.1f, (i + 1) / (float)listras);
                string cor = (i & 1) == 0 ? "PlasticoVerde" : "PlacaBranca";
                var a = new Vector3(x0, yt + 0.04f, zt + 0.1f);
                var b = new Vector3(x1, yt + 0.04f, zt + 0.1f);
                var c = new Vector3(x1, yf + 0.04f, zf - 0.15f);
                var d = new Vector3(x0, yf + 0.04f, zf - 0.15f);
                FerramentasDoK2.Quad(vis, M, a, b, c, d, new Vector3(0f, 1f, -0.3f), cor);
                FerramentasDoK2.Quad(vis, M, a, b, c, d, new Vector3(0f, -1f, 0.3f), cor);
                FerramentasDoK2.Quad(vis, M, d, c, c + new Vector3(0f, -0.28f, 0f), d + new Vector3(0f, -0.28f, 0f), Vector3.back, cor);
                FerramentasDoK2.Quad(vis, M, d, c, c + new Vector3(0f, -0.28f, 0f), d + new Vector3(0f, -0.28f, 0f), Vector3.forward, cor);
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O barril com fogo (Ø 0,6 × 0,9 m, aberto em cima): o tambor enferrujado com as duas cintas, a parede de dentro, os furos
        /// do ar e a cinza a 0,6 m. O fogo de verdade é a fogueira de hoje na escala 0,4 em <see cref="FogoNoBarril"/> (no
        /// Depois). Colisão: uma caixa. ≤ 160 triângulos.
        /// </summary>
        public static int BarrilDeFogo(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            const int lados = 10;
            float R = RaioDoBarril, H = AlturaDoBarril;
            vis.Cilindro(M, R, R, H, lados, "Ferrugem", tampas: false);
            foreach (float y in new[] { 0.27f, 0.62f })
                vis.Cilindro(M * FerramentasDoK2.Em(new Vector3(0f, y, 0f)), R + 0.012f, R + 0.012f, 0.05f, lados, "FerrugemEscura", tampas: false);
            // a parede de dentro (de cima até a cinza), olhando para o meio
            float ri = R - 0.015f, yc = FogoNoBarril.y - 0.02f;
            for (int i = 0; i < lados; i++)
            {
                float a0 = i * Mathf.PI * 2f / lados, a1 = (i + 1) * Mathf.PI * 2f / lados, am = (a0 + a1) * 0.5f;
                var p0 = new Vector3(Mathf.Cos(a0) * ri, 0f, Mathf.Sin(a0) * ri);
                var p1 = new Vector3(Mathf.Cos(a1) * ri, 0f, Mathf.Sin(a1) * ri);
                FerramentasDoK2.Quad(vis, M, p0 + Vector3.up * yc, p1 + Vector3.up * yc, p1 + Vector3.up * H, p0 + Vector3.up * H,
                                     -new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am)), "FerrugemEscura");
            }
            FerramentasDoK2.Disco(vis, M, new Vector3(0f, yc, 0f), ri, lados, Vector3.up, "Oleo");
            // os furos do ar, embaixo
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.25f + (float)r.NextDouble() * 0.5f) * Mathf.PI * 0.5f;
                var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var t = new Vector3(-n.z, 0f, n.x);
                var c = n * (R + 0.004f) + Vector3.up * 0.14f;
                FerramentasDoK2.Quad(vis, M, c - t * 0.05f - Vector3.up * 0.04f, c + t * 0.05f - Vector3.up * 0.04f, c + t * 0.05f + Vector3.up * 0.04f, c - t * 0.05f + Vector3.up * 0.04f, n, "Oleo");
            }
            FerramentasDoK2.Colide(col, M, new Vector3(0f, H * 0.5f, 0f), new Vector3(2f * R, H, 2f * R));
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O varal de lâmpadas de <paramref name="a"/> até <paramref name="b"/> (no quadro de M, com a altura de cada ponta): o
        /// fio em 6 trechos caídos e 6 lâmpadas acesas (a cor JanelaAcesa, de dia também: o projeto, seção 24). Sem colisão.
        /// ≤ 120 triângulos.
        /// </summary>
        public static int Varal(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            const int trechos = 6;
            float len = (b - a).magnitude, cai = 0.12f + 0.035f * len;
            Vector3 P(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (cai * 4f * t * (1f - t));
            for (int i = 0; i < trechos; i++)
            {
                FerramentasDoK2.Haste(vis, M, P(i / (float)trechos), P((i + 1) / (float)trechos), 0.012f, 3, "Poste");
                var l = P((i + 0.5f) / trechos) + Vector3.down * 0.07f;
                FerramentasDoK2.Losango(vis, M, l, FerramentasDoK2.Entre(r, 0.05f, 0.065f), "JanelaAcesa");
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A lona (<paramref name="tam"/> = a largura no x × o fundo no z, o meio na origem): presa alta atrás (+z, a 2,5 m: na
        /// parede ou na cerca) e em 2 varas na frente (-z, a 2,1 m), caída em 4 dobras; azul ou verde pelo sorteio. Colisão: as
        /// 2 varas. ≤ 60 triângulos.
        /// </summary>
        public static int Lona(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector2 tam, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            float hw = Mathf.Max(0.5f, tam.x * 0.5f), hd = Mathf.Max(0.5f, tam.y * 0.5f);
            string cor = r.NextDouble() < 0.6 ? "PlasticoAzul" : "PlasticoVerde";
            const float atras = 2.5f, frente = 2.1f;
            const int dobras = 4;
            Vector3 P(int i, int k)
            {
                // i: 0, 1, 2 ao longo do x; k: 0 (atrás) .. dobras (frente)
                float t = k / (float)dobras;
                float x = (i - 1) * hw, z = Mathf.Lerp(hd, -hd, t);
                float y = Mathf.Lerp(atras, frente, t) - (k & 1) * 0.06f;
                if (i == 1) y -= Mathf.Lerp(0.05f, 0.22f, Mathf.Sin(t * Mathf.PI)) + (k == dobras ? 0.12f : 0f);
                return new Vector3(x, y, z);
            }
            for (int k = 0; k < dobras; k++)
                for (int i = 0; i < 2; i++)
                {
                    Vector3 a = P(i, k), b = P(i + 1, k), c = P(i + 1, k + 1), d = P(i, k + 1);
                    FerramentasDoK2.Quad(vis, M, a, b, c, d, Vector3.up, cor);
                    FerramentasDoK2.Quad(vis, M, a, b, c, d, Vector3.down, cor);
                }
            foreach (int s in new[] { -1, 1 })
            {
                var pe = new Vector3(s * (hw - 0.05f), 0f, -hd);
                FerramentasDoK2.Haste(vis, M, pe, pe + Vector3.up * (frente + 0.05f), 0.04f, 5, "MadeiraVelha");
                FerramentasDoK2.Colide(col, M, pe + Vector3.up * (frente * 0.5f), new Vector3(0.1f, frente, 0.1f));
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a praça

        /// <summary>O lugar i (0..7) da roda de bancos (o meio do assento, na altura dele) e o giro de quem senta (olhando para o meio).</summary>
        public static (Vector3 pos, float giro) LugarNaRoda(int i)
        {
            float th = ((i % BancosDaRoda) + 0.5f) * 360f / BancosDaRoda;
            float a = th * Mathf.Deg2Rad;
            var p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * RaioDaRoda;
            return (p + Vector3.up * AssentoDaRoda, th + 180f);
        }

        /// <summary>O poço da praça (o meio dele, no chão), no quadro da praça.</summary>
        public static Vector3 PocoNaPraca(float raio) => new Vector3(1f, 0f, 1f).normalized * Mathf.Max(RaioDaRoda + 1.6f, raio - 1.4f);

        /// <summary>O tanque de lavar (o meio dele, no chão); quem lava fica a 0,7 m dele, do lado do meio da praça.</summary>
        public static Vector3 TanqueNaPraca(float raio) => new Vector3(-1f, 0f, 1f).normalized * Mathf.Max(RaioDaRoda + 1.6f, raio - 1.2f);

        /// <summary>O canto da reza (a cruz de madeira e as velas; quem reza fica a 0,8 m dela, do lado do meio), no chão.</summary>
        public static Vector3 CantoDaReza(float raio) => new Vector3(0f, 0f, -1f) * Mathf.Max(RaioDaRoda + 1.6f, raio - 0.9f);

        /// <summary>
        /// A praça (o meio na origem, onde fica a fogueira grande de verdade, posta no Depois): o chão de terra batida de raio
        /// <paramref name="raio"/>, a roda de 8 bancos (tábua, tora ou caixotes; <see cref="LugarNaRoda"/>), o poço com a
        /// cobertura e o balde, o tanque com a torneira e o canto da reza (a cruz e as velas). Colisão: os bancos, o poço, o
        /// tanque e a cruz. ≤ 600 triângulos.
        /// </summary>
        public static int Praca(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float raio = 7f, System.Random r = null)
        {
            int t0 = vis.Triangulos;
            r = FerramentasDoK2.Sorte(r);
            raio = Mathf.Max(raio, RaioDaRoda + 2.5f);
            FerramentasDoK2.Disco(vis, M, new Vector3(0f, 0.03f, 0f), raio, 16, Vector3.up, "Terra");
            // a roda de bancos
            for (int i = 0; i < BancosDaRoda; i++)
            {
                float th = (i + 0.5f) * 360f / BancosDaRoda, a = th * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * RaioDaRoda;
                var B = M * FerramentasDoK2.Em(p, th);   // (o -z do banco aponta para o meio)
                switch ((i + r.Next(3)) % 3)
                {
                    case 0:
                        FerramentasDoK2.Bloco(vis, B, new Vector3(0f, AssentoDaRoda - 0.03f, 0f), new Vector3(1.6f, 0.06f, 0.4f), "Madeira");
                        foreach (int s in new[] { -1, 1 })
                            FerramentasDoK2.Bloco(vis, B, new Vector3(s * 0.62f, (AssentoDaRoda - 0.06f) * 0.5f, 0f), new Vector3(0.08f, AssentoDaRoda - 0.06f, 0.34f), "MadeiraVelha");
                        break;
                    case 1:
                        // a tora deitada
                        vis.Cilindro(B * FerramentasDoK2.Em(new Vector3(-0.85f, 0.22f, 0f), 0f, 0f, -90f), 0.22f, 0.22f, 1.7f, 6, "Tronco");
                        break;
                    default:
                        foreach (int s in new[] { -1, 1 })
                            FerramentasDoK2.Bloco(vis, B, new Vector3(s * 0.42f, 0.22f, 0f), new Vector3(0.62f, 0.44f, 0.44f), s < 0 ? "MadeiraVelha" : "Papelao");
                        break;
                }
                FerramentasDoK2.Colide(col, B, new Vector3(0f, AssentoDaRoda * 0.5f, 0f), new Vector3(1.7f, AssentoDaRoda, 0.45f));
            }
            // o poço: a boca de concreto, a água escura, as duas varas, a travessa, a cobertura e o balde
            {
                var pc = PocoNaPraca(raio);
                var P = M * FerramentasDoK2.Em(pc);
                vis.Cilindro(P, 0.75f, 0.75f, 0.85f, 12, "Concreto", tampas: false);
                FerramentasDoK2.Disco(vis, P, new Vector3(0f, 0.8f, 0f), 0.68f, 12, Vector3.up, "Oleo");
                foreach (int s in new[] { -1, 1 })
                    FerramentasDoK2.Bloco(vis, P, new Vector3(s * 0.8f, 0.95f, 0f), new Vector3(0.1f, 1.9f, 0.1f), "MadeiraVelha");
                FerramentasDoK2.Haste(vis, P, new Vector3(-0.85f, 1.65f, 0f), new Vector3(0.85f, 1.65f, 0f), 0.05f, 6, "Madeira");
                foreach (int s in new[] { -1, 1 })
                    vis.Caixa(P * FerramentasDoK2.Em(new Vector3(0f, 2.05f, s * 0.32f), s * 28f, 0f, 0f), new Vector3(2f, 0.04f, 0.78f), "Ferrugem");
                vis.Cilindro(P * FerramentasDoK2.Em(new Vector3(0.95f, 0f, 0.55f)), 0.15f, 0.18f, 0.3f, 8, "Lixeira", tampas: false);
                FerramentasDoK2.Colide(col, P, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.9f, 1.6f));
            }
            // o tanque de lavar: a pia de concreto virada para o meio, a torneira e a bacia
            {
                var tq = TanqueNaPraca(raio);
                float g = Mathf.Atan2(tq.x, tq.z) * Mathf.Rad2Deg;   // (o -z do tanque para o meio da praça)
                var T = M * FerramentasDoK2.Em(tq, g);
                FerramentasDoK2.Bloco(vis, T, new Vector3(0f, 0.42f, 0f), new Vector3(1.2f, 0.84f, 0.6f), "ConcretoClaro");
                FerramentasDoK2.Quad(vis, T, new Vector3(-0.5f, 0.845f, -0.22f), new Vector3(0.5f, 0.845f, -0.22f), new Vector3(0.5f, 0.845f, 0.22f), new Vector3(-0.5f, 0.845f, 0.22f), Vector3.up, "Bunker");
                FerramentasDoK2.Haste(vis, T, new Vector3(0f, 0.84f, 0.28f), new Vector3(0f, 1.15f, 0.28f), 0.02f, 4, "Metal");
                FerramentasDoK2.Haste(vis, T, new Vector3(0f, 1.15f, 0.28f), new Vector3(0f, 1.12f, 0.12f), 0.018f, 4, "Metal");
                vis.Cilindro(T * FerramentasDoK2.Em(new Vector3(0.75f, 0f, -0.1f)), 0.22f, 0.26f, 0.16f, 8, "PlasticoAzul", tampas: false);
                FerramentasDoK2.Colide(col, T, new Vector3(0f, 0.42f, 0f), new Vector3(1.2f, 0.84f, 0.6f));
            }
            // o canto da reza: a cruz de madeira e as velas no chão
            {
                var cr = CantoDaReza(raio);
                float g = Mathf.Atan2(cr.x, cr.z) * Mathf.Rad2Deg;
                var C = M * FerramentasDoK2.Em(cr, g);
                FerramentasDoK2.Bloco(vis, C, new Vector3(0f, 0.8f, 0.2f), new Vector3(0.1f, 1.6f, 0.1f), "MadeiraVelha");
                FerramentasDoK2.Bloco(vis, C, new Vector3(0f, 1.2f, 0.2f), new Vector3(0.7f, 0.09f, 0.09f), "MadeiraVelha");
                for (int i = 0; i < 3; i++)
                    FerramentasDoK2.Bloco(vis, C, new Vector3(-0.2f + 0.2f * i, 0.06f, -0.05f), new Vector3(0.05f, 0.12f + 0.03f * i, 0.05f), "JanelaAcesa");
                FerramentasDoK2.Colide(col, C, new Vector3(0f, 0.8f, 0.2f), new Vector3(0.2f, 1.6f, 0.2f));
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a pilha de toras

        /// <summary>
        /// A pilha de toras (6 × 3 m: o comprimento no x). <paramref name="arrumada"/>: as toras em pirâmide (5, 4, 3, 2) entre
        /// 4 estacas, nos dois dormentes (a serraria funcionando); senão, espalhadas e tortas, umas por cima das outras (o
        /// abandono). As cores das toras (Tronco, TroncoEscuro; o corte em TroncoClaro). <paramref name="cepos"/>: os 2 cepos
        /// de rachar na frente (-z), onde os serradores batem (<see cref="LenhadorNaPilha"/>). Colisão: 2 caixas (arrumada) ou
        /// uma por tora. ≤ 1.400 triângulos.
        /// </summary>
        public static int PilhaDeToras(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, bool arrumada, int semente, bool cepos = false)
        {
            int t0 = vis.Triangulos;
            var r = new System.Random(semente);
            float hl = ComprimentoDaPilha * 0.5f - 0.2f;
            if (arrumada)
            {
                foreach (int s in new[] { -1, 1 })
                    FerramentasDoK2.Bloco(vis, M, new Vector3(s * 1.8f, 0.06f, 0f), new Vector3(0.2f, 0.12f, LarguraDaPilha + 0.3f), "MadeiraVelha");
                int[] fileiras = { 5, 4, 3, 2 };
                float raio = 0.29f, y = 0.12f + raio;
                for (int f = 0; f < fileiras.Length; f++)
                {
                    int n = fileiras[f];
                    for (int i = 0; i < n; i++)
                    {
                        float z = (i - (n - 1) * 0.5f) * (2f * raio + 0.01f);
                        float rr = raio * FerramentasDoK2.Entre(r, 0.88f, 1.02f), sai = FerramentasDoK2.Entre(r, -0.18f, 0.18f);
                        Tora(vis, M, new Vector3(sai, y + (rr - raio), z), 0f, 0f, 2f * hl, rr, r);
                    }
                    y += raio * 1.75f;
                }
                foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    FerramentasDoK2.Bloco(vis, M, new Vector3(sx * 2.4f, 0.95f, sz * (LarguraDaPilha * 0.5f + 0.08f)), new Vector3(0.12f, 1.9f, 0.12f), "TroncoEscuro");
                FerramentasDoK2.Colide(col, M, new Vector3(0f, 0.65f, 0f), new Vector3(ComprimentoDaPilha, 1.3f, LarguraDaPilha + 0.2f));
                FerramentasDoK2.Colide(col, M, new Vector3(0f, 1.6f, 0f), new Vector3(ComprimentoDaPilha, 0.9f, 1.8f));
            }
            else
            {
                for (int i = 0; i < 10; i++)
                {
                    float rr = FerramentasDoK2.Entre(r, 0.2f, 0.32f), comp = FerramentasDoK2.Entre(r, 3.2f, 5.4f);
                    float giro = FerramentasDoK2.Entre(r, -28f, 28f), x = FerramentasDoK2.Entre(r, -0.8f, 0.8f), z = FerramentasDoK2.Entre(r, -1.2f, 1.2f);
                    // as de cima deitam nas de baixo (um pouco inclinadas)
                    bool emCima = i >= 6;
                    float y = rr + (emCima ? FerramentasDoK2.Entre(r, 0.3f, 0.5f) : 0f), inclina = emCima ? FerramentasDoK2.Entre(r, -8f, 8f) : 0f;
                    Tora(vis, M, new Vector3(x, y, z), giro, inclina, comp, rr, r);
                    FerramentasDoK2.Colide(col, M, new Vector3(x, y, z), new Vector3(comp, 2f * rr, 2f * rr), giro);
                }
                // as lascas no chão
                for (int i = 0; i < 4; i++)
                    vis.Caixa(M * FerramentasDoK2.Em(new Vector3(FerramentasDoK2.Entre(r, -2.6f, 2.6f), 0.03f, FerramentasDoK2.Entre(r, -1.6f, 1.6f)), FerramentasDoK2.Entre(r, 0f, 180f)),
                              new Vector3(0.35f, 0.05f, 0.12f), "TroncoClaro");
            }
            if (cepos)
                foreach (var l in LenhadorNaPilha)
                {
                    var c = l + new Vector3(0f, 0f, 0.85f);
                    vis.Cilindro(M * FerramentasDoK2.Em(c), 0.34f, 0.32f, 0.5f, 8, "TroncoEscuro", tampas: false);
                    FerramentasDoK2.Disco(vis, M, c + Vector3.up * 0.5f, 0.32f, 8, Vector3.up, "TroncoClaro");
                    // a acha em cima do cepo
                    vis.Caixa(M * FerramentasDoK2.Em(c + new Vector3(0f, 0.62f, 0f), FerramentasDoK2.Entre(r, 0f, 90f)), new Vector3(0.18f, 0.24f, 0.16f), "Tronco");
                    FerramentasDoK2.Colide(col, M, c + Vector3.up * 0.25f, new Vector3(0.66f, 0.5f, 0.66f));
                }
            return vis.Triangulos - t0;
        }

        // uma tora deitada ao longo do x local (o meio em 'meio', o giro em y e a inclinação), com o corte claro nas pontas
        static void Tora(MalhaDeObra vis, Matrix4x4 M, Vector3 meio, float giro, float inclina, float comp, float raio, System.Random r)
        {
            const int lados = 8;
            var T = M * FerramentasDoK2.Em(meio, 0f, giro, inclina) * FerramentasDoK2.Em(new Vector3(-comp * 0.5f, 0f, 0f), 0f, 0f, -90f);
            vis.Cilindro(T, raio, raio * 0.96f, comp, lados, r.NextDouble() < 0.6 ? "Tronco" : "TroncoEscuro", tampas: false);
            FerramentasDoK2.Disco(vis, T, Vector3.zero, raio, lados, Vector3.down, "TroncoClaro");
            FerramentasDoK2.Disco(vis, T, new Vector3(0f, comp, 0f), raio * 0.96f, lados, Vector3.up, "TroncoClaro");
        }

        // ------------------------------------------------------------------ as placas

        /// <summary>
        /// Uma placa pendurada (sem postes): a tábua de <paramref name="largura"/> × <paramref name="altura"/> com o meio na
        /// origem e as letras na cara -z (os acentos saem; o texto encolhe para caber). As cores: o fundo e as letras.
        /// </summary>
        public static int PlacaPendurada(MalhaDeObra vis, Matrix4x4 M, string texto, float largura, float altura, string fundo = "MadeiraVelha", string letras = "PlacaBranca")
        {
            int t0 = vis.Triangulos;
            FerramentasDoK2.Bloco(vis, M, Vector3.zero, new Vector3(largura, altura, 0.05f), fundo);
            if (!string.IsNullOrEmpty(texto))
            {
                texto = FerramentasDoK2.SemAcento(texto);
                float h = Mathf.Min(altura * 0.55f, (largura - 0.25f) / Mathf.Max(0.1f, Letras.Largura(texto, 1f)));
                FerramentasDoK2.Letreiro(vis, M, texto, new Vector3(0f, -h * 0.5f, -0.026f), Vector3.right, Vector3.back, h, letras);
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// Uma placa em dois postes (a de beira de estrada: WOODCREEK SAWMILL, CROWLEY QUARRY - KEEP OUT): a tábua com a borda de
        /// baixo a <paramref name="baixo"/> m, a cara para -z. Colisão: os postes.
        /// </summary>
        public static int PlacaComPostes(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, string texto, float largura, float altura,
                                         float baixo = 1.2f, string fundo = "MadeiraVelha", string letras = "PlacaBranca")
        {
            int t0 = vis.Triangulos;
            float topo = baixo + altura;
            foreach (int s in new[] { -1, 1 })
            {
                var p = new Vector3(s * (largura * 0.5f - 0.2f), (topo + 0.1f) * 0.5f - 0.15f, 0.06f);
                FerramentasDoK2.Bloco(vis, M, p, new Vector3(0.12f, topo + 0.1f + 0.2f, 0.12f), "Madeira");
                FerramentasDoK2.Colide(col, M, p, new Vector3(0.14f, topo + 0.3f, 0.14f));
            }
            PlacaPendurada(vis, M * FerramentasDoK2.Em(new Vector3(0f, baixo + altura * 0.5f, 0f)), texto, largura, altura, fundo, letras);
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a vitrine

        /// <summary>
        /// Todas as peças do kit da cidadela nas medidas do projeto (12.1), para a vitrine (a ação 151 do F1) e para o teste das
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
            for (int v = 0; v < 4; v++)
            {
                var p = Nova("barracos", $"barraco (variante {v})", 1200, "5 × 4,5, paredes 2,6");
                Barraco(p.Malha, p.Colisao, I, new Vector2(4f + v * 0.6f, 4f + (v & 1) * 0.8f), 1, v, false, R(v));
            }
            {
                var p = Nova("barracos", "barraco com o 2º andar", 1200, "6 × 5, o 2º andar 2,4 em cima");
                Barraco(p.Malha, p.Colisao, I, new Vector2(6f, 5f), 2, 2, false, R(5));
                var l = Nova("barracos", "lojinha (MUNIÇÃO)", 1200, "5 × 4, a frente aberta, o balcão e a placa");
                Barraco(l.Malha, l.Colisao, I, new Vector2(5f, 4f), 1, 0, true, R(6), "MUNIÇÃO");
                var l2 = Nova("barracos", "lojinha com o 2º andar (REMÉDIOS)", 1200, "6 × 5");
                Barraco(l2.Malha, l2.Colisao, I, new Vector2(6f, 5f), 2, 3, true, R(7), "REMÉDIOS");
            }
            {
                var c = Nova("cerca", "cerca de chapa (12 m)", 40 * 12, "2,8 de altura, chapas de 1,2");
                CercaDeChapa(c.Malha, c.Colisao, I, new Vector3(-6f, 0f, 0f), new Vector3(6f, 0.3f, 0f), R(10));
                var g = Nova("cerca", "portão (aberto)", 900, "5 de vão, folhas 2,45 × 2,6");
                Portao(g.Malha, g.Colisao, I, R(11));
                var ps = Nova("cerca", "passarela (NORTH SHORE)", 900, "o piso a 3, 7,2 × 1,2");
                Passarela(ps.Malha, ps.Colisao, I, R(12), "NORTH SHORE");
                var pp = Nova("cerca", "portão + passarela", 900, "a peça do portão inteira");
                Portao(pp.Malha, pp.Colisao, I, R(11));
                Passarela(pp.Malha, pp.Colisao, I, R(12), "NORTH SHORE");
                var a = Nova("cerca", "andaime", 400, "2 × 2, o piso a 2,5");
                Andaime(a.Malha, a.Colisao, I, R(13));
            }
            {
                var b = Nova("coisas", "balcão (com o toldo)", 500, "2,4 × 0,8, o tampo a 1,03");
                Balcao(b.Malha, b.Colisao, I, R(20));
                var f = Nova("coisas", "barril com fogo", 160, "Ø 0,6 × 0,9");
                BarrilDeFogo(f.Malha, f.Colisao, I, R(21));
                var v = Nova("coisas", "varal de lâmpadas (8 m)", 120, "6 trechos, 6 lâmpadas");
                Varal(v.Malha, I, new Vector3(-4f, 2.6f, 0f), new Vector3(4f, 2.4f, 0f), R(22));
                var l = Nova("coisas", "lona (4 × 3)", 60, "atrás a 2,5, a frente a 2,1");
                Lona(l.Malha, l.Colisao, I, new Vector2(4f, 3f), R(23));
                var pr = Nova("coisas", "praça (raio 7)", 600, "a roda de 8 bancos (r 3,4), o poço, o tanque, a cruz");
                Praca(pr.Malha, pr.Colisao, I, 7f, R(24));
                var pa = Nova("coisas", "placa com postes (WOODCREEK SAWMILL)", 400, "4 × 0,9, a borda de baixo a 1,2");
                PlacaComPostes(pa.Malha, pa.Colisao, I, "WOODCREEK SAWMILL", 4f, 0.9f);
            }
            {
                var a = Nova("toras", "pilha de toras arrumada", 1400, "6 × 3, 4 fileiras");
                PilhaDeToras(a.Malha, a.Colisao, I, true, semente + 30);
                var e = Nova("toras", "pilha de toras espalhada", 1400, "6 × 3, 10 toras");
                PilhaDeToras(e.Malha, e.Colisao, I, false, semente + 31);
                var c = Nova("toras", "pilha arrumada com os cepos", 1400, "os 2 cepos dos serradores");
                PilhaDeToras(c.Malha, c.Colisao, I, true, semente + 32, true);
            }
            return lista;
        }
    }

    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o K2) As ferramentas do kit da cidadela e do kit da pedreira: os giros feitos à mão (as
    /// contas do Quaternion e do Matrix4x4.TRS são nativas da Unity e não rodam fora dela; estas são do C#, e o kit roda no
    /// teste do rascunho), as caixas, as hastes, as fitas, os discos, a colisão e as letras. Puras.
    /// </summary>
    internal static class FerramentasDoK2
    {
        internal static System.Random Sorte(System.Random r) => r ?? new System.Random(7);

        internal static float Entre(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        internal static string Uma(System.Random r, string[] cores) => cores[r.Next(cores.Length)];

        /// <summary>O giro em volta do y (graus; o mesmo sentido do Quaternion.Euler: o +z vai para o +x).</summary>
        internal static Matrix4x4 GiroY(float graus)
        {
            float a = graus * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            var m = Matrix4x4.identity;
            m.m00 = c; m.m02 = s; m.m20 = -s; m.m22 = c;
            return m;
        }

        internal static Matrix4x4 GiroX(float graus)
        {
            float a = graus * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            var m = Matrix4x4.identity;
            m.m11 = c; m.m12 = -s; m.m21 = s; m.m22 = c;
            return m;
        }

        internal static Matrix4x4 GiroZ(float graus)
        {
            float a = graus * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            var m = Matrix4x4.identity;
            m.m00 = c; m.m01 = -s; m.m10 = s; m.m11 = c;
            return m;
        }

        /// <summary>O giro de Euler na ordem da Unity (o z, depois o x, depois o y): o mesmo do Quaternion.Euler(x, y, z).</summary>
        internal static Matrix4x4 Giro(float x, float y, float z) => GiroY(y) * GiroX(x) * GiroZ(z);

        internal static Matrix4x4 Em(Vector3 p) => Matrix4x4.Translate(p);

        internal static Matrix4x4 Em(Vector3 p, float giroY) => Matrix4x4.Translate(p) * GiroY(giroY);

        internal static Matrix4x4 Em(Vector3 p, float x, float y, float z) => Matrix4x4.Translate(p) * Giro(x, y, z);

        /// <summary>A matriz com a origem em 'p' e o y local em 'eixo' (o x e o z quaisquer, perpendiculares).</summary>
        internal static Matrix4x4 ComOEixo(Vector3 p, Vector3 eixo)
        {
            var y = eixo.normalized;
            var refe = Mathf.Abs(y.y) < 0.95f ? Vector3.up : Vector3.right;
            var x = Vector3.Cross(y, refe).normalized;
            var z = Vector3.Cross(x, y);
            return new Matrix4x4(new Vector4(x.x, x.y, x.z, 0f), new Vector4(y.x, y.y, y.z, 0f), new Vector4(z.x, z.y, z.z, 0f), new Vector4(p.x, p.y, p.z, 1f));
        }

        /// <summary>O giro (graus, em volta do y) da matriz: para onde o +z dela aponta.</summary>
        internal static float GiroDe(Matrix4x4 M)
        {
            var f = M.MultiplyVector(Vector3.forward);
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        /// <summary>Uma caixa de colisão (o meio e o giro no quadro de M; sai no quadro de saída, como as do kit da fazenda).</summary>
        internal static void Colide(List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector3 meio, Vector3 tam, float giro = 0f)
        {
            if (col == null) return;
            float g = Mathf.Repeat(giro + GiroDe(M) + 180f, 360f) - 180f;
            col.Add((M.MultiplyPoint3x4(meio), tam, g));
        }

        internal static void Bloco(MalhaDeObra vis, Matrix4x4 M, Vector3 meio, Vector3 tam, Cor cor) => vis.Caixa(M * Em(meio), tam, cor);

        internal static void Quad(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 fora, Cor cor) =>
            vis.Face(new[] { M.MultiplyPoint3x4(a), M.MultiplyPoint3x4(b), M.MultiplyPoint3x4(c), M.MultiplyPoint3x4(d) }, M.MultiplyVector(fora), cor);

        /// <summary>Uma haste de 'a' até 'b' (um cilindro de 'lados' lados, sem as tampas).</summary>
        internal static void Haste(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, float raio, int lados, Cor cor)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-8f) return;
            vis.Cilindro(M * ComOEixo(a, d), raio, raio, d.magnitude, lados, cor, tampas: false);
        }

        /// <summary>Uma fita (um fio visto dos dois lados) de 'a' até 'b', com 'largura' na direção 'lado'.</summary>
        internal static void Fita(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, Vector3 lado, float largura, Cor cor)
        {
            var h = lado.normalized * (largura * 0.5f);
            var fora = Vector3.Cross(b - a, lado);
            if (fora.sqrMagnitude < 1e-10f) return;
            Quad(vis, M, a - h, b - h, b + h, a + h, fora, cor);
            Quad(vis, M, a - h, b - h, b + h, a + h, -fora, cor);
        }

        /// <summary>Um polígono regular plano (o disco), olhando para 'normal' (no quadro de M).</summary>
        internal static void Disco(MalhaDeObra vis, Matrix4x4 M, Vector3 centro, float raio, int lados, Vector3 normal, Cor cor)
        {
            var n = normal.normalized;
            var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            var w = Vector3.Cross(n, u);
            var p = new Vector3[lados];
            for (int i = 0; i < lados; i++)
            {
                float a = i * Mathf.PI * 2f / lados;
                p[i] = M.MultiplyPoint3x4(centro + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * raio);
            }
            vis.Face(p, M.MultiplyVector(n), cor);
        }

        /// <summary>Um losango (o octaedro: a lâmpada, a pedra pequena) de "raio" r.</summary>
        internal static void Losango(MalhaDeObra vis, Matrix4x4 M, Vector3 c, float r, Cor cor)
        {
            var v = new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            var tri = new Vector3[3];
            for (int i = 0; i < 4; i++)
            {
                var a = c + v[i] * r;
                var b = c + v[(i + 1) % 4] * r;
                foreach (float s in new[] { 1f, -1f })
                {
                    var p = c + Vector3.up * (s * r * 1.3f);
                    tri[0] = M.MultiplyPoint3x4(a); tri[1] = M.MultiplyPoint3x4(b); tri[2] = M.MultiplyPoint3x4(p);
                    vis.Face(tri, M.MultiplyVector((a + b + p) / 3f - c), cor);
                }
            }
        }

        /// <summary>As letras (a fonte das construções, <see cref="Letras"/>) no quadro de M: o pé do texto em 'meio'.</summary>
        internal static void Letreiro(MalhaDeObra vis, Matrix4x4 M, string texto, Vector3 meio, Vector3 direita, Vector3 fora, float h, Cor cor)
        {
            var dir = M.MultiplyVector(direita).normalized;
            var fo = M.MultiplyVector(fora).normalized;
            var cima = Vector3.Cross(fo, dir).normalized;   // (a cara para 'fora', a leitura para 'direita': o 'cima' sai do giro)
            if (Vector3.Dot(cima, M.MultiplyVector(Vector3.up)) < 0f) cima = -cima;
            RuasDaCidade.Letreiro(vis, texto, M.MultiplyPoint3x4(meio), dir, cima, fo, h, cor, 0.01f);
        }

        /// <summary>O texto sem os acentos (a fonte das construções não os tem: "MUNIÇÃO" vira "MUNICAO").</summary>
        internal static string SemAcento(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var b = new System.Text.StringBuilder(s.Length);
            foreach (char c in s)
            {
                switch (char.ToUpperInvariant(c))
                {
                    case 'Á': case 'À': case 'Â': case 'Ã': case 'Ä': b.Append('A'); break;
                    case 'É': case 'È': case 'Ê': case 'Ë': b.Append('E'); break;
                    case 'Í': case 'Ì': case 'Î': case 'Ï': b.Append('I'); break;
                    case 'Ó': case 'Ò': case 'Ô': case 'Õ': case 'Ö': b.Append('O'); break;
                    case 'Ú': case 'Ù': case 'Û': case 'Ü': b.Append('U'); break;
                    case 'Ç': b.Append('C'); break;
                    default: b.Append(c); break;
                }
            }
            return b.ToString();
        }
    }
}
