using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12-13/12/2026, a Parte C, lote 3, onda 2: o F13, o projeto 12.2) O gerador da masmorra, na oficina da usina: o gatilho no
    /// gerador amarelo do kit (a peça "Oficina"), a linha do E (com galão: "Abastecer o gerador (galão)", que pede ao anfitrião
    /// pelo <see cref="SobreviventesDoMundo.PedirGalaoNoGerador"/>; sem: "Sem galão."; ligado: "O gerador está roncando."), a luz
    /// e o ronco (o mesmo do gerador do refúgio) em toda máquina pelo <see cref="SobreviventesDoMundo.GeradorLigado"/> (o gancho
    /// AoMudarOGerador não avisa quando o tempo acaba: aqui se olha a cada 0,5 s). O barulho para os zumbis é do
    /// <see cref="RoncoDaUsina"/> (fora das peças: vale com o anfitrião longe). Sem rede própria: o estado é o geradorAte do F0.
    /// </summary>
    public sealed class GeradorDaUsina : Interagivel
    {
        /// <summary>As linhas do E.</summary>
        public const string Abastecer = "Abastecer o gerador (galão)", Roncando = "O gerador está roncando.";
        const int OpcaoAbastecer = 1, LinhaDoAviso = -1;
        const float OlharACada = 0.5f;

        Light _luz;
        AudioSource _som;
        bool _ligado;
        float _proximoOlhar;
        static bool _avisouSemSom;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarOGerador() => _avisouSemSom = false;

        /// <summary>
        /// Põe o gerador: um filho de 'pai' (a peça da oficina) com o gatilho do tamanho da caixa do gerador ('caixa', no quadro da
        /// peça, o meio da caixa) e a luz em 'luz' (no mundo).
        /// </summary>
        public static GeradorDaUsina Por(Transform pai, AberturaDoKit caixa, Vector3 luz)
        {
            var go = new GameObject("Gerador da masmorra");
            go.transform.SetParent(pai, false);
            go.transform.SetLocalPositionAndRotation(caixa.Meio - new Vector3(0f, caixa.Tamanho.y * 0.5f, 0f), Quaternion.Euler(0f, caixa.Giro, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, caixa.Tamanho.y * 0.5f, 0f);
            col.size = caixa.Tamanho + Vector3.one * 0.2f;
            var g = go.AddComponent<GeradorDaUsina>();

            var lampada = new GameObject("Lampada");
            lampada.transform.SetParent(go.transform, false);
            lampada.transform.position = luz;
            var l = lampada.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 20f;
            l.intensity = 2.5f;
            l.color = new Color(1f, 0.92f, 0.75f);
            l.shadows = LightShadows.None;
            l.enabled = false;
            g._luz = l;

            var som = go.AddComponent<AudioSource>();
            som.clip = Combat.SonsGravados.Um("Carro", "motor_a_2_");
            som.loop = true;
            som.playOnAwake = false;
            som.spatialBlend = 1f;
            som.rolloffMode = AudioRolloffMode.Linear;
            som.minDistance = 3f;
            som.maxDistance = 30f;
            som.pitch = 0.7f;
            som.dopplerLevel = 0f;
            Combat.MixerDeSom.NoCanal(som, Combat.CanalDoSom.Veiculos, 0.35f);
            if (som.clip == null && !_avisouSemSom)
            {
                _avisouSemSom = true;
                Debug.LogWarning("[Gerador] Sem o som do motor (SonsGravados Carro/motor_a_2_): o gerador da usina fica mudo.");
            }
            g._som = som;
            g.Olhar(true);
            return g;
        }

        void Update()
        {
            if (Time.time < _proximoOlhar) return;
            _proximoOlhar = Time.time + OlharACada;
            Olhar(false);
        }

        void OnDisable()
        {
            // (a peça desmontada: o ronco para; ao voltar, o Olhar liga de novo)
            if (_som != null && _som.isPlaying) _som.Stop();
            if (_luz != null) _luz.enabled = false;
            _ligado = false;
        }

        // a luz e o ronco pelo estado da rede
        void Olhar(bool primeiro)
        {
            bool ligado = SobreviventesDoMundo.GeradorLigado;
            if (ligado != _ligado || primeiro)
            {
                bool mudou = ligado != _ligado;
                _ligado = ligado;
                if (_luz != null) _luz.enabled = ligado;
                if (_som != null && _som.clip != null)
                {
                    if (ligado && !_som.isPlaying) _som.Play();
                    else if (!ligado && _som.isPlaying) _som.Stop();
                }
                if (mudou) Debug.Log(ligado ? $"[Gerador] ligado (faltam {SobreviventesDoMundo.GeradorFalta:0} s; a luz e o ronco nesta máquina)." : "[Gerador] parou.");
            }
        }

        public override string Dica(ArmaJogador quem) => SobreviventesDoMundo.GeradorLigado ? Roncando : TemGalao(quem) ? Abastecer : SobreviventesDoMundo.SemGalaoNoGerador;

        public override void Usar(ArmaJogador quem) => UsarOpcao(quem, OpcaoAbastecer);

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (SobreviventesDoMundo.GeradorLigado)
                lista.Add(new OpcaoDoE { texto = $"{Roncando} ({Minutos(SobreviventesDoMundo.GeradorFalta)})", pronto = true, dono = this, id = LinhaDoAviso });
            if (TemGalao(quem)) lista.Add(new OpcaoDoE { texto = Abastecer, dono = this, id = OpcaoAbastecer });
            else if (!SobreviventesDoMundo.GeradorLigado) lista.Add(new OpcaoDoE { texto = SobreviventesDoMundo.SemGalaoNoGerador, pronto = true, dono = this, id = LinhaDoAviso });
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id != OpcaoAbastecer || quem == null) return;
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null) return;
            if (!TemGalao(quem))
            {
                Debug.Log("[Gerador] sem galão com gasolina na mochila.");
                return;
            }
            sdm.PedirGalaoNoGerador();
        }

        public override void SeguradoOpcao(ArmaJogador quem, int id) { }

        static bool TemGalao(ArmaJogador quem) => quem != null && SobreviventesDoMundo.GalaoDaUsina(quem.Inventario, out _);

        static string Minutos(float s)
        {
            int t = Mathf.CeilToInt(s);
            return $"{t / 60}:{t % 60:00}";
        }
    }

    /// <summary>
    /// (12-13/12/2026, a Parte C, lote 3, onda 2: o F13) O barulho do gerador da usina para os zumbis, só no anfitrião: com o gerador
    /// ligado, a cada 30 s (o primeiro ao ligar), nos 2 pontos do kit (a oficina e a travessa do salão), raio 50 m. Fora das peças
    /// (um objeto do LugaresNaCena, posto uma vez com as peças da usina): o anfitrião longe da usina com um cliente lá dentro
    /// ainda ouve o ronco.
    /// </summary>
    public sealed class RoncoDaUsina : MonoBehaviour
    {
        Vector3[] _pontos = new Vector3[0];
        float _proximo;
        bool _ligado;
        static RoncoDaUsina _um;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarORonco() => _um = null;

        /// <summary>Põe (ou troca) o ronco da usina, filho de 'pai', com os pontos do barulho no mundo.</summary>
        public static RoncoDaUsina Por(Transform pai, Vector3[] pontos)
        {
            if (_um != null) Destroy(_um.gameObject);
            var go = new GameObject("Ronco do gerador da usina");
            go.transform.SetParent(pai, false);
            _um = go.AddComponent<RoncoDaUsina>();
            _um._pontos = pontos ?? new Vector3[0];
            return _um;
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;
            bool ligado = SobreviventesDoMundo.GeradorLigado;
            if (ligado && !_ligado) _proximo = 0f;   // (o primeiro barulho ao ligar)
            _ligado = ligado;
            if (!ligado || Time.time < _proximo) return;
            _proximo = Time.time + RegrasDoLote3.GeradorACada;
            // (16/12/2026, o conserto do Play, D2 da usina) o ronco acorda também os de longe (o salão inteiro e o corredor)
            foreach (var p in _pontos) Zombies.ZombieManager.BarulhoQueAcorda(p, RegrasDoLote3.BarulhoDoGerador, RegrasDoLote3.GeradorACada);
            Debug.Log($"[Gerador] barulho ({_pontos.Length} pontos, {RegrasDoLote3.BarulhoDoGerador:0} m).");
        }
    }
}
