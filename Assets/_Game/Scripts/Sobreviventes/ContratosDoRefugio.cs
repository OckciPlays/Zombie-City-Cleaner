using System;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;   // TipoDeArma (S/Combat/Armas.cs)
using ZombieCityCleaner.Loot;     // Item

namespace ZombieCityCleaner.Sobreviventes
{
    // Os contratos da Parte B do Docs/32 (10/12/2026, a Parte B do Docs/32: os acampamentos da mata, o convite para o refúgio,
    // as construções do refúgio e os recrutados). Este arquivo é do M0 e fica congelado: só o coordenador muda. Os tipos de
    // rede vão por memcpy (NetworkList); o save tem as suas classes próprias em Salvar/MundoSalvo.cs (os enums como int).

    /// <summary>De onde veio quem pode ser convidado.</summary>
    public enum OrigemDoNpc : byte { Nenhuma = 0, Carro = 1, Mata = 2, Base = 3 }   // (Base: 11/12/2026, a Parte C, lote 2: o recrutado de uma base aliada)

    public enum ArgumentoDoRecrutamento : byte { Seguranca = 0, Comida = 1, Amizade = 2, Presente = 3 }

    public enum TrabalhoDoRecrutado : byte { Descanso = 0, Coletor = 1, Explorador = 2, Guarda = 3 }

    /// <summary>A pose parada (o override do slot "Sentado_Passageiro", Lugar = 2). Nada: a animação de sempre.</summary>
    public enum AtividadeDoNpc : byte { Nada = 0, Sentado = 1, SentadoTriste = 2, Agachado = 3, Consertando = 4, Comendo = 5,
                                        Dormindo = 6, Cozinhando = 7, Conversando = 8,
                                        // (11/12/2026, a Parte C do Docs/33, lote 1: os contratos; só crescem no fim)
                                        Lendo = 9, Rezando = 10, LavandoLouca = 11, Fumando = 12, Estante = 13 }

    public enum EstadoDaMata : byte { Pedindo = 0, Limpando = 1, Amigos = 2, Hostis = 3, Vazio = 4 }
    public enum TipoDaMata : byte { Familia = 0, Cacadores = 1, Fugitivos = 2 }
    public enum TipoDePedido : byte { Comida = 0, Remedio = 1, Item = 2, Limpar = 3 }

    /// <summary>
    /// Livre = nunca falou do convite (a lista só guarda quem saiu do Livre). Esperando vale por 5 dias (DiasDeEspera); depois
    /// volta a Recusou. Perdido = morreu, ficou hostil ou o lugar dele sumiu (o M6 confere a cada 5 s e não o oferece mais).
    /// </summary>
    public enum EstadoDoCandidato : byte { Livre = 0, Recusou = 1, Esperando = 2, Saiu = 3, Perdido = 4 }

    /// <summary>Indo: a caminho (chega em voltaEm). Fora: coletando ou explorando (volta em voltaEm).</summary>
    public enum EstadoDoRecrutado : byte { Indo = 0, NaBase = 1, Fora = 2, Morto = 3 }

    /// <summary>Um acampamento da mata (o anfitrião escreve; todos leem). Tudo no espaço do MUNDO.</summary>
    public struct AcampamentoDaMata : INetworkSerializeByMemcpy, IEquatable<AcampamentoDaMata>
    {
        public Vector3 centro;      // a fogueira, com y no chão
        public float giro;          // graus
        public int semente;
        public byte tipo;           // TipoDaMata
        public byte pessoas;        // 2..4
        public byte estado;         // EstadoDaMata
        public byte mortos;         // um bit por pessoa (índice)
        public byte saidos;         // um bit por pessoa que saiu de verdade para o refúgio (quem só espera vaga continua nascendo aqui)
        public byte pedido;         // TipoDePedido
        public Item item;           // o item do pedido (Nada no Limpar)
        public byte quantos;        // a quantidade do pedido (no Limpar: os zumbis da horda)
        public byte dica;           // 1: já deu a dica
        public byte descoberto;     // 1: já está marcado no mapa
        public float desde;         // horas absolutas (RegrasDaParteB.HorasAgora) em que o estado começou
        public bool Equals(AcampamentoDaMata o) => centro == o.centro && giro == o.giro && semente == o.semente && tipo == o.tipo
            && pessoas == o.pessoas && estado == o.estado && mortos == o.mortos && saidos == o.saidos && pedido == o.pedido
            && item == o.item && quantos == o.quantos && dica == o.dica && descoberto == o.descoberto && desde == o.desde;
    }

