using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// As 5 varas de pesca (16/12/2026, a pedido do Pedro: "uma onde é um graveto e linha, a mais básica de todas, utiliza
    /// iscas comuns ... a vara incomum, utiliza isca incomum, vara rara iscas raras e vara lendária iscas lendárias, também
    /// tem a vara mística ... sem essas varas melhores não daria para pescar"). O nível vai de 1 (o graveto) a 5 (a mística),
    /// como o das iscas (<see cref="JeitoDoPeixe.NivelDa"/>) e o das raridades dos peixes (comum = 1 ... místico = 5):
    /// <list type="bullet">
    /// <item>a vara só leva a isca do nível dela ou abaixo (o R pula as outras);</item>
    /// <item>só morde o peixe da raridade dela ou abaixo (<see cref="PescaJogador.Sortear"/>);</item>
    /// <item>a vara acima da raridade do peixe facilita a briga, como a isca (<see cref="JeitoDoPeixe.Ajustado"/>).</item>
    /// </list>
    /// Os modelos (D:\teste blender\Varas, todos com as medidas da vara de hoje: os clipes servem para todas) trocam a malha
    /// nos braços e no corpo (<see cref="MalhasDasVaras"/>). A incomum é a vara de antes (o Item.VaraDePesca).
    /// As receitas: o graveto à mão; a rara e a lendária na mesa. A mística não tem receita (o Pedro, 16/12/2026): só sai
    /// numa missão dos NPCs pescadores (a fazer, na parte dos NPCs).
    /// </summary>
    public static class Varas
    {
        /// <summary>Do nível 1 ao 5.</summary>
        public static readonly Item[] Todas = { Item.VaraDeGraveto, Item.VaraDePesca, Item.VaraRara, Item.VaraLendaria, Item.VaraMistica };

        /// <summary>O nome de cada uma nos arquivos (Art/Pesca/Varas/Vara_&lt;Nome&gt;.fbx), do nível 1 ao 5.</summary>
        public static readonly string[] Nomes = { "Graveto", "Incomum", "Rara", "Lendaria", "Mistica" };

        public static int Nivel(Item i) => i switch
        {
            Item.VaraDeGraveto => 1,
            Item.VaraDePesca => 2,
            Item.VaraRara => 3,
            Item.VaraLendaria => 4,
            Item.VaraMistica => 5,
            _ => 0,
        };

        public static bool EhVara(Item i) => Nivel(i) > 0;

        /// <summary>A vara leva essa isca?</summary>
        public static bool LevaAIsca(int nivelDaVara, Isca i) => JeitoDoPeixe.NivelDa(i) <= nivelDaVara;

        /// <summary>A vara pesca essa raridade?</summary>
        public static bool PescaA(int nivelDaVara, RaridadeDoPeixe r) => (int)r + 1 <= nivelDaVara;

        /// <summary>Alguma vara na mochila (o anfitrião confere a pesca)?</summary>
        public static bool TemAlguma(InventarioJogador inv)
        {
            foreach (var v in Todas) if (inv.Quantos(v) > 0) return true;
            return false;
        }
    }
}
