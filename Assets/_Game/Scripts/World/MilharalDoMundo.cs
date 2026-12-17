using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.Video;
using ZombieCityCleaner.Zombies;
using Debug = UnityEngine.Debug;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o módulo C3, a seção 12.4 do projeto; o molde da GramaDensa) O milharal das
    /// fazendas, de pé a pé, desenhado em instâncias (Graphics.RenderMeshInstanced, blocos de 1.023), nas duas máquinas e sem
    /// rede. Um componente do LugaresNaCena (posto pelo LigarOsOutros do C3).
    /// <list type="bullet">
    /// <item>A grade: o retângulo <see cref="LugarDaParteC.Milharal"/> no quadro do par, em células de 25 m, montadas numa Task
    /// quando a câmera chega a 110 m e esquecidas a 140 m. Fileiras a cada 1,0 m, um pé a cada 0,9 m (0,15 m de desvio, a escala
    /// 0,85–1,15, o giro e o A ou o B pela semente). De fora: a &lt; 2 m de uma estrada, a &lt; 1 m de um lote, na água.</item>
    /// <item>Depois dos 5 anos, "tomado": 25–30% dos pés faltando, 10% tombados (60–80°), a altura 0,7–1,15. No Antes, as
    /// fileiras cheias e de pé.</item>
    /// <item>O estado (pela fazenda, <see cref="FazendasDaParteC.Milharal"/>, ou pela ação 35 do F1, só na sessão): alto,
    /// colhido (a escala y 0,22, sem sombra, sem esconder) e queimado (o colhido com a paleta escura).</item>
    /// <item>O desenho: o alcance pela qualidade (60/80/90 m), o LOD0 até 20 m (o Milho_A tem ~330 triângulos), o _Longe1 até 2/3
    /// do alcance e o _Longe2 até o alcance; o teto de pés (2.000/3.000/4.000) e o de 300 mil triângulos com a sombra (as células
    /// mais perto primeiro: quem passa do teto desce de LOD); a sombra só do LOD0 até 15 m; o frustum por célula. A tampa de
    /// longe (<see cref="KitDaFazenda.MilharalDeLonge"/>, por célula) a partir de alcance − 10.</item>
    /// <item>A câmera de 3ª pessoa: perto do milharal, a lista é refeita a cada quadro sem os pés a &lt; 0,7 m do segmento
    /// câmera–jogador e a &lt; 1,2 m da câmera.</item>
    /// <item>O amassado (a cada 0,2 s): os pés a &lt; 0,7 m de um jogador ou de um zumbi (a &lt; 40 m da câmera) tombam 65° para
    /// longe dele, com a escala y 0,6. Só na sessão.</item>
    /// <item>Os ganchos: o <see cref="ZombieManager.SobOMilho"/> (dentro do milharal alto e a até 2,2 m do chão), o milho que
    /// denuncia (no anfitrião, fora do Antes: em pé a &gt; 1,2 m/s, um barulho de 9 m a cada 1,5 s; correndo, 14 m;
    /// agachado, nada), o farfalhar (os passos no capim, os "correndo_" do Passos/Grama) e o rodapé "Escondido no milho".</item>
    /// </list>
    /// </summary>
    public sealed class MilharalDoMundo : MonoBehaviour
    {
        public static MilharalDoMundo Instancia { get; private set; }

        const float Celula = 25f, MontaA = 110f, EsqueceA = 140f;
        const float EntreFileiras = 1.0f, EntrePes = 0.9f, Desvio = 0.15f;
        const float Lod0Ate = 20f, SombraAte = 15f, PertoDoSegmento = 6f;
        const int TetoDeTriangulos = 300000, MaxMontando = 6;
        const float AlturaQueEsconde = 2.2f;

        // um milharal (o de uma fazenda)
        sealed class Campo
        {
            public LugarDaParteC Lugar;
            public Rect Ret;
            public int Nx, Nz;
            public Vector2 CentroNoMapa;
            public float Raio;
            public Matrix4x4 ParaOMundo;   // (u, y, v) do par → mundo (o y absoluto)
            public readonly Dictionary<int, Cel> Celulas = new Dictionary<int, Cel>();
            public readonly Dictionary<int, Task<Cel>> Montando = new Dictionary<int, Task<Cel>>();
            public readonly Dictionary<int, HashSet<int>> Amassados = new Dictionary<int, HashSet<int>>();
            public sbyte Forcado = -1;   // a ação 35: 0..3 (-1: pelo estado da fazenda)
            public bool Logou;
        }

        // uma célula de 25 m (no mundo)
        sealed class Cel
        {
            public int Chave;
            public Bounds Caixa;
            public Vector3 Centro;
            public Matrix4x4[] Matrizes;
            public Vector3[] Pes;
            public int[] Grade;       // a chave do pé na grade do campo (a fileira e o pé)
            public byte[] Modelo;     // 0 o A, 1 o B
            public float[] Giro;
            public Vector3[] Escala;
            public int Tombados;
            public MalhaDeObra TampaPronta;
            public Mesh Tampa;
            public EstadoDoMilharal EstadoDaTampa;
        }

        readonly List<Campo> _campos = new List<Campo>();
        int _lugaresVistos = -1;
        ChaoDeLakewood _chaoVisto;
        LakewoodNaCena _lw;

        // as malhas: [modelo, lod]; os triângulos de cada uma
        readonly Mesh[,] _malhas = new Mesh[2, 3];
        readonly int[,] _tris = new int[2, 3];
        readonly List<Mesh> _feitasAqui = new List<Mesh>();
        Material _material, _materialDaTampa;
        bool _doKit;
        // (11/12/2026, a revisão do C3) o _material é uma cópia feita aqui (o pé do kit ou o instancing ligado): só ela é destruída
        // no OnDestroy (nunca o asset); e a época com que os campos foram montados (o Antes tem as fileiras cheias e os
        // materiais limpos: quando a época da cena muda, os campos são refeitos)
        bool _materialProprio, _epocaVista, _antesVisto;
        MaterialPropertyBlock _bloco, _blocoQueimado;
        Texture2D _escura;

        // as listas do quadro: [modelo, lod] (o colhido e o queimado vão nas mesmas, por estado) e a sombra do LOD0
        readonly List<Matrix4x4>[,] _listas = new List<Matrix4x4>[2, 3];
        readonly List<Matrix4x4>[] _sombra = new List<Matrix4x4>[2];
        readonly List<Matrix4x4>[,] _listasQueimadas = new List<Matrix4x4>[2, 3];
        readonly List<(Mesh malha, Matrix4x4 M)> _tampas = new List<(Mesh, Matrix4x4)>();
        readonly List<(Campo campo, Cel cel, float d)> _ordem = new List<(Campo, Cel, float)>();
        readonly Plane[] _planos = new Plane[6];
        Vector3 _revistoEm = new Vector3(float.NaN, 0f, 0f);
        float _revistoQuando = -1f, _proximoAmassado, _proximaDenuncia;
        readonly Dictionary<JogadorRede, float> _ultimaDenuncia = new Dictionary<JogadorRede, float>();
        readonly Dictionary<JogadorRede, (Vector3 onde, float andou)> _passos = new Dictionary<JogadorRede, (Vector3, float)>();
        AudioClip[] _farfalhar;
        bool _escondido;
        GUIStyle _estilo, _sombraDoTexto;
        float _u;
        readonly Stopwatch _relogio = new Stopwatch();

        // a régua (a ação 39)
        float _reguaAte = -1f, _reguaInicio;
        double _reguaSoma, _reguaMaior;
        int _reguaQuadros, _reguaMaisPes, _reguaMaisTris;

        static readonly int SomeId = Shader.PropertyToID("_Some");
        static readonly int DobraId = Shader.PropertyToID("_Dobra");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        /// <summary>Os pés desenhados no último quadro, os triângulos (com a sombra) e os ms do último quadro.</summary>
        public int PesDesenhados { get; private set; }
        public int Triangulos { get; private set; }
        public float UltimoMs { get; private set; }
        public float MaiorMs { get; private set; }
        /// <summary>Os pés nas células montadas (todos os campos).</summary>
        public int PesMontados { get; private set; }
        /// <summary>O jogador local está agachado dentro do milharal alto (o rodapé).</summary>
        public bool Escondido => _escondido;
        /// <summary>Os campos (os milharais) conhecidos.</summary>
        public int Campos => _campos.Count;

        void Awake()
        {
            for (int m = 0; m < 2; m++)
            {
                _sombra[m] = new List<Matrix4x4>(256);
                for (int l = 0; l < 3; l++)
                {
                    _listas[m, l] = new List<Matrix4x4>(1024);
                    _listasQueimadas[m, l] = new List<Matrix4x4>(256);
                }
            }
        }

        void OnEnable()
        {
            Instancia = this;
            ZombieManager.SobOMilho = Dentro;
            GanchosDaParteC.AoComecarAPartida += AoComecarAPartida;   // (a revisão do C3: o 5.8, o amassado zera na partida nova)
        }

        void OnDisable()
        {
            if (Instancia == this) Instancia = null;
            if (ZombieManager.SobOMilho != null && ZombieManager.SobOMilho.Target == (object)this) ZombieManager.SobOMilho = null;
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartida;
        }

        void OnDestroy()
        {
            foreach (var c in _campos) EsquecerOCampo(c);
            _campos.Clear();
            foreach (var m in _feitasAqui) if (m != null) Destroy(m);
            _feitasAqui.Clear();
            if (_material != null && _materialProprio) Destroy(_material);
            if (_escura != null) Destroy(_escura);
        }

        // (11/12/2026, a revisão do C3) a partida nova (a cena não recarrega; o projeto, 5.8): o amassado some (os pés montam de
        // novo, de pé) e os passos e a denúncia de quem jogava esquecem
        void AoComecarAPartida()
        {
            foreach (var c in _campos)
            {
                EsquecerOCampo(c);
                c.Amassados.Clear();
                c.Logou = false;
            }
            _ultimaDenuncia.Clear();
            _passos.Clear();
        }

        // (11/12/2026, a revisão do C3) a época da cena mudou (o Dia 0 → depois, ou o contrário): os campos montam de novo (as
        // fileiras cheias só no Antes), o amassado some (os índices dos pés mudam) e os materiais seguem a época (o NaEpoca)
        void ConferirAEpoca()
        {
            bool antes = LakewoodNaCena.NoAntes;
            if (_epocaVista && antes == _antesVisto) return;
            bool mudou = _epocaVista;
            _epocaVista = true;
            _antesVisto = antes;
            if (!mudou) return;
            foreach (var c in _campos)
            {
                EsquecerOCampo(c);
                c.Amassados.Clear();
                c.Logou = false;
            }
            if (_lw == null || _material == null) return;
            var baseDaCasa = _lw.materialDasCasas != null ? _lw.materialDasCasas : _lw.materialDaCidade;
            _materialDaTampa = LakewoodNaCena.NaEpoca(baseDaCasa);
            if (_doKit && baseDaCasa != null)
            {
                if (_materialProprio) Destroy(_material);
                _material = new Material(LakewoodNaCena.NaEpoca(baseDaCasa)) { name = "Milharal do kit", enableInstancing = true };
                _materialProprio = true;
            }
        }

        // ------------------------------------------------------------------ os campos e as malhas

        bool Preparar()
        {
            if (_lw == null) _lw = LakewoodNaCena.Instancia;
            if (_lw == null || _lw.ChaoNoMapa == null) return false;
            if (_material == null && !PrepararAsMalhas()) return false;
            var lugares = _lw.ChaoNoMapa.Lugares;
            if (lugares == null) return false;
            if (lugares.Count != _lugaresVistos || _chaoVisto != _lw.ChaoNoMapa)
            {
                _lugaresVistos = lugares.Count;
                _chaoVisto = _lw.ChaoNoMapa;
                foreach (var c in _campos) EsquecerOCampo(c);
                _campos.Clear();
                foreach (var l in lugares)
                {
                    if (l == null || l.Tipo != TipoDoLugarC.Fazenda || l.Milharal.width <= 0f || l.Milharal.height <= 0f) continue;
                    var c = new Campo { Lugar = l, Ret = l.Milharal };
                    c.Nx = Mathf.Max(1, Mathf.CeilToInt(c.Ret.width / Celula));
                    c.Nz = Mathf.Max(1, Mathf.CeilToInt(c.Ret.height / Celula));
                    c.CentroNoMapa = l.DoPar(c.Ret.center);
                    c.Raio = 0.5f * Mathf.Sqrt(c.Ret.width * c.Ret.width + c.Ret.height * c.Ret.height) + 1f;
                    var o = OrigemDeLakewood.NoMundo(l.OrigemDoPar);
                    c.ParaOMundo = Matrix4x4.TRS(new Vector3(o.x, 0f, o.y), Quaternion.Euler(0f, l.GiroDoPar, 0f), Vector3.one);
                    _campos.Add(c);
                }
            }
            return true;
        }

        bool PrepararAsMalhas()
        {
            var malhas = _lw.malhasDoMilho;
            bool temTodas = malhas != null && malhas.Length >= 6;
            if (temTodas)
                for (int i = 0; i < 6; i++)
                    if (malhas[i] == null) temTodas = false;
            if (temTodas && _lw.materialDoMilho != null)
            {
                for (int m = 0; m < 2; m++)
                    for (int l = 0; l < 3; l++)
                        _malhas[m, l] = malhas[m * 3 + l];
                _material = _lw.materialDoMilho;
                _materialProprio = false;
                if (!_material.enableInstancing)
                {
                    _material = new Material(_material) { name = _material.name + " (milharal)", enableInstancing = true };
                    _materialProprio = true;
                }
                _doKit = false;
            }
            else
            {
                var baseDoKit = _lw.materialDasCasas != null ? _lw.materialDasCasas : _lw.materialDaCidade;
                if (baseDoKit == null) return false;
                for (int l = 0; l < 3; l++)
                {
                    var vis = MalhaDeObra.Emprestar();
                    KitDaFazenda.PeDeMilho(vis, Matrix4x4.identity, l, new System.Random(17 + l));
                    var malha = vis.ParaMesh($"Pé de milho do kit (nível {l})");
                    MalhaDeObra.Devolver(vis);
                    _feitasAqui.Add(malha);
                    _malhas[0, l] = _malhas[1, l] = malha;
                }
                _material = new Material(LakewoodNaCena.NaEpoca(baseDoKit)) { name = "Milharal do kit", enableInstancing = true };
                _materialProprio = true;
                _doKit = true;
                Debug.Log("[Milharal] Sem as malhas do Milho_A/B: o pé feito em código.");
            }
            for (int m = 0; m < 2; m++)
                for (int l = 0; l < 3; l++)
                    _tris[m, l] = _malhas[m, l] != null ? (int)(_malhas[m, l].GetIndexCount(0) / 3) : 0;
            _materialDaTampa = LakewoodNaCena.NaEpoca(_lw.materialDasCasas != null ? _lw.materialDasCasas : _lw.materialDaCidade);
            _bloco = new MaterialPropertyBlock();
            _blocoQueimado = new MaterialPropertyBlock();
            // o queimado: a paleta trocada por uma cor só, escura (a suavidade baixa no alfa)
            _escura = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "Milho queimado", filterMode = FilterMode.Point };
            _escura.SetPixel(0, 0, new Color(0.085f, 0.07f, 0.055f, 0.08f));
            _escura.Apply(false, true);
            _farfalhar = SonsGravados.Varios("Passos/Grama", "correndo_");
            return true;
        }

        void EsquecerOCampo(Campo c)
        {
            foreach (var cel in c.Celulas.Values) EsquecerACelula(cel);
            c.Celulas.Clear();
            c.Montando.Clear();   // (as Tasks que ainda rodam terminam sozinhas e vão para o lixo)
        }

        static void EsquecerACelula(Cel cel)
        {
            if (cel.Tampa != null) Destroy(cel.Tampa);
            cel.Tampa = null;
            if (cel.TampaPronta != null) MalhaDeObra.Devolver(cel.TampaPronta);
            cel.TampaPronta = null;
        }

        /// <summary>O estado do milharal agora (pela fazenda e pela época, ou o da ação 35); -1: desligado.</summary>
        static int EstadoDe(Campo c)
        {
            if (c.Forcado >= 0) return c.Forcado >= 3 ? -1 : c.Forcado;
            return (int)FazendasDaParteC.Milharal(c.Lugar.EstadoDaFazenda, LakewoodNaCena.NoAntes);
        }

        // ------------------------------------------------------------------ a montagem das células (numa Task)

        static Cel MontarACelula(ChaoDeLakewood chao, LugarDaParteC l, Rect ret, int ci, int cj, bool antes, EstadoDoMilharal estado, Matrix4x4 paraOMundo)
        {
            var cel = new Cel { Chave = ci * 1024 + cj, EstadoDaTampa = estado };
            float u0 = ret.xMin + ci * Celula, v0 = ret.yMin + cj * Celula;
            float u1 = Mathf.Min(ret.xMax, u0 + Celula), v1 = Mathf.Min(ret.yMax, v0 + Celula);
            int semente = l.Semente;
            var mats = new List<Matrix4x4>(800);
            var pes = new List<Vector3>(800);
            var grade = new List<int>(800);
            var modelo = new List<byte>(800);
            var giros = new List<float>(800);
            var escalas = new List<Vector3>(800);
            float yMin = float.MaxValue, yMax = float.MinValue;
            // a fração que falta no tomado (25–30%), pelo campo
            float falta = 0.25f + 0.05f * (float)((Sorteio.Hash(semente, 0, 0, 3301) & 0xffff) / 65535.0);
            int a0 = Mathf.CeilToInt((u0 - ret.xMin - 0.5f * EntreFileiras) / EntreFileiras - 0.0001f);
            int b0 = Mathf.CeilToInt((v0 - ret.yMin - 0.5f * EntrePes) / EntrePes - 0.0001f);
            for (int a = Mathf.Max(0, a0); ; a++)
            {
                float u = ret.xMin + 0.5f * EntreFileiras + a * EntreFileiras;
                if (u >= u1 || u > ret.xMax - 0.3f) break;
                for (int b = Mathf.Max(0, b0); ; b++)
                {
                    float v = ret.yMin + 0.5f * EntrePes + b * EntrePes;
                    if (v >= v1 || v > ret.yMax - 0.3f) break;
                    ulong h = Sorteio.Hash(semente, a, b, 3307);
                    float S(int k) => ((h >> (k * 8)) & 0xff) / 255f;
                    if (!antes && S(0) < falta) continue;
                    float du = (S(1) - 0.5f) * 2f * Desvio, dv = (S(2) - 0.5f) * 2f * Desvio;
                    var mapa = l.DoPar(new Vector2(u + du, v + dv));
                    if (chao.Agua(mapa.x, mapa.y, out _, 0.5f)) continue;
                    if (chao.LoteEm(mapa.x, mapa.y, 1f) != null) continue;
                    if (chao.EstradaPerto(mapa.x, mapa.y, 2f, out _, out _, out _, out _)) continue;
                    float y = chao.Altura(mapa.x, mapa.y);
                    var pe = OrigemDeLakewood.NoMundo(new Vector3(mapa.x, y - 0.03f, mapa.y));
                    float giro = l.GiroDoPar + S(3) * 360f;
                    float s = 0.85f + 0.3f * S(4);
                    float alto = antes ? s : 0.7f + 0.45f * S(5);
                    var rot = Quaternion.Euler(0f, giro, 0f);
                    bool tombado = !antes && S(6) < 0.1f;
                    if (tombado)
                    {
                        float t = S(7) * Mathf.PI * 2f;
                        rot = Quaternion.AngleAxis(60f + 20f * S(5), new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t))) * rot;
                        cel.Tombados++;
                    }
                    var escala = new Vector3(s, alto, s);
                    mats.Add(Matrix4x4.TRS(pe, rot, escala));
                    pes.Add(pe);
                    grade.Add(a * 4096 + b);
                    modelo.Add((byte)(Sorteio.Hash(semente, a, b, 3309) & 1UL));
                    giros.Add(giro);
                    escalas.Add(escala);
                    yMin = Mathf.Min(yMin, pe.y);
                    yMax = Mathf.Max(yMax, pe.y);
                }
            }
            cel.Matrizes = mats.ToArray();
            cel.Pes = pes.ToArray();
            cel.Grade = grade.ToArray();
            cel.Modelo = modelo.ToArray();
            cel.Giro = giros.ToArray();
            cel.Escala = escalas.ToArray();
            // a caixa no mundo (pelos 4 cantos da célula)
            var meio = paraOMundo.MultiplyPoint3x4(new Vector3((u0 + u1) * 0.5f, 0f, (v0 + v1) * 0.5f));
            if (yMin > yMax)
            {
                var mc = l.DoPar(new Vector2((u0 + u1) * 0.5f, (v0 + v1) * 0.5f));
                yMin = yMax = chao.Altura(mc.x, mc.y);
            }
            float meiaDiagonal = 0.5f * Mathf.Sqrt((u1 - u0) * (u1 - u0) + (v1 - v0) * (v1 - v0));
            cel.Centro = new Vector3(meio.x, (yMin + yMax) * 0.5f + 1.2f, meio.z);
            cel.Caixa = new Bounds(cel.Centro, new Vector3(meiaDiagonal * 2f + 1f, yMax - yMin + 4f, meiaDiagonal * 2f + 1f));
            // a tampa de longe da célula (as alturas do relevo a cada 10 m, relativas ao y 0 do quadro do par)
            var rc = Rect.MinMaxRect(u0, v0, u1, v1);
            KitDaFazenda.GradeDoMilharal(rc, KitDaFazenda.PassoDoMilharalDeLonge, out int nx, out int nz);
            var alturas = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                {
                    var q = l.DoPar(KitDaFazenda.PontoDaGrade(rc, nx, nz, i, j));
                    alturas[i, j] = chao.Altura(q.x, q.y);
                }
            var tampa = MalhaDeObra.Emprestar();
            KitDaFazenda.MilharalDeLonge(tampa, Matrix4x4.identity, rc, alturas, estado, new System.Random(semente + cel.Chave));
            cel.TampaPronta = tampa;
            return cel;
        }

        // as células de cada campo: as que faltam (a até 110 m) começam a ser montadas; as prontas entram; as longe (140 m) saem
        void ReverAsCelulas(Vector3 c)
        {
            var chao = _lw.ChaoNoMapa;
            bool antes = LakewoodNaCena.NoAntes;
            int montados = 0;
            foreach (var campo in _campos)
            {
                int estado = EstadoDe(campo);
                // as prontas
                if (campo.Montando.Count > 0)
                {
                    List<int> prontas = null;
                    foreach (var par in campo.Montando)
                        if (par.Value.IsCompleted) (prontas ??= new List<int>()).Add(par.Key);
                    if (prontas != null)
                        foreach (var k in prontas)
                        {
                            var t = campo.Montando[k];
                            campo.Montando.Remove(k);
                            if (t.IsFaulted) { Debug.LogException(t.Exception); continue; }
                            var cel = t.Result;
                            if (campo.Amassados.TryGetValue(k, out var amassados))
                                foreach (var i in amassados)
                                    if (i >= 0 && i < cel.Pes.Length) Amassar(cel, i, cel.Pes[i] + Vector3.right * 0.3f, false);   // (a revisão do C3: o índice de outra montagem)
                            campo.Celulas[k] = cel;
                        }
                }
                if (estado < 0)
                {
                    foreach (var cel in campo.Celulas.Values) PesMontadosConta(cel, ref montados);
                    continue;
                }
                for (int ci = 0; ci < campo.Nx; ci++)
                    for (int cj = 0; cj < campo.Nz; cj++)
                    {
                        int chave = ci * 1024 + cj;
                        float d = DistanciaDaCelula(campo, ci, cj, c);
                        if (campo.Celulas.TryGetValue(chave, out var cel))
                        {
                            if (d > EsqueceA)
                            {
                                EsquecerACelula(cel);
                                campo.Celulas.Remove(chave);
                            }
                            continue;
                        }
                        if (d > MontaA || campo.Montando.ContainsKey(chave) || campo.Montando.Count >= MaxMontando) continue;
                        var l = campo.Lugar;
                        var ret = campo.Ret;
                        var M = campo.ParaOMundo;
                        int a = ci, b = cj;
                        var e = (EstadoDoMilharal)estado;
                        campo.Montando[chave] = Task.Run(() => MontarACelula(chao, l, ret, a, b, antes, e, M));
                    }
                foreach (var cel in campo.Celulas.Values) PesMontadosConta(cel, ref montados);
                // o log, uma vez, quando o campo inteiro ficou pronto
                if (!campo.Logou && campo.Montando.Count == 0 && campo.Celulas.Count == campo.Nx * campo.Nz)
                {
                    campo.Logou = true;
                    int pes = 0, tombados = 0;
                    foreach (var cel in campo.Celulas.Values) { pes += cel.Pes.Length; tombados += cel.Tombados; }
                    Debug.Log($"[Milharal] {campo.Lugar.NomeNaTela}: {campo.Celulas.Count} células, {pes} pés ({(antes ? "as fileiras cheias, do Antes" : $"tomado: {tombados} tombados")}); {(EstadoDoMilharal)estado}{(_doKit ? ", o pé do kit" : "")}.");
                }
            }
            PesMontados = montados;
        }

        static void PesMontadosConta(Cel cel, ref int n) => n += cel.Pes.Length;

        // a distância (no chão) da câmera à célula (ci, cj) do campo, pelo quadro do par
        static float DistanciaDaCelula(Campo campo, int ci, int cj, Vector3 c)
        {
            var uv = campo.Lugar.NoPar(OrigemDeLakewood.NoMapa(new Vector2(c.x, c.z)));
            float u0 = campo.Ret.xMin + ci * Celula, v0 = campo.Ret.yMin + cj * Celula;
            float u1 = Mathf.Min(campo.Ret.xMax, u0 + Celula), v1 = Mathf.Min(campo.Ret.yMax, v0 + Celula);
            float du = Mathf.Max(Mathf.Max(u0 - uv.x, 0f), uv.x - u1), dv = Mathf.Max(Mathf.Max(v0 - uv.y, 0f), uv.y - v1);
            return Mathf.Sqrt(du * du + dv * dv);
        }

        // a distância (no chão) de um ponto do mundo ao retângulo do campo
        static float DistanciaDoCampo(Campo campo, Vector3 p)
        {
            var uv = campo.Lugar.NoPar(OrigemDeLakewood.NoMapa(new Vector2(p.x, p.z)));
            var r = campo.Ret;
            float du = Mathf.Max(Mathf.Max(r.xMin - uv.x, 0f), uv.x - r.xMax), dv = Mathf.Max(Mathf.Max(r.yMin - uv.y, 0f), uv.y - r.yMax);
            return Mathf.Sqrt(du * du + dv * dv);
        }

        // ------------------------------------------------------------------ o quadro

        void Update()
        {
            if (!Preparar() || _campos.Count == 0) { PesDesenhados = Triangulos = 0; return; }
            ConferirAEpoca();
            var cam = Camera.main;
            if (cam == null) return;
            _relogio.Restart();
            Vector3 c = cam.transform.position;
            float agora = Time.time;
            float alcance = Mathf.Min(90f, Graficos.Desenho(100f) - 10f);
            ReverAsCelulas(c);
            if (agora >= _proximoAmassado)
            {
                _proximoAmassado = agora + 0.2f;
                AmassarEmVolta(c);
            }
            // a lista: a cada quadro com a câmera perto de um milharal (a 3ª pessoa), senão quando ela anda 0,25 m ou a 0,2 s
            var local = JogadorRede.Local;
            bool pertoDeUm = false;
            foreach (var campo in _campos)
                if (DistanciaDoCampo(campo, c) < PertoDoSegmento) { pertoDeUm = true; break; }
            GeometryUtility.CalculateFrustumPlanes(cam, _planos);
            if (pertoDeUm || float.IsNaN(_revistoEm.x) || (c - _revistoEm).sqrMagnitude > 0.0625f || agora - _revistoQuando > 0.2f)
            {
                _revistoEm = c;
                _revistoQuando = agora;
                MontarAsListas(c, alcance, pertoDeUm && local != null ? local.transform.position : (Vector3?)null);
            }
            Desenhar(cam, c, alcance);
            Hooks(c, agora);
            _relogio.Stop();
            UltimoMs = (float)_relogio.Elapsed.TotalMilliseconds;
            MaiorMs = Mathf.Max(MaiorMs * 0.995f, UltimoMs);
            if (_reguaAte > 0f) PassoDaRegua(agora);
        }

        void MontarAsListas(Vector3 c, float alcance, Vector3? jogador)
        {
            for (int m = 0; m < 2; m++)
            {
                _sombra[m].Clear();
                for (int l = 0; l < 3; l++) { _listas[m, l].Clear(); _listasQueimadas[m, l].Clear(); }
            }
            _tampas.Clear();
            _ordem.Clear();
            int tetoDePes = Graficos.Qualidade <= 0 ? 2000 : Graficos.Qualidade == 1 ? 3000 : 4000;
            float troca1 = Mathf.Min(Lod0Ate, alcance / 3f) , troca2 = alcance * 2f / 3f;
            float tampaDe = alcance - 10f;
            foreach (var campo in _campos)
            {
                int estado = EstadoDe(campo);
                if (estado < 0) continue;
                foreach (var cel in campo.Celulas.Values)
                {
                    float d = Vector2.Distance(new Vector2(cel.Centro.x, cel.Centro.z), new Vector2(c.x, c.z));
                    if (!GeometryUtility.TestPlanesAABB(_planos, cel.Caixa)) continue;
                    // a tampa: a célula com o meio além de alcance − 10
                    if (d > tampaDe)
                    {
                        if (cel.Tampa == null && cel.TampaPronta != null)
                        {
                            cel.Tampa = cel.TampaPronta.ParaMesh($"Milharal de longe ({campo.Lugar.NomeNaTela}, {cel.Chave})");
                            MalhaDeObra.Devolver(cel.TampaPronta);
                            cel.TampaPronta = null;
                        }
                        if (cel.Tampa != null) _tampas.Add((cel.Tampa, campo.ParaOMundo));
                    }
                    float meia = cel.Caixa.extents.x;
                    if (d - meia > alcance) continue;
                    _ordem.Add((campo, cel, d));
                }
            }
            _ordem.Sort((x, y) => x.d.CompareTo(y.d));
            int pes = 0, tris = 0;
            float alcance2 = alcance * alcance, sombra2 = SombraAte * SombraAte;
            Vector3 a = c, b = jogador ?? c;
            bool cortar = jogador.HasValue;
            foreach (var (campo, cel, _) in _ordem)
            {
                int estado = EstadoDe(campo);
                bool alto = estado == (int)EstadoDoMilharal.Alto;
                bool queimado = estado == (int)EstadoDoMilharal.Queimado;
                var colhe = alto ? Matrix4x4.identity : Matrix4x4.Scale(new Vector3(1f, 0.22f, 1f));
                for (int i = 0; i < cel.Pes.Length; i++)
                {
                    var p = cel.Pes[i];
                    float dx = p.x - c.x, dz = p.z - c.z, dy = p.y - c.y;
                    float d2 = dx * dx + dz * dz + dy * dy;
                    if (d2 > alcance2) continue;
                    if (cortar && alto)
                    {
                        if (dx * dx + dz * dz < 1.44f) continue;
                        if (DistanciaAoSegmento2(new Vector2(p.x, p.z), new Vector2(a.x, a.z), new Vector2(b.x, b.z)) < 0.49f) continue;
                    }
                    float d = Mathf.Sqrt(d2);
                    int mo = cel.Modelo[i];
                    int lod = d < troca1 ? 0 : d < troca2 ? 1 : 2;
                    bool sombra = alto && lod == 0 && d2 < sombra2;
                    int t = _tris[mo, lod] * (sombra ? 2 : 1);
                    while (tris + t > TetoDeTriangulos && lod < 2)
                    {
                        lod++;
                        sombra = false;
                        t = _tris[mo, lod];
                    }
                    if (tris + t > TetoDeTriangulos) goto fim;
                    tris += t;
                    var M = alto ? cel.Matrizes[i] : cel.Matrizes[i] * colhe;
                    if (sombra) _sombra[mo].Add(M);
                    else if (queimado) _listasQueimadas[mo, lod].Add(M);
                    else _listas[mo, lod].Add(M);
                    if (++pes >= tetoDePes) goto fim;
                }
            }
            fim:
            PesDesenhados = pes;
            Triangulos = tris;
        }

        static float DistanciaAoSegmento2(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (a + ab * t - p).sqrMagnitude;
        }

        void Desenhar(Camera cam, Vector3 c, float alcance)
        {
            _bloco.SetVector(SomeId, new Vector4(alcance - 10f, alcance, 0f, 0f));
            _bloco.SetFloat(DobraId, 0.45f);
            _blocoQueimado.SetVector(SomeId, new Vector4(alcance - 10f, alcance, 0f, 0f));
            _blocoQueimado.SetFloat(DobraId, 0f);
            _blocoQueimado.SetTexture(BaseMapId, _escura);
            var caixa = new Bounds(c, Vector3.one * (alcance * 2f + 20f));
            for (int m = 0; m < 2; m++)
            {
                DesenharLista(cam, caixa, _malhas[m, 0], _sombra[m], _bloco, ShadowCastingMode.On);
                for (int l = 0; l < 3; l++)
                {
                    DesenharLista(cam, caixa, _malhas[m, l], _listas[m, l], _bloco, ShadowCastingMode.Off);
                    DesenharLista(cam, caixa, _malhas[m, l], _listasQueimadas[m, l], _blocoQueimado, ShadowCastingMode.Off);
                }
            }
            if (_materialDaTampa != null)
            {
                var rp = new RenderParams(_materialDaTampa)
                {
                    layer = 0,
                    receiveShadows = true,
                    shadowCastingMode = ShadowCastingMode.Off,
                    lightProbeUsage = LightProbeUsage.Off,
                    reflectionProbeUsage = ReflectionProbeUsage.Off,
                    camera = Application.isPlaying ? cam : null,
                };
                // (11/12/2026, o T5: a troca da época esquece as células e destrói a tampa; a lista só se refaz no próximo
                // MontarAsListas, e no quadro do meio a tampa destruída dava a MissingReferenceException no RenderMesh)
                foreach (var (malha, M) in _tampas) if (malha != null) Graphics.RenderMesh(rp, malha, 0, M);
            }
        }

        void DesenharLista(Camera cam, Bounds caixa, Mesh malha, List<Matrix4x4> lista, MaterialPropertyBlock bloco, ShadowCastingMode sombra)
        {
            int n = lista.Count;
            if (n == 0 || malha == null || _material == null) return;
            var rp = new RenderParams(_material)
            {
                layer = 0,
                receiveShadows = true,
                shadowCastingMode = sombra,
                worldBounds = caixa,
                lightProbeUsage = LightProbeUsage.Off,
                reflectionProbeUsage = ReflectionProbeUsage.Off,
                matProps = bloco,
                camera = Application.isPlaying ? cam : null,
            };
            for (int ini = 0; ini < n; ini += 1023)
                Graphics.RenderMeshInstanced(rp, malha, 0, lista, Mathf.Min(1023, n - ini), ini);
        }

        // ------------------------------------------------------------------ o amassado

        void AmassarEmVolta(Vector3 c)
        {
            foreach (var j in JogadorRede.Todos)
                if (j != null) AmassarPerto(j.transform.position, c);
            // (a revisão do C3: a lista do ZombieManager, os de verdade no anfitrião e as cópias no cliente, sem o
            // FindObjectsByType a cada 0,5 s)
            var zm = ZombieManager.Instancia;
            var zumbis = zm != null ? zm.Visiveis() : null;
            if (zumbis == null) return;
            for (int k = 0; k < zumbis.Count; k++)
            {
                var z = zumbis[k];
                if (z != null && z.isActiveAndEnabled && !z.Morto) AmassarPerto(z.transform.position, c);
            }
        }

        void AmassarPerto(Vector3 quem, Vector3 c)
        {
            if ((quem - c).sqrMagnitude > 1600f) return;
            var mapa = OrigemDeLakewood.NoMapa(new Vector2(quem.x, quem.z));
            foreach (var campo in _campos)
            {
                if (EstadoDe(campo) != (int)EstadoDoMilharal.Alto) continue;
                if ((mapa - campo.CentroNoMapa).sqrMagnitude > campo.Raio * campo.Raio) continue;
                var uv = campo.Lugar.NoPar(mapa);
                if (!campo.Ret.Contains(uv)) continue;
                int ci = Mathf.Clamp(Mathf.FloorToInt((uv.x - campo.Ret.xMin) / Celula), 0, campo.Nx - 1);
                int cj = Mathf.Clamp(Mathf.FloorToInt((uv.y - campo.Ret.yMin) / Celula), 0, campo.Nz - 1);
                // a célula dele e as vizinhas (o pé pode estar do outro lado da linha)
                for (int di = -1; di <= 1; di++)
                    for (int dj = -1; dj <= 1; dj++)
                    {
                        int chave = (ci + di) * 1024 + (cj + dj);
                        if (!campo.Celulas.TryGetValue(chave, out var cel)) continue;
                        if (!cel.Caixa.Contains(new Vector3(quem.x, cel.Caixa.center.y, quem.z)) && cel.Caixa.SqrDistance(quem) > 1f) continue;
                        for (int i = 0; i < cel.Pes.Length; i++)
                        {
                            var p = cel.Pes[i];
                            float dx = p.x - quem.x, dz = p.z - quem.z;
                            if (dx * dx + dz * dz > 0.49f) continue;
                            if (!campo.Amassados.TryGetValue(chave, out var set)) campo.Amassados[chave] = set = new HashSet<int>();
                            if (!set.Add(i)) continue;
                            Amassar(cel, i, quem, true);
                        }
                    }
                return;
            }
        }

        // o pé i tomba 65° para longe de quem passou, com a escala y 0,6
        static void Amassar(Cel cel, int i, Vector3 quem, bool _)
        {
            var p = cel.Pes[i];
            var longe = new Vector3(p.x - quem.x, 0f, p.z - quem.z);
            if (longe.sqrMagnitude < 1e-4f) longe = Vector3.right;
            longe.Normalize();
            var eixo = Vector3.Cross(Vector3.up, longe);
            var rot = Quaternion.AngleAxis(65f, eixo) * Quaternion.Euler(0f, cel.Giro[i], 0f);
            var e = cel.Escala[i];
            cel.Matrizes[i] = Matrix4x4.TRS(p, rot, new Vector3(e.x, e.y * 0.6f, e.z));
        }

        // ------------------------------------------------------------------ os ganchos

        /// <summary>
        /// O ponto (no mundo) está dentro de um milharal alto e a até 2,2 m do chão (o <see cref="ZombieManager.SobOMilho"/>):
        /// o círculo do campo, o retângulo e só então a altura.
        /// </summary>
        public bool Dentro(Vector3 p)
        {
            if (_lw == null || _lw.ChaoNoMapa == null) return false;
            var mapa = OrigemDeLakewood.NoMapa(new Vector2(p.x, p.z));
            foreach (var campo in _campos)
            {
                if ((mapa - campo.CentroNoMapa).sqrMagnitude > campo.Raio * campo.Raio) continue;
                if (EstadoDe(campo) != (int)EstadoDoMilharal.Alto) continue;
                if (!campo.Ret.Contains(campo.Lugar.NoPar(mapa))) continue;
                return p.y <= _lw.ChaoNoMapa.Altura(mapa.x, mapa.y) + AlturaQueEsconde;
            }
            return false;
        }

        void Hooks(Vector3 c, float agora)
        {
            // o milho que denuncia (no anfitrião, depois do apocalipse). (11/12/2026, a revisão do C3: a tabela da seção 2 do projeto,
            // que manda nos módulos, diz "o som e o Barulho" também com a Parte C desligada, na fuga e na campanha; só o Antes fica
            // sem o Barulho. O 12.4 dizia "só com a C ligada": vale a tabela)
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer && !LakewoodNaCena.NoAntes && agora >= _proximaDenuncia)
            {
                _proximaDenuncia = agora + 0.5f;
                foreach (var j in JogadorRede.Todos)
                {
                    if (j == null || j.Agachado.Value || j.Velocidade <= 1.2f) continue;
                    var pes = j.transform.position;
                    if (!Dentro(pes + Vector3.up * 0.1f)) continue;
                    if (_ultimaDenuncia.TryGetValue(j, out float ultima) && agora - ultima < 1.5f) continue;
                    _ultimaDenuncia[j] = agora;
                    ZombieManager.Barulho(pes, j, j.Velocidade > 3.1f ? 14f : 9f);
                }
            }
            // o farfalhar (em cada máquina, para quem está perto da câmera): um passo a cada 0,8 m andando dentro do milho alto
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null) continue;
                var pos = j.transform.position;
                if ((pos - c).sqrMagnitude > 900f) { _passos.Remove(j); continue; }
                if (!_passos.TryGetValue(j, out var passo)) { _passos[j] = (pos, 0f); continue; }
                float andou = passo.andou + new Vector2(pos.x - passo.onde.x, pos.z - passo.onde.z).magnitude;
                bool agachado = j.Agachado.Value;
                bool correndo = j.Velocidade > 3.1f;
                float cada = correndo ? 1.0f : 0.8f;
                if (andou >= cada)
                {
                    andou = 0f;
                    if (j.Velocidade > 0.3f && _farfalhar != null && _farfalhar.Length > 0 && Dentro(pos + Vector3.up * 0.1f))
                        Efeitos.Som(_farfalhar, pos + Vector3.up * 0.9f, agachado ? 0.22f : correndo ? 0.85f : 0.5f, true, agachado ? 10f : 22f);
                }
                _passos[j] = (pos, andou);
            }
            // o rodapé
            var local = JogadorRede.Local;
            _escondido = local != null && local.Agachado.Value && Dentro(local.transform.position + Vector3.up * 0.1f);
        }

        void OnGUI()
        {
            if (!_escondido || Event.current.type != EventType.Repaint || ModoVideo.Ligado || GravacaoNoMundo.SemHud) return;
            float u = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
            if (_estilo == null || !Mathf.Approximately(u, _u))
            {
                _u = u;
                var fonte = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Arial" }, 32);
                _estilo = new GUIStyle(GUI.skin.label)
                {
                    font = fonte, fontSize = Mathf.RoundToInt(18 * u), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                };
                _estilo.normal.textColor = new Color(0.86f, 0.93f, 0.62f);
                _sombraDoTexto = new GUIStyle(_estilo);
                _sombraDoTexto.normal.textColor = Color.black;
            }
            GUI.depth = -5;
            float largura = 420f * u, altura = 28f * u;
            float y = Screen.height - 112f * (Screen.height / 720f);
            var r = new Rect((Screen.width - largura) * 0.5f, y - altura, largura, altura);
            var antes = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 2f * u, r.y + 2f * u, r.width, r.height), "Escondido no milho", _sombraDoTexto);
            GUI.color = Color.white;
            GUI.Label(r, "Escondido no milho", _estilo);
            GUI.color = antes;
        }

        // ------------------------------------------------------------------ o F1

        LugarDaParteC CampoMaisPerto(Vector3 p, out Campo melhor)
        {
            melhor = null;
            float d = float.MaxValue;
            foreach (var campo in _campos)
            {
                float dc = DistanciaDoCampo(campo, p);
                if (dc < d) { d = dc; melhor = campo; }
            }
            return melhor?.Lugar;
        }

        /// <summary>A ação 35: o milharal mais perto fica alto (0), colhido (1), queimado (2) ou desligado (3), só na sessão.</summary>
        public string Forcar(Vector3 perto, int n)
        {
            if (!Preparar()) return "Sem o Lakewood nesta cena.";
            var l = CampoMaisPerto(perto, out var campo);
            if (campo == null) return "Nenhum milharal no registro.";
            campo.Forcado = (sbyte)Mathf.Clamp(n, 0, 3);
            EsquecerOCampo(campo);   // (as tampas e os pés refeitos no estado novo)
            campo.Logou = false;
            string[] nomes = { "alto", "colhido", "queimado", "desligado" };
            return $"o milharal d{l.NaFrase}: {nomes[campo.Forcado]} (só nesta sessão)";
        }

        /// <summary>O meio do milharal da fazenda (no mapa) e se ela tem um (as ações 31 e 34).</summary>
        public static bool MeioDoMilharal(LugarDaParteC l, out Vector2 noMapa)
        {
            noMapa = Vector2.zero;
            if (l == null || l.Milharal.width <= 0f) return false;
            noMapa = l.DoPar(l.Milharal.center);
            return true;
        }

        /// <summary>A linha do painel do F1.</summary>
        public string Linha()
        {
            var local = JogadorRede.Local;
            return $"Milharal: pés {PesMontados} (desenhados {PesDesenhados}), {Triangulos / 1000f:0.#} mil triângulos, {UltimoMs:0.00} ms " +
                   $"(maior {MaiorMs:0.00}); escondido: {(_escondido ? "sim" : "não")}{(local != null && !_escondido && Dentro(local.transform.position + Vector3.up * 0.1f) ? " (dentro, em pé)" : "")}" +
                   (_doKit ? "; o pé do kit" : "");
        }

        /// <summary>A ação 39: a régua da fazenda por 's' segundos (os ms, os pés e os triângulos), com o log no fim.</summary>
        public string ComecarARegua(float s)
        {
            _reguaAte = Time.time + s;
            _reguaInicio = Time.time;
            _reguaSoma = _reguaMaior = 0.0;
            _reguaQuadros = _reguaMaisPes = _reguaMaisTris = 0;
            return $"a régua da fazenda: {s:0} s aqui (o log no fim)";
        }

        void PassoDaRegua(float agora)
        {
            _reguaSoma += UltimoMs;
            _reguaMaior = System.Math.Max(_reguaMaior, UltimoMs);
            _reguaQuadros++;
            _reguaMaisPes = Mathf.Max(_reguaMaisPes, PesDesenhados);
            _reguaMaisTris = Mathf.Max(_reguaMaisTris, Triangulos);
            if (agora < _reguaAte) return;
            _reguaAte = -1f;
            float fps = _reguaQuadros / Mathf.Max(0.01f, agora - _reguaInicio);
            var ln = LugaresNaCena.Instancia;
            Debug.Log($"[Milharal] A régua ({agora - _reguaInicio:0} s, {_reguaQuadros} quadros, {fps:0} FPS): o milharal {_reguaSoma / Mathf.Max(1, _reguaQuadros):0.000} ms " +
                      $"(maior {_reguaMaior:0.000}), até {_reguaMaisPes} pés e {_reguaMaisTris / 1000f:0.#} mil triângulos; montados {PesMontados} pés; " +
                      $"as peças dos lugares {(ln != null ? $"{ln.UltimoMs:0.00} ms (maior {ln.MaiorMs:0.00})" : "-")}.");
        }
    }
}
