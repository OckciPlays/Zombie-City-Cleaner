using UnityEngine;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O peixe pescado guarda quem ele é (28/11/2026, a etapa 5 do Docs/25-Os-Peixes.md): nas "cores" do item da mochila (o
    /// mesmo campo das cores das roupas), o peso, a faixa de tamanho, se é a versão mutante e a cor rara. Assim:
    /// <list type="bullet">
    /// <item>só se juntam na mesma pilha os peixes da mesma espécie, da mesma versão e da mesma faixa (a pilha guarda o peso
    /// do maior);</item>
    /// <item>o comerciante paga pela raridade, pelo tamanho (de 0,7× a 1,6×) e pela versão (a cor rara, 3×; o mutante tem o
    /// preço dele, 4× o do original);</item>
    /// <item>a mochila mostra o tamanho, o peso e a versão nos detalhes.</item>
    /// </list>
    /// Os bits: 0 a 15 o peso (dag, 10 g), 16 e 17 a faixa, 18 o mutante, 19 e 20 a cor rara, 21 a marca de "tem os dados"
    /// (o peixe de antes desta etapa, ou o comprado, não tem: conta como médio, sem peso); 22 a 24 (16/12/2026) a espécie do
    /// místico novo (de 1 a 6: o item PeixeMistico; 0, os outros).
    /// </summary>
    public static class PeixeNaMochila
    {
        public enum Faixa : byte { Pequeno, Medio, Grande, Trofeu }
        public enum CorRara : byte { Nenhuma, Albino, Melanico }

        const ulong Marca = 1UL << 21;
        /// <summary>O que tem de ser igual para dois peixes ficarem na mesma pilha (tudo menos o peso).</summary>
        const ulong DaPilha = ~0xFFFFUL;

        /// <summary>A chance de um peixe sair albino ou escuro (melânico): 1 em 100 (o Docs/25).</summary>
        public const float ChanceDaCorRara = 0.01f;

        public static ulong Cores(int dag, Faixa faixa, bool mutante, CorRara cor, int especie = 0) =>
            (ulong)Mathf.Clamp(dag, 0, 0xFFFF) | ((ulong)faixa << 16) | (mutante ? 1UL << 18 : 0UL) | ((ulong)cor << 19) | Marca
            | ((ulong)(especie & 7) << 22);

        public static bool TemDados(ulong c) => (c & Marca) != 0UL;

        /// <summary>O peixe de 40 kg ou mais (16/12/2026): vai nas duas mãos, como o pneu (InventarioJogador.PeixeNasMaos.cs).</summary>
        public const int DagPesado = 4000;
        public static bool Pesado(Item item, ulong c) => JeitoDoPeixe.EhDaVara(item) && Dag(c) >= DagPesado;
        public static int Dag(ulong c) => TemDados(c) ? (int)(c & 0xFFFFUL) : 0;
        public static float Kg(ulong c) => Dag(c) / 100f;
        public static Faixa FaixaDe(ulong c) => TemDados(c) ? (Faixa)((c >> 16) & 3UL) : Faixa.Medio;
        public static bool Mutante(ulong c) => TemDados(c) && ((c >> 18) & 1UL) != 0UL;
        public static CorRara Cor(ulong c) => TemDados(c) ? (CorRara)((c >> 19) & 3UL) : CorRara.Nenhuma;
        /// <summary>A espécie do místico novo (de 1 a 6; 0, nenhuma).</summary>
        public static int Especie(ulong c) => TemDados(c) ? (int)((c >> 22) & 7UL) : 0;

        /// <summary>
        /// A faixa pelo tamanho dentro da espécie (0 o menor, 1 o maior): pequeno até 0,3, médio até 0,7, grande até 0,92 e o
        /// troféu acima. Como o tamanho sai puxado para os menores (o PescaJogador), cerca de 47% são pequenos, 33% médios, 15%
        /// grandes e 5% troféus.
        /// </summary>
        public static Faixa FaixaPelo(float tamanho01) => tamanho01 < 0.3f ? Faixa.Pequeno : tamanho01 < 0.7f ? Faixa.Medio : tamanho01 < 0.92f ? Faixa.Grande : Faixa.Trofeu;

        /// <summary>A faixa de um peixe pelo peso (kg) na ficha da espécie.</summary>
        public static Faixa FaixaPelo(JeitoDoPeixe j, float kg) => j == null ? Faixa.Medio : FaixaPelo(Mathf.InverseLerp(j.pesoMin, j.pesoMax, kg));

        /// <summary>O peixe pescado agora: o albino ou o escuro saem 1 vez em 100, metade cada.</summary>
        public static CorRara SortearCor() => Random.value < ChanceDaCorRara ? (Random.value < 0.5f ? CorRara.Albino : CorRara.Melanico) : CorRara.Nenhuma;

        /// <summary>Dois itens podem ficar na mesma pilha? (o que não é peixe, sempre; o peixe, só da mesma versão e faixa)</summary>
        public static bool MesmaPilha(Item item, ulong a, ulong b) => !JeitoDoPeixe.EhDaVara(item) || (a & DaPilha) == (b & DaPilha);

        /// <summary>A pilha que recebeu outro peixe: fica o peso do maior.</summary>
        public static ulong Juntar(ulong pilha, ulong chegou) => Dag(chegou) > Dag(pilha) ? (pilha & DaPilha) | (ulong)Dag(chegou) : pilha;

        public static float Multiplicador(Faixa f) => f switch { Faixa.Pequeno => 0.7f, Faixa.Medio => 1f, Faixa.Grande => 1.3f, _ => 1.6f };

        /// <summary>O valor de um peixe (o preço do comerciante na moeda de hoje): a ficha (a do mutante, se for), o tamanho e a cor rara.</summary>
        public static float Valor(Item item, ulong c)
        {
            var j = JeitoDoPeixe.Do(item, c);
            return j.preco * Multiplicador(FaixaDe(c)) * (Cor(c) != CorRara.Nenhuma ? 3f : 1f);
        }

        public static string NomeDa(Faixa f) => f switch { Faixa.Pequeno => "pequeno", Faixa.Medio => "médio", Faixa.Grande => "grande", _ => "troféu" };
        public static string NomeDa(CorRara c) => c switch { CorRara.Albino => "albino", CorRara.Melanico => "escuro (melânico)", _ => "" };

        /// <summary>O nome da raridade (o caderno e a mochila).</summary>
        public static string NomeDa(RaridadeDoPeixe r) => r switch
        {
            RaridadeDoPeixe.Comum => "comum", RaridadeDoPeixe.Raro => "raro", RaridadeDoPeixe.Epico => "épico", RaridadeDoPeixe.Lendario => "lendário", _ => "místico",
        };

        /// <summary>A cor de cada raridade (a do caderno no Docs/25: cinza, azul, roxo, dourado e o verde-pálido do Oco).</summary>
        public static Color CorDa(RaridadeDoPeixe r) => r switch
        {
            RaridadeDoPeixe.Comum => new Color(0.45f, 0.45f, 0.45f),
            RaridadeDoPeixe.Raro => new Color(0.2f, 0.42f, 0.8f),
            RaridadeDoPeixe.Epico => new Color(0.52f, 0.28f, 0.72f),
            RaridadeDoPeixe.Lendario => new Color(0.78f, 0.58f, 0.12f),
            _ => new Color(0.48f, 0.62f, 0.42f),
        };

        /// <summary>A cor do peixe com a cor rara (o círculo da pesca): o albino quase branco, o escuro quase preto.</summary>
        public static Color Tingir(Color c, CorRara cor) => cor switch
        {
            CorRara.Albino => new Color(0.95f, 0.93f, 0.9f),
            CorRara.Melanico => Color.Lerp(c, new Color(0.1f, 0.1f, 0.1f), 0.82f),
            _ => c,
        };
    }
}
