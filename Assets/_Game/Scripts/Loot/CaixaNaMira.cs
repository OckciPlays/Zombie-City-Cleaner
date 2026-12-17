using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: a seção 8.2 do projeto) O baú e o caixote dos lugares na mira (o molde do
    /// <see cref="Fauna.LixoNaMira"/>). Um gatilho do tamanho da caixa (+ 0,1 m), filho da obra (a caixa é da malha da obra:
    /// o kit da fazenda) ou da peça do lugar de teste. A chave é a posição no mapa (<see cref="SaqueDoLugar.ChaveDaCaixa"/>).
    /// Na lista do E, uma linha pelo estado:
    ///  - sem a Parte B (o Antes, o Dia 0, a fuga) ou fora de um lugar ativo da unidade dela: nada;
    ///  - na fazenda saqueada: "Baú revirado" / "Caixote revirado", sem ação (pelo estado: nada vai para a lista);
    ///  - aberta por alguém, com o que sobrou dentro: "Ver o que sobrou" (um toque); vazia: "Baú revirado";
    ///  - fechada: "Abrir o baú" (segurando 1,2 s) / "Abrir o caixote" (0,8 s). No fim, o pedido vai ao anfitrião
    ///    (<see cref="JogadorRede.PedirAbrirCaixa"/>), que confere, sorteia, guarda dentro dela e abre a tela do saque.
    /// </summary>
    public sealed class CaixaNaMira : Interagivel
    {
        /// <summary>A forma (<see cref="SaqueDoLugar.Bau"/>, <see cref="SaqueDoLugar.Caixote"/>) e a unidade de saque (1010–1013).</summary>
        public byte forma;
        public int unidade;
        /// <summary>O baú de teste do F1 (a ação 17): abre sem um lugar em volta (só no anfitrião, que o pôs).</summary>
        public bool doTeste;

        /// <summary>Os ids das opções: abrir (segurando) e ver o que sobrou (um toque). A linha da revirada é -1.</summary>
        public const int Abrir = 0, VerDentro = 1;
        /// <summary>Quanto se segura o E (s).</summary>
        public const float SegundosDoBau = 1.2f, SegundosDoCaixote = 0.8f;

        /// <summary>Quantas caixas estão na cena agora (o F1; a segunda partida: uma por baú).</summary>
        public static int NaCena { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar()
        {
            NaCena = 0;
            _deTeste.Clear();
            CaixasDoTeste.Clear();
        }

        void OnEnable() => NaCena++;
        void OnDisable() => NaCena = Mathf.Max(0, NaCena - 1);

        bool EhCaixote => forma != SaqueDoLugar.Bau;   // (12/12/2026, a Parte C, lote 3: o F10b; o caixote de armas é a forma 2)
        bool DeArmas => forma == SaqueDoLugar.CaixoteDeArmas;

        // ------------------------------------------------------------------ a chave e o lugar

        Vector3 _posDaChave = new Vector3(float.NaN, 0f, 0f);
        int _chave;
        LugarDaParteC _lugar;
        float _proximaBusca;

        /// <summary>A chave da caixa (pela posição no mapa; feita de novo se ela andar).</summary>
        public int Chave
        {
            get
            {
                var p = transform.position;
                if (p != _posDaChave)
                {
                    _posDaChave = p;
                    _chave = SaqueDoLugar.ChaveDaCaixa(OrigemDeLakewood.NoMapa(new Vector2(p.x, p.z)));
                    _proximaBusca = 0f;
                }
                return _chave;
            }
        }

        // o lugar dela (procurado de novo a cada segundo: o Teste liga e desliga)
        LugarDaParteC Lugar
        {
            get
            {
                _ = Chave;
                if (Time.unscaledTime >= _proximaBusca)
                {
                    _proximaBusca = Time.unscaledTime + 1f;
                    var p = transform.position;
                    _lugar = LugarDaCaixa(OrigemDeLakewood.NoMapa(new Vector2(p.x, p.z)), unidade);
                }
                return _lugar;
            }
        }

        /// <summary>
        /// O lugar ativo que tem a caixa (a caixa dele mais 5 m) e a mesma unidade, ou null. O mesmo na mira e no anfitrião.
        /// </summary>
        public static LugarDaParteC LugarDaCaixa(Vector2 noMapa, int unidade)
        {
            var chao = LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.ChaoNoMapa : null;
            if (chao == null) return null;
            var lugares = chao.Lugares;
            for (int i = 0; i < lugares.Count; i++)
            {
                var l = lugares[i];
                if (!l.Ativo || l.Unidade != unidade) continue;
                float r = l.Raio + 5f;
                if ((noMapa - l.Centro).sqrMagnitude > r * r) continue;
                if (l.Dentro(noMapa, 5f)) return l;
            }
            return null;
        }

        /// <summary>A fazenda saqueada: os baús já estão abertos e vazios (a malha do kit é a aberta).</summary>
        public static bool Saqueada(LugarDaParteC l) => l != null && l.Tipo == TipoDoLugarC.Fazenda && l.EstadoDaFazenda == EstadoDaFazenda.Saqueada;

        // ------------------------------------------------------------------ o estado

        enum Estado { Nada, Revirada, VerDentro, Fechada }

        Estado Agora(out ushort dentro)
        {
            dentro = 0;
            if (!RegrasDaParteB.Ligada) return Estado.Nada;
            var l = Lugar;
            if (l == null && !doTeste) return Estado.Nada;
            if (Saqueada(l)) return Estado.Revirada;
            int chave = Chave;
            var m = MochilasNoChao.Instancia;
            if (m != null && m.AcharDaCaixa(chave, out var r))
            {
                dentro = r.id;
                return Estado.VerDentro;
            }
            return SobreviventesDoMundo.CaixaRevirada(chave) ? Estado.Revirada : Estado.Fechada;
        }

        string TextoDeAbrir => DeArmas ? "Abrir o caixote de armas" : EhCaixote ? "Abrir o caixote" : "Abrir o baú";
        string TextoDeRevirada => EhCaixote ? "Caixote revirado" : "Baú revirado";
        const string TextoDeVer = "Ver o que sobrou";
        float SegundosDeAbrir => EhCaixote ? SegundosDoCaixote : SegundosDoBau;

        public override string Dica(ArmaJogador quem)
        {
            switch (Agora(out _))
            {
                case Estado.Fechada: return "[Segure E] " + TextoDeAbrir;
                case Estado.VerDentro: return "[E] " + TextoDeVer;
                case Estado.Revirada: return TextoDeRevirada;
                default: return null;
            }
        }

        public override void Usar(ArmaJogador quem)
        {
            if (Agora(out ushort dentro) == Estado.VerDentro && dentro != 0) TelaDoSaque.Abrir(dentro);
        }

        public override float Segurar(ArmaJogador quem) => Agora(out _) == Estado.Fechada ? SegundosDeAbrir : 0f;

        public override string Segurando(ArmaJogador quem) => DeArmas ? "Abrindo o caixote de armas" : EhCaixote ? "Abrindo o caixote" : "Abrindo o baú";

        public override void Segurado(ArmaJogador quem)
        {
            if (quem == null || quem.rede == null || Agora(out _) != Estado.Fechada) return;
            quem.rede.PedirAbrirCaixa(Chave, transform.position, unidade, forma);
        }

        // ------------------------------------------------------------------ a lista do E (o molde do LixoNaMira)

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            switch (Agora(out _))
            {
                case Estado.Fechada:
                    lista.Add(new OpcaoDoE { texto = TextoDeAbrir, segurar = SegundosDeAbrir, dono = this, id = Abrir });
                    break;
                case Estado.VerDentro:
                    lista.Add(new OpcaoDoE { texto = TextoDeVer, dono = this, id = VerDentro });
                    break;
                case Estado.Revirada:
                    lista.Add(new OpcaoDoE { texto = TextoDeRevirada, pronto = true, dono = this, id = -1 });
                    break;
            }
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == VerDentro) Usar(quem);
        }

        public override void SeguradoOpcao(ArmaJogador quem, int id)
        {
            if (id == Abrir) Segurado(quem);
        }

        public override string SegurandoOpcao(ArmaJogador quem, int id) => Segurando(quem);

        // ------------------------------------------------------------------ pôr

        /// <summary>
        /// Põe uma caixa que abre: um filho de 'pai' (a obra, ou a peça do lugar; null: no mundo) no 'lugar' e no 'giro' (y,
        /// graus) dele, com o gatilho do tamanho da caixa do kit (<see cref="KitDaFazenda.TamanhoDoBau"/>) + 0,1 m. A malha é de
        /// quem chama. Usado pelo gancho das obras (os <see cref="PontoDeCaixa"/> da obra pronta) e pelo MontadorDeLugar (as
        /// peças do lugar de teste, C2c).
        /// </summary>
        public static CaixaNaMira Por(Transform pai, Vector3 lugar, float giro, byte forma, int unidade, bool doTeste = false)
        {
            var go = new GameObject(forma == SaqueDoLugar.CaixoteDeArmas ? "Caixote de armas que abre" : forma == SaqueDoLugar.Caixote ? "Caixote que abre" : "Baú que abre");
            go.transform.SetParent(pai, false);
            go.transform.SetLocalPositionAndRotation(lugar, Quaternion.Euler(0f, giro, 0f));
            var tam = forma == SaqueDoLugar.CaixoteDeArmas ? SaqueDoLugar.TamanhoDoCaixoteDeArmas   // (F10b)
                : forma == SaqueDoLugar.Caixote ? KitDaFazenda.TamanhoDoCaixote : KitDaFazenda.TamanhoDoBau;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, tam.y * 0.5f, 0f);
            col.size = tam + Vector3.one * 0.1f;
            var c = go.AddComponent<CaixaNaMira>();
            c.forma = forma;
            c.unidade = unidade;
            c.doTeste = doTeste;
            return c;
        }

        /// <summary>Tira as caixas que abrem de dentro de 'raiz' (a obra montada de novo não fica com duas por baú).</summary>
        public static int TirarDe(Transform raiz)
        {
            if (raiz == null) return 0;
            int n = 0;
            foreach (var c in raiz.GetComponentsInChildren<CaixaNaMira>(true))
            {
                if (c == null) continue;
                c.enabled = false;
                Destroy(c.gameObject);
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ o baú de teste do F1 (a ação 17; só no anfitrião)

        /// <summary>No anfitrião: as chaves dos baús de teste (a chave e a unidade), que abrem sem um lugar em volta.</summary>
        static readonly Dictionary<int, int> CaixasDoTeste = new Dictionary<int, int>();
        static readonly List<(GameObject raiz, Mesh malha)> _deTeste = new List<(GameObject, Mesh)>();
        const int MaximoDeTeste = 8;

        /// <summary>Quantos baús de teste há agora.</summary>
        public static int QuantasDeTeste => _deTeste.Count;

        /// <summary>O baú de teste com a chave e a unidade existe (o anfitrião confere o pedido).</summary>
        public static bool DoTeste(int chave, int unidade) => CaixasDoTeste.TryGetValue(chave, out int u) && u == unidade;

        /// <summary>
        /// No anfitrião (a ação 17): um baú fechado do kit em 'pos' (o pé, no chão), virado para 'giro', com a caixa que abre na
        /// 'unidade', sem obra e sem lugar. Fica até o fim do Play, também depois de Sair e Continuar (o C2.09); passando de 8,
        /// sai o mais velho. Devolve a caixa.
        /// </summary>
        public static CaixaNaMira PorUmaDeTeste(Vector3 pos, float giro, int unidade)
        {
            while (_deTeste.Count >= MaximoDeTeste) TirarUmaDeTeste(0);
            var raiz = new GameObject($"Baú de teste ({unidade})");
            raiz.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, giro, 0f));
            var vis = new MalhaDeObra(256);
            var col = new List<(Vector3 meio, Vector3 tam, float giro)>();
            KitDaFazenda.Bau(vis, col, Matrix4x4.identity);
            var malha = vis.ParaMesh("Baú de teste");
            raiz.AddComponent<MeshFilter>().sharedMesh = malha;
            var lw = LakewoodNaCena.Instancia;
            var mr = raiz.AddComponent<MeshRenderer>();
            if (lw != null) mr.sharedMaterial = lw.materialDasCasas != null ? lw.materialDasCasas : lw.materialDaCidade;
            foreach (var (meio, tam, g) in col)
            {
                var b = new GameObject("Colisão");
                b.transform.SetParent(raiz.transform, false);
                b.transform.SetLocalPositionAndRotation(meio, Quaternion.Euler(0f, g, 0f));
                b.AddComponent<BoxCollider>().size = tam;
            }
            var c = Por(raiz.transform, Vector3.zero, 0f, SaqueDoLugar.Bau, unidade, true);
            CaixasDoTeste[c.Chave] = unidade;
            _deTeste.Add((raiz, malha));
            return c;
        }

        /// <summary>Tira todos os baús de teste.</summary>
        public static void TirarAsDeTeste()
        {
            for (int i = _deTeste.Count - 1; i >= 0; i--) TirarUmaDeTeste(i);
            CaixasDoTeste.Clear();
        }

        static void TirarUmaDeTeste(int i)
        {
            var (raiz, malha) = _deTeste[i];
            _deTeste.RemoveAt(i);
            if (raiz != null)
            {
                var c = raiz.GetComponentInChildren<CaixaNaMira>(true);
                if (c != null) CaixasDoTeste.Remove(c.Chave);
                Destroy(raiz);
            }
            if (malha != null) Destroy(malha);
        }
    }

    /// <summary>
    /// (11/12/2026, a Parte C, lote 1) O inscrito do C2b nos ganchos da Parte C: a obra que entra na cena ganha uma
    /// <see cref="CaixaNaMira"/> em cada <see cref="PontoDeCaixa"/> da obra pronta (o 12.1 do projeto: quem enche é o
    /// EspeciaisDeLakewood.ExtrasDaFazenda). Sem MonoBehaviour: a inscrição é feita a cada Play, logo depois de os ganchos
    /// zerarem (o SubsystemRegistration vem antes do BeforeSceneLoad). (11/12/2026, a revisão do C2) Os baús de teste da ação 17
    /// ficam de uma partida para a outra (até o fim do Play, no máximo 8): o C2.09 abre o baú, sai, salva e, no Continuar,
    /// confere o "Ver o que sobrou" no mesmo baú; tirados no começo da partida, eles sumiam antes da conferência.
    /// </summary>
    static class CaixasDosLugares
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Inscrever()
        {
            GanchosDaParteC.AoMontarAObra -= AoMontarAObra;
            GanchosDaParteC.AoMontarAObra += AoMontarAObra;
        }

        static void AoMontarAObra(int lote, GameObject go, ObraPronta p)
        {
            try
            {
                if (go == null || p == null) return;
                var pontos = p.PontosDeCaixa;
                if (pontos == null || pontos.Count == 0) return;
                CaixaNaMira.TirarDe(go.transform);
                foreach (var pt in pontos) CaixaNaMira.Por(go.transform, pt.Lugar, pt.Giro, pt.Forma, pt.Unidade);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Caixa] As caixas da obra do lote {lote} deram erro: {e}");
            }
        }
    }
}
