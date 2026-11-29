using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.Vehicles;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O motorista NPC (28/11/2026, a etapa 2 do Docs/26-O-Ataque-dos-Rebeldes.md: "os NPCs dirigindo... uma espécie de
    /// perseguição"). Só no anfitrião, no carro que ele dirige (Carro.Npc.cs). A cada passo da física:
    ///  - <b>o rumo</b>: segue o <see cref="rastro"/> (os pontos por onde o alvo passou: a caminhonete; ou uma rota),
    ///    mirando um ponto à frente nele (mais longe quanto mais rápido); perto do alvo e vendo-o (25 m), vai direto nele;
    ///    sem rastro, reto no alvo;
    ///  - <b>a velocidade</b>: freia antes das curvas do rastro, só o que precisa para chegar na de cada uma (a esquina a 9,5
    ///    m/s, a volta a 6; <see cref="VelocidadeNaCurva"/>), corre mais longe do alvo que foge (até <see cref="LimiteParaAlcancar"/>) e
    ///    guarda a <see cref="folga"/> do alvo (chegando nela, anda na velocidade dele; mais perto, para);
    ///  - <b>o desvio</b> (29/11/2026): uma caixa da largura do carro varrida à frente (até 34 m, mais longe quanto mais
    ///    rápido; <see cref="MeiaCaixaDoDesvio"/>): vira para o lado mais livre e freia pelo que ainda dá para parar. O carro que
    ///    anda à frente, para o mesmo lado, não é parede: ele segue atrás, a <see cref="AtrasDoOutroCarro"/>;
    ///  - <b>preso</b>: querendo andar e parado há 2,2 s (bateu numa coisa), dá ré 1,6 s com o volante para o outro lado.
    ///    Depois de 3 vezes seguidas, <see cref="Desistiu"/> (quem cuida dele manda a turma descer).
    /// Sem o <see cref="motorista"/> (morto, ou fora do volante), o carro fica freado. Sem <see cref="ativo"/>, o motor
    /// ligado e o freio de mão puxado (esperando).
    /// </summary>
    public class MotoristaNpc : MonoBehaviour
    {
        public Carro carro;
        [Tooltip("Quem está no volante (null: o carro dirige sozinho, só nos testes).")]
        public Sobrevivente motorista;
        [Tooltip("Os pontos por onde o alvo passou (ou a rota), no mundo, na ordem.")]
        public List<Vector3> rastro = new List<Vector3>();
        [Tooltip("Onde está o alvo (null: o fim do rastro).")]
        public System.Func<Vector3> alvo;
        [Tooltip("A velocidade do alvo (m/s).")]
        public System.Func<float> velocidadeDoAlvo;
        [Tooltip("A distância do alvo que ele guarda (m).")]
        public float folga = 12f;
        [Tooltip("A velocidade máxima (m/s), na reta.")]
        public float velocidadeMaxima = 19f;
        [Tooltip("O carro do alvo: os raios do desvio não contam com ele (eles querem chegar nele).")]
        public Carro ignorar;
        public bool ativo;
        /// <summary>
        /// (28/11/2026, a etapa 4 do Docs/26) A investida: com ela, ele vai reto nesse ponto, acelerando e sem desviar (o
        /// Brutamonte na beira da rua: o motorista, de olho na caminhonete, vai em cima dele). Null: segue o alvo, como sempre.
        /// </summary>
        public System.Func<Vector3> investida;

        static readonly RaycastHit[] _toques = new RaycastHit[16];
        // (29/11/2026, o bug 189: e os bichos, que antes ele não via; o pequeno e o médio ele ignora, o carro passa por eles)
        const int MascaraDoDesvio = 1 | (1 << Carro.CamadaVeiculo) | (1 << Fauna.ModelosDosBichos.Camada);

        int _indice;
        float _presoDesde = -1f, _reAte = -1f, _sinalDaRe = 1f, _paradoDesde = -1f;
        int _vezesPreso;

        /// <summary>Preso 3 vezes seguidas (sem conseguir sair batendo e dando ré).</summary>
        public bool Desistiu => _vezesPreso >= 3;
        /// <summary>Há quanto tempo o carro está quase parado (s; 0 andando).</summary>
        public float ParadoHa => _paradoDesde < 0f ? 0f : Time.time - _paradoDesde;
        /// <summary>O ponto do rastro em que ele está (para os testes).</summary>
        public int Indice => _indice;
        /// <summary>O último comando (para os testes): o acelerador e o volante.</summary>
        public float UltimoAcelerar { get; private set; }
        public float UltimoVirar { get; private set; }
        /// <summary>(29/11/2026, para os testes) A última conta: a velocidade que ele quis (m/s), a que as curvas à frente
        /// deixavam, o ângulo até o ponto que ele mira (graus) e o quanto estava livre à frente (m).</summary>
        public float UltimaVelocidadeQuerida { get; private set; }
        public float UltimaDasCurvas { get; private set; }
        public float UltimoAngulo { get; private set; }
        public float UltimoLivre { get; private set; }

        static Vector3 Plano(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static float Horizontal(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        bool MotoristaNoVolante =>
            motorista == null || (motorista.IsSpawned && !motorista.Morto && motorista.NoBanco && motorista.LugarNoBanco == 0 && motorista.CarroDoBanco == carro);

        void FixedUpdate()
        {
            if (carro == null || !carro.IsSpawned || !carro.IsServer) return;
            if (!MotoristaNoVolante)
            {
                if (carro.MotoristaNpc) carro.LigarMotoristaNpc(false);
                return;
            }
            if (!carro.MotoristaNpc) carro.LigarMotoristaNpc(true);
            float v = carro.VelocidadeParaFrente;
            if (Mathf.Abs(v) < 1f) { if (_paradoDesde < 0f) _paradoDesde = Time.time; }
            else _paradoDesde = -1f;
            if (!ativo)
            {
                Fase = Manobra.Seguindo;   // (28/11/2026: parado, a manobra acaba)
                Mandar(0f, 0f, true);
                return;
            }
            var pos = carro.transform.position;
            var frente = Plano(carro.transform.forward);
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            frente.Normalize();
            // (28/11/2026, a etapa 4) a investida: reto no ponto, acelerando, sem frear nem desviar
            if (investida != null)
            {
                Fase = Manobra.Seguindo;
                var paraOPonto = Plano(investida() - pos);
                float noPonto = paraOPonto.sqrMagnitude > 0.01f ? Vector3.SignedAngle(frente, paraOPonto, Vector3.up) : 0f;
                Mandar(v < velocidadeMaxima ? 1f : 0.2f, Mathf.Clamp(noPonto / 18f, -1f, 1f), false);
                return;
            }
            Vector3 alvoAgora = alvo != null ? alvo() : rastro.Count > 0 ? rastro[rastro.Count - 1] : pos;
            float dAlvo = Horizontal(alvoAgora - pos);
            // (28/11/2026, a etapa 3) passando na frente do alvo: a manobra manda
            if (Fase != Manobra.Seguindo && alvo != null && frenteDoAlvo != null)
            {
                Manobrar(pos, frente, alvoAgora, v);
                return;
            }

            // o ponto do rastro em que ele está: os que já ficaram para trás (ou bem perto) saem
            while (_indice < rastro.Count - 1)
            {
                var p = rastro[_indice];
                float d = Horizontal(p - pos);
                if (d < 6f || (Vector3.Dot(Plano(p - pos), frente) < 0f && d < 14f)) _indice++;
                else break;
            }
            // (empurrado para longe do rastro: o ponto mais perto entre os próximos)
            if (_indice < rastro.Count && Horizontal(rastro[_indice] - pos) > 30f)
            {
                float melhor = float.MaxValue;
                int achou = _indice;
                for (int k = _indice; k < Mathf.Min(rastro.Count, _indice + 60); k++)
                {
                    float d = Horizontal(rastro[k] - pos);
                    if (d < melhor) { melhor = d; achou = k; }
                }
                _indice = achou;
            }

            // o ponto que ele mira: à frente no rastro (mais longe quanto mais rápido); vendo o alvo perto, ele
            Vector3 meta = alvoAgora;
            bool direto = alvo != null && dAlvo < 25f && VeOAlvo(pos, alvoAgora);
            if (!direto && _indice < rastro.Count)
            {
                float olhar = Mathf.Clamp(7f + Mathf.Abs(v) * 0.6f, 7f, 22f);
                meta = rastro[_indice];
                float acumulado = Horizontal(meta - pos);
                for (int k = _indice + 1; k < rastro.Count && acumulado < olhar; k++)
                {
                    // (29/11/2026, a rodada 9 do teste: a 80 km/h, mirando 20 m à frente, ele cortava reto por cima do que a
                    // caminhonete tinha contornado, e batia) passados 7 m, o ponto mais longe cujo caminho até ele não sai
                    // mais de 1,5 m da linha reta
                    if (acumulado >= 7f && ForaDaLinha(pos, _indice, k) > 1.5f) break;
                    acumulado += Horizontal(rastro[k] - rastro[k - 1]);
                    meta = rastro[k];
                }
            }
            var para = Plano(meta - pos);
            float angulo = para.sqrMagnitude > 0.01f ? Vector3.SignedAngle(frente, para, Vector3.up) : 0f;
            float virar = Mathf.Clamp(angulo / 28f, -1f, 1f);

            // a velocidade: freia antes das curvas, e guarda a folga do alvo. (29/11/2026, a pedido: "os carros estão muito longe,
            // parece que não alcançam a gente") Longe do alvo, ele corre mais (VelocidadeParaAlcancar), em todo o caminho; e,
            // desde a rodada 8 do teste (a curva freava até 6 m/s desde uns 40 m antes, e o carro passava as esquinas a uns 26
            // km/h, enquanto a caminhonete passava a 40 ou 50), a freada de verdade: cada ponto do rastro à frente tem a
            // velocidade que a curva dele aguenta, e ele só freia o que precisa para chegar nela
            float vQuer = VelocidadeParaAlcancar(dAlvo);
            UltimaDasCurvas = direto ? vQuer : VelocidadeAntesDasCurvas(_indice, pos, frente, vQuer);
            UltimoAngulo = angulo;
            float vMeta = Mathf.Min(VelocidadeNaCurva(Mathf.Abs(angulo), vQuer), UltimaDasCurvas);
            if (alvo != null)
            {
                float vAlvo = velocidadeDoAlvo != null ? Mathf.Max(0f, velocidadeDoAlvo()) : 0f;
                if (dAlvo < folga) vMeta = Mathf.Min(vMeta, Mathf.Max(0f, vAlvo - 1f) * Mathf.InverseLerp(folga * 0.5f, folga, dAlvo));
                else if (dAlvo < folga * 2.5f) vMeta = Mathf.Min(vMeta, vAlvo + (dAlvo - folga) * 0.8f + 2f);
                // (28/11/2026, a etapa 3: o carro chegava rápido demais na caminhonete parada e batia nela) a velocidade que
                // ainda dá para parar antes da folga, freando a uns 4,5 m/s²
                vMeta = Mathf.Min(vMeta, vAlvo + Mathf.Sqrt(2f * 4.5f * Mathf.Max(0f, dAlvo - folga * 0.8f)));
            }
            Dirigir(pos, frente, angulo, virar, vMeta, v, ignorar);
        }

        /// <summary>
        /// (29/11/2026) A velocidade para alcançar o alvo que foge: a do alvo mais até 9 m/s (a toda a 60 m ou mais; nada a 20
        /// m), no máximo <see cref="LimiteParaAlcancar"/>. Sem alvo (a rota do teste), a máxima de sempre.
        /// </summary>
        float VelocidadeParaAlcancar(float dAlvo)
        {
            if (alvo == null || velocidadeDoAlvo == null) return velocidadeMaxima;
            float vAlvo = Mathf.Max(0f, velocidadeDoAlvo());
            return Mathf.Min(LimiteParaAlcancar, Mathf.Max(velocidadeMaxima, vAlvo + 9f * Mathf.InverseLerp(20f, 60f, dAlvo)));
        }

        /// <summary>O máximo que ele corre para alcançar o alvo (m/s; 28 = 100 km/h).</summary>
        public float LimiteParaAlcancar = 28f;

        // o volante, o acelerador, o desvio e a ré, para o ângulo do ponto que ele mira e a velocidade que ele quer
        void Dirigir(Vector3 pos, Vector3 frente, float angulo, float virar, float vMeta, float v, Carro semDesviarDe)
        {
            // (28/11/2026, o teste: os carros paravam no primeiro obstáculo) o desvio: três raios na altura do para-choque, para
            // onde ele quer ir e 28° para cada lado; o do meio batendo, vira para o lado mais livre e freia conforme a
            // distância
            // (29/11/2026, a rodada 9: a 80 km/h, 26 m não davam para frear nem desviar) mais longe quanto mais rápido, até 34 m
            float alcance = Mathf.Clamp(5f + Mathf.Abs(v) * 1.4f, 5f, 34f);
            var querIr = Quaternion.AngleAxis(Mathf.Clamp(angulo, -35f, 35f), Vector3.up) * frente;
            _naFrenteA = float.MaxValue;
            float noMeio = Livre(pos, frente, querIr, alcance, semDesviarDe, true);
            if (noMeio < alcance)
            {
                float esquerda = Livre(pos, frente, Quaternion.AngleAxis(-28f, Vector3.up) * querIr, alcance, semDesviarDe);
                float direita = Livre(pos, frente, Quaternion.AngleAxis(28f, Vector3.up) * querIr, alcance, semDesviarDe);
                float aperto = 1f - noMeio / alcance;
                virar = Mathf.Clamp(virar + (direita >= esquerda ? 1f : -1f) * aperto * 1.2f, -1f, 1f);
                vMeta = noMeio < 4f ? Mathf.Min(vMeta, 2.5f) : Mathf.Min(vMeta, Mathf.Lerp(3f, vMeta, noMeio / alcance));
                // (29/11/2026) e no máximo o que ainda dá para frear até uns 3 m da coisa, a 6 m/s²
                vMeta = Mathf.Min(vMeta, Mathf.Max(2.5f, Mathf.Sqrt(2f * 6f * Mathf.Max(0f, noMeio - 3f))));
            }
            // (29/11/2026, o bug 189) o carro andando à frente, para o mesmo lado (a outra perua dos rebeldes): segue atrás dele,
            // a AtrasDoOutroCarro mais TempoAtrasDoOutroCarro da velocidade, freando a 5 m/s² para chegar na velocidade dele
            // (mais perto, mais devagar que ele)
            if (_naFrenteA < alcance)
            {
                float guardar = AtrasDoOutroCarro + Mathf.Abs(v) * TempoAtrasDoOutroCarro;
                float sobra = _naFrenteA - guardar;
                vMeta = Mathf.Min(vMeta, sobra > 0f ? _naFrenteVai + Mathf.Sqrt(2f * 5f * sobra)
                                                    : _naFrenteVai * Mathf.Clamp01(_naFrenteA / guardar));
            }
            UltimaVelocidadeQuerida = vMeta;
            UltimoLivre = noMeio;
            float acelerar;
            if (vMeta < 0.5f && Mathf.Abs(v) < 1f) acelerar = 0f;   // (parado: o freio-motor segura)
            else if (v < vMeta - 0.5f) acelerar = Mathf.Clamp01(0.35f + (vMeta - v) * 0.25f);
            else if (v > vMeta + 1.5f) acelerar = -Mathf.Clamp01((v - vMeta) * 0.25f);
            else acelerar = 0.15f;

            // preso: querendo andar e parado há 2,2 s, ré com o volante para o outro lado. (28/11/2026) O alvo para trás
            // (mais de 115°), devagar: a manobra de ré, o nariz girando para ele (sem contar como preso)
            float agora = Time.time;
            if (agora >= _reAte && Mathf.Abs(angulo) > 115f && Mathf.Abs(v) < 3f && vMeta > 1.5f)
            {
                _reAte = agora + 1.8f;
                _sinalDaRe = angulo >= 0f ? 1f : -1f;
            }
            if (agora < _reAte)
            {
                acelerar = -0.8f;
                virar = -_sinalDaRe;
            }
            else if (vMeta > 1.5f && Mathf.Abs(v) < 0.7f)
            {
                if (_presoDesde < 0f) _presoDesde = agora;
                if (agora - _presoDesde > 2.2f)
                {
                    _reAte = agora + 1.6f;
                    _sinalDaRe = virar >= 0f ? 1f : -1f;
                    _vezesPreso++;
                    _presoDesde = -1f;
                }
            }
            else
            {
                _presoDesde = -1f;
                if (Mathf.Abs(v) > 5f) _vezesPreso = 0;
            }
            Mandar(acelerar, virar, false);
        }

        void Mandar(float acelerar, float virar, bool freioDeMao)
        {
            UltimoAcelerar = acelerar;
            UltimoVirar = virar;
            carro.Comandar(acelerar, virar, freioDeMao);
        }

        // o quanto o rastro, do ponto 'primeiro' até antes do 'ate', sai da linha reta de 'de' até o 'ate' (m, no chão)
        float ForaDaLinha(Vector3 de, int primeiro, int ate)
        {
            var a = Plano(de);
            var ab = Plano(rastro[ate]) - a;
            float l2 = ab.sqrMagnitude, maior = 0f;
            for (int j = primeiro; j < ate; j++)
            {
                var p = Plano(rastro[j]);
                float t = l2 > 0.01f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2) : 0f;
                maior = Mathf.Max(maior, Horizontal(p - (a + ab * t)));
            }
            return maior;
        }

        /// <summary>
        /// (29/11/2026) No anfitrião: o carro foi posto em outro ponto do rastro (o carro dos rebeldes adiantado fora da vista,
        /// LakewoodNaCena.Perseguicao.cs): segue dali, sem o "preso" de antes.
        /// </summary>
        public void SeguirDe(int indice)
        {
            _indice = Mathf.Clamp(indice, 0, Mathf.Max(0, rastro.Count - 1));
            _presoDesde = -1f;
            _reAte = -1f;
            _paradoDesde = -1f;
            _vezesPreso = 0;
        }

        /// <summary>A freada antes das curvas (m/s²): a que ele usa para chegar na velocidade de cada curva do rastro.</summary>
        public const float FreadaNaCurva = 5f;

        /// <summary>
        /// (29/11/2026) A velocidade que uma curva aguenta, pelo quanto o rumo vira (graus): até 15°, a que ele quer; a esquina
        /// (90°), 9,5 m/s (34 km/h); a volta (150° ou mais), 6 m/s.
        /// </summary>
        public static float VelocidadeNaCurva(float giro, float vQuer)
        {
            if (giro <= 15f) return vQuer;
            float naCurva = giro <= 90f ? Mathf.Lerp(vQuer, 9.5f, Mathf.InverseLerp(15f, 90f, giro))
                                        : Mathf.Lerp(9.5f, 6f, Mathf.InverseLerp(90f, 150f, giro));
            return Mathf.Min(vQuer, naCurva);
        }

        // (29/11/2026) a velocidade de agora que ainda chega em cada curva do rastro à frente na velocidade dela, freando a
        // FreadaNaCurva: olha a distância de frear e mais 15 m; o rumo de cada trecho pega dois pontos (uns 5 m), para o
        // tremido do rastro de quem dirige não contar como curva. Antes, a maior virada nos próximos 30 a 40 m freava tudo de
        // uma vez, desde lá de trás
        float VelocidadeAntesDasCurvas(int de, Vector3 pos, Vector3 frente, float vQuer)
        {
            if (de < 0 || de >= rastro.Count) return vQuer;
            var rumo = Plano(frente);
            if (rumo.sqrMagnitude < 0.01f) return vQuer;
            float metros = Mathf.Max(30f, vQuer * vQuer / (2f * FreadaNaCurva) + 15f);
            float menor = vQuer, andou = Horizontal(rastro[de] - pos);
            for (int k = de; k + 1 < rastro.Count && andou < metros; k++)
            {
                var trecho = Plano(rastro[Mathf.Min(rastro.Count - 1, k + 2)] - rastro[k]);
                if (trecho.sqrMagnitude > 0.25f)
                {
                    float naCurva = VelocidadeNaCurva(Vector3.Angle(rumo, trecho), vQuer);
                    menor = Mathf.Min(menor, Mathf.Sqrt(naCurva * naCurva + 2f * FreadaNaCurva * andou));
                }
                andou += Horizontal(rastro[k + 1] - rastro[k]);
            }
            return menor;
        }

        /// <summary>
        /// (29/11/2026, o bug 189: o raio do desvio era um fio do meio do para-choque, e o carro tem quase 2 m de largura: o carro
        /// largado ou a barreira meio de lado passava fora do fio, e ele pegava com o canto a 70–80 km/h) a caixa que o desvio
        /// varre: 1,9 m de largura (a perua tem 1,72: na rodada 16 do teste, com 1,6, o canto da frente raspava nos carros
        /// largados), de 0,45 a 1,05 m do chão (o pivô do carro fica no chão): pega a lataria dos carros, as barreiras e os
        /// cones, e passa por cima do meio-fio e do asfalto.
        /// </summary>
        static readonly Vector3 MeiaCaixaDoDesvio = new Vector3(0.95f, 0.3f, 0.05f);
        /// <summary>
        /// (29/11/2026) A distância que ele guarda atrás do carro que anda à frente, para o mesmo lado: esta (m) mais
        /// <see cref="TempoAtrasDoOutroCarro"/> segundos da velocidade dele (a 72 km/h, 26 m; na rodada 16 do teste, com 8 m
        /// fixos, o de trás bateu a 73 km/h no da frente, que tinha acabado de bater).
        /// </summary>
        public const float AtrasDoOutroCarro = 8f, TempoAtrasDoOutroCarro = 0.9f;

        // (29/11/2026) o carro andando à frente, para o mesmo lado, que a caixa do meio achou: a distância e quanto ele anda
        // para lá (m, m/s)
        float _naFrenteA = float.MaxValue, _naFrenteVai;

        // quanto está livre (m) na direção, a partir do para-choque da frente: o cenário e os carros, menos ele mesmo, o carro
        // do alvo (seguindo; passando na frente dele, conta) e o chão (a rampa). (29/11/2026, o bug 189: a outra perua dos
        // rebeldes, andando à frente, era uma parede: o carro de trás freava forte e desviava para o lado, a 65 km/h) O carro
        // que anda para o mesmo lado (mais de 4 m/s) não é parede: ele não desvia dele; a caixa do meio ('doMeio') guarda a
        // distância e a velocidade dele, para seguir atrás (Dirigir)
        float Livre(Vector3 pos, Vector3 frente, Vector3 dir, float alcance, Carro semDesviarDe, bool doMeio = false)
        {
            // (a caixa na inclinação do carro: na subida, ela não nasce dentro do asfalto)
            var origem = pos + carro.transform.up * 0.75f + frente * 2.6f;
            int n = Physics.BoxCastNonAlloc(origem, MeiaCaixaDoDesvio, dir, _toques, Quaternion.LookRotation(dir, Vector3.up), alcance,
                                            MascaraDoDesvio, QueryTriggerInteraction.Ignore);
            float menor = alcance;
            for (int i = 0; i < n; i++)
            {
                var t = _toques[i];
                if (t.distance >= menor || t.normal.y > 0.65f) continue;
                // (o que já encosta na caixa no começo vem a 0 m, com a normal deitada: se for o chão embaixo dela, não conta)
                if (t.distance <= 0f && Physics.Raycast(origem + Vector3.up * 0.5f, Vector3.down, out var embaixo, 2.5f, 1, QueryTriggerInteraction.Ignore)
                    && embaixo.collider == t.collider) continue;
                if (t.collider.gameObject.layer == Fauna.ModelosDosBichos.Camada)
                {
                    var parte = t.collider.GetComponentInParent<Fauna.ParteDoBicho>();
                    var bicho = parte != null ? parte.bicho : t.collider.GetComponentInParent<Fauna.Bicho>();
                    if (bicho == null || bicho.Dados.comprimento * bicho.Escala < Carro.BichoQuePassa) continue;
                }
                var dele = t.collider.GetComponentInParent<Carro>();
                if (dele != null && (dele == carro || dele == semDesviarDe)) continue;
                if (dele != null)
                {
                    float vai = Vector3.Dot(dele.VelocidadeNoMundo, dir);
                    if (vai > 4f)
                    {
                        if (doMeio && t.distance < _naFrenteA) { _naFrenteA = t.distance; _naFrenteVai = vai; }
                        continue;
                    }
                }
                menor = t.distance;
            }
            return menor;
        }

        // ------------------------------------------------------------------ passar na frente (28/11/2026, a etapa 3)

        /// <summary>A manobra de passar na frente do alvo (para jogar os pregos na pista dele).</summary>
        public enum Manobra : byte
        {
            /// <summary>Atrás do alvo, no rastro dele.</summary>
            Seguindo,
            /// <summary>Pela outra mão, emparelhando e passando do alvo.</summary>
            Emparelhando,
            /// <summary>Já na frente: volta para a mão do alvo e abre distância (aí quem cuida dele joga os pregos).</summary>
            NaFrente,
            /// <summary>Depois dos pregos: sai para o lado e freia, até o alvo passar.</summary>
            Abrindo,
        }

        [Tooltip("Para onde o alvo está virado (para passar na frente dele); null: não passa.")]
        public System.Func<Vector3> frenteDoAlvo;

        /// <summary>A manobra agora.</summary>
        public Manobra Fase { get; private set; }
        /// <summary>Quanto ele está à frente do alvo (m, ao longo da frente dele; negativo: atrás), na manobra.</summary>
        public float AFrenteDoAlvo { get; private set; }
        /// <summary>Quanto ele está para o lado do alvo (m; positivo: à direita dele), na manobra.</summary>
        public float DeLadoDoAlvo { get; private set; }
        /// <summary>Há quanto tempo (s) ele está nesta fase da manobra.</summary>
        public float TempoNaFase => Time.time - _faseDesde;

        float _lado = -1f, _faseDesde, _faseAte;

        /// <summary>
        /// Começa a passar na frente do alvo pelo lado dado (-1 a esquerda dele, a outra mão; 1 a direita). False: já está
        /// numa manobra, ou sem como saber a frente do alvo.
        /// </summary>
        public bool Ultrapassar(float lado)
        {
            if (Fase != Manobra.Seguindo || alvo == null || frenteDoAlvo == null) return false;
            _lado = lado >= 0f ? 1f : -1f;
            MudarDeFase(Manobra.Emparelhando, 9f);
            return true;
        }

        /// <summary>Os pregos foram jogados: sai para o lado e deixa o alvo passar.</summary>
        public void Abrir()
        {
            if (Fase == Manobra.Emparelhando || Fase == Manobra.NaFrente) MudarDeFase(Manobra.Abrindo, 8f);
        }

        void MudarDeFase(Manobra fase, float limite)
        {
            Fase = fase;
            _faseDesde = Time.time;
            _faseAte = Time.time + limite;
        }

        // de volta ao rastro: o ponto mais perto entre os últimos (o alvo passou, e o rastro dele continuou)
        void VoltarASeguir(Vector3 pos)
        {
            Fase = Manobra.Seguindo;
            float melhor = float.MaxValue;
            int achou = _indice;
            for (int k = Mathf.Max(0, rastro.Count - 160); k < rastro.Count; k++)
            {
                float d = Horizontal(rastro[k] - pos);
                if (d < melhor) { melhor = d; achou = k; }
            }
            _indice = achou;
            _presoDesde = -1f;
        }

        // a manobra, no lugar do rastro: o ponto e a velocidade pela posição dele em relação ao alvo
        void Manobrar(Vector3 pos, Vector3 frente, Vector3 alvoAgora, float v)
        {
            float agora = Time.time;
            var f = Plano(frenteDoAlvo());
            if (f.sqrMagnitude < 0.01f) f = frente;
            f.Normalize();
            var r = Vector3.Cross(Vector3.up, f);
            var rel = Plano(pos - alvoAgora);
            float aFrente = Vector3.Dot(rel, f), deLado = Vector3.Dot(rel, r);
            AFrenteDoAlvo = aFrente;
            DeLadoDoAlvo = deLado;
            float vAlvo = velocidadeDoAlvo != null ? Mathf.Max(0f, velocidadeDoAlvo()) : 0f;
            float topo = velocidadeMaxima + 6f;
            if (agora > _faseAte)
            {
                // (não deu: o alvo rápido demais, ou a rua fechou) volta a seguir
                VoltarASeguir(pos);
                Mandar(0.3f, 0f, false);
                return;
            }
            Vector3 meta;
            float vMeta;
            switch (Fase)
            {
                case Manobra.Emparelhando:
                    // pela outra mão, até passar do alvo
                    meta = alvoAgora + f * Mathf.Max(aFrente + 14f, 10f) + r * (_lado * 3.4f);
                    vMeta = Mathf.Min(topo, vAlvo + 7f);
                    if (aFrente > 5f) MudarDeFase(Manobra.NaFrente, 9f);
                    break;
                case Manobra.NaFrente:
                    // de volta para a mão do alvo, na frente dele (só depois de 9 m à frente), abrindo distância
                    meta = alvoAgora + f * (aFrente + 16f) + r * (_lado * (aFrente > 9f ? 0.2f : 2.4f));
                    vMeta = Mathf.Min(topo, vAlvo + 6f);
                    break;
                default:
                    // para o lado e freando: o alvo passa
                    meta = alvoAgora + f * (aFrente + 12f) + r * (_lado * 4.6f);
                    vMeta = TempoNaFase < 1f ? vAlvo + 2f : Mathf.Max(2f, vAlvo * 0.3f);
                    if (aFrente < -8f) VoltarASeguir(pos);
                    break;
            }
            var para = Plano(meta - pos);
            float angulo = para.sqrMagnitude > 0.01f ? Vector3.SignedAngle(frente, para, Vector3.up) : 0f;
            float virar = Mathf.Clamp(angulo / 28f, -1f, 1f);
            // (passando na frente, o carro do alvo conta no desvio: não é para bater nele)
            UltimaDasCurvas = -1f;
            UltimoAngulo = angulo;
            Dirigir(pos, frente, angulo, virar, vMeta, v, null);
        }

        // nada do cenário entre ele e o alvo (a altura de quem dirige)
        static bool VeOAlvo(Vector3 de, Vector3 alvo) =>
            !Physics.Linecast(de + Vector3.up * 1.3f, alvo + Vector3.up * 1.3f, 1, QueryTriggerInteraction.Ignore);
    }
}
