using System.Collections.Generic;
using UnityEngine;
using static ZombieCityCleaner.Mundo.FerramentasDoK3;

namespace ZombieCityCleaner.Mundo
{
    // (11/12/2026, a Parte C, lote 3: o módulo K3) O kit da cidade do clã no fundo da pedreira: a rua de cascalho, as escadas de
    // andaime entre os degraus da cava, o varal, o poste do clã com a lamparina e a placa da entrada. No estilo do kit do forte
    // (as mesmas FerramentasDoK3): funções puras, que só mexem na malha e na lista que recebem, rodam fora da Unity e devolvem
    // os triângulos que puseram. As casas são as do jogo (as PlantasDeCasa), não deste kit.

    /// <summary>
    /// O kit da cidade do clã (o projeto do lote 3, seção 6.2). A mesma assinatura do <see cref="KitDoForte"/>: a malha, as
    /// caixas (pode ser null), a matriz da peça (só posição e giro), o chão em y = 0, a frente em -z.
    /// </summary>
    public static class KitDaCidadeDoCla
    {
        /// <summary>A escada: a subida e o piso de cada degrau, a largura do patamar e a altura entre os patamares (m).</summary>
        public const float DegrauDaEscada = 0.25f, PisoDaEscada = 0.35f, PatamarDaEscada = 1.2f, AlturaEntrePatamares = 4f;

        /// <summary>O comprimento (em z) que a <see cref="Escada"/> ocupa para vencer 'altura' m (com os patamares do meio).</summary>
        public static float ComprimentoDaEscada(float altura)
        {
            int n = DegrausPara(altura), p = PatamaresPara(n);
            return (n - p) * PisoDaEscada + p * PatamarDaEscada;   // (o patamar é o piso do degrau dele, mais comprido)
        }

        /// <summary>Os degraus para vencer 'altura' m (a subida de cada um fica ≤ 0,25 m).</summary>
        public static int DegrausPara(float altura) => Mathf.Max(1, Mathf.CeilToInt(altura / DegrauDaEscada - 1e-3f));

        // um patamar a cada 16 degraus (4 m), nunca no topo
        static int PatamaresPara(int degraus) => Mathf.Max(0, (degraus - 1) / Mathf.RoundToInt(AlturaEntrePatamares / DegrauDaEscada));

