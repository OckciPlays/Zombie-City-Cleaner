using System.Collections.Generic;
using UnityEngine;
using static ZombieCityCleaner.Mundo.FerramentasDoK3;

namespace ZombieCityCleaner.Mundo
{
    // (11/12/2026, a Parte C, lote 3: o módulo K3) O kit do Fort Crowley caído: os modelos em código da base militar (a cerca
    // dupla com a concertina, os rombos, o portão caído com a guarita, o posto de controle, as barracas médicas, as macas e os
    // sacos de corpos, a faixa da evacuação, os barracões, o hangar, o avião partido, o helicóptero, o tanque queimado, o galpão
    // de manutenção, o prédio do comando com a sala trancada, o depósito, as caixas de munição, os carros e as malas da fila, o
    // urubu, a placa do setor e o "CLEAR"), no estilo do kit da cidade, do kit da fazenda e do kit da cidadela: caixas,
    // cilindros e faces nas cores da Paleta (o atlas do materialDasCasas), sombreado plano. Funções puras: não usam nada da
    // cena, cada chamada só mexe na malha e na lista que recebe e devolve os triângulos que pôs, então rodam no Fazer do
    // montador (numa Task); só o Mesh (ParaMesh) é feito na thread principal. Os giros são feitos à mão (as FerramentasDoK3),
    // sem o Quaternion e o TRS (contas nativas da Unity): o kit roda até fora dela (o teste do rascunho conta os triângulos).

    /// <summary>
    /// Uma abertura de uma peça do kit (a porta trancada, a janela da sala): o meio, o tamanho (x = largura, y = altura,
    /// z = espessura) e o giro em volta do y, em graus, tudo no quadro da peça (antes do M), para o PortaTrancadaNaMira.Por e
    /// para a caixa do vidro.
    /// </summary>
    public struct AberturaDoKit
    {
        public Vector3 Meio;
        public Vector3 Tamanho;
        public float Giro;

        public AberturaDoKit(Vector3 meio, Vector3 tamanho, float giro = 0f) { Meio = meio; Tamanho = tamanho; Giro = giro; }
    }

    /// <summary>
    /// O kit do forte (o projeto do lote 3, seção 6.1). A assinatura comum: <c>X(vis, col, M, ..., r)</c>, com a malha onde
    /// desenhar, as caixas de colisão (pode ser null; o meio e o tamanho no quadro de saída, o giro em graus em volta do y, já
    /// somado ao giro de M: toda colisão é caixa girada só em y, como o MontadorDeLugar faz) e a matriz da peça (só posição e
    /// giro, sem escala). Cada função devolve os triângulos que pôs. Nas coordenadas de cada peça: o chão em y = 0, a frente em
    /// -z (o lado de fora da cerca e do portão, a cara das placas, a boca do hangar, o nariz do avião e do tanque). O sorteio
    /// 'r' null usa um fixo. Cada "abrigo" é o retângulo do chão coberto (x, z no quadro da peça), para a AreaInterna e os
    /// pontos de dia das vagas: o teto dele tem caixa de colisão (a sombra).
    /// </summary>
    public static class KitDoForte
    {
        // ------------------------------------------------------------------ as medidas que os outros módulos leem

        /// <summary>A cerca: a altura do alambrado, o braço inclinado para fora (o comprimento de cada perna), o passo dos pontos (m).</summary>
        public const float AlturaDaCerca = 3.2f, BracoDaCerca = 0.42f, PassoDaCerca = 3f;
        /// <summary>O maior comprimento de uma caixa de colisão da cerca (m) e o quanto ela entra no chão.</summary>
        public const float CaixaDaCerca = 9f, CercaEnterrada = 0.6f;
        /// <summary>A concertina: o raio da do topo e da do chão, e o quanto a do chão fica para fora da cerca (m).</summary>
        public const float RaioDaConcertina = 0.34f, RaioDaConcertinaDoChao = 0.42f, ConcertinaDoChaoFora = 1.5f;
        /// <summary>O vão livre do portão (m) e o lado dos pilares.</summary>
        public const float VaoDoPortao = 9f, PilarDoPortao = 1f;
        /// <summary>A barraca médica: largura (x) × comprimento (z), o beiral e a cumeeira.</summary>
        public const float LarguraDaBarraca = 6f, ComprimentoDaBarraca = 10f, BeiralDaBarraca = 1.9f, CumeeiraDaBarraca = 3.2f;
        /// <summary>O barracão: comprimento (x) × largura (z), a parede e a cumeeira; as portas da frente em x = ±PortaDoBarracao.</summary>
        public const float ComprimentoDoBarracao = 30f, LarguraDoBarracao = 9f, ParedeDoBarracao = 3.2f, CumeeiraDoBarracao = 4.8f, PortaDoBarracao = 11f;
        /// <summary>O hangar: a boca (x), o fundo (z) e a altura do arco.</summary>
        public const float BocaDoHangar = 40f, FundoDoHangar = 30f, AlturaDoHangar = 12f;
        /// <summary>O galpão de manutenção e o depósito: largura (x) × fundo (z).</summary>
        public const float LarguraDoGalpao = 24f, FundoDoGalpao = 12f;
        /// <summary>O prédio do comando: largura (x) × fundo (z) × a altura das paredes.</summary>
        public const float LarguraDoComando = 20f, FundoDoComando = 12f, AlturaDoComando = 3.4f;
        /// <summary>A caixa de munição: largura (x) × altura (y) × fundo (z).</summary>
        public static readonly Vector3 TamanhoDaCaixaDeMunicao = new Vector3(0.75f, 0.32f, 0.4f);
        /// <summary>O pallet: 1,2 × 0,14 × 1,0 m.</summary>
        public static readonly Vector3 TamanhoDoPallet = new Vector3(1.2f, 0.14f, 1.0f);
        /// <summary>A placa do setor (o meio da frente da placa) e onde o "CLEAR" vai por cima dela, no quadro da placa (com o giro em z).</summary>
        public static readonly Vector3 FrenteDaPlacaDoSetor = new Vector3(0f, 1.9f, -0.05f), ClearNaPlaca = new Vector3(0.05f, 1.72f, -0.075f);
        public const float GiroDoClearNaPlaca = 9f;
        /// <summary>O bilhete no painel do carro da fila (no quadro do carro, a frente em -z): o meio do painel, por dentro do para-brisa.</summary>
        public static readonly Vector3 PainelDoCarro = new Vector3(0.35f, 1.05f, -0.75f);
        /// <summary>O meio da mala no chão (para o PontoDeCaixa das 3 que abrem), no quadro dela.</summary>
        public static readonly Vector3 MeioDaMala = new Vector3(0f, 0.13f, 0f);

        static readonly string[] CoresDosCarros = { "CarroVinho", "CarroCinza", "CarroBranco", "CarroBege", "CarroAzul" };
        static readonly string[] CoresDasMalas = { "PlasticoPreto", "CarroAzul", "CarroVinho", "CarroVerde", "Papelao" };
        static readonly string[] CoresDasRoupas = { "PlacaBranca", "CarroAzul", "CarroVinho", "PlacaAmarela", "CarroBege", "CarroVerde" };

        // ------------------------------------------------------------------ a cerca

        // a distância de cada ponto desde o primeiro (só no plano)
        static float[] Distancias(IList<Vector3> p)
        {
            var s = new float[p.Count];
            for (int i = 1; i < p.Count; i++)
            {
                var d = p[i] - p[i - 1];
                s[i] = s[i - 1] + new Vector2(d.x, d.z).magnitude;
            }
            return s;
        }

        // o lado de fora do trecho i (a direita de quem anda de p[i] para p[i+1]), no plano
        static Vector3 ForaDoTrecho(IList<Vector3> p, int i)
        {
            var d = p[i + 1] - p[i];
            var f = new Vector3(d.z, 0f, -d.x);
            return f.sqrMagnitude > 1e-8f ? f.normalized : Vector3.right;
        }

        static Vector3 ForaDoPonto(IList<Vector3> p, int i)
        {
            if (i == 0) return ForaDoTrecho(p, 0);
            if (i == p.Count - 1) return ForaDoTrecho(p, i - 1);
            var f = ForaDoTrecho(p, i - 1) + ForaDoTrecho(p, i);
            return f.sqrMagnitude > 1e-8f ? f.normalized : ForaDoTrecho(p, i);
        }

        static bool NoVao(float s0, float s1, float vaoDe, float vaoAte) => vaoAte > vaoDe && s1 > vaoDe && s0 < vaoAte;

        /// <summary>
        /// O alambrado de 3,2 m pelos pontos dados (no quadro de M, um a cada ~3 m, já com a altura do chão: a malha segue o morro).
        /// O lado de fora é a direita de quem anda do primeiro ao último: num contorno fechado, a ordem tem de ser a ANTI-horária
        /// vista de cima (a gota da seção 7.1 vem no sentido horário: o montador a percorre ao contrário). Postes de metal (enterrados 0,3 m), a tela de grade nos dois lados, o tubo de cima, o
        /// braço inclinado para fora com 2 fios. O vão [vaoDe, vaoAte] (metros ao longo da linha; -1: sem vão) fica sem tela e sem
        /// caixa: é o rombo. Colisão: uma caixa a cada ≤ 9 m (quebra também onde a linha vira mais de 4°), do chão mais baixo do
        /// trecho - 0,6 m até o mais alto + 3,2 m (nem vão por baixo nem degrau no morro). Teto: 1.400 por 110 m.
        /// </summary>
        public static int Cerca(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, IList<Vector3> pontos,
                                System.Random r = null, float vaoDe = -1f, float vaoAte = -1f)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            int n = pontos?.Count ?? 0;
            if (n < 2) return 0;
            var s = Distancias(pontos);
            var up = Vector3.up;
            // os postes
            for (int i = 0; i < n; i++)
            {
                bool antes = i > 0 && !NoVao(s[i - 1], s[i], vaoDe, vaoAte), depois = i < n - 1 && !NoVao(s[i], s[i + 1], vaoDe, vaoAte);
                if (!antes && !depois) continue;
                var p = pontos[i];
                var fora = ForaDoPonto(pontos, i);
                var lado = Vector3.Cross(up, fora);
                var pe = p - up * 0.3f;
                var topo = p + up * AlturaDaCerca + fora * Entre(r, -0.04f, 0.04f) + lado * Entre(r, -0.03f, 0.03f);
                Viga(vis, M, pe, topo, 0.07f, 0.07f, "Metal");
                var ponta = topo + (fora + up) * BracoDaCerca;
                Fita(vis, M, topo, ponta, lado, 0.05f, "Metal");
            }
            // a tela, o tubo de cima e os fios do braço
            for (int i = 0; i < n - 1; i++)
            {
                if (NoVao(s[i], s[i + 1], vaoDe, vaoAte)) continue;
                Vector3 a = pontos[i], b = pontos[i + 1];
                var fora = ForaDoTrecho(pontos, i);
                QuadD(vis, M, a - up * 0.1f, b - up * 0.1f, b + up * (AlturaDaCerca - 0.15f), a + up * (AlturaDaCerca - 0.15f), fora, "Grade");
                Fita(vis, M, a + up * (AlturaDaCerca - 0.1f), b + up * (AlturaDaCerca - 0.1f), up, 0.06f, "Metal");
                foreach (float t in new[] { 0.55f, 1f })
                {
                    var o = up * (AlturaDaCerca + BracoDaCerca * t) + fora * (BracoDaCerca * t);
                    Fita(vis, M, a + o, b + o, up - fora, 0.025f, "Ferrugem");
                }
            }
            // as caixas: trechos seguidos fora do vão, de até 9 m, quebrando onde a linha vira
            if (col != null)
            {
                int j = 0;
                while (j < n - 1)
                {
                    if (NoVao(s[j], s[j + 1], vaoDe, vaoAte)) { j++; continue; }
                    var d0 = DirecaoNoPlano(pontos[j], pontos[j + 1]);
                    int k = j + 1;
                    while (k < n - 1 && !NoVao(s[k], s[k + 1], vaoDe, vaoAte) && s[k + 1] - s[j] <= CaixaDaCerca + 0.01f &&
                           Vector3.Dot(d0, DirecaoNoPlano(pontos[k], pontos[k + 1])) > 0.9975f)
                        k++;
                    CaixaDaCercaDe(col, M, pontos, j, k);
                    j = k;
                }
            }
            return vis.Triangulos - t0;
        }

        static Vector3 DirecaoNoPlano(Vector3 a, Vector3 b)
        {
            var d = new Vector3(b.x - a.x, 0f, b.z - a.z);
            return d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.forward;
        }

        // a caixa do trecho de p[j] a p[k]: do chão mais baixo - 0,6 m ao mais alto + 3,2 m
        static void CaixaDaCercaDe(List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, IList<Vector3> p, int j, int k)
        {
            float baixo = float.MaxValue, alto = float.MinValue;
            for (int i = j; i <= k; i++) { baixo = Mathf.Min(baixo, p[i].y); alto = Mathf.Max(alto, p[i].y); }
            Vector3 a = p[j], b = p[k];
            var d = new Vector3(b.x - a.x, 0f, b.z - a.z);
            float comp = d.magnitude;
            if (comp < 0.05f) return;
            float y0 = baixo - CercaEnterrada, y1 = alto + AlturaDaCerca;
            var meio = new Vector3((a.x + b.x) * 0.5f, (y0 + y1) * 0.5f, (a.z + b.z) * 0.5f);
            Colide(col, M, meio, new Vector3(comp + 0.1f, y1 - y0, 0.3f), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f);
        }

