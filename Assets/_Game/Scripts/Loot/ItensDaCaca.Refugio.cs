namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// Os kits do refúgio (10/12/2026, a Parte B do Docs/32: ConstrucoesNoMundo.Refugio.cs), de caixinhas provisórias, como
    /// o kit da mesa de oficina: um caixote de 0,6 × 0,4 × 0,4 m com a peça que diz qual é cada um (a morsa da bancada, as
    /// tábuas do depósito, o saco de sementes da horta, a cruz vermelha da enfermaria, as toras amarradas da torre e a caixa
    /// de metal com a lâmpada do gerador). As cores são células da paleta (Art/Paleta.png) que o <c>CorDaPaleta</c> do
    /// ItensDaCaca.cs conhece (o ícone sai certo).
    /// </summary>
    public static partial class ItensDaCaca
    {
        // (10/12/2026, a Parte B do Docs/32) os kits do refúgio: um caixote de 0,6 × 0,4 × 0,4 m com a peça de cada um
        static Caixa[] PecasDoRefugio(Item i) => i switch
        {
            Item.BancadaDeConserto => Caixote(
                // a morsa: a base, os dois mordentes, o fuso e a alavanca
                C(0.05f, 0.43f, 0f, 0.2f, 0.06f, 0.16f, 4, 3),
                C(0.05f, 0.5f, -0.05f, 0.2f, 0.1f, 0.05f, 1, 3),
                C(0.05f, 0.5f, 0.05f, 0.2f, 0.1f, 0.05f, 1, 3),
                C(0.05f, 0.49f, 0.13f, 0.025f, 0.025f, 0.12f, 14, 3),
                C(0.05f, 0.49f, 0.19f, 0.16f, 0.02f, 0.02f, 14, 3)),
            Item.Deposito => Caixote(
                // as tábuas por cima, uma meio torta
                C(0f, 0.42f, -0.1f, 0.62f, 0.04f, 0.12f, 13, 4),
                C(0f, 0.42f, 0.04f, 0.62f, 0.04f, 0.12f, 12, 4),
                C(0.02f, 0.46f, -0.03f, 0.6f, 0.04f, 0.12f, 13, 4, 6f)),
            Item.Horta => Caixote(
                // o saco de sementes verde, amarrado na boca
                C(0.04f, 0.53f, 0f, 0.26f, 0.26f, 0.2f, 2, 2),
                C(0.04f, 0.68f, 0f, 0.1f, 0.05f, 0.08f, 2, 2),
                C(0.04f, 0.665f, 0f, 0.12f, 0.02f, 0.1f, 13, 4),
                C(-0.18f, 0.42f, 0.08f, 0.08f, 0.04f, 0.08f, 12, 7)),
            Item.Enfermaria => Caixote(
                // a cruz vermelha num quadrado branco, na frente e em cima
                C(0f, 0.2f, 0.203f, 0.24f, 0.24f, 0.01f, 14, 11),
                C(0f, 0.2f, 0.209f, 0.18f, 0.05f, 0.01f, 6, 11),
                C(0f, 0.2f, 0.209f, 0.05f, 0.18f, 0.01f, 6, 11),
                C(0f, 0.405f, 0f, 0.24f, 0.01f, 0.24f, 14, 11),
                C(0f, 0.413f, 0f, 0.18f, 0.01f, 0.05f, 6, 11),
                C(0f, 0.413f, 0f, 0.05f, 0.01f, 0.18f, 6, 11)),
            Item.TorreDeVigia => Caixote(
                // três toras deitadas e as duas voltas de corda
                C(0f, 0.45f, -0.06f, 0.7f, 0.1f, 0.1f, 7, 3),
                C(0f, 0.45f, 0.06f, 0.7f, 0.1f, 0.1f, 8, 3),
                C(0f, 0.54f, 0f, 0.68f, 0.1f, 0.1f, 7, 3, 3f),
                C(-0.2f, 0.48f, 0f, 0.03f, 0.17f, 0.24f, 13, 4),
                C(0.2f, 0.48f, 0f, 0.03f, 0.17f, 0.24f, 13, 4)),
            Item.Gerador => Caixote(
                // a caixa de metal, o vidro da lâmpada e a tampa de cima
                C(-0.08f, 0.5f, 0f, 0.3f, 0.2f, 0.22f, 4, 3),
                C(-0.08f, 0.605f, 0f, 0.31f, 0.01f, 0.23f, 1, 3),
                C(0.16f, 0.47f, 0f, 0.06f, 0.14f, 0.06f, 1, 3),
                C(0.16f, 0.57f, 0f, 0.09f, 0.08f, 0.09f, 6, 10),
                C(0.16f, 0.615f, 0f, 0.1f, 0.015f, 0.1f, 1, 3)),
            _ => null,
        };

        // o caixote (as tábuas dos lados, mais escuras, e as duas ripas da frente) e, por cima, as peças do kit
        static Caixa[] Caixote(params Caixa[] pecas)
        {
            var c = new Caixa[6 + pecas.Length];
            c[0] = C(0f, 0.2f, 0f, 0.6f, 0.4f, 0.4f, 8, 3);
            c[1] = C(0f, 0.12f, 0.202f, 0.58f, 0.06f, 0.01f, 7, 3);
            c[2] = C(0f, 0.3f, 0.202f, 0.58f, 0.06f, 0.01f, 7, 3);
            c[3] = C(0f, 0.12f, -0.202f, 0.58f, 0.06f, 0.01f, 7, 3);
            c[4] = C(0.302f, 0.2f, 0f, 0.01f, 0.38f, 0.06f, 7, 3);
            c[5] = C(-0.302f, 0.2f, 0f, 0.01f, 0.38f, 0.06f, 7, 3);
            for (int k = 0; k < pecas.Length; k++) c[6 + k] = pecas[k];
            return c;
        }
    }
}
