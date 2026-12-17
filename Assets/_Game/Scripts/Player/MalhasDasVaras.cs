using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// (16/12/2026) As malhas das 5 varas (<see cref="Varas"/>) num prefab da vara: nos braços com a vara
    /// (Resources/BracosVara: a malha dos braços inteira, com a vara de cada nível) e na vara do corpo (Resources/VaraDoCorpo:
    /// a vara que entorta e a manivela). A Editor/MontagemDaVaraQueEntorta (Montar as 5 varas) preenche; a
    /// <see cref="ArmaJogador"/> e a <see cref="VaraNoCorpo"/> chamam <see cref="Usar"/> com o nível da vara na mão. Todas têm
    /// os mesmos ossos (a mesma corrente da vara que entorta), então só a malha troca. A mística ganha o material que brilha.
    /// </summary>
    public sealed class MalhasDasVaras : MonoBehaviour
    {
        /// <summary>A pele que troca (nos braços, a dos braços; no corpo, a da vara).</summary>
        public SkinnedMeshRenderer pele;
        /// <summary>A malha da pele em cada nível (1 a 5).</summary>
        public Mesh[] malhas = new Mesh[5];
        /// <summary>No corpo: a manivela (um MeshFilter à parte) e a malha dela em cada nível; nos braços, null.</summary>
        public MeshFilter manivela;
        public Mesh[] manivelas = new Mesh[5];
        /// <summary>A submalha da vara na pele (nos braços, a 1; no corpo, a 0) e o material dela: o de sempre e o da mística.</summary>
        public int submalhaDaVara;
        public Material normal, mistica;

        int _nivel = -1;

        public void Usar(int nivel)
        {
            if (nivel < 1 || nivel > 5 || nivel == _nivel) return;
            _nivel = nivel;
            if (pele != null && malhas != null && malhas.Length >= nivel && malhas[nivel - 1] != null)
            {
                pele.sharedMesh = malhas[nivel - 1];
                if (normal != null)
                {
                    var mats = pele.sharedMaterials;
                    if (submalhaDaVara < mats.Length)
                    {
                        mats[submalhaDaVara] = nivel == 5 && mistica != null ? mistica : normal;
                        pele.sharedMaterials = mats;
                    }
                }
            }
            if (manivela != null && manivelas != null && manivelas.Length >= nivel && manivelas[nivel - 1] != null)
            {
                manivela.sharedMesh = manivelas[nivel - 1];
                var r = manivela.GetComponent<MeshRenderer>();
                if (r != null && normal != null) r.sharedMaterial = nivel == 5 && mistica != null ? mistica : normal;
            }
        }
    }
}
