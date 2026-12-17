using System;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Sobreviventes
{
    // Os contratos da Parte C, lote 3 (12/12/2026, a Parte C, lote 3: as etapas 10 a 13 do Docs/33). Este arquivo é do F0: os
    // outros módulos (F10a, F10b, F11a, F11b; na onda 2, F12, F13, F11c e R3) leem e se inscrevem nos ganchos, sem mudar o que
    // está aqui. A rede e o save ficam no SobreviventesDoMundo.Lote3.cs; o registro dos 7 lugares novos e os nomes, no
    // LugaresDaParteC.cs; a geometria (a gota, os setores, a mãe, os lotes da cidade, as escadas), no DesenhoDoLote3.cs e no
    // LotesDaCidadeDoCla.cs (os três no assembly do Mundo, que não vê este).

    /// <summary>A fase da arena da pedreira (12/12/2026, a Parte C, lote 3; o F12, onda 2). Só cresce no fim.</summary>
    public enum FaseDaArena : byte { Calma = 0, Chamando = 1, Luta = 2, Fim = 3 }

    /// <summary>
    /// O que vai pela rede no lote 3 (12/12/2026, a Parte C, lote 3): uma NetworkVariable no SobreviventesDoMundo.Lote3.cs; só
    /// o anfitrião escreve (<see cref="SobreviventesDoMundo.MudarOLote3"/>). Os campos da arena e do gerador são da onda 2: existem
    /// já, para a versão da rede subir uma vez só (45 → 46). Não é salvo (o gerador e a arena voltam parados e Calma).
    /// </summary>
    public struct Lote3NaRede : INetworkSerializeByMemcpy, IEquatable<Lote3NaRede>
    {
        /// <summary>A <see cref="FaseDaArena"/> (onda 2).</summary>
        public byte faseDaArena;
        /// <summary>O número da luta (as legendas e o gladiador saem dele; onda 2).</summary>
        public byte luta;
        /// <summary>A arma do gladiador: 0 faca, 1 machado, 2 bastão (onda 2).</summary>
        public byte armaDoGladiador;
        /// <summary>1: o chefe da arena está solto da corrente (onda 2).</summary>
        public byte correnteSolta;
        /// <summary>(onda 1, o F11b) O bit h: a casa h da cidade do clã tem alguém vivo (as lamparinas, nas duas máquinas).</summary>
        public byte casasVivas;
        /// <summary>O tempo da rede (o ServerTime) em que a fase da arena começou (onda 2).</summary>
        public double faseDesde;
        /// <summary>O tempo da rede até quando o gerador da usina roda (0: parado; onda 2).</summary>
        public double geradorAte;

        public FaseDaArena Fase => (FaseDaArena)faseDaArena;

        /// <summary>A casa h (0 a 7) tem alguém vivo.</summary>
        public bool CasaViva(int h) => h >= 0 && h < 8 && (casasVivas & (1 << h)) != 0;

        public bool Equals(Lote3NaRede o) =>
            faseDaArena == o.faseDaArena && luta == o.luta && armaDoGladiador == o.armaDoGladiador && correnteSolta == o.correnteSolta
            && casasVivas == o.casasVivas && faseDesde.Equals(o.faseDesde) && geradorAte.Equals(o.geradorAte);

        public override bool Equals(object obj) => obj is Lote3NaRede o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = faseDaArena | (luta << 8) | (armaDoGladiador << 16) | (correnteSolta << 24);
                h = h * 31 + casasVivas;
                h = h * 31 + faseDesde.GetHashCode();
                return h * 31 + geradorAte.GetHashCode();
            }
        }
    }

    /// <summary>
    /// Os números de jogo do lote 3 (12/12/2026, a Parte C, lote 3: a seção 15 do projeto), todos const. A geometria (a gota da
    /// cerca, os rombos, os setores, a mãe, os lotes da cidade, as escadas, a placa) mora no Mundo (DesenhoDoLote3 e
    /// LotesDaCidadeDoCla): os números que existem lá são lidos de lá, não repetidos.
    /// </summary>
    public static class RegrasDoLote3
    {
        // ---------------------------------------------------------------- o forte: a cerca (7.1, 7.3)
        public const float PedacoDaCerca = DesenhoDoLote3.PedacoDaCerca;   // m por peça (32 pedaços seguidos de 107,7)
        public const float CaixaDaCerca = 9f;                               // m por caixa de colisão
        public const float AlturaDaCerca = 3.2f;
        public const float Aceiro = DesenhoDoLote3.Aceiro;
        public const float VaoDoPortao = DesenhoDoLote3.VaoDoPortao;
        public const int CarrosNaFila = 7, MalasQueAbrem = 3;

        // ---------------------------------------------------------------- o forte: o montador (m)
        public const float MontarCerca = 380f, SairCerca = 440f;
        public const float MontarConcertina = 90f, SairConcertina = 120f;
        public const float MontarCasco = 450f, SairCasco = 520f;            // os cascos dos setores, o portão
        public const float MontarMiudo = 110f, SairMiudo = 140f;            // o miúdo e o "CLEAR"
        public const float MontarUrubus = 1500f, SairUrubus = 1600f;

        // ---------------------------------------------------------------- o forte: os zumbis (8.1)
        public const int VagasDoSetor = 30, VagasDoComando = 18;
        public const int VivosNoSetor = 16;
        public const float AncorarOSetor = 140f, PovoarOSetor = 130f;
        public const float LongeDaProvisoria = 25f;                         // m (as vagas do S5)

        // ---------------------------------------------------------------- o soldado (8.2)
        public const float ChanceDoSoldado = 0.35f, ChanceDoSoldadoNoTrabalho = 0.5f;
        public const float ColeteNoTronco = 0.5f, CapaceteNaBranca = 0.6f, SegundosDoCapaceteNoChao = 20f;

        // ---------------------------------------------------------------- o saque (8.5)
        public const float FatorDasArmasFortes = 5f, ChanceDaArmaNoCaixote = 0.5f;
        public const float ChanceDaCaixaVazia = 0.25f;                      // 1011 e 1014

        // ---------------------------------------------------------------- o rádio e a legenda do setor (m, s, m)
        public const float RadioAte = 20f, RadioACada = 45f, LegendaDoSetorAte = 200f;

        // ---------------------------------------------------------------- a cidade do clã (9, 10)
        public const int CasasDaCidade = LotesDaCidadeDoCla.Casas;
        public const float LoteDaCasa = LotesDaCidadeDoCla.LadoDoLote;
        public const int MoradoresPorCasaDe = 1, MoradoresPorCasaAte = 3;
        public const float PovoarACasaAte = 45f, SairDaCasaAlem = 80f, SegundosParaSair = 20f;
        public const float OsDeForaAte = 250f, OsDeForaSaemAlem = 300f, VistaDosDeFora = 120f;   // m (de 8h a 18h)
        public const int TetoDoCla = 14;                                    // os guardas presentes + os moradores
        public const int DiasDaCasa = 4;                                    // o reforço, por casa, da última morte
        public const float VistaDormindo = 2.5f, OuvidoEmCasa = 4f, AcordaComTiroA = 10f;

        // ---------------------------------------------------------------- a arena (11; onda 2)
        public const int LutaDas = 21, LutaAte = 23, NoitesEntreLutas = 2;  // h, h, noites
        public const float LutaPertoDe = 300f, PistaDaLutaAte = 600f;
        public const float SegundosChamando = 90f, SegundosDeLuta = 240f, SegundosDoFim = 60f;
        public const int PlateiaMaxima = 6;
        public const float BarulhoDaLuta = 60f, BarulhoACada = 20f;         // m, s
        public const int HordaDaLutaDe = 8, HordaDaLutaAte = 12, OcosQueImpedemAHorda = 30;
        public const float CorrenteDoChefe = 6f, PassoDoAcorrentado = 1.2f; // m, m/s
        public const float CorrenteArrebentaComDano = 0.25f;                // da vida
        public const int DiasDoChefeDaArena = 3, VivosNaArena = 13;

        // ---------------------------------------------------------------- a usina (12; onda 2)
        public const float MontarUsinaDentro = 80f, SairUsinaDentro = 100f, MontarPortaDaUsina = 700f;
        public const int VivosNaUsina = 12;
        public const float PovoarAUsina = 90f, AncorarAUsina = 120f;
        public const float SegundosPorGalao = 360f, GeradorNoMaximo = 1200f;
        public const float BarulhoDoGerador = 50f, GeradorACada = 30f;      // m (2 pontos), s
    }

    /// <summary>
    /// Os ganchos entre os módulos do lote 3 (12/12/2026, a Parte C, lote 3; o molde do GanchosDoLote2). Quem se inscreve faz no
    /// OnEnable (+=) e sai no OnDisable (-=); quem chama confere null. Todos zeram no SubsystemRegistration (o Play não recarrega
    /// o domínio).
    /// O save (o <see cref="Copiar"/>, o <see cref="Preencher"/> e o <see cref="AoRestaurar"/>): o F0 monta o Lote3Salvo a partir
    /// do que veio do save e, depois de aplicado, chama o Copiar (se alguém o pôs: o objeto inteiro) e o Preencher (cada módulo
    /// escreve só os campos dele: o F11b as casas, o F12 a arena). Com o Preencher, o que um módulo não escreve passa adiante como
    /// veio (o save não perde a arena enquanto o F12 não entrou).
    /// </summary>
    public static class GanchosDoLote3
    {
        /// <summary>A fase da arena mudou (cada máquina, pelo OnValueChanged): a de antes, a de agora. Onda 2.</summary>
        public static Action<FaseDaArena, FaseDaArena> AoMudarAArena;
        /// <summary>Uma luta acabou (no anfitrião): o número dela. O capítulo 3 ouve. Onda 2.</summary>
        public static Action<int> AoAcabarALuta;
        /// <summary>O gerador da usina ligou (true) ou desligou (cada máquina, quando o geradorAte muda). Onda 2.</summary>
        public static Action<bool> AoMudarOGerador;
        /// <summary>Um morador da pedreira morreu (no anfitrião): a casa (0 a 7) e o posto. O F11b chama; a conquista ouve.</summary>
        public static Action<int, int> AoMorrerOMorador;
        /// <summary>O save, o objeto inteiro (só no anfitrião, depois de aplicado). Prefira o <see cref="Preencher"/>.</summary>
        public static Func<Salvar.Lote3Salvo> Copiar;
        /// <summary>O save, campo a campo (só no anfitrião, depois de aplicado): cada inscrito escreve só os campos dele.</summary>
        public static Action<Salvar.Lote3Salvo> Preencher;
        /// <summary>
        /// Só no anfitrião, no primeiro quadro com a Parte C ligada (depois dos estados dos lugares e do lote 2): o que veio do
        /// save (uma cópia; num jogo novo ou num save do lote 2, os padrões).
        /// </summary>
        public static Action<Salvar.Lote3Salvo> AoRestaurar;

        public static void Zerar()
        {
            AoMudarAArena = null;
            AoAcabarALuta = null;
            AoMudarOGerador = null;
            AoMorrerOMorador = null;
            Copiar = null;
            Preencher = null;
            AoRestaurar = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar() => Zerar();
    }
}
