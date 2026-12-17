using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3, onda 2: o F11c, o projeto 13) A feira da praça da cidade do clã: as 6 bancas do
    /// <see cref="KitDaArena.Banca"/> em U (os pontos no <see cref="FeiraDaCidadeDoCla"/>), em 2 peças do lugar Pedreira, uma
    /// para cada lado da conquista:
    ///  - "Feira fechada": antes da conquista (a Parte C ligada e a pedreira fora de Conquistado), as lonas descidas: "as lojinhas
    ///    desenhadas para servir aos dois lados" (o Docs/33); o clã não as usa hoje;
    ///  - "Feira": com a pedreira Conquistado, as lonas enroladas e as coisas no balcão; de dia (8h–18h), 2 moradores que
    ///    sobraram vendem nas bancas 0 e 1 (PedreiraDoMundo.Feira.cs; o comércio, AcampamentosDoMundo.Feira.cs).
    /// O Vale lê o SobreviventesDoMundo.EstadoDe (a lista na rede): as duas máquinas veem igual. Cada banca tem a sua semente
    /// (a mesma nas 2 peças: a lona fechada e a aberta têm a mesma cor).
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        /// <summary>Os nomes das 2 peças (os logs e a ação 220).</summary>
        public const string PecaDaFeira = "Feira", PecaDaFeiraFechada = "Feira fechada";
        // o k das sementes das 2 peças (a cidade do F11a usa de 100 a 117)
        const int KDaFeira = 140;

        partial void PecasDaFeira(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null || l.Tipo != TipoDoLugarC.Pedreira) return;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return;
            int indice = l.Indice;
            var meio = FeiraDaCidadeDoCla.MeioDaFeira;
            // as bancas no quadro do par (x = u, z = v), cada uma na altura do chão dela (o degrau é plano; lido aqui, fora da Task)
            var noPar = new Vector3[FeiraDaCidadeDoCla.Bancas];
            var giros = new float[FeiraDaCidadeDoCla.Bancas];
            var sementes = new int[FeiraDaCidadeDoCla.Bancas];
            for (int b = 0; b < noPar.Length; b++)
            {
                var uv = FeiraDaCidadeDoCla.MeioNoQuadro(b);
                var q = l.DoPar(uv);
                noPar[b] = new Vector3(uv.x, chao.Altura(q.x, q.y), uv.y);
                giros[b] = FeiraDaCidadeDoCla.GiroNoPar(b);
                sementes[b] = unchecked(l.Semente * 131 + b * 7919 + 29);
            }
            for (int lado = 0; lado < 2; lado++)
            {
                bool aberta = lado == 0;
                var p = NovaPecaDaPedreira(l, chao, aberta ? PecaDaFeira : PecaDaFeiraFechada, meio, KDaFeira + lado, out float baseY);
                p.RaioDeMontar = RaioDeMontarDaCidade;
                p.RaioDeSair = RaioDeSairDaCidade;
                p.Vale = aberta
                    ? () => RegrasDaParteC.Ligada && SobreviventesDoMundo.EstadoDe(indice) == EstadoDoLugar.Conquistado
                    : () => RegrasDaParteC.Ligada && SobreviventesDoMundo.EstadoDe(indice) != EstadoDoLugar.Conquistado;
                var M0 = Matrix4x4.Translate(new Vector3(-meio.x, -baseY, -meio.y));
                p.Fazer = (vis, col, s) =>
                {
                    for (int b = 0; b < noPar.Length; b++)
                        KitDaArena.Banca(vis, col, M0 * EmDaPedreira(noPar[b], giros[b]), aberta, new System.Random(sementes[b]));
                };
                string nome = p.Nome;
                var antes = p.Depois;
                p.Depois = go =>
                {
                    antes?.Invoke(go);
                    int caixas = 0;
                    foreach (Transform c in go.transform)
                        if (c.GetComponent<BoxCollider>() != null) caixas++;
                    Debug.Log($"[Feira] {nome}: {FeiraDaCidadeDoCla.Bancas} bancas montadas ({p.Triangulos} triângulos, {caixas} caixas de colisão).");
                };
                m.Por(p);
            }
            Debug.Log($"[Feira] 2 peças na lista da {l.Nome} (a feira aberta só com a pedreira Conquistado, a fechada antes; só com a Parte C ligada).");
        }
    }
}
