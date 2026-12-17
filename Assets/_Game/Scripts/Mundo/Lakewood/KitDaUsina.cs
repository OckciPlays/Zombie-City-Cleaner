using System.Collections.Generic;
using UnityEngine;
using static ZombieCityCleaner.Mundo.FerramentasDoK3;

namespace ZombieCityCleaner.Mundo
{
    // (12/12/2026, a Parte C, lote 3, onda 2: o módulo K3b) O kit da casa de força da usina por dentro: os 4 geradores do salão
    // das turbinas, as passarelas de grade a +10 m, o mezanino com a escada de aço de 2 lances, a sala de controle (apagada ou
    // tomada), a oficina com o gerador da masmorra, o corredor de inspeção com o vestiário, o depósito e o alçapão "RESTRICTED
    // AREA", o entulho e a porta de enrolar da parede leste (fechada ou meio aberta). No estilo do kit do forte (as mesmas
    // FerramentasDoK3): funções puras, que só mexem na malha e nas listas que recebem, rodam fora da Unity (no Fazer do
    // montador, numa Task) e devolvem os triângulos que puseram. A luz, o som e o barulho do gerador são do F13 (o
    // GeradorDaUsina); aqui só as malhas, as caixas e os pontos.

    /// <summary>
    /// O kit da casa de força por dentro (o projeto do lote 3, seção 12.3). A assinatura do <see cref="KitDoForte"/>:
    /// <c>X(vis, col, M, ..., r)</c>. Duas espécies de função:
    /// <list type="bullet">
    /// <item>as do <b>quadro do salão</b> (<see cref="Passarelas"/>, <see cref="Mezanino"/>, <see cref="SalaDeControle"/>,
    /// <see cref="Oficina"/>, <see cref="Corredor"/>): desenham no lugar certo da casa de força, com x = u, y = a altura acima do
    /// piso do salão (o pé, <c>UsinaDeLakewood.AlturaDoPe</c>) e z = -v (o mesmo do <c>UsinaDeLakewood.L</c>, com o y a partir
    /// do pé; ver <see cref="S"/>). A peça do F13 vai com o <c>Centro = usina.NoMundo(UsinaDeLakewood.L(uc, pe, vc))</c> e o
    /// <c>Giro = usina.Giro</c>, e o Fazer passa <c>M = </c><see cref="DoSalaoParaAPeca"/><c>(uc, vc)</c>;</item>
    /// <item>as de <b>quadro próprio</b> (<see cref="Gerador"/>, <see cref="Entulho"/>, <see cref="PortaDeEnrolar"/>,
    /// <see cref="EscadaDeAco"/>): o chão em y = 0, a frente em -z, como no kit do forte; o M as põe no salão (ex.:
    /// <c>DoSalaoParaAPeca(uc, vc) * Em(S(613, 0, 57))</c>).</item>
    /// </list>
    /// As saídas <see cref="AberturaDoKit"/> e os "out caixas" ficam no quadro de antes do M (o do salão ou o próprio), como as
    /// do kit do forte; <see cref="Levar"/> as passa pelo M. As <see cref="CaixasDoCorredor"/> já saem pelo M (prontas para a
    /// PecaDoLugar.Caixas). Os pontos (as vagas, os corpos, o entulho, o gerador) ficam no quadro do salão.
    /// </summary>
    public static class KitDaUsina
    {
        // ------------------------------------------------------------------ o salão (as medidas que os outros módulos leem)

        /// <summary>A espessura das paredes da casa de força refeita (o F13, seção 12.1) e a altura do salão (do piso ao forro).</summary>
        public const float ParedeDaCasa = 0.6f, AlturaDoSalao = 23.5f;
        /// <summary>O salão por dentro (u, v): a casa de força menos as paredes.</summary>
        public static Rect DentroDoSalao
        {
            get
            {
                var c = UsinaDeLakewood.CasaDeForca;
                return Rect.MinMaxRect(c.xMin + ParedeDaCasa, c.yMin + ParedeDaCasa, c.xMax - ParedeDaCasa, c.yMax - ParedeDaCasa);
            }
        }

        /// <summary>Um ponto no quadro do salão: (u, a altura acima do piso, v) → (u, y, -v).</summary>
        public static Vector3 S(float u, float y, float v) => new Vector3(u, y, -v);

        /// <summary>O M de uma peça do salão com o pé em (uc, vc) (a peça no <c>usina.NoMundo(L(uc, pe, vc))</c>, com o giro da usina).</summary>
        public static Matrix4x4 DoSalaoParaAPeca(float uc, float vc) => Matrix4x4.Translate(new Vector3(-uc, 0f, vc));

        /// <summary>Uma abertura do kit levada pelo M (o meio pelo ponto, o giro somado ao do M).</summary>
        public static AberturaDoKit Levar(AberturaDoKit a, Matrix4x4 M) =>
            new AberturaDoKit(M.MultiplyPoint3x4(a.Meio), a.Tamanho, Mathf.Repeat(a.Giro + GiroDe(M) + 180f, 360f) - 180f);

        /// <summary>Os 4 geradores: o u de cada um, o v (os mesmos 4 das bocas dos tubos de sucção), o raio do estator e a altura.</summary>
        public static readonly float[] UDosGeradores = { 613f, 648f, 683f, 718f };
        public const float VDosGeradores = 57f, RaioDoGerador = 4.5f, AlturaDoGerador = 6f;
        /// <summary>O raio da sapata do gerador (a pegada no chão: as vagas ficam fora dela).</summary>
        public const float PegadaDoGerador = 5f;

        /// <summary>As passarelas de grade: a altura do piso, o v das duas compridas (encostadas nas paredes) e o u da travessa.</summary>
        public const float AlturaDasPassarelas = 10f, LarguraDasPassarelas = 1.2f, UDaTravessa = 665.5f;
        public static float[] VDasPassarelas
        {
            get { var d = DentroDoSalao; return new[] { d.yMin + LarguraDasPassarelas * 0.5f, d.yMax - LarguraDasPassarelas * 0.5f }; }
        }

        /// <summary>O mezanino: o piso (m acima do salão), de onde ele começa em u (vai até a parede leste) e a borda em v (vai até a parede de montante).</summary>
        public const float PisoDoMezanino = 5f, MezaninoDeU = 640f, MezaninoAteV = 34f;
        /// <summary>
        /// A escada do mezanino (<see cref="EscadaEmU"/>, 2 lances de ida e volta em u 727,9–732,1, na frente da borda do
        /// mezanino, de v 34 a 38,35): o meio dela em u, a largura de cada lance e o vão entre os dois.
        /// </summary>
        public const float EscadaDoMezaninoU = 730f, LarguraDaEscadaDoMezanino = 2f, VaoDaEscadaDoMezanino = 0.2f;
        /// <summary>O u do meio do lance que sobe (o pé, junto da borda do mezanino) e o do que chega (no vão do guarda-corpo).</summary>
        public static float SobeDaEscadaDoMezaninoU => EscadaDoMezaninoU - (LarguraDaEscadaDoMezanino + VaoDaEscadaDoMezanino) * 0.5f;
        public static float ChegaDaEscadaDoMezaninoU => EscadaDoMezaninoU + (LarguraDaEscadaDoMezanino + VaoDaEscadaDoMezanino) * 0.5f;
        /// <summary>Onde se pega a escada do mezanino (no chão, embaixo da borda, na frente do 1º degrau) e o v da ponta dela no salão.</summary>
        public static Vector3 PeDaEscadaDoMezanino => S(SobeDaEscadaDoMezaninoU, 0f, MezaninoAteV - 0.5f);
        public static float FimDaEscadaDoMezaninoV => MezaninoAteV + FundoDaEscadaEmU(PisoDoMezanino);

        /// <summary>A sala de controle no mezanino: de u a u, a frente de vidro em v (o fundo é a parede de montante) e a altura; a porta na frente.</summary>
        public const float SalaDeU = 700f, SalaAteU = 724f, SalaAteV = 32.4f, AlturaDaSala = 3.2f, PortaDaSalaU = 721.1f, LarguraDaPortaDaSala = 1.2f;
        /// <summary>A oficina embaixo do mezanino (de u a u; de v da parede de montante até a borda do mezanino).</summary>
        public const float OficinaDeU = 700f, OficinaAteU = 725f;
        /// <summary>O gerador da masmorra (o pé dele, no quadro do salão) e a luz dele (o meio da luz pontual de 20 m do F13).</summary>
        public static Vector3 GeradorDaMasmorra => S(712f, 0f, 30.5f);
        public static Vector3 LuzDoGeradorDaMasmorra => S(712f, 2.4f, 30.5f);
        /// <summary>Os 2 pontos do barulho do gerador (a oficina e o meio do salão: a completude M1).</summary>
        public static Vector3[] BarulhoDoGerador => new[] { S(712f, 1f, 30.5f), S(UDaTravessa, 1f, 52f) };

        /// <summary>O bloco do corredor de inspeção: de u a u, o corredor até o v da parede dele, o bloco até o v da frente, a altura, a divisa do vestiário (u).</summary>
        public const float CorredorDeU = 600f, CorredorAteU = 640f, CorredorAteV = 28f, BlocoDoCorredorAteV = 34f, AlturaDoCorredor = 3.6f, DivisaDoVestiario = 616f;
        /// <summary>O alçapão "RESTRICTED AREA" no chão, no fim do corredor (o meio, no quadro do salão) e o lado dele.</summary>
        public static Vector3 AlcapaoDasGalerias => S(602f, 0f, 26.3f);
        public const float LadoDoAlcapao = 1.5f;

        /// <summary>A unidade do saque da usina (os caixotes, os baús e os corpos), a mesma do <c>MoveisDaObra.Usina</c>.</summary>
        public const int UnidadeDaUsina = 1012;

        /// <summary>
        /// A porta de enrolar da parede leste: a largura, a altura do vão, quanto fica aberta (meio aberta) e o v do meio dela.
        /// (16/12/2026, o conserto do Play, D1 da usina) o meio foi de v 42 para v 52: em v 42 a metade de montante do vão (v 38–42,6)
        /// ficava dentro do pé da barragem (a face de jusante a pe+1 em v 42), e ninguém entrava nem saía a pé; em v 48 a face já
        /// está 6,5 m abaixo do pé da casa.
        /// </summary>
        public const float LarguraDaPortaDeEnrolar = 8f, AlturaDaPortaDeEnrolar = 8f, AbertaDaPortaDeEnrolar = 2f, VDaPortaDeEnrolar = 52f;
        /// <summary>O M da porta de enrolar no quadro do salão (o meio do pé do vão na face de fora da parede leste, a frente para fora).</summary>
        public static Matrix4x4 PortaDeEnrolarNoSalao => Em(S(UsinaDeLakewood.CasaDeForca.xMax, 0f, VDaPortaDeEnrolar), -90f);

        // ------------------------------------------------------------------ os pontos (no quadro do salão; uma sugestão para o F13)

        /// <summary>As 10 vagas do chão do salão (0–9), entre os geradores, fora das pegadas deles e longe do entulho.</summary>
        public static Vector3[] PontosDoSalao => new[]
        {
            S(630.5f, 0f, 44f), S(630.5f, 0f, 70f), S(665.5f, 0f, 44f), S(665.5f, 0f, 70f), S(700.5f, 0f, 44f),
            S(700.5f, 0f, 70f), S(604f, 0f, 66f), S(724f, 0f, 66f), S(648f, 0f, 72f), S(683f, 0f, 44f),
        };
        /// <summary>As 3 vagas da oficina (10–12).</summary>
        public static Vector3[] PontosDaOficina => new[] { S(705.5f, 0f, 30f), S(718.5f, 0f, 29.5f), S(729.5f, 0f, 30f) };
        /// <summary>As 3 vagas do corredor e do vestiário (13–15).</summary>
        public static Vector3[] PontosDoCorredor => new[] { S(611f, 0f, 26.3f), S(633f, 0f, 26.3f), S(622.5f, 0f, 30.2f) };
        /// <summary>As 2 vagas da sala de controle (16–17), no piso do mezanino.</summary>
        public static Vector3[] PontosDaSala => new[] { S(706f, PisoDoMezanino, 28.2f), S(716.5f, PisoDoMezanino, 28.2f) };
        /// <summary>Os 3 corpos dos funcionários (2 no corredor, 1 na sala), para o saque 1012.</summary>
        public static Vector3[] PontosDosCorpos => new[] { S(617.5f, 0f, 25.4f), S(637.5f, 0f, 27.2f), S(711.5f, PisoDoMezanino, 26.6f) };
        /// <summary>Onde vão os montes de <see cref="Entulho"/> no salão: (u, v, giro).</summary>
        public static readonly (float u, float v, float giro)[] EntulhoNoSalao = { (640f, 52f, 20f), (691f, 67f, -35f), (609f, 41f, 70f), (676f, 36f, 10f) };

