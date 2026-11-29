using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Vehicles;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Pular a janela (28/10/2026, a pedido: "ao chegar perto da janela e apertar espaço ele vai pular por ela, se ela não
    /// estiver bloqueada"). No chão, de frente para uma janela (até 50° de lado) e perto dela, o Espaço pula por ela em vez
    /// do pulo de sempre (o <see cref="MovimentoPrimeiraPessoa"/> pergunta a <see cref="Tentar"/>).
    /// <para>
    /// A janela é achada pela física, em qualquer construção (<see cref="AcharJanela"/>): a parede na altura do joelho, a
    /// abertura na altura do peito, o peitoril (de 0,55 a 1,25 m do chão), o alto da abertura (uma janela tem; um muro
    /// não, e por cima dele não se pula), a passagem livre (uma caixa do tamanho do corpo encolhido atravessa a abertura:
    /// as tábuas, o compensado e o vidro inteiro têm colisão e bloqueiam; o vidro quebrado, não) e o chão do outro lado
    /// (até 1 m mais baixo ou 0,45 m mais alto, com lugar para a cápsula).
    /// </para>
    /// <para>
    /// O pulo é o estado Pular_Janela do controlador do corpo (pelo gatilho "Janela"), com o clipe do Mixamo desde
    /// 26/11/2026 (Pular_Janela_Mixamo; veja as constantes abaixo), feito no lugar: a raiz anda para a frente pelo caminho
    /// do quadril da animação, esticado para as mãos chegarem no peitoril, o corpo passar por cima dele e os pés pararem do
    /// outro lado onde a janela de verdade está, e sobe e desce com o peitoril e com o chão do outro lado. A câmera de primeira pessoa vai com a
    /// cabeça do corpo; os braços de primeira pessoa e o que está na mão somem. Os outros jogadores recebem o pulo pela
    /// rede (<see cref="JanelaRpc"/>) e tocam a mesma animação; a posição vem pelo NetworkTransform.
    /// </para>
    /// <para>
    /// Pular a cama (08/11/2026, a pedido: "Pular a cama (com animação igual da janela)"): sem janela na frente, de frente
    /// para o lado (ou o pé) de uma cama, o Espaço pula por cima dela com o mesmo pulo (<see cref="AcharCama"/>). Na
    /// colisão, o colchão é uma caixa baixa com a marca dele (<see cref="Mundo.MobiliaNova.Caixa"/>: só as camas de casal,
    /// de solteiro e de hospital; o beliche, a cama montada no chão e os outros móveis baixos não têm a marca e não se
    /// pulam), e a cabeceira, outra, na altura de antes. A mão vai na beira de cá do colchão, a raiz atravessa a largura da
    /// cama enquanto o corpo passa por cima e, da beira de lá, o pouso é o da janela.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(50)]   // depois do Animator e do JogadorRede, antes da câmera de terceira pessoa
    public class PuloDaJanela : NetworkBehaviour
    {
        // (26/11/2026, a pedido do Pedro: "A animação de pular a cama e janelas (as pernas estão bugadas e não fazem
        // sentido)") o pulo agora é o do Mixamo, "Jumping Over An Obstacle With 2 Hands Planted" (as duas mãos no obstáculo
        // e as pernas encolhidas por cima dele), passado para o esqueleto do jogador no Blender (Trabalho-Claude/retarget:
        // retarget.py) e feito no lugar: o clipe "Pular_Janela_Mixamo" do Personagem_PrincipalBloco_Mixamo.fbx, do quadro 5
        // do Mixamo (o pé sai do chão) ao 28 (já no chão do outro lado), a 30 quadros por segundo. Na animação de antes, as
        // coxas iam para trás no alto do pulo, com os joelhos atrás do quadril. O caminho do quadril para a frente, medido
        // no Blender (medir_pulo.py), é o que a raiz anda aqui, ajustado à janela de verdade (MoverRaiz)
        const float QuadrosPorSegundo = 30f;

        /// <summary>
        /// Um jeito de pular (28/11/2026, a pedido: "W + espaço a animação que já está hoje. Se shift + w + espaço a animação
        /// que vai fazer é aquela outra de corrida"): o clipe, o caminho do quadril para a frente (medido no retarget, em
        /// metros, a partir do primeiro quadro), os quadros das mãos no obstáculo, delas saindo, do pé no chão de lá e do fim,
        /// onde o quadril fica (das mãos à face da parede, do pouso à face de lá), a altura do obstáculo no clipe, até onde do
        /// fim do pulo vai depois da face de lá, quando o corpo sobe para o peitoril e quando desce, e de que distância da
        /// parede ele sai.
        /// </summary>
        public sealed class JeitoDoPulo
        {
            public byte valor;   // o "Pulo" do controlador do corpo
            public float[] frente;
            public int maos, maosSaindo, pouso, ultimo;
            public float quadrilNasMaos, quadrilNoPouso, peitoril, depois;
            public int subidaAte, descidaDe;
            public float distanciaMinima, distanciaMaxima;
            public float Duracao => ultimo / QuadrosPorSegundo;
        }

        /// <summary>
        /// Andando (o W): o de duas mãos (o "Jumping Over An Obstacle With 2 Hands Planted", do quadro 5 ao 28 do
        /// Mixamo): as mãos no obstáculo no 17, saindo no 20, o pé no chão de lá no 26. (Antes de 28/11/2026, também parado.)
        /// </summary>
        public static readonly JeitoDoPulo DuasMaos = new JeitoDoPulo
        {
            valor = 0,
            frente = new[]
            {
                0f, 0.09f, 0.17f, 0.25f, 0.34f, 0.46f, 0.58f, 0.70f, 0.81f, 0.93f, 1.05f, 1.18f,
                1.31f, 1.47f, 1.60f, 1.71f, 1.82f, 1.93f, 2.03f, 2.13f, 2.23f, 2.32f, 2.41f, 2.50f,
            },
            maos = 12, maosSaindo = 15, pouso = 21, ultimo = 23,
            // o quadril, com as mãos no peitoril: 23 cm depois da face da parede; no pouso: 74 cm depois da face de lá
            quadrilNasMaos = 0.23f, quadrilNoPouso = 0.74f, peitoril = 0.78f, depois = 0.92f,
            subidaAte = 7, descidaDe = 17, distanciaMinima = 0.25f, distanciaMaxima = 0.85f,
        };

        /// <summary>
        /// Correndo (o Shift + W; 28/11/2026): o de uma mão ("Jumping Over An Obstacle With 1 Hand", o Pular_Correndo_Mixamo,
        /// do quadro 8 ao 35 do Mixamo): a mão esquerda no obstáculo (a 76 cm) do 14 ao 21, o corpo passa de lado, o pé
        /// esquerdo no chão de lá no 26 e ele sai correndo. O quadril, com a mão no obstáculo, ainda está 29 cm antes da face
        /// da parede (a mão vai na frente, esticada); no pouso, 1,13 m depois da face de lá. O pulo acaba no quadro 30, já
        /// correndo (o movimento volta e o clipe termina embaixo).
        /// </summary>
        public static readonly JeitoDoPulo Correndo = new JeitoDoPulo
        {
            valor = 1,
            frente = new[]
            {
                0f, 0.10f, 0.19f, 0.30f, 0.41f, 0.52f, 0.64f, 0.76f, 0.90f, 1.04f, 1.19f, 1.34f, 1.48f, 1.60f,
                1.73f, 1.87f, 1.99f, 2.12f, 2.26f, 2.42f, 2.55f, 2.68f, 2.82f, 2.98f, 3.17f, 3.35f, 3.46f, 3.53f,
            },
            maos = 6, maosSaindo = 13, pouso = 18, ultimo = 22,
            quadrilNasMaos = -0.29f, quadrilNoPouso = 1.13f, peitoril = 0.76f, depois = 1.69f,
            subidaAte = 5, descidaDe = 14, distanciaMinima = 0.5f, distanciaMaxima = 1.7f,
        };

        /// <summary>
        /// Parado (só o Espaço; 28/11/2026, a pedido: "Se eu estiver completamente parado na janela e apertar apenas espaço a
        /// animação que vai fazer é aquela que eu tinha dito"): o Pular_Parado_Mixamo, o "Starting To Climb Onto A Box" (o
        /// Subir_Caixa) sem o giro dele, emendado no pulo de duas mãos (Editor/MontagemDoPuloParado.cs, que também mede este
        /// caminho): ele se curva, põe as mãos no peitoril (deslizando por cima dele até firmarem), sobe o joelho, dá o
        /// impulso com as duas mãos e passa como no de duas mãos. Só em obstáculos perto da altura do clipe (até 22 cm de
        /// diferença: o pé de trás fica no chão até o impulso); no resto, o de duas mãos.
        /// </summary>
        public static readonly JeitoDoPulo Parado = new JeitoDoPulo
        {
            valor = 2,
            frente = new[]
            {
                0.00f, 0.00f, 0.00f, 0.01f, 0.01f, 0.02f, 0.03f, 0.04f, 0.05f, 0.06f, 0.07f, 0.08f, 0.10f, 0.11f,
                0.12f, 0.14f, 0.15f, 0.17f, 0.18f, 0.20f, 0.21f, 0.23f, 0.24f, 0.25f, 0.27f, 0.28f, 0.29f, 0.30f,
                0.31f, 0.32f, 0.33f, 0.34f, 0.34f, 0.35f, 0.35f, 0.35f, 0.37f, 0.40f, 0.46f, 0.56f, 0.68f, 0.81f,
                0.91f, 1.00f, 1.05f, 1.19f, 1.35f, 1.46f, 1.57f, 1.68f, 1.78f, 1.88f, 1.98f, 2.07f, 2.16f, 2.25f,
            },
            maos = 35, maosSaindo = 47, pouso = 53, ultimo = 55,
            quadrilNasMaos = -0.45f, quadrilNoPouso = 0.74f, peitoril = 0.79f, depois = 0.92f,
            subidaAte = 35, descidaDe = 49, distanciaMinima = 0.3f, distanciaMaxima = 0.9f,
        };

        /// <summary>A partir desta velocidade no chão (m/s), o pulo é o de correr (o andar é 2; o correr, 4,2).</summary>
        public const float VelocidadeDeCorrida = 3.2f;
        /// <summary>Abaixo desta velocidade no chão (m/s), o pulo é o parado (28/11/2026).</summary>
        public const float VelocidadeParado = 0.5f;
        /// <summary>O pulo parado só no obstáculo até esta diferença da altura do clipe (m).</summary>
        const float FolgaDoParado = 0.22f;
        /// <summary>O teste pelo MCP: a velocidade no chão que o <see cref="Tentar"/> usa (null: a de verdade).</summary>
        public static float? VelocidadeDoTeste;

        // a grossura da parede quando não dá para medir
        const float Parede = 0.20f;
        /// <summary>O tempo do pulo de duas mãos, em segundos (a cena das animações).</summary>
        public static float Duracao => DuasMaos.Duracao;

        const float AnguloMaximo = 50f;       // de lado para a janela, no máximo
        // (a distância da parede, no máximo, é a do jeito: 0,85 m no de duas mãos, com o peito encostado nela a 0,34; 1,7 m correndo)
        const float AlturaMinima = 1.10f;     // da abertura, do peitoril para cima (a cabeça passa a 1,03 dele)
        // a cama (08/11/2026): o colchão de 0,45 a 1,25 m do chão (o de casal e o de solteiro ficam a 0,76; o "colchão" da
        // de hospital, nas grades, a 1,19) e a beira de lá até 2,3 m adiante (a caixa da de casal tem 1,78 de largura)
        const float ColchaoMinimo = 0.45f, ColchaoMaximo = 1.25f, LarguraMaxima = 2.3f;

        // o cenário: sem os jogadores, os braços, o retrato, os zumbis e os pedaços deles; a janela, também sem os carros
        // (a do carro não é janela), que só bloqueiam a passagem e o pouso
        static readonly int Mascara = ~((1 << 2) | (1 << 16) | (1 << JogadorRede.CamadaJogador) | (1 << JogadorRede.CamadaBracos)
                                        | (1 << JogadorRede.CamadaRetrato) | (1 << Zumbi.CamadaZumbi) | (1 << CorpoDeZumbi.Camada));
        static readonly int MascaraDaJanela = Mascara & ~(1 << Carro.CamadaVeiculo);
        static readonly int JanelaId = Animator.StringToHash("Janela");
        static readonly int PuloId = Animator.StringToHash("Pulo");

        /// <summary>Uma janela achada: a direção (para dentro dela), a distância e a grossura da parede, e as alturas do
        /// peitoril e do chão do outro lado (desde os pés). Na cama (<see cref="cama"/>, 08/11/2026), a parede é a largura
        /// dela até a beira de lá e o peitoril é o colchão.</summary>
        public struct Janela
        {
            public Vector3 dir;
            public float distancia, parede, peitoril, desnivel;
            /// <summary>Um obstáculo largo (a cama e, desde 28/11/2026, o capô do carro): o corpo passa por cima dele já com as mãos na beira de cá.</summary>
            public bool cama;
            /// <summary>O capô de um carro (28/11/2026).</summary>
            public bool carro;
        }

        JogadorRede _rede;
        MovimentoPrimeiraPessoa _movimento;
        ArmaJogador _arma;
        CharacterController _cc;
        VidaJogador _vida;

        bool _pulando;
        float _t;
        Janela _j;
        JeitoDoPulo _jeito = DuasMaos;

        /// <summary>O jeito do pulo de agora (ou do último).</summary>
        public JeitoDoPulo JeitoAgora => _jeito;
        Vector3 _inicio, _cabecaLocal, _olhoNaCabeca;
        Quaternion _giro0, _giro1;

        /// <summary>Pulando a janela (ou a cama) agora (nesta máquina: o dono ou a cópia de outro jogador).</summary>
        public bool Pulando => _pulando;

        void Awake()
        {
            _rede = GetComponent<JogadorRede>();
            _movimento = GetComponent<MovimentoPrimeiraPessoa>();
            _arma = GetComponent<ArmaJogador>();
            _cc = GetComponent<CharacterController>();
            _vida = GetComponent<VidaJogador>();
        }

        static float Suave(float t) => Mathf.SmoothStep(0f, 1f, t);

        /// <summary>O dono apertou o pulo, no chão: pula a janela da frente (ou a cama), se tiver uma livre (e devolve true).</summary>
        public bool Tentar()
        {
            if (!IsSpawned || !IsOwner || _pulando) return false;
            if (_rede.Passageiro != null && _rede.Passageiro.NoCarro) return false;
            // dormindo, não pula (08/11/2026: o sono já tira o controle; aqui, por garantia, agora que a cama se pula)
            if (_vida != null && _vida.Dormindo.Value) return false;
            // (28/11/2026) o jeito pela velocidade no chão: correndo, o de uma mão (sai de mais longe); senão, o de duas
            var v = _cc != null ? _cc.velocity : Vector3.zero;
            float noChao = VelocidadeDoTeste ?? new Vector2(v.x, v.z).magnitude;
            var jeito = noChao >= VelocidadeDeCorrida ? Correndo : noChao < VelocidadeParado ? Parado : DuasMaos;
            // a janela da frente ou, sem ela, a cama (08/11/2026) ou o capô de um carro (28/11/2026); correndo e longe demais
            // para o de uma mão, ou perto demais, tenta o de duas; parado, também no obstáculo alto ou baixo demais para ele
            if (!Achar(jeito, out var j) || (jeito == Parado && Mathf.Abs(j.peitoril - Parado.peitoril) > FolgaDoParado))
            {
                if (jeito == DuasMaos || !Achar(DuasMaos, out j)) return false;
                jeito = DuasMaos;
            }
            // a perna quebrada, exposta ou inutilizada não deixa pular a janela (05/11/2026, o sistema de vida por membro)
            if (_vida != null && PernaNaoDeixa(_vida.Corpo.Value))
            {
                InventarioJogador.AvisoLocal(j.carro ? "Com a perna assim, não dá para pular o carro" : j.cama ? "Com a perna assim, não dá para pular a cama" : "Com a perna assim, não dá para pular a janela");
                return false;
            }
            if (DiaZero.DiaZeroDaPartida.PuloBloqueado(transform.position, transform.position + j.dir * (j.distancia + j.parede + jeito.depois)))
            {
                InventarioJogador.AvisoLocal("Ainda não: esperem todos chegarem e liguem a TV da sala (E).");
                return false;
            }
            Comecar(j, jeito);
            JanelaRpc(jeito.valor);
            return true;
        }

        bool Achar(JeitoDoPulo jeito, out Janela j) => AcharJanela(out j, jeito) || AcharCama(out j, jeito) || AcharCapo(out j, jeito);

        static JeitoDoPulo PeloValor(byte valor) => valor == Correndo.valor ? Correndo : valor == Parado.valor ? Parado : DuasMaos;

        // uma perna quebrada (sem ou com a tala), com fratura exposta ou inutilizada
        static bool PernaNaoDeixa(in EstadoDoCorpo e)
        {
            foreach (var perna in new[] { ParteDoCorpo.PernaE, ParteDoCorpo.PernaD })
                // (com a tala, pula com dificuldade, 05/11/2026: só a perna quebrada ou inutilizada sem a tala impede)
                if ((e.Inutil(perna) || e.LesaoDe(perna) >= Lesao.Fratura) && !e.Tala(perna)) return true;
            return false;
        }

        /// <summary>A janela na frente do jogador, livre para pular (veja a classe), pelo jeito do pulo (a distância dele e o pouso).</summary>
        public bool AcharJanela(out Janela j, JeitoDoPulo jeito = null)
        {
            j = default;
            jeito ??= DuasMaos;
            float DistanciaMaxima = jeito.distanciaMaxima, Depois = jeito.depois;
            const QueryTriggerInteraction semGatilhos = QueryTriggerInteraction.Ignore;
            Vector3 p = transform.position;
            Vector3 frente = transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 1e-4f) return false;
            frente.Normalize();
            // a parede na altura do joelho (de pé, e o jogador de frente para ela); depois, de novo, reto para ela
            if (!Physics.Raycast(p + Vector3.up * 0.45f, frente, out var parede, DistanciaMaxima + 0.1f, MascaraDaJanela, semGatilhos)) return false;
            Vector3 n = parede.normal;
            n.y = 0f;
            if (n.sqrMagnitude < 0.5f) return false;
            Vector3 dir = -n.normalized;
            if (Vector3.Angle(dir, frente) > AnguloMaximo) return false;
            if (!Physics.Raycast(p + Vector3.up * 0.45f, dir, out parede, DistanciaMaxima + 0.1f, MascaraDaJanela, semGatilhos)) return false;
            float d0 = parede.distance;
            if (d0 < jeito.distanciaMinima || d0 > DistanciaMaxima) return false;
            // a abertura na altura do peito
            if (Physics.Raycast(p + Vector3.up * 1.35f, dir, d0 + 0.35f, Mascara, semGatilhos)) return false;
            // o peitoril, de cima, logo depois da face da parede
            if (!Physics.Raycast(p + dir * (d0 + 0.05f) + Vector3.up * 1.7f, Vector3.down, out var peitoril, 1.5f, MascaraDaJanela, semGatilhos)) return false;
            float altura = peitoril.point.y - p.y;
            if (peitoril.normal.y < 0.7f || altura < 0.55f || altura > 1.25f) return false;
            // o alto da abertura: uma janela tem, e alto o bastante para a cabeça abaixada
            if (!Physics.Raycast(peitoril.point + Vector3.up * 0.05f, Vector3.up, out var alto, 2f, MascaraDaJanela, semGatilhos)) return false;
            if (alto.distance + 0.05f < AlturaMinima) return false;
            // a grossura da parede, pela face de lá (logo abaixo do peitoril)
            float grossura = Parede;
            if (Physics.Raycast(p + dir * (d0 + 0.7f) + Vector3.up * (altura - 0.15f), -dir, out var la, 0.7f, MascaraDaJanela, semGatilhos))
                grossura = Mathf.Clamp(0.7f - la.distance, 0.05f, 0.45f);
            // a passagem: o corpo encolhido (48 × 64 cm) atravessa a abertura, do jogador até depois da parede (saindo
            // dele: começando encostada nas tábuas pregadas por dentro, a caixa não as via)
            var meio = new Vector3(0.24f, 0.32f, 0.05f);
            Vector3 de = p + Vector3.up * (altura + 0.08f + meio.y);
            if (Physics.BoxCast(de, meio, dir, Quaternion.LookRotation(dir), d0 + grossura + 0.6f, Mascara, semGatilhos)) return false;
            // o chão do outro lado, e lugar para a cápsula
            Vector3 pouso = p + dir * (d0 + grossura + Depois);
            if (!Physics.Raycast(pouso + Vector3.up * (altura + 0.5f), Vector3.down, out var chao, altura + 1.6f, Mascara, semGatilhos)) return false;
            float desnivel = chao.point.y - p.y;
            if (chao.normal.y < 0.7f || desnivel < -1f || desnivel > 0.45f) return false;
            Vector3 pe = new Vector3(pouso.x, chao.point.y, pouso.z);
            if (Physics.CheckCapsule(pe + Vector3.up * 0.4f, pe + Vector3.up * 1.5f, 0.28f, Mascara, semGatilhos)) return false;
            j = new Janela { dir = dir, distancia = d0, parede = grossura, peitoril = altura, desnivel = desnivel };
            return true;
        }

        /// <summary>
        /// A cama na frente do jogador, livre para pular por cima dela (08/11/2026; veja a classe): o lado (ou o pé) dela na
        /// altura do joelho, como a parede da janela (até 50° de lado e até 0,85 m); o colchão logo depois da beira, de 0,45 a
        /// 1,25 m do chão; a beira de lá até 2,3 m adiante, andando por cima dele (os três com a marca do colchão,
        /// <see cref="Mundo.MobiliaNova.NoColchao"/>); a passagem livre para o corpo encolhido, com a cabeça, por cima do
        /// colchão (perto da cabeceira ela bloqueia; o que estiver em cima da cama ou pendurado acima dela, também), sem
        /// ninguém deitado nela no caminho (quem dorme na cama fica em cima do colchão); e o chão do outro lado como na
        /// janela, sem ninguém no lugar. Sem o alto da abertura: no quarto não tem.
        /// </summary>
        public bool AcharCama(out Janela j, JeitoDoPulo jeito = null)
        {
            j = default;
            jeito ??= DuasMaos;
            float DistanciaMaxima = jeito.distanciaMaxima, Depois = jeito.depois;
            const QueryTriggerInteraction semGatilhos = QueryTriggerInteraction.Ignore;
            Vector3 p = transform.position;
            Vector3 frente = transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 1e-4f) return false;
            frente.Normalize();
            // o lado da cama na altura do joelho (a caixa do colchão); depois, de novo, reto para ele
            if (!Physics.Raycast(p + Vector3.up * 0.45f, frente, out var lado, DistanciaMaxima + 0.1f, MascaraDaJanela, semGatilhos)) return false;
            if (!Mundo.MobiliaNova.NoColchao(lado)) return false;
            Vector3 n = lado.normal;
            n.y = 0f;
            if (n.sqrMagnitude < 0.5f) return false;
            Vector3 dir = -n.normalized;
            if (Vector3.Angle(dir, frente) > AnguloMaximo) return false;
            if (!Physics.Raycast(p + Vector3.up * 0.45f, dir, out lado, DistanciaMaxima + 0.1f, MascaraDaJanela, semGatilhos)) return false;
            float d0 = lado.distance;
            if (d0 < jeito.distanciaMinima || d0 > DistanciaMaxima || !Mundo.MobiliaNova.NoColchao(lado)) return false;
            // o colchão, de cima, logo depois da beira
            if (!Physics.Raycast(p + dir * (d0 + 0.05f) + Vector3.up * 1.7f, Vector3.down, out var colchao, 1.5f, MascaraDaJanela, semGatilhos)) return false;
            float altura = colchao.point.y - p.y;
            if (colchao.normal.y < 0.7f || altura < ColchaoMinimo || altura > ColchaoMaximo || !Mundo.MobiliaNova.NoColchao(colchao)) return false;
            // a beira de lá: andando por cima do colchão, de 10 em 10 cm, até sair dele; e a face dela, por um raio de volta
            // logo abaixo do colchão (começando dentro de outro móvel, o raio não vê as faces dele e chega na cama)
            float largura = 0f;
            int passos = Mathf.RoundToInt(LarguraMaxima * 10f);
            for (int i = 3; i <= passos; i++)
            {
                Vector3 q = p + dir * (d0 + i * 0.1f);
                if (Physics.Raycast(q + Vector3.up * (altura + 0.3f), Vector3.down, out var emCima, 0.6f, MascaraDaJanela, semGatilhos)
                    && Mundo.MobiliaNova.NoColchao(emCima)) continue;
                if (!Physics.Raycast(q + Vector3.up * (altura - 0.15f), -dir, out var la, 0.3f, MascaraDaJanela, semGatilhos)
                    || !Mundo.MobiliaNova.NoColchao(la)) return false;
                largura = i * 0.1f - la.distance;
                break;
            }
            if (largura < 0.5f) return false;
            // a parede da animação vai até a beira de verdade (a cama passa 15 cm da caixa dela): dali, o pouso da janela
            float parede = largura + Mundo.Mobilia.Recuo;
            // a passagem: o corpo encolhido (48 cm de largo) e a cabeça (até 1,10 m acima do colchão), do jogador até
            // depois da beira de lá
            var meio = new Vector3(0.24f, AlturaMinima / 2f - 0.04f, 0.05f);
            Vector3 de = p + Vector3.up * (altura + 0.08f + meio.y);
            if (Physics.BoxCast(de, meio, dir, Quaternion.LookRotation(dir), d0 + parede + 0.6f, Mascara, semGatilhos)) return false;
            // ninguém no caminho (quem dorme na cama fica deitado em cima do colchão): o mesmo corpo, parado, por cima dela
            // até o pouso, só com os jogadores (começando depois da beira de cá, sem pegar o próprio)
            float caminho = parede + Depois;
            if (Physics.CheckBox(p + dir * (d0 + 0.05f + caminho / 2f) + Vector3.up * (altura + 0.5f), new Vector3(0.24f, 0.6f, caminho / 2f),
                                 Quaternion.LookRotation(dir), 1 << JogadorRede.CamadaJogador, semGatilhos)) return false;
            // o chão do outro lado, com lugar para a cápsula e sem ninguém nele
            Vector3 pouso = p + dir * (d0 + parede + Depois);
            if (!Physics.Raycast(pouso + Vector3.up * (altura + 0.5f), Vector3.down, out var chao, altura + 1.6f, Mascara, semGatilhos)) return false;
            float desnivel = chao.point.y - p.y;
            if (chao.normal.y < 0.7f || desnivel < -1f || desnivel > 0.45f) return false;
            Vector3 pe = new Vector3(pouso.x, chao.point.y, pouso.z);
            if (Physics.CheckCapsule(pe + Vector3.up * 0.4f, pe + Vector3.up * 1.5f, 0.28f, Mascara | (1 << JogadorRede.CamadaJogador), semGatilhos)) return false;
            j = new Janela { dir = dir, distancia = d0, parede = parede, peitoril = altura, desnivel = desnivel, cama = true };
            return true;
        }

        // um colisor de carro: o que anda (o Carro, na camada dos veículos) ou o largado no mundo (as caixas da "Colisão", irmã
        // do kit do capô da cidade: o capô guarda qual é a dele)
        static bool DeCarro(Collider c)
        {
            if (c == null) return false;
            if (c.GetComponentInParent<Carro>() != null) return true;
            var pai = c.transform.parent;
            if (pai == null) return false;
            var kit = pai.GetComponentInChildren<Vehicles.CapoDaCidade>(true);
            return kit != null && kit.colisao == c.transform;
        }

        /// <summary>
        /// O capô de um carro na frente do jogador, livre para pular por cima (28/11/2026, a pedido: "inclusive também não vi
        /// pular no carro"): como a cama, pelo lado (ou a frente) do carro na altura do joelho (até 50° de lado), o capô de
        /// 0,55 a 1,25 m do chão, a lateral de lá até 2,6 m adiante (o carro de comprido não se pula), a passagem livre para o
        /// corpo por cima (a cabine e o teto bloqueiam: só na frente, no capô, ou atrás, no porta-malas) e o chão do outro
        /// lado. O carro largado no mundo tem a caixa do corpo até a altura do capô e a da cabine em cima
        /// (ObjetosDoMundo.CriarComKit); o que anda, a caixa de baixo e a da cabine.
        /// </summary>
        public bool AcharCapo(out Janela j, JeitoDoPulo jeito = null)
        {
            j = default;
            jeito ??= DuasMaos;
            const QueryTriggerInteraction semGatilhos = QueryTriggerInteraction.Ignore;
            Vector3 p = transform.position;
            Vector3 frente = transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 1e-4f) return false;
            frente.Normalize();
            if (!Physics.Raycast(p + Vector3.up * 0.45f, frente, out var lado, jeito.distanciaMaxima + 0.1f, Mascara, semGatilhos) || !DeCarro(lado.collider)) return false;
            Vector3 n = lado.normal;
            n.y = 0f;
            if (n.sqrMagnitude < 0.5f) return false;
            Vector3 dir = -n.normalized;
            if (Vector3.Angle(dir, frente) > AnguloMaximo) return false;
            if (!Physics.Raycast(p + Vector3.up * 0.45f, dir, out lado, jeito.distanciaMaxima + 0.1f, Mascara, semGatilhos) || !DeCarro(lado.collider)) return false;
            float d0 = lado.distance;
            if (d0 < jeito.distanciaMinima || d0 > jeito.distanciaMaxima) return false;
            // o capô, de cima, logo depois da beira
            if (!Physics.Raycast(p + dir * (d0 + 0.08f) + Vector3.up * 1.9f, Vector3.down, out var capo, 1.7f, Mascara, semGatilhos) || !DeCarro(capo.collider)) return false;
            float altura = capo.point.y - p.y;
            // (até 1,25 m, como a cama: o teto do sedã inclinado, a 1,33 do chão do lado baixo, passava por capô)
            if (capo.normal.y < 0.6f || altura < 0.55f || altura > ColchaoMaximo) return false;
            // a lateral de lá: andando por cima do capô até sair do carro, e a face dela por um raio de volta
            float largura = 0f;
            for (int i = 3; i <= 26; i++)
            {
                Vector3 q = p + dir * (d0 + i * 0.1f);
                if (Physics.Raycast(q + Vector3.up * (altura + 0.3f), Vector3.down, out var emCima, 0.6f, Mascara, semGatilhos) && DeCarro(emCima.collider)) continue;
                if (!Physics.Raycast(q + Vector3.up * (altura - 0.15f), -dir, out var la, 0.3f, Mascara, semGatilhos) || !DeCarro(la.collider)) return false;
                largura = i * 0.1f - la.distance;
                break;
            }
            if (largura < 0.5f) return false;
            // a passagem por cima do capô (a cabine bloqueia), e o chão do outro lado com lugar para a cápsula
            var meio = new Vector3(0.24f, AlturaMinima / 2f - 0.04f, 0.05f);
            Vector3 de = p + Vector3.up * (altura + 0.08f + meio.y);
            if (Physics.BoxCast(de, meio, dir, Quaternion.LookRotation(dir), d0 + largura + 0.6f, Mascara, semGatilhos)) return false;
            Vector3 pouso = p + dir * (d0 + largura + jeito.depois);
            if (!Physics.Raycast(pouso + Vector3.up * (altura + 0.5f), Vector3.down, out var chao, altura + 1.6f, Mascara, semGatilhos)) return false;
            float desnivel = chao.point.y - p.y;
            if (chao.normal.y < 0.7f || desnivel < -1f || desnivel > 0.45f || DeCarro(chao.collider)) return false;
            Vector3 pe = new Vector3(pouso.x, chao.point.y, pouso.z);
            if (Physics.CheckCapsule(pe + Vector3.up * 0.4f, pe + Vector3.up * 1.5f, 0.28f, Mascara | (1 << JogadorRede.CamadaJogador), semGatilhos)) return false;
            j = new Janela { dir = dir, distancia = d0, parede = largura, peitoril = altura, desnivel = desnivel, cama = true, carro = true };
            return true;
        }

        void Comecar(Janela j, JeitoDoPulo jeito)
        {
            _j = j;
            _jeito = jeito ?? DuasMaos;
            _pulando = true;
            _t = 0f;
            _inicio = transform.position;
            _giro0 = transform.rotation;
            _giro1 = Quaternion.LookRotation(j.dir);
            _cc.enabled = false;
            _movimento.enabled = false;
            _arma.enabled = false;
            _rede.bracos.SetActive(false);
            if (_rede.Mirando.Value) _rede.Mirando.Value = false;
            var cabeca = _movimento.cabeca;
            _cabecaLocal = cabeca.localPosition;
            var osso = _rede.ossoCabeca;
            _olhoNaCabeca = osso != null ? Quaternion.Inverse(osso.rotation) * (cabeca.position - osso.position) : Vector3.zero;
            Visual(true);
        }

        /// <summary>Os outros tocam o pulo (a posição vem pelo NetworkTransform).</summary>
        [Rpc(SendTo.NotMe)]
        void JanelaRpc(byte jeito)
        {
            _jeito = PeloValor(jeito);   // (28/11/2026: o de duas mãos ou o correndo)
            _pulando = true;
            _t = 0f;
            Visual(true);
        }

        // em todas as máquinas: a animação, o que está na mão (some) e o corpo sem acompanhar o olhar
        void Visual(bool pulando)
        {
            var anim = _rede.animadorCorpo;
            if (pulando)
            {
                // (28/11/2026) o jeito do pulo (o estado Pular_Janela ou o Pular_Correndo), no controlador que tem o "Pulo"
                if (TemPulo(anim)) anim.SetInteger(PuloId, _jeito.valor);
                anim.SetTrigger(JanelaId);
            }
            else
            {
                anim.ResetTrigger(JanelaId);
                if (anim.layerCount > 1) anim.SetLayerWeight(1, 1f);
            }
            _rede.EsconderNaMao(pulando);
            _rede.SemOlhar = pulando;
        }

        Animator _animadorVisto;
        RuntimeAnimatorController _controladorVisto;
        bool _temPulo;

        // o controlador do corpo tem o parâmetro "Pulo"? (relido quando o Animator ou o controlador mudam)
        bool TemPulo(Animator a)
        {
            if (a == null) return false;
            if (a == _animadorVisto && a.runtimeAnimatorController == _controladorVisto) return _temPulo;
            _animadorVisto = a;
            _controladorVisto = a.runtimeAnimatorController;
            _temPulo = false;
            foreach (var p in a.parameters) if (p.nameHash == PuloId && p.type == AnimatorControllerParameterType.Int) _temPulo = true;
            return _temPulo;
        }

        void Update()
        {
            if (!_pulando) return;
            _t += Time.deltaTime;
            float duracao = _jeito.Duracao;
            // a camada dos braços (as armas) sai no começo e volta no fim
            var anim = _rede.animadorCorpo;
            if (anim.layerCount > 1) anim.SetLayerWeight(1, Mathf.Clamp01(Mathf.Max(1f - _t / 0.15f, 1f - (duracao - _t) / 0.25f)));
            if (IsOwner) MoverRaiz(Mathf.Min(_t, duracao));
            if (_t >= duracao) Terminar();
        }

        // a raiz pelo caminho do quadril do Mixamo, ajustado à janela de verdade (26/11/2026): até as mãos chegarem no
        // peitoril, esticado (ou encolhido) para o quadril estar 23 cm depois da face da parede; com as mãos nele, como no
        // Mixamo (elas não escorregam); delas saindo até o pé no chão de lá, esticado para o pouso cair 74 cm depois da face
        // de lá; e o passo depois, como no Mixamo (o pé no chão não escorrega)
        void MoverRaiz(float t)
        {
            var c = CaminhoDaRaiz(_jeito, _j, t);
            float f = Mathf.Clamp(t * QuadrosPorSegundo, 0f, _jeito.ultimo);
            transform.SetPositionAndRotation(_inicio + _j.dir * c.x + Vector3.up * c.y, Quaternion.Slerp(_giro0, _giro1, Suave(f / 4f)));
        }

        /// <summary>
        /// O caminho da raiz no pulo, no tempo t (desde o começo): x o quanto andou para dentro da janela, y o quanto subiu
        /// (veja o <see cref="MoverRaiz"/>). Público para a cena das animações (Exemplos > Animações do Mixamo).
        /// </summary>
        public static Vector2 CaminhoDaRaiz(in Janela j, float t) => CaminhoDaRaiz(DuasMaos, j, t);

        /// <summary>O caminho da raiz no pulo, pelo jeito dele (28/11/2026: o de duas mãos ou o correndo).</summary>
        public static Vector2 CaminhoDaRaiz(JeitoDoPulo jeito, in Janela j, float t)
        {
            var tab = jeito.frente;
            float f = Mathf.Clamp(t * QuadrosPorSegundo, 0f, jeito.ultimo);
            float h = FrenteNoQuadro(tab, f);
            float hM = tab[jeito.maos], hS = tab[jeito.maosSaindo], hP = tab[jeito.pouso];
            float aM = j.distancia + jeito.quadrilNasMaos;
            float aS = aM + (hS - hM);
            float aP = Mathf.Max(aS, j.distancia + j.parede + jeito.quadrilNoPouso);
            float a = h <= hM ? h * aM / hM
                : h <= hS ? aM + (h - hM)
                : h <= hP ? Mathf.Lerp(aS, aP, (h - hS) / (hP - hS))
                : aP + (h - hP);
            // a cama (08/11/2026): o colchão é largo; o corpo passa por cima dele já com as mãos na beira de cá (esticando só
            // depois delas saírem, ele voava rápido demais por cima da cama)
            if (j.cama && h > hM && h <= hP) a = Mathf.Lerp(aM, aP, (h - hM) / (hP - hM));
            // em cima do peitoril, a diferença dele para o do Mixamo; do outro lado, o chão de lá
            float descida = Mathf.Max(1f, jeito.pouso - jeito.descidaDe);
            float noPeitoril = Mathf.Min(Suave(f / jeito.subidaAte), 1f - Suave((f - jeito.descidaDe) / descida));
            float sobe = Mathf.Clamp(j.peitoril - jeito.peitoril, -0.3f, 0.5f) * noPeitoril + j.desnivel * Suave((f - jeito.descidaDe) / descida);
            return new Vector2(a, sobe);
        }

        // o caminho do quadril do Mixamo num quadro qualquer (entre dois da tabela, em linha reta)
        static float FrenteNoQuadro(float[] tab, float f)
        {
            int i = Mathf.Clamp((int)f, 0, tab.Length - 2);
            return Mathf.Lerp(tab[i], tab[i + 1], Mathf.Clamp01(f - i));
        }

        // a câmera de primeira pessoa com a cabeça do corpo (entrando e saindo aos poucos)
        void LateUpdate()
        {
            if (!_pulando || !IsOwner) return;
            var cabeca = _movimento.cabeca;
            var osso = _rede.ossoCabeca;
            if (osso == null) return;
            float w = Mathf.Clamp01(Mathf.Min(_t / 0.12f, (_jeito.Duracao - _t) / 0.15f));
            Vector3 olho = osso.position + osso.rotation * _olhoNaCabeca;
            cabeca.position = Vector3.Lerp(transform.TransformPoint(_cabecaLocal), olho, w);
        }

        void Terminar()
        {
            _pulando = false;
            Visual(false);
            if (!IsOwner) return;
            _movimento.cabeca.localPosition = _cabecaLocal;
            Vector3 fim = _inicio + _j.dir * (_j.distancia + _j.parede + _jeito.depois) + Vector3.up * _j.desnivel;
            _movimento.enabled = true;
            _movimento.Teleportar(fim, _giro1.eulerAngles.y);
            _arma.enabled = true;
            _rede.bracos.SetActive(true);
        }

        public override void OnNetworkDespawn()
        {
            if (_pulando && IsOwner)
            {
                _movimento.cabeca.localPosition = _cabecaLocal;
                _cc.enabled = true;
            }
            _pulando = false;
        }
    }
}
