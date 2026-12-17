using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o módulo C3, a seção 12.3 do projeto) O Oco do espantalho, como se vê. Um
    /// componente do <see cref="LugaresNaCena"/>, nas duas máquinas e sem rede (o cliente não precisa saber do Preso: a
    /// posição basta).
    /// <list type="bullet">
    /// <item>Para cada poste montado (as peças "o poste do espantalho" dos montadores), acha o Oco a ≤ 0,5 m do
    /// <see cref="KitDaFazenda.PeDoOcoNoPoste"/> e parado; no LateUpdate (depois do Animator), gira os ossos dos braços para os
    /// pulsos na travessa (<see cref="KitDaFazenda.PulsoEsquerdoNoPoste"/> e o direito: abertos a ~80°) e põe o chapéu de
    /// palha na cabeça dele.</item>
    /// <item>Sem Oco, o chapéu fica na travessa. Quando o Oco se afasta mais de 1 m do poste (soltou) ou morre, o chapéu cai
    /// no chão, no pé do poste, até a peça sair. Se o Oco some (o pool), o chapéu volta à travessa.</item>
    /// </list>
    /// O chapéu não é filho do osso (o Oco do pool some com os filhos dele): a pose dele é posta a cada LateUpdate.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class PoseDoEspantalho : MonoBehaviour
    {
        const string NomeDoPoste = "o poste do espantalho";
        const float AchaA = 0.5f, SoltouA = 1f, AcimaDaCabeca = 0.17f;

        sealed class Poste
        {
            public PecaDoLugar Peca;
            public LugarDaParteC Lugar;
            public GameObject Chapeu;
            public Zumbi Oco;
            public bool Caiu, Logou, SemOssos;
            public Transform BracoE, AntebracoE, MaoE, BracoD, AntebracoD, MaoD, Cabeca;
        }

        readonly Dictionary<PecaDoLugar, Poste> _postes = new Dictionary<PecaDoLugar, Poste>();
        readonly List<PecaDoLugar> _sairam = new List<PecaDoLugar>();
        float _proximaProcura;
        Mesh _malhaDoChapeu;

        /// <summary>Quantos postes estão na cena e quantos têm o Oco preso agora (o F1).</summary>
        public int Postes => _postes.Count;
        public int ComOco
        {
            get
            {
                int n = 0;
                foreach (var p in _postes.Values) if (p.Oco != null) n++;
                return n;
            }
        }

        public static PoseDoEspantalho Instancia { get; private set; }

        void OnEnable() => Instancia = this;

        void OnDisable()
        {
            if (Instancia == this) Instancia = null;
        }

        void OnDestroy()
        {
            foreach (var p in _postes.Values) if (p.Chapeu != null) Destroy(p.Chapeu);
            _postes.Clear();
            if (_malhaDoChapeu != null) Destroy(_malhaDoChapeu);
        }

        Mesh MalhaDoChapeu()
        {
            if (_malhaDoChapeu != null) return _malhaDoChapeu;
            var vis = MalhaDeObra.Emprestar();
            KitDaFazenda.ChapeuDePalha(vis, Matrix4x4.identity, new System.Random(5));
            _malhaDoChapeu = vis.ParaMesh("O chapéu de palha do espantalho");
            MalhaDeObra.Devolver(vis);
            return _malhaDoChapeu;
        }

        void Update()
        {
            var ln = LugaresNaCena.Instancia;
            if (ln == null) return;
            // os postes que entraram e os que saíram
            _sairam.Clear();
            foreach (var par in _postes)
                if (par.Key.Objeto == null) _sairam.Add(par.Key);
            foreach (var k in _sairam)
            {
                if (_postes[k].Chapeu != null) Destroy(_postes[k].Chapeu);
                _postes.Remove(k);
            }
            // os postes que entraram: a cada 0,25 s (11/12/2026, a revisão do C3: o Montadores é um IEnumerable, e o foreach
            // nele aloca; as peças entram em fatias, e o chapéu de um poste novo pode esperar um quarto de segundo)
            float agora = Time.time;
            if (agora >= _proximaProcura)
            {
                _proximaProcura = agora + 0.25f;
                foreach (var m in ln.Montadores)
                {
                    if (m == null) continue;
                    foreach (var peca in m.Pecas)
                    {
                        if (peca.Nome != NomeDoPoste || peca.Objeto == null || _postes.ContainsKey(peca)) continue;
                        var chapeu = new GameObject("O chapéu de palha");
                        chapeu.transform.SetParent(peca.Objeto.transform, false);
                        chapeu.AddComponent<MeshFilter>().sharedMesh = MalhaDoChapeu();
                        var r = peca.Objeto.GetComponent<MeshRenderer>();
                        chapeu.AddComponent<MeshRenderer>().sharedMaterial = r != null ? r.sharedMaterial : null;
                        _postes[peca] = new Poste { Peca = peca, Lugar = m.Lugar, Chapeu = chapeu };
                    }
                }
            }
            if (_postes.Count == 0) return;
            // (a revisão do C3: a lista do ZombieManager, os de verdade no anfitrião e as cópias no cliente, sem o
            // FindObjectsByType)
            var zm = ZombieManager.Instancia;
            var zumbis = zm != null ? zm.Visiveis() : null;
            foreach (var p in _postes.Values) Rever(p, zumbis);
        }

        // o Oco do poste: o preso (parado a ≤ 0,5 m do ponto), o que soltou (> 1 m) ou morreu (o chapéu cai) e o que sumiu
        void Rever(Poste p, IReadOnlyList<Zumbi> zumbis)
        {
            var poste = p.Peca.Objeto.transform;
            var ponto = poste.TransformPoint(KitDaFazenda.PeDoOcoNoPoste);
            if (p.Oco != null)
            {
                var z = p.Oco;
                if (z == null || !z.isActiveAndEnabled)
                {
                    p.Oco = null;   // (o pool: volta à travessa)
                    return;
                }
                if (z.Morto || Plano(z.transform.position - ponto) > SoltouA)
                {
                    p.Oco = null;
                    p.Caiu = true;
                }
                else if (p.Cabeca == null && !p.SemOssos) PegarOsOssos(p, z);   // (o T3: o Animator desligado quando o Oco foi preso de longe)
                return;
            }
            if (p.Caiu || zumbis == null) return;
            for (int k = 0; k < zumbis.Count; k++)
            {
                var z = zumbis[k];
                if (z == null || !z.isActiveAndEnabled || z.Morto) continue;
                if (z.Atual != Zumbi.Estado.Parado && !z.Preso) continue;
                if (Plano(z.transform.position - ponto) > AchaA) continue;
                Prender(p, z);
                break;
            }
        }

        static float Plano(Vector3 d) => new Vector2(d.x, d.z).magnitude;

        void Prender(Poste p, Zumbi z)
        {
            p.Oco = z;
            PegarOsOssos(p, z);
            if (!p.Logou)
            {
                p.Logou = true;
                Debug.Log($"[Espantalho] {p.Lugar?.NomeNaTela ?? "?"}: o espantalho no poste (giro {p.Peca.Giro:0}){(p.Cabeca == null ? ", ainda sem os ossos (o Animator desligado de longe: o chapéu no pescoço até ele ligar)" : "")}.");
            }
        }

        // (11/12/2026, o T3) os ossos dos braços e a cabeça. O Oco preso de longe tem o Animator desligado (o Zumbi desliga longe e
        // fora da vista) e o isHuman dá falso: o Rever chama de novo enquanto a cabeça faltar, até o Animator ligar perto
        static void PegarOsOssos(Poste p, Zumbi z)
        {
            p.SemOssos = false;
            var a = z.animador;
            if (a != null && a.isActiveAndEnabled && a.isHuman)
            {
                p.BracoE = a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                p.AntebracoE = a.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                p.MaoE = a.GetBoneTransform(HumanBodyBones.LeftHand);
                p.BracoD = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
                p.AntebracoD = a.GetBoneTransform(HumanBodyBones.RightLowerArm);
                p.MaoD = a.GetBoneTransform(HumanBodyBones.RightHand);
                p.Cabeca = a.GetBoneTransform(HumanBodyBones.Head);
            }
            else if (a != null && a.isActiveAndEnabled)
            {
                // (o T3, rodada 1d: os Ocos têm o Avatar genérico, o "<modelo>_Generico", e o isHuman dá falso mesmo perto: os
                // ossos pelo nome do esqueleto deles; sem a cabeça, não procura de novo a cada quadro)
                var raiz = a.transform;
                // (os dois jeitos de nomear: o do Unreal, upperarm_l, e o do Blender, upper_arm.L, que é o dos corpos no jogo)
                p.BracoE = Osso(raiz, "upperarm_l", "upper_arm.L"); p.AntebracoE = Osso(raiz, "lowerarm_l", "forearm.L"); p.MaoE = Osso(raiz, "hand_l", "hand.L");
                p.BracoD = Osso(raiz, "upperarm_r", "upper_arm.R"); p.AntebracoD = Osso(raiz, "lowerarm_r", "forearm.R"); p.MaoD = Osso(raiz, "hand_r", "hand.R");
                p.Cabeca = Osso(raiz, "head", "head");
                p.SemOssos = p.Cabeca == null;
            }
            else p.BracoE = p.AntebracoE = p.MaoE = p.BracoD = p.AntebracoD = p.MaoD = p.Cabeca = null;
        }

        static Transform Osso(Transform t, string nome, string outro)
        {
            if (t.name == nome || t.name == outro) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = Osso(t.GetChild(i), nome, outro);
                if (r != null) return r;
            }
            return null;
        }

        void LateUpdate()
        {
            foreach (var p in _postes.Values)
            {
                if (p.Peca.Objeto == null || p.Chapeu == null) continue;
                var poste = p.Peca.Objeto.transform;
                var chapeu = p.Chapeu.transform;
                if (p.Oco != null && p.Oco.isActiveAndEnabled)
                {
                    var pulsoA = poste.TransformPoint(KitDaFazenda.PulsoEsquerdoNoPoste);
                    var pulsoB = poste.TransformPoint(KitDaFazenda.PulsoDireitoNoPoste);
                    // (cada braço vai ao pulso do lado dele: o mais perto do ombro)
                    if (p.BracoE != null && p.BracoD != null)
                    {
                        bool troca = (p.BracoE.position - pulsoA).sqrMagnitude > (p.BracoE.position - pulsoB).sqrMagnitude;
                        Esticar(p.BracoE, p.AntebracoE, p.MaoE, troca ? pulsoB : pulsoA);
                        Esticar(p.BracoD, p.AntebracoD, p.MaoD, troca ? pulsoA : pulsoB);
                    }
                    // o chapéu na cabeça (o giro do corpo, um pouco inclinado para trás)
                    var z = p.Oco.transform;
                    var topo = p.Cabeca != null ? p.Cabeca.position + Vector3.up * AcimaDaCabeca : z.position + Vector3.up * 1.85f;
                    chapeu.SetPositionAndRotation(topo, Quaternion.Euler(-8f, z.eulerAngles.y, 4f));
                }
                else if (p.Caiu)
                    chapeu.SetLocalPositionAndRotation(new Vector3(0.45f, 0.03f, -0.55f), Quaternion.Euler(0f, 37f, 172f));
                else
                    chapeu.SetLocalPositionAndRotation(new Vector3(-0.42f, KitDaFazenda.AlturaDaTravessa + 0.05f, -0.11f), Quaternion.Euler(0f, 15f, 10f));
            }
        }

        // o braço inteiro para o alvo: o braço gira até a mão apontar para ele, e o antebraço endireita até a mão chegar perto
        static void Esticar(Transform braco, Transform antebraco, Transform mao, Vector3 alvo)
        {
            if (braco == null || antebraco == null || mao == null) return;
            var de = mao.position - braco.position;
            var para = alvo - braco.position;
            if (de.sqrMagnitude > 1e-6f && para.sqrMagnitude > 1e-6f)
                braco.rotation = Quaternion.FromToRotation(de, para) * braco.rotation;
            var de2 = mao.position - antebraco.position;
            var para2 = alvo - antebraco.position;
            if (de2.sqrMagnitude > 1e-6f && para2.sqrMagnitude > 1e-6f)
                antebraco.rotation = Quaternion.FromToRotation(de2, para2) * antebraco.rotation;
        }

        /// <summary>A ação 33 e a 32: o primeiro poste na cena (o objeto) e o Oco dele (ou null).</summary>
        public bool PrimeiroPoste(out Transform poste, out Zumbi oco)
        {
            foreach (var p in _postes.Values)
            {
                if (p.Peca.Objeto == null) continue;
                poste = p.Peca.Objeto.transform;
                oco = p.Oco;
                return true;
            }
            poste = null;
            oco = null;
            return false;
        }
    }

    // (o C3) os componentes do C3 no LugaresNaCena: a pose do espantalho e o milharal
    public sealed partial class LugaresNaCena
    {
        partial void LigarOsOutros()
        {
            if (GetComponent<PoseDoEspantalho>() == null) gameObject.AddComponent<PoseDoEspantalho>();
            if (GetComponent<MilharalDoMundo>() == null) gameObject.AddComponent<MilharalDoMundo>();
        }
    }
}
