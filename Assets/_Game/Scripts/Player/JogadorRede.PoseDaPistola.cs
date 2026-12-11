using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A pose da pistola feita pelo Pedro no Blender (08/12/2026, Trabalho-Claude/mao_fechada/MaoPistola.blend, o Pistola_Mirar
    /// no quadro 1; o quadro 2 é o clipe de antes), por cima dos clipes do corpo, na pistola e na pistola de sucata (a cópia
    /// dela), como a mão do rifle (JogadorRede.PoseDoRifle.cs): o tempo todo com ela na mão (parado, andando, mirando e
    /// atirando); na recarga, não (a mão vai ao carregador).
    ///  - os dedos e o dedão das duas mãos (o indicador e o dedão da direita, todos os da esquerda) e o ombro esquerdo giram o
    ///    tanto que ele girou, a partir do clipe (os dedos são iguais no Segurar, no Mirar e no Atirar da pistola);
    ///  - a mão esquerda abraçando a direita onde ELE a pôs (a pegada, JogadorRede.PegadaEmTerceira.cs, prendia no lugar medido
    ///    na primeira pessoa, 8,6 cm e 25° longe do dele), o cotovelo esquerdo para onde ele apontou (15° para fora; a pegada
    ///    abria 60°) e o pulso esquerdo como ele deixou (a pegada não gira mais a mão para a linha do antebraço).
    /// Os números: os giros do Blender passados para a Unity (x, -y, -z, w), lidos em leitura/pistola/pistola.json e conferidos
    /// no personagem (o descanso da pele vezes o quadro 2 dá o Pistola_Mirar da Unity, 0,4° no máximo); a mão esquerda na direita
    /// e o cotovelo medidos no Pistola_Mirar com os giros dele (o antebraço e o pulso esquerdos, que ele também girou, ficam por
    /// conta da pegada, que põe a mão nesse lugar). A arma e a cabeça ele não mexeu.
    /// </summary>
    public partial class JogadorRede
    {
        static readonly string[] OssosDaPistola =
        {
            "shoulder.L", "forearm.L", "hand.L",
            "index1.L", "index2.L", "middle1.L", "middle2.L", "ring1.L", "ring2.L", "pinky1.L", "thumb.L", "thumb2.L",
            "index2.R", "thumb.R", "thumb2.R",
        };
        static readonly Quaternion[] GiroDaPistola =
        {
            new Quaternion(0.01000f, -0.01334f, 0.09428f, 0.99541f),   // shoulder.L, 11°
            new Quaternion(0.12116f, -0.21177f, -0.01089f, 0.96972f),   // forearm.L, 28°
            new Quaternion(-0.04137f, -0.00277f, 0.00564f, 0.99912f),   // hand.L, 5°
            new Quaternion(-0.03645f, 0.06440f, -0.08094f, 0.99397f),   // index1.L, 13°
            new Quaternion(-0.40729f, -0.03389f, -0.03744f, 0.91190f),   // index2.L, 48°
            new Quaternion(-0.14922f, -0.01749f, 0.00481f, 0.98864f),   // middle1.L, 17°
            new Quaternion(-0.23299f, 0.05804f, -0.02951f, 0.97030f),   // middle2.L, 28°
            new Quaternion(-0.08348f, 0.08829f, 0.01042f, 0.99254f),   // ring1.L, 14°
            new Quaternion(-0.11346f, -0.00357f, -0.03364f, 0.99297f),   // ring2.L, 14°
            new Quaternion(-0.08065f, 0.01902f, 0.03556f, 0.99593f),   // pinky1.L, 10°
            new Quaternion(0.07593f, -0.03424f, -0.02339f, 0.99625f),   // thumb.L, 10°
            new Quaternion(-0.08457f, 0.00129f, 0.01256f, 0.99634f),   // thumb2.L, 10°
            new Quaternion(-0.14635f, -0.04308f, -0.01111f, 0.98823f),   // index2.R, 18°
            new Quaternion(0.20416f, 0.15375f, -0.04240f, 0.96586f),   // thumb.R, 30°
            new Quaternion(-0.03892f, 0.02788f, -0.09644f, 0.99419f),   // thumb2.R, 12°
        };
        // a mão esquerda na direita, na pose dele (no espaço do osso hand.R: o pulso em metros e o giro), e para onde o
        // cotovelo esquerdo aponta (graus: 0 para baixo, 90 para fora, como o JeitoDaPegada)
        static readonly Vector3 AbracoDoPedro = new Vector3(0.015f, 0.059f, -0.054f);
        static readonly Quaternion AbracoGiroDoPedro = new Quaternion(-0.04437f, 0.99502f, -0.07272f, 0.05167f);
        const float CotoveloDaPistolaDoPedro = 15f;

        // entra e sai junto com a pegada (a recarga)
        const float PoseDaPistolaTempo = 0.12f;

        float _poseDaPistola, _poseDaPistolaUsada;
        Animator _corpoDaPistola;
        Transform[] _ossosDaPistola;

        /// <summary>Para os testes: o quanto a pose da pistola do Pedro está valendo agora (0 a 1).</summary>
        public float PoseDaPistolaAgora => _poseDaPistolaUsada;
        /// <summary>Para os testes: desliga a pose da pistola (os clipes e a pegada de antes), para as fotos de antes e depois.</summary>
        public static bool PoseDaPistolaDesligadaNoTeste;

        // no LateUpdate, logo antes da pose do rifle (chamada por ela) e da pegada
        void PoseDaPistola()
        {
            // trocou de arma ou de item: sai de uma vez (como a do rifle); sem o Animator, ninguém repõe os ossos a cada quadro
            var naMao = Inventario != null ? Inventario.NaMao : Item.Nada;
            if (!Itens.EhArma(naMao) || Armas.Real(Itens.Arma(naMao)) != TipoDeArma.Pistola || animadorCorpo == null || !animadorCorpo.enabled)
            {
                _poseDaPistola = 0f; _poseDaPistolaUsada = 0f;
                return;
            }
            bool pistola = !PoseDaPistolaDesligadaNoTeste && QuerArmaNaMao(out var tipo) && Armas.Real(tipo) == TipoDeArma.Pistola;
            _poseDaPistola = Mathf.MoveTowards(_poseDaPistola, pistola ? 1f : 0f, Time.deltaTime / PoseDaPistolaTempo);
            _poseDaPistolaUsada = Mathf.SmoothStep(0f, 1f, _poseDaPistola);
            float p = _poseDaPistolaUsada;
            if (p <= 0.001f || !AcharOssosDaPistola()) return;
            for (int i = 0; i < _ossosDaPistola.Length; i++)
                if (_ossosDaPistola[i] != null)
                    _ossosDaPistola[i].localRotation *= Quaternion.Slerp(Quaternion.identity, GiroDaPistola[i], p);
        }

        // para a pegada: o cotovelo esquerdo e o pulso como o Pedro deixou, na medida em que a pose vale
        JeitoDaPegada ComAPoseDaPistola(JeitoDaPegada jeito)
        {
            float p = _poseDaPistolaUsada;
            if (!jeito.abracar || p <= 0.001f) return jeito;
            jeito.viradoEsquerdo = Mathf.Lerp(jeito.viradoEsquerdo, CotoveloDaPistolaDoPedro, p);
            jeito.pulsoMaximo = Mathf.Lerp(jeito.pulsoMaximo, 180f, p);
            return jeito;
        }

        // para a pegada: onde a mão esquerda abraça a direita (no espaço do hand.R)
        void AbracoAgora(out Vector3 posicao, out Quaternion giro)
        {
            float p = _poseDaPistolaUsada;
            posicao = Vector3.Lerp(AbracoPosicao, AbracoDoPedro, p);
            giro = Quaternion.Slerp(AbracoGiro, AbracoGiroDoPedro, p);
        }

        bool AcharOssosDaPistola()
        {
            if (animadorCorpo == null) return false;
            if (_corpoDaPistola != animadorCorpo || _ossosDaPistola == null)
            {
                _corpoDaPistola = animadorCorpo;
                _ossosDaPistola = new Transform[OssosDaPistola.Length];
                foreach (var t in animadorCorpo.GetComponentsInChildren<Transform>(true))
                {
                    int i = System.Array.IndexOf(OssosDaPistola, t.name);
                    if (i >= 0 && _ossosDaPistola[i] == null) _ossosDaPistola[i] = t;
                }
            }
            return true;
        }
    }
}
