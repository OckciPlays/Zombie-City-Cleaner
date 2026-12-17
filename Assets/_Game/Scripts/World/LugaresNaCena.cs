using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 1: o C2c, o projeto 9.3) Os lugares da Parte C na cena, nas duas máquinas (sem rede: um
    /// componente do LakewoodNaCena, posto no fim do Awake dele). É dono de:
    ///  - um <see cref="MontadorDeLugar"/> por lugar com peças fora dos lotes (no lote 1: o poste do espantalho da Sullivan,
    ///    o espantalho de palha no Antes, e as 3 peças do lugar de teste do F1);
    ///  - as silhuetas de longe (<see cref="LongeDoLugar"/>), desenhadas no LateUpdate, depois de a câmera andar;
    ///  - o <see cref="FarolDoLugar"/> (no lote 1, só o do lugar de teste).
    /// Ouve os ganchos das obras (a obra do celeiro na cena esconde a silhueta de perto) e o começo de cada partida (o lugar
    /// de teste apaga e as peças saem: montam de novo quando alguém chegar perto).
    /// O lugar de teste só existe no anfitrião (as ações 10 e 11 do F1 vão para ele): o cliente não vê as peças (rede com
    /// cliente: não testada).
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed partial class LugaresNaCena : MonoBehaviour
    {
        public static LugaresNaCena Instancia { get; private set; }

        // ------------------------------------------------------------------ o lugar de teste (o projeto 9.7), no quadro do par

        /// <summary>A que distância à frente de quem pediu fica o centro do lugar de teste (m).</summary>
        public const float DistanciaDoTeste = 30f;
        /// <summary>A guarita (o meio no chão), o muro (o meio) e a torre (o meio dos 4 pés), em (u, v) do quadro do lugar de
        /// teste: o u para a direita de quem pediu, o v para a frente (quem pediu fica em v = -30).</summary>
        public static readonly Vector2 GuaritaNoTeste = new Vector2(-9f, 2f), MuroNoTeste = new Vector2(2f, -9f), TorreNoTeste = new Vector2(10f, 7f);
        /// <summary>Os 3 Ocos presos do Teste (para o C2a: <see cref="NoTeste"/> dá o ponto no mundo).</summary>
        public static readonly Vector2[] PresosNoTeste = { new Vector2(-4f, -12f), new Vector2(5f, 12f), new Vector2(14f, -4f) };
        /// <summary>A zona segura do Teste (o raio, no centro) e o recorte dela na torre (para o C2a).</summary>
        public const float ZonaSeguraDoTeste = 30f, RecorteDoTeste = 10f;
        public const float TamanhoDaGuarita = 4f, AlturaDaGuarita = 3f, LadoDaTorre = 3f, AlturaDaTorre = 12f;

        /// <summary>
        /// A peça entrou na cena (o lugar, o objeto e a peça; as caixas que abrem em <see cref="PecaDoLugar.Caixas"/>, no quadro
        /// da peça). O C2b põe as CaixaNaMira por aqui; o C3, a pose do espantalho. Zerado a cada Play; cada inscrito trata a
        /// exceção dele.
        /// </summary>
        public static Action<LugarDaParteC, GameObject, PecaDoLugar> AoMontarAPeca;
        /// <summary>A peça vai sair da cena (o objeto ainda existe).</summary>
        public static Action<LugarDaParteC, GameObject, PecaDoLugar> AoTirarAPeca;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar()
        {
            Instancia = null;
            AoMontarAPeca = null;
            AoTirarAPeca = null;
        }

        readonly Dictionary<int, MontadorDeLugar> _montadores = new Dictionary<int, MontadorDeLugar>();
        readonly LongeDoLugar _longe = new LongeDoLugar();
        readonly List<Vector3> _centros = new List<Vector3>();
        readonly List<int> _semLugar = new List<int>();
        FarolDoLugar _farol;
        Transform _pai;
        LakewoodNaCena _lw;
        float _proximaRevisao, _proximaLista;
        bool _antes;

        // o lugar de teste: onde as peças foram feitas (para ver se outro módulo o mudou) e o quadro em que foi posto
        Vector2 _testeEm = new Vector2(float.NaN, float.NaN);
        float _testeGiro;
        int _testeUnidade, _testePostoNoQuadro = -1;

        /// <summary>O tempo da última peça que entrou na cena e o maior desde o começo (ms; o F1).</summary>
        public float UltimoMs { get; private set; }
        public float MaiorMs { get; private set; }

        /// <summary>Quantas peças estão na cena (todos os lugares).</summary>
        public int PecasMontadas
        {
            get
            {
                int n = 0;
                foreach (var m in _montadores.Values) n += m.Montadas;
                return n;
            }
        }

        /// <summary>Quantas silhuetas foram desenhadas no último quadro, e quantas estão feitas.</summary>
        public int SilhuetasDesenhadas => _longe.Desenhadas;
        public int SilhuetasFeitas => _longe.Feitas;

        /// <summary>O farol (o F1 e os outros módulos).</summary>
        public FarolDoLugar Farol => _farol;

        /// <summary>Os montadores dos lugares (o C3: a pose do espantalho acha os postes montados por aqui).</summary>
        public IEnumerable<MontadorDeLugar> Montadores => _montadores.Values;

        void Awake()
        {
            Instancia = this;
            _lw = GetComponent<LakewoodNaCena>();
            var pai = new GameObject("Peças dos lugares (Parte C)");
            // (filho do Lakewood: o NavMeshDoMundo só junta as colisões da mesma cena)
            pai.transform.SetParent(transform, false);
            _pai = pai.transform;
            _farol = gameObject.AddComponent<FarolDoLugar>();
            LigarOsOutros();
        }

        /// <summary>O C3 põe aqui os componentes dele (a PoseDoEspantalho), num arquivo parcial.</summary>
        partial void LigarOsOutros();

        void OnEnable()
        {
            GanchosDaParteC.AoMontarAObra += AoMontarAObra;
            GanchosDaParteC.AoTirarAObra += AoTirarAObra;
            GanchosDaParteC.AoComecarAPartida += AoComecarAPartida;
        }

        void OnDisable()
        {
            GanchosDaParteC.AoMontarAObra -= AoMontarAObra;
            GanchosDaParteC.AoTirarAObra -= AoTirarAObra;
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartida;
        }

        void OnDestroy()
        {
            foreach (var m in _montadores.Values) m.Esvaziar(this);
            _montadores.Clear();
            _longe.Destruir();
            DesligarAsLinhas();
            if (_materialDasLinhas != null) Destroy(_materialDasLinhas);   // (11/12/2026, a revisão do C2)
            if (Instancia == this) Instancia = null;
        }

        // ------------------------------------------------------------------ a cada quadro

        void Update()
        {
            if (_lw == null) _lw = LakewoodNaCena.Instancia;
            var chao = _lw != null ? _lw.ChaoNoMapa : null;
            if (chao == null || _lw.ChaoNoMundo == null) return;
            bool antes = LakewoodNaCena.NoAntes;
            _antes = antes;
            // os lugares que ganham (ou perdem) as peças: a cada 2 s (as fazendas 2–8 ligam no C5; o Teste no F1)
            if (Time.time >= _proximaLista)
            {
                _proximaLista = Time.time + 2f;
                ConferirOsLugares(chao);
            }
            ConferirOTeste(chao);
            if (Time.time >= _proximaRevisao)
            {
                _proximaRevisao = Time.time + 0.25f;
                _centros.Clear();
                var cam = Camera.main;
                if (cam != null) _centros.Add(cam.transform.position);
                foreach (var j in JogadorRede.Todos) if (j != null) _centros.Add(j.transform.position);
                foreach (var m in _montadores.Values) m.Revisar(_centros, antes, this);
            }
            // uma peça por quadro, de todos os lugares
            var material = LakewoodNaCena.NaEpoca(_lw.materialDasCasas != null ? _lw.materialDasCasas : _lw.materialDaCidade);
            bool livre = true;
            foreach (var m in _montadores.Values)
                if (m.Receber(_pai, material, antes, this, livre)) livre = false;
            try { _longe.Atualizar(_lw, Camera.main, antes); }
            catch (Exception e) { Debug.LogWarning($"[Longe] As silhuetas deram erro: {e.Message}"); }
        }

        void LateUpdate()
        {
            try { _longe.Desenhar(Camera.main); }
            catch (Exception e) { Debug.LogWarning($"[Longe] O desenho das silhuetas deu erro: {e.Message}"); }
        }

        // as fazendas ativas ganham o montador (com as peças delas); as que desligaram perdem (o Teste é do ConferirOTeste)
        void ConferirOsLugares(ChaoDeLakewood chao)
        {
            foreach (var l in chao.Lugares)
            {
                if (l.Tipo == TipoDoLugarC.Teste) continue;
                bool tem = _montadores.ContainsKey(l.Indice);
                if (l.Ativo && !tem)
                {
                    var m = new MontadorDeLugar(l);
                    PecasDaFazenda(l, m);
                    PecasDoC3(l, m);
                    PecasDoC5(l, m);
                    PecasDoLote2(l, m);   // (11/12/2026, a Parte C, lote 2: LugaresNaCena.Lote2.cs)
                    PecasDoLote3(l, m);   // (12/12/2026, a Parte C, lote 3: LugaresNaCena.Lote3.cs)
                    _montadores[l.Indice] = m;
                    if (m.Pecas.Count > 0) Debug.Log($"[Montador] {l.Nome}: {m.Pecas.Count} peça(s) fora dos lotes.");
                }
                else if (!l.Ativo && tem) _semLugar.Add(l.Indice);
            }
            foreach (var k in _semLugar)
            {
                _montadores[k].Esvaziar(this);
                _montadores.Remove(k);
            }
            _semLugar.Clear();
        }

        /// <summary>O C3 põe aqui as peças fora dos lotes dele, num arquivo parcial.</summary>
        partial void PecasDoC3(LugarDaParteC l, MontadorDeLugar m);
        /// <summary>O C5 põe aqui as peças fora dos lotes dele (a cerca grande do pasto da leiteira), num arquivo parcial.</summary>
        partial void PecasDoC5(LugarDaParteC l, MontadorDeLugar m);

        // ------------------------------------------------------------------ as peças das fazendas

        /// <summary>
        /// O ponto do poste do espantalho no quadro do par (puro): na beira do milharal mais perto da casa, no meio dela, a 1 m
        /// para fora, de frente para a casa ('giroNoPar' em graus, no quadro do par; no mundo, some o GiroDoPar). Falso sem
        /// milharal. Para o C2a (a vaga 0 do ZumbisDoLugarC) e o C3 (a pose): o mesmo ponto do poste.
        /// </summary>
        public static bool PosteDoEspantalhoNoPar(LugarDaParteC l, out Vector2 uv, out float giroNoPar)
        {
            uv = Vector2.zero;
            giroNoPar = 0f;
            if (l == null || l.Tipo != TipoDoLugarC.Fazenda || l.Milharal.width <= 0f) return false;
            var a = KitDaFazenda.Arranjo(l.Desenho);
            var r = l.Milharal;
            // as 4 beiras (o meio de cada uma, 1 m para fora): a mais perto da casa
            var beiras = new[]
            {
                new Vector2(r.center.x, r.yMin - 1f), new Vector2(r.center.x, r.yMax + 1f),
                new Vector2(r.xMin - 1f, r.center.y), new Vector2(r.xMax + 1f, r.center.y),
            };
            float melhor = float.MaxValue;
            foreach (var b in beiras)
            {
                float d = (b - a.Casa).sqrMagnitude;
                if (d < melhor) { melhor = d; uv = b; }
            }
            // a frente da peça é o -z: o -z olha para a casa
            var dir = a.Casa - uv;
            giroNoPar = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg : 0f;
            return true;
        }

        /// <summary>O poste do espantalho no mundo (o pé, no chão) e o giro (graus). Falso sem milharal ou sem o Lakewood.</summary>
        public static bool PosteDoEspantalho(LugarDaParteC l, out Vector3 noMundo, out float giro)
        {
            noMundo = Vector3.zero;
            giro = 0f;
            var lw = LakewoodNaCena.Instancia;
            if (lw == null || lw.ChaoNoMapa == null || !PosteDoEspantalhoNoPar(l, out var uv, out float g)) return false;
            var mp = l.DoPar(uv);
            noMundo = OrigemDeLakewood.NoMundo(new Vector3(mp.x, lw.ChaoNoMapa.Altura(mp.x, mp.y), mp.y));
            giro = l.GiroDoPar + g;
            return true;
        }

        // a Sullivan (o desenho com o milharal e o espantalho): o poste (depois) e o espantalho de palha (no Antes), no mesmo ponto
        void PecasDaFazenda(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l.Tipo != TipoDoLugarC.Fazenda || l.Desenho != DesenhoDaFazenda.Sullivan || l.Numero <= 0) return;
            if (!PosteDoEspantalho(l, out var pe, out float giro)) return;
            m.Por(new PecaDoLugar
            {
                Nome = "o poste do espantalho", Centro = pe, Giro = giro, RaioDeMontar = 210f, RaioDeSair = 240f, SoDepois = true,
                Semente = l.Semente,
                Fazer = (vis, col, s) => KitDaFazenda.PosteDoEspantalho(vis, col, Matrix4x4.identity, new System.Random(s)),
            });
            m.Por(new PecaDoLugar
            {
                Nome = "o espantalho de palha", Centro = pe, Giro = giro, RaioDeMontar = 210f, RaioDeSair = 240f, SoDepois = false, SoAntes = true,
                Semente = l.Semente,
                Fazer = (vis, col, s) => KitDaFazenda.EspantalhoDePalha(vis, col, Matrix4x4.identity, new System.Random(s)),
            });
        }

        // ------------------------------------------------------------------ o lugar de teste

        /// <summary>O lugar de teste do registro (null sem o Lakewood).</summary>
        public static LugarDaParteC Teste
        {
            get
            {
                var chao = LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.ChaoNoMapa : null;
                if (chao == null) return null;
                foreach (var l in chao.Lugares) if (l.Tipo == TipoDoLugarC.Teste) return l;
                return null;
            }
        }

        /// <summary>Um ponto (u, v) do quadro do lugar de teste no mundo, no chão.</summary>
        public static Vector3 NoTeste(Vector2 uv)
        {
            var l = Teste;
            var lw = LakewoodNaCena.Instancia;
            if (l == null || lw == null || lw.ChaoNoMapa == null) return Vector3.zero;
            var mp = l.DoPar(uv);
            return OrigemDeLakewood.NoMundo(new Vector3(mp.x, lw.ChaoNoMapa.Altura(mp.x, mp.y), mp.y));
        }

        /// <summary>
        /// No anfitrião (a ação 10; o C2a e o C2c chamam, nesta ordem, no mesmo quadro): o lugar de teste a 30 m à frente de
        /// 'pe' ('frente' no chão; o v do quadro dele aponta para a frente), a caixa de 40 m, a 'unidade' (1010–1013) e Ativo. Uma
        /// vez por quadro: a segunda chamada devolve o mesmo lugar. As peças entram no próximo Update (o ConferirOTeste).
        /// </summary>
        public static LugarDaParteC PorOTeste(Vector3 pe, Vector3 frente, int unidade)
        {
            var l = Teste;
            if (l == null) return null;
            if (Instancia != null && Instancia._testePostoNoQuadro == Time.frameCount && l.Ativo) return l;
            frente.y = 0f;
            if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward;
            frente.Normalize();
            var centro = pe + frente * DistanciaDoTeste;
            var noMapa = OrigemDeLakewood.NoMapa(new Vector2(centro.x, centro.z));
            l.Centro = noMapa;
            l.OrigemDoPar = noMapa;
            l.GiroDoPar = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
            l.MeiaCaixa = new Vector2(20f, 20f);
            l.Raio = 30f;
            l.Unidade = unidade >= 1010 && unidade <= 1013 ? unidade : 1010;
            l.Ativo = true;
            if (Instancia != null) Instancia._testePostoNoQuadro = Time.frameCount;
            return l;
        }

        /// <summary>No anfitrião (a ação 11 e o começo da partida): o lugar de teste apaga (as peças saem e o farol apaga).</summary>
        public static void TirarOTeste()
        {
            var l = Teste;
            if (l != null) l.Ativo = false;
            if (Instancia != null && l != null) Instancia.ConferirOTeste(LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.ChaoNoMapa : null);
        }

        // o Teste mudou (posto, mudado por outro módulo ou apagado): as peças, a silhueta e o farol acompanham
        void ConferirOTeste(ChaoDeLakewood chao)
        {
            if (chao == null) return;
            LugarDaParteC l = null;
            foreach (var x in chao.Lugares) if (x.Tipo == TipoDoLugarC.Teste) { l = x; break; }
            if (l == null) return;
            bool tem = _montadores.TryGetValue(l.Indice, out var m);
            bool igual = tem && l.Centro == _testeEm && l.GiroDoPar == _testeGiro && l.Unidade == _testeUnidade;
            if (l.Ativo && igual) return;
            if (!l.Ativo && !tem) return;
            if (tem)
            {
                m.Esvaziar(this);
                _montadores.Remove(l.Indice);
                _longe.ObraNaCena(l.Indice, false);
                _longe.Esquecer(l.Indice);
            }
            if (!l.Ativo)
            {
                _farol.Largar(l.Indice);
                _testeEm = new Vector2(float.NaN, float.NaN);
                Debug.Log("[Montador] Teste: o lugar de teste apagou (as peças saíram).");
                return;
            }
            _testeEm = l.Centro;
            _testeGiro = l.GiroDoPar;
            _testeUnidade = l.Unidade;
            m = new MontadorDeLugar(l);
            PecasDoTeste(l, m);
            _montadores[l.Indice] = m;
            // o farol: no teto da guarita (a chaminé do lugar com gente)
            _farol.Querer(l, NoTeste(GuaritaNoTeste) + Vector3.up * (AlturaDaGuarita + 0.3f));
            Debug.Log($"[Montador] Teste: o lugar de teste em ({l.Centro.x:0}; {l.Centro.y:0}) do mapa, giro {l.GiroDoPar:0}°, unidade {l.Unidade}: {m.Pecas.Count} peças.");
        }

        // as 3 peças: a guarita, o muro e a torre (o quadro de cada peça: o chão em y = 0, a frente em -z, como o kit)
        void PecasDoTeste(LugarDaParteC l, MontadorDeLugar m)
        {
            int unidade = l.Unidade;
            float g = l.GiroDoPar;
            // a guarita: a porta para o -z (para quem pediu), o baú no fundo
            var guarita = new PecaDoLugar
            {
                Nome = "a guarita", Centro = NoTeste(GuaritaNoTeste), Giro = g, SoDepois = false, Semente = 1010,
                Fazer = (vis, col, s) => Guarita(vis, col, s),
                Depois = go =>
                {
                    // (a área de dentro: o sol e a chuva não entram; os Ocos ficam na sombra)
                    var dentro = new GameObject("Área interna");
                    dentro.transform.SetParent(go.transform, false);
                    dentro.transform.localPosition = new Vector3(0f, AlturaDaGuarita * 0.5f, 0f);
                    var area = dentro.AddComponent<AreaInterna>();
                    area.tamanho = new Vector3(TamanhoDaGuarita - 0.3f, AlturaDaGuarita, TamanhoDaGuarita - 0.3f);
                },
            };
            guarita.Caixas.Add(new PontoDeCaixa { Lugar = BauNaGuarita, Giro = 0f, Forma = 0, Unidade = unidade });
            m.Por(guarita);
            m.Por(new PecaDoLugar
            {
                Nome = "o muro", Centro = NoTeste(MuroNoTeste), Giro = g, SoDepois = false, Semente = 1011,
                Fazer = (vis, col, s) => Muro(vis, col, s),
            });
            m.Por(new PecaDoLugar
            {
                Nome = "a torre", Centro = NoTeste(TorreNoTeste), Giro = g, SoDepois = false, Semente = 1012, TrocaASilhueta = true,
                Fazer = (vis, col, s) => Torre(vis, col),
            });
        }

        /// <summary>O baú da guarita, no quadro dela (encostado no fundo, de frente para a porta).</summary>
        public static readonly Vector3 BauNaGuarita = new Vector3(0.6f, 0f, TamanhoDaGuarita * 0.5f - 0.6f);

        // a guarita (4 × 4 × 3 m): 4 paredes de tábuas (a da frente com o vão da porta e a folha aberta), o teto de chapa e o baú
        static void Guarita(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, int semente)
        {
            float t = TamanhoDaGuarita, h = AlturaDaGuarita, e = 0.12f, meia = t * 0.5f, porta = 1.1f;
            Cor parede = "MadeiraVelha";
            void Bloco(Vector3 meio, Vector3 tam, Cor cor, bool colide = true)
            {
                vis.Caixa(Matrix4x4.Translate(meio), tam, cor);
                if (colide) col.Add((meio, tam, 0f));
            }
            // o fundo e os lados
            Bloco(new Vector3(0f, h * 0.5f, meia - e * 0.5f), new Vector3(t, h, e), parede);
            Bloco(new Vector3(-meia + e * 0.5f, h * 0.5f, 0f), new Vector3(e, h, t - 2f * e), parede);
            Bloco(new Vector3(meia - e * 0.5f, h * 0.5f, 0f), new Vector3(e, h, t - 2f * e), parede);
            // a frente (em -z): duas partes e a verga, o vão da porta no meio
            float lado = (t - porta) * 0.5f;
            Bloco(new Vector3(-meia + lado * 0.5f, h * 0.5f, -meia + e * 0.5f), new Vector3(lado, h, e), parede);
            Bloco(new Vector3(meia - lado * 0.5f, h * 0.5f, -meia + e * 0.5f), new Vector3(lado, h, e), parede);
            Bloco(new Vector3(0f, h - 0.4f, -meia + e * 0.5f), new Vector3(porta, 0.8f, e), parede);
            // a folha da porta, aberta para fora (90°, na dobradiça da esquerda)
            var folha = Matrix4x4.TRS(new Vector3(-porta * 0.5f, 1.1f, -meia - porta * 0.5f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            vis.Caixa(folha, new Vector3(porta - 0.05f, 2.2f, 0.05f), "Madeira");
            // as ripas na frente das tábuas (o desenho), sem colisão
            for (int i = 0; i < 4; i++)
            {
                float x = -meia + 0.5f + i * (t - 1f) / 3f;
                if (Mathf.Abs(x) < porta * 0.5f + 0.1f) continue;
                Bloco(new Vector3(x, h * 0.5f, -meia - 0.02f), new Vector3(0.1f, h, 0.04f), "Madeira", false);
            }
            // o teto de chapa, um pouco caído para o fundo
            var teto = Matrix4x4.TRS(new Vector3(0f, h + 0.06f, 0f), Quaternion.Euler(-4f, 0f, 0f), Vector3.one);
            vis.Caixa(teto, new Vector3(t + 0.5f, 0.06f, t + 0.6f), "Ferrugem");
            col.Add((new Vector3(0f, h + 0.06f, 0f), new Vector3(t + 0.5f, 0.12f, t + 0.6f), 0f));
            // o baú (o kit, de frente para a porta), com a colisão dele
            var bau = Matrix4x4.Translate(BauNaGuarita);   // (a boca do baú do kit já olha para o -z: para a porta)
            var colDoBau = new List<(Vector3 meio, Vector3 tam, float giro)>();
            KitDaFazenda.Bau(vis, colDoBau, bau, new System.Random(semente));
            foreach (var (meio, tam, giro) in colDoBau) col.Add((meio, tam, giro));
        }

        // o muro (10 × 2,2 × 0,3 m): 3 postes e 8 tábuas deitadas, uma caixa de colisão
        static void Muro(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, int semente)
        {
            var r = new System.Random(semente);
            const float L = 10f, H = 2.2f, E = 0.3f;
            foreach (float x in new[] { -L * 0.5f + 0.15f, 0f, L * 0.5f - 0.15f })
                vis.Caixa(Matrix4x4.Translate(new Vector3(x, H * 0.5f + 0.1f, 0.05f)), new Vector3(0.18f, H + 0.2f, 0.18f), "Madeira");
            float alto = H / 8f;
            for (int i = 0; i < 8; i++)
            {
                // (cada tábua um pouco torta e de um tom: o muro feito às pressas)
                float y = alto * (i + 0.5f), torto = (float)(r.NextDouble() - 0.5) * 1.2f;
                var M = Matrix4x4.TRS(new Vector3((float)(r.NextDouble() - 0.5) * 0.2f, y, -0.06f), Quaternion.Euler(0f, 0f, torto), Vector3.one);
                vis.Caixa(M, new Vector3(L + 0.1f, alto - 0.02f, 0.06f), r.NextDouble() < 0.7 ? "MadeiraVelha" : "Compensado");
            }
            col.Add((new Vector3(0f, H * 0.5f, 0f), new Vector3(L, H, E), 0f));
        }

        // a torre de treliça (3 × 3 × 12 m): 4 pés, as cintas e os X de 3 em 3 m, a plataforma com o guarda-corpo
        static void Torre(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col)
        {
            float b = LadoDaTorre * 0.5f, c = b * 0.75f, h = AlturaDaTorre;
            Vector3 Pe(int sx, int sz, float y) => new Vector3(sx * Mathf.Lerp(b, c, y / h), y, sz * Mathf.Lerp(b, c, y / h));
            var cantos = new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) };
            foreach (var (sx, sz) in cantos)
            {
                vis.Tubo(Pe(sx, sz, 0f), Pe(sx, sz, h), 0.09f, 6, "Metal");
                // (a colisão de cada pé: uma caixa fina em pé, no meio dele)
                col.Add((Pe(sx, sz, h * 0.5f), new Vector3(0.22f, h, 0.22f), 0f));
            }
            for (float y = 3f; y <= h - 0.5f; y += 3f)
                for (int k = 0; k < 4; k++)
                {
                    var (ax, az) = cantos[k];
                    var (bx, bz) = cantos[(k + 1) % 4];
                    vis.Tubo(Pe(ax, az, y), Pe(bx, bz, y), 0.04f, 4, "Ferrugem");
                    vis.Tubo(Pe(ax, az, y - 3f), Pe(bx, bz, y), 0.03f, 4, "Ferrugem");
                }
            // a plataforma e o guarda-corpo
            float lado = 2f * c + 0.4f;
            vis.Caixa(Matrix4x4.Translate(new Vector3(0f, h + 0.05f, 0f)), new Vector3(lado, 0.1f, lado), "MadeiraVelha");
            col.Add((new Vector3(0f, h + 0.05f, 0f), new Vector3(lado, 0.1f, lado), 0f));
            for (int k = 0; k < 4; k++)
            {
                var (ax, az) = cantos[k];
                var (bx, bz) = cantos[(k + 1) % 4];
                var a = new Vector3(ax * lado * 0.5f, h + 1.05f, az * lado * 0.5f);
                var d = new Vector3(bx * lado * 0.5f, h + 1.05f, bz * lado * 0.5f);
                vis.Tubo(a, d, 0.035f, 4, "Metal");
                vis.Tubo(new Vector3(a.x, h + 0.1f, a.z), a, 0.035f, 4, "Metal");
                var meio = (a + d) * 0.5f;
                bool aoLongoDeX = Mathf.Abs(d.x - a.x) > 0.1f;
                col.Add((new Vector3(meio.x, h + 0.6f, meio.z), aoLongoDeX ? new Vector3(lado, 1f, 0.08f) : new Vector3(0.08f, 1f, lado), 0f));
            }
            // a escada (em -z): os 2 trilhos e os degraus de 40 em 40 cm, sem colisão (o teste não sobe nela)
            float zE = -b - 0.25f;
            vis.Tubo(new Vector3(-0.25f, 0f, zE), new Vector3(-0.25f, h, -c - 0.25f), 0.03f, 4, "Metal");
            vis.Tubo(new Vector3(0.25f, 0f, zE), new Vector3(0.25f, h, -c - 0.25f), 0.03f, 4, "Metal");
            for (float y = 0.4f; y < h; y += 0.4f)
            {
                float z = Mathf.Lerp(zE, -c - 0.25f, y / h);
                vis.Tubo(new Vector3(-0.25f, y, z), new Vector3(0.25f, y, z), 0.02f, 3, "Metal");
            }
        }

        // ------------------------------------------------------------------ do montador

        internal void MedirAPeca(float ms)
        {
            UltimoMs = ms;
            MaiorMs = Mathf.Max(MaiorMs, ms);
        }

        internal void AoEntrarAPeca(MontadorDeLugar m, PecaDoLugar p)
        {
            if (p.TrocaASilhueta) _longe.ObraNaCena(m.Lugar.Indice, true);
            var ouvintes = AoMontarAPeca;
            if (ouvintes == null) return;
            foreach (Action<LugarDaParteC, GameObject, PecaDoLugar> a in ouvintes.GetInvocationList())
            {
                try { a(m.Lugar, p.Objeto, p); }
                catch (Exception e) { Debug.LogWarning($"[Montador] {m.NomeDoLog}: quem ouve a peça {p.Nome} deu erro: {e.Message}"); }
            }
        }

        internal void AoSairAPeca(MontadorDeLugar m, PecaDoLugar p)
        {
            if (p.TrocaASilhueta) _longe.ObraNaCena(m.Lugar.Indice, false);
            var ouvintes = AoTirarAPeca;
            if (ouvintes == null) return;
            foreach (Action<LugarDaParteC, GameObject, PecaDoLugar> a in ouvintes.GetInvocationList())
            {
                try { a(m.Lugar, p.Objeto, p); }
                catch (Exception e) { Debug.LogWarning($"[Montador] {m.NomeDoLog}: quem ouve a saída da peça {p.Nome} deu erro: {e.Message}"); }
            }
        }

        // ------------------------------------------------------------------ os ganchos

        // a obra do celeiro de um lugar entrou: a silhueta de perto some (a obra mostra o resto)
        void AoMontarAObra(int lote, GameObject go, ObraPronta p)
        {
            try
            {
                if (EhOCeleiro(lote, out int lugar)) _longe.ObraNaCena(lugar, true);
            }
            catch (Exception e) { Debug.LogWarning($"[Longe] O gancho da obra do lote {lote} deu erro: {e.Message}"); }
        }

        void AoTirarAObra(int lote)
        {
            try
            {
                if (EhOCeleiro(lote, out int lugar)) _longe.ObraNaCena(lugar, false);
            }
            catch (Exception e) { Debug.LogWarning($"[Longe] O gancho da saída da obra do lote {lote} deu erro: {e.Message}"); }
        }

        bool EhOCeleiro(int lote, out int lugar)
        {
            lugar = -1;
            var chao = _lw != null ? _lw.ChaoNoMapa : null;
            if (chao == null || lote < 0 || lote >= chao.TodosOsLotes.Count) return false;
            var l = chao.LugarDoLote(lote);
            if (l == null) return false;
            lugar = l.Indice;
            return chao.TodosOsLotes[lote].nome == "celeiro";
        }

        // a partida nova: o Teste apaga, as peças saem (montam de novo quando alguém chegar perto) e o farol apaga
        void AoComecarAPartida()
        {
            try
            {
                TirarOTeste();
                foreach (var m in _montadores.Values) m.TirarDaCena(this);
                DesligarAsLinhas();
                Debug.Log("[Montador] A partida começou: as peças dos lugares saíram da cena.");
            }
            catch (Exception e) { Debug.LogWarning($"[Montador] O começo da partida deu erro: {e.Message}"); }
        }

        // ------------------------------------------------------------------ a ação 21: as caixas dos lugares e os pátios

        GameObject _linhas;
        Material _materialDasLinhas;

        /// <summary>As linhas no chão estão à vista (a ação 21).</summary>
        public bool LinhasAVista => _linhas != null;

        /// <summary>
        /// A ação 21 (só nesta máquina): mostra (ou tira) as caixas dos lugares ativos (amarelo) e os contornos dos pátios
        /// (azul, pelo C4: <see cref="ContornosDosPatios"/>), em linhas a 0,3 m do chão. Devolve quantas linhas.
        /// </summary>
        public int TrocarAsLinhas()
        {
            if (_linhas != null)
            {
                DesligarAsLinhas();
                return 0;
            }
            var chao = _lw != null ? _lw.ChaoNoMapa : null;
            if (chao == null) return 0;
            _linhas = new GameObject("Linhas dos lugares (F1)");
            _linhas.transform.SetParent(_pai, false);
            if (_materialDasLinhas == null) _materialDasLinhas = new Material(Shader.Find("Sprites/Default")) { name = "As linhas dos lugares" };
            int n = 0;
            foreach (var l in chao.Lugares)
            {
                if (!l.Ativo) continue;
                var u = l.EixoU * l.MeiaCaixa.x;
                var v = l.EixoV * l.MeiaCaixa.y;
                Linha($"Caixa: {l.Nome}", new[] { l.Centro - u - v, l.Centro + u - v, l.Centro + u + v, l.Centro - u + v }, new Color(1f, 0.85f, 0.2f, 0.9f), chao);
                n++;
                if (l.Milharal.width > 0f)
                {
                    var r = l.Milharal;
                    Linha($"Milharal: {l.Nome}", new[] { l.DoPar(new Vector2(r.xMin, r.yMin)), l.DoPar(new Vector2(r.xMax, r.yMin)), l.DoPar(new Vector2(r.xMax, r.yMax)), l.DoPar(new Vector2(r.xMin, r.yMax)) },
                        new Color(0.55f, 0.85f, 0.3f, 0.9f), chao);
                    n++;
                }
            }
            var contornos = new List<Vector2[]>();
            ContornosDosPatios(contornos);
            foreach (var c in contornos)
            {
                if (c == null || c.Length < 2) continue;
                Linha("Pátio", c, new Color(0.3f, 0.6f, 1f, 0.9f), chao);
                n++;
            }
            return n;
        }

        /// <summary>O C4 põe aqui os contornos dos pátios (no mapa, fechados), num arquivo parcial.</summary>
        partial void ContornosDosPatios(List<Vector2[]> contornos);

        // uma linha fechada no chão (os cantos no mapa, de 4 em 4 m entre eles)
        void Linha(string nome, Vector2[] cantos, Color cor, ChaoDeLakewood chao)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i < cantos.Length; i++)
            {
                var a = cantos[i];
                var b = cantos[(i + 1) % cantos.Length];
                int passos = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 4f));
                for (int k = 0; k < passos; k++)
                {
                    var p = Vector2.Lerp(a, b, k / (float)passos);
                    pts.Add(OrigemDeLakewood.NoMundo(new Vector3(p.x, chao.Altura(p.x, p.y) + 0.3f, p.y)));
                }
            }
            var go = new GameObject(nome);
            go.transform.SetParent(_linhas.transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = _materialDasLinhas;
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.widthMultiplier = 0.25f;
            lr.startColor = lr.endColor = cor;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.positionCount = pts.Count;
            lr.SetPositions(pts.ToArray());
        }

        void DesligarAsLinhas()
        {
            if (_linhas != null) Destroy(_linhas);
            _linhas = null;
        }
    }
}
