using System.Collections.Generic;
using UnityEngine;
using static ZombieCityCleaner.Mundo.FerramentasDoK3;

namespace ZombieCityCleaner.Mundo
{
    // (12/12/2026, a Parte C, lote 3, onda 2: o módulo K3b) O kit da arena no fosso da pedreira e da feira da cidade do clã: a
    // arquibancada de andaime, o camarote com o alto-falante, o holofote de 4 lâmpadas, a jaula coberta com a grade que sobe, a
    // estaca com a corrente e a lona, o mirante de 6 m com a escada de degraus, a luneta e a banca da feira. No estilo do kit do
    // forte e do kit da cidade do clã (as mesmas FerramentasDoK3): funções puras, que só mexem na malha e nas listas que recebem,
    // rodam fora da Unity (no Fazer do montador, numa Task) e devolvem os triângulos que puseram. As luzes, os sons, a grade que
    // corre e a corrente que acompanha o chefe são do F12 (aqui só os pontos e as malhas).

    /// <summary>Os lados abertos de uma <see cref="KitDaArena.Jaula"/> (sem as barras e sem a caixa daquele lado).</summary>
    [System.Flags]
    public enum LadosDaJaula : byte { Nenhum = 0, Esquerdo = 1, Direito = 2, Fundo = 4 }

    /// <summary>
    /// O kit da arena (o projeto do lote 3, seção 11.1) e a banca da feira (a seção 13). A assinatura do <see cref="KitDoForte"/>:
    /// <c>X(vis, col, M, ..., r)</c>, com a malha, as caixas de colisão (pode ser null; no quadro de saída de M, o giro em graus
    /// em volta do y já somado ao de M), a matriz da peça (só posição e giro) e o sorteio. Cada função devolve os triângulos que
    /// pôs. No quadro de cada peça: o chão em y = 0, a frente em -z (para o fosso, para o freguês). Os "out caixas" são as mesmas
    /// caixas de colisão, mas no quadro da peça (antes do M): para a NavMeshDoMundo.SemPassagem e para os testes.
    /// </summary>
    public static class KitDaArena
    {
        // ------------------------------------------------------------------ as medidas que os outros módulos leem

        /// <summary>A arquibancada: a subida e o fundo de cada degrau (m) e quantos degraus (a subida fica abaixo do stepOffset 0,35).</summary>
        public const float DegrauDaArquibancada = 0.33f, FundoDoDegrauDaArquibancada = 0.75f;
        public const int DegrausDaArquibancada = 3;
        /// <summary>O fundo inteiro da arquibancada (em z, da frente em z = 0 até as costas).</summary>
        public const float FundoDaArquibancada = DegrausDaArquibancada * FundoDoDegrauDaArquibancada;

        /// <summary>O camarote: a largura (x), o fundo (z), o piso e o beiral do teto (m).</summary>
        public const float LarguraDoCamarote = 4f, FundoDoCamarote = 3f, PisoDoCamarote = 1.5f, TetoDoCamarote = 4f;
        /// <summary>Onde fica o locutor (no piso do camarote, atrás do guarda-corpo da frente) e as cornetas do alto-falante (o som).</summary>
        public static readonly Vector3 PostoDoCamarote = new Vector3(0f, PisoDoCamarote, -0.7f);
        public static readonly Vector3 CornetasDoCamarote = new Vector3(1.85f, 0f, 1.35f) + KitDaPedreira.CornetasDoAltoFalante;
        /// <summary>O pé da escadinha de trás do camarote (de onde se sobe).</summary>
        public static Vector3 PeDaEscadaDoCamarote => new Vector3(0f, 0f, FundoDoCamarote * 0.5f + KitDaCidadeDoCla.ComprimentoDaEscada(PisoDoCamarote));

        /// <summary>O holofote: a altura do poste, o meio das 4 lâmpadas (para a Light spot do F12) e a inclinação delas (graus, para baixo).</summary>
        public const float AlturaDoHolofote = 7f, InclinacaoDoHolofote = -30f;
        public static readonly Vector3 LuzDoHolofoteDaArena = new Vector3(0f, 7.25f, -0.45f);

        /// <summary>A jaula: largura (x) × altura (y) × fundo (z); a grade da frente sobe (guilhotina) por <see cref="AberturaDaGrade"/>.</summary>
        public static readonly Vector3 TamanhoDaJaula = new Vector3(4f, 3f, 3f);
        public static readonly Vector3 AberturaDaGrade = new Vector3(0f, 2.75f, 0f);
        /// <summary>A linha da grade da frente (o z dela) e a altura das guias (até onde a grade aberta chega).</summary>
        public const float FrenteDaGrade = -1.58f, GuiasDaGrade = 5.9f;

        /// <summary>A lona sobre a estaca: o lado (6 × 6 m) e a altura (o chefe Alongado passa embaixo).</summary>
        public const float LadoDaLona = 6f, AlturaDaLona = 4f;
        /// <summary>A argola da estaca (onde a corrente do chefe se prende), no quadro da estaca.</summary>
        public static readonly Vector3 ArgolaDaEstaca = new Vector3(0f, 1.12f, -0.3f);
        /// <summary>A corrente: o comprimento de um elo e o passo entre os elos (m).</summary>
        public const float EloDaCorrente = 0.3f, PassoDaCorrente = 0.22f;

        /// <summary>O mirante: o piso (m acima do chão), o lado da plataforma e a largura da escada (que sobe pelas costas, +z).</summary>
        public const float PisoDoMirante = 6f, LadoDoMirante = 3.6f, LarguraDaEscadaDoMirante = 1.2f;
        /// <summary>O pé da escada do mirante (de onde se sobe) e o pé da luneta (no piso, perto da frente), no quadro do mirante.</summary>
        public static Vector3 PeDaEscadaDoMirante => new Vector3(0f, 0f, LadoDoMirante * 0.5f + KitDaCidadeDoCla.ComprimentoDaEscada(PisoDoMirante));
        public static readonly Vector3 LunetaNoMirante = new Vector3(0f, PisoDoMirante, -1.25f);

        /// <summary>A luneta: o olho (atrás da ocular, no quadro da luneta) e a inclinação padrão do tubo (graus; negativo: para baixo).</summary>
        public static readonly Vector3 OlhoDaLuneta = new Vector3(0f, 1.48f, 0.62f);
        public const float InclinacaoDaLuneta = -10f;

        /// <summary>A banca: largura (x) × fundo (z); o comerciante fica atrás do balcão, o freguês na frente (-z).</summary>
        public const float LarguraDaBanca = 2.4f, FundoDaBanca = 1.6f;
        public static readonly Vector3 AtrasDoBalcao = new Vector3(0f, 0f, 0.25f), NaFrenteDoBalcao = new Vector3(0f, 0f, -1.45f);

        static readonly string[] CoresDasLonas = { "SacoVerde", "PlasticoAzul", "CarroVinho", "PlasticoCinza", "Papelao" };

        // ------------------------------------------------------------------ a arquibancada

