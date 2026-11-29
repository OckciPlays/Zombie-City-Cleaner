using UnityEngine;

namespace ZombieCityCleaner.Combat
{
    /// <summary>
    /// A reação de dor de quem não perde vida (29/11/2026, a pedido: "a gente não deve dar dano nos NPC do nosso bunker, mas
    /// seria interessante ter a animação do soco por exemplo, eles tendo reação de dor"): o tranco do tronco e da cabeça
    /// para longe de quem bateu, em meio segundo (rápido para trás, voltando devagar), por cima da animação de cada quadro.
    /// Serve a qualquer corpo humanoide (o Capitão, o Gus e os moradores do bunker). Em cada máquina, pelo RPC de quem levou.
    /// </summary>
    public class ReacaoDeDor : MonoBehaviour
    {
        const float Dura = 0.55f, Subida = 0.12f;

        Animator _animador;
        Transform _coluna, _peito, _pescoco, _cabeca;
        float _desde = -99f, _forca = 1f;
        Vector3 _empurrao;

        /// <summary>Nesta máquina: o corpo do <paramref name="animador"/> dá o tranco, para longe de <paramref name="deOnde"/>.</summary>
        public static void Tocar(Animator animador, Vector3 deOnde, float forca = 1f)
        {
            if (animador == null || !animador.isHuman) return;
            var r = animador.GetComponent<ReacaoDeDor>();
            if (r == null) r = animador.gameObject.AddComponent<ReacaoDeDor>();
            r.Comecar(animador, deOnde, forca);
        }

        void Comecar(Animator animador, Vector3 deOnde, float forca)
        {
            if (_animador != animador)
            {
                _animador = animador;
                _coluna = animador.GetBoneTransform(HumanBodyBones.Spine);
                _peito = animador.GetBoneTransform(HumanBodyBones.Chest);
                _pescoco = animador.GetBoneTransform(HumanBodyBones.Neck);
                _cabeca = animador.GetBoneTransform(HumanBodyBones.Head);
            }
            var e = transform.position - deOnde;
            e.y = 0f;
            _empurrao = e.sqrMagnitude > 0.01f ? e.normalized : -transform.forward;
            _forca = Mathf.Clamp(forca, 0.3f, 1.6f);
            _desde = Time.time;
        }

        void LateUpdate()
        {
            float t = (Time.time - _desde) / Dura;
            if (t < 0f || t >= 1f || _animador == null) return;
            // sobe rápido (o golpe) e volta devagar
            float k = t < Subida ? Mathf.SmoothStep(0f, 1f, t / Subida) : 1f - Mathf.SmoothStep(0f, 1f, (t - Subida) / (1f - Subida));
            k *= _forca;
            // girando em volta deste eixo, o alto do corpo vai para o lado do empurrão (para longe de quem bateu)
            var eixo = Vector3.Cross(Vector3.up, _empurrao);
            Girar(_coluna, eixo, 9f * k);
            Girar(_peito, eixo, 11f * k);
            Girar(_pescoco, eixo, 7f * k);
            Girar(_cabeca, eixo, 16f * k);
        }

        static void Girar(Transform osso, Vector3 eixo, float graus)
        {
            if (osso != null) osso.rotation = Quaternion.AngleAxis(graus, eixo) * osso.rotation;
        }
    }
}
