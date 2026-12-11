using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Vehicles;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// Monta a cena de teste do E (04/12/2026, a pedido do Pedro: "vamos fazer uma scene separada, acho que vai ficar mais
    /// facil para visualizar e testar, pode ser só uma casa com movéis e um carro também para testar"): copia do Lakewood só o
    /// que a casa, o carro, os itens e os zumbis precisam (a luz, o clima, a rede, os efeitos, os itens, as construções e os
    /// zumbis; a mobília nova, as portas e as estantes; as mochilas), sem o mapa, sem o mundo e sem o save. O resto sai do
    /// <see cref="CenaDeTesteDoE"/> no Play. A cena não entra na lista do build.
    /// (04/12/2026) Também o carro abandonado da cidade (um kit dos carros do mundo) e o NetworkObject "Peças dos carros
    /// (teste)", com o <see cref="PecasDosCarros"/> da Demo_Cidade, que guarda o capô, as rodas e o macaco dele.
    /// </summary>
    public static class MontagemDaCenaDoE
    {
        public const string Cena = "Assets/_Game/Scenes/Testes/TesteDoE.unity";
        const string Lakewood = "Assets/_Game/Scenes/Lakewood.unity";
        const string Caminhonete = "Assets/_Game/Prefabs/Veiculos/Caminhonete.prefab";
        const string CarroAbandonado = "Assets/_Game/Prefabs/Veiculos/Mundo/Kit_Carro_Sedan_Cinza.prefab";
        const string Grama = "Assets/_Game/Art/Materials/Teste_Grama.mat";
        // (06/12/2026, a mata do teste) o chão do Lakewood, só dentro da mata (o Chao.shader)
        const string ChaoDaMata = "Assets/_Game/Art/Mundo/Chao.mat";

        // as raízes do Lakewood copiadas inteiras
        static readonly string[] Inteiras =
        {
            "Sol e lua", "Pós-processamento (noite)", "Pós-processamento (dia)", "Câmera do menu", "Clima", "Rede", "Efeitos",
            "Pontos de nascimento", "Itens no mundo", "Construções no mundo", "Zumbis",
        };

        [MenuItem("Zombie City Cleaner/Testes/Montar a cena do teste do E")]
        public static void Montar()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Teste do E] Saia do Play antes de montar a cena.");
                return;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogWarning($"[Teste do E] A cena {SceneManager.GetSceneAt(i).name} tem mudanças sem salvar: salve ou descarte antes (nada foi feito).");
                    return;
                }
            var antes = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var origem = SceneManager.GetSceneByPath(Lakewood);
                bool abriu = !origem.IsValid() || !origem.isLoaded;
                if (abriu) origem = EditorSceneManager.OpenScene(Lakewood, OpenSceneMode.Additive);
                var nova = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                // (a nova é a ativa: as cópias nascem nela, e o Lakewood não fica com mudanças para salvar)
                SceneManager.SetActiveScene(nova);
                var raizes = new Dictionary<string, GameObject>();
                foreach (var g in origem.GetRootGameObjects()) raizes[g.name] = g;

                var copias = new Dictionary<GameObject, GameObject>();
                foreach (var nome in Inteiras)
                {
                    if (!raizes.TryGetValue(nome, out var g))
                    {
                        Debug.LogWarning($"[Teste do E] O Lakewood não tem \"{nome}\".");
                        continue;
                    }
                    var copia = Object.Instantiate(g);
                    copia.name = g.name;
                    SceneManager.MoveGameObjectToScene(copia, nova);
                    copias[g] = copia;
                }
                // o que apontava para outra raiz do Lakewood (o Clima: o sol e o pós-processamento) aponta para a cópia dela
                foreach (var copia in copias.Values) Religar(copia, copias);
                // as partes das raízes do mundo que a casa precisa (cada uma com o NetworkObject da raiz de lá)
                Parte(raizes, "Obras das cidades", "Obras (teste)", nova, typeof(MobiliaNovaDoMundo), typeof(PortasDoMundo), typeof(EstantesDoBunker));
                // (06/12/2026) com o MundoDeLakewood só das árvores do teste do machado (LakewoodNaCena.Teste.cs)
                Parte(raizes, "Mundo (Lakewood)", "Mundo (teste)", nova, typeof(MochilasNoChao), typeof(MundoDeLakewood));
                SoAsArvoresNoMundoDoTeste(nova);

                var teste = new GameObject("Teste do E");
                SceneManager.MoveGameObjectToScene(teste, nova);
                var host = teste.AddComponent<CenaDeTesteDoE>();
                if (raizes.TryGetValue("Lakewood", out var lw) && lw.TryGetComponent<LakewoodNaCena>(out var naCena))
                {
                    host.materialDaCasa = naCena.materialDasCasas != null ? naCena.materialDasCasas : naCena.materialDaCidade;
                    host.materialDaCidade = naCena.materialDaCidade;   // (o lixo, 04/12/2026)
                    host.pinheiros = naCena.pinheiros;   // (as árvores do teste do machado, 06/12/2026)
                    // (a mata do teste, 06/12/2026) o chão e a grama do Lakewood
                    host.materialDoChaoDaMata = naCena.materialDoChao;
                    host.malhaDaGrama = naCena.malhaDaGrama;
                    host.materialDaGrama = naCena.materialDaGrama;
                }
                PorOsCamposDaMata(host);
                // o chão de grama (sem material, o cubo branco e a neblina apagavam as bolinhas: rodada 5 do teste)
                host.materialDoChao = AssetDatabase.LoadAssetAtPath<Material>(Grama);
                if (host.materialDoChao == null) Debug.LogWarning("[Teste do E] Sem o material do chão em " + Grama);
                host.caminhonete = AssetDatabase.LoadAssetAtPath<GameObject>(Caminhonete);
                if (host.caminhonete == null) Debug.LogWarning("[Teste do E] Sem o prefab da caminhonete em " + Caminhonete);
                // (04/12/2026) o carro abandonado: o kit dos carros do mundo e, como o "Peças dos carros" da Demo_Cidade, o
                // NetworkObject com o PecasDosCarros (o capô do carro entra na lista dele no Play, antes de hospedar)
                host.carroDaCidade = AssetDatabase.LoadAssetAtPath<GameObject>(CarroAbandonado);
                if (host.carroDaCidade == null) Debug.LogWarning("[Teste do E] Sem o kit do carro abandonado em " + CarroAbandonado);
                var pecas = new GameObject("Peças dos carros (teste)");
                SceneManager.MoveGameObjectToScene(pecas, nova);
                pecas.AddComponent<NetworkObject>();
                host.pecasDosCarros = pecas.AddComponent<PecasDosCarros>();

                Directory.CreateDirectory(Path.GetDirectoryName(Cena));
                EditorSceneManager.SaveScene(nova, Cena);
                EditorSceneManager.CloseScene(nova, true);
                if (abriu) EditorSceneManager.CloseScene(origem, true);
                // aberta de novo sozinha: os NetworkObject da cena ganham o número deles (o da cena nova), e salva de novo
                var aberta = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Additive);
                foreach (var no in Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include))
                    if (no.gameObject.scene == aberta) EditorUtility.SetDirty(no);
                EditorSceneManager.MarkSceneDirty(aberta);
                EditorSceneManager.SaveScene(aberta);
                EditorSceneManager.CloseScene(aberta, true);
                Debug.Log($"[Teste do E] A cena {Cena} está pronta (fora do build). Abra e dê o Play: ela hospeda sozinha.");
            }
            finally
            {
                // as cenas de antes, como estavam
                if (antes != null && antes.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(antes);
            }
        }

        /// <summary>
        /// (06/12/2026, Docs/31-A-Vegetacao-Nova.md) Os campos da mata do teste (CenaDeTesteDoE.Mata.cs): o catálogo da
        /// vegetação nova, o chão do Lakewood para dentro da mata e a malha e o material da grama densa (o que o Lakewood não
        /// deu vem dos assets). Devolve o que faltou (vazio: tudo certo).
        /// </summary>
        static string PorOsCamposDaMata(CenaDeTesteDoE host)
        {
            var faltou = new List<string>();
            host.comAMata = true;
            if (host.vegetacao == null) host.vegetacao = AssetDatabase.LoadAssetAtPath<VegetacaoDaMata>(MontagemDaVegetacaoNova.Catalogo);
            if (host.materialDoChaoDaMata == null) host.materialDoChaoDaMata = AssetDatabase.LoadAssetAtPath<Material>(ChaoDaMata);
            if (host.malhaDaGrama == null) host.malhaDaGrama = AssetDatabase.LoadAssetAtPath<Mesh>(GeradorDeGrama.Malha);
            if (host.materialDaGrama == null) host.materialDaGrama = AssetDatabase.LoadAssetAtPath<Material>(GeradorDeGrama.MaterialDaGrama);
            if (host.vegetacao == null) faltou.Add("o catálogo " + MontagemDaVegetacaoNova.Catalogo + " (rode Floresta > Montar a vegetação nova)");
            if (host.materialDoChaoDaMata == null) faltou.Add("o chão " + ChaoDaMata);
            if (host.malhaDaGrama == null) faltou.Add("a malha da grama " + GeradorDeGrama.Malha);
            if (host.materialDaGrama == null) faltou.Add("o material da grama " + GeradorDeGrama.MaterialDaGrama);
            foreach (var f in faltou) Debug.LogWarning("[Teste do E] A mata ficou sem " + f + ".");
            return string.Join("; ", faltou);
        }

        /// <summary>
        /// (06/12/2026) Põe a mata na cena do teste do E já montada, sem montar tudo de novo (o "Montar a cena" copia de novo o
        /// Lakewood inteiro e refaz os NetworkObject): só preenche os campos da mata no "Teste do E" e salva a cena. A mata
        /// em si sai no Play (CenaDeTesteDoE.Mata.cs). Recusa no Play, compilando ou com alguma cena aberta sem salvar.
        /// </summary>
        [MenuItem("Zombie City Cleaner/Testes/Pôr a mata na cena do teste do E")]
        public static void PorAMata()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Teste do E] Saia do Play antes de pôr a mata.");
                return;
            }
            if (EditorApplication.isCompiling)
            {
                Debug.LogWarning("[Teste do E] Espere a compilação terminar antes de pôr a mata.");
                return;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogWarning($"[Teste do E] A cena {SceneManager.GetSceneAt(i).name} tem mudanças sem salvar: salve ou descarte antes (nada foi feito).");
                    return;
                }
            if (!File.Exists(Cena))
            {
                Debug.LogWarning("[Teste do E] A cena " + Cena + " não existe: rode antes o menu Testes > Montar a cena do teste do E (ele já põe a mata).");
                return;
            }
            var antes = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var aberta = SceneManager.GetSceneByPath(Cena);
                bool abriu = !aberta.IsValid() || !aberta.isLoaded;
                if (abriu) aberta = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Additive);
                CenaDeTesteDoE host = null;
                foreach (var g in aberta.GetRootGameObjects())
                    if ((host = g.GetComponentInChildren<CenaDeTesteDoE>(true)) != null) break;
                if (host == null)
                {
                    Debug.LogWarning("[Teste do E] A cena não tem o \"Teste do E\" (o CenaDeTesteDoE): rode o menu Testes > Montar a cena do teste do E.");
                    if (abriu) EditorSceneManager.CloseScene(aberta, true);
                    return;
                }
                string faltou = PorOsCamposDaMata(host);
                EditorUtility.SetDirty(host);
                EditorSceneManager.MarkSceneDirty(aberta);
                EditorSceneManager.SaveScene(aberta);
                if (abriu) EditorSceneManager.CloseScene(aberta, true);
                Debug.Log("[Teste do E] A mata está na cena do teste do E (sai no Play, atrás da casa; F1 > Fauna: Ir para a mata)."
                          + (faltou.Length > 0 ? " Faltou: " + faltou : ""));
            }
            finally
            {
                if (antes != null && antes.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(antes);
            }
        }

        // cada referência da cópia a um objeto de uma raiz copiada do Lakewood passa para o mesmo objeto na cópia
        static void Religar(GameObject copia, Dictionary<GameObject, GameObject> copias)
        {
            foreach (var c in copia.GetComponentsInChildren<Component>(true))
            {
                if (c == null || c is Transform) continue;
                var so = new SerializedObject(c);
                var it = so.GetIterator();
                bool mudou = false;
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                    var o = it.objectReferenceValue;
                    var t = o is Component oc ? oc.transform : o is GameObject og ? og.transform : null;
                    if (t == null || !t.gameObject.scene.IsValid() || t.gameObject.scene == copia.scene) continue;
                    if (!copias.TryGetValue(t.root.gameObject, out var raizDaCopia)) continue;
                    var caminho = AnimationUtility.CalculateTransformPath(t, t.root);
                    var igual = string.IsNullOrEmpty(caminho) ? raizDaCopia.transform : raizDaCopia.transform.Find(caminho);
                    if (igual == null) continue;
                    Object novo = igual.gameObject;
                    if (o is Component comp)
                    {
                        var deLa = t.GetComponents(comp.GetType());
                        var daqui = igual.GetComponents(comp.GetType());
                        int k = System.Array.IndexOf(deLa, comp);
                        novo = k >= 0 && k < daqui.Length ? daqui[k] : null;
                    }
                    if (novo == null) continue;
                    it.objectReferenceValue = novo;
                    mudou = true;
                }
                if (mudou) so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // uma raiz nova com o NetworkObject e só os componentes pedidos da raiz de lá (com os valores dela)
        /// <summary>
        /// (06/12/2026) O MundoDeLakewood do "Mundo (teste)" fica só com as árvores do teste: sem o Dia 0, a campanha e o save,
        /// e sem virar o MundoDeLakewood.Instancia (o resto do jogo não acha que a cena de teste é o Lakewood).
        /// </summary>
        public static bool SoAsArvoresNoMundoDoTeste(Scene cena)
        {
            foreach (var m in Object.FindObjectsByType<MundoDeLakewood>(FindObjectsInactive.Include))
            {
                if (m.gameObject.scene != cena) continue;
                var so = new SerializedObject(m);
                var p = so.FindProperty("soAsArvoresDoTeste");
                if (p == null) return false;
                p.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                return true;
            }
            return false;
        }

        static void Parte(Dictionary<string, GameObject> raizes, string de, string nome, Scene nova, params System.Type[] tipos)
        {
            if (!raizes.TryGetValue(de, out var g))
            {
                Debug.LogWarning($"[Teste do E] O Lakewood não tem \"{de}\".");
                return;
            }
            var go = new GameObject(nome);
            SceneManager.MoveGameObjectToScene(go, nova);
            var no = g.GetComponent<NetworkObject>();
            if (no != null && ComponentUtility.CopyComponent(no)) ComponentUtility.PasteComponentAsNew(go);
            foreach (var t in tipos)
            {
                var c = g.GetComponent(t);
                if (c == null)
                {
                    Debug.LogWarning($"[Teste do E] \"{de}\" não tem o {t.Name}.");
                    continue;
                }
                if (ComponentUtility.CopyComponent(c)) ComponentUtility.PasteComponentAsNew(go);
            }
        }
    }
}
