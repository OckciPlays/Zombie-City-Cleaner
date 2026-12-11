using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.DiaZero;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O caiaque destruído (02/12/2026, a etapa 1 do Docs/27-O-D0-Cheio-e-o-Drey-Rey.md; o Pedro: "Após os 5 anos, o caiaque
    /// poderia aparecer na loja como destruído não dando para pegar ou fazer qualquer coisa com ele"): na época de depois, a
    /// loja que no Dia 0 era a de pesca (<see cref="WoodcreekDoDiaZero.SortearOsTipos"/>) tem o caiaque da vitrine no chão do
    /// salão, de borco e torto, com o casco rachado e as lascas em volta. Só o desenho e uma caixa de colisão: nada a pegar.
    /// </summary>
    public partial class LakewoodNaCena
    {
        Dictionary<int, LojaDoDia> _tiposDoDiaZero;

        void CaiaqueDestruido(GameObject go, ChaoDeLakewood.LoteNoChao lote, PlanoDaObra plano)
        {
            if (lote == null || plano == null || plano.Uso != UsoDoLote.Loja || plano.Loja == null || ChaoNoMapa == null) return;
            if (_tiposDoDiaZero == null)
            {
                _tiposDoDiaZero = new Dictionary<int, LojaDoDia>();
                WoodcreekDoDiaZero.SortearOsTipos(ChaoNoMapa, _tiposDoDiaZero);
            }
            if (!_tiposDoDiaZero.TryGetValue(lote.Indice, out var tipo) || tipo != LojaDoDia.Pesca) return;
            var caiaque = Resources.Load<GameObject>("Caiaque");
            if (caiaque == null) return;
            var p = plano.Loja;
            var s = p.Salao;
            var b = WoodcreekDoDiaZero.LimitesDoDesenho(caiaque);
            bool aoLongoDoX = b.size.x >= b.size.z;
            var pai = new GameObject("Caiaque destruído").transform;
            pai.SetParent(go.transform, false);
            float x = s.Cx + 0.4f, z = (s.z0 + s.z1) / 2f;
            pai.localPosition = new Vector3(p.espelhar ? -x : x, PlantaDeLoja.Piso, z);
            pai.localRotation = Quaternion.Euler(0f, p.espelhar ? -17f : 17f, 0f);
            // de borco (girado em volta do comprimento) e um pouco de lado; apoiado no chão pelo ponto mais baixo
            var casco = new GameObject("Casco").transform;
            casco.SetParent(pai, false);
            var giro = aoLongoDoX ? Quaternion.Euler(162f, 0f, 4f) : Quaternion.Euler(4f, 0f, 162f);
            casco.localRotation = giro;
            float baixo = float.MaxValue;
            for (int c = 0; c < 8; c++)
            {
                var q = giro * new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                baixo = Mathf.Min(baixo, q.y);
            }
            var meio = giro * b.center;
            casco.localPosition = new Vector3(-meio.x, -baixo - 0.03f, -meio.z);
            WoodcreekDoDiaZero.CopiarODesenho(caiaque, casco);
            // a rachadura (a faixa escura atravessada no casco) e as lascas espalhadas
            float comprimento = Mathf.Max(b.size.x, b.size.z), largura = Mathf.Min(b.size.x, b.size.z);
            var o = new Obra(lote.Lote.semente + 5, Medidas.DoJogo);
            var ao = aoLongoDoX ? Vector3.right : Vector3.forward;
            var lado = aoLongoDoX ? Vector3.forward : Vector3.right;
            o.Caixa(ao * (comprimento * 0.12f) + Vector3.up * (b.size.y * 0.85f), lado * (largura * 0.9f) + ao * 0.08f + Vector3.up * 0.06f, "PlasticoPreto", 12f);
            var rnd = new System.Random(lote.Lote.semente);
            for (int k = 0; k < 7; k++)
            {
                var onde = ao * ((float)rnd.NextDouble() - 0.5f) * comprimento * 1.1f + lado * (((float)rnd.NextDouble() - 0.5f) * 2.4f);
                o.Caixa(onde + Vector3.up * 0.01f, new Vector3(0.05f + (float)rnd.NextDouble() * 0.12f, 0.015f, 0.12f + (float)rnd.NextDouble() * 0.3f),
                        k % 2 == 0 ? "PlasticoAzul" : "MadeiraVelha", (float)rnd.NextDouble() * 180f);
            }
            var d = new GameObject("Rachadura e lascas");
            d.transform.SetParent(pai, false);
            d.AddComponent<MeshFilter>().sharedMesh = o.vis.ParaMesh("Caiaque destruído");
            d.AddComponent<MeshRenderer>().sharedMaterial = NaEpoca(materialDaCidade);
            d.AddComponent<ApagarAsMalhas>();
            MalhaDeObra.Devolver(o.vis);
            MalhaDeObra.Devolver(o.col);
            // a colisão: uma caixa do tamanho do casco
            var col = pai.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, b.size.y * 0.45f, 0f);
            col.size = (aoLongoDoX ? new Vector3(comprimento, 0f, largura) : new Vector3(largura, 0f, comprimento)) + Vector3.up * (b.size.y * 0.9f);
        }
    }
}
