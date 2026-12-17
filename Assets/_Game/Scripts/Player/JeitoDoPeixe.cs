using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>A raridade do peixe (27/11/2026, o Docs/25-Os-Peixes.md): cada uma acima é mais difícil.</summary>
    public enum RaridadeDoPeixe : byte { Comum, Raro, Epico, Lendario, Mistico }

    /// <summary>A forma do desenho do peixe no círculo (os PNGs Pesca/Peixe_{forma}_Cinza, tingidos pela cor da ficha).</summary>
    public enum FormaDoPeixe : byte { Perca, Truta, Bass, Bagre, Lucio, Esturjao, Carpa }

    /// <summary>Os jeitos de brigar no círculo (o <see cref="BrigaDoPeixe"/>); o passeio (andar, virar e parar) é de todos.</summary>
    [System.Flags]
    public enum JeitoDaBriga : ushort
    {
        Passeio = 0,
        /// <summary>Corre numa linha e volta por ela.</summary>
        VaiEVolta = 1 << 0,
        /// <summary>Troca de lado rápido, várias vezes seguidas.</summary>
        ZigueZague = 1 << 1,
        /// <summary>Anda e dispara (mais vezes e mais forte que no passeio).</summary>
        Arranco = 1 << 2,
        /// <summary>Fica parado e dispara de uma vez, mais longe que o arranco.</summary>
        Bote = 1 << 3,
        /// <summary>Com a boia chegando, dispara para o lado contrário dela.</summary>
        Finta = 1 << 4,
        /// <summary>Pula fora d'água e cai noutro lugar; no ar, a barra não anda.</summary>
        Salto = 1 << 5,
        /// <summary>Afunda: escurece e a barra não anda até ele voltar.</summary>
        Mergulho = 1 << 6,
        /// <summary>Puxa a boia para longe dele.</summary>
        Peso = 1 << 7,
        /// <summary>Na metade da barra, fica mais rápido e mais nervoso (os lendários).</summary>
        Furia = 1 << 8,
        /// <summary>Some e aparece noutro lugar do círculo (os místicos; os mutantes, menos).</summary>
        Fantasma = 1 << 9,
        /// <summary>Anda colado na borda do círculo.</summary>
        Borda = 1 << 10,
    }

    /// <summary>As águas onde o peixe vive (o sorteio da etapa 2 lê; as "So..." restringem a uma água só).</summary>
    [System.Flags]
    public enum AguaDoPeixe : ushort
    {
        LagoRaso = 1 << 0, LagoFundo = 1 << 1, Rio = 1 << 2, Riacho = 1 << 3, AbaixoDaBarragem = 1 << 4, Contaminada = 1 << 5,
        SoPineRidge = 1 << 6, SoRepresa = 1 << 7, SoPineRiver = 1 << 8, SoLakewoodRiver = 1 << 9, SoLookoutCreek = 1 << 10,
        /// <summary>Na represa, junto da barragem (a parte mais funda).</summary>
        JuntoDaBarragem = 1 << 11,
        Lagos = LagoRaso | LagoFundo,
    }

    /// <summary>As horas em que ele morde.</summary>
    [System.Flags]
    public enum HoraDoPeixe : byte { Dia = 1, Noite = 2, Amanhecer = 4, Entardecer = 8, Qualquer = 15 }

    /// <summary>O tempo em que ele morde (o <c>NivelDoTempo</c> do CicloDoDia).</summary>
    [System.Flags]
    public enum TempoDoPeixe : byte
    {
        Sol = 1, Chuvisco = 2, Chuva = 4, Tempestade = 8, Raios = 16,
        Molhado = Chuvisco | Chuva, Tormenta = Tempestade | Raios, Qualquer = 31,
    }

    /// <summary>As iscas (os itens vêm na etapa 3; o nível diz de que raridade ela é: <see cref="JeitoDoPeixe.NivelDa"/>).</summary>
    public enum Isca : byte
    {
        Minhoca, Milho, IscaViva, IscaVivaDeBass, CarneCrua, Ovas, Colher, CarneDeUrso,
        CarneDeOco, CarneDeLong, CarneDeBrutamonte, CarneDeChefe,
    }

    /// <summary>
    /// O jeito de cada peixe (27/11/2026, a pesca nova; desde a noite do mesmo dia, os 22 peixes e os 8 mutantes do
    /// Docs/25-Os-Peixes.md, a pedido: "Primeiro vamos programar todos os peixes e suas pecularidades"). A ficha diz:
    /// <list type="bullet">
    /// <item><b>quem ele é:</b> o item, a raridade, a forma do desenho, a cor, o peso (kg), o preço, se é mutante;</item>
    /// <item><b>onde e quando morde</b> (o sorteio da etapa 2): as águas, as horas, o tempo, as iscas (a primeira é a
    /// preferida) e se pede o Mestre pescador ou o dia do tornado;</item>
    /// <item><b>a espera</b> (o que a boia faz, sem texto nenhum): as beliscadas, quanto a boia afunda, quanto dura cada uma,
    /// se ele arrasta a boia, e a janela para fisgar;</item>
    /// <item><b>a briga</b> (o círculo: <see cref="BrigaDoPeixe"/>): a velocidade, os arrancos, o giro, as paradas, os jeitos
    /// (<see cref="JeitoDaBriga"/>) e os números deles, o tamanho do ícone, o ritmo da barra e o tempo-limite.</item>
    /// </list>
    /// Os números da briga saem do molde da raridade (<see cref="Molde"/>: cada uma acima, mais rápida, com mais arrancos e a
    /// barra enchendo mais devagar; os comuns, um pouco mais difíceis que os peixes de antes) e do jeito do peixe. Na briga,
    /// <see cref="Ajustado"/> mexe pelo tamanho do peixe pego e pela isca melhor que ele (a pedido: "se vc está usando uma isca
    /// melhorada e o peixe que caiu é ... de uma raridade inferior ... o peixe perde um pouco da dificuldade").
    /// </summary>
    public sealed class JeitoDoPeixe
    {
        // ------------------------------------------------------------------ quem ele é
        public Item item;
        /// <summary>O nome curto (os testes e o log; o do jogo é o do item, com "mutante" no mutante).</summary>
        public string nome;
        public bool mutante;
        /// <summary>O místico novo (16/12/2026): qual dos 6 (de 1 a 6; 0, os outros), nas cores do item PeixeMistico.</summary>
        public byte especie;
        public RaridadeDoPeixe raridade;
        public FormaDoPeixe forma;
        /// <summary>A cor do peixe no círculo (o desenho cinza tingido por ela).</summary>
        public Color cor;
        /// <summary>O peso de um peixe pego (kg), sorteado entre os dois.</summary>
        public float pesoMin, pesoMax;
        /// <summary>O preço de um de tamanho médio, no comerciante (a moeda de hoje).</summary>
        public int preco;

        // ------------------------------------------------------------------ onde e quando (o sorteio da etapa 2)
        public AguaDoPeixe agua;
        public HoraDoPeixe hora = HoraDoPeixe.Qualquer;
        public TempoDoPeixe tempo = TempoDoPeixe.Qualquer;
        /// <summary>As iscas que ele come; a primeira é a preferida (triplica a chance).</summary>
        public Isca[] iscas;
        /// <summary>Pede o Mestre pescador (a truta-dourada e os místicos).</summary>
        public bool mestre;
        /// <summary>Só no dia em que um tornado passou pelo mapa (o Guardião).</summary>
        public bool soNoTornado;
        /// <summary>(28/11/2026) Com chuva, morde também fora da hora dele (a truta-marrom: "à noite ou na chuva").</summary>
        public bool tambemNaChuva;

        // ------------------------------------------------------------------ a espera
        /// <summary>Quantas beliscadas antes da mordida (sorteado entre os dois, com os dois).</summary>
        public int beliscadasMin, beliscadasMax;
        /// <summary>Quanto da boia afunda numa beliscada (0 nada, 1 a boia toda embaixo d'água).</summary>
        public float afundaMin, afundaMax;
        /// <summary>Quanto dura uma beliscada (s): desce, fica e volta.</summary>
        public float duracaoMin, duracaoMax;
        /// <summary>A beliscada arrasta a boia um pouco para o lado (os bagres e os esturjões, no fundo, puxando devagar).</summary>
        public bool arrasta;
        /// <summary>A janela para fisgar depois que a boia some de uma vez (s).</summary>
        public float janela;

        // ------------------------------------------------------------------ a briga (o círculo, raio 1)
        /// <summary>A velocidade de cruzeiro do peixe no círculo (raios por segundo).</summary>
        public float velocidade;
        /// <summary>Os arrancos: quantos por segundo (em média) e quantas vezes mais rápido no arranco.</summary>
        public float arrancosPorSegundo, arranco;
        /// <summary>O quanto o rumo muda (graus por segundo de vaivém) e quantas paradas por segundo.</summary>
        public float giro, paradasPorSegundo;
        /// <summary>O raio do ícone do peixe (do raio do círculo), num peixe de tamanho médio.</summary>
        public float tamanho;
        /// <summary>A barra de captura: quanto enche por segundo com a boia nele e quanto esvazia longe dele.</summary>
        public float enche, esvazia;
        /// <summary>O tempo-limite da briga (s): passou, escapou.</summary>
        public float limite;
        /// <summary>Quanto da velocidade ele perde cansando (na metade do tempo-limite).</summary>
        public float cansaco;
        /// <summary>Os jeitos de brigar.</summary>
        public JeitoDaBriga jeitos;
        /// <summary>Os números dos jeitos: saltos, mergulhos e sumiços por segundo; a força do peso (raios por segundo).</summary>
        public float saltos, mergulhos, fantasmas, forcaDoPeso;
        /// <summary>Quanto dura um mergulho (s).</summary>
        public float mergulhoMin = 0.8f, mergulhoMax = 1.4f;

        public bool Tem(JeitoDaBriga j) => (jeitos & j) != 0;

        /// <summary>Os filés que ele dá no espeto, pelo peso médio (de 1 a 6).</summary>
        public int Files => Mathf.Clamp(Mathf.RoundToInt((pesoMin + pesoMax) * 0.25f) + 1, 1, 6);

        /// <summary>O XP de pescar ele, pela raridade (o comum, o de antes; o épico, o da truta-dourada de antes).</summary>
        public int Xp => raridade switch
        {
            RaridadeDoPeixe.Comum => Habilidades.XpDaPesca,
            RaridadeDoPeixe.Raro => Habilidades.XpDaPesca * 2,
            RaridadeDoPeixe.Epico => Habilidades.XpDoDourado,
            RaridadeDoPeixe.Lendario => Habilidades.XpDoDourado * 3,
            _ => Habilidades.XpDoDourado * 5,
        };

        // ------------------------------------------------------------------ as iscas

        /// <summary>O nível da isca (1 comum a 5 místico): a isca acima da raridade do peixe facilita a briga.</summary>
        public static int NivelDa(Isca i) => i switch
        {
            Isca.Minhoca or Isca.Milho => 1,
            Isca.IscaViva or Isca.CarneCrua or Isca.CarneDeOco => 2,
            Isca.Ovas or Isca.Colher or Isca.CarneDeLong => 3,
            Isca.CarneDeUrso or Isca.IscaVivaDeBass or Isca.CarneDeBrutamonte => 4,
            _ => 5,
        };

        /// <summary>
        /// A ficha da briga para um peixe pego: 'peso01' é o tamanho dele (0 o menor da espécie, 1 o maior) e 'nivelDaIsca' o
        /// nível da isca que ele mordeu (0, sem conta). O maior é um pouco mais rápido, tem o desenho maior e a barra enche
        /// mais devagar; a isca acima da raridade dele facilita, por nível de diferença (até 3): 10% mais lento, 12% menos
        /// arrancos, a barra enchendo 12% mais rápido e esvaziando 10% mais devagar.
        /// </summary>
        public JeitoDoPeixe Ajustado(float peso01, int nivelDaIsca, int nivelDaVara = 0)
        {
            var j = (JeitoDoPeixe)MemberwiseClone();
            peso01 = Mathf.Clamp01(peso01);
            j.velocidade *= Mathf.Lerp(0.92f, 1.1f, peso01);
            j.tamanho *= Mathf.Lerp(0.85f, 1.2f, peso01);
            j.enche *= Mathf.Lerp(1.08f, 0.9f, peso01);
            int facil = nivelDaIsca > 0 ? Mathf.Clamp(nivelDaIsca - ((int)raridade + 1), 0, 3) : 0;
            // (16/12/2026) a vara acima da raridade dele também facilita (até 2 níveis; com a isca, até 3 no total)
            if (nivelDaVara > 0) facil = Mathf.Min(3, facil + Mathf.Clamp(nivelDaVara - ((int)raridade + 1), 0, 2));
            if (facil > 0)
            {
                j.velocidade *= 1f - 0.1f * facil;
                j.arrancosPorSegundo *= 1f - 0.12f * facil;
                j.saltos *= 1f - 0.12f * facil;
                j.fantasmas *= 1f - 0.12f * facil;
                j.forcaDoPeso *= 1f - 0.1f * facil;
                j.enche *= 1f + 0.12f * facil;
                j.esvazia *= 1f - 0.1f * facil;
            }
            return j;
        }

        // ------------------------------------------------------------------ o molde de cada raridade

        /// <summary>
        /// Os números de partida de cada raridade (o peixe muda alguns pelo jeito dele). A barra, de 30% até cheia com a boia
        /// sempre em cima: o comum em ~5,5 s, o raro em ~7, o épico em ~8, o lendário em ~11, o místico em ~12.
        /// </summary>
        static JeitoDoPeixe Molde(RaridadeDoPeixe r) => r switch
        {
            RaridadeDoPeixe.Comum => new JeitoDoPeixe
            {
                beliscadasMin = 0, beliscadasMax = 2, afundaMin = 0.2f, afundaMax = 0.4f, duracaoMin = 0.35f, duracaoMax = 0.55f, janela = 1.1f,
                velocidade = 0.5f, arrancosPorSegundo = 0.3f, arranco = 2.0f, giro = 110f, paradasPorSegundo = 0.18f, tamanho = 0.13f,
                enche = 0.12f, esvazia = 0.12f, limite = 45f, cansaco = 0.4f,
            },
            RaridadeDoPeixe.Raro => new JeitoDoPeixe
            {
                beliscadasMin = 1, beliscadasMax = 4, afundaMin = 0.3f, afundaMax = 0.6f, duracaoMin = 0.35f, duracaoMax = 0.65f, janela = 0.85f,
                velocidade = 0.64f, arrancosPorSegundo = 0.45f, arranco = 2.4f, giro = 130f, paradasPorSegundo = 0.12f, tamanho = 0.15f,
                enche = 0.095f, esvazia = 0.165f, limite = 55f, cansaco = 0.35f,
            },
            RaridadeDoPeixe.Epico => new JeitoDoPeixe
            {
                beliscadasMin = 2, beliscadasMax = 5, afundaMin = 0.3f, afundaMax = 0.7f, duracaoMin = 0.3f, duracaoMax = 0.6f, janela = 0.7f,
                velocidade = 0.72f, arrancosPorSegundo = 0.6f, arranco = 2.3f, giro = 160f, paradasPorSegundo = 0.08f, tamanho = 0.16f,
                enche = 0.088f, esvazia = 0.17f, limite = 65f, cansaco = 0.3f,
            },
            RaridadeDoPeixe.Lendario => new JeitoDoPeixe
            {
                beliscadasMin = 3, beliscadasMax = 7, afundaMin = 0.2f, afundaMax = 0.8f, duracaoMin = 0.3f, duracaoMax = 0.7f, janela = 0.55f,
                velocidade = 0.66f, arrancosPorSegundo = 0.6f, arranco = 2.3f, giro = 170f, paradasPorSegundo = 0.06f, tamanho = 0.19f,
                enche = 0.075f, esvazia = 0.14f, limite = 90f, cansaco = 0.25f,
            },
            _ => new JeitoDoPeixe
            {
                beliscadasMin = 4, beliscadasMax = 8, afundaMin = 0.2f, afundaMax = 0.8f, duracaoMin = 0.25f, duracaoMax = 0.6f, janela = 0.45f,
                velocidade = 0.7f, arrancosPorSegundo = 0.6f, arranco = 2.4f, giro = 190f, paradasPorSegundo = 0.05f, tamanho = 0.2f,
                enche = 0.07f, esvazia = 0.15f, limite = 90f, cansaco = 0.2f,
            },
        };

        // um peixe: o molde da raridade, os jeitos (com os números de partida de cada um) e o resto da ficha; 'ajuste' mexe no
        // que é só dele
        static JeitoDoPeixe F(Item item, string nome, RaridadeDoPeixe r, FormaDoPeixe forma, Color cor, JeitoDaBriga jeitos,
                              AguaDoPeixe agua, HoraDoPeixe hora, TempoDoPeixe tempo, Isca[] iscas, float pesoMin, float pesoMax, int preco,
                              System.Action<JeitoDoPeixe> ajuste = null)
        {
            var j = Molde(r);
            j.item = item; j.nome = nome; j.raridade = r; j.forma = forma; j.cor = cor; j.jeitos = jeitos;
            j.agua = agua; j.hora = hora; j.tempo = tempo; j.iscas = iscas; j.pesoMin = pesoMin; j.pesoMax = pesoMax; j.preco = preco;
            if (j.Tem(JeitoDaBriga.Salto)) j.saltos = 0.1f;
            if (j.Tem(JeitoDaBriga.Mergulho)) j.mergulhos = 0.08f;
            if (j.Tem(JeitoDaBriga.Fantasma)) j.fantasmas = 0.15f;
            if (j.Tem(JeitoDaBriga.Peso)) { j.forcaDoPeso = 0.22f; j.arrasta = true; j.duracaoMin += 0.4f; j.duracaoMax += 0.7f; }
            if (j.Tem(JeitoDaBriga.Arranco)) j.arrancosPorSegundo *= 1.25f;
            ajuste?.Invoke(j);
            return j;
        }

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
        static Isca[] I(params Isca[] i) => i;

        // ------------------------------------------------------------------ os 22 peixes (o Docs/25-Os-Peixes.md)

        static readonly JeitoDoPeixe[] _peixes =
        {
            // os comuns
            F(Item.PeixePequeno, "perca-sol", RaridadeDoPeixe.Comum, FormaDoPeixe.Perca, C(199, 189, 82), JeitoDaBriga.Passeio,
              AguaDoPeixe.LagoRaso, HoraDoPeixe.Dia, TempoDoPeixe.Qualquer, I(Isca.Minhoca, Isca.Milho), 0.1f, 0.4f, 3,
              j => { j.velocidade *= 0.85f; j.tamanho = 0.12f; j.enche = 0.14f; }),
            F(Item.PercaAmarela, "perca-amarela", RaridadeDoPeixe.Comum, FormaDoPeixe.Perca, C(222, 196, 74), JeitoDaBriga.VaiEVolta,
              AguaDoPeixe.Lagos, HoraDoPeixe.Dia, TempoDoPeixe.Qualquer, I(Isca.Minhoca), 0.1f, 0.5f, 4,
              j => { j.giro = 40f; j.paradasPorSegundo = 0.35f; j.tamanho = 0.12f; }),
            F(Item.Crappie, "crappie", RaridadeDoPeixe.Comum, FormaDoPeixe.Perca, C(150, 160, 150), JeitoDaBriga.VaiEVolta,
              AguaDoPeixe.Lagos, HoraDoPeixe.Amanhecer | HoraDoPeixe.Entardecer, TempoDoPeixe.Qualquer, I(Isca.Minhoca, Isca.IscaViva), 0.2f, 1f, 5,
              j => { j.velocidade *= 1.1f; j.paradasPorSegundo = 0.12f; }),
            F(Item.TrutaDeRiacho, "truta-de-riacho", RaridadeDoPeixe.Comum, FormaDoPeixe.Truta, C(128, 140, 105), JeitoDaBriga.ZigueZague,
              AguaDoPeixe.Riacho, HoraDoPeixe.Dia, TempoDoPeixe.Qualquer, I(Isca.Minhoca), 0.2f, 1.5f, 6,
              j => { j.velocidade *= 1.05f; j.tamanho = 0.12f; }),
            F(Item.PeixeMedio, "truta-arco-íris", RaridadeDoPeixe.Comum, FormaDoPeixe.Truta, C(217, 140, 158), JeitoDaBriga.ZigueZague | JeitoDaBriga.Salto,
              AguaDoPeixe.Rio | AguaDoPeixe.Riacho | AguaDoPeixe.LagoRaso, HoraDoPeixe.Qualquer, TempoDoPeixe.Qualquer, I(Isca.Minhoca, Isca.Ovas), 0.5f, 3f, 7,
              j => { j.saltos = 0.05f; }),
            F(Item.Bagre, "bagre-do-canal", RaridadeDoPeixe.Comum, FormaDoPeixe.Bagre, C(122, 97, 71), JeitoDaBriga.Peso | JeitoDaBriga.Arranco,
              AguaDoPeixe.LagoFundo | AguaDoPeixe.Rio, HoraDoPeixe.Noite, TempoDoPeixe.Qualquer, I(Isca.CarneCrua, Isca.Minhoca), 1f, 8f, 8,
              j => { j.velocidade *= 0.75f; j.arranco = 3f; j.paradasPorSegundo = 0.35f; j.tamanho = 0.16f; j.forcaDoPeso = 0.16f; }),

            // os raros
            F(Item.PeixeGrande, "black bass", RaridadeDoPeixe.Raro, FormaDoPeixe.Bass, C(87, 133, 77), JeitoDaBriga.Arranco | JeitoDaBriga.Salto,
              AguaDoPeixe.Lagos, HoraDoPeixe.Dia, TempoDoPeixe.Qualquer, I(Isca.IscaViva, Isca.Colher, Isca.Minhoca), 0.5f, 5f, 12),
            F(Item.Smallmouth, "smallmouth bass", RaridadeDoPeixe.Raro, FormaDoPeixe.Bass, C(150, 120, 70), JeitoDaBriga.ZigueZague | JeitoDaBriga.Salto | JeitoDaBriga.Arranco,
              AguaDoPeixe.Rio, HoraDoPeixe.Dia, TempoDoPeixe.Qualquer, I(Isca.Colher, Isca.Minhoca), 0.4f, 3f, 14,
              j => { j.velocidade *= 1.12f; j.saltos = 0.12f; j.tamanho = 0.14f; }),
            F(Item.TrutaMarrom, "truta-marrom", RaridadeDoPeixe.Raro, FormaDoPeixe.Truta, C(160, 118, 76), JeitoDaBriga.Mergulho | JeitoDaBriga.Arranco,
              AguaDoPeixe.Rio | AguaDoPeixe.Riacho, HoraDoPeixe.Noite, TempoDoPeixe.Qualquer, I(Isca.Colher, Isca.IscaViva), 0.5f, 6f, 16,
              j => { j.beliscadasMin += 2; j.beliscadasMax += 3; j.mergulhos = 0.12f; j.tambemNaChuva = true; }),
            F(Item.Carpa, "carpa", RaridadeDoPeixe.Raro, FormaDoPeixe.Carpa, C(190, 150, 80), JeitoDaBriga.Peso | JeitoDaBriga.Arranco,
              AguaDoPeixe.Lagos | AguaDoPeixe.SoLakewoodRiver, HoraDoPeixe.Qualquer, TempoDoPeixe.Qualquer, I(Isca.Milho), 2f, 15f, 10,
              j => { j.velocidade *= 0.72f; j.arranco = 3.2f; j.forcaDoPeso = 0.3f; j.cansaco = 0.15f; j.enche *= 0.9f; j.tamanho = 0.18f; }),
            F(Item.Walleye, "walleye", RaridadeDoPeixe.Raro, FormaDoPeixe.Truta, C(178, 165, 100), JeitoDaBriga.Borda | JeitoDaBriga.Mergulho,
              AguaDoPeixe.LagoFundo | AguaDoPeixe.SoRepresa, HoraDoPeixe.Amanhecer | HoraDoPeixe.Entardecer | HoraDoPeixe.Noite, TempoDoPeixe.Qualquer,
              I(Isca.IscaViva, Isca.Minhoca), 0.5f, 5f, 18,
              j => { j.velocidade *= 1.1f; j.mergulhos = 0.07f; j.mergulhoMin = 0.5f; j.mergulhoMax = 0.9f; }),

            // os épicos
            F(Item.Lucio, "lúcio", RaridadeDoPeixe.Epico, FormaDoPeixe.Lucio, C(105, 128, 80), JeitoDaBriga.Bote | JeitoDaBriga.Finta,
              AguaDoPeixe.Lagos | AguaDoPeixe.SoPineRidge, HoraDoPeixe.Dia, TempoDoPeixe.Molhado, I(Isca.IscaViva, Isca.Colher), 1f, 10f, 35,
              j => { j.paradasPorSegundo = 0.3f; j.arranco = 2.3f; j.velocidade *= 0.85f; }),
            F(Item.Salmao, "salmão-rei", RaridadeDoPeixe.Epico, FormaDoPeixe.Truta, C(180, 180, 192), JeitoDaBriga.Salto | JeitoDaBriga.Arranco,
              AguaDoPeixe.SoLakewoodRiver | AguaDoPeixe.Rio | AguaDoPeixe.AbaixoDaBarragem, HoraDoPeixe.Qualquer, TempoDoPeixe.Chuva, I(Isca.Ovas), 5f, 25f, 50,
              j => { j.saltos = 0.2f; j.tamanho = 0.18f; }),
            F(Item.Steelhead, "steelhead", RaridadeDoPeixe.Epico, FormaDoPeixe.Truta, C(190, 178, 200), JeitoDaBriga.Salto | JeitoDaBriga.VaiEVolta,
              AguaDoPeixe.Rio | AguaDoPeixe.SoPineRiver, HoraDoPeixe.Amanhecer, TempoDoPeixe.Molhado, I(Isca.Ovas, Isca.Colher), 2f, 9f, 45,
              j => { j.saltos = 0.3f; j.velocidade *= 1.18f; j.arrancosPorSegundo *= 1.3f; }),
            F(Item.PeixeDourado, "truta-dourada", RaridadeDoPeixe.Epico, FormaDoPeixe.Truta, C(250, 194, 56), JeitoDaBriga.ZigueZague,
              AguaDoPeixe.Riacho | AguaDoPeixe.SoLookoutCreek | AguaDoPeixe.SoPineRidge, HoraDoPeixe.Dia, TempoDoPeixe.Sol, I(Isca.Minhoca), 0.3f, 2f, 60,
              j => { j.giro = 200f; j.mestre = true; j.tamanho = 0.12f; }),
            F(Item.BagreCabecaChata, "bagre-cabeça-chata", RaridadeDoPeixe.Epico, FormaDoPeixe.Bagre, C(140, 122, 77), JeitoDaBriga.Peso | JeitoDaBriga.Finta | JeitoDaBriga.Arranco,
              AguaDoPeixe.Rio | AguaDoPeixe.AbaixoDaBarragem, HoraDoPeixe.Noite, TempoDoPeixe.Qualquer, I(Isca.IscaViva), 3f, 30f, 40,
              j => { j.velocidade *= 0.8f; j.forcaDoPeso = 0.2f; j.tamanho = 0.19f; }),

            // os lendários
            F(Item.Muskie, "o Fantasma de Pine Ridge", RaridadeDoPeixe.Lendario, FormaDoPeixe.Lucio, C(140, 153, 115),
              JeitoDaBriga.Salto | JeitoDaBriga.Finta | JeitoDaBriga.Furia,
              AguaDoPeixe.Lagos | AguaDoPeixe.SoPineRidge, HoraDoPeixe.Qualquer, TempoDoPeixe.Tormenta, I(Isca.CarneDeUrso), 10f, 25f, 250,
              j => { j.saltos = 0.12f; j.tamanho = 0.21f; j.velocidade *= 0.9f; }),
            F(Item.TrutaAncia, "a Anciã", RaridadeDoPeixe.Lendario, FormaDoPeixe.Truta, C(115, 128, 115), JeitoDaBriga.Mergulho | JeitoDaBriga.Furia,
              AguaDoPeixe.LagoFundo | AguaDoPeixe.SoPineRidge, HoraDoPeixe.Amanhecer, TempoDoPeixe.Sol, I(Isca.Ovas), 10f, 20f, 220,
              j => { j.mergulhos = 0.22f; j.mergulhoMin = 1f; j.mergulhoMax = 2f; j.tamanho = 0.2f; }),
            F(Item.EsturjaoDoLago, "o Velho da Represa", RaridadeDoPeixe.Lendario, FormaDoPeixe.Esturjao, C(115, 107, 97), JeitoDaBriga.Peso | JeitoDaBriga.Arranco,
              AguaDoPeixe.LagoFundo | AguaDoPeixe.SoRepresa | AguaDoPeixe.JuntoDaBarragem, HoraDoPeixe.Noite, TempoDoPeixe.Molhado | TempoDoPeixe.Tormenta,
              I(Isca.IscaVivaDeBass), 20f, 60f, 300,
              j => { j.velocidade *= 0.9f; j.forcaDoPeso = 0.38f; j.arrancosPorSegundo *= 1.25f; j.enche *= 0.84f; j.tamanho = 0.22f; j.cansaco = 0.1f; }),
            F(Item.EsturjaoBranco, "o Gigante da Barragem", RaridadeDoPeixe.Lendario, FormaDoPeixe.Esturjao, C(155, 160, 155),
              JeitoDaBriga.Peso | JeitoDaBriga.Salto | JeitoDaBriga.Furia,
              AguaDoPeixe.AbaixoDaBarragem, HoraDoPeixe.Qualquer, TempoDoPeixe.Raios, I(Isca.CarneDeUrso), 60f, 200f, 350,
              j => { j.velocidade *= 1.05f; j.forcaDoPeso = 0.38f; j.saltos = 0.2f; j.tamanho = 0.24f; j.enche *= 0.78f; }),

            // os místicos
            F(Item.LucioOco, "o Lúcio-Oco", RaridadeDoPeixe.Mistico, FormaDoPeixe.Lucio, C(196, 207, 184),
              JeitoDaBriga.Fantasma | JeitoDaBriga.Finta,
              AguaDoPeixe.Lagos | AguaDoPeixe.SoPineRidge, HoraDoPeixe.Noite, TempoDoPeixe.Raios, I(Isca.CarneDeOco), 8f, 15f, 800,
              j => { j.fantasmas = 0.2f; j.mestre = true; j.tamanho = 0.2f; j.velocidade *= 0.85f; }),
            F(Item.Guardiao, "o Guardião", RaridadeDoPeixe.Mistico, FormaDoPeixe.Bagre, C(242, 237, 224),
              JeitoDaBriga.Peso | JeitoDaBriga.Finta | JeitoDaBriga.Mergulho | JeitoDaBriga.Furia,
              AguaDoPeixe.AbaixoDaBarragem, HoraDoPeixe.Qualquer, TempoDoPeixe.Qualquer, I(Isca.CarneDeUrso), 80f, 150f, 1000,
              j => { j.mestre = true; j.soNoTornado = true; j.forcaDoPeso = 0.28f; j.mergulhos = 0.08f; j.tamanho = 0.25f; j.velocidade *= 0.8f; }),
        };

        // ------------------------------------------------------------------ os 8 mutantes (a zona contaminada da Ilha Central)

        // o mutante: o original uma raridade acima (ou a dada), mais rápido, com mais arrancos, a barra mais lenta, o piscar
        // de fantasma, a cor doente; só na água contaminada, a qualquer hora e tempo, com a carne do zumbi; 4x o preço
        static JeitoDoPeixe Mutante(Item item, RaridadeDoPeixe r, Isca isca, string nome, System.Action<JeitoDoPeixe> ajuste = null)
        {
            var o = Original(item);
            var m = Molde(r);
            m.item = item; m.nome = nome; m.mutante = true; m.raridade = r; m.forma = o.forma;
            m.cor = Color.Lerp(o.cor, new Color(0.62f, 0.86f, 0.5f), 0.55f);
            m.pesoMin = o.pesoMin * 1.3f; m.pesoMax = o.pesoMax * 1.6f; m.preco = o.preco * 4;
            m.agua = AguaDoPeixe.Contaminada; m.hora = HoraDoPeixe.Qualquer; m.tempo = TempoDoPeixe.Qualquer; m.iscas = I(isca);
            m.jeitos = o.jeitos | JeitoDaBriga.Fantasma;
            m.saltos = o.saltos * 1.3f; m.mergulhos = o.mergulhos * 1.2f; m.forcaDoPeso = o.forcaDoPeso * 1.25f;
            m.mergulhoMin = o.mergulhoMin; m.mergulhoMax = o.mergulhoMax;
            m.fantasmas = Mathf.Max(o.fantasmas, 0.08f);
            m.arrasta = o.arrasta;
            m.velocidade *= o.velocidade / Molde(o.raridade).velocidade;
            m.arrancosPorSegundo *= 1.1f;
            m.giro = Mathf.Max(m.giro, o.giro);
            m.tamanho = o.tamanho * 1.12f;
            m.enche *= 0.85f;
            m.limite += 10f;
            m.beliscadasMin = o.beliscadasMin + 1; m.beliscadasMax = o.beliscadasMax + 1;
            if (r >= RaridadeDoPeixe.Lendario && !m.Tem(JeitoDaBriga.Furia)) m.jeitos |= JeitoDaBriga.Furia;
            ajuste?.Invoke(m);
            return m;
        }

        static JeitoDoPeixe Original(Item item)
        {
            foreach (var p in _peixes) if (p.item == item) return p;
            return _peixes[0];
        }

        static readonly JeitoDoPeixe[] _mutantes =
        {
            Mutante(Item.PeixePequeno, RaridadeDoPeixe.Raro, Isca.CarneDeOco, "perca-sol mutante"),
            Mutante(Item.PercaAmarela, RaridadeDoPeixe.Raro, Isca.CarneDeOco, "perca-amarela mutante"),
            Mutante(Item.Crappie, RaridadeDoPeixe.Raro, Isca.CarneDeOco, "crappie mutante"),
            Mutante(Item.Bagre, RaridadeDoPeixe.Raro, Isca.CarneDeOco, "bagre-do-canal mutante"),
            Mutante(Item.Carpa, RaridadeDoPeixe.Epico, Isca.CarneDeLong, "carpa mutante", m => { m.velocidade *= 1.2f; m.arrancosPorSegundo *= 1.3f; m.enche *= 0.85f; }),
            Mutante(Item.Walleye, RaridadeDoPeixe.Epico, Isca.CarneDeLong, "walleye mutante"),
            Mutante(Item.PeixeGrande, RaridadeDoPeixe.Lendario, Isca.CarneDeBrutamonte, "black bass mutante"),
            Mutante(Item.EsturjaoDoLago, RaridadeDoPeixe.Mistico, Isca.CarneDeChefe, "o Velho Contaminado"),
        };

        // ------------------------------------------------------------------ os 6 místicos novos (16/12/2026, Fauna/PLANO_MISTICOS_NOVOS.md)

        // um místico novo: o item único PeixeMistico (a espécie, de 1 a 6, vai nas cores do peixe: PeixeNaMochila); como o
        // Lúcio-Oco e o Guardião, só com a vara mística (a raridade) e o Mestre pescador; cada um num lugar e numa hora seus
        static JeitoDoPeixe M(byte especie, string nome, FormaDoPeixe forma, Color cor, JeitoDaBriga jeitos, AguaDoPeixe agua,
                              HoraDoPeixe hora, TempoDoPeixe tempo, Isca[] iscas, float pesoMin, float pesoMax, int preco,
                              System.Action<JeitoDoPeixe> ajuste = null)
        {
            var j = F(Item.PeixeMistico, nome, RaridadeDoPeixe.Mistico, forma, cor, jeitos, agua, hora, tempo, iscas, pesoMin, pesoMax, preco, ajuste);
            j.especie = especie;
            j.mestre = true;
            return j;
        }

        static readonly JeitoDoPeixe[] _misticos =
        {
            // o Abismo: preto, de rachaduras vermelhas; na água funda da represa, junto da barragem, nas noites de tempestade
            M(1, "o Abismo", FormaDoPeixe.Bass, C(48, 40, 42), JeitoDaBriga.Furia | JeitoDaBriga.Mergulho | JeitoDaBriga.Fantasma,
              AguaDoPeixe.LagoFundo | AguaDoPeixe.SoRepresa | AguaDoPeixe.JuntoDaBarragem, HoraDoPeixe.Noite, TempoDoPeixe.Tempestade | TempoDoPeixe.Raios,
              I(Isca.CarneDeBrutamonte), 40f, 90f, 900,
              j => { j.mergulhos = 0.1f; j.fantasmas = 0.12f; j.tamanho = 0.22f; }),
            // a Sombra do Lago: o bagre pálido azulado; na margem rasa da represa, nas noites de chuva; some muito
            M(2, "a Sombra do Lago", FormaDoPeixe.Bagre, C(140, 160, 185), JeitoDaBriga.Fantasma | JeitoDaBriga.Finta,
              AguaDoPeixe.LagoRaso | AguaDoPeixe.SoRepresa, HoraDoPeixe.Noite, TempoDoPeixe.Chuvisco | TempoDoPeixe.Chuva,
              I(Isca.CarneDeLong), 20f, 45f, 850,
              j => { j.fantasmas = 0.26f; j.tamanho = 0.18f; j.velocidade *= 0.9f; }),
            // o Destruidor: o predador dos dentes; no Lakewood River, no entardecer de chuva; botes e arrancos seguidos
            M(3, "o Destruidor", FormaDoPeixe.Lucio, C(120, 104, 88), JeitoDaBriga.Bote | JeitoDaBriga.Arranco | JeitoDaBriga.Furia,
              AguaDoPeixe.Rio | AguaDoPeixe.SoLakewoodRiver, HoraDoPeixe.Entardecer, TempoDoPeixe.Chuva | TempoDoPeixe.Tempestade,
              I(Isca.CarneDeUrso, Isca.IscaVivaDeBass), 30f, 70f, 900,
              j => { j.arrancosPorSegundo *= 1.3f; j.velocidade *= 1.1f; j.tamanho = 0.2f; }),
            // o Rei das Águas: o listrado da crista dourada; no Pine River, no amanhecer de sol; saltos e zigue-zague
            M(4, "o Rei das Águas", FormaDoPeixe.Perca, C(164, 150, 106), JeitoDaBriga.Salto | JeitoDaBriga.ZigueZague | JeitoDaBriga.Peso,
              AguaDoPeixe.Rio | AguaDoPeixe.SoPineRiver, HoraDoPeixe.Amanhecer, TempoDoPeixe.Sol,
              I(Isca.CarneDeChefe), 25f, 60f, 1100,
              j => { j.saltos = 0.18f; j.giro *= 1.2f; j.tamanho = 0.2f; }),
            // o Terror do Lago: o vermelho de bigodes; na zona contaminada (a dos mutantes), à noite
            M(5, "o Terror do Lago", FormaDoPeixe.Bagre, C(150, 76, 70), JeitoDaBriga.Peso | JeitoDaBriga.Arranco | JeitoDaBriga.Furia,
              AguaDoPeixe.Contaminada, HoraDoPeixe.Noite, TempoDoPeixe.Qualquer,
              I(Isca.CarneDeOco, Isca.CarneDeLong), 50f, 120f, 1000,
              j => { j.forcaDoPeso = 0.3f; j.tamanho = 0.23f; }),
            // o Guardião das Profundezas: o de pedra, de olho azul; na água funda do Pine Ridge, no amanhecer de tempestade; o
            // mais difícil
            M(6, "o Guardião das Profundezas", FormaDoPeixe.Carpa, C(72, 80, 92),
              JeitoDaBriga.Peso | JeitoDaBriga.Mergulho | JeitoDaBriga.Finta | JeitoDaBriga.Fantasma,
              AguaDoPeixe.LagoFundo | AguaDoPeixe.SoPineRidge, HoraDoPeixe.Amanhecer, TempoDoPeixe.Tempestade,
              I(Isca.CarneDeChefe), 100f, 250f, 1500,
              j => { j.forcaDoPeso = 0.34f; j.mergulhos = 0.1f; j.fantasmas = 0.12f; j.tamanho = 0.26f; j.velocidade *= 0.85f; j.enche *= 0.8f; }),
        };

        /// <summary>Os 22 peixes (sem os mutantes).</summary>
        public static IReadOnlyList<JeitoDoPeixe> Peixes => _peixes;
        /// <summary>Os 8 mutantes (as versões dos peixes da represa, na zona contaminada).</summary>
        public static IReadOnlyList<JeitoDoPeixe> Mutantes => _mutantes;

        /// <summary>Os 6 místicos novos (16/12/2026: o item PeixeMistico, a espécie nas cores).</summary>
        public static IReadOnlyList<JeitoDoPeixe> Misticos => _misticos;

        /// <summary>Quantos há no caderno da pesca (os 22 peixes, os 8 mutantes e, desde 16/12/2026, os 6 místicos novos).</summary>
        public static int Quantos => _peixes.Length + _mutantes.Length + _misticos.Length;

        /// <summary>
        /// Só 1 por dia no mapa (16/12/2026, a pedido do Pedro): os místicos (o Lúcio-Oco, o Guardião e os 6 novos; os mutantes,
        /// não). Quem pesca um tira a espécie do sorteio de todos até o dia seguinte (World/CicloDoDia.Misticos.cs).
        /// </summary>
        public static bool UmPorDia(JeitoDoPeixe j) => j != null && j.raridade == RaridadeDoPeixe.Mistico && !j.mutante;

        /// <summary>
        /// O número do peixe no caderno da pesca (28/11/2026, a etapa 4; o ProgressoDoPersonagem guarda por ele): os 22 peixes
        /// na ordem da lista e, depois, os 8 mutantes. -1 se não é da vara.
        /// </summary>
        public static int Indice(Item peixe, bool mutante, int especie = 0)
        {
            // (16/12/2026) os místicos novos, depois dos mutantes (os números de antes não mudam: o save guarda por eles)
            if (peixe == Item.PeixeMistico)
            {
                for (int i = 0; i < _misticos.Length; i++) if (_misticos[i].especie == especie) return _peixes.Length + _mutantes.Length + i;
                return -1;
            }
            var lista = mutante ? _mutantes : _peixes;
            for (int i = 0; i < lista.Length; i++) if (lista[i].item == peixe) return mutante ? _peixes.Length + i : i;
            return -1;
        }

        /// <summary>A ficha pelo número do caderno (null fora da faixa).</summary>
        public static JeitoDoPeixe PeloIndice(int k) => k < 0 ? null : k < _peixes.Length ? _peixes[k]
            : k < _peixes.Length + _mutantes.Length ? _mutantes[k - _peixes.Length]
            : k < Quantos ? _misticos[k - _peixes.Length - _mutantes.Length] : null;

        /// <summary>Os 22 peixes e os 8 mutantes (o sorteio da etapa 2, PescaJogador.SortearPeixe).</summary>
        public static IEnumerable<JeitoDoPeixe> Todos
        {
            get
            {
                foreach (var p in _peixes) yield return p;
                foreach (var m in _mutantes) yield return m;
                foreach (var m in _misticos) yield return m;   // (16/12/2026)
            }
        }

        /// <summary>A ficha do peixe (ou da versão mutante dele); a perca-sol para o que não tiver uma.</summary>
        public static JeitoDoPeixe De(Item peixe, bool mutante = false, int especie = 0)
        {
            // (16/12/2026) o místico novo pela espécie (sem ela, o primeiro)
            if (peixe == Item.PeixeMistico)
            {
                foreach (var m in _misticos) if (m.especie == especie) return m;
                return _misticos[0];
            }
            if (mutante)
                foreach (var m in _mutantes) if (m.item == peixe) return m;
            foreach (var p in _peixes) if (p.item == peixe) return p;
            return _peixes[0];
        }

        /// <summary>A ficha do peixe da mochila, pelas cores dele (o mutante e a espécie do místico novo).</summary>
        public static JeitoDoPeixe Do(Item peixe, ulong cores) => De(peixe, PeixeNaMochila.Mutante(cores), PeixeNaMochila.Especie(cores));

        /// <summary>O item é um peixe da vara (um dos 22, ou o místico novo)?</summary>
        public static bool EhDaVara(Item i)
        {
            if (i == Item.PeixeMistico) return true;
            foreach (var p in _peixes) if (p.item == i) return true;
            return false;
        }
    }
}
