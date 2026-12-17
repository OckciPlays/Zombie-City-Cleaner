using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// A montagem da cidadela (11/12/2026, a Parte C, lote 2: o D7a; o projeto, 9.4): as 5 peças de cada base aliada (a North
    /// Shore e a serraria), pelo PecasDoLote2 do D0. As peças são as da <see cref="PlantaDaCidadela"/> do acampamento dela: a
    /// "Cerca" (o chão de terra, o portão, a passarela e os 2 andaimes) e os 4 quartos (os trechos da cerca de chapa, os
    /// barracos, as lojinhas, os barris, as lonas e os varais de cada um; a praça no Quarto 1; as pilhas de toras na serraria).
    ///
    /// O desenho só existe com a partida pronta (as placas das lojinhas são as categorias das bancas, que saem da semente da
    /// partida), então o centro, o giro e o desenho das peças são postos no Vale (na thread principal, a cada 0,25 s): o Vale
    /// é falso enquanto o estilo do acampamento não for Cidadela (ou sem a partida), e por uma volta quando o desenho troca
    /// (a partida nova), para a peça velha sair. O Fazer (na Task) lê o desenho guardado. O Depois acende os fogos (a fogueira
    /// grande, a dos serradores e os barris; a luz só de noite, no máximo 4 por lugar), pelo AcampamentosDoMundo.
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        /// <summary>O desenho guardado de uma cidadela (o mesmo para as 5 peças dela).</summary>
        sealed class CidadelaNaCena
        {
            public LugarDaParteC Lugar;
            public volatile PlantaDaCidadela Desenho;
            public readonly PecaDoLugar[] Pecas = new PecaDoLugar[PlantaDaCidadela.Pecas];
            public int Quadro = -1;
            public bool Vale;
        }

        partial void PecasDaCidadela(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null || l.Acampamento < 0) return;
            var cena = new CidadelaNaCena { Lugar = l };
            bool serraria = l.Nome == LugaresDaParteC.NomeDaSerraria;
            for (int k = 0; k < PlantaDaCidadela.Pecas; k++)
            {
                int peca = k;
                var p = new PecaDoLugar
                {
                    Nome = $"cidadela: {PlantaDaCidadela.NomesDasPecas[k]}",
                    Centro = Vector3.zero, Giro = 0f,   // (o de verdade no Vale, com a partida pronta)
                    RaioDeMontar = serraria ? 220f : 150f, RaioDeSair = serraria ? 260f : 190f,
                    SoDepois = true, Semente = PlantaDaCidadela.SementeDoNome(l.Nome),
                    Vale = () => ValeACidadela(cena),
                    Fazer = (vis, col, s) =>
                    {
                        var d = cena.Desenho;
                        if (d != null) d.FazerAPeca(peca, vis, col, s);
                    },
                    Depois = go => AcenderACidadela(cena, peca, go),
                };
                cena.Pecas[k] = p;
                m.Por(p);
            }
        }

        // o Vale das 5 peças (uma conta por quadro): o estilo Cidadela, com o desenho do acampamento; o centro e o giro das peças
        static bool ValeACidadela(CidadelaNaCena cena)
        {
            if (cena.Quadro == Time.frameCount) return cena.Vale;
            cena.Quadro = Time.frameCount;
            cena.Vale = false;
            int a = cena.Lugar.Acampamento;
            var acampamentos = AcampamentosDoMundo.Instancia;
            if (acampamentos == null || AcampamentosDoMundo.EstiloDe(a) != EstiloDoAcampamento.Cidadela) return false;
            var planta = acampamentos.Planta(a);
            var desenho = planta != null ? planta.Cidadela : null;
            if (desenho == null) return false;
            if (!ReferenceEquals(cena.Desenho, desenho))
            {
                // (o desenho novo: a partida nova, o estilo forçado) as peças vão para o meio do acampamento; nesta volta, a velha sai
                bool tinha = cena.Desenho != null;
                cena.Desenho = desenho;
                var centro = planta.Mundo(Vector3.zero);
                float giro = planta.GiroNoMundo(0f);
                foreach (var p in cena.Pecas)
                {
                    p.Centro = centro;
                    p.Giro = giro;
                }
                if (tinha) return false;
            }
            cena.Vale = true;
            return true;
        }

        // o Depois de cada peça: os fogos dela (no quadro da peça, que é o do acampamento)
        static void AcenderACidadela(CidadelaNaCena cena, int peca, GameObject go)
        {
            var d = cena.Desenho;
            if (d == null || go == null) return;
            int luzes = 0;
            foreach (var (pos, escala, luz, fogueira) in d.FogosDaPeca(peca))
            {
                AcampamentosDoMundo.PorOFogoDaCidadela(go.transform, pos, escala, luz ? PlantaDaCidadela.AlcanceDaLuz : 0f, fogueira);
                if (luz) luzes++;
            }
            if (peca == 1 || luzes > 0)
                Debug.Log($"[Cidadela] {cena.Lugar.Nome}: os fogos do {PlantaDaCidadela.NomesDasPecas[peca]} acesos ({luzes} com luz, só de noite).");
        }
    }
}
