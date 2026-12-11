using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Os pinheiros cortados do Lakewood (12/11/2026, o Plano_Lakewood, "O jogo do mundo sorteado no Lakewood", a parte 3), em
    /// cada máquina: o golpe do machado acha o pinheiro pelo colisor (<see cref="TroncoEm"/>), os entalhes ficam no tronco
    /// (<see cref="MarcarEntalhe"/>, a malha do mundo sorteado), a cortada cai (<see cref="Tombar"/>: o prefab dele, sem a
    /// colisão, com o <see cref="ArvoreCaindo"/>) e vira toco nos blocos (sem o objeto e sem o cartaz de longe). A lista das
    /// cortadas é a do jogo (<see cref="FlorestaDoMundo.Cortada"/>), que vem do <see cref="MundoDeLakewood"/>.
    /// </summary>
    public partial class LakewoodNaCena
    {
        // os tocos de cada bloco montado com os objetos, e quantas cortadas o bloco tinha quando foi montado
        readonly Dictionary<Vector2Int, List<GameObject>> _tocos = new Dictionary<Vector2Int, List<GameObject>>();
        readonly Dictionary<Vector2Int, int> _cortesDoBloco = new Dictionary<Vector2Int, int>();
        static Mesh _malhaDoToco;
        static Material _materialDoToco;

        /// <summary>A lista das cortadas mudou (FlorestaDoMundo.DefinirCortadas): os blocos com os objetos que mudaram são refeitos.</summary>
        internal void AplicarCortadas()
        {
            foreach (var b in _blocos.Values)
            {
                if (b.Arvores == null || b.Plantas == null) continue;
                int n = CortadasNoBloco(b);
                _cortesDoBloco.TryGetValue(b.Chave, out int antes);
                if (n == antes) continue;
                // (18/11/2026) uma árvore a mais cortada: só ela sai do bloco (LakewoodNaCena.Troncos.cs); o save, refaz tudo
                if (n > antes && n - antes <= 4 && TirarOsCortados(b))
                {
                    _cortesDoBloco[b.Chave] = n;
                    continue;
                }
                GuardarOsPinheiros(b);
                PorOsPinheiros(b);
            }
            _ondeJuntou = Vector3.one * 1e9f;   // (os cartazes de longe também)
        }

        static int CortadasNoBloco(Bloco b)
        {
            if (!FlorestaDoMundo.TemCortadas || b.Plantas == null) return 0;
            int n = 0;
            for (int k = 0; k < b.Plantas.Count; k++)
                if (FlorestaDoMundo.Cortada(FlorestaDoMundo.Chave(b.Chave.x, b.Chave.y, k))) n++;
            return n;
        }

        static bool CortadaNoBloco(Bloco b, int k) =>
            FlorestaDoMundo.TemCortadas && FlorestaDoMundo.Cortada(FlorestaDoMundo.Chave(b.Chave.x, b.Chave.y, k));

        // (05/12/2026) cada toco posto, pela chave da árvore, com a altura com que foi feito: a altura vem pela rede numa lista
        // à parte (MundoDeLakewood.Arvores.cs), que pode chegar depois da cortada; aí o AcertarTocos refaz
        readonly Dictionary<long, TocoPosto> _tocoDaChave = new Dictionary<long, TocoPosto>();

        class TocoPosto
        {
            public GameObject go;
            public float altura;
            public PlantaDaFloresta pl;
        }

        // a malha do pinheiro em pé de cada espécie (a do LOD0), o material e a pose dela dentro do prefab
        class FonteDoPinheiro
        {
            public Mesh malha;
            public Material material;
            public Matrix4x4 pose;
        }
        readonly Dictionary<int, FonteDoPinheiro> _fontes = new Dictionary<int, FonteDoPinheiro>();

        FonteDoPinheiro FonteDe(int especie)
        {
            if (_fontes.TryGetValue(especie, out var f)) return f;
            _fontes[especie] = null;
            var prefab = pinheiros != null && especie >= 0 && especie < pinheiros.Length ? pinheiros[especie] : null;
            if (prefab == null) return null;
            var lod = prefab.GetComponent<LODGroup>();
            Renderer r0 = null;
            if (lod != null && lod.lodCount > 0)
                foreach (var r in lod.GetLODs()[0].renderers) if (r != null) { r0 = r; break; }
            if (r0 == null) r0 = prefab.GetComponentInChildren<MeshRenderer>();
            var mf = r0 != null ? r0.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || r0.sharedMaterial == null) return null;
            var pose = prefab.transform.worldToLocalMatrix * r0.transform.localToWorldMatrix;
            // (o corte é no y da malha: ela precisa estar em pé dentro do prefab)
            if (Vector3.Dot(pose.MultiplyVector(Vector3.up).normalized, Vector3.up) < 0.99f) return null;
            f = new FonteDoPinheiro { malha = mf.sharedMesh, material = r0.sharedMaterial, pose = pose };
            _fontes[especie] = f;
            return f;
        }

        // o toco no lugar do pinheiro cortado (05/12/2026, Docs/30: a árvore se parte no corte do machado): a parte de baixo do
        // próprio pinheiro, cortada na altura do entalhe de abate, com a madeira dos anéis em cima (World/CorteNoPinheiro.cs);
        // sem a malha, o toco de antes (um tronco baixo, com o corte claro em cima)
        void PorOToco(Bloco b, PlantaDaFloresta pl, long chave)
        {
            float altura = FlorestaDoMundo.AlturaDoToco(chave);
            var go = new GameObject("Toco");
            go.transform.SetParent(_paiDosPinheiros, false);
            go.transform.SetLocalPositionAndRotation(pl.Posicao, Quaternion.Euler(0f, pl.Giro, 0f));   // (no mapa, embaixo da raiz)
            MontarOToco(go, pl, altura);
            if (!_tocos.TryGetValue(b.Chave, out var lista)) _tocos[b.Chave] = lista = new List<GameObject>();
            lista.Add(go);
            if (_tocoDaChave.TryGetValue(chave, out var antes) && antes.go != null && antes.go != go) Destroy(antes.go);
            _tocoDaChave[chave] = new TocoPosto { go = go, altura = altura, pl = pl };
        }

        // a malha do toco (embaixo do objeto dele, que já está no pé): a altura 0 é a árvore roída pelo castor, sem o toco do
        // machado (o roído é o da toca, Fauna/FaunaDoMundo.Castores.cs)
        void MontarOToco(GameObject go, PlantaDaFloresta pl, float altura)
        {
            for (int i = go.transform.childCount - 1; i >= 0; i--) Destroy(go.transform.GetChild(i).gameObject);
            go.transform.localScale = Vector3.one;
            if (altura < 0.05f) return;
            var malha = new GameObject("Malha");
            malha.transform.SetParent(go.transform, false);
            var mf = malha.AddComponent<MeshFilter>();
            var mr = malha.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.On;
            var f = FonteDe(IndiceDoPinheiro(pl.Especie));
            float escala = Mathf.Max(0.05f, pl.Escala);
            if (f != null)
            {
                go.transform.localScale = Vector3.one * escala;
                malha.transform.SetLocalPositionAndRotation(f.pose.GetColumn(3).ToVector3(), f.pose.rotation);
                malha.transform.localScale = f.pose.lossyScale;
                // a altura do corte no espaço da malha (do pé, sem a escala da planta)
                float h = f.pose.inverse.MultiplyPoint3x4(new Vector3(0f, altura / escala, 0f)).y;
                var toco = CorteNoPinheiro.Toco(f.malha, h);
                if (toco != null)
                {
                    mf.sharedMesh = toco;
                    mr.sharedMaterials = new[] { f.material, CorteNoPinheiro.Tampa };
                    return;
                }
            }
            if (_malhaDoToco == null) _malhaDoToco = MalhaDoToco();
            if (_materialDoToco == null)
            {
                _materialDoToco = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Toco do pinheiro (casca)" };
                _materialDoToco.SetColor("_BaseColor", new Color(0.30f, 0.22f, 0.16f));
                _materialDoToco.SetFloat("_Smoothness", 0.05f);
            }
            float r = ArvoresDoMundo.RaioDoTronco(pl);
            malha.transform.localScale = new Vector3(r, Mathf.Max(0.4f, altura / 0.5f), r);
            mf.sharedMesh = _malhaDoToco;
            mr.sharedMaterials = new[] { _materialDoToco, FlorestaDoMundo.MateriaisDoEntalhe()[0] };
        }

        /// <summary>
        /// As alturas dos tocos mudaram (FlorestaDoMundo.DefinirTocos): os tocos postos com outra altura são refeitos (a lista
        /// das alturas e a das cortadas chegam pela rede cada uma no seu tempo).
        /// </summary>
        internal void AcertarTocos()
        {
            List<long> sumiram = null;
            foreach (var kv in _tocoDaChave)
            {
                var t = kv.Value;
                // (a verificação de 05/12/2026: a árvore que não está mais cortada também; o Destroy do toco só vale no fim do
                // quadro, e o toco era refeito com a altura padrão só para sumir)
                if (t.go == null || !FlorestaDoMundo.Cortada(kv.Key))
                {
                    (sumiram ??= new List<long>()).Add(kv.Key);
                    continue;
                }
                float altura = FlorestaDoMundo.AlturaDoToco(kv.Key);
                if (Mathf.Abs(altura - t.altura) < 0.01f) continue;
                t.altura = altura;
                MontarOToco(t.go, t.pl, altura);
            }
            if (sumiram != null) foreach (var k in sumiram) _tocoDaChave.Remove(k);
        }

        void TirarOsTocos(Bloco b)
        {
            if (!_tocos.TryGetValue(b.Chave, out var lista)) return;
            foreach (var go in lista) if (go != null) Destroy(go);
            _tocos.Remove(b.Chave);
            // (os da chave ficam com o objeto destruído: saem no próximo AcertarTocos, ou quando o bloco os puser de novo)
        }

        // o toco de raio 1 (a escala faz o raio do tronco): 8 lados, de 0,15 m abaixo do chão a ~0,5 m, a casca escura em volta
        // (a parte 0) e o corte claro em cima, inclinado (a parte 1)
        static Mesh MalhaDoToco()
        {
            const int N = 8;
            var v = new List<Vector3>();
            var casca = new List<int>();
            var corte = new List<int>();
            for (int i = 0; i < N; i++)
            {
                float a0 = i * Mathf.PI * 2f / N, a1 = (i + 1) * Mathf.PI * 2f / N;
                var d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0));
                var d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                float h0 = 0.48f + 0.08f * d0.z, h1 = 0.48f + 0.08f * d1.z;
                int b = v.Count;
                v.Add(d0 * 1.05f + Vector3.down * 0.15f); v.Add(d1 * 1.05f + Vector3.down * 0.15f);
                v.Add(d1 + Vector3.up * h1); v.Add(d0 + Vector3.up * h0);
                casca.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                int m = v.Count;
                v.Add(new Vector3(0f, 0.48f, 0f)); v.Add(d0 + Vector3.up * h0); v.Add(d1 + Vector3.up * h1);
                corte.AddRange(new[] { m, m + 1, m + 2 });
            }
            var malha = new Mesh { name = "Toco do pinheiro" };
            malha.SetVertices(v);
            malha.subMeshCount = 2;
            malha.SetTriangles(casca, 0);
            malha.SetTriangles(corte, 1);
            malha.RecalculateNormals();
            malha.RecalculateBounds();
            return malha;
        }

        /// <summary>
        /// No dono, o golpe do machado num pinheiro (o ponto no mundo): a árvore em pé desse colisor (a chave e o pé, no mundo).
        /// Falso se não for um pinheiro da mata (a parede, o toco, a obra).
        /// </summary>
        public bool TroncoEm(Collider c, Vector3 noMundo, out long chave, out Vector3 pe)
        {
            chave = 0;
            pe = default;
            if (c == null || _paiDosPinheiros == null || !c.transform.IsChildOf(_paiDosPinheiros)) return false;
            var meio = ArvoresDoMundo.BlocoDe(noMundo.x, noMundo.z);
            var ponto = OrigemDeLakewood.NoMapa(noMundo);   // (as plantas dos blocos estão no mapa)
            float melhor = float.MaxValue;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (!_blocos.TryGetValue(new Vector2Int(meio.x + dx, meio.y + dz), out var b) || b.Plantas == null) continue;
                    for (int k = 0; k < b.Plantas.Count; k++)
                    {
                        var pl = b.Plantas[k];
                        if (!ArvoresDoMundo.EmPe(pl) || CortadaNoBloco(b, k)) continue;
                        float d = new Vector2(pl.Posicao.x - ponto.x, pl.Posicao.z - ponto.z).magnitude - ArvoresDoMundo.RaioDoTronco(pl);
                        if (d >= melhor) continue;
                        melhor = d;
                        chave = FlorestaDoMundo.Chave(b.Chave.x, b.Chave.y, k);
                        pe = OrigemDeLakewood.NoMundo(pl.Posicao);
                    }
                }
            return melhor < 0.6f;
        }

        /// <summary>
        /// A árvore cortada cai (se for perto da câmera), para longe de quem cortou: o prefab dela sem a colisão, sem pai (no
        /// mundo: a planta do <see cref="ArvoresDoMundo"/> já vem no mundo).
        /// </summary>
        public void Tombar(long chave, Vector3 deQuem)
        {
            if (!ArvoresDoMundo.Planta(chave, out var pl)) return;
            var cam = Camera.main;
            if (cam != null && (cam.transform.position - pl.Posicao).sqrMagnitude > 120f * 120f) return;
            int i = IndiceDoPinheiro(pl.Especie);
            if (pinheiros == null || i < 0 || i >= pinheiros.Length || pinheiros[i] == null) return;
            var go = Instantiate(pinheiros[i], pl.Posicao, Quaternion.Euler(0f, pl.Giro, 0f));
            go.name = "Árvore caindo";
            go.transform.localScale = Vector3.one * pl.Escala;
            foreach (var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
            Vector3 longe = pl.Posicao - deQuem;
            longe.y = 0f;
            if (longe.sqrMagnitude < 0.01f) longe = Vector3.forward;
            go.AddComponent<ArvoreCaindo>().Comecar(longe.normalized);
            Efeitos.Som(Efeitos.SocoParede, pl.Posicao + Vector3.up, 1f, true, 45f);
        }

        // os entalhes do machado em cada pinheiro, em cada máquina: até 4 (05/12/2026: cada um no ângulo e na altura onde o
        // fio entrou, que o anfitrião guarda e manda a cada golpe; antes, um por lado, de 90 em 90°)
        readonly Dictionary<long, GameObject[]> _entalhes = new Dictionary<long, GameObject[]>();

        /// <summary>
        /// O entalhe 'indice' (0 a 3) do pinheiro, no lado 'graus' (como o atan2(x, z), a partir do norte), com a fundura (0 a 1)
        /// e o fundo na altura do pé (m), a menos de 80 m.
        /// </summary>
        public void MarcarEntalhe(long chave, int indice, float graus, float fundura, float altura)
        {
            if (!ArvoresDoMundo.Planta(chave, out var pl) || !ArvoresDoMundo.EmPe(pl)) return;
            var cam = Camera.main;
            if (cam != null && (cam.transform.position - pl.Posicao).sqrMagnitude > 80f * 80f) return;
            if (!_entalhes.TryGetValue(chave, out var marcas))
            {
                if (_entalhes.Count > 48) LimparEntalhes();
                marcas = new GameObject[4];
                _entalhes[chave] = marcas;
            }
            indice &= 3;
            var go = marcas[indice];
            long chaveDoEntalhe = chave * 4 + indice;
            if (go == null)
            {
                go = new GameObject("Entalhe");
                go.transform.position = pl.Posicao;
                go.AddComponent<MeshFilter>();
                var r = go.AddComponent<MeshRenderer>();
                // (18/11/2026) o corte em cunha de verdade (World/CorteNaMadeira.cs): a boca, a madeira de dentro e as lascas;
                // cada entalhe com o seu número no estêncil (de 0 a 3)
                r.sharedMaterials = CorteNaMadeira.Materiais(indice);
                r.shadowCastingMode = ShadowCastingMode.Off;
                marcas[indice] = go;
            }
            // o raio da casca de verdade na altura do corte (LakewoodNaCena.Casca.cs: o tronco de 7 lados do modelo); sem os
            // anéis, o da tabela (a cápsula é um pouco maior que a casca)
            float raio = RaioDaCasca(pl, altura, graus * Mathf.Deg2Rad);
            // (10/12/2026: a trava, se a medida passar muito do tronco)
            if (raio <= 0.01f || raio > ArvoresDoMundo.RaioDoTronco(pl) * 1.5f) raio = ArvoresDoMundo.RaioDoTronco(pl) * 0.8f;
            var planta = pl;
            float alturaFixa = altura;
            go.transform.position = pl.Posicao + CentroDaCasca(pl, altura);   // (10/12/2026: o centro do tronco nessa altura)
            var filtro = go.GetComponent<MeshFilter>();
            var velha = filtro.sharedMesh;
            filtro.sharedMesh = CorteNaMadeira.Malha(graus, Mathf.Clamp01(fundura), altura, raio, (int)(chaveDoEntalhe ^ (chaveDoEntalhe >> 32)),
                                                     ang => RaioDaCasca(planta, alturaFixa, ang), (ang, y) => RaioDaCascaDoCorte(planta, y, ang, alturaFixa));
            if (velha != null) Destroy(velha);
        }

        /// <summary>Os entalhes do pinheiro somem (ele caiu).</summary>
        public void TirarEntalhes(long chave)
        {
            if (!_entalhes.TryGetValue(chave, out var marcas)) return;
            foreach (var go in marcas) ApagarEntalhe(go);
            _entalhes.Remove(chave);
        }

        /// <summary>Apaga todos os entalhes desenhados (o teto de 48 árvores, e o começo e o fim da partida).</summary>
        internal void LimparEntalhes()
        {
            foreach (var marcas in _entalhes.Values)
                foreach (var go in marcas) ApagarEntalhe(go);
            _entalhes.Clear();
        }

        static void ApagarEntalhe(GameObject go)
        {
            if (go == null) return;
            var f = go.GetComponent<MeshFilter>();
            if (f != null && f.sharedMesh != null) Destroy(f.sharedMesh);
            Destroy(go);
        }
    }
}
