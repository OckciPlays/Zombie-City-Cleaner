using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O desenho da cidadela de sucata (11/12/2026, a Parte C, lote 2: o D7a, as etapas 7 e 8; o projeto, 9.2): a North Shore e
    /// a serraria quando a Parte C liga. Fica POR CIMA da <see cref="PlantaDoAcampamento"/> de hoje (a correção K1): o construtor
    /// de hoje roda inteiro e igual (a casa, as 7 bancas com as mesmas categorias na mesma ordem, os 4 guardas, os mesmos
    /// moradores), e o <see cref="Refazer"/> muda só ONDE as coisas ficam: o balcão e o comerciante de cada banca vão para a
    /// lojinha dela, os guardas para a passarela, o portão e os andaimes, os moradores para a roda da praça, os esconderijos
    /// para os barracos fechados. Os papéis, os índices, as categorias e o estoque salvo por banca não mudam.
    ///
    /// Nas coordenadas do acampamento (as da planta de hoje: o meio no chão aplainado, +z para o portão, a meia da cerca
    /// <see cref="Meia"/>): a cerca de chapa no contorno de hoje, o portão no meio da frente com a passarela em cima, a praça
    /// no meio (raio 7: a fogueira grande, a roda de 8 bancos, o poço, o tanque e o canto da reza), as duas ruelas em cruz da
    /// praça até 3 m da cerca, os barracos colados dos dois lados das ruelas virados para elas (as lojinhas nas bocas), os
    /// barris com fogo, as lonas nas cercas, os varais de lâmpada atravessando as ruelas e, na serraria, as pilhas de toras dos
    /// serradores. A semente do desenho é a do nome do lugar: a mesma cidadela em toda partida.
    ///
    /// O desenho (<see cref="Desenhar"/>) e as malhas (<see cref="FazerAPeca"/>) são puros: não usam nada da cena e rodam em
    /// qualquer thread (o FazerAPeca roda no Fazer do montador, numa Task). Os giros são feitos à mão (sem o Quaternion e o TRS,
    /// contas nativas da Unity), como no kit do K2.
    /// </summary>
    public sealed class PlantaDaCidadela
    {
        // ------------------------------------------------------------------ os tipos

        /// <summary>Um barraco (o meio no chão, o giro: a frente, o -z dele, olha para a ruela). A lojinha tem a banca e a placa.</summary>
        public struct Barraco
        {
            public Vector3 pos;
            public float giro;
            public Vector2 tam;
            public byte andar, variante;
            public bool loja;
            /// <summary>A banca da lojinha (o índice em PlantaDoAcampamento.Bancas); -1 no barraco fechado.</summary>
            public sbyte banca;
            /// <summary>O texto da placa da lojinha (a categoria; os acentos saem no kit).</summary>
            public string placa;
        }

        /// <summary>
        /// Um ponto de atividade (o pé de quem fica nele, no chão, e para onde ele olha). <see cref="outra"/>: a segunda pose que
        /// o ponto aceita (Nada: só uma). Quando: <see cref="deDia"/> só de dia, <see cref="deNoite"/> só de noite, nenhum dos
        /// dois: sempre. <see cref="lenha"/>: o lugar do serrador na pilha.
        /// </summary>
        public struct PontoDeAtividade
        {
            public Vector3 pos;
            public float giro;
            public AtividadeDoNpc atividade, outra;
            public byte vagas;
            public bool deDia, deNoite, lenha;
        }

        /// <summary>O posto de um guarda (o pé dele, a ronda e para onde olha). A ronda igual ao pé: ele não anda.</summary>
        public struct PostoDoGuarda
        {
            public Vector3 pos, ronda;
            public float giro;
        }

        // ------------------------------------------------------------------ as medidas

        /// <summary>A praça (o raio do chão de terra batida), a ruela (a largura) e a folga dos barracos.</summary>
        public const float RaioDaPraca = 7f, LarguraDaRuela = 3f, FolgaDaRuela = 0.4f;
        /// <summary>As ruelas param a esta distância da cerca; a do portão, mais longe (o pátio de dentro do portão).</summary>
        public const float FimDaRuela = 3f, FimDaRuelaDoPortao = 6f;
        /// <summary>Os barracos (com as 7 lojinhas): a North Shore e a serraria.</summary>
        public const int BarracosDaNorthShore = 14, BarracosDaSerraria = 24;
        /// <summary>O alcance das luzes de verdade (a fogueira grande e 3 barris, só de noite; o Depois das peças).</summary>
        public const float AlcanceDaLuz = 9f;
        /// <summary>No máximo, as luzes de um lugar (o orçamento da seção 18).</summary>
        public const int LuzesNoMaximo = 4;
        /// <summary>A fogueira grande (a escala da fogueira de hoje) e o fogo do barril.</summary>
        public const float EscalaDaFogueiraGrande = 1.4f, EscalaDoFogoNoBarril = 0.4f;
        /// <summary>As 5 peças do montador: a cerca (o portão, a passarela e os andaimes) e os 4 quartos.</summary>
        public const int Pecas = 5;
        public static readonly string[] NomesDasPecas = { "Cerca", "Quarto 1", "Quarto 2", "Quarto 3", "Quarto 4" };

        // ------------------------------------------------------------------ o desenho

        /// <summary>A meia da cerca (a da planta de hoje: 27 m na North Shore, 46 na serraria).</summary>
        public readonly float Meia;
        /// <summary>É a serraria (as pilhas de toras, os serradores e a fogueira deles).</summary>
        public readonly bool Serraria;
        public readonly List<Barraco> Barracos = new List<Barraco>();
        /// <summary>O eixo de cada ruela (3 m de largura), da beira da praça até perto da cerca.</summary>
        public readonly List<(Vector3 a, Vector3 b)> Ruelas = new List<(Vector3, Vector3)>();
        /// <summary>Os barris com fogo e, para cada um, se ele tem a luz de verdade (no máximo 3 no lugar).</summary>
        public readonly List<(Vector3 pos, float giro)> Barris = new List<(Vector3, float)>();
        public readonly List<bool> LuzNoBarril = new List<bool>();
        /// <summary>Os varais de lâmpada (as pontas, com a altura).</summary>
        public readonly List<(Vector3 a, Vector3 b)> Varais = new List<(Vector3, Vector3)>();
        /// <summary>As lonas (o meio no chão, o giro: o +z dela, o lado preso alto, vai para a cerca; o tamanho).</summary>
        public readonly List<(Vector3 pos, float giro, Vector2 tam)> Lonas = new List<(Vector3, float, Vector2)>();
        /// <summary>As pilhas de toras (na serraria; o meio e o giro: os cepos na frente, o -z).</summary>
        public readonly List<(Vector3 pos, float giro)> PilhasDeToras = new List<(Vector3, float)>();
        /// <summary>Os pontos de atividade dos moradores (a roda, a reza, o tanque, as portas, a lenha).</summary>
        public readonly List<PontoDeAtividade> Pontos = new List<PontoDeAtividade>();
        /// <summary>A passarela sobre o portão e o portão (o meio no chão; o giro 180: o -z deles, o lado de fora, vai para +z).</summary>
        public (Vector3 pos, float giro) Passarela, Portao;
        /// <summary>Os 2 andaimes dos cantos de trás.</summary>
        public readonly List<(Vector3 pos, float giro)> Andaimes = new List<(Vector3, float)>();
        /// <summary>O meio da praça: a fogueira grande (o farol: a fumaça branca de dia).</summary>
        public Vector3 FogueiraGrande;
        /// <summary>A fogueira dos serradores (só na serraria).</summary>
        public Vector3 FogueiraDosSerradores;
        public bool TemFogueiraDosSerradores;
        /// <summary>Os postos dos guardas: 0 na passarela, 1 no portão, 2 e 3 nos andaimes.</summary>
        public readonly List<PostoDoGuarda> Guardas = new List<PostoDoGuarda>();
        /// <summary>Onde cada banca fica: o balcão, o comerciante (atrás dele) e para onde ele olha.</summary>
        public readonly List<(Vector3 balcao, Vector3 comerciante, float giro)> Lojas = new List<(Vector3, Vector3, float)>();
        /// <summary>O comerciante fora do horário, arrumando a estante da lojinha dele (uma por banca).</summary>
        public readonly List<(Vector3 pos, float giro)> Estantes = new List<(Vector3, float)>();
        /// <summary>Onde se dorme: 2 por barraco fechado (no chão: ao lado da cama e no meio), de noite.</summary>
        public readonly List<(Vector3 pos, float giro)> Camas = new List<(Vector3, float)>();
        /// <summary>O meio do chão de dentro de cada barraco fechado (os esconderijos).</summary>
        public readonly List<Vector3> DentroDosBarracos = new List<Vector3>();
        /// <summary>Os lugares dos 2 serradores (o pé, olhando para a pilha) e o meio da pilha de cada um.</summary>
        public readonly List<(Vector3 pos, float giro, Vector3 pilha)> Lenha = new List<(Vector3, float, Vector3)>();
        /// <summary>Os lugares da roda da praça (o pé no chão, olhando para a fogueira): os moradores aparecem neles.</summary>
        public readonly List<(Vector3 pos, float giro)> Roda = new List<(Vector3, float)>();

        /// <summary>Quantas lojinhas.</summary>
        public int Lojinhas { get; private set; }

        PlantaDaCidadela(float meia, bool serraria)
        {
            Meia = meia;
            Serraria = serraria;
        }

#if !FORA_DA_UNITY
        /// <summary>
        /// (A thread principal: a PlantaDoAcampamento chama no fim do construtor, com o estilo Cidadela.) Desenha a cidadela do
        /// lugar e REPOSICIONA a planta de hoje: os balcões e os comerciantes, os guardas, os moradores, os esconderijos e as
        /// fogueiras; a cerca, as barracas e as coisas soltas da planta de hoje ficam vazias (a cerca é do montador). A casa
        /// fica no objeto (não é montada). Os papéis, os índices e as categorias não mudam.
        /// </summary>
        public static PlantaDaCidadela Refazer(PlantaDoAcampamento p, LugarDaParteC lugar)
        {
            if (p == null || lugar == null) return null;
            bool serraria = lugar.Nome == LugaresDaParteC.NomeDaSerraria;
            var placas = new string[p.Bancas.Count];
            for (int k = 0; k < placas.Length; k++) placas[k] = PrecosDosSobreviventes.Placa(p.Bancas[k].categoria);
            var c = Desenhar(p.Meia, serraria, SementeDoNome(lugar.Nome), placas, p.Guardas.Count);
            // as bancas: o balcão e o comerciante na lojinha (a categoria fica)
            for (int k = 0; k < p.Bancas.Count && k < c.Lojas.Count; k++)
            {
                var b = p.Bancas[k];
                b.balcao = c.Lojas[k].balcao;
                b.comerciante = c.Lojas[k].comerciante;
                b.giro = c.Lojas[k].giro;
                p.Bancas[k] = b;
            }
            // os guardas: o bit k continua o mesmo guarda
            for (int k = 0; k < p.Guardas.Count && k < c.Guardas.Count; k++)
                p.Guardas[k] = new PlantaDoAcampamento.Posto { pos = c.Guardas[k].pos, ronda = c.Guardas[k].ronda, giro = c.Guardas[k].giro };
            // os moradores: os lugares da roda (o mesmo número)
            for (int k = 0; k < p.Moradores.Count; k++) p.Moradores[k] = c.Roda[k % c.Roda.Count].pos;
            // os esconderijos: o meio de cada barraco fechado (≥ 1: o Povoar divide por ele)
            p.Esconderijos.Clear();
            p.Esconderijos.AddRange(c.DentroDosBarracos);
            if (p.Esconderijos.Count == 0) p.Esconderijos.Add(c.FogueiraGrande + new Vector3(0f, 0f, -RaioDaPraca));
            // as fogueiras: a grande (e a dos serradores)
            p.Fogueiras.Clear();
            p.Fogueiras.Add(c.FogueiraGrande);
            if (c.TemFogueiraDosSerradores) p.Fogueiras.Add(c.FogueiraDosSerradores);
            // o que é só da planta de hoje (montado pelo AcampamentosDoMundo.Construcao): vazio
            p.Barracas.Clear();
            p.Coisas.Clear();
            p.Cerca.Clear();
            Debug.Log($"[Cidadela] {lugar.Nome}: estilo Cidadela, {c.Barracos.Count} barracos, {c.Lojinhas} lojinhas, {p.Pessoas} pessoas "
                + $"({p.Guardas.Count} guardas, {p.Bancas.Count} comerciantes, {p.Moradores.Count} moradores; as categorias iguais às do comum: "
                + $"{string.Join(", ", placas)}), {c.Pontos.Count} pontos de atividade, {c.Camas.Count} lugares de dormir, meia da cerca {c.Meia:0} m.");
            return c;
        }
#endif

        /// <summary>A semente do nome do lugar (FNV-1a: igual em toda máquina e em toda partida).</summary>
        public static int SementeDoNome(string nome) => string.IsNullOrEmpty(nome) ? 7 : unchecked((int)Sorteio.Fnv(nome));

        /// <summary>
        /// O desenho, puro. <paramref name="meia"/>: a meia da cerca; <paramref name="placas"/>: o texto de cada banca (o número
        /// de lojinhas); <paramref name="guardas"/>: quantos postos de guarda (4 no grande).
        /// </summary>
        public static PlantaDaCidadela Desenhar(float meia, bool serraria, int semente, IList<string> placas, int guardas)
        {
            float H = Mathf.Max(14f, meia);
            var c = new PlantaDaCidadela(H, serraria);
            var r = new System.Random(semente);
            int lojas = placas != null ? placas.Count : 0;
            int quer = Mathf.Max(lojas, serraria ? BarracosDaSerraria : BarracosDaNorthShore);
            float meiaRuela = LarguraDaRuela * 0.5f;

            // o portão e a passarela, no meio da frente (o lado de fora deles, o -z, vai para +z)
            c.Portao = (new Vector3(0f, 0f, H), 180f);
            c.Passarela = (new Vector3(0f, 0f, H), 180f);
            // os andaimes nos cantos de trás, virados para fora na diagonal
            c.Andaimes.Add((new Vector3(-(H - 1.7f), 0f, -(H - 1.7f)), 45f));
            c.Andaimes.Add((new Vector3(H - 1.7f, 0f, -(H - 1.7f)), -45f));
            c.FogueiraGrande = Vector3.zero;

            // as ruelas (+z para o portão, +x, -z e -x) e as 8 fileiras de barracos (os dois lados de cada ruela, da praça para
            // fora): primeiro os tamanhos sorteados de cada fileira e quantos cabem nela; depois quantos ficam em cada uma (as
            // lojinhas nas bocas, a ruela do portão primeiro; os fechados um de cada fileira por vez, até o número); no fim, os
            // lugares, espalhados pela ruela (a folga entre eles de 0,6 a 4 m: a cidadela não fica toda colada na praça)
            var direcoes = new[] { new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, -1f), new Vector3(-1f, 0f, 0f) };
            var fileiras = new List<(Vector3 d, Vector3 n, float giro, float fim, List<Barraco> tamanhos, int cabem)>();
            for (int i = 0; i < 4; i++)
            {
                var d = direcoes[i];
                float fim = H - (i == 0 ? FimDaRuelaDoPortao : FimDaRuela);
                c.Ruelas.Add((d * RaioDaPraca, d * fim));
                for (int s = 0; s < 2; s++)
                {
                    float lado = s == 0 ? -1f : 1f;
                    var n = new Vector3(d.z, 0f, -d.x) * lado;   // o lado da ruela (para fora dela)
                    float giro = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;   // a frente do barraco (o -z) olha para a ruela (-n)
                    var tamanhos = new List<Barraco>();
                    int cabem = 0;
                    float t = RaioDaPraca + 1f;
                    for (int k = 0; k < 12; k++)
                    {
                        float w = 4f + (float)r.NextDouble() * 2f, dep = 4f + (float)r.NextDouble();
                        tamanhos.Add(new Barraco
                        {
                            giro = giro, tam = new Vector2(w, dep), variante = (byte)r.Next(4), andar = (byte)(r.NextDouble() < 0.15 ? 2 : 1), banca = -1,
                        });
                        bool fundoCabe = meiaRuela + FolgaDaRuela + dep <= H - 1.2f;
                        if (cabem == k && fundoCabe && t + w <= fim)
                        {
                            cabem++;
                            t += w + 0.6f;
                        }
                    }
                    fileiras.Add((d, n, giro, fim, tamanhos, cabem));
                }
            }
            var quantos = new int[fileiras.Count];
            var lojaDa = new List<int>[fileiras.Count];
            for (int f = 0; f < fileiras.Count; f++) lojaDa[f] = new List<int>();
            for (int k = 0; k < lojas; k++)
            {
                for (int q = 0; q < fileiras.Count; q++)
                {
                    int f = (k + q) % fileiras.Count;
                    if (quantos[f] >= fileiras[f].cabem) continue;
                    lojaDa[f].Add(k);
                    quantos[f]++;
                    break;
                }
            }
            int total = 0;
            foreach (int q in quantos) total += q;
            bool algum = true;
            while (total < quer && algum)
            {
                algum = false;
                for (int f = 0; f < fileiras.Count && total < quer; f++)
                {
                    if (quantos[f] >= fileiras[f].cabem) continue;
                    quantos[f]++;
                    total++;
                    algum = true;
                }
            }
            for (int f = 0; f < fileiras.Count; f++)
            {
                var (d, n, giro, fim, tamanhos, _) = fileiras[f];
                int q = quantos[f];
                if (q == 0) continue;
                float largura = 0f;
                for (int k = 0; k < q; k++) largura += tamanhos[k].tam.x;
                float folga = Mathf.Clamp((fim - (RaioDaPraca + 1f) - largura) / q, 0.6f, 4f);
                float t = RaioDaPraca + 1f;
                for (int k = 0; k < q; k++)
                {
                    var b = tamanhos[k];
                    float afasta = meiaRuela + FolgaDaRuela + b.tam.y * 0.5f;
                    b.pos = d * (t + b.tam.x * 0.5f) + n * afasta;
                    t += b.tam.x + folga;
                    if (k < lojaDa[f].Count)
                    {
                        int banca = lojaDa[f][k];
                        b.loja = true;
                        b.andar = 1;
                        b.banca = (sbyte)banca;
                        b.placa = placas[banca];
                        c.Lojinhas++;
                    }
                    c.Barracos.Add(b);
                }
            }

            // o que cada barraco dá: a lojinha (o balcão, o comerciante, a estante), o fechado (as camas, o esconderijo, a porta)
            var lojasPorBanca = new (Vector3, Vector3, float)[lojas];
            var estantesPorBanca = new (Vector3, float)[lojas];
            foreach (var b in c.Barracos)
            {
                var M = Em(b.pos, b.giro);
                if (b.loja)
                {
                    var atras = KitDaCidadela.AtrasDoBalcao(b.tam);
                    var balcao = new Vector3(0f, 0f, atras.z - 0.95f);
                    lojasPorBanca[b.banca] = (M.MultiplyPoint3x4(balcao), M.MultiplyPoint3x4(atras), b.giro + 180f);
                    estantesPorBanca[b.banca] = (M.MultiplyPoint3x4(KitDaCidadela.EstanteDaLoja(b.tam)), b.giro);
                    continue;
                }
                var dentro = KitDaCidadela.DentroDoBarraco(b.tam, b.variante);
                c.DentroDosBarracos.Add(M.MultiplyPoint3x4(dentro));
                var (cama, giroDaCama) = KitDaCidadela.CamaDoBarraco(b.tam, b.variante);
                // (no chão ao lado da cama, para o meio: a pose Dormindo deita no chão, e em cima do colchão, a 0,47 m, ela o atravessaria)
                c.Camas.Add((M.MultiplyPoint3x4(new Vector3(cama.x - Mathf.Sign(cama.x) * 1.0f, 0f, cama.z)), b.giro + giroDaCama));
                c.Camas.Add((M.MultiplyPoint3x4(dentro), b.giro + 90f));
                // a porta: fumando ou lendo, de dia, olhando para a ruela
                c.Pontos.Add(new PontoDeAtividade
                {
                    pos = M.MultiplyPoint3x4(KitDaCidadela.PortaDoBarraco(b.tam, b.variante)), giro = b.giro + 180f,
                    atividade = AtividadeDoNpc.Fumando, outra = AtividadeDoNpc.Lendo, vagas = 1, deDia = true,
                });
            }
            for (int k = 0; k < lojas; k++)
            {
                c.Lojas.Add(lojasPorBanca[k]);
                c.Estantes.Add(estantesPorBanca[k]);
            }

            // a praça: a roda de 8 bancos (sentado ou conversando, sempre), o canto da reza (sempre) e o tanque (de dia)
            for (int i = 0; i < KitDaCidadela.BancosDaRoda; i++)
            {
                var (pos, giro) = KitDaCidadela.LugarNaRoda(i);
                pos.y = 0f;
                c.Roda.Add((pos, giro));
                c.Pontos.Add(new PontoDeAtividade
                {
                    pos = pos, giro = giro, atividade = AtividadeDoNpc.Sentado, outra = AtividadeDoNpc.Conversando, vagas = 1,
                });
            }
            {
                var cruz = KitDaCidadela.CantoDaReza(RaioDaPraca);
                var pe = cruz * (1f - 0.8f / Mathf.Max(1f, cruz.magnitude));
                c.Pontos.Add(new PontoDeAtividade { pos = pe, giro = GiroPara(cruz - pe), atividade = AtividadeDoNpc.Rezando, vagas = 1 });
                var tanque = KitDaCidadela.TanqueNaPraca(RaioDaPraca);
                var pt = tanque * (1f - 0.7f / Mathf.Max(1f, tanque.magnitude));
                c.Pontos.Add(new PontoDeAtividade
                {
                    pos = pt, giro = GiroPara(tanque - pt), atividade = AtividadeDoNpc.LavandoLouca, vagas = 1, deDia = true,
                });
            }

            // os barris com fogo: um em cada canto entre a praça e as fileiras (os da frente e um de trás com a luz) e, na serraria,
            // mais um no fim de cada ruela do lado
            int luzes = serraria ? 2 : 3;   // (a fogueira grande, mais a dos serradores na serraria: no máximo 4 luzes)
            float canto = RaioDaPraca * 0.79f;
            var cantos = new[] { new Vector3(canto, 0f, canto), new Vector3(-canto, 0f, canto), new Vector3(-canto, 0f, -canto), new Vector3(canto, 0f, -canto) };
            for (int k = 0; k < cantos.Length; k++)
            {
                c.Barris.Add((cantos[k], (float)r.NextDouble() * 360f));
                c.LuzNoBarril.Add(k < luzes);
            }
            if (serraria)
                foreach (float sx in new[] { -1f, 1f })
                {
                    c.Barris.Add((new Vector3(sx * (H - FimDaRuela - 2f), 0f, meiaRuela + 1f), (float)r.NextDouble() * 360f));
                    c.LuzNoBarril.Add(false);
                }

            // os varais de lâmpada: atravessando cada ruela, a 2,7 m, de uma frente de barraco à outra (só onde há barraco dos
            // dois lados: o fio não fica solto no ar), a cada ~7 m
            float travessa = meiaRuela + FolgaDaRuela;
            for (int i = 0; i < 4; i++)
            {
                var d = direcoes[i];
                var n = new Vector3(d.z, 0f, -d.x);
                float fim = (c.Ruelas[i].b - c.Ruelas[i].a).magnitude + RaioDaPraca;
                for (float t = RaioDaPraca + 2.5f; t < fim - 1f; t += serraria ? 9f : 7f)
                    if (BarracoNaRuela(c, d, n, t, -1f) && BarracoNaRuela(c, d, n, t, 1f))
                        c.Varais.Add((d * t - n * travessa + Vector3.up * 2.7f, d * t + n * travessa + Vector3.up * 2.6f));
            }

            // as lonas: uma em cada quarto, presa na cerca do lado, no meio do quarto
            for (int q = 0; q < 4; q++)
            {
                float sx = q == 0 || q == 3 ? 1f : -1f, sz = q < 2 ? 1f : -1f;
                var tam = new Vector2(3.5f + (float)r.NextDouble(), 2.6f);
                var pos = new Vector3(sx * (H - tam.y * 0.5f - 0.3f), 0f, sz * H * 0.55f);
                c.Lonas.Add((pos, sx > 0f ? 90f : -90f, tam));   // (o +z da lona, o lado preso, para a cerca)
            }

            // os guardas: 0 na passarela (em cima do portão), 1 no portão (no chão, por dentro), 2 e 3 nos andaimes de trás
            {
                var Mp = Em(c.Passarela.pos, c.Passarela.giro);
                var naPassarela = Mp.MultiplyPoint3x4(KitDaCidadela.GuardaNaPassarela);
                c.Guardas.Add(new PostoDoGuarda { pos = naPassarela, ronda = naPassarela, giro = 0f });
                c.Guardas.Add(new PostoDoGuarda { pos = new Vector3(3.4f, 0f, H - 2.4f), ronda = new Vector3(3.4f, 0f, H - FimDaRuelaDoPortao - 1f), giro = 0f });
                foreach (var (pos, giro) in c.Andaimes)
                {
                    var no = Em(pos, giro).MultiplyPoint3x4(KitDaCidadela.GuardaNoAndaime);
                    c.Guardas.Add(new PostoDoGuarda { pos = no, ronda = no, giro = giro + 180f });
                }
                while (c.Guardas.Count > Mathf.Max(guardas, 0) && c.Guardas.Count > 0) c.Guardas.RemoveAt(c.Guardas.Count - 1);
            }

            // a serraria: as 2 pilhas de toras nos quartos de trás (os cepos na frente), os 2 serradores e a fogueira deles
            if (serraria)
            {
                foreach (float sx in new[] { -1f, 1f })
                {
                    var pilha = new Vector3(sx * Mathf.Min(16f, H * 0.36f), 0f, -H * 0.72f);
                    c.PilhasDeToras.Add((pilha, 0f));
                    var lugar = pilha + KitDaCidadela.LenhadorNaPilha[sx < 0f ? 0 : 1];
                    c.Lenha.Add((lugar, 0f, pilha));
                    c.Pontos.Add(new PontoDeAtividade { pos = lugar, giro = 0f, atividade = AtividadeDoNpc.Nada, vagas = 1, deDia = true, lenha = true });
                }
                c.FogueiraDosSerradores = new Vector3(-Mathf.Min(16f, H * 0.36f) - 6f, 0f, -H * 0.72f + 1f);
                c.TemFogueiraDosSerradores = true;
            }
            return c;
        }

        // há um barraco do lado (lado) da ruela (d, n) cobrindo o ponto t dela (com 0,3 m de folga na quina)
        static bool BarracoNaRuela(PlantaDaCidadela c, Vector3 d, Vector3 n, float t, float lado)
        {
            foreach (var b in c.Barracos)
            {
                float ao = Vector3.Dot(b.pos, d), atravessa = Vector3.Dot(b.pos, n) * lado;
                if (atravessa > 0f && atravessa < LarguraDaRuela + 4f && Mathf.Abs(ao - t) < b.tam.x * 0.5f - 0.3f) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ as peças do montador (puras)

        /// <summary>O quarto do ponto (1: +x +z, 2: -x +z, 3: -x -z, 4: +x -z).</summary>
        public static int QuartoDe(Vector3 p) => p.x >= 0f ? (p.z >= 0f ? 1 : 4) : (p.z >= 0f ? 2 : 3);

        /// <summary>
        /// A malha e as colisões da peça <paramref name="peca"/> (0: a cerca, o portão, a passarela e os andaimes; 1..4: os
        /// quartos, com os trechos da cerca, os barracos, os barris, as lonas e os varais deles; a praça no quarto 1; as pilhas
        /// de toras na serraria), no quadro do acampamento (a peça fica no meio dele, com o giro dele). Puro (o Fazer, numa
        /// Task). Devolve os triângulos.
        /// </summary>
        public int FazerAPeca(int peca, MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, int semente)
        {
            int t0 = vis.Triangulos;
            var r = new System.Random(unchecked(semente * 31 + peca * 7 + 3));
            float H = Meia;
            if (peca == 0)
            {
                // o chão de terra batida dentro da cerca (como o do acampamento de hoje)
                vis.Caixa(Em(new Vector3(0f, 0.015f, 0f), 0f), new Vector3(2f * H + 1f, 0.05f, 2f * H + 1f), "Terra");
                KitDaCidadela.Portao(vis, col, Em(Portao.pos, Portao.giro), r, true);
                KitDaCidadela.Passarela(vis, col, Em(Passarela.pos, Passarela.giro), r, Serraria ? null : "NORTH SHORE");
                foreach (var (pos, giro) in Andaimes) KitDaCidadela.Andaime(vis, col, Em(pos, giro), r);
                // a placa NO GUNS INSIDE na cerca, por fora, do lado do portão
                KitDaCidadela.PlacaPendurada(vis, Em(new Vector3(5.6f, 1.9f, H + 0.12f), 180f), "NO GUNS INSIDE", 2.4f, 0.5f, "PlacaBranca", "PlacaVermelha");
                return vis.Triangulos - t0;
            }
            // os trechos da cerca de chapa do quarto (o contorno no sentido anti-horário: a direita é o lado de fora)
            float vao = KitDaCidadela.VaoDoPortao * 0.5f + 0.3f;
            switch (peca)
            {
                case 1:
                    KitDaCidadela.CercaDeChapa(vis, col, Matrix4x4.identity, new Vector3(H, 0f, 0f), new Vector3(H, 0f, H), r);
                    KitDaCidadela.CercaDeChapa(vis, col, Matrix4x4.identity, new Vector3(H, 0f, H), new Vector3(vao, 0f, H), r);
                    break;
                case 2:
                    KitDaCidadela.CercaDeChapa(vis, col, Matrix4x4.identity, new Vector3(-vao, 0f, H), new Vector3(-H, 0f, H), r);
                    KitDaCidadela.CercaDeChapa(vis, col, Matrix4x4.identity, new Vector3(-H, 0f, H), new Vector3(-H, 0f, 0f), r);
                    break;
                case 3:
                    KitDaCidadela.CercaDeChapa(vis, col, Matrix4x4.identity, new Vector3(-H, 0f, 0f), new Vector3(-H, 0f, -H), r);
                    KitDaCidadela.CercaDeChapa(vis, col, Matrix4x4.identity, new Vector3(-H, 0f, -H), new Vector3(0f, 0f, -H), r);
                    break;
                default:
                    KitDaCidadela.CercaDeChapa(vis, col, Matrix4x4.identity, new Vector3(0f, 0f, -H), new Vector3(H, 0f, -H), r);
                    KitDaCidadela.CercaDeChapa(vis, col, Matrix4x4.identity, new Vector3(H, 0f, -H), new Vector3(H, 0f, 0f), r);
                    break;
            }
            if (peca == 1) KitDaCidadela.Praca(vis, col, Matrix4x4.identity, RaioDaPraca, r);
            foreach (var b in Barracos)
                if (QuartoDe(b.pos) == peca)
                    KitDaCidadela.Barraco(vis, col, Em(b.pos, b.giro), b.tam, b.andar, b.variante, b.loja, r, b.loja ? b.placa : null);
            foreach (var (pos, giro) in Barris)
                if (QuartoDe(pos) == peca) KitDaCidadela.BarrilDeFogo(vis, col, Em(pos, giro), r);
            foreach (var (pos, giro, tam) in Lonas)
                if (QuartoDe(pos) == peca) KitDaCidadela.Lona(vis, col, Em(pos, giro), tam, r);
            foreach (var (a, b) in Varais)
                if (QuartoDe((a + b) * 0.5f + (a - b) * 0.01f) == peca) KitDaCidadela.Varal(vis, Matrix4x4.identity, a, b, r);
            foreach (var (pos, giro) in PilhasDeToras)
                if (QuartoDe(pos) == peca) KitDaCidadela.PilhaDeToras(vis, col, Em(pos, giro), true, unchecked(semente + (int)(pos.x * 7f)), true);
            return vis.Triangulos - t0;
        }

        /// <summary>Os fogos que a peça acende no Depois (no quadro do acampamento): o pé, a escala da fogueira e se tem a luz.</summary>
        public List<(Vector3 pos, float escala, bool luz, bool lenha)> FogosDaPeca(int peca)
        {
            var lista = new List<(Vector3, float, bool, bool)>();
            if (peca <= 0) return lista;
            if (peca == 1) lista.Add((FogueiraGrande, EscalaDaFogueiraGrande, true, true));
            if (TemFogueiraDosSerradores && QuartoDe(FogueiraDosSerradores) == peca) lista.Add((FogueiraDosSerradores, 1f, true, true));
            for (int k = 0; k < Barris.Count; k++)
                if (QuartoDe(Barris[k].pos) == peca)
                    lista.Add((Barris[k].pos + KitDaCidadela.FogoNoBarril, EscalaDoFogoNoBarril, LuzNoBarril[k], false));
            return lista;
        }

        // ------------------------------------------------------------------ as contas (à mão: sem o Quaternion e o TRS)

        /// <summary>A matriz de uma peça: a posição e o giro em y (graus), como o TRS sem escala.</summary>
        public static Matrix4x4 Em(Vector3 p, float giro)
        {
            float a = giro * Mathf.Deg2Rad, co = Mathf.Cos(a), se = Mathf.Sin(a);
            var m = Matrix4x4.identity;
            m.m00 = co; m.m02 = se;
            m.m20 = -se; m.m22 = co;
            m.m03 = p.x; m.m13 = p.y; m.m23 = p.z;
            return m;
        }

        /// <summary>O giro (graus) de quem olha na direção (no chão).</summary>
        public static float GiroPara(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
    }
}
