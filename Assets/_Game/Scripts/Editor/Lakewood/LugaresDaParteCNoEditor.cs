using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o módulo C3, a seção 12.5 do projeto) Os 3 menus da Parte C no Editor, para a
    /// sessão de teste rodar (a Unity fora do Play):
    /// <list type="number">
    /// <item>"Docs 33: as 8 fazendas (a Parte C)": a cópia do MapaDeLakewood.asset antes; tira os lotes das fazendas; acha os
    /// lugares das 8 nas rodovias e nas secundárias do oeste e do norte (o molde do PorOSitio do VeiculosDoMapaNoEditor), com as
    /// quotas (2 na Sullivan Farms, 1 perto da Fairview, 5 fora) e os degraus de folga; escreve os 16 lotes no fim da lista.</item>
    /// <item>"Docs 33: as 8 fazendas — só conferir (não escreve)": a mesma conta, comparada com os 16 lotes do asset.</item>
    /// <item>"Docs 33: o milho na cena": as 6 malhas do milho e o material da vegetação no LakewoodNaCena da Lakewood.unity
    /// (o <see cref="PorOMilho"/>, chamado também pelo <see cref="MontagemDeLakewood.PorAFloresta"/>).</item>
    /// </list>
    /// Rodar de novo dá o mesmo resultado (a conta só depende do asset sem os lotes das fazendas).
    /// </summary>
    public static class LugaresDaParteCNoEditor
    {
        /// <summary>Para onde vai a cópia do asset antes de escrever (fora de Assets).</summary>
        public const string PastaDaCopia = @"D:\Zombiegame\Trabalho-Claude\parte_c\lote1\backup_asset";   // (o pedido do C3; o projeto, 12.5, dizia backup_mapa)

        const float Recuo = 6f;                      // da beira do asfalto à frente dos lotes
        const float DosLugares = 250f, DasCidades = 400f, DaCasaDaPartida = 200f, DoBunker = 600f, DosLotes = 60f;
        const float DaFairview = 1200f;
        const float LavouraMinima = 0.6f, DesnivelDoMilharal = 8f;
        const string SullivanFarms = "Sullivan Farms", Fairview = "Fairview";

        // um lugar possível para uma fazenda de um desenho (a conta, sem a quota e sem o espaçamento)
        sealed class Candidato
        {
            public LoteDoMapa Casa, Celeiro;
            public Vector2 Centro;
            public float Desnivel, Lavoura, Nota;
            public bool NaSullivanFarms, PertoDaFairview, Fora;
            public string Estrada;
        }

        // os degraus de folga: o espaçamento entre as fazendas, o desnível dos lotes e a lavoura mínima do milharal
        static readonly (float espaco, float desnivel, float lavoura)[] Degraus =
        {
            (900f, 1.5f, LavouraMinima), (700f, 1.5f, LavouraMinima), (500f, 1.5f, LavouraMinima), (500f, 2.0f, LavouraMinima),
            (500f, 2.0f, 0.3f),   // (o C3: um degrau a mais, se nem o 2,0 m couber; no log)
        };

        [MenuItem("Zombie City Cleaner/Lakewood/Docs 33: as 8 fazendas (a Parte C)", false, 46)]
        public static void EscreverAsFazendas()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Fazendas] Saia do Play antes de mexer no mapa.");
                return;
            }
            var mapa = MontagemDeLakewood.Carregar(false);
            if (mapa == null || mapa.lotes == null || mapa.lotes.Count == 0)
            {
                Debug.LogWarning("[Fazendas] Falta o mapa com os lotes (a Etapa 6).");
                return;
            }
            // 1. a cópia antes
            string copia = Copiar(mapa);
            if (copia == null) return;
            int antes = mapa.lotes.Count;
            // 2. os lotes das fazendas saem (de qualquer lugar da lista)
            Undo.RecordObject(mapa, "As 8 fazendas");
            var lotesDeAntes = new List<LoteDoMapa>(mapa.lotes);
            var tirados = new List<int>();
            for (int i = 0; i < mapa.lotes.Count; i++) if (FazendasDaParteC.EhFazenda(mapa.lotes[i])) tirados.Add(i);
            mapa.lotes.RemoveAll(FazendasDaParteC.EhFazenda);
            if (tirados.Count > 0) Debug.Log($"[Fazendas] Saíram {tirados.Count} lotes de fazenda (os índices {string.Join(", ", tirados)}).");
            int semFazendas = mapa.lotes.Count;
            // 3 a 6. a conta (11/12/2026, a revisão do C3: com um erro no meio da conta, a lista volta como era, sem salvar)
            List<Candidato> escolhas;
            int degrau;
            string porQue;
            try { escolhas = Escolher(mapa, out degrau, out porQue); }
            catch (System.Exception e)
            {
                mapa.lotes.Clear();
                mapa.lotes.AddRange(lotesDeAntes);
                Debug.LogError($"[Fazendas] A conta deu erro: {e}. Nada foi escrito (a cópia de antes: {copia}).");
                return;
            }
            if (escolhas == null)
            {
                // (a lista volta como era, sem salvar: o asset no disco não mudou)
                mapa.lotes.Clear();
                mapa.lotes.AddRange(lotesDeAntes);
                Debug.LogError($"[Fazendas] As 8 fazendas não couberam ({porQue}). Nada foi escrito (a cópia de antes: {copia}).");
                return;
            }
            // 7. escrever (no fim da lista)
            for (int k = 0; k < escolhas.Count; k++)
            {
                mapa.lotes.Add(escolhas[k].Casa);
                mapa.lotes.Add(escolhas[k].Celeiro);
            }
            EditorUtility.SetDirty(mapa);
            AssetDatabase.SaveAssets();
            // 8. o log
            Logar(mapa, escolhas, degrau);
            Debug.Log($"[Fazendas] 8 fazendas escritas (16 lotes; o asset tinha {antes}, agora {mapa.lotes.Count}: {semFazendas} sem as fazendas + 16). A cópia: {copia}.");
        }

        [MenuItem("Zombie City Cleaner/Lakewood/Docs 33: as 8 fazendas — só conferir (não escreve)", false, 47)]
        public static void ConferirAsFazendas()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Fazendas] Saia do Play antes.");
                return;
            }
            var original = MontagemDeLakewood.Carregar(false);
            if (original == null || original.lotes == null || original.lotes.Count == 0)
            {
                Debug.LogWarning("[Fazendas] Falta o mapa com os lotes (a Etapa 6).");
                return;
            }
            // (numa cópia em memória: o asset não muda)
            var mapa = Object.Instantiate(original);
            try
            {
                var noAsset = mapa.lotes.FindAll(FazendasDaParteC.EhFazenda);
                mapa.lotes.RemoveAll(FazendasDaParteC.EhFazenda);
                var escolhas = Escolher(mapa, out int degrau, out string porQue);
                if (escolhas == null)
                {
                    Debug.LogError($"[Fazendas] Conferir: a conta não fecha ({porQue}); o asset tem {noAsset.Count} lotes de fazenda.");
                    return;
                }
                var sb = new StringBuilder();
                int diferencas = 0;
                for (int k = 0; k < escolhas.Count; k++)
                    foreach (var novo in new[] { escolhas[k].Casa, escolhas[k].Celeiro })
                    {
                        var velho = noAsset.Find(l => l.cidade == novo.cidade && l.nome == novo.nome);
                        if (velho == null) { diferencas++; sb.Append($"\n  {novo.cidade} {novo.nome}: falta no asset."); continue; }
                        float dm = Vector2.Distance(velho.meio, novo.meio), dg = Mathf.Abs(Mathf.DeltaAngle(velho.giro, novo.giro));
                        if (dm > 0.5f || dg > 0.5f || Mathf.Abs(velho.largura - novo.largura) > 0.01f || Mathf.Abs(velho.fundo - novo.fundo) > 0.01f || velho.semente != novo.semente)
                        {
                            diferencas++;
                            sb.Append($"\n  {novo.cidade} {novo.nome}: no asset ({velho.meio.x:F1}; {velho.meio.y:F1}) giro {velho.giro:F1} {velho.largura:F0}×{velho.fundo:F0} semente {velho.semente}; " +
                                      $"a conta ({novo.meio.x:F1}; {novo.meio.y:F1}) giro {novo.giro:F1} {novo.largura:F0}×{novo.fundo:F0} semente {novo.semente}.");
                        }
                    }
                if (noAsset.Count != 16) { diferencas++; sb.Append($"\n  o asset tem {noAsset.Count} lotes de fazenda (devia ter 16)."); }
                if (diferencas == 0) Debug.Log($"[Fazendas] Conferir: iguais (os 16 lotes do asset são os da conta, degrau {degrau}).");
                else Debug.LogWarning($"[Fazendas] Conferir: {diferencas} diferenças (degrau {degrau}):{sb}");
            }
            finally { Object.DestroyImmediate(mapa); }
        }

        [MenuItem("Zombie City Cleaner/Lakewood/Docs 33: o milho na cena", false, 48)]
        public static void OMilhoNaCena()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Milharal] Saia do Play antes.");
                return;
            }
            var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(MontagemDeLakewood.Cena);
            bool abriu = !cena.isLoaded;
            if (abriu) cena = EditorSceneManager.OpenScene(MontagemDeLakewood.Cena, OpenSceneMode.Additive);
            LakewoodNaCena lw = null;
            foreach (var raiz in cena.GetRootGameObjects())
                if (lw == null) lw = raiz.GetComponentInChildren<LakewoodNaCena>(true);
            if (lw == null) Debug.LogWarning($"[Milharal] A cena {MontagemDeLakewood.Cena} não tem o LakewoodNaCena.");
            else
            {
                int achadas = PorOMilho(lw);
                EditorSceneManager.MarkSceneDirty(cena);
                EditorSceneManager.SaveScene(cena);
                Debug.Log($"[Milharal] O milho na cena: {achadas} de 6 malhas do {MontagemDoMundo.FbxDasArvores}, o material {(lw.materialDoMilho != null ? lw.materialDoMilho.name : "NENHUM")} (instancing {(lw.materialDoMilho != null && lw.materialDoMilho.enableInstancing ? "ligado" : "desligado: o jogo usa uma cópia ligada")}).");
            }
            if (abriu) EditorSceneManager.CloseScene(cena, true);
        }

        /// <summary>As 6 malhas do milho, na ordem que o MilharalDoMundo lê (o A e o B, cada um com os 2 de longe).</summary>
        public static readonly string[] NomesDoMilho = { "Milho_A", "Milho_A_Longe1", "Milho_A_Longe2", "Milho_B", "Milho_B_Longe1", "Milho_B_Longe2" };

        /// <summary>
        /// As 6 malhas do milho (as do FBX das árvores pelo nome; sem ela, a gerada do GeradorDeFloresta) e o material da vegetação
        /// no LakewoodNaCena (marcado sujo); devolve quantas malhas achou. Sem as 6, o MilharalDoMundo usa o pé do kit.
        /// </summary>
        public static int PorOMilho(LakewoodNaCena lw)
        {
            var fbx = new Dictionary<string, Mesh>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(MontagemDoMundo.FbxDasArvores))
                if (o is Mesh m && !fbx.ContainsKey(m.name)) fbx.Add(m.name, m);
            var malhas = new Mesh[NomesDoMilho.Length];
            int achadas = 0;
            var faltam = new List<string>();
            for (int i = 0; i < NomesDoMilho.Length; i++)
            {
                if (!fbx.TryGetValue(NomesDoMilho[i], out malhas[i])) malhas[i] = GeradorDeFloresta.MalhaGerada(NomesDoMilho[i]);
                if (malhas[i] != null) achadas++;
                else faltam.Add(NomesDoMilho[i]);
            }
            lw.malhasDoMilho = malhas;
            lw.materialDoMilho = AssetDatabase.LoadAssetAtPath<Material>(MontagemDoMundo.MaterialDaVegetacao);
            if (faltam.Count > 0) Debug.LogWarning($"[Milharal] Faltam {string.Join(", ", faltam)} no {MontagemDoMundo.FbxDasArvores}: o milharal usa o pé do KitDaFazenda.");
            if (lw.materialDoMilho == null) Debug.LogWarning($"[Milharal] Falta o material {MontagemDoMundo.MaterialDaVegetacao}.");
            EditorUtility.SetDirty(lw);
            return achadas;
        }

        // ------------------------------------------------------------------ a cópia

        static string Copiar(MapaDeLakewood mapa)
        {
            try
            {
                string rel = AssetDatabase.GetAssetPath(mapa);
                if (string.IsNullOrEmpty(rel)) throw new IOException("o mapa não tem caminho no AssetDatabase");
                string origem = Path.GetFullPath(rel);
                Directory.CreateDirectory(PastaDaCopia);
                string nome = $"{Path.GetFileNameWithoutExtension(origem)}_{System.DateTime.Now:yyyyMMdd_HHmmss}";
                string destino = Path.Combine(PastaDaCopia, nome + ".asset");
                File.Copy(origem, destino, false);
                if (File.Exists(origem + ".meta")) File.Copy(origem + ".meta", destino + ".meta", false);
                if (!File.Exists(destino) || new FileInfo(destino).Length != new FileInfo(origem).Length) throw new IOException("a cópia não ficou do tamanho do original");
                return destino;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Fazendas] Sem a cópia do asset em {PastaDaCopia}: {e.Message}. Nada foi mexido.");
                return null;
            }
        }

        // ------------------------------------------------------------------ a conta (os passos 3 a 6)

        static List<Candidato> Escolher(MapaDeLakewood mapa, out int degrauUsado, out string porQue)
        {
            degrauUsado = -1;
            porQue = null;
            var chao = new ChaoDeLakewood(mapa, new RelevoDeLakewood(mapa));
            var desenhos = new DesenhoDaFazenda[FazendasDaParteC.Quantas];
            for (int n = 1; n <= FazendasDaParteC.Quantas; n++) desenhos[n - 1] = FazendasDaParteC.DesenhoDe(n, mapa.semente);
            // os candidatos de cada desenho (a conta cara uma vez só)
            var porDesenho = new Dictionary<DesenhoDaFazenda, List<Candidato>>();
            foreach (var d in desenhos)
                if (!porDesenho.ContainsKey(d)) porDesenho[d] = Candidatos(mapa, chao, d);
            foreach (var par in porDesenho) Debug.Log($"[Fazendas] {par.Key}: {par.Value.Count} lugares possíveis (antes das quotas).");
            for (int k = 0; k < Degraus.Length; k++)
            {
                var (espaco, desnivel, lavoura) = Degraus[k];
                var escolhas = new List<Candidato>();
                string falta = null;
                for (int n = 1; n <= FazendasDaParteC.Quantas && falta == null; n++)
                {
                    Candidato melhor = null;
                    foreach (var c in porDesenho[desenhos[n - 1]])
                    {
                        bool quota = n <= 2 ? c.NaSullivanFarms : n == 3 ? c.PertoDaFairview : c.Fora;
                        if (!quota || c.Desnivel >= desnivel || c.Lavoura < lavoura) continue;
                        bool longe = true;
                        foreach (var e in escolhas)
                            if (Vector2.Distance(e.Centro, c.Centro) < espaco) { longe = false; break; }
                        if (!longe) continue;
                        if (melhor == null || c.Nota < melhor.Nota) melhor = c;
                    }
                    if (melhor == null) falta = $"a Farm {n} ({desenhos[n - 1]}, {(n <= 2 ? "na Sullivan Farms" : n == 3 ? "perto da Fairview" : "fora das cidades")})";
                    else escolhas.Add(Escrito(mapa, melhor, n));
                }
                if (falta == null)
                {
                    degrauUsado = k;
                    if (k > 0) Debug.Log($"[Fazendas] Coube no degrau {k}: {espaco:0} m entre as fazendas, o desnível < {desnivel:0.0} m, a lavoura ≥ {lavoura:P0}.");
                    return escolhas;
                }
                Debug.Log($"[Fazendas] Degrau {k} ({espaco:0} m, desnível < {desnivel:0.0} m, lavoura ≥ {lavoura:P0}): não coube {falta}; afrouxando.");
                porQue = $"no último degrau não coube {falta}";
            }
            return null;
        }

        // a fazenda N num candidato: os 2 lotes com o nome, a cidade e a semente (cópias: o candidato serve a outras contas)
        static Candidato Escrito(MapaDeLakewood mapa, Candidato c, int n)
        {
            LoteDoMapa Copia(LoteDoMapa l, string nome) => new LoteDoMapa
            {
                cidade = $"Farm {n}", tipo = UsoDoLote.Especial, nome = nome, rua = l.rua, meio = l.meio, giro = l.giro, largura = l.largura, fundo = l.fundo,
            };
            var casa = Copia(c.Casa, "fazenda");
            var celeiro = Copia(c.Celeiro, "celeiro");
            casa.semente = (int)(Sorteio.Hash(mapa.semente, Mathf.RoundToInt(casa.meio.x), Mathf.RoundToInt(casa.meio.y), 71) & 0x7fffffff);
            celeiro.semente = casa.semente + 1;
            return new Candidato
            {
                Casa = casa, Celeiro = celeiro, Centro = c.Centro, Desnivel = c.Desnivel, Lavoura = c.Lavoura, Nota = c.Nota,
                NaSullivanFarms = c.NaSullivanFarms, PertoDaFairview = c.PertoDaFairview, Fora = c.Fora, Estrada = c.Estrada,
            };
        }

        // os lugares possíveis de um desenho: as rodovias e as secundárias com um ponto no oeste (x < 6000) ou no norte
        // (y > 7500), de 12 em 12 pontos, dos dois lados, o par com a frente a 6 m da beira do asfalto
        static List<Candidato> Candidatos(MapaDeLakewood mapa, ChaoDeLakewood chao, DesenhoDaFazenda d)
        {
            var saida = new List<Candidato>();
            var md = FazendasDaParteC.Medidas(d);
            var a = KitDaFazenda.Arranjo(d);
            var contornos = new List<(string nome, List<Vector2> pontos)>();
            foreach (var c in mapa.cidades)
                if (c.contorno != null && c.contorno.Count >= 3) contornos.Add((c.nome, MapaDeLakewood.Contorno(c.contorno)));
            var fairview = mapa.cidades.Find(c => c.nome == Fairview);
            foreach (var e in chao.Estradas)
            {
                if (e.Via == null || (e.Via.tipo != TipoDeVia.Rodovia && e.Via.tipo != TipoDeVia.Secundaria) || e.Pontos == null) continue;
                bool regiao = false;
                foreach (var p in e.Pontos) if (p.x < 6000f || p.y > 7500f) { regiao = true; break; }
                if (!regiao) continue;
                for (int i = 6; i < e.Pontos.Length - 6; i += 12)
                {
                    if (e.Ponte != null && e.Ponte[i]) continue;
                    var t = (e.Pontos[i + 1] - e.Pontos[i - 1]).normalized;
                    var nrm = new Vector2(-t.y, t.x);
                    foreach (int lado in new[] { 1, -1 })
                    {
                        var paraOLote = nrm * lado;
                        var origem = e.Pontos[i] + paraOLote * (e.MeiaLargura + Recuo);
                        float giro = LoteDoMapa.GiroPara(-paraOLote);
                        var casa = new LoteDoMapa { cidade = "?", tipo = UsoDoLote.Especial, nome = "fazenda", rua = e.Via.nome, giro = giro, largura = md.LoteDaCasa.x, fundo = md.LoteDaCasa.y };
                        var celeiro = new LoteDoMapa { cidade = "?", tipo = UsoDoLote.Especial, nome = "celeiro", rua = e.Via.nome, giro = giro, largura = md.LoteDoCeleiro.x, fundo = md.LoteDoCeleiro.y };
                        // (o quadro do par: u pelo Lado dos lotes, v pelos Fundos)
                        Vector2 DoPar(Vector2 uv) => origem + casa.Lado * uv.x + casa.Fundos * uv.y;
                        casa.meio = DoPar(a.MeioDoLoteDaCasa);
                        celeiro.meio = DoPar(a.MeioDoLoteDoCeleiro);
                        var c = Avaliar(mapa, chao, contornos, fairview, casa, celeiro, a, DoPar);
                        if (c == null) continue;
                        c.Estrada = e.Via.nome;
                        saida.Add(c);
                    }
                }
            }
            return saida;
        }

        // o passo 4 (o Serve, as baratas primeiro) e a nota (o passo 5); null se não serve
        static Candidato Avaliar(MapaDeLakewood mapa, ChaoDeLakewood chao, List<(string nome, List<Vector2> pontos)> contornos, CidadeDoMapa fairview,
                                 LoteDoMapa casa, LoteDoMapa celeiro, ArranjoDaFazenda a, System.Func<Vector2, Vector2> doPar)
        {
            var milho = a.Milharal;
            bool temMilho = milho.width > 0f && milho.height > 0f;
            var centroDoMilho = temMilho ? doPar(milho.center) : casa.meio;
            var pontos = new[] { casa.meio, celeiro.meio, centroDoMilho };
            var centro = (casa.meio + celeiro.meio) * 0.5f;
            // os lugares do mapa
            foreach (var g in mapa.lugares)
                foreach (var p in pontos)
                    if (Vector2.Distance(p, g.ponto) < g.raio + DosLugares) return null;
            // a casa da partida e o bunker
            if (mapa.casaDaPartida != null && mapa.casaDaPartida.tem)
                foreach (var p in pontos) if (Vector2.Distance(p, mapa.casaDaPartida.MeioDaCasa) < DaCasaDaPartida) return null;
            if (mapa.bunker != null && mapa.bunker.tem)
                foreach (var p in pontos) if (Vector2.Distance(p, mapa.bunker.meio) < DoBunker) return null;
            // as cidades: dentro da Sullivan Farms (as 2 dela) ou a ≥ 400 m de todas
            bool naSullivan = false, longeDeTodas = true, longeDasOutras = true;
            foreach (var (nome, contorno) in contornos)
            {
                bool dentro = true, perto = false;
                foreach (var p in pontos)
                {
                    bool d = Linhas.Dentro(p, contorno);
                    if (!d) dentro = false;
                    if (d || Linhas.Distancia(p, contorno, true) < DasCidades) perto = true;
                }
                if (nome == SullivanFarms && dentro) naSullivan = true;
                if (perto)
                {
                    longeDeTodas = false;
                    if (nome != SullivanFarms) longeDasOutras = false;
                }
            }
            bool pertoDaFairview = longeDeTodas && fairview != null && Vector2.Distance(centro, fairview.centro) <= DaFairview;
            if (!(naSullivan && longeDasOutras) && !longeDeTodas) return null;
            // os outros lotes (a ≥ 60 m)
            foreach (var o in mapa.lotes)
            {
                if (Vector2.Distance(o.meio, centro) > 400f) continue;
                if (LoteDoMapa.Encostam(o, casa, DosLotes) || LoteDoMapa.Encostam(o, celeiro, DosLotes)) return null;
                if (temMilho && Vector2.Distance(o.meio, centroDoMilho) < 0.5f * (milho.width + milho.height) + DosLotes + 0.5f * (o.largura + o.fundo)) return null;
            }
            // nenhuma estrada dentro dos lotes nem do milharal
            if (EstradaNoLote(chao, casa) || EstradaNoLote(chao, celeiro)) return null;
            float lavoura = 1f;
            bool mata = false;
            if (temMilho)
            {
                int n = 0, naLavoura = 0;
                float hmin = float.MaxValue, hmax = float.MinValue;
                for (float u = milho.xMin; u <= milho.xMax + 0.01f; u += 10f)
                    for (float v = milho.yMin; v <= milho.yMax + 0.01f; v += 10f)
                    {
                        var p = doPar(new Vector2(Mathf.Min(u, milho.xMax), Mathf.Min(v, milho.yMax)));
                        if (chao.EstradaPerto(p.x, p.y, 2f, out _, out _, out _, out _)) return null;
                        if (chao.Agua(p.x, p.y, out _, 2f)) return null;
                        var cob = mapa.CoberturaEm(p.x, p.y);
                        n++;
                        if (cob == Cobertura.Lavoura) naLavoura++;
                        if (cob == Cobertura.Mata) mata = true;
                        float h = chao.Relevo.Altura(p.x, p.y);
                        hmin = Mathf.Min(hmin, h);
                        hmax = Mathf.Max(hmax, h);
                    }
                if (hmax - hmin >= DesnivelDoMilharal) return null;
                lavoura = n > 0 ? naLavoura / (float)n : 0f;
            }
            var meioDaCasa = mapa.CoberturaEm(casa.meio.x, casa.meio.y);
            if (meioDaCasa != Cobertura.Lavoura && meioDaCasa != Cobertura.Campo) return null;
            foreach (var l in new[] { casa, celeiro })
                foreach (var p in l.Cantos())
                    if (mapa.CoberturaEm(p.x, p.y) == Cobertura.Mata) mata = true;
            // o desnível dos lotes (sem água)
            float d1 = LotesDeLakewood.Desnivel(chao, casa, out bool agua1);
            if (agua1) return null;
            float d2 = LotesDeLakewood.Desnivel(chao, celeiro, out bool agua2);
            if (agua2) return null;
            float desnivel = Mathf.Max(d1, d2);
            if (desnivel >= 2.0f) return null;   // (o maior degrau de folga)
            return new Candidato
            {
                Casa = casa, Celeiro = celeiro, Centro = centro, Desnivel = desnivel, Lavoura = lavoura,
                Nota = (d1 + d2) * 0.5f + 2f * (1f - lavoura) + (mata ? 0.5f : 0f),
                NaSullivanFarms = naSullivan && longeDasOutras, PertoDaFairview = pertoDaFairview, Fora = longeDeTodas,
            };
        }

        // uma estrada dentro do lote (os 4 cantos, o meio e os meios das beiras; 2 m de folga)
        static bool EstradaNoLote(ChaoDeLakewood chao, LoteDoMapa l)
        {
            float a = l.largura * 0.5f, b = l.fundo * 0.5f;
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                {
                    var p = l.NoMapa(a * i / 2f, b * j / 2f);
                    if (chao.EstradaPerto(p.x, p.y, 2f, out _, out _, out _, out _)) return true;
                }
            return false;
        }

        static void Logar(MapaDeLakewood mapa, List<Candidato> escolhas, int degrau)
        {
            for (int k = 0; k < escolhas.Count; k++)
            {
                var c = escolhas[k];
                int n = k + 1;
                var d = FazendasDaParteC.DesenhoDe(n, mapa.semente);
                Debug.Log($"[Fazendas] Farm {n} ({d}): ({c.Casa.meio.x:F0}; {c.Casa.meio.y:F0}) no mapa, setor {mapa.NomeDoSetorEm(c.Casa.meio.x, c.Casa.meio.y)}, " +
                          $"na {c.Estrada}, desnível {c.Desnivel:F1} m, lavoura {c.Lavoura * 100f:F0}%, degrau {degrau}.");
            }
        }
    }
}
