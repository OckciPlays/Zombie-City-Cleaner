using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O pneu que um golpe forte derrubou das mãos (05/12/2026, a decisão do Pedro, Docs/29: "ao invés de empurrar, só sair
    /// rolando seria interessante. Isso poderia acontecer nos momentos onde os golpes fortes o soltariam da mão"). Ele sai
    /// de pé, rolando sozinho para longe de quem bateu, até tombar. Cada máquina faz a sua física (o
    /// <see cref="InventarioJogador"/>.PneuRolandoRpc); a do anfitrião é a que vale: quando o dele para, vira o pneu do chão
    /// (<see cref="ItensNoMundo.Criar"/>) e os das outras máquinas somem.
    /// </summary>
    public class PneuRolando : MonoBehaviour
    {
        /// <summary>A velocidade com que ele sai rolando (m/s).</summary>
        public const float Velocidade = 3.2f;

        /// <summary>O mais que ele rola antes de virar o pneu do chão (s), mesmo sem parar de vez.</summary>
        public const float TempoMaximo = 7f;

        // fora do anfitrião, ele some sozinho se o aviso de que parou não chegar
        const float TempoMaximoNasOutras = 12f;

        /// <summary>
        /// A camada dele (05/12/2026, a revisão): na 2 (Ignore Raycast), como antes, ele atravessava os carros (a 11 não colide
        /// com a 2). A 17 não tinha uso; ela colide com o cenário, os carros, os zumbis, os jogadores e os bichos, e não com os
        /// braços da primeira pessoa, o retrato, os corpos e a cabeça. Os raios do largar (<see cref="InventarioJogador.MascaraDoCenario"/>)
        /// não a veem.
        /// </summary>
        public const int Camada = 17;

        // o que ele vê como o chão e as paredes (o mesmo do largar: sem os gatilhos, os jogadores, os braços e ele mesmo)
        const int Mascara = InventarioJogador.MascaraDoCenario;

        static bool _camadaPronta;
        // (16/12/2026, o conserto do Play, D3 do TC2) o Editor entra no Play sem recarregar o domínio: o estático ficava true do Play
        // anterior, mas a matriz de colisão volta à do projeto (a cabeça batia no carro em que o jogador está sentado e o capotava)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void EsquecerACamadaDoPneu() => _camadaPronta = false;

        static ushort _ultimo;
        static readonly Dictionary<ushort, PneuRolando> _rolando = new Dictionary<ushort, PneuRolando>();

        Rigidbody _corpo;
        bool _vale;
        int _estado;
        ushort _numero;
        float _nasceu, _paradoDesde = -1f;
        Vector3 _origem;
        int _batidas;
        Action<ushort> _parou;

        /// <summary>Só no anfitrião: o número do próximo pneu rolando (vai junto no aviso de que ele parou).</summary>
        public static ushort ProximoNumero()
        {
            if (++_ultimo == 0) _ultimo = 1;
            return _ultimo;
        }

        /// <summary>
        /// De onde ele sai: do meio do pneu nas mãos (<paramref name="nasMaos"/>, a altura de agora: agachado, mais baixo), na
        /// frente da barriga; colado numa parede, mais para perto do corpo (ele não colide com quem o largou). Se ele vai rolar
        /// para trás (o golpe veio da frente), sai já de trás do corpo, sem atravessá-lo (a revisão de 05/12/2026); com uma
        /// parede logo atrás, o <paramref name="rumo"/> vira para o lado, e ele sai pela frente.
        /// </summary>
        public static Vector3 Origem(Transform jogador, Vector3? nasMaos, ref Vector3 rumo)
        {
            rumo.y = 0f;
            Vector3 frente = jogador.forward;
            frente.y = 0f;
            frente = frente.sqrMagnitude > 1e-4f ? frente.normalized : Vector3.forward;
            rumo = rumo.sqrMagnitude > 1e-4f ? rumo.normalized : frente;
            float altura = nasMaos.HasValue ? Mathf.Clamp(nasMaos.Value.y - jogador.position.y, 0.33f, 1.1f) : 0.95f;
            Vector3 peito = jogador.position + Vector3.up * altura;
            if (Vector3.Dot(rumo, frente) < -0.3f)
            {
                const float atras = 0.5f;   // (a borda de perto fica fora da cápsula do corpo)
                if (!Physics.SphereCast(peito, 0.12f, rumo, out _, atras + 0.3f, Mascara, QueryTriggerInteraction.Ignore))
                    return peito + rumo * atras;
                var lado = Vector3.ProjectOnPlane(rumo, frente);
                lado.y = 0f;
                rumo = lado.sqrMagnitude > 0.01f ? lado.normalized : jogador.right * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            }
            float d = 0.32f;
            if (Physics.SphereCast(peito, 0.12f, frente, out var parede, 0.65f, Mascara, QueryTriggerInteraction.Ignore))
                d = Mathf.Clamp(parede.distance - 0.32f, 0f, 0.32f);
            return peito + frente * d;
        }

        /// <summary>
        /// Só no anfitrião, no save (a revisão de 05/12/2026: salvar ou sair enquanto ele rolava perdia o pneu): os pneus que
        /// ainda rolam, onde estão agora (o apoio no chão, o giro e o estado). Eles continuam rolando.
        /// </summary>
        public static List<(Vector3 apoio, float giro, int estado)> ParaSalvar()
        {
            var lista = new List<(Vector3, float, int)>();
            foreach (var p in _rolando.Values)
                if (p != null && p._vale) lista.Add((p.Apoio(p.CaiuDoMundo), p.transform.eulerAngles.y, p._estado));
            return lista;
        }

        // a camada dele (uma vez): sem os braços, o retrato, os corpos e a cabeça
        static void PrepararCamada()
        {
            if (_camadaPronta) return;
            _camadaPronta = true;
            foreach (int c in new[] { JogadorRede.CamadaBracos, JogadorRede.CamadaRetrato, 8, JogadorRede.CamadaDaCabeca })
                Physics.IgnoreLayerCollision(Camada, c, true);
        }

        /// <summary>
        /// Em cada máquina: o pneu sai de <paramref name="meio"/> rolando para <paramref name="rumo"/> (no plano), um pouco
        /// torto (<paramref name="torto"/>, de -1 a 1, para tombar de um lado). <paramref name="vale"/>: esta é a máquina do
        /// anfitrião, a que cria o pneu do chão quando ele para (e avisa as outras por <paramref name="parou"/>).
        /// </summary>
        public static PneuRolando Soltar(Mesh malha, Material material, Vector3 meio, Vector3 rumo, float torto, bool vale,
                                         int estado, ushort numero, Transform quemLargou, Action<ushort> parou)
        {
            if (malha == null) return null;
            rumo.y = 0f;
            rumo = rumo.sqrMagnitude > 0.0001f ? rumo.normalized : Vector3.forward;
            if (_rolando.TryGetValue(numero, out var velho) && velho != null) Destroy(velho.gameObject);

            PrepararCamada();
            var go = new GameObject($"Pneu rolando {numero}") { layer = Camada };
            // de pé: o eixo da malha (o +Y, deitada) vai para o lado do rumo; e um pouco inclinado, para tombar no fim
            var eixo = Vector3.Cross(Vector3.up, rumo).normalized;
            var giro = Quaternion.AngleAxis(Mathf.Clamp(torto, -1f, 1f) * 7f, rumo) * Quaternion.FromToRotation(Vector3.up, eixo);
            go.transform.SetPositionAndRotation(meio - giro * malha.bounds.center, giro);
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            var colisor = go.AddComponent<MeshCollider>();
            colisor.sharedMesh = malha;
            colisor.convex = true;
            if (quemLargou != null)
                foreach (var c in quemLargou.GetComponentsInChildren<Collider>(true))
                    if (c != null && c != colisor) Physics.IgnoreCollision(colisor, c);

            var corpo = go.AddComponent<Rigidbody>();
            corpo.mass = 12f;
            corpo.linearDamping = 0.05f;
            corpo.angularDamping = 0.35f;
            corpo.maxAngularVelocity = 40f;
            corpo.interpolation = RigidbodyInterpolation.Interpolate;
            corpo.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            // rolando sem escorregar: o giro em volta do eixo é a velocidade sobre o raio
            float raio = Mathf.Max(0.1f, Mathf.Max(malha.bounds.extents.x, malha.bounds.extents.z));
            corpo.linearVelocity = rumo * Velocidade + Vector3.up * 0.6f;
            corpo.angularVelocity = eixo * (Velocidade / raio);

            var p = go.AddComponent<PneuRolando>();
            p._corpo = corpo;
            p._vale = vale;
            p._estado = estado;
            p._numero = numero;
            p._nasceu = Time.time;
            p._origem = meio;
            p._parou = parou;
            _rolando[numero] = p;
            return p;
        }

        /// <summary>Nas outras máquinas: o do anfitrião parou e virou o pneu do chão; o daqui some.</summary>
        public static void Sumir(ushort numero)
        {
            if (_rolando.TryGetValue(numero, out var p) && p != null && !p._vale) Destroy(p.gameObject);
        }

        void OnDestroy()
        {
            if (_rolando.TryGetValue(_numero, out var p) && p == this) _rolando.Remove(_numero);
        }

        void OnCollisionEnter(Collision batida)
        {
            // o baque no chão (as três primeiras batidas fortes)
            if (_batidas >= 3 || batida.relativeVelocity.sqrMagnitude < 2.5f * 2.5f) return;
            _batidas++;
            Efeitos.Som(Efeitos.Largar, transform.position, 0.55f, true);
        }

        void Update()
        {
            float idade = Time.time - _nasceu;
            if (!_vale)
            {
                if (idade > TempoMaximoNasOutras) Destroy(gameObject);
                return;
            }
            // (a segunda revisão de 05/12/2026) o anfitrião saiu da partida (a cena fica para a próxima): o pneu que ainda
            // rola some sem virar o pneu do chão, senão aparecia na partida seguinte (o save de "saindo" já o guardou)
            var rede = Unity.Netcode.NetworkManager.Singleton;
            if (rede == null || !rede.IsServer)
            {
                Destroy(gameObject);
                return;
            }
            bool quieto = _corpo.IsSleeping()
                || (_corpo.linearVelocity.sqrMagnitude < 0.2f * 0.2f && _corpo.angularVelocity.sqrMagnitude < 0.5f * 0.5f);
            if (quieto && idade > 0.8f)
            {
                if (_paradoDesde < 0f) _paradoDesde = Time.time;
            }
            else _paradoDesde = -1f;
            bool caiuDoMundo = CaiuDoMundo;
            if ((_paradoDesde >= 0f && Time.time - _paradoDesde > 0.4f) || idade > TempoMaximo || caiuDoMundo) Parar(caiuDoMundo);
        }

        bool CaiuDoMundo => transform.position.y < _origem.y - 30f;

        // onde ele fica no chão: embaixo do meio dele. O raio não vê os carros (a revisão de 05/12/2026): um item do chão
        // parado em cima da lataria ou da caçamba ficaria no ar quando o carro saísse; ele cai no chão embaixo
        Vector3 Apoio(bool perdido)
        {
            Vector3 meio = perdido || _corpo == null ? _origem : _corpo.worldCenterOfMass;
            const int semOsCarros = Mascara & ~(1 << Vehicles.Carro.CamadaVeiculo);
            if (Physics.Raycast(meio + Vector3.up * 0.3f, Vector3.down, out var chao, 3.5f, semOsCarros, QueryTriggerInteraction.Ignore))
                return chao.point;
            return meio;
        }

        // no anfitrião: vira o pneu do chão, deitado onde ele parou (o mesmo estado de antes), e avisa as outras máquinas
        void Parar(bool perdido)
        {
            ItensNoMundo.Instancia?.Criar(Item.Pneu, Apoio(perdido), transform.eulerAngles.y, _estado);
            _vale = false;   // (não cria de novo)
            _parou?.Invoke(_numero);
            Destroy(gameObject);
        }
    }
}
