using System.Text;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3, onda 2: o F11c, o projeto 13) A feira da cidade do clã: as 6 bancas do
    /// <see cref="KitDaArena.Banca"/> em U na praça do Degrau da cidade (a ponta norte, u de +26 a +55), do lado oeste da rua
    /// (v de 0 a +21), com a boca da U para a rua (-v). A base da U (as bancas 0 e 1, de frente para a rua) tem os 2 feirantes,
    /// de pé ao lado do balcão, do lado de dentro da U; os braços (2 a 5) ficam sem ninguém. Tudo no quadro da cava (u para o
    /// norte, v para o oeste; o quadro do par da pedreira: x = u, z = v), como o <see cref="LotesDaCidadeDoCla"/>. Puro e seguro
    /// em thread (o Fazer da peça roda numa Task).
    /// O feirante fica AO LADO do balcão, e não atrás: atrás dele, a prateleira do fundo da banca deixa só 0,7 m, e o NavMesh
    /// (o raio do agente é 0,35) some ali; o LigarOAgente o tiraria da banca.
    /// </summary>
    public static class FeiraDaCidadeDoCla
    {
        /// <summary>Quantas bancas, e quantas têm feirante (as primeiras: 0 e 1).</summary>
        public const int Bancas = 6, BancasComFeirante = 2;

        /// <summary>As horas da feira (o feirante na banca; fora delas, ele está em casa).</summary>
        public const float AbreAs = 8f, FechaAs = 18f;

        /// <summary>O meio da U no quadro da cava (o meio da peça e o ponto da ação 221).</summary>
        public static readonly Vector2 MeioDaFeira = new Vector2(37f, 10f);

        /// <summary>
        /// As bancas: o meio no quadro da cava (u, v), o giro no par (o -z do kit, a frente do balcão: 0 = -v, a rua; -90 = +u;
        /// +90 = -u) e o lado do feirante (+1: o +x do kit; -1: o -x; 0: sem feirante).
        /// </summary>
        static readonly (float u, float v, float giro, int lado)[] _bancas =
        {
            (34.0f, 14.0f, 0f, +1),     // 0: a base da U, o feirante do lado de dentro (+u)
            (40.0f, 14.0f, 0f, -1),     // 1: a base da U, o feirante do lado de dentro (-u)
            (30.5f, 10.5f, -90f, 0),    // 2: o braço sul, de frente para +u
            (30.5f, 6.5f, -90f, 0),     // 3
            (43.5f, 10.5f, 90f, 0),     // 4: o braço norte, de frente para -u
            (43.5f, 6.5f, 90f, 0),      // 5
        };

        /// <summary>O feirante fica a esta distância do meio da banca (para o lado) e um pouco para trás do meio (no kit).</summary>
        public const float FeiranteAoLado = 0.75f, FeiranteParaTras = -0.3f;

        /// <summary>O meio da banca b no quadro da cava.</summary>
        public static Vector2 MeioNoQuadro(int b) => new Vector2(_bancas[b].u, _bancas[b].v);

        /// <summary>O giro da banca b no par (o Euler(0, g) do kit).</summary>
        public static float GiroNoPar(int b) => _bancas[b].giro;

        /// <summary>A banca b tem feirante.</summary>
        public static bool ComFeirante(int b) => b >= 0 && b < Bancas && _bancas[b].lado != 0;

        /// <summary>Um ponto do kit da banca b (x, z no quadro dela: o -z é a frente) no quadro da cava.</summary>
        public static Vector2 DoKit(int b, float x, float z)
        {
            float g = _bancas[b].giro * Mathf.Deg2Rad, c = Mathf.Cos(g), s = Mathf.Sin(g);
            // (o Euler(0, g) da Unity: (x, z) → (x cos g + z sen g; -x sen g + z cos g))
            return MeioNoQuadro(b) + new Vector2(x * c + z * s, -x * s + z * c);
        }

        /// <summary>A direção da frente do balcão da banca b (para onde o freguês fica) no quadro da cava.</summary>
        public static Vector2 Frente(int b) => DoKit(b, 0f, -1f) - MeioNoQuadro(b);

        /// <summary>O lugar do feirante da banca b (ao lado do balcão, do lado de dentro da U), no quadro da cava.</summary>
        public static Vector2 FeiranteNoQuadro(int b)
        {
            float x = _bancas[b].lado * (KitDaArena.LarguraDaBanca * 0.5f + FeiranteAoLado);
            return DoKit(b, x, FeiranteParaTras);
        }

        /// <summary>O lugar do freguês da banca b (o NaFrenteDoBalcao do kit), no quadro da cava.</summary>
        public static Vector2 FreguesNoQuadro(int b) => DoKit(b, KitDaArena.NaFrenteDoBalcao.x, KitDaArena.NaFrenteDoBalcao.z);

        /// <summary>O retângulo da banca b no quadro da cava (os 4 cantos, em ordem).</summary>
        public static Vector2[] Cantos(int b)
        {
            float hx = KitDaArena.LarguraDaBanca * 0.5f, hz = KitDaArena.FundoDaBanca * 0.5f;
            return new[] { DoKit(b, -hx, -hz), DoKit(b, hx, -hz), DoKit(b, hx, hz), DoKit(b, -hx, hz) };
        }

        /// <summary>O ponto no mapa (o mesmo do LotesDaCidadeDoCla.NoMapa).</summary>
        public static Vector2 NoMapa(Vector2 uv) => LotesDaCidadeDoCla.NoMapa(uv);

        // ------------------------------------------------------------------ a conferência (a ação 220 e o teste de fora)

        // a menor distância de um ponto a um retângulo alinhado [u0, u1] × [v0, v1] (0 dentro)
        static float DaCaixa(Vector2 p, float u0, float u1, float v0, float v1)
        {
            float du = Mathf.Max(0f, Mathf.Max(u0 - p.x, p.x - u1)), dv = Mathf.Max(0f, Mathf.Max(v0 - p.y, p.y - v1));
            return Mathf.Sqrt(du * du + dv * dv);
        }

        // a menor distância entre as caixas (alinhadas) de 2 conjuntos de cantos
        static void Limites(Vector2[] c, out float u0, out float u1, out float v0, out float v1)
        {
            u0 = v0 = float.MaxValue;
            u1 = v1 = float.MinValue;
            foreach (var p in c)
            {
                u0 = Mathf.Min(u0, p.x); u1 = Mathf.Max(u1, p.x);
                v0 = Mathf.Min(v0, p.y); v1 = Mathf.Max(v1, p.y);
            }
        }

        static float EntreCaixas(Vector2[] a, Vector2[] b)
        {
            Limites(a, out float au0, out float au1, out float av0, out float av1);
            Limites(b, out float bu0, out float bu1, out float bv0, out float bv1);
            float du = Mathf.Max(0f, Mathf.Max(bu0 - au1, au0 - bu1)), dv = Mathf.Max(0f, Mathf.Max(bv0 - av1, av0 - bv1));
            return Mathf.Sqrt(du * du + dv * dv);
        }

        /// <summary>
        /// Confere a feira contra a cidade (puro): cada banca, o feirante e o freguês dentro da praça do lado oeste da rua, com 1 m
        /// da borda da faixa (v +21: a parede de 4 m para a faixa funda); longe dos lotes das casas (≥ 3 m), da rua (≥ 2 m), das 2
        /// escadas e do pé livre delas (≥ 2 m), da escada de serviço do rombo e do pé dela (≥ 2 m), da placa e dos postes (≥ 1,5 m);
        /// as bancas sem se tocar (≥ 1,2 m entre elas: passa gente); o feirante e o freguês fora de toda banca (≥ 0,6 m: o raio do
        /// agente e uma folga) e a ≤ 4 m um do outro (o comércio confere 4,5 m). Devolve o texto (uma linha por coisa) e se passa.
        /// </summary>
        public static bool Conferir(out string texto)
        {
            var sb = new StringBuilder();
            bool ok = true;
            void Linha(bool passa, string s)
            {
                ok &= passa;
                sb.Append(passa ? "ok    " : "FALHA ").Append(s).Append('\n');
            }
            var cantos = new Vector2[Bancas][];
            for (int b = 0; b < Bancas; b++) cantos[b] = Cantos(b);

            // as coisas da cidade que a feira não pode tocar (as caixas, no quadro da cava)
            var lotes = new (string nome, float u0, float u1, float v0, float v1, float folga)[LotesDaCidadeDoCla.Casas];
            for (int h = 0; h < LotesDaCidadeDoCla.Casas; h++)
            {
                var m = LotesDaCidadeDoCla.MeioNoQuadro(h);
                float r = LotesDaCidadeDoCla.LadoDoLote * 0.5f;
                lotes[h] = (LotesDaCidadeDoCla.NomeDaCasa(h), m.x - r, m.x + r, m.y - r, m.y + r, 3f);
            }
            float meiaEscada = LotesDaCidadeDoCla.LarguraDasEscadas * 0.5f;
            var funda = LotesDaCidadeDoCla.TopoDaEscadaFunda;
            var rasa = LotesDaCidadeDoCla.PeDaEscadaRasa;
            float vm = LotesDaCidadeDoCla.VDaEscadaDeServico, meiaServico = LotesDaCidadeDoCla.LarguraDaEscadaDeServico * 0.5f;
            var outras = new (string nome, float u0, float u1, float v0, float v1, float folga)[]
            {
                ("a rua", LotesDaCidadeDoCla.FaixaDeU, LotesDaCidadeDoCla.FaixaAteU, LotesDaCidadeDoCla.RuaDeV, LotesDaCidadeDoCla.RuaAteV, 2f),
                // a escada funda chega à cidade em v +21 e o povo segue para -v: o topo e 2 m livres
                ("o topo da escada funda", funda.x - meiaEscada, funda.x + meiaEscada, funda.y - 2f, funda.y + 0.1f, 2f),
                // a escada rasa: de v -21,4 a -27, com o pé livre de 2 m (para +v)
                ("a escada rasa", rasa.x - meiaEscada, rasa.x + meiaEscada, LotesDaCidadeDoCla.TopoDaEscadaRasa.y, rasa.y + 2f, 2f),
                // a escada de serviço do rombo: de u +61 até o pé (u ~52) e 2 m livres na frente (até u 50)
                ("a escada do rombo", 50f, LotesDaCidadeDoCla.UDoAlambrado, vm - meiaServico, vm + meiaServico, 2f),
                ("a placa da cidade", LotesDaCidadeDoCla.PlacaDaCidade.x - 1.5f, LotesDaCidadeDoCla.PlacaDaCidade.x + 1.5f,
                    LotesDaCidadeDoCla.PlacaDaCidade.y - 0.5f, LotesDaCidadeDoCla.PlacaDaCidade.y + 0.5f, 1.5f),
            };

            float folgaDaFaixa = 1f;
            for (int b = 0; b < Bancas; b++)
            {
                Limites(cantos[b], out float u0, out float u1, out float v0, out float v1);
                var pontos = new System.Collections.Generic.List<(string, Vector2)> { ("o freguês", FreguesNoQuadro(b)) };
                if (ComFeirante(b)) pontos.Add(("o feirante", FeiranteNoQuadro(b)));
                bool naPraca = u0 >= LotesDaCidadeDoCla.PracaDeU + 1f && u1 <= LotesDaCidadeDoCla.FaixaAteU - folgaDaFaixa
                    && v0 >= LotesDaCidadeDoCla.RuaAteV && v1 <= LotesDaCidadeDoCla.FaixaAteV - folgaDaFaixa;
                foreach (var (_, p) in pontos)
                    naPraca &= p.x >= LotesDaCidadeDoCla.PracaDeU + 0.5f && p.x <= LotesDaCidadeDoCla.FaixaAteU - folgaDaFaixa
                               && p.y >= LotesDaCidadeDoCla.RuaAteV && p.y <= LotesDaCidadeDoCla.FaixaAteV - folgaDaFaixa;
                Linha(naPraca, $"banca {b}: u {u0:0.0}…{u1:0.0}, v {v0:0.0}…{v1:0.0}, o giro {GiroNoPar(b):0}, a frente ({Frente(b).x:0}; {Frente(b).y:0})"
                    + $"{(ComFeirante(b) ? $", o feirante em ({FeiranteNoQuadro(b).x:0.00}; {FeiranteNoQuadro(b).y:0.00})" : ", sem feirante")}"
                    + $", o freguês em ({FreguesNoQuadro(b).x:0.00}; {FreguesNoQuadro(b).y:0.00}): {(naPraca ? "na praça" : "FORA DA PRAÇA")}");
                foreach (var (nome, cu0, cu1, cv0, cv1, folga) in lotes)
                {
                    float d = EntreCaixas(cantos[b], new[] { new Vector2(cu0, cv0), new Vector2(cu1, cv1) });
                    foreach (var (_, p) in pontos) d = Mathf.Min(d, DaCaixa(p, cu0, cu1, cv0, cv1));
                    if (d < folga) Linha(false, $"banca {b}: a {d:0.0} m do lote da {nome} (pede {folga:0} m)");
                }
                foreach (var (nome, cu0, cu1, cv0, cv1, folga) in outras)
                {
                    float d = EntreCaixas(cantos[b], new[] { new Vector2(cu0, cv0), new Vector2(cu1, cv1) });
                    foreach (var (_, p) in pontos) d = Mathf.Min(d, DaCaixa(p, cu0, cu1, cv0, cv1));
                    Linha(d >= folga, $"banca {b}: a {d:0.0} m d{(nome.StartsWith("a ") ? "a" : "o")} {nome.Substring(2)} (pede {folga:0.0} m)");
                }
                // os postes da rua (o F11a): (35; -0,3) e (50; -5,7), com 1,5 m
                foreach (var poste in new[] { new Vector2(35f, -0.3f), new Vector2(50f, -5.7f), new Vector2(15f, -5.7f) })
                {
                    float d = EntreCaixas(cantos[b], new[] { poste, poste });
                    if (d < 1.5f) Linha(false, $"banca {b}: a {d:0.0} m do poste em ({poste.x:0}; {poste.y:0.0})");
                }
                // o fosso (a grade, o círculo de r 17): a feira fica na faixa de cima, mas confere
                float fosso = float.MaxValue;
                foreach (var c in cantos[b]) fosso = Mathf.Min(fosso, Vector2.Distance(c, LotesDaCidadeDoCla.GradeDoFosso) - LotesDaCidadeDoCla.RaioDaGradeDoFosso);
                Linha(fosso >= 5f, $"banca {b}: a {fosso:0.0} m da grade do fosso (pede 5 m)");
                // o feirante e o freguês fora de toda banca, e perto um do outro
                for (int o = 0; o < Bancas; o++)
                    foreach (var (nome, p) in pontos)
                    {
                        Limites(cantos[o], out float ou0, out float ou1, out float ov0, out float ov1);
                        float d = DaCaixa(p, ou0, ou1, ov0, ov1);
                        if (d < 0.6f) Linha(false, $"banca {b}: {nome} a {d:0.00} m da banca {o} (pede 0,6 m)");
                    }
                if (ComFeirante(b))
                {
                    float d = Vector2.Distance(FeiranteNoQuadro(b), FreguesNoQuadro(b));
                    Linha(d <= 4f, $"banca {b}: o feirante a {d:0.00} m do freguês (pede ≤ 4 m; o comércio confere 4,5)");
                }
            }
            // as bancas entre si
            float menor = float.MaxValue;
            for (int a = 0; a < Bancas; a++)
                for (int b = a + 1; b < Bancas; b++) menor = Mathf.Min(menor, EntreCaixas(cantos[a], cantos[b]));
            Linha(menor >= 1.2f, $"as bancas: a menor distância entre duas é {menor:0.00} m (pede 1,2 m)");
            // os 2 feirantes entre si (a base da U)
            if (BancasComFeirante >= 2)
            {
                float d = Vector2.Distance(FeiranteNoQuadro(0), FeiranteNoQuadro(1));
                Linha(d >= 1.2f, $"os 2 feirantes a {d:0.00} m um do outro (pede 1,2 m)");
            }
            texto = sb.ToString().TrimEnd('\n');
            return ok;
        }
    }
}
