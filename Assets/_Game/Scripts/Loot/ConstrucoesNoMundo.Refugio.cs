using System.Collections.Generic;
using System.Globalization;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// As construções do refúgio (10/12/2026, a etapa 7 da Parte B do Docs/32): a bancada de conserto, o depósito, a horta,
    /// a enfermaria, a torre de vigia e o gerador. São kits como os da base (fantasma, R ou a roda para girar, um clique novo
    /// para montar) que só se montam na área de um núcleo da base, a partir de um nível dele, e até um tanto por base:
    /// <list type="bullet">
    /// <item>a bancada conserta a arma da mão com 2 sucatas (−30% de desgaste, até 20%);</item>
    /// <item>o depósito é uma estante virtual (a <see cref="BaseDosDepositos"/> + o <c>vao</c> dele, que volta igual do save);</item>
    /// <item>a horta dá 3 latas de milho a cada 24 h do jogo (o <c>valor</c> é a hora em que ela foi plantada ou colhida);</item>
    /// <item>a enfermaria trata os ferimentos com 1 atadura (+35 de vida, +50 com o gerador ligado), uma vez a cada 6 h por personagem;</item>
    /// <item>a torre tem a escada na frente e a plataforma a 3,2 m;</item>
    /// <item>o gerador (os litros no <c>largura</c>, ligado no bit <see cref="BitLigado"/>) acende a luz no escuro, gasta
    /// 0,5 L por hora do jogo quando ela acende e faz barulho a cada 30 s ligado.</item>
    /// </list>
    /// A API de cima (o núcleo, as vagas, os depósitos, as camas, a horta) é lida pelo recrutamento (M6) e pelos recrutados (M8).
    /// As malhas e os colisores ficam em ConstrucoesNoMundo.Refugio.Malhas.cs.
    /// </summary>
    public partial class ConstrucoesNoMundo
    {
        /// <summary>As opções do refúgio na lista do E: 20 (a principal de cada uma), 21 (tratar, segurando) e 22 (ligar).</summary>
        public const int OpcaoDoRefugio = 20;
        const int OpcaoTratar = OpcaoDoRefugio + 1, OpcaoLigar = OpcaoDoRefugio + 2;

        /// <summary>Quantos moradores cabem no refúgio pelo nível do núcleo (0: sem núcleo).</summary>
        public static readonly int[] VagasDoNivel = { 0, 3, 5, 8, 12, 16 };
        /// <summary>A estante virtual de cada depósito: esta base + o <c>vao</c> dele (de 1 a 999).</summary>
        public const int BaseDosDepositos = 63000;
        /// <summary>O bit do <c>extra</c> do gerador ligado (o 1, o 2, o 4 e o 8 já são de outras construções).</summary>
        public const byte BitLigado = 16;
        /// <summary>
        /// A luz do gerador não afasta os Ocos (só o sol os petrifica, e a lanterna só os afasta): a pergunta está com o Pedro
        /// (a seção 12 do projeto da Parte B). Sem código atrás dela.
        /// </summary>
        public const bool LuzAfastaOsOcos = false;
        /// <summary>A plataforma da torre de vigia (m acima do pé dela).</summary>
        public const float AlturaDaPlataforma = 3.2f;

        const float LitrosDoGerador = 20f, LitrosPorHora = 0.5f, SegundosDoBarulho = 30f, RaioDoBarulho = 25f;
        const float HorasDaHorta = 24f, HorasDaEnfermaria = 6f, AlcanceDoRefugio = 4f;
        const int SucatasDoConserto = 2, ConsertoDaBancada = 30, PisoDoConserto = 20, MilhoDaHorta = 3;

        /// <summary>O nível mínimo do núcleo para montar o tipo.</summary>
        public static int NivelMinimo(Item t) => t switch { Item.Horta or Item.Enfermaria => 2, Item.TorreDeVigia or Item.Gerador => 3, _ => 1 };
        /// <summary>Quantas do tipo cabem na área de um núcleo.</summary>
        public static int MaximoPorBase(Item t) => t switch { Item.TorreDeVigia or Item.Horta => 4, Item.Deposito => 3, _ => 1 };

        // ------------------------------------------------------------------ a API do refúgio (em qualquer máquina)

        /// <summary>
        /// O lugar fixo do refúgio (o M6 põe, do save ou do primeiro morador; null: o refúgio ainda não existe). Com ele, o núcleo
        /// do refúgio é o que está a até 2 m deste ponto; sem núcleo ali, o de maior nível (com um LogWarning uma vez).
        /// </summary>
        public static Vector3? PontoDoRefugio;

        static bool _avisouSemNucleo;

        // a lista, se o mundo das construções já está na rede (null: ainda não)
        static NetworkList<Construcao> ListaPronta => Instancia != null && Instancia.IsSpawned ? Instancia._lista : null;

        /// <summary>O núcleo do refúgio (a regra acima; sem ponto: o de maior nível, empate: o primeiro da lista). Falso: nenhum.</summary>
        public static bool NucleoDoRefugio(out Construcao nucleo)
        {
            nucleo = default;
            var l = ListaPronta;
            if (l == null) return false;
            if (PontoDoRefugio is Vector3 p)
            {
                for (int i = 0; i < l.Count; i++)
                {
                    var c = l[i];
                    if (c.tipo == Item.NucleoDaBase && (c.pos - p).sqrMagnitude <= 2f * 2f)
                    {
                        nucleo = c;
                        return true;
                    }
                }
            }
            int melhor = -1, nivel = 0;
            for (int i = 0; i < l.Count; i++)
            {
                if (l[i].tipo != Item.NucleoDaBase) continue;
                int n = NivelDoNucleo(l[i]);
                if (n > nivel) { nivel = n; melhor = i; }
            }
            if (melhor < 0) return false;
            if (PontoDoRefugio.HasValue && !_avisouSemNucleo)
            {
                _avisouSemNucleo = true;
                Debug.LogWarning($"[Refúgio] Nenhum núcleo no ponto do refúgio ({PontoDoRefugio.Value}): vale o de maior nível (nível {nivel}, em {l[melhor].pos}).");
            }
            nucleo = l[melhor];
            return true;
        }

        /// <summary>0 sem núcleo; senão, o nível dele (1 a 5).</summary>
        public static int NivelDoRefugio() => NucleoDoRefugio(out var n) ? NivelDoNucleo(n) : 0;

        /// <summary>
        /// Quantos moradores cabem (o nível nunca tira ninguém: se o núcleo do refúgio some e o que sobra tem menos vagas, quem já
        /// mora fica, e só não entra mais ninguém).
        /// </summary>
        public static int VagasDoRefugio() => VagasDoNivel[Mathf.Clamp(NivelDoRefugio(), 0, VagasDoNivel.Length - 1)];

        // o ponto está na área do núcleo (no plano, até o raio dele, e a menos de 15 m de altura: a mesma conta do PodeMontarAqui)
        static bool NaArea(Construcao nucleo, Vector3 p) => Mathf.Abs(nucleo.pos.y - p.y) < 15f && NoPlano(nucleo.pos, p) <= RaioDoNucleo(nucleo);

        /// <summary>O ponto está na área do núcleo do refúgio.</summary>
        public static bool DentroDoRefugio(Vector3 p) => NucleoDoRefugio(out var n) && NaArea(n, p);

        /// <summary>As construções do tipo dentro da área do refúgio (a cama também). A lista é limpa antes.</summary>
        public static void DoRefugio(Item tipo, List<Construcao> saida)
        {
            if (saida == null) return;
            saida.Clear();
            var l = ListaPronta;
            if (l == null || !NucleoDoRefugio(out var n)) return;
            for (int i = 0; i < l.Count; i++)
                if (l[i].tipo == tipo && NaArea(n, l[i].pos)) saida.Add(l[i]);
        }

        /// <summary>Há uma do tipo dentro da área do refúgio.</summary>
        public static bool TemNoRefugio(Item tipo)
        {
            var l = ListaPronta;
            if (l == null || !NucleoDoRefugio(out var n)) return false;
            for (int i = 0; i < l.Count; i++)
                if (l[i].tipo == tipo && NaArea(n, l[i].pos)) return true;
            return false;
        }

        /// <summary>As estantes (<see cref="BaseDosDepositos"/> + o vao) dos depósitos da área do refúgio. A lista é limpa antes.</summary>
        public static void DepositosDoRefugio(List<int> estantes)
        {
            if (estantes == null) return;
            estantes.Clear();
            var l = ListaPronta;
            if (l == null || !NucleoDoRefugio(out var n)) return;
            for (int i = 0; i < l.Count; i++)
            {
                var c = l[i];
                if (c.tipo == Item.Deposito && VaoValido(c.vao) && NaArea(n, c.pos)) estantes.Add(BaseDosDepositos + (int)c.vao);
            }
        }

        static bool VaoValido(ulong vao) => vao >= 1 && vao < 1000;

        /// <summary>Há um gerador na área do refúgio ligado e com combustível.</summary>
        public static bool GeradorLigado()
        {
            var l = ListaPronta;
            if (l == null || !NucleoDoRefugio(out var n)) return false;
            for (int i = 0; i < l.Count; i++)
            {
                var c = l[i];
                if (c.tipo == Item.Gerador && Ligado(c) && NaArea(n, c.pos)) return true;
            }
            return false;
        }

        static bool Ligado(Construcao c) => (c.extra & BitLigado) != 0 && c.largura > 0f;

        /// <summary>
        /// O ponto está perto do depósito desta estante (para o <c>EstantesDoBunker.Perto</c>): a distância até as prateleiras
        /// (2 × 0,6 m), no plano, e de 2,5 m abaixo a 3 m acima do pé dele.
        /// </summary>
        public static bool DepositoPerto(int estante, Vector3 ponto, float distancia)
        {
            var l = ListaPronta;
            int vao = estante - BaseDosDepositos;
            if (l == null || vao < 1 || vao >= 1000) return false;
            for (int i = 0; i < l.Count; i++)
            {
                var c = l[i];
                if (c.tipo != Item.Deposito || c.vao != (ulong)vao) continue;
                var local = Quaternion.Inverse(Quaternion.Euler(0f, c.giro, 0f)) * (ponto - c.pos);
                if (local.y < -2.5f || local.y > 3f) return false;
                float dx = Mathf.Max(0f, Mathf.Abs(local.x) - 1f), dz = Mathf.Max(0f, Mathf.Abs(local.z) - 0.3f);
                return dx * dx + dz * dz <= distancia * distancia;
            }
            return false;
        }

        /// <summary>
        /// As camas da área do refúgio menos a de renascer de cada jogador (para cada dono, a última cama dele na lista, a mesma
        /// regra do <see cref="CamaDe"/>): a cama de um jogador nunca é dada a um morador, e a segunda cama dele vira de morador.
        /// A lista é limpa antes.
        /// </summary>
        public static void CamasDosMoradores(List<Construcao> saida)
        {
            if (saida == null) return;
            saida.Clear();
            var l = ListaPronta;
            if (l == null || !NucleoDoRefugio(out var n)) return;
            for (int i = 0; i < l.Count; i++)
            {
                var c = l[i];
                if (c.tipo != Item.Cama || !NaArea(n, c.pos)) continue;
                bool outraDepois = false;
                for (int j = i + 1; j < l.Count && !outraDepois; j++)
                    outraDepois = l[j].tipo == Item.Cama && l[j].dono == c.dono;
                if (outraDepois) saida.Add(c);   // (a última do dono é a de renascer dele)
            }
        }

        /// <summary>
        /// Só no anfitrião: colhe a horta pronta (24 h desde que foi plantada ou colhida): o tempo dela volta a zero, e
        /// <paramref name="quantos"/> diz quantas latas de milho ela deu (quem chama entrega: o jogador, ou o M8 no depósito).
        /// Falso: não é uma horta, não está pronta, ou não é o anfitrião.
        /// </summary>
        public static bool ColherAHorta(ushort id, out int quantos)
        {
            quantos = 0;
            var m = Instancia;
            if (m == null || !m.IsSpawned || !m.IsServer) return false;
            int k = m.Indice(id);
            if (k < 0) return false;
            var c = m._lista[k];
            float agora = Sobreviventes.RegrasDaParteB.HorasAgora;
            if (c.tipo != Item.Horta || agora - c.valor < HorasDaHorta) return false;
            c.valor = agora;
            m._lista[k] = c;
            quantos = MilhoDaHorta;
            return true;
        }

        // a linha do refúgio no E do núcleo: guardada, refeita só quando os números mudam (a lista do E é montada a cada quadro)
        static string _textoDoRefugio;
        static int _chaveDoTextoDoRefugio = int.MinValue;

        /// <summary>
        /// A linha do E do núcleo do refúgio: "Refúgio: 4 de 8 moradores (nível 3)" (null: este núcleo não é o do refúgio, ou o
        /// recrutamento ainda não pôs a <c>Lotacao</c>).
        /// </summary>
        public static string TextoDoRefugio(Construcao nucleo)
        {
            var lotacao = Sobreviventes.GanchosDoRefugio.Lotacao;
            if (lotacao == null || nucleo.tipo != Item.NucleoDaBase || !NucleoDoRefugio(out var n) || n.id != nucleo.id) return null;
            var (moradores, limite) = lotacao();
            int nivel = NivelDoNucleo(nucleo);
            int chave = (Mathf.Clamp(moradores, 0, 999) * 1000 + Mathf.Clamp(limite, 0, 999)) * 10 + nivel;
            if (_textoDoRefugio == null || chave != _chaveDoTextoDoRefugio)
            {
                _chaveDoTextoDoRefugio = chave;
                _textoDoRefugio = $"Refúgio: {moradores} de {limite} {(limite == 1 ? "morador" : "moradores")} (nível {nivel})";
            }
            return _textoDoRefugio;
        }

        /// <summary>
        /// A caixa do <see cref="Cabe"/>: para a torre, só o pé dela (os postes e a escada, de 0,3 m a 2,5 m do chão; a caixa
        /// inteira, de 4,3 m, batia em galho, telhado e poste e quase nunca cabia); para as outras, a malha inteira.
        /// </summary>
        static Bounds CaixaDeCaber(Item tipo, Mesh malha)
        {
            if (tipo != Item.TorreDeVigia) return malha.bounds;
            float frente = MeioDoDegrau(1) + PisoDoDegrau * 0.5f, atras = -(PosteDaTorre + 0.125f);
            return new Bounds(new Vector3(0f, 1.4f, (frente + atras) * 0.5f), new Vector3(2.2f, 2.4f, frente - atras));
        }

        // ------------------------------------------------------------------ montar (no cliente e no anfitrião)

        readonly Dictionary<int, string> _motivosDoRefugio = new Dictionary<int, string>();

        /// <summary>
        /// Por que o kit do refúgio não monta aqui (null: monta): fora da área de um núcleo, o núcleo num nível baixo ou a base
        /// já com o máximo do tipo. O mesmo no fantasma (vermelho, com o porquê) e no anfitrião. Os textos ficam guardados (o
        /// fantasma pergunta a cada quadro).
        /// </summary>
        string PodeMontarDoRefugio(Item tipo, Vector3 ponto)
        {
            int achado = -1;
            for (int i = 0; i < _lista.Count; i++)
                if (_lista[i].tipo == Item.NucleoDaBase && NaArea(_lista[i], ponto)) { achado = i; break; }
            if (achado < 0) return "Fora da área de um núcleo da base (monte o núcleo primeiro)";
            var nucleo = _lista[achado];
            int nivel = NivelDoNucleo(nucleo), minimo = NivelMinimo(tipo);
            if (nivel < minimo)
                return Motivo((int)tipo * 10 + nivel, $"Precisa do núcleo no nível {minimo} (este está no {nivel})");
            int tem = 0, maximo = MaximoPorBase(tipo);
            for (int i = 0; i < _lista.Count; i++)
                if (_lista[i].tipo == tipo && NaArea(nucleo, _lista[i].pos)) tem++;
            if (tem >= maximo) return Motivo((int)tipo * 10 + 9, $"Esta base já tem {Itens.ComNumero(tipo, maximo)}");
            return null;
        }

        string Motivo(int chave, string texto)
        {
            if (!_motivosDoRefugio.TryGetValue(chave, out var s)) _motivosDoRefugio[chave] = s = texto;
            return s;
        }

        /// <summary>O valor com que o kit do refúgio nasce: a horta, a hora em que foi plantada; o resto, 0.</summary>
        static float ValorInicialDoRefugio(Item tipo) => tipo == Item.Horta ? Sobreviventes.RegrasDaParteB.HorasAgora : 0f;

        /// <summary>O vao do próximo depósito: 1 + o maior dos que existem (no mínimo 1); passando de 999, o menor livre.</summary>
        ulong ProximoDeposito()
        {
            ulong maior = 0;
            for (int i = 0; i < _lista.Count; i++)
                if (_lista[i].tipo == Item.Deposito && VaoValido(_lista[i].vao) && _lista[i].vao > maior) maior = _lista[i].vao;
            if (maior + 1 < 1000) return maior + 1;
            for (ulong v = 1; v < 1000; v++)
            {
                bool usado = false;
                for (int i = 0; i < _lista.Count && !usado; i++) usado = _lista[i].tipo == Item.Deposito && _lista[i].vao == v;
                if (!usado) return v;
            }
            return 0;
        }

        /// <summary>No anfitrião, logo depois que o kit do refúgio entra na lista (o MontarRpc): o vao do depósito e o log.</summary>
        void DepoisDeMontarDoRefugio(int k)
        {
            if (k < 0 || k >= _lista.Count) return;
            var c = _lista[k];
            if (c.tipo == Item.Deposito)
            {
                c.vao = ProximoDeposito();
                _lista[k] = c;
            }
            int nivel = 0;
            for (int i = 0; i < _lista.Count; i++)
                if (_lista[i].tipo == Item.NucleoDaBase && NaArea(_lista[i], c.pos)) { nivel = NivelDoNucleo(_lista[i]); break; }
            Debug.Log($"[Refúgio] Montado: {Itens.Nome(c.tipo)}{(c.tipo == Item.Deposito ? $" (vao {c.vao})" : "")} no núcleo nível {nivel}.");
        }

        // a luz e o som de cada gerador montado (nesta máquina), pelo id da construção
        struct PecasDoGerador
        {
            public GameObject objeto;
            public Light luz;
            public AudioSource som;
        }
        readonly Dictionary<ushort, PecasDoGerador> _geradores = new Dictionary<ushort, PecasDoGerador>();
        static bool _avisouSemSomDoGerador;

        /// <summary>
        /// O objeto montado (do <see cref="Montar"/>): os colisores compostos, o NavMeshObstacle (a bancada, o depósito, os
        /// postes da torre e o gerador cortam o NavMesh) e, no gerador, a lâmpada do poste (a Light, apagada) e o som do motor.
        /// </summary>
        void MontarDoRefugio(GameObject go, Construcao c, BoxCollider col)
        {
            ColisoresDoRefugio(c.tipo, go, col);
            switch (c.tipo)
            {
                case Item.BancadaDeConserto:
                case Item.Deposito:
                case Item.Gerador:
                    Obstaculo(go, col.center, col.size + new Vector3(0.1f, 0f, 0.1f));
                    break;
                case Item.TorreDeVigia:
                    foreach (float x in new[] { -PosteDaTorre, PosteDaTorre })
                        foreach (float z in new[] { -PosteDaTorre, PosteDaTorre })
                        {
                            var poste = new GameObject("Poste");
                            poste.transform.SetParent(go.transform, false);
                            poste.transform.localPosition = new Vector3(x, 0f, z);
                            Obstaculo(poste, new Vector3(0f, 1f, 0f), new Vector3(0.35f, 2f, 0.35f));
                        }
                    break;
            }
            if (c.tipo != Item.Gerador) return;
            var lampada = new GameObject("Lampada");
            lampada.transform.SetParent(go.transform, false);
            lampada.transform.localPosition = LugarDaLampada + Vector3.down * 0.12f;
            var luz = lampada.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.range = 20f;
            luz.intensity = 2.5f;
            luz.color = new Color(1f, 0.92f, 0.75f);
            luz.shadows = LightShadows.None;
            luz.enabled = false;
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
            if (som.clip == null && !_avisouSemSomDoGerador)
            {
                _avisouSemSomDoGerador = true;
                Debug.LogWarning("[Refúgio] Sem o som do motor (SonsGravados Carro/motor_a_2_): o gerador fica mudo.");
            }
            _geradores[c.id] = new PecasDoGerador { objeto = go, luz = luz, som = som };
        }

        static void Obstaculo(GameObject go, Vector3 centro, Vector3 tamanho)
        {
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box;
            o.center = centro;
            o.size = tamanho;
            o.carving = true;
            o.carveOnlyStationary = false;
        }

        // ------------------------------------------------------------------ a cada quadro

        float _proximoTiqueDoRefugio, _proximoBarulhoDoGerador;
        bool _roupasConferidas;

        /// <summary>
        /// Do <c>Update</c>: em todas as máquinas, a luz e o som de cada gerador e a malha de cada horta (pelo estágio); só no
        /// anfitrião, a cada 1 s, o combustível do gerador, o barulho dele e o relógio que voltou (a horta).
        /// </summary>
        void RefugioAgora()
        {
            if (!_roupasConferidas) ConferirAsRoupas();
            if (!IsSpawned) return;
            bool escuro = Sobreviventes.RegrasDaParteB.Escuro;
            float agora = Sobreviventes.RegrasDaParteB.HorasAgora;
            for (int i = 0; i < _lista.Count; i++)
            {
                var c = _lista[i];
                if (c.tipo == Item.Gerador)
                {
                    if (!_geradores.TryGetValue(c.id, out var g) || g.objeto == null || g.luz == null) continue;
                    bool ligado = Ligado(c);
                    if (g.luz.enabled != (ligado && escuro)) g.luz.enabled = ligado && escuro;
                    if (g.som != null && g.som.clip != null)
                    {
                        if (ligado && !g.som.isPlaying) g.som.Play();
                        else if (!ligado && g.som.isPlaying) g.som.Stop();
                    }
                }
                else if (c.tipo == Item.Horta && _objetos.TryGetValue(c.id, out var o) && o != null && o.TryGetComponent<MeshFilter>(out var mf))
                {
                    float horas = agora - c.valor;
                    var malha = MalhaDoRefugio(Item.Horta, horas < 8f ? 0 : horas < HorasDaHorta ? 1 : 2);
                    if (mf.sharedMesh != malha) mf.sharedMesh = malha;
                }
            }
            if (!IsServer || Time.time < _proximoTiqueDoRefugio) return;
            const float passo = 1f;
            _proximoTiqueDoRefugio = Time.time + passo;
            bool barulho = Time.time >= _proximoBarulhoDoGerador;
            bool algumLigado = false;
            for (int i = 0; i < _lista.Count; i++)
            {
                var c = _lista[i];
                if (c.tipo == Item.Horta && c.valor > agora + 1f)
                {
                    // (o relógio voltou: outro save carregado, ou o F1) a horta não fica esperando o futuro
                    c.valor = agora;
                    _lista[i] = c;
                    continue;
                }
                if (c.tipo != Item.Gerador || (c.extra & BitLigado) == 0) continue;
                if (c.largura <= 0f)
                {
                    SemCombustivel(i, c);
                    continue;
                }
                algumLigado = true;
                if (barulho) ZombieManager.Barulho(c.pos + Vector3.up * 0.5f, null, RaioDoBarulho);
                if (!escuro) continue;   // (de dia, ligado, a luz não acende e ele não gasta)
                c.largura = Mathf.Max(0f, c.largura - LitrosPorHora * World.CicloDoDia.HorasPorSegundo * passo);
                if (c.largura <= 0f) SemCombustivel(i, c);
                else _lista[i] = c;
            }
            if (barulho && algumLigado) _proximoBarulhoDoGerador = Time.time + SegundosDoBarulho;
        }

        void SemCombustivel(int k, Construcao c)
        {
            c.largura = 0f;
            c.extra = (byte)(c.extra & ~BitLigado);
            _lista[k] = c;
            Debug.Log("[Refúgio] O gerador ficou sem combustível.");
        }

        // (uma vez) as roupas (do 160 em diante) não podem chegar nos números dos kits do refúgio (241 a 246)
        void ConferirAsRoupas()
        {
            _roupasConferidas = true;
            // (16/12/2026: depois dos kits vêm as varas de pesca, do 240 ao 237)
            if ((int)Item.PrimeiraRoupa + Itens.QuantasRoupas - 1 >= (int)Item.VaraMistica)
                Debug.LogError("[Refúgio] As roupas encostaram nas varas de pesca e nos kits do refúgio (Itens.cs): mude-os de lugar.");
        }

        // ------------------------------------------------------------------ a lista do E (ConstrucaoNaMira)

        static readonly string[] _desmontarDoRefugio = new string[6], _desmontandoDoRefugio = new string[6];
        static int NoRefugio(Item tipo) => Mathf.Clamp((int)tipo - (int)Item.Gerador, 0, 5);

        /// <summary>"Desmontar a bancada de conserto" (guardado).</summary>
        static string DesmontarDoRefugio(Item tipo) =>
            _desmontarDoRefugio[NoRefugio(tipo)] ??= $"Desmontar {Itens.NomeComArtigo(tipo)}";

        /// <summary>"Desmontando a bancada de conserto" (guardado; o texto do segurar).</summary>
        internal static string DesmontandoDoRefugio(Item tipo) =>
            _desmontandoDoRefugio[NoRefugio(tipo)] ??= $"Desmontando {Itens.NomeComArtigo(tipo)}";

        const string PegueAArma = "Pegue na mão a arma a consertar", ArmaBoa = "Esta arma já está boa",
                     ArmaQuebrada = "Quebrada demais: não tem conserto", SubaPelaEscada = "Suba pela escada da frente",
                     PrecisaDeAtadura = "Precisa de 1 atadura", SemFerimentos = "Você não tem ferimentos para tratar",
                     Colher = "Colher (3 latas de milho)", TanqueCheio = "O tanque do gerador está cheio (20 L)",
                     LigarOGerador = "Ligar o gerador", DesligarOGerador = "Desligar o gerador";
        static readonly string ConsertarNaBancada = $"Consertar a arma da mão ({SucatasDoConserto} sucatas: −{ConsertoDaBancada} de desgaste)";
        static readonly string TratarSemLuz = "Tratar os ferimentos (1 atadura: +35 de vida)", TratarComLuz = "Tratar os ferimentos (1 atadura: +50 de vida)";

        /// <summary>A arma que a bancada conserta: a de fogo e a branca (menos a tocha, cujo desgaste é o fogo).</summary>
        static bool ConsertaNaBancada(Item i) => Itens.EhArma(i) || (Itens.EhBranca(i) && i != Item.Tocha);

        // o número com a vírgula ("12,5")
        static string ComVirgula(float v) => v.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');

        /// <summary>
        /// As opções de cada construção do refúgio na lista do E (a mais usada primeiro e, por último, o desmontar segurando).
        /// As linhas com o porquê ficam com o id <see cref="ConstrucaoNaMira.Aviso"/> (o E nelas não faz nada).
        /// </summary>
        internal void OpcoesDoRefugio(Construcao c, ConstrucaoNaMira dono, ArmaJogador quem, List<OpcaoDoE> lista)
        {
            var inv = quem != null ? quem.Inventario : null;
            if (inv == null) return;
            switch (c.tipo)
            {
                case Item.BancadaDeConserto:
                {
                    var arma = Item.Nada;
                    int desgaste = 0;
                    ushort naMao = inv.IdNaMao;
                    if (naMao != 0 && inv.Achar(naMao, out var it)) { arma = it.item; desgaste = it.desgaste; }
                    if (!ConsertaNaBancada(arma)) Aviso(lista, dono, PegueAArma);
                    else if (desgaste >= 100) Aviso(lista, dono, ArmaQuebrada);
                    else if (desgaste <= PisoDoConserto) Aviso(lista, dono, ArmaBoa);
                    else
                    {
                        int tem = inv.Quantos(Item.Sucata);
                        if (tem >= SucatasDoConserto) lista.Add(new OpcaoDoE { texto = ConsertarNaBancada, dono = dono, id = OpcaoDoRefugio });
                        else
                            lista.Add(new OpcaoDoE
                            {
                                texto = dono.Guardado(ConstrucaoNaMira.VagaPrincipal, tem)
                                        ?? dono.Guardar(ConstrucaoNaMira.VagaPrincipal, tem, $"Consertar: {Itens.ComNumero(Item.Sucata, SucatasDoConserto)} (você tem {tem})"),
                                pronto = true, dono = dono, id = OpcaoDoRefugio,
                            });
                    }
                    break;
                }
                case Item.Deposito:
                {
                    int n = ItensNoDeposito(c);
                    lista.Add(new OpcaoDoE
                    {
                        texto = dono.Guardado(ConstrucaoNaMira.VagaPrincipal, n)
                                ?? dono.Guardar(ConstrucaoNaMira.VagaPrincipal, n, "Abrir o depósito" + (n == 0 ? " (vazio)" : n == 1 ? " (1 item)" : $" ({n} itens)")),
                        dono = dono, id = OpcaoDoRefugio,
                    });
                    break;
                }
                case Item.Horta:
                {
                    float falta = HorasDaHorta - (Sobreviventes.RegrasDaParteB.HorasAgora - c.valor);
                    if (falta <= 0f) lista.Add(new OpcaoDoE { texto = Colher, dono = dono, id = OpcaoDoRefugio });
                    else
                    {
                        int h = Mathf.Max(1, Mathf.CeilToInt(falta));
                        lista.Add(new OpcaoDoE
                        {
                            texto = dono.Guardado(ConstrucaoNaMira.VagaDoAviso, h) ?? dono.Guardar(ConstrucaoNaMira.VagaDoAviso, h, $"A horta cresce: pronta em {h} h"),
                            pronto = true, dono = dono, id = ConstrucaoNaMira.Aviso,
                        });
                    }
                    break;
                }
                case Item.Enfermaria:
                {
                    var vida = quem.rede != null ? quem.rede.Vida : null;
                    float espera = IsServer ? EsperaDaEnfermaria(ChaveDe(inv, inv.OwnerClientId)) : 0f;
                    if (vida != null && vida.Vida.Value >= vida.vidaMaxima - 0.5f) Aviso(lista, dono, SemFerimentos);
                    else if (inv.Quantos(Item.Atadura) < 1) Aviso(lista, dono, PrecisaDeAtadura);
                    else if (espera > 0f)
                    {
                        int h = Mathf.Max(1, Mathf.CeilToInt(espera));
                        lista.Add(new OpcaoDoE
                        {
                            texto = dono.Guardado(ConstrucaoNaMira.VagaDoAviso, h) ?? dono.Guardar(ConstrucaoNaMira.VagaDoAviso, h, $"A enfermaria fica pronta para você em {h} h"),
                            pronto = true, dono = dono, id = ConstrucaoNaMira.Aviso,
                        });
                    }
                    else lista.Add(new OpcaoDoE { texto = GeradorLigado() ? TratarComLuz : TratarSemLuz, segurar = 3f, dono = dono, id = OpcaoTratar });
                    break;
                }
                case Item.TorreDeVigia:
                    Aviso(lista, dono, SubaPelaEscada);
                    break;
                case Item.Gerador:
                {
                    int decimos = Mathf.RoundToInt(c.largura * 10f);
                    bool temGalao = GalaoComGasolina(inv, out _);
                    if (c.largura >= LitrosDoGerador - 0.05f) Aviso(lista, dono, TanqueCheio);
                    else if (temGalao)
                        lista.Add(new OpcaoDoE
                        {
                            texto = dono.Guardado(ConstrucaoNaMira.VagaPrincipal, decimos)
                                    ?? dono.Guardar(ConstrucaoNaMira.VagaPrincipal, decimos, $"Abastecer ({ComVirgula(decimos / 10f)}/20 L)"),
                            dono = dono, id = OpcaoDoRefugio,
                        });
                    else
                        lista.Add(new OpcaoDoE
                        {
                            texto = dono.Guardado(ConstrucaoNaMira.VagaDoAviso, decimos)
                                    ?? dono.Guardar(ConstrucaoNaMira.VagaDoAviso, decimos, $"Gerador com {ComVirgula(decimos / 10f)}/20 L (abasteça com um galão de gasolina)"),
                            pronto = true, dono = dono, id = ConstrucaoNaMira.Aviso,
                        });
                    bool ligado = (c.extra & BitLigado) != 0;
                    if (ligado || c.largura > 0f) lista.Add(new OpcaoDoE { texto = ligado ? DesligarOGerador : LigarOGerador, dono = dono, id = OpcaoLigar });
                    break;
                }
            }
            lista.Add(new OpcaoDoE { texto = DesmontarDoRefugio(c.tipo), segurar = SegundosDeDesmontarABase, dono = dono, id = ConstrucaoNaMira.OpcaoDesmontarABase });
        }

        static void Aviso(List<OpcaoDoE> lista, ConstrucaoNaMira dono, string texto) =>
            lista.Add(new OpcaoDoE { texto = texto, pronto = true, dono = dono, id = ConstrucaoNaMira.Aviso });

        // quantos itens o depósito guarda (sem o foreach da NetworkList, que cria lixo: a lista do E é montada a cada quadro)
        static int ItensNoDeposito(Construcao c)
        {
            var e = World.EstantesDoBunker.Instancia;
            if (e == null || !e.IsSpawned || !VaoValido(c.vao)) return 0;
            int estante = BaseDosDepositos + (int)c.vao, n = 0;
            var g = e.Guardados;
            for (int i = 0; i < g.Count; i++)
                if (g[i].estante == estante) n++;
            return n;
        }

        // o galão com gasolina da mochila (o mais cheio)
        static bool GalaoComGasolina(InventarioJogador inv, out ItemNaMochila galao)
        {
            galao = default;
            float melhor = 0f;
            var m = inv.Mochila;
            for (int i = 0; i < m.Count; i++)
            {
                var it = m[i];
                if (it.item != Item.Galao || it.desgaste >= 100) continue;
                float l = InventarioJogador.LitrosDe(it);
                if (l > melhor) { melhor = l; galao = it; }
            }
            return melhor > 0.01f;
        }

        /// <summary>O jogador local escolheu a opção (do <c>UsarOpcao</c>): o depósito abre aqui mesmo; o resto vai ao anfitrião.</summary>
        internal void UsarOpcaoDoRefugio(Construcao c, ArmaJogador quem, int opcao)
        {
            if (quem == null) return;
            if (c.tipo == Item.Deposito)
            {
                if (opcao != OpcaoDoRefugio) return;
                if (!VaoValido(c.vao))
                {
                    InventarioJogador.AvisoLocal("O depósito ainda está sendo montado");
                    return;
                }
                quem.GetComponent<TelaDoInventario>()?.AbrirEstante(BaseDosDepositos + (int)c.vao);
                return;
            }
            if (opcao == OpcaoDoRefugio || opcao == OpcaoLigar) RefugioRpc(c.id, (byte)opcao);
        }

        /// <summary>O jogador local segurou o E (do <c>SeguradoOpcao</c>): tratar os ferimentos na enfermaria.</summary>
        internal void SeguradoOpcaoDoRefugio(Construcao c, ArmaJogador quem, int opcao)
        {
            if (quem == null || c.tipo != Item.Enfermaria || opcao != OpcaoTratar) return;
            RefugioRpc(c.id, (byte)opcao);
        }

        /// <summary>O texto de quem segura o E numa opção do refúgio (null: nenhum).</summary>
        public static string SegurandoNoRefugio(int opcao) => opcao == OpcaoTratar ? "Tratando os ferimentos" : null;

        // ------------------------------------------------------------------ no anfitrião

        // a enfermaria: quando cada personagem (a chave dele) foi tratado por último (horas absolutas; só na memória: ao carregar
        // o save, todos podem de novo)
        readonly Dictionary<ulong, float> _tratadoEm = new Dictionary<ulong, float>();

        // quantas horas faltam para o personagem poder tratar de novo (0: pode). O relógio que voltou libera.
        float EsperaDaEnfermaria(ulong chave)
        {
            if (!_tratadoEm.TryGetValue(chave, out float quando)) return 0f;
            float passou = Sobreviventes.RegrasDaParteB.HorasAgora - quando;
            return passou < 0f ? 0f : Mathf.Max(0f, HorasDaEnfermaria - passou);
        }

        static string NomeDe(InventarioJogador inv)
        {
            var j = inv != null ? inv.GetComponent<JogadorRede>() : null;
            string nome = j != null ? j.Aparencia.Value.nome.ToString() : null;
            return string.IsNullOrWhiteSpace(nome) ? $"jogador {(inv != null ? inv.OwnerClientId : 0)}" : nome;
        }

        [Rpc(SendTo.Server)]
        void RefugioRpc(ushort id, byte opcao, RpcParams parametros = default)
        {
            ulong cliente = parametros.Receive.SenderClientId;
            var inv = InventarioDe(NetworkManager, cliente);
            int k = Indice(id);
            if (inv == null || k < 0) return;
            var c = _lista[k];
            if (!Itens.EhDoRefugio(c.tipo) || (inv.transform.position - c.pos).sqrMagnitude > AlcanceDoRefugio * AlcanceDoRefugio) return;
            switch (c.tipo)
            {
                case Item.BancadaDeConserto when opcao == OpcaoDoRefugio:
                    ConsertarNaBancadaNoAnfitriao(inv);
                    break;
                case Item.Horta when opcao == OpcaoDoRefugio:
                    ColherNoAnfitriao(inv, c);
                    break;
                case Item.Enfermaria when opcao == OpcaoTratar:
                    TratarNoAnfitriao(inv, cliente);
                    break;
                case Item.Gerador when opcao == OpcaoDoRefugio:
                    AbastecerNoAnfitriao(inv, k, c);
                    break;
                case Item.Gerador when opcao == OpcaoLigar:
                    if ((c.extra & BitLigado) != 0)
                    {
                        c.extra = (byte)(c.extra & ~BitLigado);
                        inv.AvisarDono("Gerador desligado");
                    }
                    else if (c.largura <= 0f)
                    {
                        inv.AvisarDono("O gerador está sem combustível: abasteça com um galão de gasolina");
                        return;
                    }
                    else
                    {
                        c.extra |= BitLigado;
                        inv.AvisarDono("Gerador ligado: a luz acende no escuro, e o motor faz barulho");
                    }
                    _lista[k] = c;
                    Debug.Log($"[Refúgio] Gerador {((c.extra & BitLigado) != 0 ? "ligado" : "desligado")} por {NomeDe(inv)} ({ComVirgula(c.largura)} L).");
                    break;
            }
        }

        // a bancada: a arma da mão, de mais de 20% a menos de 100% de desgaste, perde 30 (até 20) por 2 sucatas
        void ConsertarNaBancadaNoAnfitriao(InventarioJogador inv)
        {
            ushort naMao = inv.IdNaMao;
            if (naMao == 0 || !inv.Achar(naMao, out var it) || !ConsertaNaBancada(it.item))
            {
                inv.AvisarDono(PegueAArma);
                return;
            }
            if (it.desgaste >= 100) { inv.AvisarDono(ArmaQuebrada); return; }
            if (it.desgaste <= PisoDoConserto) { inv.AvisarDono(ArmaBoa); return; }
            if (!inv.GastarItem(Item.Sucata, SucatasDoConserto))
            {
                inv.AvisarDono($"Precisa de {Itens.ComNumero(Item.Sucata, SucatasDoConserto)} (você tem {inv.Quantos(Item.Sucata)})");
                return;
            }
            // (as sucatas saíram: a arma pode ter mudado de lugar na lista)
            int j = NaMochila(inv, naMao);
            if (j < 0) return;
            it = inv.Mochila[j];
            int antes = it.desgaste, depois = Mathf.Max(PisoDoConserto, antes - ConsertoDaBancada);
            it.desgaste = (byte)depois;
            inv.Mochila[j] = it;
            inv.AvisarDono($"Conserto feito: {Itens.NomeComArtigo(it.item)}, de {antes}% para {depois}% de desgaste");
            Debug.Log($"[Refúgio] Bancada: {Itens.Nome(it.item)} {antes}% → {depois}%.");
        }

        static int NaMochila(InventarioJogador inv, ushort id)
        {
            var m = inv.Mochila;
            for (int i = 0; i < m.Count; i++)
                if (m[i].id == id) return i;
            return -1;
        }

        // a horta pronta: 3 latas de milho para quem colheu (o que não cabe cai aos pés)
        void ColherNoAnfitriao(InventarioJogador inv, Construcao c)
        {
            float falta = HorasDaHorta - (Sobreviventes.RegrasDaParteB.HorasAgora - c.valor);
            if (falta > 0f)
            {
                inv.AvisarDono($"A horta cresce: pronta em {Mathf.Max(1, Mathf.CeilToInt(falta))} h");
                return;
            }
            if (!ColherAHorta(c.id, out int n) || n <= 0) return;
            inv.EntregarItem(Item.Milho, n);
            inv.AvisarDono($"A horta deu milho ({Itens.ComNumero(Item.Milho, n)})");
            Debug.Log($"[Refúgio] Horta colhida ({Itens.ComNumero(Item.Milho, n)}) por {NomeDe(inv)}.");
        }

        // a enfermaria: 1 atadura, +35 de vida (+50 com o gerador ligado), uma vez a cada 6 h do jogo por personagem
        void TratarNoAnfitriao(InventarioJogador inv, ulong cliente)
        {
            var vida = inv.GetComponent<VidaJogador>();
            if (vida == null || vida.Caido.Value) return;
            if (vida.Vida.Value >= vida.vidaMaxima - 0.5f)
            {
                inv.AvisarDono(SemFerimentos);
                return;
            }
            ulong chave = ChaveDe(inv, cliente);
            float espera = EsperaDaEnfermaria(chave);
            if (espera > 0f)
            {
                inv.AvisarDono($"A enfermaria fica pronta para você em {Mathf.Max(1, Mathf.CeilToInt(espera))} h");
                return;
            }
            if (!inv.GastarItem(Item.Atadura, 1))
            {
                inv.AvisarDono(PrecisaDeAtadura);
                return;
            }
            float cura = GeradorLigado() ? 50f : 35f;
            vida.Curar(cura);
            _tratadoEm[chave] = Sobreviventes.RegrasDaParteB.HorasAgora;
            inv.AvisarDono($"Ferimentos tratados: +{cura:0} de vida (1 atadura)");
            Debug.Log($"[Refúgio] Enfermaria: +{cura:0} de vida para {NomeDe(inv)} (1 atadura).");
        }

        // o gerador: a gasolina do galão mais cheio da mochila, até 20 L (o galão avisa quanto saiu e quanto sobrou)
        void AbastecerNoAnfitriao(InventarioJogador inv, int k, Construcao c)
        {
            if (c.largura >= LitrosDoGerador - 0.05f)
            {
                inv.AvisarDono(TanqueCheio);
                return;
            }
            if (!GalaoComGasolina(inv, out var galao))
            {
                inv.AvisarDono("Precisa de um galão com gasolina");
                return;
            }
            float poe = Mathf.Min(InventarioJogador.LitrosDe(galao), LitrosDoGerador - c.largura);
            if (poe <= 0.01f) return;
            inv.TirarDoGalao(galao.id, poe);
            c.largura = Mathf.Min(LitrosDoGerador, c.largura + poe);
            _lista[k] = c;
            // (o começo é o do projeto, "[Refúgio] Gerador abastecido: 10,0 L.", que o teste C7.10 procura; o tanque vem depois)
            Debug.Log($"[Refúgio] Gerador abastecido: {ComVirgula(poe)} L. O tanque ficou com {ComVirgula(c.largura)} L.");
        }

        /// <summary>
        /// No anfitrião, antes de desmontar (o <c>DesmontarDaBaseRpc</c>): o depósito com algo guardado não sai (o aviso e o
        /// log); o gerador com combustível sai, e o combustível se perde (o aviso).
        /// </summary>
        bool PodeDesmontarDoRefugio(Construcao c, InventarioJogador inv)
        {
            if (c.tipo == Item.Deposito)
            {
                int n = ItensNoDeposito(c);
                if (n > 0)
                {
                    inv.AvisarDono("Esvazie o depósito antes de desmontar.");
                    Debug.Log($"[Refúgio] Desmontar recusado: o depósito (vao {c.vao}) tem {n} {(n == 1 ? "item" : "itens")}.");
                    return false;
                }
            }
            if (c.tipo == Item.Gerador && c.largura > 0.05f) inv.AvisarDono("O combustível do gerador se perdeu.");
            Debug.Log($"[Refúgio] Desmontado: {Itens.Nome(c.tipo)} por {NomeDe(inv)}.");
            return true;
        }

        // ------------------------------------------------------------------ a torre (para os recrutados, M8)

        /// <summary>Onde fica o pé da escada da torre (no chão, na frente do primeiro degrau), olhando para a torre.</summary>
        public static Pose PeDaEscadaDaTorre(Construcao torre)
        {
            var rot = Quaternion.Euler(0f, torre.giro, 0f);
            return new Pose(torre.pos + rot * new Vector3(0f, 0f, MeioDoDegrau(1) + PisoDoDegrau + 0.4f), rot * Quaternion.Euler(0f, 180f, 0f));
        }

        /// <summary>O meio da plataforma da torre (o piso dela), olhando para a frente da torre.</summary>
        public static Pose PlataformaDaTorre(Construcao torre)
        {
            var rot = Quaternion.Euler(0f, torre.giro, 0f);
            return new Pose(torre.pos + rot * new Vector3(0f, AlturaDaPlataforma, 0f), rot);
        }

        // ------------------------------------------------------------------ o F1 (MenuDoDesenvolvedor.Refugio.Construcoes.cs)

        /// <summary>
        /// F1, no anfitrião: um núcleo da base no nível <paramref name="nivel"/> no ponto (no chão abaixo dele) ou, se já há um
        /// núcleo a até 50 m, só o nível dele muda. Devolve o aviso.
        /// </summary>
        internal string TesteDoNucleo(Vector3 ponto, float giro, int nivel, ulong dono)
        {
            if (!IsServer || !IsSpawned) return "Só o anfitrião, com o mundo pronto";
            nivel = Mathf.Clamp(nivel, 1, NivelMaximoDoNucleo);
            for (int i = 0; i < _lista.Count; i++)
            {
                var c = _lista[i];
                if (c.tipo != Item.NucleoDaBase || (c.pos - ponto).sqrMagnitude > 50f * 50f) continue;
                c.valor = nivel;
                _lista[i] = c;
                return $"O núcleo a {Vector3.Distance(c.pos, ponto):0} m agora está no nível {nivel}";
            }
            if (Physics.Raycast(ponto + Vector3.up * 3f, Vector3.down, out var chao, 12f, MascaraDeMontar, QueryTriggerInteraction.Ignore))
                ponto = chao.point;
            _lista.Add(new Construcao { id = _proximoId++, tipo = Item.NucleoDaBase, pos = ponto, giro = giro, valor = nivel, dono = dono });
            return $"Núcleo da base montado no nível {nivel} (área de {RaioDoNivel(nivel):0} m)";
        }

        /// <summary>F1, no anfitrião: os geradores da área do refúgio com 10 L e ligados. Devolve quantos.</summary>
        internal int TesteDoGerador()
        {
            if (!IsServer || !IsSpawned || !NucleoDoRefugio(out var n)) return 0;
            int quantos = 0;
            for (int i = 0; i < _lista.Count; i++)
            {
                var c = _lista[i];
                if (c.tipo != Item.Gerador || !NaArea(n, c.pos)) continue;
                c.largura = 10f;
                c.extra |= BitLigado;
                _lista[i] = c;
                quantos++;
            }
            return quantos;
        }

        /// <summary>F1, no anfitrião: as hortas da área do refúgio prontas (plantadas há 48 h). Devolve quantas.</summary>
        internal int TesteDaHorta()
        {
            if (!IsServer || !IsSpawned || !NucleoDoRefugio(out var n)) return 0;
            int quantas = 0;
            float agora = Sobreviventes.RegrasDaParteB.HorasAgora;
            for (int i = 0; i < _lista.Count; i++)
            {
                var c = _lista[i];
                if (c.tipo != Item.Horta || !NaArea(n, c.pos)) continue;
                c.valor = agora - 48f;
                _lista[i] = c;
                quantas++;
            }
            return quantas;
        }
    }
}
