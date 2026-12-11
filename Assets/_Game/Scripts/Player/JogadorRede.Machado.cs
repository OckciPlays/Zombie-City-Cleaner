using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O machado preso na madeira (05/12/2026, a pedido: "O machado ficar preso em alguns hits na árvore"; Docs/30, a etapa 4).
    /// O dono decide (<see cref="ArmaJogador"/>, ArmaJogador.Preso.cs); aqui, o que todos veem: o golpe parado no instante do
    /// acerto (o estado "Atirar" da camada dos braços, tocado no mesmo tempo a cada quadro, como a vara carregando:
    /// <see cref="VaraNoCorpo"/>), o peito parado onde estava, e o puxão (o rangido da madeira e as lascas).
    /// </summary>
    public partial class JogadorRede
    {
        /// <summary>O machado preso na madeira, ainda na mão (do dono).</summary>
        public readonly NetworkVariable<bool> MachadoPreso = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        static readonly int AtirarDoCorpoId = Animator.StringToHash("Atirar");
        const int CamadaDosBracosDoCorpo = 1;
        bool _segurandoOMachado;
        float _pitchDoMachado;

        /// <summary>
        /// O instante do acerto no golpe do machado, normalizado (o clipe do golpe dura o intervalo do golpe: o acerto do
        /// Machado_Golpe é 7/24 s de 0,9 s; o dos clipes novos, 0,37 s de 1 s, o quadro 11 da v2 de 08/12/2026).
        /// </summary>
        public static float AcertoDoMachado
        {
            get
            {
                // (06/12/2026) os clipes novos: o acerto no quadro 11 de 30 (FioDoMachado; o 12 até a v2), seja qual for o intervalo
                return Mathf.Clamp01(FioDoMachado.Acerto / FioDoMachado.DuracaoDoGolpe);
            }
        }

        // no LateUpdate, antes do olhar (todas as máquinas): o golpe parado no acerto; devolve o pitch que o peito usa (o de
        // quando prendeu: o peito para de seguir o olhar, e a cabeça continua)
        float SegurarOMachado(float pitch)
        {
            bool preso = SegurandoOCaboDoMachado && animadorCorpo != null && Inventario != null && Inventario.NaMao == Item.Machado;
            if (preso && !_segurandoOMachado) _pitchDoMachado = pitch;
            if (!preso && _segurandoOMachado)
            {
                _golpeEm = Time.time - GolpeSegura;   // (o peito volta devagar, como no fim do golpe)
                SairDoPresoDoMachado();   // (06/12/2026: sem o puxão, o corpo sai do Preso)
            }
            _segurandoOMachado = preso;
            if (!preso) return pitch;
            // (06/12/2026) com os golpes novos, o do golpe que prendeu (o Lateral na árvore, o Vertical na tora), nas duas camadas
            if (!SegurarOGolpeDoMachado() && animadorCorpo.isActiveAndEnabled && animadorCorpo.layerCount > CamadaDosBracosDoCorpo)
                animadorCorpo.Play(AtirarDoCorpoId, CamadaDosBracosDoCorpo, AcertoDoMachado);
            // o peito continua virado para onde o golpe foi (o PeitoParaOGolpe segura no meio)
            _golpeEm = Time.time - (GolpeChega + GolpeSegura) * 0.5f;
            return _pitchDoMachado;
        }

        /// <summary>
        /// A malha e os materiais da peça do item na mão do corpo de algum jogador (todos têm as mesmas): o machado cravado na
        /// madeira e no zumbi (05/12/2026) usa a mesma peça, na mesma pose da mão.
        /// </summary>
        public static bool MalhaDaPecaNaMao(Item item, out Mesh malha, out Material[] materiais)
        {
            malha = null;
            materiais = null;
            int k = Itens.MaoDe(item);
            foreach (var j in Todos)
            {
                if (j == null || j.naMaoCorpo == null || k < 0 || k >= j.naMaoCorpo.Length || j.naMaoCorpo[k] == null) continue;
                var mf = j.naMaoCorpo[k].GetComponentInChildren<MeshFilter>(true);
                var r = mf != null ? mf.GetComponent<MeshRenderer>() : null;
                if (mf == null || mf.sharedMesh == null || r == null) continue;
                malha = mf.sharedMesh;
                materiais = r.sharedMaterials;
                return true;
            }
            return false;
        }

        /// <summary>Chamado pelo dono ao puxar o machado preso: todos ouvem a madeira e veem as lascas no ponto.</summary>
        public void AnunciarPuxao(Vector3 ponto) => PuxaoRpc(ponto);

        [Rpc(SendTo.Everyone)]
        void PuxaoRpc(Vector3 ponto)
        {
            TocarOPuxaoDoMachado();   // (06/12/2026: o Machado_Puxar, JogadorRede.GolpesDoMachado.cs)
            Efeitos.Som(SomDaMadeira.Estalos, ponto, 0.45f, true, 30f);
            Efeitos.Som(SomDaMadeira.Golpes, ponto, 0.35f, true, 25f);
            Efeitos.Lascas(ponto, Vector3.up);
        }
    }
}
