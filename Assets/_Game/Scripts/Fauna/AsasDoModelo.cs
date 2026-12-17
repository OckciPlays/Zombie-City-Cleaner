using UnityEngine;

namespace ZombieCityCleaner.Fauna
{
    /// <summary>
    /// (15/12/2026) A asa fechada das aves novas (o pato, o urubu e a águia do Blender: D:\teste blender\Fauna\scripts\
    /// aves_prontas.py). O modelo vem de asa aberta (o repouso do esqueleto) e com a ação &lt;Nome&gt;_AsaFechada; o
    /// Editor/MontagemDosAnimais (Montar as aves) lê essa ação e grava aqui o giro local de cada osso da asa. A
    /// AnimacaoDoBicho.Ave vai da fechada (no chão, na água) para a aberta (voando) e bate as asas a partir daí.
    /// </summary>
    public sealed class AsasDoModelo : MonoBehaviour
    {
        public Transform[] ossos;
        public Quaternion[] fechada;
    }
}
