using System;
using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.Sobreviventes
{
    // Os contratos da Parte C, lote 2 (11/12/2026, a Parte C, lote 2: as etapas 6 a 9 do Docs/33). Este arquivo é do D0: os
    // outros módulos (D6a, D6b, D7a, D7b, D8, D9a, D9b) leem e se inscrevem nos ganchos, sem mudar o que está aqui. A rede e o
    // save ficam no SobreviventesDoMundo.Lote2.cs; o registro dos 3 lugares novos, no LugaresDaParteC.cs (o assembly do Mundo).

    /// <summary>O jeito do acampamento (11/12/2026, a Parte C, lote 2). Só cresce no fim (o lote 3 põe Rival = 2).</summary>
    public enum EstiloDoAcampamento : byte { Comum = 0, Cidadela = 1 }

    /// <summary>Como a invasão aconteceu (11/12/2026, a Parte C, lote 2). Só cresce no fim.</summary>
    public enum ComoFoiAInvasao : byte { NoPapel = 0, APe = 1, DeCarro = 2 }

    /// <summary>Como a invasão acabou (11/12/2026, a Parte C, lote 2). Só cresce no fim.</summary>
    public enum FimDaInvasao : byte { Aguentou = 0, Entraram = 1, Fugiram = 2, Adiada = 3 }

    /// <summary>
    /// Um relatório de invasão (11/12/2026, a Parte C, lote 2), na rede (memcpy) e no save (o RelatorioSalvo). No máximo
    /// <see cref="RegrasDoLote2.Relatorios"/> na lista (os mais novos; o mais velho sai).
    /// </summary>
    public struct RelatorioDaInvasao : INetworkSerializeByMemcpy, IEquatable<RelatorioDaInvasao>
    {
        public ushort dia;
        public byte hora;
        /// <summary>ComoFoiAInvasao e FimDaInvasao.</summary>
        public byte como, fim;
        public byte invasores, mortosDeles;
        /// <summary>O id da ficha ferida (0 = ninguém).</summary>
        public ushort ferido1, ferido2;
        /// <summary>O id da ficha morta (0 = ninguém).</summary>
        public ushort morto;
        /// <summary>O id da ficha que segurou (0 = ninguém).</summary>
        public ushort heroi;
        public byte comidaLevada;
        /// <summary>0..100: quanto a construção mais batida perdeu (%).</summary>
        public byte muroPerdido;
        /// <summary>1: a mais batida foi um portão.</summary>
        public byte eraPortao;
        /// <summary>A semente do líder (o nome no texto, quando ele morreu na vista).</summary>
        public int semente;

        public ComoFoiAInvasao Como => (ComoFoiAInvasao)como;
        public FimDaInvasao Fim => (FimDaInvasao)fim;

        public bool Equals(RelatorioDaInvasao o) =>
            dia == o.dia && hora == o.hora && como == o.como && fim == o.fim && invasores == o.invasores && mortosDeles == o.mortosDeles
            && ferido1 == o.ferido1 && ferido2 == o.ferido2 && morto == o.morto && heroi == o.heroi && comidaLevada == o.comidaLevada
            && muroPerdido == o.muroPerdido && eraPortao == o.eraPortao && semente == o.semente;

        public override bool Equals(object o) => o is RelatorioDaInvasao r && Equals(r);
        public override int GetHashCode() => (dia << 8 | hora) ^ semente;
    }

    /// <summary>O estado de uma base aliada (11/12/2026, a Parte C, lote 2), na rede (memcpy) e no save (o BaseAliadaSalva).</summary>
    public struct BaseAliadaNaRede : INetworkSerializeByMemcpy, IEquatable<BaseAliadaNaRede>
    {
        /// <summary>O índice do lugar no registro (LugarDaParteC.Indice).</summary>
        public byte lugar;
        /// <summary>Quantos pedidos já foram entregues (para no 250).</summary>
        public byte pedidos;
        /// <summary>O TipoDePedido do pedido aberto; <see cref="RegrasDoLote2.SemPedido"/> (255) = nenhum.</summary>
        public byte pedido;
        /// <summary>O Item (Loot.Item) do pedido aberto e quantos.</summary>
        public ushort item;
        public byte quantos;
        /// <summary>1: o recrutado da base já saiu.</summary>
        public byte recrutou;
        /// <summary>O dia em que o pedido abriu (um novo a cada RegrasDoLote2.DiasEntrePedidos depois de entregue).</summary>
        public ushort diaDoPedido;

        public bool TemPedido => pedido != RegrasDoLote2.SemPedido;

        public bool Equals(BaseAliadaNaRede o) =>
            lugar == o.lugar && pedidos == o.pedidos && pedido == o.pedido && item == o.item && quantos == o.quantos
            && recrutou == o.recrutou && diaDoPedido == o.diaDoPedido;

        public override bool Equals(object o) => o is BaseAliadaNaRede b && Equals(b);
        public override int GetHashCode() => lugar << 24 | pedidos << 16 | item;

        /// <summary>A base de fábrica (o save velho, a serraria nova): nenhum pedido entregue, nenhum aberto, ninguém recrutado.</summary>
        public static BaseAliadaNaRede DeFabrica(int lugar) => new BaseAliadaNaRede
        {
            lugar = (byte)Mathf.Clamp(lugar, 0, 255), pedidos = 0, pedido = RegrasDoLote2.SemPedido, item = 0, quantos = 0, recrutou = 0,
            diaDoPedido = 0,
        };
    }

    /// <summary>Os números do lote 2 (11/12/2026, a Parte C, lote 2: a seção 15 do projeto), todos const.</summary>
    public static class RegrasDoLote2
    {
        // ---------------------------------------------------------------- os relatórios (5.5, 8.4)
        /// <summary>Na rede e no save (os mais novos).</summary>
        public const int Relatorios = 8;
        /// <summary>No caderno.</summary>
        public const int RelatoriosNoCaderno = 5;

        // ---------------------------------------------------------------- o ritmo das invasões (8.1)
        /// <summary>A primeira, dias depois do núcleo; na sobrevivência, nunca antes do dia 6.</summary>
        public const int PrimeiraDepoisDe = 4, PrimeiraNaSobrevivenciaNuncaAntesDo = 6;
        public const int IntervaloMin = 3, IntervaloMax = 6;
        /// <summary>A janela da noite (22h às 4h).</summary>
        public const int HoraDeComecar = 22, HoraDeAcabar = 4;
        /// <summary>A vista e o sono (m do núcleo).</summary>
        public const float PertoDoRefugio = 250f;
        public const int ForcaMinima = 3, ForcaMaxima = 6, TetoDeNpcs = 30;
        /// <summary>Onde os invasores a pé nascem (m do núcleo).</summary>
        public const float NasceDe = 85f, NasceAte = 100f;
        /// <summary>O lado da âncora de NavMesh da invasão (m).</summary>
        public const float LadoDaAncora = 220f;
        /// <summary>O aviso quando o primeiro entra a esta distância do núcleo (m).</summary>
        public const float AvisoA = 60f;
        /// <summary>Segundos de Time.time depois de nascer.</summary>
        public const float DuracaoMaxima = 360f;

        // ---------------------------------------------------------------- a cabeça (7.2, 7.7, 7.9, 7.10)
        public const float FogeComMetade = 0.5f;
        /// <summary>O golpe do invasor no muro e no portão (vida) e a cada quantos segundos.</summary>
        public const float GolpeDoInvasor = 5f, GolpeDoInvasorACada = 2f;
        /// <summary>A explosão nas construções (8.3): o dano no meio e na beira do raio.</summary>
        public const float DanoNoMeio = 400f, DanoNaBeira = 60f;
        /// <summary>O cérebro lento: pensa a cada 0,3–0,5 s; um zumbi a 25 m acorda.</summary>
        public const float PensarLentoDe = 0.3f, PensarLentoAte = 0.5f, ZumbiAcorda = 25f;
        public const int NpcsVistosPorOlhada = 4;
        public const float VistaNpcDeDia = 90f, VistaNpcDeNoite = 40f;

        // ---------------------------------------------------------------- as bases aliadas (9.2, 10.2–10.5)
        /// <summary>A portaria em degraus (m) e o tempo mirando num morador para ficar hostil (s).</summary>
        public const float PortariaLonge = 25f, PortariaPerto = 10f, MiraHostil = 2f;
        /// <summary>O segundo acerto em até 10 s deixa a cidadela hostil.</summary>
        public const float TempoDoFogoAmigo = 10f;
        public const float EspecialidadeDesconto = 0.8f;
        public const int EspecialidadeEstoque = 2;
        public const float PrecoDaSerrariaNaSobrevivencia = 1.25f;
        public const int DiasEntrePedidos = 2;
        /// <summary>A paga do pedido: 1,5 × o preço de venda.</summary>
        public const float PagaDoPedido = 1.5f;
        /// <summary>O BaseAliadaNaRede.pedido sem pedido aberto.</summary>
        public const byte SemPedido = 255;
        /// <summary>Os pedidos entregues param de contar aqui.</summary>
        public const int PedidosNoMaximo = 250;
        /// <summary>A troca de ponto de atividade na cidadela (s).</summary>
        public const float PoseDe = 60f, PoseAte = 120f;

        // ---------------------------------------------------------------- a pedreira (13.5)
        public const int GuardasDaPedreira = 8;
        /// <summary>Os guardas mortos voltam depois destes dias.</summary>
        public const int ReforcoDaPedreira = 3;
        public const float PedreiraAparece = 320f, PedreiraSai = 400f;
        public const float AvisoDeDia = 90f, AvisoDeNoite = 30f, TempoDoAviso = 6f, TiroDeDia = 45f, TiroDeNoite = 20f, AvisoRepete = 60f;

        // ---------------------------------------------------------------- a perua e os olheiros (14.1, 14.2)
        public const float CarroNasceDe = 120f, CarroNasceAte = 150f, CarroDesceA = 12f;
        public const float OlheirosDe = 110f, OlheirosAte = 130f;
        public const int AdiaComOlheiros = 2;
    }

    /// <summary>
    /// Os ganchos entre os módulos do lote 2 (11/12/2026, a Parte C, lote 2; o molde do GanchosDaParteC). Quem se inscreve faz
    /// no OnEnable (+=) e sai no OnDisable (-=); os getters (Func) são postos pelo dono no OnEnable e tirados no OnDisable; quem
    /// chama confere null. Todos zeram no SubsystemRegistration (o Play não recarrega o domínio). Não zeram no
    /// GanchosDaParteC.AoComecarAPartida: são inscrições dos componentes do objeto Mundo (que não recarrega entre as partidas),
    /// não estado de partida; cada dono zera o seu estado de partida no AoComecarAPartida.
    /// </summary>
    public static class GanchosDoLote2
    {
        /// <summary>Uma invasão acabou (no anfitrião): o relatório já entrou na lista (o D6b chama). O lote 3 ouve.</summary>
        public static Action<RelatorioDaInvasao> AoAcabarAInvasao;

        /// <summary>O estilo de um acampamento mudou (nas duas máquinas; o D7a chama): o índice dele.</summary>
        public static Action<int> AoMudarOEstilo;

        /// <summary>
        /// Só no anfitrião: o dia marcado da próxima invasão (−1 = nenhum), para o save (o LugarSalvo.diaDaInvasao da Pedreira).
        /// Posto pelo D6b (o InvasoesDoMundo). Sem ele, o save passa adiante o que veio do save.
        /// </summary>
        public static Func<int> DiaDaInvasao;

        /// <summary>
        /// Só no anfitrião: os guardas mortos da pedreira (um bit por posto) e o dia em que voltam (−1 = nenhum), para o save
        /// (o LugarSalvo.guardasMortos e diaDosGuardas da Pedreira). Posto pelo D9a (o PedreiraDoMundo).
        /// </summary>
        public static Func<(int guardasMortos, int diaDosGuardas)> GuardasDaPedreira;

        /// <summary>
        /// Só no anfitrião, no primeiro quadro com a Parte C ligada (o AplicarOLote2, depois dos estados dos lugares): o que veio
        /// do save da Pedreira — o dia da invasão (−1), os guardas mortos (0) e o dia deles (−1); num jogo novo, esses mesmos
        /// valores. O D6b e o D9a ouvem.
        /// </summary>
        public static Action<int, int, int> AoRestaurar;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar()
        {
            AoAcabarAInvasao = null;
            AoMudarOEstilo = null;
            DiaDaInvasao = null;
            GuardasDaPedreira = null;
            AoRestaurar = null;
        }
    }
}