        /// <summary>
        /// A arquibancada: 'comprimento' m em x (o meio na origem), 3 degraus de tábua sobre o andaime, a frente em z = 0 (para o
        /// fosso, -z) e as costas em z = <see cref="FundoDaArquibancada"/>, com o guarda-corpo atrás do degrau de cima. Colisão:
        /// uma caixa maciça por degrau (do chão até o assento dele: a subida de 0,33 m o jogador e o NavMesh sobem) e o
        /// guarda-corpo. 'caixas': as mesmas, no quadro da peça. Teto: 2.000 por 20 m.
        /// </summary>
        public static int Arquibancada(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float comprimento,
                                       out List<(Vector3 meio, Vector3 tam, float giro)> caixas, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var loc = new List<(Vector3 meio, Vector3 tam, float giro)>();
            comprimento = Mathf.Max(2f, comprimento);
            float hx = comprimento * 0.5f, d = FundoDoDegrauDaArquibancada, h = DegrauDaArquibancada;
            int trechos = Mathf.Max(1, Mathf.CeilToInt(comprimento / 4f));
            float passo = comprimento / trechos;
            for (int k = 1; k <= DegrausDaArquibancada; k++)
            {
                float y = k * h, z0 = (k - 1) * d, z1 = k * d;
                loc.Add((V(0f, y * 0.5f, (z0 + z1) * 0.5f), V(comprimento, y, d), 0f));
                for (int t = 0; t < trechos; t++)
                {
                    float x0 = -hx + t * passo, x1 = x0 + passo, xm = (x0 + x1) * 0.5f;
                    // o assento: 2 tábuas (uma mais nova, de vez em quando) e o espelho da frente
                    BlocoG(vis, M, V(xm + Entre(r, -0.02f, 0.02f), y - 0.03f, z0 + d * 0.27f), 0f, Entre(r, -0.5f, 0.5f), 0f, V(passo - 0.04f, 0.05f, d * 0.5f - 0.03f), r.Next(6) == 0 ? "Madeira" : "MadeiraVelha");
                    BlocoG(vis, M, V(xm + Entre(r, -0.02f, 0.02f), y - 0.03f, z0 + d * 0.76f), 0f, Entre(r, -0.5f, 0.5f), 0f, V(passo - 0.04f, 0.05f, d * 0.46f - 0.03f), "MadeiraVelha");
                    Quad(vis, M, V(x0, y - h, z0), V(x1, y - h, z0), V(x1, y - 0.06f, z0), V(x0, y - 0.06f, z0), Vector3.back, k == 1 ? "Madeira" : "MadeiraVelha");
                }
            }
            // as costas fechadas (de lona velha) e as pontas do andaime à vista
            for (int t = 0; t < trechos; t++)
            {
                float x0 = -hx + t * passo, x1 = x0 + passo;
                Quad(vis, M, V(x1, 0f, FundoDaArquibancada), V(x0, 0f, FundoDaArquibancada), V(x0, DegrausDaArquibancada * h - 0.06f, FundoDaArquibancada), V(x1, DegrausDaArquibancada * h - 0.06f, FundoDaArquibancada), Vector3.forward, t % 2 == 0 ? "SacoVerde" : "PlasticoPreto");
            }
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * hx;
                for (int k = 1; k <= DegrausDaArquibancada; k++)
                {
                    float y = k * h, z0 = (k - 1) * d, z1 = k * d;
                    Quad(vis, M, V(x, 0f, z0), V(x, 0f, z1), V(x, y - 0.06f, z1), V(x, y - 0.06f, z0), V(s, 0f, 0f), "Metal");
                }
            }
            // o andaime de trás: um montante a cada 2 m e as diagonais
            int montantes = Mathf.Max(2, Mathf.RoundToInt(comprimento / 2f) + 1);
            float topo = DegrausDaArquibancada * h;
            for (int i = 0; i < montantes; i++)
            {
                float x = -hx + 0.05f + i * (comprimento - 0.1f) / (montantes - 1);
                Viga(vis, M, V(x, 0f, FundoDaArquibancada + 0.06f), V(x, topo + 0.95f, FundoDaArquibancada + 0.06f), 0.05f, 0.05f, "Metal");
                if (i + 1 < montantes && i % 2 == 0)
                {
                    float x2 = -hx + 0.05f + (i + 1) * (comprimento - 0.1f) / (montantes - 1);
                    Viga(vis, M, V(x, 0.1f, FundoDaArquibancada + 0.1f), V(x2, topo - 0.1f, FundoDaArquibancada + 0.1f), 0.04f, 0.04f, "Ferrugem");
                }
            }
            // o guarda-corpo atrás do degrau de cima (tubo de cima e do meio)
            Viga(vis, M, V(-hx, topo + 0.95f, FundoDaArquibancada + 0.06f), V(hx, topo + 0.95f, FundoDaArquibancada + 0.06f), 0.05f, 0.05f, "Ferrugem");
            Viga(vis, M, V(-hx, topo + 0.5f, FundoDaArquibancada + 0.06f), V(hx, topo + 0.5f, FundoDaArquibancada + 0.06f), 0.04f, 0.04f, "Metal");
            loc.Add((V(0f, topo + 0.5f, FundoDaArquibancada + 0.06f), V(comprimento, 1f, 0.1f), 0f));
            // a marca do clã pintada no espelho do meio
            MarcaDoCla(vis, M * Em(V(0f, h * 0.5f, -0.005f)), 0.13f);
            caixas = loc;
            Passar(col, M, loc);
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// Os lugares da plateia na arquibancada de 'comprimento' m (no quadro dela, nos assentos, olhando para -z): um a cada
        /// 1,1 m em cada degrau, do de baixo para o de cima. O F12 usa os primeiros (até 6).
        /// </summary>
        public static List<Vector3> PontosDaArquibancada(float comprimento)
        {
            var p = new List<Vector3>();
            comprimento = Mathf.Max(2f, comprimento);
            float hx = comprimento * 0.5f - 0.6f;
            int n = Mathf.Max(1, Mathf.FloorToInt(2f * hx / 1.1f) + 1);
            for (int k = 1; k <= DegrausDaArquibancada; k++)
                for (int i = 0; i < n; i++)
                {
                    // (do meio para as pontas: os primeiros ficam juntos no meio)
                    int j = i % 2 == 0 ? i / 2 : -(i + 1) / 2;
                    float x = Mathf.Clamp(j * 1.1f + (k % 2 == 0 ? 0.55f : 0f), -hx, hx);
                    p.Add(V(x, k * DegrauDaArquibancada, (k - 1) * FundoDoDegrauDaArquibancada + FundoDoDegrauDaArquibancada * 0.55f));
                }
            return p;
        }

        // ------------------------------------------------------------------ o camarote

