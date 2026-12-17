using UnityEngine;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// Os modelos de verdade dos peixes (16/12/2026, D:\teste blender\Fauna\export\peixes: os modelos do Pedro, com textura
    /// própria), no lugar das caixinhas provisórias do <see cref="ItensDaCaca"/> (o ItensDaCaca.Peixes.cs) e do loot.py. A
    /// Editor/MontagemDosPeixes (menu Zombie City Cleaner > Pesca > Montar os peixes) põe cada um em Resources/Peixes:
    /// <list type="bullet">
    /// <item>&lt;nome&gt;.prefab: a malha (deitada de lado como as caixinhas: o X o comprimento, com a cabeça em +X; o Y a
    /// grossura, de 0 para cima; o Z a altura do corpo) e o material com a textura;</item>
    /// <item>Icone_&lt;nome&gt;.png (128 px por casa da mochila) e Foto_&lt;nome&gt;.png (600×500), na vista dos ícones.</item>
    /// </list>
    /// O nome é o do item; os 6 místicos novos (16/12/2026: um item só, o <see cref="Item.PeixeMistico"/>, com a espécie nas
    /// cores) são "Mistico_&lt;arquivo&gt;". Sem o prefab, o peixe continua com o modelo de antes. Os que ainda não têm modelo
    /// (a perca-sol, a truta-de-riacho, a truta-arco-íris, o bagre-do-canal, o black bass e a truta-dourada) ficam como estão.
    /// </summary>
    public static class PeixesDosModelos
    {
        /// <summary>Os peixes com modelo e o nome do arquivo de cada um em D:\teste blender\Fauna\export\peixes.</summary>
        public static readonly (Item item, string arquivo)[] Todos =
        {
            (Item.PercaAmarela, "PercaAmarela"), (Item.Crappie, "Crappie"), (Item.Smallmouth, "Smallmouth"),
            (Item.TrutaMarrom, "TrutaMarrom"), (Item.Carpa, "Carpa"), (Item.Walleye, "Walleye"), (Item.Lucio, "Lucio"),
            (Item.Salmao, "SalmaoRei"), (Item.Steelhead, "Steelhead"), (Item.BagreCabecaChata, "BagreCabecaChata"),
            // os lendários e os místicos (o Fantasma de Pine Ridge usa o modelo azul brilhante, a pedido do Pedro)
            (Item.Muskie, "Fantasma"), (Item.TrutaAncia, "Ancia"), (Item.EsturjaoDoLago, "VelhoDaRepresa"),
            (Item.EsturjaoBranco, "GiganteDaBarragem"), (Item.LucioOco, "LucioOco"), (Item.Guardiao, "Guardiao"),
        };

        /// <summary>
        /// Os 6 místicos novos (16/12/2026), na ordem da espécie (1 a 6, <see cref="Player.JeitoDoPeixe.Misticos"/>): o arquivo
        /// e o comprimento (m; o modelo vem com 1 m e a montagem estica).
        /// </summary>
        public static readonly (string arquivo, float comprimento)[] Misticos =
        {
            ("Abismo", 1.3f), ("SombraDoLago", 1.2f), ("Destruidor", 1.1f), ("ReiDasAguas", 1.0f), ("TerrorDoLago", 1.5f),
            ("GuardiaoDasProfundezas", 1.8f),
        };

        /// <summary>
        /// Os 8 mutantes (16/12/2026, feitos no Blender pela sessão O Oco a partir dos peixes normais, aprovados pelo Pedro): o
        /// item do original e o arquivo; o peixe com a marca de mutante nas cores usa este modelo ("Mutante_&lt;Item&gt;").
        /// </summary>
        public static readonly (Item item, string arquivo)[] Mutantes =
        {
            (Item.PeixePequeno, "PercaSolMutante_v7"), (Item.PercaAmarela, "PercaAmarelaMutante_v7"), (Item.Crappie, "CrappieMutante_v7"),
            (Item.Bagre, "BagreDoCanalMutante_v7"), (Item.Carpa, "CarpaMutante_v6"), (Item.Walleye, "WalleyeMutante_v6"),
            (Item.PeixeGrande, "BlackBassMutante_v6"), (Item.EsturjaoDoLago, "VelhoContaminado_v6"),
        };

        public const string Pasta = "Peixes";

        /// <summary>Quantos modelos (os peixes e os místicos novos).</summary>
        public static int Quantos => Todos.Length + Misticos.Length + Mutantes.Length;

        /// <summary>O nome do modelo k no Resources/Peixes e em Art/Pesca/Peixes.</summary>
        public static string Nome(int k) => k < Todos.Length ? Todos[k].item.ToString()
            : k < Todos.Length + Misticos.Length ? "Mistico_" + Misticos[k - Todos.Length].arquivo
            : "Mutante_" + Mutantes[k - Todos.Length - Misticos.Length].item;

        /// <summary>O item do modelo k e o comprimento dele (0: como veio).</summary>
        public static (Item item, float comprimento) DoModelo(int k) =>
            k < Todos.Length ? (Todos[k].item, 0f) : k < Todos.Length + Misticos.Length ? (Item.PeixeMistico, Misticos[k - Todos.Length].comprimento)
            : (Mutantes[k - Todos.Length - Misticos.Length].item, 0f);

        // o modelo do peixe (o místico novo pela espécie nas cores; sem ela, o primeiro)
        static int Indice(Item i, ulong cores)
        {
            if (i == Item.PeixeMistico) return Todos.Length + Mathf.Clamp(Player.PeixeNaMochila.Especie(cores), 1, Misticos.Length) - 1;
            // (16/12/2026) o mutante: o modelo dele (sem um, o do original)
            if (Player.PeixeNaMochila.Mutante(cores))
                for (int m = 0; m < Mutantes.Length; m++) if (Mutantes[m].item == i) return Todos.Length + Misticos.Length + m;
            for (int k = 0; k < Todos.Length; k++) if (Todos[k].item == i) return k;
            return -1;
        }

        public static bool TemModelo(Item i) => Indice(i, 0UL) >= 0;

        static readonly bool[] _carregado = new bool[Quantos];
        static readonly Mesh[] _malhas = new Mesh[Quantos];
        static readonly Material[] _materiais = new Material[Quantos];
        static readonly Texture2D[] _icones = new Texture2D[Quantos], _fotos = new Texture2D[Quantos];

        static int Carregar(Item i, ulong cores)
        {
            int k = Indice(i, cores);
            if (k < 0 || _carregado[k]) return k;
            _carregado[k] = true;
            string nome = Nome(k);
            var go = Resources.Load<GameObject>($"{Pasta}/{nome}");
            if (go != null)
            {
                var mf = go.GetComponent<MeshFilter>();
                var mr = go.GetComponent<MeshRenderer>();
                _malhas[k] = mf != null ? mf.sharedMesh : null;
                _materiais[k] = mr != null ? mr.sharedMaterial : null;
            }
            _icones[k] = Resources.Load<Texture2D>($"{Pasta}/Icone_{nome}");
            _fotos[k] = Resources.Load<Texture2D>($"{Pasta}/Foto_{nome}");
            return k;
        }

        /// <summary>A malha do peixe (o chão e a mão; null: sem modelo ainda). As cores escolhem o místico novo.</summary>
        public static Mesh MalhaDo(Item i, ulong cores = 0UL)
        {
            int k = Carregar(i, cores);
            return k >= 0 ? _malhas[k] : null;
        }

        /// <summary>O material com a textura do peixe (null: o da paleta, de sempre).</summary>
        public static Material MaterialDo(Item i, ulong cores = 0UL)
        {
            int k = Carregar(i, cores);
            return k >= 0 && _malhas[k] != null ? _materiais[k] : null;
        }

        public static Texture2D IconeDo(Item i, ulong cores = 0UL)
        {
            int k = Carregar(i, cores);
            return k >= 0 ? _icones[k] : null;
        }

        public static Texture2D FotoDo(Item i, ulong cores = 0UL)
        {
            int k = Carregar(i, cores);
            return k >= 0 ? _fotos[k] : null;
        }
    }
}
