using System;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>De onde uma camada do chão tira a densidade (o <see cref="IChaoDasCamadas"/> do lugar).</summary>
    public enum FonteDaCamada : byte
    {
        /// <summary>A densidade da grama (<see cref="IChaoDaGrama.Grama"/>).</summary>
        Grama,
        /// <summary>As folhas caídas (<see cref="IChaoDasCamadas.Folhas"/>): cheias sob as árvores.</summary>
        Folhas,
        /// <summary>A mata fechada (1 - <see cref="IChaoDaGrama.Clareira"/>).</summary>
        Mata,
        /// <summary>O aberto (<see cref="IChaoDaGrama.Clareira"/>).</summary>
        Clareira,
    }

    /// <summary>Uma peça de uma camada: a malha (com as submalhas) e um material por submalha.</summary>
    [Serializable]
    public class PecaRasteira
    {
        public Mesh malha;
        public Material[] materiais = Array.Empty<Material>();
        [Tooltip("A chance relativa desta peça entre as da camada.")] public float peso = 1f;
        [Tooltip("A escala sorteada por instância (de, até).")] public Vector2 escala = new Vector2(0.85f, 1.15f);
    }

    /// <summary>
    /// Uma camada do chão (as folhas caídas, o mato, as flores): as peças, quantas por m², de onde vem a densidade, até
    /// onde aparece e o quanto a peça sobe do chão. Desenhada pela <see cref="CamadasDoChao"/>.
    /// </summary>
    [Serializable]
    public class CamadaRasteira
    {
        public string nome = "Camada";
        public PecaRasteira[] pecas = Array.Empty<PecaRasteira>();
        [Tooltip("Peças por m² onde a fonte é 1.")] public float densidade = 1f;
        public FonteDaCamada fonte = FonteDaCamada.Folhas;
        [Tooltip("A fonte precisa passar disto para nascer alguma peça (0 a 1).")] [Range(0f, 1f)] public float minimo = 0f;
        [Tooltip("Até onde aparece (m), na qualidade Alta.")] public float alcance = 25f;
        [Tooltip("As peças em grupos (as flores): a densidade multiplicada por um ruído de manchas.")] public bool manchas;
        [Tooltip("O tamanho das manchas (m).")] public float tamanhoDaMancha = 6f;
        [Tooltip("O quanto a peça deita na normal do chão (0 em pé, 1 deitada).")] [Range(0f, 1f)] public float deitaNaNormal = 0f;
        [Tooltip("O quanto a peça sobe pela normal do chão (de, até), em m: as folhas chatas nunca no plano do chão.")]
        public Vector2 ergue = Vector2.zero;
        [Tooltip("Entre as peças que se cruzam, mais isto (m) por degrau (4 degraus): nenhuma folha no plano da outra.")]
        public float degrau = 0f;
        [Tooltip("Faz sombra (as peças pequenas não).")] public bool sombra;
        [Tooltip("O sal da semente: cada camada sorteia as suas posições (sem repetir os tufos da grama nem as outras camadas).")]
        public int sal = 1;
    }

    /// <summary>Um arbusto de mirtilo: os galhos e as folhas, e os frutos à parte (o arbusto colhido é desenhado sem eles).</summary>
    [Serializable]
    public class ArbustoDeMirtilo
    {
        public Mesh arbusto;
        public Mesh frutos;
    }

    /// <summary>
    /// O catálogo da vegetação nova da mata (06/12/2026, Docs/31-A-Vegetacao-Nova.md): as camadas do chão (as folhas caídas,
    /// o mato e as flores, do Low-Lying Plant Pack refeitas no Blender/Vegetacao), os pés de mirtilo, os cogumelos (do chão
    /// e os cachos de tronco) e os troncos caídos, com os materiais. Preenchido pelo menu Zombie City Cleaner > Floresta >
    /// Montar a vegetação nova (Editor/Floresta/MontagemDaVegetacaoNova.cs); as malhas e as texturas estão em
    /// Art/Floresta/Rasteiras.
    /// Os eixos das malhas (na Unity): o pé na origem, no chão, o alto em +Y. Os cachos: o X ao longo do tronco; o
    /// Cacho_Topo com a normal da superfície em +Y, o Cacho_Lado com a normal em +Z e o "para cima" do mundo em +Y.
    /// Os troncos: deitados ao longo de X, a origem no centro, no chão (o eixo a 0,85 x o raio).
    /// (06/12/2026, à noite) Mais as flores, as moitas e o mato do resto do pacote (Blender/Vegetacao/flores_extra.py: as
    /// camadas Moitas e FloresDoCampo, e o Mato com o capim e os lúpulos coloridos) e a toca do guaxinim (a origem no pé,
    /// no chão; a boca onde o objeto BocaDaToca do FBX está: na Unity, no -Z).
    /// </summary>
    [CreateAssetMenu(menuName = "Zombie City Cleaner/Vegetação da mata", fileName = "VegetacaoDaMata")]
    public class VegetacaoDaMata : ScriptableObject
    {
        [Header("As camadas do chão")]
        public CamadaRasteira[] camadas = Array.Empty<CamadaRasteira>();

        [Header("O mirtilo")]
        public ArbustoDeMirtilo[] mirtilos = Array.Empty<ArbustoDeMirtilo>();
        public Material materialDoMirtilo;

        [Header("Os cogumelos")]
        [Tooltip("Os do chão comestíveis (Boletus e Macrolepiota).")] public Mesh[] cogumelosDoChao = Array.Empty<Mesh>();
        [Tooltip("As Amanitas (venenosas).")] public Mesh[] amanitas = Array.Empty<Mesh>();
        [Tooltip("Os cachos de madeira para o alto do tronco (normal em +Y).")] public Mesh[] cachosDoTopo = Array.Empty<Mesh>();
        [Tooltip("Os cachos de madeira para o lado do tronco (normal em +Z).")] public Mesh[] cachosDoLado = Array.Empty<Mesh>();
        [Tooltip("O material de cada malha de cogumelo (casado pelo nome da malha no MontagemDaVegetacaoNova).")]
        public Material materialDoBoletus, materialDaMacroAmanita, materialDaMadeira;

        [Header("Os troncos caídos")]
        public Mesh[] troncos = Array.Empty<Mesh>();
        [Tooltip("O comprimento e o raio de cada tronco (m), na ordem de troncos.")] public Vector2[] medidasDosTroncos = Array.Empty<Vector2>();
        public Material materialDaCasca, materialDoCerne;

        [Header("A toca do guaxinim (o Cracked Tree Trunk refeito no Blender/Vegetacao/toca.py)")]
        [Tooltip("O toco oco em pé (3,55 m), de perto.")] public Mesh toca;
        [Tooltip("O mesmo toco com a metade dos triângulos, de longe.")] public Mesh tocaDeLonge;
        [Tooltip("A malha do colisor (não convexa; não é desenhada).")] public Mesh colisorDaToca;
        public Material materialDaToca;
        [Tooltip("A boca da toca no espaço da malha (o chão na frente do buraco), lida do objeto BocaDaToca do FBX.")]
        public Vector3 bocaDaToca = new Vector3(0.04f, 0f, -0.773f);

        /// <summary>A camada pelo nome (null se não houver).</summary>
        public CamadaRasteira Camada(string nome)
        {
            foreach (var c in camadas)
                if (c != null && c.nome == nome) return c;
            return null;
        }

        /// <summary>O material de uma malha de cogumelo (pelo nome dela).</summary>
        public Material MaterialDoCogumelo(Mesh m)
        {
            if (m == null) return materialDaMadeira;
            string n = m.name;
            if (n.Contains("Boletus")) return materialDoBoletus;
            if (n.Contains("Amanita") || n.Contains("Macrolepiota")) return materialDaMacroAmanita;
            return materialDaMadeira;
        }
    }
}
