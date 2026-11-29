namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// As iscas novas de caixinhas (28/11/2026, a etapa 3 do Docs/25-Os-Peixes.md), provisórias até os modelos de verdade: o
    /// pote de ovas (o vidro e as ovas laranja por dentro, a tampa), a colher de pesca (a folha prateada, a faixa vermelha e o
    /// anzol) e as carnes (o bife da carne crua, cada uma na cor dela: o urso escuro, o Oco cinza-esverdeado, o Long
    /// esverdeado, o Brutamonte um naco grande e o chefe quase preto, com veias vermelhas). As cores são células da paleta
    /// (as do <c>CorDaPaleta</c>, todas já usadas).
    /// </summary>
    public static partial class ItensDaCaca
    {
        static Caixa[] PecasDaIsca(Item i) => i switch
        {
            // o pote de ovas: o vidro claro, as ovas laranja à mostra no meio e a tampa de metal
            Item.Ovas => new[]
            {
                C(0f, 0.035f, 0f, 0.07f, 0.07f, 0.07f, 5, 5),
                C(0f, 0.032f, 0f, 0.074f, 0.05f, 0.05f, 8, 11),
                C(0f, 0.032f, 0f, 0.05f, 0.05f, 0.074f, 8, 11),
                C(0f, 0.077f, 0f, 0.076f, 0.014f, 0.076f, 1, 3),
            },
            // a colher: a folha oval de metal, a faixa vermelha, a argola e o anzol
            Item.Colher => new[]
            {
                C(0f, 0.005f, 0f, 0.075f, 0.01f, 0.03f, 14, 3),
                C(0f, 0.005f, 0f, 0.05f, 0.01f, 0.036f, 14, 3),
                C(0.005f, 0.011f, 0f, 0.03f, 0.003f, 0.022f, 6, 11),
                C(0.045f, 0.005f, 0f, 0.012f, 0.006f, 0.006f, 4, 3),
                C(-0.048f, 0.005f, 0f, 0.022f, 0.004f, 0.004f, 2, 3),
                C(-0.058f, 0.005f, 0.007f, 0.004f, 0.004f, 0.016f, 2, 3),
            },
            Item.CarneDeUrso => Carne(1f, (2, 0), (10, 3), (5, 14)),
            Item.CarneDeOco => Carne(0.9f, (3, 5), (13, 1), (5, 13)),
            Item.CarneDeLong => Carne(0.9f, (15, 3), (6, 10), (12, 7)),
            Item.CarneDeBrutamonte => Carne(1.35f, (13, 1), (12, 2), (10, 3)),
            Item.CarneDeChefe => Carne(1.15f, (6, 3), (0, 3), (6, 11)),
            _ => null,
        };

        // o bife (as medidas da carne crua), na escala dada: a carne, a capa de um lado e o calombo por cima
        static Caixa[] Carne(float k, (int x, int y) carne, (int x, int y) capa, (int x, int y) calombo) => new[]
        {
            C(0f, 0.0225f * k, -0.008f * k, 0.15f * k, 0.045f * k, 0.085f * k, carne.x, carne.y),
            C(0f, 0.0235f * k, 0.043f * k, 0.15f * k, 0.047f * k, 0.018f * k, capa.x, capa.y),
            C(-0.02f * k, 0.051f * k, -0.01f * k, 0.08f * k, 0.012f * k, 0.05f * k, calombo.x, calombo.y),
        };
    }
}
