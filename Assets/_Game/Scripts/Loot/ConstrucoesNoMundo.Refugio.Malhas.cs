using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// As malhas montadas das construções do refúgio (10/12/2026, a Parte B do Docs/32): a bancada de conserto, o depósito,
    /// a horta (em 3 estágios), a enfermaria, a torre de vigia e o gerador. Caixas e cilindros da MalhaDeObra com as cores da
    /// paleta, como as da base (ConstrucoesNoMundo.Base.cs), até o Pedro trocar os modelos. O pé fica em y = 0 e a frente em
    /// +z (virada para quem monta). Os colisores compostos de cada uma também ficam aqui (<see cref="ColisoresDoRefugio"/>).
    /// </summary>
    public partial class ConstrucoesNoMundo
    {
        // as malhas prontas (uma por kit; a horta, uma por estágio)
        static readonly Mesh[] _malhasDoRefugio = new Mesh[6];
        static readonly Mesh[] _malhasDaHorta = new Mesh[3];

        // ---- as medidas que o resto do código usa (a torre: a escada, a plataforma; o gerador: a lâmpada)

        /// <summary>A torre: os postes ficam a esta distância do meio (x e z; a tora tem 0,25 m: a borda chega a 1,1 m).</summary>
        const float PosteDaTorre = 0.975f;
        /// <summary>A torre: os degraus da escada (13, de 0,3 m de piso), o primeiro a 0,25 m do chão e o último na plataforma.</summary>
        const int DegrausDaTorre = 13;
        const float PisoDoDegrau = 0.3f, LarguraDaEscada = 0.9f, FrenteDaPlataforma = 1.1f;
        /// <summary>O gerador: onde fica a lâmpada do poste (o filho "Lampada", com a Light).</summary>
        static readonly Vector3 LugarDaLampada = new Vector3(0.7f, 2.8f, 0.3f);

        /// <summary>A altura do topo do degrau i (1 a 13): o 13 é a plataforma.</summary>
        static float AlturaDoDegrau(int i) => AlturaDaPlataforma * i / DegrausDaTorre;
        /// <summary>
        /// (10/12/2026, o teste C7.11) os degraus de baixo, enterrados (0, −1 e −2): no chão plano somem (o 0 fica rente, 3 cm
        /// acima); numa ladeira que desce para a frente da escada, aparecem e levam até o degrau 1 (com a frente 0,32 m mais
        /// baixa, o primeiro degrau ficava a 0,57 m do chão, acima dos 0,35 m que o jogador sobe, e a escada não subia).
        /// </summary>
        const int DegrausEnterrados = 3;
        static float AlturaDoEnterrado(int i) => AlturaDoDegrau(i) + 0.03f;
        /// <summary>O meio do degrau i no comprido (z): o 13 encosta na plataforma; o 1, o mais longe dela.</summary>
        static float MeioDoDegrau(int i) => FrenteDaPlataforma + (DegrausDaTorre - i) * PisoDoDegrau + PisoDoDegrau * 0.5f;

        /// <summary>
        /// A malha montada do kit do refúgio (null: não é um). A horta muda com o estágio (0: broto, 1: no meio, 2: pronta, com
        /// as espigas); os outros têm uma só. Feitas uma vez e guardadas.
        /// </summary>
        public static Mesh MalhaDoRefugio(Item tipo, int estagio = 2)
        {
            if (!Itens.EhDoRefugio(tipo)) return null;
            if (tipo == Item.Horta)
            {
                estagio = Mathf.Clamp(estagio, 0, 2);
                if (_malhasDaHorta[estagio] == null) _malhasDaHorta[estagio] = MalhaDaHorta(estagio);
                return _malhasDaHorta[estagio];
            }
            int k = (int)tipo - (int)Item.Gerador;
            if (_malhasDoRefugio[k] != null) return _malhasDoRefugio[k];
            _malhasDoRefugio[k] = tipo switch
            {
                Item.BancadaDeConserto => MalhaDaBancada(),
                Item.Deposito => MalhaDoDeposito(),
                Item.Enfermaria => MalhaDaEnfermaria(),
                Item.TorreDeVigia => MalhaDaTorre(),
                _ => MalhaDoGerador(),
            };
            return _malhasDoRefugio[k];
        }

        // uma caixa girada (as folhas, as tábuas tortas)
        static Matrix4x4 Girada(Vector3 onde, Quaternion giro) => Matrix4x4.TRS(onde, giro, Vector3.one);

        // as cores fortes que a Paleta não tem pelo nome (o vermelho vivo da cruz e do tanque): a célula da Art/Paleta.png
        // (x, y de cima para baixo, a mesma conta do ItensDaCaca), numa caixa feita à parte e juntada na malha
        static readonly Vector2 VermelhoVivo = CelulaDaPaleta(6, 11), BrancoVivo = CelulaDaPaleta(14, 11);
        static Vector2 CelulaDaPaleta(int px, int py) => new Vector2((px + 0.5f) / 16f, 1f - (py + 0.5f) / 16f);

        static void CaixaPintada(MalhaDeObra o, Vector3 centro, Vector3 tam, Vector2 cor)
        {
            var h = tam * 0.5f;
            var v = new Vector3[24];
            var n = new Vector3[24];
            var uv = new Vector2[24];
            var t = new int[36];
            int k = 0, q = 0;
            void Face(Vector3 normal, Vector3 eixoA, Vector3 eixoB)
            {
                Vector3 meio = centro + Vector3.Scale(normal, h), da = Vector3.Scale(eixoA, h), db = Vector3.Scale(eixoB, h);
                Vector3 a = meio - da - db, b = meio + da - db, c = meio + da + db, d = meio - da + db;
                // a frente do triângulo (a, b, c) é para onde aponta Cross(b - a, c - a): se ficou para dentro, inverte
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f) { var x = b; b = d; d = x; }
                v[k] = a; v[k + 1] = b; v[k + 2] = c; v[k + 3] = d;
                for (int i = 0; i < 4; i++) { n[k + i] = normal; uv[k + i] = cor; }
                t[q++] = k; t[q++] = k + 1; t[q++] = k + 2;
                t[q++] = k; t[q++] = k + 2; t[q++] = k + 3;
                k += 4;
            }
            Face(Vector3.right, Vector3.up, Vector3.forward);
            Face(Vector3.left, Vector3.up, Vector3.forward);
            Face(Vector3.up, Vector3.right, Vector3.forward);
            Face(Vector3.down, Vector3.right, Vector3.forward);
            Face(Vector3.forward, Vector3.right, Vector3.up);
            Face(Vector3.back, Vector3.right, Vector3.up);
            o.Juntar(MalhaDeObra.De(v, n, uv, t), Matrix4x4.identity);
        }

        // ------------------------------------------------------------------ a bancada de conserto

        // o tampo de 1,6 × 0,9 m a 0,9 m, os 4 pés e a prateleira de baixo, a morsa no canto da frente, e o painel de 1,6 × 0,8 m
        // atrás com o martelo, a chave inglesa e o serrote pendurados
        static Mesh MalhaDaBancada()
        {
            var o = new MalhaDeObra(2048);
            o.Caixa(Em(0f, 0.87f, 0f), new Vector3(1.6f, 0.06f, 0.9f), "BancoMadeira");
            foreach (float x in new[] { -0.72f, 0.72f })
                foreach (float z in new[] { -0.37f, 0.37f })
                    o.Caixa(Em(x, 0.42f, z), new Vector3(0.08f, 0.84f, 0.08f), "TroncoEscuro");
            o.Caixa(Em(0f, 0.2f, 0f), new Vector3(1.5f, 0.04f, 0.76f), "MadeiraVelha");
            // o painel e os dois montantes dele
            o.Caixa(Em(0f, 1.3f, -0.43f), new Vector3(1.6f, 0.8f, 0.04f), "Compensado");
            o.Caixa(Em(-0.77f, 1.3f, -0.43f), new Vector3(0.06f, 0.8f, 0.06f), "TroncoEscuro");
            o.Caixa(Em(0.77f, 1.3f, -0.43f), new Vector3(0.06f, 0.8f, 0.06f), "TroncoEscuro");
            // o martelo
            o.Caixa(Em(-0.45f, 1.3f, -0.395f), new Vector3(0.04f, 0.32f, 0.03f), "Madeira");
            o.Caixa(Em(-0.45f, 1.48f, -0.39f), new Vector3(0.15f, 0.05f, 0.05f), "Metal");
            // a chave inglesa
            o.Caixa(Em(0f, 1.27f, -0.4f), new Vector3(0.04f, 0.3f, 0.02f), "Cromo");
            o.Caixa(Em(0f, 1.44f, -0.4f), new Vector3(0.1f, 0.06f, 0.02f), "Cromo");
            // o serrote: a lâmina e o cabo
            o.Caixa(Em(0.4f, 1.28f, -0.405f), new Vector3(0.34f, 0.13f, 0.01f), "Cromo");
            o.Caixa(Em(0.62f, 1.3f, -0.4f), new Vector3(0.1f, 0.11f, 0.03f), "Madeira");
            // a morsa: a base, os dois mordentes, o fuso e a alavanca
            o.Caixa(Em(0.6f, 0.93f, 0.32f), new Vector3(0.17f, 0.06f, 0.13f), "Metal");
            o.Caixa(Em(0.6f, 1.01f, 0.27f), new Vector3(0.17f, 0.1f, 0.04f), "Poste");
            o.Caixa(Em(0.6f, 1.01f, 0.37f), new Vector3(0.17f, 0.1f, 0.04f), "Poste");
            o.Tubo(new Vector3(0.6f, 1f, 0.39f), new Vector3(0.6f, 1f, 0.5f), 0.012f, 6, "Cromo");
            o.Tubo(new Vector3(0.52f, 1f, 0.5f), new Vector3(0.68f, 1f, 0.5f), 0.01f, 6, "Cromo");
            return o.ParaMesh("Bancada de conserto");
        }

        // ------------------------------------------------------------------ o depósito

        // 3 prateleiras de 2,0 × 0,6 m (a 0,4, 1,0 e 1,6 m), os 4 montantes de 1,8 m e 4 caixotes nas prateleiras
        static Mesh MalhaDoDeposito()
        {
            var o = new MalhaDeObra(2048);
            foreach (float x in new[] { -0.97f, 0.97f })
                foreach (float z in new[] { -0.27f, 0.27f })
                    o.Caixa(Em(x, 0.9f, z), new Vector3(0.06f, 1.8f, 0.06f), "TroncoEscuro");
            foreach (float h in new[] { 0.4f, 1f, 1.6f })
                o.Caixa(Em(0f, h - 0.02f, 0f), new Vector3(2f, 0.04f, 0.6f), "MadeiraVelha");
            // as travessas de trás (a estante não balança)
            o.Tubo(new Vector3(-0.97f, 0.1f, -0.27f), new Vector3(0.97f, 1.7f, -0.27f), 0.018f, 5, "TroncoEscuro");
            o.Caixa(Em(-0.5f, 0.55f, 0f), new Vector3(0.5f, 0.3f, 0.45f), "Papelao");
            o.Caixa(Em(0.45f, 0.52f, 0.02f, 6f), new Vector3(0.45f, 0.24f, 0.4f), "Madeira");
            o.Caixa(Em(-0.3f, 1.13f, 0f, -4f), new Vector3(0.5f, 0.26f, 0.4f), "Compensado");
            o.Caixa(Em(0.5f, 1.71f, 0f), new Vector3(0.4f, 0.22f, 0.4f), "Papelao");
            return o.ParaMesh("Depósito");
        }

        // ------------------------------------------------------------------ a horta

        // o canteiro de 2,4 × 1,2 m em tábuas de 0,3 m, a terra escura com as duas leiras e 6 pés de milho: o broto (0,2 m), o
        // pé no meio (0,7 m) e o pé pronto (1,3 m, com as espigas e o pendão)
        static Mesh MalhaDaHorta(int estagio)
        {
            var o = new MalhaDeObra(4096);
            o.Caixa(Em(0f, 0.15f, 0.575f), new Vector3(2.4f, 0.3f, 0.05f), "MadeiraVelha");
            o.Caixa(Em(0f, 0.15f, -0.575f), new Vector3(2.4f, 0.3f, 0.05f), "MadeiraVelha");
            o.Caixa(Em(1.175f, 0.15f, 0f), new Vector3(0.05f, 0.3f, 1.1f), "MadeiraVelha");
            o.Caixa(Em(-1.175f, 0.15f, 0f), new Vector3(0.05f, 0.3f, 1.1f), "MadeiraVelha");
            o.Caixa(Em(0f, 0.125f, 0f), new Vector3(2.3f, 0.25f, 1.1f), "Terra");
            o.Caixa(Em(0f, 0.26f, -0.28f), new Vector3(2.2f, 0.03f, 0.24f), "TroncoEscuro");
            o.Caixa(Em(0f, 0.26f, 0.28f), new Vector3(2.2f, 0.03f, 0.24f), "TroncoEscuro");
            const float chao = 0.27f;
            float alto = estagio == 0 ? 0.2f : estagio == 1 ? 0.7f : 1.3f;
            float grosso = estagio == 0 ? 0.012f : estagio == 1 ? 0.018f : 0.024f;
            int folhas = estagio == 0 ? 2 : estagio == 1 ? 3 : 4;
            float comprimento = estagio == 0 ? 0.12f : estagio == 1 ? 0.3f : 0.45f;
            for (int i = 0; i < 6; i++)
            {
                float x = -0.75f + 0.75f * (i % 3), z = i < 3 ? -0.28f : 0.28f;
                float volta = i * 67f;
                var pe = new Vector3(x, chao, z);
                var topo = pe + Vector3.up * alto;
                o.Tubo(pe, topo, grosso, 5, estagio == 0 ? "FolhaClara" : "Folha");
                // as folhas: tiras finas saindo do caule, inclinadas para cima, cada uma virada para um lado
                for (int f = 0; f < folhas; f++)
                {
                    float h = chao + alto * (folhas == 1 ? 0.5f : 0.2f + 0.6f * f / (folhas - 1));
                    var giro = Quaternion.Euler(0f, volta + f * 137f, 0f) * Quaternion.Euler(-25f, 0f, 0f);
                    var centro = new Vector3(x, h, z) + giro * Vector3.forward * (comprimento * 0.5f);
                    o.Caixa(Girada(centro, giro), new Vector3(estagio == 0 ? 0.03f : 0.06f, 0.008f, comprimento), f % 2 == 0 ? "FolhaClara" : "Folha");
                }
                if (estagio < 2) continue;
                // pronta: as duas espigas (a palha clara e o cabelo) e o pendão em cima
                for (int e = 0; e < 2; e++)
                {
                    var lado = Quaternion.Euler(0f, volta + 90f + e * 180f, 0f) * Vector3.forward;
                    var base_ = new Vector3(x, chao + 0.65f + 0.15f * e, z) + lado * 0.03f;
                    var ponta = base_ + lado * 0.07f + Vector3.up * 0.2f;
                    o.Tubo(base_, ponta, 0.035f, 6, "TrigoClaro");
                    o.Tubo(ponta, ponta + lado * 0.02f + Vector3.up * 0.06f, 0.012f, 4, "Palha");
                }
                o.Tubo(topo, topo + Vector3.up * 0.15f, 0.01f, 4, "Palha");
            }
            return o.ParaMesh(estagio == 0 ? "Horta (broto)" : estagio == 1 ? "Horta (crescendo)" : "Horta (pronta)");
        }

        // ------------------------------------------------------------------ a enfermaria

        // a maca de 1,9 × 0,7 m a 0,7 m (o colchonete e o travesseiro), o armário de 0,6 × 0,4 × 1,4 m com a cruz vermelha na
        // porta e o toldo branco de 2,6 × 2,6 m a 2,3 m nas 4 varas
        static readonly Vector3 MeioDaMaca = new Vector3(0.15f, 0f, 0.25f), MeioDoArmario = new Vector3(-0.85f, 0f, -0.95f);

        static Mesh MalhaDaEnfermaria()
        {
            var o = new MalhaDeObra(2048);
            var m = MeioDaMaca;
            foreach (float x in new[] { -0.9f, 0.9f })
                foreach (float z in new[] { -0.31f, 0.31f })
                    o.Caixa(Em(m.x + x, 0.28f, m.z + z), new Vector3(0.04f, 0.56f, 0.04f), "Cromo");
            o.Caixa(Em(m.x, 0.59f, m.z), new Vector3(1.9f, 0.06f, 0.7f), "Metal");
            o.Caixa(Em(m.x, 0.66f, m.z), new Vector3(1.85f, 0.08f, 0.66f), "SacoBranco");
            o.Caixa(Em(m.x - 0.72f, 0.73f, m.z), new Vector3(0.3f, 0.07f, 0.5f), "PlacaBranca");
            // o armário (a frente para +z) e a cruz vermelha na porta, sobre um quadrado branco
            var a = MeioDoArmario;
            o.Caixa(Em(a.x, 0.7f, a.z), new Vector3(0.6f, 1.4f, 0.4f), "Batente");
            o.Caixa(Em(a.x, 0.7f, a.z + 0.201f), new Vector3(0.01f, 1.3f, 0.01f), "Metal");
            CaixaPintada(o, new Vector3(a.x, 1.02f, a.z + 0.203f), new Vector3(0.34f, 0.34f, 0.006f), BrancoVivo);
            CaixaPintada(o, new Vector3(a.x, 1.02f, a.z + 0.208f), new Vector3(0.26f, 0.08f, 0.006f), VermelhoVivo);
            CaixaPintada(o, new Vector3(a.x, 1.02f, a.z + 0.208f), new Vector3(0.08f, 0.26f, 0.006f), VermelhoVivo);
            // as varas e o toldo (com a beirada um pouco caída)
            foreach (float x in new[] { -1.25f, 1.25f })
                foreach (float z in new[] { -1.25f, 1.25f })
                    o.Tubo(new Vector3(x, 0f, z), new Vector3(x, 2.32f, z), 0.03f, 6, "Cromo");
            o.Caixa(Em(0f, 2.32f, 0f), new Vector3(2.6f, 0.04f, 2.6f), "Batente");
            o.Caixa(Em(0f, 2.22f, 1.29f), new Vector3(2.6f, 0.2f, 0.02f), "Batente");
            o.Caixa(Em(0f, 2.22f, -1.29f), new Vector3(2.6f, 0.2f, 0.02f), "Batente");
            o.Caixa(Em(1.29f, 2.22f, 0f), new Vector3(0.02f, 0.2f, 2.6f), "Batente");
            o.Caixa(Em(-1.29f, 2.22f, 0f), new Vector3(0.02f, 0.2f, 2.6f), "Batente");
            return o.ParaMesh("Enfermaria");
        }

        // ------------------------------------------------------------------ a torre de vigia

        // os 4 postes de tora (Ø 0,25 m, 4,3 m) num quadrado de 2,2 m, a plataforma a 3,2 m com as vigas, o guarda-corpo de 1 m
        // (aberto na frente, onde a escada chega), as cruzes de reforço dos lados e a escada na frente: 13 degraus de 0,25 m de
        // subida e 0,3 m de piso, nas duas longarinas, com o corrimão
        static Mesh MalhaDaTorre()
        {
            var o = new MalhaDeObra(4096);
            const float p = PosteDaTorre, topo = AlturaDaPlataforma, corrimao = AlturaDaPlataforma + 1f;
            foreach (float x in new[] { -p, p })
                foreach (float z in new[] { -p, p })
                    o.Tubo(new Vector3(x, -0.3f, z), new Vector3(x, 4.3f, z), 0.125f, 8, (x > 0f) == (z > 0f) ? "Tronco" : "TroncoEscuro");
            // as cruzes de reforço (atrás e dos lados; a frente fica livre para a escada)
            o.Tubo(new Vector3(-p, 0.3f, -p), new Vector3(p, topo - 0.3f, -p), 0.05f, 6, "TroncoEscuro");
            o.Tubo(new Vector3(p, 0.3f, -p), new Vector3(-p, topo - 0.3f, -p), 0.05f, 6, "TroncoEscuro");
            o.Tubo(new Vector3(-p, 0.3f, -p), new Vector3(-p, topo - 0.3f, p), 0.05f, 6, "TroncoEscuro");
            o.Tubo(new Vector3(p, 0.3f, -p), new Vector3(p, topo - 0.3f, p), 0.05f, 6, "TroncoEscuro");
            // as vigas e a plataforma
            o.Caixa(Em(0f, topo - 0.16f, -p), new Vector3(2.4f, 0.14f, 0.12f), "TroncoEscuro");
            o.Caixa(Em(0f, topo - 0.16f, p), new Vector3(2.4f, 0.14f, 0.12f), "TroncoEscuro");
            o.Caixa(Em(0f, topo - 0.06f, 0f), new Vector3(2.4f, 0.12f, 2.4f), "MadeiraVelha");
            // o guarda-corpo: o de cima e o do meio, atrás, dos lados e nas duas pontas da frente (o vão da escada no meio)
            const float vao = LarguraDaEscada * 0.5f + 0.05f;
            foreach (float y in new[] { corrimao, topo + 0.5f })
            {
                o.Tubo(new Vector3(-p, y, -p), new Vector3(p, y, -p), 0.045f, 6, "Tronco");
                o.Tubo(new Vector3(-p, y, -p), new Vector3(-p, y, p), 0.045f, 6, "Tronco");
                o.Tubo(new Vector3(p, y, -p), new Vector3(p, y, p), 0.045f, 6, "Tronco");
                o.Tubo(new Vector3(-p, y, p), new Vector3(-vao, y, p), 0.045f, 6, "Tronco");
                o.Tubo(new Vector3(vao, y, p), new Vector3(p, y, p), 0.045f, 6, "Tronco");
            }
            o.Tubo(new Vector3(-vao, topo, p), new Vector3(-vao, corrimao + 0.05f, p), 0.05f, 6, "TroncoEscuro");
            o.Tubo(new Vector3(vao, topo, p), new Vector3(vao, corrimao + 0.05f, p), 0.05f, 6, "TroncoEscuro");
            // a escada: as longarinas, os degraus e o corrimão dos dois lados
            float pe = MeioDoDegrau(1) + PisoDoDegrau * 0.5f, meia = LarguraDaEscada * 0.5f + 0.03f;
            foreach (float x in new[] { -meia, meia })
            {
                // (10/12/2026) a longarina desce, na mesma inclinação, até 0,6 m abaixo do chão (os degraus enterrados)
                o.Tubo(new Vector3(x, -0.6f, pe + 0.6f * (pe - FrenteDaPlataforma) / topo), new Vector3(x, topo, FrenteDaPlataforma), 0.05f, 6, "TroncoEscuro");
                o.Tubo(new Vector3(x, 0.95f, pe - 0.1f), new Vector3(x, corrimao, FrenteDaPlataforma), 0.03f, 6, "Tronco");
                o.Tubo(new Vector3(x, 0f, pe - 0.1f), new Vector3(x, 0.95f, pe - 0.1f), 0.035f, 6, "Tronco");
            }
            for (int i = 1; i <= DegrausDaTorre; i++)
                o.Caixa(Em(0f, AlturaDoDegrau(i) - 0.025f, MeioDoDegrau(i)), new Vector3(LarguraDaEscada, 0.05f, PisoDoDegrau - 0.02f), i % 2 == 0 ? "Madeira" : "MadeiraVelha");
            for (int i = 1 - DegrausEnterrados; i <= 0; i++)
                o.Caixa(Em(0f, AlturaDoEnterrado(i) - 0.025f, MeioDoDegrau(i)), new Vector3(LarguraDaEscada, 0.05f, PisoDoDegrau - 0.02f), i % 2 == 0 ? "Madeira" : "MadeiraVelha");
            return o.ParaMesh("Torre de vigia");
        }

        // ------------------------------------------------------------------ o gerador

        // a caixa de 1,0 × 0,6 × 0,7 m cinza-esverdeada nos dois patins, a grade do motor, o painel, o escapamento, o tanque
        // vermelho em cima e o poste de 3 m com a luminária (a lâmpada acesa é o filho "Lampada", com a luz)
        static Mesh MalhaDoGerador()
        {
            var o = new MalhaDeObra(2048);
            o.Caixa(Em(0f, 0.025f, -0.22f), new Vector3(1.05f, 0.05f, 0.08f), "Poste");
            o.Caixa(Em(0f, 0.025f, 0.22f), new Vector3(1.05f, 0.05f, 0.08f), "Poste");
            o.Caixa(Em(0f, 0.4f, 0f), new Vector3(1f, 0.7f, 0.6f), "ParedeVerdeEscura");
            o.Caixa(Em(0.505f, 0.42f, 0f), new Vector3(0.02f, 0.36f, 0.42f), "Grade");
            o.Caixa(Em(-0.15f, 0.45f, 0.305f), new Vector3(0.32f, 0.2f, 0.02f), "Metal");
            o.Caixa(Em(-0.22f, 0.47f, 0.32f), new Vector3(0.05f, 0.05f, 0.02f), "JanelaAcesa");
            o.Tubo(new Vector3(-0.4f, 0.75f, -0.2f), new Vector3(-0.4f, 0.98f, -0.2f), 0.03f, 6, "FerrugemEscura");
            CaixaPintada(o, new Vector3(0.05f, 0.85f, 0f), new Vector3(0.6f, 0.2f, 0.42f), VermelhoVivo);
            o.Tubo(new Vector3(0.25f, 0.95f, 0.1f), new Vector3(0.25f, 1f, 0.1f), 0.04f, 8, "Cromo");
            // o cabo até o poste, o poste, o braço e a luminária com a lâmpada
            var l = LugarDaLampada;
            o.Tubo(new Vector3(0.5f, 0.6f, -0.2f), new Vector3(l.x - 0.04f, 0.6f, -0.2f), 0.015f, 4, "Saco");
            o.Tubo(new Vector3(l.x, 0f, -0.2f), new Vector3(l.x, 3f, -0.2f), 0.05f, 8, "Poste");
            o.Tubo(new Vector3(l.x, 2.95f, -0.2f), new Vector3(l.x, 2.95f, l.z), 0.03f, 6, "Poste");
            o.Caixa(Em(l.x, 2.9f, l.z), new Vector3(0.26f, 0.08f, 0.26f), "Metal");
            o.Caixa(Em(l.x, 2.845f, l.z), new Vector3(0.12f, 0.04f, 0.12f), "JanelaAcesa");
            return o.ParaMesh("Gerador");
        }

        // ------------------------------------------------------------------ os colisores (em cada máquina, no Montar)

        /// <summary>
        /// Os colisores compostos de cada construção do refúgio, no objeto dela (a mira acha a <see cref="ConstrucaoNaMira"/>
        /// dele). <paramref name="col"/> é a caixa que o Montar pôs (a malha inteira): ela vira a do corpo, ou sai (a torre).
        /// A bancada, o depósito e o gerador seguram (uma caixa; o gerador, mais o poste); a torre leva os postes, a plataforma,
        /// o guarda-corpo e um colisor por degrau (do chão até o piso dele: a escada é maciça por baixo); a horta e a
        /// enfermaria não seguram (gatilhos: na enfermaria, a maca e o armário, para a mira achar de baixo do toldo).
        /// </summary>
        static void ColisoresDoRefugio(Item tipo, GameObject go, BoxCollider col)
        {
            switch (tipo)
            {
                case Item.BancadaDeConserto:
                    Colisor(col, new Vector3(0f, 0.85f, -0.02f), new Vector3(1.66f, 1.7f, 0.94f), false);
                    break;
                case Item.Deposito:
                    Colisor(col, new Vector3(0f, 0.9f, 0f), new Vector3(2.06f, 1.8f, 0.62f), false);
                    break;
                case Item.Horta:
                    Colisor(col, new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 1f, 1.2f), true);
                    break;
                case Item.Enfermaria:
                    Colisor(col, new Vector3(MeioDaMaca.x, 0.4f, MeioDaMaca.z), new Vector3(1.95f, 0.8f, 0.75f), true);
                    Colisor(go.AddComponent<BoxCollider>(), new Vector3(MeioDoArmario.x, 0.7f, MeioDoArmario.z), new Vector3(0.62f, 1.4f, 0.42f), true);
                    break;
                case Item.TorreDeVigia:
                {
                    col.enabled = false;
                    const float p = PosteDaTorre, topo = AlturaDaPlataforma;
                    foreach (float x in new[] { -p, p })
                        foreach (float z in new[] { -p, p })
                            Colisor(go.AddComponent<BoxCollider>(), new Vector3(x, 2.15f, z), new Vector3(0.25f, 4.3f, 0.25f), false);
                    Colisor(go.AddComponent<BoxCollider>(), new Vector3(0f, topo - 0.06f, 0f), new Vector3(2.4f, 0.12f, 2.4f), false);
                    // o guarda-corpo (1 m acima da plataforma): atrás, dos lados e as duas pontas da frente
                    const float alto = 1f, meioDoCorpo = topo + alto * 0.5f, ponta = p - LarguraDaEscada * 0.5f - 0.05f;
                    Colisor(go.AddComponent<BoxCollider>(), new Vector3(0f, meioDoCorpo, -p), new Vector3(2.2f, alto, 0.08f), false);
                    Colisor(go.AddComponent<BoxCollider>(), new Vector3(-p, meioDoCorpo, 0f), new Vector3(0.08f, alto, 2.2f), false);
                    Colisor(go.AddComponent<BoxCollider>(), new Vector3(p, meioDoCorpo, 0f), new Vector3(0.08f, alto, 2.2f), false);
                    Colisor(go.AddComponent<BoxCollider>(), new Vector3(-p + ponta * 0.5f, meioDoCorpo, p), new Vector3(ponta, alto, 0.08f), false);
                    Colisor(go.AddComponent<BoxCollider>(), new Vector3(p - ponta * 0.5f, meioDoCorpo, p), new Vector3(ponta, alto, 0.08f), false);
                    for (int i = 1; i <= DegrausDaTorre; i++)
                    {
                        float h = AlturaDoDegrau(i);
                        Colisor(go.AddComponent<BoxCollider>(), new Vector3(0f, h * 0.5f, MeioDoDegrau(i)), new Vector3(LarguraDaEscada, h, PisoDoDegrau), false);
                    }
                    // (10/12/2026) os degraus enterrados: 0,3 m de bloco abaixo do topo de cada um
                    for (int i = 1 - DegrausEnterrados; i <= 0; i++)
                        Colisor(go.AddComponent<BoxCollider>(), new Vector3(0f, AlturaDoEnterrado(i) - 0.15f, MeioDoDegrau(i)), new Vector3(LarguraDaEscada, 0.3f, PisoDoDegrau), false);
                    break;
                }
                case Item.Gerador:
                    Colisor(col, new Vector3(0f, 0.5f, 0f), new Vector3(1.05f, 1f, 0.62f), false);
                    Colisor(go.AddComponent<BoxCollider>(), new Vector3(LugarDaLampada.x, 1.5f, -0.2f), new Vector3(0.12f, 3f, 0.12f), false);
                    break;
            }
        }

        static void Colisor(BoxCollider c, Vector3 centro, Vector3 tamanho, bool gatilho)
        {
            c.center = centro;
            c.size = tamanho;
            c.isTrigger = gatilho;
        }
    }
}
