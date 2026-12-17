using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    // (11/12/2026, a Parte C do Docs/33, lote 1) As fazendas do oeste e do norte do mapa: o contrato que o menu do asset (C3), o
    // registro dos lugares (C1), o kit (K), o Planejar e o Montar (C3) e o C5 leem. Código puro, seguro em qualquer thread.
    // O desenho depende só do número e da semente do mapa (o menu precisa do tamanho dos lotes antes de escolher o lugar); o
    // estado depende das sementes dos lotes das casas (decidido no jogo).

    /// <summary>O desenho de uma fazenda (só cresce no fim).</summary>
    public enum DesenhoDaFazenda : byte { Sullivan = 0, Leiteira = 1, DoMilho = 2, SitioDeFeno = 3, SitioAntigo = 4 }

    /// <summary>O estado de uma fazenda depois dos 5 anos (só cresce no fim).</summary>
    public enum EstadoDaFazenda : byte { Intacta = 0, Saqueada = 1, Queimada = 2, Fortificada = 3 }

    /// <summary>Como está o milharal.</summary>
    public enum EstadoDoMilharal : byte { Alto = 0, Colhido = 1, Queimado = 2 }

    /// <summary>As medidas de um desenho (o K faz as peças nelas; o menu do C3 escreve os lotes nesses tamanhos).</summary>
    public struct MedidasDoDesenho
    {
        /// <summary>(frente, fundo) dos lotes, m.</summary>
        public Vector2 LoteDaCasa, LoteDoCeleiro;
        /// <summary>Entre os 2 lotes, m.</summary>
        public float Entre;
        /// <summary>(largura, fundo) do celeiro (no sítio de feno, o galpão aberto), m.</summary>
        public Vector2 Celeiro;
        /// <summary>A parede, m (a cumeeira do telhado holandês ~ parede + 5).</summary>
        public float AlturaDoCeleiro;
        /// <summary>(largura, fundo), m; 0 = sem milharal.</summary>
        public Vector2 Milharal;
        /// <summary>O u do meio do milharal em relação ao meio do par, m (0: atrás do meio; negativo: atrás da casa).</summary>
        public float DeslocamentoDoMilharal;
        /// <summary>0, 1 ou 2.</summary>
        public int Silos;
        public bool Moinho, Trator;
        /// <summary>O galpão de feno aberto no lugar do celeiro fechado.</summary>
        public bool GalpaoAberto;
    }

    /// <summary>O que o Planejar e o Montar precisam de um lote de fazenda (vai no PlanoDaObra.Fazenda, do C3).</summary>
    public sealed class FazendaDoLote
    {
        /// <summary>1..8.</summary>
        public int Numero;
        /// <summary>O 2º lote do par (o nome "celeiro").</summary>
        public bool EhCeleiro;
        public DesenhoDaFazenda Desenho;
        public EstadoDaFazenda Estado;
        /// <summary>"fazenda"/"celeiro", "casa da leiteira"/"celeiro da leiteira", ... (o Plano.Especial).</summary>
        public string TipoDoEspecial;
    }

    /// <summary>Onde vai um baú ou um caixote (nas coordenadas da obra, já espelhadas). Forma: 0 baú, 1 caixote.</summary>
    public struct PontoDeCaixa
    {
        public Vector3 Lugar;
        public float Giro;
        public byte Forma;
        public int Unidade;
    }

    /// <summary>Uma peça que gira (o rotor do moinho), à parte da malha da obra (nas coordenadas da obra).</summary>
    public struct PecaQueGira
    {
        public MalhaDeObra Malha;
        public Vector3 Lugar;
        public Quaternion Giro;
        public string Nome;
    }

    public static class FazendasDaParteC
    {
        /// <summary>Os nomes das famílias das 8 fazendas (a Farm N é Nomes[N - 1]).</summary>
        public static readonly string[] Nomes = { "Sullivan", "Harlan", "Mercer", "Brandt", "Whitlock", "Dawson", "Kowalski", "Petersen" };

        /// <summary>Quantas fazendas o mapa tem.</summary>
        public const int Quantas = 8;

        /// <summary>Até o C5, só a Sullivan tinha o desenho inteiro: as outras 7 saíam neutras e com o lugar desligado. (11/12/2026,
        /// o C5: as 8 prontas, cada uma com o desenho e o estado dela.)</summary>
        public const bool AsSeteProntas = true;

        // a tabela dos desenhos (o projeto, 5.2)
        static readonly MedidasDoDesenho _sullivan = new MedidasDoDesenho
        {
            LoteDaCasa = new Vector2(28f, 26f), LoteDoCeleiro = new Vector2(34f, 36f), Entre = 6f,
            Celeiro = new Vector2(14f, 18f), AlturaDoCeleiro = 5.5f, Milharal = new Vector2(50f, 70f), DeslocamentoDoMilharal = 0f,
            Silos = 1, Moinho = true, Trator = true,
        };
        static readonly MedidasDoDesenho _leiteira = new MedidasDoDesenho
        {
            LoteDaCasa = new Vector2(28f, 26f), LoteDoCeleiro = new Vector2(36f, 42f), Entre = 6f,
            Celeiro = new Vector2(16f, 24f), AlturaDoCeleiro = 6.5f, Milharal = new Vector2(30f, 40f),
            DeslocamentoDoMilharal = MeioDaCasa(28f, 6f, 36f), Silos = 2, Moinho = false, Trator = false,
        };
        static readonly MedidasDoDesenho _doMilho = new MedidasDoDesenho
        {
            LoteDaCasa = new Vector2(28f, 26f), LoteDoCeleiro = new Vector2(34f, 36f), Entre = 6f,
            Celeiro = new Vector2(14f, 18f), AlturaDoCeleiro = 5.5f, Milharal = new Vector2(70f, 90f), DeslocamentoDoMilharal = 0f,
            Silos = 1, Moinho = true, Trator = true,
        };
        static readonly MedidasDoDesenho _sitioDeFeno = new MedidasDoDesenho
        {
            LoteDaCasa = new Vector2(28f, 26f), LoteDoCeleiro = new Vector2(30f, 30f), Entre = 6f,
            Celeiro = new Vector2(12f, 10f), AlturaDoCeleiro = 4.5f, Milharal = new Vector2(30f, 30f),
            DeslocamentoDoMilharal = MeioDaCasa(28f, 6f, 30f), Silos = 0, Moinho = false, Trator = true, GalpaoAberto = true,
        };
        // o sítio antigo da West Shore (o lote "sitio" de 30 × 30, sem celeiro e sem milharal)
        static readonly MedidasDoDesenho _sitioAntigo = new MedidasDoDesenho
        {
            LoteDaCasa = new Vector2(30f, 30f), LoteDoCeleiro = Vector2.zero, Entre = 0f,
            Celeiro = Vector2.zero, AlturaDoCeleiro = 0f, Milharal = Vector2.zero, DeslocamentoDoMilharal = 0f,
            Silos = 0, Moinho = false, Trator = false,
        };

        // o u do meio da casa no quadro do par (a origem no meio das duas frentes: a casa à esquerda, em -d/2)
        static float MeioDaCasa(float casa, float entre, float celeiro) => -(casa * 0.5f + entre + celeiro * 0.5f) * 0.5f;

        /// <summary>A tabela do projeto (5.2).</summary>
        public static MedidasDoDesenho Medidas(DesenhoDaFazenda d) => d switch
        {
            DesenhoDaFazenda.Sullivan => _sullivan,
            DesenhoDaFazenda.Leiteira => _leiteira,
            DesenhoDaFazenda.DoMilho => _doMilho,
            DesenhoDaFazenda.SitioDeFeno => _sitioDeFeno,
            _ => _sitioAntigo,
        };

        /// <summary>
        /// O u do meio de um lote no quadro do par (a origem no meio das duas frentes; u ao longo da estrada, a casa à esquerda
        /// de quem olha da estrada, em u negativo). O menu do C3 põe os lotes por aqui.
        /// </summary>
        public static float MeioDoLote(DesenhoDaFazenda d, bool celeiro)
        {
            var m = Medidas(d);
            if (m.LoteDoCeleiro.x <= 0f) return 0f;
            float dist = m.LoteDaCasa.x * 0.5f + m.Entre + m.LoteDoCeleiro.x * 0.5f;
            return celeiro ? dist * 0.5f : -dist * 0.5f;
        }

        /// <summary>
        /// O desenho da Farm N: a 1 é a Sullivan, a 2 a Leiteira (a da perua); as 3–8 são a lista [Leiteira, DoMilho, DoMilho,
        /// SitioDeFeno, SitioDeFeno, X], com X sorteado entre os três, embaralhada pela semente do mapa (pelo menos 2 de cada).
        /// </summary>
        public static DesenhoDaFazenda DesenhoDe(int numero, int sementeDoMapa)
        {
            if (numero <= 1) return DesenhoDaFazenda.Sullivan;
            if (numero == 2) return DesenhoDaFazenda.Leiteira;
            if (numero > Quantas) return DesenhoDaFazenda.Sullivan;
            uint s = Mistura((uint)sementeDoMapa, 0x46415244u);   // "FARD"
            var lista = new DesenhoDaFazenda[]
            {
                DesenhoDaFazenda.Leiteira, DesenhoDaFazenda.DoMilho, DesenhoDaFazenda.DoMilho,
                DesenhoDaFazenda.SitioDeFeno, DesenhoDaFazenda.SitioDeFeno, (DesenhoDaFazenda)(1 + (int)(Mistura(s, 1u) % 3u)),
            };
            for (int k = lista.Length - 1; k > 0; k--)
            {
                int j = (int)(Mistura(s, (uint)(100 + k)) % (uint)(k + 1));
                (lista[k], lista[j]) = (lista[j], lista[k]);
            }
            return lista[numero - 3];
        }

        /// <summary>
        /// Os estados das 8 de uma vez (o índice 0 é a Farm 1): a Farm 1 sempre Intacta; a Farm 2 Intacta ou Saqueada (é a da
        /// perua); nas 7 (Farms 2–8), pelo menos 1 de cada estado, e o resto pelas chances Intacta 25%, Saqueada 35%,
        /// Queimada 15%, Fortificada 25%, pelas sementes das casas. Uma semente que falta (0) usa o número da fazenda.
        /// </summary>
        public static EstadoDaFazenda[] Estados(int sementeDoMapa, int[] sementesDasCasas)
        {
            var e = new EstadoDaFazenda[Quantas];
            uint baseDoMapa = Mistura((uint)sementeDoMapa, 0x45535444u);   // "ESTD"
            uint Sorte(int numero)
            {
                int i = numero - 1;
                uint sc = sementesDasCasas != null && i < sementesDasCasas.Length && sementesDasCasas[i] != 0 ? (uint)sementesDasCasas[i] : (uint)(numero * 7919);
                return Mistura(baseDoMapa, sc);
            }
            e[0] = EstadoDaFazenda.Intacta;
            // a Farm 2: Intacta ou Saqueada, nas proporções de 25 para 35
            e[1] = Sorte(2) % 60u < 25u ? EstadoDaFazenda.Intacta : EstadoDaFazenda.Saqueada;
            // as Farms 3–8: primeiro os estados que faltam (um em cada, na ordem embaralhada pelas sementes), depois as chances
            var ordem = new List<int> { 3, 4, 5, 6, 7, 8 };
            ordem.Sort((a, b) => Sorte(a).CompareTo(Sorte(b)));
            var faltam = new List<EstadoDaFazenda> { EstadoDaFazenda.Intacta, EstadoDaFazenda.Saqueada, EstadoDaFazenda.Queimada, EstadoDaFazenda.Fortificada };
            faltam.Remove(e[1]);
            for (int k = 0; k < ordem.Count; k++)
            {
                int n = ordem[k];
                if (k < faltam.Count) e[n - 1] = faltam[k];
                else e[n - 1] = PelasChances(Mistura(Sorte(n), 0x43484Eu) % 100u);
            }
            return e;
        }

        static EstadoDaFazenda PelasChances(uint r) =>
            r < 25u ? EstadoDaFazenda.Intacta : r < 60u ? EstadoDaFazenda.Saqueada : r < 75u ? EstadoDaFazenda.Queimada : EstadoDaFazenda.Fortificada;

        /// <summary>Se o lote é de uma fazenda ("Farm N").</summary>
        public static bool EhFazenda(LoteDoMapa l) => l != null && l.cidade != null && l.cidade.StartsWith("Farm ");

        /// <summary>O N do "Farm N" (0 se não for de fazenda).</summary>
        public static int NumeroDe(LoteDoMapa l)
        {
            if (!EhFazenda(l)) return 0;
            return int.TryParse(l.cidade.Substring(5).Trim(), out int n) && n >= 1 && n <= Quantas ? n : 0;
        }

        /// <summary>O nome na tela ("Fazenda Sullivan"); nas frases, com o artigo: "a Fazenda Sullivan".</summary>
        public static string NomeNaTela(int numero) => numero >= 1 && numero <= Quantas ? $"Fazenda {Nomes[numero - 1]}" : "Fazenda";

        /// <summary>A placa (em inglês): "SULLIVAN", "MERCER DAIRY", "HARLAN CORN", "BRANDT HAY".</summary>
        public static string Placa(int numero, DesenhoDaFazenda d)
        {
            string nome = numero >= 1 && numero <= Quantas ? Nomes[numero - 1].ToUpperInvariant() : "FARM";
            return d switch
            {
                DesenhoDaFazenda.Leiteira => nome + " DAIRY",
                DesenhoDaFazenda.DoMilho => nome + " CORN",
                DesenhoDaFazenda.SitioDeFeno => nome + " HAY",
                _ => nome,
            };
        }

        /// <summary>O milharal pela época e pelo estado: no Antes, alto; a fortificada, colhido; a queimada, queimado.</summary>
        public static EstadoDoMilharal Milharal(EstadoDaFazenda e, bool antes) =>
            antes ? EstadoDoMilharal.Alto : e == EstadoDaFazenda.Fortificada ? EstadoDoMilharal.Colhido
            : e == EstadoDaFazenda.Queimada ? EstadoDoMilharal.Queimado : EstadoDoMilharal.Alto;

        /// <summary>O tipo do especial (o Plano.Especial) de um lote da fazenda, pelo desenho.</summary>
        public static string TipoDoEspecial(DesenhoDaFazenda d, bool celeiro) => d switch
        {
            DesenhoDaFazenda.Leiteira => celeiro ? "celeiro da leiteira" : "casa da leiteira",
            DesenhoDaFazenda.DoMilho => celeiro ? "celeiro do milho" : "casa do milho",
            DesenhoDaFazenda.SitioDeFeno => celeiro ? "galpao do feno" : "casa do feno",
            _ => celeiro ? "celeiro" : "fazenda",
        };

        /// <summary>
        /// A "Farm N" de um lote, ou null. Lê os lotes da lista (uma passada) para as sementes das casas e os estados. Até o C5
        /// (<see cref="AsSeteProntas"/> falso), as Farms 2–8 saem com o tipo neutro ("fazenda"/"celeiro") e Intactas, mas com
        /// o desenho de verdade (os lotes já estão no tamanho final).
        /// </summary>
        public static FazendaDoLote DoLote(MapaDeLakewood mapa, IReadOnlyList<LoteDoMapa> lotes, LoteDoMapa l)
        {
            int n = NumeroDe(l);
            if (n == 0) return null;
            int semente = mapa != null ? mapa.semente : 0;
            var f = new FazendaDoLote
            {
                Numero = n,
                EhCeleiro = l.nome == "celeiro",
                Desenho = DesenhoDe(n, semente),
            };
            bool pronta = n == 1 || AsSeteProntas;
            f.Estado = pronta ? Estados(semente, SementesDasCasas(lotes))[n - 1] : EstadoDaFazenda.Intacta;
            f.TipoDoEspecial = pronta ? TipoDoEspecial(f.Desenho, f.EhCeleiro) : TipoDoEspecial(DesenhoDaFazenda.Sullivan, f.EhCeleiro);
            return f;
        }

        /// <summary>As sementes dos lotes das casas das 8 fazendas (o índice 0 é a Farm 1; 0 onde falta).</summary>
        public static int[] SementesDasCasas(IReadOnlyList<LoteDoMapa> lotes)
        {
            var s = new int[Quantas];
            if (lotes == null) return s;
            for (int i = 0; i < lotes.Count; i++)
            {
                var l = lotes[i];
                int n = NumeroDe(l);
                if (n == 0 || l.nome == "celeiro") continue;
                s[n - 1] = l.semente;
            }
            return s;
        }

        // um misturador de 32 bits (o mesmo em qualquer máquina e em qualquer thread; o System.Random não entra no contrato)
        static uint Mistura(uint a, uint b)
        {
            unchecked
            {
                uint h = a * 0x9E3779B1u ^ (b + 0x7F4A7C15u + (a << 6) + (a >> 2));
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
