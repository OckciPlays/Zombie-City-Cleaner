using System.Text;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A seção "RECRUTADOS" da aba Refúgio do F1 (10/12/2026, a Parte B do Docs/32: a etapa 8, RefugioDoMundo.Fichas.cs): uma
    /// linha por ficha (o nome, o estado, o trabalho e a fome/cansaço/vida em números; até 8 e "... +N") e as ações 60 a 71:
    /// criar 3 recrutados, passar horas sem mexer no relógio, trocar o trabalho de todos, a volta e a saída na hora, a morte
    /// garantida, a fome zerada, ir ao refúgio, um guarda e os invasores. Os pedidos vão ao anfitrião pelo TesteDoRefugioRpc; o
    /// teleporte roda aqui mesmo, no dono.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        string _resumoDosRecrutados;
        float _resumoDosRecrutadosEm = -1f;
        readonly GUIContent _conteudoDosRecrutados = new GUIContent();

        partial void SecaoDosRecrutados(float u, float x, float w, ref float y)
        {
            GUI.Label(new Rect(x, y, w, 22 * u), "RECRUTADOS", _titulo);
            y += 26 * u;
            // o resumo, refeito no máximo a cada meio segundo (o OnGUI roda várias vezes por quadro)
            if (_resumoDosRecrutados == null || Time.unscaledTime - _resumoDosRecrutadosEm > 0.5f)
            {
                _resumoDosRecrutados = ResumoDosRecrutados();
                _resumoDosRecrutadosEm = Time.unscaledTime;
            }
            _conteudoDosRecrutados.text = _resumoDosRecrutados;
            float alto = Mathf.Max(40 * u, _texto.CalcHeight(_conteudoDosRecrutados, w));
            GUI.Label(new Rect(x, y, w, alto), _conteudoDosRecrutados, _texto);
            y += alto + 4 * u;

            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            BotaoDosRecrutados(x, y, meio, u, "Criar 3 recrutados", 60);
            BotaoDosRecrutados(x2, y, meio, u, "Passar 1 h", 61);
            y += 30 * u;
            BotaoDosRecrutados(x, y, meio, u, "Passar 12 h", 62);
            BotaoDosRecrutados(x2, y, meio, u, "Todos coletores", 63);
            y += 30 * u;
            BotaoDosRecrutados(x, y, meio, u, "Todos exploradores", 64);
            BotaoDosRecrutados(x2, y, meio, u, "Voltam agora", 65);
            y += 30 * u;
            BotaoDosRecrutados(x, y, meio, u, "Morte garantida na volta", 66);
            BotaoDosRecrutados(x2, y, meio, u, "Fome 0 em todos", 67);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir ao refúgio", BotaoQueCabe("Ir ao refúgio", meio))) IrAoRefugioDosRecrutados();
            BotaoDosRecrutados(x2, y, meio, u, "Saem agora", 69);
            y += 30 * u;
            BotaoDosRecrutados(x, y, meio, u, "Um guarda", 70);
            BotaoDosRecrutados(x2, y, meio, u, "Invasores", 71);
            y += 34 * u;
        }

        void BotaoDosRecrutados(float x, float y, float largura, float u, string texto, byte acao)
        {
            if (GUI.Button(new Rect(x, y, largura, 26 * u), texto, BotaoQueCabe(texto, largura))) TesteDoRefugioRpc(acao, 0);
        }

        // o resumo (em qualquer máquina: as fichas chegam a todos pela rede)
        static string ResumoDosRecrutados()
        {
            var r = RefugioDoMundo.Instancia;
            var mundo = SobreviventesDoMundo.Instancia;
            var fichas = mundo != null && mundo.IsSpawned ? mundo.Fichas : null;
            if (r == null || fichas == null) return "Sem o refúgio neste mundo.";
            if (fichas.Count == 0) return $"Nenhuma ficha (vagas {r.Ocupadas}/{r.Vagas}).";
            var sb = new StringBuilder();
            sb.Append($"Fichas: {fichas.Count} (vagas {r.Ocupadas}/{r.Vagas})");
            if (mundo.IsServer) sb.Append($"; corpos no mundo: {r.CorposNoMundo}; lugares descobertos: {r.LugaresDescobertos}");
            if (RefugioDoMundo.MorteGarantida && mundo.IsServer) sb.Append("; a próxima volta morre");
            int mostradas = 0;
            for (int i = 0; i < fichas.Count; i++)
            {
                if (mostradas >= 8) break;
                var f = fichas[i];
                sb.Append('\n').Append(f.id).Append(' ').Append(NomesDosNpcs.Nome(f.semente, f.mulher != 0)).Append(" | ")
                  .Append(EstadoNoF1((EstadoDoRecrutado)f.estado));
                if (f.estado == (byte)EstadoDoRecrutado.Indo || f.estado == (byte)EstadoDoRecrutado.Fora)
                    sb.Append(" até ").Append(((Mathf.FloorToInt(f.voltaEm) % 24) + 24) % 24).Append(" h");
                sb.Append(" | ").Append(TrabalhoNoF1((TrabalhoDoRecrutado)f.trabalho))
                  .Append(" | fome ").Append(f.fome).Append(", cansaço ").Append(f.cansaco).Append(", vida ").Append(f.vida);
                mostradas++;
            }
            if (fichas.Count > mostradas) sb.Append("\n... +").Append(fichas.Count - mostradas);
            return sb.ToString();
        }

        static string EstadoNoF1(EstadoDoRecrutado e) => e switch
        {
            EstadoDoRecrutado.Indo => "a caminho",
            EstadoDoRecrutado.NaBase => "na base",
            EstadoDoRecrutado.Fora => "fora",
            _ => "morto",
        };

        static string TrabalhoNoF1(TrabalhoDoRecrutado t) => t switch
        {
            TrabalhoDoRecrutado.Coletor => "coletor",
            TrabalhoDoRecrutado.Explorador => "explorador",
            TrabalhoDoRecrutado.Guarda => "guarda",
            _ => "descanso",
        };

        // 68: no dono, o teleporte a 10 m do núcleo do refúgio (de frente para ele); o anfitrião só registra
        void IrAoRefugioDosRecrutados()
        {
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n))
            {
                Avisar("Sem núcleo da base: monte um primeiro");
                return;
            }
            var movimento = GetComponent<MovimentoPrimeiraPessoa>();
            if (movimento == null)
            {
                Avisar("Sem o movimento do jogador");
                return;
            }
            var frente = Quaternion.Euler(0f, n.giro, 0f) * Vector3.forward;
            var ponto = n.pos + frente * 10f;
            if (Physics.Raycast(ponto + Vector3.up * 5f, Vector3.down, out var chao, 20f, ~0, QueryTriggerInteraction.Ignore)) ponto = chao.point;
            movimento.Teleportar(ponto + Vector3.up * 0.05f, Quaternion.LookRotation(-frente).eulerAngles.y);
            TesteDoRefugioRpc(68, 0);
        }

        // no anfitrião (do TesteDoRefugioRpc): as ações 60 a 79 dos recrutados
        partial void TesteDosRecrutados(byte acao, int n, ulong quem, ref string aviso)
        {
            var r = RefugioDoMundo.Instancia;
            var mundo = SobreviventesDoMundo.Instancia;
            var fichas = mundo != null && mundo.IsSpawned ? mundo.Fichas : null;
            if (r == null || fichas == null) { aviso = "Sem o refúgio neste mundo"; return; }
            switch (acao)
            {
                case 60:
                {
                    if (!ConstrucoesNoMundo.NucleoDoRefugio(out _)) { aviso = "Sem núcleo da base: monte um primeiro"; return; }
                    int criadas = r.CriarRecrutadosDeTeste(3);
                    aviso = $"{criadas} recrutados criados na base (vagas {r.Ocupadas}/{r.Vagas})";
                    break;
                }
                case 61:
                case 62:
                {
                    int horas = acao == 61 ? 1 : 12;
                    r.PassarHoras(horas);
                    aviso = $"{horas} {(horas == 1 ? "hora passou" : "horas passaram")} para os recrutados (o relógio não mudou)";
                    break;
                }
                case 63:
                case 64:
                {
                    var trabalho = acao == 63 ? TrabalhoDoRecrutado.Coletor : TrabalhoDoRecrutado.Explorador;
                    int trocadas = 0;
                    for (int k = 0; k < fichas.Count; k++)
                    {
                        var f = fichas[k];
                        // (quem está fora só muda depois de voltar)
                        if (f.estado == (byte)EstadoDoRecrutado.Morto || f.estado == (byte)EstadoDoRecrutado.Fora || f.trabalho == (byte)trabalho) continue;
                        f.trabalho = (byte)trabalho;
                        fichas[k] = f;
                        trocadas++;
                    }
                    aviso = $"{trocadas} fichas agora são {(acao == 63 ? "coletoras" : "exploradoras")}";
                    break;
                }
                case 65:
                {
                    int voltam = r.VoltarAgora();
                    aviso = voltam == 0 ? "Ninguém fora" : $"{voltam} voltaram agora";
                    break;
                }
                case 66:
                    RefugioDoMundo.MorteGarantida = true;
                    aviso = "A próxima volta de coleta ou de exploração morre";
                    break;
                case 67:
                {
                    int zeradas = r.ZerarAFome();
                    aviso = $"A fome de {zeradas} fichas foi a 0";
                    break;
                }
                case 68:
                    aviso = ConstrucoesNoMundo.NucleoDoRefugio(out var nucleo) ? $"No refúgio (o núcleo em {nucleo.pos:F0})" : "Sem núcleo da base";
                    break;
                case 69:
                {
                    int saem = r.SairAgora();
                    aviso = saem == 0 ? "Nenhum coletor ou explorador na base" : $"{saem} saíram agora";
                    break;
                }
                case 70:
                {
                    int k = -1;
                    for (int i = 0; i < fichas.Count && k < 0; i++)
                        if (fichas[i].estado == (byte)EstadoDoRecrutado.NaBase) k = i;
                    if (k < 0) { aviso = "Nenhuma ficha na base"; return; }
                    var f = fichas[k];
                    r.MudarOTrabalho(f.id, TrabalhoDoRecrutado.Guarda);
                    aviso = $"{NomesDosNpcs.Nome(f.semente, f.mulher != 0)} agora é guarda";
                    break;
                }
                case 71:
                    aviso = r.PorInvasores(transform.position);
                    break;
                default:
                    aviso = $"Ação {acao} desconhecida";
                    break;
            }
        }
    }
}
