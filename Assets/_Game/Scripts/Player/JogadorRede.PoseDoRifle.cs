using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A pose do rifle feita pelo Pedro no Blender (08/12/2026, Trabalho-Claude/mao_fechada/MaoRifle.blend, o Rifle_Mirar no
    /// quadro 1), por cima dos clipes do corpo, só no rifle (o "rifle de sucata" é o de precisão, a cópia da sniper: fica
    /// com as poses da sniper, que o Pedro ainda vai ajustar):
    ///  - a mão esquerda (a da frente) fechada no cano: os dedos e o dedão na pose dele, o pulso e o antebraço girados como ele
    ///    girou; o tempo todo com o rifle na mão (parado, andando, mirando e atirando; na recarga, não: a mão vai ao carregador);
    ///  - a arma 1 cm mais perto do peito e 1 cm mais baixa na mão direita ("foi apenas para um ajuste mais suave na mão");
    ///  - a cabeça encostando na coronha (18° de lado), SÓ com o botão direito apertado ("A cabeça só vai inclinar esses 18º
    ///    somente quando eu apertar o botão direito"), entrando aos poucos, um pouco depois da arma, e nunca mais que isso.
    /// Os números: as rotações locais do Blender passadas para a Unity (x, -y, -z, w), conferidas no personagem (o pulso e o
    /// antebraço batem com o Rifle_Mirar da Unity). Os dedos e o dedão vão para a pose dele (o dedão do jogo já era outro); o
    /// pulso, o antebraço e a cabeça giram o tanto que ele girou, a partir do que o clipe der. Antes da pegada (ela prende a mão
    /// esquerda na arma onde o clipe a pôs) e da arma na mira (ela guarda o giro da cabeça).
    /// <para>
    /// (08/12/2026) O repouso (o rifle segurado, sem mirar): os dois braços na pose que o Pedro fez para o Rifle_Segurar
    /// (MaoRifleRepouso.blend), parado e andando. Vale o tanto que o estado Segurar vale na camada dos braços: na passagem para
    /// a mira ou para o tiro, ele sai junto com o clipe, e a mão da mira (acima) entra no lugar. A pegada
    /// (JogadorRede.PegadaEmTerceira.cs) sai na mesma medida: não escorrega a mão nem refaz os cotovelos que ele posou.
    /// </para>
    /// </summary>
    public partial class JogadorRede
    {
        // os dedos e o dedão da mão esquerda, na pose do Pedro (as rotações locais)
        static readonly string[] DedosDoRifle =
            { "index1.L", "index2.L", "middle1.L", "middle2.L", "ring1.L", "ring2.L", "pinky1.L", "pinky2.L", "thumb.L", "thumb2.L" };
        static readonly Quaternion[] DedosDoRifleGiro =
        {
            new Quaternion(-0.40099f, 0.03761f, 0.04991f, 0.91395f),
            new Quaternion(-0.44223f, -0.04254f, 0.17706f, 0.87822f),
            new Quaternion(-0.53724f, 0.06293f, 0.05129f, 0.83951f),
            new Quaternion(-0.49546f, 0f, 0f, 0.86863f),
            new Quaternion(-0.61692f, 0.06621f, 0.06325f, 0.78168f),
            new Quaternion(-0.47828f, 0.15035f, -0.28189f, 0.81804f),
            new Quaternion(-0.74586f, -0.01393f, 0.02275f, 0.66557f),
            new Quaternion(-0.19689f, 0.17825f, -0.16707f, 0.94950f),
            new Quaternion(-0.18964f, -0.34099f, 0.10245f, 0.91502f),
            new Quaternion(-0.42810f, -0.06907f, 0.11953f, 0.89312f),
        };
        // o quanto ele girou o antebraço (31°), o pulso (94°) e a cabeça (19°, quase tudo de lado), no espaço de cada osso
        static readonly Quaternion AntebracoDoRifle = new Quaternion(0.02298f, -0.20818f, -0.16555f, 0.96371f);
        static readonly Quaternion PulsoDoRifle = new Quaternion(-0.66226f, 0.13847f, 0.28193f, 0.68025f);
        static readonly Quaternion CabecaDoRifle = new Quaternion(-0.02600f, 0.01770f, -0.16137f, 0.98639f);
        // a arma na mão direita, no espaço do weapon.R (m): 1 cm para o peito e 1 cm para baixo
        static readonly Vector3 ArmaDoRifle = new Vector3(-0.0099f, -0.0094f, -0.0017f);

        // (08/12/2026) o repouso do rifle feito pelo Pedro no Blender (Trabalho-Claude/mao_fechada/MaoRifleRepouso.blend, o
        // Rifle_Segurar no quadro 1; o quadro 2 é o clipe de antes): os ossos que ele mexeu e o quanto girou cada um a partir
        // do clipe (no espaço do osso; do Blender para a Unity: x, -y, -z, w), lidos em leitura/pistola/rifle_repouso.json.
        // Conferido: o descanso da pele vezes o quadro 2 dá o Rifle_Segurar da Unity (0,3° no máximo), então o clipe vezes o
        // giro dá a pose dele. O resto (o peito, o pescoço, a cabeça, a arma na mão e os outros dedos) ficou como o clipe.
        static readonly string[] OssosDoRepouso =
        {
            "shoulder.L", "upper_arm.L", "forearm.L", "hand.L", "shoulder.R", "upper_arm.R", "forearm.R", "hand.R",
            "index2.L", "pinky1.L", "thumb.L", "index1.R", "index2.R",
        };
        static readonly Quaternion[] GiroDoRepouso =
        {
            new Quaternion(-0.01987f, 0.04554f, -0.25453f, 0.96579f),   // shoulder.L, 30°
            new Quaternion(-0.14820f, -0.36592f, -0.37740f, 0.83768f),   // upper_arm.L, 66°
            new Quaternion(0.21525f, -0.57614f, 0.22420f, 0.75595f),   // forearm.L, 82°
            new Quaternion(-0.72756f, 0.66746f, -0.02554f, 0.15653f),   // hand.L, 162°
            new Quaternion(-0.00100f, -0.00194f, 0.01189f, 0.99993f),   // shoulder.R, 1°
            new Quaternion(0.10389f, 0.09703f, -0.07055f, 0.98733f),   // upper_arm.R, 18°
            new Quaternion(-0.11022f, 0.32840f, 0.16700f, 0.92310f),   // forearm.R, 45°
            new Quaternion(-0.49768f, -0.21067f, 0.05060f, 0.83987f),   // hand.R, 66°
            new Quaternion(0.14339f, -0.03899f, -0.12345f, 0.98116f),   // index2.L, 22°
            new Quaternion(-0.06930f, 0.03788f, -0.09775f, 0.99207f),   // pinky1.L, 14°
            new Quaternion(-0.41122f, 0.07125f, -0.44938f, 0.78986f),   // thumb.L, 76°
            new Quaternion(0.00453f, -0.05309f, 0.12441f, 0.99080f),   // index1.R, 16°
            new Quaternion(-0.49027f, 0.22031f, 0.13207f, 0.83286f),   // index2.R, 67°
        };
        static readonly int SegurarDoRifleId = Animator.StringToHash("Segurar");

        // os tempos de entrar e sair (s): a mão junto com a pegada; a cabeça um pouco depois da arma subir
        const float PoseDoRifleTempo = 0.12f, CabecaDoRifleTempo = 0.25f;

        float _poseDoRifle, _cabecaDoRifle;
        // (08/12/2026) o quanto o repouso do Pedro vale neste quadro (0 a 1): a pegada sai na mesma medida, para não refazer
        // os braços que ele posou
        float _repousoDoRifle;
        // a mão da mira do quadro passado: saindo (a recarga, caído), ela só desce
        float _maoDaMira;
        Animator _corpoDoRifle;
        Transform[] _dedosDoRifle, _ossosDoRepouso;
        Transform _antebracoDoRifle, _pulsoDoRifle, _armaDoRifle;

        /// <summary>Para os testes: o quanto o repouso do rifle (o segurar do Pedro) está valendo agora (0 a 1).</summary>
        public float RepousoDoRifleAgora => _repousoDoRifle;
        /// <summary>Para os testes: desliga só o repouso (o segurar fica como antes: o clipe, a mão da mira e a pegada).</summary>
        public static bool RepousoDoRifleDesligadoNoTeste;

        /// <summary>Para os testes: o quanto a pose do rifle (a mão) e a cabeça na mira estão valendo agora (0 a 1).</summary>
        public float PoseDoRifleAgora => _poseDoRifle;
        public float CabecaDoRifleAgora => _cabecaDoRifle;
        /// <summary>Para os testes: desliga a pose do rifle (só os clipes, como antes), para as fotos de antes e depois.</summary>
        public static bool PoseDoRifleDesligadaNoTeste;

        // no LateUpdate, depois do olhar e ANTES da pegada e da arma na mira
        void PoseDoRifle()
        {
            // (08/12/2026) a pistola do Pedro (JogadorRede.PoseDaPistola.cs) entra aqui, no mesmo lugar do LateUpdate
            PoseDaPistola();
            // (08/12/2026) e a da submetralhadora, da sniper e da espingarda (JogadorRede.PoseDasArmas.cs)
            PoseDasArmas();
            // trocou de arma ou de item: a pose sai de uma vez (o clipe novo já entrou inteiro; aos poucos, ficaria na arma nova);
            // e sem o Animator (sentado no chão, no fogo) ninguém repõe os ossos a cada quadro: somar de novo empurraria a arma
            // para fora da mão. Os ossos ficam como estavam no último quadro animado.
            var naMao = Inventario != null ? Inventario.NaMao : Item.Nada;
            if (!Itens.EhArma(naMao) || Armas.Real(Itens.Arma(naMao)) != TipoDeArma.Rifle || animadorCorpo == null || !animadorCorpo.enabled)
            {
                _poseDoRifle = 0f; _cabecaDoRifle = 0f; _repousoDoRifle = 0f; _maoDaMira = 0f;
                return;
            }
            bool rifle = !PoseDoRifleDesligadaNoTeste && QuerArmaNaMao(out var tipo) && Armas.Real(tipo) == TipoDeArma.Rifle;
            bool mirando = rifle && Mirando.Value;
            _poseDoRifle = Mathf.MoveTowards(_poseDoRifle, rifle ? 1f : 0f, Time.deltaTime / PoseDoRifleTempo);
            _cabecaDoRifle = Mathf.MoveTowards(_cabecaDoRifle, mirando ? 1f : 0f, Time.deltaTime / CabecaDoRifleTempo);
            _repousoDoRifle = 0f;
            // (08/12/2026) o repouso não espera a mão da mira: vale com o rifle na mão do corpo, também na recarga (o peso do
            // Segurar já é 0 nela, e na volta ele entra junto com a passagem do clipe)
            bool repouso = !PoseDoRifleDesligadaNoTeste && !RepousoDoRifleDesligadoNoTeste && RifleParaORepouso();
            if (_poseDoRifle <= 0.001f && _cabecaDoRifle <= 0.001f && !repouso) { _maoDaMira = 0f; return; }
            if (!OssosDoRifle()) { _maoDaMira = 0f; return; }

            float p = Mathf.SmoothStep(0f, 1f, _poseDoRifle);
            // o repouso do Pedro vale o tanto que o Segurar vale na camada dos braços (a passagem para a mira, o tiro e a
            // recarga já mistura os dois); a mão da mira (abaixo) vale o resto
            float segurar = repouso ? PesoDoSegurar() : 0f;
            float r = segurar;
            _repousoDoRifle = r;
            if (r > 0.001f)
                for (int i = 0; i < _ossosDoRepouso.Length; i++)
                    if (_ossosDoRepouso[i] != null)
                        _ossosDoRepouso[i].localRotation *= Quaternion.Slerp(Quaternion.identity, GiroDoRepouso[i], r);
            float m = p * (1f - segurar);
            // saindo (a recarga, caído), a mão da mira só desce: o p caindo vezes o Segurar saindo subiria e desceria de novo
            if (!rifle) m = Mathf.Min(m, _maoDaMira);
            _maoDaMira = m;
            if (m > 0.001f)
            {
                if (_antebracoDoRifle != null) _antebracoDoRifle.localRotation *= Quaternion.Slerp(Quaternion.identity, AntebracoDoRifle, m);
                if (_pulsoDoRifle != null) _pulsoDoRifle.localRotation *= Quaternion.Slerp(Quaternion.identity, PulsoDoRifle, m);
                for (int i = 0; i < _dedosDoRifle.Length; i++)
                    if (_dedosDoRifle[i] != null)
                        _dedosDoRifle[i].localRotation = Quaternion.Slerp(_dedosDoRifle[i].localRotation, DedosDoRifleGiro[i], m);
                // (o weapon.R tem posição no clipe: volta para o lugar dele a cada quadro, sem somar)
                if (_armaDoRifle != null) _armaDoRifle.localPosition += ArmaDoRifle * m;
            }
            float c = Mathf.SmoothStep(0f, 1f, _cabecaDoRifle);
            if (c > 0.001f && ossoCabeca != null)
                ossoCabeca.localRotation *= Quaternion.Slerp(Quaternion.identity, CabecaDoRifle, c);
        }

        // o rifle na mão do corpo, à vista, com o corpo de pé (como na pegada, mas também na recarga)
        bool RifleParaORepouso()
        {
            if (Inventario == null || bocasCorpo == null || _naMaoEscondida || Inventario.CarregandoPneu) return false;
            if (Passageiro != null && Passageiro.NoCarro) return false;
            if (SentadoNoChao.Value || Morto || (Vida != null && Vida.Caido.Value)) return false;
            var tipo = Itens.Arma(Inventario.NaMao);
            if (GolpeDoMixamo.Ligado && PegadaDoMixamo.Usa(tipo)) return false;
            int a = (int)tipo;
            return a >= 0 && a < bocasCorpo.Length && bocasCorpo[a] != null && bocasCorpo[a].gameObject.activeInHierarchy;
        }

        // o quanto o estado Segurar vale agora na camada dos braços (0 a 1), já com o peso da camada (a água, o pulo da janela)
        float PesoDoSegurar()
        {
            var a = animadorCorpo;
            if (a == null || !a.isActiveAndEnabled) return 0f;
            Recarregando();   // (acha a camada dos braços, se o controlador mudou)
            int c = _camadaDosBracos;
            if (c < 0 || c >= a.layerCount) return 0f;
            float w;
            if (a.IsInTransition(c))
            {
                float t = Mathf.Clamp01(a.GetAnimatorTransitionInfo(c).normalizedTime);
                w = (a.GetCurrentAnimatorStateInfo(c).shortNameHash == SegurarDoRifleId ? 1f - t : 0f)
                    + (a.GetNextAnimatorStateInfo(c).shortNameHash == SegurarDoRifleId ? t : 0f);
            }
            else w = a.GetCurrentAnimatorStateInfo(c).shortNameHash == SegurarDoRifleId ? 1f : 0f;
            return Mathf.Clamp01(w) * a.GetLayerWeight(c);
        }

        bool OssosDoRifle()
        {
            if (animadorCorpo == null) return false;
            if (_corpoDoRifle != animadorCorpo || _dedosDoRifle == null)
            {
                _corpoDoRifle = animadorCorpo;
                _dedosDoRifle = new Transform[DedosDoRifle.Length];
                _ossosDoRepouso = new Transform[OssosDoRepouso.Length];
                _antebracoDoRifle = _pulsoDoRifle = _armaDoRifle = null;
                foreach (var t in animadorCorpo.GetComponentsInChildren<Transform>(true))
                {
                    switch (t.name)
                    {
                        case "forearm.L": _antebracoDoRifle = t; break;
                        case "hand.L": _pulsoDoRifle = t; break;
                        case "weapon.R": _armaDoRifle = t; break;
                        default:
                            int i = System.Array.IndexOf(DedosDoRifle, t.name);
                            if (i >= 0) _dedosDoRifle[i] = t;
                            break;
                    }
                    int j = System.Array.IndexOf(OssosDoRepouso, t.name);
                    if (j >= 0) _ossosDoRepouso[j] = t;
                }
            }
            return _pulsoDoRifle != null;
        }
    }
}
