using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Fauna
{
    /// <summary>
    /// A colheita na tela (06/12/2026, Docs/31-A-Vegetacao-Nova.md, a etapa 6), em todas as máquinas: desenha os pontos de
    /// <see cref="ColheitaDoMundo.Todos"/> com as malhas do <see cref="catalogo"/> e põe os gatilhos do E perto do jogador
    /// local. Criada por quem registra os pontos (a mata do teste do E), e não pela fauna (que na cena de teste só existe no
    /// anfitrião).
    /// <list type="bullet">
    /// <item><b>o desenho:</b> em lotes por malha, submalha e material (Graphics.RenderMeshInstanced, de 1023 em 1023, sem um
    /// objeto por pé): os arbustos de mirtilo sempre (até <see cref="alcanceDosArbustos"/> m; com sombra só até
    /// <see cref="alcanceDaSombra"/> m), os frutos só dos não colhidos, os cachos e os cogumelos só dos não colhidos (até
    /// <see cref="alcanceDosCogumelos"/> m, ou 10 m no carro: <see cref="soPerto"/>; o material pelo
    /// <see cref="VegetacaoDaMata.MaterialDoCogumelo"/>, guardado por malha). As listas se
    /// refazem só quando a colheita muda (os eventos) ou a cada <see cref="intervalo"/> s (o jogador andou); as matrizes de
    /// cada ponto, só quando a lista de pontos muda;</item>
    /// <item><b>os gatilhos:</b> o E acha as coisas pela esfera de 4 m em volta do corpo e pelo raio da mira, com os gatilhos
    /// (Physics.OverlapSphere e Raycast com QueryTriggerInteraction.Collide, e o <see cref="Interagivel"/> no próprio colisor:
    /// ArmaJogador.ListaDoE.cs). Então cada ponto não colhido a até <see cref="alcanceDosGatilhos"/> m do jogador local ganha
    /// um objeto pequeno (reaproveitado: no máximo <see cref="maxGatilhos"/>), na camada 0, com uma SphereCollider de gatilho e
    /// o <see cref="ColheitaNaMira"/>: no arbusto, raio 0,45 m a 0,3 m do pé; no cogumelo do chão, 0,3 m a 0,15 m; no cacho do
    /// tronco, 0,2 m, com o meio fora do tronco (na normal da superfície), para se alcançar dos dois lados e de cima sem o
    /// tronco tapar o raio da mira. O gatilho que está na lista do E agora (na mira, ou sendo segurado) nunca muda de ponto.</item>
    /// </list>
    /// </summary>
    public sealed class ColheitaNaTela : MonoBehaviour
    {
        [Tooltip("As malhas e os materiais (os mirtilos, os cogumelos, os cachos).")]
        public VegetacaoDaMata catalogo;
        /// <summary>Os alcances da Alta e da Ultra (m): os padrões dos campos; quem segue a qualidade gráfica parte deles.</summary>
        public const float ArbustosNaAlta = 60f, CogumelosNaAlta = 25f, SombraNaAlta = 25f;
        /// <summary>O alcance dos cogumelos e dos cachos com o <see cref="soPerto"/> (m).</summary>
        public const float CogumelosSoPerto = 10f;

        [Tooltip("Até onde os arbustos de mirtilo aparecem (m, da câmera).")] public float alcanceDosArbustos = ArbustosNaAlta;
        [Tooltip("Até onde os cogumelos e os cachos aparecem (m, da câmera).")] public float alcanceDosCogumelos = CogumelosNaAlta;
        [Tooltip("Até onde os arbustos fazem sombra (m, da câmera; 0: sem sombra).")] public float alcanceDaSombra = SombraNaAlta;
        /// <summary>
        /// No carro (06/12/2026, a revisão da Docs/31-A-Vegetacao-Nova.md: "no carro, folhas e cogumelos só até 10 m"): os
        /// cogumelos e os cachos só até <see cref="CogumelosSoPerto"/> m, como as folhas das <see cref="CamadasDoChao"/>.
        /// Quem liga é o dono da cena, junto com o CamadasDoChao.soPerto; a lista se refaz no quadro em que muda.
        /// </summary>
        [Tooltip("No carro: os cogumelos e os cachos só até 10 m.")] public bool soPerto;
        [Tooltip("Os pontos a até isto (m) do jogador local ganham o gatilho do E.")] public float alcanceDosGatilhos = 8f;
        [Tooltip("Quantos gatilhos no máximo (os mais perto).")] public int maxGatilhos = 48;
        [Tooltip("A cada quantos segundos as listas se refazem (além das mudanças da colheita).")] public float intervalo = 0.5f;

        /// <summary>As instâncias desenhadas (a última montagem), para o F1.</summary>
        public int Desenhados { get; private set; }
        /// <summary>Os gatilhos do E de pé agora.</summary>
        public int Gatilhos => _ativos.Count;

        // um lote: uma malha (uma submalha) com um material e a sombra, e as matrizes dos pontos
        sealed class Lote
        {
            public Mesh malha;
            public int sub;
            public Material material;
            public bool sombra;
            public readonly List<Matrix4x4> lista = new List<Matrix4x4>();
        }

        readonly List<Lote> _lotes = new List<Lote>();
        readonly Dictionary<(Mesh, int, Material, bool), Lote> _porChave = new Dictionary<(Mesh, int, Material, bool), Lote>();
        Matrix4x4[] _matrizes = System.Array.Empty<Matrix4x4>();
        int _versaoDasMatrizes = -1;
        bool _sujo = true, _avisouSemMaterial, _soPertoMontado;
        // o material de cada malha de cogumelo e de cacho (o MaterialDoCogumelo lê o nome da malha, que aloca uma string:
        // uma vez por malha, não a cada montagem; refeito se o catálogo muda)
        readonly Dictionary<Mesh, Material> _materialDaMalha = new Dictionary<Mesh, Material>();
        VegetacaoDaMata _catalogoDosMateriais;
        float _proxima;
        Vector3 _centro;

        // os gatilhos: os de pé (pela chave) e os guardados
        readonly Dictionary<uint, ColheitaNaMira> _ativos = new Dictionary<uint, ColheitaNaMira>();
        readonly Stack<ColheitaNaMira> _livres = new Stack<ColheitaNaMira>();
        readonly List<uint> _paraSoltar = new List<uint>();
        readonly List<int> _perto = new List<int>();
        readonly HashSet<uint> _queridos = new HashSet<uint>();
        int _versaoDosGatilhos = -1;
        JogadorRede _jogador;
        ArmaJogador _arma;
        PorDistancia _porDistancia;

        // (a ordem pela distância sem o delegate a cada vez)
        sealed class PorDistancia : IComparer<int>
        {
            public Vector3 de;
            public int Compare(int a, int b)
            {
                var todos = ColheitaDoMundo.Todos;
                return (todos[a].posicao - de).sqrMagnitude.CompareTo((todos[b].posicao - de).sqrMagnitude);
            }
        }

        void OnEnable()
        {
            ColheitaDoMundo.Mudou += Sujar;
            FaunaDoMundo.ColheitaMudou += Sujar;
            _sujo = true;
        }

        void OnDisable()
        {
            ColheitaDoMundo.Mudou -= Sujar;
            FaunaDoMundo.ColheitaMudou -= Sujar;
            // os gatilhos guardados (sem a tela, nada de E na colheita)
            foreach (var kv in _ativos) Guardar(kv.Value);
            _ativos.Clear();
            foreach (var l in _lotes) l.lista.Clear();
            Desenhados = 0;
        }

        void Sujar() => _sujo = true;

        void Update()
        {
            float agora = Time.time;
            if (_sujo || agora >= _proxima || soPerto != _soPertoMontado)
            {
                _sujo = false;
                _proxima = agora + intervalo;
                _centro = Centro();
                Montar(_centro);
                AtualizarGatilhos();
            }
            Desenhar();
        }

        // de onde se mede o desenho: a câmera (a cada montagem, não a cada quadro)
        Vector3 Centro()
        {
            var cam = Camera.main;
            if (cam != null) return cam.transform.position;
            var eu = JogadorRede.Local;
            return eu != null ? eu.transform.position : transform.position;
        }

        // ------------------------------------------------------------------ as malhas do catálogo

        static T Em<T>(T[] a, int i) where T : class => a != null && i >= 0 && i < a.Length ? a[i] : null;

        /// <summary>
        /// A malha de um ponto (a variação: o índice no catálogo; veja <see cref="PontoDeColheita"/>). No mirtilo, o arbusto
        /// (os frutos: <see cref="FrutosDe"/>). No cacho do tronco, os de cima e depois os de lado, numa lista só. Null se não há.
        /// </summary>
        public static Mesh MalhaDe(VegetacaoDaMata cat, TipoDeColheita tipo, int variacao)
        {
            if (cat == null) return null;
            switch (tipo)
            {
                case TipoDeColheita.Mirtilo: return Em(cat.mirtilos, variacao)?.arbusto;
                case TipoDeColheita.CogumeloDoChao: return Em(cat.cogumelosDoChao, variacao);
                case TipoDeColheita.Amanita: return Em(cat.amanitas, variacao);
                default:
                {
                    int topo = cat.cachosDoTopo != null ? cat.cachosDoTopo.Length : 0;
                    return variacao < topo ? Em(cat.cachosDoTopo, variacao) : Em(cat.cachosDoLado, variacao - topo);
                }
            }
        }

        /// <summary>Os frutos do pé de mirtilo da variação (null se não há).</summary>
        public static Mesh FrutosDe(VegetacaoDaMata cat, int variacao) => cat != null ? Em(cat.mirtilos, variacao)?.frutos : null;

        /// <summary>O cacho da variação é um do alto do tronco (a normal em +Y do giro); falso: um do lado (a normal em +Z).</summary>
        public static bool CachoDoTopo(VegetacaoDaMata cat, int variacao) =>
            cat == null || cat.cachosDoTopo == null || variacao < cat.cachosDoTopo.Length;

        // ------------------------------------------------------------------ o desenho

        // o material de um cogumelo ou de um cacho, guardado por malha
        Material MaterialDe(Mesh malha)
        {
            if (!ReferenceEquals(_catalogoDosMateriais, catalogo))
            {
                _catalogoDosMateriais = catalogo;
                _materialDaMalha.Clear();
            }
            if (!_materialDaMalha.TryGetValue(malha, out var material))
            {
                material = catalogo.MaterialDoCogumelo(malha);
                _materialDaMalha.Add(malha, material);
            }
            return material;
        }

        void Montar(Vector3 c)
        {
            foreach (var l in _lotes) l.lista.Clear();
            Desenhados = 0;
            _soPertoMontado = soPerto;
            if (catalogo == null) return;
            var todos = ColheitaDoMundo.Todos;
            if (_versaoDasMatrizes != ColheitaDoMundo.Versao || _matrizes.Length != todos.Count)
            {
                _versaoDasMatrizes = ColheitaDoMundo.Versao;
                if (_matrizes.Length != todos.Count) _matrizes = new Matrix4x4[todos.Count];
                for (int i = 0; i < todos.Count; i++)
                {
                    var p = todos[i];
                    _matrizes[i] = Matrix4x4.TRS(p.posicao, p.giro, Vector3.one * p.escala);
                }
            }
            float cogumelos = soPerto ? Mathf.Min(alcanceDosCogumelos, CogumelosSoPerto) : alcanceDosCogumelos;
            float a2 = alcanceDosArbustos * alcanceDosArbustos, c2 = cogumelos * cogumelos;
            float s2 = alcanceDaSombra * alcanceDaSombra;
            var materialDoMirtilo = catalogo.materialDoMirtilo;
            for (int i = 0; i < todos.Count; i++)
            {
                var p = todos[i];
                float d2 = (p.posicao - c).sqrMagnitude;
                if (p.tipo == TipoDeColheita.Mirtilo)
                {
                    if (d2 > a2) continue;
                    var pe = Em(catalogo.mirtilos, p.variacao);
                    if (pe == null) continue;
                    Juntar(pe.arbusto, materialDoMirtilo, d2 <= s2, _matrizes[i]);
                    if (!FaunaDoMundo.Colhido(p.chave)) Juntar(pe.frutos, materialDoMirtilo, false, _matrizes[i]);
                    continue;
                }
                if (d2 > c2 || FaunaDoMundo.Colhido(p.chave)) continue;
                var malha = MalhaDe(catalogo, p.tipo, p.variacao);
                if (malha != null) Juntar(malha, MaterialDe(malha), false, _matrizes[i]);
            }
        }

        void Juntar(Mesh malha, Material material, bool sombra, in Matrix4x4 m)
        {
            if (malha == null) return;
            if (material == null)
            {
                if (!_avisouSemMaterial)
                {
                    _avisouSemMaterial = true;
                    Debug.LogWarning($"[Colheita] Sem o material de \"{malha.name}\" no catálogo da vegetação: não é desenhado.");
                }
                return;
            }
            int subs = Mathf.Max(1, malha.subMeshCount);
            for (int s = 0; s < subs; s++)
            {
                var chave = (malha, s, material, sombra);
                if (!_porChave.TryGetValue(chave, out var lote))
                {
                    // (o RenderMeshInstanced pede o instancing ligado no material)
                    if (!material.enableInstancing) material.enableInstancing = true;
                    lote = new Lote { malha = malha, sub = s, material = material, sombra = sombra };
                    _porChave.Add(chave, lote);
                    _lotes.Add(lote);
                }
                lote.lista.Add(m);
                Desenhados++;
            }
        }

        void Desenhar()
        {
            if (Desenhados == 0) return;
            var caixa = new Bounds(_centro, Vector3.one * (Mathf.Max(alcanceDosArbustos, alcanceDosCogumelos) * 2f + 20f));
            for (int k = 0; k < _lotes.Count; k++)
            {
                var l = _lotes[k];
                int n = l.lista.Count;
                if (n == 0 || l.malha == null || l.material == null) continue;
                var rp = new RenderParams(l.material)
                {
                    layer = 0,
                    receiveShadows = true,
                    shadowCastingMode = l.sombra ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    worldBounds = caixa,
                    lightProbeUsage = LightProbeUsage.Off,
                    reflectionProbeUsage = ReflectionProbeUsage.Off,
                };
                for (int ini = 0; ini < n; ini += 1023)
                    Graphics.RenderMeshInstanced(rp, l.malha, l.sub, l.lista, Mathf.Min(1023, n - ini), ini);
            }
        }

        // ------------------------------------------------------------------ os gatilhos do E

        void AtualizarGatilhos()
        {
            var local = JogadorRede.Local;
            if (local != _jogador)
            {
                _jogador = local;
                _arma = local != null ? local.GetComponent<ArmaJogador>() : null;
            }
            var todos = ColheitaDoMundo.Todos;
            bool refazer = _versaoDosGatilhos != ColheitaDoMundo.Versao;
            _versaoDosGatilhos = ColheitaDoMundo.Versao;
            _queridos.Clear();
            _perto.Clear();
            if (_jogador != null)
            {
                Vector3 eu = _jogador.transform.position;
                float r2 = alcanceDosGatilhos * alcanceDosGatilhos;
                for (int i = 0; i < todos.Count; i++)
                {
                    var p = todos[i];
                    if ((p.posicao - eu).sqrMagnitude > r2 || FaunaDoMundo.Colhido(p.chave)) continue;
                    if (!_queridos.Add(p.chave)) continue;   // (a chave repetida: um gatilho só)
                    _perto.Add(i);
                }
                // mais pontos que gatilhos: os mais perto primeiro
                if (_perto.Count > maxGatilhos)
                {
                    _porDistancia ??= new PorDistancia();
                    _porDistancia.de = eu;
                    _perto.Sort(_porDistancia);
                }
            }
            // solta os que saíram do alcance (ou foram colhidos, ou a lista mudou), menos o da lista do E agora
            _paraSoltar.Clear();
            foreach (var kv in _ativos)
                if ((refazer || !_queridos.Contains(kv.Key)) && !NaListaDoE(kv.Value)) _paraSoltar.Add(kv.Key);
            foreach (uint k in _paraSoltar)
            {
                Guardar(_ativos[k]);
                _ativos.Remove(k);
            }
            // e põe nos de perto
            for (int j = 0; j < _perto.Count; j++)
            {
                var p = todos[_perto[j]];
                if (_ativos.TryGetValue(p.chave, out var g))
                {
                    if (refazer) Prender(g, p);
                    continue;
                }
                if (_ativos.Count >= maxGatilhos) break;
                g = Pegar();
                Prender(g, p);
                _ativos.Add(p.chave, g);
            }
        }

        // o gatilho está na lista do E do jogador local (na mira ou sendo segurado): não muda de ponto
        bool NaListaDoE(ColheitaNaMira g)
        {
            if (_arma == null) return false;
            var opcoes = _arma.OpcoesDoE;
            for (int i = 0; i < opcoes.Count; i++)
                if (opcoes[i].dono == g) return true;
            return false;
        }

        ColheitaNaMira Pegar()
        {
            ColheitaNaMira g;
            if (_livres.Count > 0) g = _livres.Pop();
            else
            {
                var go = new GameObject("Colheita (gatilho)") { layer = 0 };
                go.transform.SetParent(transform, false);
                var esfera = go.AddComponent<SphereCollider>();
                esfera.isTrigger = true;
                g = go.AddComponent<ColheitaNaMira>();
                g.esfera = esfera;
            }
            g.gameObject.SetActive(true);
            return g;
        }

        void Guardar(ColheitaNaMira g)
        {
            if (g == null) return;
            g.ligada = false;
            g.gameObject.SetActive(false);
            _livres.Push(g);
        }

        void Prender(ColheitaNaMira g, in PontoDeColheita p)
        {
            float e = Mathf.Clamp(p.escala, 0.5f, 2f), raio;
            Vector3 meio;
            switch (p.tipo)
            {
                case TipoDeColheita.Mirtilo:
                    raio = 0.45f * e;
                    meio = p.posicao + Vector3.up * (0.3f * e);
                    break;
                case TipoDeColheita.CachoDoTronco:
                {
                    // fora do tronco, na normal da superfície onde o cacho está (o pé dele): a 0,12 m dela
                    Vector3 normal = CachoDoTopo(catalogo, p.variacao) ? p.giro * Vector3.up : p.giro * Vector3.forward;
                    raio = 0.2f;
                    meio = p.posicao + normal.normalized * 0.12f;
                    break;
                }
                default:
                    raio = 0.3f;
                    meio = p.posicao + Vector3.up * 0.15f;
                    break;
            }
            g.transform.SetPositionAndRotation(meio, Quaternion.identity);
            if (g.esfera != null)
            {
                g.esfera.center = Vector3.zero;
                g.esfera.radius = raio;
            }
            g.chave = p.chave;
            g.tipo = p.tipo;
            g.ancora = meio;
            g.ligada = true;
        }
    }
}
