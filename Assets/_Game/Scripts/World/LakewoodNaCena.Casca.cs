using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// A casca de verdade dos pinheiros (18/11/2026, o corte em cunha, CorteNaMadeira.cs). O tronco do modelo é um prisma de 6
    /// lados que afina para cima, com os anéis torcidos uns em relação aos outros; a cápsula de colisão (e o raio da tabela da
    /// floresta) não serve para colar o corte na casca (ele ficava 4 a 6 cm para fora ou para dentro). Uma vez por espécie, a
    /// malha do LOD0 vira um colisor escondido, e raios de fora para dentro medem o raio da casca de 5 em 5 cm de altura (até
    /// 3 m) e de 5 em 5 graus: a tabela. Depois, cada pergunta é só a conta na tabela (com a escala e o giro da planta).
    /// (10/12/2026, as placas soltas no tronco deitado) O colisor leva só o tronco (a submalha 0, ou os vértices com o A da cor
    /// abaixo de 128 no pinheiro leve, onde as cartas e o tronco são uma submalha só): antes, o raio batia nas cartas dos
    /// galhos e voltava com 0,5 a 2 m, e o corte saía do tronco (a boca no ar marcava o estêncil sobre a grama, e a madeira de
    /// dentro aparecia ali em placas). Sem as cartas, a tabela vai até o alto do tronco (o tronco caído é cortado até 0,62 da
    /// altura: antes, acima de 3 m, o raio era chutado por uma reta e o eixo, reto). Os tocos de galho (que são do tronco)
    /// saem pela mediana dos ângulos vizinhos. E os raios são medidos do centro do tronco em cada altura (CentroDaCasca), não
    /// do eixo reto: no alto, o tronco torto fica fora dele.
    /// </summary>
    public partial class LakewoodNaCena
    {
        const float PassoDaAltura = 0.05f, AlturaMinimaDaTabela = 3f, AlturaMaximaDaTabela = 30f;
        const int AngulosDaTabela = 72;

        // a tabela de cada espécie: [altura, ângulo] = o raio (m, no prefab sem escala), medido do centro do tronco naquela
        // altura (o centro, no prefab: o tronco entorta, e no alto ele fica a um raio inteiro do eixo reto); null: sem a malha
        sealed class MedidaDaCasca
        {
            public float[,] raios;
            public Vector2[] centros;
        }
        readonly Dictionary<int, MedidaDaCasca> _cascas = new Dictionary<int, MedidaDaCasca>();

        MedidaDaCasca TabelaDaCasca(int especie)
        {
            if (_cascas.TryGetValue(especie, out var medida)) return medida;
            _cascas[especie] = null;
            var prefab = pinheiros != null && especie >= 0 && especie < pinheiros.Length ? pinheiros[especie] : null;
            if (prefab == null) return null;
            var lod = prefab.GetComponent<LODGroup>();
            Renderer r0 = null;
            if (lod != null && lod.lodCount > 0)
                foreach (var r in lod.GetLODs()[0].renderers) if (r != null) { r0 = r; break; }
            if (r0 == null) r0 = prefab.GetComponentInChildren<MeshRenderer>();
            var mf = r0 != null ? r0.GetComponent<MeshFilter>() : null;
            var malha = mf != null ? mf.sharedMesh : null;
            if (malha == null) return null;
            // o colisor da malha, escondido longe de tudo, com a pose do LOD0 dentro do prefab
            var para = prefab.transform.worldToLocalMatrix * r0.transform.localToWorldMatrix;
            var longe = new Vector3(0f, -20000f, 0f);
            var go = new GameObject("Casca (medida)");
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetPositionAndRotation(longe + para.GetColumn(3).ToVector3(), para.rotation);
            go.transform.localScale = para.lossyScale;
            var mc = go.AddComponent<MeshCollider>();
            var soTronco = SoOTronco(malha);
            mc.sharedMesh = soTronco != null ? soTronco : malha;
            Physics.SyncTransforms();
            // a altura da tabela: até o alto do tronco (no prefab, com a pose do LOD0), sem as cartas; com a malha inteira, 3 m
            // e o eixo reto (como antes)
            float ateOnde = AlturaMinimaDaTabela;
            if (soTronco != null)
            {
                var b = soTronco.bounds;
                float topo = float.MinValue;
                for (int c = 0; c < 8; c++)
                {
                    var canto = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                    topo = Mathf.Max(topo, para.MultiplyPoint3x4(canto).y);
                }
                ateOnde = Mathf.Clamp(topo, AlturaMinimaDaTabela, AlturaMaximaDaTabela);
            }
            int alturas = Mathf.RoundToInt(ateOnde / PassoDaAltura) + 1;
            var centros = soTronco != null ? CentrosDoTronco(soTronco, para, alturas) : new Vector2[alturas];
            var tabela = new float[alturas, AngulosDaTabela];
            for (int i = 0; i < alturas; i++)
            {
                float y = i * PassoDaAltura;
                var centro = longe + new Vector3(centros[i].x, y, centros[i].y);
                for (int k = 0; k < AngulosDaTabela; k++)
                {
                    float ang = k * 2f * Mathf.PI / AngulosDaTabela;
                    var dir = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
                    tabela[i, k] = mc.Raycast(new Ray(centro + dir * 3f, -dir), out var hit, 3f) ? 3f - hit.distance : -1f;
                }
            }
            if (Application.isPlaying) { Destroy(go); if (soTronco != null) Destroy(soTronco); }
            else { DestroyImmediate(go); if (soTronco != null) DestroyImmediate(soTronco); }
            SemOsTocos(tabela);
            medida = new MedidaDaCasca { raios = tabela, centros = centros };
            _cascas[especie] = medida;
            return medida;
        }

        // (10/12/2026) o centro do tronco em cada altura da tabela (no prefab, x e z): os pontos onde as faces do tronco cruzam
        // a altura, a média deles, e de novo só com os que ficam perto do meio (os tocos de galho, para fora, não puxam). Sem
        // pontos bastantes (o alto, fino), o centro da altura vizinha
        static Vector2[] CentrosDoTronco(Mesh tronco, Matrix4x4 para, int alturas)
        {
            var v = tronco.vertices;
            var tri = tronco.triangles;
            var w = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) w[i] = para.MultiplyPoint3x4(v[i]);
            var pontos = new List<Vector2>[alturas];
            void Cruza(Vector3 a, Vector3 b, int linha, float y)
            {
                if ((a.y - y) * (b.y - y) > 0f || Mathf.Approximately(a.y, b.y)) return;
                var x = Vector3.Lerp(a, b, (y - a.y) / (b.y - a.y));
                (pontos[linha] ??= new List<Vector2>()).Add(new Vector2(x.x, x.z));
            }
            for (int t = 0; t + 2 < tri.Length; t += 3)
            {
                var a = w[tri[t]]; var b = w[tri[t + 1]]; var c = w[tri[t + 2]];
                float baixo = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), alto = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                int de = Mathf.Max(0, Mathf.CeilToInt(baixo / PassoDaAltura)), ate = Mathf.Min(alturas - 1, Mathf.FloorToInt(alto / PassoDaAltura));
                for (int i = de; i <= ate; i++)
                {
                    float y = i * PassoDaAltura;
                    Cruza(a, b, i, y); Cruza(b, c, i, y); Cruza(c, a, i, y);
                }
            }
            var centros = new Vector2[alturas];
            var tem = new bool[alturas];
            var distancias = new List<float>();
            for (int i = 0; i < alturas; i++)
            {
                var l = pontos[i];
                if (l == null || l.Count < 6) continue;
                var meio = Vector2.zero;
                foreach (var q in l) meio += q;
                meio /= l.Count;
                distancias.Clear();
                foreach (var q in l) distancias.Add((q - meio).magnitude);
                distancias.Sort();
                float raio = distancias[distancias.Count / 2];
                var perto = Vector2.zero;
                int n = 0;
                foreach (var q in l) if ((q - meio).magnitude <= raio * 1.6f) { perto += q; n++; }
                centros[i] = n > 0 ? perto / n : meio;
                tem[i] = true;
            }
            // as alturas sem medida ficam com o centro da vizinha (de baixo; no pé, a de cima)
            int primeira = System.Array.IndexOf(tem, true);
            if (primeira < 0) return new Vector2[alturas];
            for (int i = 0; i < primeira; i++) centros[i] = centros[primeira];
            for (int i = primeira + 1; i < alturas; i++) if (!tem[i]) centros[i] = centros[i - 1];
            // a mediana de 20 cm para cima e para baixo, em x e em z: um anel de tocos de galho puxa a média dos pontos para um
            // lado (no Alto 3, 10 cm de uma vez, por 15 cm de altura), e o tronco de verdade entorta devagar
            const int Janela = 4;
            var suave = new Vector2[alturas];
            var xs = new List<float>(2 * Janela + 1);
            var zs = new List<float>(2 * Janela + 1);
            for (int i = 0; i < alturas; i++)
            {
                xs.Clear(); zs.Clear();
                for (int j = Mathf.Max(0, i - Janela); j <= Mathf.Min(alturas - 1, i + Janela); j++) { xs.Add(centros[j].x); zs.Add(centros[j].y); }
                xs.Sort(); zs.Sort();
                suave[i] = new Vector2(xs[xs.Count / 2], zs[zs.Count / 2]);
            }
            return suave;
        }

        // (10/12/2026) uma cópia da malha só com o tronco: a submalha 0 (o pinheiro de duas submalhas), ou os triângulos com o
        // A da cor dos três vértices abaixo de 128 (o leve: CorteNoPinheiro.Cortar usa o mesmo). Sem como separar (a malha não
        // legível, sem cores, ou nada sobrando), null: a malha inteira, como antes
        static Mesh SoOTronco(Mesh malha)
        {
            if (malha == null || !malha.isReadable) return null;
            int[] tri;
            if (malha.subMeshCount >= 2) tri = malha.GetTriangles(0);
            else
            {
                var cores = malha.colors32;
                if (cores == null || cores.Length != malha.vertexCount) return null;
                var todos = malha.triangles;
                var lista = new List<int>(todos.Length / 2);
                for (int i = 0; i + 2 < todos.Length; i += 3)
                    if (cores[todos[i]].a < 128 && cores[todos[i + 1]].a < 128 && cores[todos[i + 2]].a < 128)
                    {
                        lista.Add(todos[i]); lista.Add(todos[i + 1]); lista.Add(todos[i + 2]);
                    }
                if (lista.Count == todos.Length) return null;   // (sem cartas marcadas: a malha inteira serve)
                tri = lista.ToArray();
            }
            if (tri == null || tri.Length < 3) return null;
            var nova = new Mesh { name = malha.name + " (só o tronco)", indexFormat = malha.indexFormat, hideFlags = HideFlags.HideAndDontSave };
            nova.SetVertices(malha.vertices);
            nova.SetTriangles(tri, 0, true);
            return nova;
        }

        // (10/12/2026) os tocos de galho (do tronco, mas para fora dele): em cada altura, o raio que passa de 1,12 vez a mediana
        // dos ângulos vizinhos (45° para cada lado; sem os que não bateram) vira essa mediana. Medido do centro, o tronco só varia
        // pelas quinas do prisma (uns 8% acima da mediana), que ficam; com 1,25 vez, os tocos num tronco de 30 cm passavam com
        // até 7 cm, e a boca do corte ficava no ar em volta deles (o teste de 10/12/2026)
        static void SemOsTocos(float[,] tabela)
        {
            int alturas = tabela.GetLength(0), n = tabela.GetLength(1);
            // primeiro na vertical: em cada ângulo, a mediana de 20 cm para cima e para baixo. Os anéis de galho (vários tocos na
            // mesma altura, em volta) sobem a mediana dos ângulos, mas cada toco tem só 5 a 10 cm de altura; a casca muda devagar
            // com a altura (a alargadura do pé é contínua: a mediana fica com o do meio)
            const int Vertical = 4;
            var coluna = new float[alturas];
            var vizinhos = new List<float>(2 * Vertical + 1);
            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < alturas; i++) coluna[i] = tabela[i, k];
                for (int i = 0; i < alturas; i++)
                {
                    if (coluna[i] < 0f) continue;
                    vizinhos.Clear();
                    for (int j = Mathf.Max(0, i - Vertical); j <= Mathf.Min(alturas - 1, i + Vertical); j++)
                        if (coluna[j] >= 0f) vizinhos.Add(coluna[j]);
                    if (vizinhos.Count < 3) continue;
                    vizinhos.Sort();
                    tabela[i, k] = Mathf.Min(coluna[i], vizinhos[vizinhos.Count / 2]);
                }
            }
            const int Lado = 9;
            var linha = new float[n];
            var janela = new List<float>(2 * Lado + 1);
            for (int i = 0; i < alturas; i++)
            {
                for (int k = 0; k < n; k++) linha[k] = tabela[i, k];
                for (int k = 0; k < n; k++)
                {
                    if (linha[k] < 0f) continue;
                    janela.Clear();
                    for (int j = -Lado; j <= Lado; j++)
                    {
                        float v = linha[(k + j + n) % n];
                        if (v >= 0f) janela.Add(v);
                    }
                    if (janela.Count < 3) continue;
                    janela.Sort();
                    float mediana = janela[janela.Count / 2];
                    if (linha[k] > mediana * 1.12f + 0.005f) tabela[i, k] = mediana;
                }
            }
        }

        /// <summary>
        /// O raio da casca do pinheiro na altura (m, do pé, ao longo do tronco) e no ângulo do mundo (radianos, o atan2(x, z),
        /// com o tronco em pé; no caído, no espaço do eixo dele). Sem a tabela (ou fora dela), -1. (10/12/2026) O raio é do
        /// centro do tronco naquela altura, o CentroDaCasca: quem põe o corte ou o golpe soma esse centro ao pé.
        /// </summary>
        public float RaioDaCasca(PlantaDaFloresta pl, float altura, float angulo)
        {
            var medida = TabelaDaCasca(IndiceDoPinheiro(pl.Especie));
            if (medida == null) return -1f;
            var tabela = medida.raios;
            float escala = Mathf.Max(0.05f, pl.Escala);
            float y = Mathf.Clamp(altura / escala / PassoDaAltura, 0f, tabela.GetLength(0) - 1.001f);
            float a = Mathf.Repeat((angulo - pl.Giro * Mathf.Deg2Rad) / (2f * Mathf.PI) * AngulosDaTabela, AngulosDaTabela);
            int i0 = Mathf.FloorToInt(y), k0 = Mathf.FloorToInt(a) % AngulosDaTabela, k1 = (k0 + 1) % AngulosDaTabela;
            float fy = y - i0, fa = a - Mathf.Floor(a);
            float v00 = tabela[i0, k0], v01 = tabela[i0, k1], v10 = tabela[i0 + 1, k0], v11 = tabela[i0 + 1, k1];
            if (v00 < 0f || v01 < 0f || v10 < 0f || v11 < 0f) return -1f;
            // (o maior dos vizinhos no ângulo, um pouco: entre dois raios, a quina do polígono pode passar da reta)
            float r = Mathf.Lerp(Mathf.Lerp(v00, v01, fa), Mathf.Lerp(v10, v11, fa), fy);
            float maior = Mathf.Max(Mathf.Max(v00, v01), Mathf.Max(v10, v11));
            return Mathf.Lerp(r, maior, 0.35f) * escala;
        }

        /// <summary>
        /// (10/12/2026) O centro do tronco na altura (m, do pé, ao longo do tronco), em relação ao eixo reto do pé, já com o giro
        /// e a escala da planta (no tronco caído, no espaço do eixo dele, como o RaioDaCasca). O tronco do modelo entorta: no
        /// alto do pinheiro alto, o centro fica a 10 ou 15 cm do eixo, mais que o próprio raio. Sem a tabela, zero.
        /// </summary>
        public Vector3 CentroDaCasca(PlantaDaFloresta pl, float altura)
        {
            var medida = TabelaDaCasca(IndiceDoPinheiro(pl.Especie));
            if (medida == null) return Vector3.zero;
            float escala = Mathf.Max(0.05f, pl.Escala);
            var centros = medida.centros;
            float y = Mathf.Clamp(altura / escala / PassoDaAltura, 0f, centros.Length - 1.001f);
            int i0 = Mathf.FloorToInt(y);
            var c = Vector2.Lerp(centros[i0], centros[i0 + 1], y - i0);
            return Quaternion.Euler(0f, pl.Giro, 0f) * new Vector3(c.x, 0f, c.y) * escala;
        }

        /// <summary>
        /// (10/12/2026) O raio da casca na altura <paramref name="altura"/>, mas contado do centro da altura do corte
        /// (<paramref name="alturaDoCorte"/>): a malha do corte fica toda num centro só, e a beira de cima (20 cm acima) cai
        /// onde o tronco já entortou. Soma a diferença dos dois centros na direção do ângulo (o primeiro termo; o erro é de
        /// meio quadrado da diferença sobre o raio, menos de 1 cm até 6 cm de entorte).
        /// </summary>
        public float RaioDaCascaDoCorte(PlantaDaFloresta pl, float altura, float angulo, float alturaDoCorte)
        {
            float r = RaioDaCasca(pl, altura, angulo);
            if (r <= 0.01f) return r;
            var desvio = CentroDaCasca(pl, altura) - CentroDaCasca(pl, alturaDoCorte);
            return r + desvio.x * Mathf.Sin(angulo) + desvio.z * Mathf.Cos(angulo);
        }
    }

    static class MatrizDaCasca
    {
        public static Vector3 ToVector3(this Vector4 v) => new Vector3(v.x, v.y, v.z);
    }
}