    /// <summary>Quem é a pessoa, em qualquer máquina: a origem, o lugar (o acampamento ou o carro), o índice e a semente.</summary>
    public struct ChaveDoNpc : INetworkSerializeByMemcpy, IEquatable<ChaveDoNpc>
    {
        public OrigemDoNpc origem;
        public byte indice;
        public ushort lugar;
        public int semente;         // IdentidadeDoSobrevivente.semente
        public bool Equals(ChaveDoNpc o) => origem == o.origem && indice == o.indice && lugar == o.lugar && semente == o.semente;
    }

    /// <summary>Quem já ouviu o convite (recusou, espera vaga ou saiu). Leva a identidade para virar ficha sem o corpo.</summary>
    public struct CandidatoNaRede : INetworkSerializeByMemcpy, IEquatable<CandidatoNaRede>
    {
        public ChaveDoNpc chave;
        public byte estado;         // EstadoDoCandidato
        public byte tentativas;
        public int dia;             // CicloDoDia.Dia da última recusa (tenta de novo só com Dia > dia)
        public float desde;         // horas absolutas de quando passou a esperar (a fila da vaga: o mais antigo primeiro)
        public byte roupa;
        public TipoDeArma arma;
        public Item branca;
        public byte mulher;
        public bool Equals(CandidatoNaRede o) => chave.Equals(o.chave) && estado == o.estado && tentativas == o.tentativas
            && dia == o.dia && desde == o.desde && roupa == o.roupa && arma == o.arma && branca == o.branca && mulher == o.mulher;
    }

    /// <summary>A ficha de um recrutado (vive no papel; o corpo só perto da base). O M6 cria, o M8 cuida.</summary>
    public struct FichaNaRede : INetworkSerializeByMemcpy, IEquatable<FichaNaRede>
    {
        public ushort id;           // 1..999, estável no save
        public ChaveDoNpc chave;    // de onde ele veio (o M6 confere a origem viva antes de criar; o M5/M6 usam para não povoar de novo)
        public int semente;
        public byte roupa;
        public TipoDeArma arma;
        public Item branca;
        public byte mulher;
        public byte origem;         // OrigemDoNpc (o mesmo que chave.origem; fica para a leitura fácil)
        public byte prefere;        // ArgumentoDoRecrutamento
        public byte trabalho;       // TrabalhoDoRecrutado
        public byte estado;         // EstadoDoRecrutado
        public byte fome;           // 0..100 (100 = satisfeito)
        public byte cansaco;        // 0..100 (100 = exausto)
        public byte vida;           // 0..100
        public float voltaEm;       // horas absolutas (Indo: chega; Fora: volta)
        // (a semente acima é a mesma de chave.semente: a roupa e o nome saem dela)
        public bool Equals(FichaNaRede o) => id == o.id && chave.Equals(o.chave) && semente == o.semente && roupa == o.roupa && arma == o.arma
            && branca == o.branca && mulher == o.mulher && origem == o.origem && prefere == o.prefere && trabalho == o.trabalho
            && estado == o.estado && fome == o.fome && cansaco == o.cansaco && vida == o.vida && voltaEm == o.voltaEm;
    }

    /// <summary>Quem pode ser convidado (o Sobrevivente do carro e o da mata; implementado em Sobrevivente.ParteB.cs).</summary>
    public interface IRecrutavel
    {
        ChaveDoNpc Chave { get; }
        string Nome { get; }
        ArgumentoDoRecrutamento Prefere { get; }
        /// <summary>Vivo, do carro ajudado ou da mata amiga, e não partindo.</summary>
        bool PodeSerConvidado { get; }
        Sobrevivente Corpo { get; }
    }

