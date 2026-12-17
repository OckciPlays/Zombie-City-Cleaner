using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>Como um ponto da régua do lote 3 é medido (12/12/2026, a Parte C, lote 3: o R3).</summary>
    public enum ComoMedirARegua3 : byte { Parado = 0, APe = 1, DeCarro = 2 }

    /// <summary>
    /// Um ponto da régua do lote 3 (12/12/2026, a Parte C, lote 3: o R3, o projeto 14 e 18). O mesmo ponto serve à ação 236 (a
    /// régua dentro do jogo, também na build) e ao roteiro da régua do lote 1 (o parte_c\regua\pontos_lote3.cs, colado depois do
    /// roteiro.cs). Tudo no mapa; a altura dos pés é a do chão, salvo nos pontos de cima (o mirante, o mezanino).
    /// </summary>
    public sealed class PontoDaRegua3
    {
        /// <summary>O nome no log, no regua_lote3.txt e no dados.tsv do roteiro ("F1 dia", "F2", "P2"…).</summary>
        public string Id;
        /// <summary>O n das ações 161 e 238 (a tabela da seção 14: 1 F1 … 9 F9, 10 P1, 11 P2, 12 U1, 13 U2; o F3b vai com o 3).</summary>
        public int N;
        public ComoMedirARegua3 Como;
        /// <summary>A hora do relógio durante a medida (12 de dia, 22 de noite).</summary>
        public float Hora;
        /// <summary>Parado: onde fica e para onde olha (no mapa).</summary>
        public Vector2 Alvo, Olhar;
        /// <summary>A altura dos pés (no mapa); NaN: a do chão.</summary>
        public float Altura = float.NaN;
        /// <summary>A inclinação do olhar (graus, positiva para baixo).</summary>
        public float Inclinacao;
        /// <summary>Andando: os pontos do caminho (no mapa) e a velocidade (m/s).</summary>
        public List<Vector2> Caminho;
        public float Velocidade;
        /// <summary>Os Ocos a mais pela ação 9 (o F2: 40).</summary>
        public int Ocos;
        /// <summary>O U1: completa até este número de zumbis dentro do salão da casa de força.</summary>
        public int OcosNoSalao;
        /// <summary>O P2: mede na luta da arena (a ação 200; espera a fase Luta).</summary>
        public bool Evento;
        /// <summary>De onde saiu o ponto (para o log).</summary>
        public string Onde;
        /// <summary>Por que o ponto não pode ser medido (sem a Crowley Road, sem a usina no mapa); null: pode.</summary>
        public string Falhou;
        /// <summary>Os orçamentos da seção 18 (ms; −1: sem teto).</summary>
        public float TetoMediana = 16.7f, TetoP99 = 33f, TetoPior = 100f;
        public int TetoNpcs = -1, TetoZumbis = -1, TetoLuzes = -1;

        /// <summary>Os metros do caminho (0 parado).</summary>
        public float Metros
        {
            get
            {
                if (Caminho == null) return 0f;
                float m = 0f;
                for (int i = 1; i < Caminho.Count; i++) m += Vector2.Distance(Caminho[i - 1], Caminho[i]);
                return m;
            }
        }

        public string NomeDoComo => Como == ComoMedirARegua3.Parado ? "parado" : Como == ComoMedirARegua3.APe ? "a pé" : "de carro";
    }

    /// <summary>
    /// Os pontos da régua do lote 3 e o que a régua precisa ler do jogo (12/12/2026, a Parte C, lote 3: o R3, o projeto 14 e 18).
    /// Puro na montagem dos pontos (lê o desenho do forte, o quadro da cava e o da usina); os contadores (as peças por montar, os
    /// NPCs, os zumbis e as luzes perto) leem a cena. Usado pela ação 236 (abaixo) e pelo pontos_lote3.cs do roteiro.
    /// </summary>
    public static class PontosDaRegua3
    {
        /// <summary>Quanto mede cada ponto parado (s).</summary>
        public const float SegundosParado = 20f;
        /// <summary>A hora do dia e a da noite (a noite do jogo vai das 20h às 5h: CicloDoDia.CalcularNoite).</summary>
        public const float Dia = 12f, Noite = 22f;
        /// <summary>O raio dos NPCs e dos zumbis "perto" (a seção 21.4, E.10: "NPCs a 150 m") e o das luzes (m).</summary>
        public const float RaioPerto = 150f, RaioDasLuzes = 80f;
        /// <summary>A espera pelo montador vazio, o chão e o NavMesh (s), e o mínimo antes de olhar (o montador revisa a cada 0,25 s).</summary>
        public const float EsperaMaxima = 40f, EsperaMinima = 1.5f;
        /// <summary>O F4: de onde o carro sai, em metros ao sul do portão pela Crowley Road.</summary>
        public const float CarroDesde = 500f;
        /// <summary>A pé e de carro (m/s), como a régua do lote 1.</summary>
        public const float APe = 6f, DeCarro = 22f;
        /// <summary>O P2: o mirante no quadro da cava (u = +66; v = +28, a seção 11.2) e a altura do piso dele (m). (15/12/2026, o
        /// juntar da onda 2: os mesmos números do F12 e do K3b, lidos deles, para não divergirem.)</summary>
        public static readonly Vector2 Mirante = DesenhoDaArena.Mirante;
        public const float AlturaDoMirante = KitDaArena.PisoDoMirante;
        /// <summary>O U1 e o U2 no quadro da usina (u, v): o meio do salão (entre a porta e os geradores) e a sala de controle no
        /// mezanino (u 700–724, v 24,6–32,4, o piso a 5 m: a seção 12.3 e o K3b). (15/12/2026, o juntar da onda 2: as alturas
        /// partem do piso do salão do F13, <see cref="UsinaDeLakewood.PisoDoSalao"/> = o pé + 0,1 m, e não do pé.)</summary>
        public static readonly Vector2 MeioDoSalao = new Vector2(665.5f, 46f), OlharDoSalao = new Vector2(665.5f, 70f);
        public static readonly Vector2 SalaDeControle = new Vector2(712f, 28.5f), OlharDaSala = new Vector2(712f, 60f);
        public const float PisoDoMezanino = KitDaUsina.PisoDoMezanino;
        /// <summary>O U1: os zumbis no salão (a seção 14: "com 10 Ocos").</summary>
        public const int OcosDoSalao = 10;
        /// <summary>A memória: o teto da régua (MB a mais desde o começo, a seção 18).</summary>
        public const float TetoDaMemoria = 50f;

        /// <summary>Os 15 pontos, na ordem da medida: o dia do forte, a noite do forte, a cidade, a arena e a usina.</summary>
        public static List<PontoDaRegua3> Todos(ChaoDeLakewood chao)
        {
            var l = new List<PontoDaRegua3>();
            // o portão: o meio do vão e o rumo para dentro (o mesmo da ação 170 do F10a)
            var meio = LugaresNaCena.MeioDoPortao;
            float g = LugaresNaCena.GiroDoPortao;
            if (meio == Vector2.zero)
            {
                DesenhoDoLote3.PontasDoPortao(out var a, out var b);
                meio = (a + b) * 0.5f;
                var d = DesenhoDoLote3.Centro - meio;
                g = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            }
            var dentro = new Vector2(Mathf.Sin(g * Mathf.Deg2Rad), Mathf.Cos(g * Mathf.Deg2Rad));
            var foraDoPortao = meio - dentro * 6f;
            var s1 = DesenhoDoLote3.Setor(1).Centro;
            var s2 = DesenhoDoLote3.Setor(2).Centro;
            var s3 = DesenhoDoLote3.Setor(3).Centro;
            var s4 = DesenhoDoLote3.Setor(4).Centro;
            var s5 = DesenhoDoLote3.Setor(5).Centro;

            // ---- o dia do forte
            l.Add(new PontoDaRegua3
            {
                Id = "F1 dia", N = 1, Como = ComoMedirARegua3.Parado, Hora = Dia, Alvo = foraDoPortao, Olhar = meio + dentro * 40f,
                Onde = "o portão do Fort Crowley, 6 m fora, olhando para dentro (de dia)", TetoNpcs = 8, TetoLuzes = 4,
            });
            var f4 = new PontoDaRegua3
            {
                Id = "F4", N = 4, Como = ComoMedirARegua3.DeCarro, Hora = Dia, Velocidade = DeCarro, TetoMediana = -1f, TetoP99 = 40f,
                Onde = $"a Crowley Road, de {CarroDesde:0} m ao sul do portão até ele, de carro (sem física)",
            };
            var linha = chao != null ? LugaresNaCena.LinhaDaCrowleyRoad(chao) : null;
            if (linha == null || linha.Count < 2) f4.Falhou = "sem a Crowley Road no mapa";
            else
            {
                f4.Caminho = new List<Vector2>();
                for (float s = -CarroDesde; s <= 0.01f; s += 10f) f4.Caminho.Add(ChaoDeLakewood.AoLongoDaVia(linha, DesenhoDoLote3.Portao, s));
                f4.Caminho.Add(foraDoPortao);
                f4.Alvo = f4.Caminho[0];
                f4.Olhar = f4.Caminho[1];
            }
            l.Add(f4);
            // a diagonal inteira: o portão → S1 → S5 → S3 → a cerca norte (8 m antes dela, no rumo S5 → S3)
            var norte = s3;
            var rumo = (s3 - s5).normalized;
            for (int i = 0; i < 400 && DesenhoDoLote3.Dentro(norte + rumo * 2f); i++) norte += rumo * 2f;
            norte -= rumo * 8f;
            l.Add(new PontoDaRegua3
            {
                Id = "F3", N = 3, Como = ComoMedirARegua3.APe, Hora = Dia, Velocidade = APe, TetoMediana = -1f, TetoP99 = 40f,
                Caminho = new List<Vector2> { foraDoPortao, s1, s5, s3, norte }, Alvo = foraDoPortao, Olhar = s1,
                Onde = "a diagonal a pé: o portão → S1 → S5 → S3 → a cerca norte",
            });
            l.Add(new PontoDaRegua3
            {
                Id = "F3b", N = 3, Como = ComoMedirARegua3.APe, Hora = Dia, Velocidade = APe, TetoMediana = -1f, TetoP99 = 40f,
                Caminho = new List<Vector2> { s2, s5, s4 }, Alvo = s2, Olhar = s5,
                Onde = "a outra diagonal a pé: S2 → S5 → S4",
            });

            // ---- a noite do forte (os pátios cheios)
            l.Add(new PontoDaRegua3
            {
                Id = "F1 noite", N = 1, Como = ComoMedirARegua3.Parado, Hora = Noite, Alvo = foraDoPortao, Olhar = meio + dentro * 40f,
                Onde = "o portão do Fort Crowley, 6 m fora, olhando para dentro (de noite)", TetoNpcs = 8, TetoLuzes = 4,
            });
            for (int n = 1; n <= DesenhoDoLote3.QuantosSetores; n++)
            {
                var s = DesenhoDoLote3.Setor(n);
                var chegada = s.Centro + ArranjoDoForte.Chegada(n);
                l.Add(new PontoDaRegua3
                {
                    Id = $"F{n + 4}", N = n + 4, Como = ComoMedirARegua3.Parado, Hora = Noite, Alvo = chegada,
                    Olhar = (chegada - s.Centro).sqrMagnitude > 1f ? s.Centro : s.Centro + new Vector2(0f, 30f),
                    Onde = $"o centro do setor {n} ({s.Apelido}), de noite", TetoNpcs = 8, TetoZumbis = 48, TetoLuzes = 4,
                });
            }
            {
                var chegada = s5 + ArranjoDoForte.Chegada(5);
                l.Add(new PontoDaRegua3
                {
                    Id = "F2", N = 2, Como = ComoMedirARegua3.Parado, Hora = Noite, Alvo = chegada, Olhar = s5, Ocos = 40,
                    Onde = "o meio do S5, de noite, com 40 Ocos (a ação 9)", TetoNpcs = 8, TetoZumbis = 48, TetoLuzes = 4,
                });
            }

            // ---- a cidade do clã e a arena (de noite: as casas cheias; a luta)
            l.Add(new PontoDaRegua3
            {
                Id = "P1", N = 10, Como = ComoMedirARegua3.Parado, Hora = Noite,
                Alvo = LotesDaCidadeDoCla.NoMapa(LotesDaCidadeDoCla.MeioDaPraca), Olhar = LotesDaCidadeDoCla.NoMapa(new Vector2(0f, -3f)),
                Onde = "a praça da cidade do clã, olhando a rua, de noite (as casas cheias)", TetoNpcs = 14, TetoLuzes = 4,
            });
            {
                var mirante = LotesDaCidadeDoCla.NoMapa(Mirante);
                var fosso = LotesDaCidadeDoCla.NoMapa(KitDaPedreira.Arena.Centro);
                var p2 = new PontoDaRegua3
                {
                    Id = "P2", N = 11, Como = ComoMedirARegua3.Parado, Hora = Noite, Alvo = mirante, Olhar = fosso, Evento = true,
                    Onde = "o mirante (u +66; v +28 da cava, 6 m de altura), olhando o fosso, na luta (a ação 200)",
                    TetoMediana = 1000f / 55f, TetoP99 = 40f, TetoNpcs = 21, TetoZumbis = 13 + 12, TetoLuzes = 4,
                };
                if (chao != null)
                {
                    p2.Altura = chao.Altura(mirante.x, mirante.y) + AlturaDoMirante;
                    float fundo = chao.Altura(fosso.x, fosso.y);
                    p2.Inclinacao = Mathf.Atan2(p2.Altura + 1.6f - fundo, Mathf.Max(1f, Vector2.Distance(mirante, fosso))) * Mathf.Rad2Deg;
                }
                l.Add(p2);
            }

            // ---- a casa de força por dentro (o salão e a sala de controle)
            var usina = chao != null ? chao.Usina : null;
            var u1 = new PontoDaRegua3
            {
                Id = "U1", N = 12, Como = ComoMedirARegua3.Parado, Hora = Noite, OcosNoSalao = OcosDoSalao,
                Onde = "o meio do salão da casa de força, com 10 Ocos", TetoZumbis = 12, TetoLuzes = 1,
            };
            var u2 = new PontoDaRegua3
            {
                Id = "U2", N = 13, Como = ComoMedirARegua3.Parado, Hora = Noite,
                Onde = "a sala de controle no mezanino, olhando o salão", TetoZumbis = 12, TetoLuzes = 1,
            };
            if (usina == null || !usina.Tem)
            {
                u1.Falhou = u2.Falhou = "sem a usina no mapa";
            }
            else
            {
                u1.Alvo = usina.Mundo(MeioDoSalao.x, MeioDoSalao.y);
                u1.Olhar = usina.Mundo(OlharDoSalao.x, OlharDoSalao.y);
                u1.Altura = usina.PisoDoSalao;
                u2.Alvo = usina.Mundo(SalaDeControle.x, SalaDeControle.y);
                u2.Olhar = usina.Mundo(OlharDaSala.x, OlharDaSala.y);
                u2.Altura = usina.PisoDoSalao + PisoDoMezanino;
                u2.Inclinacao = 12f;
            }
            l.Add(u1);
            l.Add(u2);
            return l;
        }

        /// <summary>Os pontos de um n (0: todos; o F3 traz o F3b junto, e o F1 os dois, o dia e a noite).</summary>
        public static List<PontoDaRegua3> DoN(List<PontoDaRegua3> todos, int n)
        {
            if (n <= 0) return todos;
            var l = new List<PontoDaRegua3>();
            foreach (var p in todos) if (p.N == n) l.Add(p);
            return l;
        }

        /// <summary>Os pontos pelos nomes ("todos", ou "F1 dia,F2,P2"; sem diferença de maiúsculas e espaços).</summary>
        public static List<PontoDaRegua3> PelosNomes(List<PontoDaRegua3> todos, string nomes)
        {
            nomes = (nomes ?? "").Trim();
            if (nomes.Length == 0) return new List<PontoDaRegua3>();
            if (string.Equals(nomes, "todos", System.StringComparison.OrdinalIgnoreCase)) return todos;
            var l = new List<PontoDaRegua3>();
            foreach (var parte in nomes.Split(','))
            {
                string q = parte.Replace(" ", "").ToLowerInvariant();
                foreach (var p in todos)
                    if (p.Id.Replace(" ", "").ToLowerInvariant() == q && !l.Contains(p)) l.Add(p);
            }
            return l;
        }

        /// <summary>A altura dos pés num ponto do mapa (a do ponto, se ele tiver uma; senão o chão ou a água).</summary>
        public static float AlturaDosPes(ChaoDeLakewood chao, PontoDaRegua3 p, Vector2 noMapa)
        {
            if (p != null && !float.IsNaN(p.Altura) && (noMapa - p.Alvo).sqrMagnitude < 0.01f) return p.Altura;
            if (chao == null) return 0f;
            float h = chao.Altura(noMapa.x, noMapa.y);
            if (chao.Agua(noMapa.x, noMapa.y, out float nivel)) h = Mathf.Max(h, nivel);
            return h;
        }

        /// <summary>As peças dos lugares que alguém quer e ainda não entraram na cena (o MontadorDeLugar "vazio" é 0).</summary>
        public static int PecasPorMontar()
        {
            var ln = LugaresNaCena.Instancia;
            if (ln == null) return 0;
            int n = 0;
            foreach (var m in ln.Montadores)
                foreach (var p in m.Pecas)
                    if (p.Querida && !p.Falhou && !p.Tirada && p.Objeto == null) n++;
            return n;
        }

        /// <summary>O chão dos zumbis e o NavMesh prontos em volta do ponto (no mundo), como a régua do lote 1.</summary>
        public static bool ChaoPronto(Vector3 noMundo)
        {
            var lw = LakewoodNaCena.Instancia;
            var nav = NavMeshDoMundo.Instancia;
            return lw != null && ((IChaoDosZumbis)lw).Pronto(noMundo, 40f) && (nav == null || nav.Pronto);
        }

        /// <summary>Pronto para medir: as peças montadas, o chão e o NavMesh.</summary>
        public static bool ProntoParaMedir(Vector3 noMundo) => PecasPorMontar() == 0 && ChaoPronto(noMundo);

        /// <summary>
        /// Os NPCs vivos e os zumbis a menos de <see cref="RaioPerto"/> m, e as luzes acesas (fora o sol e as do próprio jogador)
        /// a menos de <see cref="RaioDasLuzes"/> m, e quantas delas com sombra. Os zumbis só no anfitrião (a lista do servidor).
        /// </summary>
        public static void Perto(Vector3 noMundo, Transform jogador, out int npcs, out int zumbis, out int luzes, out int comSombra)
        {
            npcs = zumbis = luzes = comSombra = 0;
            float r2 = RaioPerto * RaioPerto;
            foreach (var s in Sobrevivente.Todos)
                if (s != null && s.IsSpawned && !s.Morto && (s.transform.position - noMundo).sqrMagnitude < r2) npcs++;
            var zm = ZombieManager.Instancia;
            if (zm != null && zm.IsSpawned && zm.IsServer)
                foreach (var z in zm.Ativos)
                    if (z != null && (z.transform.position - noMundo).sqrMagnitude < r2) zumbis++;
            float l2 = RaioDasLuzes * RaioDasLuzes;
            foreach (var luz in Object.FindObjectsByType<Light>())
            {
                if (luz == null || !luz.enabled || !luz.gameObject.activeInHierarchy || luz.type == LightType.Directional || luz.intensity <= 0f) continue;
                if (jogador != null && luz.transform.IsChildOf(jogador)) continue;
                if ((luz.transform.position - noMundo).sqrMagnitude > l2) continue;
                luzes++;
                if (luz.shadows != LightShadows.None) comSombra++;
            }
        }

        /// <summary>
        /// O U1 (só no anfitrião): completa até 'quantos' zumbis dentro do salão da casa de força (contando os que já estão lá),
        /// no chão do salão, fora dos geradores e a mais de 8 m do jogador. Devolve quantos nasceram.
        /// </summary>
        public static int OcosNoSalao(ChaoDeLakewood chao, int quantos, Vector3 jogador)
        {
            var zm = ZombieManager.Instancia;
            var usina = chao != null ? chao.Usina : null;
            if (zm == null || !zm.IsSpawned || !zm.IsServer || usina == null || !usina.Tem) return 0;
            var casa = UsinaDeLakewood.CasaDeForca;
            int ja = 0;
            foreach (var z in zm.Ativos)
            {
                if (z == null) continue;
                var m = OrigemDeLakewood.NoMapa(z.transform.position);
                var uv = usina.Local(m.x, m.z);
                if (casa.Contains(uv)) ja++;
            }
            int postos = 0;
            float[] us = { 606f, 622f, 638f, 655f, 676f, 694f, 712f, 726f };
            float[] vs = { 40f, 46f, 70f, 76f };
            for (int j = 0; j < vs.Length && ja + postos < quantos; j++)
                for (int i = 0; i < us.Length && ja + postos < quantos; i++)
                {
                    var noMapa = usina.Mundo(us[(i + j * 3) % us.Length], vs[j]);
                    var p = OrigemDeLakewood.NoMundo(new Vector3(noMapa.x, usina.PisoDoSalao, noMapa.y));
                    if ((p - jogador).sqrMagnitude < 64f) continue;
                    var para = jogador - p;
                    para.y = 0f;
                    float giro = para.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(para).eulerAngles.y : 0f;
                    if (zm.CriarUm(p, giro, false)) postos++;
                }
            return postos;
        }

        /// <summary>O pedaço do forte onde fica um ponto do mapa (para o pior quadro andando): "S1"…"S5", "dentro", "fora".</summary>
        public static string Trecho(Vector2 noMapa)
        {
            for (int n = 1; n <= DesenhoDoLote3.QuantosSetores; n++)
            {
                var s = DesenhoDoLote3.Setor(n);
                if (Mathf.Abs(noMapa.x - s.Centro.x) <= s.Meia.x && Mathf.Abs(noMapa.y - s.Centro.y) <= s.Meia.y) return "S" + n;
            }
            return DesenhoDoLote3.Dentro(noMapa) ? "dentro" : "fora";
        }

        /// <summary>O que passou do orçamento da seção 18 (vazio: nada passou).</summary>
        public static string Orcamento(PontoDaRegua3 p, float mediana, float p99, float pior, int npcs, int zumbis, int luzes, float memoria)
        {
            var sb = new StringBuilder();
            void Passou(string s) { if (sb.Length > 0) sb.Append("; "); sb.Append(s); }
            if (p.TetoMediana > 0f && mediana > p.TetoMediana) Passou($"a mediana {mediana:0.0} ms > {p.TetoMediana:0.0}");
            if (p.TetoP99 > 0f && p99 > p.TetoP99) Passou($"o p99 {p99:0.0} ms > {p.TetoP99:0}");
            if (p.TetoPior > 0f && pior > p.TetoPior) Passou($"o pior {pior:0} ms > {p.TetoPior:0}");
            if (p.TetoNpcs >= 0 && npcs > p.TetoNpcs) Passou($"{npcs} NPCs > {p.TetoNpcs}");
            if (p.TetoZumbis >= 0 && zumbis > p.TetoZumbis) Passou($"{zumbis} zumbis > {p.TetoZumbis}");
            if (p.TetoLuzes >= 0 && luzes > p.TetoLuzes) Passou($"{luzes} luzes > {p.TetoLuzes}");
            if (memoria > TetoDaMemoria) Passou($"a memória +{memoria:0} MB > +{TetoDaMemoria:0}");
            return sb.ToString();
        }

        /// <summary>A mediana, o p99 e o pior de uma lista de quadros (ms), e quantos passaram de 100 e de 33 ms.</summary>
        public static void Resumir(List<float> quadros, out float mediana, out float p99, out float pior, out int acima100, out int acima33)
        {
            mediana = p99 = pior = 0f;
            acima100 = acima33 = 0;
            if (quadros == null || quadros.Count == 0) return;
            var o = new List<float>(quadros);
            o.Sort();
            int n = o.Count;
            mediana = n % 2 == 1 ? o[n / 2] : 0.5f * (o[n / 2 - 1] + o[n / 2]);
            p99 = o[Mathf.Clamp(Mathf.CeilToInt(0.99f * n) - 1, 0, n - 1)];
            pior = o[n - 1];
            foreach (var x in o)
            {
                if (x > 100f) acima100++;
                if (x > 33f) acima33++;
            }
        }

        /// <summary>Megabytes.</summary>
        public static float Mb(long bytes) => bytes / (1024f * 1024f);
    }

    /// <summary>
    /// A aba "Lugares" do F1, o R3 (12/12/2026, a Parte C, lote 3: a régua do lote 3; o projeto 14, 18 e 19): 236 a régua do
    /// lote 3 dentro do jogo (n 0: os 15 pontos; n 1–13: os pontos daquele n da tabela 14; n −1: para a que está rodando), 237 a
    /// memória (n 1: zera a base; a do F0 fica de reserva) e 238 ir ao ponto n da régua (1–13, os da onda 2 também). Só no
    /// anfitrião, com o jogador do anfitrião. Sem rede nova: a régua é uma corrotina neste componente.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        // a régua rodando (no anfitrião)
        Coroutine _regua3;
        bool _parar3;
        string _estado3;                   // a linha do painel
        static string _ultimaRegua3;       // o resumo da última régua (fica entre as partidas, até parar o Play)
        // a base da memória da ação 237 (fica entre as partidas: entrar e sair 3 vezes; só o SubsystemRegistration a zera)
        static float _memoriaBase = -1f, _memoriaAntes = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAReguaDoLote3()
        {
            _ultimaRegua3 = null;
            _memoriaBase = -1f;
            _memoriaAntes = -1f;
        }

        partial void AcaoDoR3(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao < 230 || acao > 239) return;
            switch (acao)
            {
                case 236: aviso = n < 0 ? PararAReguaDoLote3() : ComecarAReguaDoLote3(n, quem); break;
                case 237: aviso = MemoriaDoR3(n == 1); break;
                case 238: aviso = IrAoPontoDaRegua3(n); break;
                default: aviso = $"A ação {acao} não existe (o R3 tem a 236, a 237 e a 238)."; break;
            }
        }

        partial void LinhasDoR3(StringBuilder sb)
        {
            if (_regua3 != null && _estado3 != null) sb.Append("Régua 3: ").Append(_estado3).Append('\n');
            else if (_ultimaRegua3 != null) sb.Append("Régua 3 (a última): ").Append(_ultimaRegua3).Append('\n');
        }

        partial void SecaoDoR3(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), n > 0 ? $"Régua 3, ponto {n} (236)" : "Régua do lote 3 (236)", _botao)) TesteDosLugaresRpc(236, Mathf.Max(0, n));
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Parar a régua 3", _botao)) TesteDosLugaresRpc(236, -1);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir ao ponto n da régua (238)", _botao)) TesteDosLugaresRpc(238, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Memória: zerar a base (237)", _botao)) TesteDosLugaresRpc(237, 1);
            y += 34 * u;
        }

        // ------------------------------------------------------------------ 238: ir ao ponto n

        string IrAoPontoDaRegua3(int n)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return "Sem o Lakewood nesta cena.";
            var pontos = PontosDaRegua3.DoN(PontosDaRegua3.Todos(chao), n);
            if (n <= 0 || pontos.Count == 0)
                return "n: 1 F1, 2 F2, 3 F3, 4 F4, 5–9 F5–F9 (os setores 1–5), 10 P1 (a praça), 11 P2 (o mirante), 12 U1 (o salão), 13 U2 (a sala de controle).";
            var p = pontos[0];
            if (p.Falhou != null) return $"{p.Id}: {p.Falhou}.";
            var alvo = p.Como == ComoMedirARegua3.Parado ? p.Alvo : p.Caminho[0];
            var olhar = p.Como == ComoMedirARegua3.Parado ? p.Olhar : p.Caminho[1];
            string aviso = null;
            if (!IrNoMapaDaRegua3(chao, p, alvo, olhar, ref aviso)) return aviso;
            return $"{p.Id}: {p.Onde}" + (pontos.Count > 1 ? $" (o n {n} tem também: {pontos[1].Id})." : ".")
                + (float.IsNaN(p.Altura) ? "" : $" Os pés a {p.Altura:0.0} m (sem a peça de cima, o jogador cai).");
        }

        // leva o jogador do anfitrião ao ponto do mapa (os pés na altura do ponto), olhando para o outro ponto
        bool IrNoMapaDaRegua3(ChaoDeLakewood chao, PontoDaRegua3 p, Vector2 noMapa, Vector2 olharPara, ref string aviso)
        {
            if (!IsOwner)
            {
                aviso = "A régua do lote 3 só vale para o jogador do anfitrião.";
                return false;
            }
            float h = PontosDaRegua3.AlturaDosPes(chao, p, noMapa);
            var dir = olharPara - noMapa;
            float yaw = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg : transform.eulerAngles.y;
            var passageiro = GetComponent<PassageiroDoCarro>();
            if (passageiro != null) passageiro.Soltar();
            var mov = Movimento;
            if (mov == null)
            {
                aviso = "Sem o movimento do jogador.";
                return false;
            }
            mov.Teleportar(OrigemDeLakewood.NoMundo(new Vector3(noMapa.x, h + 0.3f, noMapa.y)), yaw);
            mov.Olhar(yaw, p != null ? p.Inclinacao : 0f);
            return true;
        }

        // ------------------------------------------------------------------ 237: a memória (a do R3)

        static string MemoriaDoR3(bool zerar)
        {
            System.GC.Collect();
            long total = Profiler.GetTotalAllocatedMemoryLong();
            long reservada = Profiler.GetTotalReservedMemoryLong();
            long mono = Profiler.GetMonoUsedSizeLong();
            long gc = System.GC.GetTotalMemory(false);
            var texturas = Resources.FindObjectsOfTypeAll<Texture>();
            long emTexturas = 0;
            foreach (var t in texturas) emTexturas += Profiler.GetRuntimeMemorySizeLong(t);
            var malhas = Resources.FindObjectsOfTypeAll<Mesh>();
            long emMalhas = 0;
            foreach (var m in malhas) emMalhas += Profiler.GetRuntimeMemorySizeLong(m);
            float agora = PontosDaRegua3.Mb(total);
            if (zerar || _memoriaBase < 0f) _memoriaBase = agora;
            string desdeAntes = _memoriaAntes >= 0f ? $", {(agora - _memoriaAntes >= 0f ? "+" : "")}{agora - _memoriaAntes:0} MB desde a última" : "";
            _memoriaAntes = agora;
            float delta = agora - _memoriaBase;
            bool passou = Mathf.Abs(delta) > PontosDaRegua3.TetoDaMemoria;
            string porTipo = emTexturas + emMalhas > 0
                ? $"texturas {texturas.Length} ({PontosDaRegua3.Mb(emTexturas):0} MB), malhas {malhas.Length} ({PontosDaRegua3.Mb(emMalhas):0} MB)"
                : $"texturas {texturas.Length}, malhas {malhas.Length} (os MB por tipo só no Editor e na build de desenvolvimento)";
            string texto = $"[Régua3] memória: total {agora:0} MB (reservada {PontosDaRegua3.Mb(reservada):0}), mono {PontosDaRegua3.Mb(mono):0} MB "
                + $"(GC {PontosDaRegua3.Mb(gc):0}), {porTipo}; {(zerar ? "a base zerada aqui" : $"{(delta >= 0f ? "+" : "")}{delta:0} MB desde a base")}{desdeAntes}"
                + (passou ? $" (PASSOU de ± {PontosDaRegua3.TetoDaMemoria:0} MB)" : "");
            Debug.Log(texto);
            return texto.Substring("[Régua3] ".Length) + ".";
        }

        // ------------------------------------------------------------------ 236: a régua do lote 3

        string ComecarAReguaDoLote3(int n, JogadorRede quem)
        {
            if (!IsServer || !IsOwner) return "A régua do lote 3 só roda no anfitrião, com o jogador dele.";
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return "Sem o Lakewood nesta cena.";
            if (_regua3 != null) return $"A régua do lote 3 já está rodando ({_estado3}); n −1 para parar.";
            var pontos = PontosDaRegua3.DoN(PontosDaRegua3.Todos(chao), n);
            if (pontos.Count == 0) return $"Nenhum ponto com o n {n} (0: todos; 1–13: a tabela da seção 14).";
            _parar3 = false;
            _estado3 = "começando";
            _regua3 = StartCoroutine(RodarAReguaDoLote3(pontos, quem, n));
            return $"A régua do lote 3 começou: {pontos.Count} ponto(s) ({string.Join(", ", pontos.ConvertAll(p => p.Id))}); "
                + $"o resultado em {ArquivoDaRegua3}.";
        }

        string PararAReguaDoLote3()
        {
            if (_regua3 == null) return "A régua do lote 3 não está rodando.";
            _parar3 = true;
            return "A régua do lote 3 para no fim do passo de agora (o arquivo fica com o que já foi medido).";
        }

        /// <summary>O arquivo da régua do lote 3 (refeito a cada régua).</summary>
        public static string ArquivoDaRegua3 => System.IO.Path.Combine(Application.persistentDataPath, "regua_lote3.txt");

        // os números de um ponto
        sealed class MedidaDaRegua3
        {
            public PontoDaRegua3 Ponto;
            public int Quadros, Acima100, Acima33, Npcs, Zumbis, Luzes, ComSombra, Curas, Postos;
            public float Mediana, P99, Pior, Pronto, Memoria, Triangulos, DrawCalls, Batches, SetPass;
            public bool ProntoATempo, Medido;
            public string PiorEm, Acima100Em, Nota, Passou;
        }

        IEnumerator RodarAReguaDoLote3(List<PontoDaRegua3> pontos, JogadorRede quem, int n)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            var ciclo = CicloDoDia.Instancia;
            var zm = ZombieManager.Instancia;
            var mov = Movimento;
            var ci = CultureInfo.GetCultureInfo("pt-BR");
            var medidas = new List<MedidaDaRegua3>();
            float horaAntes = CicloDoDia.Hora;
            int diaAntes = CicloDoDia.Dia;
            float minutosAntes = ciclo != null ? ciclo.minutosPorDia : 24f;
            bool climaAntes = ciclo != null && ciclo.climaLigado;
            bool semDanoAntes = zm != null && zm.SemDano;
            var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            var setpass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var comeco = System.DateTime.Now;
            float t0 = Time.realtimeSinceStartup;
            float memoria0 = 0f;
            try
            {
                // as condições fixas: o relógio parado (cada ponto põe a sua hora), sem clima, os Ocos sem dano no jogador
                if (ciclo != null)
                {
                    ciclo.minutosPorDia = 100000f;
                    ciclo.climaLigado = false;
                }
                if (zm != null) zm.SemDano = true;
                System.GC.Collect();
                yield return null;
                memoria0 = PontosDaRegua3.Mb(Profiler.GetTotalAllocatedMemoryLong());
                Debug.Log($"[Régua3] começou: {pontos.Count} ponto(s), a qualidade {Graficos.NomesDaQualidade[Graficos.Qualidade]}, a tela {Screen.width} × {Screen.height}, "
                    + $"{(Application.isEditor ? "o Editor" : "a build")}; a Parte C {(RegrasDaParteC.Ligada ? "ligada" : $"desligada ({RegrasDaParteC.PorQue})")}; "
                    + $"a memória {memoria0:0} MB; os contadores de desenho {(tris.Valid ? "ligados" : "indisponíveis")}.");
                for (int k = 0; k < pontos.Count && !_parar3; k++)
                {
                    var m = new MedidaDaRegua3 { Ponto = pontos[k] };
                    medidas.Add(m);
                    _estado3 = $"ponto {k + 1} de {pontos.Count} ({pontos[k].Id})";
                    // (o ponto passo a passo aqui dentro: um erro num ponto vai para o log e a régua segue para o próximo; um
                    // IEnumerator aninhado que lança deixaria esta corrotina esperando para sempre)
                    var passo = UmPontoDaRegua3(chao, ciclo, mov, quem, m, memoria0, tris, draws, batches, setpass);
                    while (true)
                    {
                        bool seguiu;
                        try { seguiu = passo.MoveNext(); }
                        catch (System.Exception e)
                        {
                            Debug.LogException(e);
                            m.Nota = $"ERRO no ponto: {e.GetType().Name}: {e.Message}";
                            m.Medido = false;
                            if (mov != null) mov.Esperando = false;
                            break;
                        }
                        if (!seguiu) break;
                        yield return passo.Current;
                    }
                }
            }
            finally
            {
                if (ciclo != null)
                {
                    ciclo.minutosPorDia = minutosAntes;
                    ciclo.climaLigado = climaAntes;
                    ciclo.Definir(horaAntes, diaAntes);
                }
                if (zm != null) zm.SemDano = semDanoAntes;
                if (mov != null) mov.Esperando = false;
                tris.Dispose();
                draws.Dispose();
                batches.Dispose();
                setpass.Dispose();
                EscreverAReguaDoLote3(medidas, comeco, Time.realtimeSinceStartup - t0, memoria0, n, ci);
                _regua3 = null;
                _estado3 = null;
            }
        }

        IEnumerator UmPontoDaRegua3(ChaoDeLakewood chao, CicloDoDia ciclo, MovimentoPrimeiraPessoa mov, JogadorRede quem, MedidaDaRegua3 m,
            float memoria0, ProfilerRecorder tris, ProfilerRecorder draws, ProfilerRecorder batches, ProfilerRecorder setpass)
        {
            var p = m.Ponto;
            if (p.Falhou != null)
            {
                m.Nota = "pulado: " + p.Falhou;
                Debug.LogWarning($"[Régua3] {p.Id}: pulado ({p.Falhou}).");
                yield break;
            }
            if (ciclo != null) ciclo.Definir(p.Hora, CicloDoDia.Dia);
            bool parado = p.Como == ComoMedirARegua3.Parado;
            var alvo = parado ? p.Alvo : p.Caminho[0];
            string aviso = null;
            if (!IrNoMapaDaRegua3(chao, p, alvo, parado ? p.Olhar : p.Caminho[1], ref aviso))
            {
                m.Nota = "pulado: " + aviso;
                yield break;
            }
            var noMundo = OrigemDeLakewood.NoMundo(new Vector3(alvo.x, PontosDaRegua3.AlturaDosPes(chao, p, alvo), alvo.y));

            // espera as peças, o chão e o NavMesh (o mínimo: o montador revisa a cada 0,25 s)
            float desde = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - desde < PontosDaRegua3.EsperaMaxima
                   && (Time.realtimeSinceStartup - desde < PontosDaRegua3.EsperaMinima || !PontosDaRegua3.ProntoParaMedir(noMundo)))
            {
                Segurar(mov, m);
                yield return null;
            }
            m.Pronto = Time.realtimeSinceStartup - desde;
            m.ProntoATempo = PontosDaRegua3.ProntoParaMedir(noMundo);
            if (!m.ProntoATempo) Debug.LogWarning($"[Régua3] {p.Id}: as peças ({PontosDaRegua3.PecasPorMontar()} por montar), o chão ou o NavMesh não ficaram prontos em {PontosDaRegua3.EsperaMaxima:0} s; mede assim mesmo.");

            // o que o ponto pede a mais
            if (p.Ocos > 0)
            {
                string r = OcosDaRegua(p.Ocos, quem);
                m.Postos = p.Ocos;
                Debug.Log($"[Régua3] {p.Id}: {r}");
                for (int i = 0; i < 60; i++) { Segurar(mov, m); yield return null; }
            }
            if (p.OcosNoSalao > 0)
            {
                m.Postos = PontosDaRegua3.OcosNoSalao(chao, p.OcosNoSalao, transform.position);
                Debug.Log($"[Régua3] {p.Id}: {m.Postos} Ocos postos no salão (até {p.OcosNoSalao} lá dentro).");
                for (int i = 0; i < 60; i++) { Segurar(mov, m); yield return null; }
            }
            if (p.Evento)
            {
                if (SobreviventesDoMundo.Lote3.Fase == FaseDaArena.Calma)
                {
                    string a = null;
                    try { AcaoDoLote3(200, 0, quem, ref a); }
                    catch (System.Exception e)
                    {
                        Debug.LogException(e);
                        a = "a ação 200 deu erro: " + e.Message;
                    }
                    Debug.Log($"[Régua3] {p.Id}: a luta pela ação 200 ({a ?? "sem aviso"}).");
                }
                float limite = Time.realtimeSinceStartup + 120f;
                float semFase = Time.realtimeSinceStartup + 5f;
                while (Time.realtimeSinceStartup < limite && SobreviventesDoMundo.Lote3.Fase != FaseDaArena.Luta)
                {
                    if (SobreviventesDoMundo.Lote3.Fase == FaseDaArena.Calma && Time.realtimeSinceStartup > semFase) break;
                    Segurar(mov, m);
                    yield return null;
                }
                var fase = SobreviventesDoMundo.Lote3.Fase;
                m.Nota = fase == FaseDaArena.Luta ? "na luta" : fase == FaseDaArena.Calma ? "SEM A LUTA (o F12 não entrou, ou a luta não começou)" : $"na fase {fase}";
            }
            // a mira de volta para o ponto (o Teleportar já virou; a inclinação do P2 e do U2)
            if (parado && mov != null)
            {
                var dir = p.Olhar - p.Alvo;
                if (dir.sqrMagnitude > 0.01f) mov.Olhar(Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, p.Inclinacao);
            }
            System.GC.Collect();
            for (int i = 0; i < 30; i++) { Segurar(mov, m); yield return null; }

            // a medida
            var quadros = new List<float>(parado ? 2048 : 4096);
            var amostrasTris = new List<float>();
            var amostrasDraws = new List<float>();
            var amostrasBatches = new List<float>();
            var amostrasSetPass = new List<float>();
            var porTrecho = new Dictionary<string, float>();
            var acima100 = new List<string>();
            float proxima = 2f, tempo = 0f, andado = 0f, total = p.Metros;
            int seg = 1;
            var pos = alvo;
            string trechoAntes = PontosDaRegua3.Trecho(pos);
            bool primeiro = true;
            while (true)
            {
                if (parado) Segurar(mov, m);
                else
                {
                    // andando: o jogador vai pelo caminho a p.Velocidade, quadro a quadro, sem física (como a régua do lote 1)
                    andado = Mathf.Min(total, andado + p.Velocidade * Time.unscaledDeltaTime);
                    pos = PontoNoCaminho(p.Caminho, andado, ref seg, out var rumo);
                    float h = PontosDaRegua3.AlturaDosPes(chao, null, pos);
                    if (mov != null)
                    {
                        mov.Esperando = true;
                        mov.Teleportar(OrigemDeLakewood.NoMundo(new Vector3(pos.x, h + 0.3f, pos.y)), Mathf.Atan2(rumo.x, rumo.y) * Mathf.Rad2Deg);
                    }
                    ManterVivo(m);
                }
                yield return null;
                if (primeiro) { primeiro = false; continue; }   // (o quadro do teleporte não conta)
                float ms = Time.unscaledDeltaTime * 1000f;
                tempo += Time.unscaledDeltaTime;
                quadros.Add(ms);
                string trecho = parado ? p.Id : PontosDaRegua3.Trecho(pos);
                if (!porTrecho.TryGetValue(trecho, out float maior) || ms > maior) porTrecho[trecho] = ms;
                if (ms > 100f && acima100.Count < 12)
                    acima100.Add($"{ms:0} ms em {trecho}{(trecho != trechoAntes ? $" (na troca de {trechoAntes})" : "")}");
                trechoAntes = trecho;
                if (tempo >= proxima)
                {
                    proxima += 2f;
                    if (tris.Valid) amostrasTris.Add(tris.LastValue);
                    if (draws.Valid) amostrasDraws.Add(draws.LastValue);
                    if (batches.Valid) amostrasBatches.Add(batches.LastValue);
                    if (setpass.Valid) amostrasSetPass.Add(setpass.LastValue);
                    PontosDaRegua3.Perto(transform.position, transform, out int npcs, out int zumbis, out int luzes, out int comSombra);
                    m.Npcs = Mathf.Max(m.Npcs, npcs);
                    m.Zumbis = Mathf.Max(m.Zumbis, zumbis);
                    if (luzes > m.Luzes) { m.Luzes = luzes; m.ComSombra = comSombra; }
                }
                if (_parar3) break;
                if (parado ? tempo >= PontosDaRegua3.SegundosParado : andado >= total - 0.01f) break;
                if (!parado && tempo > total / Mathf.Max(1f, p.Velocidade) + 60f) break;
            }
            if (mov != null) mov.Esperando = false;
            PontosDaRegua3.Resumir(quadros, out m.Mediana, out m.P99, out m.Pior, out m.Acima100, out m.Acima33);
            m.Quadros = quadros.Count;
            m.Triangulos = MedianaDe(amostrasTris);
            m.DrawCalls = MedianaDe(amostrasDraws);
            m.Batches = MedianaDe(amostrasBatches);
            m.SetPass = MedianaDe(amostrasSetPass);
            m.Memoria = PontosDaRegua3.Mb(Profiler.GetTotalAllocatedMemoryLong()) - memoria0;
            m.Medido = quadros.Count > 0;
            string piorEm = null;
            float piorMs = -1f;
            foreach (var kv in porTrecho)
                if (kv.Value > piorMs) { piorMs = kv.Value; piorEm = kv.Key; }
            m.PiorEm = parado ? null : piorEm;
            m.Acima100Em = acima100.Count > 0 ? string.Join(", ", acima100) : null;
            m.Passou = PontosDaRegua3.Orcamento(p, m.Mediana, m.P99, m.Pior, m.Npcs, m.Zumbis, m.Luzes, m.Memoria);
            float fps = m.Mediana > 0f ? 1000f / m.Mediana : 0f;
            string linha = $"[Régua3] {p.Id}: mediana {fps:0} FPS ({m.Mediana:0.0} ms), p99 {m.P99:0} ms, pior {m.Pior:0} ms"
                + (m.PiorEm != null ? $" (em {m.PiorEm})" : "") + $", memória {(m.Memoria >= 0f ? "+" : "")}{m.Memoria:0} MB; "
                + $"{m.Acima100} acima de 100 ms ({m.Quadros} quadros{(parado ? "" : $", {total:0} m {p.NomeDoComo}")}); "
                + $"{(m.Triangulos > 0f ? $"{m.Triangulos / 1000f:0} mil tri, {m.DrawCalls:0} draw calls, " : "")}{m.Npcs} NPCs, {m.Zumbis} zumbis, {m.Luzes} luzes perto"
                + (m.Nota != null ? $"; {m.Nota}" : "") + (string.IsNullOrEmpty(m.Passou) ? "; no orçamento." : $"; PASSOU: {m.Passou}.");
            if (string.IsNullOrEmpty(m.Passou)) Debug.Log(linha);
            else Debug.LogWarning(linha);
        }

        // parado: o jogador fica onde está (sem cair, sem andar) e vivo
        void Segurar(MovimentoPrimeiraPessoa mov, MedidaDaRegua3 m)
        {
            if (mov != null) mov.Esperando = true;
            ManterVivo(m);
        }

        // a vida de volta a 100 (os militares e os NPCs atiram; os Ocos já estão sem dano)
        void ManterVivo(MedidaDaRegua3 m)
        {
            var vida = GetComponent<VidaJogador>();
            if (vida == null || !vida.IsSpawned || !vida.IsServer || vida.Caido.Value) return;
            if (vida.Vida.Value < 99f)
            {
                vida.Curar(100f);
                m.Curas++;
            }
        }

        // o ponto a 'andado' metros do começo do caminho (e o rumo); 'seg' guarda o trecho de agora (só anda para a frente)
        static Vector2 PontoNoCaminho(List<Vector2> c, float andado, ref int seg, out Vector2 rumo)
        {
            float antes = 0f;
            for (int i = 1; i < c.Count; i++)
            {
                float len = Vector2.Distance(c[i - 1], c[i]);
                if (i >= seg && (andado <= antes + len || i == c.Count - 1))
                {
                    seg = i;
                    rumo = len > 1e-3f ? (c[i] - c[i - 1]) / len : Vector2.up;
                    return Vector2.Lerp(c[i - 1], c[i], len > 1e-3f ? Mathf.Clamp01((andado - antes) / len) : 1f);
                }
                antes += len;
            }
            rumo = Vector2.up;
            return c[c.Count - 1];
        }

        static float MedianaDe(List<float> l)
        {
            if (l == null || l.Count == 0) return 0f;
            var o = new List<float>(l);
            o.Sort();
            return o[o.Count / 2];
        }

        // o regua_lote3.txt: o cabeçalho, uma linha por ponto e os dados (ponto<TAB>medida<TAB>valor, como o dados.tsv do roteiro)
        void EscreverAReguaDoLote3(List<MedidaDaRegua3> medidas, System.DateTime comeco, float segundos, float memoria0, int n, CultureInfo ci)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            int passaram = 0, medidos = 0;
            foreach (var m in medidas)
            {
                if (!m.Medido) continue;
                medidos++;
                if (!string.IsNullOrEmpty(m.Passou)) passaram++;
            }
            sb.Append($"A régua do lote 3 (a ação 236{(n > 0 ? $", n {n}" : "")}), {comeco:dd/MM/yyyy HH:mm}, {segundos / 60f:0.0} min; ")
              .Append($"{(Application.isEditor ? "no Editor" : "na build")} {Application.version}, a qualidade {Graficos.NomesDaQualidade[Graficos.Qualidade]}, ")
              .Append($"a tela {Screen.width} × {Screen.height}; a Parte C {(RegrasDaParteC.Ligada ? "ligada" : "DESLIGADA")}; a memória no começo {memoria0:0} MB.\n")
              .Append($"{medidos} ponto(s) medido(s) de {medidas.Count}; {passaram} passaram do orçamento (a seção 18 do projeto).")
              .Append(_parar3 ? " PARADA no meio (a ação 236 com n −1).\n" : "\n")
              .Append("Os tetos: parado, a mediana ≥ 60 FPS (16,7 ms; o P2 55 FPS), o p99 ≤ 33 ms (andando e o P2: 40), nenhum quadro > 100 ms; ")
              .Append("NPCs a 150 m ≤ 8 no forte, 14 na cidade, 21 na arena; zumbis a 150 m ≤ 48 num setor, 25 na arena, 12 na usina; ")
              .Append("luzes a 80 m ≤ 4 (1 na usina); a memória ≤ +50 MB. O Editor custa mais que a build: compare rodada com rodada.\n\n");
            foreach (var m in medidas)
            {
                var p = m.Ponto;
                sb.Append($"{p.Id} ({p.Onde}; {p.NomeDoComo}, {p.Hora:00}h): ");
                if (!m.Medido)
                {
                    sb.Append(m.Nota ?? "não medido").Append('\n');
                    continue;
                }
                float fps = m.Mediana > 0f ? 1000f / m.Mediana : 0f;
                sb.Append(string.Format(ci, "mediana {0:0.0} ms ({1:0} FPS), p99 {2:0.0} ms, pior {3:0.0} ms{4}, {5} acima de 100 ms e {6} acima de 33 ({7} quadros); ",
                        m.Mediana, fps, m.P99, m.Pior, m.PiorEm != null ? $" (em {m.PiorEm})" : "", m.Acima100, m.Acima33, m.Quadros))
                  .Append(m.Triangulos > 0f ? string.Format(ci, "{0:0} tri, {1:0} draw calls, {2:0} batches, {3:0} SetPass; ", m.Triangulos, m.DrawCalls, m.Batches, m.SetPass) : "sem os contadores de desenho; ")
                  .Append($"{m.Npcs} NPCs, {m.Zumbis} zumbis, {m.Luzes} luzes ({m.ComSombra} com sombra); ")
                  .Append(string.Format(ci, "a memória {0}{1:0} MB; pronto em {2:0.0} s{3}", m.Memoria >= 0f ? "+" : "", m.Memoria, m.Pronto, m.ProntoATempo ? "" : " (NÃO FICOU PRONTO)"))
                  .Append(m.Postos > 0 ? $"; {m.Postos} Ocos postos" : "")
                  .Append(m.Curas > 0 ? $"; o jogador curado {m.Curas} vezes" : "")
                  .Append(m.Nota != null ? $"; {m.Nota}" : "")
                  .Append(m.Acima100Em != null ? $"; acima de 100 ms: {m.Acima100Em}" : "")
                  .Append(string.IsNullOrEmpty(m.Passou) ? ". No orçamento.\n" : $". PASSOU: {m.Passou}.\n");
            }
            sb.Append("\n# os dados (ponto, medida, valor)\n");
            foreach (var m in medidas)
            {
                string id = m.Ponto.Id;
                if (!m.Medido)
                {
                    sb.Append($"{id}\tpulado\t1\n");
                    continue;
                }
                string fase = m.Ponto.Como == ComoMedirARegua3.Parado ? "parado" : m.Ponto.Como == ComoMedirARegua3.APe ? "pe" : "carro";
                void D(string chave, float v) => sb.Append(id).Append('\t').Append(chave).Append('\t').Append(v.ToString("R", inv)).Append('\n');
                D(fase + ".med", m.Mediana);
                D(fase + ".p99", m.P99);
                D(fase + ".max", m.Pior);
                D(fase + ".acima100", m.Acima100);
                D(fase + ".acima33", m.Acima33);
                D(fase + ".n", m.Quadros);
                if (fase != "parado") D(fase + ".metros", m.Ponto.Metros);
                D("tris.med", m.Triangulos);
                D("drawcalls.med", m.DrawCalls);
                D("batches.med", m.Batches);
                D("setpass.med", m.SetPass);
                D("npcs.perto", m.Npcs);
                D("zumbis.perto", m.Zumbis);
                D("luzes", m.Luzes);
                D("mem.delta", m.Memoria);
                D("pronto.s", m.Pronto);
                D("pronto", m.ProntoATempo ? 1 : 0);
                D("curas", m.Curas);
                D("passou", string.IsNullOrEmpty(m.Passou) ? 0 : 1);
            }
            string caminho = ArquivoDaRegua3;
            try
            {
                System.IO.File.WriteAllText(caminho, sb.ToString());
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Régua3] o arquivo não foi escrito ({caminho}): {e.Message}");
                caminho = null;
            }
            _ultimaRegua3 = $"{comeco:HH:mm}, {medidos} ponto(s), {passaram} passaram do orçamento" + (caminho != null ? "" : " (o arquivo não foi escrito)");
            Debug.Log($"[Régua3] fim: {medidos} ponto(s) medido(s) de {medidas.Count}, {passaram} passaram do orçamento, em {segundos / 60f:0.0} min; "
                + (caminho != null ? $"o resultado em {caminho}." : "sem o arquivo."));
        }
    }
}
