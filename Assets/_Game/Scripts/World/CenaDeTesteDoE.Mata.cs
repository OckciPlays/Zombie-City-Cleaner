using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Fauna;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.UI;
using EspecieDaArvore = ZombieCityCleaner.Mundo.Especie;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// A mata do teste (06/12/2026, a pedido do Pedro: "deixe tudo certo na scene do teste 3d do jogo... com uma pequena
    /// floresta, com esses matos e biomas agora. vamos ver como vai ficar"; Docs/31-A-Vegetacao-Nova.md, "A mata na
    /// TesteDoE"): atrás da casa, num retângulo de 40 x 34 m que começa 4 m depois da parede de trás
    /// (<see cref="Atras"/>: o x para o lado, o z para longe da casa), com uma clareira redonda no meio e uma trilha de terra
    /// da casa até o fundo. Em cada máquina (nada vai pela rede: os pontos são os mesmos em todas, sem sorteio fora da
    /// semente fixa):
    /// <list type="bullet">
    /// <item><b>o chão</b> (<see cref="PorOChaoDaMata"/>): o cubo de 140 m continua com o colisor (o NavMesh e os raios),
    /// mas não é mais desenhado; no lugar, uma malha em grade no mesmo plano, com o chão de grama de sempre fora da mata e o
    /// Chao.shader do Lakewood dentro (as folhas mortas embaixo das copas, a grama seca na clareira, a terra na trilha:
    /// os pesos na cor do vértice, pelo <see cref="ChaoDaMataDoTeste.PesosDoChao"/>). Uma superfície só em cada lugar;</item>
    /// <item><b>os pinheiros</b>: 10 a mais, na mesma chamada do PlantarParaTeste, depois dos 5 do machado
    /// (<see cref="AnexarAsArvoresDaMata"/>: cada bloco de 64 m é plantado uma vez só);</item>
    /// <item><b>antes do NavMesh</b> (<see cref="PorAMata"/>): os 3 troncos caídos do catálogo (com a cápsula deitada, que o
    /// NavMesh contorna), a grama densa do jogo na clareira e as camadas do chão (as folhas, o mato e as flores);</item>
    /// <item><b>depois do NavMesh</b> (<see cref="PorAColheitaDaMata"/>): 10 pés de mirtilo, 12 cachos de cogumelos nos
    /// troncos e 8 cogumelos do chão, todos colhíveis (o <see cref="ColheitaDoMundo"/> e o <see cref="ColheitaNaTela"/>).
    /// Os pés de mirtilo não têm colisor: atravessam-se como a grama (são baixos, de 45 a 65 cm, e um colisor faria o
    /// jogador tropeçar na borda da mata; o NavMesh também fica liso);</item>
    /// <item><b>o vento</b> (o <see cref="Update"/>): sem o Lakewood e sem a floresta do mundo, ninguém escreve o
    /// _ZccVento: a cena escreve, com a conta do LakewoodNaCena.DesenharPlantas (calmo no teste do piscar). O mesmo
    /// Update põe a qualidade gráfica nas camadas e na grama e liga o "só perto" das camadas no carro.</item>
    /// </list>
    /// Os botões do F1 (aba Fauna) usam <see cref="LugarNaMata"/>, <see cref="LigarAMata"/>, <see cref="SemCorrecao"/> e
    /// <see cref="VentoCalmo"/>. Sem o catálogo (os modelos ainda não importados), saem só o chão e os pinheiros.
    /// </summary>
    public partial class CenaDeTesteDoE
    {
        [Header("A mata do teste (06/12/2026, Docs/31)")]
        [Tooltip("Pôr a mata atrás da casa.")] public bool comAMata = true;
        [Tooltip("O catálogo da vegetação nova (Art/Floresta/VegetacaoDaMata.asset).")] public VegetacaoDaMata vegetacao;
        [Tooltip("O chão do Lakewood (o Chao.shader: Art/Mundo/Chao.mat), só dentro da mata. O materialDoChao continua o de fora.")]
        public Material materialDoChaoDaMata;
        [Tooltip("A malha do tufo e o material da grama densa do jogo (o GeradorDeGrama), para a clareira.")] public Mesh malhaDaGrama;
        public Material materialDaGrama;

        // (os caminhos dos assets, para a cena antiga sem o menu "Pôr a mata": só no Editor; a cena não entra no build)
        const string CaminhoDoCatalogo = "Assets/_Game/Art/Floresta/VegetacaoDaMata.asset";
        const string CaminhoDoChaoDaMata = "Assets/_Game/Art/Mundo/Chao.mat";
        const string CaminhoDaMalhaDaGrama = "Assets/_Game/Art/Floresta/Malhas/GramaTufo.asset";
        const string CaminhoDaGrama = "Assets/_Game/Art/Floresta/Materiais/Grama_Densa.mat";

        /// <summary>
        /// A mata na moldura (x de -20 a 20, z de 0,5 a 38 da parede de trás). (06/12/2026, as fotos do teste) O chão da mata
        /// começava a 4 m da parede: a faixa de grama de teste entre a casa e a mata fazia uma emenda reta no meio da vista
        /// de quem sai pelos fundos. Agora ele encosta na casa (as árvores e a colheita ficam onde estavam).
        /// </summary>
        static readonly Rect AreaDaMata = new Rect(-20f, 0.5f, 40f, 37.5f);
        static readonly Vector2 MeioDaClareira = new Vector2(2f, 18f);
        const float RaioDaClareira = 4.5f, RaioDaGramaDaMata = 30f;

        // a trilha: da porta dos fundos até a clareira, atravessando, e até o fundo (o ponto 1 é a entrada da mata do F1)
        static readonly Vector2[] TrilhaDaMata =
        {
            new Vector2(0f, 0.5f), new Vector2(0f, 4f), new Vector2(1.5f, 10f), new Vector2(2f, 18f), new Vector2(3.5f, 22.5f), new Vector2(1f, 30f), new Vector2(-2f, 38f),
        };

        // os 10 pinheiros da mata (fora da clareira, da trilha e dos troncos): a espécie, o x e o z na moldura e a escala
        static readonly (EspecieDaArvore especie, float x, float z, float escala)[] ArvoresDaMata =
        {
            (EspecieDaArvore.PinheiroAlto2, -12f, 8f, 1f),
            (EspecieDaArvore.PinheiroMedio2, -6f, 14f, 1f),
            (EspecieDaArvore.PinheiroAlto4, -13f, 22f, 1.05f),
            (EspecieDaArvore.PinheiroMedio4, -4f, 28f, 1f),
            (EspecieDaArvore.PinheiroAlto5, 5f, 31f, 0.95f),
            (EspecieDaArvore.PinheiroMedio5, 12f, 24f, 1f),
            (EspecieDaArvore.PinheiroAlto1, 13f, 11f, 1f),
            (EspecieDaArvore.PinheiroPequeno2, 7f, 7f, 1f),
            (EspecieDaArvore.PinheiroMedio1, -9f, 32f, 1.1f),
            (EspecieDaArvore.PinheiroPequeno4, 10f, 33f, 1f),
        };

        // os 3 troncos caídos: qual (0 o de 6 m, 1 o de 4,5 m), o meio na moldura e o giro (graus, somado ao da casa)
        static readonly (int qual, float x, float z, float giro)[] TroncosDaMata =
        {
            (0, -7f, 20f, 15f),
            (1, 8f, 26f, -40f),
            (1, -2f, 9f, 75f),
        };
        // (06/12/2026, à noite) a toca do guaxinim, o toco oco em pé de 3,55 m: o x e o z na moldura e o giro (graus, somado
        // ao da casa). Longe da trilha, da clareira, dos troncos e dos pinheiros (a mais de 6 m de cada), na beira esquerda da
        // mata, com a boca virada para a trilha (o +x da moldura; o giro conta a partir da boca, onde quer que ela esteja na
        // malha: na Unity ela saiu no -Z, não no +Z que o Blender anotou)
        static readonly Vector3 TocaDaMata = new Vector3(-15f, 15f, 90f);
        // as medidas do contrato, se o catálogo não trouxer (o comprimento e o raio)
        static readonly Vector2[] MedidasDosTroncos = { new Vector2(6f, 0.32f), new Vector2(4.5f, 0.28f) };

        // os cachos nos troncos: o tronco, onde ao longo do eixo (m, do meio), o lado (0 em cima; 1 o lado +Z do tronco; -1
        // o -Z) e, em cima, o quanto deita em volta do eixo (graus). A 0,4 m ou mais um do outro (as chaves de 0,25 m)
        static readonly (int tronco, float s, int lado, float deita)[] CachosDaMata =
        {
            (0, -2.3f, 0, -10f), (0, -1.4f, 1, 0f), (0, -0.5f, 0, 15f), (0, 0.6f, -1, 0f), (0, 1.7f, 0, 0f),
            (1, -1.6f, -1, 0f), (1, -0.6f, 0, -12f), (1, 0.4f, 1, 0f), (1, 1.4f, 0, 10f),
            (2, -1.2f, 0, 8f), (2, -0.1f, 1, 0f), (2, 1.1f, 0, -10f),
        };

        // os cogumelos do chão na volta dos troncos: o tronco, onde ao longo do eixo, o lado e a distância do eixo (m), e o
        // tipo (0 a Amanita, 1 o Boletus, 2 a Macrolepiota)
        static readonly (int tronco, float s, int lado, float d, int tipo)[] CogumelosDaMata =
        {
            (0, -2.0f, -1, 0.75f, 0), (0, 1.1f, 1, 0.7f, 1), (0, 2.6f, -1, 0.9f, 2),
            (1, 1.0f, -1, 0.7f, 0), (1, -1.1f, 1, 0.7f, 1), (1, 0.1f, -1, 1.0f, 2),
            (2, 0.6f, 1, 0.7f, 0), (2, -0.7f, -1, 0.75f, 1),
        };

        // os 10 pés de mirtilo: 6 na borda da mata do lado da casa, 4 na volta da clareira
        static readonly Vector2[] MirtilosDaMata =
        {
            new Vector2(-15f, 5.5f), new Vector2(-10.5f, 6.5f), new Vector2(-5f, 5.2f), new Vector2(4.5f, 6f), new Vector2(10.5f, 5.8f), new Vector2(15.5f, 6.6f),
            new Vector2(7.2f, 18.9f), new Vector2(-2.06f, 21.4f), new Vector2(-2.98f, 16.19f), new Vector2(6.06f, 14.6f),
        };

        /// <summary>O chão da mata (as máscaras das camadas e da grama).</summary>
        public ChaoDaMataDoTeste ChaoDaMata { get; private set; }
        /// <summary>As folhas, o mato e as flores (null sem o catálogo).</summary>
        public CamadasDoChao Camadas { get; private set; }
        /// <summary>A grama densa do jogo na clareira (null sem a malha ou o material).</summary>
        public GramaDensa GramaDaMata { get; private set; }
        /// <summary>O desenho e os gatilhos da colheita (null sem o catálogo).</summary>
        public ColheitaNaTela ColheitaDaMata { get; private set; }
        /// <summary>A toca do guaxinim (null sem a malha no catálogo).</summary>
        public Transform TocaDoGuaxinim { get; private set; }
        /// <summary>O chão na frente da boca da toca, no mundo (de onde um guaxinim sairia).</summary>
        public Vector3 BocaDaToca { get; private set; }
        /// <summary>Para onde a boca da toca olha (no chão, de comprimento 1).</summary>
        public Vector3 ForaDaToca
        {
            get
            {
                if (TocaDoGuaxinim == null) return Vector3.forward;
                var d = BocaDaToca - TocaDoGuaxinim.position;
                d.y = 0f;
                return d.sqrMagnitude > 1e-4f ? d.normalized : TocaDoGuaxinim.forward;
            }
        }
        /// <summary>Os pinheiros da mata pedidos ao PlantarParaTeste (os 10, se a mata está ligada).</summary>
        public int PinheirosDaMata { get; private set; }
        /// <summary>A vegetação da mata está sendo desenhada (o F1 desliga, para comparar o FPS).</summary>
        public bool MataLigada { get; private set; } = true;
        /// <summary>O vento parado (o teste do piscar); só vale quando a cena escreve o vento (sem o Lakewood).</summary>
        public bool VentoCalmo { get; set; }

        /// <summary>O teste do piscar: as folhas no plano do chão (sem subir, sem degrau), para comparar.</summary>
        public bool SemCorrecao
        {
            get => Camadas != null && Camadas.semCorrecao;
            set { if (Camadas != null) Camadas.semCorrecao = value; }
        }

        Transform _mata;
        readonly List<(Vector3 pe, Quaternion giro, float comprimento, float raio)> _troncosPostos = new List<(Vector3, Quaternion, float, float)>();
        readonly List<PontoDeColheita> _pontosDaMata = new List<PontoDeColheita>();
        int _versaoDosGraficos = int.MinValue;
        bool _ventoEscrito, _colheitaRegistrada, _faunaDoCliente;
        static readonly int VentoDaMataId = Shader.PropertyToID("_ZccVento");

        /// <summary>Um ponto da mata (x para o lado, z para longe da parede de trás) no mundo, no chão da casa.</summary>
        Vector3 Atras(float x, float z) => Casa.TransformPoint(new Vector3(x, 0f, Planta.D / 2f + z));

        // ------------------------------------------------------------------ o que falta (cena montada antes da mata)

        // a cena montada antes de 06/12 não tem os campos da mata: no Editor, eles vêm dos assets (o menu "Pôr a mata na
        // cena do teste do E" grava de vez)
        void CarregarOQueFaltaDaMata()
        {
#if UNITY_EDITOR
            if (vegetacao == null) vegetacao = UnityEditor.AssetDatabase.LoadAssetAtPath<VegetacaoDaMata>(CaminhoDoCatalogo);
            if (materialDoChaoDaMata == null) materialDoChaoDaMata = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(CaminhoDoChaoDaMata);
            if (malhaDaGrama == null) malhaDaGrama = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(CaminhoDaMalhaDaGrama);
            if (materialDaGrama == null) materialDaGrama = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(CaminhoDaGrama);
#endif
        }

        // ------------------------------------------------------------------ o chão (depois da casa)

        // o objeto da mata e o chão dela (as máscaras): a moldura é a da casa
        void PrepararAMata()
        {
            if (_mata != null) return;
            CarregarOQueFaltaDaMata();
            _mata = new GameObject("A mata do teste").transform;
            _mata.SetParent(_raiz, false);
            _mata.gameObject.layer = 0;
            var chao = _mata.gameObject.AddComponent<ChaoDaMataDoTeste>();
            chao.origem = Casa.TransformPoint(new Vector3(0f, 0f, Planta.D / 2f));
            chao.giro = Casa.eulerAngles.y;
            chao.altura = chao.origem.y;
            chao.area = AreaDaMata;
            chao.clareira = MeioDaClareira;
            chao.raioDaClareira = RaioDaClareira;
            chao.trilha = TrilhaDaMata;
            var arvores = new Vector2[ArvoresDaMata.Length];
            for (int i = 0; i < arvores.Length; i++) arvores[i] = new Vector2(ArvoresDaMata[i].x, ArvoresDaMata[i].z);
            chao.arvores = arvores;
            // as pontas dos troncos na moldura (o X do tronco girado: (cos, -sin) no x e no z)
            var troncos = new Vector4[TroncosDaMata.Length];
            for (int i = 0; i < troncos.Length; i++)
            {
                var (qual, x, z, giro) = TroncosDaMata[i];
                float meio = MedidaDoTronco(qual).x * 0.5f, g = giro * Mathf.Deg2Rad;
                float ax = Mathf.Cos(g) * meio, az = -Mathf.Sin(g) * meio;
                troncos[i] = new Vector4(x - ax, z - az, x + ax, z + az);
            }
            chao.troncos = troncos;
            chao.Ajustar();
            ChaoDaMata = chao;
        }

        /// <summary>
        /// O chão visível (06/12/2026): o cubo do <see cref="PorOChao"/> fica com o colisor e para de ser desenhado; no lugar,
        /// uma malha em grade no plano do topo dele (no espaço do "Chão e casa", que é o da casa): de 2 em 2 m fora da mata, com
        /// o material de sempre (a submalha 0: a frente da casa e as bolinhas do E ficam iguais), e de 1 em 1 m dentro, com o
        /// Chao.shader (a submalha 1, os pesos na cor do vértice). As linhas da grade passam pelas bordas da mata: as duas
        /// partes dividem os vértices da emenda, sem fresta.
        /// </summary>
        void PorOChaoDaMata()
        {
            if (!comAMata) return;
            PrepararAMata();
            var cubo = _raiz.Find("Chão");
            var rendDoCubo = cubo != null ? cubo.GetComponent<MeshRenderer>() : null;
            if (rendDoCubo == null)
            {
                Debug.Log("[Teste do E] Sem o cubo do chão: o chão da mata não saiu.");
                Resumo.Add("o chão da mata NÃO saiu (sem o cubo)");
                return;
            }
            if (materialDoChaoDaMata == null)
                Debug.Log("[Teste do E] Sem o material do chão da mata (Art/Mundo/Chao.mat): a mata fica com o chão de grama (rode o menu Testes > Pôr a mata na cena do teste do E).");
            const float Meio = 70f;
            float z0 = Planta.D / 2f + AreaDaMata.yMin, z1 = Planta.D / 2f + AreaDaMata.yMax;
            var xs = Linhas(-Meio, Meio, AreaDaMata.xMin, AreaDaMata.xMax);
            var zs = Linhas(-Meio, Meio, z0, z1);
            int nx = xs.Count, nz = zs.Count;
            var vertices = new Vector3[nx * nz];
            var normais = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var cores = new Color[vertices.Length];
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int v = j * nx + i;
                var p = new Vector3(xs[i], 0f, zs[j]);
                vertices[v] = p;
                normais[v] = Vector3.up;
                // (o UV do topo do cubo: de 0 a 1 nos 140 m)
                uvs[v] = new Vector2((p.x + Meio) / (2f * Meio), (p.z + Meio) / (2f * Meio));
                bool naMata = p.x >= AreaDaMata.xMin - 0.01f && p.x <= AreaDaMata.xMax + 0.01f && p.z >= z0 - 0.01f && p.z <= z1 + 0.01f;
                if (naMata)
                {
                    var w = _raiz.TransformPoint(p);
                    cores[v] = ChaoDaMata.PesosDoChao(w.x, w.z);
                }
                else cores[v] = Color.white;
            }
            var fora = new List<int>((nx - 1) * (nz - 1) * 6);
            var dentro = new List<int>(4096);
            for (int j = 0; j + 1 < nz; j++)
            for (int i = 0; i + 1 < nx; i++)
            {
                float cx = (xs[i] + xs[i + 1]) * 0.5f, cz = (zs[j] + zs[j + 1]) * 0.5f;
                bool naMata = cx > AreaDaMata.xMin && cx < AreaDaMata.xMax && cz > z0 && cz < z1;
                var lista = naMata && materialDoChaoDaMata != null ? dentro : fora;
                int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                // (no sentido da Unity: a face para cima)
                lista.Add(a); lista.Add(c); lista.Add(b);
                lista.Add(b); lista.Add(c); lista.Add(d);
            }
            var malha = new Mesh { name = "Chão visível (com a mata)" };
            if (vertices.Length > 65000) malha.indexFormat = IndexFormat.UInt32;
            malha.vertices = vertices;
            malha.normals = normais;
            malha.uv = uvs;
            malha.colors = cores;
            malha.subMeshCount = dentro.Count > 0 ? 2 : 1;
            malha.SetTriangles(fora, 0);
            if (dentro.Count > 0) malha.SetTriangles(dentro, 1);
            malha.RecalculateBounds();
            var go = new GameObject("Chão visível");
            go.layer = 0;
            go.transform.SetParent(_raiz, false);
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            var r = go.AddComponent<MeshRenderer>();
            var deFora = rendDoCubo.sharedMaterial;
            r.sharedMaterials = dentro.Count > 0 ? new[] { deFora, materialDoChaoDaMata } : new[] { deFora };
            r.shadowCastingMode = rendDoCubo.shadowCastingMode;
            r.receiveShadows = true;
            go.isStatic = true;
            // o cubo: só o colisor (o NavMesh e os raios), sem desenho (nada de duas superfícies no mesmo plano)
            rendDoCubo.enabled = false;
            Resumo.Add($"o chão da mata ({dentro.Count / 6} quadrados de 1 m com o chão do Lakewood, o resto com a grama de sempre)");
        }

        // as linhas da grade: de 2 em 2 m de "de" a "ate", de 1 em 1 m entre "a" e "b" (que entram exatas), sem linhas a
        // menos de 0,5 m uma da outra
        static List<float> Linhas(float de, float ate, float a, float b)
        {
            var l = new List<float>();
            for (float v = de; v <= ate + 0.001f; v += 2f)
                if (v < a - 0.5f || v > b + 0.5f) l.Add(v);
            int passos = Mathf.Max(1, Mathf.RoundToInt(b - a));
            for (int k = 0; k <= passos; k++) l.Add(Mathf.Lerp(a, b, k / (float)passos));
            l.Sort();
            return l;
        }

        // ------------------------------------------------------------------ os pinheiros (na chamada do machado)

        /// <summary>Os 10 pinheiros da mata, depois dos 5 do machado, na mesma lista do PlantarParaTeste.</summary>
        void AnexarAsArvoresDaMata(List<PlantaDaFloresta> lista)
        {
            PinheirosDaMata = 0;
            if (!comAMata) return;
            for (int i = 0; i < ArvoresDaMata.Length; i++)
            {
                var (especie, x, z, escala) = ArvoresDaMata[i];
                lista.Add(new PlantaDaFloresta { Especie = especie, Posicao = Chao(Atras(x, z)), Giro = (i * 61f + 35f) % 360f, Escala = escala });
                PinheirosDaMata++;
            }
        }

        // ------------------------------------------------------------------ antes do NavMesh: os troncos, a grama e as camadas

        Vector2 MedidaDoTronco(int qual)
        {
            var cat = vegetacao;
            if (cat != null && cat.troncos != null && cat.medidasDosTroncos != null)
            {
                int k = IndiceDoTronco(qual);
                if (k >= 0 && k < cat.medidasDosTroncos.Length && cat.medidasDosTroncos[k].x > 0f && cat.medidasDosTroncos[k].y > 0f)
                    return cat.medidasDosTroncos[k];
            }
            return MedidasDosTroncos[Mathf.Clamp(qual, 0, MedidasDosTroncos.Length - 1)];
        }

        // o tronco do catálogo (o de 6 m é o "_A"; o de 4,5 m, o "_B"; sem os nomes, pela ordem)
        int IndiceDoTronco(int qual)
        {
            var t = vegetacao != null ? vegetacao.troncos : null;
            if (t == null || t.Length == 0) return -1;
            string fim = qual == 0 ? "_A" : "_B";
            for (int k = 0; k < t.Length; k++)
                if (t[k] != null && t[k].name.EndsWith(fim)) return k;
            return Mathf.Clamp(qual, 0, t.Length - 1);
        }

        /// <summary>
        /// A mata antes do NavMesh (06/12/2026): os 3 troncos caídos (a malha do catálogo deitada no X, a casca na submalha 0
        /// e o cerne na 1; a cápsula no X, com o eixo a 0,85 do raio acima do chão, que o NavMesh contorna e o jogador não
        /// atravessa), a grama densa do jogo na clareira e as camadas do chão (as folhas, o mato e as flores).
        /// </summary>
        void PorAMata()
        {
            if (!comAMata)
            {
                Resumo.Add("a mata do teste desligada (comAMata)");
                return;
            }
            PrepararAMata();
            _troncosPostos.Clear();
            int troncos = 0;
            for (int i = 0; i < TroncosDaMata.Length; i++)
            {
                var (qual, x, z, giro) = TroncosDaMata[i];
                var medida = MedidaDoTronco(qual);
                var pe = Atras(x, z);
                var rot = Quaternion.Euler(0f, Casa.eulerAngles.y + giro, 0f);
                _troncosPostos.Add((pe, rot, medida.x, medida.y));
                int k = IndiceDoTronco(qual);
                var malha = k >= 0 ? vegetacao.troncos[k] : null;
                if (malha == null) continue;
                var go = new GameObject("Tronco caído " + (i + 1));
                go.layer = 0;
                go.transform.SetParent(_mata, false);
                go.transform.SetPositionAndRotation(pe, rot);
                go.AddComponent<MeshFilter>().sharedMesh = malha;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = malha.subMeshCount > 1
                    ? new[] { vegetacao.materialDaCasca, vegetacao.materialDoCerne }
                    : new[] { vegetacao.materialDaCasca };
                var capsula = go.AddComponent<CapsuleCollider>();
                capsula.direction = 0;
                capsula.radius = medida.y;
                capsula.height = Mathf.Max(medida.x, medida.y * 2f);
                capsula.center = new Vector3(0f, medida.y * 0.85f, 0f);
                go.isStatic = true;
                troncos++;
            }
            if (troncos == 0) Debug.Log("[Teste do E] Sem os troncos caídos no catálogo da vegetação (rode Zombie City Cleaner > Floresta > Montar a vegetação nova): os cachos não saem.");
            bool toca = PorATocaDoGuaxinim();

            // a grama densa do jogo, só na clareira (ela também escreve os que dobram a grama: o pé do jogador)
            bool comGrama = false;
            if (malhaDaGrama != null && materialDaGrama != null)
            {
                var g = _mata.gameObject.AddComponent<GramaDensa>();
                g.malha = malhaDaGrama;
                g.material = materialDaGrama;
                g.resumoNaTela = false;
                g.densidade = 4f;
                g.alcance = Graficos.Grama(RaioDaGramaDaMata);
                g.Chao = ChaoDaMata;
                GramaDaMata = g;
                comGrama = true;
            }
            // as camadas (as folhas embaixo das copas, o mato em manchas, as flores na clareira)
            int camadas = 0;
            if (vegetacao != null && vegetacao.camadas != null && vegetacao.camadas.Length > 0)
            {
                var c = _mata.gameObject.AddComponent<CamadasDoChao>();
                c.catalogo = vegetacao;
                c.resumoNaTela = false;
                Graficos.Rasteiras(c);
                c.Chao = ChaoDaMata;
                Camadas = c;
                camadas = vegetacao.camadas.Length;
            }
            else Debug.Log("[Teste do E] Sem as camadas no catálogo da vegetação: a mata sai sem as folhas, o mato e as flores.");
            _versaoDosGraficos = int.MinValue;
            Resumo.Add($"a mata do teste atrás da casa: {PinheirosDaMata} pinheiros (além dos do machado), {troncos} troncos caídos, "
                       + (toca ? "a toca do guaxinim, " : "sem a toca, ")
                       + (comGrama ? "a grama na clareira, " : "sem a grama, ") + $"{camadas} camada(s) no chão");
        }

        /// <summary>
        /// A toca do guaxinim (06/12/2026, à noite; o Cracked Tree Trunk refeito no Blender/Vegetacao/toca.py): o toco oco em
        /// pé, antes do NavMesh (o colisor entra no assado). As duas malhas num LODGroup (a de perto até uns 25 m na tela de
        /// 3ª pessoa, a de longe até uns 200 m) e o colisor não convexo pela malha simples do FBX (196 triângulos, não
        /// desenhada): o jogador entra só na boca, e a bala para nas rachaduras (o colisor fecha as frestas).
        /// </summary>
        bool PorATocaDoGuaxinim()
        {
            TocaDoGuaxinim = null;
            var cat = vegetacao;
            if (cat == null || cat.toca == null)
            {
                Debug.Log("[Teste do E] Sem a toca do guaxinim no catálogo da vegetação (rode Zombie City Cleaner > Floresta > Montar a vegetação nova).");
                return false;
            }
            var go = new GameObject("Toca do guaxinim");
            go.layer = 0;
            go.transform.SetParent(_mata, false);
            // o rumo da boca na malha (graus em volta do Y, 0 no +Z): o giro põe a boca no rumo pedido
            float rumoDaBoca = Mathf.Atan2(cat.bocaDaToca.x, cat.bocaDaToca.z) * Mathf.Rad2Deg;
            go.transform.SetPositionAndRotation(Chao(Atras(TocaDaMata.x, TocaDaMata.y)), Quaternion.Euler(0f, Casa.eulerAngles.y + TocaDaMata.z - rumoDaBoca, 0f));

            Renderer Parte(string nome, Mesh malha)
            {
                var p = new GameObject(nome);
                p.layer = 0;
                p.transform.SetParent(go.transform, false);
                p.AddComponent<MeshFilter>().sharedMesh = malha;
                var r = p.AddComponent<MeshRenderer>();
                r.sharedMaterial = cat.materialDaToca;
                p.isStatic = true;
                return r;
            }
            var perto = Parte("De perto", cat.toca);
            if (cat.tocaDeLonge != null)
            {
                var longe = Parte("De longe", cat.tocaDeLonge);
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.12f, new[] { perto }), new LOD(0.015f, new[] { longe }) });
                lod.RecalculateBounds();
            }
            var colisor = go.AddComponent<MeshCollider>();
            colisor.sharedMesh = cat.colisorDaToca != null ? cat.colisorDaToca : cat.toca;
            colisor.convex = false;
            go.isStatic = true;
            TocaDoGuaxinim = go.transform;
            BocaDaToca = go.transform.TransformPoint(cat.bocaDaToca);
            return true;
        }

        // ------------------------------------------------------------------ depois do NavMesh: o que se colhe

        /// <summary>
        /// Os mirtilos e os cogumelos (06/12/2026), em todas as máquinas, com os mesmos pontos: os 10 pés de mirtilo, os 12
        /// cachos nos troncos (em cima, com o +Y na normal e o X no eixo; dos lados, com o +Z na normal e o +Y para cima) e os 8
        /// cogumelos do chão (3 Amanitas, 3 Boletus e 2 Macrolepiotas) perto dos troncos. Os giros e as escalas vêm de um
        /// sorteio com a semente fixa. Registrados no <see cref="ColheitaDoMundo"/> (tirados no OnDestroy), desenhados pelo
        /// <see cref="ColheitaNaTela"/>.
        /// </summary>
        void PorAColheitaDaMata()
        {
            if (!comAMata) return;
            var cat = vegetacao;
            if (cat == null)
            {
                Debug.Log("[Teste do E] Sem o catálogo da vegetação: nada para colher na mata.");
                Resumo.Add("os mirtilos e os cogumelos NÃO saíram (sem o catálogo)");
                return;
            }
            var rnd = new System.Random(0x0612_2026);
            float Entre(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            _pontosDaMata.Clear();
            var chaves = new HashSet<uint>();
            int repetidos = 0;
            void Por(TipoDeColheita tipo, Vector3 posicao, Quaternion giro, float escala, int variacao)
            {
                uint chave = ChaveDaColheita.De(posicao);
                if (!chaves.Add(chave))
                {
                    repetidos++;
                    return;
                }
                _pontosDaMata.Add(new PontoDeColheita { chave = chave, tipo = tipo, posicao = posicao, giro = giro, escala = escala, variacao = variacao });
            }

            // os mirtilos (o A e o B alternados). Um pouco maiores que o modelo (de 0,5 a 0,85 m): no tamanho real, com a
            // câmera de 3ª pessoa a uns 3 m, eles liam como uma touceira no chão, não como um arbusto
            int mirtilos = 0, nm = cat.mirtilos != null ? cat.mirtilos.Length : 0;
            for (int i = 0; i < MirtilosDaMata.Length && nm > 0; i++)
            {
                var m = MirtilosDaMata[i];
                Por(TipoDeColheita.Mirtilo, Atras(m.x, m.y), Quaternion.Euler(0f, Entre(0f, 360f), 0f), Entre(1.1f, 1.4f), i % nm);
                mirtilos++;
            }

            // os cachos nos troncos
            int cachos = 0, nTopo = cat.cachosDoTopo != null ? cat.cachosDoTopo.Length : 0, nLado = cat.cachosDoLado != null ? cat.cachosDoLado.Length : 0;
            int qualTopo = 0, qualLado = 0;
            bool comTroncos = cat.troncos != null && cat.troncos.Length > 0;
            for (int i = 0; i < CachosDaMata.Length && comTroncos; i++)
            {
                var (t, s, lado, deita) = CachosDaMata[i];
                if (t >= _troncosPostos.Count) continue;
                var (pe, giroT, _, raio) = _troncosPostos[t];
                var eixo = giroT * Vector3.right;
                var noEixo = pe + eixo * s + Vector3.up * (raio * 0.85f);
                if (lado == 0)
                {
                    if (nTopo == 0) continue;
                    // em cima: o +Y na normal (deitada em volta do eixo), o X ao longo do tronco; feitos para o raio de 0,30
                    var giro = Quaternion.AngleAxis(deita, eixo) * giroT;
                    var normal = giro * Vector3.up;
                    Por(TipoDeColheita.CachoDoTronco, noEixo + normal * raio, giro, raio / 0.30f * Entre(0.9f, 1.1f), qualTopo++ % nTopo);
                }
                else
                {
                    if (nLado == 0) continue;
                    // do lado: o +Z na normal (no plano), o +Y para cima, o X ao longo do tronco (do outro lado, virado)
                    var giro = lado > 0 ? giroT : giroT * Quaternion.Euler(0f, 180f, 0f);
                    var normal = giro * Vector3.forward;
                    Por(TipoDeColheita.CachoDoTronco, noEixo + normal * raio, giro, Entre(0.9f, 1.1f), nTopo + qualLado++ % nLado);
                }
                cachos++;
            }

            // os cogumelos do chão na volta dos troncos
            int amanitas = 0, doChao = 0;
            int nAmanita = cat.amanitas != null ? cat.amanitas.Length : 0;
            int qualAmanita = 0, qualBoletus = 0, qualMacro = 0;
            for (int i = 0; i < CogumelosDaMata.Length; i++)
            {
                var (t, s, lado, d, tipo) = CogumelosDaMata[i];
                if (t >= _troncosPostos.Count) continue;
                var (pe, giroT, _, _) = _troncosPostos[t];
                var lugar = pe + giroT * Vector3.right * s + giroT * Vector3.forward * (lado * d);
                var giro = Quaternion.Euler(Entre(-6f, 6f), Entre(0f, 360f), Entre(-6f, 6f));
                float escala = Entre(0.9f, 1.25f);
                if (tipo == 0)
                {
                    if (nAmanita == 0) continue;
                    Por(TipoDeColheita.Amanita, lugar, giro, escala, qualAmanita++ % nAmanita);
                    amanitas++;
                }
                else
                {
                    int v = tipo == 1 ? CogumeloDoChao(cat, "Boletus", qualBoletus++) : CogumeloDoChao(cat, "Macrolepiota", qualMacro++);
                    if (v < 0) continue;
                    Por(TipoDeColheita.CogumeloDoChao, lugar, giro, escala, v);
                    doChao++;
                }
            }
            if (repetidos > 0) Debug.Log($"[Teste do E] {repetidos} ponto(s) da colheita com a chave de outro (a menos de 0,25 m): ficaram de fora.");

            ColheitaDoMundo.Registrar(this, _pontosDaMata);
            _colheitaRegistrada = true;
            // o desenho e os gatilhos do E (o catálogo antes de ligar)
            var tela = new GameObject("A colheita da mata");
            tela.SetActive(false);
            tela.transform.SetParent(_mata != null ? _mata : transform, false);
            ColheitaDaMata = tela.AddComponent<ColheitaNaTela>();
            ColheitaDaMata.catalogo = cat;
            QualidadeNaColheita();
            tela.SetActive(MataLigada);
            Resumo.Add($"para colher: {mirtilos} pés de mirtilo, {cachos} cachos nos troncos, {amanitas} Amanitas e {doChao} cogumelos do chão (segure E)");
        }

        // o índice do n-ésimo cogumelo do chão com o nome (o Boletus, a Macrolepiota), em volta; sem nenhum, qualquer um
        static int CogumeloDoChao(VegetacaoDaMata cat, string nome, int n)
        {
            var l = cat.cogumelosDoChao;
            if (l == null || l.Length == 0) return -1;
            int quantos = 0;
            foreach (var m in l) if (m != null && m.name.Contains(nome)) quantos++;
            if (quantos == 0) return n % l.Length;
            int qual = n % quantos;
            for (int k = 0; k < l.Length; k++)
                if (l[k] != null && l[k].name.Contains(nome) && qual-- == 0) return k;
            return 0;
        }

        // ------------------------------------------------------------------ a cada quadro: o vento, a qualidade e o carro

        void Update()
        {
            if (_mata == null) return;
            // o vento: sem o Lakewood e sem a floresta do mundo (que escrevem o dele), o da cena (a conta do
            // LakewoodNaCena.DesenharPlantas); calmo, parado
            if (FlorestaDoMundo.Instancia == null && LakewoodNaCena.Instancia == null)
            {
                if (VentoCalmo) Shader.SetGlobalVector(VentoDaMataId, Vector4.zero);
                else
                {
                    float t = Time.time;
                    float giro = Mathf.Sin(t * 0.031f) * 35f + Mathf.Sin(t * 0.087f + 1.3f) * 12f;
                    var dir = (Vector2)(Quaternion.Euler(0f, 0f, giro) * new Vector2(0.92f, 0.38f).normalized);
                    float rajada = Mathf.Clamp(Mathf.Sin(t * 0.37f) * 0.6f + Mathf.Sin(t * 0.83f + 1.1f) * 0.4f + Mathf.Sin(t * 2.3f) * 0.15f, -1f, 1f);
                    Shader.SetGlobalVector(VentoDaMataId, new Vector4(dir.x, dir.y, 0.22f * (1f + 0.35f * rajada) * (1f + 2.2f * Tempo.Vento), rajada));
                }
                _ventoEscrito = true;
            }
            // a qualidade gráfica (só quando muda)
            if (_versaoDosGraficos != Graficos.Versao)
            {
                _versaoDosGraficos = Graficos.Versao;
                if (Camadas != null) Graficos.Rasteiras(Camadas);
                if (GramaDaMata != null) GramaDaMata.alcance = Graficos.Grama(RaioDaGramaDaMata);
                QualidadeNaColheita();
            }
            // no carro, as folhas e os cogumelos só perto
            if (Camadas != null || ColheitaDaMata != null)
            {
                var j = JogadorRede.Local;
                bool noCarro = j != null && j.CarroEmQueEsta != null;
                if (Camadas != null && Camadas.soPerto != noCarro) Camadas.soPerto = noCarro;
                if (ColheitaDaMata != null && ColheitaDaMata.soPerto != noCarro) ColheitaDaMata.soPerto = noCarro;
            }
            if (_colheitaRegistrada) FaunaNoCliente();
        }

        /// <summary>
        /// (06/12/2026, a revisão da Docs/31-A-Vegetacao-Nova.md) A fauna também no cliente da cena do teste: o PorAFauna só roda
        /// no anfitrião (o cliente sai do Start antes, sem a rede de servidor), e a <see cref="VigiaDaFauna"/> só a cria com o
        /// mundo sorteado ou o Lakewood. Sem ela, o cliente não sabia o que foi colhido (o FaunaDoMundo.Colhido era sempre
        /// falso): o pé pelado no anfitrião continuava com os frutos e a linha do E no cliente. Como a vigia faz no Lakewood:
        /// conectado como cliente, a fauna nasce nesta cena (com a vigia desligada, que a desfaria aqui; o OnDestroy da cena
        /// a religa); sem a rede, ela sai. Ela pede a lista dos colhidos ao anfitrião (FaunaDoMundo.Colheita.cs).
        /// </summary>
        void FaunaNoCliente()
        {
            var nm = NetworkManager.Singleton;
            bool cliente = nm != null && nm.IsListening && nm.IsConnectedClient && !nm.IsServer;
            if (cliente && FaunaDoMundo.Instancia == null)
            {
                if (_vigia == null) _vigia = FindAnyObjectByType<VigiaDaFauna>();
                if (_vigia != null) _vigia.enabled = false;
                FaunaDoMundo.Criar(gameObject.scene);
                _faunaDoCliente = true;
                Debug.Log("[Teste do E] A fauna ligada no cliente (a colheita: a lista dos colhidos vem do anfitrião).");
            }
            else if (!cliente && _faunaDoCliente)
            {
                _faunaDoCliente = false;
                if (FaunaDoMundo.Instancia != null) Destroy(FaunaDoMundo.Instancia.gameObject);
            }
        }

        /// <summary>
        /// A colheita pela qualidade gráfica (06/12/2026, a revisão da Docs/31-A-Vegetacao-Nova.md): os pés de mirtilo e os
        /// cogumelos encolhem com o fator de alcance das rasteiras (<see cref="Graficos.Rasteiras()"/>; os arbustos nunca
        /// abaixo de 30 m, os cogumelos de 15 m), e a sombra dos arbustos fica em 15 m na Média e sai na Baixa (o PC fraco
        /// não paga o mesmo que a Ultra). Na criação da colheita (que vem depois do NavMesh) e quando a qualidade muda.
        /// </summary>
        void QualidadeNaColheita()
        {
            if (ColheitaDaMata == null) return;
            float f = Graficos.Rasteiras().x;
            ColheitaDaMata.alcanceDosArbustos = Mathf.Max(30f, ColheitaNaTela.ArbustosNaAlta * f);
            ColheitaDaMata.alcanceDosCogumelos = Mathf.Max(15f, ColheitaNaTela.CogumelosNaAlta * f);
            ColheitaDaMata.alcanceDaSombra = Graficos.Qualidade == 0 ? 0f : Graficos.Qualidade == 1 ? 15f : ColheitaNaTela.SombraNaAlta;
        }

        // (do OnDestroy) os pontos da colheita saem da lista, e o vento que a cena escrevia para
        void SairDaMata()
        {
            if (_colheitaRegistrada) ColheitaDoMundo.Remover(this);
            _colheitaRegistrada = false;
            if (_ventoEscrito && FlorestaDoMundo.Instancia == null && LakewoodNaCena.Instancia == null)
                Shader.SetGlobalVector(VentoDaMataId, Vector4.zero);
            _ventoEscrito = false;
        }

        // ------------------------------------------------------------------ o F1

        /// <summary>
        /// Onde ficar para ver a mata (o F1): 0 na entrada da trilha, olhando para a mata; 1 na frente do primeiro pé de
        /// mirtilo; 2 do lado do tronco grande, olhando para os cachos e os cogumelos. Falso sem a mata.
        /// </summary>
        public bool LugarNaMata(int qual, out Vector3 onde, out float giro)
        {
            onde = default;
            giro = 0f;
            if (_mata == null || Casa == null) return false;
            float casa = Casa.eulerAngles.y;
            switch (qual)
            {
                case 1:
                {
                    var m = MirtilosDaMata[1];
                    onde = Atras(m.x, m.y - 1.6f);
                    giro = casa;
                    return true;
                }
                case 2:
                {
                    if (_troncosPostos.Count == 0) return false;
                    var (pe, giroT, _, _) = _troncosPostos[0];
                    // do lado -Z (o da casa), a 2 m do eixo, olhando para ele
                    onde = pe - giroT * Vector3.forward * 2f;
                    var olhar = pe - onde;
                    giro = Quaternion.LookRotation(new Vector3(olhar.x, 0f, olhar.z)).eulerAngles.y;
                    return true;
                }
                case 3:
                {
                    // (06/12/2026, à noite) a toca do guaxinim: 4 m na frente da boca, olhando para ela
                    if (TocaDoGuaxinim == null) return false;
                    onde = BocaDaToca + ForaDaToca * 4f;
                    var olhar = BocaDaToca - onde;
                    giro = Quaternion.LookRotation(new Vector3(olhar.x, 0f, olhar.z)).eulerAngles.y;
                    return true;
                }
                default:
                    onde = Atras(TrilhaDaMata[1].x, TrilhaDaMata[1].y - 1.5f);
                    giro = casa;
                    return true;
            }
        }

        /// <summary>Liga ou desliga o desenho da vegetação da mata (as camadas, a grama e a colheita), para comparar o FPS.</summary>
        public void LigarAMata(bool ligada)
        {
            MataLigada = ligada;
            if (Camadas != null) Camadas.enabled = ligada;
            if (GramaDaMata != null) GramaDaMata.enabled = ligada;
            if (ColheitaDaMata != null) ColheitaDaMata.gameObject.SetActive(ligada);
        }

        /// <summary>Os números da mata para o F1 (null sem a mata).</summary>
        public string ResumoDaMata()
        {
            if (_mata == null) return null;
            // desligadas, as camadas e a grama não refazem as contas (ficariam as do último quadro ligado)
            if (!MataLigada) return $"mata DESLIGADA ({FaunaDoMundo.QuantosColhidos} colhidos)";
            string t = "mata: ";
            if (Camadas != null)
            {
                t += $"{Camadas.Instancias} peças no chão ({Camadas.Lotes} lotes, {Camadas.Celulas} células";
                for (int k = 0; k < Camadas.Camadas; k++)
                    t += $"; {(vegetacao != null && k < vegetacao.camadas.Length && vegetacao.camadas[k] != null ? vegetacao.camadas[k].nome : "camada " + k)} {Camadas.InstanciasDaCamada(k)} até {Camadas.AlcanceDaCamada(k):0} m";
                t += ")";
            }
            else t += "sem as camadas";
            if (GramaDaMata != null) t += $", grama {GramaDaMata.Tufos}";
            if (ColheitaDaMata != null) t += $", colheita {ColheitaDaMata.Desenhados} desenhados e {ColheitaDaMata.Gatilhos} gatilhos";
            t += $", {FaunaDoMundo.QuantosColhidos} colhidos";
            if (SemCorrecao) t += ", folhas SEM a correção";
            if (VentoCalmo) t += ", vento calmo";
            return t;
        }
    }
}