        /// <summary>
        /// O camarote: o palanque de <see cref="LarguraDoCamarote"/> × <see cref="FundoDoCamarote"/> m com o piso a 1,5 m (fechado
        /// por tábuas: maciço), o teto de chapa a 4 m nos 4 pés (com caixa: a sombra), o guarda-corpo na frente e nos lados, a
        /// escadinha de 6 degraus por trás (+z), a mesa com o microfone, 2 cadeiras, o pano do clã na frente e o alto-falante (o
        /// do lote 2, <see cref="KitDaPedreira.AltoFalante"/>) no canto de trás. Colisão: o palanque, o teto, o guarda-corpo, a
        /// escadinha. 'caixas': as mesmas, no quadro da peça. Teto: 1.200.
        /// </summary>
        public static int Camarote(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M,
                                   out List<(Vector3 meio, Vector3 tam, float giro)> caixas, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var loc = new List<(Vector3 meio, Vector3 tam, float giro)>();
            float hx = LarguraDoCamarote * 0.5f, hz = FundoDoCamarote * 0.5f, p = PisoDoCamarote, teto = TetoDoCamarote;
            // o palanque: o piso e as tábuas em volta (maciço por baixo)
            Bloco(vis, M, V(0f, p - 0.06f, 0f), V(LarguraDoCamarote, 0.12f, FundoDoCamarote), "MadeiraVelha");
            loc.Add((V(0f, p * 0.5f, 0f), V(LarguraDoCamarote, p, FundoDoCamarote), 0f));
            Quad(vis, M, V(-hx, 0f, -hz), V(hx, 0f, -hz), V(hx, p - 0.12f, -hz), V(-hx, p - 0.12f, -hz), Vector3.back, "MadeiraVelha");
            Quad(vis, M, V(hx, 0f, hz), V(-hx, 0f, hz), V(-hx, p - 0.12f, hz), V(hx, p - 0.12f, hz), Vector3.forward, "MadeiraVelha");
            foreach (int s in new[] { -1, 1 })
                Quad(vis, M, V(s * hx, 0f, s * -hz), V(s * hx, 0f, s * hz), V(s * hx, p - 0.12f, s * hz), V(s * hx, p - 0.12f, s * -hz), V(s, 0f, 0f), "Madeira");
            // os 4 pés (do chão ao teto) e o teto de chapa, caindo para trás
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Viga(vis, M, V(sx * (hx - 0.06f), 0f, sz * (hz - 0.06f)), V(sx * (hx - 0.06f), teto + (sz < 0 ? 0.1f : -0.1f), sz * (hz - 0.06f)), 0.1f, 0.1f, "MadeiraVelha");
            BlocoG(vis, M, V(0f, teto + 0.02f, 0f), Mathf.Atan2(0.2f, FundoDoCamarote) * Mathf.Rad2Deg, 0f, 0f, V(LarguraDoCamarote + 0.4f, 0.05f, FundoDoCamarote + 0.4f), r.Next(2) == 0 ? "Ferrugem" : "FerrugemEscura");
            for (int i = 0; i < 4; i++)
            {
                float x = -hx + 0.3f + i * (LarguraDoCamarote - 0.6f) / 3f;
                Fita(vis, M, V(x, teto + 0.16f, -hz - 0.15f), V(x, teto - 0.12f, hz + 0.15f), Vector3.right, 0.06f, "Metal");
            }
            loc.Add((V(0f, teto + 0.02f, 0f), V(LarguraDoCamarote + 0.4f, 0.2f, FundoDoCamarote + 0.4f), 0f));
            // o guarda-corpo: a frente inteira, os lados e as costas com o vão da escadinha (1,2 m no meio)
            float gy = p + 1.0f;
            Viga(vis, M, V(-hx, gy, -hz + 0.05f), V(hx, gy, -hz + 0.05f), 0.06f, 0.06f, "MadeiraVelha");
            Viga(vis, M, V(-hx, p + 0.5f, -hz + 0.05f), V(hx, p + 0.5f, -hz + 0.05f), 0.05f, 0.05f, "MadeiraVelha");
            loc.Add((V(0f, p + 0.5f, -hz + 0.05f), V(LarguraDoCamarote, 1f, 0.1f), 0f));
            foreach (int s in new[] { -1, 1 })
            {
                Viga(vis, M, V(s * (hx - 0.05f), gy, -hz), V(s * (hx - 0.05f), gy, hz), 0.06f, 0.06f, "MadeiraVelha");
                loc.Add((V(s * (hx - 0.05f), p + 0.5f, 0f), V(0.1f, 1f, FundoDoCamarote), 0f));
                float xa = s * 0.65f, xb = s * hx;
                Viga(vis, M, V(xa, gy, hz - 0.05f), V(xb, gy, hz - 0.05f), 0.06f, 0.06f, "MadeiraVelha");
                Viga(vis, M, V(xa, p, hz - 0.05f), V(xa, gy, hz - 0.05f), 0.06f, 0.06f, "MadeiraVelha");
                loc.Add((V((xa + xb) * 0.5f, p + 0.5f, hz - 0.05f), V(Mathf.Abs(xb - xa), 1f, 0.1f), 0f));
            }
            // a escadinha por trás (sobe para -z até o piso)
            var E = Em(V(0f, 0f, PeDaEscadaDoCamarote.z), 180f);
            KitDaCidadeDoCla.Escada(vis, null, M * E, p, 1.2f, out var ce, r);
            Juntar(loc, E, ce);
            // o pano do clã pendurado na frente (o círculo cortado pelo X)
            QuadD(vis, M, V(-0.9f, p - 0.15f, -hz - 0.03f), V(0.9f, p - 0.15f, -hz - 0.03f), V(0.9f, p - 1.05f, -hz - 0.03f), V(-0.9f, p - 1.05f, -hz - 0.03f), Vector3.back, "PlacaBranca");
            MarcaDoCla(vis, M * Em(V(0f, p - 0.6f, -hz - 0.04f)), 0.32f);
            // a mesa com o microfone e as 2 cadeiras
            Bloco(vis, M, V(0f, p + 0.74f, -0.35f), V(1.4f, 0.05f, 0.6f), "Madeira");
            Bloco(vis, M, V(0f, p + 0.36f, -0.35f), V(1.3f, 0.72f, 0.5f), "MadeiraVelha");
            loc.Add((V(0f, p + 0.38f, -0.35f), V(1.4f, 0.77f, 0.6f), 0f));
            Viga(vis, M, V(-0.1f, p + 0.77f, -0.5f), V(-0.12f, p + 1.15f, -0.58f), 0.02f, 0.02f, "Metal");
            Bloco(vis, M, V(-0.12f, p + 1.19f, -0.6f), V(0.06f, 0.09f, 0.06f), "PlasticoPreto");
            foreach (int s in new[] { -1, 1 })
            {
                var C = M * Em(V(s * 0.45f, p, 0.35f), Entre(r, -20f, 20f) + 180f);
                Bloco(vis, C, V(0f, 0.45f, 0f), V(0.45f, 0.05f, 0.45f), "Metal");
                Bloco(vis, C, V(0f, 0.75f, 0.22f), V(0.45f, 0.5f, 0.04f), "Metal");
                Viga(vis, C, V(-0.18f, 0f, -0.18f), V(-0.18f, 0.43f, 0.18f), 0.03f, 0.03f, "Metal");
                Viga(vis, C, V(0.18f, 0f, -0.18f), V(0.18f, 0.43f, 0.18f), 0.03f, 0.03f, "Metal");
            }
            // o alto-falante (o poste de 6 m do lote 2) no canto de trás, à direita
            KitDaPedreira.AltoFalante(vis, M * Em(V(1.85f, 0f, 1.35f)), r);
            caixas = loc;
            Passar(col, M, loc);
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o holofote

        /// <summary>
        /// O holofote da arena: o poste de 7 m na sapata, a travessa com as 4 lâmpadas (2 × 2) viradas para -z e inclinadas
        /// <see cref="InclinacaoDoHolofote"/>°, a caixa de ligação e o cabo. A luz (a Light spot) é do F12, em
        /// <see cref="LuzDoHolofoteDaArena"/>. Colisão: o poste. Teto: 200.
        /// </summary>
        public static int Holofote(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            Bloco(vis, M, V(0f, 0.1f, 0f), V(0.7f, 0.2f, 0.7f), "Concreto");
            Cilindro(vis, M, V(0f, 0.2f, 0f), V(0f, AlturaDoHolofote + 0.6f, 0f), 0.11f, 8, "Metal");
            Colide(col, M, V(0f, (AlturaDoHolofote + 0.6f) * 0.5f, 0f), V(0.3f, AlturaDoHolofote + 0.6f, 0.3f));
            Bloco(vis, M, V(0f, 1.4f, -0.14f), V(0.3f, 0.4f, 0.15f), "Poste");
            Fita(vis, M, V(0.05f, 1.2f, -0.2f), V(0.6f, 0f, -0.5f), Vector3.right, 0.03f, "PlasticoPreto");
            foreach (float y in new[] { 6.95f, 7.55f })
                Bloco(vis, M, V(0f, y - 0.32f, -0.12f), V(1.5f, 0.07f, 0.07f), "Metal");
            foreach (float y in new[] { 6.95f, 7.55f })
                foreach (int s in new[] { -1, 1 })
                {
                    var L = M * Em(V(s * 0.42f, y, -0.3f), InclinacaoDoHolofote, Entre(r, -4f, 4f), 0f);
                    Bloco(vis, L, V(0f, 0f, 0.05f), V(0.5f, 0.42f, 0.3f), "Poste");
                    Quad(vis, L, V(-0.21f, -0.17f, -0.101f), V(0.21f, -0.17f, -0.101f), V(0.21f, 0.17f, -0.101f), V(-0.21f, 0.17f, -0.101f), Vector3.back, "Farol");
                }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a jaula e a grade

        /// <summary>
        /// A jaula do fundo do fosso: <see cref="TamanhoDaJaula"/> (4 × 3 × 3 m), encostada na parede pelas costas (+z), a frente
        /// (-z) para o meio do fosso. Os 4 pés (os 2 da frente sobem até as guias da grade, a 5,9 m), as travessas, as barras dos
        /// lados e do fundo (os 'abertos' ficam sem elas e sem caixa: o lado da escada do gladiador), o teto de chapa com caixa
        /// (a sombra: os presos ficam de dia), o chão de terra com manchas. A grade da frente sobe (guilhotina): sem caixa (o
        /// projeto: só visual); com 'comAGrade', ela vai fechada na mesma malha; sem, o F12 a faz à parte
        /// (<see cref="GradeDaJaula"/>) e a sobe por <see cref="AberturaDaGrade"/>. 'abrigo': o chão coberto (x, z). Teto: 700.
        /// </summary>
        public static int Jaula(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, out Rect abrigo,
                                System.Random r = null, LadosDaJaula abertos = LadosDaJaula.Nenhum, bool comAGrade = true)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = TamanhoDaJaula.x * 0.5f, H = TamanhoDaJaula.y, hz = TamanhoDaJaula.z * 0.5f;
            bool esq = (abertos & LadosDaJaula.Esquerdo) == 0, dir = (abertos & LadosDaJaula.Direito) == 0, fundo = (abertos & LadosDaJaula.Fundo) == 0;
            // os pés: os de trás até o teto, os da frente até o alto das guias
            foreach (int sx in new[] { -1, 1 })
            {
                Bloco(vis, M, V(sx * hx, H * 0.5f, hz), V(0.1f, H, 0.1f), "Ferrugem");
                Bloco(vis, M, V(sx * hx, GuiasDaGrade * 0.5f, -hz), V(0.1f, GuiasDaGrade, 0.1f), "Ferrugem");
            }
            Bloco(vis, M, V(0f, GuiasDaGrade - 0.05f, -hz), V(TamanhoDaJaula.x + 0.1f, 0.1f, 0.1f), "Ferrugem");
            // as travessas de baixo e de cima e as barras de cada lado fechado
            foreach (float y in new[] { 0.08f, H - 0.06f })
            {
                if (fundo) Bloco(vis, M, V(0f, y, hz), V(TamanhoDaJaula.x, 0.08f, 0.08f), "Ferrugem");
                if (esq) Bloco(vis, M, V(-hx, y, 0f), V(0.08f, 0.08f, TamanhoDaJaula.z), "Ferrugem");
                if (dir) Bloco(vis, M, V(hx, y, 0f), V(0.08f, 0.08f, TamanhoDaJaula.z), "Ferrugem");
            }
            if (fundo)
                for (int i = 1; i < 9; i++)
                {
                    float x = -hx + i * TamanhoDaJaula.x / 9f;
                    Cilindro(vis, M, V(x, 0.08f, hz), V(x, H - 0.06f, hz), 0.022f, 3, "Metal");
                }
            for (int i = 1; i < 6; i++)
            {
                float z = -hz + i * TamanhoDaJaula.z / 6f;
                if (esq) Cilindro(vis, M, V(-hx, 0.08f, z), V(-hx, H - 0.06f, z), 0.022f, 3, "Metal");
                if (dir) Cilindro(vis, M, V(hx, 0.08f, z), V(hx, H - 0.06f, z), 0.022f, 3, "Metal");
            }
            // o teto de chapa (sem passar da frente: a grade sobe por fora dele) e as ondas
            BlocoG(vis, M, V(0f, H + 0.03f, 0.08f), -2f, 0f, 0f, V(TamanhoDaJaula.x + 0.3f, 0.05f, TamanhoDaJaula.z - 0.06f), r.Next(2) == 0 ? "Ferrugem" : "FerrugemEscura");
            for (int i = 0; i < 4; i++)
            {
                float x = -hx + 0.4f + i * (TamanhoDaJaula.x - 0.8f) / 3f;
                Fita(vis, M, V(x, H + 0.08f, -hz + 0.12f), V(x, H + 0.08f, hz + 0.1f), Vector3.right, 0.07f, "Metal");
            }
            Colide(col, M, V(0f, H + 0.05f, 0.08f), V(TamanhoDaJaula.x + 0.3f, 0.12f, TamanhoDaJaula.z - 0.06f));
            // o chão: a palha pisada e as manchas
            Quad(vis, M, V(-hx + 0.05f, 0.012f, -hz + 0.05f), V(hx - 0.05f, 0.012f, -hz + 0.05f), V(hx - 0.05f, 0.012f, hz - 0.05f), V(-hx + 0.05f, 0.012f, hz - 0.05f), Vector3.up, "Feno");
            for (int i = 0; i < 2; i++)
            {
                var c = V(Entre(r, -1.2f, 1.2f), 0.016f, Entre(r, -0.8f, 0.8f));
                float a = Entre(r, 0.25f, 0.5f), b = Entre(r, 0.2f, 0.4f);
                Quad(vis, M, c + V(-a, 0f, -b * 0.5f), c + V(a * 0.8f, 0f, -b), c + V(a, 0f, b * 0.6f), c + V(-a * 0.5f, 0f, b), Vector3.up, "Sangue");
            }
            // as caixas dos lados fechados (finas, de barra a barra)
            if (fundo) Colide(col, M, V(0f, H * 0.5f, hz), V(TamanhoDaJaula.x, H, 0.1f));
            if (esq) Colide(col, M, V(-hx, H * 0.5f, 0f), V(0.1f, H, TamanhoDaJaula.z));
            if (dir) Colide(col, M, V(hx, H * 0.5f, 0f), V(0.1f, H, TamanhoDaJaula.z));
            if (comAGrade) GradeDaJaula(vis, M, r);
            // (o chão coberto: o teto não passa da frente, onde a grade sobe; vai de -1,39 a 1,55 em z)
            abrigo = new Rect(-hx + 0.1f, -hz + 0.2f, TamanhoDaJaula.x - 0.2f, TamanhoDaJaula.z - 0.3f);
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A grade da frente da jaula, fechada (no quadro da jaula: a linha em z = <see cref="FrenteDaGrade"/>): o quadro de
        /// ferrugem, a travessa do meio, as 9 barras e o cadeado. Sem colisão (o projeto: só visual). Para abrir, o F12 a
        /// sobe por <see cref="AberturaDaGrade"/> (as guias dos pés da frente vão até 5,9 m). Teto: 160.
        /// </summary>
        public static int GradeDaJaula(MalhaDeObra vis, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = TamanhoDaJaula.x * 0.5f - 0.08f, z = FrenteDaGrade, H = TamanhoDaJaula.y - 0.1f;
            foreach (int s in new[] { -1, 1 })
                Bloco(vis, M, V(s * hx, H * 0.5f + 0.02f, z), V(0.08f, H, 0.06f), "Ferrugem");
            foreach (float y in new[] { 0.06f, H * 0.5f, H - 0.02f })
                Bloco(vis, M, V(0f, y, z), V(2f * hx, 0.08f, 0.06f), "Ferrugem");
            for (int i = 1; i < 10; i++)
            {
                float x = -hx + i * 2f * hx / 10f;
                Cilindro(vis, M, V(x, 0.06f, z), V(x, H, z), 0.025f, 3, "Metal");
            }
            Bloco(vis, M, V(0.35f, H * 0.5f - 0.14f, z - 0.06f), V(0.09f, 0.12f, 0.05f), "PlacaAmarela");
            return vis.Triangulos - t0;
        }

        /// <summary>Os 6 lugares dos presos dentro da jaula (2 fileiras de 3, no chão, no quadro da jaula; olhando para -z).</summary>
        public static List<Vector3> PontosNaJaula()
        {
            var p = new List<Vector3>();
            foreach (float z in new[] { -0.5f, 0.65f })
                foreach (float x in new[] { -1.25f, 0f, 1.25f })
                    p.Add(V(x, 0f, z));
            return p;
        }

        // ------------------------------------------------------------------ a estaca, a corrente e a lona

        /// <summary>
        /// A estaca do chefe no meio do fundo do fosso (a estaca na origem): a sapata e o bloco de concreto com a argola
        /// (<see cref="ArgolaDaEstaca"/>), a corrente de 'comprimento' m largada no chão em curva (0: sem ela; a que acompanha o
        /// chefe é do F12, pela <see cref="Corrente"/>), e a lona de chapa de 6 × 6 m a 4 m nos 4 postes (com caixa: a sombra
        /// onde o chefe passa o dia). Colisão: a estaca, os postes, a lona. 'abrigo': o chão embaixo da lona. Teto: 1.000 (com 6 m).
        /// </summary>
        public static int EstacaECorrente(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float comprimento,
                                          out Rect abrigo, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            // a estaca
            Bloco(vis, M, V(0f, 0.15f, 0f), V(1.1f, 0.3f, 1.1f), "Concreto");
            BlocoG(vis, M, V(0f, 0.75f, 0f), 0f, Entre(r, -6f, 6f), 0f, V(0.5f, 0.9f, 0.5f), "ConcretoClaro");
            Colide(col, M, V(0f, 0.6f, 0f), V(0.6f, 1.2f, 0.6f));
            Bloco(vis, M, V(0f, 1.12f, -0.24f), V(0.16f, 0.1f, 0.08f), "FerrugemEscura");
            Elo(vis, M, ArgolaDaEstaca + V(0f, -0.06f, -0.05f), Vector3.down, Vector3.forward, 0.2f, 0.15f);
            Quad(vis, M, V(-0.45f, 1.205f, -0.25f), V(0.45f, 1.205f, -0.25f), V(0.45f, 1.205f, 0.25f), V(-0.45f, 1.205f, 0.25f), Vector3.up, "Sangue");
            // a corrente no chão: da argola ao pé da estaca e dali em curva
            if (comprimento > 0.01f)
            {
                var pts = new List<Vector3> { ArgolaDaEstaca + V(0f, -0.2f, -0.06f), V(0f, 0.05f, -0.72f) };
                int curvas = Mathf.Max(2, Mathf.CeilToInt(comprimento / 1.5f));
                float lado = r.Next(2) == 0 ? 1f : -1f;
                for (int i = 1; i <= curvas; i++)
                {
                    float t = (float)i / curvas;
                    float ang = lado * (0.35f + 0.9f * Mathf.Sin(t * Mathf.PI * 1.3f));
                    pts.Add(V(Mathf.Sin(ang) * comprimento * t * 0.92f, 0.05f, -0.72f - Mathf.Cos(ang) * comprimento * t * 0.92f));
                }
                // (o caminho encolhido até ter 'comprimento' m de elo a elo: a curva sai mais comprida que a reta)
                float soma = 0f;
                for (int i = 0; i + 1 < pts.Count; i++) soma += (pts[i + 1] - pts[i]).magnitude;
                float encolhe = comprimento / Mathf.Max(soma, 1e-3f);
                for (int i = 2; i < pts.Count; i++)
                {
                    var q = pts[1] + (pts[i] - pts[1]) * encolhe;
                    pts[i] = V(q.x, 0.05f, q.z);
                }
                for (int i = 0; i + 1 < pts.Count; i++) Corrente(vis, M, pts[i], pts[i + 1], r);
                // a ponta aberta (a algema do chefe, arrebentada)
                Elo(vis, M, pts[pts.Count - 1] + V(0f, 0.04f, 0f), Vector3.up, Vector3.right, 0.34f, 0.26f);
            }
            // a lona de chapa nos 4 postes (os da frente um pouco mais altos)
            float h = LadoDaLona * 0.5f - 0.1f;
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                {
                    float alto = AlturaDaLona + (sz < 0 ? 0.08f : -0.08f);
                    Viga(vis, M, V(sx * h, -0.3f, sz * h), V(sx * h + Entre(r, -0.05f, 0.05f), alto, sz * h), 0.12f, 0.12f, "MadeiraVelha");
                    Colide(col, M, V(sx * h, alto * 0.5f, sz * h), V(0.16f, alto, 0.16f));
                }
            BlocoG(vis, M, V(0f, AlturaDaLona + 0.03f, 0f), Mathf.Atan2(0.16f, LadoDaLona) * Mathf.Rad2Deg, Entre(r, -2f, 2f), 0f, V(LadoDaLona + 0.3f, 0.05f, LadoDaLona + 0.3f), "FerrugemEscura");
            for (int i = 0; i < 6; i++)
            {
                float x = -LadoDaLona * 0.5f + 0.4f + i * (LadoDaLona - 0.8f) / 5f;
                Fita(vis, M, V(x, AlturaDaLona + 0.2f, -LadoDaLona * 0.5f - 0.1f), V(x, AlturaDaLona - 0.06f, LadoDaLona * 0.5f + 0.1f), Vector3.right, 0.08f, i % 3 == 1 ? "Ferrugem" : "Metal");
            }
            Colide(col, M, V(0f, AlturaDaLona + 0.03f, 0f), V(LadoDaLona + 0.3f, 0.2f, LadoDaLona + 0.3f));
            abrigo = new Rect(-LadoDaLona * 0.5f, -LadoDaLona * 0.5f, LadoDaLona, LadoDaLona);
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A corrente de 'de' até 'ate' (no quadro de M), elo a elo (os elos de 6 lados, um deitado e o outro em pé), caída no meio
        /// por 'folga' m. Pura: o F12 pode refazer a do chefe (da argola ao tornozelo dele) a cada poucos décimos. Sem colisão.
        /// ~100 triângulos por metro.
        /// </summary>
        public static int Corrente(MalhaDeObra vis, Matrix4x4 M, Vector3 de, Vector3 ate, System.Random r = null, float folga = 0f)
        {
            int t0 = vis.Triangulos;
            var d = ate - de;
            float L = d.magnitude;
            if (L < 1e-3f) return 0;
            var eixo = d / L;
            var lado = Vector3.Cross(eixo, Mathf.Abs(eixo.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            var cima = Vector3.Cross(lado, eixo);
            int n = Mathf.Max(1, Mathf.CeilToInt(L / PassoDaCorrente));
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n;
                var c = Vector3.Lerp(de, ate, t) + Vector3.down * (folga * 4f * t * (1f - t));
                // (a direção local: a corda da curva perto deste elo)
                float t0e = Mathf.Max(0f, t - 0.5f / n), t1e = Mathf.Min(1f, t + 0.5f / n);
                var a = Vector3.Lerp(de, ate, t0e) + Vector3.down * (folga * 4f * t0e * (1f - t0e));
                var b = Vector3.Lerp(de, ate, t1e) + Vector3.down * (folga * 4f * t1e * (1f - t1e));
                var e = (b - a).sqrMagnitude > 1e-8f ? (b - a).normalized : eixo;
                Elo(vis, M, c, e, i % 2 == 0 ? cima : lado, EloDaCorrente, 0.17f);
            }
            return vis.Triangulos - t0;
        }

        // um elo de 6 lados (a faixa plana dos dois lados): o meio em 'c', comprido no 'eixo', largo no 'largo' (24 triângulos)
        static void Elo(MalhaDeObra vis, Matrix4x4 M, Vector3 c, Vector3 eixo, Vector3 largo, float comprimento, float largura)
        {
            var a = eixo.normalized;
            var w = (largo - Vector3.Dot(largo, a) * a).normalized;
            if (w.sqrMagnitude < 1e-6f) w = Vector3.Cross(a, Vector3.up).normalized;
            var n = Vector3.Cross(a, w);
            float ha = comprimento * 0.5f, hw = largura * 0.5f;
            var fora = new Vector3[6];
            var dentro = new Vector3[6];
            var forma = new[] { new Vector2(ha, 0f), new Vector2(ha * 0.5f, hw), new Vector2(-ha * 0.5f, hw), new Vector2(-ha, 0f), new Vector2(-ha * 0.5f, -hw), new Vector2(ha * 0.5f, -hw) };
            for (int i = 0; i < 6; i++)
            {
                fora[i] = c + a * forma[i].x + w * forma[i].y;
                dentro[i] = c + a * forma[i].x * 0.62f + w * forma[i].y * 0.5f;
            }
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                QuadD(vis, M, fora[i], fora[j], dentro[j], dentro[i], n, "FerrugemEscura");
            }
        }

        // ------------------------------------------------------------------ o mirante e a luneta

        /// <summary>
        /// O mirante: a plataforma de tábua de <see cref="LadoDoMirante"/> m de lado com o piso a <see cref="PisoDoMirante"/> m (o
        /// meio na origem), nos 4 postes (enterrados 1 m: o morro), as travessas e as diagonais, o guarda-corpo nos 4 lados com o
        /// vão da escada nas costas (+z), e a escada de degraus (a do kit da cidade, 24 degraus de 0,25 m, um patamar) que sobe
        /// pelas costas, do pé em <see cref="PeDaEscadaDoMirante"/> até o piso. A luneta vai à parte (<see cref="Luneta"/>, em
        /// <see cref="LunetaNoMirante"/>). Colisão: o piso, os postes, o guarda-corpo, os degraus. 'caixas': as mesmas, no quadro
        /// da peça (a escada é de gente: a NavMeshDoMundo.SemPassagem pode usar as dela). Teto: 1.200.
        /// </summary>
        public static int Mirante(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M,
                                  out List<(Vector3 meio, Vector3 tam, float giro)> caixas, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var loc = new List<(Vector3 meio, Vector3 tam, float giro)>();
            float h = LadoDoMirante * 0.5f, p = PisoDoMirante, q = h - 0.1f;
            // os 4 postes (de -1 m ao alto do guarda-corpo) e as caixas deles embaixo do piso
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                {
                    Viga(vis, M, V(sx * q, -1f, sz * q), V(sx * q, p + 1.1f, sz * q), 0.2f, 0.2f, "MadeiraVelha");
                    loc.Add((V(sx * q, (p - 0.12f - 1f) * 0.5f, sz * q), V(0.22f, p - 0.12f + 1f, 0.22f), 0f));
                }
            // as travessas (a 0,4 m e no meio) e as diagonais em X, nos 4 lados
            // (o lado de trás, o 2, é o da escada: as travessas só fora da largura dela e sem as diagonais, que cruzariam os degraus)
            float folgaDaEscada = LarguraDaEscadaDoMirante * 0.5f + 0.1f;
            for (int lado = 0; lado < 4; lado++)
            {
                var L = M * Em(Vector3.zero, lado * 90f);
                foreach (float y in new[] { 0.4f, p * 0.5f })
                {
                    if (lado == 2)
                    {
                        Viga(vis, L, V(-q, y, -q - 0.12f), V(-folgaDaEscada, y, -q - 0.12f), 0.08f, 0.14f, "MadeiraVelha");
                        Viga(vis, L, V(folgaDaEscada, y, -q - 0.12f), V(q, y, -q - 0.12f), 0.08f, 0.14f, "MadeiraVelha");
                    }
                    else Viga(vis, L, V(-q, y, -q - 0.12f), V(q, y, -q - 0.12f), 0.08f, 0.14f, "MadeiraVelha");
                }
                if (lado == 2) continue;
                Viga(vis, L, V(-q, 0.5f, -q - 0.14f), V(q, p * 0.5f - 0.1f, -q - 0.14f), 0.07f, 0.1f, "Madeira");
                Viga(vis, L, V(q, p * 0.5f + 0.1f, -q - 0.14f), V(-q, p - 0.3f, -q - 0.14f), 0.07f, 0.1f, "Madeira");
            }
            // o piso: 6 tábuas sobre a caixa
            for (int i = 0; i < 6; i++)
            {
                float x = -h + LadoDoMirante / 6f * (i + 0.5f);
                BlocoG(vis, M, V(x, p - 0.06f, Entre(r, -0.03f, 0.03f)), 0f, Entre(r, -0.6f, 0.6f), 0f, V(LadoDoMirante / 6f - 0.02f, 0.12f, LadoDoMirante + 0.1f), i == 2 ? "Madeira" : "MadeiraVelha");
            }
            loc.Add((V(0f, p - 0.06f, 0f), V(LadoDoMirante + 0.1f, 0.12f, LadoDoMirante + 0.1f), 0f));
            // o guarda-corpo: a frente e os lados inteiros, as costas com o vão da escada
            float meia = LarguraDaEscadaDoMirante * 0.5f + 0.05f;
            foreach (float giroDoLado in new[] { 90f, 0f, 270f })
            {
                var L = Em(Vector3.zero, giroDoLado);   // (o -z do lado vira: o lado -x, a frente -z, o lado +x)
                foreach (float y in new[] { p + 0.55f, p + 1.08f })
                    Viga(vis, M * L, V(-h, y, -h + 0.05f), V(h, y, -h + 0.05f), 0.07f, 0.07f, "MadeiraVelha");
                Viga(vis, M * L, V(0f, p, -h + 0.05f), V(0f, p + 1.08f, -h + 0.05f), 0.08f, 0.08f, "MadeiraVelha");
                Juntar(loc, L, new List<(Vector3 meio, Vector3 tam, float giro)> { (V(0f, p + 0.55f, -h + 0.05f), V(LadoDoMirante, 1.1f, 0.1f), 0f) });
            }
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float y in new[] { p + 0.55f, p + 1.08f })
                    Viga(vis, M, V(s * meia, y, h - 0.05f), V(s * h, y, h - 0.05f), 0.07f, 0.07f, "MadeiraVelha");
                Viga(vis, M, V(s * meia, p, h - 0.05f), V(s * meia, p + 1.08f, h - 0.05f), 0.08f, 0.08f, "MadeiraVelha");
                loc.Add((V(s * (meia + h) * 0.5f, p + 0.55f, h - 0.05f), V(h - meia, 1.1f, 0.1f), 0f));
            }
            // a marca do clã no poste da frente, à esquerda
            MarcaDoCla(vis, M * Em(V(-q, 2.2f, -q - 0.105f)), 0.14f);
            // a escada pelas costas (sobe para -z até a borda do piso)
            var E = Em(PeDaEscadaDoMirante, 180f);
            KitDaCidadeDoCla.Escada(vis, null, M * E, p, LarguraDaEscadaDoMirante, out var ce, r);
            Juntar(loc, E, ce);
            caixas = loc;
            Passar(col, M, loc);
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A luneta no tripé (o pé na origem): as 3 pernas, a cabeça, o tubo de 0,9 m virado para -z e inclinado 'inclina'° (o
        /// para-sol na frente, a lente, a ocular atrás em <see cref="OlhoDaLuneta"/>). Sem colisão. Teto: 150.
        /// </summary>
        public static int Luneta(MalhaDeObra vis, Matrix4x4 M, System.Random r = null, float inclina = InclinacaoDaLuneta)
        {
            int t0 = vis.Triangulos;
            var cabeca = V(0f, 1.22f, 0f);
            foreach (float a in new[] { 0f, 120f, 240f })
            {
                float rad = a * Mathf.Deg2Rad;
                Viga(vis, M, cabeca, V(Mathf.Sin(rad) * 0.5f, 0f, Mathf.Cos(rad) * 0.5f), 0.035f, 0.035f, "Metal");
            }
            Bloco(vis, M, cabeca + V(0f, 0.06f, 0f), V(0.12f, 0.12f, 0.14f), "PlasticoPreto");
            var T = M * Em(V(0f, 1.38f, 0.08f), inclina, 0f, 0f);
            Cilindro(vis, T, V(0f, 0f, 0.38f), V(0f, 0f, -0.52f), 0.065f, 8, "CarroVerde", true);
            Cilindro(vis, T, V(0f, 0f, -0.5f), V(0f, 0f, -0.66f), 0.085f, 8, "PlasticoPreto");
            Disco(vis, T, V(0f, 0f, -0.53f), 0.064f, 8, Vector3.back, "Lente");
            Cilindro(vis, T, V(0f, 0f, 0.38f), V(0f, 0f, 0.5f), 0.028f, 6, "PlasticoPreto", true);
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a banca da feira (o F11c)

        /// <summary>
        /// A banca da feira: <see cref="LarguraDaBanca"/> × <see cref="FundoDaBanca"/> m, o balcão de tábua na frente (-z), os 4
        /// pés, a lona caindo para trás e a prateleira do fundo. 'aberta': a lona da frente enrolada em cima e as coisas no
        /// balcão (latas, potes, caixas); fechada: as lonas descidas na frente e nos lados (antes da conquista). O comerciante fica
        /// em <see cref="AtrasDoBalcao"/>. Colisão: o balcão e a prateleira. Teto: 400.
        /// </summary>
        public static int Banca(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, bool aberta, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = LarguraDaBanca * 0.5f, hz = FundoDaBanca * 0.5f;
            string lona = Uma(r, CoresDasLonas);
            const float frente = 2.4f, tras = 2.0f;
            // o balcão
            Bloco(vis, M, V(0f, 0.48f, -hz + 0.27f), V(LarguraDaBanca - 0.1f, 0.96f, 0.45f), "MadeiraVelha");
            BlocoG(vis, M, V(0f, 0.985f, -hz + 0.25f), 0f, Entre(r, -1f, 1f), 0f, V(LarguraDaBanca + 0.05f, 0.05f, 0.58f), "Madeira");
            Colide(col, M, V(0f, 0.5f, -hz + 0.27f), V(LarguraDaBanca, 1.0f, 0.5f));
            // os pés
            foreach (int sx in new[] { -1, 1 })
            {
                Viga(vis, M, V(sx * (hx - 0.04f), 0f, -hz), V(sx * (hx - 0.04f), frente, -hz), 0.08f, 0.08f, "MadeiraVelha");
                Viga(vis, M, V(sx * (hx - 0.04f), 0f, hz), V(sx * (hx - 0.04f), tras, hz), 0.08f, 0.08f, "MadeiraVelha");
            }
            // a lona do teto (dos dois lados) e a franja da frente
            QuadD(vis, M, V(-hx - 0.1f, frente + 0.05f, -hz - 0.15f), V(hx + 0.1f, frente + 0.05f, -hz - 0.15f), V(hx + 0.1f, tras + 0.05f, hz + 0.15f), V(-hx - 0.1f, tras + 0.05f, hz + 0.15f), Vector3.up, lona);
            QuadD(vis, M, V(-hx - 0.1f, frente + 0.05f, -hz - 0.15f), V(hx + 0.1f, frente + 0.05f, -hz - 0.15f), V(hx + 0.1f, frente - 0.2f, -hz - 0.17f), V(-hx - 0.1f, frente - 0.2f, -hz - 0.17f), Vector3.back, lona);
            // a prateleira do fundo
            Bloco(vis, M, V(0f, 0.6f, hz - 0.2f), V(LarguraDaBanca - 0.2f, 0.05f, 0.35f), "MadeiraVelha");
            Bloco(vis, M, V(0f, 1.2f, hz - 0.2f), V(LarguraDaBanca - 0.2f, 0.05f, 0.35f), "MadeiraVelha");
            Colide(col, M, V(0f, 0.65f, hz - 0.2f), V(LarguraDaBanca - 0.2f, 1.3f, 0.35f));
            if (aberta)
            {
                // a lona da frente enrolada em cima e as coisas no balcão e na prateleira
                Cilindro(vis, M, V(-hx, frente - 0.12f, -hz - 0.2f), V(hx, frente - 0.12f, -hz - 0.2f), 0.09f, 6, lona);
                for (int i = 0; i < 5; i++)
                {
                    float x = -hx + 0.3f + i * (LarguraDaBanca - 0.6f) / 4f + Entre(r, -0.08f, 0.08f);
                    switch (r.Next(3))
                    {
                        case 0: Cilindro(vis, M, V(x, 1.01f, -hz + 0.22f), V(x, 1.15f, -hz + 0.22f), 0.045f, 6, "Cromo", true); break;
                        case 1: Cilindro(vis, M, V(x, 1.01f, -hz + 0.25f), V(x, 1.2f, -hz + 0.25f), 0.06f, 6, "Vidro", true); break;
                        default: BlocoG(vis, M, V(x, 1.08f, -hz + 0.25f), 0f, Entre(r, -20f, 20f), 0f, V(0.22f, 0.15f, 0.18f), "Papelao"); break;
                    }
                }
                for (int i = 0; i < 4; i++)
                    BlocoG(vis, M, V(-hx + 0.4f + i * 0.55f, 1.32f, hz - 0.2f), 0f, Entre(r, -15f, 15f), 0f, V(0.3f, 0.2f, 0.25f), i % 2 == 0 ? "Papelao" : "SacoVerde");
                // a tabuleta pendurada (sem letras: a feira é de troca)
                Fita(vis, M, V(-0.3f, frente - 0.2f, -hz - 0.16f), V(-0.3f, frente - 0.45f, -hz - 0.16f), Vector3.right, 0.01f, "Papelao");
                Fita(vis, M, V(0.3f, frente - 0.2f, -hz - 0.16f), V(0.3f, frente - 0.45f, -hz - 0.16f), Vector3.right, 0.01f, "Papelao");
                Bloco(vis, M, V(0f, frente - 0.55f, -hz - 0.16f), V(0.8f, 0.22f, 0.03f), "Madeira");
            }
            else
            {
                // as lonas descidas: a da frente até o chão quase, as dos lados
                QuadD(vis, M, V(-hx - 0.08f, frente - 0.05f, -hz - 0.17f), V(hx + 0.08f, frente - 0.05f, -hz - 0.17f), V(hx + 0.05f, 0.15f, -hz - 0.25f), V(-hx - 0.05f, 0.15f, -hz - 0.25f), Vector3.back, lona);
                foreach (int s in new[] { -1, 1 })
                    QuadD(vis, M, V(s * (hx + 0.02f), frente - 0.05f, -hz - 0.1f), V(s * (hx + 0.02f), tras - 0.05f, hz + 0.1f), V(s * (hx + 0.02f), 0.2f, hz + 0.1f), V(s * (hx + 0.02f), 0.2f, -hz - 0.1f), V(s, 0f, 0f), lona);
                // a corda que amarra a lona
                Fita(vis, M, V(-hx - 0.1f, 1.2f, -hz - 0.27f), V(hx + 0.1f, 1.15f, -hz - 0.27f), Vector3.up, 0.025f, "Papelao");
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a marca do clã e as ajudas

        // o desenho do clã (o círculo de 8 lados cortado pelo X, em vermelho), de frente para -z, o meio na origem de M
        static void MarcaDoCla(MalhaDeObra vis, Matrix4x4 M, float raio)
        {
            const int lados = 8;
            for (int i = 0; i < lados; i++)
            {
                float a0 = i * Mathf.PI * 2f / lados, a1 = (i + 1) * Mathf.PI * 2f / lados;
                var p0 = V(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * raio;
                var p1 = V(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * raio;
                Quad(vis, M, p0, p1, p1 * 0.78f, p0 * 0.78f, Vector3.back, "PlacaVermelha");
            }
            float k = raio * 0.92f, e = raio * 0.25f;
            Quad(vis, M, V(-k, -k, -0.002f), V(-k + e, -k, -0.002f), V(k, k, -0.002f), V(k - e, k, -0.002f), Vector3.back, "PlacaVermelha");
            Quad(vis, M, V(k - e, -k, -0.002f), V(k, -k, -0.002f), V(-k + e, k, -0.002f), V(-k, k, -0.002f), Vector3.back, "PlacaVermelha");
        }

        // as caixas de 'de' (no quadro E) para a lista 'para' (no quadro de fora de E)
        static void Juntar(List<(Vector3 meio, Vector3 tam, float giro)> para, Matrix4x4 E, List<(Vector3 meio, Vector3 tam, float giro)> de)
        {
            foreach (var (meio, tam, giro) in de) Colide(para, E, meio, tam, giro);
        }

        // as caixas do quadro da peça para a lista de colisão (pelo M)
        static void Passar(List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, List<(Vector3 meio, Vector3 tam, float giro)> loc)
        {
            if (col == null) return;
            foreach (var (meio, tam, giro) in loc) Colide(col, M, meio, tam, giro);
        }

        // ------------------------------------------------------------------ o catálogo

        /// <summary>
        /// Todas as peças do kit da arena montadas nas medidas do projeto (a 11.1 e a banca da 13), para a vitrine e o teste do
        /// rascunho. Puro (em qualquer thread).
        /// </summary>
        public static List<PecaDoKit> Catalogo(int semente = 17)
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

            var a = Nova("arena", "arquibancada (20 m)", 2000, "3 degraus de 0,33 × 0,75");
            Arquibancada(a.Malha, a.Colisao, I, 20f, out _, R(1));
            var c = Nova("arena", "camarote (com o alto-falante)", 1200, "4 × 3, o piso 1,5, o teto 4");
            Camarote(c.Malha, c.Colisao, I, out _, R(2));
            var h = Nova("arena", "holofote (4 lâmpadas)", 200, "7 m");
            Holofote(h.Malha, h.Colisao, I, R(3));
            var j = Nova("arena", "jaula (fechada, com a grade)", 700, "4 × 3 × 3, as guias 5,9");
            Jaula(j.Malha, j.Colisao, I, out _, R(4));
            var j2 = Nova("arena", "jaula do gladiador (o lado +x aberto, sem a grade)", 700, "4 × 3 × 3");
            Jaula(j2.Malha, j2.Colisao, I, out _, R(5), LadosDaJaula.Direito, false);
            var g = Nova("arena", "grade da jaula", 160, "3,84 × 2,9");
            GradeDaJaula(g.Malha, I, R(6));
            var e = Nova("arena", "estaca, corrente (6 m) e lona", 1000, "a lona 6 × 6 a 4 m");
            EstacaECorrente(e.Malha, e.Colisao, I, 6f, out _, R(7));
            var co = Nova("arena", "corrente solta (6 m, folga 0,5)", 700, "elos de 0,3 m");
            Corrente(co.Malha, I, V(0f, 1.1f, 0f), V(6f, 0.3f, 0f), R(8), 0.5f);
            var m = Nova("arena", "mirante (com a escada)", 1200, "o piso a 6 m, 3,6 × 3,6, a escada 24 degraus");
            Mirante(m.Malha, m.Colisao, I, out _, R(9));
            var l = Nova("arena", "luneta", 150, "o tubo 0,9 m a 1,4 m");
            Luneta(l.Malha, I, R(10));
            var b1 = Nova("feira", "banca (aberta)", 400, "2,4 × 1,6, o balcão 1 m");
            Banca(b1.Malha, b1.Colisao, I, true, R(11));
            var b2 = Nova("feira", "banca (fechada)", 400, "as lonas descidas");
            Banca(b2.Malha, b2.Colisao, I, false, R(12));
            return lista;
        }
    }
}
