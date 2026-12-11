using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A pegada das armas de fogo em terceira pessoa (06/12/2026, a pedido do Pedro: "precisamos ajustar um pouco a postura de
    /// segurar as armas em 3º pessoa... talvez dobrar mais o cotovelo do braço esquerdo, tendo mais amplitude e largura, fazendo
    /// com que o pulso fique mais firme e ajustavel conforme os tiros. O pulso ainda se mantem no estilo ''quebrado''").
    /// <para>
    /// A pose vem dos clipes do corpo (&lt;Arma&gt;_Segurar, _Mirar e _Atirar, na camada "Braços"), com a arma presa na mão direita
    /// e a esquerda solta, só perto dela. Depois da animação e do olhar, antes da arma na mira (<see cref="ArmaNaMira"/>, que gira o
    /// peito depois e deixa o cano na mira com a arma já no lugar novo):
    ///  - mirando, a arma vem para perto do corpo (na linha do cano);
    ///  - a mão direita anda um pouco (até uns 6 a 8 cm, aos poucos) para onde o antebraço sai na linha da mão: o pulso reto;
    ///  - a mão esquerda fica presa na arma (na boca dela), onde o clipe a põe (no tiro, onde estava antes dele; a espingarda segue
    ///    a bomba), ou abraçando a direita, na pistola (a pegada da primeira pessoa);
    ///  - cada cotovelo escolhe, no círculo possível (o ombro e o pulso parados), o lugar do pulso mais reto, puxado para baixo
    ///    e para fora (o esquerdo mais aberto: a largura); se o pulso esquerdo ainda dobrar demais, a mão gira um pouco para a linha
    ///    do antebraço, em volta da palma, e o antebraço leva metade do giro da mão (sem torcer o pulso);
    ///  - no tiro, depois da arma na mira (<see cref="CoiceEmTerceira"/>), o coice: a arma recua e o cano sobe girando em volta do
    ///    cotovelo direito (o pulso não dobra: vai tudo junto), e a mão esquerda vai junto, presa na arma.
    /// Fora com a recarga (a mão vai ao carregador), no carro, caído, sentado no chão e com o pneu; em todas as máquinas.
    /// </para>
    /// </summary>
    public partial class JogadorRede
    {
        /// <summary>O jeito de segurar cada arma (os números se ajustam pelas fotos).</summary>
        struct JeitoDaPegada
        {
            /// <summary>Mirando, quanto a arma vem para trás, na linha do cano (m).</summary>
            public float recolher;
            /// <summary>E para cima (m, no eixo do corpo).</summary>
            public float subir;
            /// <summary>Para onde o cotovelo aponta (graus: 0 para baixo, 90 para fora), o esquerdo e o direito.</summary>
            public float viradoEsquerdo, viradoDireito;
            /// <summary>O pulso pode dobrar até isto (graus) antes de a mão girar para a linha do antebraço.</summary>
            public float pulsoMaximo;
            /// <summary>O coice: o recuo (m) e a subida do cano (graus).</summary>
            public float coiceRecuo, coiceSubida;
            /// <summary>A mão esquerda escorrega na arma para trás, na linha do cano (m): mais perto do corpo, o cotovelo dobra mais.</summary>
            public float deslizar;
            /// <summary>E gira em volta do cano para o lado esquerdo (graus): a palma vai de baixo para o lado, e o cotovelo abre sem quebrar o pulso.</summary>
            public float rolar;
            /// <summary>A mão esquerda abraçando a direita, como na pegada da pistola da primeira pessoa (os polegares para a frente).</summary>
            public bool abracar;
            /// <summary>O quanto o lugar pedido do cotovelo pesa contra o pulso reto (por grau fora do lugar), o esquerdo e o direito.</summary>
            public float pesoEsquerdo, pesoDireito;
            /// <summary>Para endireitar o pulso direito, a mão (e a arma) pode andar até isto (m), e quanto do caminho ela anda (0 a 1).</summary>
            public float ajusteMaximo, ajusteParte;
            /// <summary>No tiro, a mão esquerda segue o clipe (a bomba da espingarda), em vez de ficar onde estava.</summary>
            public bool seguirNoTiro;
        }

        // a mão esquerda na direita, na pistola da primeira pessoa (Jogador_FP_Pistola.fbx, o Idle no quadro 0, medido em 06/12/2026)
        static readonly Vector3 AbracoPosicao = new Vector3(-0.01f, -0.02f, -0.03f);
        static readonly Quaternion AbracoGiro = Quaternion.Euler(30.68f, 163.21f, 348.70f);

        static JeitoDaPegada JeitoDe(TipoDeArma t)
        {
            switch (Armas.Real(t))
            {
                case TipoDeArma.Pistola:
                    return new JeitoDaPegada { recolher = 0.08f, viradoEsquerdo = 60f, viradoDireito = 35f, pulsoMaximo = 18f, coiceRecuo = 0.03f, coiceSubida = 8f, abracar = true,
                                               pesoEsquerdo = 1.5f, pesoDireito = 0.2f, ajusteMaximo = 0.08f, ajusteParte = 1f };
                case TipoDeArma.Espingarda:
                    return new JeitoDaPegada { recolher = 0.02f, viradoEsquerdo = 50f, viradoDireito = 30f, pulsoMaximo = 20f, coiceRecuo = 0.05f, coiceSubida = 7f, deslizar = 0.08f, rolar = 20f,
                                               pesoEsquerdo = 1.0f, pesoDireito = 0.2f, ajusteMaximo = 0.08f, ajusteParte = 1f, seguirNoTiro = true };
                case TipoDeArma.Sniper:
                    return new JeitoDaPegada { recolher = 0.02f, viradoEsquerdo = 50f, viradoDireito = 50f, pulsoMaximo = 20f, coiceRecuo = 0.045f, coiceSubida = 6f, deslizar = 0.06f, rolar = 20f,
                                               pesoEsquerdo = 1.0f, pesoDireito = 0.2f, ajusteMaximo = 0.08f, ajusteParte = 1f };
                case TipoDeArma.Submetralhadora:
                    return new JeitoDaPegada { recolher = 0.04f, viradoEsquerdo = 55f, viradoDireito = 45f, pulsoMaximo = 20f, coiceRecuo = 0.015f, coiceSubida = 2.5f, deslizar = 0.04f, rolar = 20f,
                                               pesoEsquerdo = 1.0f, pesoDireito = 0.2f, ajusteMaximo = 0.08f, ajusteParte = 1f };
                default:   // o rifle
                    return new JeitoDaPegada { recolher = 0.03f, viradoEsquerdo = 55f, viradoDireito = 50f, pulsoMaximo = 20f, coiceRecuo = 0.025f, coiceSubida = 3.5f, deslizar = 0.08f, rolar = 20f,
                                               pesoEsquerdo = 1.0f, pesoDireito = 0.2f, ajusteMaximo = 0.08f, ajusteParte = 1f };
            }
        }

        // os tempos: a pegada entra e sai (a recarga), e o coice (sobe rápido e volta)
        const float PegadaTempo = 0.1f, CoiceSobe = 0.03f, CoiceVolta = 0.16f;
        // o ajuste do pulso direito anda aos poucos (por segundo, a fração do que falta): sem tremer entre um quadro e outro
        const float AjusteRapidez = 10f;
        // andar a mão custa (graus de pulso por metro), e o cotovelo longe do lugar pedido custa muito depois de tantos graus
        const float AndarCusta = 100f, ForaDoLugar = 55f, ForaDoLugarCusta = 4f;
        static readonly int AtirarId = Animator.StringToHash("Atirar");

        sealed class BracoDaPegada
        {
            public Transform ombro, cotovelo, mao, medio;
            public bool Valido => ombro != null && cotovelo != null && mao != null && medio != null && ombro.lossyScale.x > 0.01f;
            // (08/12/2026) para onde o cotovelo apontou (no espaço do osso acima do ombro): o do quadro passado e o deste quadro
            public Vector3 cotoveloAntes, cotoveloAgora;
            public int quadro = -10;
            public bool temAntes;
        }

        // (08/12/2026) o cotovelo vai aos poucos para o lugar novo (por segundo, a fração do que falta): andando, o lugar melhor
        // muda a cada passo, e ele pulava de um lado para o outro (o braço direito "se mexendo bugado")
        const float CotoveloRapidez = 18f;
        // o ajuste do pulso só troca de lugar se o novo for melhor por esta folga (graus de pulso): sem ficar indo e voltando
        const float AjusteFolga = 3f;
        /// <summary>Para os testes: o cotovelo sem a memória e sem o passo fino (como antes de 08/12/2026).</summary>
        public static bool CotoveloSemMemoriaNoTeste;

        Animator _corpoDaPegada;
        BracoDaPegada _pegadaE, _pegadaD;
        float _pegada;
        // (08/12/2026) o quanto a pegada vale de verdade neste quadro: o _pegada menos o repouso do rifle do Pedro
        // (JogadorRede.PoseDoRifle.cs), que já põe os dois braços na arma do jeito dele, sem a mão escorregar nem o cotovelo
        // ser refeito
        float _pegadaUsada;
        // a mão esquerda presa na arma (na boca dela, que vai junto com a arma): onde ela está fora do tiro, e o tipo de arma em
        // que foi guardada
        Vector3 _maoPresa; Quaternion _giroPreso; int _presaNa = -1;
        // a pose do rifle (0 a 1) e o repouso de quando a mão foi guardada
        float _poseNaPresa, _repousoNaPresa;
        // o quanto a mão direita andou para endireitar o pulso (no corpo), aos poucos
        Vector3 _ajusteD;
        // o lugar da grade escolhido no quadro passado (para a folga)
        Vector3 _ajusteEscolhido; bool _temAjusteEscolhido;
        TipoDeArma _tipoDaPegada;
        // o jeito e a boca de agora, para o coice (depois da arma na mira)
        JeitoDaPegada _jeitoAgora; Transform _bocaAgora;

        /// <summary>Para os testes: o quanto a pegada está valendo agora (0 a 1).</summary>
        public float PegadaAgora => _pegada;
        /// <summary>Para os testes: desliga a pegada (os braços só com o clipe, como antes dela), para as fotos de antes e depois.</summary>
        public static bool PegadaDesligadaNoTeste;

        // no LateUpdate, ANTES da arma na mira (ela gira o peito depois, e a mira fica certa com a arma já no lugar novo)
        void PegadaEmTerceira()
        {
            bool querer = QuerArmaNaMao(out var tipo);
            // (08/12/2026) na saída (recarga, carro, caído), o jeito e a boca da arma que estava na mão, e não os da pistola
            // (a mão esquerda era puxada para abraçar a direita por 0,1 s em cada recarga das armas longas)
            if (querer) _tipoDaPegada = tipo; else tipo = _tipoDaPegada;
            _pegada = Mathf.MoveTowards(_pegada, querer ? 1f : 0f, Time.deltaTime / PegadaTempo);
            // (saindo, a recarga: o repouso sai junto com o clipe e a pegada desce sozinha; o produto das duas subiria e desceria de
            // novo, e a mão seria presa e solta na arma por um instante. Saindo, ela só desce)
            float usada = _pegada * (1f - Mathf.Clamp01(_repousoDoRifle));
            _pegadaUsada = querer ? usada : Mathf.Min(usada, _pegadaUsada);
            _bocaAgora = null;
            if (!querer) _presaNa = -1;
            if (_pegada <= 0.001f || !OssosDaPegada()) { _ajusteD = Vector3.zero; _temAjusteEscolhido = false; return; }
            // (08/12/2026) no repouso do rifle os braços ficam como o Pedro posou; ao sair dele (a mira, o tiro), a pegada volta
            // aos poucos, junto com a passagem dos clipes, e a mão esquerda é guardada de novo onde estiver
            // (o ajuste da mão direita fica guardado: trocando do rifle para a sniper, que tem os mesmos clipes, ele já está no lugar)
            if (_pegadaUsada <= 0.001f) { _presaNa = -1; return; }
            // (08/12/2026) na pistola, o cotovelo e o pulso esquerdos como o Pedro posou (JogadorRede.PoseDaPistola.cs)
            // (08/12/2026) e na submetralhadora, na sniper e na espingarda, a mão esquerda e o cotovelo como ele posou
            // (JogadorRede.PoseDasArmas.cs)
            var jeito = ComAPoseDasArmas(ComAPoseDaPistola(JeitoDe(tipo)));
            var boca = bocasCorpo != null && (int)tipo < bocasCorpo.Length ? bocasCorpo[(int)tipo] : null;
            if (boca == null) return;
            _jeitoAgora = jeito; _bocaAgora = boca;

            // a mão esquerda na arma, como o clipe a pôs (no tiro, a de antes dele; a espingarda segue a bomba)
            // (08/12/2026) e de novo enquanto a pose do rifle do Pedro (JogadorRede.PoseDoRifle.cs) ainda muda: atirando logo
            // depois da recarga, a mão ficaria presa com a pose pela metade a rajada inteira
            // (e o mesmo com a pose das outras armas, JogadorRede.PoseDasArmas.cs: as duas nunca valem juntas)
            if (!NoTiro() || jeito.seguirNoTiro || _presaNa != (int)tipo || Mathf.Abs(_poseDoRifle + _poseDaArma - _poseNaPresa) > 0.001f
                || Mathf.Abs(_repousoDoRifle - _repousoNaPresa) > 0.001f)
            {
                _maoPresa = boca.InverseTransformPoint(_pegadaE.mao.position);
                _giroPreso = Quaternion.Inverse(boca.rotation) * _pegadaE.mao.rotation;
                _presaNa = (int)tipo;
                _poseNaPresa = _poseDoRifle + _poseDaArma;
                _repousoNaPresa = _repousoDoRifle;
            }

            // a mão direita (e a arma): para perto do corpo, mirando, na linha do cano (a mira não muda)
            Vector3 cano = -boca.up;
            Vector3 pulsoD = _pegadaD.mao.position;
            Quaternion giroD = _pegadaD.mao.rotation;
            pulsoD += (-cano * jeito.recolher + Vector3.up * jeito.subir) * _armaNaMira;
            // e para onde o pulso fica mais reto: a mão anda um pouco (até ajusteMaximo), procurando o lugar em que o pulso dobra
            // menos sem o cotovelo sair do lugar pedido (nunca para cima, nunca para dentro do peito)
            Vector3 querNoCorpo = AjusteDoPulso(_pegadaD, false, pulsoD, giroD, jeito.viradoDireito, jeito.pesoDireito, jeito.ajusteMaximo) * jeito.ajusteParte;
            _ajusteD = Vector3.Lerp(_ajusteD, querNoCorpo, 1f - Mathf.Exp(-AjusteRapidez * Time.deltaTime));
            pulsoD += transform.TransformVector(_ajusteD);
            if (_pegadaUsada < 0.999f) pulsoD = Vector3.Lerp(_pegadaD.mao.position, pulsoD, _pegadaUsada);
            Braco(_pegadaD, false, pulsoD, giroD, jeito.viradoDireito, 0f, jeito.pesoDireito);   // (a direita não gira: a arma está nela)

            MaoEsquerdaNaArma(jeito, boca);
        }

        // a mão esquerda presa na arma: onde o clipe a pôs, escorregada para trás e girada em volta do cano (o rifle e as longas),
        // ou abraçando a direita (a pistola)
        void MaoEsquerdaNaArma(JeitoDaPegada jeito, Transform boca)
        {
            Vector3 pulsoE; Quaternion giroE;
            if (jeito.abracar)
            {
                // (08/12/2026) onde o Pedro pôs a mão na pose da pistola (JogadorRede.PoseDaPistola.cs)
                AbracoAgora(out var abracoPosicao, out var abracoGiro);
                pulsoE = _pegadaD.mao.TransformPoint(abracoPosicao);
                giroE = _pegadaD.mao.rotation * abracoGiro;
            }
            else
            {
                pulsoE = boca.TransformPoint(_maoPresa);
                giroE = boca.rotation * _giroPreso;
                Vector3 cano = -boca.up;
                pulsoE -= cano * jeito.deslizar;
                if (Mathf.Abs(jeito.rolar) > 0.01f)
                {
                    // o giro em volta da linha do cano, para o lado esquerdo do corpo
                    Vector3 linha = boca.position;
                    var gira = Quaternion.AngleAxis(jeito.rolar, cano);
                    var giraOutro = Quaternion.AngleAxis(-jeito.rolar, cano);
                    Vector3 a = linha + gira * (pulsoE - linha), b = linha + giraOutro * (pulsoE - linha);
                    if (Vector3.Dot(b - a, transform.right) < 0f) { gira = giraOutro; a = b; }
                    pulsoE = a;
                    giroE = gira * giroE;
                }
            }
            if (_pegadaUsada < 0.999f)
            {
                pulsoE = Vector3.Lerp(_pegadaE.mao.position, pulsoE, _pegadaUsada);
                giroE = Quaternion.Slerp(_pegadaE.mao.rotation, giroE, _pegadaUsada);
            }
            Braco(_pegadaE, true, pulsoE, giroE, jeito.viradoEsquerdo, jeito.pulsoMaximo, jeito.pesoEsquerdo);
        }

        // no LateUpdate, DEPOIS da arma na mira: o coice. A arma recua e o cano sobe, girando em volta do cotovelo direito (o
        // antebraço e a mão vão juntos: o pulso fica firme), e a mão esquerda vai junto, presa na arma
        void CoiceEmTerceira()
        {
            if (_bocaAgora == null || _pegadaUsada <= 0.001f || _pegadaD == null || !_pegadaD.Valido) return;
            float coice = Coice() * _pegadaUsada;
            if (coice <= 0f) return;
            var jeito = _jeitoAgora;
            Vector3 cano = -_bocaAgora.up;
            Vector3 pulsoD = _pegadaD.mao.position;
            Quaternion giroD = _pegadaD.mao.rotation;
            Vector3 eixo = Vector3.Cross(cano, Vector3.up);
            if (eixo.sqrMagnitude > 1e-6f)
            {
                var sobe = Quaternion.AngleAxis(-jeito.coiceSubida * coice, eixo.normalized);
                Vector3 pivo = _pegadaD.cotovelo.position;
                pulsoD = pivo + sobe * (pulsoD - pivo);
                giroD = sobe * giroD;
            }
            pulsoD -= cano * jeito.coiceRecuo * coice;
            Braco(_pegadaD, false, pulsoD, giroD, jeito.viradoDireito, 0f, jeito.pesoDireito);
            MaoEsquerdaNaArma(jeito, _bocaAgora);
        }

        // o quanto a mão (no pulso e no giro dados) anda, no corpo, para o braço ficar melhor: uma grade de lugares em volta (3 de
        // lado, 5 para cima e para baixo, 5 para a frente e para trás), cada um com o melhor cotovelo, e o que andar custa
        Vector3 AjusteDoPulso(BracoDaPegada b, bool esquerdo, Vector3 pulso, Quaternion giro, float virado, float peso, float maximo)
        {
            if (maximo <= 0f) return Vector3.zero;
            Vector3 s = b.ombro.position;
            float l1 = (b.cotovelo.position - s).magnitude, l2 = (b.mao.position - b.cotovelo.position).magnitude;
            Vector3 dedos = giro * (Quaternion.Inverse(b.mao.rotation) * (b.medio.position - b.mao.position));
            if (dedos.sqrMagnitude < 1e-8f || l1 < 1e-4f || l2 < 1e-4f) return Vector3.zero;
            dedos.Normalize();
            Vector3 quero = QueroDoCotovelo(esquerdo, virado);
            Vector3 melhor = Vector3.zero; float menor = float.MaxValue;
            float doEscolhido = float.MaxValue;
            bool folga = !CotoveloSemMemoriaNoTeste && _temAjusteEscolhido;
            for (int x = -1; x <= 1; x++)
                for (int y = -2; y <= 2; y++)
                    for (int z = -2; z <= 2; z++)
                    {
                        Vector3 noCorpo = new Vector3(x * maximo * 0.5f, y * maximo * 0.5f, z * maximo * 0.5f);
                        if (noCorpo.sqrMagnitude > maximo * maximo * 1.01f) continue;
                        Vector3 p = pulso + transform.TransformVector(noCorpo);
                        MelhorCotovelo(s, p, l1, l2, dedos, quero, b.cotovelo.position, peso, out float custo);
                        custo += noCorpo.magnitude * AndarCusta;
                        if (folga && (noCorpo - _ajusteEscolhido).sqrMagnitude < 1e-6f) doEscolhido = custo;
                        if (custo < menor) { menor = custo; melhor = noCorpo; }
                    }
            // o de antes fica, se o novo não for melhor pela folga
            if (folga && doEscolhido < float.MaxValue && menor > doEscolhido - AjusteFolga) melhor = _ajusteEscolhido;
            _ajusteEscolhido = melhor; _temAjusteEscolhido = true;
            return melhor;
        }

        // para onde o cotovelo deve apontar: para baixo, girado para fora
        Vector3 QueroDoCotovelo(bool esquerdo, float virado)
        {
            Vector3 fora = esquerdo ? -transform.right : transform.right;
            float v = virado * Mathf.Deg2Rad;
            return -transform.up * Mathf.Cos(v) + fora * Mathf.Sin(v);
        }

        // (08/12/2026) 'naVolta': sem olhar a recarga e a corrida (a pose das armas volta junto com a saída delas,
        // JogadorRede.PoseDasArmas.cs, VoltaDaPose)
        bool QuerArmaNaMao(out TipoDeArma tipo, bool naVolta = false)
        {
            tipo = TipoDeArma.Pistola;
            if (PegadaDesligadaNoTeste) return false;
            if (Inventario == null || bocasCorpo == null || _naMaoEscondida || animadorCorpo == null) return false;
            var item = Inventario.NaMao;
            if (!Itens.EhArma(item) || Inventario.CarregandoPneu) return false;
            if (Passageiro != null && Passageiro.NoCarro) return false;
            if (SentadoNoChao.Value || Morto || (Vida != null && Vida.Caido.Value)) return false;
            if (!naVolta && (Recarregando() || NoCorrerComArma())) return false;   // (08/12/2026: a corrida com a submetralhadora)
            tipo = Itens.Arma(item);
            if (GolpeDoMixamo.Ligado && PegadaDoMixamo.Usa(tipo)) return false;   // (o teste do F1 cuida dos braços)
            int a = (int)tipo;
            return a >= 0 && a < bocasCorpo.Length && bocasCorpo[a] != null && bocasCorpo[a].gameObject.activeInHierarchy;
        }

        bool OssosDaPegada()
        {
            if (_corpoDaPegada != animadorCorpo || _pegadaE == null)
            {
                _corpoDaPegada = animadorCorpo;
                _pegadaE = new BracoDaPegada(); _pegadaD = new BracoDaPegada();
                foreach (var t in animadorCorpo.GetComponentsInChildren<Transform>(true))
                {
                    var b = t.name.EndsWith(".L") ? _pegadaE : t.name.EndsWith(".R") ? _pegadaD : null;
                    if (b == null) continue;
                    if (t.name.StartsWith("upper_arm.")) b.ombro = t;
                    else if (t.name.StartsWith("forearm.")) b.cotovelo = t;
                    else if (t.name.StartsWith("hand.")) b.mao = t;
                    else if (t.name.StartsWith("middle1.")) b.medio = t;
                }
            }
            return _pegadaE.Valido && _pegadaD.Valido;
        }

        // a camada dos braços no clipe do tiro
        bool NoTiro()
        {
            if (!animadorCorpo.isActiveAndEnabled || _camadaDosBracos < 0) return false;
            if (animadorCorpo.GetCurrentAnimatorStateInfo(_camadaDosBracos).shortNameHash == AtirarId) return true;
            return animadorCorpo.IsInTransition(_camadaDosBracos) && animadorCorpo.GetNextAnimatorStateInfo(_camadaDosBracos).shortNameHash == AtirarId;
        }

        // o coice de agora (0 a 1): sobe em CoiceSobe e volta em CoiceVolta
        float Coice()
        {
            float t = Time.time - UltimoAtaque;
            if (t < 0f || t > CoiceSobe + CoiceVolta) return 0f;
            if (t < CoiceSobe) return t / CoiceSobe;
            float v = 1f - (t - CoiceSobe) / CoiceVolta;
            return v * v;
        }

        // um braço até o pulso e o giro dados: o cotovelo no lugar do pulso mais reto, puxado para onde o jeito pede; com
        // pulsoMaximo > 0, a mão gira para a linha do antebraço (em volta da palma) o que passar dele
        void Braco(BracoDaPegada b, bool esquerdo, Vector3 pulso, Quaternion giro, float virado, float pulsoMaximo, float peso)
        {
            Vector3 s = b.ombro.position;
            float l1 = (b.cotovelo.position - s).magnitude, l2 = (b.mao.position - b.cotovelo.position).magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            // os dedos (do pulso ao dedo do meio) no giro pedido
            Vector3 dedosLocal = Quaternion.Inverse(b.mao.rotation) * (b.medio.position - b.mao.position);
            float palmo = dedosLocal.magnitude;
            Vector3 quero = QueroDoCotovelo(esquerdo, virado);
            Vector3 cotovelo = Vector3.zero;
            for (int passo = 0; passo < 2; passo++)
            {
                Vector3 dedos = giro * dedosLocal / Mathf.Max(palmo, 1e-4f);
                cotovelo = MelhorCotovelo(s, pulso, l1, l2, dedos, quero, b.cotovelo.position, peso, out _, !CotoveloSemMemoriaNoTeste);
                if (pulsoMaximo <= 0f) break;
                Vector3 ante = (pulso - cotovelo).normalized;
                float dobra = Vector3.Angle(ante, dedos);
                if (dobra <= pulsoMaximo) break;
                // a mão gira para o antebraço, em volta do meio da palma (a palma fica na arma)
                Vector3 eixo = Vector3.Cross(dedos, ante);
                if (eixo.sqrMagnitude < 1e-8f) break;
                // (08/12/2026) com a pegada pela metade (entrando e saindo do repouso do rifle), o giro também: sem a mão dar um
                // tranco no quadro em que a pegada some
                var gira = Quaternion.AngleAxis((dobra - pulsoMaximo) * 0.6f * _pegadaUsada, eixo.normalized);
                Vector3 palma = pulso + dedos * palmo * 0.5f;
                pulso = palma + gira * (pulso - palma);
                giro = gira * giro;
            }
            if (!CotoveloSemMemoriaNoTeste) cotovelo = CotoveloAosPoucos(b, s, pulso, cotovelo);
            // (08/12/2026) com a pegada pela metade (o repouso do rifle, a recarga), o cotovelo vai aos poucos do lugar da animação
            // para o escolhido, junto com a mão: sem pular para o lugar novo no primeiro quadro da mira, nem de volta no último
            if (_pegadaUsada < 0.999f) cotovelo = Vector3.Lerp(b.cotovelo.position, cotovelo, _pegadaUsada);
            DoisOssosAte(b.ombro, b.cotovelo, b.mao, pulso, cotovelo);
            TorcerAntebraco(b.cotovelo, b.mao, giro);
            b.mao.rotation = giro;
        }

        // (08/12/2026) o cotovelo gira em volta da linha ombro-pulso só uma parte do que falta até o lugar novo, a partir de onde
        // ele estava no quadro passado (guardado no osso acima do ombro, que anda junto com o peito). O pulso continua no lugar.
        // Chamado duas vezes no mesmo quadro (a pegada e o coice), as duas partem do quadro passado
        static Vector3 CotoveloAosPoucos(BracoDaPegada b, Vector3 s, Vector3 pulso, Vector3 cotovelo)
        {
            Transform acima = b.ombro.parent != null ? b.ombro.parent : b.ombro;
            int agora = Time.frameCount;
            if (b.quadro != agora)
            {
                // um quadro novo: o de agora vira o de antes (só se foi feito no quadro logo antes deste)
                b.temAntes = b.quadro == agora - 1;
                b.cotoveloAntes = b.cotoveloAgora;
                b.quadro = agora;
            }
            Vector3 eixo = pulso - s;
            if (eixo.sqrMagnitude < 1e-8f) return cotovelo;
            eixo.Normalize();
            Vector3 lado = Vector3.ProjectOnPlane(cotovelo - s, eixo);
            if (lado.sqrMagnitude < 1e-10f) return cotovelo;
            Vector3 final = cotovelo;
            if (b.temAntes)
            {
                Vector3 antes = Vector3.ProjectOnPlane(acima.TransformDirection(b.cotoveloAntes), eixo);
                if (antes.sqrMagnitude > 1e-8f)
                {
                    float falta = Vector3.SignedAngle(antes, lado, eixo);
                    float anda = falta * (1f - Mathf.Exp(-CotoveloRapidez * Time.deltaTime));
                    Vector3 novo = Quaternion.AngleAxis(anda - falta, eixo) * lado;
                    final = cotovelo - lado + novo;
                    lado = novo;
                }
            }
            b.cotoveloAgora = acima.InverseTransformDirection(lado.normalized);
            return final;
        }

        // o lugar do cotovelo no círculo (o ombro e o pulso parados) que junta o pulso mais reto e o "para onde" pedido
        static Vector3 MelhorCotovelo(Vector3 s, Vector3 pulso, float l1, float l2, Vector3 dedos, Vector3 quero, Vector3 agora, float peso, out float menor, bool fino = false)
        {
            Vector3 para = pulso - s;
            float d = Mathf.Clamp(para.magnitude, Mathf.Abs(l1 - l2) + 0.01f, l1 + l2 - 0.002f);
            Vector3 dir = para.normalized;
            float x = (l1 * l1 - l2 * l2 + d * d) / (2f * d);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            Vector3 meio = s + dir * x;
            Vector3 q = Vector3.ProjectOnPlane(quero, dir);
            // (08/12/2026) com o passo fino, a volta começa do lugar pedido, que anda junto com o corpo, e não do cotovelo da
            // animação, que balança com o passo: os 36 lugares eram outros a cada quadro, e o melhor pulava de 10 em 10 graus
            Vector3 a0 = !CotoveloSemMemoriaNoTeste && q.sqrMagnitude > 1e-8f ? q : Vector3.ProjectOnPlane(agora - meio, dir);
            menor = 0f;
            if (a0.sqrMagnitude < 1e-8f) a0 = q;
            if (a0.sqrMagnitude < 1e-8f) return meio;
            a0.Normalize();
            Vector3 melhor = a0; menor = float.MaxValue;
            float melhorGrau = 0f;
            for (int i = 0; i < 36; i++)
            {
                float c = CustoDoCotovelo(i * 10f, dir, a0, meio, h, pulso, dedos, q, peso, out Vector3 p);
                if (c < menor) { menor = c; melhor = p; melhorGrau = i * 10f; }
            }
            if (fino)
            {
                // o passo fino: de grau em grau em volta do melhor, e a parábola nos três do fundo (sem degraus)
                float g0 = melhorGrau, c0 = menor;
                for (int j = -9; j <= 9; j++)
                {
                    if (j == 0) continue;
                    float c = CustoDoCotovelo(melhorGrau + j, dir, a0, meio, h, pulso, dedos, q, peso, out _);
                    if (c < c0) { c0 = c; g0 = melhorGrau + j; }
                }
                float ca = CustoDoCotovelo(g0 - 1f, dir, a0, meio, h, pulso, dedos, q, peso, out _);
                float cb = CustoDoCotovelo(g0 + 1f, dir, a0, meio, h, pulso, dedos, q, peso, out _);
                float curva = ca - 2f * c0 + cb;
                float meioPasso = curva > 1e-5f ? Mathf.Clamp(0.5f * (ca - cb) / curva, -1f, 1f) : 0f;
                menor = CustoDoCotovelo(g0 + meioPasso, dir, a0, meio, h, pulso, dedos, q, peso, out melhor);
            }
            return meio + melhor * h;
        }

        // o custo do cotovelo girado "graus" na volta (a partir de a0): o pulso torto e o longe do lugar pedido
        static float CustoDoCotovelo(float graus, Vector3 dir, Vector3 a0, Vector3 meio, float h, Vector3 pulso, Vector3 dedos, Vector3 q, float peso, out Vector3 p)
        {
            p = Quaternion.AngleAxis(graus, dir) * a0;
            Vector3 e = meio + p * h;
            float pulsoTorto = Vector3.Angle(pulso - e, dedos);
            float longe = q.sqrMagnitude > 1e-8f ? Vector3.Angle(p, q) : 0f;
            // longe do lugar pedido custa por grau, e muito mais depois de ForaDoLugar (o cotovelo para cima ou para dentro)
            return pulsoTorto + peso * longe + Mathf.Max(0f, longe - ForaDoLugar) * ForaDoLugarCusta;
        }

        // o braço (a), o antebraço (b) e a mão (c): o cotovelo no lugar dado e a mão no pulso
        static void DoisOssosAte(Transform a, Transform b, Transform c, Vector3 pulso, Vector3 cotovelo)
        {
            Vector3 pa = a.position;
            a.rotation = Quaternion.FromToRotation(b.position - pa, cotovelo - pa) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, pulso - b.position) * b.rotation;
        }

        // o antebraço gira em volta dele mesmo metade do que falta para a mão (o pulso não torce como um pano)
        static void TorcerAntebraco(Transform antebraco, Transform mao, Quaternion quero)
        {
            Vector3 eixo = mao.position - antebraco.position;
            if (eixo.sqrMagnitude < 1e-8f) return;
            eixo.Normalize();
            Vector3 agora = Vector3.ProjectOnPlane(mao.rotation * Vector3.forward, eixo);
            Vector3 depois = Vector3.ProjectOnPlane(quero * Vector3.forward, eixo);
            if (agora.sqrMagnitude < 1e-6f || depois.sqrMagnitude < 1e-6f) return;
            float angulo = Mathf.Clamp(Vector3.SignedAngle(agora, depois, eixo) * 0.5f, -80f, 80f);
            antebraco.rotation = Quaternion.AngleAxis(angulo, eixo) * antebraco.rotation;
        }
    }
}