        /// <summary>
        /// A rua de cascalho: 'comprimento' (z) × 'largura' (x) de pedrisco, com as 2 trilhas de pneu, as poças, as pedras soltas
        /// na beira e o capim nas margens. Sem colisão (o chão é o do terreno). Teto: 300.
        /// </summary>
        public static int RuaDeCascalho(MalhaDeObra vis, Matrix4x4 M, float comprimento, float largura, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hz = comprimento * 0.5f, hx = largura * 0.5f;
            const float y = 0.03f;
            int pedacos = Mathf.Clamp(Mathf.CeilToInt(comprimento / 12f), 1, 12);
            for (int k = 0; k < pedacos; k++)
            {
                float z0 = -hz + comprimento * k / pedacos, z1 = -hz + comprimento * (k + 1) / pedacos;
                float s0 = Entre(r, -0.25f, 0.25f), s1 = Entre(r, -0.25f, 0.25f);
                Quad(vis, M, V(-hx + s0, y, z0), V(hx + s0, y, z0), V(hx + s1, y, z1), V(-hx + s1, y, z1), Vector3.up, k % 3 == 1 ? "PedraEscura" : "Pedra");
                // as trilhas dos pneus
                foreach (float x in new[] { -0.9f, 0.9f })
                    Quad(vis, M, V(x - 0.25f, y + 0.005f, z0), V(x + 0.25f, y + 0.005f, z0), V(x + 0.25f, y + 0.005f, z1), V(x - 0.25f, y + 0.005f, z1), Vector3.up, "Terra");
            }
            // as poças
            int pocas = Mathf.Clamp(Mathf.RoundToInt(comprimento / 15f), 1, 8);
            for (int k = 0; k < pocas; k++)
            {
                var c = V(Entre(r, -hx * 0.6f, hx * 0.6f), y + 0.01f, Entre(r, -hz + 1f, hz - 1f));
                float a = Entre(r, 0.5f, 1.2f), b = Entre(r, 0.4f, 0.9f);
                Quad(vis, M, c + V(-a, 0f, -b * 0.6f), c + V(a * 0.7f, 0f, -b), c + V(a, 0f, b * 0.5f), c + V(-a * 0.6f, 0f, b), Vector3.up, "Oleo");
            }
            // as pedras soltas na beira (24 tri cada caixa: no máx. 6) e o capim
            int pedras = Mathf.Clamp(Mathf.RoundToInt(comprimento / 10f), 2, 6);
            for (int k = 0; k < pedras; k++)
            {
                float lado = r.Next(2) == 0 ? -1f : 1f;
                BlocoG(vis, M, V(lado * (hx + Entre(r, 0.1f, 0.5f)), 0.1f, Entre(r, -hz, hz)), Entre(r, -15f, 15f), Entre(r, 0f, 90f), Entre(r, -15f, 15f),
                       V(Entre(r, 0.3f, 0.6f), Entre(r, 0.2f, 0.35f), Entre(r, 0.3f, 0.5f)), "Pedra");
            }
            int tufos = Mathf.Clamp(Mathf.RoundToInt(comprimento / 4f), 2, 20);
            for (int k = 0; k < tufos; k++)
            {
                float lado = k % 2 == 0 ? -1f : 1f;
                var c = V(lado * (hx + Entre(r, 0.05f, 0.4f)), 0f, Entre(r, -hz, hz));
                TriD(vis, M, c + V(-0.2f, 0f, 0f), c + V(0.2f, 0f, 0f), c + V(Entre(r, -0.1f, 0.1f), Entre(r, 0.25f, 0.45f), 0f), Vector3.back, "CapimSeco");
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A escada de andaime: sobe 'altura' m para +z a partir de z = 0 (o pé no chão em y = 0, o topo em y = altura), com
        /// 'largura' m em x. Os degraus de tábua velha (subida 0,25 m, piso 0,35 m) sobre as longarinas de metal, os montantes,
        /// o corrimão dos dois lados e um patamar de 1,2 m a cada 4 m de subida. Colisão: uma caixa por degrau (e por patamar),
        /// do chão (y = 0) até o piso dele: maciço, sem vão por baixo; as caixas também vão em 'caixas' (no quadro da escada).
        /// Teto: 60 por degrau.
        /// </summary>
        public static int Escada(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float altura, float largura,
                                 out List<(Vector3 meio, Vector3 tam, float giro)> caixas, System.Random r = null, float patamarNoTopo = 0f)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            caixas = new List<(Vector3 meio, Vector3 tam, float giro)>();
            int n = DegrausPara(altura);
            float sobe = altura / n;
            int porLance = Mathf.RoundToInt(AlturaEntrePatamares / DegrauDaEscada);
            float hx = largura * 0.5f;
            float z = 0f;
            var bordas = new List<Vector3>();   // a ponta da frente de cada piso (para as longarinas e o corrimão)
            bordas.Add(V(0f, 0f, 0f));
            for (int k = 1; k <= n; k++)
            {
                float y = k * sobe;
                bool patamar = k < n && k % porLance == 0;
                float piso = patamar ? PatamarDaEscada : PisoDaEscada;
                // a tábua do degrau (com um pouco de torto) e o espelho aberto
                var meioTabua = V(Entre(r, -0.02f, 0.02f), y - 0.03f, z + piso * 0.5f);
                BlocoG(vis, M, meioTabua, 0f, Entre(r, -1.2f, 1.2f), 0f, V(largura - 0.1f, 0.06f, piso - 0.02f), r.Next(5) == 0 ? "Madeira" : "MadeiraVelha");
                // a caixa maciça: do chão até o piso
                var meio = V(0f, y * 0.5f, z + piso * 0.5f);
                var tam = V(largura, y, piso);
                caixas.Add((meio, tam, 0f));
                Colide(col, M, meio, tam);
                if (patamar)
                {
                    // os pés do patamar
                    foreach (int s in new[] { -1, 1 })
                        Viga(vis, M, V(s * (hx - 0.05f), 0f, z + piso * 0.5f), V(s * (hx - 0.05f), y - 0.06f, z + piso * 0.5f), 0.06f, 0.06f, "Metal");
                }
                z += piso;
                bordas.Add(V(0f, y, z));
            }
            // as longarinas (sob os degraus, dos dois lados), em lances retos entre os patamares
            int ini = 0;
            for (int k = 1; k < bordas.Count; k++)
            {
                bool fim = k == bordas.Count - 1 || (k < n && k % porLance == 0);
                if (!fim) continue;
                var a = bordas[ini]; var b = bordas[k];
                foreach (int s in new[] { -1, 1 })
                {
                    Viga(vis, M, V(s * (hx - 0.03f), a.y - 0.12f, a.z), V(s * (hx - 0.03f), b.y - 0.12f, b.z), 0.06f, 0.14f, "Metal");
                    // o corrimão: os montantes (no começo e no fim do lance) e o tubo de cima
                    Viga(vis, M, V(s * hx, a.y, a.z + 0.1f), V(s * hx, a.y + 1.0f, a.z + 0.1f), 0.05f, 0.05f, "Metal");
                    Viga(vis, M, V(s * hx, b.y - 0.06f, b.z - 0.1f), V(s * hx, b.y + 1.0f, b.z - 0.1f), 0.05f, 0.05f, "Metal");
                    Viga(vis, M, V(s * hx, a.y + 1.0f, a.z + 0.1f), V(s * hx, b.y + 1.0f, b.z - 0.1f), 0.05f, 0.05f, "Ferrugem");
                }
                ini = k;
            }
            // os montantes do meio (o andaime de baixo), um a cada 4 degraus
            for (int k = 4; k < n; k += 4)
            {
                var bk = bordas[k];
                foreach (int s in new[] { -1, 1 })
                    Viga(vis, M, V(s * (hx - 0.05f), 0f, bk.z), V(s * (hx - 0.05f), bk.y - 0.15f, bk.z), 0.05f, 0.05f, "Metal");
            }
            // (16/12/2026, o conserto do Play, TD1-1) o patamar depois do último degrau, na altura do topo: a malha de colisão do
            // chão liga os dois lados de um degrau do terreno com uma rampa de uma célula, e quem subia caía nela (a vala no topo)
            if (patamarNoTopo > 0f)
            {
                var meioP = V(0f, altura * 0.5f, z + patamarNoTopo * 0.5f);
                var tamP = V(largura, altura, patamarNoTopo);
                caixas.Add((meioP, tamP, 0f));
                Colide(col, M, meioP, tamP);
                BlocoG(vis, M, V(0f, altura - 0.03f, z + patamarNoTopo * 0.5f), 0f, Entre(r, -1f, 1f), 0f, V(largura - 0.1f, 0.06f, patamarNoTopo - 0.02f), "MadeiraVelha");
                foreach (int s in new[] { -1, 1 })
                {
                    Viga(vis, M, V(s * (hx - 0.05f), 0f, z + patamarNoTopo - 0.1f), V(s * (hx - 0.05f), altura - 0.06f, z + patamarNoTopo - 0.1f), 0.06f, 0.06f, "Metal");
                    Viga(vis, M, V(s * (hx - 0.05f), altura - 0.14f, z), V(s * (hx - 0.05f), altura - 0.14f, z + patamarNoTopo), 0.06f, 0.14f, "Metal");
                }
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O varal entre 2 postes de madeira (6 m em x), com a corda caída e 5 a 7 panos pendurados (roupa, lençol, couro).
        /// Colisão: os postes. Teto: 120.
        /// </summary>
        public static int Varal(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            const float hx = 3f, alto = 2.1f;
            foreach (int s in new[] { -1, 1 })
            {
                BlocoG(vis, M, V(s * hx, alto * 0.5f, 0f), 0f, Entre(r, 0f, 40f), s * Entre(r, 1f, 4f), V(0.1f, alto, 0.1f), "MadeiraVelha");
                Colide(col, M, V(s * hx, alto * 0.5f, 0f), V(0.12f, alto, 0.12f));
            }
            float caido = Entre(r, 0.15f, 0.3f);
            Fita(vis, M, V(-hx, alto - 0.05f, 0f), V(0f, alto - 0.05f - caido, 0f), Vector3.back, 0.02f, "Papelao");
            Fita(vis, M, V(0f, alto - 0.05f - caido, 0f), V(hx, alto - 0.05f, 0f), Vector3.back, 0.02f, "Papelao");
            string[] cores = { "PlacaBranca", "CarroAzul", "CarroVinho", "SacoVerde", "Papelao", "PlacaAmarela", "CarroBege" };
            int panos = 5 + r.Next(3);
            for (int k = 0; k < panos; k++)
            {
                float x = -hx + 0.5f + k * (2f * hx - 1f) / panos + Entre(r, -0.1f, 0.1f);
                float yc = alto - 0.05f - caido * (1f - Mathf.Abs(x) / hx);
                float w = Entre(r, 0.35f, 0.7f), h = Entre(r, 0.45f, 0.9f);
                float zz = Entre(r, -0.04f, 0.04f);
                QuadD(vis, M, V(x - w * 0.5f, yc - h, zz), V(x + w * 0.5f, yc - h + Entre(r, -0.05f, 0.05f), zz), V(x + w * 0.5f, yc, 0f), V(x - w * 0.5f, yc, 0f), Vector3.back, Uma(r, cores));
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O poste do clã: o tronco de 3,2 m com a trava, o braço, o gancho com a lamparina pendurada e a marca do clã (o "X"
        /// vermelho) pintada. Colisão: o tronco. Teto: 60 (sem a lamparina; com ela, mais 40).
        /// </summary>
        public static int PosteDoCla(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null, bool comLamparina = true)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            const float alto = 3.2f;
            BlocoG(vis, M, V(0f, alto * 0.5f, 0f), 0f, Entre(r, 0f, 90f), 0f, V(0.16f, alto, 0.16f), "MadeiraVelha");
            Bloco(vis, M, V(0f, alto - 0.15f, -0.4f), V(0.08f, 0.08f, 0.9f), "MadeiraVelha");
            Viga(vis, M, V(0f, alto - 0.55f, -0.05f), V(0f, alto - 0.15f, -0.45f), 0.05f, 0.05f, "MadeiraVelha");
            // a marca do clã: o X vermelho
            Fita(vis, M, V(-0.1f, 1.4f, -0.085f), V(0.1f, 1.8f, -0.085f), V(1f, 0f, 0f), 0.05f, "PlacaVermelha");
            Fita(vis, M, V(0.1f, 1.4f, -0.085f), V(-0.1f, 1.8f, -0.085f), V(1f, 0f, 0f), 0.05f, "PlacaVermelha");
            Colide(col, M, V(0f, alto * 0.5f, 0f), V(0.2f, alto, 0.2f));
            if (comLamparina)
            {
                Viga(vis, M, V(0f, alto - 0.19f, -0.8f), V(0f, alto - 0.45f, -0.8f), 0.015f, 0.015f, "Metal");
                Lamparina(vis, M * Em(V(0f, alto - 0.75f, -0.8f)), r);
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A lamparina (0,3 m de alto, a base na origem): a base e o chapéu de metal, o vidro aceso (JanelaAcesa: a luz do clã à
        /// noite) e a alça. Sem colisão. Teto: 40.
        /// </summary>
        public static int Lamparina(MalhaDeObra vis, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            Bloco(vis, M, V(0f, 0.025f, 0f), V(0.16f, 0.05f, 0.16f), "Ferrugem");
            Bloco(vis, M, V(0f, 0.14f, 0f), V(0.12f, 0.18f, 0.12f), "JanelaAcesa");
            Bloco(vis, M, V(0f, 0.255f, 0f), V(0.17f, 0.05f, 0.17f), "Ferrugem");
            Fita(vis, M, V(-0.05f, 0.28f, 0f), V(0.05f, 0.28f, 0f), Vector3.up, 0.02f, "Metal");
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A placa da entrada: a tábua de 3 × 1,2 m em 2 troncos, "CROWLEY QUARRY" / "PRIVATE PROPERTY" em 2 linhas e o desenho
        /// do clã em vermelho (o círculo cortado pelo X), de frente para -z; uma caveira de bicho pendurada. Colisão: os troncos.
        /// Teto: 650 (o projeto pedia 300, mas as 29 letras pedidas custam ~500 triângulos na fonte das construções; o resto da
        /// placa fica em ~100).
        /// </summary>
        public static int PlacaDaCidade(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            const float w = 3f, h = 1.2f, yc = 2.0f;
            foreach (int s in new[] { -1, 1 })
            {
                BlocoG(vis, M, V(s * (w * 0.5f - 0.1f), 1.4f, 0.08f), 0f, Entre(r, 0f, 90f), s * Entre(r, 0f, 2f), V(0.18f, 2.8f, 0.18f), "MadeiraVelha");
                Colide(col, M, V(s * (w * 0.5f - 0.1f), 1.4f, 0.08f), V(0.2f, 2.8f, 0.2f));
            }
            // a tábua em 3 réguas, um pouco tortas
            for (int k = 0; k < 3; k++)
            {
                float y = yc - h * 0.5f + h / 3f * (k + 0.5f);
                BlocoG(vis, M, V(0f, y, 0f), 0f, 0f, Entre(r, -1.2f, 1.2f), V(w, h / 3f - 0.02f, 0.05f), k == 1 ? "Madeira" : "MadeiraVelha");
            }
            // o texto cabe nos 2,2 m à direita do desenho
            float h1 = Mathf.Min(0.27f, 2.2f / Mathf.Max(1f, Letras.Largura("CROWLEY QUARRY", 1f)));
            float h2 = Mathf.Min(0.15f, 2.2f / Mathf.Max(1f, Letras.Largura("PRIVATE PROPERTY", 1f)));
            Letreiro(vis, M, "CROWLEY QUARRY", V(0.35f, yc + 0.1f, -0.026f), Vector3.right, Vector3.back, h1, "PlacaBranca");
            Letreiro(vis, M, "PRIVATE PROPERTY", V(0.35f, yc - 0.32f, -0.026f), Vector3.right, Vector3.back, h2, "PlacaVermelha");
            // o desenho do clã à esquerda: o círculo (8 lados, em fita) cortado pelo X
            var c = V(-w * 0.5f + 0.35f, yc, -0.03f);
            const int lados = 8;
            for (int i = 0; i < lados; i++)
            {
                float a0 = i * Mathf.PI * 2f / lados, a1 = (i + 1) * Mathf.PI * 2f / lados;
                var p0 = c + V(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 0.24f;
                var p1 = c + V(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 0.24f;
                Quad(vis, M, p0, p1, c + (p1 - c) * 0.78f, c + (p0 - c) * 0.78f, Vector3.back, "PlacaVermelha");
            }
            Quad(vis, M, c + V(-0.22f, -0.26f, -0.001f), c + V(-0.16f, -0.26f, -0.001f), c + V(0.22f, 0.26f, -0.001f), c + V(0.16f, 0.26f, -0.001f), Vector3.back, "PlacaVermelha");
            Quad(vis, M, c + V(0.16f, -0.26f, -0.001f), c + V(0.22f, -0.26f, -0.001f), c + V(-0.16f, 0.26f, -0.001f), c + V(-0.22f, 0.26f, -0.001f), Vector3.back, "PlacaVermelha");
            // a caveira de bicho pendurada no tronco direito
            Fita(vis, M, V(w * 0.5f - 0.1f, 2.75f, -0.1f), V(w * 0.5f - 0.1f, 2.55f, -0.12f), Vector3.right, 0.015f, "Papelao");
            BlocoG(vis, M, V(w * 0.5f - 0.1f, 2.45f, -0.14f), 10f, 0f, 0f, V(0.16f, 0.2f, 0.12f), "PlacaBranca");
            Quad(vis, M, V(w * 0.5f - 0.15f, 2.47f, -0.215f), V(w * 0.5f - 0.11f, 2.47f, -0.215f), V(w * 0.5f - 0.11f, 2.51f, -0.215f), V(w * 0.5f - 0.15f, 2.51f, -0.215f), Vector3.back, "Pneu");
            Quad(vis, M, V(w * 0.5f - 0.09f, 2.47f, -0.215f), V(w * 0.5f - 0.05f, 2.47f, -0.215f), V(w * 0.5f - 0.05f, 2.51f, -0.215f), V(w * 0.5f - 0.09f, 2.51f, -0.215f), Vector3.back, "Pneu");
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// Todas as peças do kit da cidade do clã montadas nas medidas do projeto (a 6.2), para a vitrine e o teste. Puro.
        /// </summary>
        public static List<PecaDoKit> Catalogo(int semente = 13)
        {
            var lista = new List<PecaDoKit>();
            var I = Matrix4x4.identity;
            PecaDoKit Nova(string fila, string nome, int teto, string medida)
            {
                var p = new PecaDoKit { Fila = fila, Nome = nome, Teto = teto, Medida = medida, Malha = new MalhaDeObra(4096) };
                lista.Add(p);
                return p;
            }
            System.Random R(int k) => new System.Random(semente * 7919 + k);

            var rua = Nova("cidade", "rua de cascalho (60 × 6)", 300, "a rua da cidade, v de -6 a 0");
            RuaDeCascalho(rua.Malha, I, 60f, 6f, R(1));
            foreach (var (alt, larg) in new[] { (4f, 2.5f), (4f, 2f), (8f, 2.5f) })
            {
                int n = DegrausPara(alt);
                var e = Nova("cidade", $"escada ({alt:0} m × {larg:0.0} m)", 60 * n, $"{n} degraus, {ComprimentoDaEscada(alt):0.00} m em z");
                Escada(e.Malha, e.Colisao, I, alt, larg, out _, R(2));
            }
            var va = Nova("cidade", "varal", 120, "6 m entre os postes");
            Varal(va.Malha, va.Colisao, I, R(3));
            var po = Nova("cidade", "poste do clã (sem a lamparina)", 60, "3,2 m");
            PosteDoCla(po.Malha, po.Colisao, I, R(4), false);
            var pl = Nova("cidade", "poste do clã (com a lamparina)", 100, "3,2 m");
            PosteDoCla(pl.Malha, pl.Colisao, I, R(4), true);
            var la = Nova("cidade", "lamparina", 40, "0,3 m");
            Lamparina(la.Malha, I, R(5));
            var pc = Nova("cidade", "placa da cidade (CROWLEY QUARRY)", 650, "3 × 1,2 m (o projeto: teto 300)");
            PlacaDaCidade(pc.Malha, pc.Colisao, I, R(6));
            return lista;
        }
    }
}
