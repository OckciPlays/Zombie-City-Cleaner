using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.DiaZero
{
    /// <summary>
    /// A figura de um Oco na noite do colapso (24/11/2026, o Pedro: "precisa de maior ambientação, mais npcs (alguns mortos no
    /// chão e sendo devorados)"): só o desenho (o Oco_00_Original, sem a IA, sem colisão), em cada máquina igual:
    ///  - <b>o devorador</b> (29/11/2026, o Pedro: "no D0 agora, da para colocar alguns zumbis na posição de devorando alguns
    ///    npcs"): de quatro em cima do tronco de um corpo, mordendo (o "MorderNoChao", a pose do Oco que come os corpos dos NPCs,
    ///    Zumbi.Devorar.cs), com a boca no corpo; num a cada três corpos, dois. Quando um jogador chega a
    ///    <see cref="TrocaDoDevorador"/> m, a figura sai e, no anfitrião, nasce no lugar dela um Oco de verdade ainda comendo
    ///    (<see cref="LakewoodNaCena.NascerUmOcoNaFuga"/>): ele só se levanta do corpo e vem com um jogador a <see cref="Acorda"/>
    ///    m, um barulho ou o chamado de outro Oco;
    ///  - <b>o perseguidor</b>: correndo (o "Chase") atrás de quem foge, no rastro dele, 1,2 s atrás. Com um jogador a
    ///    <see cref="Acorda"/> m, a figura sai e nasce um Oco de verdade, virado para o jogador.
    /// (Antes, metade dos devoradores ficava de pé, curvada, e as figuras ficavam em volta dos pés do corpo.)
    /// </summary>
    public class FiguraDeOco : MonoBehaviour
    {
        public const float Acorda = 14f;
        /// <summary>(29/11/2026) A que distância de um jogador o devorador dá lugar ao Oco de verdade, ainda comendo (m).</summary>
        public const float TrocaDoDevorador = 30f;
        /// <summary>A figura de quatro sobe isto (m): no Humanoid do Oco de teste, o corpo afunda 16 cm no "MorderNoChao".</summary>
        public const float SubidaDeQuatro = 0.16f;

        /// <summary>O ponto do corpo onde ele morde (o devorador).</summary>
        public Vector3 corpo;
        /// <summary>Quem ele persegue (o perseguidor).</summary>
        public Transform presa;

        Animator _an;
        readonly Queue<(float t, Vector3 p)> _rastro = new Queue<(float, Vector3)>();

        public static FiguraDeOco Criar(Transform pai, Vector3 pos, float giro, string nome)
        {
            var prefab = Resources.Load<GameObject>("Oco_00_Original");
            if (prefab == null) return null;
            var go = Instantiate(prefab, pos, Quaternion.Euler(0f, giro, 0f), pai);
            go.name = nome;
            var teste = go.GetComponent<OcoDeTeste>();
            if (teste != null) { teste.enabled = false; Destroy(teste); }
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>())
                if (mb != null && !(mb is FiguraDeOco) && mb.GetType().Namespace != null && mb.GetType().Namespace.StartsWith("ZombieCityCleaner")) mb.enabled = false;
            var f = go.AddComponent<FiguraDeOco>();
            f._an = go.GetComponentInChildren<Animator>();
            if (f._an != null)
            {
                f._an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                f._an.applyRootMotion = false;
            }
            return f;
        }

        void Start()
        {
            if (_an == null) return;
            if (presa != null) _an.Play("Chase", 0, Random.value);
            // (26/11/2026) de quatro, mordendo o corpo (o "Zombie Biting" do Mixamo: Zumbi.Mixamo.cs); sem ele, o de antes. No
            // Humanoid do Oco de teste o corpo dele afunda 16 cm (os braços do Oco são mais compridos que os do Mixamo; nos
            // zumbis, a montagem o assenta no chão): a figura sobe isso (já no lugar: RefazerAsFiguras)
            else if (_an.HasState(0, Animator.StringToHash("MordendoNoChao")))
            {
                _an.Play("MordendoNoChao", 0, Random.value);
                _an.speed = Random.Range(0.85f, 1.1f);
            }
            else { _an.Play("RastejarParado", 0, Random.value); _an.speed = 0.8f; }
        }

        void Update()
        {
            // alguém chegou perto: a figura sai e (no anfitrião) nasce o de verdade (o do devorador, ainda comendo)
            float raio = presa != null ? Acorda : TrocaDoDevorador;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.Criado) continue;
                var d = j.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > raio * raio) continue;
                var rede = Unity.Netcode.NetworkManager.Singleton;
                if (rede != null && rede.IsServer && LakewoodNaCena.Instancia != null)
                {
                    if (presa != null) LakewoodNaCena.Instancia.NascerUmOcoNaFuga(transform.position, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                    else LakewoodNaCena.Instancia.NascerUmOcoNaFuga(transform.position - Vector3.up * SubidaDeQuatro, transform.eulerAngles.y, corpo);
                }
                Destroy(gameObject);
                return;
            }
            if (presa != null)
            {
                // no rastro de quem foge, 1,2 s atrás (o caminho dele é um laço: o rastro nunca corta)
                if (!presa.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
                _rastro.Enqueue((Time.time, presa.position));
                while (_rastro.Count > 1 && Time.time - _rastro.Peek().t > 1.2f) _rastro.Dequeue();
                var alvo = _rastro.Peek().p;
                var mover = alvo - transform.position;
                mover.y = 0f;
                if (mover.sqrMagnitude > 0.0004f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mover), Time.deltaTime * 8f);
                transform.position = alvo;
            }
        }
    }

    public partial class WoodcreekDoDiaZero
    {
        readonly List<FiguraDeOco> _figuras = new List<FiguraDeOco>();

        /// <summary>
        /// As figuras dos Ocos da noite (de novo a cada tentativa da fuga, <see cref="LakewoodNaCena"/>): um devorador em cada
        /// corpo (dois num a cada três), de quatro, com a boca no tronco ou na coxa, e um perseguidor atrás de cada terceiro de
        /// quem foge. Devolve quantas.
        /// </summary>
        public int RefazerAsFiguras()
        {
            foreach (var f in _figuras) if (f != null) Destroy(f.gameObject);
            _figuras.Clear();
            if (_caos == null) return 0;
            for (int i = 0; i < LugaresDasVitimas.Count; i++)
            {
                // (29/11/2026) o corpo está deitado de costas (Euler(-90, giro, 0), PorOsCorpos): dos pés (o ponto) para a
                // cabeça é o "para trás" do giro dele; a boca vai no tronco (a 1 m dos pés) ou na coxa (a 0,55 m), de um lado
                var (pes, giroDoCorpo) = LugaresDasVitimas[i];
                var giroDele = Quaternion.Euler(0f, giroDoCorpo, 0f);
                Vector3 paraACabeca = giroDele * Vector3.back, direita = giroDele * Vector3.right;
                int quantos = i % 3 == 1 ? 2 : 1;
                for (int k = 0; k < quantos; k++)
                {
                    float aoLongo = k == 0 ? (i % 2 == 0 ? 1.05f : 0.9f) : 0.55f;
                    Vector3 lado = (k == 0) == (i % 2 == 0) ? direita : -direita;
                    Vector3 boca = pes + paraACabeca * aoLongo;
                    Zumbi.LugarDeComer(boca, lado, out var raiz, out float giro);
                    raiz.y = pes.y - AlturaDosCorpos + FiguraDeOco.SubidaDeQuatro;
                    var f = FiguraDeOco.Criar(_caos, raiz, giro, $"Devorando o corpo {i + 1}{(k > 0 ? " (o segundo)" : "")}");
                    if (f == null) break;
                    f.corpo = boca;
                    _figuras.Add(f);
                }
            }
            var npcs = GetComponent<NpcsDoDiaZero>();
            if (npcs != null)
            {
                int k = 0;
                foreach (var n in npcs.Todos)
                {
                    if (n == null || n.Lugar == null || n.Lugar.rotina != Rotina.Correr) continue;
                    if (k++ % 3 != 1) continue;
                    var f = FiguraDeOco.Criar(_caos, n.transform.position - n.transform.forward * 4f, n.transform.eulerAngles.y, $"Perseguindo {n.name}");
                    if (f == null) break;
                    f.presa = n.transform;
                    _figuras.Add(f);
                }
            }
            return _figuras.Count;
        }
    }
}