        // os caixotes do vestiário e os baús do depósito: (u, v, giro no salão, forma: 0 baú, 1 caixote)
        static readonly (float u, float v, float giro, byte forma)[] _caixasDoCorredor =
        {
            (619.2f, 32.6f, 4f, 1), (621.6f, 32.7f, -6f, 1), (625.0f, 32.6f, 9f, 1), (627.3f, 32.75f, -3f, 1),
            (633.5f, 30.4f, 28f, 1), (637.0f, 32.6f, -12f, 1),
            (611.6f, 33.1f, 180f, 0), (614.1f, 33.05f, 176f, 0),
        };

        /// <summary>
        /// As 8 caixas que abrem do corredor (6 caixotes no vestiário e 2 baús no depósito, unidade 1012), JÁ PELO M (o pé e o
        /// giro no quadro de saída: prontas para a <c>PecaDoLugar.Caixas</c>). Os modelos estão na malha do <see cref="Corredor"/>.
        /// </summary>
        public static List<PontoDeCaixa> CaixasDoCorredor(Matrix4x4 M)
        {
            var lista = new List<PontoDeCaixa>();
            foreach (var (u, v, giro, forma) in _caixasDoCorredor)
            {
                var C = M * Em(S(u, 0f, v), giro);
                lista.Add(new PontoDeCaixa { Lugar = C.MultiplyPoint3x4(Vector3.zero), Giro = Mathf.Repeat(GiroDe(C) + 180f, 360f) - 180f, Forma = forma, Unidade = UnidadeDaUsina });
            }
            return lista;
        }

        // ------------------------------------------------------------------ a escada de aço

        /// <summary>O comprimento (em z) da <see cref="EscadaDeAco"/> que vence 'altura' m em 'lances' lances (os patamares no meio).</summary>
        public static float ComprimentoDaEscadaDeAco(float altura, int lances)
        {
            int n = KitDaCidadeDoCla.DegrausPara(altura), p = PatamaresDeAco(n, lances);
            return (n - p) * KitDaCidadeDoCla.PisoDaEscada + p * KitDaCidadeDoCla.PatamarDaEscada;
        }

        static int PorLance(int n, int lances) => Mathf.Max(1, Mathf.CeilToInt(n / (float)Mathf.Max(1, lances)));

        static int PatamaresDeAco(int n, int lances) => (n - 1) / PorLance(n, lances);

        /// <summary>
        /// A escada de aço da usina: sobe 'altura' m para +z a partir de z = 0 (o pé no chão), com 'largura' m em x, em 'lances'
        /// lances retos com um patamar de 1,2 m entre eles. Os degraus de grade (subida ≤ 0,25 m, piso 0,35 m, o mesmo da escada
        /// do kit da cidade) com o friso amarelo, os espelhos, as chapas dos lados até o chão (fechada: é maciça), as longarinas e
        /// o corrimão amarelo nos dois lados. Colisão: uma caixa por degrau (e pelo patamar), do chão até o piso dele.
        /// 'caixas': as mesmas, no quadro da escada. Teto: ~28 por degrau.
        /// </summary>
        public static int EscadaDeAco(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float altura, float largura, int lances,
                                      out List<(Vector3 meio, Vector3 tam, float giro)> caixas, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            caixas = new List<(Vector3 meio, Vector3 tam, float giro)>();
            int n = KitDaCidadeDoCla.DegrausPara(altura), porLance = PorLance(n, lances);
            float sobe = altura / n, hx = largura * 0.5f, z = 0f;
            var bordas = new List<Vector3> { V(0f, 0f, 0f) };
            var inicios = new List<int> { 0 };
            for (int k = 1; k <= n; k++)
            {
                float y = k * sobe;
                bool patamar = k < n && k % porLance == 0;
                float piso = patamar ? KitDaCidadeDoCla.PatamarDaEscada : KitDaCidadeDoCla.PisoDaEscada;
                Bloco(vis, M, V(0f, y - 0.025f, z + piso * 0.5f), V(largura - 0.06f, 0.05f, piso - 0.01f), "Grade");
                Quad(vis, M, V(-hx + 0.03f, y + 0.002f, z + 0.01f), V(hx - 0.03f, y + 0.002f, z + 0.01f), V(hx - 0.03f, y + 0.002f, z + 0.07f), V(-hx + 0.03f, y + 0.002f, z + 0.07f), Vector3.up, "PlacaAmarela");
                Quad(vis, M, V(-hx + 0.03f, y - sobe, z), V(hx - 0.03f, y - sobe, z), V(hx - 0.03f, y - 0.05f, z), V(-hx + 0.03f, y - 0.05f, z), Vector3.back, "Metal");
                var meio = V(0f, y * 0.5f, z + piso * 0.5f);
                var tam = V(largura, y, piso);
                caixas.Add((meio, tam, 0f));
                Colide(col, M, meio, tam);
                z += piso;
                bordas.Add(V(0f, y, z));
                if (patamar) inicios.Add(k);
            }
            inicios.Add(n);
            // por lance: as chapas dos lados até o chão, as longarinas e o corrimão
            for (int l = 0; l + 1 < inicios.Count; l++)
            {
                var a = bordas[inicios[l]];
                var aPiso = a;
                var b = bordas[inicios[l + 1]];
                bool comPatamar = inicios[l + 1] < n;
                float zFim = comPatamar ? b.z - KitDaCidadeDoCla.PatamarDaEscada : b.z;   // (o lance acaba onde o patamar começa)
                foreach (int s in new[] { -1, 1 })
                {
                    float x = s * hx;
                    var fora = V(s, 0f, 0f);
                    Quad(vis, M, V(x, 0f, aPiso.z), V(x, 0f, zFim), V(x, b.y, zFim), V(x, aPiso.y, aPiso.z), fora, "Metal");
                    if (comPatamar) Quad(vis, M, V(x, 0f, zFim), V(x, 0f, b.z), V(x, b.y, b.z), V(x, b.y, zFim), fora, "Metal");
                    Viga(vis, M, V(x, aPiso.y - 0.1f, aPiso.z), V(x, b.y - 0.1f, zFim), 0.08f, 0.22f, "FerrugemEscura");
                    Viga(vis, M, V(x, aPiso.y + 1.0f, aPiso.z + 0.1f), V(x, b.y + 1.0f, zFim - 0.05f), 0.05f, 0.05f, "PlacaAmarela");
                    Viga(vis, M, V(x, aPiso.y, aPiso.z + 0.1f), V(x, aPiso.y + 1.0f, aPiso.z + 0.1f), 0.05f, 0.05f, "PlacaAmarela");
                    Viga(vis, M, V(x, b.y, zFim - 0.05f), V(x, b.y + 1.0f, zFim - 0.05f), 0.05f, 0.05f, "PlacaAmarela");
                }
            }
            return vis.Triangulos - t0;
        }

        /// <summary>O fundo (em -z, a partir da chegada) da <see cref="EscadaEmU"/> que vence 'altura' m: os degraus de um lance e o patamar.</summary>
        public static float FundoDaEscadaEmU(float altura)
        {
            int n = DegrausDaEscadaEmU(altura);
            return (n / 2 - 1) * KitDaCidadeDoCla.PisoDaEscada + KitDaCidadeDoCla.PatamarDaEscada;
        }

        // (par: os 2 lances com o mesmo número de degraus, para a chegada cair na mesma linha do pé)
        static int DegrausDaEscadaEmU(float altura)
        {
            int n = Mathf.Max(4, KitDaCidadeDoCla.DegrausPara(altura));
            return n % 2 == 0 ? n : n + 1;
        }

