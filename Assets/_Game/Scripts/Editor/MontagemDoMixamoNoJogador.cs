using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// As animações do Mixamo no corpo do jogador (26/11/2026, a pedido do Pedro: "A animação de pular a cama e janelas (as
    /// pernas estão bugadas e não fazem sentido)", e a lista dele: strafe, agachado, rifle, a proteção, as mortes). Elas foram
    /// baixadas do Mixamo (FBX sem a malha, 30 quadros/s; Trabalho-Claude/mixamo_26_11) e passadas para o esqueleto do jogador
    /// no Blender (Trabalho-Claude/retarget/retarget.py: cada osso recebe a rotação do osso do Mixamo em relação à pose de
    /// repouso, os dois em pose T; o quadril anda na escala da altura dele, e o andar no chão sai da animação), num FBX só
    /// com o esqueleto e as ações, como o da água: <c>Personagem_PrincipalBloco_Mixamo.fbx</c>.
    /// <para>
    /// Aqui, como no <see cref="MontagemDaAgua"/>: o FBX é Generic, no avatar do personagem; cada clipe é copiado para
    /// <c>Personagens/Mixamo/&lt;clipe&gt;.anim</c> com o caminho dos ossos a partir do personagem ("PrincipalBloco_Rig/...":
    /// no FBX só com o esqueleto, a Unity faz dele a raiz). O pulo da janela e da cama é um pedaço do "Jumping Over An
    /// Obstacle With 2 Hands Planted", do quadro 5 (o pé sai do chão) ao 28 (já no chão de lá): o clipe
    /// <c>Pular_Janela_Mixamo</c>, que entra no estado "Pular_Janela" do controlador do corpo (o
    /// <see cref="Player.PuloDaJanela"/> anda a raiz pelo caminho do quadril dele).
    /// </para>
    /// Menu Zombie City Cleaner > Jogador > Pôr as animações do Mixamo no jogador.
    /// </summary>
    public static class MontagemDoMixamoNoJogador
    {
        public const string Fbx = MontagemDasArmas.ArtePersonagens + "/Personagem_PrincipalBloco_Mixamo.fbx";
        const string FbxDoPersonagem = MontagemDasArmas.ArtePersonagens + "/Personagem_PrincipalBloco.fbx";
        public const string Pasta = MontagemDasArmas.ArtePersonagens + "/Mixamo";
        const string RigDoCorpo = "PrincipalBloco_Rig";
        /// <summary>O pulo da janela e da cama: o take, o primeiro e o último quadro dele (contados do começo do take).</summary>
        const string TakeDoPulo = "Pulo_Obstaculo_2Maos";
        const int PrimeiroDoPulo = 5, UltimoDoPulo = 28;
        public const string ClipeDoPulo = "Pular_Janela_Mixamo";
        /// <summary>
        /// O pulo correndo (28/11/2026, a pedido: "Se shift + w + espaço a animação que vai fazer é aquela outra de corrida"):
        /// o pedaço do "Jumping Over An Obstacle With 1 Hand", do quadro 8 (o último passo antes de sair do chão) ao 35, no
        /// estado "Pular_Correndo" (o "Pulo" = 1; o PuloDaJanela.Correndo tem o caminho e os quadros).
        /// </summary>
        const string TakeDoPuloCorrendo = "Pulo_Obstaculo_1Mao";
        const int PrimeiroDoCorrendo = 8, UltimoDoCorrendo = 35;
        public const string ClipeDoPuloCorrendo = "Pular_Correndo_Mixamo";

        // os que andam em laço (os outros tocam uma vez)
        static bool EmLaco(string nome) =>
            nome.StartsWith("Strafe_Andar") || nome.StartsWith("Strafe_Correr") || nome == "Andar_Tras" || nome.StartsWith("Agachado_")
            || nome == "Rifle_Parado" || nome.StartsWith("Rifle_Strafe") || nome == "Rifle_Andar_Tras" || nome.StartsWith("Rifle_Agachado_")
            || nome.StartsWith("Girar_");   // (29/11/2026: os passos do girar no lugar)

        [MenuItem("Zombie City Cleaner/Jogador/Pôr as animações do Mixamo no jogador")]
        public static void Montar()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de pôr as animações do Mixamo.");
                return;
            }
            if (AssetImporter.GetAtPath(Fbx) == null)
            {
                Debug.LogError($"Falta o {Fbx} (o Trabalho-Claude/retarget/retarget.py faz).");
                return;
            }
            Importar();
            int n = CopiarOsClipes();
            MortesNoResources();   // (29/11/2026, a etapa 3: as mortes do corpo, Player/MorteDoCorpo.cs)
            MontagemDoPuloParado.Compor();   // (28/11/2026) o Subir_Caixa emendado no pulo de duas mãos
            PorOPuloNoControlador();
            // a locomoção com a direção: de lado e de costas (MontagemDasArmas.ArvoreComDirecao)
            MontagemDasArmas.PorOAbaixarNoControlador();
            TrasDasArmasLongas();
            MontagemDosMovimentosDoCorpo.Por();   // (29/11/2026, a etapa 4: girar no lugar, agachar, a proteção baixa)
            Debug.Log($"[Mixamo] {n} animações do Mixamo no jogador ({Pasta}); o pulo da janela é o {ClipeDoPulo}; a locomoção anda de lado e de costas.");
        }

        static void Importar()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(FbxDoPersonagem).OfType<Avatar>().FirstOrDefault();
            imp.animationType = ModelImporterAnimationType.Generic;
            if (avatar != null)
            {
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = avatar;
            }
            else imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.bakeAxisConversion = false;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            MontagemDasArmas.ErroPequeno(imp);
            imp.SaveAndReimport();
            var clipes = imp.importedTakeInfos.Select(t =>
            {
                string nome = t.name.Contains("|") ? t.name.Substring(t.name.LastIndexOf('|') + 1) : t.name;
                return new ModelImporterClipAnimation
                {
                    name = nome, takeName = t.name,
                    firstFrame = Mathf.Round(t.startTime * t.sampleRate), lastFrame = Mathf.Round(t.stopTime * t.sampleRate),
                    loopTime = EmLaco(nome),
                };
            }).ToList();
            // o pedaço do pulo (o take dele, do quadro 5 ao 28)
            var pulo = imp.importedTakeInfos.FirstOrDefault(t => t.name.EndsWith(TakeDoPulo));
            if (!string.IsNullOrEmpty(pulo.name))
            {
                float inicio = Mathf.Round(pulo.startTime * pulo.sampleRate);
                clipes.Add(new ModelImporterClipAnimation
                {
                    name = ClipeDoPulo, takeName = pulo.name,
                    firstFrame = inicio + PrimeiroDoPulo, lastFrame = inicio + UltimoDoPulo, loopTime = false,
                });
            }
            else Debug.LogError($"[Mixamo] O {Fbx} não tem o take {TakeDoPulo}.");
            // (28/11/2026) o pedaço do pulo correndo
            var correndo = imp.importedTakeInfos.FirstOrDefault(t => t.name.EndsWith(TakeDoPuloCorrendo));
            if (!string.IsNullOrEmpty(correndo.name))
            {
                float inicio = Mathf.Round(correndo.startTime * correndo.sampleRate);
                clipes.Add(new ModelImporterClipAnimation
                {
                    name = ClipeDoPuloCorrendo, takeName = correndo.name,
                    firstFrame = inicio + PrimeiroDoCorrendo, lastFrame = inicio + UltimoDoCorrendo, loopTime = false,
                });
            }
            else Debug.LogError($"[Mixamo] O {Fbx} não tem o take {TakeDoPuloCorrendo}.");
            imp.clipAnimations = clipes.ToArray();
            imp.SaveAndReimport();
        }

        // cada clipe do FBX vira Personagens/Mixamo/<clipe>.anim, com o caminho a partir do personagem (veja a classe)
        static int CopiarOsClipes()
        {
            if (!AssetDatabase.IsValidFolder(Pasta)) AssetDatabase.CreateFolder(MontagemDasArmas.ArtePersonagens, "Mixamo");
            int n = 0;
            foreach (var fonte in AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")))
            {
                string caminho = $"{Pasta}/{fonte.name}.anim";
                var copia = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
                bool nova = copia == null;
                if (nova) copia = new AnimationClip { name = fonte.name };
                else copia.ClearCurves();
                copia.frameRate = fonte.frameRate;
                foreach (var b in AnimationUtility.GetCurveBindings(fonte))
                {
                    // (a escala fica de fora: o corpo nunca muda de tamanho, e um FBX exportado sem o FBX_SCALE_ALL punha
                    // 100 no PrincipalBloco_Rig, o corpo 100 vezes maior)
                    if (b.propertyName.StartsWith("m_LocalScale")) continue;
                    var curva = AnimationUtility.GetEditorCurve(fonte, b);
                    // a posição que não muda também (só o quadril anda; a dos outros ossos é a do repouso, a mesma em todas
                    // as animações): o arquivo fica bem menor
                    if (b.propertyName.StartsWith("m_LocalPosition") && Constante(curva)) continue;
                    var novo = b;
                    novo.path = string.IsNullOrEmpty(b.path) ? RigDoCorpo : RigDoCorpo + "/" + b.path;
                    AnimationUtility.SetEditorCurve(copia, novo, curva);
                }
                var ajustes = AnimationUtility.GetAnimationClipSettings(copia);
                ajustes.loopTime = EmLaco(fonte.name);
                AnimationUtility.SetAnimationClipSettings(copia, ajustes);
                if (nova) AssetDatabase.CreateAsset(copia, caminho);
                else EditorUtility.SetDirty(copia);
                n++;
            }
            AssetDatabase.SaveAssets();
            return n;
        }

        /// <summary>
        /// (29/11/2026, a etapa 3 do Mixamo) As mortes do corpo num asset do Resources ("MortesDoCorpo"), que o
        /// <see cref="Player.MorteDoCorpo"/> acha no jogo: a de frente, a de costas, a pela direita e a pela esquerda (a da
        /// direita espelhada no Blender: retarget.py, o modo "-espelho").
        /// </summary>
        [MenuItem("Zombie City Cleaner/Jogador/Pôr as mortes do Mixamo no Resources")]
        public static void MortesNoResources()
        {
            const string caminho = "Assets/_Game/Resources/" + Player.MortesDoCorpo.NoResources + ".asset";
            var m = AssetDatabase.LoadAssetAtPath<Player.MortesDoCorpo>(caminho);
            bool nova = m == null;
            if (nova) m = ScriptableObject.CreateInstance<Player.MortesDoCorpo>();
            AnimationClip Clipe(string nome) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Pasta}/{nome}.anim");
            m.frente = Clipe("Morte_Frente");
            m.costas = Clipe("Morte_Costas");
            m.direita = Clipe("Morte_Direita");
            m.esquerda = Clipe("Morte_Esquerda");
            if (nova) AssetDatabase.CreateAsset(m, caminho);
            else EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Mixamo] As mortes do corpo ({caminho}): frente {(m.frente != null)}, costas {(m.costas != null)}, direita {(m.direita != null)}, esquerda {(m.esquerda != null)}.");
        }

        static bool Constante(AnimationCurve curva)
        {
            if (curva == null || curva.length == 0) return true;
            float v = curva.keys[0].value;
            foreach (var k in curva.keys)
                if (Mathf.Abs(k.value - v) > 1e-5f) return false;
            return true;
        }

        /// <summary>As armas que trocam o andar de costas comum pelo de costas com o rifle (26/11/2026, a pedido do Pedro: "Não
        /// é andar de costas para todas as ocasiões, é apenas com as armas na mão (rifle, espingarda e sniper)"; as de sucata
        /// usam o controlador da real).</summary>
        static readonly Combat.TipoDeArma[] ArmasLongas = { Combat.TipoDeArma.Rifle, Combat.TipoDeArma.Espingarda, Combat.TipoDeArma.Sniper };

        /// <summary>No override do corpo de cada arma longa: o andar de costas comum vira o de costas com o rifle (o ritmo da
        /// árvore é o mesmo: o de 1,8×).</summary>
        public static void TrasDasArmasLongas()
        {
            var comum = Clipe("Andar_Tras");
            var rifle = Clipe("Rifle_Andar_Tras");
            // (29/11/2026, a etapa 4) parado com a arma longa: as pernas e o quadril do "Rifle Aiming Idle" (os pés abertos)
            // no lugar do "Parado" do corpo (do peito para cima manda a camada dos braços, com a arma)
            var paradoComRifle = Clipe("Rifle_Parado");
            if (comum == null || rifle == null) return;
            for (int p = 0; p < Player.Personagens.Modelos.Length; p++)
                foreach (var arma in ArmasLongas)
                {
                    var ov = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(MontagemDasArmas.ControladorTPDoPersonagem(p, (int)arma));
                    if (ov == null) continue;
                    var trocas = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>(ov.overridesCount);
                    ov.GetOverrides(trocas);
                    for (int k = 0; k < trocas.Count; k++)
                    {
                        var chave = trocas[k].Key;
                        if (chave == null) continue;
                        if (chave == comum) trocas[k] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(chave, rifle);
                        else if (chave.name == "Parado" && paradoComRifle != null)
                            trocas[k] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(chave, paradoComRifle);
                    }
                    ov.ApplyOverrides(trocas);
                    EditorUtility.SetDirty(ov);
                }
            AssetDatabase.SaveAssets();
        }

        /// <summary>O clipe copiado (Personagens/Mixamo/&lt;nome&gt;.anim), ou null.</summary>
        public static AnimationClip Clipe(string nome) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Pasta}/{nome}.anim");

        // o estado "Pular_Janela" do controlador do corpo passa a tocar o pulo do Mixamo
        static void PorOPuloNoControlador()
        {
            var clipe = Clipe(ClipeDoPulo);
            if (clipe == null)
            {
                Debug.LogError($"[Mixamo] Falta o {Pasta}/{ClipeDoPulo}.anim.");
                return;
            }
            for (int p = 0; p < Player.Personagens.Modelos.Length; p++)
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(MontagemDasArmas.ControladorDoCorpo(p));
                if (ctrl == null) continue;
                var janela = ctrl.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Pular_Janela");
                if (janela == null)
                {
                    Debug.LogWarning($"[Mixamo] O {MontagemDasArmas.ControladorDoCorpo(p)} não tem o estado Pular_Janela.");
                    continue;
                }
                janela.motion = clipe;
                EditorUtility.SetDirty(janela);
                PorOPuloCorrendo(ctrl, janela);
                if (Clipe(MontagemDoPuloParado.ClipeDoPuloParado) != null) PorOPuloParado(ctrl, janela);
                EditorUtility.SetDirty(ctrl);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// O estado "Pular_Correndo" no controlador do corpo (28/11/2026): o mesmo gatilho "Janela" do pulo de duas mãos, com
        /// o inteiro "Pulo" escolhendo qual (0 o de duas mãos, 1 o correndo), e a volta para a locomoção no fim do clipe.
        /// </summary>
        public static void PorOPuloCorrendo(AnimatorController ctrl, AnimatorState janela) =>
            PorOutroPulo(ctrl, janela, "Pular_Correndo", ClipeDoPuloCorrendo, 1, 70f);

        /// <summary>
        /// O estado "Pular_Parado" (28/11/2026, o "Pulo" = 2): o Subir_Caixa emendado no pulo de duas mãos
        /// (<see cref="MontagemDoPuloParado"/>).
        /// </summary>
        public static void PorOPuloParado(AnimatorController ctrl, AnimatorState janela) =>
            PorOutroPulo(ctrl, janela, "Pular_Parado", MontagemDoPuloParado.ClipeDoPuloParado, 2, 140f);

        // um estado de pulo a mais, pelo mesmo gatilho "Janela" e o "Pulo" = valor, com a volta para a locomoção no fim
        static void PorOutroPulo(AnimatorController ctrl, AnimatorState janela, string estado, string nomeDoClipe, int valor, float abaixo)
        {
            var clipe = Clipe(nomeDoClipe);
            if (clipe == null)
            {
                Debug.LogError($"[Mixamo] Falta o {Pasta}/{nomeDoClipe}.anim.");
                return;
            }
            if (!ctrl.parameters.Any(x => x.name == "Pulo")) ctrl.AddParameter("Pulo", AnimatorControllerParameterType.Int);
            var sm = ctrl.layers[0].stateMachine;
            // o de duas mãos só com o "Pulo" = 0
            foreach (var t in sm.anyStateTransitions)
                if (t.destinationState == janela && !t.conditions.Any(c => c.parameter == "Pulo"))
                {
                    t.AddCondition(AnimatorConditionMode.Equals, 0f, "Pulo");
                    EditorUtility.SetDirty(t);
                }
            var novo = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == estado);
            if (novo == null)
            {
                var lugar = sm.states.First(s => s.state == janela).position + new Vector3(0f, abaixo, 0f);
                novo = sm.AddState(estado, lugar);
                novo.writeDefaultValues = false;
                var vai = sm.AddAnyStateTransition(novo);
                vai.AddCondition(AnimatorConditionMode.If, 0f, "Janela");
                vai.AddCondition(AnimatorConditionMode.Equals, valor, "Pulo");
                vai.canTransitionToSelf = false; vai.hasExitTime = false; vai.duration = 0.1f; vai.hasFixedDuration = true;
                var destino = janela.transitions.FirstOrDefault()?.destinationState;
                if (destino != null)
                {
                    var sai = novo.AddTransition(destino);
                    sai.hasExitTime = true; sai.exitTime = 1f; sai.duration = 0.15f; sai.hasFixedDuration = true;
                }
            }
            novo.motion = clipe;
            EditorUtility.SetDirty(novo);
        }

        [MenuItem("Zombie City Cleaner/Jogador/Pôr o pulo correndo no jogador")]
        public static void MontarOPuloCorrendo()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes.");
                return;
            }
            Importar();
            CopiarOsClipes();
            PorOPuloNoControlador();
            Debug.Log($"[Mixamo] O pulo correndo ({ClipeDoPuloCorrendo}) no estado Pular_Correndo dos controladores do corpo.");
        }

        [MenuItem("Zombie City Cleaner/Jogador/Pôr o pulo parado no jogador")]
        public static void MontarOPuloParado()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes.");
                return;
            }
            MontagemDoPuloParado.Compor();
            PorOPuloNoControlador();
            Debug.Log($"[Mixamo] O pulo parado ({MontagemDoPuloParado.ClipeDoPuloParado}) no estado Pular_Parado dos controladores do corpo.");
        }
    }
}
