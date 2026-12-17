using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 1: o C2c, o projeto 9.4) As silhuetas de longe dos lugares da Parte C, nesta máquina (sem
    /// rede): duas malhas por fazenda, feitas pelo kit (<see cref="KitDaFazenda.SilhuetaPerto"/> e
    /// <see cref="KitDaFazenda.SilhuetaInteira"/>), e a do lugar de teste (a torre, a guarita e o muro). A cor vai nos vértices;
    /// o material é o ZombieCityCleaner/ClimaParticula (já em Shaders/Resources: vai para a build), com a luz da cena (à noite
    /// escurece como o resto) e a neblina.
    ///  - <c>dist ≥ far</c> (o far da câmera: 70 m na Baixa, 90 na Média, 150 na Alta): a Inteira, desenhada a 0,85 do far na
    ///    linha do olho e na escala 0,85 · far / dist (a técnica da FumacaDaMata): o mesmo tamanho na tela, até 700 m;
    ///  - <c>dist &lt; far</c>: a Perto (só o silo e o moinho: o que a caixa de longe das obras não mostra) no lugar dela, até a
    ///    obra do celeiro entrar na cena (no Teste, a peça da torre); quando ela sai, a Perto volta.
    /// A linha de visada (a cada 0,5 s, só além de 90 m): 16 amostras do chão entre o olho e o topo do marco, a mata somando
    /// 15 m; o chão passando da linha em 2 amostras seguidas tapa a silhueta (o alfa vai a 0 em 1 s). A neblina é a da
    /// distância de verdade (a conta da cena: o RenderSettings que o clima muda, pelo AmbienteDoDia); acima de 0,92, ela some.
    /// </summary>
    public sealed class LongeDoLugar
    {
        public const float AteOnde = 700f, FracaoDoFar = 0.85f, VisadaAlemDe = 90f, MataSoma = 15f, NeblinaQueSome = 0.92f;
        const int Amostras = 16;
        static readonly int CorId = Shader.PropertyToID("_Cor"), NeblinaId = Shader.PropertyToID("_Neblina");

        sealed class Marco
        {
            public LugarDaParteC Lugar;
            public Mesh Perto, Inteira;
            public Vector3 Origem;   // no mundo: a origem do quadro do par, na altura da base
            public Quaternion Giro;
            public Vector3 Meio;     // no mundo: o centro do lugar
            public Vector3 Topo;     // no mundo: o topo do marco (o silo, a torre), a ponta da linha de visada
            public bool FeitoNoAntes;
            public Vector2 FeitoEm;
            public float FeitoGiro;
            public EstadoDaFazenda FeitoEstado;
            public float Alfa;
            public bool Tapado;
            public float ProximaVisada;
            public readonly MaterialPropertyBlock Bloco = new MaterialPropertyBlock();
            // (12/12/2026, a Parte C, lote 3: o F10a) o outro lugar cuja peça montada troca esta silhueta (o forte: o casco do S3); -1 nenhum
            public int TrocaPor = -1;
        }

        readonly Dictionary<int, Marco> _marcos = new Dictionary<int, Marco>();
        // os lugares com a obra do celeiro (ou a torre do Teste) na cena: a Perto não é desenhada
        readonly HashSet<int> _comAObra = new HashSet<int>();
        readonly List<int> _sairam = new List<int>();
        Material _opaco, _misturado;
        bool _semShader;

        /// <summary>Quantas silhuetas foram desenhadas no último quadro (o F1).</summary>
        public int Desenhadas { get; private set; }
        /// <summary>Quantos lugares têm as silhuetas feitas.</summary>
        public int Feitas => _marcos.Count;
        /// <summary>Usando o plano B (o MarcoDeLonge.shader, com o ZWrite).</summary>
        public bool PlanoB { get; private set; }

        /// <summary>
        /// Os lugares que têm silhueta: as fazendas ativas (com o desenho do kit) e o lugar de teste ligado; (11/12/2026, a Parte
        /// C, lote 2: o D9a) e a pedreira ativa, só com a Parte C ligada (o casco de perto só monta com ela: o PecaDoLugar.Vale);
        /// (12/12/2026, a Parte C, lote 3: o F10a) e o Fort Crowley, a mãe (Numero 0), só com a Parte C ligada (o hangar e a cauda
        /// do avião do S3: o SilhuetaDoForte).
        /// </summary>
        public static bool Tem(LugarDaParteC l) =>
            l != null && l.Ativo && ((l.Tipo == TipoDoLugarC.Fazenda && l.Numero > 0 && l.Desenho != DesenhoDaFazenda.SitioAntigo) || l.Tipo == TipoDoLugarC.Teste
                                     || (l.Tipo == TipoDoLugarC.Pedreira && Sobreviventes.RegrasDaParteC.Ligada)
                                     || (l.Tipo == TipoDoLugarC.FortCrowley && l.Numero == 0 && Sobreviventes.RegrasDaParteC.Ligada));

        /// <summary>A obra do celeiro (ou a torre do Teste) entrou ou saiu da cena.</summary>
        public void ObraNaCena(int lugar, bool naCena)
        {
            if (naCena) _comAObra.Add(lugar);
            else _comAObra.Remove(lugar);
        }

        /// <summary>A silhueta do lugar é feita de novo (o Teste mudou de lugar).</summary>
        public void Esquecer(int lugar)
        {
            if (_marcos.TryGetValue(lugar, out var m)) Destruir(m);
            _marcos.Remove(lugar);
        }

        /// <summary>
        /// A cada quadro (Update): as silhuetas que faltam (uma por quadro), as que saíram (o lugar desligado) e a linha de
        /// visada (a cada 0,5 s por lugar).
        /// </summary>
        public void Atualizar(LakewoodNaCena lw, Camera cam, bool antes)
        {
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return;
            bool fezUma = false;
            var lugares = chao.Lugares;
            for (int i = 0; i < lugares.Count; i++)
            {
                var l = lugares[i];
                _marcos.TryGetValue(l.Indice, out var m);
                if (!Tem(l))
                {
                    if (m != null) _sairam.Add(l.Indice);
                    continue;
                }
                bool velha = m == null || m.FeitoNoAntes != antes || m.FeitoEm != l.Centro || m.FeitoGiro != l.GiroDoPar || m.FeitoEstado != l.EstadoDaFazenda;
                if (velha && !fezUma)
                {
                    fezUma = true;
                    if (m != null) Destruir(m);
                    try { m = Fazer(l, lw, antes); }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"[Longe] {l.Nome}: a silhueta não foi feita: {e.Message}");
                        // (11/12/2026, a revisão do C2) um marco vazio com o feito de agora: sem ele, a mesma silhueta era tentada
                        // de novo (e o aviso saía) a cada quadro; tenta de novo só quando o lugar, a época ou o estado mudarem
                        m = new Marco
                        {
                            Lugar = l, FeitoNoAntes = antes, FeitoEm = l.Centro, FeitoGiro = l.GiroDoPar, FeitoEstado = l.EstadoDaFazenda,
                            Tapado = true,
                        };
                    }
                    _marcos[l.Indice] = m;
                }
                if (m != null && m.Inteira != null && cam != null && Time.time >= m.ProximaVisada) Visada(m, lw.ChaoNoMundo, cam.transform.position);
            }
            foreach (var k in _sairam)
            {
                if (_marcos.TryGetValue(k, out var m)) Destruir(m);
                _marcos.Remove(k);
            }
            _sairam.Clear();
        }

        // a linha de visada: o chão (e a mata, 15 m) passando da linha do olho ao topo em 2 amostras seguidas tapa a silhueta
        void Visada(Marco m, ChaoNoMundo chao, Vector3 olho)
        {
            m.ProximaVisada = Time.time + 0.5f;
            float dist = Vector3.Distance(olho, m.Meio);
            if (dist <= VisadaAlemDe || chao == null)
            {
                m.Tapado = false;
                return;
            }
            int seguidas = 0;
            bool tapado = false;
            for (int k = 1; k <= Amostras; k++)
            {
                var p = Vector3.Lerp(olho, m.Topo, k / (float)(Amostras + 1));
                float h = chao.Altura(p.x, p.z);
                if (chao.CoberturaEm(p.x, p.z) == Cobertura.Mata) h += MataSoma;
                if (h > p.y)
                {
                    if (++seguidas >= 2) { tapado = true; break; }
                }
                else seguidas = 0;
            }
            m.Tapado = tapado;
        }

        /// <summary>A cada quadro, depois de a câmera andar (LateUpdate): as silhuetas, pela distância, na linha do olho.</summary>
        public void Desenhar(Camera cam)
        {
            Desenhadas = 0;
            if (cam == null || _marcos.Count == 0) return;
            if (!PrepararOsMateriais()) return;
            var olho = cam.transform.position;
            float far = cam.farClipPlane, trazida = far * FracaoDoFar;
            float neblinaTrazida = Neblina(trazida);
            float dt = Time.deltaTime;
            foreach (var m in _marcos.Values)
            {
                float dist = Vector3.Distance(olho, m.Meio);
                float nebReal = Neblina(dist);
                bool some = m.Tapado || nebReal >= NeblinaQueSome || dist > AteOnde;
                m.Alfa = Mathf.MoveTowards(m.Alfa, some ? 0f : 1f, dt);   // (1 s para sumir ou voltar)
                float alfa = m.Alfa * Mathf.Clamp01((AteOnde - dist) / 50f);
                if (alfa <= 0.001f) continue;
                Mesh malha;
                Matrix4x4 M = Matrix4x4.TRS(m.Origem, m.Giro, Vector3.one);
                float neb;
                if (dist >= far)
                {
                    malha = m.Inteira;
                    float k = trazida / Mathf.Max(dist, 1f);
                    // (em volta do olho: cada vértice vai para a mesma linha do olho, k vezes mais perto)
                    M = Matrix4x4.Translate(olho) * Matrix4x4.Scale(new Vector3(k, k, k)) * Matrix4x4.Translate(-olho) * M;
                    // a neblina da distância de verdade: o shader dá a da distância desenhada, e o _Neblina faz a conta
                    neb = neblinaTrazida > 1e-4f ? nebReal / neblinaTrazida : 0f;
                }
                else
                {
                    if (_comAObra.Contains(m.Lugar.Indice) || (m.TrocaPor >= 0 && _comAObra.Contains(m.TrocaPor))) continue;
                    malha = m.Perto;
                    neb = 1f;
                }
                if (malha == null) continue;
                m.Bloco.SetColor(CorId, new Color(1f, 1f, 1f, alfa));
                m.Bloco.SetFloat(NeblinaId, neb);
                var rp = new RenderParams(alfa >= 0.999f ? _opaco : _misturado)
                {
                    matProps = m.Bloco,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    camera = cam,
                    layer = 0,
                };
                Graphics.RenderMesh(rp, malha, 0, M);
                Desenhadas++;
            }
        }

        /// <summary>Quanto da neblina da cena há a 'd' m (0 a 1), pela conta do modo dela (o mesmo do shader).</summary>
        public static float Neblina(float d)
        {
            if (!RenderSettings.fog) return 0f;
            switch (RenderSettings.fogMode)
            {
                case FogMode.Linear:
                {
                    float a = RenderSettings.fogStartDistance, b = RenderSettings.fogEndDistance;
                    return b > a ? Mathf.Clamp01((d - a) / (b - a)) : 0f;
                }
                case FogMode.Exponential:
                    return 1f - Mathf.Exp(-RenderSettings.fogDensity * d);
                default:
                {
                    float x = RenderSettings.fogDensity * d;
                    return 1f - Mathf.Exp(-x * x);
                }
            }
        }

        bool PrepararOsMateriais()
        {
            if (_opaco != null) return true;
            if (_semShader) return false;
            // (o plano B do projeto, 20.1.2: a cópia do ClimaParticula com o ZWrite, se alguém a puser em Shaders/Resources)
            var s = Shader.Find("ZombieCityCleaner/MarcoDeLonge");
            PlanoB = s != null;
            if (s == null) s = Shader.Find("ZombieCityCleaner/ClimaParticula");
            if (s == null) s = Resources.Load<Shader>("ClimaParticula");
            if (s == null)
            {
                _semShader = true;
                Debug.LogWarning("[Longe] Sem o shader ZombieCityCleaner/ClimaParticula: as silhuetas de longe ficam desligadas.");
                return false;
            }
            _opaco = new Material(s) { name = "Silhueta de longe" };
            _opaco.SetColor("_Cor", Color.white);
            _opaco.SetFloat("_Forma", 1f);   // (Liso: o alfa 1 em toda a face)
            _opaco.SetFloat("_Luz", 1f);
            _opaco.SetFloat("_Neblina", 1f);
            _opaco.SetFloat("_Origem", (float)BlendMode.One);
            _opaco.SetFloat("_Destino", (float)BlendMode.Zero);
            _opaco.SetFloat("_Cull", (float)CullMode.Back);
            _opaco.SetFloat("_Teto", 0f);
            _misturado = new Material(_opaco) { name = "Silhueta de longe (sumindo)" };
            _misturado.SetFloat("_Origem", (float)BlendMode.SrcAlpha);
            _misturado.SetFloat("_Destino", (float)BlendMode.OneMinusSrcAlpha);
            Debug.Log($"[Longe] O material das silhuetas: {s.name}{(PlanoB ? " (o plano B, com o ZWrite)" : "")}.");
            return true;
        }

        // ------------------------------------------------------------------ fazer

        Marco Fazer(LugarDaParteC l, LakewoodNaCena lw, bool antes)
        {
            var chao = lw.ChaoNoMapa;
            var m = new Marco
            {
                Lugar = l, FeitoNoAntes = antes, FeitoEm = l.Centro, FeitoGiro = l.GiroDoPar, FeitoEstado = l.EstadoDaFazenda,
                Giro = Quaternion.Euler(0f, l.GiroDoPar, 0f), Alfa = 0f,
            };
            float hMeio = chao.Altura(l.Centro.x, l.Centro.y);
            m.Meio = OrigemDeLakewood.NoMundo(new Vector3(l.Centro.x, hMeio, l.Centro.y));
            if (l.Tipo == TipoDoLugarC.Teste)
            {
                var s = SilhuetaDoTeste();
                m.Origem = OrigemDeLakewood.NoMundo(new Vector3(l.OrigemDoPar.x, chao.Altura(l.OrigemDoPar.x, l.OrigemDoPar.y), l.OrigemDoPar.y));
                m.Inteira = s.ParaMesh("Silhueta: Teste");
                m.Perto = m.Inteira;
                var torre = l.DoPar(LugaresNaCena.TorreNoTeste);
                m.Topo = OrigemDeLakewood.NoMundo(new Vector3(torre.x, chao.Altura(torre.x, torre.y) + LugaresNaCena.AlturaDaTorre, torre.y));
                Debug.Log($"[Longe] {l.Nome}: Perto {s.Triangulos} triângulos, Inteira {s.Triangulos} triângulos.");
                return m;
            }
            // (11/12/2026, a Parte C, lote 2: o D9a) a pedreira: o casco do SilhuetaDaPedreira (o K2), no quadro do par, com a base
            // na média do chão das 4 torres; a Perto e a Inteira são a mesma (como no Teste: a troca é pela Torre NO)
            if (l.Tipo == TipoDoLugarC.Pedreira)
            {
                float baseP = 0f;
                foreach (var (_, noPar, _, _) in KitDaPedreira.Torres)
                {
                    var pe = l.DoPar(noPar);
                    baseP += chao.Altura(pe.x, pe.y) / KitDaPedreira.Torres.Length;
                }
                SilhuetaDaPedreira.Fazer(l, out var silPerto, out var silInteira, out var topoNoPar, uv =>
                {
                    var pc = l.DoPar(uv);
                    return chao.Altura(pc.x, pc.y) - baseP;
                });
                m.Origem = OrigemDeLakewood.NoMundo(new Vector3(l.OrigemDoPar.x, baseP, l.OrigemDoPar.y));
                m.Inteira = silInteira.ParaMesh($"Silhueta inteira: {l.Nome}");
                m.Perto = m.Inteira;
                var naTorreNO = l.DoPar(new Vector2(topoNoPar.x, topoNoPar.z));
                m.Topo = OrigemDeLakewood.NoMundo(new Vector3(naTorreNO.x, baseP + topoNoPar.y, naTorreNO.y));
                Debug.Log($"[Longe] {l.Nome}: Perto {silPerto.Triangulos} triângulos, Inteira {silInteira.Triangulos} triângulos (a mesma; o teto {SilhuetaDaPedreira.Teto}).");
                return m;
            }
            // (12/12/2026, a Parte C, lote 3: o F10a) o Fort Crowley (a mãe): o arco do hangar e a cauda do avião, no quadro do S3
            // (o centro do setor no chão, o giro 0); o meio é o do hangar (a distância e o AteOnde contam dele), o topo é a cumeeira;
            // a Perto e a Inteira são a mesma; o casco do S3 montado troca a silhueta (o TrocaPor)
            if (l.Tipo == TipoDoLugarC.FortCrowley)
            {
                var s3 = DesenhoDoLote3.Setor(SilhuetaDoForte.SetorDaSilhueta).Centro;
                float base3 = chao.Altura(s3.x, s3.y);
                var sil = SilhuetaDoForte.Fazer(uv => chao.Altura(s3.x + uv.x, s3.y + uv.y) - base3, out var topo3, out var meio3);
                m.Giro = Quaternion.identity;
                m.Origem = OrigemDeLakewood.NoMundo(new Vector3(s3.x, base3, s3.y));
                m.Meio = m.Origem + meio3;
                m.Topo = m.Origem + topo3;
                m.Inteira = sil.ParaMesh($"Silhueta inteira: {l.Nome}");
                m.Perto = m.Inteira;
                string nomeDoSetor = LugaresDaParteC.NomeDoSetor(SilhuetaDoForte.SetorDaSilhueta);
                foreach (var outro in chao.Lugares)
                    if (outro != null && outro.Nome == nomeDoSetor) { m.TrocaPor = outro.Indice; break; }
                Debug.Log($"[Longe] {l.Nome}: Perto {sil.Triangulos} triângulos, Inteira {sil.Triangulos} triângulos (a mesma; o teto {SilhuetaDoForte.Teto}; "
                          + $"troca com o casco de {nomeDoSetor}{(m.TrocaPor < 0 ? ", que não está no registro" : "")}).");
                return m;
            }
            // a fazenda: o quadro do par, com o chão do celeiro como a base (o silo e o moinho ficam atrás dele)
            var a = KitDaFazenda.Arranjo(l.Desenho);
            var estado = antes ? EstadoDaFazenda.Intacta : l.EstadoDaFazenda;
            var noCeleiro = l.DoPar(a.Celeiro);
            float baseY = chao.Altura(noCeleiro.x, noCeleiro.y);
            float[,] alturas = null;
            if (a.Milharal.width > 0f)
            {
                var rect = a.Milharal;
                // (a mesma grade da SilhuetaInteira: ~4 células no lado maior)
                KitDaFazenda.GradeDoMilharal(rect, Mathf.Max(rect.width, rect.height) / 4f, out int nx, out int nz);
                alturas = new float[nx + 1, nz + 1];
                for (int i = 0; i <= nx; i++)
                    for (int j = 0; j <= nz; j++)
                    {
                        var q = l.DoPar(KitDaFazenda.PontoDaGrade(rect, nx, nz, i, j));
                        alturas[i, j] = chao.Altura(q.x, q.y) - baseY;
                    }
            }
            var perto = KitDaFazenda.SilhuetaPerto(l.Desenho, estado);
            var inteira = KitDaFazenda.SilhuetaInteira(l.Desenho, estado, alturas, FazendasDaParteC.Milharal(estado, antes));
            m.Perto = perto.Triangulos > 0 ? perto.ParaMesh($"Silhueta de perto: {l.Nome}") : null;
            m.Inteira = inteira.ParaMesh($"Silhueta inteira: {l.Nome}");
            m.Origem = OrigemDeLakewood.NoMundo(new Vector3(l.OrigemDoPar.x, baseY, l.OrigemDoPar.y));
            // o topo: o silo; sem silo, o moinho; sem os dois, a cumeeira do celeiro (o galpão do feno)
            Vector2 alvo;
            float alto;
            if (a.Silos != null && a.Silos.Length > 0) { alvo = a.Silos[0]; alto = KitDaFazenda.TopoDoSilo; }
            else if (a.TemMoinho) { alvo = a.Moinho; alto = KitDaFazenda.AlturaDoMoinho + KitDaFazenda.RaioDoRotor; }
            else { alvo = a.Celeiro; alto = a.ParedeDoCeleiro + (a.Galpao ? 0f : KitDaFazenda.CumeeiraDoCeleiro); }
            var noAlvo = l.DoPar(alvo);
            m.Topo = OrigemDeLakewood.NoMundo(new Vector3(noAlvo.x, baseY + alto, noAlvo.y));
            Debug.Log($"[Longe] {l.Nome}: Perto {perto.Triangulos} triângulos, Inteira {inteira.Triangulos} triângulos.");
            return m;
        }

        // a do lugar de teste, no quadro dele (o chão do centro em y = 0): a torre de treliça (4 pés, 3 cintas, a plataforma), a
        // guarita e o muro, como caixas; ~130 triângulos
        static SilhuetaDeLonge SilhuetaDoTeste()
        {
            var s = new SilhuetaDeLonge();
            Color32 metal = Linear(70, 74, 78), madeira = Linear(110, 94, 76), teto = Linear(90, 52, 36);
            var t = new Vector3(LugaresNaCena.TorreNoTeste.x, 0f, LugaresNaCena.TorreNoTeste.y);
            float b = LugaresNaCena.LadoDaTorre * 0.5f, c = b * 0.75f, h = LugaresNaCena.AlturaDaTorre;
            Vector3 Pe(int sx, int sz, float y) => t + new Vector3(sx * Mathf.Lerp(b, c, y / h), y, sz * Mathf.Lerp(b, c, y / h));
            var cantos = new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) };
            foreach (var (sx, sz) in cantos) s.Haste(Pe(sx, sz, 0f), Pe(sx, sz, h), 0.14f, metal);
            foreach (float y in new[] { h * 0.33f, h * 0.66f })
                for (int k = 0; k < 4; k++)
                {
                    var (ax, az) = cantos[k];
                    var (bx, bz) = cantos[(k + 1) % 4];
                    s.Haste(Pe(ax, az, y), Pe(bx, bz, y), 0.1f, metal);
                }
            s.Caixa(t + new Vector3(0f, h + 0.1f, 0f), new Vector3(2f * c + 0.4f, 0.2f, 2f * c + 0.4f), madeira, true);
            s.Caixa(t + new Vector3(0f, h + 0.75f, 0f), new Vector3(2f * c + 0.4f, 1.1f, 2f * c + 0.4f), metal);
            var g = new Vector3(LugaresNaCena.GuaritaNoTeste.x, 0f, LugaresNaCena.GuaritaNoTeste.y);
            s.Caixa(g + new Vector3(0f, LugaresNaCena.AlturaDaGuarita * 0.5f, 0f), new Vector3(LugaresNaCena.TamanhoDaGuarita, LugaresNaCena.AlturaDaGuarita, LugaresNaCena.TamanhoDaGuarita), madeira);
            s.Caixa(g + new Vector3(0f, LugaresNaCena.AlturaDaGuarita + 0.08f, 0f), new Vector3(LugaresNaCena.TamanhoDaGuarita + 0.5f, 0.16f, LugaresNaCena.TamanhoDaGuarita + 0.5f), teto, true);
            var mu = new Vector3(LugaresNaCena.MuroNoTeste.x, 0f, LugaresNaCena.MuroNoTeste.y);
            s.Caixa(mu + new Vector3(0f, 1.1f, 0f), new Vector3(10f, 2.2f, 0.3f), madeira);
            return s;
        }

        // de sRGB para o espaço linear (os vértices chegam ao shader assim, como as cores do kit)
        static Color32 Linear(int r, int g, int b) => (Color32)new Color(r / 255f, g / 255f, b / 255f, 1f).linear;

        static void Destruir(Marco m)
        {
            if (m == null) return;
            if (m.Perto != null && m.Perto != m.Inteira) Object.Destroy(m.Perto);
            if (m.Inteira != null) Object.Destroy(m.Inteira);
            m.Perto = m.Inteira = null;
        }

        /// <summary>Tudo sai (o fim da cena).</summary>
        public void Destruir()
        {
            foreach (var m in _marcos.Values) Destruir(m);
            _marcos.Clear();
            _comAObra.Clear();
            if (_opaco != null) Object.Destroy(_opaco);
            if (_misturado != null) Object.Destroy(_misturado);
            _opaco = _misturado = null;
        }
    }
}
