using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// (09/12/2026) As cenas de teste (Assets/_Game/Scenes/Testes) entram nas Build Settings DESLIGADAS, ao abrir a Unity.
    /// Motivo: o Netcode (NetworkManagerHelper.ScenesInBuildActiveSceneCheck) abre a janela "Add Scene to Scenes in Build"
    /// toda vez que o Play começa numa cena com NetworkManager que não está na lista. A janela trava o editor até alguém
    /// clicar, e travou os testes pelo MCP (o jogo11 do tiro do quadril ficou 31 min parado). Ele só confere se a cena está
    /// na lista, não se está ligada. Desligada, ela não vai para nenhuma build: as builds do Lakewood e do Mundo passam a
    /// cena por código (BuildPlayerOptions.scenes), e a lista já tinha outras cenas desligadas (Mundo, Demo_Cidade, Video...).
    /// Não clique em "Yes" nessa janela: ele põe a cena LIGADA.
    /// </summary>
    [InitializeOnLoad]
    static class CenasDeTesteNaLista
    {
        const string Pasta = "Assets/_Game/Scenes/Testes";

        static CenasDeTesteNaLista()
        {
            // pelo update (na abertura de 09/12 o delayCall da montagem do machado não chegou a rodar)
            EditorApplication.update += UmaVez;
        }

        static void UmaVez()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= UmaVez;
            Conferir();
        }

        [MenuItem("Zombie City Cleaner/Testes/Pôr as cenas de teste na lista (desligadas)")]
        static void Conferir()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !Directory.Exists(Pasta)) return;
            var lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var ja = new List<string>();
            foreach (var s in lista) ja.Add(s.path);
            int novas = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { Pasta }))
            {
                string caminho = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(caminho) || ja.Contains(caminho)) continue;
                lista.Add(new EditorBuildSettingsScene(caminho, false));
                ja.Add(caminho);
                novas++;
            }
            if (novas == 0) return;
            EditorBuildSettings.scenes = lista.ToArray();
            Debug.Log($"Cenas de teste nas Build Settings, desligadas (para o Netcode não perguntar no Play): {novas}.");
        }
    }
}
