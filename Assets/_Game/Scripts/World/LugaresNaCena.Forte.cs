using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Documentos;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;
using Forma = ZombieCityCleaner.Mundo.DocumentosDoHospital.Forma;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10a, o projeto 7.1 e 7.3) As peças de fora do Fort Crowley, pela mãe (o lugar
    /// "Fort Crowley", Numero 0), todas com a Parte C ligada (o Vale) e só depois (o SoDepois):
    ///  - "Cerca k" (32): o alambrado do pedaço k da gota seguida (o <see cref="DesenhoDoLote3.Pedacos"/>: do portão no sentido
    ///    anti-horário, o lado de fora à direita), os pontos a cada ~3 m com o chão, as caixas do kit, o rombo onde cair; 380/440 m;
    ///  - "Concertina k" (32): a do topo e a do chão do mesmo pedaço, 90/120 m;
    ///  - "Portão": o portão caído e o posto de controle (2 cancelas abertas, 4 barreiras, 2 pilhas de sacos), girado pela
    ///    Crowley Road (o lado de fora em -z), 450/520 m;
    ///  - "Fila": 7 carros na pista oeste da Crowley Road, do portão para o sul a cada 8 m (o acostamento leste livre: o carro do
    ///    jogador passa), malas e roupas no acostamento oeste, 3 malas que abrem (a unidade do forte, 1011: a caixa da mãe cobre
    ///    a fila) e o bilhete no painel do 4º carro; 300/360 m;
    ///  - "Urubus": o <see cref="UrubusDoForte"/> (sem malha), 1.500/1.600 m.
    /// Cada peça tem o giro 0 (o x da peça = o leste, o z = o norte) e o pé no chão do meio dela.
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        /// <summary>O raio de montar e o de sair da fila (o projeto 7.3; os outros estão no <see cref="RegrasDoLote3"/>).</summary>
        public const float MontarFila = 300f, SairFila = 360f;
        /// <summary>A fila: o passo entre os carros (m), o quanto o carro fica para o oeste do meio da estrada e onde ficam as malas.</summary>
        public const float PassoDaFila = 8f, CarroAOeste = 1.6f, MalasAOeste = 1.3f;
        /// <summary>O 4º carro (o índice 3) tem o bilhete no painel.</summary>
        public const int CarroDoBilhete = 3;
        /// <summary>Os nomes das peças da mãe.</summary>
        public const string PecaDoPortao = "Portão", PecaDaFila = "Fila", PecaDosUrubus = "Urubus";
        /// <summary>O id do bilhete da fila.</summary>
        public const string IdDoBilheteDaFila = "forte_fila";

        static readonly Func<bool> ValeDoForte = () => RegrasDaParteC.Ligada;

        /// <summary>As caixas da fila (as 3 malas que abrem), no mapa, depois do PecasDoForte (o F1, a ação 176).</summary>
        public static readonly List<(Vector2 noMapa, float giro)> MalasQueAbremNoMapa = new List<(Vector2, float)>();
        /// <summary>O portão: o meio (no mapa, o meio do vão) e o giro (o +z para dentro, pela Crowley Road).</summary>
        public static Vector2 MeioDoPortao { get; private set; }
        public static float GiroDoPortao { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarOForte()
        {
            MalasQueAbremNoMapa.Clear();
            MeioDoPortao = Vector2.zero;
            GiroDoPortao = 0f;
        }

        partial void PecasDoForte(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null || l.Tipo != TipoDoLugarC.FortCrowley || l.Numero != 0) return;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return;
            int antes = m.Pecas.Count, k = 0;

            // a cerca e a concertina, pedaço a pedaço
            var pedacos = DesenhoDoLote3.Pedacos();
            int caixasPrevistas = 0, rombos = 0;
            float soma = 0f;
            foreach (var t in pedacos)
            {
                var plano = PontosDoPedaco(t, out var meio, out float vaoDe, out float vaoAte, out var rombo, out float giroDoRombo);
                soma += t.Comprimento;
                caixasPrevistas += CaixasPrevistas(plano, vaoDe, vaoAte);
                if (vaoDe >= 0f) rombos++;
                float baseY = chao.Altura(meio.x, meio.y);
                var pontos = plano;
                var centro = meio;
                float largura = vaoAte - vaoDe;
                var cerca = NovaPecaDoForte(l, $"Cerca {t.Indice}", meio, baseY, RegrasDoLote3.MontarCerca, RegrasDoLote3.SairCerca, k++);
                cerca.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    var p3 = NoChaoDaPeca(chao, pontos, centro, baseY);
                    KitDoForte.Cerca(vis, col, Matrix4x4.identity, p3, r, vaoDe >= 0f ? vaoDe + 0.01f : -1f, vaoDe >= 0f ? vaoAte - 0.01f : -1f);
                    if (vaoDe >= 0f)
                    {
                        var pr = new Vector3(rombo.x - centro.x, chao.Altura(rombo.x, rombo.y) - baseY, rombo.y - centro.y);
                        KitDoForte.Rombo(vis, ArranjoDoForte.Em(pr, giroDoRombo), largura, r);
                    }
                };
                m.Por(cerca);
                var concertina = NovaPecaDoForte(l, $"Concertina {t.Indice}", meio, baseY, RegrasDoLote3.MontarConcertina, RegrasDoLote3.SairConcertina, k++);
                concertina.Fazer = (vis, col, s) =>
                {
                    var p3 = NoChaoDaPeca(chao, pontos, centro, baseY);
                    KitDoForte.Concertina(vis, Matrix4x4.identity, p3, new System.Random(s), true, vaoDe >= 0f ? vaoDe + 0.01f : -1f, vaoDe >= 0f ? vaoAte - 0.01f : -1f);
                };
                m.Por(concertina);
            }

            // o portão, girado pela Crowley Road
            DesenhoDoLote3.PontasDoPortao(out var pontaAntes, out var pontaDepois);
            var meioDoPortao = (pontaAntes + pontaDepois) * 0.5f;
            float giroDoPortao = GiroDaEstradaPara(chao, meioDoPortao, true, out float desvio);
            MeioDoPortao = meioDoPortao;
            GiroDoPortao = giroDoPortao;
            {
                float baseY = chao.Altura(meioDoPortao.x, meioDoPortao.y);
                var portao = NovaPecaDoForte(l, PecaDoPortao, meioDoPortao, baseY, RegrasDoLote3.MontarCasco, RegrasDoLote3.SairCasco, k++);
                float g = giroDoPortao;
                var centro = meioDoPortao;
                portao.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    var G = ArranjoDoForte.GiroY(g);
                    // um ponto do quadro do portão (x de lado, z para dentro) no quadro da peça, no chão
                    Matrix4x4 No(float x, float z, float giro)
                    {
                        var p = G.MultiplyPoint3x4(new Vector3(x, 0f, z));
                        return ArranjoDoForte.Em(new Vector3(p.x, chao.Altura(centro.x + p.x, centro.y + p.z) - baseY, p.z), g + giro);
                    }
                    KitDoForte.PortaoCaido(vis, col, ArranjoDoForte.GiroY(g), r);
                    KitDoForte.Cancela(vis, col, No(-5.2f, -6f, 0f), true, r);
                    KitDoForte.Cancela(vis, col, No(5.2f, -12f, 180f), true, r);
                    KitDoForte.BarreiraJersey(vis, col, No(-6.8f, -9f, 0f), r);
                    KitDoForte.BarreiraJersey(vis, col, No(6.9f, -8f, 0f), r);
                    KitDoForte.BarreiraJersey(vis, col, No(-6.6f, -16f, 8f), r);
                    KitDoForte.BarreiraJersey(vis, col, No(7.0f, -18f, -12f), r);
                    KitDoForte.SacosDeAreia(vis, col, No(-9.5f, -12f, 90f), 12, r);
                    KitDoForte.SacosDeAreia(vis, col, No(10f, -14f, 90f), 12, r);
                };
                m.Por(portao);
            }

            // a fila e o bilhete
            PecaDaFilaDoForte(l, m, chao, k++, out int carros, out int malas);

            // os urubus: sem malha (o UrubusDoForte desenha), no S1
            {
                var s1 = DesenhoDoLote3.Setor(1).Centro;
                float baseY = chao.Altura(s1.x, s1.y);
                var urubus = NovaPecaDoForte(l, PecaDosUrubus, s1, baseY, RegrasDoLote3.MontarUrubus, RegrasDoLote3.SairUrubus, k++);
                urubus.Fazer = (vis, col, s) => { };
                urubus.Depois = go => go.AddComponent<UrubusDoForte>();
                m.Por(urubus);
            }

            Debug.Log($"[Forte] cerca: {pedacos.Count} pedaços de {(pedacos.Count > 0 ? soma / pedacos.Count : 0f):0.0} m, ~{caixasPrevistas} caixas, {rombos} rombos, "
                      + $"portão em ({DesenhoDoLote3.Portao.x:0}; {DesenhoDoLote3.Portao.y:0}) a {DistanciaAoContorno(DesenhoDoLote3.Portao):0.0} m do lado "
                      + $"(o meio do vão em ({meioDoPortao.x:0.0}; {meioDoPortao.y:0.0}), girado {giroDoPortao:0.0}° pela Crowley Road, {desvio:0.0}° da perpendicular do vão).");
            Debug.Log($"[Forte] a fila: {carros} carros, {malas} malas.");
            Debug.Log($"[Forte] {l.Nome}: {m.Pecas.Count - antes} peças na lista (a cerca a {RegrasDoLote3.MontarCerca:0} m, a concertina a {RegrasDoLote3.MontarConcertina:0} m, "
                      + $"o portão a {RegrasDoLote3.MontarCasco:0} m, a fila a {MontarFila:0} m, os urubus a {RegrasDoLote3.MontarUrubus:0} m; só com a Parte C ligada).");
        }

        // uma peça da mãe: o meio no mapa, o pé na altura dada, o giro 0
        static PecaDoLugar NovaPecaDoForte(LugarDaParteC l, string nome, Vector2 meioNoMapa, float baseY, float montar, float sair, int k) => new PecaDoLugar
        {
            Nome = nome, Centro = OrigemDeLakewood.NoMundo(new Vector3(meioNoMapa.x, baseY, meioNoMapa.y)), Giro = 0f,
            RaioDeMontar = montar, RaioDeSair = sair, SoDepois = true, SoAntes = false,
            Semente = unchecked(l.Semente * 31 + k * 7919 + 13), Vale = ValeDoForte,
        };

        /// <summary>
        /// Os pontos da cerca do pedaço (no mapa): os cantos do pedaço e um a cada ≤ 3 m entre eles, mais um exatamente em cada
        /// ponta do vão do rombo (o kit mede o vão ao longo da linha); o meio do pedaço (a metade do comprimento), o vão (-1 sem
        /// rombo), o meio do rombo e o giro dele (o x ao longo da linha, o lado de fora em -z). Puro.
        /// </summary>
        public static List<Vector2> PontosDoPedaco(DesenhoDoLote3.TrechoDaCerca t, out Vector2 meio, out float vaoDe, out float vaoAte,
                                                   out Vector2 rombo, out float giroDoRombo)
        {
            var saida = new List<Vector2>();
            vaoDe = t.Rombo >= 0 ? t.VaoDe : -1f;
            vaoAte = t.Rombo >= 0 ? t.VaoAte : -1f;
            float total = 0f;
            for (int i = 1; i < t.Pontos.Length; i++) total += Vector2.Distance(t.Pontos[i - 1], t.Pontos[i]);
            // as marcas: os cantos, a cada 3 m, as pontas do vão
            var marcas = new List<float>();
            float s0 = 0f;
            for (int i = 1; i < t.Pontos.Length; i++)
            {
                float lado = Vector2.Distance(t.Pontos[i - 1], t.Pontos[i]);
                int n = Mathf.Max(1, Mathf.CeilToInt(lado / KitDoForte.PassoDaCerca - 1e-4f));
                for (int j = 0; j < n; j++) marcas.Add(s0 + lado * j / n);
                s0 += lado;
            }
            marcas.Add(total);
            if (vaoDe >= 0f)
            {
                marcas.Add(Mathf.Clamp(vaoDe, 0f, total));
                marcas.Add(Mathf.Clamp(vaoAte, 0f, total));
            }
            marcas.Sort();
            float ultima = -1f;
            foreach (float s in marcas)
            {
                if (s - ultima < 0.05f) continue;
                saida.Add(NoTrecho(t.Pontos, s));
                ultima = s;
            }
            meio = NoTrecho(t.Pontos, total * 0.5f);
            rombo = default;
            giroDoRombo = 0f;
            if (vaoDe >= 0f)
            {
                float sm = (vaoDe + vaoAte) * 0.5f;
                rombo = NoTrecho(t.Pontos, sm);
                var d = NoTrecho(t.Pontos, Mathf.Min(total, sm + 0.5f)) - NoTrecho(t.Pontos, Mathf.Max(0f, sm - 0.5f));
                // o x do rombo ao longo da linha: Quaternion.Euler(0, θ, 0) leva o +x a (cos θ, -sin θ) no (x, z)
                giroDoRombo = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
            }
            return saida;
        }

        // o ponto a 's' m ao longo da linha
        static Vector2 NoTrecho(IList<Vector2> p, float s)
        {
            float a = 0f;
            for (int i = 1; i < p.Count; i++)
            {
                float lado = Vector2.Distance(p[i - 1], p[i]);
                if (s <= a + lado + 1e-4f) return Vector2.Lerp(p[i - 1], p[i], lado > 1e-6f ? Mathf.Clamp01((s - a) / lado) : 0f);
                a += lado;
            }
            return p[p.Count - 1];
        }

        // os pontos no quadro da peça (o meio na origem, o pé na base), com o chão (na Task: o ChaoDeLakewood é seguro em thread)
        static List<Vector3> NoChaoDaPeca(ChaoDeLakewood chao, List<Vector2> pontos, Vector2 meio, float baseY)
        {
            var p3 = new List<Vector3>(pontos.Count);
            foreach (var p in pontos) p3.Add(new Vector3(p.x - meio.x, chao.Altura(p.x, p.y) - baseY, p.y - meio.y));
            return p3;
        }

        /// <summary>As caixas que o kit põe na linha (a mesma regra dele: quebra onde vira mais de 4° e a cada ≤ 9 m; o vão sem caixa).</summary>
        public static int CaixasPrevistas(List<Vector2> pontos, float vaoDe, float vaoAte)
        {
            int caixas = 0;
            float corrida = 0f, s = 0f;
            Vector2 dirAntes = Vector2.zero;
            for (int i = 1; i < pontos.Count; i++)
            {
                var d = pontos[i] - pontos[i - 1];
                float lado = d.magnitude;
                float s0 = s, s1 = s + lado;
                s = s1;
                bool noVao = vaoDe >= 0f && s1 > vaoDe + 0.01f && s0 < vaoAte - 0.01f;
                var dir = lado > 1e-6f ? d / lado : dirAntes;
                bool vira = dirAntes != Vector2.zero && Vector2.Angle(dirAntes, dir) > 4f;
                dirAntes = dir;
                if (noVao || vira)
                {
                    if (corrida > 0.01f) caixas += Mathf.CeilToInt(corrida / RegrasDoLote3.CaixaDaCerca - 1e-4f);
                    corrida = 0f;
                    if (noVao) continue;
                }
                corrida += lado;
            }
            if (corrida > 0.01f) caixas += Mathf.CeilToInt(corrida / RegrasDoLote3.CaixaDaCerca - 1e-4f);
            return caixas;
        }

        /// <summary>A distância (m) do ponto ao contorno da gota (os 24 lados).</summary>
        public static float DistanciaAoContorno(Vector2 p)
        {
            var v = DesenhoDoLote3.Vertices();
            float melhor = float.MaxValue;
            for (int i = 0; i < v.Length; i++) melhor = Mathf.Min(melhor, DistanciaAoSegmento(p, v[i], v[(i + 1) % v.Length]));
            return melhor;
        }

        static float DistanciaAoSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>
        /// A Crowley Road como linha do mapa (a do <see cref="MapaDeLakewood"/>: a mesma que o pátio da fila usa), ou null.
        /// </summary>
        public static List<Vector2> LinhaDaCrowleyRoad(ChaoDeLakewood chao)
        {
            if (chao == null || chao.Mapa == null || chao.Mapa.estradas == null) return null;
            foreach (var via in chao.Mapa.estradas)
                if (via != null && via.nome == ChaoDeLakewood.NomeDaCrowleyRoad && via.pontos != null && via.pontos.Count >= 2)
                    return new List<Vector2>(via.pontos);
            return null;
        }

        /// <summary>A meia largura do asfalto da Crowley Road (m; 4,2 sem a estrada).</summary>
        public static float MeiaDaCrowleyRoad(ChaoDeLakewood chao)
        {
            if (chao != null && chao.Mapa != null && chao.Mapa.estradas != null)
                foreach (var via in chao.Mapa.estradas)
                    if (via != null && via.nome == ChaoDeLakewood.NomeDaCrowleyRoad) return ChaoDeLakewood.MeiaLarguraDe(via);
            return ChaoDeLakewood.MeiaLarguraDe(TipoDeVia.Secundaria);
        }

        // o giro (graus, o +z para o norte da estrada: o sentido do forte) da Crowley Road no ponto; 'desvio': o quanto o +x fica
        // fora da linha entre as pontas do vão (só para o log)
        static float GiroDaEstradaPara(ChaoDeLakewood chao, Vector2 p, bool doPortao, out float desvio)
        {
            desvio = 0f;
            var linha = LinhaDaCrowleyRoad(chao);
            Vector2 d;
            if (linha == null) d = DesenhoDoLote3.Centro - p;
            else d = ChaoDeLakewood.AoLongoDaVia(linha, p, 2f) - ChaoDeLakewood.AoLongoDaVia(linha, p, -2f);
            if (d.sqrMagnitude < 1e-6f) d = Vector2.up;
            float g = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            if (doPortao)
            {
                DesenhoDoLote3.PontasDoPortao(out var a, out var b);
                var x = new Vector2(Mathf.Cos(g * Mathf.Deg2Rad), -Mathf.Sin(g * Mathf.Deg2Rad));
                desvio = Vector2.Angle(x, b - a);
                if (desvio > 90f) desvio = 180f - desvio;
            }
            return g;
        }

        // ------------------------------------------------------------------ a fila

        /// <summary>Um carro da fila: o meio no mapa, o giro (a frente, o -z, para o portão), o modelo; as malas dele no acostamento.</summary>
        public struct CarroDaFilaNoMapa
        {
            public Vector2 Meio;
            public float Giro;
            public int Modelo;
            public Vector2 Mala;
            public float GiroDaMala;
            public bool MalaAbre, MalaAberta, Roupas;
        }

        /// <summary>
        /// Os 7 carros da fila (no mapa), do portão para o sul a cada 8 m pela Crowley Road: na pista oeste, levemente tortos, a
        /// mala de cada um no acostamento oeste. Pela semente do lugar (a mesma em toda máquina). Vazia sem a estrada.
        /// </summary>
        public static List<CarroDaFilaNoMapa> CarrosDaFila(ChaoDeLakewood chao, int semente)
        {
            var saida = new List<CarroDaFilaNoMapa>();
            var linha = LinhaDaCrowleyRoad(chao);
            if (linha == null) return saida;
            float meia = MeiaDaCrowleyRoad(chao);
            var r = new System.Random(unchecked(semente * 17 + 0xF11A));
            // as 3 malas que abrem: no 2º, no 5º e no 7º carro
            for (int k = 0; k < RegrasDoLote3.CarrosNaFila; k++)
            {
                float s = PassoDaFila * (k + 1);
                var p = ChaoDeLakewood.AoLongoDaVia(linha, DesenhoDoLote3.Portao, -s);
                var d = ChaoDeLakewood.AoLongoDaVia(linha, DesenhoDoLote3.Portao, -(s - 1f)) - ChaoDeLakewood.AoLongoDaVia(linha, DesenhoDoLote3.Portao, -(s + 1f));
                if (d.sqrMagnitude < 1e-6f) d = Vector2.up;
                d.Normalize();
                var leste = new Vector2(d.y, -d.x);   // (a direita de quem vai para o portão)
                float torto = ((float)r.NextDouble() * 2f - 1f) * 9f;
                var c = new CarroDaFilaNoMapa
                {
                    Meio = p - leste * (CarroAOeste + ((float)r.NextDouble() - 0.5f) * 0.5f),
                    // a frente (o -z) para o portão: o +z para o sul
                    Giro = Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg + torto,
                    Modelo = k == CarroDoBilhete ? 0 : (r.Next(3) == 0 ? 1 : 0),
                    Mala = p - leste * (meia + MalasAOeste) + d * (((float)r.NextDouble() - 0.5f) * 3f),
                    GiroDaMala = (float)r.NextDouble() * 360f,
                    MalaAbre = k == 1 || k == 4 || k == 6,
                };
                c.MalaAberta = !c.MalaAbre && r.Next(2) == 0;
                c.Roupas = c.MalaAberta || r.Next(3) == 0;
                saida.Add(c);
            }
            return saida;
        }

        void PecaDaFilaDoForte(LugarDaParteC l, MontadorDeLugar m, ChaoDeLakewood chao, int k, out int nCarros, out int nMalas)
        {
            MalasQueAbremNoMapa.Clear();
            var carros = CarrosDaFila(chao, l.Semente);
            nCarros = carros.Count;
            nMalas = 0;
            if (carros.Count == 0)
            {
                Debug.LogWarning("[Forte] a fila: sem a Crowley Road no mapa; a fila não foi posta.");
                return;
            }
            var meio = (carros[0].Meio + carros[carros.Count - 1].Meio) * 0.5f;
            float baseY = chao.Altura(meio.x, meio.y);
            var p = NovaPecaDoForte(l, PecaDaFila, meio, baseY, MontarFila, SairFila, k);
            // os quadros, no quadro da peça (o chão de cada um)
            Matrix4x4 Quadro(Vector2 noMapa, float giro) =>
                ArranjoDoForte.Em(new Vector3(noMapa.x - meio.x, chao.Altura(noMapa.x, noMapa.y) - baseY, noMapa.y - meio.y), giro);
            var quadrosDosCarros = new Matrix4x4[carros.Count];
            var quadrosDasMalas = new Matrix4x4[carros.Count];
            for (int i = 0; i < carros.Count; i++)
            {
                quadrosDosCarros[i] = Quadro(carros[i].Meio, carros[i].Giro);
                quadrosDasMalas[i] = Quadro(carros[i].Mala, carros[i].GiroDaMala);
                if (!carros[i].MalaAbre) continue;
                p.Caixas.Add(new PontoDeCaixa
                {
                    Lugar = quadrosDasMalas[i].MultiplyPoint3x4(Vector3.zero), Giro = carros[i].GiroDaMala, Forma = 1, Unidade = l.Unidade,
                });
                MalasQueAbremNoMapa.Add((carros[i].Mala, carros[i].GiroDaMala));
                nMalas++;
            }
            p.Fazer = (vis, col, s) =>
            {
                var r = new System.Random(s);
                for (int i = 0; i < carros.Count; i++)
                {
                    KitDoForte.CarroDaFila(vis, col, quadrosDosCarros[i], r, carros[i].Modelo);
                    KitDoForte.Mala(vis, col, quadrosDasMalas[i], r, carros[i].MalaAberta);
                    if (carros[i].Roupas)
                        KitDoForte.Roupas(vis, quadrosDasMalas[i] * Matrix4x4.Translate(new Vector3(0.9f, 0.01f, 0.3f)), 3 + r.Next(4), r);
                }
            };
            // o bilhete no painel do 4º carro (a mira: a caixa da frente do carro deixa o papel ganhar)
            if (carros.Count > CarroDoBilhete)
            {
                var C = quadrosDosCarros[CarroDoBilhete];
                float giroDoCarro = carros[CarroDoBilhete].Giro;
                var noPainel = C.MultiplyPoint3x4(KitDoForte.PainelDoCarro + new Vector3(0f, DocumentosDoHospital.Tamanho(Forma.Bilhete).z * 0.5f + 0.002f, 0f));
                var frente = C.MultiplyPoint3x4(new Vector3(0f, 0.8f, -1.2f));
                p.Depois = go =>
                {
                    var doc = BilheteDaFila(chao);
                    var papel = new PapeisDoLugar.Papel
                    {
                        id = IdDoBilheteDaFila, forma = Forma.Bilhete, lugar = noPainel, giro = Quaternion.Euler(0f, giroDoCarro + 17f, 0f),
                        temCaixa = true, caixaMeio = frente, caixaTamanho = new Vector3(1.9f, 1.6f, 2.4f), caixaGiro = giroDoCarro,
                    };
                    var mira = PapeisDoLugar.Um(papel, doc, go.transform, null);
                    if (mira != null)
                    {
                        BilhetesDasFazendas.NaCena.RemoveAll(x => x == null);
                        BilhetesDasFazendas.NaCena.Add(mira);
                    }
                    Debug.Log($"[Forte] a fila montada: {carros.Count} carros, {MalasQueAbremNoMapa.Count} malas que abrem, o bilhete no painel do {CarroDoBilhete + 1}º "
                              + $"(\"{(doc.linhas.Count > 0 ? doc.linhas[doc.linhas.Count - 1].texto : "")}\").");
                };
            }
            m.Por(p);
        }

        /// <summary>O bilhete da fila: "Chegamos tarde. Os portões já estavam fechados. — família X" (X: a última fazenda da cadeia).</summary>
        public static Documento BilheteDaFila(ChaoDeLakewood chao)
        {
            string familia = "vizinhos";
            try
            {
                foreach (var par in BilhetesDasFazendas.Cadeia(chao))
                    if (par.Value == 0 && par.Key >= 1 && par.Key <= FazendasDaParteC.Quantas)
                    {
                        familia = FazendasDaParteC.Nomes[par.Key - 1];
                        break;
                    }
            }
            catch (Exception e) { Debug.LogWarning($"[Forte] o bilhete da fila: a cadeia deu erro ({e.Message}); \"vizinhos\" no lugar da família."); }
            var doc = new Documento { id = IdDoBilheteDaFila, titulo = "Bilhete no painel", cabecalho = "", tipo = "", carimbo = "", letra = Letra.Mao };
            doc.linhas.Add(("Chegamos tarde. Os portões já estavam fechados.", false));
            doc.linhas.Add(("", false));
            doc.linhas.Add(($"— família {familia}", false));
            return doc;
        }
    }
}
