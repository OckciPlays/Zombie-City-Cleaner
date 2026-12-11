using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// As poses da submetralhadora, da sniper e da espingarda feitas pelo Pedro no Blender (08/12/2026, em
    /// Trabalho-Claude/mao_fechada: MaoSubmetralhadora.blend, MaoSniper.blend e MaoEspingarda1.blend, o &lt;Arma&gt;_Mirar no
    /// quadro 1; o original é o Untitled.blend1), por cima dos clipes do corpo, como a da pistola (JogadorRede.PoseDaPistola.cs):
    /// o tempo todo com a arma na mão (parado, andando, mirando e atirando); na recarga, não (a mão vai ao carregador). Desde
    /// 08/12/2026, a pedido, a submetralhadora e o rifle de sucata têm pose própria (o modelo deles é parecido com a arma
    /// antiga, e a pose foi feita com ela; a real, com a arma nova); a de sucata sem pose própria usaria a da real equivalente.
    ///  - os ossos que ele mexeu (o braço, o antebraço e o pulso esquerdos, os dedos e os dedões; na sniper e na submetralhadora
    ///    também o ombro esquerdo) giram o tanto que ele girou, a partir do clipe (os dedos são iguais no Segurar, no Mirar e no Atirar delas;
    ///    o braço muda de um para o outro, e o giro vai por cima de cada um);
    ///  - a espingarda 3,2 cm mais perto na mão direita (o osso weapon.R, como no rifle; o print dele, sem chave no .blend);
    ///    a pose dela, refeita por ele às 17:19, está no QUADRO 0 do MaoEspingarda1_ArmaNova.blend (as outras, no 1);
    ///  - a pegada (JogadorRede.PegadaEmTerceira.cs) continua prendendo a mão esquerda na arma (a arma anda na mão direita e no
    ///    coice), mas no lugar e no giro em que ELE a deixou: sem escorregar para trás no cano nem girar em volta dele, sem a
    ///    correção do pulso, e com o cotovelo esquerdo apontando para onde o braço dele aponta; e a mão direita (com a arma)
    ///    onde o clipe a põe, sem o ajuste do pulso direito (que afastava a arma da mão esquerda dele);
    ///  - (08/12/2026, a noite, medido contra o .blend com as armas novas) e o braço direito também como no .blend: o cotovelo
    ///    direito para onde o braço do clipe aponta (a pegada o punha onde o pulso ficasse mais reto: na submetralhadora, 20 cm
    ///    para dentro e para baixo, colado ao corpo), e mirando a arma não vem mais 2 cm (sniper) ou 4 cm (submetralhadora) para
    ///    perto do peito; e a arma 1 cm para a frente, na ponta do osso weapon.R, onde o Blender a prende.
    /// Os números: os giros do Blender passados para a Unity (x, -y, -z, w) como diferença (o giro dele contra o do clipe, no
    /// espaço de cada osso), lidos em armas_no_jogo/poses_blender.json; conferido: o descanso da pele vezes o quadro 1 do
    /// original dá o &lt;Arma&gt;_Mirar da Unity (0,00° nos 93 ossos). A cabeça ele não mexeu.
    /// </summary>
    public partial class JogadorRede
    {
        sealed class PoseDeArma
        {
            public TipoDeArma tipo;
            public string[] ossos;
            public Quaternion[] giros;
            // a arma na mão direita, no espaço do weapon.R (m)
            public Vector3 arma;
            // e o giro dela na mão: o do osso weapon.R no .blend, (x, -y, -z, w) como os outros. Sem giro, o identity (o padrão de
            // um Quaternion em C# é (0, 0, 0, 0), que não é giro nenhum: por isso o valor aqui)
            public Quaternion giroDaArma = Quaternion.identity;
        }

        static readonly PoseDeArma[] PosesDasArmas =
        {
            new PoseDeArma
            {
                tipo = TipoDeArma.Submetralhadora,
                // refeita por ele às 17:29 com a arma nova (a MP5K, a mão esquerda na empunhadura vertical), no
                // MaoSubmetralhadora_ArmaNova.blend, quadro 1 (leitura/submetralhadora_pose.txt; conferida de novo no .blend)
                ossos = new[] { "shoulder.L", "upper_arm.L", "forearm.L", "hand.L", "index1.L", "index2.L", "middle1.L", "middle2.L", "ring1.L", "ring2.L", "pinky1.L", "pinky2.L", "thumb.L", "thumb2.L", "index1.R", "index2.R", "middle1.R", "ring1.R" },
                giros = new[]
                {
                    new Quaternion(0.00161f, -0.00296f, 0.01875f, 0.99982f),   // shoulder.L, 2°
                    new Quaternion(0.12005f, 0.00531f, -0.00092f, 0.99275f),   // upper_arm.L, 14°
                    new Quaternion(-0.02572f, 0.02752f, -0.29628f, 0.95436f),   // forearm.L, 35°
                    new Quaternion(0.05619f, -0.42179f, 0.71642f, 0.55288f),   // hand.L, 113°
                    new Quaternion(-0.39709f, 0.03692f, 0.07844f, 0.91368f),   // index1.L, 48°
                    new Quaternion(0.16216f, 0.06020f, -0.01911f, 0.98474f),   // index2.L, 20°
                    new Quaternion(-0.44762f, 0.04227f, 0.07849f, 0.88977f),   // middle1.L, 54°
                    new Quaternion(0.17713f, 0.05732f, -0.01459f, 0.98241f),   // middle2.L, 22°
                    new Quaternion(-0.43641f, 0.04192f, 0.07744f, 0.89543f),   // ring1.L, 53°
                    new Quaternion(0.18487f, 0.05061f, -0.01202f, 0.98139f),   // ring2.L, 22°
                    new Quaternion(-0.77494f, 0.12543f, 0.07957f, 0.61434f),   // pinky1.L, 104°
                    new Quaternion(0.50369f, 0.09942f, -0.06163f, 0.85593f),   // pinky2.L, 62°
                    new Quaternion(-0.39069f, -0.08310f, -0.27945f, 0.87313f),   // thumb.L, 58°
                    new Quaternion(0.44994f, 0.05864f, -0.15170f, 0.87812f),   // thumb2.L, 57°
                    new Quaternion(0.00292f, -0.01292f, 0.15846f, 0.98728f),   // index1.R, 18°
                    new Quaternion(-0.17026f, -0.04393f, -0.01323f, 0.98433f),   // index2.R, 20°
                    new Quaternion(0.00221f, -0.02512f, 0.11602f, 0.99293f),   // middle1.R, 14°
                    new Quaternion(0.00127f, -0.02103f, 0.06368f, 0.99775f),   // ring1.R, 8°
                },
            },
            // a submetralhadora de SUCATA (o modelo parecido com a arma antiga): a pose de 13:38, posada com a arma antiga no
            // MaoSubmetralhadora.blend, quadro 1 (leitura/submetralhadora_sucata_pose.txt; conferida de novo no .blend)
            new PoseDeArma
            {
                tipo = TipoDeArma.SubmetralhadoraSucata,
                ossos = new[] { "upper_arm.L", "forearm.L", "hand.L", "index1.L", "index2.L", "middle1.L", "middle2.L", "ring1.L", "ring2.L", "pinky1.L", "pinky2.L", "index2.R", "thumb.L" },
                giros = new[]
                {
                    new Quaternion(0.08590f, -0.02365f, -0.00040f, 0.99602f),   // upper_arm.L, 10°
                    new Quaternion(-0.11506f, -0.07028f, -0.20426f, 0.96959f),   // forearm.L, 28°
                    new Quaternion(-0.41215f, 0.07002f, 0.24235f, 0.87550f),   // hand.L, 58°
                    new Quaternion(-0.15584f, 0.02910f, 0.05326f, 0.98592f),   // index1.L, 19°
                    new Quaternion(0.16215f, 0.06020f, -0.01911f, 0.98474f),   // index2.L, 20°
                    new Quaternion(-0.23450f, 0.03949f, 0.06762f, 0.96896f),   // middle1.L, 29°
                    new Quaternion(0.17713f, 0.05732f, -0.01459f, 0.98241f),   // middle2.L, 22°
                    new Quaternion(-0.31385f, 0.04330f, 0.07697f, 0.94536f),   // ring1.L, 38°
                    new Quaternion(0.18487f, 0.05061f, -0.01202f, 0.98139f),   // ring2.L, 22°
                    new Quaternion(-0.68820f, 0.12896f, 0.09441f, 0.70770f),   // pinky1.L, 90°
                    new Quaternion(0.50369f, 0.09943f, -0.06163f, 0.85593f),   // pinky2.L, 62°
                    new Quaternion(-0.17025f, -0.04394f, -0.01323f, 0.98433f),   // index2.R, 20°
                    new Quaternion(-0.28597f, -0.14413f, -0.21749f, 0.92204f),   // thumb.L, 46°
                },
            },
            // a sniper real, refeita por ele com a arma nova (08/12 18:14, MaoSniper_ArmaNova_Presa.blend, quadro 1;
            // leitura/sniper_pose.txt; conferida de novo no .blend): os dois braços, os dedos das duas mãos e a arma, que ele
            // soltou para ajustar a mão do gatilho e foi presa de volta ao weapon.R (girada 24,7° e deslocada 4 cm na mão)
            new PoseDeArma
            {
                tipo = TipoDeArma.Sniper,
                ossos = new[] { "shoulder.L", "upper_arm.L", "forearm.L", "hand.L", "index1.L", "middle1.L", "middle2.L", "ring1.L", "pinky1.L", "thumb.L", "thumb2.L",
                                "shoulder.R", "upper_arm.R", "forearm.R", "hand.R", "index1.R", "index2.R", "middle1.R", "middle2.R", "ring1.R", "ring2.R", "pinky1.R", "pinky2.R", "thumb.R", "thumb2.R" },
                giros = new[]
                {
                    new Quaternion(-0.00287f, 0.00721f, -0.03883f, 0.99922f),   // shoulder.L, 5°
                    new Quaternion(0.01303f, -0.02944f, -0.01265f, 0.99940f),   // upper_arm.L, 4°
                    new Quaternion(-0.15345f, -0.02380f, -0.17521f, 0.97221f),   // forearm.L, 27°
                    new Quaternion(-0.50878f, 0.21274f, 0.42880f, 0.71555f),   // hand.L, 89°
                    new Quaternion(-0.04637f, 0.02721f, 0.03293f, 0.99801f),   // index1.L, 7°
                    new Quaternion(-0.11477f, 0.06442f, 0.06998f, 0.98883f),   // middle1.L, 17°
                    new Quaternion(-0.07987f, -0.00606f, 0.01597f, 0.99666f),   // middle2.L, 9°
                    new Quaternion(-0.27557f, 0.09105f, 0.08444f, 0.95323f),   // ring1.L, 35°
                    new Quaternion(-0.42777f, 0.08966f, 0.02488f, 0.89909f),   // pinky1.L, 52°
                    new Quaternion(0.03716f, 0.08554f, -0.64329f, 0.75992f),   // thumb.L, 81°
                    new Quaternion(-0.18405f, -0.05561f, 0.07134f, 0.97875f),   // thumb2.L, 24°
                    new Quaternion(-0.00654f, -0.01318f, 0.07900f, 0.99677f),   // shoulder.R, 9°
                    new Quaternion(0.05048f, -0.07664f, -0.00883f, 0.99574f),   // upper_arm.R, 11°
                    new Quaternion(-0.15666f, -0.05906f, -0.11540f, 0.97911f),   // forearm.R, 24°
                    new Quaternion(-0.01155f, 0.02792f, 0.26408f, 0.96403f),   // hand.R, 31°
                    new Quaternion(-0.16326f, -0.21975f, -0.04990f, 0.96050f),   // index1.R, 32°
                    new Quaternion(-0.43863f, -0.06510f, 0.12720f, 0.88724f),   // index2.R, 55°
                    new Quaternion(-0.51516f, -0.10568f, 0.12335f, 0.84156f),   // middle1.R, 65°
                    new Quaternion(-0.00396f, 0.00067f, 0.21824f, 0.97589f),   // middle2.R, 25°
                    new Quaternion(-0.28029f, 0.27764f, -0.07841f, 0.91554f),   // ring1.R, 47°
                    new Quaternion(-0.41128f, -0.17421f, -0.12880f, 0.88539f),   // ring2.R, 55°
                    new Quaternion(-0.29467f, 0.34625f, -0.18879f, 0.87043f),   // pinky1.R, 59°
                    new Quaternion(-0.41904f, -0.29795f, -0.18116f, 0.83834f),   // pinky2.R, 66°
                    new Quaternion(0.27568f, 0.14382f, 0.11610f, 0.94331f),   // thumb.R, 39°
                    new Quaternion(0.05563f, -0.02130f, -0.24100f, 0.96869f),   // thumb2.R, 29°
                },
                // o weapon.R dele: location Blender (0,03481; -0,02062; -0,00372) -> (-x, y, z); giro (w,x,y,z) (0,97691; 0,09613;
                // 0,06054; 0,18094) -> (x, -y, -z, w), 24,7°
                arma = new Vector3(-0.03481f, -0.02062f, -0.00372f),
                giroDaArma = new Quaternion(0.09613f, -0.06054f, -0.18094f, 0.97691f),
            },
            // o rifle de SUCATA (o modelo parecido com a sniper antiga): a pose de 13:29, posada com a sniper antiga no
            // MaoSniper.blend, quadro 1 (leitura/sniper_sucata_pose.txt; conferida de novo no .blend). Era a da sniper até
            // 08/12 18:14, quando a sniper ganhou a dela com a arma nova
            new PoseDeArma
            {
                tipo = TipoDeArma.RifleSucata,
                ossos = new[] { "shoulder.L", "upper_arm.L", "forearm.L", "hand.L", "middle2.L", "ring1.L", "pinky1.L", "thumb.L", "thumb2.L", "thumb.R" },
                giros = new[]
                {
                    new Quaternion(-0.00286f, 0.00721f, -0.03883f, 0.99922f),   // shoulder.L, 5°
                    new Quaternion(0.01303f, -0.02944f, -0.01265f, 0.99940f),   // upper_arm.L, 4°
                    new Quaternion(-0.09337f, -0.05437f, -0.14775f, 0.98311f),   // forearm.L, 21°
                    new Quaternion(-0.39533f, 0.09142f, 0.16411f, 0.89913f),   // hand.L, 52°
                    new Quaternion(-0.07988f, -0.00606f, 0.01598f, 0.99666f),   // middle2.L, 9°
                    new Quaternion(-0.13191f, 0.02159f, 0.00406f, 0.99102f),   // ring1.L, 15°
                    new Quaternion(-0.29198f, 0.04808f, -0.04814f, 0.95400f),   // pinky1.L, 35°
                    new Quaternion(-0.41379f, 0.09354f, -0.17572f, 0.88834f),   // thumb.L, 55°
                    new Quaternion(0.03856f, -0.12371f, 0.01392f, 0.99147f),   // thumb2.L, 15°
                    new Quaternion(0.20600f, 0.13287f, 0.09118f, 0.96519f),   // thumb.R, 30°
                },
            },
            new PoseDeArma
            {
                tipo = TipoDeArma.Espingarda,
                ossos = new[] { "upper_arm.L", "forearm.L", "hand.L", "index1.L", "index2.L", "middle1.L", "middle2.L", "ring1.L", "ring2.L", "pinky1.L", "pinky2.L", "index1.R", "index2.R", "thumb.L", "thumb2.L", "thumb.R" },
                giros = new[]
                {
                    new Quaternion(0.05605f, 0.04015f, 0.00333f, 0.99761f),   // upper_arm.L, 8°
                    new Quaternion(-0.06708f, -0.06844f, -0.19599f, 0.97591f),   // forearm.L, 25° (pose nova, quadro 0)
                    new Quaternion(-0.36982f, 0.07812f, 0.33739f, 0.86215f),   // hand.L, 61°
                    new Quaternion(0.13255f, 0.09891f, 0.05660f, 0.98460f),   // index1.L, 20° (nova)
                    new Quaternion(-0.11982f, -0.04325f, 0.10141f, 0.98665f),   // index2.L, 19° (nova)
                    new Quaternion(0.02485f, 0.02560f, 0.09883f, 0.99446f),   // middle1.L, 12° (nova)
                    new Quaternion(-0.07620f, -0.03299f, 0.08993f, 0.99248f),   // middle2.L, 14° (nova)
                    new Quaternion(-0.05769f, 0.05293f, 0.11980f, 0.98971f),   // ring1.L, 17° (nova)
                    new Quaternion(-0.20621f, 0.01313f, 0.10881f, 0.97235f),   // ring2.L, 27°
                    new Quaternion(-0.27174f, 0.05511f, 0.11943f, 0.95334f),   // pinky1.L, 35° (nova)
                    new Quaternion(-0.02759f, -0.00169f, 0.01912f, 0.99943f),   // pinky2.L, 4°
                    new Quaternion(0.00411f, -0.01173f, 0.12577f, 0.99198f),   // index1.R, 15°
                    new Quaternion(-0.48985f, 0.07714f, -0.06672f, 0.86582f),   // index2.R, 60°
                    new Quaternion(0.21304f, 0.05976f, -0.47962f, 0.84912f),   // thumb.L, 64° (nova)
                    new Quaternion(-0.07867f, -0.43385f, -0.19859f, 0.87530f),   // thumb2.L, 58° (nova)
                    new Quaternion(-0.17716f, 0.01749f, -0.01702f, 0.98388f),   // thumb.R, 21°
                },
                // 3,2 cm: do 2º print dele (08/12 17:09; o P_Espingarda_corpo movido sem chave), levado para o weapon.R
                // (leitura/espingarda_pose.txt); antes, 2,8 cm
                arma = new Vector3(-0.0139f, -0.0289f, 0.0000f),
            },
        };

        // a arma como no .blend (08/12/2026, medido): lá, a arma presa ao osso weapon.R fica na PONTA dele (o osso tem 1 cm, para o
        // cano); no jogo, na base. Sem isto, a arma ficava 1 cm para trás na mão (a mão 1 cm mais para a frente no cano)
        static readonly Vector3 PontaDoOssoDaArma = new Vector3(0f, 0.01f, 0f);
        // entra e sai junto com a pegada (a recarga), como a da pistola
        const float PoseDasArmasTempo = 0.12f;
        // com a pose, o lugar pedido do cotovelo esquerdo (o do braço dele) pesa mais que o pulso reto (por grau fora do lugar)
        const float PesoDoCotoveloDoPedro = 4f;

        float _poseDaArma, _poseDaArmaUsada;
        int _poseDaArmaQual = -1;
        Animator _corpoDasArmas;
        Transform[][] _ossosDasArmas;
        Transform _armaDasArmas, _ombroDasArmas, _cotoveloDasArmas, _pulsoDasArmas;
        Transform _ombroDDasArmas, _cotoveloDDasArmas, _pulsoDDasArmas;
        // para onde o cotovelo esquerdo do braço dele aponta neste quadro (graus: 0 para baixo, 90 para fora, como o JeitoDaPegada)
        float _cotoveloDoPedro;
        bool _temCotoveloDoPedro;
        // e o direito (o do clipe: ele não mexeu no braço direito), para a pegada não o levar para outro lugar
        float _cotoveloDireitoDoPedro;
        bool _temCotoveloDireitoDoPedro;

        /// <summary>Para os testes: o quanto a pose da arma do Pedro (submetralhadora, sniper ou espingarda) está valendo agora (0 a 1).</summary>
        public float PoseDaArmaAgora => _poseDaArmaUsada;
        /// <summary>Para os testes: desliga as poses da submetralhadora, da sniper e da espingarda (os clipes e a pegada de antes).</summary>
        public static bool PoseDasArmasDesligadaNoTeste;
        /// <summary>Para os testes: a mão esquerda como o braço dele a pôs neste quadro (antes da pegada), no espaço da boca da arma.</summary>
        public Vector3 MaoDoPedroNaBoca { get; private set; }
        /// <summary>Para os testes: o giro dessa mão no espaço da boca da arma.</summary>
        public Quaternion GiroDoPedroNaBoca { get; private set; }
        /// <summary>Para os testes: para que lado o cotovelo esquerdo dele aponta (fora da linha ombro-pulso), no espaço do shoulder.L.</summary>
        public Vector3 CotoveloDoPedroNoOmbro { get; private set; }
        /// <summary>Para os testes: o cotovelo esquerdo dele em graus (0 para baixo, 90 para fora).</summary>
        public float CotoveloDoPedroAgora => _cotoveloDoPedro;
        /// <summary>Para os testes: o cotovelo direito do braço dele (o do clipe) em graus (0 para baixo, 90 para fora).</summary>
        public float CotoveloDireitoDoPedroAgora => _cotoveloDireitoDoPedro;

        // a pose da própria arma; a de sucata sem pose própria usa a da real equivalente (08/12/2026: a submetralhadora e o rifle
        // de sucata ganharam a deles, a pedido: o modelo de sucata é parecido com a arma antiga, a real é a nova)
        // (08/12/2026, o Pedro: "depois de recarregar e correr, a animação resetava") A pose saía na recarga e na corrida e só
        // voltava com o corpo já no Segurar, em 0,12 s: no fim da recarga (~0,6 s) e na saída da corrida (0,2 s) a mão esquerda
        // ficava na pegada do clipe, a antiga (a 3–4 cm da pose de sucata), e pulava para a dele (medido em
        // Trabalho-Claude/mao_fechada/armas_novas/jogo7). Agora ela volta junto com a mão:
        //  - na recarga das submetralhadoras, a mão volta à arma lá pelos 83% do clipe (a nova, do AK, na real: 2,2 s de 2,67;
        //    a antiga, na de sucata, no mesmo ponto; medido em jogo8): a pose entra de 80 a 88%;
        //  - na passagem do Recarregar ou do Correr_Arma para o Segurar ou a mira, o tanto que a passagem andou.
        const float VoltaDaRecargaComeca = 0.80f, VoltaDaRecargaAcaba = 0.88f;
        float VoltaDaPose(TipoDeArma tipo)
        {
            var a = animadorCorpo;
            int c = _camadaDosBracos;
            if (a == null || !a.isActiveAndEnabled || c < 0 || c >= a.layerCount) return 0f;
            var agora = a.GetCurrentAnimatorStateInfo(c);
            bool recarga = agora.shortNameHash == RecarregarId;
            if (!recarga && agora.shortNameHash != CorrerComArmaId) return 0f;
            float v = 0f;
            if (recarga && Armas.Real(tipo) == TipoDeArma.Submetralhadora)
                v = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(VoltaDaRecargaComeca, VoltaDaRecargaAcaba, agora.normalizedTime));
            if (a.IsInTransition(c))
            {
                int proximo = a.GetNextAnimatorStateInfo(c).shortNameHash;
                // (de uma para a outra, ou recarregando de novo: nada)
                if (proximo == RecarregarId || proximo == CorrerComArmaId) return 0f;
                v = Mathf.Max(v, Mathf.Clamp01(a.GetAnimatorTransitionInfo(c).normalizedTime));
            }
            return v * a.GetLayerWeight(c);
        }

        static int QualPoseDaArma(TipoDeArma tipo)
        {
            for (int i = 0; i < PosesDasArmas.Length; i++)
                if (PosesDasArmas[i].tipo == tipo) return i;
            var real = Armas.Real(tipo);
            if (real != tipo)
                for (int i = 0; i < PosesDasArmas.Length; i++)
                    if (PosesDasArmas[i].tipo == real) return i;
            return -1;
        }

        // no LateUpdate, logo antes da pose do rifle (chamada por ela) e da pegada
        void PoseDasArmas()
        {
            _temCotoveloDoPedro = false;
            _temCotoveloDireitoDoPedro = false;
            // trocou de arma ou de item: sai de uma vez (como a do rifle e a da pistola); sem o Animator, ninguém repõe os ossos a
            // cada quadro (somar de novo empurraria os dedos e a arma)
            var naMao = Inventario != null ? Inventario.NaMao : Item.Nada;
            int qual = Itens.EhArma(naMao) ? QualPoseDaArma(Itens.Arma(naMao)) : -1;
            if (qual < 0 || animadorCorpo == null || !animadorCorpo.enabled)
            {
                _poseDaArma = 0f; _poseDaArmaUsada = 0f; _poseDaArmaQual = -1;
                return;
            }
            // (da sniper para a espingarda, por exemplo: a nova entra do zero, como entraria vindo de outra arma)
            if (qual != _poseDaArmaQual) { _poseDaArma = 0f; _poseDaArmaQual = qual; }
            bool armaNaMao = QuerArmaNaMao(out var tipo);
            bool quer = !PoseDasArmasDesligadaNoTeste && armaNaMao && QualPoseDaArma(tipo) == qual;
            // (08/12/2026) saindo da recarga e da corrida, a pose volta junto com a mão (e não depois, de uma vez)
            float volta = 0f;
            if (!quer && !PoseDasArmasDesligadaNoTeste && QuerArmaNaMao(out var tipoDaVolta, true) && QualPoseDaArma(tipoDaVolta) == qual)
                volta = VoltaDaPose(tipoDaVolta);
            _poseDaArma = Mathf.MoveTowards(_poseDaArma, quer ? 1f : 0f, Time.deltaTime / PoseDasArmasTempo);
            if (volta > _poseDaArma) _poseDaArma = volta;
            _poseDaArmaUsada = Mathf.SmoothStep(0f, 1f, _poseDaArma);
            float p = _poseDaArmaUsada;
            if (p <= 0.001f || !AcharOssosDasArmas()) return;
            var pose = PosesDasArmas[qual];
            var ossos = _ossosDasArmas[qual];
            for (int i = 0; i < ossos.Length; i++)
                if (ossos[i] != null)
                    ossos[i].localRotation *= Quaternion.Slerp(Quaternion.identity, pose.giros[i], p);
            // (o weapon.R tem posição e giro nos clipes: volta para o lugar dele a cada quadro, sem somar)
            if (_armaDasArmas != null)
            {
                // o giro da arma na mão (o do weapon.R no .blend) e a ponta do osso girando junto: no Blender a arma fica na
                // ponta, e girar o osso a leva em volta da base dele. O weapon.R não tem giro nenhum contra o hand.R, no descanso
                // nem nos clipes (medido no .blend), por isso a ponta é o giro vezes (0; 1 cm; 0) no espaço do hand.R
                var giroDaArma = Quaternion.Slerp(Quaternion.identity, pose.giroDaArma, p);
                _armaDasArmas.localRotation *= giroDaArma;
                _armaDasArmas.localPosition += pose.arma * p + giroDaArma * PontaDoOssoDaArma * p;
            }

            // o braço direito: para onde o cotovelo aponta (a pegada refaz o braço até a mão, que fica onde está, e pede o
            // cotovelo neste lugar: o braço fica o do clipe, como no .blend)
            if (_ombroDDasArmas != null && _cotoveloDDasArmas != null && _pulsoDDasArmas != null)
                _temCotoveloDireitoDoPedro = ViradoDoCotovelo(_ombroDDasArmas.position, _cotoveloDDasArmas.position, _pulsoDDasArmas.position,
                                                              false, out _cotoveloDireitoDoPedro, out _);

            // o braço esquerdo como ele o deixou: para onde o cotovelo aponta (a pegada refaz o braço até a mão presa na arma, e
            // pede o cotovelo neste lugar) e, para os testes, a mão na arma
            if (_ombroDasArmas == null || _cotoveloDasArmas == null || _pulsoDasArmas == null) return;
            Vector3 s = _ombroDasArmas.position, e = _cotoveloDasArmas.position, w = _pulsoDasArmas.position;
            if (!ViradoDoCotovelo(s, e, w, true, out _cotoveloDoPedro, out var lado)) return;
            _temCotoveloDoPedro = true;
            var acima = _ombroDasArmas.parent != null ? _ombroDasArmas.parent : _ombroDasArmas;
            CotoveloDoPedroNoOmbro = acima.InverseTransformDirection(lado);
            var boca = quer && bocasCorpo != null && (int)tipo < bocasCorpo.Length ? bocasCorpo[(int)tipo] : null;
            if (boca != null)
            {
                MaoDoPedroNaBoca = boca.InverseTransformPoint(w);
                GiroDoPedroNaBoca = Quaternion.Inverse(boca.rotation) * _pulsoDasArmas.rotation;
            }
        }

        // o "virado" (graus) que, no QueroDoCotovelo da pegada, aponta o cotovelo para onde ele está: no plano em volta da linha
        // ombro-pulso, a mistura de "para baixo" e "para fora" que fica do lado do cotovelo
        bool ViradoDoCotovelo(Vector3 s, Vector3 e, Vector3 w, bool esquerdo, out float virado, out Vector3 lado)
        {
            virado = 0f;
            Vector3 dir = w - s;
            lado = Vector3.zero;
            if (dir.sqrMagnitude < 1e-8f) return false;
            dir.Normalize();
            lado = Vector3.ProjectOnPlane(e - s, dir);
            if (lado.sqrMagnitude < 1e-8f) return false;
            lado.Normalize();
            Vector3 baixo = Vector3.ProjectOnPlane(-transform.up, dir);
            Vector3 fora = Vector3.ProjectOnPlane(esquerdo ? -transform.right : transform.right, dir);
            Vector3 perp = Vector3.Cross(dir, lado);
            float a = Vector3.Dot(baixo, perp), b = Vector3.Dot(fora, perp);
            if (a * a + b * b < 1e-10f) return false;
            float v = Mathf.Atan2(-a, b);
            if (Vector3.Dot(baixo * Mathf.Cos(v) + fora * Mathf.Sin(v), lado) < 0f) v += Mathf.PI;
            virado = Mathf.DeltaAngle(0f, v * Mathf.Rad2Deg);
            return true;
        }

        // para a pegada: a mão esquerda onde ele a pôs (sem escorregar nem girar no cano), o pulso como ele deixou e o cotovelo
        // para onde o braço dele aponta, na medida em que a pose vale
        JeitoDaPegada ComAPoseDasArmas(JeitoDaPegada jeito)
        {
            float p = _poseDaArmaUsada;
            if (jeito.abracar || p <= 0.001f || !_temCotoveloDoPedro) return jeito;
            jeito.viradoEsquerdo = Mathf.LerpAngle(jeito.viradoEsquerdo, _cotoveloDoPedro, p);
            jeito.pesoEsquerdo = Mathf.Lerp(jeito.pesoEsquerdo, PesoDoCotoveloDoPedro, p);
            jeito.pulsoMaximo = Mathf.Lerp(jeito.pulsoMaximo, 180f, p);
            jeito.deslizar = Mathf.Lerp(jeito.deslizar, 0f, p);
            jeito.rolar = Mathf.Lerp(jeito.rolar, 0f, p);
            // (08/12/2026, o teste) a mão direita e a arma onde o clipe as põe, como no .blend dele: o ajuste do pulso direito
            // levava a arma até 8 cm para a frente, e o braço esquerdo dele (quase esticado na sniper e na espingarda) não
            // alcançava mais a mão no lugar (ficava 5 a 6,5 cm antes, parado e andando)
            jeito.ajusteParte = Mathf.Lerp(jeito.ajusteParte, 0f, p);
            // (08/12/2026, a noite) mirando, a arma (e as duas mãos) fica onde o clipe Mirar a põe, como no .blend dele: o recolher
            // a trazia 2 cm (sniper) ou 4 cm (submetralhadora) para perto do peito, e os dois cotovelos dobravam para alcançar
            jeito.recolher = Mathf.Lerp(jeito.recolher, 0f, p);
            jeito.subir = Mathf.Lerp(jeito.subir, 0f, p);
            // e o cotovelo direito no lugar do braço do clipe, com o mesmo peso do esquerdo: pela regra do pulso mais reto, ele ia
            // para outro lugar (na submetralhadora, uns 20 cm para dentro e 9 cm para baixo, colado ao corpo; o .blend o tem aberto)
            if (_temCotoveloDireitoDoPedro)
            {
                jeito.viradoDireito = Mathf.LerpAngle(jeito.viradoDireito, _cotoveloDireitoDoPedro, p);
                jeito.pesoDireito = Mathf.Lerp(jeito.pesoDireito, PesoDoCotoveloDoPedro, p);
            }
            return jeito;
        }

        bool AcharOssosDasArmas()
        {
            if (animadorCorpo == null) return false;
            if (_corpoDasArmas != animadorCorpo || _ossosDasArmas == null)
            {
                _corpoDasArmas = animadorCorpo;
                _ossosDasArmas = new Transform[PosesDasArmas.Length][];
                for (int k = 0; k < PosesDasArmas.Length; k++) _ossosDasArmas[k] = new Transform[PosesDasArmas[k].ossos.Length];
                _armaDasArmas = _ombroDasArmas = _cotoveloDasArmas = _pulsoDasArmas = null;
                _ombroDDasArmas = _cotoveloDDasArmas = _pulsoDDasArmas = null;
                foreach (var t in animadorCorpo.GetComponentsInChildren<Transform>(true))
                {
                    switch (t.name)
                    {
                        case "weapon.R": if (_armaDasArmas == null) _armaDasArmas = t; break;
                        case "upper_arm.L": if (_ombroDasArmas == null) _ombroDasArmas = t; break;
                        case "forearm.L": if (_cotoveloDasArmas == null) _cotoveloDasArmas = t; break;
                        case "hand.L": if (_pulsoDasArmas == null) _pulsoDasArmas = t; break;
                        case "upper_arm.R": if (_ombroDDasArmas == null) _ombroDDasArmas = t; break;
                        case "forearm.R": if (_cotoveloDDasArmas == null) _cotoveloDDasArmas = t; break;
                        case "hand.R": if (_pulsoDDasArmas == null) _pulsoDDasArmas = t; break;
                    }
                    for (int k = 0; k < PosesDasArmas.Length; k++)
                    {
                        int i = System.Array.IndexOf(PosesDasArmas[k].ossos, t.name);
                        if (i >= 0 && _ossosDasArmas[k][i] == null) _ossosDasArmas[k][i] = t;
                    }
                }
            }
            return true;
        }
    }
}
