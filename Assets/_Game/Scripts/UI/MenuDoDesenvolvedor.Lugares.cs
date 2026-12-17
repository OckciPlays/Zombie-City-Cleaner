using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A aba "Lugares" do F1 (11/12/2026, a Parte C do Docs/33, lote 1: as fazendas). O esqueleto é do C1: o painel (a Parte C
    /// ligada ou não, o lugar mais perto e as linhas de cada módulo), o Rpc único das ações e as ações do C1 (0–9, 51, 80, 81).
    /// Cada módulo põe a sua seção, as suas linhas e as suas ações pelos métodos parciais, nos seus arquivos
    /// (MenuDoDesenvolvedor.Lugares.Perigo.cs, .Saque.cs, .Pecas.cs, .Fazenda.cs, .Chao.cs e .Fazendas.cs). Todas as ações vão
    /// para o anfitrião, com o log "[F1 Lugares] ação A (n N): aviso"; os teleportes valem para o jogador do anfitrião.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        bool _abaDosLugares;
        float _alturaDosLugares = 400f;   // medida no quadro anterior (em unidades de u)
        string _nDosLugares = "0";
        readonly StringBuilder _linhasDosLugares = new StringBuilder();
        static readonly GUIContent _conteudoDosLugares = new GUIContent();

        /// <summary>O n do campo da aba (as ações que levam um número).</summary>
        int NDosLugares => int.TryParse(_nDosLugares, out int n) ? n : 0;

        Rect PainelDosLugares(float u, Rect aoLado)
        {
            float x0 = aoLado.xMax + 8 * u, largura = 250 * u, x = x0 + 12 * u, w = largura - 24 * u;
            var area = new Rect(x0, aoLado.y, largura, _alturaDosLugares * u);
            var antes = GUI.color;
            GUI.color = new Color(0.08f, 0.08f, 0.075f, 0.92f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = new Color(0.55f, 0.75f, 0.3f, 0.9f);   // (a faixa verde do milho)
            GUI.DrawTexture(new Rect(area.x, area.y, area.width, 2 * u), Texture2D.whiteTexture);
            GUI.color = antes;

            float y = area.y + 8 * u;
            GUI.Label(new Rect(x, y, w, 22 * u), "LUGARES (PARTE C)", _titulo);
            y += 28 * u;

            // o resumo: a Parte C, o lugar mais perto e as linhas de cada módulo
            _linhasDosLugares.Clear();
            _linhasDosLugares.Append("Parte C: ").Append(RegrasDaParteC.PorQue).Append('\n');
            LinhaDoLugarMaisPerto(_linhasDosLugares);
            LinhaDoC1(_linhasDosLugares);
            LinhasDosLugaresPerigo(_linhasDosLugares);
            LinhasDosLugaresSaque(_linhasDosLugares);
            LinhasDosLugaresPecas(_linhasDosLugares);
            LinhasDosLugaresFazenda(_linhasDosLugares);
            LinhasDosLugaresChao(_linhasDosLugares);
            LinhasDosLugaresFazendas(_linhasDosLugares);
            LinhasDoLote2(_linhasDosLugares);   // (11/12/2026, a Parte C, lote 2: MenuDoDesenvolvedor.Lugares.Lote2.cs)
            LinhasDoLote3(_linhasDosLugares);   // (12/12/2026, a Parte C, lote 3: MenuDoDesenvolvedor.Lugares.Lote3.cs)
            _conteudoDosLugares.text = _linhasDosLugares.ToString().TrimEnd('\n');
            float alturaDoTexto = _texto.CalcHeight(_conteudoDosLugares, w);
            GUI.Label(new Rect(x, y, w, alturaDoTexto), _conteudoDosLugares, _texto);
            y += alturaDoTexto + 6 * u;

            // o n das ações que levam um número
            GUI.Label(new Rect(x, y + 3 * u, 30 * u, 20 * u), "n:", _texto);
            _nDosLugares = GUI.TextField(new Rect(x + 30 * u, y, w - 30 * u, 24 * u), _nDosLugares, 6, _campo);
            y += 30 * u;
            SecaoDoC1(u, x, w, ref y);
            SecaoDosLugaresPerigo(u, x, w, ref y);
            SecaoDosLugaresSaque(u, x, w, ref y);
            SecaoDosLugaresPecas(u, x, w, ref y);
            SecaoDosLugaresFazenda(u, x, w, ref y);
            SecaoDosLugaresChao(u, x, w, ref y);
            SecaoDosLugaresFazendas(u, x, w, ref y);
            SecaoDoLote2(u, x, w, ref y);   // (11/12/2026, a Parte C, lote 2)
            SecaoDoLote3(u, x, w, ref y);   // (12/12/2026, a Parte C, lote 3)
            _alturaDosLugares = Mathf.Max(60f, (y - area.y) / u + 8f);
            return area;
        }

        // os botões do C1 (as ações 0–9, 51, 80 e 81), dois por linha
        void SecaoDoC1(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Listar (log)", _botao)) TesteDosLugaresRpc(0, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), $"Estado aqui = {Mathf.Clamp(n, 0, 6)}", _botao)) TesteDosLugaresRpc(1, n);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Descobrir o perto", _botao)) TesteDosLugaresRpc(2, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Salvar e conferir", _botao)) TesteDosLugaresRpc(3, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Lote de prova aqui", _botao)) TesteDosLugaresRpc(4, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Apagar a prova", _botao)) TesteDosLugaresRpc(5, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir ao lote de prova", _botao)) TesteDosLugaresRpc(6, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Avisos da Identidade", _botao)) TesteDosLugaresRpc(7, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"{Mathf.Clamp(n, 0, 30)} NPCs (régua)", _botao)) TesteDosLugaresRpc(8, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), $"{Mathf.Clamp(n, 0, 120)} Ocos (régua)", _botao)) TesteDosLugaresRpc(9, n);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Somas das alturas", _botao)) TesteDosLugaresRpc(51, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), $"Ir para as {Mathf.Clamp(n, 0, 23)} h", _botao)) TesteDosLugaresRpc(80, n);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"+{Mathf.Clamp(n, 0, 60)} dias", _botao)) TesteDosLugaresRpc(81, n);
            y += 34 * u;
        }

        void LinhaDoLugarMaisPerto(StringBuilder sb)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null)
            {
                sb.Append("Sem o Lakewood nesta cena.\n");
                return;
            }
            var aqui = OrigemDeLakewood.NoMapa(new Vector2(transform.position.x, transform.position.z));
            var l = LugarMaisPerto(chao, aqui, out float d);
            if (l == null)
            {
                sb.Append("Nenhum lugar no registro.\n");
                return;
            }
            sb.Append($"Perto: {l.NomeNaTela} ({l.Tipo}) a {d:0} m, setor {chao.Mapa.NomeDoSetorEm(l.Centro.x, l.Centro.y)}; ");
            sb.Append($"estado {SobreviventesDoMundo.EstadoDe(l.Indice)}");
            if (l.Tipo == TipoDoLugarC.Fazenda) sb.Append($", {l.Desenho}, {l.EstadoDaFazenda}");
            if (!l.Ativo) sb.Append(" (desligado)");
            sb.Append(l.Dentro(aqui) ? "; você está dentro.\n" : ".\n");
        }

        void LinhaDoC1(StringBuilder sb)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            int n = 0, ativos = 0;
            if (chao != null)
                foreach (var l in chao.Lugares)
                {
                    n++;
                    if (l.Ativo) ativos++;
                }
            sb.Append($"Lugares: {n} (ativos {ativos}); lote de prova: {(LugaresDaParteC.LoteDeProva != null ? "sim" : "não")}; avisos da Identidade: {_totalDosAvisosDaIdentidade}\n");
        }

        /// <summary>O lugar do registro mais perto do ponto do mapa (os ativos e os que têm lotes), e a distância até o centro.</summary>
        static LugarDaParteC LugarMaisPerto(ChaoDeLakewood chao, Vector2 noMapa, out float distancia)
        {
            distancia = float.MaxValue;
            LugarDaParteC melhor = null;
            if (chao == null) return null;
            foreach (var l in chao.Lugares)
            {
                if (!l.Ativo && (l.Lotes == null || l.Lotes.Length == 0)) continue;
                float d = Vector2.Distance(noMapa, l.Centro);
                if (d < distancia)
                {
                    distancia = d;
                    melhor = l;
                }
            }
            return melhor;
        }

        // ------------------------------------------------------------------ no anfitrião

        /// <summary>Todas as ações da aba (seção 17 do projeto): as do C1 aqui; as dos outros módulos pelos métodos parciais.</summary>
        [Rpc(SendTo.Server)]
        void TesteDosLugaresRpc(byte acao, int n, RpcParams parametros = default)
        {
            if (!Aceita(parametros)) return;
            string aviso = null;
            var quem = GetComponent<JogadorRede>();
            try
            {
                if (acao >= 160) AcaoDoLote3(acao, n, quem, ref aviso);   // (12/12/2026, a Parte C, lote 3: as ações 160–239)
                else if (acao >= 100) AcaoDoLote2(acao, n, quem, ref aviso);   // (11/12/2026, a Parte C, lote 2: as ações 100–159)
                else if (acao <= 9 || acao == 51 || acao == 80 || acao == 81) AcaoDoC1(acao, n, quem, ref aviso);
                else
                {
                    AcaoDosLugaresPerigo(acao, n, quem, ref aviso);
                    AcaoDosLugaresSaque(acao, n, quem, ref aviso);
                    AcaoDosLugaresPecas(acao, n, quem, ref aviso);
                    AcaoDosLugaresFazenda(acao, n, quem, ref aviso);
                    AcaoDosLugaresChao(acao, n, quem, ref aviso);
                    AcaoDosLugaresFazendas(acao, n, quem, ref aviso);
                    if (aviso == null) aviso = $"A ação {acao} ainda não existe (o módulo dela não entrou).";
                }
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                aviso = $"A ação {acao} deu erro: {e.Message}";
            }
            if (aviso != null) AvisoDoTesteRpc(aviso, RpcTarget.Single(parametros.Receive.SenderClientId, RpcTargetUse.Temp));
            Debug.Log($"[F1 Lugares] ação {acao} (n {n}): {aviso ?? "sem aviso"}");
        }

        partial void AcaoDosLugaresPerigo(byte acao, int n, JogadorRede quem, ref string aviso);    // C2a
        partial void AcaoDosLugaresSaque(byte acao, int n, JogadorRede quem, ref string aviso);     // C2b
        partial void AcaoDosLugaresPecas(byte acao, int n, JogadorRede quem, ref string aviso);     // C2c
        partial void AcaoDosLugaresFazenda(byte acao, int n, JogadorRede quem, ref string aviso);   // C3
        partial void AcaoDosLugaresChao(byte acao, int n, JogadorRede quem, ref string aviso);      // C4
        partial void AcaoDosLugaresFazendas(byte acao, int n, JogadorRede quem, ref string aviso);  // C5

        // as linhas de cada módulo no resumo do painel (um partial por módulo: um partial void só aceita uma implementação)
        partial void LinhasDosLugaresPerigo(StringBuilder sb);    // C2a
        partial void LinhasDosLugaresSaque(StringBuilder sb);     // C2b
        partial void LinhasDosLugaresPecas(StringBuilder sb);     // C2c
        partial void LinhasDosLugaresFazenda(StringBuilder sb);   // C3
        partial void LinhasDosLugaresChao(StringBuilder sb);      // C4
        partial void LinhasDosLugaresFazendas(StringBuilder sb);  // C5

        // os botões de cada módulo, abaixo dos do C1 (o molde das seções da aba Refúgio)
        partial void SecaoDosLugaresPerigo(float u, float x, float w, ref float y);    // C2a
        partial void SecaoDosLugaresSaque(float u, float x, float w, ref float y);     // C2b
        partial void SecaoDosLugaresPecas(float u, float x, float w, ref float y);     // C2c
        partial void SecaoDosLugaresFazenda(float u, float x, float w, ref float y);   // C3
        partial void SecaoDosLugaresChao(float u, float x, float w, ref float y);      // C4
        partial void SecaoDosLugaresFazendas(float u, float x, float w, ref float y);  // C5

        /// <summary>A ação 51 (C4): o ponto do mapa está dentro de um pátio novo (sai das somas). Sem o C4, nenhum.</summary>
        partial void PontoNoPatioDosLugares(Vector2 noMapa, ref bool dentro);

        void AcaoDoC1(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            var sdm = SobreviventesDoMundo.Instancia;
            var aqui = quem != null ? OrigemDeLakewood.NoMapa(new Vector2(quem.transform.position.x, quem.transform.position.z)) : Vector2.zero;
            switch (acao)
            {
                case 0:
                    aviso = ListarORegistro(chao);
                    break;
                case 1:
                {
                    var l = LugarMaisPerto(chao, aqui, out _);
                    if (l == null) { aviso = "Nenhum lugar no registro."; break; }
                    if (sdm == null || !sdm.LugaresAplicados) { aviso = $"A lista dos estados ainda está vazia (a Parte C {RegrasDaParteC.PorQue})."; break; }
                    var novo = (EstadoDoLugar)Mathf.Clamp(n, 0, 6);
                    aviso = sdm.MudarOEstado(l.Indice, novo) ? $"{l.NomeNaTela}: {SobreviventesDoMundo.EstadoDe(l.Indice)}." : $"{l.NomeNaTela}: não mudou.";
                    break;
                }
                case 2:
                {
                    var l = LugarMaisPerto(chao, aqui, out _);
                    if (l == null) { aviso = "Nenhum lugar no registro."; break; }
                    var r = RefugioDoMundo.Instancia;
                    if (r == null) { aviso = "Sem o refúgio (a Parte B) nesta partida."; break; }
                    string chave = $"P:{l.Nome}";
                    bool sabia = r.Sabe(chave);
                    var pos = OrigemDeLakewood.NoMundo(new Vector3(l.Centro.x, chao.Altura(l.Centro.x, l.Centro.y), l.Centro.y));
                    r.MarcarDescoberta(chave, pos, l.NomeNaTela, out bool marcou);
                    aviso = $"{l.NomeNaTela}: {(sabia ? "já era descoberto" : "descoberto")} (a chave {chave}){(marcou ? ", com a marca no mapa" : "")}.";
                    break;
                }
                case 3:
                {
                    var s = Salvar.Salvamento.Instancia;
                    if (s == null || sdm == null) { aviso = "Sem o salvamento nesta partida."; break; }
                    bool salvou = s.Salvar("F1 Lugares");
                    var atual = Salvar.Salvamento.Atual;
                    string noSave = atual != null ? $"no save: {atual.lugaresDaParteC?.Count ?? 0} lugares, {atual.caixasReviradas?.Count ?? 0} caixas, versaoDaParteC {atual.versaoDaParteC}" : "sem save";
                    aviso = $"{(salvou ? "Salvo" : "Não salvou")}; {noSave}; {sdm.ConferirAIdaEAVolta()}.";
                    break;
                }
                case 4:
                    aviso = GravarOLoteDeProva(quem);
                    break;
                case 5:
#if UNITY_EDITOR
                    PlayerPrefs.DeleteKey(ChaveDoLoteDeProva);
                    PlayerPrefs.Save();
                    aviso = "A chave do lote de prova apagada (o lote desta partida continua até parar o Play).";
#else
                    aviso = "O lote de prova é só do Editor.";
#endif
                    break;
                case 6:
                {
                    var l = LugaresDaParteC.LoteDeProva;
                    if (l == null) { aviso = "Sem o lote de prova neste Play (ação 4, parar o Play e dar Play)."; break; }
                    var ponto = l.MeioDaFrente + l.Frente * 10f;
                    if (IrNoMapaDosLugares(ponto, l.meio, ref aviso))
                        aviso = $"Na frente do lote de prova, em ({l.meio.x:F0}; {l.meio.y:F0}), o índice {(chao != null ? chao.TodosOsLotes.IndexOf(l) : -1)}.";
                    break;
                }
                case 7:
                    aviso = ResumoDosAvisosDaIdentidade();
                    break;
                case 8:
                    aviso = NpcsDaRegua(n, quem);
                    break;
                case 9:
                    aviso = OcosDaRegua(n, quem);
                    break;
                case 51:
                    aviso = SomasDasAlturas(chao);
                    break;
                case 80:
                case 81:
                {
                    var c = CicloDoDia.Instancia;
                    if (c == null) { aviso = "Sem o relógio do mundo."; break; }
                    float h = CicloDoDia.Hora;
                    int d = CicloDoDia.Dia;
                    if (acao == 80) { n = Mathf.Clamp(n, 0, 23); if (h >= n) d++; h = n; }
                    else d += Mathf.Clamp(n, 0, 60);
                    c.Definir(h, d);
                    aviso = $"Agora: dia {d}, {h:00.0} h.";
                    break;
                }
                default:
                    aviso = $"A ação {acao} não existe.";
                    break;
            }
        }

        // a ação 0: o registro inteiro no log (o nome, o tipo, o centro, o setor, o estado, o desenho, o estado da fazenda, os
        // lotes, a unidade, ativo)
        static string ListarORegistro(ChaoDeLakewood chao)
        {
            if (chao == null) return "Sem o Lakewood nesta cena.";
            var sb = new StringBuilder();
            sb.Append($"[Lugares] O registro: {chao.Lugares.Count} lugares (TodosOsLotes: {chao.LotesDoAsset} do asset + {chao.TodosOsLotes.Count - chao.LotesDoAsset} em código):");
            foreach (var l in chao.Lugares)
            {
                sb.Append($"\n  {l.Indice}. {l.Nome} ({l.NomeNaTela}), {l.Tipo}, centro ({l.Centro.x:F0}; {l.Centro.y:F0}), ");
                sb.Append($"setor {chao.Mapa.NomeDoSetorEm(l.Centro.x, l.Centro.y)}, estado {SobreviventesDoMundo.EstadoDe(l.Indice)}, ");
                sb.Append($"{l.Desenho}, {l.EstadoDaFazenda}, lotes [{string.Join(", ", l.Lotes ?? new int[0])}], unidade {l.Unidade}, ");
                sb.Append($"caixa {l.MeiaCaixa.x * 2f:F0} × {l.MeiaCaixa.y * 2f:F0} m (raio {l.Raio:F0}), ativo {(l.Ativo ? "sim" : "não")}");
                if (l.Milharal.width > 0f) sb.Append($", milharal {l.Milharal.width:F0} × {l.Milharal.height:F0} m");
            }
            Debug.Log(sb.ToString());
            return $"{chao.Lugares.Count} lugares no log.";
        }

        // ------------------------------------------------------------------ o lote de prova (as ações 4 a 6)

        /// <summary>A chave do PlayerPrefs do lote de prova ("x;z;giro", no mapa). Lida e apagada no Awake do LakewoodNaCena.</summary>
        public const string ChaveDoLoteDeProva = "ZCC.LoteDeProva";

        // o lote de prova 21 m à frente do jogador, com a frente virada para ele (vale no próximo Play, uma vez)
        string GravarOLoteDeProva(JogadorRede quem)
        {
#if UNITY_EDITOR
            if (quem == null) return "Sem o jogador.";
            var p = OrigemDeLakewood.NoMapa(new Vector2(quem.transform.position.x, quem.transform.position.z));
            var f = new Vector2(quem.transform.forward.x, quem.transform.forward.z);
            if (f.sqrMagnitude < 1e-4f) f = Vector2.up;
            f.Normalize();
            var meio = p + f * (34f * 0.5f + 8f);   // (o fundo do lote de prova, LakewoodNaCena.PorOLoteDeProva: 34 m desde o T1)
            float giro = LoteDoMapa.GiroPara(-f);
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            PlayerPrefs.SetString(ChaveDoLoteDeProva, string.Format(ci, "{0:0.##};{1:0.##};{2:0.##}", meio.x, meio.y, giro));
            PlayerPrefs.Save();
            return $"O lote de prova gravado em ({meio.x:F0}; {meio.y:F0}), giro {giro:F0}: vale no PRÓXIMO Play (pare e dê Play), uma vez.";
#else
            return "O lote de prova é só do Editor.";
#endif
        }

        /// <summary>
        /// No anfitrião, para os módulos da aba: leva o jogador do anfitrião ao ponto do mapa, olhando para o outro ponto. Falso
        /// (com o aviso) se quem pediu não for o jogador do anfitrião ou se não houver o Lakewood.
        /// </summary>
        bool IrNoMapaDosLugares(Vector2 noMapa, Vector2 olharPara, ref string aviso)
        {
            if (!IsOwner)
            {
                aviso = "O teleporte da aba Lugares só vale para o jogador do anfitrião.";
                return false;
            }
            var lw = Lakewood;
            if (lw == null || lw.ChaoNoMapa == null)
            {
                aviso = "Sem o Lakewood nesta cena.";
                return false;
            }
            var chao = lw.ChaoNoMapa;
            float h = chao.Altura(noMapa.x, noMapa.y);
            if (chao.Agua(noMapa.x, noMapa.y, out float nivel)) h = Mathf.Max(h, nivel);
            var dir = olharPara - noMapa;
            float yaw = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg : transform.eulerAngles.y;
            var passageiro = GetComponent<PassageiroDoCarro>();
            if (passageiro != null) passageiro.Soltar();
            Movimento.Teleportar(OrigemDeLakewood.NoMundo(new Vector3(noMapa.x, h + 0.3f, noMapa.y)), yaw);
            return true;
        }

        // ------------------------------------------------------------------ a ação 7: os avisos "NetworkVariable is written to…"

        // desde o começo do Play (o log é ouvido desde o SubsystemRegistration, antes de qualquer NPC nascer): o total e, de cada
        // aviso, a primeira linha da pilha que é do jogo (o arquivo que sobrou)
        static readonly Dictionary<string, int> _avisosDaIdentidade = new Dictionary<string, int>();
        static int _totalDosAvisosDaIdentidade;
        const string TextoDoAvisoDaIdentidade = "NetworkVariable is written to, but doesn't know its NetworkBehaviour yet";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OuvirOsAvisosDaIdentidade()
        {
            Application.logMessageReceived -= AoLogarUmAviso;
            _avisosDaIdentidade.Clear();
            _totalDosAvisosDaIdentidade = 0;
            Application.logMessageReceived += AoLogarUmAviso;
        }

        static void AoLogarUmAviso(string texto, string pilha, LogType tipo)
        {
            // (a revisão do C1: Ordinal; o StartsWith sem ele compara pela cultura, em todo log do jogo)
            if (tipo != LogType.Warning || texto == null || !texto.StartsWith(TextoDoAvisoDaIdentidade, System.StringComparison.Ordinal)) return;
            _totalDosAvisosDaIdentidade++;
            string onde = "(sem a pilha)";
            if (!string.IsNullOrEmpty(pilha))
                foreach (var linha in pilha.Split('\n'))
                    if (linha.Contains("Assets/") || linha.Contains("Assets\\"))
                    {
                        onde = linha.Trim();
                        break;
                    }
            _avisosDaIdentidade.TryGetValue(onde, out int n);
            _avisosDaIdentidade[onde] = n + 1;
        }

        static string ResumoDosAvisosDaIdentidade()
        {
            if (_totalDosAvisosDaIdentidade == 0) return "0 avisos \"NetworkVariable is written to…\" desde o começo do Play.";
            var sb = new StringBuilder($"{_totalDosAvisosDaIdentidade} avisos \"NetworkVariable is written to…\" desde o começo do Play:");
            foreach (var kv in _avisosDaIdentidade) sb.Append($"\n  {kv.Value} × {kv.Key}");
            Debug.LogWarning("[F1 Lugares] " + sb);
            return $"{_totalDosAvisosDaIdentidade} avisos da Identidade (os arquivos no log).";
        }

        // ------------------------------------------------------------------ as ações 8 e 9: a calibragem da régua (T0b)

        readonly List<Sobrevivente> _npcsDaRegua = new List<Sobrevivente>();
        GrupoDeSobreviventes _grupoDaRegua;

        // n NPCs parados em volta do jogador (o grupo 11000, aliados, com a pistola de sucata, sem andar); 0 tira os de teste
        string NpcsDaRegua(int n, JogadorRede quem)
        {
            _npcsDaRegua.RemoveAll(s => s == null || !s.IsSpawned);
            if (n <= 0)
            {
                int tirados = 0;
                foreach (var s in _npcsDaRegua.ToArray())
                {
                    var no = s.GetComponent<NetworkObject>();
                    if (no != null && no.IsSpawned) { no.Despawn(true); tirados++; }
                }
                _npcsDaRegua.Clear();
                if (_grupoDaRegua != null) _grupoDaRegua.membros.Clear();
                return $"{tirados} NPCs de teste tirados.";
            }
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || sdm.prefab == null || quem == null) return "Sem o prefab dos sobreviventes nesta partida.";
            n = Mathf.Clamp(n, 1, 30);
            if (_grupoDaRegua == null) _grupoDaRegua = new GrupoDeSobreviventes { cidade = -1, aliado = true };
            var c = quem.transform.position;
            int postos = 0;
            for (int t = 0; t < n * 4 && postos < n; t++)
            {
                int i = _npcsDaRegua.Count;
                int anel = i / 8;
                float ang = (i % 8) * 45f + anel * 22.5f + t * 7f;
                float raio = 5f + anel * 2.5f;
                var tentativa = c + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * raio;
                if (!NavMesh.SamplePosition(tentativa, out var hit, 2f, NavMesh.AllAreas)) continue;
                var p = hit.position;
                var para = c - p;
                para.y = 0f;
                float giro = para.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(para).eulerAngles.y : 0f;
                var go = Instantiate(sdm.prefab, p, Quaternion.Euler(0f, giro, 0f));
                var sob = go.GetComponent<Sobrevivente>();
                var no = go.GetComponent<NetworkObject>();
                if (sob == null || no == null)
                {
                    Destroy(go);
                    return "O prefab sem o Sobrevivente.";
                }
                var arma = SobreviventesDoMundo.ArmaDoCivil(Combat.TipoDeArma.Pistola);
                sob.Preparar(new IdentidadeDoSobrevivente
                {
                    semente = 1100000 + i * 7919, arma = arma, roupa = 3, grupo = GruposDaParteC.TesteDaRegua,
                    papel = PapelDoSobrevivente.Busca, indice = (byte)i, branca = Loot.Item.Nada,
                });
                sob.grupo = _grupoDaRegua;
                sob.nome = $"Régua {i + 1}";
                sob.posto = p;
                sob.giroDoPosto = giro;
                SobreviventesDoMundo.Encher(sob, arma);
                no.Spawn(true);
                _grupoDaRegua.membros.Add(sob);
                _npcsDaRegua.Add(sob);
                postos++;
            }
            _grupoDaRegua.quantos = _npcsDaRegua.Count;
            return $"{postos} NPCs parados aqui (o grupo {GruposDaParteC.TesteDaRegua}); {_npcsDaRegua.Count} de teste no mundo, {Sobrevivente.Todos.Count} NPCs ao todo.";
        }

        // n Ocos de 25 a 60 m, fora da vista (fora de um cone de 140° à frente do jogador); 0 recolhe todos os zumbis
        static string OcosDaRegua(int n, JogadorRede quem)
        {
            var zm = ZombieManager.Instancia;
            if (zm == null) return "Sem o ZombieManager nesta cena.";
            if (n <= 0)
            {
                zm.RecolherTodos();
                return "Todos os zumbis recolhidos.";
            }
            if (quem == null) return "Sem o jogador.";
            n = Mathf.Clamp(n, 1, 120);
            var c = quem.transform.position;
            var frente = quem.transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward;
            frente.Normalize();
            var chao = Lakewood != null ? Lakewood.ChaoNoMundo : null;
            int postos = 0;
            for (int t = 0; t < n * 10 && postos < n; t++)
            {
                var dir = Quaternion.Euler(0f, Random.Range(70f, 290f), 0f) * frente;
                var p = c + dir * Random.Range(25f, 60f);
                p.y = chao != null ? chao.Altura(p.x, p.z) : c.y;
                var para = c - p;
                para.y = 0f;
                float giro = para.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(para).eulerAngles.y : 0f;
                if (zm.CriarUm(p, giro, false)) postos++;
            }
            return $"{postos} Ocos de 25 a 60 m, fora da vista; {zm.Quantos} zumbis no mundo.";
        }

        // ------------------------------------------------------------------ a ação 51: as 3 somas das alturas (a base do C4)

        // 1) 2.000 pontos ao longo das estradas (de 6 em 6 m, pela ordem do Chao.Estradas); 2) o bunker e 40 pontos do pátio
        // dele; 3) o meio de cada LoteNoChao. Os pontos dentro de um pátio novo (o C4) saem das somas; a lista de cada ponto vai
        // para um arquivo (no Editor, Logs/ do projeto), com a coluna do pátio, para o T4 comparar ponto a ponto
        string SomasDasAlturas(ChaoDeLakewood chao)
        {
            if (chao == null) return "Sem o Lakewood nesta cena.";
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var arquivo = new StringBuilder("grupo\tindice\tx\tz\taltura\tpatio\n");
            var relogio = new System.Diagnostics.Stopwatch();
            int chamadas = 0;
            float Medir(Vector2 p)
            {
                relogio.Start();
                float h = chao.Altura(p.x, p.y);
                relogio.Stop();
                chamadas++;
                return h;
            }
            double Somar(string grupo, List<Vector2> pontos, out int usados)
            {
                double soma = 0;
                usados = 0;
                for (int i = 0; i < pontos.Count; i++)
                {
                    bool patio = false;
                    PontoNoPatioDosLugares(pontos[i], ref patio);
                    float h = Medir(pontos[i]);
                    arquivo.Append(string.Format(ci, "{0}\t{1}\t{2:0.###}\t{3:0.###}\t{4:0.####}\t{5}\n", grupo, i, pontos[i].x, pontos[i].y, h, patio ? 1 : 0));
                    if (patio) continue;
                    soma += h;
                    usados++;
                }
                return soma;
            }
            // 1) as estradas
            var estradas = new List<Vector2>(2000);
            foreach (var e in chao.Estradas)
            {
                if (e.Pontos == null || e.Pontos.Length < 2) continue;
                float falta = 0f;
                for (int s = 1; s < e.Pontos.Length && estradas.Count < 2000; s++)
                {
                    var a = e.Pontos[s - 1];
                    var b = e.Pontos[s];
                    float len = Vector2.Distance(a, b);
                    float t = falta;
                    while (t <= len && estradas.Count < 2000)
                    {
                        estradas.Add(len > 1e-4f ? Vector2.Lerp(a, b, t / len) : a);
                        t += 6f;
                    }
                    falta = t - len;
                }
                if (estradas.Count >= 2000) break;
            }
            // 2) o bunker: o meio da pegada e 40 pontos do pátio (8 × 5)
            var bunker = new List<Vector2>(41);
            if (chao.Bunker != null)
            {
                bunker.Add(chao.Bunker.MeioDaPegada);
                var pt = PlantaDeBunker.Patio;
                for (int j = 0; j < 5; j++)
                for (int i = 0; i < 8; i++)
                    bunker.Add(chao.Bunker.NoMapa(Mathf.Lerp(pt.xMin + 1f, pt.xMax - 1f, i / 7f), Mathf.Lerp(pt.yMin + 1f, pt.yMax - 1f, j / 4f)));
            }
            // 3) o meio de cada lote no chão
            var lotes = new List<Vector2>(chao.Lotes.Count);
            foreach (var l in chao.Lotes) lotes.Add(l.Lote.meio);
            double s1 = Somar("estradas", estradas, out int u1);
            double s2 = Somar("bunker", bunker, out int u2);
            double s3 = Somar("lotes", lotes, out int u3);
            double micro = chamadas > 0 ? relogio.Elapsed.TotalMilliseconds * 1000.0 / chamadas : 0.0;
            string caminho = GravarAsAlturas(arquivo.ToString());
            string resumo = string.Format(ci,
                "as estradas: {0} pontos ({1} somados), soma {2:0.###}; o bunker: {3} pontos ({4} somados), soma {5:0.###}; " +
                "os lotes: {6} ({7} somados), soma {8:0.###}; o Altura: {9:0.00} µs por chamada ({10} chamadas); o arquivo: {11}",
                estradas.Count, u1, s1, bunker.Count, u2, s2, lotes.Count, u3, s3, micro, chamadas, caminho ?? "não gravado");
            Debug.Log("[F1 Lugares] As somas das alturas: " + resumo);
            return string.Format(ci, "Somas: estradas {0:0.#}, bunker {1:0.#}, lotes {2:0.#} (no log).", s1, s2, s3);
        }

        static string GravarAsAlturas(string texto)
        {
            try
            {
                string pasta = Application.isEditor
                    ? System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs"))
                    : Application.temporaryCachePath;
                System.IO.Directory.CreateDirectory(pasta);
                string caminho = System.IO.Path.Combine(pasta, $"ParteC_alturas_{System.DateTime.Now:yyyyMMdd_HHmmss}.tsv");
                System.IO.File.WriteAllText(caminho, texto);
                return caminho;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[F1 Lugares] As alturas não foram gravadas: " + e.Message);
                return null;
            }
        }
    }
}
