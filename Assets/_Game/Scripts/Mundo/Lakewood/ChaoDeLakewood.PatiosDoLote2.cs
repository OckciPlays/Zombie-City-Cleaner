using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D9a, o projeto 13.1) Os pátios do lote 2, com a geometria do C4: a cava da pedreira de
    /// Crowley (o Corte de 110 × 150 m em 3 degraus de 4 m e a rampa de 6 m, no lugar da cava de prova do C4) e o fosso da
    /// arena (o Corte redondo de 15 m, 7 m abaixo do degrau mais fundo), no <see cref="MontarOsPatios"/>, antes dos lotes; o
    /// Degrau da cidade (só o nome), a faixa sem árvores em volta do casco (40 m) e o pátio da serraria, no
    /// <see cref="PatiosDosLugares"/>, depois do registro (a serraria do D0 tem a caixa feita dos 2 lotes em código).
    /// No quadro da pedreira (o giro 270): +u = norte, +v = oeste; o k = 0 (o pátio do clã, a −4 m) é a faixa do leste.
    /// </summary>
    public sealed partial class ChaoDeLakewood
    {
        /// <summary>O meio da cava (e do quadro da pedreira) no mapa e o giro: o mesmo do registro do D0 (o lugar "Pedreira").</summary>
        public static readonly Vector2 CentroDaCava = new Vector2(11373f, 8167f);
        public const float GiroDaCava = 270f;
        /// <summary>A cava: o meio (u, v), o talude, os degraus, a profundidade e a rampa (o projeto 13.1).</summary>
        public static readonly Vector2 MeioDaCava = new Vector2(55f, 75f);
        public const float TaludeDaCava = 6f, RampaDaCava = 6f;
        public const int DegrausDaCava = 3;
        /// <summary>O fosso da arena (o nome do pátio, o meio no quadro da pedreira, o raio, a profundidade a partir do degrau mais fundo).</summary>
        public const string NomeDoFosso = "Fosso da arena";
        public static readonly Vector2 FossoNoPar = new Vector2(30f, 45f);
        public const float RaioDoFosso = 15f, ProfundidadeDoFosso = 7f, TaludeDoFosso = 1f;
        /// <summary>O Degrau da cidade (o k = 1, vazio: só o nome) e a faixa sem árvores em volta do casco.</summary>
        public const string NomeDoDegrauDaCidade = "Degrau da cidade", NomeDaFaixaDaPedreira = "Faixa da pedreira";
        public static readonly Vector2 DegrauDaCidadeNoPar = new Vector2(0f, -3f), MeioDoDegrauDaCidade = new Vector2(55f, 24f);
        public static readonly Vector2 MeioDaFaixaDaPedreira = new Vector2(109f, 129f);
        /// <summary>O pátio da serraria: a caixa do lugar mais esta folga (u, v). A folga de v é 12 (o projeto dizia 20): com 20, a
        /// beira norte entrava 2 m no lago (o rascunho mediu no MapaDeLakewood.asset: 4 de 441 pontos na água).</summary>
        public const string NomeDoPatioDaSerraria = "Pátio da serraria";
        public static readonly Vector2 FolgaDoPatioDaSerraria = new Vector2(20f, 12f);

        // a cava (e o fosso dentro dela): no lugar da cava de prova do C4, se o mapa tiver a pedreira
        void CavaDaPedreira()
        {
            bool temPedreira = false;
            if (Mapa.lugares != null)
                foreach (var lugar in Mapa.lugares)
                    if (lugar != null && lugar.tipo == TipoDeLugarDoMapa.Pedreira)
                    {
                        temPedreira = true;
                        break;
                    }
            if (!temPedreira) return;
            var cava = Nivelado(new PatioDoLugar
            {
                Nome = NomeDaCava, Tipo = TipoDoPatioDoLugar.Corte, Centro = CentroDaCava, Giro = GiroDaCava,
                Meio = MeioDaCava, Altura = float.NaN, Talude = TaludeDaCava, Degraus = DegrausDaCava, Profundidade = ProfundidadeMaxima,
                LarguraDaRampa = RampaDaCava, Grama = 0f, Cascalho = 1f, SemArvores = true,
            });
            _patios.Add(cava);
            // o fosso: a beira na altura do degrau mais fundo (a cava − 12), o fundo 7 m abaixo (a cava − 19)
            var fosso = new PatioDoLugar
            {
                Nome = NomeDoFosso, Tipo = TipoDoPatioDoLugar.Corte, Centro = cava.DoPatio(FossoNoPar), Giro = 0f,
                Meio = new Vector2(RaioDoFosso, 0f), Altura = cava.Altura - ProfundidadeMaxima, Talude = TaludeDoFosso,
                Profundidade = ProfundidadeDoFosso, Grama = 0f, Cascalho = 1f, SemArvores = true,
            };
            _patios.Add(fosso);
            if (Application.isPlaying)
                Debug.Log($"[Pátios] A cava da pedreira em ({CentroDaCava.x:0}; {CentroDaCava.y:0}): a borda a {cava.Altura:0.0} m, os degraus a "
                          + $"{cava.Altura - 4f:0.0}, {cava.Altura - 8f:0.0} e {cava.Altura - 12f:0.0} m; o fosso em ({fosso.Centro.x:0}; {fosso.Centro.y:0}), o fundo a {fosso.Altura - ProfundidadeDoFosso:0.0} m.");
        }

        // os pátios do lote 2 que leem o registro (no PatiosDosLugares, antes de fechar o índice): o Degrau da cidade, a faixa
        // da pedreira e o pátio da serraria. Não mexem na altura.
        void PatiosDoLote2()
        {
            LugarDaParteC pedreira = null, serraria = null;
            foreach (var l in _lugares)
            {
                if (l == null) continue;
                if (l.Nome == LugaresDaParteC.NomeDaPedreira) pedreira = l;
                else if (l.Nome == LugaresDaParteC.NomeDaSerraria) serraria = l;
            }
            bool temCava = false;
            foreach (var p in _patios)
                if (p.Nome == NomeDaCava)
                {
                    temCava = true;
                    break;
                }
            if (pedreira != null && temCava)
            {
                if (Vector2.Distance(pedreira.Centro, CentroDaCava) > 1f || Mathf.Abs(Mathf.DeltaAngle(pedreira.GiroDoPar, GiroDaCava)) > 0.5f
                    || Vector2.Distance(pedreira.OrigemDoPar, CentroDaCava) > 1f)
                    Debug.LogWarning($"[Pátios] A pedreira do registro ({pedreira.Centro.x:0}; {pedreira.Centro.y:0}), giro {pedreira.GiroDoPar:0}, não bate com a cava "
                                     + $"({CentroDaCava.x:0}; {CentroDaCava.y:0}), giro {GiroDaCava:0}: o casco e a cava ficam desencontrados.");
                _patios.Add(new PatioDoLugar
                {
                    Nome = NomeDoDegrauDaCidade, Tipo = TipoDoPatioDoLugar.SemArvores, Centro = DoQuadroDaCava(DegrauDaCidadeNoPar), Giro = GiroDaCava,
                    Meio = MeioDoDegrauDaCidade, Altura = float.NaN, Grama = 0f, Cascalho = 1f, SemArvores = true,
                });
                _patios.Add(new PatioDoLugar
                {
                    Nome = NomeDaFaixaDaPedreira, Tipo = TipoDoPatioDoLugar.SemArvores, Centro = CentroDaCava, Giro = GiroDaCava,
                    Meio = MeioDaFaixaDaPedreira, Altura = float.NaN, Grama = 0.3f, Cascalho = 0.4f, SemArvores = true,
                });
            }
            if (serraria != null && serraria.Ativo && serraria.MeiaCaixa.x > 0f && serraria.MeiaCaixa.y > 0f)
                _patios.Add(new PatioDoLugar
                {
                    Nome = NomeDoPatioDaSerraria, Tipo = TipoDoPatioDoLugar.SemArvores, Centro = serraria.Centro, Giro = serraria.GiroDoPar,
                    Meio = serraria.MeiaCaixa + FolgaDoPatioDaSerraria, Altura = float.NaN, Grama = 0.3f, Cascalho = 0.5f, SemArvores = true,
                });
            if (Application.isPlaying)
                Debug.Log($"[Pátios] O lote 2: {(pedreira != null && temCava ? "o Degrau da cidade e a faixa da pedreira" : "sem a pedreira")}; "
                          + (serraria != null && serraria.Ativo ? $"o pátio da serraria em ({serraria.Centro.x:0}; {serraria.Centro.y:0}), {2f * (serraria.MeiaCaixa.x + FolgaDoPatioDaSerraria.x):0} × {2f * (serraria.MeiaCaixa.y + FolgaDoPatioDaSerraria.y):0} m." : "sem a serraria."));
        }

        /// <summary>Um ponto (u, v) do quadro da pedreira (o da cava) no mapa.</summary>
        public static Vector2 DoQuadroDaCava(Vector2 uv)
        {
            float g = GiroDaCava * Mathf.Deg2Rad;
            return CentroDaCava + new Vector2(Mathf.Cos(g), -Mathf.Sin(g)) * uv.x + new Vector2(Mathf.Sin(g), Mathf.Cos(g)) * uv.y;
        }
    }
}
