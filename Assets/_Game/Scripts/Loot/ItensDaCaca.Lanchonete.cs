namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// Os lanches da lanchonete do Dia 0 (02/12/2026, a etapa 1 do Docs/27-O-D0-Cheio-e-o-Drey-Rey.md; o Pedro: "Precisamos
    /// colocar alguns itens que não existem"), de caixinhas, como as iscas: o hambúrguer (os dois pães, a carne, o queijo e a
    /// alface) e o cachorro-quente (o pão comprido, a salsicha, a mostarda e o ketchup). As cores são células da paleta.
    /// </summary>
    public static partial class ItensDaCaca
    {
        static Caixa[] PecasDaLanchonete(Item i) => i switch
        {
            // o pão de baixo, a carne, o queijo passando da borda, a alface e o pão de cima (com o topo mais estreito: a
            // cúpula); cada camada mais uma girada 45°, para ficar redonda
            Item.Hamburguer => new[]
            {
                C(0f, 0.012f, 0f, 0.095f, 0.024f, 0.095f, 13, 9), C(0f, 0.012f, 0f, 0.095f, 0.024f, 0.095f, 13, 9, 45f),
                C(0f, 0.032f, 0f, 0.1f, 0.016f, 0.1f, 5, 12), C(0f, 0.032f, 0f, 0.1f, 0.016f, 0.1f, 5, 12, 45f),
                C(0f, 0.042f, 0f, 0.104f, 0.004f, 0.104f, 7, 11),
                C(0f, 0.046f, 0f, 0.1f, 0.005f, 0.1f, 10, 11, 22f),
                C(0f, 0.062f, 0f, 0.096f, 0.026f, 0.096f, 13, 9), C(0f, 0.062f, 0f, 0.096f, 0.026f, 0.096f, 13, 9, 45f),
                C(0f, 0.08f, 0f, 0.064f, 0.012f, 0.064f, 13, 9), C(0f, 0.08f, 0f, 0.064f, 0.012f, 0.064f, 13, 9, 45f),
            },
            // o pão comprido, a salsicha passando das pontas, a linha de mostarda e a de ketchup
            Item.CachorroQuente => new[]
            {
                C(0f, 0.016f, 0f, 0.17f, 0.032f, 0.06f, 13, 9),
                C(0f, 0.034f, 0.021f, 0.165f, 0.012f, 0.018f, 13, 9),
                C(0f, 0.034f, -0.021f, 0.165f, 0.012f, 0.018f, 13, 9),
                C(0f, 0.036f, 0f, 0.19f, 0.024f, 0.026f, 15, 4),
                C(0f, 0.049f, 0.004f, 0.15f, 0.004f, 0.007f, 7, 11),
                C(0f, 0.049f, -0.005f, 0.13f, 0.004f, 0.006f, 6, 11),
            },
            _ => null,
        };
    }
}
