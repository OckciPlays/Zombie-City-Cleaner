using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// (29/11/2026, a etapa 4 do plano do Mixamo) Os estados dos movimentos tocados pelo código (Player/MovimentosDoCorpo.cs)
    /// na camada de baixo do controlador do corpo de cada personagem, sem transição (o código entra e sai deles): o girar no
    /// lugar para os dois lados (os clipes "Girar_D" e "Girar_E", do "Rifle Turn 45" sem o giro do corpo, no ritmo do
    /// "RitmoDoGiro"), o agachar e o levantar (o "Agachar" e o "Levantar_Agachado" do Mixamo, no ritmo apertado) e o subir e
    /// o descer da proteção baixa (os dois pedaços do "Protecao_Atirar"). Os override das armas herdam os estados.
    /// Chamado pela <see cref="MontagemDoMixamoNoJogador.Montar"/>; o menu faz só isto.
    /// </summary>
    public static class MontagemDosMovimentosDoCorpo
    {
        const string RitmoDoGiro = "RitmoDoGiro";

        [MenuItem("Zombie City Cleaner/Jogador/Pôr os movimentos do corpo no controlador")]
        public static void Por()
        {
            var estados = new (string estado, string clipe, float ritmo, bool peloRitmoDoGiro)[]
            {
                (MovimentosDoCorpo.EstadoGirarD, "Girar_D", 1f, true),
                (MovimentosDoCorpo.EstadoGirarE, "Girar_E", 1f, true),
                (MovimentosDoCorpo.EstadoAgachando, "Agachar", MovimentosDoCorpo.RitmoDoAgachar, false),
                (MovimentosDoCorpo.EstadoLevantando, "Levantar_Agachado", MovimentosDoCorpo.RitmoDoLevantar, false),
                (MovimentosDoCorpo.EstadoSubindo, "Protecao_Atirar", MovimentosDoCorpo.RitmoDaProtecao, false),
                (MovimentosDoCorpo.EstadoDescendo, "Protecao_Atirar", MovimentosDoCorpo.RitmoDaProtecao, false),
            };
            int feitos = 0, faltam = 0;
            for (int p = 0; p < Personagens.Modelos.Length; p++)
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(MontagemDasArmas.ControladorDoCorpo(p));
                if (ctrl == null) continue;
                if (!ctrl.parameters.Any(x => x.name == RitmoDoGiro))
                {
                    ctrl.AddParameter(new AnimatorControllerParameter { name = RitmoDoGiro, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
                }
                var sm = ctrl.layers[0].stateMachine;
                foreach (var (nome, clipeNome, ritmo, peloGiro) in estados)
                {
                    var clipe = MontagemDoMixamoNoJogador.Clipe(clipeNome);
                    if (clipe == null) { faltam++; continue; }
                    var e = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == nome) ?? sm.AddState(nome, new Vector3(600f, 60f * (sm.states.Length + 1), 0f));
                    e.motion = clipe;
                    e.speed = ritmo;
                    e.speedParameterActive = peloGiro;
                    if (peloGiro) e.speedParameter = RitmoDoGiro;
                    e.writeDefaultValues = false;
                    feitos++;
                }
                EditorUtility.SetDirty(ctrl);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Mixamo] Os movimentos do corpo: {feitos} estados nos controladores dos personagens{(faltam > 0 ? $" ({faltam} sem o clipe: rode a montagem do Mixamo no jogador)" : "")}.");
        }
    }
}
