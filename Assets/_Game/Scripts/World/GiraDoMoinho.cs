using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o módulo C3, a seção 12.2 do projeto) O rotor do moinho que gira. O inscrito
    /// do C3 no <see cref="GanchosDaParteC.AoMontarAObra"/> faz, para cada <see cref="PecaQueGira"/> da obra pronta, um filho
    /// da obra com a malha (o ParaMesh aqui, na main thread; a MalhaDeObra volta ao estoque) e este componente, que gira em
    /// volta do z local a 25°/s × (0,4 + <see cref="Tempo.Vento"/>), num sentido fixo pela semente da obra. Parado na
    /// queimada (fora do Antes). Sai com a obra (o <see cref="GanchosDaParteC.AoTirarAObra"/>), e a malha é destruída no
    /// OnDestroy. Sem rede: as duas máquinas giram pelo próprio relógio (o ângulo não precisa bater).
    /// </summary>
    public sealed class GiraDoMoinho : MonoBehaviour
    {
        /// <summary>Os rotores na cena (a ação 36 do F1 acha o mais perto).</summary>
        public static readonly List<GiraDoMoinho> Todos = new List<GiraDoMoinho>();

        /// <summary>Graus por segundo com o vento 0,6 (o 25°/s do projeto vezes 0,4 + o vento).</summary>
        public const float GrausPorSegundo = 25f;

        /// <summary>O índice do lote da obra (em TodosOsLotes).</summary>
        public int Lote { get; private set; } = -1;
        /// <summary>Parado pela obra (a queimada).</summary>
        public bool ParadoPelaObra { get; private set; }
        /// <summary>Parado pela ação 36 do F1 (só na sessão; volta a girar com a obra nova).</summary>
        public bool ParadoNoTeste;
        /// <summary>Gira agora.</summary>
        public bool Girando => !ParadoPelaObra && !ParadoNoTeste;

        Quaternion _base;
        float _angulo, _sentido = 1f;
        Mesh _malha;
        Renderer _desenho;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar() => Todos.Clear();

        // depois do SubsystemRegistration (que zera os ganchos da Parte C): a inscrição a cada Play (o molde do CaixasDosLugares)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Inscrever()
        {
            GanchosDaParteC.AoMontarAObra -= AoMontarAObra;
            GanchosDaParteC.AoMontarAObra += AoMontarAObra;
            GanchosDaParteC.AoTirarAObra -= AoTirarAObra;
            GanchosDaParteC.AoTirarAObra += AoTirarAObra;
        }

        static void AoMontarAObra(int lote, GameObject go, ObraPronta p)
        {
            try
            {
                if (go == null || p == null || p.QueGiram == null || p.QueGiram.Count == 0) return;
                // (a obra montada de novo não fica com dois rotores)
                foreach (var velho in go.GetComponentsInChildren<GiraDoMoinho>(true)) Destroy(velho.gameObject);
                var obra = go.GetComponent<MeshRenderer>();
                var material = obra != null ? obra.sharedMaterial : null;
                bool parado = !LakewoodNaCena.NoAntes && p.Plano?.Fazenda != null && p.Plano.Fazenda.Estado == EstadoDaFazenda.Queimada;
                int semente = p.Plano != null ? p.Plano.Semente : lote;
                foreach (var peca in p.QueGiram)
                {
                    if (peca.Malha == null) continue;
                    var filho = new GameObject(string.IsNullOrEmpty(peca.Nome) ? "A peça que gira" : peca.Nome);
                    filho.transform.SetParent(go.transform, false);
                    filho.transform.SetLocalPositionAndRotation(peca.Lugar, peca.Giro);
                    var malha = peca.Malha.ParaMesh($"{go.name}: {filho.name}");
                    MalhaDeObra.Devolver(peca.Malha);
                    filho.AddComponent<MeshFilter>().sharedMesh = malha;
                    var mr = filho.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = material;
                    var g = filho.AddComponent<GiraDoMoinho>();
                    g.Lote = lote;
                    g._malha = malha;
                    g._desenho = mr;
                    g._base = peca.Giro;
                    g.ParadoPelaObra = parado;
                    uint s = (uint)semente * 2654435761u;
                    g._sentido = (s & 1u) == 0u ? 1f : -1f;
                    g._angulo = (s >> 8) % 360u;
                    filho.transform.localRotation = g._base * Quaternion.Euler(0f, 0f, g._angulo);
                }
                p.QueGiram.Clear();   // (as malhas já voltaram ao estoque)
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Moinho] O rotor da obra do lote {lote} deu erro: {e}");
            }
        }

        static void AoTirarAObra(int lote)
        {
            for (int i = Todos.Count - 1; i >= 0; i--)
            {
                var g = Todos[i];
                if (g != null && g.Lote == lote) Destroy(g.gameObject);
            }
        }

        void OnEnable() => Todos.Add(this);

        void OnDisable() => Todos.Remove(this);

        void OnDestroy()
        {
            if (_malha != null) Destroy(_malha);
            _malha = null;
        }

        void Update()
        {
            if (!Girando || (_desenho != null && !_desenho.isVisible)) return;
            _angulo = Mathf.Repeat(_angulo + _sentido * GrausPorSegundo * (0.4f + Mathf.Max(0f, Tempo.Vento)) * Time.deltaTime, 360f);
            transform.localRotation = _base * Quaternion.Euler(0f, 0f, _angulo);
        }

        /// <summary>O rotor mais perto do ponto (no mundo), ou null.</summary>
        public static GiraDoMoinho MaisPerto(Vector3 ponto, out float distancia)
        {
            distancia = float.MaxValue;
            GiraDoMoinho melhor = null;
            foreach (var g in Todos)
            {
                if (g == null) continue;
                float d = Vector3.Distance(g.transform.position, ponto);
                if (d < distancia) { distancia = d; melhor = g; }
            }
            return melhor;
        }
    }
}
