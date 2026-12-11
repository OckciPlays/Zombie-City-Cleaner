using System.IO;
using System.Linq;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// As armas e os itens (a comida e a água, da Parte 7): a importação dos braços de primeira pessoa de cada um, das
    /// animações de arma longa do corpo, das armas e dos itens avulsos e dos ícones do inventário; as malhas; o Animator
    /// dos braços e os override de cada arma e item; o prefab do jogador (pela <see cref="MontagemDaRede"/>); e, na
    /// cena, o painel de armas do bunker e o "Itens no mundo".
    /// Menu: Zombie City Cleaner > Montar armas. Pode rodar de novo (o painel e os itens precisam da cidade montada, com
    /// o móvel "Painel_Armas" no salão do bunker e as marcas "Lugar de item").
    /// </summary>
    public static partial class MontagemDasArmas
    {
        const string Arte = "Assets/_Game/Art/Characters/Jogador";
        const string Malhas = Arte + "/Malhas";
        internal const string ControladorFP = Arte + "/Jogador_FP.controller";
        const string ControladorTP = Arte + "/Jogador_TP.controller";
        const string FbxArmas = Arte + "/Armas.fbx";
        const string FbxItens = Arte + "/Itens.fbx";
        /// <summary>As 3 mochilas e o coldre (Blender/equipamentos.py, no repositório).</summary>
        const string FbxEquipamentos = Arte + "/Equipamentos.fbx";
        /// <summary>As caixas de munição, uma por calibre (Blender/municao.py, no repositório).</summary>
        const string FbxMunicao = Arte + "/Municao.fbx";
        /// <summary>As peças do motor: a vela, a bateria e o radiador (Blender/pecas.py, no repositório).</summary>
        const string FbxPecas = Arte + "/Pecas.fbx";
        /// <summary>A sinuca: as 2 caixas de bolas e os 4 tacos (Blender/sinuca.py, no repositório).</summary>
        const string FbxSinuca = Arte + "/Sinuca.fbx";
        /// <summary>O saque (31/10/2026): a comida, a bebida, os remédios, os materiais e os kits (Blender/loot.py).</summary>
        internal const string FbxLoot = Arte + "/Loot.fbx";
        /// <summary>
        /// A sucata e as munições de sucata (09/11/2026, o Blender/sucata_itens.py): Item_&lt;modelo&gt;_corpo, no formato do
        /// Loot.fbx (os Painel_* são da 2ª leva).
        /// </summary>
        internal const string FbxLootSucata = Arte + "/Loot_Sucata.fbx";
        const string PastaIcones = "Assets/_Game/Art/UI/Icones";
        internal const string MaterialArma = Arte + "/Materials/Pistola.mat";
        const string MaterialPersonagem = Arte + "/Materials/Jogador_Variacao0.mat";

        internal static readonly string[] ClipesFP = { "Idle", "Walk", "Run", "Fire", "DryFire", "Reload", "Sacar" };
        static readonly string[] ClipesTP = { "Idle", "Walk", "Run", "Aim", "Fire" };
        static readonly string[] EmLaco = { "Idle", "Walk", "Run", "Aim" };
        /// <summary>
        /// As vagas do painel de armas (o VAGAS_DO_PAINEL do cidade_moveis.py): a arma de cada uma, o x (do painel, na
        /// Unity) e a altura do apoio, do chão. As longas de cima para baixo, à esquerda; as pistolas numa coluna.
        /// </summary>
        static readonly (TipoDeArma dono, float x, float y)[] VagasDoPainel =
        {
            (TipoDeArma.Sniper, -0.6f, 2.75f), (TipoDeArma.Rifle, -0.6f, 2.27f), (TipoDeArma.Espingarda, -0.6f, 1.85f),
            (TipoDeArma.Submetralhadora, -0.6f, 1.35f), (TipoDeArma.Pistola, 0.85f, 2.7f), (TipoDeArma.Pistola, 0.85f, 2.25f),
            (TipoDeArma.Pistola, 0.85f, 1.8f), (TipoDeArma.Pistola, 0.85f, 1.35f),
        };
        /// <summary>A frente das ripas do painel, a partir da parede (a arma encosta nela).</summary>
        const float FrenteDoPainel = 0.04f;

        /// <summary>
        /// Os braços de primeira pessoa de um modelo (na ordem de Itens.Modelos: as armas, a lata e a garrafa; depois, os
        /// punhos da mão vazia, Itens.Punhos, e a mão com o taco de sinuca, Itens.TacoFP).
        /// </summary>
        public static string FbxFP(int modelo) => $"{Arte}/Jogador_FP_{Itens.ArquivoDosBracosFP(modelo)}.fbx";
        /// <summary>A malha avulsa de um modelo: Arma_&lt;nome&gt; ou Item_&lt;nome&gt; (origem onde a mão segura, topo em +Y).</summary>
        public static string MalhaDo(int modelo) => $"{Malhas}/{(modelo < Armas.Quantas ? "Arma" : "Item")}_{Itens.Modelos[modelo]}.asset";
        // (as armas de sucata, 09/11/2026, usam os controladores da real; o rifle de sucata com os braços próprios, 11/11/2026,
        // o dele: Armas.BracosFP)
        public static string ControladorFPDa(int modelo)
        {
            string nome = modelo >= 0 && modelo < Armas.Quantas ? Armas.BracosFP((TipoDeArma)modelo) : Itens.ModeloFP(modelo);
            return nome == Armas.Modelos[0] ? ControladorFP : $"{Arte}/Jogador_FP_{nome}.overrideController";
        }
        /// <summary>Uma arma de sucata com os braços de primeira pessoa próprios, fora os da real (o rifle de sucata, 11/11/2026).</summary>
        public static bool BracosProprios(int arma) =>
            arma >= 0 && arma < Armas.Quantas && Armas.BracosFP((TipoDeArma)arma) != Armas.Modelos[(int)Armas.Real((TipoDeArma)arma)];
        /// <summary>
        /// Os braços próprios de uma arma de sucata: a importação do FBX (a mesma dos outros braços) e o override do controlador
        /// dos braços (os clipes dele, com os mesmos nomes). O corpo continua o da real.
        /// </summary>
        internal static void PrepararBracosProprios(int arma)
        {
            if (!BracosProprios(arma)) return;
            ImportarFP(FbxFP(arma));
            MontarOverride(ControladorFP, FbxFP(0), FbxFP(arma), ClipesFP, c => c, ControladorFPDa(arma));
        }
        public static string ControladorTPDa(int arma)
        {
            arma = (int)Armas.Real((TipoDeArma)arma);
            return arma == 0 ? ControladorTP : $"{Arte}/Jogador_TP_{Armas.Modelos[arma]}.overrideController";
        }
        /// <summary>O corpo com a mão vazia (a guarda e o soco) ou com comida e água na mão.</summary>
        public static string ControladorTPDasMaos => $"{Arte}/Jogador_TP_Maos.overrideController";
        /// <summary>O ícone do inventário, colorido, na proporção das células do item (renderizado no Blender pelo itens.py).</summary>
        public static string IconeDo(int modelo) => $"{PastaIcones}/Icone_{Itens.Modelos[modelo]}.png";
        /// <summary>A foto do item, para os detalhes da tela do inventário (itens.py).</summary>
        public static string FotoDo(int modelo) => $"{PastaIcones}/Foto_{Itens.Modelos[modelo]}.png";
        /// <summary>A malha de um equipamento (as mochilas e o coldre, na ordem do enum Item): Equip_&lt;modelo&gt;.</summary>
        public static string MalhaDoEquipamento(int k) => $"{Malhas}/Equip_{Itens.ModeloDoEquipamento(k)}.asset";
        public static string IconeDoEquipamento(int k) => $"{PastaIcones}/Icone_{Itens.ModeloDoEquipamento(k)}.png";
        public static string FotoDoEquipamento(int k) => $"{PastaIcones}/Foto_{Itens.ModeloDoEquipamento(k)}.png";
        /// <summary>A malha de uma caixa de munição (na ordem de Calibre): Mun_&lt;modelo&gt;.</summary>
        public static string MalhaDaMunicao(int k) => $"{Malhas}/Mun_{Itens.ModeloDaMunicao(k)}.asset";
        public static string IconeDaMunicao(int k) => $"{PastaIcones}/Icone_{Itens.ModeloDaMunicao(k)}.png";
        public static string FotoDaMunicao(int k) => $"{PastaIcones}/Foto_{Itens.ModeloDaMunicao(k)}.png";
        /// <summary>A malha de uma peça do motor (na ordem do enum Item): Peca_&lt;modelo&gt;.</summary>
        public static string MalhaDaPeca(int k) => $"{Malhas}/Peca_{Itens.ModeloDaPeca(k)}.asset";
        public static string IconeDaPeca(int k) => $"{PastaIcones}/Icone_{Itens.ModeloDaPeca(k)}.png";
        public static string FotoDaPeca(int k) => $"{PastaIcones}/Foto_{Itens.ModeloDaPeca(k)}.png";
        /// <summary>A malha de uma coisa da sinuca (na ordem do enum Item): Sinuca_&lt;modelo&gt;.</summary>
        public static string MalhaDaSinuca(int k) => $"{Malhas}/Sinuca_{Itens.ModeloDaSinuca(k)}.asset";
        public static string IconeDaSinuca(int k) => $"{PastaIcones}/Icone_{Itens.ModeloDaSinuca(k)}.png";
        public static string FotoDaSinuca(int k) => $"{PastaIcones}/Foto_{Itens.ModeloDaSinuca(k)}.png";
        public static string MalhaDoLoot(int k) => $"{Malhas}/Loot_{Itens.ModeloDoLoot(k)}.asset";
        public static string IconeDoLoot(int k) => $"{PastaIcones}/Icone_{Itens.ModeloDoLoot(k)}.png";
        public static string FotoDoLoot(int k) => $"{PastaIcones}/Foto_{Itens.ModeloDoLoot(k)}.png";
        /// <summary>As malhas do saque (Loot_*), das peças do Loot.fbx (null nas que ainda não existem).</summary>
        internal static Mesh[] MalhasDoLoot() => Enumerable.Range(0, Itens.QuantosLoots).Select(k => AssetDatabase.LoadAssetAtPath<Mesh>(MalhaDoLoot(k))).ToArray();

        // junta as peças do Loot.fbx em Loot_<modelo> (as que existem nele)
        internal static void JuntarLoot()
        {
            if (!File.Exists(FbxLoot)) return;
            var nomes = AssetDatabase.LoadAllAssetsAtPath(FbxLoot).OfType<Mesh>().Select(m => m.name).ToList();
            for (int k = 0; k < Itens.QuantosLoots; k++)
                if (System.Array.IndexOf(ItensDaCaca.Todos, Itens.DoLoot(k).item) >= 0) continue;   // a caça e o bagre: caixinhas feitas no Play
                else if (nomes.Any(n => n.StartsWith(Itens.ModeloDoLoot(k) + "_"))) Juntar(FbxLoot, Itens.ModeloDoLoot(k) + "_", MalhaDoLoot(k));
                else if (!JuntarDaSucata(Itens.ModeloDoLoot(k), MalhaDoLoot(k)))
                    Debug.LogWarning($"O {Itens.ModeloDoLoot(k)} não está no Loot.fbx (rode o Blender/loot.py).");
            MontagemDoSaque.JuntarMontadas();
            MontagemDoFumo.JuntarBituca();
        }
        /// <summary>
        /// O item da sucata (09/11/2026) do <see cref="FbxLootSucata"/> (Item_&lt;modelo&gt;_*) numa malha só; false se ele
        /// não está lá.
        /// </summary>
        internal static bool JuntarDaSucata(string modelo, string caminho)
        {
            string prefixo = $"Item_{modelo}_";
            // (e as melhorias das armas de sucata, 10/11/2026: o Loot_Acessorios.fbx, do Blender/Armas/sucata_acessorios.py)
            foreach (var fbx in new[] { FbxLootSucata, MontagemDasMelhorias.FbxItens })
            {
                if (!File.Exists(fbx) || !AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().Any(m => m.name.StartsWith(prefixo))) continue;
                Juntar(fbx, prefixo, caminho);
                return true;
            }
            return false;
        }

        /// <summary>A caixa de munição: do Municao.fbx, ou a de sucata (a lata e a caixinha) do Loot_Sucata.fbx.</summary>
        internal static void JuntarMunicao(int k)
        {
            string prefixo = Itens.ModeloDaMunicao(k) + "_";
            if (AssetDatabase.LoadAllAssetsAtPath(FbxMunicao).OfType<Mesh>().Any(m => m.name.StartsWith(prefixo))) Juntar(FbxMunicao, prefixo, MalhaDaMunicao(k));
            else if (!JuntarDaSucata(Itens.ModeloDaMunicao(k), MalhaDaMunicao(k))) Debug.LogWarning($"A {Itens.ModeloDaMunicao(k)} não tem modelo.");
        }

        /// <summary>As armas novas trazem as peças avulsas num FBX próprio (Armas_Sniper.fbx), fora do Armas.fbx.</summary>
        static string FbxAvulsaDa(int arma) => $"{Arte}/Armas_{Armas.Modelos[arma]}.fbx";
        /// <summary>Os itens novos também (Itens_Faca.fbx, do Blender/Armas/faca.py), fora do Itens.fbx.</summary>
        static string FbxAvulsaDoItem(int modelo) => $"{Arte}/Itens_{Itens.Modelos[modelo]}.fbx";
        /// <summary>A arma cujas animações o corpo usa (a sniper usa as do rifle).</summary>
        static int CorpoDa(int arma) => (int)(Armas.Todas[arma].corpoComo ?? (TipoDeArma)arma);

        /// <summary>
        /// Os personagens: desde 28/10/2026, só o principal em blocos (Modelo 3D/Principal na pasta de arte, o
        /// bloco_exportar.py): Personagem_&lt;modelo&gt;.fbx (o esqueleto, o corpo numa malha só, Jogador_Corpo, as armas e os
        /// itens presos ao weapon.R, Arma_&lt;modelo&gt;, com a boca do cano, Boca_&lt;modelo&gt;, e as peças que mexem nos
        /// ossos delas, e as ações como clipes, com os nomes de lá) e a textura Personagem_&lt;modelo&gt;.png. Os retratos da
        /// tela de escolha ficam em Art/UI/Personagens/Resources.
        /// </summary>
        public const string ArtePersonagens = "Assets/_Game/Art/Characters/Personagens";
        public static string FbxDoPersonagem(int p) => $"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}.fbx";
        /// <summary>O controlador do corpo do personagem (as pernas e, do peito para cima, a pistola; as outras armas, os
        /// itens e os punhos são override dele).</summary>
        public static string ControladorDoCorpo(int p) => $"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}_Corpo.controller";
        /// <summary>A máscara da camada de cima: o peito e tudo o que sai dele (o pescoço, a cabeça, os braços e a arma).</summary>
        static string MascaraDoTronco(int p) => $"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}_Tronco.mask";
        /// <summary>O controlador do corpo do personagem com a arma (o override do controlador do corpo).</summary>
        public static string ControladorTPDoPersonagem(int p, int arma) =>
            $"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}_{Armas.Modelos[(int)Armas.Real((TipoDeArma)arma)]}.overrideController";
        /// <summary>O corpo do personagem com a mão vazia (a guarda e o soco).</summary>
        public static string ControladorTPDasMaosDoPersonagem(int p) => $"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}_Maos.overrideController";
        /// <summary>O corpo do personagem com a lata ou a garrafa na mão (segurar e, no lugar do tiro, comer ou beber).</summary>
        public static string ControladorTPDoItemDoPersonagem(int p, int item) => $"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}_{Itens.Modelos[item]}.overrideController";
        /// <summary>O corpo do personagem com o taco de sinuca em pé na mão direita (o tiro e a mira não mudam nada).</summary>
        public static string ControladorTPDoTacoDoPersonagem(int p) => $"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}_Taco.overrideController";
        /// <summary>O corpo com o maço de cigarros (segurar e, no lugar do tiro, acender) e com o cigarro aceso (segurar, tragar e, na recarga, o peteleco).</summary>
        public static string ControladorTPDoMacoDoPersonagem(int p) => $"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}_Maco.overrideController";
        public static string ControladorTPDoCigarroDoPersonagem(int p) => $"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}_Cigarro.overrideController";
        public static string MaterialDoPersonagem(int p) => $"{ArtePersonagens}/Materials/Personagem_{Personagens.Modelos[p]}.mat";
        /// <summary>Os clipes do corpo que repetem (os outros tocam uma vez). Os dos moradores do bunker (05/11/2026, a parte 5
        /// do Plano_NPCs_Bunker.md: o bloco_morador.py da pasta de arte) estão em <see cref="EmLacoDosMoradores"/>.</summary>
        static readonly string[] EmLacoNoCorpo = { "Parado", "Andar", "Correr", "Agachado", "Andar_Agachado", "No_Ar", "Sentado_Motorista",
                                                   "Sentado_Passageiro", "Maos_Guarda" };
        /// <summary>Os laços dos moradores: sentados, comendo, dormindo, nas bancadas, mancando e, do peito para cima, a caixa,
        /// a conversa e o choro (o sentar, o levantar, o deitar, a estante, a tacada e a tosse tocam uma vez).</summary>
        public static readonly string[] EmLacoDosMoradores = { "Sentado_Cadeira", "Sentado_Sofa", "Sentado_Banco", "Sentado_Lendo",
                                                               "Sentado_Rezando", "Sentado_Triste", "Comer", "Dormindo", "Cozinhar",
                                                               "Lavar_Louca", "Consertar", "Andar_Mancando", "Caixa_Carregar",
                                                               "Conversa", "Chorar", "Dobrar_Roupa" };
        /// <summary>Os clipes da camada de cima no controlador do corpo (os da pistola); os override trocam cada um.</summary>
        static readonly string[] CamadaDeCima = { "Pistola_Segurar", "Pistola_Mirar", "Pistola_Atirar", "Pistola_Recarregar" };
        /// <summary>
        /// As armas brancas no corpo (09/11/2026): o FBX do Blender/brancas_corpo.py (só o esqueleto do corpo, com o osso
        /// "arma" a mais, e os clipes &lt;Arma&gt;_Segurar e &lt;Arma&gt;_Golpe) e a pasta das cópias dos clipes, que os
        /// override usam (<see cref="CopiarAsBrancasDoCorpo"/>).
        /// </summary>
        public const string FbxDasBrancas = ArtePersonagens + "/Personagem_PrincipalBloco_Brancas.fbx";
        const string PastaDasBrancas = ArtePersonagens + "/Brancas";

        [MenuItem("Zombie City Cleaner/Montar armas")]
        public static void Montar()
        {
            Preparar();
            MontagemDaRede.MontarPrefab();
            var cena = EditorSceneManager.GetActiveScene();
            MontarSuporte(cena);
            MontarItensNoMundo(cena);
            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena);
            AssetDatabase.SaveAssets();
            // o Jogador_FP.controller é apagado e criado de novo: o prefab salvo igual não seria reimportado e ficaria
            // com a referência vazia (veja a montagem dos zumbis)
            AssetDatabase.ImportAsset("Assets/_Game/Prefabs/Jogador.prefab", ImportAssetOptions.ForceUpdate);
            Debug.Log("Armas montadas: braços, animações, malhas, ícones, prefab do jogador, o suporte do bunker e os itens no mundo.");
        }

        /// <summary>
        /// Só o saque (01/11/2026, quando entraram a lanterna e as pilhas): as malhas Loot_* do Loot.fbx (Blender/loot.py), os
        /// ícones e as fotos, os ícones no prefab do jogador e as malhas no "Itens no mundo" da cena Mundo. Sem refazer as
        /// armas, os braços, os controladores e o resto da "Montar armas".
        /// </summary>
        [MenuItem("Zombie City Cleaner/Itens/Montar só o saque (lanterna, pilhas)")]
        public static void MontarSoOSaque()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de montar o saque.");
                return;
            }
            AssetDatabase.Refresh();
            ImportarIcones();
            JuntarLoot();
            // os ícones no prefab do jogador
            var raiz = PrefabUtility.LoadPrefabContents("Assets/_Game/Prefabs/Jogador.prefab");
            var inventario = raiz.GetComponent<InventarioJogador>();
            int nl = Itens.QuantosLoots;
            inventario.iconesDeLoot = Enumerable.Range(0, nl).Select(k => AssetDatabase.LoadAssetAtPath<Texture2D>(IconeDoLoot(k))).ToArray();
            inventario.fotosDeLoot = Enumerable.Range(0, nl).Select(k => AssetDatabase.LoadAssetAtPath<Texture2D>(FotoDoLoot(k))).ToArray();
            PrefabUtility.SaveAsPrefabAsset(raiz, "Assets/_Game/Prefabs/Jogador.prefab");
            PrefabUtility.UnloadPrefabContents(raiz);
            // as malhas no "Itens no mundo" da cena Mundo
            var cena = EditorSceneManager.GetActiveScene();
            if (cena.path != MontagemDoMundo.Cena) cena = EditorSceneManager.OpenScene(MontagemDoMundo.Cena);
            MontarItensNoMundo(cena);
            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena);
            AssetDatabase.SaveAssets();
            Debug.Log($"Saque montado: {nl} itens com modelo (a lanterna e as pilhas no fim).");
        }

        /// <summary>
        /// Só as peças do carro (a pedido em 29/10/2026, quando entrou a chave da perua): as malhas Peca_* do Pecas.fbx
        /// (Blender/pecas.py), os ícones e as fotos, os ícones no prefab do jogador e as malhas no "Itens no mundo" da cena
        /// aberta. Sem refazer as armas, os braços, os controladores e o resto da "Montar armas".
        /// </summary>
        [MenuItem("Zombie City Cleaner/Veículos/Montar as peças do carro (e a chave)")]
        public static void MontarAsPecasDoCarro()
        {
            ImportarAvulsas(FbxPecas);
            for (int k = 0; k < Itens.QuantasPecas; k++) Juntar(FbxPecas, Itens.ModeloDaPeca(k) + "_", MalhaDaPeca(k));
            ImportarIcones();
            AssetDatabase.SaveAssets();
            Texture2D[] Imagens(System.Func<int, string> caminho) =>
                Enumerable.Range(0, Itens.QuantasPecas).Select(k => AssetDatabase.LoadAssetAtPath<Texture2D>(caminho(k))).ToArray();
            const string jogador = "Assets/_Game/Prefabs/Jogador.prefab";
            var raiz = PrefabUtility.LoadPrefabContents(jogador);
            try
            {
                var inventario = raiz.GetComponentInChildren<InventarioJogador>(true);
                inventario.iconesDePeca = Imagens(IconeDaPeca);
                inventario.fotosDePeca = Imagens(FotoDaPeca);
                PrefabUtility.SaveAsPrefabAsset(raiz, jogador);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(raiz);
            }
            var mundo = Object.FindAnyObjectByType<ItensNoMundo>();
            if (mundo != null)
            {
                mundo.malhasDePeca = Enumerable.Range(0, Itens.QuantasPecas).Select(k => AssetDatabase.LoadAssetAtPath<Mesh>(MalhaDaPeca(k))).ToArray();
                EditorUtility.SetDirty(mundo);
                EditorSceneManager.MarkSceneDirty(mundo.gameObject.scene);
                EditorSceneManager.SaveScene(mundo.gameObject.scene);
            }
            Debug.Log($"Peças do carro montadas: {Itens.QuantasPecas} malhas, ícones e fotos no jogador" + (mundo != null ? $", malhas no \"Itens no mundo\" de {mundo.gameObject.scene.name}." : " (sem \"Itens no mundo\" na cena aberta)."));
        }

        /// <summary>Tudo menos o prefab e a cena: importações, malhas, ícones e controladores.</summary>
        public static void Preparar()
        {
            Directory.CreateDirectory(Malhas);
            // as armas novas (Blender/Armas): as texturas, os materiais e os FBX de Art/Armas, que a MontarMalha usa no lugar
            // das peças do Armas.fbx; os braços e o corpo são trocados na montagem do prefab (MontagemDaRede)
            ArmasNovas.PrepararTodas();
            for (int i = 0; i < Itens.QuantosModelosFP; i++) ImportarFP(FbxFP(i));
            ImportarCorpo();
            ImportarArmas();
            for (int i = 0; i < Itens.QuantosModelos; i++) MontarMalha(i);
            for (int k = 0; k < Itens.QuantosEquipamentos; k++) Juntar(FbxEquipamentos, Itens.ModeloDoEquipamento(k) + "_", MalhaDoEquipamento(k));
            for (int k = 0; k < Itens.QuantasMunicoes; k++) JuntarMunicao(k);
            for (int k = 0; k < Itens.QuantasPecas; k++) Juntar(FbxPecas, Itens.ModeloDaPeca(k) + "_", MalhaDaPeca(k));
            for (int k = 0; k < Itens.QuantosDaSinuca; k++) Juntar(FbxSinuca, Itens.ModeloDaSinuca(k) + "_", MalhaDaSinuca(k));
            JuntarLoot();
            ImportarIcones();
            MontarControladorFP();
            // a mão vazia: o soco direito no lugar do tiro e o esquerdo no do gatilho sem bala (o código alterna); no
            // corpo, a guarda e o soco (as animações TP_<clipe>_Maos)
            MontarOverride(ControladorFP, FbxFP(0), FbxFP(Itens.Punhos), ClipesFP,
                           c => c == "Fire" ? "SocoDireito" : c == "DryFire" ? "SocoEsquerdo" : c == "Reload" ? "Idle" : c, ControladorFPDa(Itens.Punhos));
            // o taco de sinuca: só segura (o tiro, o gatilho sem bala e a recarga nunca tocam)
            MontarOverride(ControladorFP, FbxFP(0), FbxFP(Itens.TacoFP), ClipesFP,
                           c => c == "Fire" || c == "DryFire" || c == "Reload" ? "Idle" : c, ControladorFPDa(Itens.TacoFP));
            // o fumo (03/11/2026, o bloco_cigarro.py): com o maço, os clipes Maco_* e o acender no lugar do tiro; com o
            // cigarro aceso, os outros, com o tragar no tiro e o peteleco na recarga
            MontarOverride(ControladorFP, FbxFP(0), FbxFP(Itens.MacoFP), ClipesFP,
                           c => c == "Fire" ? "Acender" : c == "DryFire" || c == "Reload" ? "Maco_Idle" : "Maco_" + c, ControladorFPDa(Itens.MacoFP));
            MontarOverride(ControladorFP, FbxFP(0), FbxFP(Itens.CigarroFP), ClipesFP,
                           c => c == "Fire" ? "Tragar" : c == "Reload" ? "Peteleco" : c == "DryFire" ? "Idle" : c, ControladorFPDa(Itens.CigarroFP));
            MontarOverride(ControladorTP, Arte + "/Jogador.fbx", Arte + "/Jogador.fbx", ClipesTP, c => $"{c}_Maos", ControladorTPDasMaos);
            PrepararPersonagens();
            for (int i = 1; i < Itens.QuantosModelos; i++)
            {
                // as de sucata (09/11/2026) usam os controladores da real (ControladorFPDa e ControladorTPDa); o rifle de sucata com
                // os braços próprios (11/11/2026), o override dos braços dele
                if (i < Armas.Quantas && Armas.DeSucata((TipoDeArma)i))
                {
                    if (BracosProprios(i)) MontarOverride(ControladorFP, FbxFP(0), FbxFP(i), ClipesFP, c => c, ControladorFPDa(i));
                    continue;
                }
                if (Itens.ModeloBranco(i))
                {
                    // as armas brancas (31/10/2026, o básico): os braços dos punhos com ela na mão; no lugar do tiro, o golpe
                    // dela (o clipe Golpe: a machadada) ou, sem ele, o soco direito (a faca)
                    string golpe = AssetDatabase.LoadAllAssetsAtPath(FbxFP(i)).OfType<AnimationClip>().Any(a => a.name == "Golpe") ? "Golpe" : "SocoDireito";
                    MontarOverride(ControladorFP, FbxFP(0), FbxFP(i), ClipesFP,
                                   c => c == "Fire" ? golpe : c == "DryFire" ? "SocoEsquerdo" : c == "Reload" ? "Idle" : c, ControladorFPDa(i));
                    continue;
                }
                if (i >= Armas.Quantas)
                {
                    // os itens: o Usar (comer ou beber) no lugar do tiro; o gatilho sem bala e a recarga nunca tocam
                    MontarOverride(ControladorFP, FbxFP(0), FbxFP(i), ClipesFP, c => c == "Fire" ? "Usar" : c == "DryFire" || c == "Reload" ? "Idle" : c, ControladorFPDa(i));
                    continue;
                }
                MontarOverride(ControladorFP, FbxFP(0), FbxFP(i), ClipesFP, c => c, ControladorFPDa(i));
                string modelo = Armas.Modelos[CorpoDa(i)];
                MontarOverride(ControladorTP, Arte + "/Jogador.fbx", Arte + "/Jogador.fbx", ClipesTP, c => $"{c}_{modelo}", ControladorTPDa(i));
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Os personagens e o prefab do jogador, sem mexer na cena. Menu: Zombie City Cleaner > Montar personagens.</summary>
        [MenuItem("Zombie City Cleaner/Montar personagens")]
        public static void MontarPersonagens()
        {
            PrepararPersonagens();
            MontagemDaRede.MontarPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset("Assets/_Game/Prefabs/Jogador.prefab", ImportAssetOptions.ForceUpdate);
            Debug.Log("Personagens montados: as importações, os materiais, os controladores e o prefab do jogador.");
        }

        /// <summary>
        /// Os personagens: a importação (os clipes com os nomes das faixas de NLA do Blender), o material com a textura, o
        /// controlador do corpo (<see cref="MontarControladorDoCorpo"/>) e os override dele: cada arma (segurar, mirar e
        /// atirar, a da sniper com o ferrolho), os punhos (a guarda e o soco direito), os itens (segurar e, no lugar do
        /// tiro, comer ou beber; as armas brancas, segurar e golpear: <see cref="MontarOverrideDaBranca"/>) e o taco de
        /// sinuca (só segurar).
        /// </summary>
        public static void PrepararPersonagens()
        {
            Directory.CreateDirectory(ArtePersonagens + "/Materials");
            PrepararAsBrancasDoCorpo();
            PrepararOMachado3P(false);   // (06/12/2026) o machado em 3ª pessoa, se o FBX dele já está no projeto (MontagemDasArmas.Machado3P.cs)
            PrepararARecarga(false);   // (08/12/2026) a recarga nova do rifle e da submetralhadora, se o FBX já está no projeto (MontagemDasArmas.Recarga.cs)
            for (int p = 0; p < Personagens.Quantos; p++)
            {
                ImportarPersonagem(p, MaterialDoCorpo(p));
                string fbx = FbxDoPersonagem(p);
                MontarControladorDoCorpo(p);
                string corpo = ControladorDoCorpo(p);
                string Qual(string c) => c.Substring("Pistola_".Length);
                for (int i = 0; i < Armas.Quantas; i++)
                {
                    if (Armas.DeSucata((TipoDeArma)i)) continue;   // (a de sucata usa o da real: ControladorTPDoPersonagem)
                    string arma = Armas.Modelos[i];
                    MontarOverride(corpo, fbx, fbx, CamadaDeCima, c => $"{arma}_{Qual(c)}", ControladorTPDoPersonagem(p, i));
                }
                MontarOverride(corpo, fbx, fbx, CamadaDeCima, c => Qual(c) == "Atirar" ? "Maos_SocoDireito" : "Maos_Guarda", ControladorTPDasMaosDoPersonagem(p));
                for (int i = Armas.Quantas; i < Itens.QuantosModelos; i++)
                {
                    string item = Itens.Modelos[i];
                    // as armas brancas: o segurar e o golpe delas (09/11/2026; antes, a guarda dos punhos e o soco direito)
                    if (Itens.ModeloBranco(i))
                        MontarOverrideDaBranca(p, i);
                    else
                        MontarOverride(corpo, fbx, fbx, CamadaDeCima, c => Qual(c) == "Atirar" ? $"{item}_Usar" : $"{item}_Segurar", ControladorTPDoItemDoPersonagem(p, i));
                }
                MontarOverride(corpo, fbx, fbx, CamadaDeCima, c => "Taco_Segurar", ControladorTPDoTacoDoPersonagem(p));
                // o fumo (03/11/2026): o maço (segurar e acender) e o cigarro aceso (segurar, tragar e, na recarga, o peteleco)
                MontarOverride(corpo, fbx, fbx, CamadaDeCima, c => Qual(c) == "Atirar" ? "Maco_Acender" : "Maco_Segurar", ControladorTPDoMacoDoPersonagem(p));
                MontarOverride(corpo, fbx, fbx, CamadaDeCima,
                               c => Qual(c) == "Atirar" ? "Cigarro_Tragar" : Qual(c) == "Recarregar" ? "Cigarro_Peteleco" : "Cigarro_Segurar", ControladorTPDoCigarroDoPersonagem(p));
            }
            MontagemDoMixamoNoJogador.TrasDasArmasLongas();   // (26/11/2026: o andar de costas com o rifle, nas armas longas)
            TrocarARecargaNosOverrides();   // (08/12/2026: a recarga nova no rifle e na submetralhadora; o laço acima regravou a de antes)
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// As armas brancas no corpo (09/11/2026, pode rodar de novo): a importação e a cópia dos clipes do
        /// <see cref="FbxDasBrancas"/>, os override do corpo com elas e o prefab do jogador e o dos sobreviventes (a arma presa
        /// na mão: <see cref="MontagemDaRede.PegadaNaMao"/>), sem refazer o controlador do corpo. Menu: Zombie City Cleaner >
        /// Jogador > Montar as armas brancas no corpo.
        /// </summary>
        [MenuItem("Zombie City Cleaner/Jogador/Montar as armas brancas no corpo")]
        public static void MontarAsBrancasNoCorpo()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de montar as armas brancas no corpo.");
                return;
            }
            if (!PrepararAsBrancasDoCorpo()) return;
            for (int p = 0; p < Personagens.Quantos; p++)
                for (int i = Armas.Quantas; i < Itens.QuantosModelos; i++)
                    if (Itens.ModeloBranco(i)) MontarOverrideDaBranca(p, i);
            AssetDatabase.SaveAssets();
            MontagemDaRede.MontarPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset("Assets/_Game/Prefabs/Jogador.prefab", ImportAssetOptions.ForceUpdate);
            MontagemDosSobreviventes.MontarPrefab();
            AssetDatabase.SaveAssets();
            Debug.Log("As armas brancas no corpo montadas: os clipes, os override e os prefabs do jogador e dos sobreviventes.");
        }

        /// <summary>A importação e a cópia dos clipes das armas brancas do corpo, se o FBX delas já existe.</summary>
        static bool PrepararAsBrancasDoCorpo()
        {
            if (!File.Exists(FbxDasBrancas))
            {
                Debug.LogWarning($"Falta {FbxDasBrancas} (rode o Blender/brancas_corpo.py): as armas brancas ficam na guarda dos punhos.");
                return false;
            }
            var imp = Importador(FbxDasBrancas);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            imp.bakeAxisConversion = false;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            ErroPequeno(imp);
            imp.SaveAndReimport();
            imp.clipAnimations = Clipes(imp, t => t, n => n.EndsWith("_Segurar"));
            imp.SaveAndReimport();
            CopiarAsBrancasDoCorpo();
            return true;
        }

        /// <summary>
        /// Os clipes das armas brancas, copiados para a pasta Brancas com os caminhos a partir da raiz do personagem (como os da
        /// vara: o FBX só tem o esqueleto, e a Unity faz dele a raiz). As curvas do osso "arma" (que o corpo não tem) ficam de
        /// fora: a arma vai fixa no hand.R (<see cref="MontagemDaRede.PegadaNaMao"/>). A camada dos braços só pega do chest para
        /// cima, e o Blender gira também o spine (até 25° nos golpes do machado e do bastão): esse giro passa para o chest,
        /// quadro a quadro, e o spine fica no repouso, para o peito, os braços e a arma ficarem onde o Blender pôs.
        /// </summary>
        static void CopiarAsBrancasDoCorpo() => CopiarClipesDoEsqueleto(FbxDasBrancas, PastaDasBrancas, n => n, false, _ => true);

        /// <summary>
        /// (06/12/2026) A cópia de qualquer FBX só com o esqueleto (as Brancas e o machado em 3ª pessoa): 'nomeDaCopia' dá o nome
        /// de cada clipe copiado (null: fica de fora); 'comArma' mantém as curvas do osso "arma" (o machado em 3ª pessoa, que gira
        /// nas mãos); 'trocarOSpine' diz, por clipe, se o giro do spine passa para o chest (os da camada dos braços).
        /// </summary>
        static void CopiarClipesDoEsqueleto(string fbx, string pasta, System.Func<string, string> nomeDaCopia, bool comArma, System.Func<string, bool> trocarOSpine)
        {
            const string Rig = "PrincipalBloco_Rig";
            if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder(Path.GetDirectoryName(pasta).Replace('\\', '/'), Path.GetFileName(pasta));
            var repouso = AssetDatabase.LoadAssetAtPath<GameObject>(FbxDoPersonagem(0)).GetComponentsInChildren<Transform>(true).First(t => t.name == "spine");
            Vector3 pS0 = repouso.localPosition;
            Quaternion qS0 = repouso.localRotation;
            string[] eixosP = { "x", "y", "z" }, eixosQ = { "x", "y", "z", "w" };
            foreach (var fonte in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
            {
                string nomeNovo = nomeDaCopia(fonte.name);
                if (nomeNovo == null) continue;
                bool trocar = trocarOSpine(fonte.name);
                string caminho = $"{pasta}/{nomeNovo}.anim";
                var copia = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
                bool nova = copia == null;
                if (nova) copia = new AnimationClip { name = nomeNovo };
                else copia.ClearCurves();
                copia.frameRate = fonte.frameRate;
                var ligacoes = AnimationUtility.GetCurveBindings(fonte);
                string spine = ligacoes.Select(b => b.path).First(c => c == "root/hips/spine" || c.EndsWith("/spine"));
                string chest = spine + "/chest";
                AnimationCurve Curva(string osso, string propriedade) =>
                    AnimationUtility.GetEditorCurve(fonte, EditorCurveBinding.FloatCurve(osso, typeof(Transform), propriedade));
                bool Trocada(EditorCurveBinding b) => trocar && (
                    (b.path == spine && b.propertyName.StartsWith("m_LocalRotation")) ||
                    (b.path == chest && (b.propertyName.StartsWith("m_LocalRotation") || b.propertyName.StartsWith("m_LocalPosition"))));
                foreach (var b in ligacoes)
                {
                    bool daArma = b.path == "arma" || b.path.EndsWith("/arma") || b.path.Contains("/arma/");
                    if ((daArma && !comArma) || Trocada(b)) continue;
                    var novo = b;
                    novo.path = string.IsNullOrEmpty(b.path) ? Rig : Rig + "/" + b.path;
                    AnimationUtility.SetEditorCurve(copia, novo, AnimationUtility.GetEditorCurve(fonte, b));
                }
                // o chest com o giro do spine (S0⁻¹·S·C, com o spine parado no lugar), e o spine no repouso
                if (trocar) TrocarOSpine(fonte, copia, Rig, spine, chest, qS0, pS0);
                var ajustes = AnimationUtility.GetAnimationClipSettings(copia);
                ajustes.loopTime = fonte.name.EndsWith("_Segurar") || AnimationUtility.GetAnimationClipSettings(fonte).loopTime;   // (o Machado_Preso, 06/12/2026)
                AnimationUtility.SetAnimationClipSettings(copia, ajustes);
                if (nova) AssetDatabase.CreateAsset(copia, caminho);
                else EditorUtility.SetDirty(copia);
            }
            AssetDatabase.SaveAssets();
        }

        // o chest com o giro do spine (S0⁻¹·S·C, com o spine parado no lugar), e o spine no repouso
        static void TrocarOSpine(AnimationClip fonte, AnimationClip copia, string Rig, string spine, string chest, Quaternion qS0, Vector3 pS0)
        {
            {
                string[] eixosP = { "x", "y", "z" }, eixosQ = { "x", "y", "z", "w" };
                AnimationCurve Curva(string osso, string propriedade) =>
                    AnimationUtility.GetEditorCurve(fonte, EditorCurveBinding.FloatCurve(osso, typeof(Transform), propriedade));
                var qS = eixosQ.Select(e => Curva(spine, "m_LocalRotation." + e)).ToArray();
                var pS = eixosP.Select(e => Curva(spine, "m_LocalPosition." + e)).ToArray();
                var qC = eixosQ.Select(e => Curva(chest, "m_LocalRotation." + e)).ToArray();
                var pC = eixosP.Select(e => Curva(chest, "m_LocalPosition." + e)).ToArray();
                int quadros = Mathf.RoundToInt(fonte.length * fonte.frameRate);
                var chaveQ = eixosQ.Select(_ => new Keyframe[quadros + 1]).ToArray();
                var chaveP = eixosP.Select(_ => new Keyframe[quadros + 1]).ToArray();
                Quaternion antes = Quaternion.identity;
                for (int k = 0; k <= quadros; k++)
                {
                    float t = Mathf.Min(fonte.length, k / fonte.frameRate);
                    var s = new Quaternion(qS[0].Evaluate(t), qS[1].Evaluate(t), qS[2].Evaluate(t), qS[3].Evaluate(t));
                    var c = new Quaternion(qC[0].Evaluate(t), qC[1].Evaluate(t), qC[2].Evaluate(t), qC[3].Evaluate(t));
                    var ps = new Vector3(pS[0].Evaluate(t), pS[1].Evaluate(t), pS[2].Evaluate(t));
                    var pc = new Vector3(pC[0].Evaluate(t), pC[1].Evaluate(t), pC[2].Evaluate(t));
                    var q = Quaternion.Normalize(Quaternion.Inverse(qS0) * Quaternion.Normalize(s) * Quaternion.Normalize(c));
                    if (k > 0 && Quaternion.Dot(q, antes) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    antes = q;
                    var p = Quaternion.Inverse(qS0) * (Quaternion.Normalize(s) * pc + ps - pS0);
                    for (int e = 0; e < 4; e++) chaveQ[e][k] = new Keyframe(t, q[e]);
                    for (int e = 0; e < 3; e++) chaveP[e][k] = new Keyframe(t, p[e]);
                }
                AnimationCurve Suave(Keyframe[] chaves)
                {
                    var curva = new AnimationCurve(chaves);
                    for (int i = 0; i < chaves.Length; i++)
                    {
                        AnimationUtility.SetKeyLeftTangentMode(curva, i, AnimationUtility.TangentMode.ClampedAuto);
                        AnimationUtility.SetKeyRightTangentMode(curva, i, AnimationUtility.TangentMode.ClampedAuto);
                    }
                    return curva;
                }
                for (int e = 0; e < 4; e++)
                {
                    AnimationUtility.SetEditorCurve(copia, EditorCurveBinding.FloatCurve($"{Rig}/{chest}", typeof(Transform), "m_LocalRotation." + eixosQ[e]), Suave(chaveQ[e]));
                    AnimationUtility.SetEditorCurve(copia, EditorCurveBinding.FloatCurve($"{Rig}/{spine}", typeof(Transform), "m_LocalRotation." + eixosQ[e]),
                                                    AnimationCurve.Constant(0f, fonte.length, qS0[e]));
                }
                for (int e = 0; e < 3; e++)
                    AnimationUtility.SetEditorCurve(copia, EditorCurveBinding.FloatCurve($"{Rig}/{chest}", typeof(Transform), "m_LocalPosition." + eixosP[e]), Suave(chaveP[e]));
            }
        }

        /// <summary>
        /// O controlador do corpo com uma arma branca: o &lt;Arma&gt;_Segurar no segurar, no mirar e na recarga, e o
        /// &lt;Arma&gt;_Golpe no tiro (o "Fire"), os clipes da pasta Brancas. Sem eles, a guarda dos punhos e o soco direito.
        /// </summary>
        static void MontarOverrideDaBranca(int p, int modelo)
        {
            string fbx = FbxDoPersonagem(p), item = Itens.Modelos[modelo];
            string Qual(string c) => c.Substring("Pistola_".Length);
            var segurar = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{PastaDasBrancas}/{item}_Segurar.anim");
            var golpe = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{PastaDasBrancas}/{item}_Golpe.anim");
            // (06/12/2026) o machado em 3ª pessoa: o Segurar novo (com a volta no osso "arma") e, no Atirar (os sobreviventes de
            // machado e quem ainda usar o "Fire"), o Diagonal do peito para cima (MontagemDasArmas.Machado3P.cs)
            if (modelo == Itens.Modelo(Item.Machado) && TemOMachado3P)
            {
                segurar = ClipeDoMachado3P("Machado_Segurar");
                golpe = ClipeDoMachado3P(DiagonalAndando);
            }
            if (segurar != null && golpe != null)
                MontarOverride(ControladorDoCorpo(p), fbx, CamadaDeCima, c => Qual(c) == "Atirar" ? golpe : segurar, ControladorTPDoItemDoPersonagem(p, modelo));
            else
            {
                Debug.LogWarning($"Os clipes de {item} no corpo não estão em {PastaDasBrancas}: a guarda dos punhos e o soco direito.");
                MontarOverride(ControladorDoCorpo(p), fbx, fbx, CamadaDeCima, c => Qual(c) == "Atirar" ? "Maos_SocoDireito" : "Maos_Guarda", ControladorTPDoItemDoPersonagem(p, modelo));
            }
        }

        /// <summary>
        /// A árvore da locomoção do corpo, em 2D: o Speed (parado, andando a 2 e correndo a 4,2) e o Agachado (de 0 a 1:
        /// o agachado parado e andando a 1,2 m/s; 03/11/2026, a pedido: o C, <see cref="MovimentoPrimeiraPessoa.Agachado"/>;
        /// o <see cref="JogadorRede"/> põe o parâmetro aos poucos). Com as animações do Mixamo no projeto (26/11/2026), a
        /// árvore tem também a direção (<see cref="ArvoreComDirecao"/>).
        /// </summary>
        static void ArvoreDaLocomocao(BlendTree arvore, string fbx)
        {
            TirarAsSubarvores(arvore);
            if (ArvoreComDirecao(arvore, fbx)) return;
            arvore.blendType = BlendTreeType.FreeformCartesian2D;
            arvore.blendParameter = "Speed";
            arvore.blendParameterY = "Agachado";
            arvore.useAutomaticThresholds = false;
            arvore.children = new ChildMotion[0];
            arvore.AddChild(Clipe(fbx, "Parado"), new Vector2(0f, 0f));
            arvore.AddChild(Clipe(fbx, "Andar"), new Vector2(2.0f, 0f));
            arvore.AddChild(Clipe(fbx, "Correr"), new Vector2(4.2f, 0f));
            arvore.AddChild(Clipe(fbx, "Agachado"), new Vector2(0f, 1f));
            arvore.AddChild(Clipe(fbx, "Andar_Agachado"), new Vector2(1.2f, 1f));
        }

        // (26/11/2026, a pedido do Pedro: "strafe", "walk crouching backward", "crouch walking"...) de lado e de costas, das
        // animações do Mixamo (MontagemDoMixamoNoJogador): o clipe, onde ele fica na árvore ("Lado" e "Frente", em m/s: as
        // velocidades do MovimentoPrimeiraPessoa, que são as mesmas para todo lado) e a velocidade dele, medida pelo pé no
        // chão (Trabalho-Claude/retarget/medir_passos.cs). O ritmo do clipe é a razão das duas (até 1,8: o andar de costas do
        // Mixamo é lento, e mais rápido que isso ele fica afobado; os pés deslizam um pouco). Correndo, só para a frente e na
        // diagonal: o correr de lado entra na mistura das diagonais
        // (o andar de costas: o comum do Mixamo; com o rifle, a espingarda e a sniper na mão, o de costas com o rifle, pelo
        // override da arma: MontagemDoMixamoNoJogador.TrasDasArmasLongas. 26/11/2026, a pedido do Pedro)
        static readonly (string clipe, float lado, float frente, float natural)[] DePeDoMixamo =
        {
            ("Andar_Tras", 0f, -2.0f, 0.47f), ("Strafe_Andar_D", 2.0f, 0f, 1.67f), ("Strafe_Andar_E", -2.0f, 0f, 1.68f),
            ("Strafe_Correr_D", 4.2f, 0f, 3.45f), ("Strafe_Correr_E", -4.2f, 0f, 3.45f),
        };
        static readonly (string clipe, float lado, float frente, float natural)[] AgachadoDoMixamo =
        {
            ("Agachado_Tras", 0f, -1.2f, 1.08f), ("Agachado_D", 1.2f, 0f, 1.11f), ("Agachado_E", -1.2f, 0f, 1.19f),
        };
        const float RitmoMaximo = 1.8f;

        /// <summary>
        /// A locomoção com a direção (26/11/2026): pelo "Agachado" (0 de pé, 1 agachado), duas árvores direcionais pelo "Lado" e
        /// pela "Frente" (o <see cref="JogadorRede"/> põe, do quanto e para onde anda em relação a para onde olha): de pé, o
        /// parado, o andar e o correr de antes, mais as de lado e de costas do Mixamo; agachado, o agachado e o andar agachado
        /// de antes, mais as de lado e de costas. Sem as do Mixamo no projeto, devolve false (a árvore de antes).
        /// </summary>
        static bool ArvoreComDirecao(BlendTree arvore, string fbx)
        {
            var mixamo = DePeDoMixamo.Concat(AgachadoDoMixamo).ToDictionary(c => c.clipe, c => MontagemDoMixamoNoJogador.Clipe(c.clipe));
            if (mixamo.Values.Any(c => c == null)) return false;
            arvore.blendType = BlendTreeType.Simple1D;
            arvore.blendParameter = "Agachado";
            arvore.useAutomaticThresholds = false;
            arvore.children = new ChildMotion[0];
            void Encher(BlendTree sub, string nome, (Motion clipe, float lado, float frente)[] deAntes, (string clipe, float lado, float frente, float natural)[] novos)
            {
                sub.name = nome;
                sub.blendType = BlendTreeType.FreeformDirectional2D;
                sub.blendParameter = "Lado";
                sub.blendParameterY = "Frente";
                sub.useAutomaticThresholds = false;
                foreach (var (clipe, lado, frente) in deAntes) sub.AddChild(clipe, new Vector2(lado, frente));
                foreach (var c in novos) sub.AddChild(mixamo[c.clipe], new Vector2(c.lado, c.frente));
                var filhos = sub.children;
                for (int i = 0; i < novos.Length; i++)
                {
                    var c = novos[i];
                    filhos[deAntes.Length + i].timeScale = Mathf.Min(RitmoMaximo, new Vector2(c.lado, c.frente).magnitude / c.natural);
                }
                sub.children = filhos;
            }
            Encher(arvore.CreateBlendTreeChild(0f), "De pé",
                   new (Motion, float, float)[] { (Clipe(fbx, "Parado"), 0f, 0f), (Clipe(fbx, "Andar"), 0f, 2.0f), (Clipe(fbx, "Correr"), 0f, 4.2f) },
                   DePeDoMixamo);
            Encher(arvore.CreateBlendTreeChild(1f), "Agachado",
                   new (Motion, float, float)[] { (Clipe(fbx, "Agachado"), 0f, 0f), (Clipe(fbx, "Andar_Agachado"), 0f, 1.2f) },
                   AgachadoDoMixamo);
            return true;
        }

        // as árvores de dentro (de uma montagem anterior) saem do arquivo do controlador, antes de a árvore ser refeita
        static void TirarAsSubarvores(BlendTree arvore)
        {
            foreach (var filho in arvore.children)
            {
                if (!(filho.motion is BlendTree sub)) continue;
                TirarAsSubarvores(sub);
                if (AssetDatabase.IsSubAsset(sub)) AssetDatabase.RemoveObjectFromAsset(sub);
                Object.DestroyImmediate(sub, true);
            }
            arvore.children = new ChildMotion[0];
        }

        /// <summary>Os parâmetros da direção ("Lado" e "Frente", em m/s), se faltam.</summary>
        static void ParametrosDaDirecao(AnimatorController ctrl)
        {
            if (!ctrl.parameters.Any(x => x.name == "Frente")) ctrl.AddParameter("Frente", AnimatorControllerParameterType.Float);
            if (!ctrl.parameters.Any(x => x.name == "Lado")) ctrl.AddParameter("Lado", AnimatorControllerParameterType.Float);
        }

        /// <summary>
        /// O abaixar no controlador do corpo que já existe (o parâmetro Agachado e a árvore da locomoção em 2D), sem refazer
        /// o controlador, os override e o prefab do jogador (que apontam para ele). A montagem dos personagens já faz assim.
        /// </summary>
        public static void PorOAbaixarNoControlador()
        {
            for (int p = 0; p < Personagens.Modelos.Length; p++)
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControladorDoCorpo(p));
                if (ctrl == null) continue;
                if (!ctrl.parameters.Any(x => x.name == "Agachado")) ctrl.AddParameter("Agachado", AnimatorControllerParameterType.Float);
                ParametrosDaDirecao(ctrl);
                var loc = ctrl.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Locomoção");
                if (loc != null && loc.motion is BlendTree arvore)
                {
                    ArvoreDaLocomocao(arvore, FbxDoPersonagem(p));
                    EditorUtility.SetDirty(arvore);
                }
                else Debug.LogWarning($"O controlador {ControladorDoCorpo(p)} não tem a árvore da locomoção: rode a montagem dos personagens.");
                EditorUtility.SetDirty(ctrl);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// O controlador do corpo (28/10/2026, para o personagem principal em blocos: as animações dele são em camadas).
        /// A base é o corpo todo: a árvore pelo Speed (parado, andando e correndo; abaixado, pelo Agachado) e, pelo Lugar (1 o motorista, 2 os
        /// outros; o <see cref="PassageiroDoCarro"/> põe), sentado no carro. A camada "Braços" (a máscara do peito para
        /// cima, por cima da base) segura a arma (ou o item, ou os punhos), mira com o Aiming e atira com o Fire.
        /// </summary>
        static void MontarControladorDoCorpo(int p)
        {
            string fbx = FbxDoPersonagem(p);
            string caminho = ControladorDoCorpo(p);
            AssetDatabase.DeleteAsset(caminho);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(caminho);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Aiming", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Lugar", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("Janela", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Agachado", AnimatorControllerParameterType.Float);
            ParametrosDaDirecao(ctrl);
            var baseSm = ctrl.layers[0].stateMachine;
            var arvore = new BlendTree { name = "Locomoção" };
            AssetDatabase.AddObjectToAsset(arvore, ctrl);
            ArvoreDaLocomocao(arvore, fbx);
            var loc = baseSm.AddState("Locomoção");
            loc.motion = arvore;
            loc.writeDefaultValues = false;
            baseSm.defaultState = loc;
            for (int lugar = 1; lugar <= 2; lugar++)
            {
                var e = baseSm.AddState(lugar == 1 ? "Sentado_Motorista" : "Sentado_Passageiro");
                e.motion = Clipe(fbx, e.name);
                e.writeDefaultValues = false;
                var ida = baseSm.AddAnyStateTransition(e);
                ida.AddCondition(AnimatorConditionMode.Equals, lugar, "Lugar");
                ida.canTransitionToSelf = false; ida.hasExitTime = false; ida.duration = 0.2f; ida.hasFixedDuration = true;
                var volta = e.AddTransition(loc);
                volta.AddCondition(AnimatorConditionMode.NotEqual, lugar, "Lugar");
                volta.hasExitTime = false; volta.duration = 0.2f; volta.hasFixedDuration = true;
            }
            // pular a janela (o PuloDaJanela): o corpo todo, uma vez, e de volta à locomoção (a camada dos braços sai
            // enquanto isso, pelo código)
            var janela = baseSm.AddState("Pular_Janela");
            // (26/11/2026) o pulo do Mixamo, se já estiver no projeto (MontagemDoMixamoNoJogador); senão, o de antes
            janela.motion = (Motion)MontagemDoMixamoNoJogador.Clipe(MontagemDoMixamoNoJogador.ClipeDoPulo) ?? Clipe(fbx, "Pular_Janela");
            janela.writeDefaultValues = false;
            var pula = baseSm.AddAnyStateTransition(janela);
            pula.AddCondition(AnimatorConditionMode.If, 0f, "Janela");
            pula.canTransitionToSelf = false; pula.hasExitTime = false; pula.duration = 0.1f; pula.hasFixedDuration = true;
            var sai = janela.AddTransition(loc);
            sai.hasExitTime = true; sai.exitTime = 1f; sai.duration = 0.1f; sai.hasFixedDuration = true;
            // (28/11/2026) o pulo correndo, se o clipe já estiver no projeto (o "Pulo" escolhe qual)
            if (MontagemDoMixamoNoJogador.Clipe(MontagemDoMixamoNoJogador.ClipeDoPuloCorrendo) != null) MontagemDoMixamoNoJogador.PorOPuloCorrendo(ctrl, janela);
            if (MontagemDoMixamoNoJogador.Clipe(MontagemDoPuloParado.ClipeDoPuloParado) != null) MontagemDoMixamoNoJogador.PorOPuloParado(ctrl, janela);

            ctrl.AddLayer("Braços");
            var camadas = ctrl.layers;
            camadas[1].defaultWeight = 1f;
            camadas[1].blendingMode = AnimatorLayerBlendingMode.Override;
            camadas[1].avatarMask = MontarMascaraDoTronco(p);
            ctrl.layers = camadas;
            var sm = ctrl.layers[1].stateMachine;
            AnimatorState Estado(string nome, string clipe)
            {
                var e = sm.AddState(nome);
                e.motion = Clipe(fbx, clipe);
                e.writeDefaultValues = false;
                return e;
            }
            var segurar = Estado("Segurar", "Pistola_Segurar");
            var mirar = Estado("Mirar", "Pistola_Mirar");
            var atirar = Estado("Atirar", "Pistola_Atirar");
            sm.defaultState = segurar;
            void Ir(AnimatorState de, AnimatorState para, AnimatorConditionMode modo, float duracao, bool fim)
            {
                var t = de.AddTransition(para);
                t.AddCondition(modo, 0f, "Aiming");
                t.hasExitTime = fim; t.exitTime = 1f; t.duration = duracao; t.hasFixedDuration = true;
            }
            Ir(segurar, mirar, AnimatorConditionMode.If, 0.15f, false);
            Ir(mirar, segurar, AnimatorConditionMode.IfNot, 0.2f, false);
            Ir(atirar, mirar, AnimatorConditionMode.If, 0.1f, true);
            Ir(atirar, segurar, AnimatorConditionMode.IfNot, 0.15f, true);
            var tiro = sm.AddAnyStateTransition(atirar);
            tiro.AddCondition(AnimatorConditionMode.If, 0f, "Fire");
            tiro.canTransitionToSelf = true; tiro.hasExitTime = false; tiro.duration = 0.04f; tiro.hasFixedDuration = true;
            // a recarga (03/11/2026, para o peteleco do cigarro; as armas já têm o clipe delas, mas o jogo ainda não toca),
            // pelo Reload, e de volta como o tiro
            ctrl.AddParameter("Reload", AnimatorControllerParameterType.Trigger);
            var recarregar = Estado("Recarregar", "Pistola_Recarregar");
            Ir(recarregar, mirar, AnimatorConditionMode.If, 0.1f, true);
            Ir(recarregar, segurar, AnimatorConditionMode.IfNot, 0.15f, true);
            var recarga = sm.AddAnyStateTransition(recarregar);
            recarga.AddCondition(AnimatorConditionMode.If, 0f, "Reload");
            recarga.canTransitionToSelf = false; recarga.hasExitTime = false; recarga.duration = 0.06f; recarga.hasFixedDuration = true;
            MontagemDaAgua.PorONadoNoControlador(ctrl);   // o nado (07/11/2026), se o FBX dele já existe
            MontagemDaVara.PorAVaraNoControlador(ctrl);   // a vara de pesca (07/11/2026), se os clipes dela já existem
            PorOMachadoNoControlador(ctrl);   // os golpes do machado em 3ª pessoa (06/12/2026), se os clipes já existem
            PorOCorrerComArmaNoControlador(ctrl);   // a corrida com a submetralhadora (08/12/2026), se os clipes da recarga já existem
            EditorUtility.SetDirty(ctrl);
        }

        /// <summary>A máscara da camada dos braços: o osso chest e tudo o que vem dele.</summary>
        static AvatarMask MontarMascaraDoTronco(int p)
        {
            string caminho = MascaraDoTronco(p);
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(FbxDoPersonagem(p));
            var mascara = AssetDatabase.LoadAssetAtPath<AvatarMask>(caminho);
            if (mascara == null)
            {
                mascara = new AvatarMask();
                AssetDatabase.CreateAsset(mascara, caminho);
            }
            mascara.transformCount = 0;
            mascara.AddTransformPath(modelo.transform, true);
            for (int i = 0; i < mascara.transformCount; i++)
            {
                string t = mascara.GetTransformPath(i);
                mascara.SetTransformActive(i, t.EndsWith("/chest") || t.Contains("/chest/"));
            }
            if (TemOMachado3P) PorAArmaNaMascara(mascara);   // (06/12/2026) o osso "arma" do machado em 3ª pessoa
            if (TemARecargaNova) PorOPente2NaMascara(mascara);   // (08/12/2026) o pente novo na mão esquerda (a recarga nova)
            EditorUtility.SetDirty(mascara);
            return mascara;
        }

        /// <summary>O material do corpo: o URP Lit com a textura do Tripo, fosco, sem o passe de motion vectors (como o dos zumbis).</summary>
        static Material MaterialDoCorpo(int p)
        {
            string caminho = MaterialDoPersonagem(p);
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, caminho);
            }
            var textura = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}.png")
                          ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtePersonagens}/Personagem_{Personagens.Modelos[p]}.jpg");
            if (textura == null) Debug.LogWarning($"A textura do personagem {Personagens.Modelos[p]} não está em {ArtePersonagens} (o bloco_exportar.py, em Modelo 3D/Principal).");
            m.SetTexture("_BaseMap", textura);
            m.mainTexture = textura;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.15f);
            m.SetFloat("_Metallic", 0f);
            m.SetShaderPassEnabled("MotionVectors", false);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>O corpo do personagem: rig Generic com avatar do próprio modelo, sem "Bake Axis Conversion" (como o
        /// Jogador.fbx), o material dele (e o das armas, a paleta) e um clipe por faixa de NLA, com o nome dela.</summary>
        static void ImportarPersonagem(int p, Material material)
        {
            var imp = Importador(FbxDoPersonagem(p));
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.bakeAxisConversion = false;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Personagens.Modelos[p]), material);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Pistola"), AssetDatabase.LoadAssetAtPath<Material>(MaterialArma));
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Fumo_Paleta"), AssetDatabase.LoadAssetAtPath<Material>(MaterialArma));
            ErroPequeno(imp);
            imp.SaveAndReimport();
            imp.clipAnimations = Clipes(imp, t => t, n => EmLacoNoCorpo.Contains(n) || EmLacoDosMoradores.Contains(n) ||
                                                          n.EndsWith("_Segurar") || n.EndsWith("_Mirar"));
            imp.SaveAndReimport();
        }

        /// <summary>
        /// A compressão das animações do corpo, com um décimo do erro de sempre (03/11/2026, a pedido: os itens pequenos
        /// mexiam na mão). Com o padrão (0,5° por osso), os erros dos ossos do braço somam uns milímetros na mão, e o que
        /// está num osso à parte (o maço, o cigarro, a arma) escorrega em relação aos dedos.
        /// </summary>
        internal static void ErroPequeno(ModelImporter imp)
        {
            imp.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            imp.animationRotationError = 0.05f;
            imp.animationPositionError = 0.05f;
            imp.animationScaleError = 0.05f;
        }

        /// <summary>Os ícones e as fotos: transparentes, sem mipmap e sem compressão (vão direto para a tela).</summary>
        internal static void ImportarIcones()
        {
            foreach (var caminho in Enumerable.Range(0, Itens.QuantosModelos).SelectMany(i => new[] { IconeDo(i), FotoDo(i) })
                         .Concat(Enumerable.Range(0, Itens.QuantosEquipamentos).SelectMany(k => new[] { IconeDoEquipamento(k), FotoDoEquipamento(k) }))
                         .Concat(Enumerable.Range(0, Itens.QuantasMunicoes).SelectMany(k => new[] { IconeDaMunicao(k), FotoDaMunicao(k) }))
                         .Concat(Enumerable.Range(0, Itens.QuantasPecas).SelectMany(k => new[] { IconeDaPeca(k), FotoDaPeca(k) }))
                         .Concat(Enumerable.Range(0, Itens.QuantosDaSinuca).SelectMany(k => new[] { IconeDaSinuca(k), FotoDaSinuca(k) }))
                         .Concat(Enumerable.Range(0, Itens.QuantosLoots).SelectMany(k => new[] { IconeDoLoot(k), FotoDoLoot(k) })))
            {
                if (!(AssetImporter.GetAtPath(caminho) is TextureImporter imp))
                {
                    Debug.LogWarning($"A imagem {caminho} não existe (copie de Modelo 3D/Jogador/Icones).");
                    continue;
                }
                if (imp.alphaIsTransparency && !imp.mipmapEnabled && imp.textureCompression == TextureImporterCompression.Uncompressed
                    && imp.npotScale == TextureImporterNPOTScale.None) continue;
                imp.textureType = TextureImporterType.Default;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.npotScale = TextureImporterNPOTScale.None;   // o tamanho de cada um é a proporção das células do item
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ importação

        static ModelImporter Importador(string caminho)
        {
            var imp = AssetImporter.GetAtPath(caminho) as ModelImporter;
            if (imp == null) throw new FileNotFoundException("FBX não encontrado (copie da pasta de arte)", caminho);
            return imp;
        }

        /// <summary>Um clipe por take (o nome da faixa de NLA do Blender), do primeiro ao último quadro.</summary>
        static ModelImporterClipAnimation[] Clipes(ModelImporter imp, System.Func<string, string> nome, System.Func<string, bool> laco = null)
        {
            // (o fumo, 03/11/2026: os do maço são Maco_Idle, Maco_Walk e Maco_Run)
            laco ??= n => EmLaco.Any(l => n == l || n.StartsWith(l + "_") || n.EndsWith("_" + l));
            return imp.importedTakeInfos.Select(t => (take: t, n: nome(t.name))).Where(x => x.n != null).Select(x => new ModelImporterClipAnimation
            {
                name = x.n, takeName = x.take.name,
                firstFrame = Mathf.Round(x.take.startTime * x.take.sampleRate), lastFrame = Mathf.Round(x.take.stopTime * x.take.sampleRate),
                loopTime = laco(x.n),
            }).ToArray();
        }

        internal static void ImportarFP(string caminho)
        {
            var imp = Importador(caminho);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.bakeAxisConversion = false;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Personagem"), AssetDatabase.LoadAssetAtPath<Material>(MaterialPersonagem));
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Pistola"), AssetDatabase.LoadAssetAtPath<Material>(MaterialArma));
            // os braços do personagem principal em blocos: a textura dele (o material do corpo)
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "PrincipalBloco"), MaterialDoCorpo(0));
            // as peças do fumo (o maço, o cigarro e o isqueiro): a paleta (a brasa e a chama acesas: a MontagemDoFumo)
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Fumo_Paleta"), AssetDatabase.LoadAssetAtPath<Material>(MaterialArma));
            // sem compressão (03/11/2026, a pedido: o maço e o cigarro mexiam na mão): a 30 cm da câmera, os milímetros
            // que a compressão tira dos ossos do braço apareciam entre os dedos e o que está num osso à parte
            imp.animationCompression = ModelImporterAnimationCompression.Off;
            imp.clipAnimations = Clipes(imp, t => t);
            imp.SaveAndReimport();
        }

        /// <summary>O corpo: as animações da pistola (TP_Idle → Idle) e as de arma longa (TP_Idle_Rifle → Idle_Rifle).</summary>
        static void ImportarCorpo()
        {
            var imp = Importador(Arte + "/Jogador.fbx");
            imp.clipAnimations = Clipes(imp, t => t.StartsWith("TP_") ? t.Substring(3) : null);
            imp.SaveAndReimport();
        }

        static void ImportarArmas()
        {
            ImportarAvulsas(FbxArmas);
            ImportarAvulsas(FbxItens);
            for (int i = Armas.Quantas; i < Itens.QuantosModelos; i++)
                if (File.Exists(FbxAvulsaDoItem(i))) ImportarAvulsas(FbxAvulsaDoItem(i));
            ImportarAvulsas(FbxEquipamentos);
            ImportarAvulsas(FbxMunicao);
            ImportarAvulsas(FbxPecas);
            ImportarAvulsas(FbxSinuca);
            if (File.Exists(FbxLoot)) ImportarAvulsas(FbxLoot);
            if (File.Exists(FbxLootSucata)) ImportarAvulsas(FbxLootSucata);
            for (int i = 0; i < Armas.Quantas; i++)
                if (File.Exists(FbxAvulsaDa(i))) ImportarAvulsas(FbxAvulsaDa(i));
        }

        internal static void ImportarAvulsas(string fbx)
        {
            var imp = Importador(fbx);
            imp.animationType = ModelImporterAnimationType.None;
            imp.importAnimation = false;
            imp.isReadable = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Pistola"), AssetDatabase.LoadAssetAtPath<Material>(MaterialArma));
            imp.SaveAndReimport();
        }

        /// <summary>
        /// A arma ou o item avulso numa malha só (as peças juntas), com a origem onde a mão segura, o cano (a frente) em +Z
        /// e o topo em +Y.
        /// </summary>
        static void MontarMalha(int modelo)
        {
            if (ArmasNovas.MalhaSolta(modelo)) return;   // a arma nova (Art/Armas), se o modelo tem uma
            string fbx = modelo >= Armas.Quantas ? (File.Exists(FbxAvulsaDoItem(modelo)) ? FbxAvulsaDoItem(modelo) : FbxItens)
                : File.Exists(FbxAvulsaDa(modelo)) ? FbxAvulsaDa(modelo) : FbxArmas;
            Juntar(fbx, Itens.Modelos[modelo] + "_", MalhaDo(modelo));
        }

        /// <summary>As peças &lt;prefixo&gt;* do FBX numa malha só, gravada no caminho.</summary>
        internal static void Juntar(string fbx, string prefixo, string caminho)
        {
            var pecas = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().Where(m => m.name.StartsWith(prefixo)).ToArray();
            if (pecas.Length == 0) throw new System.Exception($"Nenhuma peça {prefixo}* no {fbx}.");
            var juntas = pecas.Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity }).ToArray();
            var malha = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
            bool nova = malha == null;
            if (nova) malha = new Mesh();
            malha.Clear();
            malha.name = Path.GetFileNameWithoutExtension(caminho);
            malha.CombineMeshes(juntas, true, false);
            malha.RecalculateBounds();
            if (nova) AssetDatabase.CreateAsset(malha, caminho);
            else EditorUtility.SetDirty(malha);
        }

        // ------------------------------------------------------------------ Animator

        static AnimationClip Clipe(string fbx, string nome)
        {
            var c = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(a => a.name == nome);
            if (c == null) throw new System.Exception($"O clipe {nome} não está no {fbx}.");
            return c;
        }

        /// <summary>
        /// Os braços: a base é uma árvore pelo Speed (parado, andando, correndo); a camada "Ações" tem os estados que o
        /// código toca do começo (Fire, DryFire, Reload e Sacar), e cada um volta sozinho ao estado vazio.
        /// Os clipes são os da pistola; as outras armas usam um override.
        /// </summary>
        static void MontarControladorFP()
        {
            string fbx = FbxFP(0);
            AssetDatabase.DeleteAsset(ControladorFP);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControladorFP);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var baseSm = ctrl.layers[0].stateMachine;
            var arvore = new BlendTree { name = "Locomoção", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(arvore, ctrl);
            arvore.AddChild(Clipe(fbx, "Idle"), 0f);
            arvore.AddChild(Clipe(fbx, "Walk"), 2.0f);
            arvore.AddChild(Clipe(fbx, "Run"), 4.2f);
            var loc = baseSm.AddState("Locomoção");
            loc.motion = arvore;
            loc.writeDefaultValues = false;
            baseSm.defaultState = loc;

            ctrl.AddLayer("Ações");
            var camadas = ctrl.layers;
            camadas[1].defaultWeight = 1f;
            camadas[1].blendingMode = AnimatorLayerBlendingMode.Override;
            ctrl.layers = camadas;
            var sm = ctrl.layers[1].stateMachine;
            var vazio = sm.AddState("Vazio");
            vazio.writeDefaultValues = false;
            sm.defaultState = vazio;
            foreach (var nome in new[] { "Fire", "DryFire", "Reload", "Sacar" })
            {
                var e = sm.AddState(nome);
                e.motion = Clipe(fbx, nome);
                e.writeDefaultValues = false;
                var volta = e.AddTransition(vazio);
                volta.hasExitTime = true; volta.exitTime = 1f; volta.duration = 0.08f; volta.hasFixedDuration = true;
            }
            EditorUtility.SetDirty(ctrl);
        }

        /// <summary>Um override do controlador: cada clipe da base trocado pelo da arma (de outro FBX, ou com outro nome).</summary>
        internal static void MontarOverride(string controlador, string fbxBase, string fbxArma, string[] clipes, System.Func<string, string> nome, string caminho) =>
            MontarOverride(controlador, fbxBase, clipes, c => Clipe(fbxArma, nome(c)), caminho);

        /// <summary>Um override do controlador com o clipe dado para cada um da base (de um FBX ou de um .anim).</summary>
        static void MontarOverride(string controlador, string fbxBase, string[] clipes, System.Func<string, AnimationClip> clipe, string caminho)
        {
            var ov = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(caminho);
            if (ov == null)
            {
                ov = new AnimatorOverrideController();
                AssetDatabase.CreateAsset(ov, caminho);
            }
            ov.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controlador);
            var trocas = clipes.Select(c => new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(Clipe(fbxBase, c), clipe(c))).ToList();
            ov.ApplyOverrides(trocas);
            EditorUtility.SetDirty(ov);
        }

        // ------------------------------------------------------------------ o suporte na cena

        /// <summary>
        /// "Parede de armas": um NetworkObject da cena no lugar do móvel "Painel_Armas" (posto pela montagem da cidade na
        /// parede do fundo do salão do bunker), com as 8 vagas do painel, cada uma de um tipo de arma, com o colisor que a
        /// mira procura (do tamanho da arma dela) e a arma em pé no apoio.
        /// </summary>
        public static void MontarSuporte(UnityEngine.SceneManagement.Scene cena)
        {
            var velho = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "Parede de armas");
            if (velho != null) Object.DestroyImmediate(velho);
            var movel = cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Painel_Armas");
            if (movel == null)
            {
                Debug.LogWarning("O móvel Painel_Armas não está na cena: rode a montagem da cidade antes.");
                return;
            }
            var raiz = new GameObject("Parede de armas");
            raiz.transform.SetPositionAndRotation(movel.position, movel.rotation);
            raiz.AddComponent<NetworkObject>();
            var parede = raiz.AddComponent<ParedeDeArmas>();
            parede.malhas = Enumerable.Range(0, Armas.Quantas).Select(i => AssetDatabase.LoadAssetAtPath<Mesh>(MalhaDo(i))).ToArray();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialArma);
            parede.vagas = new VagaDeArma[VagasDoPainel.Length];
            for (int k = 0; k < VagasDoPainel.Length; k++)
            {
                var (dono, x, y) = VagasDoPainel[k];
                var go = new GameObject($"Vaga {k + 1} ({Armas.Dados(dono).nome})");
                go.transform.SetParent(raiz.transform, false);
                go.transform.localPosition = new Vector3(x, y, FrenteDoPainel);
                // o colisor cobre a arma da vaga, em pé no apoio (o comprimento dela ao longo do painel)
                var b = parede.malhas[(int)dono].bounds;
                var col = go.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, b.size.y / 2f, 0.06f);
                col.size = new Vector3(b.size.z + 0.06f, b.size.y + 0.04f, 0.12f);
                var arma = new GameObject("Arma");
                arma.transform.SetParent(go.transform, false);
                var filtro = arma.AddComponent<MeshFilter>();
                var r = arma.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.On;
                var vaga = go.AddComponent<VagaDeArma>();
                vaga.parede = parede; vaga.indice = k; vaga.dono = dono; vaga.filtro = filtro;
                parede.vagas[k] = vaga;
            }
        }

        /// <summary>
        /// "Itens no mundo": um NetworkObject da cena com o <see cref="ItensNoMundo"/>, as malhas de tudo o que pode ficar
        /// no chão (as armas largadas, a lata, a garrafa, as mochilas, o coldre e as caixas de munição) e os itens do começo,
        /// um em cada marca "Lugar de item (...)" que a montagem da cidade põe nos móveis das casas, dos apartamentos e do
        /// depósito do bunker.
        /// </summary>
        public static void MontarItensNoMundo(UnityEngine.SceneManagement.Scene cena)
        {
            var malhas = Enumerable.Range(0, Itens.QuantosModelos).Select(i => AssetDatabase.LoadAssetAtPath<Mesh>(MalhaDo(i))).ToArray();
            if (malhas.Any(m => m == null))
            {
                Debug.LogWarning("As malhas dos itens ainda não existem: rode a montagem das armas.");
                return;
            }
            var velho = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "Itens no mundo");
            if (velho != null) Object.DestroyImmediate(velho);
            var marcas = cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name.StartsWith("Lugar de item")).ToList();
            var go = new GameObject("Itens no mundo");
            go.AddComponent<NetworkObject>();
            var mundo = go.AddComponent<ItensNoMundo>();
            mundo.malhas = malhas;
            mundo.malhasDeEquipamento = Enumerable.Range(0, Itens.QuantosEquipamentos).Select(k => AssetDatabase.LoadAssetAtPath<Mesh>(MalhaDoEquipamento(k))).ToArray();
            mundo.malhasDeMunicao = Enumerable.Range(0, Itens.QuantasMunicoes).Select(k => AssetDatabase.LoadAssetAtPath<Mesh>(MalhaDaMunicao(k))).ToArray();
            mundo.malhasDePeca = Enumerable.Range(0, Itens.QuantasPecas).Select(k => AssetDatabase.LoadAssetAtPath<Mesh>(MalhaDaPeca(k))).ToArray();
            mundo.malhasDaSinuca = Enumerable.Range(0, Itens.QuantosDaSinuca).Select(k => AssetDatabase.LoadAssetAtPath<Mesh>(MalhaDaSinuca(k))).ToArray();
            mundo.malhasDeLoot = MalhasDoLoot();
            mundo.material = AssetDatabase.LoadAssetAtPath<Material>(MaterialArma);
            MontagemDoSaque.BancadasNaCena(cena);
            MontagemDoSaque.MontarConstrucoes(cena);
            mundo.lugares = marcas.Select(t => t.position).ToArray();
            // o item vem no nome da marca: "Lugar de item (Comida)", "(Agua)", "(Municao9mm)"...
            mundo.itensDosLugares = marcas.Select(t => System.Enum.TryParse<Item>(t.name.Substring(t.name.IndexOf('(') + 1).TrimEnd(')'), out var item) ? item : Item.Comida).ToArray();
            mundo.girosDosLugares = marcas.Select(t => t.eulerAngles.y).ToArray();
            int municao = mundo.itensDosLugares.Count(Itens.EhMunicao);
            Debug.Log($"Itens no mundo: {marcas.Count - municao} lugares de comida e água e {municao} de munição.");
        }
    }
}