        /// <summary>
        /// A concertina pelos mesmos pontos da cerca: a do topo, no braço (a espiral de lâminas, 6 por volta a cada 0,75 m), e a do
        /// chão, 1,5 m para fora (6 por volta a cada 1 m), se 'comChao'. Cada lâmina é um triângulo virado para fora da espiral
        /// (de perto, a metade da frente de cada volta: o arame farpado). Sem colisão (a do chão machuca no jogo, não trava).
        /// O vão é o da <see cref="Cerca"/>. Teto: 1.600 por 110 m (as duas).
        /// </summary>
        public static int Concertina(MalhaDeObra vis, Matrix4x4 M, IList<Vector3> pontos, System.Random r = null, bool comChao = true,
                                     float vaoDe = -1f, float vaoAte = -1f)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            if (pontos == null || pontos.Count < 2) return 0;
            var s = Distancias(pontos);
            float c = AlturaDaCerca + BracoDaCerca;
            Espiral(vis, M, pontos, s, BracoDaCerca, c - 0.05f, RaioDaConcertina, 0.75f, 6, Entre(r, 0f, 6.28f), vaoDe, vaoAte, "Metal");
            if (comChao)
                Espiral(vis, M, pontos, s, ConcertinaDoChaoFora, RaioDaConcertinaDoChao - 0.05f, RaioDaConcertinaDoChao, 1f, 6, Entre(r, 0f, 6.28f), vaoDe, vaoAte, "Ferrugem");
            return vis.Triangulos - t0;
        }

        // a espiral de lâminas ao longo da linha: o centro a 'fora' m para fora e 'alto' m acima de cada ponto
        static void Espiral(MalhaDeObra vis, Matrix4x4 M, IList<Vector3> p, float[] s, float fora, float alto, float raio, float passo, int lados,
                            float fase, float vaoDe, float vaoAte, Cor cor)
        {
            float total = s[s.Length - 1];
            float ds = passo / lados;
            int i = 0;
            Vector3 Ponto(float t, out Vector3 radial)
            {
                while (i < p.Count - 2 && s[i + 1] < t) i++;
                float L = Mathf.Max(1e-4f, s[i + 1] - s[i]);
                float f = Mathf.Clamp01((t - s[i]) / L);
                var q = Vector3.Lerp(p[i], p[i + 1], f);
                var fo = ForaDoTrecho(p, i);
                float ang = fase + t / passo * Mathf.PI * 2f;
                radial = fo * Mathf.Cos(ang) + Vector3.up * Mathf.Sin(ang);
                return q + fo * fora + Vector3.up * alto + radial * raio;
            }
            var tri = new Vector3[3];
            for (float t = 0f; t + ds <= total + 1e-3f; t += ds)
            {
                if (NoVao(t, t + ds, vaoDe, vaoAte)) continue;
                var a = Ponto(t, out var ra);
                var b = Ponto(Mathf.Min(total, t + ds), out var rb);
                var dentro = a - ra * 0.07f;
                tri[0] = M.MultiplyPoint3x4(a); tri[1] = M.MultiplyPoint3x4(b); tri[2] = M.MultiplyPoint3x4(dentro);
                vis.Face(tri, M.MultiplyVector((ra + rb) * 0.5f), cor);
            }
        }

        /// <summary>
        /// O rombo: o pedaço de cerca caído para dentro (+z), a tela torta no chão, os 2 postes da beira tortos, o tubo de cima
        /// partido e a concertina solta no chão. No quadro do rombo: o vão de x = -largura/2 a +largura/2 na linha da cerca (z = 0),
        /// o lado de fora em -z. Sem colisão: é o vão. Teto: 600.
        /// </summary>
        public static int Rombo(MalhaDeObra vis, Matrix4x4 M, float largura, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float w = Mathf.Clamp(largura, 2f, 14f), h = w * 0.5f;
            // os postes da beira, tortos para dentro
            foreach (int lado in new[] { -1, 1 })
            {
                var pe = V(lado * h, -0.3f, 0f);
                var topo = V(lado * (h + Entre(r, -0.2f, 0.1f)), AlturaDaCerca - Entre(r, 0.2f, 0.6f), Entre(r, 0.8f, 1.6f));
                Viga(vis, M, pe, topo, 0.07f, 0.07f, "Metal");
                // a tela rasgada pendurada no poste
                QuadD(vis, M, pe + V(-lado * 0.05f, 0.4f, 0f), pe + V(-lado * 0.6f, 0.3f, 0.2f), topo + V(-lado * 0.7f, -0.5f, 0.1f), topo + V(-lado * 0.05f, -0.1f, 0f), Vector3.back, "Grade");
            }
            // a tela caída: 3 pedaços tortos deitados para dentro
            int pedacos = 3;
            float x = -h + 0.3f;
            for (int k = 0; k < pedacos; k++)
            {
                float lw = (w - 0.6f) / pedacos;
                float ang = Entre(r, 8f, 22f), alto = AlturaDaCerca - Entre(r, 0.2f, 0.8f);
                float z1 = alto * Mathf.Cos(ang * Mathf.Deg2Rad), y1 = alto * Mathf.Sin(ang * Mathf.Deg2Rad);
                float z0 = Entre(r, 0.05f, 0.4f);
                QuadD(vis, M, V(x, 0.03f, z0), V(x + lw, 0.03f, z0), V(x + lw, y1, z0 + z1), V(x, y1, z0 + z1), Vector3.up, "Grade");
                // o tubo de cima, partido, na ponta do pedaço
                Viga(vis, M, V(x, y1 + 0.03f, z0 + z1), V(x + lw * Entre(r, 0.7f, 1f), y1 + 0.05f, z0 + z1 + Entre(r, -0.3f, 0.3f)), 0.06f, 0.06f, "Metal");
                x += lw;
            }
            // um poste do meio caído
            Viga(vis, M, V(Entre(r, -h * 0.5f, h * 0.5f), 0.05f, 0.2f), V(Entre(r, -h * 0.5f, h * 0.5f), 0.12f, AlturaDaCerca - 0.3f), 0.07f, 0.07f, "Metal");
            // a concertina solta: duas voltas largas no chão, de um lado ao outro
            var pts = new List<Vector3>();
            for (float t = -h - 0.5f; t <= h + 0.5f; t += 0.6f) pts.Add(V(t, 0f, Entre(r, -0.6f, 0.4f)));
            if (pts.Count >= 2)
            {
                var s = Distancias(pts);
                Espiral(vis, M, pts, s, 0f, 0.38f, 0.4f, 1.1f, 5, Entre(r, 0f, 6.28f), -1f, -1f, "Ferrugem");
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o portão e o posto de controle

        /// <summary>
        /// O portão caído: os 2 pilares de concreto (o vão de 9 m livre entre eles, x de -4,5 a 4,5), a guarita (2,6 × 2,6 m, do
        /// lado de dentro à direita, com a porta virada para o vão), uma folha caída no chão para dentro, a outra aberta torta
        /// (encostada no pilar esquerdo, para dentro) e a placa "FORT CROWLEY / AUTHORIZED PERSONNEL ONLY" do lado de fora, à
        /// esquerda. O lado de fora em -z. Colisão: os pilares, a guarita (paredes e laje), a folha aberta, os postes da placa.
        /// Teto: 3.000.
        /// </summary>
        public static int PortaoCaido(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = VaoDoPortao * 0.5f + PilarDoPortao * 0.5f;
            // os pilares
            foreach (int lado in new[] { -1, 1 })
            {
                var c = V(lado * hx, 0f, 0f);
                Bloco(vis, M, c + V(0f, 2.1f, 0f), V(PilarDoPortao, 4.2f, PilarDoPortao), "Concreto");
                Bloco(vis, M, c + V(0f, 4.32f, 0f), V(1.2f, 0.24f, 1.2f), "ConcretoClaro");
                Bloco(vis, M, c + V(0f, 0.15f, 0f), V(1.15f, 0.3f, 1.15f), "ConcretoClaro");
                // o refletor em cima, torto
                BlocoG(vis, M, c + V(0f, 4.62f, -0.2f), 25f, Entre(r, -30f, 30f), 0f, V(0.5f, 0.32f, 0.3f), "Metal");
                Quad(vis, M * Em(c + V(0f, 4.62f, -0.2f), 25f, 0f, 0f), V(-0.2f, -0.12f, -0.151f), V(0.2f, -0.12f, -0.151f), V(0.2f, 0.12f, -0.151f), V(-0.2f, 0.12f, -0.151f), Vector3.back, "Vidro");
                // as dobradiças e o pedaço da cerca que encosta
                Bloco(vis, M, c + V(-lado * 0.55f, 0.6f, 0f), V(0.1f, 0.15f, 0.15f), "Ferrugem");
                Bloco(vis, M, c + V(-lado * 0.55f, 2.4f, 0f), V(0.1f, 0.15f, 0.15f), "Ferrugem");
                Colide(col, M, c + V(0f, 2.2f, 0f), V(PilarDoPortao, 4.4f, PilarDoPortao));
            }
            // a folha caída (deitada para dentro, à direita) e a aberta (à esquerda, girada para dentro)
            FolhaDoPortao(vis, M * Em(V(0.4f, 0.06f, Entre(r, 0.4f, 0.9f)), -88f, Entre(r, -8f, 8f), 0f), r, true);
            float giroAberta = -96f + Entre(r, -6f, 6f);
            var dobra = V(-VaoDoPortao * 0.5f, 0.05f, 0.1f);
            FolhaDoPortao(vis, M * Em(dobra, Entre(r, -3f, 3f), giroAberta, Entre(r, 2f, 5f)), r, false);
            {
                var dir = GiroY(giroAberta).MultiplyVector(Vector3.right);
                Colide(col, M, dobra + dir * 2.2f + V(0f, 1.3f, 0f), V(4.4f, 2.6f, 0.15f), giroAberta);
            }
            // a guarita (do lado de dentro, à direita): a porta no lado -x (o vão), as janelas na frente e no lado
            var g = V(hx + 2.9f, 0f, 2.2f);
            const float gl = 2.6f, ga = 2.8f, ge = 0.15f;
            Bloco(vis, M, g + V(0f, 0.08f, 0f), V(gl + 0.2f, 0.16f, gl + 0.2f), "Concreto");
            // as paredes: o fundo (+x) e o +z inteiros; a frente (-z) com a janela; o -x com a porta
            Parede(vis, col, M, g + V(gl * 0.5f - ge * 0.5f, 0f, 0f), gl, ga, ge, 90f, "ConcretoClaro", -1f, 0f, 0f, 0f);
            Parede(vis, col, M, g + V(0f, 0f, gl * 0.5f - ge * 0.5f), gl, ga, ge, 0f, "ConcretoClaro", -1f, 0f, 0f, 0f);
            Parede(vis, col, M, g + V(0f, 0f, -gl * 0.5f + ge * 0.5f), gl, ga, ge, 0f, "ConcretoClaro", 0f, 1.6f, 1.0f, 2.1f);
            Parede(vis, col, M, g + V(-gl * 0.5f + ge * 0.5f, 0f, 0f), gl, ga, ge, 90f, "ConcretoClaro", -0.3f, 0.9f, 0f, 2.1f, porta: true);
            // o vidro da janela da frente, quebrado (meio vidro)
            Quad(vis, M, g + V(-0.8f, 1.0f, -gl * 0.5f + 0.06f), g + V(0.1f, 1.0f, -gl * 0.5f + 0.06f), g + V(0.1f, 1.9f, -gl * 0.5f + 0.06f), g + V(-0.8f, 1.5f, -gl * 0.5f + 0.06f), Vector3.back, "Vidro");
            // a laje com beiral
            Bloco(vis, M, g + V(0f, ga + 0.1f, 0f), V(gl + 0.6f, 0.2f, gl + 0.6f), "Concreto");
            Colide(col, M, g + V(0f, ga + 0.1f, 0f), V(gl + 0.6f, 0.2f, gl + 0.6f));
            // a mesinha e o rádio quebrado dentro
            Bloco(vis, M, g + V(0.6f, 0.85f, -0.6f), V(0.9f, 0.06f, 0.5f), "Madeira");
            Bloco(vis, M, g + V(0.6f, 0.42f, -0.6f), V(0.8f, 0.84f, 0.4f), "MadeiraVelha");
            Bloco(vis, M, g + V(0.7f, 1.0f, -0.6f), V(0.35f, 0.24f, 0.22f), "PlasticoPreto");
            // a placa do lado de fora, à esquerda: "FORT CROWLEY" / "AUTHORIZED PERSONNEL ONLY"
            var pl = V(-hx - 3.6f, 0f, -1.4f);
            foreach (int lado in new[] { -1, 1 })
            {
                Bloco(vis, M, pl + V(lado * 1.5f, 1.45f, 0.06f), V(0.1f, 2.9f, 0.1f), "Metal");
                Colide(col, M, pl + V(lado * 1.5f, 1.45f, 0.06f), V(0.12f, 2.9f, 0.12f));
            }
            Bloco(vis, M, pl + V(0f, 2.3f, 0f), V(3.6f, 1.25f, 0.06f), "PlacaBranca");
            Quad(vis, M, pl + V(-1.8f, 2.76f, -0.031f), pl + V(1.8f, 2.76f, -0.031f), pl + V(1.8f, 2.92f, -0.031f), pl + V(-1.8f, 2.92f, -0.031f), Vector3.back, "PlacaVermelha");
            Letreiro(vis, M, "FORT CROWLEY", pl + V(0f, 2.3f, -0.031f), Vector3.right, Vector3.back, 0.36f, "CarroVerde");
            Letreiro(vis, M, "AUTHORIZED PERSONNEL ONLY", pl + V(0f, 1.88f, -0.031f), Vector3.right, Vector3.back, 0.15f, "PlacaVermelha");
            // a ferrugem escorrendo da placa e um furo de bala grande
            Quad(vis, M, pl + V(0.9f, 1.68f, -0.032f), pl + V(1.0f, 1.68f, -0.032f), pl + V(1.0f, 2.2f, -0.032f), pl + V(0.9f, 2.2f, -0.032f), Vector3.back, "Ferrugem");
            // os sacos de areia em volta da guarita, do lado de fora
            SacosDeAreia(vis, col, M * Em(g + V(0f, 0f, -gl * 0.5f - 0.7f), 0f), 8, r);
            return vis.Triangulos - t0;
        }

        // uma folha do portão (4,4 × 2,6 m: o quadro de tubos, a diagonal, a tela), com a dobradiça na origem e a folha em +x
        static void FolhaDoPortao(MalhaDeObra vis, Matrix4x4 F, System.Random r, bool caida)
        {
            const float w = 4.4f, h = 2.6f, t = 0.08f;
            Viga(vis, F, V(0f, 0f, 0f), V(0f, h, 0f), t, t, "Metal");
            Viga(vis, F, V(w, 0f, 0f), V(w, h, 0f), t, t, "Metal");
            Viga(vis, F, V(0f, h, 0f), V(w, h, 0f), t, t, "Metal");
            Viga(vis, F, V(0f, 0.1f, 0f), V(w, 0.1f, 0f), t, t, "Metal");
            Viga(vis, F, V(0f, 0.1f, 0f), V(w, h, 0f), t * 0.8f, t * 0.8f, "Ferrugem");
            QuadD(vis, F, V(0.04f, 0.1f, 0f), V(w - 0.04f, 0.1f, 0f), V(w - 0.04f, h, 0f), V(0.04f, h, 0f), Vector3.back, "Grade");
            if (!caida)
                // a placa amarela de "PARE" pendurada torta na aberta
                BlocoG(vis, F, V(w * 0.5f, 1.4f, -0.06f), 0f, 0f, 7f, V(0.9f, 0.5f, 0.02f), "PlacaAmarela");
        }

        // uma parede de 'comp' × 'alto' × 'esp' com o meio do pé em 'pe' (girada 'giro' em y; 0: ao longo de x), com um vão de
        // 'vaoX' de largura (centro a 'vaoMeio' do meio da parede; vaoX = 0: sem vão), do y 'vaoDe' ao 'vaoAte' (a janela ou a
        // porta). Os pedaços são caixas (com colisão se 'col' não for null). 'porta': o vão vai até o chão.
        static void Parede(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector3 pe, float comp, float alto, float esp,
                           float giro, Cor cor, float vaoMeio, float vaoX, float vaoDe, float vaoAte, bool porta = false)
        {
            var G = M * Em(pe, giro);
            void Peca(float x0, float x1, float y0, float y1)
            {
                if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) return;
                var meio = V((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
                var tam = V(x1 - x0, y1 - y0, esp);
                Bloco(vis, G, meio, tam, cor);
                Colide(col, G, meio, tam);
            }
            float h = comp * 0.5f;
            if (vaoX <= 0f) { Peca(-h, h, 0f, alto); return; }
            float a = vaoMeio - vaoX * 0.5f, b = vaoMeio + vaoX * 0.5f;
            if (porta) vaoDe = 0f;
            Peca(-h, a, 0f, alto);
            Peca(b, h, 0f, alto);
            Peca(a, b, 0f, vaoDe);
            Peca(a, b, vaoAte, alto);
        }

        /// <summary>
        /// A cancela do posto de controle: o poste com o contrapeso e o braço de 4,5 m listrado (vermelho e branco), aberto
        /// (levantado a ~80°) ou fechado (deitado em +x a 1 m). Colisão: o poste; fechada, também o braço. Teto: 200.
        /// </summary>
        public static int Cancela(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, bool aberta, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            Bloco(vis, M, V(0f, 0.55f, 0f), V(0.3f, 1.1f, 0.3f), "PlacaAmarela");
            Bloco(vis, M, V(0f, 0.05f, 0f), V(0.5f, 0.1f, 0.5f), "Concreto");
            Colide(col, M, V(0f, 0.55f, 0f), V(0.3f, 1.1f, 0.3f));
            float ang = aberta ? Entre(r, 74f, 84f) : Entre(r, -1f, 1f);
            var B = M * Em(V(0f, 1.0f, 0f), 0f, 0f, ang);
            Bloco(vis, B, V(-0.45f, 0f, 0f), V(0.5f, 0.22f, 0.22f), "Concreto");   // o contrapeso
            for (int k = 0; k < 5; k++)
                Bloco(vis, B, V(0.2f + 0.9f * k + 0.45f, 0f, 0f), V(0.9f, 0.1f, 0.1f), k % 2 == 0 ? "PlacaVermelha" : "PlacaBranca");
            if (!aberta) Colide(col, M, V(2.45f, 1.0f, 0f), V(4.5f, 0.2f, 0.15f));
            return vis.Triangulos - t0;
        }

        /// <summary>A barreira New Jersey: 3 m (ao longo de x) × 0,6 × 0,81 m de concreto, com a faixa amarela. 1 caixa. Teto: 60.</summary>
        public static int BarreiraJersey(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var perfil = new[] { new Vector2(-0.3f, 0f), new Vector2(0.3f, 0f), new Vector2(0.3f, 0.08f), new Vector2(0.1f, 0.33f),
                                 new Vector2(0.08f, 0.81f), new Vector2(-0.08f, 0.81f), new Vector2(-0.1f, 0.33f), new Vector2(-0.3f, 0.08f) };
            PrismaX(vis, M, perfil, -1.5f, 1.5f, r.Next(3) == 0 ? "Concreto" : "ConcretoClaro");
            Quad(vis, M, V(-1.2f, 0.5f, -0.096f), V(1.2f, 0.5f, -0.096f), V(1.2f, 0.62f, -0.093f), V(-1.2f, 0.62f, -0.093f), V(0f, 0.04f, -1f), "PlacaAmarela");
            Colide(col, M, V(0f, 0.4f, 0f), V(3f, 0.81f, 0.6f));
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// Os sacos de areia: 'n' sacos (0,6 × 0,15 × 0,35 m, de lona verde e de areia), em fiadas de 4 desencontradas, ao longo
        /// de x a partir do meio. 1 caixa para a pilha. Teto: 40 por saco.
        /// </summary>
        public static int SacosDeAreia(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, int n, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            n = Mathf.Max(0, n);
            const int porFiada = 4;
            int fiadas = (n + porFiada - 1) / porFiada;
            for (int k = 0; k < n; k++)
            {
                int f = k / porFiada, i = k % porFiada;
                float x = (i - (porFiada - 1) * 0.5f) * 0.6f + (f % 2 == 1 ? 0.3f : 0f);
                var c = V(x, 0.075f + f * 0.15f, Entre(r, -0.03f, 0.03f));
                var S = M * Em(c, 0f, Entre(r, -6f, 6f), 0f);
                string cor = r.Next(3) == 0 ? "SacoVerde" : (r.Next(2) == 0 ? "Papelao" : "CarroBege");
                Bloco(vis, S, Vector3.zero, V(0.58f, 0.13f, 0.34f), cor);
                Bloco(vis, S, V(0f, 0.07f, 0f), V(0.46f, 0.03f, 0.26f), cor);
            }
            if (n > 0)
            {
                float larg = Mathf.Min(n, porFiada) * 0.6f + (fiadas > 1 ? 0.3f : 0f);
                Colide(col, M, V(fiadas > 1 ? 0.15f : 0f, fiadas * 0.075f, 0f), V(larg, fiadas * 0.15f, 0.38f));
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o setor 1: a triagem

        /// <summary>
        /// A barraca médica: 6 × 10 m (x × z), de lona branca com a cruz vermelha no telhado e na empena da frente; o beiral a
        /// 1,9 m, a cumeeira a 3,2 m; a frente (-z) aberta embaixo do triângulo, o lado +x caído no chão (a lona deitada para
        /// fora). Colisão: a laje da sombra logo acima da cumeeira, a parede -x, a empena dos fundos. 'abrigo': o chão coberto.
        /// Teto: 400.
        /// </summary>
        public static int BarracaMedica(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, out Rect abrigo, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = LarguraDaBarraca * 0.5f, hz = ComprimentoDaBarraca * 0.5f, be = BeiralDaBarraca, cu = CumeeiraDaBarraca;
            float cai = Entre(r, -0.15f, 0.05f);   // a cumeeira um pouco caída
            // o telhado (as 2 águas, por fora e por dentro)
            QuadD(vis, M, V(-hx, be, -hz), V(0f, cu + cai, -hz), V(0f, cu + cai, hz), V(-hx, be, hz), V(-1f, 2f, 0f), "PlacaBranca");
            QuadD(vis, M, V(hx, be - 0.2f, -hz), V(0f, cu + cai, -hz), V(0f, cu + cai, hz), V(hx, be - 0.2f, hz), V(1f, 2f, 0f), "PlacaBranca");
            // a parede -x de pé; a +x caída para fora
            QuadD(vis, M, V(-hx, 0f, -hz), V(-hx, be, -hz), V(-hx, be, hz), V(-hx, 0f, hz), Vector3.left, "PlacaBranca");
            QuadD(vis, M, V(hx, be - 0.2f, -hz + 0.3f), V(hx + be - 0.3f, 0.04f, -hz + 0.5f), V(hx + be - 0.3f, 0.04f, hz - 0.2f), V(hx, be - 0.2f, hz - 0.1f), Vector3.up, "PlacaBranca");
            // as empenas: a dos fundos inteira, a da frente só o triângulo de cima
            QuadD(vis, M, V(-hx, 0f, hz), V(hx, 0f, hz), V(hx, be - 0.2f, hz), V(-hx, be, hz), Vector3.forward, "PlacaBranca");
            TriD(vis, M, V(-hx, be, hz), V(hx, be - 0.2f, hz), V(0f, cu + cai, hz), Vector3.forward, "PlacaBranca");
            TriD(vis, M, V(-hx, be, -hz), V(hx, be - 0.2f, -hz), V(0f, cu + cai, -hz), Vector3.back, "PlacaBranca");
            // as cruzes: nas 2 águas e na empena da frente
            foreach (int lado in new[] { -1, 1 })
            {
                float yb = lado < 0 ? be : be - 0.2f;
                var meio = V(lado * hx * 0.5f, (yb + cu + cai) * 0.5f, 0f);
                var n = V(lado * (cu + cai - yb), hx, 0f).normalized;
                var subida = V(-lado * hx, cu + cai - yb, 0f).normalized;
                Cruz(vis, M, meio + n * 0.02f, Vector3.forward, subida, n, 1.6f, "PlacaVermelha");
            }
            Cruz(vis, M, V(0f, be + 0.45f, -hz - 0.02f), Vector3.right, Vector3.up, Vector3.back, 0.7f, "PlacaVermelha");
            // os mastros e as cordas dos espeques
            foreach (float z in new[] { -hz + 0.1f, 0f, hz - 0.1f })
                Viga(vis, M, V(0f, 0f, z), V(0f, cu + cai, z), 0.06f, 0.06f, "Metal");
            foreach (float z in new[] { -hz + 0.5f, hz - 0.5f })
                Fita(vis, M, V(-hx, be, z), V(-hx - 1.4f, 0f, z), Vector3.forward, 0.02f, "Papelao");
            // as caixas: a laje da sombra, a parede de pé e a empena dos fundos
            Colide(col, M, V(0f, cu + 0.1f, 0f), V(LarguraDaBarraca, 0.1f, ComprimentoDaBarraca));
            Colide(col, M, V(-hx, be * 0.5f, 0f), V(0.1f, be, ComprimentoDaBarraca));
            Colide(col, M, V(0f, (be - 0.2f) * 0.5f, hz), V(LarguraDaBarraca, be - 0.2f, 0.1f));
            abrigo = new Rect(-hx + 0.2f, -hz + 0.2f, LarguraDaBarraca - 0.4f, ComprimentoDaBarraca - 0.4f);
            return vis.Triangulos - t0;
        }

        // a cruz (2 retângulos) no plano de 'u' (o braço) e 'v' (a haste), olhando para 'fora'
        static void Cruz(MalhaDeObra vis, Matrix4x4 M, Vector3 meio, Vector3 u, Vector3 v, Vector3 fora, float tam, Cor cor)
        {
            float l = tam, e = tam * 0.3f;
            Quad(vis, M, meio - u * (l * 0.5f) - v * (e * 0.5f), meio + u * (l * 0.5f) - v * (e * 0.5f), meio + u * (l * 0.5f) + v * (e * 0.5f), meio - u * (l * 0.5f) + v * (e * 0.5f), fora, cor);
            Quad(vis, M, meio - u * (e * 0.5f) - v * (l * 0.5f), meio + u * (e * 0.5f) - v * (l * 0.5f), meio + u * (e * 0.5f) + v * (l * 0.5f), meio - u * (e * 0.5f) + v * (l * 0.5f), fora, cor);
        }

        /// <summary>A maca de campanha: 2,0 × 0,6 m, a lona verde a 0,5 m, 4 pés. Deitada em z. 1 caixa. Teto: 80.</summary>
        public static int Maca(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            foreach (int lado in new[] { -1, 1 })
            {
                Viga(vis, M, V(lado * 0.3f, 0.5f, -1.1f), V(lado * 0.3f, 0.5f, 1.1f), 0.04f, 0.04f, "Metal");
                foreach (float z in new[] { -0.8f, 0.8f })
                    Viga(vis, M, V(lado * 0.3f, 0f, z), V(lado * 0.3f, 0.5f, z), 0.03f, 0.03f, "Metal");
            }
            QuadD(vis, M, V(-0.29f, 0.51f, -0.95f), V(0.29f, 0.51f, -0.95f), V(0.29f, 0.5f, 0.95f), V(-0.29f, 0.5f, 0.95f), Vector3.up, r.Next(4) == 0 ? "PlacaBranca" : "SacoVerde");
            if (r.Next(3) == 0) Quad(vis, M, V(-0.15f, 0.515f, -0.2f), V(0.2f, 0.515f, -0.1f), V(0.12f, 0.515f, 0.3f), V(-0.2f, 0.515f, 0.15f), Vector3.up, "Ferrugem");
            Colide(col, M, V(0f, 0.27f, 0f), V(0.65f, 0.54f, 2.2f));
            return vis.Triangulos - t0;
        }

        /// <summary>O saco de corpo: 1,9 × 0,6 m de plástico preto deitado em z, o volume do corpo, o zíper. Sem colisão. Teto: 60.</summary>
        public static int SacoDeCorpo(MalhaDeObra vis, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var S = M * Em(Vector3.zero, 0f, Entre(r, -8f, 8f), 0f);
            var perfil = new[] { new Vector2(-0.3f, 0f), new Vector2(0.3f, 0f), new Vector2(0.27f, 0.13f), new Vector2(0.12f, 0.22f), new Vector2(-0.12f, 0.22f), new Vector2(-0.27f, 0.13f) };
            // o corpo (perfil em x, y), ao longo de z
            PrismaZ(vis, S, perfil, -0.95f, 0.65f, "PlasticoPreto");
            var cab = new[] { new Vector2(-0.2f, 0f), new Vector2(0.2f, 0f), new Vector2(0.17f, 0.15f), new Vector2(-0.17f, 0.15f) };
            PrismaZ(vis, S, cab, 0.65f, 0.95f, "PlasticoPreto");
            Quad(vis, S, V(-0.015f, 0.222f, -0.9f), V(0.015f, 0.222f, -0.9f), V(0.015f, 0.222f, 0.6f), V(-0.015f, 0.222f, 0.6f), Vector3.up, "Metal");
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A faixa de pano entre 2 postes de 4 m (8 m de vão), com o 'texto' dos dois lados ("EVACUATION CENTER"), a frente em
        /// -z, levemente caída no meio. Colisão: os postes. Teto: 600.
        /// </summary>
        public static int Faixa(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, string texto, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            const float hx = 4f, alto = 3.6f, pano = 1.1f;
            foreach (int lado in new[] { -1, 1 })
            {
                Viga(vis, M, V(lado * hx, 0f, 0f), V(lado * hx, alto + 0.3f, 0f), 0.1f, 0.1f, "Metal");
                Colide(col, M, V(lado * hx, (alto + 0.3f) * 0.5f, 0f), V(0.12f, alto + 0.3f, 0.12f));
            }
            float caido = Entre(r, 0.12f, 0.3f);
            // o pano em 2 metades (cada uma plana), dos dois lados
            QuadD(vis, M, V(-hx + 0.06f, alto - pano, 0f), V(0f, alto - pano - caido, 0f), V(0f, alto - caido, 0f), V(-hx + 0.06f, alto, 0f), Vector3.back, "PlacaBranca");
            QuadD(vis, M, V(0f, alto - pano - caido, 0f), V(hx - 0.06f, alto - pano, 0f), V(hx - 0.06f, alto, 0f), V(0f, alto - caido, 0f), Vector3.back, "PlacaBranca");
            // a borda vermelha de baixo
            Quad(vis, M, V(-hx + 0.06f, alto - pano, -0.012f), V(0f, alto - pano - caido, -0.012f), V(0f, alto - pano - caido + 0.12f, -0.012f), V(-hx + 0.06f, alto - pano + 0.12f, -0.012f), Vector3.back, "PlacaVermelha");
            Quad(vis, M, V(0f, alto - pano - caido, -0.012f), V(hx - 0.06f, alto - pano, -0.012f), V(hx - 0.06f, alto - pano + 0.12f, -0.012f), V(0f, alto - pano - caido + 0.12f, -0.012f), Vector3.back, "PlacaVermelha");
            string t = SemAcento(texto ?? "").ToUpperInvariant();
            float h = Mathf.Min(0.5f, 7.2f / Mathf.Max(1f, Letras.Largura(t, 1f)));
            float y = alto - pano * 0.5f - caido - h * 0.45f;
            Letreiro(vis, M, t, V(0f, y, -0.012f), Vector3.right, Vector3.back, h, "PlacaVermelha");
            Letreiro(vis, M, t, V(0f, y, 0.012f), Vector3.left, Vector3.forward, h, "PlacaVermelha");
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o setor 2: os quartéis

        /// <summary>
        /// O casco do barracão: 30 × 9 m (x × z), paredes de 0,2 m de concreto claro até 3,2 m sobre a base de 0,15 m, o
        /// telhado de 2 águas de chapa (a cumeeira a 4,8 m, com um buraco na água de trás), as 2 portas da frente (-z) em
        /// x = ±11 com as folhas abertas para fora, as janelas escuras (só pintadas: as paredes são inteiras). Colisão: a base,
        /// as paredes em pedaços (os vãos das portas livres), a laje da sombra no beiral. 'abrigo': o chão de dentro. Teto: 2.000.
        /// </summary>
        public static int BarracaoCasco(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, out Rect abrigo, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = ComprimentoDoBarracao * 0.5f, hz = LarguraDoBarracao * 0.5f, pa = ParedeDoBarracao, cu = CumeeiraDoBarracao;
            const float e = 0.2f, b = 0.15f, larguraDaPorta = 1.5f, alturaDaPorta = 2.3f;
            Bloco(vis, M, V(0f, b * 0.5f, 0f), V(ComprimentoDoBarracao + 0.4f, b, LarguraDoBarracao + 0.4f), "Concreto");
            Colide(col, M, V(0f, b * 0.5f, 0f), V(ComprimentoDoBarracao + 0.4f, b, LarguraDoBarracao + 0.4f));
            var B = M * Em(V(0f, b, 0f));
            // a frente (-z) com as 2 portas: os pedaços em volta dos vãos
            {
                float z = -hz + e * 0.5f;
                float a1 = -PortaDoBarracao - larguraDaPorta * 0.5f, b1 = -PortaDoBarracao + larguraDaPorta * 0.5f;
                float a2 = PortaDoBarracao - larguraDaPorta * 0.5f, b2 = PortaDoBarracao + larguraDaPorta * 0.5f;
                PecaDeParede(vis, col, B, -hx, a1, 0f, pa, z, e);
                PecaDeParede(vis, col, B, b1, a2, 0f, pa, z, e);
                PecaDeParede(vis, col, B, b2, hx, 0f, pa, z, e);
                PecaDeParede(vis, col, B, a1, b1, alturaDaPorta, pa, z, e);
                PecaDeParede(vis, col, B, a2, b2, alturaDaPorta, pa, z, e);
                // as folhas abertas para fora e os degraus
                foreach (int lado in new[] { -1, 1 })
                {
                    float xp = lado * PortaDoBarracao;
                    float g = lado * Entre(r, 95f, 140f);
                    var F = B * Em(V(xp - lado * larguraDaPorta * 0.5f, 0f, -hz), g);
                    Bloco(vis, F, V(lado * larguraDaPorta * 0.5f, alturaDaPorta * 0.5f, -0.03f), V(larguraDaPorta - 0.04f, alturaDaPorta - 0.04f, 0.05f), "CarroVerde");
                    Bloco(vis, M, V(xp, 0.07f, -hz - 0.55f), V(larguraDaPorta + 0.6f, 0.14f, 0.7f), "Concreto");
                }
            }
            PecaDeParede(vis, col, B, -hx, hx, 0f, pa, hz - e * 0.5f, e);
            // as cabeceiras (as paredes em x = ±hx, entre as duas compridas)
            foreach (int lado in new[] { -1, 1 })
            {
                var meio = V(lado * (hx - e * 0.5f), pa * 0.5f, 0f);
                Bloco(vis, B, meio, V(e, pa, LarguraDoBarracao - 2f * e), "ConcretoClaro");
                Colide(col, B, meio, V(e, pa, LarguraDoBarracao - 2f * e));
                // a empena (o triângulo de cima), por fora e por dentro
                TriD(vis, B, V(lado * hx, pa, -hz), V(lado * hx, pa, hz), V(lado * hx, cu, 0f), V(lado, 0f, 0f), "ConcretoClaro");
            }
            // as janelas pintadas (por fora e por dentro) nas compridas
            foreach (int lado in new[] { -1, 1 })
                for (int k = -3; k <= 3; k++)
                {
                    float x = k * 3.9f;
                    if (lado < 0 && Mathf.Abs(Mathf.Abs(x) - PortaDoBarracao) < 1.6f) continue;
                    float z = lado * (hz + 0.012f), zi = lado * (hz - e - 0.012f);
                    var fo = V(0f, 0f, lado);
                    Quad(vis, B, V(x - 0.6f, 1.2f, z), V(x + 0.6f, 1.2f, z), V(x + 0.6f, 2.2f, z), V(x - 0.6f, 2.2f, z), fo, r.Next(4) == 0 ? "Madeira" : "Vidro");
                    Quad(vis, B, V(x - 0.6f, 1.2f, zi), V(x + 0.6f, 1.2f, zi), V(x + 0.6f, 2.2f, zi), V(x - 0.6f, 2.2f, zi), -fo, "Vidro");
                }
            // o telhado: as 2 águas (caixas giradas em x), a de trás com um buraco; a cumeeira
            float ab = 0.4f;   // o beiral
            float zb = hz + ab, yb = pa - ab * (cu - pa) / hz;
            float ang = Mathf.Atan2(cu - yb, zb) * Mathf.Rad2Deg;
            float compAgua = new Vector2(zb, cu - yb).magnitude;
            var meioF = V(0f, (yb + cu) * 0.5f + 0.06f, -zb * 0.5f);
            Bloco(vis, B * Em(meioF, -ang, 0f, 0f), Vector3.zero, V(ComprimentoDoBarracao + 0.6f, 0.1f, compAgua), "Metal");
            var meioT = V(0f, (yb + cu) * 0.5f + 0.06f, zb * 0.5f);
            float furo0 = Entre(r, -6f, 4f), furo1 = furo0 + Entre(r, 2f, 3.5f), x0 = -hx - 0.3f, x1 = hx + 0.3f;
            var T = B * Em(meioT, ang, 0f, 0f);
            Bloco(vis, T, V((x0 + furo0) * 0.5f, 0f, 0f), V(furo0 - x0, 0.1f, compAgua), "Metal");
            Bloco(vis, T, V((furo1 + x1) * 0.5f, 0f, 0f), V(x1 - furo1, 0.1f, compAgua), "Metal");
            Bloco(vis, T, V((furo0 + furo1) * 0.5f, 0f, compAgua * 0.3f), V(furo1 - furo0, 0.1f, compAgua * 0.4f), "FerrugemEscura");
            Bloco(vis, B, V(0f, cu + 0.1f, 0f), V(ComprimentoDoBarracao + 0.6f, 0.12f, 0.3f), "FerrugemEscura");
            // as chaminés de ventilação e a calha
            for (int k = -1; k <= 1; k++)
                Cilindro(vis, B, V(k * 9f, (yb + cu) * 0.5f, -zb * 0.4f), V(k * 9f, cu + 0.6f, -zb * 0.4f), 0.18f, 6, "Metal");
            Viga(vis, B, V(-hx - 0.3f, yb - 0.05f, -zb), V(hx + 0.3f, yb - 0.05f, -zb), 0.12f, 0.12f, "Ferrugem");
            // o ar-condicionado de janela caído na frente
            BlocoG(vis, M, V(Entre(r, -6f, 6f), 0.25f, -hz - 0.6f), 0f, Entre(r, 0f, 40f), 12f, V(0.7f, 0.45f, 0.6f), "Metal");
            // a laje da sombra (no beiral, por dentro do telhado)
            Colide(col, B, V(0f, pa + 0.1f, 0f), V(ComprimentoDoBarracao, 0.2f, LarguraDoBarracao));
            abrigo = new Rect(-hx + e + 0.2f, -hz + e + 0.2f, ComprimentoDoBarracao - 2f * e - 0.4f, LarguraDoBarracao - 2f * e - 0.4f);
            return vis.Triangulos - t0;
        }

        // um pedaço de parede ao longo de x, de x0 a x1 e de y0 a y1, com o meio em z
        static void PecaDeParede(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float x0, float x1, float y0, float y1, float z, float e, Cor? cor = null)
        {
            if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) return;
            var meio = V((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z);
            var tam = V(x1 - x0, y1 - y0, e);
            Bloco(vis, M, meio, tam, cor ?? "ConcretoClaro");
            Colide(col, M, meio, tam);
        }

        /// <summary>
        /// O miolo do barracão (no mesmo quadro do casco): o chão de tábua, os 12 beliches (6 contra cada parede comprida, a
        /// cabeceira na parede), os 12 armários (entre eles e nas cabeceiras), um beliche tombado e colchões caídos. Colisão: um
        /// beliche, uma caixa; um armário, uma caixa. Teto: 3.000.
        /// </summary>
        public static int BarracaoMiolo(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = ComprimentoDoBarracao * 0.5f - 0.2f, hz = LarguraDoBarracao * 0.5f - 0.2f;
            var B = M * Em(V(0f, 0.15f, 0f));
            // o chão de tábua e as frestas
            Quad(vis, B, V(-hx, 0.012f, -hz), V(hx, 0.012f, -hz), V(hx, 0.012f, hz), V(-hx, 0.012f, hz), Vector3.up, "Madeira");
            for (int k = 1; k < 8; k++)
            {
                float z = -hz + k * (2f * hz / 8f);
                Quad(vis, B, V(-hx, 0.014f, z - 0.02f), V(hx, 0.014f, z - 0.02f), V(hx, 0.014f, z + 0.02f), V(-hx, 0.014f, z + 0.02f), Vector3.up, "MadeiraVelha");
            }
            int tombado = r.Next(12);
            int i = 0;
            foreach (int lado in new[] { -1, 1 })
                for (int k = 0; k < 6; k++, i++)
                {
                    float x = -12.5f + k * 5f;
                    float z = lado * (hz - 1.05f);
                    Matrix4x4 P;
                    if (i == tombado) P = B * Em(V(x + 0.9f, 0.475f, z), 0f, Entre(r, -20f, 20f), 90f);   // (deitado de lado: a altura vira o x, de x - 0,9 a x + 0,9)
                    else P = B * Em(V(x + Entre(r, -0.1f, 0.1f), 0f, z), lado > 0 ? 180f : 0f) * Em(Vector3.zero, Entre(r, -4f, 4f));
                    Beliche(vis, P, r);
                    if (i != tombado) Colide(col, B, V(x, 0.9f, z), V(1.0f, 1.8f, 2.05f));
                    else Colide(col, B, V(x, 0.5f, z), V(1.9f, 1.0f, 2.05f));
                    // o armário entre os beliches
                    float xa = x + 2.5f;
                    if (k < 5)
                    {
                        float za = lado * (hz - 0.3f);
                        bool aberto = r.Next(3) == 0;
                        Armario(vis, B * Em(V(xa, 0f, za), lado > 0 ? 180f : 0f), aberto, r);
                        Colide(col, B, V(xa, 0.95f, za), V(0.6f, 1.9f, 0.55f));
                    }
                }
            // os 2 armários das cabeceiras
            foreach (int lado in new[] { -1, 1 })
            {
                var c = V(lado * (hx - 0.3f), 0f, Entre(r, -1f, 1f));
                Armario(vis, B * Em(c, lado > 0 ? -90f : 90f), r.Next(2) == 0, r);
                Colide(col, B, c + V(0f, 0.95f, 0f), V(0.55f, 1.9f, 0.6f), 90f);
            }
            // os colchões caídos no corredor e os papéis
            for (int k = 0; k < 3; k++)
                BlocoG(vis, B, V(Entre(r, -12f, 12f), 0.07f, Entre(r, -1.2f, 1.2f)), 0f, Entre(r, 0f, 180f), 0f, V(0.85f, 0.12f, 1.9f), k == 0 ? "Papelao" : "PlacaBranca");
            for (int k = 0; k < 6; k++)
            {
                var c = V(Entre(r, -13f, 13f), 0.02f, Entre(r, -1.8f, 1.8f));
                var Q = B * Em(c, Entre(r, 0f, 360f));
                Quad(vis, Q, V(-0.11f, 0f, -0.15f), V(0.11f, 0f, -0.15f), V(0.11f, 0f, 0.15f), V(-0.11f, 0f, 0.15f), Vector3.up, "PlacaBranca");
            }
            return vis.Triangulos - t0;
        }

        // o beliche (0,95 × 2,0 × 1,8 m, deitado em z): 4 pés, 2 estrados, os colchões (às vezes um falta)
        static void Beliche(MalhaDeObra vis, Matrix4x4 P, System.Random r)
        {
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Bloco(vis, P, V(sx * 0.45f, 0.9f, sz * 0.97f), V(0.05f, 1.8f, 0.05f), "Metal");
            foreach (float y in new[] { 0.35f, 1.4f })
            {
                Bloco(vis, P, V(0f, y, 0f), V(0.95f, 0.06f, 2.0f), "Metal");
                if (r.Next(5) != 0) Bloco(vis, P, V(Entre(r, -0.05f, 0.05f), y + 0.09f, Entre(r, -0.08f, 0.08f)), V(0.85f, 0.12f, 1.9f), r.Next(3) == 0 ? "Papelao" : "PlacaBranca");
            }
        }

        // o armário de metal (0,6 × 1,9 × 0,55 m, a porta em -z), fechado ou com a porta aberta
        static void Armario(MalhaDeObra vis, Matrix4x4 A, bool aberto, System.Random r)
        {
            Bloco(vis, A, V(0f, 0.95f, 0f), V(0.6f, 1.9f, 0.55f), "CarroVerde");
            if (aberto)
            {
                Quad(vis, A, V(-0.27f, 0.1f, -0.277f), V(0.27f, 0.1f, -0.277f), V(0.27f, 1.8f, -0.277f), V(-0.27f, 1.8f, -0.277f), Vector3.back, "PlasticoPreto");
                Bloco(vis, A * Em(V(-0.3f, 0f, -0.28f), Entre(r, -120f, -70f)), V(0.29f, 0.95f, -0.01f), V(0.58f, 1.8f, 0.02f), "CarroVerde");
            }
            else
            {
                Quad(vis, A, V(-0.005f, 0.1f, -0.277f), V(0.005f, 0.1f, -0.277f), V(0.005f, 1.8f, -0.277f), V(-0.005f, 1.8f, -0.277f), Vector3.back, "PlasticoPreto");
                Quad(vis, A, V(-0.2f, 1.55f, -0.277f), V(0.2f, 1.55f, -0.277f), V(0.2f, 1.7f, -0.277f), V(-0.2f, 1.7f, -0.277f), Vector3.back, "Metal");
            }
        }

        // ------------------------------------------------------------------ o setor 3: a pista e o hangar

        /// <summary>
        /// O hangar: o arco de chapa (a boca de 40 m em x, 12 m de alto, 30 m de fundo em z), aberto na frente (-z), o fundo
        /// fechado, as nervuras por dentro, 2 buracos no arco, a laje de concreto e as 2 portas de correr tortas (uma pendurada,
        /// uma caída deitada no chão na frente). Colisão: o arco em degraus de caixas (os lados até 5 m, os ombros de 5 a 9 m, o teto de 9 a
        /// 12 m), o fundo, as portas. 'abrigo': o chão coberto. Teto: 2.500.
        /// </summary>
        public static int Hangar(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, out Rect abrigo, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float a = BocaDoHangar * 0.5f, hz = FundoDoHangar * 0.5f, h = AlturaDoHangar;
            const int segs = 12;
            Vector3 Arco(int i, float z)
            {
                float f = Mathf.PI * i / segs;
                return V(a * Mathf.Cos(f), h * Mathf.Sin(f), z);
            }
            Bloco(vis, M, V(0f, 0.05f, 0f), V(BocaDoHangar + 1f, 0.1f, FundoDoHangar + 1f), "Concreto");
            Colide(col, M, V(0f, 0.05f, 0f), V(BocaDoHangar + 1f, 0.1f, FundoDoHangar + 1f));
            var B = M * Em(V(0f, 0.1f, 0f));
            // os painéis do arco (por fora e por dentro), em 3 faixas ao longo de z; 2 buracos nos de cima
            float[] zs = { -hz, -hz / 3f, hz / 3f, hz };
            int furoA = 4 + r.Next(4), furoB = 3 + r.Next(6), faixaA = r.Next(3), faixaB = (faixaA + 1 + r.Next(2)) % 3;
            for (int i = 0; i < segs; i++)
                for (int f = 0; f < 3; f++)
                {
                    if ((i == furoA && f == faixaA) || (i == furoB && f == faixaB)) continue;
                    Vector3 p0 = Arco(i, zs[f]), p1 = Arco(i + 1, zs[f]), p2 = Arco(i + 1, zs[f + 1]), p3 = Arco(i, zs[f + 1]);
                    var fora = (p0 + p1) * 0.5f;
                    fora.z = 0f;
                    string cor = r.Next(7) == 0 ? "Ferrugem" : (r.Next(5) == 0 ? "FerrugemEscura" : "Metal");
                    Quad(vis, B, p0, p1, p2, p3, fora, cor);
                    Quad(vis, B, p0, p1, p2, p3, -fora, "Concreto");
                }
            // as nervuras (por dentro) a cada 5 m, e a da boca, mais larga (dos dois lados)
            for (int k = 0; k <= 6; k++)
            {
                float z = -hz + k * (FundoDoHangar / 6f);
                bool boca = k == 0;
                float w = boca ? 0.4f : 0.25f;
                for (int i = 0; i < segs; i++)
                {
                    Vector3 p0 = Arco(i, z), p1 = Arco(i + 1, z);
                    var dentro = -(p0 + p1) * 0.5f;
                    dentro.z = 0f;
                    dentro = dentro.normalized * 0.06f;
                    float z0 = Mathf.Max(-hz, z - w * 0.5f), z1 = Mathf.Min(hz, z + w * 0.5f);
                    Quad(vis, B, V(p0.x, p0.y, z0) + dentro, V(p1.x, p1.y, z0) + dentro, V(p1.x, p1.y, z1) + dentro, V(p0.x, p0.y, z1) + dentro, dentro, "FerrugemEscura");
                    if (boca)
                    {
                        var fora = -dentro;
                        Quad(vis, B, V(p0.x, p0.y, z0) + fora, V(p1.x, p1.y, z0) + fora, V(p1.x, p1.y, z1) + fora, V(p0.x, p0.y, z1) + fora, fora, "FerrugemEscura");
                    }
                }
            }
            // o fundo (o meio disco do arco), por fora e por dentro, e a porta pequena pintada
            var fundo = new Vector3[segs + 1];
            for (int i = 0; i <= segs; i++) fundo[i] = B.MultiplyPoint3x4(Arco(i, hz));
            vis.Face(fundo, B.MultiplyVector(Vector3.forward), "Metal");
            vis.Face(fundo, B.MultiplyVector(Vector3.back), "Concreto");
            Quad(vis, B, V(6f, 0f, hz - 0.02f), V(7.2f, 0f, hz - 0.02f), V(7.2f, 2.2f, hz - 0.02f), V(6f, 2.2f, hz - 0.02f), Vector3.back, "CarroVerde");
            Colide(col, B, V(0f, h * 0.5f, hz), V(BocaDoHangar, h, 0.3f));
            // as portas de correr: uma pendurada torta no trilho da boca, a outra caída, encostada no lado
            BlocoG(vis, B, V(-a * 0.5f, 4f, -hz - 0.4f), Entre(r, -3f, 3f), Entre(r, -6f, 6f), Entre(r, 3f, 6f), V(9f, 8f, 0.15f), "Metal");
            for (int k = -3; k <= 3; k++)
                BlocoG(vis, B, V(-a * 0.5f + k * 1.2f, 4f, -hz - 0.49f), 0f, 0f, 4f, V(0.08f, 7.6f, 0.02f), "FerrugemEscura");
            Colide(col, B, V(-a * 0.5f, 4f, -hz - 0.4f), V(9f, 8f, 0.2f));
            float giroDaCaida = Entre(r, -25f, 25f);
            BlocoG(vis, B, V(a * 0.5f + 1f, 0.35f, -hz - 5f), 86f, giroDaCaida, 0f, V(9f, 7.6f, 0.15f), "Metal");
            Colide(col, B, V(a * 0.5f + 1f, 0.35f, -hz - 5f), V(9f, 0.7f, 7.6f), giroDaCaida);
            // as manchas de óleo
            for (int k = 0; k < 5; k++)
            {
                var c = V(Entre(r, -14f, 14f), 0.012f, Entre(r, -12f, 12f));
                float s = Entre(r, 0.8f, 2.2f);
                Quad(vis, B, c + V(-s, 0f, -s * 0.7f), c + V(s, 0f, -s * 0.5f), c + V(s * 0.8f, 0f, s * 0.7f), c + V(-s * 0.9f, 0f, s * 0.6f), Vector3.up, "Pneu");
            }
            // o arco em caixas: os lados (0 a 5 m), os ombros (5 a 9 m) e o teto (9 a 12 m)
            float x5 = a * Mathf.Sqrt(1f - 25f / (h * h)), x9 = a * Mathf.Sqrt(1f - 81f / (h * h));
            foreach (int lado in new[] { -1, 1 })
            {
                Colide(col, B, V(lado * (a + x5) * 0.5f, 2.5f, 0f), V(a - x5 + 0.4f, 5f, FundoDoHangar));
                Colide(col, B, V(lado * (x5 + x9) * 0.5f, 7f, 0f), V(x5 - x9 + 0.4f, 4f, FundoDoHangar));
            }
            Colide(col, B, V(0f, 10.5f, 0f), V(2f * x9 + 0.4f, 3f, FundoDoHangar));
            abrigo = new Rect(-x5 + 0.5f, -hz + 0.5f, 2f * x5 - 1f, FundoDoHangar - 1f);
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O cargueiro partido em 3 pedaços: a fuselagem (12 lados, o nariz com a cabine, aberta atrás na quebra, por fora e por
        /// dentro: é abrigo), a asa arrancada caída ao lado (-x) com os 2 motores, e a cauda separada (+z), torta, com a deriva,
        /// os estabilizadores e a rampa aberta no chão. A frente (o nariz) em -z. Colisão: o chão e as paredes da fuselagem, a
        /// laje do teto, a asa, a cauda. 'abrigo': o chão dentro da fuselagem. Teto: 4.000.
        /// </summary>
        public static int AviaoPartido(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, out Rect abrigo, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            const float raio = 2.3f, yc = 2.0f, z0 = -9f, z1 = 6f;
            const int lados = 12;
            // a fuselagem em 3 anéis, por fora e por dentro (um pouco amassada)
            float[] zs = { z0, -4f, 1f, z1 };
            float[] rs = { raio, raio * Entre(r, 0.97f, 1.0f), raio * Entre(r, 0.96f, 1.0f), raio * Entre(r, 0.93f, 0.99f) };
            for (int k = 0; k < 3; k++)
                Tubo(vis, M, V(0f, yc, zs[k]), V(0f, yc, zs[k + 1]), rs[k], rs[k + 1], lados, "CarroCinza", "Metal", 0.5f);
            // o nariz (de r 2,3 a 1,2 em 3 m) e a tampa; a cabine
            Tubo(vis, M, V(0f, yc + 0.25f, z0 - 3f), V(0f, yc, z0), 1.2f, raio, lados, "CarroCinza", null, 0.5f);
            Disco(vis, M, V(0f, yc + 0.25f, z0 - 3f), 1.2f, lados, Vector3.back, "CarroCinza");
            for (int k = -1; k <= 1; k++)
            {
                var c = V(k * 0.55f, yc + 1.25f, z0 - 2.1f);
                Quad(vis, M, c + V(-0.25f, -0.2f, -0.25f), c + V(0.25f, -0.2f, -0.25f), c + V(0.22f, 0.15f, 0.2f), c + V(-0.22f, 0.15f, 0.2f), V(0f, 0.6f, -1f), "Vidro");
            }
            // as janelinhas, a porta lateral pintada e a faixa de fuligem do incêndio
            foreach (int lado in new[] { -1, 1 })
            {
                for (int k = 0; k < 5; k++)
                {
                    float z = z0 + 1.5f + k * 2.4f;
                    var c = V(lado * (raio + 0.012f), yc + 0.6f, z);
                    Quad(vis, M, c + V(0f, -0.2f, -0.2f), c + V(0f, -0.2f, 0.2f), c + V(0f, 0.2f, 0.2f), c + V(0f, 0.2f, -0.2f), V(lado, 0f, 0f), "Vidro");
                }
                var d = V(lado * (raio + 0.013f), yc - 0.4f, z0 + 1.2f);
                Quad(vis, M, d + V(0f, -0.9f, -0.5f), d + V(0f, -0.9f, 0.5f), d + V(0f, 0.9f, 0.5f), d + V(0f, 0.9f, -0.5f), V(lado, 0f, 0f), "Metal");
            }
            Quad(vis, M, V(raio * 0.86f + 0.02f, yc + 1.15f, 0f), V(raio * 0.86f + 0.02f, yc + 1.15f, z1), V(raio * 0.5f + 0.02f, yc + 1.99f, z1), V(raio * 0.5f + 0.02f, yc + 1.99f, -1f), V(1f, 1.2f, 0f), "Pneu");
            // a quebra: as pontas rasgadas da chapa
            for (int k = 0; k < 6; k++)
            {
                float f0 = Entre(r, 0f, Mathf.PI * 2f), f1 = f0 + Entre(r, 0.25f, 0.6f);
                var p0 = V(Mathf.Cos(f0) * rs[3], yc + Mathf.Sin(f0) * rs[3], z1);
                var p1 = V(Mathf.Cos(f1) * rs[3], yc + Mathf.Sin(f1) * rs[3], z1);
                var p2 = (p0 + p1) * 0.5f + V(0f, 0f, Entre(r, 0.4f, 1.2f));
                TriD(vis, M, p0, p1, p2, V(Mathf.Cos(f0), Mathf.Sin(f0), 0f), "CarroCinza");
            }
            // o toco da asa em cima e o trem de pouso nos lados
            Bloco(vis, M, V(0f, yc + raio + 0.15f, -2f), V(4.2f, 0.3f, 3.6f), "CarroCinza");
            foreach (int lado in new[] { -1, 1 })
                Bloco(vis, M, V(lado * (raio + 0.2f), 0.5f, -1.5f), V(0.6f, 1.0f, 4.5f), "CarroCinza");
            // o chão por dentro (a 0,3 m) e as caixas da fuselagem
            Bloco(vis, M, V(0f, 0.15f, (z0 + z1) * 0.5f), V(3.2f, 0.3f, z1 - z0), "Metal");
            Colide(col, M, V(0f, 0.15f, (z0 + z1) * 0.5f), V(3.2f, 0.3f, z1 - z0));
            foreach (int lado in new[] { -1, 1 })
                Colide(col, M, V(lado * 2.05f, 1.85f, (z0 + z1) * 0.5f), V(0.4f, 3.1f, z1 - z0));
            Colide(col, M, V(0f, yc + 2.05f, (z0 + z1) * 0.5f), V(4.2f, 0.5f, z1 - z0));
            Colide(col, M, V(0f, yc, z0 - 1.5f), V(3.0f, 3.6f, 3f));
            // a asa arrancada, caída do lado -x
            {
                var W = M * Em(V(-11f, 0.85f, -1f), 0f, 12f + Entre(r, -6f, 6f), Entre(r, -3f, -1f));
                var perfil = new[] { new Vector2(-1.8f, 0.02f), new Vector2(-1.0f, 0.28f), new Vector2(0.6f, 0.24f), new Vector2(1.8f, 0.03f), new Vector2(-0.2f, -0.08f) };
                var ponta = new Vector2[perfil.Length];
                for (int i = 0; i < perfil.Length; i++) ponta[i] = perfil[i] * 0.6f;
                PrismaXAfinado(vis, W, perfil, ponta, -8f, 8f, "CarroCinza");
                foreach (float x in new[] { -4f, 3.5f })
                {
                    Cilindro(vis, W, V(x, -0.15f, -2.8f), V(x, -0.15f, 1.2f), 0.6f, 10, "CarroCinza", true);
                    for (int p = 0; p < 4; p++)
                        BlocoG(vis, W * Em(V(x, -0.15f, -2.9f), 0f, 0f, p * 90f + Entre(r, -20f, 20f)), V(0f, 0.9f, 0f), 0f, 0f, 0f, V(0.22f, 1.8f, 0.05f), "PlasticoPreto");
                }
                Quad(vis, W, V(-2f, 0.3f, -1.4f), V(1.5f, 0.3f, -1.4f), V(1.5f, 0.27f, 0.5f), V(-2f, 0.27f, 0.5f), Vector3.up, "Pneu");
                Colide(col, M, V(-11f, 0.75f, -1f), V(16f, 1.5f, 3.8f), 12f);
            }
            // a cauda separada, torta, com a rampa aberta no chão
            {
                float gy = Entre(r, 12f, 22f);
                var T = M * Em(V(1.5f, 0f, 13f), Entre(r, -2f, 2f), gy, Entre(r, 4f, 8f));
                Tubo(vis, T, V(0f, yc, -4f), V(0f, yc + 0.9f, 4f), raio * 0.95f, 1.3f, lados, "CarroCinza", "Metal", 0.5f);
                Disco(vis, T, V(0f, yc + 0.9f, 4f), 1.3f, lados, Vector3.forward, "CarroCinza");
                // a deriva e os estabilizadores
                var der = new[] { new Vector2(0f, 0f), new Vector2(3.6f, 0f), new Vector2(4.4f, 5.2f), new Vector2(2.6f, 5.2f) };
                var D = T * Em(V(0f, yc + 2.0f, 0f));
                var a1 = new Vector3[4]; var b1 = new Vector3[4];
                for (int i = 0; i < 4; i++) { a1[i] = D.MultiplyPoint3x4(V(-0.15f, der[i].y, der[i].x - 1f)); b1[i] = D.MultiplyPoint3x4(V(0.15f, der[i].y, der[i].x - 1f)); }
                vis.Solido(a1, b1, "CarroCinza");
                Bloco(vis, T, V(0f, yc + 1.7f, 2.5f), V(10f, 0.2f, 2.4f), "CarroCinza");
                Quad(vis, T, V(-0.16f, yc + 4.5f, 1.4f), V(-0.16f, yc + 4.5f, 3.0f), V(-0.16f, yc + 5.6f, 3.3f), V(-0.16f, yc + 5.6f, 1.9f), Vector3.left, "PlacaBranca");
                // a rampa: deitada no chão atrás da cauda
                BlocoG(vis, M * Em(V(1.5f, 0f, 13f), gy), V(0f, 0.25f, -6.6f), -8f, 0f, 0f, V(3.0f, 0.12f, 3.4f), "Metal");
                Colide(col, M, V(1.5f, yc, 13f), V(4.4f, 4.2f, 8.5f), gy);
            }
            // os destroços e a fuligem no chão
            for (int k = 0; k < 8; k++)
            {
                var c = V(Entre(r, -9f, 9f), 0.15f, Entre(r, -14f, 20f));
                if (Mathf.Abs(c.x) < 3f && c.z < 7f) c.x += 5f;
                BlocoG(vis, M, c, Entre(r, -20f, 20f), Entre(r, 0f, 360f), Entre(r, -30f, 30f), V(Entre(r, 0.4f, 1.8f), Entre(r, 0.05f, 0.3f), Entre(r, 0.3f, 1.2f)), r.Next(3) == 0 ? "FerrugemEscura" : "CarroCinza");
            }
            for (int k = 0; k < 4; k++)
            {
                var c = V(Entre(r, -6f, 6f), 0.015f, Entre(r, -8f, 14f));
                float s = Entre(r, 1.5f, 3f);
                Quad(vis, M, c + V(-s, 0f, -s), c + V(s, 0f, -s * 0.8f), c + V(s * 0.9f, 0f, s), c + V(-s * 0.7f, 0f, s * 0.9f), Vector3.up, "Pneu");
            }
            abrigo = new Rect(-1.5f, z0 + 0.4f, 3f, z1 - z0 - 0.8f);
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o setor 4: o heliponto e os tanques

        /// <summary>
        /// O helicóptero caído de lado (o lado esquerdo no chão): a cabine e o nariz com o vidro, a porta de correr aberta, o
        /// motor em cima, o rotor torto com as 4 pás vergadas, o toco do rabo partido, e o rabo separado no chão (+z, +x) com a
        /// deriva e o rotor de cauda. A frente em -z. Colisão: o corpo e o rabo. Teto: 2.500.
        /// </summary>
        public static int Helicoptero(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            // o corpo, no quadro dele (de pé: a frente em -z, y para cima, o meio do corpo na origem), deitado de lado
            var H = M * Em(V(0f, 1.12f, 0f), 0f, 0f, 84f + Entre(r, -3f, 3f));
            var oct = Octogono(1.1f, 1.0f);
            var octP = Octogono(0.5f, 0.5f);
            Afinado(vis, H, oct, oct, -2f, 2.4f, "CarroVerde");
            Afinado(vis, H, Escala(oct, 0.45f, 0.5f, V(0f, -0.25f, 0f)), oct, -4.2f, -2f, "CarroVerde");
            Afinado(vis, H, oct, Escala(oct, 0.45f, 0.45f, V(0f, 0.35f, 0f)), 2.4f, 4.4f, "CarroVerde");
            Afinado(vis, H, Escala(octP, 0.8f, 0.8f, V(0f, 0.35f, 0f)), Escala(octP, 0.7f, 0.7f, V(0f, 0.42f, 0f)), 4.4f, 5.8f, "CarroVerde");
            // o vidro da cabine (as 4 faces de cima do nariz)
            for (int k = 0; k < 2; k++)
            {
                float x = k == 0 ? -0.5f : 0.5f;
                Quad(vis, H, V(x - 0.38f, 0.45f, -3.5f), V(x + 0.38f, 0.45f, -3.5f), V(x + 0.42f, 0.95f, -2.1f), V(x - 0.42f, 0.95f, -2.1f), V(0f, 1f, -0.8f), "Vidro");
                Quad(vis, H, V(-1.115f * (k == 0 ? 1 : -1), 0.1f, -2.0f), V(-1.115f * (k == 0 ? 1 : -1), 0.1f, -0.8f), V(-1.115f * (k == 0 ? 1 : -1), 0.75f, -0.8f), V(-1.115f * (k == 0 ? 1 : -1), 0.75f, -1.9f), V(k == 0 ? -1f : 1f, 0f, 0f), "Vidro");
            }
            // a porta de correr aberta (para trás, do lado de cima: +x no quadro do corpo deitado sobre o -x)
            Bloco(vis, H, V(1.15f, -0.05f, 1.6f), V(0.06f, 1.5f, 1.6f), "CarroVerde");
            Quad(vis, H, V(1.105f, -0.7f, -0.2f), V(1.105f, -0.7f, 1.0f), V(1.105f, 0.6f, 1.0f), V(1.105f, 0.6f, -0.2f), Vector3.right, "PlasticoPreto");
            // o motor e o mastro em cima, o rotor com as pás vergadas
            Bloco(vis, H, V(0f, 1.25f, 0.6f), V(1.3f, 0.5f, 3.0f), "CarroVerde");
            Cilindro(vis, H, V(0f, 1.4f, 0f), V(0f, 1.9f, 0f), 0.14f, 8, "Metal", true);
            float giroDoRotor = Entre(r, 0f, 90f);
            var R = H * Em(V(0f, 1.95f, 0f), 0f, giroDoRotor, 0f);
            Bloco(vis, R, Vector3.zero, V(0.5f, 0.2f, 0.5f), "Metal");
            for (int p = 0; p < 4; p++)
            {
                float ang = giroDoRotor + p * 90f;
                var P = R * Em(Vector3.zero, 0f, p * 90f, 0f);
                // (deitado de lado, o disco do rotor fica em pé: a pá que aponta para baixo bateu no chão e quebrou curta)
                bool paraBaixo = Mathf.Sin(ang * Mathf.Deg2Rad) < -0.2f;
                float l0 = paraBaixo ? Entre(r, 0.5f, 0.8f) : Entre(r, 1.6f, 2.6f), l1 = paraBaixo ? Entre(r, 0.2f, 0.4f) : (p == 1 ? Entre(r, 0.8f, 1.5f) : Entre(r, 3f, 5f));
                Bloco(vis, P, V(0f, 0f, l0 * 0.5f + 0.25f), V(0.5f, 0.06f, l0), "PlasticoPreto");
                var Q = P * Em(V(0f, 0f, l0 + 0.25f), Entre(r, 15f, 40f) * (p % 2 == 0 ? 1 : -1), Entre(r, -10f, 10f), Entre(r, -15f, 15f));
                Bloco(vis, Q, V(0f, 0f, l1 * 0.5f), V(0.5f, 0.06f, l1), "PlasticoPreto");
            }
            // os esquis e os degraus
            foreach (int lado in new[] { -1, 1 })
                Viga(vis, H, V(lado * 0.9f, -1.35f, -2.2f), V(lado * 0.9f, -1.35f, 1.8f), 0.08f, 0.08f, "Metal");
            Colide(col, M, V(-0.1f, 1.1f, 0.6f), V(2.4f, 2.2f, 10f));
            // o rabo separado, no chão
            {
                var L = Em(V(Entre(r, 2.5f, 3.5f), 0.4f, 10f), Entre(r, -4f, 4f), Entre(r, 20f, 40f), Entre(r, 60f, 80f));
                var T = M * L;
                Afinado(vis, T, Escala(octP, 0.75f, 0.75f, Vector3.zero), Escala(octP, 0.5f, 0.5f, V(0f, 0.1f, 0f)), 0f, 5f, "CarroVerde");
                var der = new[] { new Vector2(0f, 0f), new Vector2(1.2f, 0f), new Vector2(1.6f, 1.6f), new Vector2(0.9f, 1.6f) };
                var a1 = new Vector3[4]; var b1 = new Vector3[4];
                for (int i = 0; i < 4; i++) { a1[i] = T.MultiplyPoint3x4(V(-0.06f, 0.1f + der[i].y, 4f + der[i].x)); b1[i] = T.MultiplyPoint3x4(V(0.06f, 0.1f + der[i].y, 4f + der[i].x)); }
                vis.Solido(a1, b1, "CarroVerde");
                var RC = T * Em(V(0.18f, 1.3f, 5f), 0f, 0f, Entre(r, 0f, 90f));
                Bloco(vis, RC, Vector3.zero, V(0.05f, 1.4f, 0.16f), "PlasticoPreto");
                Bloco(vis, RC, Vector3.zero, V(0.05f, 0.16f, 1.4f), "PlasticoPreto");
                var meioDoRabo = L.MultiplyPoint3x4(V(0f, 0f, 2.6f));
                Colide(col, M, V(meioDoRabo.x, 0.6f, meioDoRabo.z), V(1.4f, 1.2f, 6f), GiroDe(L));
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O tanque queimado: o casco (o perfil com a frente inclinada), as esteiras e as 6 rodas de cada lado, os para-lamas, a
        /// torre hexagonal um pouco girada, o canhão caído, a escotilha aberta, a fuligem. A frente em -z. Colisão: o casco e a
        /// torre. Teto: 1.200.
        /// </summary>
        public static int TanqueQueimado(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var casco = new[] { new Vector2(-3.6f, 1.1f), new Vector2(-3.0f, 0.45f), new Vector2(3.4f, 0.45f), new Vector2(3.6f, 1.0f), new Vector2(3.3f, 1.65f), new Vector2(-2.4f, 1.65f) };
            // o perfil (z, y) ao longo de x
            PrismaXdeZY(vis, M, casco, -1.6f, 1.6f, "FerrugemEscura");
            // as esteiras (o perfil arredondado) e as rodas
            var est = new[] { new Vector2(-3.9f, 0.75f), new Vector2(-3.4f, 0.05f), new Vector2(3.4f, 0.05f), new Vector2(3.9f, 0.75f), new Vector2(3.4f, 1.05f), new Vector2(-3.4f, 1.05f) };
            foreach (int lado in new[] { -1, 1 })
            {
                float xa = lado < 0 ? -2.25f : 1.65f;
                PrismaXdeZY(vis, M, est, xa, xa + 0.6f, "Pneu");
                for (int k = 0; k < 6; k++)
                {
                    float z = -2.7f + k * 1.08f;
                    float xr = lado * 2.27f;
                    Cilindro(vis, M, V(xr, 0.5f, z), V(xr + lado * 0.06f, 0.5f, z), 0.38f, 8, "FerrugemEscura", true);
                }
                Bloco(vis, M, V(lado * 1.95f, 1.1f, 0.1f), V(0.75f, 0.05f, 7.2f), "FerrugemEscura");
            }
            // a torre (o hexágono achatado), um pouco girada, com o canhão caído
            float gt = Entre(r, -35f, 35f);
            var T = M * Em(V(0f, 1.65f, 0.4f), 0f, gt, 0f);
            var torre = new[] { new Vector2(-1.2f, -1.6f), new Vector2(1.2f, -1.6f), new Vector2(1.5f, 0f), new Vector2(1.2f, 1.7f), new Vector2(-1.2f, 1.7f), new Vector2(-1.5f, 0f) };
            var topo = new Vector2[torre.Length];
            for (int i = 0; i < torre.Length; i++) topo[i] = torre[i] * 0.82f;
            PrismaYAfinado(vis, T, torre, topo, 0f, 0.85f, "FerrugemEscura");
            Cilindro(vis, T, V(0f, 0.45f, -1.6f), V(0f, 0.45f - Entre(r, 0.4f, 0.8f), -6.4f), 0.11f, 8, "FerrugemEscura", true);
            Cilindro(vis, T, V(0f, 0.45f, -1.5f), V(0f, 0.45f, -2.4f), 0.22f, 8, "Ferrugem", true);
            Bloco(vis, T * Em(V(0.5f, 0.85f, 0.6f), -70f, 0f, 0f), V(0f, 0f, 0.3f), V(0.7f, 0.06f, 0.6f), "FerrugemEscura");
            Cilindro(vis, T, V(-0.6f, 0.85f, 0.5f), V(-0.6f, 1.05f, 0.5f), 0.3f, 8, "Ferrugem", true);
            // a fuligem e o óleo no chão
            Quad(vis, M, V(-1.0f, 1.652f, -1.6f), V(1.3f, 1.652f, -1.4f), V(1.1f, 1.652f, 2.6f), V(-1.2f, 1.652f, 2.2f), Vector3.up, "Pneu");
            for (int k = 0; k < 2; k++)
            {
                var c = V(Entre(r, -3f, 3f), 0.015f, Entre(r, -4f, 4f));
                Quad(vis, M, c + V(-2.2f, 0f, -1.5f), c + V(2.1f, 0f, -1.8f), c + V(2.4f, 0f, 1.7f), c + V(-1.8f, 0f, 1.9f), Vector3.up, "Pneu");
            }
            Colide(col, M, V(0f, 0.85f, 0f), V(4.4f, 1.7f, 7.8f));
            Colide(col, M, V(0f, 2.1f, 0.4f), V(3f, 0.9f, 3.3f), gt);
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O galpão de manutenção: 24 × 12 m (x × z), a estrutura de metal (os pilares a cada 4 m, as tesouras), a lona verde de
        /// 2 águas (o beiral a 4 m, a cumeeira a 5,5 m) com os fundos e as cabeceiras fechados e a frente (-z) aberta; dentro, a
        /// bancada, os pneus, os tambores e o bloco de motor na talha. Colisão: os fundos, as cabeceiras, os pilares da frente,
        /// a laje da sombra, a bancada e os tambores. 'abrigo': o chão coberto. Teto: 800.
        /// </summary>
        public static int GalpaoDeManutencao(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, out Rect abrigo, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = LarguraDoGalpao * 0.5f, hz = FundoDoGalpao * 0.5f;
            const float be = 4f, cu = 5.5f;
            for (int k = 0; k <= 6; k++)
            {
                float x = -hx + k * 4f;
                foreach (int lado in new[] { -1, 1 })
                {
                    Viga(vis, M, V(x, 0f, lado * hz), V(x, be, lado * hz), 0.16f, 0.16f, "Metal");
                    Viga(vis, M, V(x, be, lado * hz), V(x, cu, 0f), 0.12f, 0.12f, "Metal");
                    if (lado < 0) Colide(col, M, V(x, be * 0.5f, -hz), V(0.2f, be, 0.2f));
                }
            }
            // a lona: as 2 águas, os fundos e as cabeceiras (por fora e por dentro)
            QuadD(vis, M, V(-hx - 0.2f, be, -hz - 0.2f), V(hx + 0.2f, be, -hz - 0.2f), V(hx + 0.2f, cu + 0.05f, 0f), V(-hx - 0.2f, cu + 0.05f, 0f), V(0f, 2f, -1f), "PlasticoVerde");
            QuadD(vis, M, V(-hx - 0.2f, be, hz + 0.2f), V(hx + 0.2f, be, hz + 0.2f), V(hx + 0.2f, cu + 0.05f, 0f), V(-hx - 0.2f, cu + 0.05f, 0f), V(0f, 2f, 1f), "PlasticoVerde");
            QuadD(vis, M, V(-hx, 0f, hz + 0.05f), V(hx, 0f, hz + 0.05f), V(hx, be, hz + 0.05f), V(-hx, be, hz + 0.05f), Vector3.forward, "PlasticoVerde");
            foreach (int lado in new[] { -1, 1 })
            {
                float x = lado * (hx + 0.05f);
                QuadD(vis, M, V(x, 0f, -hz), V(x, 0f, hz), V(x, be, hz), V(x, be, -hz), V(lado, 0f, 0f), "PlasticoVerde");
                TriD(vis, M, V(x, be, -hz), V(x, be, hz), V(x, cu, 0f), V(lado, 0f, 0f), "PlasticoVerde");
                Colide(col, M, V(x, be * 0.5f, 0f), V(0.15f, be, FundoDoGalpao));
            }
            Colide(col, M, V(0f, be * 0.5f, hz + 0.05f), V(LarguraDoGalpao, be, 0.15f));
            Colide(col, M, V(0f, be + 0.15f, 0f), V(LarguraDoGalpao, 0.2f, FundoDoGalpao));
            // um rasgo na lona da frente (a água de -z), pendurado
            QuadD(vis, M, V(Entre(r, -6f, 2f), be - 0.05f, -hz - 0.2f), V(Entre(r, 3f, 6f), be - 0.05f, -hz - 0.2f), V(Entre(r, 3f, 6f), be - 1.4f, -hz - 0.35f), V(Entre(r, -6f, 2f), be - 1.1f, -hz - 0.3f), Vector3.back, "PlasticoVerde");
            // a bancada, os tambores, os pneus e o motor na talha
            Bloco(vis, M, V(-6f, 0.9f, hz - 0.6f), V(4f, 0.08f, 0.9f), "Madeira");
            foreach (float x in new[] { -7.8f, -4.2f }) Bloco(vis, M, V(x, 0.45f, hz - 0.6f), V(0.08f, 0.9f, 0.8f), "Metal");
            Colide(col, M, V(-6f, 0.47f, hz - 0.6f), V(4f, 0.94f, 0.9f));
            for (int k = 0; k < 3; k++)
            {
                var c = V(6f + k * 0.7f, 0f, hz - 0.6f);
                Cilindro(vis, M, c, c + V(0f, 0.9f, 0f), 0.3f, 8, k == 1 ? "Ferrugem" : "CarroVerde", true);
            }
            Colide(col, M, V(6.7f, 0.45f, hz - 0.6f), V(2.2f, 0.9f, 0.65f));
            for (int k = 0; k < 4; k++)
            {
                var c = V(10f, 0.15f + k * 0.28f, hz - 2.2f + Entre(r, -0.08f, 0.08f));
                Cilindro(vis, M, c - V(0f, 0.14f, 0f), c + V(0f, 0.14f, 0f), 0.45f, 8, "Pneu", true);
            }
            Bloco(vis, M, V(0f, 1.2f, 1f), V(1.0f, 0.7f, 0.8f), "Ferrugem");
            Fita(vis, M, V(0f, 1.55f, 1f), V(0f, cu - 0.4f, 1f), Vector3.right, 0.05f, "Metal");
            abrigo = new Rect(-hx + 0.5f, -hz + 0.5f, LarguraDoGalpao - 1f, FundoDoGalpao - 1f);
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o setor 5: o comando e o depósito

        /// <summary>
        /// O prédio do comando: 20 × 12 m (x × z), 1 andar (paredes de 3,4 m), a laje com a platibanda e a antena; a porta da
        /// frente (-z) aberta em x = -6; dentro, o salão com as mesas, as cadeiras, os arquivos e os papéis; a sala do fundo
        /// (x de 2 a 10, z de 1 a 6) fechada por paredes inteiras: a porta dela (no salão, em z = 1) é só pintada, de aço, com o
        /// cadeado ('porta': para o PortaTrancadaNaMira); dentro, o rádio na mesa, a mesa dos mapas, os mapas na parede e as
        /// pastas; a janela dela nos fundos (+z), de vidro com caixa ('janela'): dá para ver dentro com a lanterna. Colisão: as
        /// paredes em pedaços, a laje, as mesas. 'sala': o chão da sala trancada; 'abrigo': o chão de dentro (a sala também).
        /// Teto: 3.000.
        /// </summary>
        public static int PredioDoComando(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M,
                                          out AberturaDoKit porta, out AberturaDoKit janela, out Rect sala, out Rect abrigo, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = LarguraDoComando * 0.5f, hz = FundoDoComando * 0.5f, a = AlturaDoComando;
            const float e = 0.25f, b = 0.2f;
            Bloco(vis, M, V(0f, b * 0.5f, 0f), V(LarguraDoComando + 0.4f, b, FundoDoComando + 0.4f), "Concreto");
            Colide(col, M, V(0f, b * 0.5f, 0f), V(LarguraDoComando + 0.4f, b, FundoDoComando + 0.4f));
            var B = M * Em(V(0f, b, 0f));
            // a frente com a porta (x = -6, 1,6 × 2,3) e 4 janelas pintadas
            const float xPorta = -6f;
            PecaDeParede(vis, col, B, -hx, xPorta - 0.8f, 0f, a, -hz + e * 0.5f, e, "ConcretoClaro");
            PecaDeParede(vis, col, B, xPorta + 0.8f, hx, 0f, a, -hz + e * 0.5f, e, "ConcretoClaro");
            PecaDeParede(vis, col, B, xPorta - 0.8f, xPorta + 0.8f, 2.3f, a, -hz + e * 0.5f, e, "ConcretoClaro");
            foreach (float x in new[] { -8.6f, -2.5f, 1.5f, 6f })
            {
                Quad(vis, B, V(x - 0.8f, 1.1f, -hz - 0.012f), V(x + 0.8f, 1.1f, -hz - 0.012f), V(x + 0.8f, 2.3f, -hz - 0.012f), V(x - 0.8f, 2.3f, -hz - 0.012f), Vector3.back, "Vidro");
                Quad(vis, B, V(x - 0.8f, 1.1f, -hz + e + 0.012f), V(x + 0.8f, 1.1f, -hz + e + 0.012f), V(x + 0.8f, 2.3f, -hz + e + 0.012f), V(x - 0.8f, 2.3f, -hz + e + 0.012f), Vector3.forward, "Vidro");
            }
            // os fundos com a janela da sala (x de 5,2 a 6,8, y de 1 a 2,2): o vidro tem caixa
            const float j0 = 5.2f, j1 = 6.8f, jy0 = 1.0f, jy1 = 2.2f;
            PecaDeParede(vis, col, B, -hx, j0, 0f, a, hz - e * 0.5f, e, "ConcretoClaro");
            PecaDeParede(vis, col, B, j1, hx, 0f, a, hz - e * 0.5f, e, "ConcretoClaro");
            PecaDeParede(vis, col, B, j0, j1, 0f, jy0, hz - e * 0.5f, e, "ConcretoClaro");
            PecaDeParede(vis, col, B, j0, j1, jy1, a, hz - e * 0.5f, e, "ConcretoClaro");
            var meioJanela = V((j0 + j1) * 0.5f, b + (jy0 + jy1) * 0.5f, hz - e * 0.5f);
            Bloco(vis, M, meioJanela, V(j1 - j0, jy1 - jy0, 0.04f), "Vidro");
            Colide(col, M, meioJanela, V(j1 - j0, jy1 - jy0, 0.06f));
            Viga(vis, M, meioJanela + V(0f, -0.6f, -0.05f), meioJanela + V(0f, 0.6f, -0.05f), 0.04f, 0.04f, "Metal");
            janela = new AberturaDoKit(meioJanela, V(j1 - j0, jy1 - jy0, 0.06f));
            // as cabeceiras
            foreach (int lado in new[] { -1, 1 })
                PecaDeParedeZ(vis, col, B, lado * (hx - e * 0.5f), -hz + e, hz - e, 0f, a, e);
            // a sala do fundo: as paredes inteiras (z = 1, de x 2 a hx; x = 2, de z 1 a hz)
            const float sx0 = 2f, sz0 = 1f;
            PecaDeParede(vis, col, B, sx0 - 0.1f, hx - e, 0f, a, sz0, 0.2f, "ConcretoClaro");
            PecaDeParedeZ(vis, col, B, sx0, sz0, hz - e, 0f, a, 0.2f);
            // a porta pintada de aço com o cadeado, do lado do salão (-z)
            const float xp = 5.5f;
            var frente = sz0 - 0.1f - 0.012f;
            Quad(vis, B, V(xp - 0.5f, 0f, frente), V(xp + 0.5f, 0f, frente), V(xp + 0.5f, 2.2f, frente), V(xp - 0.5f, 2.2f, frente), Vector3.back, "Metal");
            Quad(vis, B, V(xp - 0.58f, 2.2f, frente), V(xp + 0.58f, 2.2f, frente), V(xp + 0.58f, 2.3f, frente), V(xp - 0.58f, 2.3f, frente), Vector3.back, "FerrugemEscura");
            Bloco(vis, B, V(xp + 0.36f, 1.05f, frente - 0.03f), V(0.22f, 0.05f, 0.05f), "Ferrugem");
            Bloco(vis, B, V(xp + 0.42f, 0.95f, frente - 0.06f), V(0.08f, 0.1f, 0.04f), "Metal");
            Quad(vis, B, V(xp - 0.3f, 1.6f, frente - 0.002f), V(xp + 0.3f, 1.6f, frente - 0.002f), V(xp + 0.3f, 1.85f, frente - 0.002f), V(xp - 0.3f, 1.85f, frente - 0.002f), Vector3.back, "PlacaAmarela");
            porta = new AberturaDoKit(V(xp, b + 1.1f, sz0 - 0.1f - 0.05f), V(1.0f, 2.2f, 0.1f));
            sala = new Rect(sx0 + 0.15f, sz0 + 0.15f, hx - e - 0.1f - (sx0 + 0.15f), hz - e - 0.1f - (sz0 + 0.15f));
            // a sala por dentro: o rádio na mesa (contra a parede de x = hx), a mesa dos mapas, os mapas, as pastas
            Bloco(vis, B, V(hx - e - 0.45f, 0.76f, 3.5f), V(0.8f, 0.05f, 2.0f), "Madeira");
            Bloco(vis, B, V(hx - e - 0.45f, 0.37f, 3.5f), V(0.7f, 0.74f, 1.9f), "MadeiraVelha");
            Colide(col, B, V(hx - e - 0.45f, 0.39f, 3.5f), V(0.8f, 0.78f, 2.0f));
            Bloco(vis, B, V(hx - e - 0.5f, 0.98f, 3.2f), V(0.45f, 0.38f, 0.7f), "CarroVerde");
            Quad(vis, B, V(hx - e - 0.73f, 0.88f, 2.95f), V(hx - e - 0.73f, 0.88f, 3.45f), V(hx - e - 0.73f, 1.1f, 3.45f), V(hx - e - 0.73f, 1.1f, 2.95f), Vector3.left, "PlasticoPreto");
            Bloco(vis, B, V(hx - e - 0.45f, 0.86f, 4.1f), V(0.2f, 0.15f, 0.3f), "PlasticoPreto");   // o fone
            Fita(vis, B, V(hx - e - 0.4f, 1.17f, 3.0f), V(hx - e - 0.3f, 2.4f, 2.9f), Vector3.forward, 0.02f, "Metal");   // a antena
            Bloco(vis, B, V(6f, 0.86f, 3.4f), V(2.2f, 0.06f, 1.4f), "Madeira");
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                    Bloco(vis, B, V(6f + sx * 1.0f, 0.42f, 3.4f + sz * 0.6f), V(0.06f, 0.84f, 0.06f), "Metal");
            Colide(col, B, V(6f, 0.45f, 3.4f), V(2.2f, 0.9f, 1.4f));
            Quad(vis, B, V(5.2f, 0.895f, 2.9f), V(6.8f, 0.895f, 2.9f), V(6.8f, 0.895f, 3.9f), V(5.2f, 0.895f, 3.9f), Vector3.up, "PlacaVerde");
            for (int k = 0; k < 3; k++)
            {
                float z = 1.9f + k * 1.3f;
                float x = sx0 + 0.1f + 0.012f;
                Quad(vis, B, V(x, 1.3f, z - 0.5f), V(x, 1.3f, z + 0.5f), V(x, 2.2f, z + 0.5f), V(x, 2.2f, z - 0.5f), Vector3.right, k == 1 ? "PlacaAmarela" : "PlacaBranca");
                Quad(vis, B, V(x + 0.002f, 1.5f, z - 0.3f), V(x + 0.002f, 1.5f, z + 0.1f), V(x + 0.002f, 1.9f, z + 0.25f), V(x + 0.002f, 1.8f, z - 0.2f), Vector3.right, "PlacaVerde");
                Quad(vis, B, V(x + 0.003f, 1.62f, z - 0.04f), V(x + 0.003f, 1.62f, z + 0.04f), V(x + 0.003f, 1.7f, z + 0.04f), V(x + 0.003f, 1.7f, z - 0.04f), Vector3.right, "PlacaVermelha");
            }
            for (int k = 0; k < 4; k++)
                BlocoG(vis, B, V(5.5f + Entre(r, -0.6f, 0.6f), 0.92f, 3.6f + Entre(r, -0.4f, 0.3f)), 0f, Entre(r, 0f, 90f), 0f, V(0.24f, 0.04f, 0.32f), k % 2 == 0 ? "Papelao" : "PlacaAmarela");
            Bloco(vis, B, V(hx - e - 0.35f, 0.65f, 5.3f), V(0.6f, 1.3f, 0.5f), "CarroVerde");   // o arquivo
            // o salão: 4 mesas com cadeiras, 3 arquivos, os papéis no chão
            for (int k = 0; k < 4; k++)
            {
                var c = V(-7.5f + (k % 2) * 4.5f, 0f, -2.8f + (k / 2) * 3.6f);
                var Mm = B * Em(c, Entre(r, -15f, 15f) + (k == 3 ? 70f : 0f));
                Bloco(vis, Mm, V(0f, 0.74f, 0f), V(1.5f, 0.05f, 0.75f), "Metal");
                Bloco(vis, Mm, V(-0.55f, 0.37f, 0f), V(0.4f, 0.72f, 0.7f), "CarroVerde");
                Bloco(vis, Mm, V(0.72f, 0.37f, 0f), V(0.04f, 0.72f, 0.7f), "Metal");
                Colide(col, Mm, V(0f, 0.38f, 0f), V(1.5f, 0.77f, 0.75f));
                var Cd = Mm * Em(V(Entre(r, -0.3f, 0.3f), 0f, 0.75f), Entre(r, -40f, 40f));
                Bloco(vis, Cd, V(0f, 0.45f, 0f), V(0.45f, 0.06f, 0.45f), "PlasticoPreto");
                Bloco(vis, Cd, V(0f, 0.75f, 0.2f), V(0.45f, 0.5f, 0.05f), "PlasticoPreto");
                Viga(vis, Cd, V(0f, 0f, 0f), V(0f, 0.43f, 0f), 0.05f, 0.05f, "Metal");
            }
            for (int k = 0; k < 3; k++)
            {
                var c = V(-hx + e + 0.35f, 0f, -3.5f + k * 1.0f);
                Bloco(vis, B, c + V(0f, 0.65f, 0f), V(0.6f, 1.3f, 0.5f), "CarroVerde");
                for (int g = 0; g < 3; g++)
                    Quad(vis, B, c + V(0.302f, 0.25f + g * 0.4f, -0.18f), c + V(0.302f, 0.25f + g * 0.4f, 0.18f), c + V(0.302f, 0.3f + g * 0.4f, 0.18f), c + V(0.302f, 0.3f + g * 0.4f, -0.18f), Vector3.right, "Metal");
            }
            Colide(col, B, V(-hx + e + 0.35f, 0.65f, -2.5f), V(0.6f, 1.3f, 3f));
            for (int k = 0; k < 8; k++)
            {
                var c = V(Entre(r, -9f, 1f), 0.012f, Entre(r, -5f, 5f));
                var Q = B * Em(c, Entre(r, 0f, 360f));
                Quad(vis, Q, V(-0.11f, 0f, -0.15f), V(0.11f, 0f, -0.15f), V(0.11f, 0f, 0.15f), V(-0.11f, 0f, 0.15f), Vector3.up, k % 3 == 0 ? "PlacaAmarela" : "PlacaBranca");
            }
            // a laje, a platibanda, a antena, a bandeira rasgada e a porta da frente caída
            Bloco(vis, B, V(0f, a + 0.12f, 0f), V(LarguraDoComando + 0.3f, 0.24f, FundoDoComando + 0.3f), "Concreto");
            Colide(col, B, V(0f, a + 0.12f, 0f), V(LarguraDoComando + 0.3f, 0.24f, FundoDoComando + 0.3f));
            Bloco(vis, B, V(0f, a + 0.45f, -hz - 0.02f), V(LarguraDoComando + 0.3f, 0.45f, 0.2f), "ConcretoClaro");
            Bloco(vis, B, V(0f, a + 0.45f, hz + 0.02f), V(LarguraDoComando + 0.3f, 0.45f, 0.2f), "ConcretoClaro");
            foreach (int lado in new[] { -1, 1 })
                Bloco(vis, B, V(lado * (hx + 0.02f), a + 0.45f, 0f), V(0.2f, 0.45f, FundoDoComando - 0.1f), "ConcretoClaro");
            Cilindro(vis, B, V(7f, a + 0.24f, 4f), V(7f, a + 7f, 4f), 0.06f, 6, "Metal");
            for (int k = 1; k <= 3; k++)
                Fita(vis, B, V(7f, a + 0.24f + k * 1.7f, 4f), V(7f + 0.6f, a + 0.24f + k * 1.7f, 4f), Vector3.up, 0.03f, "Metal");
            Cilindro(vis, B, V(xPorta - 2.4f, 0f, -hz - 1.6f), V(xPorta - 2.4f, 6f, -hz - 1.6f), 0.05f, 6, "Metal");
            QuadD(vis, B, V(xPorta - 2.35f, 5.9f, -hz - 1.6f), V(xPorta - 1.1f, 5.6f, -hz - 1.6f), V(xPorta - 1.3f, 5.1f, -hz - 1.6f), V(xPorta - 2.35f, 5.2f, -hz - 1.6f), Vector3.back, "CarroAzul");
            BlocoG(vis, B, V(xPorta + 0.2f, 0.04f, -hz - 1.2f), 0f, Entre(r, -30f, 30f), 0f, V(1.0f, 0.05f, 2.1f), "Metal");
            abrigo = new Rect(-hx + e + 0.1f, -hz + e + 0.1f, LarguraDoComando - 2f * e - 0.2f, FundoDoComando - 2f * e - 0.2f);
            // os sacos de areia em volta da porta
            SacosDeAreia(vis, col, M * Em(V(xPorta - 2f, 0f, -hz - 0.6f), 0f), 6, r);
            SacosDeAreia(vis, col, M * Em(V(xPorta + 2f, 0f, -hz - 0.6f), 0f), 6, r);
            return vis.Triangulos - t0;
        }

        // um pedaço de parede ao longo de z, de z0 a z1, em x
        static void PecaDeParedeZ(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float x, float z0, float z1, float y0, float y1, float e)
        {
            if (z1 - z0 < 0.01f || y1 - y0 < 0.01f) return;
            var meio = V(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            var tam = V(e, y1 - y0, z1 - z0);
            Bloco(vis, M, meio, tam, "ConcretoClaro");
            Colide(col, M, meio, tam);
        }

        /// <summary>
        /// O depósito: o galpão de lona aberto (24 × 12 m, x × z), o arco de 5 lados de lona verde-saco sobre os arcos de metal a
        /// cada 8 m, as duas cabeceiras (±x) abertas; 3 pallets vazios dentro. Colisão: o arco em degraus (os lados, os ombros,
        /// o teto) e os pallets. 'abrigo': o chão coberto. Teto: 600.
        /// </summary>
        public static int Deposito(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, out Rect abrigo, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = LarguraDoGalpao * 0.5f, hz = FundoDoGalpao * 0.5f;
            const float alto = 4.6f, pe = 2.2f;
            const int segs = 5;
            Vector3 Arco(int i, float x)
            {
                float f = Mathf.PI * i / segs;
                return V(x, pe + (alto - pe) * Mathf.Sin(f), hz * Mathf.Cos(f));
            }
            // as paredes retas até 2,2 m e o arco por cima (por fora e por dentro)
            foreach (int lado in new[] { -1, 1 })
            {
                QuadD(vis, M, V(-hx, 0f, lado * hz), V(hx, 0f, lado * hz), V(hx, pe, lado * hz), V(-hx, pe, lado * hz), V(0f, 0f, lado), "SacoVerde");
                Colide(col, M, V(0f, pe * 0.5f, lado * hz), V(LarguraDoGalpao, pe, 0.15f));
            }
            for (int i = 0; i < segs; i++)
            {
                Vector3 p0 = Arco(i, -hx), p1 = Arco(i + 1, -hx), p2 = Arco(i + 1, hx), p3 = Arco(i, hx);
                var fora = (p0 + p1) * 0.5f - V(-hx, pe, 0f);
                fora.x = 0f;
                QuadD(vis, M, p0, p1, p2, p3, fora, "SacoVerde");
            }
            // os arcos de metal (os pés e as 5 barras) a cada 8 m
            for (int k = 0; k <= 3; k++)
            {
                float x = -hx + k * 8f;
                foreach (int lado in new[] { -1, 1 })
                    Viga(vis, M, V(x, 0f, lado * (hz - 0.08f)), V(x, pe, lado * (hz - 0.08f)), 0.08f, 0.08f, "Metal");
                for (int i = 0; i < segs; i++)
                {
                    var p0 = Arco(i, x); var p1 = Arco(i + 1, x);
                    var dentro = V(0f, pe - (p0.y + p1.y) * 0.5f, -(p0.z + p1.z) * 0.5f).normalized * 0.08f;
                    Viga(vis, M, p0 + dentro, p1 + dentro, 0.07f, 0.07f, "Metal");
                }
            }
            // o arco em caixas: os ombros e o teto (as paredes retas já têm caixa)
            float z36 = hz * Mathf.Cos(Mathf.PI / segs);
            Colide(col, M, V(0f, alto + 0.05f, 0f), V(LarguraDoGalpao, 0.2f, 2f * z36));
            foreach (int lado in new[] { -1, 1 })
                Colide(col, M, V(0f, (pe + alto) * 0.5f, lado * (hz + z36) * 0.5f), V(LarguraDoGalpao, alto - pe, hz - z36 + 0.3f));
            // os pallets vazios
            for (int k = 0; k < 3; k++)
                Pallet(vis, col, M * Em(V(-6f + k * 5f + Entre(r, -1f, 1f), 0f, Entre(r, -2f, 2f)), Entre(r, 0f, 90f)), r);
            abrigo = new Rect(-hx + 0.3f, -hz + 0.4f, LarguraDoGalpao - 0.6f, FundoDoGalpao - 0.8f);
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A caixa de munição verde (0,75 × 0,32 × 0,4 m), as alças, a faixa amarela; arrombada: a tampa jogada ao lado e a caixa
        /// aberta (vazia por dentro). 1 caixa de colisão. Teto: 60.
        /// </summary>
        public static int CaixaDeMunicao(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null, bool arrombada = false)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var t = TamanhoDaCaixaDeMunicao;
            if (!arrombada)
            {
                Bloco(vis, M, V(0f, t.y * 0.5f - 0.02f, 0f), V(t.x, t.y - 0.04f, t.z), "CarroVerde");
                Bloco(vis, M, V(0f, t.y - 0.02f, 0f), V(t.x + 0.02f, 0.05f, t.z + 0.02f), "CarroVerde");
            }
            else
            {
                CaixaAbertaK3(vis, M, Vector3.zero, V(t.x, t.y - 0.04f, t.z), "CarroVerde", "PlasticoPreto");
                BlocoG(vis, M, V(t.x * 0.5f + 0.35f, 0.03f, Entre(r, -0.2f, 0.2f)), 0f, Entre(r, -40f, 40f), Entre(r, -8f, 8f), V(t.x + 0.02f, 0.05f, t.z + 0.02f), "CarroVerde");
            }
            foreach (int lado in new[] { -1, 1 })
                Bloco(vis, M, V(lado * (t.x * 0.5f + 0.02f), t.y * 0.6f, 0f), V(0.04f, 0.04f, 0.16f), "PlasticoPreto");
            Quad(vis, M, V(-0.2f, t.y * 0.4f, -t.z * 0.5f - 0.003f), V(0.2f, t.y * 0.4f, -t.z * 0.5f - 0.003f), V(0.2f, t.y * 0.4f + 0.05f, -t.z * 0.5f - 0.003f), V(-0.2f, t.y * 0.4f + 0.05f, -t.z * 0.5f - 0.003f), Vector3.back, "PlacaAmarela");
            Colide(col, M, V(0f, t.y * 0.5f, 0f), t);
            return vis.Triangulos - t0;
        }

        // a caixa aberta em cima (as 4 paredes por fora e por dentro, sem espessura, e o fundo por dentro)
        static void CaixaAbertaK3(MalhaDeObra vis, Matrix4x4 M, Vector3 pe, Vector3 tam, Cor fora, Cor dentro)
        {
            float hx = tam.x * 0.5f, hz = tam.z * 0.5f, y0 = pe.y, y1 = pe.y + tam.y, yf = pe.y + 0.02f;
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

        /// <summary>O pallet: 1,2 × 0,14 × 1,0 m, o tampo e 2 travessas. 1 caixa. Teto: 40.</summary>
        public static int Pallet(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var t = TamanhoDoPallet;
            Bloco(vis, M, V(0f, t.y - 0.012f, 0f), V(t.x, 0.024f, t.z), r.Next(2) == 0 ? "MadeiraVelha" : "Madeira");
            foreach (int lado in new[] { -1, 1 })
                Bloco(vis, M, V(0f, (t.y - 0.024f) * 0.5f, lado * (t.z * 0.5f - 0.05f)), V(t.x, t.y - 0.024f, 0.1f), "MadeiraVelha");
            Colide(col, M, V(0f, t.y * 0.5f, 0f), t);
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A pilha do depósito: um pallet com 'n' caixas de munição empilhadas (3 por camada, 2 a 3 camadas), algumas
        /// arrombadas. Colisão: o pallet e uma caixa para a pilha. Teto: 40 + 60 por caixa.
        /// </summary>
        public static int PilhaDeMunicao(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, int n, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            Pallet(vis, col, M, r);
            var t = TamanhoDaCaixaDeMunicao;
            float y = TamanhoDoPallet.y;
            int camadas = 0;
            for (int k = 0; k < n; k++)
            {
                int c = k / 3, i = k % 3;
                camadas = c + 1;
                var p = V(i == 2 ? 0f : (i == 0 ? -0.2f : 0.2f), y + c * t.y, i == 2 ? 0.25f : -0.2f);
                if (i == 2) p.x = 0f;
                bool arrombada = c == (n - 1) / 3 && r.Next(3) == 0;
                CaixaDeMunicao(vis, null, M * Em(p, i == 2 ? 0f : 90f + Entre(r, -4f, 4f)), r, arrombada);
            }
            if (n > 0) Colide(col, M, V(0f, y + camadas * t.y * 0.5f, 0f), V(1.2f, camadas * t.y, 1.0f));
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a fila e o céu

        /// <summary>
        /// O carro largado na fila: o sedã (modelo 0) ou a caminhonete (1), na cor dada (ou sorteada entre vinho, cinza, branco,
        /// bege e azul), as portas da frente abertas (e uma de trás, no sedã), o porta-malas aberto às vezes, os pneus murchos.
        /// A frente em -z, deitado ao longo de z. 1 caixa. Teto: 500.
        /// </summary>
        public static int CarroDaFila(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null,
                                      int modelo = -1, string cor = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            if (modelo < 0) modelo = r.Next(3) == 0 ? 1 : 0;
            cor ??= Uma(r, CoresDosCarros);
            bool picape = modelo == 1;
            float comp = picape ? 5.2f : 4.6f, hx = 0.9f, hz = comp * 0.5f;
            // a carroceria de baixo, com a frente e a traseira um pouco mais baixas
            var lado = new[] { new Vector2(-hz, 0.38f), new Vector2(hz, 0.38f), new Vector2(hz, 0.85f), new Vector2(hz - 0.9f, 1.0f), new Vector2(-hz + 1.0f, 1.0f), new Vector2(-hz, 0.88f) };
            PrismaXdeZY(vis, M, lado, -hx, hx, cor);
            if (!picape)
            {
                var cab = new[] { new Vector2(-1.0f, 1.0f), new Vector2(1.3f, 1.0f), new Vector2(0.85f, 1.45f), new Vector2(-0.55f, 1.45f) };
                PrismaXdeZY(vis, M, cab, -hx + 0.06f, hx - 0.06f, cor);
                // os vidros (os lados, o para-brisa e o de trás)
                foreach (int s in new[] { -1, 1 })
                {
                    float x = s * (hx - 0.06f + 0.004f);
                    vis.Face(new[] { M.MultiplyPoint3x4(V(x, 1.04f, -0.92f)), M.MultiplyPoint3x4(V(x, 1.04f, 1.22f)), M.MultiplyPoint3x4(V(x, 1.41f, 0.8f)), M.MultiplyPoint3x4(V(x, 1.41f, -0.52f)) }, M.MultiplyVector(V(s, 0f, 0f)), "VidroCarro");
                }
                Quad(vis, M, V(-0.78f, 1.03f, -0.99f), V(0.78f, 1.03f, -0.99f), V(0.78f, 1.43f, -0.57f), V(-0.78f, 1.43f, -0.57f), V(0f, 0.7f, -0.7f), "VidroCarro");
                Quad(vis, M, V(-0.78f, 1.03f, 1.29f), V(0.78f, 1.03f, 1.29f), V(0.78f, 1.43f, 0.87f), V(-0.78f, 1.43f, 0.87f), V(0f, 0.7f, 0.7f), "VidroCarro");
            }
            else
            {
                var cab = new[] { new Vector2(-1.2f, 1.0f), new Vector2(0.4f, 1.0f), new Vector2(0.4f, 1.75f), new Vector2(-0.6f, 1.75f) };
                PrismaXdeZY(vis, M, cab, -hx + 0.04f, hx - 0.04f, cor);
                Quad(vis, M, V(-0.8f, 1.04f, -1.21f), V(0.8f, 1.04f, -1.21f), V(0.8f, 1.7f, -0.63f), V(-0.8f, 1.7f, -0.63f), V(0f, 0.6f, -0.7f), "VidroCarro");
                foreach (int s in new[] { -1, 1 })
                {
                    float x = s * (hx - 0.04f + 0.004f);
                    vis.Face(new[] { M.MultiplyPoint3x4(V(x, 1.06f, -1.1f)), M.MultiplyPoint3x4(V(x, 1.06f, 0.3f)), M.MultiplyPoint3x4(V(x, 1.7f, 0.3f)), M.MultiplyPoint3x4(V(x, 1.7f, -0.58f)) }, M.MultiplyVector(V(s, 0f, 0f)), "VidroCarro");
                }
                // a caçamba aberta em cima, com malas
                CaixaAbertaK3(vis, M, V(0f, 1.0f, 1.55f), V(1.7f, 0.45f, 2.1f), cor, "PlasticoPreto");
                Mala(vis, null, M * Em(V(Entre(r, -0.4f, 0.4f), 1.02f, 1.4f), Entre(r, -30f, 30f)), r);
            }
            // as rodas (murchas: um pouco enterradas)
            foreach (int sx in new[] { -1, 1 })
                foreach (float z in new[] { -hz + 0.85f, hz - 0.85f })
                {
                    float rr = 0.36f;
                    var c = V(sx * (hx - 0.05f), rr - (r.Next(3) == 0 ? 0.08f : 0.02f), z);
                    Cilindro(vis, M, c, c + V(sx * 0.2f, 0f, 0f), rr, 8, "Pneu", true);
                }
            // os faróis e as lanternas
            foreach (int sx in new[] { -1, 1 })
            {
                Quad(vis, M, V(sx * 0.55f, 0.65f, -hz - 0.005f), V(sx * 0.85f, 0.65f, -hz - 0.005f), V(sx * 0.85f, 0.8f, -hz - 0.005f), V(sx * 0.55f, 0.8f, -hz - 0.005f), Vector3.back, "Farol");
                Quad(vis, M, V(sx * 0.6f, 0.65f, hz + 0.005f), V(sx * 0.85f, 0.65f, hz + 0.005f), V(sx * 0.85f, 0.8f, hz + 0.005f), V(sx * 0.6f, 0.8f, hz + 0.005f), Vector3.forward, "Lanterna");
            }
            Bloco(vis, M, V(0f, 0.45f, -hz - 0.06f), V(1.8f, 0.14f, 0.12f), "Cromo");
            Bloco(vis, M, V(0f, 0.45f, hz + 0.06f), V(1.8f, 0.14f, 0.12f), "Cromo");
            // as portas abertas: as da frente sempre; no sedã, uma de trás às vezes
            foreach (int sx in new[] { -1, 1 })
            {
                if (sx > 0 && r.Next(4) == 0) continue;
                float zDob = picape ? -1.15f : -0.95f;
                var P = M * Em(V(sx * hx, 0.4f, zDob), sx * Entre(r, 45f, 70f));
                Bloco(vis, P, V(0f, 0.38f, 0.55f), V(0.08f, 0.76f, 1.1f), cor);
                Quad(vis, P, V(sx * 0.045f, 0.65f, 0.15f), V(sx * 0.045f, 0.65f, 1.0f), V(sx * 0.045f, 0.95f, 0.95f), V(sx * 0.045f, 0.95f, 0.3f), V(sx, 0f, 0f), "VidroCarro");
            }
            if (!picape && r.Next(2) == 0)
            {
                int sx = r.Next(2) == 0 ? -1 : 1;
                var P = M * Em(V(sx * hx, 0.4f, 0.2f), sx * Entre(r, 40f, 65f));
                Bloco(vis, P, V(0f, 0.38f, 0.5f), V(0.08f, 0.76f, 1.0f), cor);
            }
            if (!picape && r.Next(3) == 0)
                BlocoG(vis, M, V(0f, 1.25f, hz - 0.4f), -60f, 0f, 0f, V(1.6f, 0.05f, 0.9f), cor);   // o porta-malas aberto
            Colide(col, M, V(0f, 0.8f, 0f), V(1.9f, 1.6f, comp + 0.1f));
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// A mala: 0,7 × 0,26 × 0,45 m (deitada), a alça e as 2 cintas; aberta: o fundo oco com a roupa e a tampa aberta para
        /// trás. 1 caixa. Teto: 40.
        /// </summary>
        public static int Mala(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null, bool aberta = false, string cor = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            cor ??= Uma(r, CoresDasMalas);
            if (!aberta)
            {
                Bloco(vis, M, V(0f, 0.13f, 0f), V(0.7f, 0.26f, 0.45f), cor);
                Bloco(vis, M, V(0f, 0.27f, 0f), V(0.2f, 0.03f, 0.04f), "PlasticoPreto");
                foreach (float x in new[] { -0.18f, 0.18f })
                    Quad(vis, M, V(x - 0.025f, 0.262f, -0.225f), V(x + 0.025f, 0.262f, -0.225f), V(x + 0.025f, 0.262f, 0.225f), V(x - 0.025f, 0.262f, 0.225f), Vector3.up, "PlasticoPreto");
            }
            else
            {
                CaixaAbertaK3(vis, M, Vector3.zero, V(0.7f, 0.13f, 0.45f), cor, cor);
                Quad(vis, M, V(-0.3f, 0.1f, -0.18f), V(0.3f, 0.1f, -0.2f), V(0.28f, 0.11f, 0.18f), V(-0.25f, 0.1f, 0.2f), Vector3.up, Uma(r, CoresDasRoupas));
                Bloco(vis, M * Em(V(0f, 0.13f, 0.225f), -100f, 0f, 0f), V(0f, 0.065f, 0.225f), V(0.7f, 0.13f, 0.45f), cor);
            }
            Colide(col, M, V(0f, 0.13f, 0f), V(0.7f, 0.26f, 0.45f));
            return vis.Triangulos - t0;
        }

        /// <summary>As roupas largadas no chão: 'n' panos de cores sorteadas, numa roda de 1,5 m. Sem colisão. Teto: 8 por pano.</summary>
        public static int Roupas(MalhaDeObra vis, Matrix4x4 M, int n, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            for (int k = 0; k < n; k++)
            {
                var c = V(Entre(r, -1.5f, 1.5f), 0.012f + k * 0.002f, Entre(r, -1.5f, 1.5f));
                var Q = M * Em(c, Entre(r, 0f, 360f));
                float a = Entre(r, 0.25f, 0.5f), b = Entre(r, 0.3f, 0.6f);
                Quad(vis, Q, V(-a, 0f, -b), V(a, 0f, -b * 0.8f), V(a * 0.8f, 0f, b), V(-a * 0.9f, 0f, b * 0.9f), Vector3.up, Uma(r, CoresDasRoupas));
            }
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O urubu de asas abertas (a silhueta preta: o corpo, a cabeça, a cauda e as asas com as pontas abertas; 1,7 m de
        /// envergadura em x, a cabeça em -z), dos dois lados; pousado: as asas fechadas, de pé (0,7 m). Sem colisão. Teto: 24.
        /// </summary>
        public static int Urubu(MalhaDeObra vis, Matrix4x4 M, System.Random r = null, bool pousado = false)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            if (!pousado)
            {
                // o corpo (um losango chato), a cabeça e a cauda
                QuadD(vis, M, V(0f, 0f, -0.32f), V(0.12f, 0f, 0f), V(0f, 0f, 0.3f), V(-0.12f, 0f, 0f), Vector3.up, "Pneu");
                TriD(vis, M, V(-0.05f, 0f, -0.3f), V(0.05f, 0f, -0.3f), V(0f, 0.02f, -0.45f), Vector3.up, "PlacaVermelha");
                TriD(vis, M, V(-0.12f, 0f, 0.25f), V(0.12f, 0f, 0.25f), V(0f, 0f, 0.5f), Vector3.up, "Pneu");
                foreach (int s in new[] { -1, 1 })
                {
                    // a asa (um pouco para cima: o diedro do urubu) e as pontas abertas
                    var a = V(s * 0.1f, 0f, -0.12f); var b = V(s * 0.1f, 0f, 0.14f);
                    var c = V(s * 0.72f, 0.18f, 0.12f); var d = V(s * 0.72f, 0.18f, -0.14f);
                    QuadD(vis, M, a, b, c, d, Vector3.up, "Pneu");
                    TriD(vis, M, d, c, V(s * 0.86f, 0.2f, -0.02f), Vector3.up, "Pneu");
                }
            }
            else
            {
                // pousado: o corpo de pé (2 faces cruzadas), as asas fechadas e a cabeça vermelha
                QuadD(vis, M, V(-0.14f, 0.15f, 0f), V(0.14f, 0.15f, 0f), V(0.1f, 0.6f, 0f), V(-0.1f, 0.6f, 0f), Vector3.back, "Pneu");
                QuadD(vis, M, V(0f, 0.15f, -0.18f), V(0f, 0.15f, 0.22f), V(0f, 0.6f, 0.12f), V(0f, 0.6f, -0.12f), Vector3.right, "Pneu");
                TriD(vis, M, V(-0.05f, 0.6f, -0.05f), V(0.05f, 0.6f, -0.05f), V(0f, 0.72f, -0.12f), Vector3.back, "PlacaVermelha");
                TriD(vis, M, V(0f, 0.15f, 0.1f), V(0f, 0.15f, 0.3f), V(0f, 0.0f, 0.35f), Vector3.right, "Pneu");
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ as placas

        /// <summary>
        /// A placa do setor: a chapa branca de 2,2 × 0,9 m em 2 postes, a faixa verde em cima e "SECTOR n", de frente para -z.
        /// 1 caixa (os postes). Teto: 260 (o projeto pedia 150, mas só as 7 letras de "SECTOR n" custam 170 a 225 triângulos na
        /// fonte das construções; a chapa e os postes, 30).
        /// </summary>
        public static int PlacaDoSetor(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, int n, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var f = FrenteDaPlacaDoSetor;
            const float w = 2.2f, h = 0.9f;
            foreach (int s in new[] { -1, 1 })
                Bloco(vis, M, V(s * (w * 0.5f - 0.15f), (f.y + h * 0.5f) * 0.5f, 0.04f), V(0.08f, f.y + h * 0.5f, 0.08f), "Metal");
            Colide(col, M, V(0f, (f.y + h * 0.5f) * 0.5f, 0.04f), V(w - 0.2f, f.y + h * 0.5f, 0.1f));
            Quad(vis, M, V(-w * 0.5f, f.y - h * 0.5f, f.z), V(w * 0.5f, f.y - h * 0.5f, f.z), V(w * 0.5f, f.y + h * 0.5f, f.z), V(-w * 0.5f, f.y + h * 0.5f, f.z), Vector3.back, "PlacaBranca");
            Quad(vis, M, V(-w * 0.5f, f.y - h * 0.5f, f.z), V(w * 0.5f, f.y - h * 0.5f, f.z), V(w * 0.5f, f.y + h * 0.5f, f.z), V(-w * 0.5f, f.y + h * 0.5f, f.z), Vector3.forward, "Metal");
            Quad(vis, M, V(-w * 0.5f, f.y + h * 0.5f - 0.14f, f.z - 0.002f), V(w * 0.5f, f.y + h * 0.5f - 0.14f, f.z - 0.002f), V(w * 0.5f, f.y + h * 0.5f, f.z - 0.002f), V(-w * 0.5f, f.y + h * 0.5f, f.z - 0.002f), Vector3.back, "CarroVerde");
            // (só "SECTOR n": o nome do setor por baixo, também em letras, dobraria a conta)
            Letreiro(vis, M, "SECTOR " + Mathf.Clamp(n, 1, 9), V(0f, f.y - 0.25f, f.z - 0.002f), Vector3.right, Vector3.back, 0.34f, "CarroVerde");
            return vis.Triangulos - t0;
        }

        /// <summary>
        /// O "CLEAR" de spray vermelho (0,9 m de largura), de frente para -z, com um escorrido; vai por cima da placa do setor em
        /// <see cref="ClearNaPlaca"/> girado <see cref="GiroDoClearNaPlaca"/> em z. Sem colisão. Teto: 80.
        /// </summary>
        public static int Clear(MalhaDeObra vis, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float h = 0.9f / Letras.Largura("CLEAR", 1f);
            Letreiro(vis, M, "CLEAR", V(0f, -h * 0.5f, 0f), Vector3.right, Vector3.back, h, "PlacaVermelha");
            for (int k = 0; k < 1; k++)
            {
                float x = Entre(r, -0.4f, 0.4f), l = Entre(r, 0.08f, 0.2f);
                Quad(vis, M, V(x - 0.01f, -h * 0.5f - l, -0.001f), V(x + 0.01f, -h * 0.5f - l, -0.001f), V(x + 0.012f, -h * 0.5f + 0.02f, -0.001f), V(x - 0.012f, -h * 0.5f + 0.02f, -0.001f), Vector3.back, "PlacaVermelha");
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o catálogo

        /// <summary>
        /// Todas as peças do kit do forte montadas nas medidas do projeto (a 6.1), para a vitrine e para o teste dos tetos e das
        /// cores (uma cor que a Paleta não tem para tudo com a KeyNotFoundException com o nome dela). Puro (em qualquer thread).
        /// </summary>
        public static List<PecaDoKit> Catalogo(int semente = 11)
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

            // a cerca e a concertina: 110 m no morro (um pedaço da gota), com e sem o rombo
            var pts = LinhaDeTeste(110f, 0f);
            {
                var p = Nova("cerca", "cerca (110 m no morro)", 1400, "3,2 m, os pontos a cada 3 m");
                Cerca(p.Malha, p.Colisao, I, pts, R(1));
                var q = Nova("cerca", "cerca (110 m, rombo de 8 m)", 1400, "o vão de 51 a 59 m");
                Cerca(q.Malha, q.Colisao, I, pts, R(1), 51f, 59f);
                var c = Nova("cerca", "concertina (110 m, topo e chão)", 1600, "r 0,34 e 0,42");
                Concertina(c.Malha, I, pts, R(2));
                var c2 = Nova("cerca", "concertina (110 m, rombo de 8 m)", 1600, "o vão de 51 a 59 m");
                Concertina(c2.Malha, I, pts, R(2), true, 51f, 59f);
                foreach (float w in new[] { 6f, 10f })
                {
                    var ro = Nova("cerca", $"rombo ({w:0} m)", 600, $"o vão de {w:0} m");
                    Rombo(ro.Malha, I, w, R(3));
                }
            }
            // o portão e o posto
            {
                var p = Nova("portao", "portão caído (com a guarita e a placa)", 3000, "o vão 9 m, os pilares 4,2 m");
                PortaoCaido(p.Malha, p.Colisao, I, R(4));
                var c1 = Nova("portao", "cancela aberta", 200, "o braço 4,5 m");
                Cancela(c1.Malha, c1.Colisao, I, true, R(5));
                var c2 = Nova("portao", "cancela fechada", 200, "o braço a 1 m");
                Cancela(c2.Malha, c2.Colisao, I, false, R(5));
                var j = Nova("portao", "barreira jersey", 60, "3 × 0,6 × 0,81");
                BarreiraJersey(j.Malha, j.Colisao, I, R(6));
                var s = Nova("portao", "sacos de areia (12)", 12 * 40, "3 fiadas de 4");
                SacosDeAreia(s.Malha, s.Colisao, I, 12, R(7));
            }
            // o setor 1
            {
                var p = Nova("setor 1", "barraca médica", 400, "6 × 10, a cumeeira 3,2");
                BarracaMedica(p.Malha, p.Colisao, I, out _, R(8));
                var m = Nova("setor 1", "maca", 80, "2,0 × 0,6 a 0,5 m");
                Maca(m.Malha, m.Colisao, I, R(9));
                var sc = Nova("setor 1", "saco de corpo", 60, "1,9 × 0,6");
                SacoDeCorpo(sc.Malha, I, R(10));
                var f = Nova("setor 1", "faixa (EVACUATION CENTER)", 600, "8 m entre os postes de 4 m");
                Faixa(f.Malha, f.Colisao, I, "EVACUATION CENTER", R(11));
            }
            // o setor 2
            {
                var p = Nova("setor 2", "barracão (casco)", 2000, "30 × 9, a parede 3,2, a cumeeira 4,8");
                BarracaoCasco(p.Malha, p.Colisao, I, out _, R(12));
                var q = Nova("setor 2", "barracão (miolo)", 3000, "12 beliches, 12 armários");
                BarracaoMiolo(q.Malha, q.Colisao, I, R(13));
            }
            // o setor 3
            {
                var p = Nova("setor 3", "hangar", 2500, "40 × 30, o arco 12");
                Hangar(p.Malha, p.Colisao, I, out _, R(14));
                var a = Nova("setor 3", "avião partido", 4000, "a fuselagem 18 m, r 2,3; a asa 16 m");
                AviaoPartido(a.Malha, a.Colisao, I, out _, R(15));
            }
            // o setor 4
            {
                var h = Nova("setor 4", "helicóptero caído", 2500, "o corpo ~10 m, o rabo 5 m");
                Helicoptero(h.Malha, h.Colisao, I, R(16));
                var t = Nova("setor 4", "tanque queimado", 1200, "7,8 × 4,4 × 2,5");
                TanqueQueimado(t.Malha, t.Colisao, I, R(17));
                var g = Nova("setor 4", "galpão de manutenção", 800, "24 × 12, a cumeeira 5,5");
                GalpaoDeManutencao(g.Malha, g.Colisao, I, out _, R(18));
            }
            // o setor 5
            {
                var c = Nova("setor 5", "prédio do comando", 3000, "20 × 12 × 3,4, a sala 7,6 × 4,6");
                PredioDoComando(c.Malha, c.Colisao, I, out _, out _, out _, out _, R(19));
                var d = Nova("setor 5", "depósito", 600, "24 × 12, o arco 4,6");
                Deposito(d.Malha, d.Colisao, I, out _, R(20));
                var cx = Nova("setor 5", "caixa de munição", 60, "0,75 × 0,32 × 0,4");
                CaixaDeMunicao(cx.Malha, cx.Colisao, I, R(21));
                var ca = Nova("setor 5", "caixa de munição (arrombada)", 60, "a tampa ao lado");
                CaixaDeMunicao(ca.Malha, ca.Colisao, I, R(21), true);
                var pa = Nova("setor 5", "pallet", 40, "1,2 × 0,14 × 1,0");
                Pallet(pa.Malha, pa.Colisao, I, R(22));
                var pi = Nova("setor 5", "pilha de munição (8)", 40 + 8 * 60, "3 camadas");
                PilhaDeMunicao(pi.Malha, pi.Colisao, I, 8, R(23));
            }
            // a fila e o céu
            {
                for (int k = 0; k < CoresDosCarros.Length; k++)
                {
                    var p = Nova("fila", $"carro da fila ({(k % 2 == 0 ? "sedã" : "caminhonete")}, {CoresDosCarros[k]})", 500, k % 2 == 0 ? "4,6 × 1,8 × 1,45" : "5,2 × 1,8 × 1,75");
                    CarroDaFila(p.Malha, p.Colisao, I, R(24 + k), k % 2, CoresDosCarros[k]);
                }
                var m = Nova("fila", "mala", 40, "0,7 × 0,26 × 0,45");
                Mala(m.Malha, m.Colisao, I, R(30));
                var ma = Nova("fila", "mala aberta", 40, "a tampa para trás");
                Mala(ma.Malha, ma.Colisao, I, R(31), true);
                var ro = Nova("fila", "roupas (5)", 5 * 8, "na roda de 1,5 m");
                Roupas(ro.Malha, I, 5, R(32));
                var u = Nova("ceu", "urubu (voando)", 24, "1,7 m de envergadura");
                Urubu(u.Malha, I, R(33));
                var up = Nova("ceu", "urubu (pousado)", 24, "0,7 m de pé");
                Urubu(up.Malha, I, R(33), true);
            }
            // as placas
            for (int n = 1; n <= 5; n++)
            {
                var p = Nova("placas", $"placa do setor {n}", 260, "2,2 × 0,9 (o projeto: teto 150)");
                PlacaDoSetor(p.Malha, p.Colisao, I, n, R(40 + n));
            }
            {
                var c = Nova("placas", "CLEAR", 80, "0,9 m de largura");
                Clear(c.Malha, I, R(46));
            }
            return lista;
        }

        /// <summary>
        /// Uma linha de cerca de teste: 'comprimento' m em pontos a cada 3 m, um morro de ±2 m e uma curva leve (para o
        /// catálogo e o teste do rascunho). 'giro' (graus) vira a linha no plano.
        /// </summary>
        public static List<Vector3> LinhaDeTeste(float comprimento, float giro)
        {
            var pts = new List<Vector3>();
            int n = Mathf.Max(1, Mathf.RoundToInt(comprimento / PassoDaCerca));
            var G = GiroY(giro);
            for (int i = 0; i <= n; i++)
            {
                float x = i * (comprimento / n);
                var p = V(x, 2f * Mathf.Sin(x / 14f) + 0.04f * x, i > n / 2 ? (x - comprimento * 0.5f) * 0.12f : 0f);
                pts.Add(G.MultiplyPoint3x4(p));
            }
            return pts;
        }
    }

    /// <summary>
    /// As ferramentas do K3 (internas ao Mundo; a mesma ideia das do K2, com o nome próprio para os dois kits conviverem): os
    /// giros à mão (sem o Quaternion e o TRS, contas nativas da Unity: o kit roda fora dela), as caixas, as faces dos dois
    /// lados, as hastes, as fitas, os prismas e as letras.
    /// </summary>
    internal static class FerramentasDoK3
    {
        internal static System.Random Sorte(System.Random r) => r ?? new System.Random(7);

        internal static float Entre(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        internal static string Uma(System.Random r, string[] cores) => cores[r.Next(cores.Length)];

        internal static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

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

        /// <summary>Uma caixa girada (x, y, z em graus, a ordem da Unity) em volta do meio dela.</summary>
        internal static void BlocoG(MalhaDeObra vis, Matrix4x4 M, Vector3 meio, float gx, float gy, float gz, Vector3 tam, Cor cor) =>
            vis.Caixa(M * Em(meio, gx, gy, gz), tam, cor);

        internal static void Quad(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 fora, Cor cor) =>
            vis.Face(new[] { M.MultiplyPoint3x4(a), M.MultiplyPoint3x4(b), M.MultiplyPoint3x4(c), M.MultiplyPoint3x4(d) }, M.MultiplyVector(fora), cor);

        /// <summary>O mesmo quadrilátero dos dois lados (a lona, a tela, o pano).</summary>
        internal static void QuadD(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 fora, Cor cor)
        {
            Quad(vis, M, a, b, c, d, fora, cor);
            Quad(vis, M, a, b, c, d, -fora, cor);
        }

        internal static void TriD(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, Vector3 c, Vector3 fora, Cor cor)
        {
            var p = new[] { M.MultiplyPoint3x4(a), M.MultiplyPoint3x4(b), M.MultiplyPoint3x4(c) };
            var f = M.MultiplyVector(fora);
            vis.Face(p, f, cor);
            vis.Face(p, -f, cor);
        }

        /// <summary>Uma viga (caixa) de 'a' até 'b', com 'largura' × 'altura' de seção.</summary>
        internal static void Viga(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, float largura, float altura, Cor cor)
        {
            var d = b - a;
            float l = d.magnitude;
            if (l < 1e-4f) return;
            vis.Caixa(M * ComOEixo((a + b) * 0.5f, d), new Vector3(largura, l, altura), cor);
        }

        /// <summary>Um cilindro de 'a' até 'b' (com as tampas, se pedir).</summary>
        internal static void Cilindro(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, float raio, int lados, Cor cor, bool tampas = false)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-8f) return;
            vis.Cilindro(M * ComOEixo(a, d), raio, raio, d.magnitude, lados, cor, tampas);
        }

        /// <summary>Um tubo aberto de 'a' (raio r0) até 'b' (raio r1), por fora na cor 'fora' e por dentro na 'dentro' (null: só por fora).</summary>
        internal static void Tubo(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, float r0, float r1, int lados, Cor fora, Cor? dentro, float giroDosLados)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-8f) return;
            var E = M * ComOEixo(a, d);
            float h = d.magnitude;
            for (int i = 0; i < lados; i++)
            {
                float f0 = (i + giroDosLados) * Mathf.PI * 2f / lados, f1 = (i + 1 + giroDosLados) * Mathf.PI * 2f / lados, fm = (f0 + f1) * 0.5f;
                var p0 = V(Mathf.Cos(f0) * r0, 0f, Mathf.Sin(f0) * r0); var p1 = V(Mathf.Cos(f1) * r0, 0f, Mathf.Sin(f1) * r0);
                var p2 = V(Mathf.Cos(f1) * r1, h, Mathf.Sin(f1) * r1); var p3 = V(Mathf.Cos(f0) * r1, h, Mathf.Sin(f0) * r1);
                var n = V(Mathf.Cos(fm), 0f, Mathf.Sin(fm));
                Quad(vis, E, p0, p1, p2, p3, n, fora);
                if (dentro.HasValue) Quad(vis, E, p0, p1, p2, p3, -n, dentro.Value);
            }
        }

        /// <summary>Uma fita (um fio visto dos dois lados) de 'a' até 'b', com 'largura' na direção 'lado'.</summary>
        internal static void Fita(MalhaDeObra vis, Matrix4x4 M, Vector3 a, Vector3 b, Vector3 lado, float largura, Cor cor)
        {
            var h = lado.normalized * (largura * 0.5f);
            var fora = Vector3.Cross(b - a, lado);
            if (fora.sqrMagnitude < 1e-10f) return;
            QuadD(vis, M, a - h, b - h, b + h, a + h, fora, cor);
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

        /// <summary>Um prisma: o perfil convexo (z, y) estendido ao longo de x, de x0 a x1.</summary>
        internal static void PrismaXdeZY(MalhaDeObra vis, Matrix4x4 M, IList<Vector2> perfil, float x0, float x1, Cor cor)
        {
            var a = new Vector3[perfil.Count]; var b = new Vector3[perfil.Count];
            for (int i = 0; i < perfil.Count; i++)
            {
                a[i] = M.MultiplyPoint3x4(V(x0, perfil[i].y, perfil[i].x));
                b[i] = M.MultiplyPoint3x4(V(x1, perfil[i].y, perfil[i].x));
            }
            vis.Solido(a, b, cor);
        }

        /// <summary>Um prisma: o perfil convexo (z, y) estendido ao longo de x (o perfil é (x_perfil = z, y)). O mesmo do PrismaXdeZY com o perfil (z, y) dado como (x, y).</summary>
        internal static void PrismaX(MalhaDeObra vis, Matrix4x4 M, IList<Vector2> perfil, float x0, float x1, Cor cor) => PrismaXdeZY(vis, M, perfil, x0, x1, cor);

        /// <summary>Um prisma afinado: o perfil (z, y) em x0 e o 'ponta' em x1 (os dois convexos, com os mesmos pontos).</summary>
        internal static void PrismaXAfinado(MalhaDeObra vis, Matrix4x4 M, IList<Vector2> perfil, IList<Vector2> ponta, float x0, float x1, Cor cor)
        {
            var a = new Vector3[perfil.Count]; var b = new Vector3[perfil.Count];
            for (int i = 0; i < perfil.Count; i++)
            {
                a[i] = M.MultiplyPoint3x4(V(x0, perfil[i].y, perfil[i].x));
                b[i] = M.MultiplyPoint3x4(V(x1, ponta[i].y, ponta[i].x));
            }
            vis.Solido(a, b, cor);
        }

        /// <summary>Um prisma: o perfil convexo (x, y) estendido ao longo de z, de z0 a z1.</summary>
        internal static void PrismaZ(MalhaDeObra vis, Matrix4x4 M, IList<Vector2> perfil, float z0, float z1, Cor cor)
        {
            var a = new Vector3[perfil.Count]; var b = new Vector3[perfil.Count];
            for (int i = 0; i < perfil.Count; i++)
            {
                a[i] = M.MultiplyPoint3x4(V(perfil[i].x, perfil[i].y, z0));
                b[i] = M.MultiplyPoint3x4(V(perfil[i].x, perfil[i].y, z1));
            }
            vis.Solido(a, b, cor);
        }

        /// <summary>Um tronco ao longo de z: o perfil (x, y) 'a' em z0 e o 'b' em z1 (convexos, os mesmos pontos).</summary>
        internal static void Afinado(MalhaDeObra vis, Matrix4x4 M, IList<Vector2> a, IList<Vector2> b, float z0, float z1, Cor cor)
        {
            var pa = new Vector3[a.Count]; var pb = new Vector3[b.Count];
            for (int i = 0; i < a.Count; i++)
            {
                pa[i] = M.MultiplyPoint3x4(V(a[i].x, a[i].y, z0));
                pb[i] = M.MultiplyPoint3x4(V(b[i].x, b[i].y, z1));
            }
            vis.Solido(pa, pb, cor);
        }

        /// <summary>Um tronco em pé: o perfil (x, z) 'baixo' em y0 e o 'cima' em y1.</summary>
        internal static void PrismaYAfinado(MalhaDeObra vis, Matrix4x4 M, IList<Vector2> baixo, IList<Vector2> cima, float y0, float y1, Cor cor)
        {
            var pa = new Vector3[baixo.Count]; var pb = new Vector3[cima.Count];
            for (int i = 0; i < baixo.Count; i++)
            {
                pa[i] = M.MultiplyPoint3x4(V(baixo[i].x, y0, baixo[i].y));
                pb[i] = M.MultiplyPoint3x4(V(cima[i].x, y1, cima[i].y));
            }
            vis.Solido(pa, pb, cor);
        }

        /// <summary>O octógono (x, y) de meia largura 'hx' e meia altura 'hy' (os cantos cortados).</summary>
        internal static Vector2[] Octogono(float hx, float hy)
        {
            float cx = hx * 0.45f, cy = hy * 0.45f;
            return new[] { new Vector2(-cx, -hy), new Vector2(cx, -hy), new Vector2(hx, -cy), new Vector2(hx, cy),
                           new Vector2(cx, hy), new Vector2(-cx, hy), new Vector2(-hx, cy), new Vector2(-hx, -cy) };
        }

        internal static Vector2[] Escala(Vector2[] p, float sx, float sy, Vector3 desvio)
        {
            var q = new Vector2[p.Length];
            for (int i = 0; i < p.Length; i++) q[i] = new Vector2(p[i].x * sx + desvio.x, p[i].y * sy + desvio.y);
            return q;
        }

        /// <summary>As letras (a fonte das construções, <see cref="Letras"/>) no quadro de M: o pé do texto em 'meio'.</summary>
        internal static void Letreiro(MalhaDeObra vis, Matrix4x4 M, string texto, Vector3 meio, Vector3 direita, Vector3 fora, float h, Cor cor)
        {
            var dir = M.MultiplyVector(direita).normalized;
            var fo = M.MultiplyVector(fora).normalized;
            var cima = Vector3.Cross(fo, dir).normalized;   // (a cara para 'fora', a leitura para 'direita': o 'cima' sai do giro)
            if (Vector3.Dot(cima, M.MultiplyVector(Vector3.up)) < 0f) cima = -cima;
            RuasDaCidade.Letreiro(vis, SemAcento(texto), M.MultiplyPoint3x4(meio), dir, cima, fo, h, cor, 0.01f);
        }

        /// <summary>O texto sem os acentos (a fonte das construções não os tem) e com o travessão virando hífen.</summary>
        internal static string SemAcento(string s)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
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
                    case '–': case '—': b.Append('-'); break;
                    default: b.Append(c); break;
                }
            }
            return b.ToString();
        }
    }
}
