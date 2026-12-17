using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.UI;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10a, o projeto 7.4 e 16) O rádio da sala trancada do comando do Fort Crowley (o S5),
    /// no miúdo do setor, nesta máquina (sem rede): o chiado do rádio do bunker (o <c>SonsGravados.Um("Bunker", "radio")</c>, o
    /// mesmo do <see cref="RadioDoBunker"/>: um efeito do sfxjar, não música) em laço, pitch 0,9, alcance 30 m, no canal Objetos;
    /// e a mensagem da evacuação em legenda ("Rádio"), para o jogador local a ≤ 20 m do prédio, uma fala a cada 45 s, as 3 em
    /// ordem. Entre 20 e 30 m ouve-se o chiado sem a fala: de propósito. Sem o som gravado, fica mudo e só a legenda.
    /// </summary>
    public sealed class RadioDoForte : MonoBehaviour
    {
        /// <summary>As 3 falas (o projeto 16), em ordem.</summary>
        public static readonly string[] Falas =
        {
            "…aqui é o comando do Fort Crowley. A evacuação deste posto foi suspensa. Repito: suspensa.",
            "Todos os civis e militares: dirijam-se à Ilha Central. Barcos no píer norte do lago, a cada seis horas.",
            "Não tentem voltar à base. Não confiem em quem estiver sem farda… (chiado)… Ilha Central. Fim da mensagem.",
        };
        public const float Alcance = 30f, Volume = 0.22f, Tom = 0.9f, SegundosNaTela = 8f;

        /// <summary>O quadro do prédio do comando no mundo (o meio do chão, o giro) e a meia dele (x, z): a distância é até a caixa.</summary>
        public Matrix4x4 predio = Matrix4x4.identity;
        public Vector2 meiaDoPredio = new Vector2(10f, 6f);

        AudioSource _fonte;
        int _proximaFala;
        float _ultimaFala = float.NegativeInfinity;
        float _proximaOlhada;
        Matrix4x4 _paraOPredio;

        /// <summary>A última fala mostrada (o F1 e os testes): o índice e a distância.</summary>
        public static int UltimaFala { get; private set; } = -1;
        public static float UltimaDistancia { get; private set; } = -1f;

        void Start()
        {
            _paraOPredio = predio.inverse;
            var clip = SonsGravados.Um("Bunker", "radio");
            if (clip == null)
            {
                Debug.Log("[Rádio] sem o som gravado do rádio: só a legenda.");
                return;
            }
            _fonte = gameObject.AddComponent<AudioSource>();
            _fonte.clip = clip;
            _fonte.loop = true;
            _fonte.pitch = Tom;
            _fonte.spatialBlend = 1f;
            _fonte.rolloffMode = AudioRolloffMode.Linear;
            _fonte.minDistance = 1f;
            _fonte.maxDistance = Alcance;
            _fonte.playOnAwake = false;
            MixerDeSom.NoCanal(_fonte, CanalDoSom.Objetos, Volume);
            _fonte.time = Random.Range(0f, clip.length);
            _fonte.Play();
        }

        /// <summary>A distância (m, no plano) do ponto do mundo até a caixa do prédio (0 dentro).</summary>
        public float DistanciaDoPredio(Vector3 mundo)
        {
            var p = _paraOPredio.MultiplyPoint3x4(mundo);
            float dx = Mathf.Max(0f, Mathf.Abs(p.x) - meiaDoPredio.x), dz = Mathf.Max(0f, Mathf.Abs(p.z) - meiaDoPredio.y);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        void Update()
        {
            if (Time.time < _proximaOlhada) return;
            _proximaOlhada = Time.time + 0.5f;
            var eu = JogadorRede.Local;
            if (eu == null) return;
            float d = DistanciaDoPredio(eu.transform.position);
            if (d > RegrasDoLote3.RadioAte) return;
            if (Time.time - _ultimaFala < RegrasDoLote3.RadioACada) return;
            _ultimaFala = Time.time;
            int k = _proximaFala;
            _proximaFala = (_proximaFala + 1) % Falas.Length;
            UltimaFala = k;
            UltimaDistancia = d;
            LegendasNaTela.Mostrar("Rádio", Falas[k], SegundosNaTela);
            Debug.Log($"[Rádio] fala {k + 1} para o jogador a {d:0} m");
        }
    }
}
