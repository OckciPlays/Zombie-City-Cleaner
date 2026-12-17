using System.Collections.Generic;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// Os peixes novos de caixinhas (27/11/2026, o Docs/25-Os-Peixes.md), provisórios até os modelos de verdade: deitados de
    /// lado, como o salmão (o X é o comprimento, o Y a grossura, o Z a altura do corpo), com o dorso, o flanco, a barriga, a
    /// cabeça, a cauda, a nadadeira de cima e o olho; os bagres e os esturjões com os bigodes, os esturjões com o focinho, os
    /// lúcios com a cabeça comprida. As cores são células da paleta (Art/Paleta.png, as mesmas do <c>CorDaPaleta</c>).
    /// </summary>
    public static partial class ItensDaCaca
    {
        static Caixa[] PecasDoPeixe(Item i) => i switch
        {
            Item.PercaAmarela => Peixe(0.2f, 0.07f, (2, 2), (6, 10), (6, 1)),
            Item.Crappie => Peixe(0.2f, 0.09f, (13, 1), (5, 5), (14, 11)),
            Item.TrutaDeRiacho => Peixe(0.22f, 0.06f, (15, 7), (8, 2), (8, 11)),
            Item.Smallmouth => Peixe(0.3f, 0.1f, (3, 2), (12, 4), (6, 1)),
            Item.TrutaMarrom => Peixe(0.32f, 0.08f, (5, 14), (12, 4), (6, 1)),
            Item.Carpa => Peixe(0.42f, 0.15f, (12, 2), (3, 6), (6, 1)),
            Item.Walleye => Peixe(0.36f, 0.08f, (15, 3), (6, 10), (14, 11)),
            Item.Lucio => Peixe(0.55f, 0.08f, (2, 2), (12, 7), (6, 1), cabeca: 1.5f),
            Item.Steelhead => Peixe(0.45f, 0.1f, (6, 6), (5, 5), (13, 11)),
            Item.BagreCabecaChata => Peixe(0.5f, 0.1f, (5, 14), (12, 4), (12, 8), bigodes: true, cabeca: 1.3f),
            Item.Muskie => Peixe(0.9f, 0.13f, (15, 7), (3, 5), (12, 8), cabeca: 1.5f),
            Item.TrutaAncia => Peixe(0.8f, 0.16f, (13, 1), (2, 8), (5, 13)),
            Item.EsturjaoDoLago => Peixe(1.1f, 0.16f, (5, 14), (13, 1), (12, 8), bigodes: true, focinho: true),
            Item.EsturjaoBranco => Peixe(1.6f, 0.22f, (6, 6), (2, 8), (14, 11), bigodes: true, focinho: true),
            // o Lúcio-Oco, de olhos brancos; o Guardião, albino, de olhos rosados
            Item.LucioOco => Peixe(0.7f, 0.1f, (0, 9), (3, 5), (5, 13), cabeca: 1.5f, olho: (14, 11)),
            Item.Guardiao => Peixe(1.4f, 0.2f, (15, 11), (14, 11), (5, 13), bigodes: true, cabeca: 1.3f, olho: (13, 11)),
            Item.PeixeMistico => Peixe(1.3f, 0.2f, (0, 9), (3, 5), (5, 13), cabeca: 1.3f, olho: (14, 11)),   // (16/12/2026)
            _ => null,
        };

        // 'L' o comprimento do corpo e 'H' a altura dele (m); a grossura é 45% da altura (as medidas do salmão)
        static Caixa[] Peixe(float L, float H, (int x, int y) dorso, (int x, int y) flanco, (int x, int y) barriga,
                             bool bigodes = false, bool focinho = false, float cabeca = 1f, (int x, int y)? olho = null)
        {
            // (o ícone é visto de cima e de lado: o flanco deitado encurta pela metade, e o peixe virava um graveto; o corpo
            // um pouco mais alto que o de verdade deixa ele legível na mochila)
            H *= 1.45f;
            float T = H * 0.45f;
            var o = olho ?? (2, 3);
            float tamOlho = UnityEngine.Mathf.Min(L * 0.04f, 0.03f);
            var lista = new List<Caixa>
            {
                C(0f, T * 0.5f, 0f, L, T, H, flanco.x, flanco.y),                                          // o corpo
                C(0f, T * 0.52f, H * 0.4f, L * 0.94f, T * 1.04f, H * 0.26f, dorso.x, dorso.y),             // o dorso
                C(0f, T * 0.51f, -H * 0.38f, L * 0.83f, T * 1.02f, H * 0.22f, barriga.x, barriga.y),       // a barriga
                C(L * (0.5f + 0.097f * cabeca), T * 0.47f, 0f, L * 0.194f * cabeca, T * 0.93f, H * 0.8f, dorso.x, dorso.y),   // a cabeça
                C(-L * 0.6f, T * 0.27f, 0f, L * 0.19f, T * 0.27f, H * 1.1f, dorso.x, dorso.y),             // a cauda
                C(L * 0.03f, T * 0.49f, H * 0.64f, L * 0.19f, T * 0.13f, H * 0.3f, dorso.x, dorso.y),      // a nadadeira de cima
                C(L * (0.5f + 0.13f * cabeca), T * 0.97f, H * 0.12f, tamOlho, T * 0.09f, tamOlho, o.x, o.y),   // o olho
            };
            float frente = L * (0.5f + 0.194f * cabeca);
            if (focinho) lista.Add(C(frente + L * 0.05f, T * 0.45f, -H * 0.05f, L * 0.12f, T * 0.6f, H * 0.35f, dorso.x, dorso.y));
            if (bigodes)
            {
                lista.Add(C(frente + L * 0.04f, T * 0.5f, -H * 0.3f, L * 0.12f, 0.006f, 0.006f, 2, 0));
                lista.Add(C(frente + L * 0.04f, T * 0.5f, -H * 0.42f, L * 0.1f, 0.006f, 0.006f, 2, 0));
            }
            return lista.ToArray();
        }
    }
}
