using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O Lakewood só com as árvores (06/12/2026, a pedido do Pedro: "precisamos criar algumas árvores testes naquela scene de
    /// teste 3d para eu avaliar a animação dos tipos de cortes que temos hoje, também avaliar o deslizamento"; Docs/30): na
    /// cena de teste do E (<see cref="CenaDeTesteDoE"/>), uns pinheiros de verdade (os prefabs do Lakewood) que o machado corta
    /// pelo mesmo caminho do jogo (os entalhes, a queda, o tronco que escorrega do toco, as toras e o machado preso), sem o
    /// mapa. Nesse modo o objeto NÃO é o <see cref="Instancia"/> (os sistemas que perguntam "estou no Lakewood?" continuam
    /// vendo a cena de teste como antes): as árvores, as toras e o machado usam o <see cref="DasArvores"/>, que no jogo é o
    /// próprio Lakewood. O chão é plano, na altura dada (<see cref="AlturaDoChao"/>).
    /// </summary>
    public partial class LakewoodNaCena
    {
        /// <summary>Quem desenha as árvores do machado: o Lakewood do jogo, ou o das árvores do teste (sem o mapa).</summary>
        public static LakewoodNaCena DasArvores { get; private set; }

        bool _soAsArvores;
        float _alturaDoTeste;
        // as plantas do teste de cada bloco, no mundo e na ordem das chaves (as do bloco, as mesmas no espaço do mapa)
        readonly Dictionary<Vector2Int, List<PlantaDaFloresta>> _plantasDoTeste = new Dictionary<Vector2Int, List<PlantaDaFloresta>>();

        /// <summary>Só as árvores do teste (sem o mapa).</summary>
        public bool SoAsArvores => _soAsArvores;

        /// <summary>Há um chão para as toras, os cavacos e o machado caído (o do mapa, ou o plano do teste).</summary>
        public bool TemChao => ChaoNoMundo != null || _soAsArvores;

        /// <summary>A altura do chão no ponto do mundo (no teste, a do chão plano).</summary>
        public float AlturaDoChao(float x, float z) => ChaoNoMundo != null ? ChaoNoMundo.Altura(x, z) : _alturaDoTeste;

        /// <summary>
        /// Cria o Lakewood só com as árvores (o objeto nasce desligado, para o Awake já saber o modo), com os prefabs dos
        /// pinheiros do Lakewood (a ordem das espécies PinheiroAlto1 em diante) e o chão plano na altura dada.
        /// </summary>
        public static LakewoodNaCena SoComAsArvores(GameObject[] pinheiros, float alturaDoChao, Transform pai = null)
        {
            var go = new GameObject("Árvores do teste (o Lakewood sem o mapa)");
            go.SetActive(false);
            if (pai != null) go.transform.SetParent(pai, false);
            var l = go.AddComponent<LakewoodNaCena>();
            l.pinheiros = pinheiros;
            l._soAsArvores = true;
            l._alturaDoTeste = alturaDoChao;
            go.SetActive(true);
            return l;
        }

        // o Awake do modo: só a floresta (os montes dos prefabs, o pai dos pinheiros no canto do mapa)
        void AwakeSoComAsArvores()
        {
            DasArvores = this;
            _pai = new GameObject("Lakewood (só as árvores)").transform;
            _pai.SetParent(transform, false);
            _pai.position = OrigemDeLakewood.NoMundo(Vector3.zero);
            PrepararAFloresta();
        }

        void OnDestroySoComAsArvores()
        {
            if (_paiDosPinheiros != null) Destroy(_paiDosPinheiros.gameObject);   // (na raiz da cena)
            LimparEntalhes();
            if (DasArvores == this) DasArvores = null;
        }

        /// <summary>
        /// Planta os pinheiros do teste (o pé no mundo; a espécie de PinheiroAlto1 a PinheiroPequeno5), já como objetos. Cada
        /// bloco de 64 m é plantado uma vez (o segundo pedido no mesmo bloco não entra: as chaves das árvores mudariam).
        /// Devolve quantos entraram.
        /// </summary>
        public int PlantarParaTeste(IList<PlantaDaFloresta> noMundo)
        {
            if (!_soAsArvores || noMundo == null) return 0;
            var porBloco = new Dictionary<Vector2Int, List<PlantaDaFloresta>>();
            foreach (var pl in noMundo)
            {
                if (!ArvoresDoMundo.EmPe(pl)) continue;
                var ch = ArvoresDoMundo.BlocoDe(pl.Posicao.x, pl.Posicao.z);
                if (ch.x < 0 || ch.y < 0 || _plantasDoTeste.ContainsKey(ch)) continue;
                if (!porBloco.TryGetValue(ch, out var l)) porBloco[ch] = l = new List<PlantaDaFloresta>();
                l.Add(pl);
            }
            int n = 0;
            foreach (var kv in porBloco)
            {
                _plantasDoTeste[kv.Key] = kv.Value;
                var noMapa = new List<PlantaDaFloresta>(kv.Value.Count);
                var matrizes = new Matrix4x4[kv.Value.Count];
                for (int k = 0; k < kv.Value.Count; k++)
                {
                    var pl = kv.Value[k];
                    matrizes[k] = Matrix4x4.TRS(pl.Posicao, Quaternion.Euler(0f, pl.Giro, 0f), Vector3.one * pl.Escala);
                    pl.Posicao = OrigemDeLakewood.NoMapa(pl.Posicao);
                    noMapa.Add(pl);
                }
                var b = new Bloco { Chave = kv.Key, Plantas = noMapa, Matrizes = matrizes };
                _blocos[kv.Key] = b;
                n += PorOsPinheiros(b);
            }
            return n;
        }

        /// <summary>As plantas do teste do bloco (no mundo), para o <see cref="ArvoresDoMundo"/>.</summary>
        internal void PlantasDoTeste(int bx, int bz, List<PlantaDaFloresta> saida)
        {
            if (_plantasDoTeste.TryGetValue(new Vector2Int(bx, bz), out var l)) saida.AddRange(l);
        }
    }
}