        /// <summary>
        /// A escada de aço de ida e volta (2 lances lado a lado e o patamar no fundo): a chegada em z = 0, na borda do piso de
        /// cima ('altura' m), e a escada toda em -z (o fundo, <see cref="FundoDaEscadaEmU"/>). O lance que sobe fica em
        /// x = -(largura + vão)/2: o pé em z = 0 (entra-se vindo de +z, embaixo da borda) e sobe para -z até o patamar (a meia
        /// altura, com a largura dos 2 lances); o lance que chega fica em x = +(largura + vão)/2 e volta para +z, e o último
        /// degrau acaba em z = 0, a uma subida do piso de cima (a borda é o último degrau). Os degraus de grade (subida ≤ 0,25 m,
        /// piso 0,35 m) com o friso amarelo, os espelhos, as chapas dos lados até o chão, o corrimão amarelo por fora dos 2 lances
        /// e no meio, o guarda-corpo do patamar. Colisão: uma caixa por degrau e pelo patamar, do chão até o piso dele (maciço), e
        /// o guarda-corpo do patamar (3 caixas). 'caixas': as mesmas, no quadro da escada (os degraus primeiro, na ordem de quem
        /// sobe). Teto: ~28 por degrau + 100.
        /// </summary>
        public static int EscadaEmU(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float altura, float largura, float vao,
                                    out List<(Vector3 meio, Vector3 tam, float giro)> caixas, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var lista = new List<(Vector3 meio, Vector3 tam, float giro)>();
            int n = DegrausDaEscadaEmU(altura), metade = n / 2;
            float s = altura / n, t = KitDaCidadeDoCla.PisoDaEscada, P = KitDaCidadeDoCla.PatamarDaEscada;
            float a = (largura + vao) * 0.5f, hl = largura * 0.5f, zPat = -(metade - 1) * t, yPat = metade * s;
            float xFora = a + hl;

            void Degrau(float xc, float w, float y, float z0, float z1, bool friso)
            {
                float zm = (z0 + z1) * 0.5f, fundo = Mathf.Abs(z1 - z0);
                Bloco(vis, M, V(xc, y - 0.025f, zm), V(w - 0.06f, 0.05f, fundo - 0.01f), "Grade");
                var lado = z1 < z0 ? -1f : 1f;   // (para onde o lance anda)
                if (friso)
                {
                    float za = z0 + lado * 0.01f, zb = z0 + lado * 0.07f;
                    Quad(vis, M, V(xc - w * 0.5f + 0.03f, y + 0.002f, za), V(xc + w * 0.5f - 0.03f, y + 0.002f, za), V(xc + w * 0.5f - 0.03f, y + 0.002f, zb), V(xc - w * 0.5f + 0.03f, y + 0.002f, zb), Vector3.up, "PlacaAmarela");
                    Quad(vis, M, V(xc - w * 0.5f + 0.03f, y - s, z0), V(xc + w * 0.5f - 0.03f, y - s, z0), V(xc + w * 0.5f - 0.03f, y - 0.05f, z0), V(xc - w * 0.5f + 0.03f, y - 0.05f, z0), V(0f, 0f, -lado), "Metal");
                }
                var meio = V(xc, y * 0.5f, zm);
                var tam = V(w, y, fundo);
                lista.Add((meio, tam, 0f));
            }

            // o lance que sobe (x = -a), do pé em z = 0 até o patamar
            for (int k = 1; k < metade; k++) Degrau(-a, largura, k * s, -(k - 1) * t, -k * t, true);
            // o patamar (a largura dos 2 lances)
            Degrau(0f, 2f * xFora, yPat, zPat, zPat - P, false);
            Quad(vis, M, V(-xFora + 0.03f, yPat - s, zPat), V(-vao * 0.5f, yPat - s, zPat), V(-vao * 0.5f, yPat - 0.05f, zPat), V(-xFora + 0.03f, yPat - 0.05f, zPat), Vector3.forward, "Metal");
            // o lance que chega (x = +a), do patamar de volta até z = 0
            for (int j = 1; j < n - metade; j++) Degrau(a, largura, (metade + j) * s, zPat + (j - 1) * t, zPat + j * t, true);

            // as chapas dos lados até o chão: por fora dos 2 lances, no fundo do patamar e por dentro do lance que chega
            float ySobe = (metade - 1) * s, yChega = (n - 1) * s;
            Quad(vis, M, V(-xFora, 0f, 0f), V(-xFora, 0f, zPat), V(-xFora, yPat, zPat), V(-xFora, s, 0f), Vector3.left, "Metal");
            Quad(vis, M, V(-xFora, 0f, zPat), V(-xFora, 0f, zPat - P), V(-xFora, yPat, zPat - P), V(-xFora, yPat, zPat), Vector3.left, "Metal");
            Quad(vis, M, V(xFora, 0f, zPat - P), V(xFora, 0f, zPat), V(xFora, yPat, zPat), V(xFora, yPat, zPat - P), Vector3.right, "Metal");
            Quad(vis, M, V(xFora, 0f, zPat), V(xFora, 0f, 0f), V(xFora, yChega, 0f), V(xFora, yPat, zPat), Vector3.right, "Metal");
            Quad(vis, M, V(-xFora, 0f, zPat - P), V(xFora, 0f, zPat - P), V(xFora, yPat, zPat - P), V(-xFora, yPat, zPat - P), Vector3.back, "Metal");
            Quad(vis, M, V(vao * 0.5f, 0f, 0f), V(vao * 0.5f, 0f, zPat), V(vao * 0.5f, yPat, zPat), V(vao * 0.5f, yChega, 0f), Vector3.left, "Metal");
            Quad(vis, M, V(xFora, 0f, 0f), V(vao * 0.5f, 0f, 0f), V(vao * 0.5f, yChega, 0f), V(xFora, yChega, 0f), Vector3.forward, "Metal");

            // o corrimão: por fora do lance que sobe, o guarda-corpo do patamar (fundo e pontas), por fora do lance que chega e no meio
            const float h = 1.0f;
            var pa = new[] { V(-xFora, s + h, -0.1f), V(-xFora, yPat + h, zPat), V(-xFora, yPat + h, zPat - P + 0.05f), V(xFora, yPat + h, zPat - P + 0.05f), V(xFora, yPat + h, zPat), V(xFora, yChega + h, -0.1f) };
            for (int i = 0; i + 1 < pa.Length; i++) Viga(vis, M, pa[i], pa[i + 1], 0.05f, 0.05f, "PlacaAmarela");
            foreach (var q in pa) Viga(vis, M, q - V(0f, h, 0f), q, 0.05f, 0.05f, "Metal");
            Viga(vis, M, V(0f, yPat + h, zPat), V(0f, yChega + h, -0.1f), 0.05f, 0.05f, "PlacaAmarela");
            Viga(vis, M, V(0f, yPat, zPat), V(0f, yPat + h, zPat), 0.05f, 0.05f, "Metal");
            Viga(vis, M, V(0f, yChega, -0.1f), V(0f, yChega + h, -0.1f), 0.05f, 0.05f, "Metal");
            lista.Add((V(0f, yPat + 0.55f, zPat - P + 0.05f), V(2f * xFora, 1.1f, 0.08f), 0f));
            lista.Add((V(-xFora + 0.04f, yPat + 0.55f, zPat - P * 0.5f), V(0.08f, 1.1f, P), 0f));
            lista.Add((V(xFora - 0.04f, yPat + 0.55f, zPat - P * 0.5f), V(0.08f, 1.1f, P), 0f));

            foreach (var (meio, tam, giro) in lista) Colide(col, M, meio, tam, giro);
            caixas = lista;
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o gerador

        /// <summary>
        /// Um gerador do salão (o meio na origem, o chão em y = 0): a sapata de concreto de 16 lados (r 5), o estator de 16 lados
        /// (r 4,5) com as nervuras, a tampa, os braços do mancal e a excitatriz no alto (6 m), as portinholas, a placa, os
        /// parafusos da tampa, os tubos de refrigeração e o guarda-corpo da tampa. Colisão: a sapata e o corpo em octógono (2
        /// caixas giradas), a excitatriz. Teto: 3.000.
        /// </summary>
        public static int Gerador(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            const int lados = 16;
            float R = RaioDoGerador;
            const float sapata = 0.6f, corpo = 4.6f, tampa = 4.9f;
            vis.Cilindro(M * GiroY(360f / lados * 0.5f), PegadaDoGerador, PegadaDoGerador, sapata, lados, "Concreto", true);
            vis.Cilindro(M * Em(V(0f, sapata, 0f)), R, R, corpo - sapata, lados, "ParedeAzulEscura", false);
            vis.Cilindro(M * Em(V(0f, corpo, 0f)), R + 0.12f, R + 0.12f, tampa - corpo, lados, "Metal", true);
            vis.Cilindro(M * Em(V(0f, tampa, 0f)), 1.6f, 1.4f, AlturaDoGerador - tampa, 12, "Laranja", true);
            // as nervuras do estator e os parafusos da tampa
            for (int i = 0; i < lados; i++)
            {
                float a = (i + 0.5f) * 360f / lados;
                var G = M * Em(Vector3.zero, a);
                Bloco(vis, G, V(0f, (sapata + corpo) * 0.5f, R + 0.06f), V(0.16f, corpo - sapata - 0.1f, 0.14f), i % 5 == 2 ? "Ferrugem" : "Metal");
                if (i % 2 == 0) Bloco(vis, G, V(0f, tampa + 0.04f, R - 0.1f), V(0.12f, 0.08f, 0.12f), "FerrugemEscura");
            }
            // os 6 braços do mancal, da excitatriz à borda da tampa
            for (int i = 0; i < 6; i++)
            {
                var G = M * Em(Vector3.zero, i * 60f + 15f);
                Viga(vis, G, V(0f, tampa + 0.15f, 1.5f), V(0f, tampa + 0.05f, R - 0.2f), 0.3f, 0.25f, "Metal");
            }
            // as portinholas, a placa e o escorrido de ferrugem (na frente, -z)
            foreach (float a in new[] { 160f, 200f })
            {
                var G = M * Em(Vector3.zero, a);
                Quad(vis, G, V(-0.5f, 1.2f, R + 0.014f), V(0.5f, 1.2f, R + 0.014f), V(0.5f, 2.6f, R + 0.014f), V(-0.5f, 2.6f, R + 0.014f), Vector3.forward, "Metal");
                Bloco(vis, G, V(0.38f, 1.9f, R + 0.05f), V(0.06f, 0.2f, 0.06f), "Pneu");
            }
            {
                var G = M * Em(Vector3.zero, 180f);
                Quad(vis, G, V(-0.35f, 3.2f, R + 0.016f), V(0.35f, 3.2f, R + 0.016f), V(0.35f, 3.6f, R + 0.016f), V(-0.35f, 3.6f, R + 0.016f), Vector3.forward, "PlacaBranca");
                for (int i = 0; i < 5; i++)
                {
                    var Gi = M * Em(Vector3.zero, 180f + Entre(r, -70f, 70f));
                    float y0 = Entre(r, 1.5f, 3.2f);
                    Quad(vis, Gi, V(-0.12f, y0 - Entre(r, 0.8f, 1.6f), R + 0.012f), V(0.12f, y0 - 1.2f, R + 0.012f), V(0.12f, y0, R + 0.012f), V(-0.12f, y0, R + 0.012f), Vector3.forward, "Ferrugem");
                }
            }
            // os tubos de refrigeração (do corpo ao chão) e os cabos
            foreach (float a in new[] { 100f, 260f })
            {
                var G = M * Em(Vector3.zero, a);
                Cilindro(vis, G, V(0f, 3.6f, R + 0.05f), V(0f, 3.6f, R + 0.55f), 0.16f, 8, "Ferrugem");
                Cilindro(vis, G, V(0f, 3.6f, R + 0.55f), V(0f, sapata, R + 0.55f), 0.16f, 8, "Ferrugem");
            }
            for (int i = 0; i < 3; i++)
            {
                var G = M * Em(Vector3.zero, 30f + i * 12f);
                Fita(vis, G, V(0f, sapata + 0.02f, R + 0.05f), V(Entre(r, -0.5f, 0.5f), 0.02f, PegadaDoGerador + Entre(r, 0.8f, 2.5f)), Vector3.up, 0.09f, "PlasticoPreto");
            }
            // o guarda-corpo da tampa (os postes e o tubo, em 16 trechos)
            for (int i = 0; i < lados; i++)
            {
                float a0 = i * Mathf.PI * 2f / lados, a1 = (i + 1) * Mathf.PI * 2f / lados;
                var p0 = V(Mathf.Sin(a0) * (R - 0.15f), tampa + 1.0f, Mathf.Cos(a0) * (R - 0.15f));
                var p1 = V(Mathf.Sin(a1) * (R - 0.15f), tampa + 1.0f, Mathf.Cos(a1) * (R - 0.15f));
                Fita(vis, M, p0, p1, Vector3.up, 0.05f, "PlacaAmarela");
                if (i % 2 == 0) Fita(vis, M, p0 + V(0f, -1.0f, 0f), p0, V(Mathf.Cos(a0), 0f, -Mathf.Sin(a0)), 0.05f, "PlacaAmarela");
            }
            // as caixas: a sapata e o corpo em octógono, a excitatriz
            float apotemaS = PegadaDoGerador * Mathf.Cos(Mathf.PI / 8f), apotemaC = (R + 0.12f) * Mathf.Cos(Mathf.PI / 8f);
            foreach (float g in new[] { 0f, 45f })
            {
                Colide(col, M, V(0f, sapata * 0.5f, 0f), V(2f * apotemaS, sapata, 2f * apotemaS), g);
                Colide(col, M, V(0f, (sapata + tampa) * 0.5f, 0f), V(2f * apotemaC, tampa - sapata, 2f * apotemaC), g);
            }
            Colide(col, M, V(0f, (tampa + AlturaDoGerador) * 0.5f, 0f), V(2.9f, AlturaDoGerador - tampa, 2.9f));
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ as passarelas

        /// <summary>
        /// As passarelas de grade a +10 m (no quadro do salão): as 2 compridas encostadas nas paredes de montante e de jusante (as
        /// mãos-francesas na parede, o guarda-corpo do lado do salão) e a travessa em u <see cref="UDaTravessa"/> entre elas
        /// (penduras no forro, guarda-corpo dos dois lados). Só o trecho com u em [deU, ateU) (a peça do salão oeste e a do
        /// leste dividem; a travessa vai com quem tem o u dela). Só enfeite: sem colisão e sem vaga (ninguém sobe). Teto: 2.500.
        /// </summary>
        public static int Passarelas(MalhaDeObra vis, Matrix4x4 M, System.Random r = null, float deU = float.NegativeInfinity, float ateU = float.PositiveInfinity)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var d = DentroDoSalao;
            float y = AlturaDasPassarelas, w = LarguraDasPassarelas;
            float u0 = Mathf.Max(d.xMin, deU), u1 = Mathf.Min(d.xMax, ateU);
            if (u1 > u0 + 0.1f)
            {
                int segs = Mathf.Max(1, Mathf.CeilToInt((u1 - u0) / 6f));
                float passo = (u1 - u0) / segs;
                foreach (int lado in new[] { 0, 1 })
                {
                    // (lado 0: na parede de montante, v pequeno; o salão fica para +v. Lado 1: na de jusante; o salão para -v)
                    float vParede = lado == 0 ? d.yMin : d.yMax, sinal = lado == 0 ? 1f : -1f;
                    float vSalao = vParede + sinal * w;
                    for (int k = 0; k < segs; k++)
                    {
                        float a = u0 + k * passo, b = a + passo;
                        QuadD(vis, M, S(a, y, vParede), S(b, y, vParede), S(b, y, vSalao), S(a, y, vSalao), Vector3.up, "Grade");
                        Fita(vis, M, S(a, y + 0.06f, vSalao), S(b, y + 0.06f, vSalao), Vector3.up, 0.12f, "Metal");
                        Fita(vis, M, S(a, y + 1.05f, vSalao), S(b, y + 1.05f, vSalao), Vector3.up, 0.06f, "PlacaAmarela");
                        Fita(vis, M, S(a, y + 0.55f, vSalao), S(b, y + 0.55f, vSalao), Vector3.up, 0.04f, "Metal");
                        Fita(vis, M, S(a, y, vSalao), S(a, y + 1.05f, vSalao), Vector3.right, 0.06f, "Metal");
                        Fita(vis, M, S(a + 0.3f, y - 0.05f, vSalao - sinal * 0.1f), S(a + 0.3f, y - 1.2f, vParede), Vector3.right, 0.08f, "FerrugemEscura");
                    }
                    Fita(vis, M, S(u1, y, vSalao), S(u1, y + 1.05f, vSalao), Vector3.right, 0.06f, "Metal");
                }
            }
            // a travessa (de uma comprida à outra) com as penduras
            if (UDaTravessa >= deU && UDaTravessa < ateU)
            {
                float v0 = d.yMin + w, v1 = d.yMax - w, hw = w * 0.5f, ut = UDaTravessa;
                int segs = Mathf.Max(1, Mathf.CeilToInt((v1 - v0) / 6f));
                float passo = (v1 - v0) / segs;
                for (int k = 0; k < segs; k++)
                {
                    float a = v0 + k * passo, b = a + passo;
                    QuadD(vis, M, S(ut - hw, y, a), S(ut + hw, y, a), S(ut + hw, y, b), S(ut - hw, y, b), Vector3.up, "Grade");
                    foreach (int s in new[] { -1, 1 })
                    {
                        Fita(vis, M, S(ut + s * hw, y + 1.05f, a), S(ut + s * hw, y + 1.05f, b), Vector3.up, 0.06f, "PlacaAmarela");
                        Fita(vis, M, S(ut + s * hw, y + 0.06f, a), S(ut + s * hw, y + 0.06f, b), Vector3.up, 0.12f, "Metal");
                        Fita(vis, M, S(ut + s * hw, y, a), S(ut + s * hw, y + 1.05f, a), Vector3.forward, 0.06f, "Metal");
                    }
                    if (k % 2 == 1)
                        foreach (int s in new[] { -1, 1 })
                            Fita(vis, M, S(ut + s * hw, y + 1.05f, a), S(ut + s * hw, AlturaDoSalao, a), Vector3.forward, 0.05f, "Metal");
                }
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o mezanino

        static readonly float[] ColunasDoMezanino = { 640.25f, 651.6f, 663.2f, 674.8f, 686.4f, 698f, 709.6f, 721.2f };

        /// <summary>
        /// O mezanino (no quadro do salão): a laje de concreto com o piso a <see cref="PisoDoMezanino"/> m, de u
        /// <see cref="MezaninoDeU"/> até a parede leste e da parede de montante até v <see cref="MezaninoAteV"/>; a viga da borda
        /// com a faixa amarela, as 8 colunas, o guarda-corpo na borda e na ponta oeste (com o vão da escada), a escada de aço de
        /// 2 lances de ida e volta (<see cref="EscadaEmU"/>, de v 34 a <see cref="FimDaEscadaDoMezaninoV"/>), e os
        /// carretéis de cabo e os caixotes da ponta oeste. Colisão: a laje, as colunas, o guarda-corpo, os degraus. 'caixas': as
        /// mesmas, no quadro do salão. Teto: 2.000.
        /// </summary>
        public static int Mezanino(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M,
                                   out List<(Vector3 meio, Vector3 tam, float giro)> caixas, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var loc = new List<(Vector3 meio, Vector3 tam, float giro)>();
            var d = DentroDoSalao;
            float u0 = MezaninoDeU, u1 = d.xMax, v0 = d.yMin, v1 = MezaninoAteV, y = PisoDoMezanino, um = (u0 + u1) * 0.5f, vm = (v0 + v1) * 0.5f;
            // a laje, a viga da borda e a faixa amarela
            Bloco(vis, M, S(um, y - 0.15f, vm), V(u1 - u0, 0.3f, v1 - v0), "Concreto");
            loc.Add((S(um, y - 0.15f, vm), V(u1 - u0, 0.3f, v1 - v0), 0f));
            Bloco(vis, M, S(um, y - 0.5f, v1 - 0.25f), V(u1 - u0, 0.4f, 0.5f), "ConcretoClaro");
            Quad(vis, M, S(u0, y - 0.28f, v1 + 0.002f), S(u1, y - 0.28f, v1 + 0.002f), S(u1, y, v1 + 0.002f), S(u0, y, v1 + 0.002f), Vector3.back, "PlacaAmarela");
            // as colunas
            foreach (float u in ColunasDoMezanino)
            {
                Bloco(vis, M, S(u, (y - 0.7f) * 0.5f, v1 - 0.3f), V(0.5f, y - 0.7f, 0.5f), "ConcretoClaro");
                loc.Add((S(u, (y - 0.7f) * 0.5f, v1 - 0.3f), V(0.5f, y - 0.7f, 0.5f), 0f));
            }
            // o guarda-corpo da borda (com o vão da escada) e o da ponta oeste
            float hx = LarguraDaEscadaDoMezanino * 0.5f, uc = ChegaDaEscadaDoMezaninoU;
            foreach (var (a, b) in new[] { (u0, uc - hx - 0.05f), (uc + hx + 0.05f, u1) })
            {
                if (b - a < 0.2f) continue;
                GuardaCorpo(vis, loc, M, S(a, y, v1 - 0.05f), S(b, y, v1 - 0.05f));
            }
            GuardaCorpo(vis, loc, M, S(u0 + 0.05f, y, v0), S(u0 + 0.05f, y, v1 - 0.05f));
            // a escada de ida e volta, na frente da borda (o quadro dela: a chegada em z = 0, na borda; ela se estende para +v)
            var E = Em(S(EscadaDoMezaninoU, 0f, v1), 0f);
            EscadaEmU(vis, null, M * E, y, LarguraDaEscadaDoMezanino, VaoDaEscadaDoMezanino, out var ce, r);
            Juntar(loc, E, ce);
            // os carretéis de cabo e os caixotes na ponta oeste do mezanino
            for (int i = 0; i < 3; i++)
            {
                float u = 646f + i * 4.2f + Entre(r, -0.4f, 0.4f), v = 29f + Entre(r, -1.5f, 1.5f);
                var C = M * Em(S(u, y, v), Entre(r, 0f, 180f));
                Cilindro(vis, C, V(-0.45f, 0.75f, 0f), V(0.45f, 0.75f, 0f), 0.75f, 12, "MadeiraVelha", true);
                Cilindro(vis, C, V(-0.4f, 0.75f, 0f), V(0.4f, 0.75f, 0f), 0.55f, 10, "PlasticoPreto");
                Colide(loc, Em(S(u, y, v), 0f), V(0f, 0.75f, 0f), V(1.5f, 1.5f, 1.5f), 0f);
            }
            for (int i = 0; i < 2; i++)
            {
                var c = S(660f + i * 1.3f, y, 26f + Entre(r, -0.2f, 0.2f));
                BlocoG(vis, M, c + V(0f, 0.4f, 0f), 0f, Entre(r, -10f, 10f), 0f, V(1.1f, 0.8f, 0.9f), "MadeiraVelha");
                loc.Add((c + V(0f, 0.4f, 0f), V(1.1f, 0.8f, 0.9f), 0f));
            }
            caixas = loc;
            Passar(col, M, loc);
            return vis.Triangulos - t0;
        }

        // um guarda-corpo de 'a' até 'b' (no chão do piso dele; no quadro de M): o tubo de cima e o do meio, amarelos, os
        // postes a cada ~3 m, o rodapé; a caixa de 1,1 m na lista 'loc' (no quadro de M)
        static void GuardaCorpo(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> loc, Matrix4x4 M, Vector3 a, Vector3 b)
        {
            var d = b - a;
            float L = new Vector2(d.x, d.z).magnitude;
            if (L < 0.05f) return;
            Viga(vis, M, a + V(0f, 1.08f, 0f), b + V(0f, 1.08f, 0f), 0.05f, 0.05f, "PlacaAmarela");
            Viga(vis, M, a + V(0f, 0.55f, 0f), b + V(0f, 0.55f, 0f), 0.04f, 0.04f, "PlacaAmarela");
            int postes = Mathf.Max(1, Mathf.CeilToInt(L / 3f));
            for (int i = 0; i <= postes; i++)
            {
                var p = Vector3.Lerp(a, b, (float)i / postes);
                Viga(vis, M, p, p + V(0f, 1.08f, 0f), 0.05f, 0.05f, "Metal");
            }
            float giro = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;   // (o +z da caixa ao longo do guarda-corpo)
            loc.Add(((a + b) * 0.5f + V(0f, 0.55f, 0f), V(0.08f, 1.1f, L), giro));
        }

        // ------------------------------------------------------------------ a sala de controle

        static readonly float[] ConsolesDaSala = { 705.5f, 711.75f, 718f };

        /// <summary>
        /// A sala de controle no mezanino (no quadro do salão): u <see cref="SalaDeU"/>–<see cref="SalaAteU"/>, da parede de
        /// montante até a frente de vidro em v <see cref="SalaAteV"/> (o passadiço de 1,6 m até a borda), o piso a 5 m e o forro
        /// a 8,2 m; as paredes, o vidro com vidraças faltando, a porta aberta na frente (u <see cref="PortaDaSalaU"/>); dentro, os
        /// 3 consoles de frente para o salão com os monitores apagados, o quadro sinótico na parede do fundo, os armários de relés,
        /// as cadeiras. 'estado': <see cref="EstadoDoLugar.Apagada"/> (largada: cadeiras caídas, papel no chão, sangue) ou
        /// <see cref="EstadoDoLugar.Vazio"/> (tomada: tudo de pé, as fitas amarelas no chão marcando os postos do operador que
        /// virá). 'painel': o console do meio (para o "Sem ninguém para operar isto."). Colisão: as paredes, o forro, os consoles,
        /// os armários. Teto: 3.500.
        /// </summary>
        public static int SalaDeControle(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, EstadoDoLugar estado,
                                         out AberturaDoKit painel, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            bool tomada = estado == EstadoDoLugar.Vazio;
            var d = DentroDoSalao;
            float u0 = SalaDeU, u1 = SalaAteU, v0 = d.yMin, v1 = SalaAteV, y0 = PisoDoMezanino, y1 = y0 + AlturaDaSala, um = (u0 + u1) * 0.5f, vm = (v0 + v1) * 0.5f;
            const float e = 0.15f, peitoril = 1.0f, verga = 2.9f;
            float p0 = PortaDaSalaU - LarguraDaPortaDaSala * 0.5f, p1 = PortaDaSalaU + LarguraDaPortaDaSala * 0.5f;
            // as paredes dos lados (inteiras) e o forro
            foreach (float u in new[] { u0 + e * 0.5f, u1 - e * 0.5f })
                Parede(vis, col, M, S(u, (y0 + y1) * 0.5f, vm), V(e, AlturaDaSala, v1 - v0), "ParedeInterna");
            Parede(vis, col, M, S(um, y1 + 0.1f, vm), V(u1 - u0 + 0.2f, 0.2f, v1 - v0 + 0.2f), "Concreto");
            // a frente: o peitoril, a verga em cima, o vidro nos 2 lados da porta, a parede em cima da porta
            float vf = v1 - e * 0.5f;
            foreach (var (a, b) in new[] { (u0, p0), (p1, u1) })
            {
                Parede(vis, col, M, S((a + b) * 0.5f, y0 + peitoril * 0.5f, vf), V(b - a, peitoril, e), "ParedeInterna");
                Colide(col, M, S((a + b) * 0.5f, y0 + (peitoril + verga) * 0.5f, vf), V(b - a, verga - peitoril, 0.08f));
                int vaos = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.6f));
                float passo = (b - a) / vaos;
                for (int k = 0; k <= vaos; k++)
                    Viga(vis, M, S(a + k * passo, y0 + peitoril, vf), S(a + k * passo, y0 + verga, vf), 0.08f, 0.08f, "Metal");
                for (int k = 0; k < vaos; k++)
                {
                    if (r.NextDouble() < 0.22) continue;   // (a vidraça quebrada: vê-se de fora e de dentro)
                    float a1 = a + k * passo + 0.04f, b1 = a + (k + 1) * passo - 0.04f;
                    QuadD(vis, M, S(a1, y0 + peitoril + 0.03f, vf), S(b1, y0 + peitoril + 0.03f, vf), S(b1, y0 + verga - 0.03f, vf), S(a1, y0 + verga - 0.03f, vf), Vector3.back, r.Next(3) == 0 ? "VidroSujo" : "Vidro");
                }
            }
            Parede(vis, col, M, S(um, (y0 + verga + y1) * 0.5f, vf), V(u1 - u0, y1 - y0 - verga, e), "ParedeInterna");
            Parede(vis, col, M, S(PortaDaSalaU, (y0 + 2.2f + y0 + verga) * 0.5f, vf), V(LarguraDaPortaDaSala, verga - 2.2f, e), "ParedeInterna");
            // a porta aberta para dentro
            BlocoG(vis, M, S(p1 - 0.05f - 0.55f * Mathf.Sin(70f * Mathf.Deg2Rad), y0 + 1.05f, v1 - e - 0.55f * Mathf.Cos(70f * Mathf.Deg2Rad)), 0f, 70f, 0f, V(1.1f, 2.1f, 0.05f), "Metal");
            // os 3 consoles, de frente para o salão (o operador do lado de dentro, em v menor)
            foreach (float uc in ConsolesDaSala)
            {
                var C = M * Em(S(uc, y0, v1 - 1.2f), 180f);   // (o -z do console aponta para o operador)
                Bloco(vis, C, V(0f, 0.4f, 0f), V(3.4f, 0.8f, 0.7f), "PlasticoCinza");
                BlocoG(vis, C, V(0f, 0.86f, -0.05f), -22f, 0f, 0f, V(3.3f, 0.06f, 0.55f), "PlasticoPreto");
                for (int i = 0; i < 6; i++)
                {
                    float x = -1.4f + i * 0.56f;
                    Quad(vis, C, V(x - 0.1f, 0.91f, -0.2f), V(x + 0.1f, 0.91f, -0.2f), V(x + 0.1f, 0.95f, 0.0f), V(x - 0.1f, 0.95f, 0.0f), Vector3.up, i % 3 == 0 ? "PlacaVermelha" : i % 3 == 1 ? "PlacaVerde" : "PlacaAmarela");
                }
                for (int i = 0; i < 3; i++)
                {
                    float x = -1.1f + i * 1.1f;
                    bool caido = !tomada && r.NextDouble() < 0.25;
                    var Mo = C * Em(V(x, 0.8f, 0.2f), caido ? 70f : Entre(r, -4f, 4f), Entre(r, -8f, 8f), 0f);
                    Bloco(vis, Mo, V(0f, 0.25f, 0f), V(0.6f, 0.44f, 0.14f), "PlasticoPreto");
                    Quad(vis, Mo, V(-0.26f, 0.06f, -0.071f), V(0.26f, 0.06f, -0.071f), V(0.26f, 0.44f, -0.071f), V(-0.26f, 0.44f, -0.071f), Vector3.back, caido || r.Next(4) == 0 ? "VidroSujo" : "Interior");
                }
                Colide(col, C, V(0f, 0.5f, 0.05f), V(3.4f, 1.0f, 0.8f));
            }
            painel = new AberturaDoKit(S(ConsolesDaSala[1], y0 + 0.5f, v1 - 1.2f), V(3.4f, 1.0f, 0.8f), 0f);
            // o quadro sinótico na parede do fundo: o verde, as linhas brancas, os disjuntores
            float vq = v0 + 0.02f;
            Quad(vis, M, S(704f, y0 + 0.9f, vq), S(720f, y0 + 0.9f, vq), S(720f, y0 + 2.7f, vq), S(704f, y0 + 2.7f, vq), Vector3.back, "PlacaVerde");
            for (int i = 0; i < 4; i++)
            {
                float uL = 705.5f + i * 4.2f;
                Quad(vis, M, S(uL - 0.03f, y0 + 1.1f, vq + 0.005f), S(uL + 0.03f, y0 + 1.1f, vq + 0.005f), S(uL + 0.03f, y0 + 2.4f, vq + 0.005f), S(uL - 0.03f, y0 + 2.4f, vq + 0.005f), Vector3.back, "PlacaBranca");
                Quad(vis, M, S(uL - 0.15f, y0 + 1.4f, vq + 0.007f), S(uL + 0.15f, y0 + 1.4f, vq + 0.007f), S(uL + 0.15f, y0 + 1.7f, vq + 0.007f), S(uL - 0.15f, y0 + 1.7f, vq + 0.007f), Vector3.back, i % 2 == 0 ? "PlacaVermelha" : "PlacaAmarela");
            }
            Quad(vis, M, S(705f, y0 + 2.4f - 0.03f, vq + 0.005f), S(719f, y0 + 2.4f - 0.03f, vq + 0.005f), S(719f, y0 + 2.4f + 0.03f, vq + 0.005f), S(705f, y0 + 2.4f + 0.03f, vq + 0.005f), Vector3.back, "PlacaBranca");
            Quad(vis, M, S(705f, y0 + 1.1f - 0.03f, vq + 0.005f), S(719f, y0 + 1.1f - 0.03f, vq + 0.005f), S(719f, y0 + 1.1f + 0.03f, vq + 0.005f), S(705f, y0 + 1.1f + 0.03f, vq + 0.005f), Vector3.back, "PlacaBranca");
            // os 3 armários de relés na parede oeste
            for (int i = 0; i < 3; i++)
            {
                var c = S(u0 + e + 0.35f, y0 + 1.0f, v0 + 1.2f + i * 1.0f);
                Bloco(vis, M, c, V(0.6f, 2.0f, 0.9f), "PlasticoCinza");
                Quad(vis, M, c + V(0.302f, -0.9f, 0.4f), c + V(0.302f, -0.9f, -0.4f), c + V(0.302f, 0.9f, -0.4f), c + V(0.302f, 0.9f, 0.4f), Vector3.right, i == 1 && !tomada ? "Interior" : "Metal");
                Quad(vis, M, c + V(0.305f, 0.6f, 0.2f), c + V(0.305f, 0.6f, 0.1f), c + V(0.305f, 0.7f, 0.1f), c + V(0.305f, 0.7f, 0.2f), Vector3.right, "PlacaVermelha");
                Colide(col, M, c, V(0.6f, 2.0f, 0.9f));
            }
            // as cadeiras (de rodinha) nos postos
            for (int i = 0; i < ConsolesDaSala.Length; i++)
            {
                bool caida = !tomada && i != 1;
                var pc = S(ConsolesDaSala[i] + (tomada ? 0f : Entre(r, -0.8f, 0.8f)), y0, v1 - 2.1f + (tomada ? 0f : Entre(r, -0.4f, 0.4f)));
                // (a caída: deitada de costas, girada em volta do assento)
                var C = caida
                    ? M * Em(pc + V(0f, 0.25f, 0f), 0f, Entre(r, 0f, 360f), 0f) * GiroX(90f) * Em(V(0f, -0.25f, 0f))
                    : M * Em(pc, tomada ? 180f : Entre(r, 0f, 360f));
                Bloco(vis, C, V(0f, 0.48f, 0f), V(0.5f, 0.08f, 0.5f), "PlasticoPreto");
                Bloco(vis, C, V(0f, 0.85f, 0.23f), V(0.48f, 0.6f, 0.06f), "PlasticoPreto");
                Viga(vis, C, V(0f, 0.08f, 0f), V(0f, 0.44f, 0f), 0.06f, 0.06f, "Metal");
                foreach (float a in new[] { 0f, 72f, 144f, 216f, 288f })
                    Fita(vis, C, V(0f, 0.08f, 0f), V(Mathf.Sin(a * Mathf.Deg2Rad) * 0.3f, 0.04f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.3f), Vector3.up, 0.04f, "Metal");
            }
            if (tomada)
            {
                // as fitas amarelas no chão: um quadrado em cada posto do operador; os papéis empilhados no console do meio
                foreach (float uc in ConsolesDaSala)
                    Fitas(vis, M, S(uc, y0 + 0.004f, v1 - 2.1f), 1.2f);
                BlocoG(vis, M, S(ConsolesDaSala[1] + 1.2f, y0 + 0.83f, v1 - 1.15f), 0f, 12f, 0f, V(0.3f, 0.06f, 0.22f), "PlacaBranca");
            }
            else
            {
                // os papéis no chão e o sangue arrastado
                for (int i = 0; i < 9; i++)
                {
                    var c = S(Entre(r, u0 + 1f, u1 - 1f), y0 + 0.006f + i * 0.0005f, Entre(r, v0 + 0.8f, v1 - 0.6f));
                    var Q = M * Em(c, Entre(r, 0f, 360f));
                    Quad(vis, Q, V(-0.11f, 0f, -0.15f), V(0.11f, 0f, -0.15f), V(0.11f, 0f, 0.15f), V(-0.11f, 0f, 0.15f), Vector3.up, i % 3 == 0 ? "PlacaAmarela" : "PlacaBranca");
                }
                var s0 = S(712.5f, y0 + 0.01f, v1 - 2.6f);
                var S1 = M * Em(s0, Entre(r, -30f, 30f));
                Quad(vis, S1, V(-0.35f, 0f, -0.9f), V(0.3f, 0f, -1.0f), V(0.45f, 0f, 0.8f), V(-0.25f, 0f, 1.0f), Vector3.up, "Sangue");
            }
            return vis.Triangulos - t0;
        }

        // o quadrado de fita no chão (4 fitas de 6 cm), o meio em 'c' (no quadro de M)
        static void Fitas(MalhaDeObra vis, Matrix4x4 M, Vector3 c, float lado)
        {
            float h = lado * 0.5f, w = 0.03f;
            Quad(vis, M, c + V(-h, 0f, -h), c + V(h, 0f, -h), c + V(h, 0f, -h + 2f * w), c + V(-h, 0f, -h + 2f * w), Vector3.up, "PlacaAmarela");
            Quad(vis, M, c + V(-h, 0f, h - 2f * w), c + V(h, 0f, h - 2f * w), c + V(h, 0f, h), c + V(-h, 0f, h), Vector3.up, "PlacaAmarela");
            Quad(vis, M, c + V(-h, 0f, -h), c + V(-h + 2f * w, 0f, -h), c + V(-h + 2f * w, 0f, h), c + V(-h, 0f, h), Vector3.up, "PlacaAmarela");
            Quad(vis, M, c + V(h - 2f * w, 0f, -h), c + V(h, 0f, -h), c + V(h, 0f, h), c + V(h - 2f * w, 0f, h), Vector3.up, "PlacaAmarela");
        }

        // uma parede (caixa) com a colisão dela
        static void Parede(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector3 meio, Vector3 tam, Cor cor)
        {
            if (tam.x < 0.01f || tam.y < 0.01f || tam.z < 0.01f) return;
            Bloco(vis, M, meio, tam, cor);
            Colide(col, M, meio, tam);
        }

        // ------------------------------------------------------------------ a oficina

        /// <summary>
        /// A oficina embaixo do mezanino (no quadro do salão): u <see cref="OficinaDeU"/>–<see cref="OficinaAteU"/>, da parede de
        /// montante à borda do mezanino; a bancada de 10 m com o torno e o painel de ferramentas na parede, as 3 estantes, a
        /// furadeira de coluna, o armário de ferramentas, os 2 cilindros de gás, a talha pendurada na laje, as manchas de óleo, e
        /// o gerador da masmorra (o gerador portátil amarelo na armação, em <see cref="GeradorDaMasmorra"/>). 'gerador': a caixa
        /// do gerador (para o E do F13). Colisão: a bancada, as estantes, a furadeira, o armário, os cilindros, o gerador. Teto: 2.500.
        /// </summary>
        public static int Oficina(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, out AberturaDoKit gerador, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var d = DentroDoSalao;
            float v0 = d.yMin, vp = v0 + 0.01f;
            // a bancada (u 703–713) e o painel de ferramentas
            Bloco(vis, M, S(708f, 0.9f, v0 + 0.5f), V(10f, 0.06f, 0.9f), "Madeira");
            Bloco(vis, M, S(708f, 0.15f, v0 + 0.55f), V(9.8f, 0.05f, 0.75f), "MadeiraVelha");
            for (int i = 0; i < 6; i++)
                Viga(vis, M, S(703.1f + i * 1.96f, 0f, v0 + 0.15f + (i % 2) * 0.7f), S(703.1f + i * 1.96f, 0.87f, v0 + 0.15f + (i % 2) * 0.7f), 0.06f, 0.06f, "Metal");
            Colide(col, M, S(708f, 0.47f, v0 + 0.5f), V(10f, 0.95f, 0.9f));
            Bloco(vis, M, S(704f, 1.0f, v0 + 0.75f), V(0.22f, 0.16f, 0.3f), "CarroAzul");
            for (int i = 0; i < 7; i++)
                BlocoG(vis, M, S(705f + i * 1.2f + Entre(r, -0.3f, 0.3f), 0.96f, v0 + 0.4f + Entre(r, 0f, 0.4f)), 0f, Entre(r, 0f, 180f), 0f, V(Entre(r, 0.15f, 0.4f), 0.06f, Entre(r, 0.06f, 0.15f)), i % 3 == 0 ? "CarroVinho" : i % 3 == 1 ? "Ferrugem" : "Metal");
            Quad(vis, M, S(703.5f, 1.2f, vp), S(712.5f, 1.2f, vp), S(712.5f, 2.5f, vp), S(703.5f, 2.5f, vp), Vector3.back, "Compensado");
            for (int i = 0; i < 9; i++)
            {
                float u = 704f + i * 0.95f, y = 1.5f + (i % 3) * 0.3f, a = Entre(r, 0.05f, 0.12f), b = Entre(r, 0.12f, 0.3f);
                Quad(vis, M, S(u - a, y - b, vp + 0.005f), S(u + a, y - b, vp + 0.005f), S(u + a, y + b, vp + 0.005f), S(u - a, y + b, vp + 0.005f), Vector3.back, i % 4 == 0 ? "CarroVinho" : "Metal");
            }
            // as 3 estantes (u 715–723,5)
            for (int i = 0; i < 3; i++)
            {
                float u = 716.4f + i * 2.8f;
                foreach (int s in new[] { -1, 1 })
                    Bloco(vis, M, S(u + s * 1.25f, 1.1f, v0 + 0.3f), V(0.05f, 2.2f, 0.5f), "Metal");
                for (int k = 0; k < 4; k++)
                {
                    float y = 0.15f + k * 0.65f;
                    Bloco(vis, M, S(u, y, v0 + 0.3f), V(2.5f, 0.04f, 0.5f), "Metal");
                    if (r.NextDouble() < 0.75)
                        BlocoG(vis, M, S(u + Entre(r, -0.7f, 0.7f), y + 0.17f, v0 + 0.3f), 0f, Entre(r, -15f, 15f), 0f, V(Entre(r, 0.4f, 0.9f), 0.3f, 0.38f), k % 2 == 0 ? "Papelao" : "PlasticoCinza");
                }
                Colide(col, M, S(u, 1.1f, v0 + 0.3f), V(2.6f, 2.2f, 0.5f));
            }
            // a furadeira de coluna
            {
                var c = S(703.2f, 0f, 28.8f);
                Bloco(vis, M, c + V(0f, 0.05f, 0f), V(0.5f, 0.1f, 0.6f), "CarroVerde");
                Cilindro(vis, M, c + V(0f, 0.1f, 0.15f), c + V(0f, 1.75f, 0.15f), 0.05f, 6, "Metal");
                Bloco(vis, M, c + V(0f, 0.8f, -0.05f), V(0.35f, 0.04f, 0.35f), "Metal");
                Bloco(vis, M, c + V(0f, 1.6f, 0.0f), V(0.3f, 0.35f, 0.55f), "CarroVerde");
                Colide(col, M, c + V(0f, 0.9f, 0f), V(0.6f, 1.8f, 0.7f));
            }
            // o armário de ferramentas e os 2 cilindros de gás
            {
                var c = S(714f, 0.55f, v0 + 0.35f);
                Bloco(vis, M, c, V(0.75f, 1.1f, 0.5f), "CarroVinho");
                for (int k = 0; k < 4; k++)
                    Quad(vis, M, c + V(-0.33f, -0.45f + k * 0.26f, -0.251f), c + V(0.33f, -0.45f + k * 0.26f, -0.251f), c + V(0.33f, -0.25f + k * 0.26f, -0.251f), c + V(-0.33f, -0.25f + k * 0.26f, -0.251f), Vector3.back, "Metal");
                Colide(col, M, c, V(0.75f, 1.1f, 0.5f));
            }
            foreach (float v in new[] { 31.6f, 32.1f })
                Cilindro(vis, M, S(724.4f, 0f, v), S(724.4f, 1.45f, v), 0.13f, 8, v < 32f ? "PlacaVerde" : "CarroAzul", true);
            Colide(col, M, S(724.4f, 0.72f, 31.85f), V(0.35f, 1.45f, 0.85f));
            // a talha pendurada na laje e as manchas de óleo
            Fita(vis, M, S(709f, PisoDoMezanino - 0.3f, 32f), S(709f, 2.4f, 32f), Vector3.right, 0.04f, "Metal");
            Bloco(vis, M, S(709f, 2.3f, 32f), V(0.18f, 0.2f, 0.12f), "PlacaAmarela");
            for (int i = 0; i < 4; i++)
            {
                var c = S(Entre(r, 704f, 722f), 0.006f + i * 0.001f, Entre(r, 27.5f, 33f));
                float a = Entre(r, 0.4f, 1.1f), b = Entre(r, 0.3f, 0.8f);
                Quad(vis, M, c + V(-a, 0f, -b * 0.6f), c + V(a * 0.7f, 0f, -b), c + V(a, 0f, b * 0.5f), c + V(-a * 0.6f, 0f, b), Vector3.up, "Oleo");
            }
            // o gerador da masmorra: a armação de tubo, o motor amarelo, o alternador, o tanque, o painel, o escapamento
            {
                var G = M * Em(GeradorDaMasmorra, 8f);
                foreach (int s in new[] { -1, 1 })
                {
                    Viga(vis, G, V(-0.6f, 0.05f, s * 0.4f), V(0.6f, 0.05f, s * 0.4f), 0.05f, 0.05f, "PlasticoPreto");
                    Viga(vis, G, V(-0.6f, 0.05f, s * 0.4f), V(-0.6f, 0.95f, s * 0.4f), 0.05f, 0.05f, "PlasticoPreto");
                    Viga(vis, G, V(0.6f, 0.05f, s * 0.4f), V(0.6f, 0.95f, s * 0.4f), 0.05f, 0.05f, "PlasticoPreto");
                    Viga(vis, G, V(-0.6f, 0.95f, s * 0.4f), V(0.6f, 0.95f, s * 0.4f), 0.05f, 0.05f, "PlasticoPreto");
                }
                Bloco(vis, G, V(-0.2f, 0.4f, 0f), V(0.6f, 0.55f, 0.55f), "PlacaAmarela");
                Cilindro(vis, G, V(0.12f, 0.4f, 0f), V(0.52f, 0.4f, 0f), 0.22f, 8, "Metal", true);
                Bloco(vis, G, V(0f, 0.8f, 0f), V(0.95f, 0.2f, 0.55f), "PlacaAmarela");
                Cilindro(vis, G, V(-0.3f, 0.9f, 0.1f), V(-0.3f, 0.97f, 0.1f), 0.05f, 6, "PlasticoPreto", true);
                Quad(vis, G, V(0.2f, 0.25f, -0.4f), V(0.55f, 0.25f, -0.4f), V(0.55f, 0.6f, -0.4f), V(0.2f, 0.6f, -0.4f), Vector3.back, "PlasticoPreto");
                Quad(vis, G, V(0.27f, 0.32f, -0.402f), V(0.35f, 0.32f, -0.402f), V(0.35f, 0.4f, -0.402f), V(0.27f, 0.4f, -0.402f), Vector3.back, "PlacaVermelha");
                Cilindro(vis, G, V(-0.5f, 0.45f, 0.2f), V(-0.75f, 0.45f, 0.2f), 0.07f, 6, "FerrugemEscura", true);
                Fita(vis, G, V(0.55f, 0.3f, -0.2f), V(1.6f, 0.02f, -0.9f), Vector3.up, 0.05f, "PlasticoPreto");
                Colide(col, G, V(0f, 0.5f, 0f), V(1.3f, 1.0f, 0.9f));
            }
            gerador = new AberturaDoKit(GeradorDaMasmorra + V(0f, 0.5f, 0f), V(1.3f, 1.0f, 0.9f), 8f);
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o corredor de inspeção

        /// <summary>
        /// O bloco do corredor de inspeção (no quadro do salão): u <see cref="CorredorDeU"/>–<see cref="CorredorAteU"/>, da
        /// parede de montante a v <see cref="BlocoDoCorredorAteV"/>, 3,6 m de alto com a laje; o corredor (até v
        /// <see cref="CorredorAteV"/>, aberto no leste) com os tubos na parede, as luminárias mortas, a faixa no chão, o extintor
        /// e, no fim (oeste), o alçapão de aço no chão com as faixas de perigo e o "RESTRICTED AREA" na parede; as 2 portas sem
        /// folha para o depósito (u 600–616: as estantes, os 2 baús, as latas, o balde) e o vestiário (u 616–640: os 16
        /// armários em 2 fileiras, 3 abertos, os 2 bancos, os 6 caixotes). Os caixotes e os baús são os do kit da fazenda, nos
        /// pontos das <see cref="CaixasDoCorredor"/>. 'portaTrancada': o alçapão (para o PortaTrancadaNaMira: "Uma porta de aço.
        /// Daqui para baixo, as galerias."). Colisão: as paredes, a laje, os armários, as estantes, os bancos, as caixas, o
        /// alçapão. Teto: 2.500.
        /// </summary>
        public static int Corredor(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, out AberturaDoKit portaTrancada, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            var d = DentroDoSalao;
            float u0 = CorredorDeU, u1 = CorredorAteU, v0 = d.yMin, vc = CorredorAteV, v1 = BlocoDoCorredorAteV, H = AlturaDoCorredor, um = (u0 + u1) * 0.5f;
            const float e = 0.2f;
            float vq = vc + e * 0.5f;                 // a parede do corredor (de v 28 a 28,2)
            float vs = v1 - e * 0.5f;                 // a parede da frente do bloco (de 33,8 a 34)
            float vr0 = vc + e, vr1 = v1 - e;          // os quartos, por dentro
            // as paredes de fora: a da frente (para o salão), a do oeste, a do leste dos quartos; a laje
            Parede(vis, col, M, S(um, H * 0.5f, vs), V(u1 - u0, H, e), "ConcretoClaro");
            Parede(vis, col, M, S(u0 + e * 0.5f, H * 0.5f, (v0 + v1) * 0.5f), V(e, H, v1 - v0), "ConcretoClaro");
            Parede(vis, col, M, S(u1 - e * 0.5f, H * 0.5f, (vr0 + vr1) * 0.5f), V(e, H, vr1 - vr0 + 2f * e), "ConcretoClaro");
            Parede(vis, col, M, S(um, H + 0.1f, (v0 + v1) * 0.5f), V(u1 - u0, 0.2f, v1 - v0), "Concreto");
            // a parede do corredor com as 2 portas (o depósito em u 606,5–607,7, o vestiário em 630–631,2) e as vergas
            var portas = new[] { (606.5f, 607.7f), (630f, 631.2f) };
            float ini = u0 + e;
            foreach (var (a, b) in portas)
            {
                Parede(vis, col, M, S((ini + a) * 0.5f, H * 0.5f, vq), V(a - ini, H, e), "ConcretoClaro");
                Parede(vis, col, M, S((a + b) * 0.5f, (2.2f + H) * 0.5f, vq), V(b - a, H - 2.2f, e), "ConcretoClaro");
                Quad(vis, M, S(a - 0.06f, 0f, vc - 0.002f), S(b + 0.06f, 0f, vc - 0.002f), S(b + 0.06f, 2.26f, vc - 0.002f), S(a - 0.06f, 2.26f, vc - 0.002f), Vector3.forward, "Batente");
                ini = b;
            }
            Parede(vis, col, M, S((ini + u1 - e) * 0.5f, H * 0.5f, vq), V(u1 - e - ini, H, e), "ConcretoClaro");
            // a divisa do depósito com o vestiário
            Parede(vis, col, M, S(DivisaDoVestiario, H * 0.5f, (vr0 + vr1) * 0.5f), V(e, H, vr1 - vr0), "ConcretoClaro");
            // o corredor: os tubos na parede de montante, as luminárias mortas, a faixa amarela no chão, o extintor
            foreach (float y in new[] { 2.75f, 3.15f })
                Cilindro(vis, M, S(u0 + e, y, v0 + 0.25f), S(u1, y, v0 + 0.25f), 0.09f, 8, y < 3f ? "Ferrugem" : "Metal");
            for (int i = 0; i < 4; i++)
            {
                float u = u0 + 5f + i * 10f;
                Bloco(vis, M, S(u, H - 0.06f, (v0 + vc) * 0.5f), V(1.2f, 0.08f, 0.3f), "Metal");
                Quad(vis, M, S(u - 0.55f, H - 0.101f, (v0 + vc) * 0.5f - 0.1f), S(u + 0.55f, H - 0.101f, (v0 + vc) * 0.5f - 0.1f), S(u + 0.55f, H - 0.101f, (v0 + vc) * 0.5f + 0.1f), S(u - 0.55f, H - 0.101f, (v0 + vc) * 0.5f + 0.1f), Vector3.down, "VidroSujo");
            }
            Quad(vis, M, S(u0 + 3.5f, 0.004f, vc - 0.3f), S(u1, 0.004f, vc - 0.3f), S(u1, 0.004f, vc - 0.38f), S(u0 + 3.5f, 0.004f, vc - 0.38f), Vector3.up, "PlacaAmarela");
            Bloco(vis, M, S(620f, 1.3f, vc - 0.1f), V(0.35f, 0.6f, 0.18f), "PlacaVermelha");
            // o alçapão "RESTRICTED AREA" no fim do corredor
            {
                var A = AlcapaoDasGalerias;
                float h = LadoDoAlcapao * 0.5f;
                Bloco(vis, M, A + V(0f, 0.05f, 0f), V(LadoDoAlcapao + 0.3f, 0.1f, LadoDoAlcapao + 0.3f), "Concreto");
                Bloco(vis, M, A + V(0f, 0.13f, 0f), V(LadoDoAlcapao, 0.06f, LadoDoAlcapao), "Ferrugem");
                for (int i = 0; i < 4; i++)
                    Quad(vis, M, A + V(-h + 0.15f, 0.161f, -h + 0.25f + i * 0.35f), A + V(h - 0.15f, 0.161f, -h + 0.25f + i * 0.35f), A + V(h - 0.15f, 0.161f, -h + 0.3f + i * 0.35f), A + V(-h + 0.15f, 0.161f, -h + 0.3f + i * 0.35f), Vector3.up, "FerrugemEscura");
                foreach (int s in new[] { -1, 1 })
                    Bloco(vis, M, A + V(s * 0.45f, 0.18f, h - 0.05f), V(0.22f, 0.05f, 0.12f), "Metal");
                Bloco(vis, M, A + V(0f, 0.2f, -h + 0.06f), V(0.14f, 0.09f, 0.07f), "PlacaAmarela");
                // as faixas de perigo no meio-fio (amarelo e preto)
                float hb = h + 0.15f;
                for (int i = 0; i < 8; i++)
                {
                    float t0f = -hb + i * 2f * hb / 8f, t1f = t0f + 2f * hb / 8f;
                    string cor = i % 2 == 0 ? "PlacaAmarela" : "Pneu";
                    Quad(vis, M, A + V(t0f, 0.101f, -hb), A + V(t1f, 0.101f, -hb), A + V(t1f, 0.101f, -h), A + V(t0f, 0.101f, -h), Vector3.up, cor);
                    Quad(vis, M, A + V(t0f, 0.101f, h), A + V(t1f, 0.101f, h), A + V(t1f, 0.101f, hb), A + V(t0f, 0.101f, hb), Vector3.up, cor);
                }
                Colide(col, M, A + V(0f, 0.08f, 0f), V(LadoDoAlcapao + 0.3f, 0.16f, LadoDoAlcapao + 0.3f));
                portaTrancada = new AberturaDoKit(A + V(0f, 0.13f, 0f), V(LadoDoAlcapao, 0.26f, LadoDoAlcapao), 0f);
                // o letreiro na parede do fim (a face de dentro, virada para +u), legível de quem vem pelo corredor
                const string texto = "RESTRICTED AREA";
                float hl = Mathf.Min(0.3f, 3.0f / Mathf.Max(1f, Letras.Largura(texto, 1f)));
                var meio = S(u0 + e + 0.012f, 2.05f, (v0 + vc) * 0.5f);
                Quad(vis, M, meio + V(0f, -0.15f, -1.7f), meio + V(0f, -0.15f, 1.7f), meio + V(0f, hl + 0.15f, 1.7f), meio + V(0f, hl + 0.15f, -1.7f), Vector3.right, "PlacaAmarela");
                Letreiro(vis, M, texto, meio + V(0.004f, 0f, 0f), Vector3.forward, Vector3.right, hl, "PlacaVermelha");
            }
            // o depósito (u 600,2–615,9): 3 estantes na parede da frente, o balde, as latas
            for (int i = 0; i < 3; i++)
            {
                float u = 602.2f + i * 2.9f;
                foreach (int s in new[] { -1, 1 })
                    Bloco(vis, M, S(u + s * 1.25f, 1.0f, vr1 - 0.3f), V(0.05f, 2.0f, 0.55f), "Metal");
                for (int k = 0; k < 4; k++)
                {
                    float y = 0.12f + k * 0.6f;
                    Bloco(vis, M, S(u, y, vr1 - 0.3f), V(2.5f, 0.04f, 0.55f), "Metal");
                    if (r.NextDouble() < 0.7)
                        BlocoG(vis, M, S(u + Entre(r, -0.7f, 0.7f), y + 0.16f, vr1 - 0.3f), 0f, Entre(r, -15f, 15f), 0f, V(Entre(r, 0.4f, 1.0f), 0.28f, 0.4f), k % 2 == 0 ? "Papelao" : "PlasticoAzul");
                }
                Colide(col, M, S(u, 1.0f, vr1 - 0.3f), V(2.6f, 2.0f, 0.55f));
            }
            for (int i = 0; i < 4; i++)
                Cilindro(vis, M, S(609.5f + i * 0.35f, 0f, 30.2f + (i % 2) * 0.3f), S(609.5f + i * 0.35f, 0.35f, 30.2f + (i % 2) * 0.3f), 0.13f, 6, i % 2 == 0 ? "PlacaBranca" : "PlacaAmarela", true);
            Cilindro(vis, M, S(613.5f, 0f, 29.4f), S(613.5f, 0.4f, 29.4f), 0.2f, 8, "PlasticoAzul", true);
            Viga(vis, M, S(613.45f, 0.35f, 29.4f), S(613.9f, 1.4f, 29.8f), 0.03f, 0.03f, "Madeira");
            // o vestiário (u 616,1–639,8): 2 fileiras de 8 armários de costas para a frente do bloco, 3 abertos; os 2 bancos
            foreach (float ua in new[] { 618f, 624f })
            {
                var c = S(ua + 2f, 0.95f, vr1 - 0.25f);
                Bloco(vis, M, c, V(4f, 1.9f, 0.5f), "PlasticoCinza");
                Colide(col, M, c, V(4f, 1.9f, 0.5f));
                for (int i = 0; i < 8; i++)
                {
                    float u = ua + 0.25f + i * 0.5f, z = -(vr1 - 0.5f) + 0.003f;   // (a frente dos armários, virada para +z: para o corredor)
                    bool aberto = r.NextDouble() < 0.2;
                    if (aberto)
                    {
                        Quad(vis, M, V(u - 0.22f, 0.08f, z), V(u + 0.22f, 0.08f, z), V(u + 0.22f, 1.82f, z), V(u - 0.22f, 1.82f, z), Vector3.forward, "Interior");
                        QuadD(vis, M, V(u - 0.22f, 0.08f, z), V(u - 0.22f - 0.3f, 0.08f, z + 0.33f), V(u - 0.22f - 0.3f, 1.82f, z + 0.33f), V(u - 0.22f, 1.82f, z), V(-0.74f, 0f, 0.67f), "Metal");
                    }
                    else
                    {
                        Quad(vis, M, V(u - 0.22f, 0.08f, z), V(u + 0.22f, 0.08f, z), V(u + 0.22f, 1.82f, z), V(u - 0.22f, 1.82f, z), Vector3.forward, "Metal");
                        Quad(vis, M, V(u - 0.12f, 1.55f, z + 0.002f), V(u + 0.12f, 1.55f, z + 0.002f), V(u + 0.12f, 1.7f, z + 0.002f), V(u - 0.12f, 1.7f, z + 0.002f), Vector3.forward, "PlasticoPreto");
                    }
                }
            }
            foreach (float ub in new[] { 620f, 626f })
            {
                var c = S(ub, 0f, 30.9f);
                Bloco(vis, M, c + V(0f, 0.44f, 0f), V(3.0f, 0.05f, 0.35f), "Madeira");
                foreach (int s in new[] { -1, 1 })
                    Bloco(vis, M, c + V(s * 1.3f, 0.21f, 0f), V(0.06f, 0.42f, 0.3f), "Metal");
                Colide(col, M, c + V(0f, 0.23f, 0f), V(3.0f, 0.47f, 0.35f));
            }
            // os caixotes e os baús (os modelos do kit da fazenda, com a colisão deles)
            foreach (var (u, v, giro, forma) in _caixasDoCorredor)
            {
                var C = M * Em(S(u, 0f, v), giro);
                if (forma == 0) KitDaFazenda.Bau(vis, col, C, r);
                else KitDaFazenda.Caixote(vis, col, C, r);
            }
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ o entulho

        /// <summary>
        /// Um monte de entulho do salão (o meio na origem, ~3 × 2,5 m): os pedaços de concreto, os ferros tortos, a eletrocalha
        /// caída, os 2 tambores, a placa do forro, os papéis e o pó. Colisão: uma caixa baixa (o monte) e os tambores. Teto: 400.
        /// </summary>
        public static int Entulho(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            Quad(vis, M, V(-1.8f, 0.005f, -1.4f), V(1.7f, 0.005f, -1.5f), V(1.8f, 0.005f, 1.4f), V(-1.6f, 0.005f, 1.5f), Vector3.up, "Entulho");
            for (int i = 0; i < 10; i++)
            {
                float a = Entre(r, 0.3f, 0.8f), b = Entre(r, 0.15f, 0.4f), c = Entre(r, 0.25f, 0.6f);
                var p = V(Entre(r, -1.1f, 1.1f), b * 0.4f + (i > 6 ? 0.25f : 0f), Entre(r, -0.8f, 0.8f));
                BlocoG(vis, M, p, Entre(r, -25f, 25f), Entre(r, 0f, 180f), Entre(r, -25f, 25f), V(a, b, c), i % 3 == 0 ? "ConcretoClaro" : "Concreto");
            }
            for (int i = 0; i < 5; i++)
            {
                var a = V(Entre(r, -1f, 1f), Entre(r, 0.1f, 0.5f), Entre(r, -0.7f, 0.7f));
                var b = a + V(Entre(r, -0.9f, 0.9f), Entre(r, 0.1f, 0.8f), Entre(r, -0.9f, 0.9f));
                Viga(vis, M, a, b, 0.025f, 0.025f, "Ferrugem");
            }
            // a eletrocalha caída, de um lado
            var T = M * Em(V(Entre(r, -0.4f, 0.4f), 0.35f, -0.9f), Entre(r, -15f, 15f), Entre(r, -30f, 30f), Entre(r, 8f, 18f));
            Bloco(vis, T, V(0f, 0f, 0f), V(2.6f, 0.04f, 0.35f), "Metal");
            foreach (int s in new[] { -1, 1 }) Bloco(vis, T, V(0f, 0.06f, s * 0.17f), V(2.6f, 0.12f, 0.02f), "Metal");
            Fita(vis, M, V(-1.3f, 0.4f, -0.9f), V(-1.9f, 0.02f, -0.4f), Vector3.up, 0.06f, "PlasticoPreto");
            // os 2 tambores (um tombado)
            Cilindro(vis, M, V(1.5f, 0f, 1.0f), V(1.5f, 0.88f, 1.0f), 0.29f, 8, "CarroAzul", true);
            Cilindro(vis, M, V(-1.4f, 0.29f, 1.0f), V(-1.2f, 0.29f, 1.85f), 0.29f, 8, "Ferrugem", true);
            Colide(col, M, V(1.5f, 0.44f, 1.0f), V(0.6f, 0.88f, 0.6f));
            Colide(col, M, V(-1.3f, 0.29f, 1.42f), V(0.6f, 0.58f, 0.95f), Mathf.Atan2(0.2f, 0.85f) * Mathf.Rad2Deg);
            // a placa do forro, os papéis
            QuadD(vis, M, V(0.2f, 0.32f, 0.2f), V(1.2f, 0.12f, 0.3f), V(1.1f, 0.15f, 0.9f), V(0.1f, 0.4f, 0.8f), Vector3.up, "Teto");
            for (int i = 0; i < 5; i++)
            {
                var Q = M * Em(V(Entre(r, -2.2f, 2.2f), 0.008f, Entre(r, -1.8f, 1.8f)), Entre(r, 0f, 360f));
                Quad(vis, Q, V(-0.11f, 0f, -0.15f), V(0.11f, 0f, -0.15f), V(0.11f, 0f, 0.15f), V(-0.11f, 0f, 0.15f), Vector3.up, "PlacaBranca");
            }
            Colide(col, M, V(0f, 0.3f, 0f), V(2.4f, 0.6f, 1.8f));
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ a porta de enrolar (as 2 peças da seção 12.1)

        /// <summary>
        /// A porta de enrolar da parede leste (no quadro próprio: o meio do pé do vão na face de fora da parede, x ao longo do
        /// vão de <see cref="LarguraDaPortaDeEnrolar"/> m, a frente -z para fora, a parede de 0,6 m em z de 0 a 0,6; no salão,
        /// <see cref="PortaDeEnrolarNoSalao"/>): o batente de concreto em volta do vão, as guias, as ripas de metal (umas de
        /// ferrugem) de 'aberta' m até o alto, a barra de baixo e a caixa do rolo em cima. 'aberta' 0: fechada, como hoje; 2: meio
        /// aberta (a entrada com a Parte C). Colisão: a cortina (só acima de 'aberta'). Teto: 400.
        /// </summary>
        public static int PortaDeEnrolar(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, float aberta, System.Random r = null)
        {
            r = Sorte(r);
            int t0 = vis.Triangulos;
            float hx = LarguraDaPortaDeEnrolar * 0.5f, H = AlturaDaPortaDeEnrolar, z = 0.15f;
            aberta = Mathf.Clamp(aberta, 0f, H - 0.5f);
            // o batente (por fora, em volta do vão) e as guias
            Quad(vis, M, V(-hx - 0.25f, 0f, -0.02f), V(-hx, 0f, -0.02f), V(-hx, H + 0.3f, -0.02f), V(-hx - 0.25f, H + 0.3f, -0.02f), Vector3.back, "Concreto");
            Quad(vis, M, V(hx, 0f, -0.02f), V(hx + 0.25f, 0f, -0.02f), V(hx + 0.25f, H + 0.3f, -0.02f), V(hx, H + 0.3f, -0.02f), Vector3.back, "Concreto");
            Quad(vis, M, V(-hx, H, -0.02f), V(hx, H, -0.02f), V(hx, H + 0.3f, -0.02f), V(-hx, H + 0.3f, -0.02f), Vector3.back, "Concreto");
            foreach (int s in new[] { -1, 1 })
                Bloco(vis, M, V(s * (hx - 0.05f), H * 0.5f, z), V(0.1f, H, 0.14f), "Metal");
            // as ripas
            // (de cima para baixo, como no rolo: a ripa de baixo é a que fica à vista na porta meio aberta)
            for (float y = H; y > aberta + 0.01f; y -= 0.45f)
            {
                float y0 = Mathf.Max(y - 0.43f, aberta);
                Bloco(vis, M, V(0f, (y0 + y) * 0.5f, z), V(2f * hx - 0.1f, y - y0, 0.06f), r.NextDouble() < 0.18 ? "Ferrugem" : "Metal");
            }
            Bloco(vis, M, V(0f, aberta + 0.05f, z), V(2f * hx - 0.12f, 0.1f, 0.1f), "FerrugemEscura");
            // a caixa do rolo, por fora, em cima do vão
            Bloco(vis, M, V(0f, H + 0.17f, -0.14f), V(2f * hx + 0.2f, 0.35f, 0.24f), "Metal");
            Colide(col, M, V(0f, (aberta + H) * 0.5f, z), V(2f * hx, H - aberta, 0.2f));
            return vis.Triangulos - t0;
        }

        // ------------------------------------------------------------------ as ajudas

        // as caixas de 'de' (no quadro E) para a lista 'para' (no quadro de fora de E)
        static void Juntar(List<(Vector3 meio, Vector3 tam, float giro)> para, Matrix4x4 E, List<(Vector3 meio, Vector3 tam, float giro)> de)
        {
            foreach (var (meio, tam, giro) in de) Colide(para, E, meio, tam, giro);
        }

        // as caixas do quadro de antes do M para a lista de colisão (pelo M)
        static void Passar(List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, List<(Vector3 meio, Vector3 tam, float giro)> loc)
        {
            if (col == null) return;
            foreach (var (meio, tam, giro) in loc) Colide(col, M, meio, tam, giro);
        }

        // ------------------------------------------------------------------ o catálogo

        /// <summary>
        /// Todas as peças do kit da usina nas medidas do projeto (a 12.3 e a porta da 12.1), para a vitrine e o teste do rascunho.
        /// As do quadro do salão vão com o M do meio delas (<see cref="DoSalaoParaAPeca"/>). Puro (em qualquer thread).
        /// </summary>
        public static List<PecaDoKit> Catalogo(int semente = 19)
        {
            var lista = new List<PecaDoKit>();
            var I = Matrix4x4.identity;
            var dd = DentroDoSalao;
            PecaDoKit Nova(string fila, string nome, int teto, string medida)
            {
                var p = new PecaDoKit { Fila = fila, Nome = nome, Teto = teto, Medida = medida, Malha = new MalhaDeObra(4096) };
                lista.Add(p);
                return p;
            }
            System.Random R(int k) => new System.Random(semente * 7919 + k);

            var g = Nova("usina", "gerador do salão", 3000, "r 4,5, 6 m");
            Gerador(g.Malha, g.Colisao, I, R(1));
            var pa = Nova("usina", "passarelas (as 2 e a travessa)", 2500, "a +10 m, 137 m e 52 m");
            Passarelas(pa.Malha, DoSalaoParaAPeca(dd.center.x, dd.center.y), R(2));
            var po = Nova("usina", "passarelas (a metade oeste, u < 665)", 1300, "a metade de cada comprida");
            Passarelas(po.Malha, DoSalaoParaAPeca(dd.center.x, dd.center.y), R(2), float.NegativeInfinity, 665f);
            var mz = Nova("usina", "mezanino (com a escada de 2 lances)", 2000, "o piso a 5 m, u 640–733,4, v 24,6–34");
            Mezanino(mz.Malha, mz.Colisao, DoSalaoParaAPeca(690f, 32f), out _, R(3));
            var sa = Nova("usina", "sala de controle (apagada)", 3500, "24 × 7,8 × 3,2 no mezanino");
            SalaDeControle(sa.Malha, sa.Colisao, DoSalaoParaAPeca(712f, 28.5f), EstadoDoLugar.Apagada, out _, R(4));
            var st = Nova("usina", "sala de controle (tomada)", 3500, "as fitas nos postos");
            SalaDeControle(st.Malha, st.Colisao, DoSalaoParaAPeca(712f, 28.5f), EstadoDoLugar.Vazio, out _, R(4));
            var of = Nova("usina", "oficina (com o gerador da masmorra)", 2500, "u 700–725 embaixo do mezanino");
            Oficina(of.Malha, of.Colisao, DoSalaoParaAPeca(712f, 29f), out _, R(5));
            var co = Nova("usina", "corredor, vestiário e depósito", 2500, "u 600–640, v 24,6–34, 3,6 m");
            Corredor(co.Malha, co.Colisao, DoSalaoParaAPeca(620f, 29f), out _, R(6));
            var en = Nova("usina", "entulho", 400, "~3 × 2,5 m");
            Entulho(en.Malha, en.Colisao, I, R(7));
            var pf = Nova("usina", "porta de enrolar (fechada)", 400, "8 × 8");
            PortaDeEnrolar(pf.Malha, pf.Colisao, I, 0f, R(8));
            var pm = Nova("usina", "porta de enrolar (meio aberta, 2 m)", 400, "o vão de 2 m embaixo");
            PortaDeEnrolar(pm.Malha, pm.Colisao, I, AbertaDaPortaDeEnrolar, R(8));
            var es = Nova("usina", "escada de aço (5 m, 2 lances)", 28 * KitDaCidadeDoCla.DegrausPara(PisoDoMezanino), "20 degraus, 7,85 m");
            EscadaDeAco(es.Malha, es.Colisao, I, PisoDoMezanino, LarguraDaEscadaDoMezanino, 2, out _, R(9));
            var eu = Nova("usina", "escada de ida e volta (a do mezanino, 5 m)", 28 * KitDaCidadeDoCla.DegrausPara(PisoDoMezanino) + 100, "2 lances de 2 m, 4,35 m de fundo");
            EscadaEmU(eu.Malha, eu.Colisao, I, PisoDoMezanino, LarguraDaEscadaDoMezanino, VaoDaEscadaDoMezanino, out _, R(10));
            return lista;
        }
    }
}
