using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Video;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Aplica a hora do dia no visual: o sol de dia vira o luar à noite, a neblina e a luz ambiente mudam de cor e de
    /// densidade, o pós-processamento troca entre o perfil do dia e o da noite, e a neblina de altura (passe de tela
    /// cheia) recebe os mesmos tons. Dia: neblina pesada e clara. Noite: escura e azulada, com os postes acesos.
    /// (26/11/2026, a pedido: "o jogo está muito escuro, um escuro ruim") O sol anda: nasce no leste às 6h, sobe até a
    /// altura do <see cref="dia"/> ao meio-dia e meia e se põe no oeste às 19h, alaranjado e com a sombra comprida perto do
    /// horizonte (<see cref="GiroDoSol"/>; os Ocos olham o mesmo sol, ZombieManager.Sol.cs). De noite, a lua (a altura da
    /// <see cref="noite"/>) chega com o escuro. O dia ficou mais claro e com mais cor, e a noite, azul de luar, deixa ver o
    /// chão (a "noite B" escolhida pelo Pedro nas fotos de comparação).
    /// </summary>
    public class AmbienteDoDia : MonoBehaviour
    {
        [System.Serializable]
        public struct Tons
        {
            public Color neblina, ceu, horizonte, chao, luz;
            /// <summary>
            /// No <see cref="dia"/>, a altura do sol ao meio-dia (graus); na <see cref="noite"/>, a da lua. Nos outros tons não
            /// conta (o caminho do sol é sempre o do dia).
            /// </summary>
            public float densidade, intensidadeLuz, alturaLuz, neblinaDeAltura;
        }

        /// <summary>A hora em que o sol nasce e a em que ele se põe.</summary>
        public const float SolNasce = 6f, SolSePoe = 19f;
        /// <summary>A hora do sol mais alto (o meio do caminho).</summary>
        public const float MeioDia = (SolNasce + SolSePoe) * 0.5f;
        // o giro da lua (de onde o luar vem) e a cor do sol perto do horizonte
        const float GiroDaLua = 160f;
        static readonly Color CorDoSolBaixo = new Color(1f, 0.62f, 0.38f);

        /// <summary>
        /// O giro da luz do sol nesta hora: sobe do leste (às 6h) até <paramref name="alturaMaxima"/> (às 12h30) e desce para o
        /// oeste (às 19h). <paramref name="altura"/> é a altura de verdade em graus (0 com o sol abaixo do horizonte; o giro
        /// devolvido nunca fica abaixo de 2°).
        /// </summary>
        public static Quaternion GiroDoSol(float hora, float alturaMaxima, out float altura)
        {
            float t = Mathf.InverseLerp(SolNasce, SolSePoe, hora);
            altura = hora > SolNasce && hora < SolSePoe ? Mathf.Sin(t * Mathf.PI) * alturaMaxima : 0f;
            return Quaternion.Euler(Mathf.Max(altura, 2f), Mathf.Lerp(-100f, 100f, t), 0f);
        }

        /// <summary>A direção de um ponto para o sol nesta hora (o y abaixo de 0,05: sem sol).</summary>
        public static Vector3 ParaOSol(float hora, float alturaMaxima)
        {
            var giro = GiroDoSol(hora, alturaMaxima, out float altura);
            return altura <= 0f ? Vector3.down : -(giro * Vector3.forward);
        }

        public Light sol;

        // o céu (09/11/2026; o Ceu.shader): o skybox em Resources/Ceu.mat, carregado uma vez; as câmeras do mundo passam a
        // limpar com ele, e as globais do sol, da lua, das cores e das nuvens vão a cada quadro
        Material _ceu;
        bool _ceuProcurado;
        static readonly int CeuTopoId = Shader.PropertyToID("_ZccCeuTopo"), CeuHorizonteId = Shader.PropertyToID("_ZccCeuHorizonte");
        static readonly int CeuNeblinaId = Shader.PropertyToID("_ZccCeuNeblina"), SolId = Shader.PropertyToID("_ZccSol"), SolCorId = Shader.PropertyToID("_ZccSolCor");
        static readonly int LuaId = Shader.PropertyToID("_ZccLua"), NuvensId = Shader.PropertyToID("_ZccNuvens"), EstrelasId = Shader.PropertyToID("_ZccEstrelas");
        Camera[] _cameras = new Camera[8];
        public Volume volumeDia;
        public Volume volumeNoite;
        // (26/11/2026) o sol 1,8 (era 0,9), a neblina pela metade e a luz ambiente mais clara: antes, o dia era cinza e lavado
        public Tons dia = new Tons
        {
            neblina = new Color(0.64f, 0.68f, 0.71f), ceu = new Color(0.60f, 0.64f, 0.70f), horizonte = new Color(0.50f, 0.52f, 0.52f), chao = new Color(0.32f, 0.30f, 0.27f),
            luz = new Color(1.0f, 0.95f, 0.85f), densidade = 0.017f, intensidadeLuz = 1.8f, alturaLuz = 58f, neblinaDeAltura = 0.035f,
        };
        // a noite precisa de neblina escura: clara, ela apaga as poças de luz dos postes e vira um nevoeiro azul-claro.
        // (26/11/2026, a "noite B") a luz ambiente azul de luar 2,5 vezes mais forte e a lua 0,9 (era 0,4): a floresta ficava
        // 92% preta e não se via o chão nem a 3 m; agora o longe some no escuro, mas o chão e as silhuetas de perto aparecem.
        // (29/11/2026, a pedido: "a noite está muito clara, vamos colocar a noite A... um pouco mais claro do que estaria
        // anteriormente e um pouco mais escuro do que está hoje") a "noite A" das fotos de 26/11: a luz ambiente perto da metade
        // da B, a lua 0,6 e a neblina 0,028 (e, no Demo_Volume da noite, a exposição 0,9 e o contraste 8)
        public Tons noite = new Tons
        {
            neblina = new Color(0.06f, 0.08f, 0.11f), ceu = new Color(0.17f, 0.22f, 0.32f), horizonte = new Color(0.10f, 0.13f, 0.19f), chao = new Color(0.05f, 0.06f, 0.08f),
            luz = new Color(0.55f, 0.68f, 0.95f), densidade = 0.028f, intensidadeLuz = 0.6f, alturaLuz = 40f, neblinaDeAltura = 0.04f,
        };
        // o Dia 0 (01/11/2026): o dia limpo de antes do apocalipse, com o sol, pouca neblina e as cores vivas
        public Tons limpo = new Tons
        {
            neblina = new Color(0.70f, 0.78f, 0.86f), ceu = new Color(0.60f, 0.68f, 0.78f), horizonte = new Color(0.56f, 0.58f, 0.56f), chao = new Color(0.36f, 0.34f, 0.30f),
            luz = new Color(1.0f, 0.95f, 0.84f), densidade = 0.0045f, intensidadeLuz = 1.35f, alturaLuz = 47f, neblinaDeAltura = 0.003f,
        };
        [Header("O tempo fechado (a chuva e a tempestade: World/CicloDoDia.Tempo.cs)")]
        [Tooltip("O dia com o céu fechado (pelas nuvens do Tempo): mais escuro, cinza-azulado, a neblina mais densa e o sol sem sombra.")]
        // (26/11/2026) acompanhando o dia e a noite novos: mais escuros que eles, como antes, mas não preto
        public Tons tempestadeDia = new Tons
        {
            neblina = new Color(0.44f, 0.47f, 0.50f), ceu = new Color(0.34f, 0.36f, 0.40f), horizonte = new Color(0.29f, 0.31f, 0.33f), chao = new Color(0.19f, 0.19f, 0.19f),
            luz = new Color(0.62f, 0.66f, 0.72f), densidade = 0.04f, intensidadeLuz = 0.4f, alturaLuz = 58f, neblinaDeAltura = 0.08f,
        };
        [Tooltip("A noite com o céu fechado: ainda mais escura (sem a lua), a neblina mais densa.")]
        public Tons tempestadeNoite = new Tons
        {
            neblina = new Color(0.05f, 0.06f, 0.08f), ceu = new Color(0.17f, 0.21f, 0.27f), horizonte = new Color(0.10f, 0.13f, 0.17f), chao = new Color(0.05f, 0.06f, 0.075f),
            luz = new Color(0.4f, 0.46f, 0.56f), densidade = 0.04f, intensidadeLuz = 0.25f, alturaLuz = 40f, neblinaDeAltura = 0.06f,
        };
        [Tooltip("A cor do clarão do raio (Tempo.Clarao) na luz ambiente e na neblina.")]
        public Color corDoClarao = new Color(0.75f, 0.8f, 1f);

        [Header("Neblina de altura")]
        [Tooltip("Altura (m) em que a densidade é a do chão.")]
        public float alturaBase = 0.2f;
        [Tooltip("Quanto a densidade cai por metro de altura.")]
        public float queda = 0.32f;
        [Tooltip("Velocidade do vento que arrasta o ruído da neblina de altura (m/s).")]
        public Vector2 vento = new Vector2(0.6f, 0.25f);
        [Header("Debaixo da terra")]
        [Tooltip("Altura da câmera (m) em que o subsolo começa e em que ele fica completo (descendo a escada do bunker).")]
        public Vector2 subsolo = new Vector2(-0.3f, -1.5f);
        [Tooltip("Quanto da luz ambiente e do sol sobra lá embaixo. A neblina some toda: no bunker não tem neblina.")]
        [Range(0f, 1f)] public float sobraNoSubsolo = 0.15f;
        [Header("Dentro das casas e do prédio (AreaInterna)")]
        [Tooltip("Quanto da neblina sobra lá dentro (a luz não muda: ela entra pelas janelas).")]
        [Range(0f, 1f)] public float neblinaDentro = 0.4f;
        [Tooltip("Tempo (s) para a neblina afinar ou voltar ao entrar e sair.")]
        public float trocaDentro = 0.6f;

        [Header("Luneta")]
        [Tooltip("Quanto das neblinas sobra olhando pela luneta da sniper (só na máquina de quem mira): sem isso, a neblina " +
                 "escondia tudo a mais de 40 m, e a luneta não servia.")]
        [Range(0f, 1f)] public float neblinaNaLuneta = 0.35f;

        /// <summary>Quem joga nesta máquina está olhando pela luneta (a ArmaJogador liga e desliga).</summary>
        public static bool NaLuneta { get; set; }

        /// <summary>
        /// Sem neblina nenhuma (a de distância e a de altura), nesta máquina: a opção da cena do mapa fixo, para ver o
        /// relevo de longe e medir as coisas (o F1, "Neblina", ou o N).
        /// </summary>
        public static bool SemNeblina { get; set; }

        /// <summary>
        /// Dentro do bunker da família (<see cref="BunkerDoMundo"/>): o quanto da luz de fora chega (1 fora; na garagem
        /// e na casinha um pouco, embaixo quase nada) e o quanto da neblina fica (0 dentro).
        /// </summary>
        public static float LuzNoBunker { get; set; } = 1f;
        public static float NeblinaNoBunker { get; set; } = 1f;

        /// <summary>
        /// Dentro do Hospital Principal (<see cref="HospitalDoMundo"/>, 08/11/2026): o mesmo, à parte do bunker (cada um
        /// escreve o seu a cada quadro; vale o menor). No subsolo, sem janela, sobra pouca luz e quase nenhuma neblina.
        /// </summary>
        public static float LuzNoHospital { get; set; } = 1f;
        public static float NeblinaNoHospital { get; set; } = 1f;

        /// <summary>
        /// O dia limpo do Dia 0 (de 0 a 1, nesta máquina; o DiaZeroDaPartida liga): o dia vira o <see cref="limpo"/>, e o
        /// pós-processamento do dia dá lugar ao do Dia 0 (o volume da cena dele).
        /// </summary>
        public static float DiaLimpo { get; set; }

        /// <summary>O escuro de uma cena de cinema (a introdução do Dia 0: o corredor do hospital à noite), de 0 a 1.</summary>
        public static float Escurecer { get; set; }

        float _dentro, _dentroVel, _luneta, _sombraDoSol = -1f;
        // a sombra do sol pela qualidade (UI/Graficos): a dele como veio, e a versão das opções já aplicada
        LightShadows _sombraDoSol0;
        int _versaoDosGraficos = -1;

        void OnEnable() => NaLuneta = false;

        // ao sair da cena (ou do Play): a neblina de altura desligada. As globais ficam na memória do Editor entre as cenas,
        // e as cenas de exemplo (sem o AmbienteDoDia) herdavam a neblina do mundo (09/11/2026, a cena de floresta leve).
        void OnDisable() => Shader.SetGlobalVector(ParamsId, Vector4.zero);

        static readonly int CorId = Shader.PropertyToID("_NeblinaCor");
        static readonly int ParamsId = Shader.PropertyToID("_NeblinaParams");
        static readonly int VentoId = Shader.PropertyToID("_NeblinaVento");

        /// <summary>Cor da neblina agora (as câmeras usam no fundo).</summary>
        public static Color CorDaNeblina { get; private set; }

        static Tons Misturar(Tons a, Tons b, float t)
        {
            if (t <= 0f) return a;
            return new Tons
            {
                neblina = Color.Lerp(a.neblina, b.neblina, t), ceu = Color.Lerp(a.ceu, b.ceu, t), horizonte = Color.Lerp(a.horizonte, b.horizonte, t),
                chao = Color.Lerp(a.chao, b.chao, t), luz = Color.Lerp(a.luz, b.luz, t), densidade = Mathf.Lerp(a.densidade, b.densidade, t),
                intensidadeLuz = Mathf.Lerp(a.intensidadeLuz, b.intensidadeLuz, t), alturaLuz = Mathf.Lerp(a.alturaLuz, b.alturaLuz, t),
                neblinaDeAltura = Mathf.Lerp(a.neblinaDeAltura, b.neblinaDeAltura, t),
            };
        }

        void LateUpdate()
        {
            float n = CicloDoDia.Noite;
            // no bunker a luz do dia e a neblina de fora não chegam: só as lâmpadas e a lanterna iluminam, e não há
            // neblina nenhuma
            var olho = Camera.main;
            float fundo = olho != null ? Mathf.InverseLerp(subsolo.x, subsolo.y, olho.transform.position.y) : 0f;
            fundo = Mathf.Max(fundo, ModoVideo.Subsolo);   // o corte do bunker na cena de vídeo olha do alto, com a luz de dentro
            float fora = Mathf.Min(Mathf.Lerp(1f, sobraNoSubsolo, fundo), Mathf.Min(LuzNoBunker, LuzNoHospital)) * (1f - 0.9f * Escurecer);
            // dentro de casa a neblina de fora fica rala (sem mexer na luz)
            bool dentro = olho != null && AreaInterna.Contem(olho.transform.position);
            _dentro = Mathf.SmoothDamp(_dentro, dentro ? 1f : 0f, ref _dentroVel, trocaDentro);
            // pela luneta a neblina afina (rápido: a luneta já fecha em ~0,2 s)
            _luneta = Mathf.MoveTowards(_luneta, NaLuneta ? 1f : 0f, Time.deltaTime * 8f);
            // e a cena de vídeo afina a neblina por tomada (vista do alto, ela cobria tudo)
            // o Dia 0: o dia do perfil limpo no lugar do pesado
            var dia = Misturar(this.dia, limpo, DiaLimpo);
            // o céu fechado (a chuva, a tempestade): o dia e a noite ficam mais escuros e a neblina, mais densa
            float nuvens = Tempo.Nuvens;
            dia = Misturar(dia, tempestadeDia, nuvens);
            var noite = Misturar(this.noite, tempestadeNoite, nuvens);
            float neblinaAqui = (1f - fundo) * Mathf.Lerp(1f, neblinaDentro, _dentro) * Mathf.Lerp(1f, neblinaNaLuneta, _luneta) * ModoVideo.Neblina * (SemNeblina ? 0f : 1f)
                                * Mathf.Min(NeblinaNoBunker, NeblinaNoHospital);
            Color neblina = Color.Lerp(dia.neblina, noite.neblina, n);
            CorDaNeblina = neblina;
            RenderSettings.fogColor = neblina;
            RenderSettings.fogDensity = Mathf.Lerp(dia.densidade, noite.densidade, n) * neblinaAqui;
            RenderSettings.ambientSkyColor = Color.Lerp(dia.ceu, noite.ceu, n) * fora;
            RenderSettings.ambientEquatorColor = Color.Lerp(dia.horizonte, noite.horizonte, n) * fora;
            RenderSettings.ambientGroundColor = Color.Lerp(dia.chao, noite.chao, n) * fora;
            // o clarão do raio acende o céu, a neblina e tudo em volta por um instante (no bunker, quase nada)
            float clarao = Tempo.Clarao * fora * (1f - fundo);
            if (clarao > 0.001f)
            {
                RenderSettings.ambientSkyColor += corDoClarao * (clarao * 1.3f);
                RenderSettings.ambientEquatorColor += corDoClarao * (clarao * 1.0f);
                RenderSettings.ambientGroundColor += corDoClarao * (clarao * 0.5f);
                neblina += corDoClarao * (clarao * 0.35f);
                RenderSettings.fogColor = neblina;
                CorDaNeblina = neblina;
            }
            // o reflexo do céu acompanha a luz ambiente (a noite, o céu fechado, o subsolo e o bunker): ele é o do dia, fixo, e
            // no escuro as faces lisas, como o azulejo, ficavam com um brilho cinza (07/11/2026, a pedido)
            float ceuDoDia = dia.ceu.grayscale;
            RenderSettings.reflectionIntensity = ceuDoDia > 0.001f ? Mathf.Clamp01(RenderSettings.ambientSkyColor.grayscale / ceuDoDia) : 1f;
            // (26/11/2026) o sol anda (o caminho pela altura do dia de sempre, sem as nuvens: GiroDoSol) e fica forte aos 25°;
            // perto do horizonte, alaranjado (cinza com o céu fechado). A lua vem com o escuro. A mesma luz faz os dois: ela
            // troca de giro quando o sol já se pôs (ou ainda não nasceu) e está apagada. Antes, o sol ficava parado a 55° e a
            // luz caía 70% das 17h às 20h e das 5h às 8h.
            var giroDoSol = GiroDoSol(CicloDoDia.Hora, this.dia.alturaLuz, out float alturaDoSol);
            var giroDaLua = Quaternion.Euler(noite.alturaLuz, GiroDaLua, 0f);
            float forcaDoSol = dia.intensidadeLuz * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(alturaDoSol / 25f));
            float forcaDaLua = noite.intensidadeLuz * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.95f, n));
            var corDoSol = Color.Lerp(Color.Lerp(CorDoSolBaixo, dia.luz, nuvens), dia.luz, Mathf.InverseLerp(4f, 30f, alturaDoSol));
            if (sol != null)
            {
                if (_versaoDosGraficos != UI.Graficos.Versao)
                {
                    if (_versaoDosGraficos < 0) _sombraDoSol0 = sol.shadows;
                    _versaoDosGraficos = UI.Graficos.Versao;
                    UI.Graficos.Sombra(sol, UI.Graficos.Luz.Sol, _sombraDoSol0);
                }
                if (forcaDoSol > 0.001f)
                {
                    sol.transform.rotation = giroDoSol;
                    sol.color = corDoSol;
                    sol.intensity = forcaDoSol * fora;
                }
                else
                {
                    sol.transform.rotation = giroDaLua;
                    sol.color = noite.luz;
                    sol.intensity = forcaDaLua * fora;
                }
                // com o céu fechado, a luz fica difusa: quase sem sombra
                if (_sombraDoSol < 0f) _sombraDoSol = sol.shadowStrength;
                sol.shadowStrength = Mathf.Lerp(_sombraDoSol, 0.25f, nuvens);
            }
            if (volumeDia != null) volumeDia.weight = (1f - n) * (1f - DiaLimpo);
            if (volumeNoite != null) volumeNoite.weight = n;
            // o fundo das câmeras do mundo é a neblina (as que desenham numa textura, como o retrato do inventário, não)
            if (_cameras.Length < Camera.allCamerasCount) _cameras = new Camera[Camera.allCamerasCount + 4];
            int quantas = Camera.GetAllCameras(_cameras);   // (o Camera.allCameras fazia uma lista nova a cada quadro)
            if (!_ceuProcurado)
            {
                _ceuProcurado = true;
                _ceu = Resources.Load<Material>("Ceu");
                if (_ceu != null) RenderSettings.skybox = _ceu;
            }
            for (int i = 0; i < quantas; i++)
            {
                var cam = _cameras[i];
                if (cam.targetTexture != null) continue;
                if (_ceu != null && cam.clearFlags == CameraClearFlags.SolidColor) cam.clearFlags = CameraClearFlags.Skybox;
                if (cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = neblina;
            }
            if (_ceu != null)
            {
                // o céu: de dia um azul acinzentado (mais cinza com as nuvens), de noite o escuro da noite; o horizonte com a
                // cor do horizonte, e a névoa da neblina embaixo
                var azul = new Color(0.3f, 0.46f, 0.74f);
                var topoDia = Color.Lerp(dia.ceu * 0.95f, azul, 0.6f * (1f - nuvens));
                var topo = Color.Lerp(topoDia, noite.ceu * 0.9f, n) * fora;
                var horizonte = Color.Lerp(dia.horizonte * 1.15f, noite.horizonte * 1.1f, n) * fora;
                Shader.SetGlobalColor(CeuTopoId, topo);
                Shader.SetGlobalColor(CeuHorizonteId, horizonte);
                Shader.SetGlobalColor(CeuNeblinaId, neblina);
                // o disco do sol no caminho dele (some ao se pôr) e o da lua no giro do luar (vem com o escuro)
                var paraOSol = -(giroDoSol * Vector3.forward);
                var paraALua = -(giroDaLua * Vector3.forward);
                float discoDoSol = alturaDoSol > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(alturaDoSol / 5f)) : 0f;
                float discoDaLua = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.9f, n)) * (1f - discoDoSol);
                Shader.SetGlobalVector(SolId, new Vector4(paraOSol.x, paraOSol.y, paraOSol.z, discoDoSol * fora));
                Shader.SetGlobalColor(SolCorId, corDoSol * 1.6f);
                Shader.SetGlobalVector(LuaId, new Vector4(paraALua.x, paraALua.y, paraALua.z, discoDaLua * fora));
                Shader.SetGlobalFloat(NuvensId, nuvens * 0.6f);
                Shader.SetGlobalFloat(EstrelasId, n * (1f - nuvens) * fora);
            }

            float alturaFixa = Mathf.Lerp(dia.neblinaDeAltura, noite.neblinaDeAltura, n) * neblinaAqui;
            Shader.SetGlobalColor(CorId, new Color(neblina.r * 1.05f, neblina.g * 1.05f, neblina.b * 1.08f, 1f));
            Shader.SetGlobalVector(ParamsId, new Vector4(alturaFixa, alturaBase, queda, 140f));
            Shader.SetGlobalVector(VentoId, new Vector4(vento.x * Time.time, vento.y * Time.time, 0.045f, 0.6f));
        }
    }
}
