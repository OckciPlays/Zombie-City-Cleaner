using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.Vehicles;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10a, o projeto 19) As ações 170–177 da aba "Lugares" do F1: o Fort Crowley por fora e as
    /// peças. 170 ir ao portão (fora, olhando para dentro); 171 conferir a cerca (os 32 pedaços, as caixas, os rombos, o aceiro, as
    /// estradas, o portão no lado); 172 de carro pelo portão (a perua na Crowley Road 200 m ao sul, o jogador dentro, de frente
    /// para o forte); 175 ir ao setor n (1–5); 176 as caixas do forte (as 20 e as 3 malas); 177 a sala trancada (na frente da
    /// porta; loga o que o E mostra). Todas no anfitrião; o aviso fica null nas ações que não são deste módulo.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        /// <summary>A ação 172: quantos metros ao sul do portão, pela Crowley Road.</summary>
        public const float CarroAoSulDoPortao = 200f;

        partial void AcaoDoF10a(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao < 170 || acao > 179) return;
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null)
            {
                aviso = "Sem o Lakewood nesta cena.";
                return;
            }
            switch (acao)
            {
                case 170:
                {
                    PortaoDoForte(chao, out var meio, out var dentro);
                    if (IrNoMapaDosLugares(meio - dentro * 6f, meio + dentro * 40f, ref aviso))
                        aviso = $"No portão do Fort Crowley, 6 m fora, olhando para dentro (a Parte C {(RegrasDaParteC.Ligada ? "ligada" : $"desligada: {RegrasDaParteC.PorQue}")}).";
                    break;
                }
                case 171: aviso = ConferirACerca(chao); break;
                case 172: aviso = DeCarroPeloPortao(chao); break;
                case 175:
                {
                    int s = Mathf.Clamp(n, 1, DesenhoDoLote3.QuantosSetores);
                    var setor = DesenhoDoLote3.Setor(s);
                    var noMapa = setor.Centro + ArranjoDoForte.Chegada(s);
                    if (IrNoMapaDosLugares(noMapa, setor.Centro + new Vector2(0f, 30f), ref aviso))
                        aviso = $"No setor {s} ({setor.Apelido}) do Fort Crowley{(n != s ? $" (o n {n} virou {s})" : "")}: "
                                + $"{LugaresNaCena.PontosDoSetor(s, true).Count} pontos de noite, {LugaresNaCena.PontosDoSetor(s, false).Count} de dia.";
                    break;
                }
                case 176: aviso = CaixasDoForte(chao); break;
                case 177: aviso = SalaTrancada(chao); break;
                default: aviso = $"A ação {acao} não existe (o F10a tem a 170, 171, 172, 175, 176 e 177)."; break;
            }
        }

        // o meio do vão do portão e o rumo para dentro (no mapa)
        static void PortaoDoForte(ChaoDeLakewood chao, out Vector2 meio, out Vector2 dentro)
        {
            meio = LugaresNaCena.MeioDoPortao;
            float g = LugaresNaCena.GiroDoPortao;
            if (meio == Vector2.zero)
            {
                DesenhoDoLote3.PontasDoPortao(out var a, out var b);
                meio = (a + b) * 0.5f;
                var d = DesenhoDoLote3.Centro - meio;
                g = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            }
            dentro = new Vector2(Mathf.Sin(g * Mathf.Deg2Rad), Mathf.Cos(g * Mathf.Deg2Rad));
        }

        // 171: os pedaços (as pontas, as voltas, o rombo e as distâncias), as caixas de verdade (o kit rodado aqui), o aceiro, as estradas
        string ConferirACerca(ChaoDeLakewood chao)
        {
            var pedacos = DesenhoDoLote3.Pedacos();
            var rombos = DesenhoDoLote3.Rombos();
            var v = DesenhoDoLote3.Vertices();
            int caixas = 0, triangulos = 0, trianConcertina = 0, piorCaixas = 0, piorTri = 0;
            var col = new List<(Vector3 meio, Vector3 tam, float giro)>();
            var vis = MalhaDeObra.Emprestar(TamanhoDaMalha.Media);
            try
            {
                foreach (var t in pedacos)
                {
                    var plano = LugaresNaCena.PontosDoPedaco(t, out var meio, out float vaoDe, out float vaoAte, out var rombo, out _);
                    float baseY = chao.Altura(meio.x, meio.y);
                    var p3 = new List<Vector3>(plano.Count);
                    foreach (var p in plano) p3.Add(new Vector3(p.x - meio.x, chao.Altura(p.x, p.y) - baseY, p.y - meio.y));
                    col.Clear();
                    int t0 = vis.Triangulos;
                    KitDoForte.Cerca(vis, col, Matrix4x4.identity, p3, new System.Random(t.Indice), vaoDe >= 0f ? vaoDe + 0.01f : -1f, vaoDe >= 0f ? vaoAte - 0.01f : -1f);
                    int tc = vis.Triangulos - t0;
                    t0 = vis.Triangulos;
                    KitDoForte.Concertina(vis, Matrix4x4.identity, p3, new System.Random(t.Indice), true, vaoDe >= 0f ? vaoDe + 0.01f : -1f, vaoDe >= 0f ? vaoAte - 0.01f : -1f);
                    int tk = vis.Triangulos - t0;
                    caixas += col.Count;
                    triangulos += tc;
                    trianConcertina += tk;
                    piorCaixas = Mathf.Max(piorCaixas, col.Count);
                    piorTri = Mathf.Max(piorTri, tc + tk);
                    string doRombo = "";
                    if (t.Rombo >= 0)
                    {
                        float aPonta = Mathf.Min((vaoDe + vaoAte) * 0.5f, t.Comprimento - (vaoDe + vaoAte) * 0.5f);
                        float aoVertice = float.MaxValue;
                        foreach (var q in v) aoVertice = Mathf.Min(aoVertice, Vector2.Distance(q, rombo));
                        doRombo = $"; o rombo {t.Rombo} ({DesenhoDoLote3.AnguloDoRombo(t.Rombo):0}°) de {vaoAte - vaoDe:0.0} m, o meio a {aPonta:0.0} m da ponta do pedaço e a {aoVertice:0} m de um vértice";
                    }
                    Debug.Log($"[Forte] pedaço {t.Indice}: s {t.De:0.0}–{t.Ate:0.0} ({t.Comprimento:0.0} m), {t.Pontos.Length} cantos, {plano.Count} pontos, "
                              + $"{(t.Vira.Length > 0 ? $"vira em {string.Join(", ", t.Vira)}" : "reto")}, {col.Count} caixas, {tc} + {tk} triângulos{doRombo}.");
                }
            }
            finally { MalhaDeObra.Devolver(vis); }
            // o aceiro e as estradas
            int aceiros = 0;
            foreach (var p in chao.PatiosNoChao)
                if (p.Nome != null && p.Nome.StartsWith(ChaoDeLakewood.NomeDoAceiro)) aceiros++;
            var sb = new StringBuilder();
            if (chao.Mapa != null && chao.Mapa.estradas != null)
                foreach (var via in chao.Mapa.estradas)
                {
                    if (via == null || via.pontos == null || via.pontos.Count < 2) continue;
                    float menor = float.MaxValue;
                    foreach (var p in via.pontos)
                        if (DesenhoDoLote3.Dentro(p) || Vector2.Distance(p, DesenhoDoLote3.Centro) < 1200f)
                            menor = Mathf.Min(menor, LugaresNaCena.DistanciaAoContorno(p));
                    if (menor < 400f) sb.Append($"; {via.nome}: {menor:0} m (o ponto mais perto do contorno)");
                }
            float portao = LugaresNaCena.DistanciaAoContorno(DesenhoDoLote3.Portao);
            string texto = $"[Forte] cerca: {pedacos.Count} pedaços, {caixas} caixas (o pior pedaço com {piorCaixas}), {triangulos} triângulos de cerca e "
                           + $"{trianConcertina} de concertina (o pior pedaço com {piorTri}), {rombos.Count} rombos, {aceiros} aceiros, o portão a {portao:0.0} m do lado{sb}.";
            Debug.Log(texto);
            return $"A cerca: {pedacos.Count} pedaços, {caixas} caixas, {rombos.Count} rombos, {aceiros} aceiros; o portão a {portao:0.0} m do lado (o log tem cada pedaço).";
        }

        // 172: a perua na Crowley Road, 200 m ao sul do portão, de frente para o forte; o jogador entra nela
        string DeCarroPeloPortao(ChaoDeLakewood chao)
        {
            if (!IsServer || !IsOwner) return "A ação 172 só vale para o jogador do anfitrião.";
            var linha = LugaresNaCena.LinhaDaCrowleyRoad(chao);
            if (linha == null) return "Sem a Crowley Road no mapa.";
            var p = ChaoDeLakewood.AoLongoDaVia(linha, DesenhoDoLote3.Portao, -CarroAoSulDoPortao);
            var d = ChaoDeLakewood.AoLongoDaVia(linha, DesenhoDoLote3.Portao, -(CarroAoSulDoPortao - 2f)) - ChaoDeLakewood.AoLongoDaVia(linha, DesenhoDoLote3.Portao, -(CarroAoSulDoPortao + 2f));
            if (d.sqrMagnitude < 1e-6f) d = Vector2.up;
            d.Normalize();
            // o carro nasce 6 m à frente de quem pede, de lado (a frente dele = Cross(up, frente)): para ele olhar ao longo de d,
            // a frente de quem pede é (-d.y, d.x), e quem pede fica 6 m antes do ponto, do lado oeste da estrada
            var frente = new Vector2(-d.y, d.x);
            string aviso = null;
            if (!IrNoMapaDosLugares(p - frente * 6f, p, ref aviso)) return aviso;
            StartCoroutine(EntrarNoCarroDoPortao());
            return $"A perua na Crowley Road, {CarroAoSulDoPortao:0} m ao sul do portão, de frente para o forte; o jogador entra nela (o carro sai do acostamento leste da fila).";
        }

        IEnumerator EntrarNoCarroDoPortao()
        {
            yield return null;
            yield return null;
            string feito = CriarVeiculoNoAnfitriao(0, false, out var carro);
            Debug.Log($"[Forte] de carro pelo portão: {feito ?? "nada"}.");
            if (carro == null) yield break;
            yield return null;
            yield return null;
            if (carro.portas == null || carro.portas.Length == 0 || carro.portas[0] == null) yield break;
            // (16/12/2026, o conserto do Play, D4 do TC2) o jogador ao lado do carro, do lado do motorista (2,3 m do meio), e não
            // na porta: a PortaDoCarro da perua fica no meio do carro, e o jogador caía dentro da caixa de colisão e a arremessava
            var c = carro.transform;
            var porta = c.position - c.right * 2.3f;
            if (Physics.Raycast(porta + Vector3.up * 3f, Vector3.down, out var chao, 8f, InventarioJogador.MascaraDoCenario, QueryTriggerInteraction.Ignore)
                && chao.collider.attachedRigidbody == null)
                porta.y = chao.point.y + 0.1f;
            else porta.y = c.position.y + 0.3f;
            var olhar = c.position - porta;
            Movimento.Teleportar(porta, olhar.sqrMagnitude > 1e-4f ? Mathf.Atan2(olhar.x, olhar.z) * Mathf.Rad2Deg : transform.eulerAngles.y);
            yield return null;
            yield return null;
            carro.PedirEntrar(0);
        }

        // 176: as 20 caixas dos setores e as 3 malas da fila: a unidade, a forma, o lugar que a acha e se já foi revirada
        string CaixasDoForte(ChaoDeLakewood chao)
        {
            int total = 0, achadas = 0, reviradas = 0, vazias = 0, sabidas = 0;
            for (int n = 1; n <= DesenhoDoLote3.QuantosSetores; n++)
            {
                var s = DesenhoDoLote3.Setor(n);
                float baseY = chao.Altura(s.Centro.x, s.Centro.y);
                var q = ArranjoDoForte.Quadros(n, uv => chao.Altura(s.Centro.x + uv.x, s.Centro.y + uv.y) - baseY);
                foreach (var c in ArranjoDoForte.Caixas(n, q))
                {
                    var noMapa = s.Centro + new Vector2(c.Lugar.x, c.Lugar.z);
                    total++;
                    if (LogDaCaixa($"setor {n}", noMapa, c.Forma, c.Unidade, ref achadas, ref vazias, ref sabidas)) reviradas++;
                }
            }
            int malas = 0;
            foreach (var (noMapa, _) in LugaresNaCena.MalasQueAbremNoMapa)
            {
                total++;
                malas++;
                if (LogDaCaixa("a fila (mala)", noMapa, 1, DesenhoDoLote3.UnidadeDoForte, ref achadas, ref vazias, ref sabidas)) reviradas++;
            }
            string doF10b = sabidas > 0 ? $", {vazias} abrem vazias (a regra dos 25% do F10b)" : " (a vazia é do F10b, que não entrou)";
            string texto = $"[Setor] caixas do forte: {total} ({total - malas} dos setores e {malas} malas), {achadas} achadas pelo lugar, {reviradas} reviradas{doF10b}.";
            Debug.Log(texto);
            return $"As caixas do forte: {total - malas} + {malas} malas, {achadas} achadas pelo lugar, {reviradas} reviradas"
                   + (sabidas > 0 ? $", {vazias} vazias" : "") + " (o log tem cada uma).";
        }

        static bool LogDaCaixa(string onde, Vector2 noMapa, byte forma, int unidade, ref int achadas, ref int vazias, ref int sabidas)
        {
            var l = CaixaNaMira.LugarDaCaixa(noMapa, unidade);
            if (l != null) achadas++;
            int chave = SaqueDoLugar.ChaveDaCaixa(noMapa);
            bool revirada = SobreviventesDoMundo.CaixaRevirada(chave);
            string nome = forma == 0 ? "baú" : forma == 1 ? "caixote" : forma == 2 ? "caixote de armas" : $"forma {forma}";
            // (12/12/2026, o juntar da onda 1) se ela abre vazia: a regra é do F10b, pela mesma semente do JogadorRede.ParteC ao abrir
            int vazia = -1;
            VaziaDaCaixaDoForte(unidade, chave ^ (l != null ? l.Semente : 0x5EED17), ref vazia);
            if (vazia >= 0) sabidas++;
            if (vazia > 0) vazias++;
            Debug.Log($"[Setor] caixa {unidade} ({onde}): {nome} em ({noMapa.x:0.0}; {noMapa.y:0.0}), a chave {chave}, {(l != null ? $"do lugar {l.Nome}" : "SEM LUGAR (não abre)")}"
                      + $"{(revirada ? ", revirada" : "")}{(vazia > 0 ? ", abre vazia (arrombada)" : "")}.");
            return revirada;
        }

        /// <summary>
        /// (12/12/2026, o juntar da onda 1) A ação 176: a caixa do forte abre vazia? 1 sim, 0 não; fica −1 sem o F10b (o corpo está no
        /// MenuDoDesenvolvedor.Lugares.F10b.cs: o SaqueDoLugar.AbreVazia, a regra dos 25%).
        /// </summary>
        static partial void VaziaDaCaixaDoForte(int unidade, int semente, ref int vazia);

        // 177: na frente da porta da sala do comando (no salão, olhando para ela); o que o E mostra
        string SalaTrancada(ChaoDeLakewood chao)
        {
            var C = UrubusDoForte.QuadroNoMundo(chao, 5, ArranjoDoForte.Coisa.Comando);
            var naFrente = C.MultiplyPoint3x4(new Vector3(5.5f, 0.2f, -0.9f));
            var porta = C.MultiplyPoint3x4(new Vector3(5.5f, 0.2f, 0.85f));
            var a = OrigemDeLakewood.NoMapa(new Vector2(naFrente.x, naFrente.z));
            var b = OrigemDeLakewood.NoMapa(new Vector2(porta.x, porta.z));
            string aviso = null;
            if (!IrNoMapaDosLugares(a, b, ref aviso)) return aviso;
            // a porta trancada mais perto (se o casco do S5 estiver montado)
            PortaTrancadaNaMira achada = null;
            float melhor = 6f;
            foreach (var p in FindObjectsByType<PortaTrancadaNaMira>())
            {
                float d = Vector3.Distance(p.transform.position, porta);
                if (d < melhor) { melhor = d; achada = p; }
            }
            var radio = FindAnyObjectByType<RadioDoForte>();
            string texto = achada != null
                ? $"A porta da sala: o E mostra \"{PortaTrancadaNaMira.Texto}\" e \"{achada.dica}\""
                : "A porta da sala ainda não está na cena (o casco do S5 monta a 450 m: espere um pouco e peça de novo)";
            texto += radio != null ? $"; o rádio a {radio.DistanciaDoPredio(transform.position):0} m do prédio (a legenda até {RegrasDoLote3.RadioAte:0} m)." : "; o rádio não está na cena (o miúdo do S5 monta a 110 m).";
            Debug.Log($"[Setor] {texto}");
            return texto;
        }

        partial void LinhasDoF10a(StringBuilder sb)
        {
            var lugares = LugaresNaCena.Instancia;
            int pecas = 0, montadas = 0, cercas = 0;
            if (lugares != null)
                foreach (var m in lugares.Montadores)
                {
                    if (m.Lugar == null || m.Lugar.Tipo != TipoDoLugarC.FortCrowley) continue;
                    foreach (var p in m.Pecas)
                    {
                        pecas++;
                        if (p.Objeto == null) continue;
                        montadas++;
                        if (p.Nome != null && p.Nome.StartsWith("Cerca")) cercas++;
                    }
                }
            sb.AppendLine($"Fort Crowley: {montadas}/{pecas} peças montadas ({cercas} da cerca); urubus {(UrubusDoForte.Pousados ? "pousados" : "voando")} ({UrubusDoForte.Desenhados} desenhados); "
                          + $"rádio: {(RadioDoForte.UltimaFala >= 0 ? $"fala {RadioDoForte.UltimaFala + 1} a {RadioDoForte.UltimaDistancia:0} m" : "nenhuma fala")}");
        }

        partial void SecaoDoF10a(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir ao portão do forte (170)", _botao)) TesteDosLugaresRpc(170, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Conferir a cerca (171)", _botao)) TesteDosLugaresRpc(171, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "De carro pelo portão (172)", _botao)) TesteDosLugaresRpc(172, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Ir ao setor n (175)", _botao)) TesteDosLugaresRpc(175, NDosLugares);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "As caixas do forte (176)", _botao)) TesteDosLugaresRpc(176, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "A sala trancada (177)", _botao)) TesteDosLugaresRpc(177, 0);
            y += 34 * u;
        }
    }
}
