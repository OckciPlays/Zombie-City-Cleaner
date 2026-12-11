using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// Os modelos e os ícones definitivos da colheita da mata (06/12/2026, à noite; Docs/31-A-Vegetacao-Nova.md): o punhado
    /// de mirtilos, os cogumelos e a amanita, do Blender/loot_colheita.py (o Loot_Colheita.fbx, Item_&lt;modelo&gt;_corpo, e os
    /// Icone_/Foto_&lt;modelo&gt;.png em Art/UI/Icones), no lugar das caixinhas do ItensDaCaca.Colheita.
    /// Sem refazer o resto do saque e sem abrir outra cena (a "Montar só o saque" remonta o "Itens no mundo" da cena Mundo, e
    /// o Lakewood e o Jogador.prefab estão com mudanças de outras frentes): só
    /// <list type="bullet">
    /// <item>importa o FBX como os outros do saque (o material "Pistola", legível) e acerta os ícones;</item>
    /// <item>junta as 3 malhas em Malhas/Loot_&lt;modelo&gt;.asset (o mesmo caminho que a montagem inteira usa: a "Montar só o
    /// saque" pega essas malhas pelo caminho quando rodar de novo);</item>
    /// <item>no Jogador.prefab, põe só os 3 ícones e as 3 fotos nas listas (as outras entradas ficam como estão; as listas
    /// crescem até o fim do saque, com vazios no meio, que caem na mesma reserva de hoje);</item>
    /// <item>no "Itens no mundo" da cena aberta (a TesteDoE), o mesmo nas malhas do saque.</item>
    /// </list>
    /// Os 3 itens continuam no ItensDaCaca.Todos: uma cena sem as malhas mostra a caixinha de reserva, como antes.
    /// </summary>
    public static class MontagemDaColheita
    {
        public const string FbxLootColheita = "Assets/_Game/Art/Characters/Jogador/Loot_Colheita.fbx";
        const string Jogador = "Assets/_Game/Prefabs/Jogador.prefab";

        [MenuItem("Zombie City Cleaner/Itens/Montar a colheita da mata (só os 3 itens, na cena aberta)")]
        static void Menu() => Debug.Log(Montar());

        /// <summary>Monta e devolve o resumo (recusa no Play e compilando).</summary>
        public static string Montar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return "[Colheita] Saia do Play e espere a compilação terminar.";
            if (!File.Exists(FbxLootColheita)) return $"[Colheita] Falta o {FbxLootColheita} (copie do Blender/loot_colheita.py).";

            AssetDatabase.Refresh();
            MontagemDasArmas.ImportarAvulsas(FbxLootColheita);
            MontagemDasArmas.ImportarIcones();

            var nomes = AssetDatabase.LoadAllAssetsAtPath(FbxLootColheita).OfType<Mesh>().Select(m => m.name).ToList();
            var indices = Enumerable.Range(0, Itens.QuantosLoots)
                .Where(k => System.Array.IndexOf(ItensDaCaca.Todos, Itens.DoLoot(k).item) >= 0 && nomes.Any(n => n.StartsWith($"Item_{Itens.ModeloDoLoot(k)}_")))
                .ToArray();
            if (indices.Length == 0) return "[Colheita] Nenhum item da colheita no FBX (os nomes Item_<modelo>_*).";
            foreach (int k in indices) MontagemDasArmas.Juntar(FbxLootColheita, $"Item_{Itens.ModeloDoLoot(k)}_", MontagemDasArmas.MalhaDoLoot(k));
            AssetDatabase.SaveAssets();

            var r = new System.Text.StringBuilder("[Colheita] ");
            r.Append(string.Join(", ", indices.Select(k =>
            {
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(MontagemDasArmas.MalhaDoLoot(k));
                return $"{Itens.ModeloDoLoot(k)} (loot {k}: {(m != null ? m.vertexCount + " vértices, " + m.bounds.size.ToString("F3") : "SEM A MALHA")}, " +
                       $"ícone {(AssetDatabase.LoadAssetAtPath<Texture2D>(MontagemDasArmas.IconeDoLoot(k)) != null ? "ok" : "FALTA")}, " +
                       $"foto {(AssetDatabase.LoadAssetAtPath<Texture2D>(MontagemDasArmas.FotoDoLoot(k)) != null ? "ok" : "FALTA")})";
            })));

            // os ícones no prefab do jogador: só os da colheita
            var raiz = PrefabUtility.LoadPrefabContents(Jogador);
            try
            {
                var inv = raiz.GetComponent<InventarioJogador>();
                inv.iconesDeLoot = Crescer(inv.iconesDeLoot, Itens.QuantosLoots);
                inv.fotosDeLoot = Crescer(inv.fotosDeLoot, Itens.QuantosLoots);
                foreach (int k in indices)
                {
                    inv.iconesDeLoot[k] = AssetDatabase.LoadAssetAtPath<Texture2D>(MontagemDasArmas.IconeDoLoot(k));
                    inv.fotosDeLoot[k] = AssetDatabase.LoadAssetAtPath<Texture2D>(MontagemDasArmas.FotoDoLoot(k));
                }
                PrefabUtility.SaveAsPrefabAsset(raiz, Jogador);
                r.Append($"; no Jogador.prefab ({inv.iconesDeLoot.Length} ícones de saque)");
            }
            finally { PrefabUtility.UnloadPrefabContents(raiz); }

            // as malhas no "Itens no mundo" da cena aberta
            var mundo = Object.FindAnyObjectByType<ItensNoMundo>(FindObjectsInactive.Include);
            if (mundo == null) r.Append("; a cena aberta não tem o \"Itens no mundo\"");
            else
            {
                int antes = mundo.malhasDeLoot != null ? mundo.malhasDeLoot.Length : 0;
                mundo.malhasDeLoot = Crescer(mundo.malhasDeLoot, Itens.QuantosLoots);
                foreach (int k in indices) mundo.malhasDeLoot[k] = AssetDatabase.LoadAssetAtPath<Mesh>(MontagemDasArmas.MalhaDoLoot(k));
                EditorUtility.SetDirty(mundo);
                EditorSceneManager.MarkSceneDirty(mundo.gameObject.scene);
                EditorSceneManager.SaveScene(mundo.gameObject.scene);
                r.Append($"; no \"Itens no mundo\" de {mundo.gameObject.scene.name} (a lista ia até {antes}, agora {mundo.malhasDeLoot.Length})");
            }
            AssetDatabase.SaveAssets();
            return r.ToString();
        }

        /// <summary>
        /// Em lote, com a Unity fechada (Unity.exe -batchmode -executeMethod
        /// ZombieCityCleaner.EditorTools.MontagemDaColheita.EmLoteNaCenaDoE): a vegetação nova (as importações, os materiais
        /// e o catálogo) e, com a cena do teste do E aberta, a colheita. Grava os dois resumos no log e sai.
        /// </summary>
        public static void EmLoteNaCenaDoE()
        {
            int codigo = 0;
            try
            {
                Debug.Log("[Lote] " + MontagemDaVegetacaoNova.Montar());
                EditorSceneManager.OpenScene(MontagemDaCenaDoE.Cena, OpenSceneMode.Single);
                Debug.Log("[Lote] " + Montar());
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                codigo = 1;
            }
            EditorApplication.Exit(codigo);
        }

        // a lista com pelo menos n lugares, sem mexer nos que já tinha
        static T[] Crescer<T>(T[] a, int n) where T : Object
        {
            a ??= System.Array.Empty<T>();
            if (a.Length >= n) return a;
            var b = new T[n];
            System.Array.Copy(a, b, a.Length);
            return b;
        }
    }
}
