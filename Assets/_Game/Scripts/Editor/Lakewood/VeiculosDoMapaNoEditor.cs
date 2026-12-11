using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// Os lugares novos dos veículos do mapa (10/12/2026, a etapa 3 do Docs/32-Os-Dois-Modos-e-o-Mapa.md), gravados no mapa
    /// (<see cref="MapaDeLakewood.lotes"/>): a oficina mecânica da Woodcreek no lote vazio da East Shore Highway entre o posto
    /// e a loja de armas (de frente para o motel), e o sítio da West Shore Highway (um lote só dele, fora das cidades, no
    /// trecho mais plano da rodovia longe da Fairview e dos lugares). Rodar de novo dá o mesmo resultado. A Etapa 6 (a
    /// Woodcreek) refeita põe a oficina de volta (<see cref="WoodcreekDeLakewood.Fazer"/>).
    /// </summary>
    public static class VeiculosDoMapaNoEditor
    {
        /// <summary>O "cidade" do lote do sítio (fora das cidades do mapa: sem ruas, sem a mata das cidades em volta).</summary>
        public const string Sitio = "West Shore";
        static readonly Vector2 Oficina = new Vector2(10000f, 6510f);

        [MenuItem("Zombie City Cleaner/Lakewood/Docs 32: a oficina e o sítio (os veículos do mapa)", false, 40)]
        public static void Fazer()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de mexer no mapa.");
                return;
            }
            var mapa = MontagemDeLakewood.Carregar(false);
            if (mapa == null || mapa.lotes == null || mapa.lotes.Count == 0)
            {
                Debug.LogWarning("Falta o mapa com os lotes (a Etapa 6).");
                return;
            }
            Undo.RecordObject(mapa, "A oficina e o sítio");
            string a = PorAOficina(mapa), b = PorOSitio(mapa);
            EditorUtility.SetDirty(mapa);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Lakewood] Os lugares dos veículos do mapa:\n  {a}\n  {b}");
        }

        /// <summary>O lote vazio da East Shore Highway entre o posto e a loja de armas vira a oficina mecânica.</summary>
        public static string PorAOficina(MapaDeLakewood mapa)
        {
            LoteDoMapa melhor = null;
            float d = 15f;
            foreach (var l in mapa.lotes)
            {
                if (l.cidade != WoodcreekDeLakewood.Cidade || l.rua != "East Shore Highway") continue;
                if (l.tipo != UsoDoLote.Vazio && !(l.tipo == UsoDoLote.Especial && l.nome == "oficina")) continue;
                float dl = Vector2.Distance(l.meio, Oficina);
                if (dl < d) { d = dl; melhor = l; }
            }
            if (melhor == null) return "a oficina: NÃO ACHEI o lote vazio da East Shore Highway perto de (10000; 6510).";
            melhor.tipo = UsoDoLote.Especial;
            melhor.nome = "oficina";
            return $"a oficina: o lote em ({melhor.meio.x:F0}; {melhor.meio.y:F0}), {melhor.largura:F0} × {melhor.fundo:F0} m, de frente para a East Shore Highway.";
        }

        /// <summary>
        /// O sítio: na West Shore Highway, de 12 em 12 pontos, dos dois lados, o lote de 30 × 30 m com a frente a 6 m da beira
        /// do asfalto, fora da água e dos rios, a mais de 400 m das cidades, de 250 m dos lugares e de 60 m dos outros lotes,
        /// sem outra estrada; o de menor desnível (a mata pesa um pouco: o sítio fica no campo).
        /// </summary>
        public static string PorOSitio(MapaDeLakewood mapa)
        {
            mapa.lotes.RemoveAll(l => l.cidade == Sitio);
            var chao = new ChaoDeLakewood(mapa, new RelevoDeLakewood(mapa));
            const float largura = 30f, fundo = 30f, recuo = 6f;
            var contornos = new List<List<Vector2>>();
            foreach (var c in mapa.cidades) if (c.contorno != null && c.contorno.Count >= 3) contornos.Add(MapaDeLakewood.Contorno(c.contorno));
            LoteDoMapa melhor = null;
            float menor = float.MaxValue, desnivelDoMelhor = 0f;
            int vistos = 0;
            foreach (var e in chao.Estradas)
            {
                if (e.Via == null || e.Via.nome != "West Shore Highway") continue;
                for (int i = 6; i < e.Pontos.Length - 6; i += 12)
                {
                    if (e.Ponte != null && e.Ponte[i]) continue;
                    var t = (e.Pontos[i + 1] - e.Pontos[i - 1]).normalized;
                    var n = new Vector2(-t.y, t.x);
                    foreach (int lado in new[] { 1, -1 })
                    {
                        vistos++;
                        var paraOLote = n * lado;
                        var l = new LoteDoMapa
                        {
                            cidade = Sitio, tipo = UsoDoLote.Especial, nome = "sitio", rua = e.Via.nome,
                            meio = e.Pontos[i] + paraOLote * (e.MeiaLargura + recuo + fundo * 0.5f),
                            giro = LoteDoMapa.GiroPara(-paraOLote), largura = largura, fundo = fundo,
                        };
                        if (!Serve(mapa, chao, l, contornos)) continue;
                        float desnivel = LotesDeLakewood.Desnivel(chao, l, out bool agua);
                        if (agua) continue;
                        float nota = desnivel + (mapa.CoberturaEm(l.meio.x, l.meio.y) == Cobertura.Mata ? 1.5f : 0f);
                        if (nota >= menor) continue;
                        menor = nota;
                        desnivelDoMelhor = desnivel;
                        melhor = l;
                    }
                }
            }
            if (melhor == null) return $"o sítio: NÃO COUBE em nenhum dos {vistos} lugares da West Shore Highway.";
            melhor.semente = (int)(Sorteio.Hash(mapa.semente, Mathf.RoundToInt(melhor.meio.x), Mathf.RoundToInt(melhor.meio.y), 61) & 0x7fffffff);
            mapa.lotes.Add(melhor);
            return $"o sítio: o lote em ({melhor.meio.x:F0}; {melhor.meio.y:F0}), o giro {melhor.giro:F0}°, desnível de {desnivelDoMelhor:F1} m, a cobertura {mapa.CoberturaEm(melhor.meio.x, melhor.meio.y)} ({vistos} lugares vistos).";
        }

        static bool Serve(MapaDeLakewood mapa, ChaoDeLakewood chao, LoteDoMapa l, List<List<Vector2>> contornos)
        {
            foreach (var c in contornos)
                if (Linhas.Dentro(l.meio, c) || Linhas.Distancia(l.meio, c, true) < 400f) return false;
            foreach (var g in mapa.lugares)
                if (Vector2.Distance(l.meio, g.ponto) < g.raio + 250f) return false;
            foreach (var o in mapa.lotes)
                if (Vector2.Distance(o.meio, l.meio) < 120f && LoteDoMapa.Encostam(o, l, 60f)) return false;
            if (mapa.casaDaPartida != null && mapa.casaDaPartida.tem && Vector2.Distance(mapa.casaDaPartida.MeioDaCasa, l.meio) < 200f) return false;
            // sem outra estrada (nem a própria) dentro do lote
            foreach (var p in l.Cantos())
                if (chao.EstradaPerto(p.x, p.y, 2f, out _, out _, out _, out _)) return false;
            if (chao.EstradaPerto(l.meio.x, l.meio.y, 2f, out _, out _, out _, out _)) return false;
            return true;
        }
    }
}
