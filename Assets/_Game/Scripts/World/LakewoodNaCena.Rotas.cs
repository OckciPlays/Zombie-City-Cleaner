using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O caminho pelas ruas de um ponto a outro (28/11/2026, a etapa 3 do Docs/26: a emboscada armada no caminho da casa ao
    /// bunker). O <see cref="PelaRua"/> vai cruzamento a cruzamento, escolhendo o lado mais reto ou o do rumo, e se perdia
    /// longe do destino (o teste: terminava a 277 m do portão do bunker). Aqui, a busca A* pelo grafo das estradas do mapa: os
    /// pontos de cada estrada (a cada 8 m) ligados em fila, e os de estradas diferentes a menos de 12 m ligados entre si (os
    /// cruzamentos e os T). O grafo é montado uma vez por mapa.
    /// </summary>
    public partial class LakewoodNaCena
    {
        sealed class GrafoDasRuas
        {
            public object mapa;
            public Vector3[] pos;
            public List<int>[] vizinhos;
            public int[] estradaDe;
            public float[] meiaLargura;
        }

        static GrafoDasRuas _grafo;
        const float LigacaoNasEsquinas = 12f;

        GrafoDasRuas Grafo()
        {
            var chao = ChaoNoMapa;
            var estradas = chao != null ? chao.Estradas : null;
            if (estradas == null || estradas.Count == 0) return null;
            if (_grafo != null && ReferenceEquals(_grafo.mapa, chao)) return _grafo;
            int n = 0;
            foreach (var e in estradas) if (e.Pontos != null) n += e.Pontos.Length;
            var g = new GrafoDasRuas { mapa = chao, pos = new Vector3[n], vizinhos = new List<int>[n], estradaDe = new int[n], meiaLargura = new float[n] };
            var grade = new Dictionary<long, List<int>>();
            long Chave(Vector3 p) => ((long)Mathf.FloorToInt(p.x / LigacaoNasEsquinas) << 32) ^ (uint)Mathf.FloorToInt(p.z / LigacaoNasEsquinas);
            int k = 0;
            for (int e = 0; e < estradas.Count; e++)
            {
                var pts = estradas[e].Pontos;
                if (pts == null) continue;
                for (int i = 0; i < pts.Length; i++, k++)
                {
                    float alt = estradas[e].Alturas != null && i < estradas[e].Alturas.Length ? estradas[e].Alturas[i] : 0f;
                    var w = OrigemDeLakewood.NoMundo(new Vector3(pts[i].x, alt, pts[i].y));
                    g.pos[k] = w;
                    g.estradaDe[k] = e;
                    g.meiaLargura[k] = estradas[e].MeiaLargura;
                    g.vizinhos[k] = new List<int>(3);
                    if (i > 0)
                    {
                        g.vizinhos[k].Add(k - 1);
                        g.vizinhos[k - 1].Add(k);
                    }
                    long c = Chave(w);
                    if (!grade.TryGetValue(c, out var lista)) grade[c] = lista = new List<int>();
                    lista.Add(k);
                }
            }
            // as esquinas: os pontos de estradas diferentes a menos de 12 m (o mais perto de cada outra estrada)
            var melhorPorEstrada = new Dictionary<int, (int no, float d)>();
            for (int a = 0; a < n; a++)
            {
                var p = g.pos[a];
                melhorPorEstrada.Clear();
                int cx = Mathf.FloorToInt(p.x / LigacaoNasEsquinas), cz = Mathf.FloorToInt(p.z / LigacaoNasEsquinas);
                for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    long c = ((long)(cx + dx) << 32) ^ (uint)(cz + dz);
                    if (!grade.TryGetValue(c, out var lista)) continue;
                    foreach (int b in lista)
                    {
                        if (g.estradaDe[b] == g.estradaDe[a]) continue;
                        float d = Horizontal(g.pos[b] - p);
                        if (d > LigacaoNasEsquinas) continue;
                        if (!melhorPorEstrada.TryGetValue(g.estradaDe[b], out var antes) || d < antes.d) melhorPorEstrada[g.estradaDe[b]] = (b, d);
                    }
                }
                foreach (var kv in melhorPorEstrada)
                {
                    int b = kv.Value.no;
                    if (!g.vizinhos[a].Contains(b)) g.vizinhos[a].Add(b);
                    if (!g.vizinhos[b].Contains(a)) g.vizinhos[b].Add(a);
                }
            }
            _grafo = g;
            return g;
        }

        // o ponto do grafo mais perto (no plano)
        static int MaisPerto(GrafoDasRuas g, Vector3 p, out float distancia)
        {
            int melhor = -1;
            distancia = float.MaxValue;
            for (int i = 0; i < g.pos.Length; i++)
            {
                float d = Horizontal(g.pos[i] - p);
                if (d < distancia) { distancia = d; melhor = i; }
            }
            return melhor;
        }

        /// <summary>
        /// O caminho mais curto pelas ruas, da estrada mais perto de <paramref name="de"/> até a mais perto de
        /// <paramref name="ate"/> (os pontos no mundo, na altura do asfalto). 'sobra' é quanto o último ponto ficou longe de
        /// 'ate' (a rua não chega lá). Vazio sem estradas ou sem caminho.
        /// </summary>
        public List<Vector3> PelasRuasAte(Vector3 de, Vector3 ate, out float sobra)
        {
            var lista = new List<Vector3>();
            sobra = float.MaxValue;
            var g = Grafo();
            if (g == null) return lista;
            int inicio = MaisPerto(g, de, out _);
            int fim = MaisPerto(g, ate, out sobra);
            if (inicio < 0 || fim < 0) return lista;
            int n = g.pos.Length;
            var custo = new float[n];
            var veio = new int[n];
            var fechado = new bool[n];
            for (int i = 0; i < n; i++) { custo[i] = float.MaxValue; veio[i] = -1; }
            custo[inicio] = 0f;
            // (a fila de prioridade: um SortedSet pela nota, com o índice para desempatar)
            var fila = new SortedSet<(float nota, int no)>();
            fila.Add((Horizontal(g.pos[fim] - g.pos[inicio]), inicio));
            while (fila.Count > 0)
            {
                var atual = fila.Min;
                fila.Remove(atual);
                int a = atual.no;
                if (fechado[a]) continue;
                fechado[a] = true;
                if (a == fim) break;
                foreach (int b in g.vizinhos[a])
                {
                    if (fechado[b]) continue;
                    float c = custo[a] + Vector3.Distance(g.pos[a], g.pos[b]);
                    if (c >= custo[b]) continue;
                    custo[b] = c;
                    veio[b] = a;
                    fila.Add((c + Horizontal(g.pos[fim] - g.pos[b]), b));
                }
            }
            if (veio[fim] < 0 && fim != inicio) return lista;
            for (int i = fim; i >= 0; i = veio[i]) lista.Add(g.pos[i]);
            lista.Reverse();
            return lista;
        }

        /// <summary>A meia largura da rua no ponto da estrada mais perto (m); sem estradas, 3,5.</summary>
        public float MeiaLarguraDaRua(Vector3 p)
        {
            var g = Grafo();
            if (g == null) return 3.5f;
            int i = MaisPerto(g, p, out float d);
            return i >= 0 && d < 30f && g.meiaLargura[i] > 0.5f ? g.meiaLargura[i] : 3.5f;
        }
    }
}
