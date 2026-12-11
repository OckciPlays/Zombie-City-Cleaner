namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// A colheita da mata (06/12/2026, a etapa 5 do Docs/31-A-Vegetacao-Nova.md), de caixinhas provisórias, como os lanches:
    /// o punhado de mirtilos (um montinho de bolinhas azul-escuras com uma folha), os cogumelos (três chapéus bege e marrom em
    /// pé nos seus pés claros) e a amanita (o chapéu vermelho de pintas brancas, o anel e o bulbo). As cores são células da
    /// paleta (Art/Paleta.png): a malha pega a cor pela célula, e o ícone pelo <c>CorDaPaleta</c> do ItensDaCaca.cs.
    /// </summary>
    public static partial class ItensDaCaca
    {
        static Caixa[] PecasDaColheita(Item i) => i switch
        {
            // o montinho: sete bolinhas embaixo, três no meio e uma em cima (cada uma girada 45°, para não parecer um dado), o
            // azul fosco misturado no azul-escuro, e uma folhinha ao lado
            Item.PunhadoDeMirtilos => new[]
            {
                Bolinha(0f, 0.009f, 0f, 4, 0), Bolinha(0.02f, 0.009f, 0f, 12, 1), Bolinha(-0.02f, 0.009f, 0f, 4, 0),
                Bolinha(0.01f, 0.009f, 0.018f, 4, 0), Bolinha(-0.01f, 0.009f, 0.018f, 12, 1),
                Bolinha(0.01f, 0.009f, -0.018f, 4, 0), Bolinha(-0.01f, 0.009f, -0.018f, 4, 0),
                Bolinha(0f, 0.024f, 0.01f, 12, 1), Bolinha(0.01f, 0.024f, -0.007f, 4, 0), Bolinha(-0.01f, 0.024f, -0.007f, 4, 0),
                Bolinha(0f, 0.039f, 0f, 4, 0),
                C(0.038f, 0.0015f, 0.02f, 0.032f, 0.003f, 0.014f, 1, 0, 30f),
            },
            // três cogumelos de alturas diferentes: o pé creme, as lamelas claras por baixo e o chapéu (duas camadas giradas,
            // a de cima mais estreita: a cúpula)
            Item.Cogumelos => new[]
            {
                C(-0.025f, 0.022f, 0f, 0.014f, 0.044f, 0.014f, 10, 9),
                C(-0.025f, 0.046f, 0f, 0.052f, 0.006f, 0.052f, 12, 8), C(-0.025f, 0.046f, 0f, 0.052f, 0.006f, 0.052f, 12, 8, 45f),
                C(-0.025f, 0.054f, 0f, 0.056f, 0.012f, 0.056f, 13, 4), C(-0.025f, 0.054f, 0f, 0.056f, 0.012f, 0.056f, 13, 4, 45f),
                C(-0.025f, 0.064f, 0f, 0.034f, 0.008f, 0.034f, 9, 3), C(-0.025f, 0.064f, 0f, 0.034f, 0.008f, 0.034f, 9, 3, 45f),

                C(0.026f, 0.016f, 0.012f, 0.016f, 0.032f, 0.016f, 10, 9),
                C(0.026f, 0.035f, 0.012f, 0.046f, 0.006f, 0.046f, 12, 8), C(0.026f, 0.035f, 0.012f, 0.046f, 0.006f, 0.046f, 12, 8, 45f),
                C(0.026f, 0.043f, 0.012f, 0.05f, 0.012f, 0.05f, 12, 4), C(0.026f, 0.043f, 0.012f, 0.05f, 0.012f, 0.05f, 12, 4, 45f),
                C(0.026f, 0.052f, 0.012f, 0.03f, 0.007f, 0.03f, 12, 4, 22f),

                C(0.004f, 0.01f, -0.03f, 0.011f, 0.02f, 0.011f, 10, 9),
                C(0.004f, 0.022f, -0.03f, 0.034f, 0.008f, 0.034f, 13, 4), C(0.004f, 0.022f, -0.03f, 0.034f, 0.008f, 0.034f, 13, 4, 45f),
                C(0.004f, 0.029f, -0.03f, 0.02f, 0.006f, 0.02f, 9, 3, 22f),
            },
            // a amanita: o bulbo e o pé brancos, o anel (a saia) no alto do pé, o chapéu vermelho em cúpula e as pintas
            // brancas por cima
            Item.Amanita => new[]
            {
                C(0f, 0.009f, 0f, 0.026f, 0.018f, 0.026f, 14, 11), C(0f, 0.009f, 0f, 0.026f, 0.018f, 0.026f, 14, 11, 45f),
                C(0f, 0.038f, 0f, 0.016f, 0.06f, 0.016f, 14, 11),
                C(0f, 0.056f, 0f, 0.026f, 0.005f, 0.026f, 10, 9), C(0f, 0.056f, 0f, 0.026f, 0.005f, 0.026f, 10, 9, 45f),
                C(0f, 0.07f, 0f, 0.076f, 0.008f, 0.076f, 10, 9), C(0f, 0.07f, 0f, 0.076f, 0.008f, 0.076f, 10, 9, 45f),
                C(0f, 0.078f, 0f, 0.08f, 0.012f, 0.08f, 6, 11), C(0f, 0.078f, 0f, 0.08f, 0.012f, 0.08f, 6, 11, 45f),
                C(0f, 0.089f, 0f, 0.054f, 0.01f, 0.054f, 6, 11), C(0f, 0.089f, 0f, 0.054f, 0.01f, 0.054f, 6, 11, 45f),
                C(0f, 0.0965f, 0f, 0.026f, 0.006f, 0.026f, 6, 11, 22f),
                C(0f, 0.1f, 0f, 0.008f, 0.003f, 0.008f, 14, 11),
                C(0.016f, 0.095f, 0.006f, 0.008f, 0.004f, 0.008f, 14, 11, 20f),
                C(-0.014f, 0.095f, 0.012f, 0.007f, 0.004f, 0.007f, 14, 11, 40f),
                C(-0.006f, 0.095f, -0.017f, 0.008f, 0.004f, 0.008f, 14, 11, 10f),
                C(0.012f, 0.095f, -0.013f, 0.006f, 0.004f, 0.006f, 14, 11),
                C(0.032f, 0.085f, -0.004f, 0.007f, 0.004f, 0.007f, 14, 11, 30f),
                C(-0.03f, 0.085f, -0.008f, 0.007f, 0.004f, 0.007f, 14, 11),
                C(0.004f, 0.085f, 0.031f, 0.006f, 0.004f, 0.006f, 14, 11, 15f),
                C(-0.012f, 0.085f, -0.03f, 0.007f, 0.004f, 0.007f, 14, 11, 35f),
            },
            _ => null,
        };

        // uma bolinha do mirtilo: um cubo de 1,8 cm girado 45° (de cima, um losango; de lado, quase redonda)
        static Caixa Bolinha(float x, float y, float z, int px, int py) => C(x, y, z, 0.018f, 0.018f, 0.018f, px, py, 45f);
    }
}
