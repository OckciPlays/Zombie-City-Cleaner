using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O corte dos pinheiros, em cada máquina (18/11/2026, a pedido: com os pinheiros novos, o corte "ficou ruim"):
    /// <list type="bullet">
    /// <item>o golpe na madeira: as lascas, o som do machado e a árvore tremendo;</item>
    /// <item>a árvore caída: inteira, deitada até encostar no chão (a queda e o tombo para quem viu cair), com o tronco que
    /// tem colisão (os jogadores, os NPCs, os zumbis e os bichos não atravessam) e os cortes das toras;</item>
    /// <item>a altura de cada pinheiro (o tamanho decide os golpes, as toras e o dano da queda).</item>
    /// </list>
    /// A lista das caídas vem do <see cref="MundoDeLakewood"/> (MundoDeLakewood.Troncos.cs).
    /// </summary>
    public partial class LakewoodNaCena
    {
        readonly Dictionary<int, float> _alturaDoPrefab = new Dictionary<int, float>();
        readonly Dictionary<long, ArvoreDeitada> _deitadas = new Dictionary<long, ArvoreDeitada>();

        /// <summary>A altura do pinheiro em pé (m): a cápsula do prefab é 0,9 da árvore, e a planta tem a escala dela.</summary>
        public float AlturaDoPinheiro(PlantaDaFloresta pl)
        {
            int i = IndiceDoPinheiro(pl.Especie);
            if (!_alturaDoPrefab.TryGetValue(i, out float h))
            {
                h = 0f;
                var prefab = pinheiros != null && i >= 0 && i < pinheiros.Length ? pinheiros[i] : null;
                var cap = prefab != null ? prefab.GetComponent<CapsuleCollider>() : null;
                if (cap != null) h = cap.height / 0.9f;
                if (h < 2f) h = 14f;
                _alturaDoPrefab[i] = h;
            }
            return h * pl.Escala;
        }

        /// <summary>Um golpe numa madeira (o pinheiro em pé ou o tronco caído): as lascas e o som do machado.</summary>
        public void GolpeNaMadeira(Vector3 ponto, Vector3 normal, float volume)
        {
            Efeitos.Lascas(ponto, normal);
            Efeitos.Som(SomDaMadeira.Golpes, ponto, volume, true, 45f);
            // (18/11/2026) os cavacos que o machado arranca ficam no chão
            if (TemChao) CorteNaMadeira.Cavacos(ponto, normal, AlturaDoChao, Random.Range(1, 3));   // (06/12/2026: o chão do teste também)
        }

        /// <summary>
        /// O golpe do machado num pinheiro em pé (o lado em graus, como o atan2(x, z), e a altura do corte): as lascas, o som e
        /// o tremor da árvore.
        /// </summary>
        public void GolpeNoPinheiro(long chave, float graus, float altura)
        {
            if (!ArvoresDoMundo.Planta(chave, out var pl)) return;
            var cam = Camera.main;
            if (cam != null && (cam.transform.position - pl.Posicao).sqrMagnitude > 90f * 90f) return;
            var dir = Player.FioDoMachado.Direcao(graus);
            float raio = RaioDaCasca(pl, altura, graus * Mathf.Deg2Rad);
            if (raio <= 0.01f || raio > ArvoresDoMundo.RaioDoTronco(pl) * 1.5f) raio = ArvoresDoMundo.RaioDoTronco(pl) * 0.8f;   // (10/12/2026: a trava)
            var ponto = pl.Posicao + CentroDaCasca(pl, altura) + Vector3.up * altura + dir * raio;
            GolpeNaMadeira(ponto, dir, 1f);
            var go = PinheiroDaPlanta(pl);
            if (go == null) return;
            var balanco = go.GetComponent<BalancoDaArvore>();
            if (balanco == null) balanco = go.AddComponent<BalancoDaArvore>();
            balanco.Bater(-dir, Mathf.Lerp(1.2f, 0.5f, Mathf.InverseLerp(6f, 20f, AlturaDoPinheiro(pl))));
        }

        // o objeto do pinheiro em pé dessa planta (perto: no bloco dela), ou null
        GameObject PinheiroDaPlanta(PlantaDaFloresta pl)
        {
            var noMapa = OrigemDeLakewood.NoMapa(pl.Posicao);
            var chave = ArvoresDoMundo.BlocoDe(pl.Posicao.x, pl.Posicao.z);
            if (!_blocos.TryGetValue(chave, out var b) || b.Arvores == null) return null;
            foreach (var go in b.Arvores)
            {
                if (go == null) continue;
                var p = go.transform.localPosition;
                if ((p.x - noMapa.x) * (p.x - noMapa.x) + (p.z - noMapa.z) * (p.z - noMapa.z) < 0.01f) return go;
            }
            return null;
        }

        /// <summary>
        /// Tira do bloco os pinheiros que acabaram de ser cortados (o objeto volta para a reserva e fica o toco), sem refazer o
        /// bloco inteiro (com ~300 pinheiros, refazer travava um pouco a cada árvore). Falso se o bloco não tem os objetos.
        /// </summary>
        bool TirarOsCortados(Bloco b)
        {
            if (b.Arvores == null || b.Plantas == null) return false;
            for (int k = 0; k < b.Plantas.Count; k++)
            {
                if (!CortadaNoBloco(b, k)) continue;
                var pl = b.Plantas[k];
                for (int j = 0; j < b.Arvores.Count; j++)
                {
                    var go = b.Arvores[j];
                    if (go == null) continue;
                    var p = go.transform.localPosition;
                    if ((p.x - pl.Posicao.x) * (p.x - pl.Posicao.x) + (p.z - pl.Posicao.z) * (p.z - pl.Posicao.z) >= 0.01f) continue;
                    go.SetActive(false);
                    _guardados[IndiceDoGuardado(go)].Push(go);
                    b.Arvores.RemoveAt(j);
                    PorOToco(b, pl, FlorestaDoMundo.Chave(b.Chave.x, b.Chave.y, k));
                    break;
                }
            }
            return true;
        }

        // ------------------------------------------------------------------ as árvores caídas

        /// <summary>A lista das árvores caídas mudou: põe as novas (caindo, se acabaram de cair), acerta os cortes e tira as que acabaram.</summary>
        internal void AcertarTroncos(List<TroncoNoChao> lista)
        {
            var vistas = new HashSet<long>();
            float agora = Unity.Netcode.NetworkManager.Singleton != null ? Unity.Netcode.NetworkManager.Singleton.ServerTime.TimeAsFloat : Time.time;
            foreach (var t in lista)
            {
                vistas.Add(t.chave);
                if (!_deitadas.TryGetValue(t.chave, out var d) || d == null)
                {
                    d = NovaDeitada(t, agora - t.caiu);
                    if (d == null) continue;
                    _deitadas[t.chave] = d;
                }
                d.Atualizar(t);
            }
            var foram = new List<long>();
            foreach (var kv in _deitadas) if (!vistas.Contains(kv.Key)) foram.Add(kv.Key);
            foreach (var k in foram)
            {
                if (_deitadas[k] != null) _deitadas[k].Sair();
                _deitadas.Remove(k);
            }
        }

        ArvoreDeitada NovaDeitada(TroncoNoChao t, float desdeQueCaiu)
        {
            if (!ArvoresDoMundo.Planta(t.chave, out var pl)) return null;
            int i = IndiceDoPinheiro(pl.Especie);
            if (pinheiros == null || i < 0 || i >= pinheiros.Length || pinheiros[i] == null) return null;
            // (05/12/2026, Docs/30) o eixo da queda é a dobradiça do corte (no pé, nos saves de antes), e a árvore fica com o pé
            // no lugar de antes dentro dele
            var eixo = new GameObject("Árvore caída");
            // (no toco: o SoACopa lê o pé de quando ela estava em pé, para o tom; o Comecar põe onde ela está agora)
            eixo.transform.position = t.PivoNoToco;
            var arvore = Instantiate(pinheiros[i], eixo.transform, false);
            arvore.name = "Copa e tronco";
            arvore.transform.SetLocalPositionAndRotation(t.PeNaDobra, Quaternion.Euler(0f, pl.Giro, 0f));
            arvore.transform.localScale = Vector3.one * pl.Escala;
            foreach (var c in arvore.GetComponentsInChildren<Collider>()) Destroy(c);
            var d = eixo.AddComponent<ArvoreDeitada>();
            SoACopa(arvore, d);
            d.Comecar(t, desdeQueCaiu);
            return d;
        }

        static readonly int PivoDaArvore = Shader.PropertyToID("_PivoDaArvore");

        /// <summary>
        /// (05/12/2026, Docs/30: a árvore se parte no corte do machado) a árvore que cai fica só com a parte de cima: as malhas
        /// do LOD0 e do LOD1 vão para a <see cref="ArvoreDeitada"/>, que as corta no começo do tronco (o corte; depois, a cada
        /// tora que sai), com a tampa de madeira embaixo (World/CorteNoPinheiro.cs); o cartaz de longe (o último LOD, que fica
        /// sempre em pé) sai também da caída de antes; o tom e o vento ficam os do pé dela (o _PivoDaArvore do
        /// Shaders/ArvoreRealista.shader: o pivô do objeto anda com a queda). Chamado com a árvore ainda em pé (o eixo sem giro).
        /// </summary>
        static void SoACopa(GameObject arvore, ArvoreDeitada d)
        {
            var lod = arvore.GetComponent<LODGroup>();
            if (lod == null) return;
            var raiz = arvore.transform;
            float escala = Mathf.Max(0.05f, raiz.localScale.y);
            var lods = lod.GetLODs();
            var bloco = new MaterialPropertyBlock();
            for (int n = 0; n < lods.Length; n++)
                foreach (var r in lods[n].renderers)
                {
                    if (r == null) continue;
                    if (n >= 2 && lods.Length > 2)
                    {
                        r.enabled = false;
                        continue;
                    }
                    // o pé de quando ela estava em pé (o mesmo do toco: o tom não muda)
                    r.GetPropertyBlock(bloco);
                    var pivo = r.transform.position;
                    bloco.SetVector(PivoDaArvore, new Vector4(pivo.x, pivo.y, pivo.z, 1f));
                    r.SetPropertyBlock(bloco);
                    var mf = r.GetComponent<MeshFilter>();
                    var fonte = mf != null ? mf.sharedMesh : null;
                    if (fonte == null || !fonte.isReadable || fonte.subMeshCount != 1 || r.sharedMaterials.Length != 1) continue;
                    var pose = raiz.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    d.Fonte(r, mf, pose.inverse, escala);
                }
            if (lods.Length > 2)
            {
                System.Array.Resize(ref lods, 2);
                lod.SetLODs(lods);
                lod.RecalculateBounds();
            }
        }
    }

    /// <summary>
    /// A marca do tronco caído (no colisor dele): o machado acha a árvore deitada por aqui (Player/ArmaJogador.GolpeNaArvore).
    /// </summary>
    public class TroncoDeitado : MonoBehaviour
    {
        public long chave;
    }

    /// <summary>
    /// Uma árvore caída na cena (18/11/2026): gira em volta do pé até a inclinação do anfitrião (acelerando, como de verdade),
    /// bate no chão (o tombo, a poeira ao longo do tronco), fica deitada com o colisor do tronco (e o buraco no NavMesh) e
    /// os entalhes dos cortes das toras; quando o último pedaço sai, afunda e some.
    /// </summary>
    public class ArvoreDeitada : MonoBehaviour
    {
        TroncoNoChao _t;
        Quaternion _alvo, _alvoNoToco;
        float _comeco;
        bool _bateu, _saindo;
        // (06/12/2026) já bateu no chão com o pé no toco, e agora escorrega
        bool _tombou;
        float _saiuEm;
        // o lado do tronco que fica para cima (graus, como o atan2(x, z), no espaço do eixo dele)
        float _grausDeCima;
        CapsuleCollider _colisor;
        NavMeshObstacle _obstaculo;
        // o entalhe do corte em andamento (05/12/2026: um só, onde o golpe escolheu), com a fundura e o lugar desenhados
        GameObject _entalhe;
        float _fundura = -1f, _ondeDesenhou = -1f;

        // (05/12/2026, Docs/30) as malhas do pinheiro que viram a parte que cai: cortadas no começo do tronco (o corte do
        // machado; depois, a cada tora que sai, mais para a copa)
        class MalhaQueCai
        {
            public Renderer r;
            public MeshFilter mf;
            public Mesh fonte, feita;
            public Material material;
            public Matrix4x4 inversa;   // (do espaço da árvore para o da malha)
            public float escala;
        }
        readonly List<MalhaQueCai> _fontes = new List<MalhaQueCai>();
        float _cortadaEm = -1f;

        /// <summary>Uma malha do pinheiro (o LOD0 ou o LOD1) que esta árvore corta no começo do tronco.</summary>
        public void Fonte(Renderer r, MeshFilter mf, Matrix4x4 inversa, float escala)
        {
            _fontes.Add(new MalhaQueCai { r = r, mf = mf, fonte = mf.sharedMesh, material = r.sharedMaterial, inversa = inversa, escala = escala });
        }

        // as malhas ficam só com o que está acima de 's' m do pé (a tampa de madeira embaixo); em 0, a árvore inteira
        void Recortar(float s)
        {
            if (Mathf.Abs(s - _cortadaEm) < 0.005f) return;
            _cortadaEm = s;
            foreach (var f in _fontes)
            {
                if (f.r == null || f.mf == null) continue;
                Mesh nova = null;
                if (s >= 0.05f)
                {
                    float h = f.inversa.MultiplyPoint3x4(new Vector3(0f, s / f.escala, 0f)).y;
                    nova = CorteNoPinheiro.Cortar(f.fonte, h, true, f.fonte.name + " (a parte que cai)");
                    if (nova != null) CorteNoPinheiro.SemBalanco(nova, false);   // (deitada, ela não balança como em pé; as pontas tremem)
                }
                if (f.feita != null) Destroy(f.feita);
                f.feita = nova;
                f.mf.sharedMesh = nova != null ? nova : f.fonte;
                f.r.sharedMaterials = nova != null ? new[] { f.material, CorteNoPinheiro.Tampa } : new[] { f.material };
            }
        }

        public void Comecar(TroncoNoChao t, float desdeQueCaiu)
        {
            _t = t;
            _alvo = t.Giro;
            _alvoNoToco = t.GiroNoToco;
            _comeco = Time.time - Mathf.Max(0f, desdeQueCaiu);
            // quem chegou depois (ou estava longe) já vê deitada
            var cam = Camera.main;
            bool longe = cam != null && (cam.transform.position - t.pe).sqrMagnitude > 150f * 150f;
            float tudo = MundoDeLakewood.SegundosCaindo + (t.Escorrega ? MundoDeLakewood.SegundosEscorregando : 0f);
            if (desdeQueCaiu > tudo + 0.5f || longe)
            {
                transform.SetPositionAndRotation(t.Pivo, _alvo);
                _tombou = _bateu = true;
                Deitou();
            }
            else
            {
                transform.SetPositionAndRotation(t.PivoNoToco, Quaternion.identity);
                Efeitos.Som(SomDaMadeira.Estalos, t.pe + Vector3.up * 1f, 1f, true, 60f);
                Efeitos.Som(SomDaMadeira.Queda, t.pe + Vector3.up * 2f, 0.8f, true, 60f);   // (17/12/2026: o tronco rangendo ao cair)
            }
            // o lado do tronco que fica para cima (os entalhes das toras: o machado vem de cima)
            var cima = Quaternion.Inverse(_alvo) * Vector3.up;
            _grausDeCima = Mathf.Repeat(Mathf.Atan2(cima.x, cima.z) * Mathf.Rad2Deg, 360f);
            Recortar(_t.inicio);
        }

        /// <summary>O estado novo da lista (os cortes feitos, o começo do tronco e o corte de agora).</summary>
        public void Atualizar(TroncoNoChao t)
        {
            bool encurtou = Mathf.Abs(t.inicio - _t.inicio) > 0.001f;
            _t.cortes = t.cortes;
            _t.golpes = t.golpes;
            _t.inicio = t.inicio;
            _t.ondeCorta = t.ondeCorta;
            if (encurtou && !_saindo)
            {
                // uma tora saiu: o tronco fica mais curto (do começo), com o colisor e o buraco no NavMesh
                Recortar(_t.inicio);
                AcertarOColisor();
                Efeitos.GolpeNoChao(_t.Ponto(_t.inicio), 0.4f);
            }
            DesenharOsCortes();
        }

        /// <summary>O último pedaço saiu: o tronco afunda e some.</summary>
        public void Sair()
        {
            if (_saindo) return;
            _saindo = true;
            _saiuEm = Time.time;
            if (_colisor != null) _colisor.enabled = false;
            if (_obstaculo != null) _obstaculo.enabled = false;
            Efeitos.GolpeNoChao(_t.Ponto(Mathf.Max(_t.inicio, _t.altura * 0.3f)), 0.5f);
        }

        void Update()
        {
            if (_saindo)
            {
                float s = Time.time - _saiuEm;
                transform.position = _t.Pivo + Vector3.down * (s * s * 1.2f);
                if (s > 1.6f) Destroy(gameObject);
                return;
            }
            if (_bateu) return;
            float desde = Time.time - _comeco;
            if (!_tombou)
            {
                float k = Mathf.Clamp01(desde / MundoDeLakewood.SegundosCaindo);
                // devagar no começo e cada vez mais depressa; um quique pequeno depois do tombo
                transform.rotation = Quaternion.SlerpUnclamped(Quaternion.identity, _alvoNoToco, k * k);
                if (k < 1f) return;
                _tombou = true;
                transform.rotation = _alvoNoToco;
                Efeitos.Som(SomDaMadeira.Tombo, _t.Ponto(_t.altura * 0.5f), 1f, true, 90f);
                Efeitos.Som(SomDaMadeira.Estalos, _t.Ponto(_t.altura * 0.7f), 0.8f, true, 70f);   // os galhos quebrando (gravados)
                for (int i = 1; i <= 4; i++) Efeitos.GolpeNoChao(_t.Ponto(_t.altura * 0.22f * i), Mathf.Lerp(0.6f, 1.1f, i / 4f));
                if (_t.Escorrega) return;
                _bateu = true;
                Deitou();
                return;
            }
            // (06/12/2026, Docs/30: "Escorrega para o chão") o pé escorrega do toco e desce até o chão, e o tronco deita
            float e = Mathf.Clamp01((desde - MundoDeLakewood.SegundosCaindo) / MundoDeLakewood.SegundosEscorregando);
            float suave = e * e * (3f - 2f * e);
            transform.SetPositionAndRotation(Vector3.Lerp(_t.PivoNoToco, _t.Pivo, suave), Quaternion.Slerp(_alvoNoToco, _alvo, suave));
            if (e < 1f) return;
            _bateu = true;
            transform.SetPositionAndRotation(_t.Pivo, _alvo);
            var pe = _t.Ponto(_t.inicio);
            Efeitos.Som(SomDaMadeira.Tombo, pe, 0.55f, true, 50f);
            Efeitos.GolpeNoChao(pe, 0.7f);
            Deitou();
        }

        // deitada: o colisor do tronco (sem a copa, que fica para atravessar) e o buraco no NavMesh dos zumbis e dos NPCs
        void Deitou()
        {
            var go = new GameObject("Tronco");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = _t.PeNaDobra;   // (05/12/2026: o pé de antes, no espaço da dobradiça; o tronco começa no corte)
            go.layer = 0;
            _colisor = go.AddComponent<CapsuleCollider>();
            _colisor.direction = 1;
            _colisor.radius = Mathf.Max(0.12f, _t.raio * 0.8f);
            go.AddComponent<TroncoDeitado>().chave = _t.chave;
            _obstaculo = go.AddComponent<NavMeshObstacle>();
            _obstaculo.shape = NavMeshObstacleShape.Box;
            _obstaculo.carving = true;
            _obstaculo.carveOnlyStationary = true;
            AcertarOColisor();
            DesenharOsCortes();
        }

        // o colisor e o buraco no NavMesh vão do começo do tronco (o corte; depois, onde a última tora saiu) até a copa
        void AcertarOColisor()
        {
            if (_colisor == null) return;
            float comprido = Mathf.Max(0.5f, _t.altura * 0.85f - _t.inicio);
            _colisor.height = comprido;
            _colisor.center = new Vector3(0f, _t.inicio + comprido * 0.5f, 0f);
            if (_obstaculo == null) return;
            float tronco = Mathf.Max(0.5f, _t.Comprimento - _t.inicio);
            _obstaculo.center = new Vector3(0f, _t.inicio + tronco * 0.5f, 0f);
            _obstaculo.size = new Vector3(_t.raio * 2.2f, tronco, _t.raio * 2.2f);
        }

        // (05/12/2026, Docs/30: a tora se separa onde você bate) o entalhe do corte em andamento, onde o primeiro golpe
        // escolheu, no lado de cima, pela fundura dos golpes; sem corte, nenhum (as toras que saíram deixam o tronco mais curto)
        void DesenharOsCortes()
        {
            if (!_bateu || _saindo) return;
            float fundura = _t.ondeCorta > 0f ? _t.golpes / (float)Mathf.Max(1, _t.GolpesPorCorte) : 0f;
            if (fundura <= 0f)
            {
                Apagar(_entalhe);
                _entalhe = null;
                _fundura = _ondeDesenhou = -1f;
                return;
            }
            if (Mathf.Approximately(_fundura, fundura) && Mathf.Approximately(_ondeDesenhou, _t.ondeCorta)) return;
            _fundura = fundura;
            _ondeDesenhou = _t.ondeCorta;
            if (_entalhe == null)
            {
                _entalhe = new GameObject("Entalhe da tora");
                _entalhe.transform.SetParent(transform, false);
                _entalhe.transform.localPosition = _t.PeNaDobra;   // (a malha do corte é no espaço do pé: 05/12/2026)
                _entalhe.AddComponent<MeshFilter>();
                var r = _entalhe.AddComponent<MeshRenderer>();
                // (o corte em cunha, 18/11/2026; 10/12/2026: o número 4, 5 ou 6 pela chave, para dois troncos cortados ao
                // mesmo tempo não mostrarem a madeira um do outro na boca)
                r.sharedMaterials = CorteNaMadeira.Materiais(4 + (int)((ulong)_t.chave % 3UL));
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            float s = _t.ondeCorta;
            var filtro = _entalhe.GetComponent<MeshFilter>();
            var velha = filtro.sharedMesh;
            // (a casca de verdade, LakewoodNaCena.Casca.cs: no eixo do tronco caído, com o giro da planta)
            // (10/12/2026, as placas soltas) a tabela agora mede só o tronco e vai até o alto dele: na altura s, sem a reta
            // de antes (que chutava o raio acima de 3 m e ignorava o tronco torto); e um raio muito maior que o do tronco
            // (uma medida ruim) fica o da lista
            var cena = LakewoodNaCena.DasArvores;
            bool temPlanta = ArvoresDoMundo.Planta(_t.chave, out var planta);
            float esperado = _t.RaioEm(s);
            float raio = cena != null && temPlanta ? cena.RaioDaCasca(planta, s, _grausDeCima * Mathf.Deg2Rad) : -1f;
            if (raio <= 0.01f || raio > esperado * 1.8f) raio = esperado * 0.85f;
            System.Func<float, float> naCasca = null;
            if (cena != null && temPlanta) naCasca = ang => cena.RaioDaCasca(planta, s, ang);
            // (o corte no centro do tronco nessa altura: o tronco entorta, e perto da ponta fica a um raio do eixo reto)
            _entalhe.transform.localPosition = _t.PeNaDobra + (cena != null && temPlanta ? cena.CentroDaCasca(planta, s) : Vector3.zero);
            int semente = (int)(_t.chave ^ (_t.chave >> 32)) + _t.cortes * 7919;
            System.Func<float, float, float> naAltura = null;
            if (cena != null && temPlanta) naAltura = (ang, y) => cena.RaioDaCascaDoCorte(planta, y, ang, s);
            filtro.sharedMesh = CorteNaMadeira.Malha(_grausDeCima, Mathf.Clamp01(fundura), s, raio, semente, naCasca, naAltura);
            if (velha != null) Destroy(velha);
        }

        static void Apagar(GameObject go)
        {
            if (go == null) return;
            var f = go.GetComponent<MeshFilter>();
            if (f != null && f.sharedMesh != null) Destroy(f.sharedMesh);
            Destroy(go);
        }

        void OnDestroy()
        {
            Apagar(_entalhe);
            foreach (var f in _fontes) if (f.feita != null) Destroy(f.feita);
        }
    }

    /// <summary>O pinheiro em pé tremendo com o golpe do machado (18/11/2026): balança em volta do pé e volta.</summary>
    public class BalancoDaArvore : MonoBehaviour
    {
        const float Duracao = 0.8f;
        Quaternion _base;
        Vector3 _eixo;
        float _resta, _forca;

        /// <summary>Um golpe empurrando a árvore para 'para' (no mundo), com a força em graus.</summary>
        public void Bater(Vector3 para, float graus)
        {
            if (_resta <= 0f) _base = transform.localRotation;
            para.y = 0f;
            var eixo = Vector3.Cross(Vector3.up, para.sqrMagnitude > 0.001f ? para.normalized : Vector3.forward);
            _eixo = transform.parent != null ? transform.parent.InverseTransformDirection(eixo) : eixo;
            _forca = graus;
            _resta = Duracao;
            enabled = true;
        }

        void Update()
        {
            if (_resta <= 0f)
            {
                enabled = false;
                return;
            }
            _resta -= Time.deltaTime;
            if (_resta <= 0f)
            {
                transform.localRotation = _base;
                enabled = false;
                return;
            }
            float t = Duracao - _resta;
            float a = Mathf.Sin(t * 26f) * _forca * (_resta / Duracao);
            transform.localRotation = Quaternion.AngleAxis(a, _eixo) * _base;
        }

        void OnDisable()
        {
            if (_resta > 0f) transform.localRotation = _base;
            _resta = 0f;
        }
    }
}
