using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Documentos;
using ZombieCityCleaner.Fauna;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Network;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Vehicles;
using ZombieCityCleaner.Zombies;
using Especie = ZombieCityCleaner.Fauna.Especie;
using Forma = ZombieCityCleaner.Mundo.DocumentosDoHospital.Forma;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// A cena de teste do E (04/12/2026, a pedido do Pedro: "vamos fazer uma scene separada... pode ser só uma casa com movéis e
    /// um carro também para testar. A gente precisa tomar cuidado com itens dropado no chão, zumbis e loots no chão"), em
    /// Scenes/Testes/TesteDoE.unity, sem o mapa (entra em segundos):
    /// - uma casa nova do jogo (a planta sorteada pela semente), com a mobília nova (as portas e gavetas que abrem, o saque
    ///   dentro) e as portas e janelas vivas;
    /// - na frente, a caminhonete (com o macaco e o estepe), itens largados no chão, uma mochila caída e corpos de zumbi para
    ///   revistar; um pouco longe, zumbis vivos;
    /// - (04/12/2026, o resto do que o E lista) à esquerda da casa, a fogueira acesa, a apagada, a cama e a mesa de oficina;
    ///   mais longe na frente, o núcleo da base com a barricada solta, o portão de toras e o tapete de pregos; à direita, depois
    ///   da caminhonete, um carro abandonado da cidade (o capô, as rodas e o macaco) e, no canto da casa, a lata de lixo e a
    ///   caçamba; um papel no chão na frente da porta; e, quando o personagem é criado, os itens do teste na mochila
    ///   (<see cref="DarOsItensDoTeste"/>) e um veado morto para carnear;
    /// - o chão, o NavMesh (assado aqui, depois da casa) e os pontos de nascimento na porta da frente.
    /// Hospeda sozinho (sem save: o Salvamento não existe aqui). Nada disto entra no jogo.
    /// </summary>
    public partial class CenaDeTesteDoE : MonoBehaviour
    {
        [Tooltip("O material das casas e das folhas das portas (o do Lakewood).")]
        public Material materialDaCasa;
        public Material materialDoChao;
        [Tooltip("O prefab da caminhonete (Prefabs/Veiculos/Caminhonete).")]
        public GameObject caminhonete;
        [Tooltip("O carro abandonado da cidade: um kit dos carros do mundo (Prefabs/Veiculos/Mundo/Kit_Carro_Sedan_Cinza), com o capô, as rodas e o macaco.")]
        public GameObject carroDaCidade;
        [Tooltip("Quem guarda as peças, as rodas e o macaco do carro abandonado (o \"Peças dos carros (teste)\" da cena, como o da Demo_Cidade).")]
        public PecasDosCarros pecasDosCarros;
        [Tooltip("O material da cidade do Lakewood (o do lixo; sem ele, o das casas).")]
        public Material materialDaCidade;
        [Tooltip("A semente da planta da casa (outra semente, outra casa).")]
        public int semente = 104;
        public int corposDeZumbi = 2;
        public int zumbisVivos = 1;
        [Tooltip("Hospedar ao abrir (sem o menu).")]
        public bool hospedarSozinho = true;
        [Tooltip("(06/12/2026) Os pinheiros do Lakewood (o LakewoodNaCena.pinheiros: o alto, o médio e o pequeno, 5 de cada), para as árvores do teste do machado.")]
        public GameObject[] pinheiros;

        public static CenaDeTesteDoE Instancia { get; private set; }
        /// <summary>Tudo no lugar (a casa, os carros, os itens, as construções, o lixo, os corpos e os zumbis).</summary>
        public static bool Pronta { get; private set; }
        /// <summary>
        /// (04/12/2026) O que espera o personagem criado (a tela de criar, ou o salvo) também está feito: os itens do teste na
        /// mochila (<see cref="DarOsItensDoTeste"/>) e o veado morto no chão.
        /// </summary>
        public static bool ComOJogador { get; private set; }

        /// <summary>A casa (o objeto, no lugar) e a planta dela.</summary>
        public Transform Casa { get; private set; }
        public Planta Planta { get; private set; }
        /// <summary>Na frente da porta da casa, por fora (onde se nasce).</summary>
        public Vector3 NaPorta { get; private set; }
        /// <summary>O carro da cena (no anfitrião).</summary>
        public Carro Caminhonete { get; private set; }
        /// <summary>O capô do carro abandonado da cidade (em todas as máquinas: o carro não vai pela rede).</summary>
        public CapoDaCidade CarroAbandonado { get; private set; }
        /// <summary>O veado morto (no anfitrião), depois de o personagem ser criado.</summary>
        public Bicho Veado { get; private set; }
        /// <summary>Os itens do teste já foram para a mochila de alguém (pela cena ou por quem chamou <see cref="DarOsItensDoTeste"/>).</summary>
        public bool ItensDados { get; private set; }
        public readonly List<string> Resumo = new List<string>();

        Transform _raiz;
        VigiaDaFauna _vigia;
        bool _lixoPosto;

        // as sementes da lata e da caçamba do teste (marcam os pontos deste lixo na lista do LixoDaCidade)
        const int SementeDaLata = 0x7E5_0401, SementeDaCacamba = 0x7E5_0402;

        void Awake()
        {
            Instancia = this;
            Pronta = false;
            ComOJogador = false;
        }

        void OnDestroy()
        {
            if (Instancia == this)
            {
                Instancia = null;
                Pronta = false;
                ComOJogador = false;
            }
            // a vigia da fauna volta a mandar (ela fica entre as cenas) e o lixo do teste sai da lista (que é estática)
            if (_vigia != null) _vigia.enabled = true;
            if (_lixoPosto)
            {
                try { LixoDaCidade.Pontos.RemoveAll(EhLixoDoTeste); }
                catch (System.Exception e) { Debug.Log("[Teste do E] Não deu para tirar o lixo do teste da lista: " + e.Message); }
            }
            SairDaMata();   // (06/12/2026: os pontos da colheita e o vento da mata, CenaDeTesteDoE.Mata.cs)
        }

        IEnumerator Start()
        {
            // o MobiliaNovaDoMundo (Awake) já registrou os moldes; um quadro para os outros Awake/OnEnable
            yield return null;
            if (PortasDoMundo.Instancia != null) PortasDoMundo.Instancia.UsarMaterial(materialDaCasa);
            _raiz = new GameObject("Chão e casa").transform;
            _raiz.SetParent(transform, false);
            PorOChao();
            PorACasa();
            // (06/12/2026, Docs/31) a mata atrás da casa (CenaDeTesteDoE.Mata.cs): o chão, depois os pinheiros (com os do
            // machado), os troncos, a grama e as camadas antes do NavMesh, e o que se colhe depois dele
            Passo("o chão da mata", PorOChaoDaMata);
            Passo("as árvores do teste", PorAsArvores);
            // (o carro abandonado antes do NavMesh, que contorna a lataria, e antes da rede: o PecasDosCarros lê os capôs ao nascer)
            Passo("o carro abandonado", PorOCarroDaCidade);
            Passo("a mata do teste", PorAMata);
            AssarONavMesh();
            Passo("os mirtilos e os cogumelos para colher", PorAColheitaDaMata);
            Passo("o papel no chão", PorOPapel);
            yield return null;

            if (hospedarSozinho && NetworkManager.Singleton != null && !NetworkManager.Singleton.IsListening && SessaoOnline.Instancia != null)
                SessaoOnline.Instancia.HospedarLocal();
            // o anfitrião e os sistemas da rede de pé
            float limite = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < limite)
            {
                var nm = NetworkManager.Singleton;
                if (nm != null && nm.IsServer && ItensNoMundo.Instancia != null && ItensNoMundo.Instancia.IsSpawned
                    && MochilasNoChao.Instancia != null && MochilasNoChao.Instancia.IsSpawned
                    && ZombieManager.Instancia != null && ZombieManager.Instancia.IsSpawned) break;
                yield return null;
            }
            var rede = NetworkManager.Singleton;
            if (rede == null || !rede.IsServer)
            {
                Debug.Log("[Teste do E] Sem anfitrião: só a casa (o carro, os itens e os zumbis são do anfitrião).");
                yield break;
            }
            Passo("a caminhonete", PorACaminhonete);
            Passo("os itens no chão", PorOsItens);
            Passo("a mochila caída", PorAMochila);
            yield return PorAsConstrucoes();
            Passo("a fauna", PorAFauna);
            Passo("o lixo", PorOLixo);
            yield return PorOsZumbis();
            Pronta = true;
            Debug.Log("[Teste do E] Pronta: " + string.Join(" · ", Resumo));
            StartCoroutine(QuandoOJogadorChegar());
            StartCoroutine(CorDoLixo());
        }

        // (04/12/2026) cada parte da cena por si: a que falha escreve no Console e as outras seguem
        void Passo(string oQue, System.Action acao)
        {
            try { acao(); }
            catch (System.Exception e)
            {
                Debug.Log($"[Teste do E] Não deu para pôr {oQue}: {e}");
                Resumo.Add($"{oQue}: NÃO saiu (veja o Console)");
            }
        }

        // ------------------------------------------------------------------ o chão e a casa

        void PorOChao()
        {
            var chao = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chao.name = "Chão";
            chao.layer = 0;
            chao.transform.SetParent(_raiz, false);
            chao.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            chao.transform.localScale = new Vector3(140f, 1f, 140f);
            if (materialDoChao != null) chao.GetComponent<MeshRenderer>().sharedMaterial = materialDoChao;
            chao.isStatic = true;
        }

        // como a rua do Dia 0 (RuaDoDiaZero.PorCasaNova), com o saque nos móveis e as portas vivas (as folhas pelo PortasDoMundo)
        void PorACasa()
        {
            var M = Medidas.DoJogo;
            var p = PlantasDeCasa.Sortear(new System.Random(semente), M, false);
            Planta = p;
            var casa = new global::ZombieCityCleaner.Mundo.Casa(p, M) { portasVivas = true, nova = true };
            casa.Montar();
            Mobilia.Por(casa.moveis, casa.vis, casa.col, p.semente);
            if (p.espelhar) casa.col.Espelhar();
            var pontos = new List<PontoDeMovel>();
            foreach (var pm in casa.moveis) pontos.Add(p.espelhar ? pm.Espelhado() : pm);
            MalhaDaMobilia nova = null;
            if (MobiliaNova.Pronta)
            {
                MobiliaNova.Caixas(pontos, casa.col);
                nova = MobiliaNova.Desenho(pontos, p.semente);
            }
            var go = new GameObject("Casa");
            go.transform.SetParent(_raiz, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = casa.vis.ParaMesh("Casa do teste", p.espelhar);
            go.AddComponent<MeshRenderer>().sharedMaterial = materialDaCasa;
            Colisores.NovoVazio(go).sharedMesh = casa.col.ParaMesh("Casa do teste (colisão)");
            Casa = go.transform;
            if (nova != null) MobiliaDaConstrucao.Por(go, pontos, nova, p.semente, -100, comSaque: true);
            PortasDaConstrucao.Por(go, casa.portas, casa.janelas, p.semente);
            PisosEDentro(go, p, casa, M);
            // a porta da frente (a entrada fica na parede de frente, o -Z da casa): o nascimento 2,5 m para fora, olhando para ela
            var entrada = casa.Entrada;
            NaPorta = go.transform.TransformPoint(new Vector3(entrada.x, 0.1f, entrada.y - 2.5f));
            var giro = new float[4];
            var lugares = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                lugares[i] = NaPorta + go.transform.right * ((i - 1.5f) * 1.2f);
                giro[i] = go.transform.eulerAngles.y;
            }
            PontosDeNascimento.Definir(lugares, giro);
            Resumo.Add($"a casa {p.molde} ({p.W:F1} × {p.D:F1} m, {p.andares} andar(es), {pontos.Count} móveis, {casa.portas.Count} portas, {casa.janelas.Count} janelas)");
            MalhaDeObra.Devolver(casa.vis);
            MalhaDeObra.Devolver(casa.col);
        }

        static void PisosEDentro(GameObject go, Planta p, global::ZombieCityCleaner.Mundo.Casa casa, Medidas M)
        {
            var zonas = new List<Bounds>();
            var pisos = new List<Superficie>();
            float Sx(float v) => p.espelhar ? -v : v;
            foreach (var k in p.comodos)
            {
                float a = Sx(k.x0), b = Sx(k.x1);
                zonas.Add(new Bounds(new Vector3((a + b) / 2, casa.Base(k.andar), (k.z0 + k.z1) / 2), new Vector3(Mathf.Abs(b - a), 1f, k.z1 - k.z0)));
                pisos.Add(TerrenoDoMundo.SomDoPiso(k.piso ?? "Taco"));
            }
            var pz = go.AddComponent<PisoPorZona>();
            pz.zonas = zonas.ToArray();
            pz.superficies = pisos.ToArray();
            pz.resto = Superficie.Concreto;
            float baixo = casa.Base(p.porao ? -1 : 0), alto = casa.Base(p.andares - 1) + M.altura + M.forro;
            var centro = new Vector3(0f, (baixo + alto) / 2, 0f);
            var tamanho = new Vector3(p.W - 0.2f, alto - baixo, p.D - 0.2f);
            var dentro = new GameObject("Dentro");
            dentro.transform.SetParent(go.transform, false);
            dentro.transform.localPosition = centro;
            dentro.AddComponent<AreaInterna>().tamanho = tamanho;
            EcoSoDentro.Criar(go.transform, new Bounds(centro, tamanho));
        }

        // o NavMesh dos zumbis, pelos colisores do chão e da casa (sem o mapa, o NavMeshDoMundo não faz nada)
        void AssarONavMesh()
        {
            var superficie = gameObject.GetComponent<NavMeshSurface>();
            if (superficie == null) superficie = gameObject.AddComponent<NavMeshSurface>();
            superficie.agentTypeID = 0;
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            superficie.layerMask = 1 << 0;
            superficie.BuildNavMesh();
        }

        // ------------------------------------------------------------------ as árvores do teste do machado (em cada máquina)

        /// <summary>As árvores do teste (no Lakewood só com as árvores), ou null.</summary>
        public LakewoodNaCena Arvores { get; private set; }

        // (06/12/2026, o pedido do Pedro: avaliar os cortes do machado em 3ª pessoa e o tronco que escorrega do toco) 5
        // pinheiros de verdade à esquerda da casa, depois das fogueiras: o alto, o médio e o pequeno numa fileira, um alto e um
        // médio na de trás. O corte, a queda, as toras e o machado preso vão pela rede do "Mundo (teste)" (o MundoDeLakewood
        // só com as árvores), como no jogo.
        static readonly (global::ZombieCityCleaner.Mundo.Especie especie, float x, float z, float escala)[] ArvoresDoTeste =
        {
            (global::ZombieCityCleaner.Mundo.Especie.PinheiroAlto1, -16f, 0f, 1f),
            (global::ZombieCityCleaner.Mundo.Especie.PinheiroMedio1, -16f, 9f, 1f),
            (global::ZombieCityCleaner.Mundo.Especie.PinheiroPequeno1, -16f, 18f, 1f),
            (global::ZombieCityCleaner.Mundo.Especie.PinheiroAlto3, -26f, 4f, 0.9f),
            (global::ZombieCityCleaner.Mundo.Especie.PinheiroMedio3, -26f, 14f, 1f),
        };

        void PorAsArvores()
        {
            if (pinheiros == null || pinheiros.Length < 15)
            {
                Debug.Log("[Teste do E] Sem os pinheiros do Lakewood: as árvores do teste não saíram (rode de novo o menu Testes > Montar a cena do teste do E).");
                Resumo.Add("as árvores do teste NÃO saíram (rode o menu da cena de novo)");
                return;
            }
            Physics.SyncTransforms();
            var lista = new List<PlantaDaFloresta>();
            float chao = 0f;
            for (int i = 0; i < ArvoresDoTeste.Length; i++)
            {
                var (especie, x, z, escala) = ArvoresDoTeste[i];
                var pe = Chao(NaFrente(-Planta.W / 2f + x, z));
                if (i == 0) chao = pe.y;
                lista.Add(new PlantaDaFloresta { Especie = especie, Posicao = pe, Giro = (i * 73f + 20f) % 360f, Escala = escala });
            }
            // (06/12/2026) os pinheiros da mata atrás da casa, depois dos 5 do machado e na mesma chamada (cada bloco de 64 m é
            // plantado uma vez só: um segundo PlantarParaTeste no mesmo bloco não entraria)
            AnexarAsArvoresDaMata(lista);
            Arvores = LakewoodNaCena.SoComAsArvores(pinheiros, chao, _raiz);
            int postas = Arvores.PlantarParaTeste(lista);
            Resumo.Add($"{postas} pinheiros de {lista.Count}: {ArvoresDoTeste.Length} para o machado à esquerda da casa, depois das fogueiras (o alto, o médio e o pequeno na frente, um alto e um médio atrás)"
                       + (PinheirosDaMata > 0 ? $", e {PinheirosDaMata} na mata atrás da casa" : ""));
        }

        // ------------------------------------------------------------------ o carro abandonado e o papel (em cada máquina)

        /// <summary>
        /// (04/12/2026) Um carro abandonado da cidade, à direita, depois da caminhonete: o kit dos carros do mundo, como o
        /// ObjetosDoMundo.CriarComKit põe nos blocos (o capô que abre, as 4 rodas e o macaco, a colisão num filho que inclina com
        /// ele). As peças, as rodas e o macaco ficam no "Peças dos carros (teste)" da cena (o PecasDosCarros da Demo_Cidade): o
        /// PecasDosCarrosDoMundo do mundo confere a distância pelos dados do mapa, que aqui não existe.
        /// </summary>
        void PorOCarroDaCidade()
        {
            if (carroDaCidade == null || pecasDosCarros == null)
            {
                Debug.Log("[Teste do E] Sem o carro abandonado: falta o kit do carro ou o \"Peças dos carros (teste)\" na cena (rode de novo o menu Testes > Montar a cena do teste do E).");
                Resumo.Add("o carro abandonado NÃO saiu (rode o menu da cena de novo)");
                return;
            }
            Physics.SyncTransforms();
            var lugar = Chao(NaFrente(Planta.W / 2f + 6f, 11f));
            var go = Instantiate(carroDaCidade, _raiz);
            go.name = "Carro abandonado";
            go.transform.SetPositionAndRotation(lugar, Quaternion.Euler(0f, Casa.eulerAngles.y + 30f, 0f));
            var capo = go.GetComponentInChildren<CapoDaCidade>(true);
            if (capo == null)
            {
                Destroy(go);
                Debug.Log("[Teste do E] O kit " + carroDaCidade.name + " não tem o CapoDaCidade: o carro abandonado não saiu.");
                Resumo.Add("o carro abandonado NÃO saiu (o kit sem o capô)");
                return;
            }
            capo.pecas = pecasDosCarros;
            capo.indice = 0;
            pecasDosCarros.capos = new[] { capo };
            var malha = go.GetComponent<MeshFilter>();
            var colisao = new GameObject("Colisão").transform;
            colisao.SetParent(go.transform, false);
            if (malha != null && malha.sharedMesh != null) CaixasDoCarro(colisao.gameObject, malha.sharedMesh.bounds);
            capo.colisao = colisao;
            CarroAbandonado = capo;
            Resumo.Add($"o carro abandonado ({capo.nome}) à direita, depois da caminhonete: o capô, as rodas e o macaco");
        }

        // as caixas do carro do mundo (as mesmas do ObjetosDoMundo.CaixasDoCarro): o corpo até a altura do capô, inteiro, e a
        // cabine em cima, só no meio do comprimento (o capô e o porta-malas ficam livres por cima, para o pulo)
        static void CaixasDoCarro(GameObject go, Bounds b)
        {
            float capo = b.min.y + b.size.y * 0.6f;
            var corpo = go.AddComponent<BoxCollider>();
            corpo.center = new Vector3(b.center.x, (b.min.y + capo) * 0.5f, b.center.z);
            corpo.size = new Vector3(b.size.x, capo - b.min.y, b.size.z);
            var cabine = go.AddComponent<BoxCollider>();
            bool emZ = b.size.z >= b.size.x;
            cabine.center = new Vector3(b.center.x, (capo + b.max.y) * 0.5f, b.center.z);
            cabine.size = emZ ? new Vector3(b.size.x * 0.94f, b.max.y - capo, b.size.z * 0.52f)
                              : new Vector3(b.size.x * 0.52f, b.max.y - capo, b.size.z * 0.94f);
        }

        /// <summary>
        /// (04/12/2026) Um papel largado no chão, 1,5 m para fora de onde se nasce: o aviso de fechamento da loja de armas (o
        /// texto do Resources/Documentos/LojaDeArmas.txt), pelo mesmo PapeisDoLugar.Um que o hospital usa. [E] Ler.
        /// </summary>
        void PorOPapel()
        {
            Documento doc = null;
            if (!Documento.DoArquivo("Documentos/LojaDeArmas").TryGetValue("fechamento", out doc))
                foreach (var d in Documento.DoArquivo("Documentos/Hospital").Values) { doc = d; break; }
            if (doc == null)
            {
                Debug.Log("[Teste do E] Sem o texto de um papel (Resources/Documentos): o papel no chão não saiu.");
                Resumo.Add("o papel no chão NÃO saiu (sem o texto)");
                return;
            }
            // na frente de onde se nasce; longe da mochila caída (a entrada pode ficar do lado dela)
            var porta = Casa.InverseTransformPoint(NaPorta);
            float x = porta.x + 0.3f, z = -Planta.D / 2f - porta.z + 1.5f;
            if (Mathf.Abs(x - (-Planta.W / 2f + 2.5f)) < 1.4f && Mathf.Abs(z - 4f) < 1.4f) x += 1.6f;
            Physics.SyncTransforms();
            var ponto = Chao(NaFrente(x, z)) + Vector3.up * 0.01f;
            var giro = Quaternion.Euler(0f, Casa.eulerAngles.y + 160f, 0f);
            var papel = new PapeisDoLugar.Papel
            {
                id = doc.id, forma = Forma.Folha, lugar = _raiz.InverseTransformPoint(ponto), giro = Quaternion.Inverse(_raiz.rotation) * giro,
            };
            PapeisDoLugar.Um(papel, doc, _raiz, null);
            Resumo.Add("o papel no chão (o aviso da loja de armas), logo na frente de onde se nasce");
        }

        // ------------------------------------------------------------------ o que fica na frente (no anfitrião)

        Vector3 NaFrente(float x, float z) => Casa.TransformPoint(new Vector3(x, 0f, -Planta.D / 2f - z));

        void PorACaminhonete()
        {
            if (caminhonete == null) return;
            var lugar = NaFrente(Planta.W / 2f - 2.5f, 6.5f) + Vector3.up * 0.5f;
            var nova = Instantiate(caminhonete, lugar, Quaternion.Euler(0f, Casa.eulerAngles.y + 90f, 0f));
            nova.name = caminhonete.name;
            var carro = nova.GetComponent<Carro>();
            if (carro != null)
            {
                carro.ArrumadoDeFabrica();
                carro.combustivel = 0.6f;
            }
            nova.GetComponent<NetworkObject>().Spawn(true);
            Caminhonete = carro;
            Resumo.Add("a caminhonete na frente (macaco e estepe)");
        }

        // largados no chão: na frente da porta e logo depois dela, dentro
        void PorOsItens()
        {
            var itens = ItensNoMundo.Instancia;
            var porta = NaPorta;
            var dentro = porta + Casa.forward * 4f;
            itens.Criar(Item.Pistola, porta + Casa.right * 1.4f + Casa.forward * 0.6f, 30f, 8);
            itens.Criar(Item.Comida, porta - Casa.right * 1.3f + Casa.forward * 0.4f, 80f);
            itens.Criar(Item.Municao9mm, porta - Casa.right * 1.8f - Casa.forward * 0.6f, 10f, 24);
            itens.Criar(Item.Machado, porta + Casa.right * 2.2f - Casa.forward * 1.2f, 140f);
            itens.Criar(Item.Agua, Chao(dentro + Casa.right * 0.4f), 0f);
            itens.Criar(Item.Atadura, Chao(dentro - Casa.right * 0.5f + Casa.forward * 0.3f), 45f);
            Resumo.Add("6 itens no chão (4 na frente, 2 logo depois da porta)");
        }

        // o chão de verdade embaixo do ponto (o piso da casa fica acima do terreno)
        static Vector3 Chao(Vector3 p)
        {
            return Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var h, 4f, 1 << 0, QueryTriggerInteraction.Ignore) ? h.point : p;
        }

        void PorAMochila()
        {
            var itens = new List<ItemNaMochila>
            {
                new ItemNaMochila { item = Item.Faca, qtd = 1 },
                new ItemNaMochila { item = Item.Bandagem, qtd = 1, x = 2 },
                new ItemNaMochila { item = Item.Feijao, qtd = 1, x = 3 },
            };
            var pos = NaFrente(-Planta.W / 2f + 2.5f, 4f);
            ushort id = MochilasNoChao.Instancia.Criar(pos, 20f, "Mochila do teste", Item.MochilaMedia, itens, 12);
            Resumo.Add(id != 0 ? "a mochila caída na frente" : "a mochila NÃO saiu");
        }

        // ------------------------------------------------------------------ as construções (no anfitrião)

        // (04/12/2026) as construções esperam a lista da rede e a chave do jogador local (o dono delas: a cama só é recolhida por
        // quem montou)
        IEnumerator PorAsConstrucoes()
        {
            float limite = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < limite)
            {
                var c = ConstrucoesNoMundo.Instancia;
                var j = JogadorRede.Local;
                if (c != null && c.IsSpawned && j != null && j.IsSpawned && j.Chave.Value != 0) break;
                yield return null;
            }
            Passo("as construções", MontarAsConstrucoes);
        }

        // a chave do dono, como o ConstrucoesNoMundo.ChaveDe: a do personagem (a que vale em qualquer partida) ou, sem ela, a conexão
        static ulong DonoDoTeste()
        {
            var j = JogadorRede.Local;
            if (j == null) return NetworkManager.ServerClientId;
            return j.Chave.Value != 0 ? j.Chave.Value : j.OwnerClientId;
        }

        /// <summary>
        /// (04/12/2026) As construções que o jogador monta, já montadas, com os valores que o anfitrião dá ao montar o kit (o
        /// ConstrucoesNoMundo.MontarRpc, que só aceita o kit da mochila de quem pede, a até 5 m dele): pelo
        /// <see cref="ConstrucoesNoMundo.Restaurar"/>, o mesmo do save (a fogueira com os segundos de fogo que faltam), e o
        /// tapete de pregos pelo <c>MontarArmadilhaSemKit</c> da emboscada dos rebeldes. À esquerda da casa, a fogueira acesa
        /// (30 min de lenha: cabe mais), a cama ao lado, a fogueira apagada e a mesa de oficina; uns 18 m na frente, o núcleo
        /// da base (nível 1, 12 m de área) com a barricada solta e o portão de toras dentro da área, e o tapete depois dele.
        /// </summary>
        void MontarAsConstrucoes()
        {
            var mundo = ConstrucoesNoMundo.Instancia;
            if (mundo == null || !mundo.IsSpawned)
            {
                Debug.Log("[Teste do E] Sem o ConstrucoesNoMundo na rede: as construções não saíram.");
                Resumo.Add("as construções NÃO saíram (sem o ConstrucoesNoMundo na rede)");
                return;
            }
            ulong dono = DonoDoTeste();
            float y = Casa.eulerAngles.y;
            float lado = -Planta.W / 2f - 4.5f;
            var lista = new List<Construcao>
            {
                Montada(Item.Fogueira, lado, 5f, y, ConstrucoesNoMundo.MaximoDeLenha * 0.75f, dono),
                Montada(Item.Cama, lado - 2.6f, 5f, y, 0f, dono),
                Montada(Item.Fogueira, lado, 9.5f, y + 40f, 0f, dono),
                Montada(Item.MesaDeFerramentas, lado - 1.5f, 13f, y + 180f, ConstrucoesNoMundo.VidaDaMesa, dono),
                Montada(Item.NucleoDaBase, -3f, 18f, y, 1f, dono),
                Montada(Item.Barricada, -9f, 18f, y, ArmadilhasDoJogador.VidaDaBarricadaSolta(0, false), dono),
                Montada(Item.PortaoDeToras, 4f, 18f, y, ConstrucoesNoMundo.VidaDoPortao, dono),
            };
            mundo.Restaurar(lista);
            int montadas = mundo.Copia().Count;
            if (montadas < lista.Count) Debug.Log($"[Teste do E] Só {montadas} de {lista.Count} construções entraram na lista.");
            Resumo.Add("a fogueira acesa (30 min de lenha), a cama ao lado e a fogueira apagada, à esquerda da casa");
            Resumo.Add("a mesa de oficina montada, à esquerda, depois das fogueiras");
            Resumo.Add("o núcleo da base a uns 18 m da frente, com a barricada solta à esquerda e o portão de toras à direita");
            ushort tapete = mundo.MontarArmadilhaSemKit(Item.TapetePregos, NaFrente(-3f, 22.5f), y, dono, 0, false);
            if (tapete == 0) Debug.Log("[Teste do E] O tapete de pregos não saiu (o MontarArmadilhaSemKit devolveu 0).");
            Resumo.Add(tapete != 0 ? "o tapete de pregos uns 4 m depois do núcleo" : "o tapete de pregos NÃO saiu");
        }

        Construcao Montada(Item tipo, float x, float z, float giro, float valor, ulong dono) =>
            new Construcao { tipo = tipo, pos = Chao(NaFrente(x, z)), giro = giro, valor = valor, dono = dono };

        // ------------------------------------------------------------------ a fauna e o lixo (no anfitrião)

        /// <summary>
        /// (04/12/2026) A fauna do jogo (o FaunaDoMundo: a carcaça, o carnear e o lixo revirado passam por ela). A vigia só a cria
        /// com o mundo sorteado ou o Lakewood prontos, e a desfaz sem eles: aqui ela fica desligada enquanto a cena existe. Sem
        /// o mapa, nenhum bicho nasce sozinho (o Povoar não faz nada): só o veado da cena (e os urubus dos restos, como no jogo).
        /// </summary>
        void PorAFauna()
        {
            if (FaunaDoMundo.Instancia == null)
            {
                _vigia = FindAnyObjectByType<VigiaDaFauna>();
                if (_vigia != null) _vigia.enabled = false;
                FaunaDoMundo.Criar(gameObject.scene);
            }
            Resumo.Add(FaunaDoMundo.Instancia != null ? "a fauna ligada (sem o mapa: só os bichos que a cena põe)" : "a fauna NÃO ligou");
        }

        static bool EhLixoDoTeste(LixoDaCidade.Ponto p) => p.semente == SementeDaLata || p.semente == SementeDaCacamba;

        /// <summary>
        /// (04/12/2026) A lata de lixo na frente do canto direito da casa e a caçamba do lado dela: dois pontos na lista do lixo
        /// da cidade (<see cref="LixoDaCidade.Pontos"/>, que sem o mapa fica vazia), que o LixoDaCidade da fauna desenha com o
        /// LixoNaMira, como os do Lakewood ([Segure E] Revirar; depois, [E] o que sobrou dentro).
        /// </summary>
        void PorOLixo()
        {
            if (FaunaDoMundo.Instancia == null)
            {
                Debug.Log("[Teste do E] Sem a fauna, o lixo não sai (o LixoDaCidade e o revirar são dela).");
                Resumo.Add("o lixo NÃO saiu (sem a fauna)");
                return;
            }
            var pontos = LixoDaCidade.Pontos;
            pontos.RemoveAll(EhLixoDoTeste);   // (o de um Play de antes: a lista é estática)
            float y = Casa.eulerAngles.y;
            pontos.Add(new LixoDaCidade.Ponto { pos = Chao(NaFrente(Planta.W / 2f + 2f, 1.5f)), giro = y, tipo = TipoDeLixo.Lata, quantas = 1, semente = SementeDaLata });
            pontos.Add(new LixoDaCidade.Ponto { pos = Chao(NaFrente(Planta.W / 2f + 2.6f, -2.5f)), giro = y + 90f, tipo = TipoDeLixo.Cacamba, quantas = 1, semente = SementeDaCacamba });
            _lixoPosto = true;
            LixoDaCidade.ConferirAgora();
            Resumo.Add("a lata de lixo na frente do canto direito da casa e a caçamba do lado dela");
        }

        // o lixo da cidade pega o material do Lakewood ou do mundo sorteado, que aqui não existem (sairia sem material): o da
        // cidade (ou o das casas) no lugar, no lixo de pé e no espalhado (quando ele aparece, ou volta perto do jogador)
        IEnumerator CorDoLixo()
        {
            var espera = new WaitForSeconds(1f);
            while (true)
            {
                var m = materialDaCidade != null ? materialDaCidade : materialDaCasa;
                if (m != null && _lixoPosto)
                    foreach (var lixo in FindObjectsByType<LixoNaMira>(FindObjectsSortMode.None))
                        foreach (var r in lixo.GetComponentsInChildren<MeshRenderer>(true))
                            if (r.sharedMaterial == null) r.sharedMaterial = m;
                yield return espera;
            }
        }

        // ------------------------------------------------------------------ com o jogador (no anfitrião)

        // o personagem criado (a tela de criar, ou o salvo) e o começo dele no anfitrião (o salvo troca a mochila inteira): os
        // itens do teste e o veado (a fauna recolhe as carcaças longe de todos, e sem ninguém criado, todos estão longe)
        IEnumerator QuandoOJogadorChegar()
        {
            JogadorRede j;
            while ((j = JogadorRede.Local) == null || !j.IsSpawned || !j.Criado || j.Inventario == null) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            if (!ItensDados)
                Passo("os itens do teste", () =>
                {
                    string dados = DarOsItensDoTeste(j.Inventario);
                    Resumo.Add(dados != null ? "os itens do teste na mochila: " + dados : "os itens do teste NÃO foram dados");
                });
            Passo("o veado morto", PorOVeado);
            ComOJogador = true;
            Debug.Log("[Teste do E] Com o jogador: " + string.Join(" · ", Resumo));
        }

        // o que se usa no teste do E (o que não couber na mochila cai aos pés, como no jogo)
        static readonly (Item item, int n)[] ItensDoTeste =
        {
            (Item.Faca, 1), (Item.Madeira, 4), (Item.Gravetos, 4), (Item.Espeto, 2), (Item.Panela, 1), (Item.CarneCrua, 2),
            (Item.TabuasBarricada, 2), (Item.Pregos, 10), (Item.Galao, 1), (Item.Gazua, 1), (Item.Macaco, 1),
            (Item.CabecaDoOco, 3),
        };

        /// <summary>
        /// Só no anfitrião (04/12/2026): o que se usa no teste do E vai para a mochila (o que não couber cai aos pés, como no
        /// jogo): a mochila grande, se ele está sem uma; a faca (carnear o veado); 4 madeiras e 4 gravetos (a lenha da
        /// fogueira); 2 espetos, a panela e 2 carnes cruas (assar); 2 tábuas para barricada e 10 pregos (a barricada de tábuas
        /// numa porta ou janela, que também pede o nó da árvore); o galão (o tanque da caminhonete); a gazua (as portas
        /// trancadas); o macaco e um pneu (as rodas do carro abandonado); e 3 cabeças de Oco (subir o núcleo da base para o
        /// nível 2). Sem o inventário, o do jogador local. A cena chama sozinha depois de o personagem ser criado; um harness de
        /// teste pode chamar também (antes de criar, o personagem salvo trocaria a mochila). Devolve o resumo (null: nada).
        /// </summary>
        public string DarOsItensDoTeste(InventarioJogador inventario = null)
        {
            if (inventario == null && JogadorRede.Local != null) inventario = JogadorRede.Local.Inventario;
            if (inventario == null || !inventario.IsServer)
            {
                Debug.Log("[Teste do E] Os itens do teste só são dados no anfitrião, com o jogador na cena.");
                return null;
            }
            bool mochila = inventario.MochilaVestida.Value == Item.Nada;
            if (mochila) inventario.EntregarItem(Item.MochilaGrande, 1);
            foreach (var (item, n) in ItensDoTeste) inventario.EntregarItem(item, n);
            // (05/12/2026, Docs/29) o pneu vai sempre para as mãos: ele fica no chão, do lado (senão, o teste começava de mãos
            // ocupadas, sem arma)
            var t = inventario.transform;
            ItensNoMundo.Instancia?.Criar(Item.Pneu, t.position + t.right * 1.3f + t.forward * 0.4f, t.eulerAngles.y + 30f, 80);
            ItensDados = true;
            return (mochila ? "a mochila grande, " : "") + "a faca, 4 madeiras, 4 gravetos, 2 espetos, a panela, 2 carnes cruas, 2 tábuas, "
                   + "10 pregos, o galão, a gazua, o macaco e 3 cabeças de Oco (e um pneu de 80% no chão, do lado)";
        }

        /// <summary>
        /// (04/12/2026) Um veado (o macho) à direita, uns 20 m da frente, morto pelo caminho de um tiro do jogo
        /// (FaunaDoMundo.Acertar, sem autor: nada vai para o XP nem para o caderno): a carcaça para carnear com a faca na mão.
        /// </summary>
        void PorOVeado()
        {
            var fauna = FaunaDoMundo.Instancia;
            if (fauna == null || !fauna.Servidor)
            {
                Debug.Log("[Teste do E] Sem a fauna no anfitrião: o veado morto não saiu.");
                Resumo.Add("o veado morto NÃO saiu (sem a fauna)");
                return;
            }
            var b = fauna.Nascer(Especie.Veado, Variante.Macho, NaFrente(Planta.W / 2f + 7f, 20f), Casa.eulerAngles.y + 70f, null);
            if (b == null)
            {
                Debug.Log("[Teste do E] O veado não nasceu (sem um número livre na fauna).");
                Resumo.Add("o veado morto NÃO saiu");
                return;
            }
            fauna.Acertar(b.Id, b.Geracao, 1000f, b.transform.position + Vector3.up * b.Altura * 0.6f, false, true, null);
            if (!b.Morto) Debug.Log("[Teste do E] O tiro do teste não matou o veado (ele está vivo e vai fugir).");
            Veado = b;
            Resumo.Add(b.Morto ? "um veado morto para carnear (com a faca), à direita, uns 20 m da frente" : "o veado NÃO morreu");
        }

        // ------------------------------------------------------------------ os zumbis (no anfitrião)

        // os corpos: zumbis que nascem e caem logo (o corpo de verdade e o recipiente de revistar); depois os vivos, longe
        IEnumerator PorOsZumbis()
        {
            var zm = ZombieManager.Instancia;
            int corpos = 0, vivos = 0;
            for (int i = 0; i < corposDeZumbi; i++)
                if (zm.CriarUm(NaFrente(-1.5f + i * 2.2f, 9f + i * 1.5f), 180f + i * 40f, false)) corpos++;
            yield return new WaitForSeconds(1.2f);
            zm.MatarTodos();
            yield return new WaitForSeconds(1.5f);
            for (int i = 0; i < zumbisVivos; i++)
                if (zm.CriarUm(NaFrente(8f + i * 3f, 26f), 0f, false)) vivos++;
            Resumo.Add($"{corpos} corpos de zumbi para revistar, {vivos} zumbi(s) vivo(s) a uns 25 m");
        }
    }
}
