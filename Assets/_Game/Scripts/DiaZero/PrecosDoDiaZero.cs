using System.Collections.Generic;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.DiaZero
{
    /// <summary>As lojas da rua do Dia 0 (01/11/2026, a pedido).</summary>
    /// <summary>
    /// O tipo de loja do Dia 0. Desde 02/12/2026 (a etapa 1 do Docs/27-O-D0-Cheio-e-o-Drey-Rey.md), as lojas comuns da Woodcreek
    /// também são a pesca, os móveis (só vitrine), o camping, os eletrônicos, a lanchonete e os brinquedos (só vitrine). Os
    /// novos vão no fim (o número vai pela rede no pedido do caixa).
    /// </summary>
    public enum LojaDoDia : byte { Mercado, Farmacia, Armas, Ferragens, Roupas, Posto, Pesca, Moveis, Camping, Eletronicos, Lanchonete, Brinquedos }

    /// <summary>Um produto à venda: o item, o preço em dólares e o desgaste dele (o galão vazio é 100; o cheio, 0).</summary>
    public readonly struct Produto
    {
        public readonly Item item;
        public readonly int preco;
        public readonly byte desgaste;
        public readonly string nome;   // vazio: o nome do item

        public Produto(Item item, int preco, byte desgaste = 0, string nome = null)
        {
            this.item = item;
            this.preco = preco;
            this.desgaste = desgaste;
            this.nome = nome;
        }

        public string Nome => string.IsNullOrEmpty(nome) ? Itens.Nome(item) : nome;
    }

    /// <summary>
    /// Os preços do Dia 0 (a pedido em 01/11/2026: "1000 dólares, que são suas economias"; todos os itens do saque, menos a
    /// matéria-prima que se acha depois, como a madeira e o pano). Os mesmos em todas as máquinas: o anfitrião confere a
    /// compra por esta tabela, e não pelo que o cliente mandou. As roupas da loja de roupas têm o preço por peça
    /// (<see cref="PrecoDaRoupa"/>).
    /// </summary>
    public static class PrecosDoDiaZero
    {
        /// <summary>As economias de cada jogador.</summary>
        public const int Economias = 1000;
        /// <summary>
        /// As armas da loja de armas (23/11/2026, o Pedro: "quero deixar as armas principais mais raras e difíceis de acesso,
        /// como se só conseguisse comprar jogadores veteranos"): a pistola custa tudo o que um jogador novo tem ($1.000); a
        /// submetralhadora $2.000, a espingarda $2.500, o rifle $4.000 e a sniper $5.000.
        /// </summary>
        public const int PrecoDaPistola = 1000, PrecoDaSubmetralhadora = 2000, PrecoDaEspingarda = 2500, PrecoDoRifle = 4000, PrecoDaSniper = 5000;
        /// <summary>O caiaque da loja de pesca (02/12/2026, o Pedro: "o caiaque por uns 5000"): só fica marcado no personagem.</summary>
        public const int PrecoDoCaiaque = 5000;

        /// <summary>A loja só de vitrine (nada à venda): os móveis e os brinquedos.</summary>
        public static bool SoVitrine(LojaDoDia l) => l == LojaDoDia.Moveis || l == LojaDoDia.Brinquedos;

        public static string Nome(LojaDoDia l) => l switch
        {
            LojaDoDia.Mercado => "Mercado",
            LojaDoDia.Farmacia => "Farmácia",
            // (09/11/2026, a sucata, 2ª leva: a loja de armas virou a de caça e ferragens, sem as armas de fogo reais; desde
            // 22/11/2026 ela vende a pistola a $1.000, e na Woodcreek é a loja de armas da East Shore Highway)
            LojaDoDia.Armas => "Loja de armas",
            LojaDoDia.Ferragens => "Ferragens e autopeças",
            LojaDoDia.Roupas => "Loja de roupas",
            LojaDoDia.Pesca => "Loja de pesca",
            LojaDoDia.Moveis => "Loja de móveis",
            LojaDoDia.Camping => "Loja de camping",
            LojaDoDia.Eletronicos => "Loja de eletrônicos",
            LojaDoDia.Lanchonete => "Lanchonete",
            LojaDoDia.Brinquedos => "Loja de brinquedos",
            _ => "Loja do posto",
        };

        /// <summary>O que vai escrito na placa da loja.</summary>
        public static string Placa(LojaDoDia l) => l switch
        {
            LojaDoDia.Mercado => "MERCADO",
            LojaDoDia.Farmacia => "FARMÁCIA",
            LojaDoDia.Armas => "CAÇA E FERRAGENS",
            LojaDoDia.Ferragens => "FERRAGENS",
            LojaDoDia.Roupas => "ROUPAS",
            LojaDoDia.Pesca => "PESCA",
            LojaDoDia.Moveis => "MÓVEIS",
            LojaDoDia.Camping => "CAMPING",
            LojaDoDia.Eletronicos => "ELETRÔNICOS",
            LojaDoDia.Lanchonete => "LANCHONETE",
            LojaDoDia.Brinquedos => "BRINQUEDOS",
            _ => "CONVENIÊNCIA",
        };

        static readonly Dictionary<LojaDoDia, Produto[]> _produtos = new Dictionary<LojaDoDia, Produto[]>
        {
            [LojaDoDia.Mercado] = new[]
            {
                new Produto(Item.Comida, 3), new Produto(Item.Feijao, 2), new Produto(Item.Milho, 2), new Produto(Item.Sopa, 3),
                new Produto(Item.Carne, 6), new Produto(Item.Agua, 2), new Produto(Item.Leite, 4), new Produto(Item.Suco, 4),
                new Produto(Item.RefrigeranteGarrafa, 3), new Produto(Item.RefrigeranteLata, 1), new Produto(Item.Energetico, 3),
                new Produto(Item.Salgadinho, 3), new Produto(Item.Chocolate, 2), new Produto(Item.BarraDeEnergia, 2),
                new Produto(Item.GarrafaTermica, 20), new Produto(Item.Pilhas, 8), new Produto(Item.Lanterna, 25),
            },
            [LojaDoDia.Farmacia] = new[]
            {
                new Produto(Item.Remedio, 12), new Produto(Item.Comprimidos, 9), new Produto(Item.Antibiotico, 25),
                new Produto(Item.KitMedico, 45), new Produto(Item.Atadura, 5), new Produto(Item.Bandagem, 5), new Produto(Item.Gaze, 4),
                new Produto(Item.Desinfetante, 6), new Produto(Item.SprayAntisseptico, 8), new Produto(Item.Agua, 2),
                new Produto(Item.BarraDeEnergia, 2),
                // a tala (05/11/2026): no fim, porque o pedido manda o índice do produto
                new Produto(Item.Tala, 10),
                // a bandagem antisséptica (05/11/2026, a etapa 2): também no fim
                new Produto(Item.BandagemAntisseptica, 7),
                // o calmante (06/11/2026, a mente): também no fim
                new Produto(Item.Calmante, 14),
            },
            // a de caça e ferragens (09/11/2026, a sucata, 2ª leva; a proposta aceita pelo Pedro): era a loja de armas, e as
            // armas de fogo reais e a munição delas saíram (as reais só com os militares). As brancas, a pesca, a pólvora, a
            // sucata (os pregos e os parafusos soltos) e a luz. A "pistola" do expositor virou a faca, o machado e o bastão
            [LojaDoDia.Armas] = new[]
            {
                new Produto(Item.Faca, 40), new Produto(Item.Machado, 45), new Produto(Item.Bastao, 20),
                new Produto(Item.VaraDePesca, 35), new Produto(Item.Isca, 5), new Produto(Item.Polvora, 14),
                new Produto(Item.Sucata, 3, 0, "sucata (pregos e parafusos)"), new Produto(Item.Lanterna, 25), new Produto(Item.Pilhas, 8),
                // a pistola (22/11/2026, a etapa 4 do Docs/23, o D0 na Woodcreek: o Pedro escolheu "Pistola a $1.000"): o preço
                // das economias inteiras de um jogador. No fim, porque o pedido manda o índice do produto
                new Produto(Item.Pistola, PrecoDaPistola),
                // as armas longas e a munição (23/11/2026, o Pedro: "Na loja de arma está faltando algumas armas, como
                // espingarda, sniper, rifle (vão precisar de ajustes no preço, claro). Também munições"): nos expositores
                // de armas longas e nas estantes de munição da loja de armas da Woodcreek. Cada caixa tem 60 balas; os
                // preços do Pedro (23/11/2026): a caixa de 9mm $50, a de calibre 12 $100, a de 5,56 $120 e a de 7,62 $150
                new Produto(Item.Espingarda, PrecoDaEspingarda), new Produto(Item.Rifle, PrecoDoRifle), new Produto(Item.Sniper, PrecoDaSniper),
                new Produto(Item.Municao9mm, 50), new Produto(Item.Municao12, 100), new Produto(Item.Municao556, 120), new Produto(Item.Municao762, 150),
                // a submetralhadora (23/11/2026, o Pedro: "SMG 2000"), também no fim
                new Produto(Item.Submetralhadora, PrecoDaSubmetralhadora),
                // as ovas, a isca das trutas e do salmão (28/11/2026, a etapa 3 da pesca), no fim
                new Produto(Item.Ovas, 6),
            },
            [LojaDoDia.Ferragens] = new[]
            {
                new Produto(Item.KitDeReparo, 30), new Produto(Item.Macaco, 50), new Produto(Item.Pneu, 90), new Produto(Item.Bateria, 120),
                new Produto(Item.Vela, 10), new Produto(Item.Radiador, 150), new Produto(Item.Galao, 15, 100, "galão de gasolina (vazio)"),
                new Produto(Item.Corda, 12), new Produto(Item.FitaAdesiva, 6), new Produto(Item.Pregos, 5),
                new Produto(Item.VaraDePesca, 35), new Produto(Item.Isca, 5), new Produto(Item.Lanterna, 25), new Produto(Item.Pilhas, 8),
                new Produto(Item.Machado, 45), new Produto(Item.Faca, 40),
                new Produto(Item.Agua, 2), new Produto(Item.RefrigeranteLata, 1), new Produto(Item.Energetico, 3),
            },
            [LojaDoDia.Roupas] = new[]
            {
                new Produto(Item.MochilaPequena, 30), new Produto(Item.MochilaMedia, 60), new Produto(Item.MochilaGrande, 100),
            },
            [LojaDoDia.Posto] = new[]
            {
                new Produto(Item.Galao, 32, 0, "galão com 10 L de gasolina"), new Produto(Item.Galao, 15, 100, "galão de gasolina (vazio)"),
                new Produto(Item.Agua, 2), new Produto(Item.RefrigeranteLata, 1), new Produto(Item.Energetico, 3), new Produto(Item.Salgadinho, 3),
                new Produto(Item.Chocolate, 2), new Produto(Item.BarraDeEnergia, 2), new Produto(Item.Pilhas, 8), new Produto(Item.Lanterna, 25),
            },
            // as lojas novas (02/12/2026, a etapa 1 do Docs/27): a pesca (o caiaque é à parte, na vitrine: CaiaqueNaVitrine), o
            // camping, os eletrônicos e a lanchonete (os lanches novos). Os móveis e os brinquedos são só vitrine
            [LojaDoDia.Pesca] = new[]
            {
                new Produto(Item.VaraDePesca, 35), new Produto(Item.Isca, 5), new Produto(Item.Ovas, 6), new Produto(Item.GarrafaTermica, 20),
                new Produto(Item.Faca, 40), new Produto(Item.Corda, 12), new Produto(Item.Lanterna, 25), new Produto(Item.Pilhas, 8),
                new Produto(Item.Agua, 2), new Produto(Item.Energetico, 3), new Produto(Item.BarraDeEnergia, 2),
            },
            [LojaDoDia.Camping] = new[]
            {
                new Produto(Item.Lampiao, 40), new Produto(Item.Corda, 12), new Produto(Item.GarrafaTermica, 20), new Produto(Item.Lanterna, 25),
                new Produto(Item.Pilhas, 8), new Produto(Item.MochilaPequena, 30), new Produto(Item.MochilaMedia, 60), new Produto(Item.MochilaGrande, 100),
                new Produto(Item.Faca, 40), new Produto(Item.Machado, 45), new Produto(Item.FitaAdesiva, 6), new Produto(Item.Agua, 2),
                new Produto(Item.BarraDeEnergia, 2), new Produto(Item.Sopa, 3),
            },
            [LojaDoDia.Eletronicos] = new[]
            {
                new Produto(Item.Pilhas, 8), new Produto(Item.Lanterna, 25), new Produto(Item.Fios, 6), new Produto(Item.FitaAdesiva, 6),
                new Produto(Item.Ferramenta, 25),
            },
            [LojaDoDia.Lanchonete] = new[]
            {
                new Produto(Item.Hamburguer, 8), new Produto(Item.CachorroQuente, 6), new Produto(Item.RefrigeranteLata, 1),
                new Produto(Item.RefrigeranteGarrafa, 3), new Produto(Item.Suco, 4), new Produto(Item.Agua, 2), new Produto(Item.Leite, 4),
                new Produto(Item.Salgadinho, 3), new Produto(Item.Chocolate, 2),
            },
        };

        /// <summary>
        /// Quantos do item cada jogador pode levar no Dia 0, somando todas as compras (05/11/2026, sem a vida voltando
        /// sozinha: com os $1000, dava para levar 22 kits); 0: sem limite. O anfitrião confere no pagamento.
        /// </summary>
        public static int Limite(Item item) => item switch
        {
            Item.KitMedico => 2,
            Item.Tala => 2,
            Item.Atadura => 6,
            Item.Bandagem => 6,
            Item.BandagemAntisseptica => 6,
            // o spray: cada um tem 5 usos (a etapa 2)
            Item.SprayAntisseptico => 2,
            Item.Comprimidos => 6,
            Item.Remedio => 4,
            // os ingredientes do kit (senão se monta o kit que a farmácia não vende): no máximo 2 kits a mais (cada álcool
            // também dá 3 bandagens antissépticas)
            Item.Gaze => 4,
            Item.Desinfetante => 2,
            Item.Antibiotico => 2,
            Item.Calmante => 3,
            // a pólvora e a sucata da loja de caça (09/11/2026): o bastante para começar o Armeiro de sucata, não um arsenal
            Item.Polvora => 5,
            Item.Sucata => 24,
            Item.Pistola => 1,
            // as armas longas, uma de cada; a munição, poucas caixas (23/11/2026)
            Item.Submetralhadora => 1,
            Item.Espingarda => 1,
            Item.Rifle => 1,
            Item.Sniper => 1,
            Item.Municao9mm => 3,
            Item.Municao12 => 3,
            Item.Municao556 => 2,
            Item.Municao762 => 2,
            _ => 0,
        };

        public static Produto[] Produtos(LojaDoDia l) => _produtos.TryGetValue(l, out var p) ? p : new Produto[0];

        /// <summary>O produto 'indice' da loja (o que o cliente manda), ou null.</summary>
        public static Produto? DaLoja(LojaDoDia l, int indice)
        {
            var p = Produtos(l);
            return indice >= 0 && indice < p.Length ? p[indice] : (Produto?)null;
        }

        static readonly Dictionary<string, int> _roupas = new Dictionary<string, int>
        {
            // a cabeça
            ["Bone"] = 15, ["Bone_Militar"] = 25, ["Gorro"] = 12, ["Capacete"] = 35, ["Chapeu_Cauboi"] = 40, ["Capacete_Militar"] = 90, ["Bandana"] = 8,
            // os óculos
            ["Oculos_Sol"] = 20, ["Oculos_Aviador"] = 35, ["Oculos_Protecao"] = 15, ["Oculos_Esportivo"] = 30, ["Oculos_Tatico"] = 45, ["Visao_Noturna"] = 350,
            // o rosto
            ["Mascara_Cirurgica"] = 3, ["Mascara_Pano"] = 8, ["Bandana_Rosto"] = 8, ["Gola_Tubular"] = 12, ["Respirador"] = 30, ["Mascara_Gas"] = 120, ["Balaclava"] = 15,
            // o tronco e por cima
            ["Camiseta_V"] = 15, ["Camisa_Xadrez"] = 30, ["Camisa_Social"] = 35, ["Regata"] = 10, ["Camisa_Militar"] = 40,
            ["Jaqueta_Capuz"] = 55, ["Jaqueta_Lona"] = 70, ["Jaqueta_Couro"] = 150, ["Jaqueta_Esportiva"] = 60, ["Moletom"] = 40, ["Moletom_Ziper"] = 45,
            ["Colete_Refletivo"] = 20, ["Colete_Tatico"] = 180, ["Cinto_Ferramentas"] = 25, ["Cinto_Tatico"] = 40,
            // as pernas, os pés e as mãos
            ["Calca_Cargo"] = 45, ["Calca_Militar"] = 55, ["Calca_Trabalho"] = 50, ["Jardineira"] = 60, ["Jeans_Rasgado"] = 45,
            ["Bota_Trabalho"] = 80, ["Bota_Couro"] = 95, ["Coturno"] = 110, ["Tenis_Baixo"] = 50, ["Bota_Cauboi"] = 90,
            ["Luva_Tatica"] = 35, ["Luva_Sem_Dedos"] = 20,
        };

        /// <summary>O preço de uma peça da loja de roupas (0: não está à venda).</summary>
        public static int PrecoDaRoupa(string peca) => peca != null && _roupas.TryGetValue(peca, out int p) ? p : 0;

        /// <summary>A peça da loja no lugar 'lugar' (o de <see cref="AparenciaDoJogador.LugaresDaLoja"/>) e o índice dela + 1.</summary>
        public static int PrecoDaRoupa(int lugar, int valor)
        {
            var l = AparenciaDoJogador.LugaresDaLoja;
            if (lugar < 0 || lugar >= l.Length || valor <= 0 || valor > l[lugar].pecas.Length) return 0;
            return PrecoDaRoupa(l[lugar].pecas[valor - 1]);
        }

        /// <summary>"$ 1.000" (o ponto nos milhares, como no Brasil).</summary>
        public static string Dinheiro(int valor) => "$ " + valor.ToString("N0", new System.Globalization.CultureInfo("pt-BR"));
    }
}
