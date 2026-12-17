using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.Vehicles;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// A cena do Condado de Lakewood (Plano_Lakewood, Etapas 1 e 2, 08/11/2026): o <see cref="MapaDeLakewood"/> no chão,
    /// montado aqui na hora, separado da cena Mundo (o mundo sorteado continua lá).
    ///  - os 16 setores (4 × 4, de 3 × 2,5 km) como objetos, e dentro deles o terreno em blocos de 64 m em volta da câmera
    ///    (2 m entre os pontos até 120 m, 4 m até 220 m, 8 m até 360 m e 16 m além), montados em outra thread, com a colisão
    ///    perto do jogador e do carro;
    ///  - sem a neblina (<see cref="AmbienteDoDia.SemNeblina"/>), o relevo de longe de cada setor (em cores sólidas) e a
    ///    câmera até 16 km;
    ///  - a água do reservatório, dos lagos e dos rios, a hidrelétrica (<see cref="UsinaDeLakewood"/>, a Etapa 4: a
    ///    barragem, a casa de força, o pátio, a subestação e as torres, com a colisão), as estradas com as pontes (as de
    ///    acesso da usina; a rede é a Etapa 5) e a parede invisível na borda do mapa;
    ///  - a floresta nova (09/11/2026, o Plano_Floresta.md, "A floresta nova no Lakewood"): os pinheiros leves de cada
    ///    bloco (<see cref="ChaoDeLakewood.Plantas"/>), como objetos com os LODs perto da câmera (o GPU Resident Drawer: o
    ///    cross-fade, a sombra e o culling, como na cena de floresta) e, mais longe, só os cartazes deles, em instâncias; a
    ///    grama densa (<see cref="GramaDensa"/>) e a tabela das sombras da floresta (<see cref="Graficos.TabelaDaFloresta"/>);
    ///  - o carro, posto pelo anfitrião ao lado da partida.
    /// </summary>
    public partial class LakewoodNaCena : MonoBehaviour
    {
        public MapaDeLakewood mapa;
        public Material materialDoChao, materialDaAgua, materialDaCidade;
        [Tooltip("O relevo de longe, com a cor nos vértices (ZombieCityCleaner/RelevoDeLonge).")] public Material materialDeLonge;
        [Header("A floresta (o Plano_Floresta)")]
        [Tooltip("Os pinheiros leves com os LODs (os prefabs do gerador), na ordem das espécies PinheiroAlto1 em diante: o "
                 + "alto, o médio e o pequeno, 5 de cada.")]
        public GameObject[] pinheiros;
        [Tooltip("A malha do tufo e o material da grama densa (o GeradorDeGrama).")] public Mesh malhaDaGrama;
        public Material materialDaGrama;
        // (11/12/2026, a Parte C, lote 1: o C3) o milharal (o MilharalDoMundo): o menu "Docs 33: o milho na cena" põe
        [Tooltip("As 6 malhas do milho (Milho_A, Milho_A_Longe1, Milho_A_Longe2, Milho_B, Milho_B_Longe1, Milho_B_Longe2); sem "
                 + "elas, o milharal usa o pé do KitDaFazenda.")]
        public Mesh[] malhasDoMilho;
        [Tooltip("O material do milho (o da vegetação, o mesmo da floresta).")] public Material materialDoMilho;
        [Tooltip("Quanto tempo (ms) os pinheiros podem tomar por quadro para virar objeto (16/11/2026: antes, até 600 de uma vez; "
                 + "um bloco pode ficar pela metade, com os cartazes nos que faltam).")]
        public float msDosPinheirosPorQuadro = 1.5f;
        [Tooltip("Quantos pinheiros de cada modelo ficam de reserva, já criados e desligados (feitos no tempo que sobra nos quadros).")]
        public int reservaDePinheiros = 40;
        // a capacidade da hierarquia dos pinheiros (4 transforms cada; perto de 10 mil na mata da Ultra)
        const int CapacidadeDosPinheiros = 65536;
        [Header("A hidrelétrica (Etapa 4)")]
        [Tooltip("O material das peças da usina: o abandono pela altura do objeto (AbandonoDosObjetos), com a origem no chão de cada uma.")]
        public Material materialDaUsina;
        [Tooltip("Os carros abandonados do Cidade_Rua.fbx, na ordem de ModelosDaEstrada.NomesDosCarros.")] public Mesh[] carrosParados;
        [Tooltip("A barreira de concreto do Cidade_Rua.fbx (o posto de controle da crista).")] public Mesh barreira;
        [Tooltip("O carro que se dirige, posto pelo anfitrião ao lado da partida.")] public GameObject carro;
        public Vector3 lugarDoCarro;
        public float giroDoCarro;
        public Vector3 partida;

        [Header("Até onde (m)")]
        /// <summary>Até onde a câmera vê sem a neblina (o condado inteiro); o Graficos também respeita.</summary>
        public const float FarSemNeblina = 16000f;

        public float raioComNeblina = 200f;
        public float raioSemNeblina = 480f;
        public float plantasComNeblina = 165f, plantasSemNeblina = 480f;
        public float raioDaGrama = 45f;
        [Tooltip("Até onde vão os tufos ralos depois da grama (m), na Alta e na Ultra: a grama parece cobrir o campo.")]
        public float raioDaGramaLonge = 90f;
        public float raioDeColisao = 110f;

        public static LakewoodNaCena Instancia { get; private set; }
        /// <summary>
        /// O chão no espaço do mapa (<see cref="OrigemDeLakewood"/>, 16/11/2026): os dados e as contas do Lakewood. Quem está
        /// no mundo do jogo (a câmera, os jogadores, os bichos) usa o <see cref="ChaoNoMundo"/>.
        /// </summary>
        public ChaoDeLakewood ChaoNoMapa { get; private set; }
        /// <summary>O chão visto do mundo do jogo: as mesmas perguntas, com os pontos do mundo.</summary>
        public ChaoNoMundo ChaoNoMundo { get; private set; }
        // (aqui dentro, tudo é no espaço do mapa; a raiz das peças fica deslocada, e o que vem do mundo é convertido)
        ChaoDeLakewood Chao => ChaoNoMapa;
        public int Blocos => _blocos.Count;
        public int BlocosComColisao { get; private set; }
        public int PlantasNaVista { get; private set; }

        sealed class Bloco
        {
            public Vector2Int Chave;
            public GameObject Objeto;
            public MeshRenderer Desenho;
            public MeshCollider Colisor;
            public Mesh Malha;
            public float Passo = -1f, PassoQuerido, PassoMontando;
            public Task<MalhaDoBloco> Montando;
            public bool QuerColisao;
            // a colisão cozida em outra thread (16/11/2026): a tarefa, e se o colisor já tem a malha de agora
            public Task Cozinhando;
            public bool ColisaoEmDia;
            // a colisão feita na hora enquanto a malha do bloco era cozida em outra thread (17/11/2026: GarantirBloco); sai
            // quando o cozimento chega
            public Mesh MalhaDaHora;
            public Task<(List<PlantaDaFloresta>, Matrix4x4[])> MontandoPlantas;
            public List<PlantaDaFloresta> Plantas;
            // a matriz de cada planta (feita uma vez, na thread: o TRS a cada quadro pesava com a mata cheia)
            public Matrix4x4[] Matrizes;
            // os pinheiros do bloco como objetos (perto da câmera); sem eles, o bloco desenha só os cartazes
            public List<GameObject> Arvores;
            // a próxima planta que vira objeto (o bloco pela metade: as de antes já são objetos)
            public int ProximoPinheiro;
            public float VistoEm;
        }

        readonly Dictionary<Vector2Int, Bloco> _blocos = new Dictionary<Vector2Int, Bloco>();
        readonly List<GameObject> _longe = new List<GameObject>();
        Transform[,] _setores;
        bool _semNeblina, _carroPosto;
        float _farOriginal = 150f, _proximaRevisao;
        Transform _pai;

        // os cartazes de longe: uma lista por pinheiro (a malha e o material do LOD 2 de cada prefab)
        List<Matrix4x4>[] _listas;
        Mesh[] _malhasDosCartazes;
        Material[] _materiaisDosCartazes;
        // os pinheiros que saíram de perto, guardados para voltar (um monte por prefab), e o pai de todos
        Stack<GameObject>[] _guardados;
        Transform _paiDosPinheiros, _reservaDosPinheiros;
        float _raioDosObjetos = -1f;
        GramaDensa _grama;
        // as âncoras do NavMesh (o meio e o raio que precisa da colisão), lidas a cada revisão no anfitrião
        readonly List<(Vector3 centro, float raio)> _ancorasDoNavMesh = new List<(Vector3, float)>();
        readonly List<(Vector2 meio, float raio)> _ancoras = new List<(Vector2, float)>();
        Vector3 _ondeJuntou = Vector3.one * 1e9f;
        float _juntouEm;

        const int PorPedacoDaEstrada = 60;

        void Awake()
        {
            // (06/12/2026) as árvores do teste, sem o mapa: LakewoodNaCena.Teste.cs
            if (_soAsArvores)
            {
                AwakeSoComAsArvores();
                return;
            }
            Instancia = this;
            DasArvores = this;
            // a raiz das peças no lugar do canto do mapa (16/11/2026, OrigemDeLakewood): as peças ficam com as posições locais
            // no espaço do mapa, e o meio do mapa cai na origem do mundo
            _pai = new GameObject("Lakewood (montado na hora)").transform;
            _pai.SetParent(transform, false);
            _pai.position = OrigemDeLakewood.NoMundo(Vector3.zero);
            MobiliaNova.DeslocamentoDasChaves = OrigemDeLakewood.Meio;
            var t0 = Time.realtimeSinceStartup;
            var relevo = new RelevoDeLakewood(mapa);
            PorOLoteDeProva();   // (11/12/2026, a Parte C, lote 1: só no Editor, um Play só; antes do chão, que junta os lotes)
            ChaoNoMapa = new ChaoDeLakewood(mapa, relevo);
            ChaoNoMundo = new ChaoNoMundo(ChaoNoMapa);
            // as alturas do relevo de longe (meio segundo) em outra thread, enquanto o resto monta; o MontarLonge espera
            var chao = Chao;
            var gradeDeLonge = Task.Run(() => chao.AlturaDeLonge(0f, 0f));
            MontarSetores();
            MontarAgua();
            if (mapa.LagoPrincipal() >= 0) ReflexoDaAgua.Instalar(relevo.NivelDosLagos[mapa.LagoPrincipal()]);
            MontarUsina();
            MontarEstradas();
            MontarAsCidades();
            MontarACasaDaPartida();
            // o bunker da comunidade (a etapa 2 do Docs/23): com ele, a partida é a sala de operações (LakewoodNaCena.Bunker.cs)
            FixarOBunker();
            MontarBorda();
            float esperouOLonge = Time.realtimeSinceStartup;
            gradeDeLonge.Wait();
            esperouOLonge = Time.realtimeSinceStartup - esperouOLonge;
            MontarLonge();
            Graficos.TabelaDaFloresta = true;
            PrepararAFloresta();
            // o chão em volta da partida, com a colisão, antes de alguém nascer
            foreach (var chave in BlocosEm(new Vector2(partida.x, partida.z), 140f))
            {
                var b = Novo(chave);
                b.QuerColisao = true;
                b.PassoQuerido = 2f;
                Entregar(b, Chao.Terreno(chave.x, chave.y, 2f), 2f, true);
            }
            // os pinheiros em volta da partida já como objetos (sem eles, os primeiros quadros mostravam os cartazes perto)
            int pinheirosNaPartida = 0;
            foreach (var chave in BlocosEm(new Vector2(partida.x, partida.z), 130f))
            {
                if (!_blocos.TryGetValue(chave, out var b)) b = Novo(chave);
                (b.Plantas, b.Matrizes) = PinheirosDoBloco(Chao, chave);
                pinheirosNaPartida += PorOsPinheiros(b);
            }
            Debug.Log($"[Lakewood] Montado em {Time.realtimeSinceStartup - t0:F1} s: {mapa.setoresX * mapa.setoresZ} setores, {mapa.lagos.Count} lagos, {mapa.ilhas.Count} ilhas, {mapa.rios.Count} rios, {Chao.Estradas.Count} estradas, {pinheirosNaPartida} pinheiros em volta da partida; o relevo de longe: {Chao.ResumoDoLonge.abaixados} vértices abaixados (até {Chao.ResumoDoLonge.maisFundo:F0} m), {Chao.ResumoDoLonge.segundos:F2} s em outra thread, {esperouOLonge:F2} s de espera.");
            // (11/12/2026, a Parte C, lote 1: o C2c) os lugares da Parte C na cena: as peças fora dos lotes, as silhuetas de longe e o farol
            if (GetComponent<LugaresNaCena>() == null) gameObject.AddComponent<LugaresNaCena>();
        }

        void OnDestroy()
        {
            if (_soAsArvores)
            {
                OnDestroySoComAsArvores();
                return;
            }
            if (DasArvores == this) DasArvores = null;
            // as colisões ainda cozinhando leem as malhas: esperam antes delas serem destruídas
            foreach (var b in _blocos.Values)
                if (b.Cozinhando != null && !b.Cozinhando.IsCompleted) b.Cozinhando.Wait(2000);
            if (_paiDosPinheiros != null) Destroy(_paiDosPinheiros.gameObject);   // (na raiz da cena)
            foreach (var o in _obras) if (o.Perto != null) Destroy(o.Perto);   // (cada obra também)
            if (Instancia == this) Instancia = null;
            AmbienteDoDia.SemNeblina = false;
            Graficos.TabelaDaFloresta = false;
            MobiliaNova.DeslocamentoDasChaves = Vector3.zero;
            EsquecerAEpoca();
            LugaresDaParteC.LoteDeProva = null;   // (11/12/2026, a Parte C, lote 1: o lote de prova vale um Play só)
        }

        /// <summary>
        /// (11/12/2026, a Parte C do Docs/33, lote 1) O lote de prova da etapa 1, só no Editor: a chave "ZCC.LoteDeProva" do
        /// PlayerPrefs ("x;z;giro", no mapa; gravada pela ação 4 do F1 Lugares) vira uma casa de 22 × 34 m no fim do
        /// TodosOsLotes. Depois de lida, a chave é apagada: o lote vale UM Play (a cena não recarrega entre as partidas: ele
        /// aparece no próximo Play, e não num Sair → Continuar).
        /// </summary>
        void PorOLoteDeProva()
        {
            LugaresDaParteC.LoteDeProva = null;
#if UNITY_EDITOR
            const string chave = UI.MenuDoDesenvolvedor.ChaveDoLoteDeProva;
            if (!PlayerPrefs.HasKey(chave)) return;
            string texto = PlayerPrefs.GetString(chave, "");
            PlayerPrefs.DeleteKey(chave);
            PlayerPrefs.Save();
            var partes = texto.Split(';');
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            const System.Globalization.NumberStyles estilo = System.Globalization.NumberStyles.Float;
            if (partes.Length < 3 || !float.TryParse(partes[0], estilo, ci, out float x) || !float.TryParse(partes[1], estilo, ci, out float z)
                || !float.TryParse(partes[2], estilo, ci, out float giro))
            {
                Debug.LogWarning($"[Lotes] A chave do lote de prova não serve (\"{texto}\"): apagada.");
                return;
            }
            LugaresDaParteC.LoteDeProva = new LoteDoMapa
            {
                cidade = "Prova", tipo = UsoDoLote.Casa, nome = "", rua = "", meio = new Vector2(x, z), giro = giro,
                largura = 22f, fundo = 34f, semente = 90210,
            };
            // (11/12/2026, o T1: com 18 × 26 m, o do projeto, nenhuma planta de casa cabia (15 × 17 m livres): o lote ficava sem
            // plano e sem casa. Com 22 × 34, 10 de 10 sementes cabem; as casas do asset vão de 12 × 18 a 28 × 43)
            int asset = mapa.lotes != null ? mapa.lotes.Count : 0;
            Debug.LogWarning($"[Lotes] O LOTE DE PROVA está ligado em ({x:F0}; {z:F0}), o índice {asset} (o asset tem {asset}).");
#endif
        }

        /// <summary>O nome do setor onde o ponto do mundo está ("A1" no canto sudoeste).</summary>
        public string SetorDe(Vector3 noMundo) => mapa.NomeDoSetorEm(noMundo.x + OrigemDeLakewood.X, noMundo.z + OrigemDeLakewood.Z);

        /// <summary>O mapa (os dados, no espaço do mapa).</summary>
        public MapaDeLakewood Mapa => mapa;

        // ------------------------------------------------------------------ o que é montado uma vez

        void MontarSetores()
        {
            _setores = new Transform[mapa.setoresX, mapa.setoresZ];
            for (int j = 0; j < mapa.setoresZ; j++)
            for (int i = 0; i < mapa.setoresX; i++)
            {
                var go = new GameObject($"Setor {MapaDeLakewood.NomeDoSetor(i, j)}");
                go.transform.SetParent(_pai, false);
                _setores[i, j] = go.transform;
            }
        }

        Transform PaiDoBloco(Vector2Int chave)
        {
            var canto = ChaoDeLakewood.CantoDoBloco(chave.x, chave.y);
            mapa.SetorDe(canto.x + ChaoDeLakewood.TamanhoDoBloco * 0.5f, canto.y + ChaoDeLakewood.TamanhoDoBloco * 0.5f, out int i, out int j);
            return _setores[i, j];
        }

        GameObject Objeto(string nome, Mesh malha, Material material, Transform pai = null, int camada = 0, bool colisao = false)
        {
            var go = new GameObject(nome) { layer = camada };
            go.transform.SetParent(pai != null ? pai : _pai, false);
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            if (colisao) go.AddComponent<MeshCollider>().sharedMesh = malha;
            go.isStatic = true;
            return go;
        }

        static Mesh ParaMesh(MalhaDoBloco m, string nome)
        {
            var mesh = new Mesh { name = nome };
            m.Para(mesh);
            return mesh;
        }

        void MontarAgua()
        {
            int agua = LayerMask.NameToLayer("Water");
            if (agua < 0) agua = 0;
            for (int l = 0; l < mapa.lagos.Count; l++)
            {
                var m = Chao.AguaDoLago(l);
                if (m != null) Objeto($"Água: {mapa.lagos[l].nome}", ParaMesh(m, "Agua"), materialDaAgua, null, agua);
            }
            for (int r = 0; r < mapa.rios.Count; r++)
            {
                var m = Chao.AguaDoRio(r);
                if (m != null) Objeto($"Rio: {mapa.rios[r].nome}", ParaMesh(m, "Rio"), materialDaAgua, null, agua);
            }
        }

        /// <summary>As peças da hidrelétrica (Etapa 4) e quantas são (para o F1).</summary>
        public int PecasDaUsina { get; private set; }

        // a hidrelétrica: as obras (uma malha por peça, a das torres reaproveitada), a água parada do canal de fuga, os
        // carros abandonados e as barreiras de concreto, com as caixas de colisão do tamanho deles
        void MontarUsina()
        {
            var usina = Chao.Usina;
            if (usina == null || !usina.Tem) return;
            var pai = new GameObject("Hidrelétrica").transform;
            pai.SetParent(_pai, false);
            var material = materialDaUsina != null ? materialDaUsina : materialDaCidade;
            int agua = LayerMask.NameToLayer("Water");
            if (agua < 0) agua = 0;
            var desenhos = new Dictionary<MalhaDeObra, Mesh>();
            var colisoes = new Dictionary<MalhaDeObra, Mesh>();
            GameObject Parado(string nome, Mesh malha, Vector3 onde, Quaternion giro)
            {
                var go = Objeto(nome, malha, material, pai);
                go.transform.SetLocalPositionAndRotation(onde, giro);   // (no espaço do mapa, embaixo da raiz)
                var caixa = go.AddComponent<BoxCollider>();
                caixa.center = malha.bounds.center;
                caixa.size = malha.bounds.size;
                return go;
            }
            foreach (var p in usina.Montar((x, z) => Chao.Altura(x, z)))
            {
                switch (p.Tipo)
                {
                    case TipoDaPecaDaUsina.Agua:
                        Objeto(p.Nome, ParaMesh(p.Agua, "Agua"), materialDaAgua, pai, agua);
                        break;
                    case TipoDaPecaDaUsina.Carro:
                        if (carrosParados != null && p.Carro >= 0 && p.Carro < carrosParados.Length && carrosParados[p.Carro] != null)
                            Parado(p.Nome, carrosParados[p.Carro], p.Posicao, p.Giro);
                        break;
                    case TipoDaPecaDaUsina.Barreira:
                        if (barreira != null) Parado(p.Nome, barreira, p.Posicao, p.Giro);
                        break;
                    default:
                        if (!desenhos.TryGetValue(p.Desenho, out var malha)) desenhos[p.Desenho] = malha = p.Desenho.ParaMesh(p.Nome);
                        var go = Objeto(p.Nome, malha, material, pai);
                        go.transform.SetLocalPositionAndRotation(p.Posicao, p.Giro);
                        if (p.Colisao != null)
                        {
                            if (!colisoes.TryGetValue(p.Colisao, out var col)) colisoes[p.Colisao] = col = p.Colisao.ParaMesh(p.Nome + " (colisão)");
                            go.AddComponent<MeshCollider>().sharedMesh = col;
                        }
                        if (p.ColisaoVazada != null)
                        {
                            // (18/11/2026) a grade: num filho, na camada dela (o tiro e a visão passam)
                            if (!colisoes.TryGetValue(p.ColisaoVazada, out var vazada)) colisoes[p.ColisaoVazada] = vazada = p.ColisaoVazada.ParaMesh(p.Nome + " (grade)");
                            var grade = new GameObject("Grade") { layer = ModelosDaEstrada.CamadaDaGrade };
                            grade.transform.SetParent(go.transform, false);
                            grade.AddComponent<MeshCollider>().sharedMesh = vazada;
                        }
                        break;
                }
                PecasDaUsina++;
            }
        }

        // os pedaços das estradas (com a colisão sempre) e o desenho de cada um: longe dos blocos de perto ele some (o
        // relevo de longe fica abaixo do chão de verdade, e a estrada apareceria boiando por cima dele)
        readonly List<(MeshRenderer r, Bounds b)> _pedacosDasEstradas = new List<(MeshRenderer, Bounds)>();

        void MontarEstradas()
        {
            var pai = new GameObject("Estradas").transform;
            pai.SetParent(_pai, false);
            for (int e = 0; e < Chao.Estradas.Count; e++)
            {
                int n = Chao.Estradas[e].Pontos.Length;
                for (int ini = 0; ini < n - 1; ini += PorPedacoDaEstrada)
                {
                    // o desenho e a colisão à parte (só o asfalto, as muretas, os pilares e o guard-rail: as linhas pintadas e
                    // as saias faziam uns 220 mil triângulos para a física cozinhar)
                    var colisao = new MalhaDeObra();
                    string nome = $"{Chao.Estradas[e].Via.nome} {ini}";
                    var malha = Chao.Pedaco(e, ini, Mathf.Min(n - 1, ini + PorPedacoDaEstrada), colisao).ParaMesh(nome);
                    var go = Objeto($"Estrada: {Chao.Estradas[e].Via.nome} ({ini})", malha, materialDaCidade, pai);
                    go.AddComponent<MeshCollider>().sharedMesh = colisao.ParaMesh(nome + " (colisão)");
                    _pedacosDasEstradas.Add((go.GetComponent<MeshRenderer>(), malha.bounds));
                }
            }
            // os pátios dos cruzamentos, numa malha só
            var patios = Chao.Patios();
            if (patios.Triangulos > 0)
            {
                var malha = patios.ParaMesh("Cruzamentos");
                var go = Objeto("Estradas: os cruzamentos", malha, materialDaCidade, pai, 0, true);
                _pedacosDasEstradas.Add((go.GetComponent<MeshRenderer>(), new Bounds(Vector3.zero, Vector3.one * 1e6f)));
            }
        }

        void MostrarAsEstradas(Vector2 p, float raio)
        {
            foreach (var (r, b) in _pedacosDasEstradas)
            {
                if (r == null) continue;
                float dx = Mathf.Max(0f, Mathf.Max(b.min.x - p.x, p.x - b.max.x)), dz = Mathf.Max(0f, Mathf.Max(b.min.z - p.y, p.y - b.max.z));
                bool ver = dx * dx + dz * dz < (raio + 60f) * (raio + 60f);
                if (r.enabled != ver) r.enabled = ver;
            }
        }

        // a parede invisível na borda do mapa (a borda de verdade, com o que fecha o condado, fica para depois)
        void MontarBorda()
        {
            var borda = new GameObject("Borda do mapa");
            borda.transform.SetParent(_pai, false);
            float w = mapa.largura, c = mapa.comprimento;
            void Parede(Vector3 centro, Vector3 tamanho)
            {
                var go = new GameObject("Parede");
                go.transform.SetParent(borda.transform, false);
                go.transform.localPosition = centro;
                go.AddComponent<BoxCollider>().size = tamanho;
            }
            Parede(new Vector3(-1f, 400f, c * 0.5f), new Vector3(2f, 1200f, c + 4f));
            Parede(new Vector3(w + 1f, 400f, c * 0.5f), new Vector3(2f, 1200f, c + 4f));
            Parede(new Vector3(w * 0.5f, 400f, -1f), new Vector3(w + 4f, 1200f, 2f));
            Parede(new Vector3(w * 0.5f, 400f, c + 1f), new Vector3(w + 4f, 1200f, 2f));
        }

        // o material do relevo de longe: o ChaoDeLonge com as texturas do chão de perto (sem emenda entre os dois)
        Material _materialDeLonge;

        Material MaterialDeLonge()
        {
            if (_materialDeLonge != null) return _materialDeLonge;
            // o material salvo da cena (MontagemDeLakewood.MaterialDoRelevoDeLonge): é ele que leva o shader para a build
            if (materialDeLonge != null && materialDeLonge.shader != null && materialDeLonge.shader.name == "ZombieCityCleaner/ChaoDeLonge")
                return _materialDeLonge = materialDeLonge;
            var shader = Shader.Find("ZombieCityCleaner/ChaoDeLonge");
            if (shader == null || materialDoChao == null) return _materialDeLonge = materialDeLonge != null ? materialDeLonge : materialDaCidade;
            _materialDeLonge = new Material(shader) { name = "Chão de longe" };
            _materialDeLonge.CopyPropertiesFromMaterial(materialDoChao);
            _materialDeLonge.SetColor("_CopaCor", new Color(0.16f, 0.24f, 0.13f));
            return _materialDeLonge;
        }

        void MontarLonge()
        {
            for (int j = 0; j < mapa.setoresZ; j++)
            for (int i = 0; i < mapa.setoresX; i++)
            {
                var go = Objeto($"Longe {MapaDeLakewood.NomeDoSetor(i, j)}", ParaMesh(Chao.Longe(i, j), "Longe"), MaterialDeLonge(), _setores[i, j]);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                _longe.Add(go);
            }
            // (25/11/2026) o pedaço do relevo de longe embaixo do bunker, à parte: só aparece com a câmera longe
            // (EsconderOLongeDoBunker); perto, ele atravessava os andares de baixo (ChaoDeLakewood.LongeDoBunker)
            var doBunker = Chao.LongeDoBunker();
            if (doBunker != null)
            {
                var meio = Chao.Bunker.Meio;
                mapa.SetorDe(meio.x, meio.y, out int si, out int sj);
                _longeDoBunker = Objeto("Longe do bunker", ParaMesh(doBunker, "Longe do bunker"), MaterialDeLonge(), _setores[si, sj]);
                _longeDoBunker.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                _longe.Add(_longeDoBunker);
            }
        }

        GameObject _longeDoBunker;

        /// <summary>
        /// O relevo de longe embaixo do bunker só com a câmera longe dele: dentro do raio dos blocos de perto (menos um bloco
        /// de folga), eles cobrem o lugar, e o bunker fica sem a terra de longe atravessando a cozinha e os andares de baixo.
        /// </summary>
        void EsconderOLongeDoBunker(Vector3 c)
        {
            if (_longeDoBunker == null || Chao?.Bunker == null) return;
            float raio = (_semNeblina ? raioSemNeblina : raioComNeblina) - ChaoDeLakewood.TamanhoDoBloco - 6f;
            bool longe = (new Vector2(c.x, c.z) - Chao.Bunker.Meio).sqrMagnitude > raio * raio;
            if (_longeDoBunker.activeSelf != longe) _longeDoBunker.SetActive(longe);
        }

        // ------------------------------------------------------------------ todo quadro

        void Update()
        {
            if (_soAsArvores) return;   // (as árvores do teste ficam paradas: LakewoodNaCena.Teste.cs)
            // a época da partida (22/11/2026, a Woodcreek de antes: LakewoodNaCena.Epoca.cs) e o Dia 0 (LakewoodNaCena.DiaZero.cs)
            AcompanharAEpoca();
            AcompanharODiaZero();
            var olho = Camera.main;
            if (olho == null) return;
            // (a câmera está no mundo; as contas daqui, no mapa)
            var c = OrigemDeLakewood.NoMapa(olho.transform.position);

            // a neblina ligada ou não: até onde a câmera vê (o relevo de longe fica sempre, por baixo dos blocos de perto)
            if (_semNeblina != AmbienteDoDia.SemNeblina)
            {
                _semNeblina = AmbienteDoDia.SemNeblina;
                _ondeJuntou = Vector3.one * 1e9f;
            }
            if (_semNeblina)
            {
                if (olho.farClipPlane < 15000f)
                {
                    _farOriginal = olho.farClipPlane;
                    olho.farClipPlane = FarSemNeblina;
                }
            }
            else if (olho.farClipPlane > 15000f) olho.farClipPlane = _farOriginal;

            if (Time.time >= _proximaRevisao)
            {
                _proximaRevisao = Time.time + 0.2f;
                Revisar(c);
                Segurar();
            }
            Receber();
            GarantirOChao();
            EsconderOLongeDoBunker(c);
            EsperarOBunker();
            ReceberAsObras();
            PorOCarro();
            Pinheiros(olho, c);
            if (_grama != null)
            {
                _grama.alcance = Graficos.Grama(raioDaGrama);
                _grama.alcanceLonge = Graficos.Qualidade >= 2 ? raioDaGramaLonge : 0f;
            }
            DesenharPlantas(olho, c);
        }

        // um ponto do mundo no plano do mapa (x, z)
        static Vector2 NoMapa2(Vector3 noMundo) => new Vector2(noMundo.x + OrigemDeLakewood.X, noMundo.z + OrigemDeLakewood.Z);

        IEnumerable<Vector2Int> BlocosEm(Vector2 p, float raio)
        {
            float t = ChaoDeLakewood.TamanhoDoBloco;
            int i0 = Mathf.FloorToInt((p.x - raio) / t), i1 = Mathf.FloorToInt((p.x + raio) / t);
            int j0 = Mathf.FloorToInt((p.y - raio) / t), j1 = Mathf.FloorToInt((p.y + raio) / t);
            for (int j = Mathf.Max(0, j0); j <= Mathf.Min(Chao.BlocosZ - 1, j1); j++)
            for (int i = Mathf.Max(0, i0); i <= Mathf.Min(Chao.BlocosX - 1, i1); i++)
                if (DistanciaAoBloco(p, new Vector2Int(i, j)) <= raio) yield return new Vector2Int(i, j);
        }

        static float DistanciaAoBloco(Vector2 p, Vector2Int b)
        {
            var canto = ChaoDeLakewood.CantoDoBloco(b.x, b.y);
            float t = ChaoDeLakewood.TamanhoDoBloco;
            float dx = Mathf.Max(0f, Mathf.Max(canto.x - p.x, p.x - canto.x - t)), dz = Mathf.Max(0f, Mathf.Max(canto.y - p.y, p.y - canto.y - t));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        Bloco Novo(Vector2Int chave)
        {
            var b = new Bloco { Chave = chave };
            _blocos[chave] = b;
            return b;
        }

        // o que cada bloco quer (o detalhe, a colisão, as plantas), e os blocos longe saem
        void Revisar(Vector3 c)
        {
            var p = new Vector2(c.x, c.z);
            _centroDaRevisao = p;
            float raio = _semNeblina ? raioSemNeblina : raioComNeblina;
            float raioPlantas = _semNeblina ? plantasSemNeblina : plantasComNeblina;
            MostrarAsEstradas(p, raio);
            // quem precisa da colisão: o jogador local (a câmera), os carros perto e, no anfitrião, os outros jogadores (os
            // zumbis em volta deles andam no NavMesh do chão daqui: Plano_Lakewood, Etapa 6, a parte 5)
            // (os carros, os jogadores e as âncoras estão no mundo: vão para o mapa)
            var pontos = new List<Vector2> { p };
            foreach (var carro in Carro.Todos)
                if (carro != null) pontos.Add(NoMapa2(carro.transform.position));
            var rede = Unity.Netcode.NetworkManager.Singleton;
            _ancoras.Clear();
            if (rede != null && rede.IsServer)
            {
                foreach (var j in ZombieCityCleaner.Player.JogadorRede.Todos)
                {
                    if (j == null || j == ZombieCityCleaner.Player.JogadorRede.Local) continue;
                    var q = NoMapa2(j.transform.position);
                    pontos.Add(q);
                    // longe da câmera: os blocos dele, só com a colisão
                    foreach (var chave in BlocosEm(q, raioDeColisao))
                    {
                        if (!_blocos.TryGetValue(chave, out var bj)) bj = Novo(chave);
                        bj.VistoEm = Time.time;
                        if (DistanciaAoBloco(p, chave) > raio) { bj.PassoQuerido = 2f; bj.QuerColisao = true; }
                    }
                }
                // (13/11/2026) as âncoras do NavMesh (o acampamento com gente): a colisão em volta delas, para a área de lá
                // poder ser montada (NavMeshDoMundo.Ancorar)
                NavMeshDoMundo.Ancoras(_ancorasDoNavMesh);
                foreach (var (centro, raioDaAncora) in _ancorasDoNavMesh)
                {
                    var q = NoMapa2(centro);
                    _ancoras.Add((q, raioDaAncora));
                    foreach (var chave in BlocosEm(q, raioDaAncora))
                    {
                        if (!_blocos.TryGetValue(chave, out var bj)) bj = Novo(chave);
                        bj.VistoEm = Time.time;
                        if (DistanciaAoBloco(p, chave) > raio) { bj.PassoQuerido = 2f; bj.QuerColisao = true; }
                    }
                }
            }

            foreach (var chave in BlocosEm(p, raio))
            {
                if (!_blocos.TryGetValue(chave, out var b)) b = Novo(chave);
                b.VistoEm = Time.time;
                float d = DistanciaAoBloco(p, chave);
                b.PassoQuerido = d < 120f ? 2f : d < 220f ? 4f : d < 360f ? 8f : 16f;
                bool colisao = false;
                foreach (var q in pontos) colisao |= DistanciaAoBloco(q, chave) < raioDeColisao;
                foreach (var (q, raioDaAncora) in _ancoras) colisao |= DistanciaAoBloco(q, chave) < raioDaAncora;
                if (colisao) b.PassoQuerido = 2f;
                b.QuerColisao = colisao;
                if (d < raioPlantas && b.MontandoPlantas == null && b.Plantas == null) _querPlantas.Add((d, b));
                if (d > raioPlantas + 64f && b.Plantas != null)
                {
                    GuardarOsPinheiros(b);
                    b.Plantas = null;
                    b.Matrizes = null;
                }
            }
            // (17/11/2026, a pedido: "alguns chunks ficam sem colisão no chão") as árvores de poucos blocos ao mesmo tempo, as
            // mais perto primeiro: pedidas todas de uma vez (sem a neblina, umas 180 depois de um "ir para"), elas enchiam a
            // fila das threads, e a malha e a colisão do chão de perto esperavam atrás delas (num PC de menos núcleos,
            // segundos: quem chegava num lugar novo caía)
            if (_querPlantas.Count > 0)
            {
                int plantando = 0;
                foreach (var b in _blocos.Values) if (b.MontandoPlantas != null) plantando++;
                _querPlantas.Sort((x, y) => x.d.CompareTo(y.d));
                int maximo = Mathf.Max(2, SystemInfo.processorCount / 2);
                foreach (var (_, b) in _querPlantas)
                {
                    if (plantando >= maximo) break;
                    var chao = Chao;
                    var ch = b.Chave;
                    b.MontandoPlantas = Task.Run(() => PinheirosDoBloco(chao, ch));
                    plantando++;
                }
                _querPlantas.Clear();
            }

            // os longe saem depois de 3 s
            var sair = new List<Vector2Int>();
            foreach (var kv in _blocos)
                if (Time.time - kv.Value.VistoEm > 3f && kv.Value.Montando == null && kv.Value.Cozinhando == null) sair.Add(kv.Key);
            foreach (var k in sair)
            {
                var b = _blocos[k];
                GuardarOsPinheiros(b);
                if (b.Objeto != null) Destroy(b.Objeto);
                if (b.Malha != null) Destroy(b.Malha);
                _blocos.Remove(k);
            }
            int comColisao = 0;
            foreach (var b in _blocos.Values) if (b.Colisor != null && b.Colisor.enabled) comColisao++;
            BlocosComColisao = comColisao;

            // as montagens novas: primeiro a colisão, depois os de perto (até 6 ao mesmo tempo)
            int montando = 0;
            foreach (var b in _blocos.Values) if (b.Montando != null) montando++;
            var fila = new List<Bloco>();
            foreach (var b in _blocos.Values)
                if (b.Montando == null && !Mathf.Approximately(b.Passo, b.PassoQuerido)) fila.Add(b);
            fila.Sort((a, b2) => (b2.QuerColisao.CompareTo(a.QuerColisao) != 0) ? b2.QuerColisao.CompareTo(a.QuerColisao)
                                 : DistanciaAoBloco(p, a.Chave).CompareTo(DistanciaAoBloco(p, b2.Chave)));
            foreach (var b in fila)
            {
                if (montando >= 6) break;
                var chao = Chao;
                var ch = b.Chave;
                float passo = b.PassoQuerido;
                b.PassoMontando = passo;
                b.Montando = Task.Run(() => chao.Terreno(ch.x, ch.y, passo));
                montando++;
            }
        }

        readonly List<(float d, Bloco b)> _querPlantas = new List<(float, Bloco)>();

        // as montagens prontas viram malha (até 4 por quadro)
        void Receber()
        {
            int entregues = 0;
            foreach (var b in _blocos.Values)
            {
                if (b.MontandoPlantas != null && b.MontandoPlantas.IsCompleted)
                {
                    if (!b.MontandoPlantas.IsFaulted) (b.Plantas, b.Matrizes) = b.MontandoPlantas.Result;
                    else Debug.LogException(b.MontandoPlantas.Exception);
                    b.MontandoPlantas = null;
                    _ondeJuntou = Vector3.one * 1e9f;
                }
                // (a malha não muda enquanto a colisão dela é cozida em outra thread: a entrega espera)
                if (entregues >= 4 || b.Montando == null || !b.Montando.IsCompleted || b.Cozinhando != null) continue;
                if (b.Montando.IsFaulted) Debug.LogException(b.Montando.Exception);
                // (17/11/2026) a que chegou depois de o bloco querer outro detalhe fica de fora (o Revisar pede a certa): entregue,
                // uma de 8 m pedida de longe desligava a colisão de um bloco que já estava perto de alguém. E a do mesmo detalhe
                // que o bloco já tem (o GarantirBloco fez na hora) também
                else if (b.Passo > 0f && (!Mathf.Approximately(b.PassoMontando, b.PassoQuerido) || Mathf.Approximately(b.PassoMontando, b.Passo))) { }
                else Entregar(b, b.Montando.Result, b.PassoMontando);
                b.Montando = null;
                entregues++;
            }
            // a colisão na malha de 2 m, ou na de 4 m enquanto a de 2 m não chega (sem ela, quem andava rápido passava pelo
            // chão); um bloco que já tem a malha ganha o colisor quando alguém chega perto. Desde 16/11/2026 (o teste de
            // desempenho: "às vezes dá um pouco de lag"), a colisão é cozida em outra thread (Physics.BakeMesh, como a das
            // obras) e o colisor recebe a malha quando ela fica pronta: cozida aqui, ela tomava até 57 ms de um quadro,
            // andando de carro. Até lá, o colisor fica com a forma de antes (a malha de 4 m) ou o bloco sem colisão (os
            // blocos vêm a até 110 m de quem está perto, e o Segurar devolve quem passar pelo chão)
            // Duas ao mesmo tempo no máximo, a mais perto primeiro: todas juntas tomavam os núcleos, e a física, as sombras e o
            // culling da Unity (que rodam nos workers dela) esperavam (quadros de até 0,8 s na medida)
            int cozinhando = 0;
            Bloco proximo = null;
            float maisPerto = float.MaxValue;
            foreach (var b in _blocos.Values)
            {
                bool quer = b.QuerColisao && b.Passo > 0f && b.Passo <= 4.01f;
                if (b.Cozinhando != null && b.Cozinhando.IsCompleted) TerminarDeCozinhar(b);
                if (b.Cozinhando != null) cozinhando++;
                else if (quer && !b.ColisaoEmDia && b.Objeto != null && b.Malha != null)
                {
                    float d = DistanciaAoBloco(_centroDaRevisao, b.Chave);
                    if (d < maisPerto)
                    {
                        maisPerto = d;
                        proximo = b;
                    }
                }
                // (um colisor desligado com a malha velha só liga com a nova: ligado, ele cozinharia a malha aqui)
                if (b.Colisor != null) b.Colisor.enabled = quer && (b.ColisaoEmDia || b.Colisor.enabled);
            }
            if (proximo != null && cozinhando < CozinhandoAoMesmoTempo) Cozinhar(proximo);
        }

        const int CozinhandoAoMesmoTempo = 2;
        Vector2 _centroDaRevisao;

        // a colisão do bloco cozida em outra thread (o colisor a recebe no Receber, quando ela fica pronta)
        static void Cozinhar(Bloco b)
        {
            var id = b.Malha.GetEntityId();
            b.Cozinhando = Task.Run(() => Physics.BakeMesh(id, false));
        }

        // o cozimento chegou: o colisor recebe a malha (já cozida: o PhysX usa a cozida)
        void TerminarDeCozinhar(Bloco b)
        {
            if (b.Cozinhando.IsFaulted) Debug.LogException(b.Cozinhando.Exception);
            b.Cozinhando = null;
            if (b.Objeto == null || b.Malha == null) return;
            if (b.Colisor == null) b.Colisor = Colisores.NovoVazio(b.Objeto);
            // (desligado, ele continua desligado: o Receber liga, com a malha dele já nele)
            PorAMalha(b.Colisor, b.Malha, b.Colisor.enabled);
            b.ColisaoEmDia = true;
            if (b.MalhaDaHora != null)
            {
                Destroy(b.MalhaDaHora);
                b.MalhaDaHora = null;
            }
        }

        // a colisão cozida aqui, na hora (o chão em volta da partida e o que falta debaixo de alguém)
        static void CozinharNaHora(Bloco b)
        {
            if (b.Colisor == null) b.Colisor = Colisores.NovoVazio(b.Objeto);
            PorAMalha(b.Colisor, b.Malha, true);
            b.ColisaoEmDia = true;
        }

        /// <summary>
        /// Põe a malha no colisor de um bloco, valendo (18/11/2026, os "buracos" da Woodcreek: o Player.log da build tinha o
        /// jogador e a moto caindo dezenas de vezes no mesmo lugar, com o chão "pronto"). Na Unity 6000.6, num MeshCollider
        /// DESLIGADO que já tem uma malha, o "sharedMesh = null" seguido do "sharedMesh = malha" não pega: ele fica sem malha (e
        /// nenhuma atribuição seguinte, desligado, resolve) e, ligado depois, não colide. Era o que acontecia quando a colisão
        /// cozida em outra thread chegava num bloco que tinha saído e voltado para perto: o colisor ligava vazio e ficava assim
        /// até a pessoa sair de novo de perto (no teste, numa passada sim e na outra não, a menos de 110 m). Ligado, o null e a
        /// malha de novo fazem a Unity cozinhar a malha de agora; desligado, basta a malha estar nele: ao ligar, a forma é
        /// montada com o conteúdo de agora (conferido no Editor, com a malha reescrita e erguida 20 m).
        /// </summary>
        static void PorAMalha(MeshCollider c, Mesh m, bool ligar)
        {
            if (c.enabled)
            {
                c.sharedMesh = null;
                c.sharedMesh = m;
            }
            else if (c.sharedMesh != m) c.sharedMesh = m;
            // (se ainda assim ele ficou sem ela: ligado, o null e a malha pegam)
            if (c.sharedMesh != m)
            {
                c.enabled = true;
                c.sharedMesh = null;
                c.sharedMesh = m;
            }
            c.enabled = ligar;
        }

        /// <summary>O colisor do bloco está ligado e com uma malha (ligado sem malha, ele não colide: <see cref="PorAMalha"/>).</summary>
        static bool ColideDeVerdade(Bloco b) => b.Colisor != null && b.Colisor.enabled && b.Colisor.sharedMesh != null;

        // naHora: a colisão cozida aqui mesmo (o chão em volta da partida, antes de alguém nascer)
        void Entregar(Bloco b, MalhaDoBloco m, float passo, bool naHora = false)
        {
            if (b.Objeto == null)
            {
                b.Objeto = new GameObject($"Chão {b.Chave.x} {b.Chave.y}");
                b.Objeto.transform.SetParent(PaiDoBloco(b.Chave), false);
                b.Objeto.AddComponent<MeshFilter>();
                b.Desenho = b.Objeto.AddComponent<MeshRenderer>();
                b.Desenho.sharedMaterial = materialDoChao;
                b.Malha = new Mesh { name = "Chão" };
                b.Malha.MarkDynamic();
                b.Objeto.GetComponent<MeshFilter>().sharedMesh = b.Malha;
            }
            m.Para(b.Malha);
            b.Passo = passo;
            b.ColisaoEmDia = false;
            // (fora da partida, a colisão é cozida em outra thread: o Receber começa, a mais perto primeiro)
            if (passo > 4.01f || !b.QuerColisao || !naHora) return;
            CozinharNaHora(b);
        }

        // ------------------------------------------------------------------ o chão debaixo de quem anda

        // (17/11/2026, a pedido: "alguns chunks ficam sem colisão no chão e os jogadores ficando caindo") o chão de quem esta
        // máquina simula (o jogador dela, a pé, e os carros e as motos dela) nunca fica sem a colisão: os blocos a menos de
        // uns 10 m dele (e de onde o veículo vai estar em 1,5 s) ganham a malha de 2 m e a colisão aqui, na hora, se a
        // montagem e o cozimento (em outras threads, que dividem os núcleos com as árvores, as obras e a grama) ainda não
        // chegaram. Cada vez fica no log (o Player.log da build), com o motivo, no máximo uma vez a cada 10 s por bloco.
        readonly Dictionary<Vector2Int, float> _feitoNaHoraEm = new Dictionary<Vector2Int, float>();

        void GarantirOChao()
        {
            var rede = NetworkManager.Singleton;
            if (rede == null || !rede.IsListening || Chao == null) return;
            var meu = rede.LocalClient?.PlayerObject;
            if (meu != null)
            {
                var mov = meu.GetComponent<MovimentoPrimeiraPessoa>();
                var passageiro = meu.GetComponent<PassageiroDoCarro>();
                if (mov != null && !mov.Voando && (passageiro == null || !passageiro.NoCarro))
                    GarantirEm(NoMapa2(meu.transform.position), Vector2.zero, 10f, "o jogador");
            }
            foreach (var carro in Carro.Todos)
            {
                if (carro == null || !carro.IsSpawned || !carro.IsOwner) continue;
                var corpo = carro.GetComponent<Rigidbody>();
                var v = corpo != null && !corpo.isKinematic ? corpo.linearVelocity : Vector3.zero;
                GarantirEm(NoMapa2(carro.transform.position), new Vector2(v.x, v.z) * 1.5f, 14f, $"o veículo {carro.name}");
            }
        }

        // os blocos a menos de 'raio' do ponto e do ponto mais 'adiante' (no mapa)
        void GarantirEm(Vector2 p, Vector2 adiante, float raio, string quem)
        {
            GarantirPerto(p, raio, quem);
            if (adiante.sqrMagnitude > 4f) GarantirPerto(p + adiante, raio, quem);
        }

        // (sem o BlocosEm: todo quadro, ele criaria lixo)
        void GarantirPerto(Vector2 p, float raio, string quem)
        {
            float t = ChaoDeLakewood.TamanhoDoBloco;
            int i0 = Mathf.Max(0, Mathf.FloorToInt((p.x - raio) / t)), i1 = Mathf.Min(Chao.BlocosX - 1, Mathf.FloorToInt((p.x + raio) / t));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((p.y - raio) / t)), j1 = Mathf.Min(Chao.BlocosZ - 1, Mathf.FloorToInt((p.y + raio) / t));
            for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                var chave = new Vector2Int(i, j);
                if (DistanciaAoBloco(p, chave) <= raio) GarantirBloco(chave, quem, p);
            }
        }

        void GarantirBloco(Vector2Int chave, string quem, Vector2 onde)
        {
            if (!_blocos.TryGetValue(chave, out var b)) b = Novo(chave);
            b.VistoEm = Time.time;
            b.QuerColisao = true;
            b.PassoQuerido = 2f;
            bool malhaDePerto = b.Objeto != null && b.Malha != null && b.Passo > 0f && b.Passo <= 4.01f;
            // com a colisão (a de agora, ou a da malha de antes até a nova ser cozida), nada a fazer; ligado sem a malha não
            // conta (18/11/2026: PorAMalha)
            if (malhaDePerto && ColideDeVerdade(b)) return;
            float t0 = Time.realtimeSinceStartup;
            string motivo;
            // (nada daqui espera uma tarefa das threads: com elas cheias, a espera parava o jogo segundos; a malha é feita
            // aqui mesmo, em uns milissegundos)
            if (b.Cozinhando != null)
            {
                // a malha do bloco está sendo cozida em outra thread e não pode mudar: a colisão vai numa cópia feita agora, até
                // o cozimento chegar (o TerminarDeCozinhar troca e apaga a cópia)
                if (b.MalhaDaHora != null && ColideDeVerdade(b) && b.Colisor.sharedMesh == b.MalhaDaHora) return;
                motivo = "a colisão ainda estava sendo cozida";
                if (b.MalhaDaHora == null) b.MalhaDaHora = new Mesh { name = "Chão (colisão na hora)" };
                Chao.Terreno(chave.x, chave.y, b.Passo).Para(b.MalhaDaHora);
                if (b.Colisor == null) b.Colisor = Colisores.NovoVazio(b.Objeto);
                PorAMalha(b.Colisor, b.MalhaDaHora, true);
            }
            else if (malhaDePerto)
            {
                motivo = b.Colisor == null ? $"a malha de {b.Passo:F0} m ainda não tinha a colisão"
                       : !b.Colisor.enabled ? $"a colisão da malha de {b.Passo:F0} m estava desligada"
                       : $"o colisor da malha de {b.Passo:F0} m estava ligado sem a malha";
                CozinharNaHora(b);
            }
            else
            {
                // (uma montagem que ainda esteja na fila fica de fora quando chegar: o Receber)
                motivo = b.Objeto == null || b.Passo <= 0f ? "o bloco ainda não tinha a malha de perto" : $"o bloco estava na malha de {b.Passo:F0} m";
                Entregar(b, Chao.Terreno(chave.x, chave.y, 2f), 2f, naHora: true);
            }
            if (!_feitoNaHoraEm.TryGetValue(chave, out float ultima) || Time.time - ultima > 10f)
            {
                _feitoNaHoraEm[chave] = Time.time;
                var noMundo = OrigemDeLakewood.NoMundo(onde);
                Debug.LogWarning($"[Lakewood] O chão perto de {quem} em ({noMundo.x:F0}, {noMundo.y:F0}) estava sem a colisão: {motivo} (o bloco {chave.x} {chave.y}); feito na hora, em {(Time.realtimeSinceStartup - t0) * 1000f:F0} ms.");
            }
        }

        // onde pôr quem passou pelo chão: em cima da colisão de verdade (a do bloco, a da estrada, a do patamar dos lotes), e
        // não só 0,5 m acima da altura exata do relevo: num canto côncavo (o pé de um talude, a beira de um corte), a malha
        // de 2 m fica acima dela, e quem voltava ali nascia por baixo da malha e caía de novo (17/11/2026)
        static readonly RaycastHit[] _batidas = new RaycastHit[24];

        static float AlturaParaVoltar(Vector3 p, float h, Transform ignorar)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, h + 30f, p.z), Vector3.down, _batidas, 60f, ~0, QueryTriggerInteraction.Ignore);
            float melhor = float.NegativeInfinity;
            for (int k = 0; k < n; k++)
            {
                var col = _batidas[k].collider;
                // só o que é parado (o chão, a estrada, as obras): os carros, os corpos e o próprio jogador ficam de fora
                if (col == null || col.attachedRigidbody != null || col is CharacterController) continue;
                if (ignorar != null && col.transform.IsChildOf(ignorar)) continue;
                float y = _batidas[k].point.y;
                // o chão e o que fica rente a ele (a estrada, a calçada, o patamar), não um telhado ou o alto de um tronco
                if (y <= h + 2.5f && y > melhor) melhor = y;
            }
            return melhor > h - 3f ? melhor : h + 0.3f;
        }

        // quem passou pelo chão (a colisão ainda não estava pronta, depois de um "ir para") volta para cima: o jogador
        // desta máquina (a pé, sem voar) e os carros que esta máquina simula (13/11/2026: antes, só os do anfitrião; o carro
        // que um amigo dirige é simulado na máquina dele, e caía sem volta). Cada volta fica no log (o Player.log da build),
        // com o lugar: a pedido ("perto da comunidade eu caí do mapa"), para achar onde o chão falha.
        void Segurar()
        {
            var rede = NetworkManager.Singleton;
            if (rede == null || !rede.IsListening) return;
            var meu = rede.LocalClient?.PlayerObject;
            if (meu != null)
            {
                var p = meu.transform.position;   // (no mundo; a altura não muda entre os espaços)
                float h = ChaoNoMundo.Altura(p.x, p.z);
                var mov = meu.GetComponent<MovimentoPrimeiraPessoa>();
                var passageiro = meu.GetComponent<PassageiroDoCarro>();
                // (dentro do bunker e no subsolo do hospital, os andares ficam abaixo do chão do terreno: ali não vale)
                if (p.y < h - 2.5f && mov != null && !mov.Voando && (passageiro == null || !passageiro.NoCarro) && !EmObraFunda(p))
                {
                    string falta = QueFaltaAosZumbis(p, 8f) ?? "o chão em volta estava pronto";
                    GarantirEm(NoMapa2(p), Vector2.zero, 10f, "o jogador");
                    float y = AlturaParaVoltar(p, h, meu.transform);
                    Debug.LogWarning($"[Lakewood] O jogador passou pelo chão em ({p.x:F0}, {p.y:F1}, {p.z:F0}), o chão a {h:F1}: voltou para cima, a {y + 0.2f:F1}. {falta}.");
                    mov.Teleportar(new Vector3(p.x, y + 0.2f, p.z), meu.transform.eulerAngles.y);
                }
            }
            foreach (var carro in Carro.Todos)
            {
                if (carro == null || !carro.IsSpawned || !carro.IsOwner) continue;
                var p = carro.transform.position;
                float h = ChaoNoMundo.Altura(p.x, p.z);
                if (p.y > h - 3f || EmObraFunda(p)) continue;
                string falta = QueFaltaAosZumbis(p, 8f) ?? "o chão em volta estava pronto";
                GarantirEm(NoMapa2(p), Vector2.zero, 14f, $"o veículo {carro.name}");
                float y = AlturaParaVoltar(p, h, carro.transform);
                Debug.LogWarning($"[Lakewood] O carro {carro.name} passou pelo chão em ({p.x:F0}, {p.y:F1}, {p.z:F0}), o chão a {h:F1}: voltou para cima, a {y + 1f:F1}. {falta}.");
                var corpo = carro.GetComponent<Rigidbody>();
                var ponto = new Vector3(p.x, y + 1f, p.z);
                corpo.linearVelocity = Vector3.zero;
                corpo.angularVelocity = Vector3.zero;
                corpo.position = ponto;
                carro.transform.position = ponto;
            }
        }

        // o carro: o anfitrião põe um ao lado da partida, uma vez
        void PorOCarro()
        {
            // com a casa da partida, os quatro veículos arrumados no terreiro (LakewoodNaCena.Partida.cs)
            if (PorOsDaPartida()) return;
            if (_carroPosto || carro == null) return;
            var rede = NetworkManager.Singleton;
            if (rede == null || !rede.IsListening) return;
            _carroPosto = true;
            if (!rede.IsServer) return;
            var novo = Instantiate(carro, OrigemDeLakewood.NoMundo(lugarDoCarro) + Vector3.up * 0.6f, Quaternion.Euler(0f, giroDoCarro, 0f));
            novo.name = "Carro";
            novo.GetComponent<NetworkObject>().Spawn(true);
        }

        // ------------------------------------------------------------------ a floresta (os pinheiros leves e a grama densa)

        static readonly int VentoId = Shader.PropertyToID("_ZccVento");

        // as listas dos cartazes, os montes dos pinheiros guardados, as malhas e os materiais dos cartazes (o LOD 2 de cada
        // prefab) e a grama densa (posta na hora, com o chão do Lakewood)
        void PrepararAFloresta()
        {
            int n = pinheiros != null ? pinheiros.Length : 0;
            _listas = new List<Matrix4x4>[n];
            _guardados = new Stack<GameObject>[n];
            _malhasDosCartazes = new Mesh[n];
            _materiaisDosCartazes = new Material[n];
            for (int k = 0; k < n; k++)
            {
                _listas[k] = new List<Matrix4x4>();
                _guardados[k] = new Stack<GameObject>();
                var grupo = pinheiros[k] != null ? pinheiros[k].GetComponent<LODGroup>() : null;
                if (grupo == null) continue;
                var lods = grupo.GetLODs();
                var ultimo = lods.Length > 0 && lods[lods.Length - 1].renderers.Length > 0 ? lods[lods.Length - 1].renderers[0] : null;
                if (ultimo == null) continue;
                var filtro = ultimo.GetComponent<MeshFilter>();
                _malhasDosCartazes[k] = filtro != null ? filtro.sharedMesh : null;
                _materiaisDosCartazes[k] = ultimo.sharedMaterial;
            }
            // (16/11/2026: os pinheiros numa hierarquia só deles, na raiz da cena, no mesmo lugar do _pai: a Unity cuida de cada
            // raiz à parte, e numa só, com o chão e as obras, cada vez que ela crescia copiava tudo; a capacidade já vem grande)
            _paiDosPinheiros = new GameObject("Pinheiros").transform;
            _paiDosPinheiros.SetPositionAndRotation(_pai.position, _pai.rotation);
            _paiDosPinheiros.hierarchyCapacity = CapacidadeDosPinheiros;
            // a reserva: os pinheiros novos nascem aqui dentro (desligados, sem o Awake) e vão para o monte do prefab
            _reservaDosPinheiros = new GameObject("Reserva").transform;
            _reservaDosPinheiros.SetParent(_paiDosPinheiros, false);
            _reservaDosPinheiros.gameObject.SetActive(false);
            if (malhaDaGrama != null && materialDaGrama != null)
            {
                _grama = gameObject.AddComponent<GramaDensa>();
                _grama.malha = malhaDaGrama;
                _grama.material = materialDaGrama;
                _grama.resumoNaTela = false;
                _grama.alcance = Graficos.Grama(raioDaGrama);
                _grama.Chao = Chao;
            }
        }

        // os pinheiros de um bloco e a matriz de cada um (fora da thread principal: só lê o chão)
        static (List<PlantaDaFloresta>, Matrix4x4[]) PinheirosDoBloco(ChaoDeLakewood chao, Vector2Int ch)
        {
            var l = new List<PlantaDaFloresta>();
            chao.Plantas(ch.x, ch.y, l);
            var m = new Matrix4x4[l.Count];
            // (as matrizes dos cartazes são desenhadas sem pai: no mundo)
            for (int k = 0; k < l.Count; k++) m[k] = Matrix4x4.TRS(OrigemDeLakewood.NoMundo(l[k].Posicao), Quaternion.Euler(0f, l[k].Giro, 0f), Vector3.one * l[k].Escala);
            return (l, m);
        }

        static int IndiceDoPinheiro(Especie e) => (int)e - (int)Especie.PinheiroAlto1;

        /// <summary>Quantos pinheiros estão como objetos (perto) e quantos cartazes de longe foram desenhados.</summary>
        public int PinheirosPerto { get; private set; }
        public int CartazesLonge { get; private set; }
        /// <summary>Até onde os pinheiros são objetos (m); depois, só os cartazes.</summary>
        public float RaioDosObjetos => _raioDosObjetos;

        // os pinheiros de um bloco viram objetos (os guardados voltam; faltando, um novo do prefab), até a hora 'ate'
        // (16/11/2026: o bloco pode ficar pela metade, e continua no quadro seguinte; os que faltam ficam como cartazes);
        // devolve quantos foram postos agora
        int PorOsPinheiros(Bloco b, double ate = double.MaxValue)
        {
            if (b.Plantas == null || _guardados == null) return 0;
            if (b.Arvores == null)
            {
                b.Arvores = new List<GameObject>(b.Plantas.Count);
                b.ProximoPinheiro = 0;
                // (12/11/2026, a parte 3 do "O jogo do mundo sorteado no Lakewood": os cortados viram toco; LakewoodNaCena.Arvores.cs)
                _cortesDoBloco[b.Chave] = CortadasNoBloco(b);
            }
            int postos = 0;
            while (b.ProximoPinheiro < b.Plantas.Count)
            {
                // (a hora é vista a cada 8: ligar um pinheiro custa uns centésimos de ms)
                if ((postos & 7) == 7 && Time.realtimeSinceStartupAsDouble > ate) break;
                int k = b.ProximoPinheiro++;
                var pl = b.Plantas[k];
                int i = IndiceDoPinheiro(pl.Especie);
                if (i < 0 || i >= pinheiros.Length || pinheiros[i] == null) continue;
                if (CortadaNoBloco(b, k))
                {
                    PorOToco(b, pl, FlorestaDoMundo.Chave(b.Chave.x, b.Chave.y, k));
                    continue;
                }
                // (embaixo da raiz deslocada: a posição local é a do mapa)
                var go = _guardados[i].Count > 0 ? _guardados[i].Pop() : NovoPinheiro(i);
                go.transform.SetLocalPositionAndRotation(pl.Posicao, Quaternion.Euler(0f, pl.Giro, 0f));
                go.transform.localScale = Vector3.one * pl.Escala;
                go.SetActive(true);
                b.Arvores.Add(go);
                postos++;
            }
            // pronto: os cartazes são refeitos sem os dele (no meio, o cartaz e o objeto ficam juntos, no mesmo lugar)
            if (b.ProximoPinheiro >= b.Plantas.Count) _ondeJuntou = Vector3.one * 1e9f;
            return postos;
        }

        // o bloco já tem todos os pinheiros como objetos
        static bool Completo(Bloco b) => b.Arvores != null && b.Plantas != null && b.ProximoPinheiro >= b.Plantas.Count;

        // um pinheiro novo do prefab, desligado e no monte (nasce na reserva, que está desligada: sem o Awake nem o registro
        // dos LODs, que ficam para quando ele for ligado)
        GameObject NovoPinheiro(int i)
        {
            var go = Instantiate(pinheiros[i], _reservaDosPinheiros);
            go.name = pinheiros[i].name;
            go.SetActive(false);
            go.transform.SetParent(_paiDosPinheiros, false);
            return go;
        }

        // no tempo que sobra do quadro: a reserva de cada pinheiro (os montes com menos de reservaDePinheiros ganham um novo)
        void EncherAReserva(double ate)
        {
            if (reservaDePinheiros <= 0) return;
            int n = pinheiros.Length;
            for (int volta = 0; volta < 64; volta++)
            {
                if (Time.realtimeSinceStartupAsDouble > ate) return;
                bool fez = false;
                for (int j = 0; j < n; j++)
                {
                    int i = (_proximaReserva + j) % n;
                    if (pinheiros[i] == null || _guardados[i].Count >= reservaDePinheiros) continue;
                    _guardados[i].Push(NovoPinheiro(i));
                    _proximaReserva = (i + 1) % n;
                    fez = true;
                    break;
                }
                if (!fez) return;
            }
        }
        int _proximaReserva;

        // os pinheiros de um bloco saem (desligados e guardados no monte do prefab, para outro bloco)
        void GuardarOsPinheiros(Bloco b)
        {
            if (b.Arvores == null) return;
            foreach (var go in b.Arvores)
            {
                if (go == null) continue;
                go.SetActive(false);
                _guardados[IndiceDoGuardado(go)].Push(go);
            }
            b.Arvores = null;
            TirarOsTocos(b);
            _cortesDoBloco.Remove(b.Chave);
            _ondeJuntou = Vector3.one * 1e9f;
        }

        // o monte de um pinheiro pelo nome dele (o nome do prefab)
        readonly Dictionary<string, int> _indicePeloNome = new Dictionary<string, int>();
        int IndiceDoGuardado(GameObject go)
        {
            if (_indicePeloNome.Count == 0)
                for (int k = 0; k < pinheiros.Length; k++)
                    if (pinheiros[k] != null) _indicePeloNome[pinheiros[k].name] = k;
            return _indicePeloNome.TryGetValue(go.name, out int i) ? i : 0;
        }

        // Até onde os pinheiros são objetos: depois de onde o maior deles (o alto, 22 m na escala 1,2) já virou cartaz
        // nesta câmera e neste lodBias (o LOD 1 vai até a fração 0,12 da tela), com 10% de folga; assim o cartaz do objeto e
        // o das instâncias são a mesma coisa na troca. Na Alta (o lodBias 2) e no FOV de 70°, uns 310 m.
        float RaioDosObjetosPara(Camera olho, float raioPlantas)
        {
            float tg = 2f * Mathf.Tan(olho.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float r = 22.3f * QualitySettings.lodBias / (tg * 0.12f) * 1.1f + 10f;
            return Mathf.Clamp(r, 100f, raioPlantas);
        }

        // todo quadro: os blocos perto ganham os pinheiros como objetos (os mais perto primeiro, por até
        // msDosPinheirosPorQuadro; 16/11/2026: antes, até 600 de uma vez, e um bloco inteiro), os que ficaram longe os
        // devolvem, e no tempo que sobra a reserva cresce
        void Pinheiros(Camera olho, Vector3 c)
        {
            if (pinheiros == null || pinheiros.Length == 0 || _guardados == null) return;
            double ate = Time.realtimeSinceStartupAsDouble + msDosPinheirosPorQuadro / 1000.0;
            float raioPlantas = _semNeblina ? plantasSemNeblina : plantasComNeblina;
            float r = RaioDosObjetosPara(olho, raioPlantas);
            if (_raioDosObjetos < 0f || Mathf.Abs(r - _raioDosObjetos) > 8f) _raioDosObjetos = r;
            var p = new Vector2(c.x, c.z);
            _fila.Clear();
            int perto = 0;
            foreach (var b in _blocos.Values)
            {
                float d = DistanciaAoBloco(p, b.Chave);
                if (b.Arvores != null)
                {
                    if (d > _raioDosObjetos + 40f) GuardarOsPinheiros(b);
                    else
                    {
                        perto += b.Arvores.Count;
                        if (!Completo(b)) _fila.Add((d, b));
                    }
                }
                else if (b.Plantas != null && d < _raioDosObjetos) _fila.Add((d, b));
            }
            if (_fila.Count > 0)
            {
                _fila.Sort((a, b2) => a.Item1.CompareTo(b2.Item1));
                foreach (var (_, b) in _fila)
                {
                    if (Time.realtimeSinceStartupAsDouble > ate) break;
                    perto += PorOsPinheiros(b, ate);
                }
            }
            else EncherAReserva(ate);
            PinheirosPerto = perto;
        }
        readonly List<(float, Bloco)> _fila = new List<(float, Bloco)>();

        // os cartazes dos pinheiros dos blocos sem os objetos (os de longe), em instâncias, e o vento
        void DesenharPlantas(Camera olho, Vector3 c)
        {
            // o vento (o mesmo da floresta do mundo)
            float t = Time.time;
            float giro = Mathf.Sin(t * 0.031f) * 35f + Mathf.Sin(t * 0.087f + 1.3f) * 12f;
            var dir = (Vector2)(Quaternion.Euler(0f, 0f, giro) * new Vector2(0.92f, 0.38f).normalized);
            float rajada = Mathf.Clamp(Mathf.Sin(t * 0.37f) * 0.6f + Mathf.Sin(t * 0.83f + 1.1f) * 0.4f + Mathf.Sin(t * 2.3f) * 0.15f, -1f, 1f);
            Shader.SetGlobalVector(VentoId, new Vector4(dir.x, dir.y, 0.22f * (1f + 0.35f * rajada) * (1f + 2.2f * Tempo.Vento), rajada));
            if (_listas == null || _listas.Length == 0) return;

            // as listas são refeitas quando a câmera anda 6 m, a cada segundo ou quando um bloco muda
            if ((c - _ondeJuntou).sqrMagnitude > 36f || Time.time - _juntouEm > 1f)
            {
                _ondeJuntou = c;
                _juntouEm = Time.time;
                foreach (var l in _listas) l.Clear();
                float raio = _semNeblina ? plantasSemNeblina : plantasComNeblina;
                int n = 0;
                var p = new Vector2(c.x, c.z);
                foreach (var b in _blocos.Values)
                {
                    if (Completo(b) || b.Plantas == null || b.Matrizes == null || DistanciaAoBloco(p, b.Chave) > raio) continue;
                    var plantas = b.Plantas;
                    // (o bloco pela metade: só os que ainda não viraram objeto)
                    for (int k = b.Arvores != null ? b.ProximoPinheiro : 0; k < plantas.Count; k++)
                    {
                        int i = IndiceDoPinheiro(plantas[k].Especie);
                        if (i < 0 || i >= _listas.Length || CortadaNoBloco(b, k)) continue;
                        float dx = plantas[k].Posicao.x - c.x, dz = plantas[k].Posicao.z - c.z;
                        if (dx * dx + dz * dz > raio * raio) continue;
                        _listas[i].Add(b.Matrizes[k]);
                        n++;
                    }
                }
                CartazesLonge = n;
            }
            PlantasNaVista = PinheirosPerto + CartazesLonge;
            for (int k = 0; k < _listas.Length; k++)
            {
                var l = _listas[k];
                if (l.Count == 0 || _malhasDosCartazes[k] == null || _materiaisDosCartazes[k] == null) continue;
                // sem sombra (o cartaz do prefab também não faz) e em todas as câmeras (o reflexo da água, na Ultra)
                var rp = new RenderParams(_materiaisDosCartazes[k])
                {
                    layer = 0,
                    receiveShadows = true,
                    shadowCastingMode = ShadowCastingMode.Off,
                    worldBounds = new Bounds(OrigemDeLakewood.NoMundo(c), Vector3.one * 2000f),   // (c no mapa)
                    lightProbeUsage = LightProbeUsage.Off,
                    reflectionProbeUsage = ReflectionProbeUsage.Off,
                };
                for (int ini = 0; ini < l.Count; ini += 1023)
                    Graphics.RenderMeshInstanced(rp, _malhasDosCartazes[k], 0, l, Mathf.Min(1023, l.Count - ini), ini);
            }
        }
    }
}
