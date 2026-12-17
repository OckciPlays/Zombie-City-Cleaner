using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A aba "Lugares" do F1, a parte do C4 (11/12/2026, a Parte C do Docs/33, lote 1, a etapa 4: o chão dos lugares): a linha
    /// "Pátios: N; aqui: o pátio", os botões e as ações 50 (ir à borda da cava de prova), 52 (as árvores dentro dos pátios) e 53
    /// (ir ao fundo da cava e mandar um NPC de teste da borda ao fundo), e os pontos dos pátios que saem das somas da ação 51.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void LinhasDosLugaresChao(StringBuilder sb)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return;
            var aqui = OrigemDeLakewood.NoMapa(new Vector2(transform.position.x, transform.position.z));
            int i = chao.PatioEm(aqui.x, aqui.y);
            sb.Append($"Pátios: {chao.PatiosNoChao.Count}; aqui: {(i >= 0 ? chao.PatiosNoChao[i].Nome : "nenhum")}\n");
        }

        partial void SecaoDosLugaresChao(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Borda da cava", _botao)) TesteDosLugaresRpc(50, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Árvores nos pátios", _botao)) TesteDosLugaresRpc(52, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "NPC na cava", _botao)) TesteDosLugaresRpc(53, 0);
            y += 34 * u;
        }

        // a ação 51 (do C1): os pontos num pátio que mexe na altura (o Patamar e o Corte, com o talude) saem das somas
        partial void PontoNoPatioDosLugares(Vector2 noMapa, ref bool dentro)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao != null && chao.NoChaoDeUmPatio(noMapa.x, noMapa.y)) dentro = true;
        }

        partial void AcaoDosLugaresChao(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao != 50 && acao != 52 && acao != 53) return;
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null)
            {
                aviso = "Sem o Lakewood nesta cena.";
                return;
            }
            switch (acao)
            {
                case 50:
                {
                    if (!AcharACava(chao, out var cava))
                    {
                        aviso = $"Sem a cava de prova neste mapa (ela vai {ChaoDeLakewood.DistanciaDaCava:0} m ao norte da pedreira).";
                        break;
                    }
                    var borda = cava.DoPatio(new Vector2(0f, -cava.Meio.y - cava.Talude - 2f));
                    var fundo = cava.DoPatio(ChaoDeLakewood.FundoDoCorte(cava));
                    if (IrNoMapaDosLugares(borda, fundo, ref aviso))
                        aviso = $"Na borda da cava de prova ({borda.x:F0}; {borda.y:F0}), olhando para o fundo: a beira a {cava.Altura:F1} m, " +
                                $"o fundo a {chao.Altura(fundo.x, fundo.y):F1} m ({cava.Degraus} degraus e a rampa na beira de lá).";
                    break;
                }
                case 52:
                    aviso = ArvoresNosPatios(chao);
                    break;
                case 53:
                    aviso = NpcNaCava(chao, quem);
                    break;
            }
        }

        // a cava de prova (o pátio com o nome dela; senão, o primeiro Corte)
        static bool AcharACava(ChaoDeLakewood chao, out PatioDoLugar cava)
        {
            cava = default;
            int corte = -1;
            for (int i = 0; i < chao.PatiosNoChao.Count; i++)
            {
                if (chao.PatiosNoChao[i].Nome == ChaoDeLakewood.NomeDaCava)
                {
                    cava = chao.PatiosNoChao[i];
                    return true;
                }
                if (corte < 0 && chao.PatiosNoChao[i].Tipo == TipoDoPatioDoLugar.Corte) corte = i;
            }
            if (corte < 0) return false;
            cava = chao.PatiosNoChao[corte];
            return true;
        }

        // ------------------------------------------------------------------ a ação 52: as árvores dentro dos pátios

        // as árvores (as do ChaoDeLakewood.Plantas, as mesmas da cena) dentro de cada pátio (no Patamar e no Corte, até o fim do
        // talude): todas têm de dar 0. O detalhe vai para o log
        static string ArvoresNosPatios(ChaoDeLakewood chao)
        {
            var lista = new List<PlantaDaFloresta>(512);
            var sb = new StringBuilder($"[F1 Lugares] As árvores dentro dos {chao.PatiosNoChao.Count} pátios (devem ser 0):");
            int total = 0, comArvores = 0;
            for (int i = 0; i < chao.PatiosNoChao.Count; i++)
            {
                var p = chao.PatiosNoChao[i];
                float folga = p.MexeNaAltura ? p.Talude : 0f;
                float r = ChaoDeLakewood.RaioDoPatioDoLugar(p) + folga + 1f;
                int bx0 = Mathf.Max(0, Mathf.FloorToInt((p.Centro.x - r) / ChaoDeLakewood.TamanhoDoBloco));
                int bx1 = Mathf.Min(chao.BlocosX - 1, Mathf.FloorToInt((p.Centro.x + r) / ChaoDeLakewood.TamanhoDoBloco));
                int bz0 = Mathf.Max(0, Mathf.FloorToInt((p.Centro.y - r) / ChaoDeLakewood.TamanhoDoBloco));
                int bz1 = Mathf.Min(chao.BlocosZ - 1, Mathf.FloorToInt((p.Centro.y + r) / ChaoDeLakewood.TamanhoDoBloco));
                int k = 0;
                for (int bz = bz0; bz <= bz1; bz++)
                for (int bx = bx0; bx <= bx1; bx++)
                {
                    lista.Clear();
                    chao.Plantas(bx, bz, lista);
                    foreach (var planta in lista)
                        if (chao.DistanciaDoPatio(i, planta.Posicao.x, planta.Posicao.z) <= folga) k++;
                }
                total += k;
                if (k > 0) comArvores++;
                sb.Append($"\n  {i}. {p.Nome} ({p.Tipo}): {k}");
            }
            Debug.Log(sb.ToString());
            return total == 0
                ? $"0 árvores nos {chao.PatiosNoChao.Count} pátios (o detalhe no log)."
                : $"{total} árvores em {comArvores} dos {chao.PatiosNoChao.Count} pátios (deviam ser 0; o detalhe no log).";
        }

        // ------------------------------------------------------------------ a ação 53: o NPC da borda ao fundo da cava

        Sobrevivente _npcDaCava;
        Coroutine _rotinaDaCava;

        // leva o jogador do anfitrião ao fundo da cava e, com o NavMesh pronto na borda (até 20 s), põe um NPC de teste parado lá
        // (aliado, o grupo da régua) com o posto no fundo: ele anda até o posto pelo NavMesh (só pela rampa). O log diz quando
        // ele chega (ou onde parou, depois de 120 s)
        string NpcNaCava(ChaoDeLakewood chao, JogadorRede quem)
        {
            if (!AcharACava(chao, out var cava)) return $"Sem a cava de prova neste mapa (ela vai {ChaoDeLakewood.DistanciaDaCava:0} m ao norte da pedreira).";
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || sdm.prefab == null || quem == null) return "Sem o prefab dos sobreviventes nesta partida.";
            var fundoUv = ChaoDeLakewood.FundoDoCorte(cava);
            var fundo = cava.DoPatio(fundoUv);
            var posto = cava.DoPatio(fundoUv + new Vector2(cava.Meio.x * 0.5f, 0f));
            var borda = cava.DoPatio(new Vector2(-cava.Meio.x * 0.3f, -cava.Meio.y - cava.Talude - 3f));
            string aviso = null;
            if (!IrNoMapaDosLugares(fundo, borda, ref aviso)) return aviso;
            TirarONpcDaCava();
            if (_rotinaDaCava != null) StopCoroutine(_rotinaDaCava);
            _rotinaDaCava = StartCoroutine(MandarONpcAoFundo(chao, borda, posto, chao.Altura(posto.x, posto.y)));
            return $"No fundo da cava ({fundo.x:F0}; {fundo.y:F0}, a {chao.Altura(fundo.x, fundo.y):F1} m); o NPC nasce na borda quando o NavMesh chegar lá e vem pela rampa (o log diz quando chegar).";
        }

        void TirarONpcDaCava()
        {
            if (_npcDaCava == null) return;
            var no = _npcDaCava.GetComponent<NetworkObject>();
            if (no != null && no.IsSpawned) no.Despawn(true);
            _npcDaCava = null;
        }

        IEnumerator MandarONpcAoFundo(ChaoDeLakewood chao, Vector2 bordaNoMapa, Vector2 postoNoMapa, float alturaDoPosto)
        {
            var bordaNoMundo = OrigemDeLakewood.NoMundo(new Vector3(bordaNoMapa.x, chao.Altura(bordaNoMapa.x, bordaNoMapa.y), bordaNoMapa.y));
            var postoNoMundo = OrigemDeLakewood.NoMundo(new Vector3(postoNoMapa.x, alturaDoPosto, postoNoMapa.y));
            // o NavMesh em volta do jogador é refeito depois do teleporte: espera ele cobrir a borda
            NavMeshHit hit = default;
            float ate = Time.time + 20f;
            bool achou = false;
            while (Time.time < ate)
            {
                if (NavMesh.SamplePosition(bordaNoMundo, out hit, 3f, NavMesh.AllAreas))
                {
                    achou = true;
                    break;
                }
                yield return new WaitForSeconds(0.5f);
            }
            if (!achou)
            {
                Debug.LogWarning("[F1 Lugares] ação 53: o NavMesh não chegou à borda da cava em 20 s; o NPC não nasceu.");
                _rotinaDaCava = null;
                yield break;
            }
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || sdm.prefab == null)
            {
                _rotinaDaCava = null;
                yield break;
            }
            var p = hit.position;
            var para = postoNoMundo - p;
            para.y = 0f;
            float giro = para.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(para).eulerAngles.y : 0f;
            var go = Instantiate(sdm.prefab, p, Quaternion.Euler(0f, giro, 0f));
            var sob = go.GetComponent<Sobrevivente>();
            var no = go.GetComponent<NetworkObject>();
            if (sob == null || no == null)
            {
                Destroy(go);
                Debug.LogWarning("[F1 Lugares] ação 53: o prefab sem o Sobrevivente.");
                _rotinaDaCava = null;
                yield break;
            }
            var arma = SobreviventesDoMundo.ArmaDoCivil(Combat.TipoDeArma.Pistola);
            sob.Preparar(new IdentidadeDoSobrevivente
            {
                semente = 1153000, arma = arma, roupa = 3, grupo = GruposDaParteC.TesteDaRegua,
                papel = PapelDoSobrevivente.Busca, indice = 0, branca = Loot.Item.Nada,
            });
            var grupo = new GrupoDeSobreviventes { cidade = -1, aliado = true, quantos = 1 };
            sob.grupo = grupo;
            sob.nome = "Cava";
            sob.posto = postoNoMundo;
            sob.giroDoPosto = giro;
            SobreviventesDoMundo.Encher(sob, arma);
            no.Spawn(true);
            grupo.membros.Add(sob);
            _npcDaCava = sob;
            float t0 = Time.time;
            yield return null;
            string caminho = sob.agente != null && sob.agente.isOnNavMesh ? sob.agente.pathStatus.ToString() : "fora do NavMesh";
            Debug.Log($"[F1 Lugares] ação 53: o NPC de teste nasceu na borda ({p.x:F0}; {p.y:F1}; {p.z:F0}) e vai ao fundo ({postoNoMundo.x:F0}; {postoNoMundo.y:F1}; {postoNoMundo.z:F0}); o caminho: {caminho}.");
            while (sob != null && sob.IsSpawned && Time.time - t0 < 120f)
            {
                var d = sob.transform.position - postoNoMundo;
                if (new Vector2(d.x, d.z).magnitude < 3f && Mathf.Abs(d.y) < 2f)
                {
                    Debug.Log($"[F1 Lugares] ação 53: o NPC de teste chegou ao fundo da cava em {Time.time - t0:0.0} s (a altura {sob.transform.position.y:F1}).");
                    _rotinaDaCava = null;
                    yield break;
                }
                yield return new WaitForSeconds(0.5f);
            }
            if (sob != null && sob.IsSpawned)
            {
                var d = sob.transform.position - postoNoMundo;
                Debug.LogWarning($"[F1 Lugares] ação 53: o NPC de teste NÃO chegou ao fundo em 120 s: está a {new Vector2(d.x, d.z).magnitude:F1} m do posto, {d.y:F1} m acima dele" +
                                 $" ({(sob.agente != null && sob.agente.isOnNavMesh ? sob.agente.pathStatus.ToString() : "fora do NavMesh")}).");
            }
            _rotinaDaCava = null;
        }
    }
}
