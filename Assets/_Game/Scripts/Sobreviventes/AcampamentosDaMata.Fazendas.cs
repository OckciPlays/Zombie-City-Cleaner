using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o C5; o projeto, 13.4) Os acampamentos da mata de um save de antes das 8
    /// fazendas: o que ficou dentro de um lugar da Parte C (a caixa dele, que já tem o milharal e o terreiro, mais 80 m) é
    /// sorteado de novo pelo mesmo sorteio do começo (os degraus do <see cref="Serve"/>; o Seguro já olha o registro), com o
    /// estado inicial. Os outros acampamentos contam como os pontos já sorteados (a distância entre eles vale). Roda no
    /// RestaurarAMata (SobreviventesDoMundo.Mata.cs), no anfitrião, antes do GuardarDoSave.
    /// </summary>
    public partial class AcampamentosDaMata
    {
        /// <summary>A folga em volta da caixa do lugar (m), a do Docs/33.</summary>
        public const float FolgaDosLugares = 80f;

        /// <summary>
        /// Troca, na lista (do save), os acampamentos que estão dentro de um lugar ativo por um sorteado de novo. Devolve
        /// quantos trocou. Sem o Lakewood, nada.
        /// </summary>
        internal static int ForaDosLugares(List<AcampamentoDaMata> lista)
        {
            var mapa = LugaresDeNascer.Mapa;
            var chao = LugaresDeNascer.Chao;
            if (lista == null || lista.Count == 0 || mapa == null || chao == null) return 0;
            List<Vector2> carros = null;
            int trocados = 0;
            for (int a = 0; a < lista.Count; a++)
            {
                var c = OrigemDeLakewood.NoMapa(lista[a].centro);
                var p = new Vector2(c.x, c.z);
                var lugar = chao.LugarEm(p.x, p.y, FolgaDosLugares);
                if (lugar == null) continue;

                // o sorteio de antes, com os outros acampamentos já no lugar (e os carros quebrados, como no NovoSorteio)
                if (carros == null)
                {
                    carros = new List<Vector2>();
                    var objetos = BeiraDoMapa.Atual?.Objetos;
                    if (objetos != null)
                        foreach (var carro in objetos.Candidatos)
                            if (carro != null) carros.Add(OrigemDeLakewood.NoMapa(carro.Posicao));
                }
                var s = new Sorteio { acaso = new System.Random(unchecked(lista[a].semente * 7919 + a * 104729 + 1013)) };
                s.carros.AddRange(carros);
                for (int b = 0; b < lista.Count; b++)
                {
                    if (b == a) continue;
                    var q = OrigemDeLakewood.NoMapa(lista[b].centro);
                    s.pontos.Add(new Vector2(q.x, q.z));
                }
                // a região: a mata em que ele estava (a caixa); fora das duas, a mais perto
                var norte = LugaresDeNascer.Todas[5].caixa;
                var sul = LugaresDeNascer.Todas[6].caixa;
                int regiao = norte.Contains(p) ? 0 : sul.Contains(p) ? 1
                    : Mathf.Abs(p.y - norte.center.y) <= Mathf.Abs(p.y - sul.center.y) ? 0 : 1;
                var caixa = regiao == 0 ? norte : sul;

                bool achou = false;
                var novo = Vector2.zero;
                for (int degrau = 0; degrau < ClareiraDoDegrau.Length && !achou; degrau++)
                {
                    s.degrau = degrau;
                    for (int t = 0; t < 600 && !achou; t++)
                    {
                        var q = new Vector2(Mathf.Lerp(caixa.xMin, caixa.xMax, (float)s.acaso.NextDouble()),
                                            Mathf.Lerp(caixa.yMin, caixa.yMax, (float)s.acaso.NextDouble()));
                        if (chao.LugarEm(q.x, q.y, FolgaDosLugares) != null) continue;
                        if (!Serve(s, mapa, chao, q)) continue;
                        novo = q;
                        achou = true;
                    }
                }
                string dentroDe = "d" + lugar.NaFrase;   // ("da Fazenda Harlan", "do sítio da West Shore")
                if (!achou)
                {
                    Debug.LogWarning($"[Mata] O acampamento {a} estava dentro {dentroDe}, e nenhum outro ponto da {LugaresDeNascer.Todas[5 + regiao].nome} serviu: ele fica onde está.");
                    continue;
                }
                lista[a] = NovoAcampamento(s.acaso, chao, novo);
                trocados++;
                Debug.Log($"[Mata] O acampamento {a} estava dentro {dentroDe}: sorteado de novo em ({novo.x:0}; {novo.y:0}), setor {mapa.NomeDoSetorEm(novo.x, novo.y)}.");
            }
            return trocados;
        }

        /// <summary>Para o F1 (a ação 65): quantos acampamentos da mata estão dentro de um lugar ativo (a caixa mais 80 m); tem de ser 0.</summary>
        public int DentroDosLugares(out string quais)
        {
            quais = "";
            var chao = LugaresDeNascer.Chao;
            if (chao == null) return 0;
            int n = 0;
            for (int a = 0; a < Quantos; a++)
            {
                var c = OrigemDeLakewood.NoMapa(Dados(a).centro);
                var lugar = chao.LugarEm(c.x, c.z, FolgaDosLugares);
                if (lugar == null) continue;
                n++;
                quais += (quais.Length > 0 ? ", " : "") + $"{a} ({lugar.Nome})";
            }
            return n;
        }
    }
}