    /// <summary>Os ganchos entre os módulos (quem implementa põe no Awake do seu MonoBehaviour; quem chama confere null).</summary>
    public static class GanchosDoRefugio
    {
        /// <summary>M6 põe. A ConversaDaMata (M5) chama no fim das Perguntas() de quem está Amigo.</summary>
        public static Action<IRecrutavel, System.Collections.Generic.List<DiaZero.Pergunta>> PerguntasDeConvite;
        /// <summary>M6 põe. A saudação da mata (M5) acrescenta a dica da preferência.</summary>
        public static Func<IRecrutavel, string> DicaDaPreferencia;
        /// <summary>M6 põe. Avisa todos os jogadores (só no anfitrião). Null: ninguém é avisado.</summary>
        public static Action<string> AvisarTodos;
        /// <summary>M6 põe. Quantos moradores o refúgio tem (as fichas vivas; as Indo contam, a vaga já é delas: o Ocupadas do
        /// RefugioDoMundo, seção 7.1) e o limite; o E do núcleo (M7) e o caderno leem.
        /// Null: o M7 não mostra a linha.</summary>
        public static Func<(int moradores, int limite)> Lotacao;
        /// <summary>M6 põe. O núcleo nesta posição é o do refúgio e tem morador vivo (o M7 não deixa desmontar). Null: falso.</summary>
        public static Func<Vector3, bool> TemMoradorNoNucleo;
    }

    /// <summary>Quando a Parte B vale, as horas absolutas e o dia.</summary>
    public static class RegrasDaParteB
    {
        /// <summary>Só no Lakewood pronto, fora do Dia 0, da Woodcreek de antes e da fuga (nos dois modos).</summary>
        public static bool Ligada
        {
            get
            {
                var l = World.MundoDeLakewood.Instancia;
                return l != null && l.Pronto && !l.Antes && !l.NoDiaZero && !l.NaFuga && World.MundoDoJogo.Pronto != null;
            }
        }
        public static float HorasAgora => World.CicloDoDia.Dia * 24f + World.CicloDoDia.Hora;
        public static int Hoje => World.CicloDoDia.Dia;
        /// <summary>A hora de dormir (22 h às 6 h). Só para o sono; para luz e lanterna, use Escuro.</summary>
        public static bool Noite => World.CicloDoDia.Hora >= 22f || World.CicloDoDia.Hora < 6f;
        /// <summary>O único critério de "está escuro" da Parte B (o gerador, a fumaça x o brilho): o CicloDoDia.Noite (0..1) passa de 0,5.
        /// (Conferido em 10/12/2026: CicloDoDia.Noite é static float, de 0 a 1.)</summary>
        public static bool Escuro => World.CicloDoDia.Noite > 0.5f;
        /// <summary>Por quantos dias quem aceitou sem vaga espera (depois disso, desiste e volta a Recusou).</summary>
        public const int DiasDeEspera = 5;
        /// <summary>A preferência sai da semente (igual em todas as máquinas).</summary>
        public static ArgumentoDoRecrutamento PreferenciaDe(int semente) =>
            (ArgumentoDoRecrutamento)(int)(unchecked((uint)semente * 2654435761u) >> 30);
    }

    /// <summary>O nome de um NPC da Parte B (igual em todas as máquinas): o primeiro nome pelo corpo, o sobrenome pela semente.</summary>
    public static class NomesDosNpcs
    {
        public static string Nome(int semente, bool mulher)
        {
            var r = new System.Random(unchecked(semente ^ 0x5F3759DF));
            var nomes = mulher ? global::ZombieCityCleaner.Mundo.ListasDosMoradores.MulheresNovas : global::ZombieCityCleaner.Mundo.ListasDosMoradores.HomensNovos;
            var s = global::ZombieCityCleaner.Mundo.ListasDosMoradores.Sobrenomes;
            if (nomes == null || nomes.Length == 0 || s == null || s.Length == 0) return "Sobrevivente";
            return nomes[r.Next(nomes.Length)] + " " + s[r.Next(s.Length)];
        }
    }
}
