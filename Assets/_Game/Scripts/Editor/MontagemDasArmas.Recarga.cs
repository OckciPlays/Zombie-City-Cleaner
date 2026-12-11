using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// A recarga nova do rifle e da submetralhadora em 3ª pessoa e a corrida da submetralhadora (08/12/2026, aprovadas pelo
    /// Pedro no Blender: Trabalho-Claude/recargas_novas). A recarga segue o molde da "FPS AK-74m animations" de Cransh
    /// (Sketchfab, CC BY 4.0: o crédito em Docs/Creditos.md): a mão esquerda busca um pente novo no colete, o de antes cai,
    /// o novo entra e leva um tapa. O FBX só tem o esqueleto, com o osso "pente2" (filho do hand.L, o pente novo na mão
    /// esquerda) e o "mag" (o pente na arma) animados pela escala. Aqui: a importação, a cópia dos clipes, o pente2 na
    /// máscara dos braços, o estado "Correr_Arma" (o parâmetro "CorrendoComArma") no controlador do corpo e a troca da
    /// recarga nos override do rifle e da submetralhadora (a de sucata usa o da real). O GameObject do pente2, com a malha
    /// do carregador de cada arma, vai no corpo pelo <see cref="MontagemDaRede"/> (<see cref="PorOPente2NoCorpo"/>).
    /// Menu: Zombie City Cleaner > Jogador > Pôr a recarga nova (pode rodar de novo; não recria o controlador).
    /// </summary>
    public static partial class MontagemDasArmas
    {
        /// <summary>O FBX dos clipes da recarga nova e da corrida da submetralhadora, no projeto.</summary>
        public const string FbxDaRecarga = ArtePersonagens + "/Personagem_PrincipalBloco_Recarga.fbx";
        const string PastaDaRecarga = ArtePersonagens + "/Recarga";
        /// <summary>De onde o FBX vem (a saída do Blender, fora do repositório): o menu traz a cópia mais nova.</summary>
        const string OrigemDaRecarga = "D:/Zombiegame/Trabalho-Claude/recargas_novas/saida1/Personagem_PrincipalBloco_Recarga.fbx";
        /// <summary>O estado da corrida com a submetralhadora na camada dos braços, e o parâmetro que o liga.</summary>
        public const string EstadoCorrerComArma = "Correr_Arma", ParametroCorrendoComArma = "CorrendoComArma";
        /// <summary>O gatilho do tiro que sai da corrida (a transição Correr_Arma → Atirar, mais longa que a do AnyState).</summary>
        public const string GatilhoDoTiroCorrendo = "FireCorrendo";
        const string ClipeDoCorrerComArma = "Submetralhadora_Correr";
        /// <summary>As armas com a recarga nova e o clipe de cada uma (o override troca o Pistola_Recarregar por ele).</summary>
        static readonly (TipoDeArma arma, string clipe)[] RecargasNovas =
        {
            (TipoDeArma.Rifle, "Rifle_Recarga"),
            (TipoDeArma.Submetralhadora, "Submetralhadora_Recarga"),
        };
        /// <summary>As armas que levam o pente novo na mão esquerda (os modelos com a peça P_&lt;modelo&gt;_carregador).</summary>
        static readonly string[] ModelosDoPente2 = { "Rifle", "Submetralhadora", "Sucata_Submetralhadora" };

        [MenuItem("Zombie City Cleaner/Jogador/Pôr a recarga nova (rifle e submetralhadora)")]
        public static void PorARecargaNova()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de pôr a recarga nova.");
                return;
            }
            if (!PrepararARecarga(true)) return;
            for (int p = 0; p < Personagens.Quantos; p++)
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControladorDoCorpo(p));
                if (ctrl == null) continue;
                PorOPente2NaMascara(AssetDatabase.LoadAssetAtPath<AvatarMask>(MascaraDoTronco(p)));
                PorOCorrerComArmaNoControlador(ctrl);
            }
            TrocarARecargaNosOverrides();
            AssetDatabase.SaveAssets();
            // (o fundo da câmera do prefab sai da névoa da cena aberta, no MontagemDaRede.MontarPrefab: o de antes volta)
            bool temCor = CorDoFundoDoJogador(out var corAntes);
            MontagemDaRede.MontarPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(PrefabDoJogador, ImportAssetOptions.ForceUpdate);
            if (temCor) DevolverCorDoFundo(corAntes);
            MontagemDosSobreviventes.MontarPrefab();
            AssetDatabase.SaveAssets();
            Debug.Log("A recarga nova montada: os clipes (Recarga/), o pente2 na máscara dos braços, o Correr_Arma no controlador, " +
                      "a recarga nos override do rifle e da submetralhadora e os prefabs do jogador e dos sobreviventes.");
        }

        /// <summary>
        /// A importação e a cópia dos clipes da recarga, se o FBX já existe (com 'trazer', copia antes o mais novo da saída do
        /// Blender). Todos são da camada dos braços: o giro do spine passa para o chest. Só os três clipes entram (o FBX pode
        /// trazer outras ações do .blend).
        /// </summary>
        static bool PrepararARecarga(bool trazer)
        {
            if (trazer && File.Exists(OrigemDaRecarga)
                && (!File.Exists(FbxDaRecarga) || File.GetLastWriteTimeUtc(OrigemDaRecarga) > File.GetLastWriteTimeUtc(FbxDaRecarga)))
            {
                File.Copy(OrigemDaRecarga, FbxDaRecarga, true);
                AssetDatabase.ImportAsset(FbxDaRecarga, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            }
            if (!File.Exists(FbxDaRecarga))
            {
                Debug.LogWarning($"Falta {FbxDaRecarga} ({OrigemDaRecarga}): o rifle e a submetralhadora ficam com a recarga de antes.");
                return false;
            }
            var imp = Importador(FbxDaRecarga);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            imp.bakeAxisConversion = false;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            ErroPequeno(imp);
            imp.SaveAndReimport();
            imp.clipAnimations = Clipes(imp, NomeDoClipeDaRecarga, n => n == ClipeDoCorrerComArma);   // (só a corrida em laço)
            imp.SaveAndReimport();
            CopiarClipesDoEsqueleto(FbxDaRecarga, PastaDaRecarga, NomeDoClipeDaRecarga, false, _ => true);
            return true;
        }

        // "PrincipalBloco_Rig|Rifle_Recarga" -> "Rifle_Recarga"; o que não for um dos três fica de fora
        static string NomeDoClipeDaRecarga(string take)
        {
            string n = take.Contains("|") ? take.Substring(take.LastIndexOf('|') + 1) : take;
            return n == ClipeDoCorrerComArma || RecargasNovas.Any(r => r.clipe == n) ? n : null;
        }

        static AnimationClip ClipeDaRecarga(string nome) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{PastaDaRecarga}/{nome}.anim");

        /// <summary>Os clipes da recarga nova já estão no projeto.</summary>
        static bool TemARecargaNova => ClipeDaRecarga(ClipeDoCorrerComArma) != null && RecargasNovas.All(r => ClipeDaRecarga(r.clipe) != null);

        /// <summary>O osso "pente2" na máscara da camada dos braços (o FBX do corpo não o tem: o caminho vai à mão). Pode rodar de novo.</summary>
        static void PorOPente2NaMascara(AvatarMask mascara)
        {
            if (mascara == null) return;
            string mao = null;
            for (int i = 0; i < mascara.transformCount; i++)
            {
                string t = mascara.GetTransformPath(i);
                if (t.EndsWith("/hand.L/pente2"))
                {
                    mascara.SetTransformActive(i, true);
                    EditorUtility.SetDirty(mascara);
                    return;
                }
                if (t.EndsWith("/forearm.L/hand.L")) mao = t;
            }
            if (mao == null)
            {
                Debug.LogWarning($"A máscara {AssetDatabase.GetAssetPath(mascara)} não tem o hand.L: o osso \"pente2\" ficou de fora.");
                return;
            }
            int k = mascara.transformCount;
            mascara.transformCount = k + 1;
            mascara.SetTransformPath(k, mao + "/pente2");
            mascara.SetTransformActive(k, true);
            EditorUtility.SetDirty(mascara);
        }

        /// <summary>
        /// O "Correr_Arma" na camada dos braços (pode rodar de novo: tira o de antes pelo nome). Entra só do Segurar, com o
        /// "CorrendoComArma" (o JogadorRede o liga só com a submetralhadora, correndo, sem mirar); sai para o Segurar quando ele
        /// cai e para o Mirar ao mirar. Nunca pelo AnyState: a recarga e o tiro não são cortados (os AnyState deles passam por
        /// cima deste).
        /// </summary>
        static void PorOCorrerComArmaNoControlador(AnimatorController ctrl)
        {
            var clipe = ClipeDaRecarga(ClipeDoCorrerComArma);
            if (ctrl == null || ctrl.layers.Length < 2 || clipe == null) return;
            if (!ctrl.parameters.Any(x => x.name == ParametroCorrendoComArma))
                ctrl.AddParameter(ParametroCorrendoComArma, AnimatorControllerParameterType.Bool);
            if (!ctrl.parameters.Any(x => x.name == GatilhoDoTiroCorrendo))
                ctrl.AddParameter(GatilhoDoTiroCorrendo, AnimatorControllerParameterType.Trigger);
            var cima = ctrl.layers[1].stateMachine;   // a "Braços"
            AnimatorState Achar(string n) => cima.states.Select(s => s.state).FirstOrDefault(s => s.name == n);
            var velho = Achar(EstadoCorrerComArma);
            if (velho != null) cima.RemoveState(velho);
            var segurar = Achar("Segurar") ?? cima.defaultState;
            var mirar = Achar("Mirar");
            var atirar = Achar("Atirar");
            if (segurar == null) return;
            var correr = cima.AddState(EstadoCorrerComArma, new Vector3(600f, -120f, 0f));
            correr.motion = clipe;
            correr.writeDefaultValues = false;   // (como todos os da camada)
            void Ir(AnimatorState de, AnimatorState para, AnimatorConditionMode modo, string parametro, float duracao)
            {
                if (de == null || para == null) return;
                var t = de.AddTransition(para);
                t.AddCondition(modo, 0f, parametro);
                t.hasExitTime = false;
                t.duration = duracao;
                t.hasFixedDuration = true;
            }
            Ir(segurar, correr, AnimatorConditionMode.If, ParametroCorrendoComArma, 0.2f);
            // (08/12/2026, rodada 1 do teste: pelo AnyState, de 0,04 s, a mão esquerda solta da corrida pulava 23 cm num quadro
            // até a arma) o tiro saindo da corrida vem pelo "FireCorrendo", em 0,12 s; a primeira das saídas: o Bool cai no
            // mesmo quadro do tiro (JogadorRede.CorrendoComArmaAgora segura a pose de tiro um pouco depois dele)
            Ir(correr, atirar, AnimatorConditionMode.If, GatilhoDoTiroCorrendo, 0.12f);
            Ir(correr, mirar, AnimatorConditionMode.If, "Aiming", 0.15f);   // (antes da saída para o Segurar: ao mirar, o Bool cai no mesmo quadro)
            Ir(correr, segurar, AnimatorConditionMode.IfNot, ParametroCorrendoComArma, 0.2f);
            EditorUtility.SetDirty(ctrl);
        }

        /// <summary>
        /// A recarga nova nos override do rifle e da submetralhadora: a chave "Pistola_Recarregar" passa a tocar o clipe novo.
        /// Só nos override (o estado Recarregar do controlador é de todos: a pistola, a sniper, a espingarda e o peteleco do
        /// cigarro). Pode rodar de novo; depois da montagem das armas, que regrava a chave com a recarga de antes.
        /// </summary>
        public static void TrocarARecargaNosOverrides()
        {
            if (!TemARecargaNova) return;
            for (int p = 0; p < Personagens.Quantos; p++)
                foreach (var (arma, nome) in RecargasNovas)
                {
                    var ov = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(ControladorTPDoPersonagem(p, (int)arma));
                    var novo = ClipeDaRecarga(nome);
                    if (ov == null || novo == null) continue;
                    var trocas = new List<KeyValuePair<AnimationClip, AnimationClip>>(ov.overridesCount);
                    ov.GetOverrides(trocas);
                    bool achou = false;
                    for (int k = 0; k < trocas.Count; k++)
                        if (trocas[k].Key != null && trocas[k].Key.name == "Pistola_Recarregar")
                        {
                            trocas[k] = new KeyValuePair<AnimationClip, AnimationClip>(trocas[k].Key, novo);
                            achou = true;
                        }
                    if (!achou)
                    {
                        Debug.LogWarning($"O {AssetDatabase.GetAssetPath(ov)} não tem a chave Pistola_Recarregar: a recarga nova ficou de fora.");
                        continue;
                    }
                    ov.ApplyOverrides(trocas);
                    EditorUtility.SetDirty(ov);
                }
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// O pente novo no corpo (chamado pelo MontagemDaRede.MontarCorpo, depois das malhas novas): o vazio "pente2" no hand.L,
        /// no repouso do osso do FBX da recarga, e dentro dele uma cópia do carregador de cada arma (P_&lt;modelo&gt;_pente2, com a
        /// malha e o lugar do P_&lt;modelo&gt;_carregador: o pente2 tem o mesmo repouso do mag no esqueleto), desligada e ligada
        /// junto com a arma pelo <see cref="PecasDaArma"/>. Escondido pela escala fora da recarga (o clipe e o
        /// <see cref="CorpoDoPersonagem"/>). Sem o FBX da recarga, nada.
        /// </summary>
        internal static Transform PorOPente2NoCorpo(Transform corpo, GameObject[] naMao, List<Renderer> renderers, out Transform mag)
        {
            mag = null;
            var todos = corpo.GetComponentsInChildren<Transform>(true);
            mag = todos.FirstOrDefault(t => t.name == "mag" && t.parent != null && t.parent.name == "weapon.R");
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxDaRecarga);
            var osso = fbx != null ? fbx.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "pente2" && t.parent != null && t.parent.name == "hand.L") : null;
            var mao = todos.FirstOrDefault(t => t.name == "hand.L");
            if (osso == null || mao == null || !TemARecargaNova) return null;
            var pente2 = new GameObject("pente2").transform;
            pente2.SetParent(mao, false);
            pente2.localPosition = osso.localPosition;
            pente2.localRotation = osso.localRotation;
            pente2.localScale = Vector3.zero;   // (escondido até a recarga)
            foreach (var modelo in ModelosDoPente2)
            {
                int i = System.Array.IndexOf(Itens.Modelos, modelo);
                var carregador = todos.FirstOrDefault(t => t.name == $"P_{modelo}_carregador");
                if (i < 0 || carregador == null || naMao == null || i >= naMao.Length || naMao[i] == null)
                {
                    Debug.LogWarning($"O corpo não tem o P_{modelo}_carregador (ou a arma): o pente novo dele ficou de fora.");
                    continue;
                }
                var copia = Object.Instantiate(carregador.gameObject, pente2, false);
                copia.name = $"P_{modelo}_pente2";
                copia.transform.localPosition = carregador.localPosition;
                copia.transform.localRotation = carregador.localRotation;
                copia.transform.localScale = carregador.localScale;
                copia.SetActive(false);
                var pecas = naMao[i].GetComponent<PecasDaArma>();
                if (pecas == null) pecas = naMao[i].AddComponent<PecasDaArma>();
                pecas.pecas = (pecas.pecas ?? new GameObject[0]).Append(copia).ToArray();
                renderers.AddRange(copia.GetComponentsInChildren<Renderer>(true));
            }
            return pente2;
        }
    }
}
