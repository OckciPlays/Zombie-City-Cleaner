using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.Zombies;
using A = ZombieCityCleaner.Player.ArmadilhasDoJogador;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// A explosão geral (28/11/2026, a etapa 4 do Docs/26-O-Ataque-dos-Rebeldes.md: "o estouro do galão vira uma explosão geral
    /// (o fogo, o dano, o clarão, o barulho)"). Antes, só o galão da cerca de fogo estourava (ConstrucoesNoMundo.TiroNaCerca.cs);
    /// agora o carro também explode (Vehicles/Carro.Explosao.cs). No anfitrião, <see cref="Explodir"/>:
    ///  - os zumbis perto pegam fogo e levam o calor de uma vez (o Brutamonte não: a casca);
    ///  - os moradores e os jogadores levam o dano, mais perto, mais (a parede no meio protege; o carro que explode não);
    ///  - o barulho chama os zumbis em volta;
    ///  - o combustível espalhado vira uma área de fogo no chão, como a do molotov (os zumbis ficam na beira dela);
    ///  - cada máquina vê a bola de fogo e o clarão, no tamanho da explosão, e ouve o estouro; a do carro também treme a tela
    ///    de quem está perto e soa o metal.
    /// Os números de cada uma: <see cref="DoGalao"/> (os de sempre do galão) e <see cref="DoCarro"/>.
    /// </summary>
    public partial class ConstrucoesNoMundo
    {
        /// <summary>A força de uma explosão.</summary>
        public struct ForcaDaExplosao
        {
            /// <summary>Até onde ela fere (m).</summary>
            public float raio;
            /// <summary>O dano nos jogadores no meio e na beira (na escala de 100); nos moradores, vezes <see cref="nosMoradores"/>.</summary>
            public float noMeio, naBeira, nosMoradores;
            /// <summary>O calor nos zumbis (o passo do fogo da área do molotov, em s).</summary>
            public float nosZumbis;
            /// <summary>A área de fogo que fica no chão: o raio (m) e quanto dura (s).</summary>
            public float raioDoFogo, segundosDoFogo;
            /// <summary>Até onde os zumbis ouvem (m).</summary>
            public float barulho;
            /// <summary>O tamanho da bola de fogo e do clarão (1: o galão).</summary>
            public float tamanho;
            /// <summary>A causa na tela de morte de quem cai nela.</summary>
            public string causa;
        }

        /// <summary>O galão da cerca de fogo (12/11/2026): os números de sempre (Player/ArmadilhasDoJogador.cs).</summary>
        public static readonly ForcaDaExplosao DoGalao = new ForcaDaExplosao
        {
            raio = A.RaioDoEstouro, noMeio = A.EstouroNoMeio, naBeira = A.EstouroNaBeira, nosMoradores = A.EstouroNosMoradores,
            nosZumbis = A.EstouroNosZumbis, raioDoFogo = A.RaioDoFogoDoGalao, segundosDoFogo = A.SegundosDoFogoDoGalao,
            barulho = 45f, tamanho = 1f, causa = "Queimou-se no estouro de um galão.",
        };

        /// <summary>
        /// O carro (28/11/2026): até 7 m; quem está colado nele quase morre (90; na beira, 12), os moradores (os rebeldes em volta
        /// dele) levam uma vez e meia; o fogo de 3,4 m no chão por 35 s; ouve-se a 110 m.
        /// </summary>
        public static readonly ForcaDaExplosao DoCarro = new ForcaDaExplosao
        {
            raio = 7f, noMeio = 90f, naBeira = 12f, nosMoradores = 1.5f, nosZumbis = 6f, raioDoFogo = 3.4f, segundosDoFogo = 35f,
            barulho = 110f, tamanho = 2.4f, causa = "Pego pela explosão de um carro.",
        };

        /// <summary>Quantas explosões nesta partida (o galão e o carro; o teste).</summary>
        public int Explosoes { get; private set; }

        static readonly RaycastHit[] _naLinhaDaExplosao = new RaycastHit[12];

        /// <summary>
        /// Só no anfitrião: uma explosão no <paramref name="centro"/>, com o fogo no <paramref name="chao"/>. O
        /// <paramref name="quem"/> (quem causou: o tiro no galão) leva o XP e é o autor do dano; o <paramref name="ignorar"/>
        /// (o carro que explode) não protege ninguém.
        /// </summary>
        public void Explodir(Vector3 centro, Vector3 chao, in ForcaDaExplosao f, JogadorRede quem, Rigidbody ignorar = null)
        {
            if (!IsServer || !IsSpawned) return;
            Explosoes++;
            float raio = f.raio;
            float queimando = quem != null ? FogoDoJogador.SegundosQueimandoDe(quem) : FogoDoJogador.SegundosQueimando;
            // os zumbis perto pegam fogo e levam o calor de uma vez
            ZombieManager.Instancia?.FogoNaArea(centro, raio, f.nosZumbis, quem, queimando);
            // os moradores e os jogadores: mais perto, mais (a parede no meio protege)
            foreach (var s in Sobrevivente.Todos.ToArray())
            {
                if (s == null || !s.AlvoValido) continue;
                Vector3 alvo = s.transform.position + Vector3.up;
                float d = Vector3.Distance(alvo, centro);
                if (d > raio || Escondido(centro, alvo, ignorar)) continue;
                float dano = Mathf.Lerp(f.noMeio, f.naBeira, d / raio) * f.nosMoradores;
                if (quem != null) s.LevarTiro(RegiaoDoSobrevivente.Tronco, dano, alvo, quem, false);
                else s.LevarGolpe(dano, centro);
            }
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned || j.Vida == null) continue;
                Vector3 alvo = j.transform.position + Vector3.up * 0.9f;
                float d = Vector3.Distance(alvo, centro);
                if (d > raio || Escondido(centro, alvo, ignorar)) continue;
                j.Vida.Dano(Mathf.Lerp(f.noMeio, f.naBeira, d / raio), centro, f.causa);
                if (j.Inventario != null) j.Inventario.DerrubarPneu(centro);   // (05/12/2026, Docs/29: a explosão derruba o pneu)
            }
            // o barulho: os zumbis em volta vêm ver
            ZombieManager.Barulho(centro, quem, f.barulho);
            // o combustível espalhado: uma área de fogo no chão, como a do molotov
            var a = new AreaDeFogo
            {
                id = _proximaArea++, centro = chao, dono = quem, raio = f.raioDoFogo, resta = f.segundosDoFogo,
                coberta = World.Tempo.SobTeto(chao), muralha = FogoDoJogador.MuralhaDe(quem),
            };
            _areas.Add(a);
            EstouroRpc(centro, a.id, chao, a.raio, a.resta, f.tamanho);
            DanoDaExplosaoNasConstrucoes(centro, f);   // (11/12/2026, a Parte C, lote 2: o muro e o portão perdem vida; ConstrucoesNoMundo.Invasao.cs)
        }

        // há uma parede entre a explosão e quem está perto? (o carro que explode e as pessoas em volta dele não contam)
        static bool Escondido(Vector3 de, Vector3 ate, Rigidbody ignorar)
        {
            if (ignorar == null) return Escondido(de, ate);
            var dir = ate - de;
            float dist = dir.magnitude;
            if (dist < 0.01f) return false;
            int n = Physics.RaycastNonAlloc(de, dir / dist, _naLinhaDaExplosao, dist, MascaraDoChao, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = _naLinhaDaExplosao[i].collider;
                if (col.attachedRigidbody != ignorar && col.gameObject.layer != Sobrevivente.Camada) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ o que cada cópia vê

        [Rpc(SendTo.ClientsAndHost)]
        void EstouroRpc(Vector3 centro, int area, Vector3 chao, float raio, float segundos, float tamanho)
        {
            MostrarAreaDeFogo(area, chao, raio, segundos);
            SomDoFogo.Estourar(centro);   // o baque e a labareda grande (19/11/2026)
            float t = Mathf.Max(0.5f, tamanho), rt = Mathf.Sqrt(t);
            bool grande = t > 1.5f;
            if (grande)
            {
                // (28/11/2026: o carro) o metal estourando por cima, e a tela de quem está perto treme
                var metal = Vehicles.SomDoCarro.Batida(10f);
                if (metal != null) Efeitos.Som(metal, centro, 1f, true, 90f);
                var local = JogadorRede.Local;
                if (local != null && local.TryGetComponent<MovimentoPrimeiraPessoa>(out var movimento) && movimento.enabled)
                {
                    float perto = Mathf.Clamp01(1f - (Vector3.Distance(local.transform.position, centro) - 3f) / (10f * t));
                    if (perto > 0f) movimento.Tremer(perto * perto);
                }
            }
            var go = new GameObject(grande ? "Explosão" : "Estouro do galão");
            go.transform.SetParent(transform, false);
            go.transform.position = centro;
            // a bola de fogo: um jorro de chamas grandes de uma vez, para os lados e para cima
            var bola = Fogo(go.transform, Vector3.zero, materialDoFogo, 2.4f, 0f, true, go.layer);
            var ps = bola.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = Mathf.RoundToInt(120 * t);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f * rt, 0.85f * rt);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f * rt, 6f * rt);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f * rt, 1.25f * rt);
            // (laranja e meio transparente: as chamas aditivas umas por cima das outras ficavam brancas, como uma nuvem)
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.16f, 0.7f), new Color(1f, 0.32f, 0.06f, 0.55f));
            main.gravityModifier = -0.3f;   // (o ar quente sobe)
            var emissao = ps.emission;
            emissao.rateOverTime = 0f;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Hemisphere;
            forma.radius = 0.35f * rt;
            ps.Emit(Mathf.RoundToInt(70 * t));
            // o clarão: a luz forte que apaga em meio segundo (a do carro, maior e um pouco mais demorada)
            var luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.6f, 0.25f);
            luz.range = 18f * rt;
            luz.intensity = 9f * rt;
            luz.shadows = LightShadows.None;
            go.AddComponent<ClaraoDoEstouro>().luz = luz;
            if (grande) BafoDeFumaca(go.transform, t);
            Destroy(go, grande ? 6f : 2.5f * rt);
        }

        // (28/11/2026: a explosão do carro) o bafo de fumaça preta que sobe junto com a bola de fogo e fica uns segundos
        static void BafoDeFumaca(Transform pai, float tamanho)
        {
            var material = Efeitos.MaterialDaNuvem;
            if (material == null) return;
            var go = new GameObject("Bafo de fumaça");
            go.transform.SetParent(pai, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f * tamanho, 3.2f * tamanho);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f * tamanho, 2.2f * tamanho);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.08f, 0.07f, 0.06f, 0.8f), new Color(0.22f, 0.2f, 0.18f, 0.7f));
            main.gravityModifier = -0.12f;
            main.maxParticles = 80;
            var emissao = ps.emission;
            emissao.rateOverTime = 0f;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Hemisphere;
            forma.radius = 0.6f * tamanho;
            var freio = ps.limitVelocityOverLifetime;
            freio.enabled = true;
            freio.limit = 0.8f;
            freio.dampen = 0.08f;
            var cresce = ps.sizeOverLifetime;
            cresce.enabled = true;
            cresce.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 2.2f));
            var cor = ps.colorOverLifetime;
            cor.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.08f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
            cor.color = g;
            var render = go.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial = material;
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            render.sortMode = ParticleSystemSortMode.Distance;
            ps.Emit(Mathf.RoundToInt(28 * tamanho));
        }
    }

    /// <summary>O clarão do galão que estourou (12/11/2026) e da explosão do carro (28/11/2026): a luz forte que apaga.</summary>
    public class ClaraoDoEstouro : MonoBehaviour
    {
        public Light luz;

        void Update()
        {
            if (luz == null) return;
            luz.intensity = Mathf.MoveTowards(luz.intensity, 0f, Time.deltaTime * 14f);
            if (luz.intensity <= 0f) luz.enabled = false;
        }
    }
}
