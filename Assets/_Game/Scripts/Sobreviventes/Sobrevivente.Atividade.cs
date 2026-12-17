using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A pose parada de quem mora num acampamento da mata ou no refúgio (10/12/2026, a Parte B do Docs/32: a etapa 5; o M8
    /// usa a mesma para os recrutados): sentado, triste, agachado, consertando, comendo, dormindo, cozinhando, conversando. O
    /// anfitrião escolhe (o <c>_querAtividade</c>, zerado no começo de cada Pensar e aplicado no fim) e manda pela rede; cada
    /// máquina troca o slot "Sentado_Passageiro" do controlador da arma pelo clipe dos moradores (como o ControladorAjoelhado
    /// do carro quebrado), com o Lugar = 2 e sem a camada dos braços. Nada: a animação de sempre.
    /// </summary>
    public partial class Sobrevivente
    {
        readonly NetworkVariable<byte> _atividade = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>No anfitrião: a pose que o Pensar escolheu neste quadro (zerada no começo, aplicada no fim).</summary>
        internal AtividadeDoNpc _querAtividade;
        public AtividadeDoNpc Atividade => IsSpawned ? (AtividadeDoNpc)_atividade.Value : AtividadeDoNpc.Nada;

        RuntimeAnimatorController _controladorDaArma;   // o do Vestir (sem a troca da atividade)
        static readonly Dictionary<(RuntimeAnimatorController, AtividadeDoNpc), RuntimeAnimatorController> _comAtividade =
            new Dictionary<(RuntimeAnimatorController, AtividadeDoNpc), RuntimeAnimatorController>();
        static AnimationClip[] _clipesDosMoradores;
        static bool _procurouOsClipes;
        static readonly HashSet<AtividadeDoNpc> _avisouSemClipe = new HashSet<AtividadeDoNpc>();
        bool _paradoPosto;
        AtividadeDoNpc _atividadePosta;
        RuntimeAnimatorController _controladorPosto;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAsAtividades()
        {
            _comAtividade.Clear();
            _clipesDosMoradores = null;
            _procurouOsClipes = false;
            _avisouSemClipe.Clear();
        }

        /// <summary>No anfitrião, do fim do Pensar: a pose escolhida vai para a rede (só quando muda).</summary>
        void AplicarAAtividade()
        {
            if (!IsServer || !IsSpawned) return;
            if (_atividade.Value != (byte)_querAtividade) _atividade.Value = (byte)_querAtividade;
        }

        // em todas as máquinas: sentado, deitado ou cozinhando, a arma sai da mão (o vigia em pé continua com ela)
        void AoMudarAtividade(byte antes, byte depois) => MostrarArma();

        /// <summary>
        /// Todas as máquinas, do Update, DEPOIS do PoseNoBanco: o controlador da atividade, o Lugar = 2 e os braços. Só para
        /// quem é da mata ou do refúgio (pela identidade, que vale em todas as máquinas): os outros NPCs nunca passam daqui, e o
        /// PoseNoBanco do rebelde sentado continua sendo o único a escrever o "Lugar" dele. Escreve só quando muda (o PoseNoBanco
        /// volta o Lugar a 0 no quadro seguinte a cada troca de controlador: por isso o Lugar lido também conta).
        /// </summary>
        void AtividadeNoAnimador()
        {
            if (corpo == null || corpo.animador == null || _controladorDaArma == null || NoBanco || DaEstrada) return;
            var papel = Identidade.Value.papel;
            if (papel != PapelDoSobrevivente.Acampado && papel != PapelDoSobrevivente.Recrutado && !NaCidadela && !MoradorDaCidadeDoCla) return;   // (11/12/2026, a Parte C, lote 2: e a cidadela; 12/12/2026, lote 3: o F11b, e as casas do clã)
            var an = corpo.animador;
            var a = Atividade;
            bool parado = a != AtividadeDoNpc.Nada && !_caido && !_morto.Value;
            bool temLugar = _temLugarNoCorpo == true;
            int lugar = parado ? 2 : 0;
            if (parado == _paradoPosto && a == _atividadePosta && an.runtimeAnimatorController == _controladorPosto
                && (!temLugar || an.GetInteger(LugarNoCorpoId) == lugar)) return;
            _paradoPosto = parado;
            _atividadePosta = a;
            var quer = parado ? ControladorDaAtividade(_controladorDaArma, a) : _controladorDaArma;
            if (quer != null && an.runtimeAnimatorController != quer) an.runtimeAnimatorController = quer;
            _controladorPosto = an.runtimeAnimatorController;
            if (temLugar) an.SetInteger(LugarNoCorpoId, lugar);
            if (an.layerCount > 1) an.SetLayerWeight(1, parado ? 0f : 1f);
        }

        /// <summary>
        /// O controlador da arma com o slot "Sentado_Passageiro" trocado pelo clipe da atividade (guardado por controlador e
        /// atividade). Nada, ou sem o clipe: o da arma (sem o clipe, avisa uma vez por atividade).
        /// </summary>
        RuntimeAnimatorController ControladorDaAtividade(RuntimeAnimatorController daArma, AtividadeDoNpc a)
        {
            if (daArma == null || a == AtividadeDoNpc.Nada) return daArma;
            if (_comAtividade.TryGetValue((daArma, a), out var pronto) && pronto != null) return pronto;
            var clipe = ClipeDa(a, agachado);
            if (clipe == null)
            {
                if (_avisouSemClipe.Add(a))
                    Debug.LogWarning($"[Mata] Sem o clipe da atividade {a} (os moradores ou o \"Agachado\" do prefab): fica de pé.");
                return daArma;
            }
            var original = daArma is AnimatorOverrideController o ? o.runtimeAnimatorController : daArma;
            var novo = new AnimatorOverrideController(original) { name = daArma.name + " (" + a + ")" };
            var trocas = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            if (daArma is AnimatorOverrideController o2) o2.GetOverrides(trocas);
            else novo.GetOverrides(trocas);
            bool achou = false;
            for (int i = 0; i < trocas.Count; i++)
                if (trocas[i].Key != null && trocas[i].Key.name == "Sentado_Passageiro")
                {
                    trocas[i] = new KeyValuePair<AnimationClip, AnimationClip>(trocas[i].Key, clipe);
                    achou = true;
                }
            novo.ApplyOverrides(trocas);
            if (!achou)
            {
                if (_avisouSemClipe.Add(AtividadeDoNpc.Nada))
                    Debug.LogWarning("[Mata] Sem o clipe \"Sentado_Passageiro\" no controlador da arma: as poses da mata ficam de pé.");
                _comAtividade[(daArma, a)] = daArma;
                return daArma;
            }
            _comAtividade[(daArma, a)] = novo;
            return novo;
        }

        /// <summary>O clipe da atividade: o "Agachado" do prefab, ou um dos moradores (procurados uma vez).</summary>
        static AnimationClip ClipeDa(AtividadeDoNpc a, AnimationClip agachadoDoPrefab)
        {
            if (a == AtividadeDoNpc.Agachado) return agachadoDoPrefab;
            if (!_procurouOsClipes)
            {
                _procurouOsClipes = true;
                var r = UI.RecursosDosMoradores.Carregar();
                var c = r != null && r.corpo != null ? r.corpo.GetComponent<Moradores.CorpoDoMorador>() : null;
                _clipesDosMoradores = c != null && c.controlador != null ? c.controlador.animationClips : null;
            }
            string nome = a switch
            {
                AtividadeDoNpc.Sentado => "Sentado_Banco",
                AtividadeDoNpc.SentadoTriste => "Sentado_Triste",
                AtividadeDoNpc.Consertando => "Consertar",
                AtividadeDoNpc.Comendo => "Comer",
                AtividadeDoNpc.Dormindo => "Dormindo",
                AtividadeDoNpc.Cozinhando => "Cozinhar",
                AtividadeDoNpc.Conversando => "Conversa",
                _ => null,
            };
            if (nome == null || _clipesDosMoradores == null) return null;
            foreach (var c in _clipesDosMoradores) if (c != null && c.name == nome) return c;
            return null;
        }
    }
}
