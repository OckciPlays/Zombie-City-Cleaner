using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Combat
{
    /// <summary>
    /// O clipe de um som gerado por código. Uma amostra inválida (NaN ou infinita) num clipe contamina a mixagem e cala
    /// todo o áudio do jogo, que fica só com um ruído: foi o que o som de abrir a lata fazia (um filtro instável, veja
    /// <see cref="SomDePasso.Faixa"/>). Aqui elas viram silêncio, e o erro aparece no console.
    /// </summary>
    public static class SomGerado
    {
        // (17/12/2026, a pedido do Pedro: os sons do Pixabay que ele aprovou no lugar dos feitos em código) o nome do clipe
        // gerado e o prefixo dos gravados em Resources/Gravados. Com eles, o Clip devolve o primeiro gravado (e o
        // Efeitos.Som sorteia entre as variações, Sorteado); sem eles, o feito em código, como antes.
        const string PastaDosGravados = "Gravados";
        static readonly Dictionary<string, string> NoLugar = new Dictionary<string, string>
        {
            ["Recarga"] = "recarga_", ["Abrir lata"] = "lata_", ["Abrir tampa"] = "tampa_", ["Largar"] = "largar_",
            ["Desmaio"] = "desmaio_", ["Dentes batendo"] = "dentes_",
            ["Maço sacudindo"] = "maco_", ["Tragada"] = "tragada_", ["Sopro"] = "sopro_homem_", ["Peteleco"] = "peteleco_",
            ["Pano rasgando"] = "pano_rasgando_", ["Velcro"] = "velcro_", ["Cartela"] = "cartela_", ["Spray"] = "spray_",
            ["Sucata: batendo"] = "sucata_batendo_", ["Sucata: soltando"] = "sucata_soltando_", ["Sucata: desmontando"] = "sucata_desmontando_",
            ["Barbante arrebentando"] = "barbante_", ["Pregos"] = "pregos_", ["Tábuas arrancadas"] = "tabuas_",
            ["Motor tossindo"] = "motor_tossindo_", ["Abastecendo com o galão"] = "abastecendo_",
            ["Porta: trancada"] = "porta_trancada_", ["Porta: gazua"] = "porta_gazua_", ["Porta: pé de cabra"] = "porta_pedecabra_",
            ["Porta: forçando"] = "porta_forcando_", ["Bipe do ping"] = "ping_",
        };
        static readonly Dictionary<AudioClip, AudioClip[]> _variacoes = new Dictionary<AudioClip, AudioClip[]>();

        /// <summary>Os gravados de Resources/Gravados com o prefixo (null sem eles), no canal do mixer do som de nome <paramref name="nome"/>.</summary>
        public static AudioClip[] Gravados(string nome, string prefixo)
        {
            var g = SonsGravados.Varios(PastaDosGravados, prefixo);
            if (g == null) return null;
            MixerDeSom.Marcar(g, MixerDeSom.PeloNome(nome));
            _variacoes[g[0]] = g;
            return g;
        }

        /// <summary>Uma das variações gravadas do clipe, sorteada (o próprio clipe, sem elas).</summary>
        public static AudioClip Sorteado(AudioClip clip) =>
            clip != null && _variacoes.TryGetValue(clip, out var g) && g.Length > 1 ? g[Random.Range(0, g.Length)] : clip;

        public static AudioClip Clip(string nome, float[] dados, int taxa = 44100)
        {
            if (NoLugar.TryGetValue(nome, out var prefixo))
            {
                var g = Gravados(nome, prefixo);
                if (g != null) return g[0];
            }
            int ruins = 0;
            for (int i = 0; i < dados.Length; i++)
            {
                if (float.IsNaN(dados[i]) || float.IsInfinity(dados[i]))
                {
                    dados[i] = 0f;
                    ruins++;
                }
            }
            if (ruins > 0) Debug.LogError($"O som \"{nome}\" saiu com {ruins} amostras inválidas (viraram silêncio).");
            var clip = AudioClip.Create(nome, dados.Length, 1, taxa, false);
            clip.SetData(dados, 0);
            return clip;
        }
    }
}
