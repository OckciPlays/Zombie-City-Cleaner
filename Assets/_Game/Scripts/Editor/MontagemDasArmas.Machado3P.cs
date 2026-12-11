using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// (08/12/2026, a pedido do Pedro: "tem como já ir compilando os machados? ai quando abro a unity já fica tudo pronto")
    /// Ao abrir a Unity, se a pasta do O Oco tem um FBX do machado mais novo que o do projeto, roda a montagem do machado em
    /// 3ª pessoa sozinha, uma vez (o mesmo do menu). Fora do Play e sem o modo em lote; depois disso o FBX do projeto fica com
    /// a data do da pasta (o File.Copy guarda a data) e não roda de novo. Nas outras máquinas, sem a pasta, nada.
    /// </summary>
    [InitializeOnLoad]
    static class MachadoNovoAoAbrir
    {
        const string Chave = "ZCC.MachadoNovoAoAbrir";

        static MachadoNovoAoAbrir()
        {
            if (Application.isBatchMode || SessionState.GetBool(Chave, false)) return;
            // (09/12/2026) pelo update, e não pelo delayCall: na abertura de 09/12 o delayCall não chegou a rodar
            EditorApplication.update += Talvez;
        }

        static void Talvez()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Talvez;
            if (SessionState.GetBool(Chave, false)) return;
            SessionState.SetBool(Chave, true);
            if (!MontagemDasArmas.MachadoNovoNaPasta) return;
            Debug.Log("O machado novo do O Oco chegou (a v2): montando o machado em 3ª pessoa (o menu Jogador > Montar o machado em 3ª pessoa).");
            MontagemDasArmas.MontarOMachado3P();
        }
    }

    /// <summary>
    /// O machado em 3ª pessoa (06/12/2026, Docs/30, a etapa 5; os clipes da sessão "O Oco", aprovados pelo Pedro: o
    /// Segurar e o Lateral no v4, o Diagonal e o Vertical no v11; D:\teste blender\Machado_3P\INTEGRACAO.md). O FBX só tem o
    /// esqueleto, com o osso "arma" (filho do hand.R) ANIMADO: o machado gira dentro das mãos (a "volta"). Aqui: a importação,
    /// a cópia dos clipes com as curvas do "arma", o "arma" na máscara dos braços, os estados dos golpes no controlador do
    /// corpo e o override do machado (o Segurar novo; o Atirar, que os sobreviventes de machado ainda tocam, vira o Diagonal
    /// do peito para cima). A peça do machado vai presa no "arma" do corpo (<see cref="MontagemDaRede"/>, ArmaBrancaNoCorpo).
    /// Menu: Zombie City Cleaner > Jogador > Montar o machado em 3ª pessoa (pode rodar de novo; não recria o controlador).
    /// </summary>
    public static partial class MontagemDasArmas
    {
        /// <summary>O FBX dos clipes do machado em 3ª pessoa, no projeto.</summary>
        public const string FbxDoMachado3P = ArtePersonagens + "/Personagem_PrincipalBloco_Machado3P.fbx";
        const string PastaDoMachado3P = ArtePersonagens + "/Machado3P";
        /// <summary>
        /// De onde o FBX vem (a pasta da sessão "O Oco", fora do repositório): o menu traz a cópia mais nova. (08/12/2026) A v2:
        /// os golpes que o Pedro posou de novo, com a pegada nova, e os 9 clipes (o Machado_Soltar_Zumbi e o Puxar_Tora de 0,8 s).
        /// </summary>
        const string OrigemDoMachado3P = "D:/teste blender/Machado_3P/export/pedro/Personagem_PrincipalBloco_Machado3P_v2.fbx";
        /// <summary>O Diagonal do peito para cima, andando (o giro do spine passado para o chest, como nas armas brancas).</summary>
        public const string DiagonalAndando = "Machado_Diagonal_Andando";
        /// <summary>(08/12/2026) O machado cravado no zumbi: as mãos soltam o cabo (de corpo inteiro e, andando, do peito para cima).</summary>
        public const string SoltarNoZumbi = "Machado_Soltar_Zumbi", SoltarNoZumbiAndando = "Machado_Soltar_Zumbi_Andando";
        /// <summary>Os golpes de corpo inteiro (tocados juntos nas duas camadas, no mesmo tempo).</summary>
        public static readonly string[] GolpesDoMachado3P = { "Machado_Lateral", "Machado_Diagonal", "Machado_Vertical" };
        /// <summary>
        /// O machado preso (aprovados pelo Pedro em 06/12/2026, INTEGRACAO.md §5): o Preso em laço, do quadro 15 do golpe, e o
        /// Puxar, que termina na pose parada. De corpo inteiro, nas duas camadas.
        /// </summary>
        public static readonly string[] PresosDoMachado3P = { "Machado_Preso", "Machado_Preso_Tora" };
        public static readonly string[] PuxoesDoMachado3P = { "Machado_Puxar", "Machado_Puxar_Tora" };

        [MenuItem("Zombie City Cleaner/Jogador/Montar o machado em 3ª pessoa")]
        public static void MontarOMachado3P()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de montar o machado em 3ª pessoa.");
                return;
            }
            if (!PrepararOMachado3P(true)) return;
            for (int p = 0; p < Personagens.Quantos; p++)
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControladorDoCorpo(p));
                if (ctrl == null) continue;
                PorAArmaNaMascara(AssetDatabase.LoadAssetAtPath<AvatarMask>(MascaraDoTronco(p)));
                PorOMachadoNoControlador(ctrl);
                MontarOverrideDaBranca(p, Itens.Modelo(Item.Machado));
            }
            AssetDatabase.SaveAssets();
            // (o fundo da câmera do prefab sai da névoa da cena aberta, no MontagemDaRede.MontarPrefab: o de antes volta)
            bool temCor = CorDoFundoDoJogador(out var corAntes);
            MontagemDaRede.MontarPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(PrefabDoJogador, ImportAssetOptions.ForceUpdate);
            if (temCor) DevolverCorDoFundo(corAntes);
            MontagemDosSobreviventes.MontarPrefab();
            AssetDatabase.SaveAssets();
            Debug.Log("O machado em 3ª pessoa montado: os clipes com o osso \"arma\", a máscara dos braços, os golpes no controlador, " +
                      "o override do machado e os prefabs do jogador e dos sobreviventes.");
        }

        const string PrefabDoJogador = "Assets/_Game/Prefabs/Jogador.prefab";

        static bool CorDoFundoDoJogador(out Color cor)
        {
            cor = default;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDoJogador);
            var cam = go != null ? go.GetComponentsInChildren<Camera>(true).FirstOrDefault(c => c.name == "Camera") : null;
            if (cam == null) return false;
            cor = cam.backgroundColor;
            return true;
        }

        static void DevolverCorDoFundo(Color cor)
        {
            var raiz = PrefabUtility.LoadPrefabContents(PrefabDoJogador);
            try
            {
                var cam = raiz.GetComponentsInChildren<Camera>(true).FirstOrDefault(c => c.name == "Camera");
                if (cam == null || cam.backgroundColor == cor) return;
                cam.backgroundColor = cor;
                PrefabUtility.SaveAsPrefabAsset(raiz, PrefabDoJogador);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(raiz);
            }
        }

        /// <summary>
        /// A importação e a cópia dos clipes do machado em 3ª pessoa, se o FBX já existe (com 'trazer', copia antes o mais novo
        /// da pasta do O Oco, pela própria Unity). As cópias vão para a pasta Machado3P (a Brancas já tem um Machado_Segurar, o
        /// de antes): os golpes de corpo inteiro como o Blender pôs (o spine girando; tocados nas duas camadas juntos, o chest da
        /// camada dos braços cai em cima do spine da de baixo), o Segurar e o Diagonal andando com o giro do spine no chest (só
        /// a camada dos braços, em cima do andar).
        /// </summary>
        static bool PrepararOMachado3P(bool trazer)
        {
            if (trazer && File.Exists(OrigemDoMachado3P)
                && (!File.Exists(FbxDoMachado3P) || File.GetLastWriteTimeUtc(OrigemDoMachado3P) > File.GetLastWriteTimeUtc(FbxDoMachado3P)))
            {
                File.Copy(OrigemDoMachado3P, FbxDoMachado3P, true);
                AssetDatabase.ImportAsset(FbxDoMachado3P, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            }
            if (!File.Exists(FbxDoMachado3P))
            {
                Debug.LogWarning($"Falta {FbxDoMachado3P} ({OrigemDoMachado3P}): o machado fica com o golpe de antes.");
                return false;
            }
            var imp = Importador(FbxDoMachado3P);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            imp.bakeAxisConversion = false;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            ErroPequeno(imp);
            imp.SaveAndReimport();
            imp.clipAnimations = Clipes(imp, t => t, n => n == "Machado_Segurar" || n.StartsWith("Machado_Preso"));
            imp.SaveAndReimport();
            CopiarClipesDoEsqueleto(FbxDoMachado3P, PastaDoMachado3P, n => n, true, n => n == "Machado_Segurar");
            CopiarClipesDoEsqueleto(FbxDoMachado3P, PastaDoMachado3P,
                n => n == "Machado_Diagonal" ? DiagonalAndando : n == SoltarNoZumbi ? SoltarNoZumbiAndando : null, true, _ => true);
            return true;
        }

        /// <summary>(08/12/2026) A pasta do O Oco tem um FBX do machado mais novo que o do projeto (ou o projeto não tem nenhum).</summary>
        internal static bool MachadoNovoNaPasta =>
            File.Exists(OrigemDoMachado3P)
            && (!File.Exists(FbxDoMachado3P) || File.GetLastWriteTimeUtc(OrigemDoMachado3P) > File.GetLastWriteTimeUtc(FbxDoMachado3P));

        static AnimationClip ClipeDoMachado3P(string nome) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{PastaDoMachado3P}/{nome}.anim");

        /// <summary>Os clipes do machado em 3ª pessoa já estão no projeto (o override do machado usa os novos).</summary>
        static bool TemOMachado3P => ClipeDoMachado3P("Machado_Segurar") != null && ClipeDoMachado3P(DiagonalAndando) != null;

        /// <summary>
        /// O repouso do osso "arma" no hand.R (o do FBX novo; sem ele, o da pegada fixa de antes, menos a meia volta da peça).
        /// Os clipes do machado o animam sempre; o repouso só vale até o Animator rodar.
        /// </summary>
        internal static bool ReposoDoOssoArma(out Vector3 lugar, out Quaternion giro, out Vector3 escala)
        {
            lugar = default;
            giro = Quaternion.identity;
            escala = Vector3.one;
            if (!TemOMachado3P) return false;
            var raiz = AssetDatabase.LoadAssetAtPath<GameObject>(FbxDoMachado3P);
            var osso = raiz != null ? raiz.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "arma" && t.parent != null && t.parent.name == "hand.R") : null;
            if (osso != null)
            {
                lugar = osso.localPosition;
                giro = osso.localRotation;
                escala = osso.localScale;
                if (Mathf.Abs(escala.x - 1f) > 0.01f || Mathf.Abs(escala.y - 1f) > 0.01f || Mathf.Abs(escala.z - 1f) > 0.01f)
                    Debug.LogWarning($"O osso \"arma\" do {FbxDoMachado3P} tem escala {escala}: a peça do machado fica 1:1 no hand.R.");
                escala = Vector3.one;
                return true;
            }
            var (p, q) = MontagemDaRede.PegadaNaMao(Itens.Modelo(Item.Machado));
            lugar = p;
            giro = q * Quaternion.Inverse(GiroDaPecaNoOssoArma);
            return true;
        }

        /// <summary>A peça do machado no osso "arma": meia volta em torno de (0, 1, 1) (o +Z da malha no Y do osso).</summary>
        internal static readonly Quaternion GiroDaPecaNoOssoArma = new Quaternion(0f, 0.70711f, 0.70711f, 0f);

        /// <summary>O osso "arma" na máscara da camada dos braços (o FBX do corpo não o tem: o caminho vai à mão). Pode rodar de novo.</summary>
        static void PorAArmaNaMascara(AvatarMask mascara)
        {
            if (mascara == null) return;
            string mao = null;
            for (int i = 0; i < mascara.transformCount; i++)
            {
                string t = mascara.GetTransformPath(i);
                if (t.EndsWith("/hand.R/arma"))
                {
                    mascara.SetTransformActive(i, true);
                    EditorUtility.SetDirty(mascara);
                    return;
                }
                if (t.EndsWith("/forearm.R/hand.R")) mao = t;
            }
            if (mao == null)
            {
                Debug.LogWarning($"A máscara {AssetDatabase.GetAssetPath(mascara)} não tem o hand.R: o osso \"arma\" ficou de fora.");
                return;
            }
            int k = mascara.transformCount;
            mascara.transformCount = k + 1;
            mascara.SetTransformPath(k, mao + "/arma");
            mascara.SetTransformActive(k, true);
            EditorUtility.SetDirty(mascara);
        }

        /// <summary>
        /// Os golpes do machado no controlador do corpo (pode rodar de novo: tira os de antes pelo nome). Na camada de baixo, os
        /// de corpo inteiro, de volta para a Locomoção no fim; na dos braços, os mesmos (tocados juntos, no mesmo tempo) e o
        /// Diagonal andando, de volta para o Mirar ou o Segurar, como o Atirar. Sem transições de entrada: o código toca pelo
        /// nome (JogadorRede.GolpesDoMachado.cs).
        /// </summary>
        public static void PorOMachadoNoControlador(AnimatorController ctrl)
        {
            var nomes = GolpesDoMachado3P.Append(DiagonalAndando).ToArray();
            if (ctrl == null || ctrl.layers.Length < 2 || nomes.Any(n => ClipeDoMachado3P(n) == null)) return;
            // (o preso e o puxão, se os clipes já vieram)
            var presos = PresosDoMachado3P.Concat(PuxoesDoMachado3P).ToArray();
            bool comPreso = presos.All(n => ClipeDoMachado3P(n) != null);
            // (08/12/2026, a v2) o soltar no zumbi, se o clipe já veio
            bool comSoltar = ClipeDoMachado3P(SoltarNoZumbi) != null && ClipeDoMachado3P(SoltarNoZumbiAndando) != null;
            nomes = nomes.Concat(presos).Append(SoltarNoZumbi).Append(SoltarNoZumbiAndando).ToArray();
            var baixo = ctrl.layers[0].stateMachine;
            var cima = ctrl.layers[1].stateMachine;
            AnimatorState Achar(AnimatorStateMachine sm, string n) => sm.states.Select(s => s.state).FirstOrDefault(s => s.name == n);
            foreach (var n in nomes)
            {
                var velho = Achar(baixo, n);
                if (velho != null) baixo.RemoveState(velho);
                velho = Achar(cima, n);
                if (velho != null) cima.RemoveState(velho);
            }
            var locomocao = Achar(baixo, "Locomoção") ?? baixo.defaultState;
            var segurar = Achar(cima, "Segurar") ?? cima.defaultState;
            var mirar = Achar(cima, "Mirar") ?? segurar;
            AnimatorState Por(AnimatorStateMachine sm, string n, float y)
            {
                var e = sm.AddState(n, new Vector3(900f, y, 0f));
                e.motion = ClipeDoMachado3P(n);
                e.writeDefaultValues = false;
                return e;
            }
            void Sair(AnimatorState de, AnimatorState para, float duracao, AnimatorConditionMode? mirando = null)
            {
                if (para == null) return;
                var t = de.AddTransition(para);
                if (mirando.HasValue) t.AddCondition(mirando.Value, 0f, "Aiming");
                t.hasExitTime = true;
                t.exitTime = 1f;
                t.duration = duracao;
                t.hasFixedDuration = true;
            }
            for (int i = 0; i < GolpesDoMachado3P.Length; i++)
            {
                string n = GolpesDoMachado3P[i];
                Sair(Por(baixo, n, 60f * (i + 1)), locomocao, 0.15f);
                var e = Por(cima, n, 60f * (i + 1));
                Sair(e, mirar, 0.1f, AnimatorConditionMode.If);
                Sair(e, segurar, 0.15f, AnimatorConditionMode.IfNot);
            }
            var andando = Por(cima, DiagonalAndando, 60f * (GolpesDoMachado3P.Length + 1));
            Sair(andando, mirar, 0.1f, AnimatorConditionMode.If);
            Sair(andando, segurar, 0.15f, AnimatorConditionMode.IfNot);
            if (comPreso)
            {
                // o Preso em laço, sem saída (o código troca para o Puxar ou volta); o Puxar volta sozinho no fim
                float y = 60f * (GolpesDoMachado3P.Length + 2);
                foreach (var n in PresosDoMachado3P)
                {
                    Por(baixo, n, y);
                    Por(cima, n, y);
                    y += 60f;
                }
                foreach (var n in PuxoesDoMachado3P)
                {
                    Sair(Por(baixo, n, y), locomocao, 0.15f);
                    var e = Por(cima, n, y);
                    Sair(e, mirar, 0.1f, AnimatorConditionMode.If);
                    Sair(e, segurar, 0.15f, AnimatorConditionMode.IfNot);
                    y += 60f;
                }
            }
            if (comSoltar)
            {
                // (08/12/2026) o Soltar: uma vez, sem entrada (o código toca pelo nome: JogadorRede.GolpesDoMachado.cs), de volta
                // para a Locomoção e para o Segurar (o das mãos vazias, Maos_Guarda, onde o clipe termina); andando, só em cima
                float y = 60f * (GolpesDoMachado3P.Length + 2 + PresosDoMachado3P.Length + PuxoesDoMachado3P.Length);
                Sair(Por(baixo, SoltarNoZumbi, y), locomocao, 0.15f);
                foreach (var n in new[] { SoltarNoZumbi, SoltarNoZumbiAndando })
                {
                    var e = Por(cima, n, y);
                    Sair(e, mirar, 0.1f, AnimatorConditionMode.If);
                    Sair(e, segurar, 0.15f, AnimatorConditionMode.IfNot);
                    y += 60f;
                }
            }
            EditorUtility.SetDirty(ctrl);
        }
    }
}
