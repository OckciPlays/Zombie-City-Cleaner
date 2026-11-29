using UnityEngine;
using ZombieCityCleaner.Fauna;
using ZombieCityCleaner.Network;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Video;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A tela de entrada no Lakewood (27/11/2026, a pedido: "bastante lag nos primeiros segundos quando entramos na partida;
    /// talvez loading maior?"). No Lakewood, fora do Dia 0, o jogador nascia logo que a partida abria, e o que o mundo
    /// sorteado deixava para a tela de carregamento (o MundoDaPartida, que não existe nesta cena) caía no jogo:
    ///  - os cortes dos Ocos (456 passos, de 3 a 15 ms cada, um por quadro: de 9 a 34 s) e o pool deles;
    ///  - o sorteio dos lugares dos bichos (as cavernas, os covis e os brejos: FaunaDoMundo.Lugares.cs), 30 a 40 ms por
    ///    quadro por uns 20 s;
    ///  - o aquecimento dos shaders da gravação (AquecimentoDosShaders), que nesta cena nem andava;
    ///  - e o primeiro desenho de tudo (o HUD, o chão em volta): o primeiro quadro levava 790 ms.
    /// Agora, em cada máquina, a tela cobre do começo da partida até tudo isso ficar pronto (com o orçamento grande, a tela na
    /// frente) e mais uns quadros leves seguidos. Com ela na frente, o jogador não recebe comandos (MenuOnline.Controla) e, no
    /// anfitrião, os Ocos não ferem quem está entrando (ZombieManager.Ferir). No Dia 0 (que tem as telas dele) e na
    /// passagem dos 5 anos, ela não aparece; quando a passagem acaba, ela termina o que faltar.
    /// </summary>
    public class EntradaNoMundo : MonoBehaviour
    {
        /// <summary>A tela de entrada está na frente (nesta máquina).</summary>
        public static bool Cobrindo { get; private set; }

        // os limites, por segurança: passando deles, o jogo abre sem esperar o resto
        const float MaximoDosZumbis = 90f, MaximoDosBichos = 60f, MaximoDaEstabilidade = 5f;
        // os quadros leves seguidos (abaixo de 45 ms) que fecham a entrada, e o mínimo com o jogador já na cena
        const int QuadrosLeves = 15;
        const float QuadroLeveMs = 45f, MinimoDepoisDeNascer = 1.2f;

        static bool _liberada;
        static float _comecou = -1f, _nasceuEm = -1f, _estavelDesde = -1f;
        static int _leves;
        static float _tZumbis = -1f, _tGraficos = -1f, _tBichos = -1f;
        static string _etapa = "Entrando no mundo";
        static float _progresso;

        GUIStyle _titulo, _texto, _etapaEstilo;
        float _uDosEstilos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            Zerar();
            var go = new GameObject("Entrada no mundo");
            DontDestroyOnLoad(go);
            go.AddComponent<EntradaNoMundo>();
        }

        static void Zerar()
        {
            Cobrindo = false;
            _liberada = false;
            _comecou = _nasceuEm = _estavelDesde = -1f;
            _leves = 0;
            _tZumbis = _tGraficos = _tBichos = -1f;
            _etapa = "Entrando no mundo";
            _progresso = 0f;
        }

        void Update()
        {
            var sessao = SessaoOnline.Instancia;
            var lw = MundoDeLakewood.Instancia;
            bool naPartida = sessao != null && sessao.Atual == SessaoOnline.Estado.Conectado && LakewoodNaCena.Instancia != null
                             && lw != null && lw.IsSpawned;
            if (!naPartida)
            {
                if (_comecou >= 0f || _liberada || Cobrindo) Zerar();
                return;
            }
            // o Dia 0 e a passagem dos 5 anos têm as telas deles (DiaZeroDaPartida); o vídeo, as tomadas dele
            if (_liberada || ModoVideo.Ligado || lw.NoDiaZero || DiaZero.DiaZeroDaPartida.NaPassagem)
            {
                Cobrindo = false;
                return;
            }
            float agora = Time.realtimeSinceStartup;
            if (_comecou < 0f) _comecou = agora;
            Cobrindo = true;
            float espera = agora - _comecou;

            // os Ocos: os cortes e o pool (com a tela na frente, o orçamento grande: ZombieManager.Pedacos.cs)
            var zumbis = ZombieManager.Instancia;
            bool zumbisProntos = zumbis == null || !zumbis.IsSpawned || (zumbis.CortesProntos && zumbis.PoolPronto) || espera > MaximoDosZumbis;
            _tZumbis = !zumbisProntos ? -1f : _tZumbis < 0f ? espera : _tZumbis;
            // os shaders da gravação (até 60 s, por segurança, lá dentro)
            bool graficosProntos = AquecimentoDosShaders.Andar();
            _tGraficos = !graficosProntos ? -1f : _tGraficos < 0f ? espera : _tGraficos;
            // os lugares dos bichos (com a tela na frente, o orçamento grande: FaunaDoMundo.Lugares.cs; a fauna nasce uns quadros
            // depois da partida, e até lá conta como pronta: o tempo anotado é o da última vez que ficou pronto)
            bool bichosProntos = FaunaDoMundo.Instancia == null || FaunaDoMundo.LugaresProntos || espera > MaximoDosBichos;
            _tBichos = !bichosProntos ? -1f : _tBichos < 0f ? espera : _tBichos;

            var jogador = JogadorRede.Local;
            if (jogador != null && _nasceuEm < 0f) _nasceuEm = agora;

            if (!zumbisProntos)
            {
                _etapa = $"Preparando os zumbis ({zumbis.ProgressoDosCortes * 100f:0}%)";
                _progresso = 0.1f + 0.5f * zumbis.ProgressoDosCortes;
                return;
            }
            if (!graficosProntos)
            {
                _etapa = $"Preparando os gráficos ({AquecimentoDosShaders.Progresso * 100f:0}%)";
                _progresso = 0.6f + 0.15f * AquecimentoDosShaders.Progresso;
                return;
            }
            if (!bichosProntos)
            {
                _etapa = $"Espalhando os bichos ({FaunaDoMundo.ProgressoDosLugares * 100f:0}%)";
                _progresso = 0.75f + 0.15f * FaunaDoMundo.ProgressoDosLugares;
                return;
            }
            // e o mundo em volta: o jogador na cena há um pouco, e uns quadros leves seguidos (o primeiro desenho do HUD, do chão
            // e das sombras em volta passa aqui, coberto)
            _etapa = "Arrumando o mundo em volta";
            _progresso = 0.9f + 0.1f * Mathf.Clamp01(_leves / (float)QuadrosLeves);
            if (jogador == null || agora - _nasceuEm < MinimoDepoisDeNascer) return;
            if (_estavelDesde < 0f) _estavelDesde = agora;
            _leves = Time.unscaledDeltaTime * 1000f < QuadroLeveMs ? _leves + 1 : 0;
            if (_leves < QuadrosLeves && agora - _estavelDesde < MaximoDaEstabilidade) return;
            _liberada = true;
            Cobrindo = false;
            Debug.Log($"[Entrada] O jogo abriu em {espera:F1} s (os zumbis prontos em {_tZumbis:F1} s, os gráficos em {_tGraficos:F1} s, " +
                      $"os bichos em {_tBichos:F1} s; {(_leves >= QuadrosLeves ? $"{QuadrosLeves} quadros leves" : "sem os quadros leves, pelo tempo")} em {agora - _estavelDesde:F1} s).");
        }

        void Estilos(float u)
        {
            if (_titulo != null && Mathf.Approximately(_uDosEstilos, u)) return;
            _uDosEstilos = u;
            _titulo = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(34 * u), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _titulo.normal.textColor = new Color(0.85f, 0.82f, 0.72f);
            _texto = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16 * u), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _texto.normal.textColor = new Color(0.72f, 0.72f, 0.7f);
            _etapaEstilo = new GUIStyle(_texto) { fontSize = Mathf.RoundToInt(18 * u) };
            _etapaEstilo.normal.textColor = new Color(0.9f, 0.88f, 0.82f);
        }

        // como a TelaDeCarregamento do mundo sorteado: o fundo escuro, o título, a etapa e a barra
        void OnGUI()
        {
            if (!Cobrindo) return;
            GUI.depth = -21;   // por cima do menu, do HUD e da tela de criar o personagem
            float u = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
            Estilos(u);
            GUI.color = new Color(0.035f, 0.035f, 0.035f, 1f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float y = Screen.height * 0.40f, w = 520 * u, x = (Screen.width - w) / 2f;
            GUI.Label(new Rect(0, y, Screen.width, 44 * u), "ENTRANDO NO MUNDO", _titulo);
            y += 70 * u;
            GUI.Label(new Rect(0, y, Screen.width, 28 * u), _etapa + "…", _etapaEstilo);
            y += 38 * u;
            GUI.color = new Color(0.2f, 0.2f, 0.19f);
            GUI.DrawTexture(new Rect(x, y, w, 8 * u), Texture2D.whiteTexture);
            GUI.color = new Color(0.72f, 0.58f, 0.2f);
            GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(_progresso), 8 * u), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
