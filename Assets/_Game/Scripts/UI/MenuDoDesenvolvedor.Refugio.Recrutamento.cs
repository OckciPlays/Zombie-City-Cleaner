using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A seção "RECRUTAMENTO" da aba Refúgio do F1 (10/12/2026, a Parte B do Docs/32: a etapa 6, RefugioDoMundo.cs): o
    /// resumo (as vagas ocupadas, os candidatos por estado e a chance forçada) e as ações 40 a 46: o carro ajudado aqui, a
    /// chance forçada (100%, 0% ou a normal), esquecer as recusas, abrir uma vaga, convidar o mais perto (um botão por
    /// argumento), vencer a espera e mostrar o refúgio. Os pedidos vão ao anfitrião pelo TesteDoRefugioRpc; o teleporte do
    /// carro roda aqui mesmo, no dono (as cenas dos carros chegam a todos pela rede).
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        string _resumoDoRecrutamento;
        float _resumoDoRecrutamentoEm = -1f;
        readonly GUIContent _conteudoDoRecrutamento = new GUIContent();
        // a chance forçada que esta máquina pediu por último (a de verdade é do anfitrião: o static só vale lá)
        int _chanceDoTesteDoRecrutamento = -1;

        partial void SecaoDoRecrutamento(float u, float x, float w, ref float y)
        {
            GUI.Label(new Rect(x, y, w, 22 * u), "RECRUTAMENTO", _titulo);
            y += 26 * u;
            // o resumo, refeito no máximo a cada meio segundo (o OnGUI roda várias vezes por quadro)
            if (_resumoDoRecrutamento == null || Time.unscaledTime - _resumoDoRecrutamentoEm > 0.5f)
            {
                if (IsServer) _chanceDoTesteDoRecrutamento = RefugioDoMundo.ChanceForcada;
                _resumoDoRecrutamento = ResumoDoRecrutamento(_chanceDoTesteDoRecrutamento);
                _resumoDoRecrutamentoEm = Time.unscaledTime;
            }
            _conteudoDoRecrutamento.text = _resumoDoRecrutamento;
            float alto = Mathf.Max(40 * u, _texto.CalcHeight(_conteudoDoRecrutamento, w));
            GUI.Label(new Rect(x, y, w, alto), _conteudoDoRecrutamento, _texto);
            y += alto + 4 * u;

            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Carro ajudado aqui", BotaoQueCabe("Carro ajudado aqui", meio))) IrAoCarroDoRecrutamento();
            // 41: o botão mostra a próxima (100% → 0% → normal); o n leva o valor, para o anfitrião não depender da ordem
            int proxima = _chanceDoTesteDoRecrutamento < 0 ? 100 : _chanceDoTesteDoRecrutamento >= 100 ? 0 : -1;
            string chance = proxima < 0 ? "Chance: normal" : $"Chance: {proxima}%";
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), chance, BotaoQueCabe(chance, meio)))
            {
                _chanceDoTesteDoRecrutamento = proxima;
                TesteDoRefugioRpc(41, proxima);
            }
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Esquecer as recusas", BotaoQueCabe("Esquecer as recusas", meio))) TesteDoRefugioRpc(42, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Abrir uma vaga", BotaoQueCabe("Abrir uma vaga", meio))) TesteDoRefugioRpc(43, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Vencer a espera", BotaoQueCabe("Vencer a espera", meio))) TesteDoRefugioRpc(45, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Mostrar o refúgio", BotaoQueCabe("Mostrar o refúgio", meio))) TesteDoRefugioRpc(46, 0);
            y += 30 * u;
            // 44: convidar o mais perto (a até 20 m), sem a conversa: um botão por argumento
            GUI.Label(new Rect(x, y, w, 20 * u), "Convidar o mais perto (20 m):", _texto);
            y += 22 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Segurança", _botao)) TesteDoRefugioRpc(44, (int)ArgumentoDoRecrutamento.Seguranca);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Comida", _botao)) TesteDoRefugioRpc(44, (int)ArgumentoDoRecrutamento.Comida);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Amizade", _botao)) TesteDoRefugioRpc(44, (int)ArgumentoDoRecrutamento.Amizade);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Presente", _botao)) TesteDoRefugioRpc(44, (int)ArgumentoDoRecrutamento.Presente);
            y += 34 * u;
        }

        // o resumo (em qualquer máquina: as fichas e os candidatos chegam a todos pela rede)
        static string ResumoDoRecrutamento(int chanceForcada)
        {
            var r = RefugioDoMundo.Instancia;
            var mundo = SobreviventesDoMundo.Instancia;
            if (r == null || mundo == null || !mundo.IsSpawned || mundo.Candidatos == null) return "Sem o refúgio neste mundo.";
            int recusou = 0, esperando = 0, saiu = 0, perdido = 0;
            var lista = mundo.Candidatos;
            for (int k = 0; k < lista.Count; k++)
                switch ((EstadoDoCandidato)lista[k].estado)
                {
                    case EstadoDoCandidato.Recusou: recusou++; break;
                    case EstadoDoCandidato.Esperando: esperando++; break;
                    case EstadoDoCandidato.Saiu: saiu++; break;
                    case EstadoDoCandidato.Perdido: perdido++; break;
                }
            int nivel = ConstrucoesNoMundo.NivelDoRefugio();
            string vagas = nivel == 0 ? "sem núcleo (0 vagas)" : $"{r.Ocupadas}/{r.Vagas} (núcleo nível {nivel})";
            return $"Vagas: {vagas}\nCandidatos: {recusou} recusaram, {esperando} esperando, {saiu} saíram, {perdido} perdidos"
                   + $"\nChance: {(chanceForcada < 0 ? "normal" : $"forçada {chanceForcada}% (no anfitrião)")}";
        }

        // 40: no dono, o teleporte a 6 m do carro quebrado mais perto (do lado de fora, de frente para ele); o anfitrião
        // põe o carro em Ajudados
        void IrAoCarroDoRecrutamento()
        {
            var carros = CarrosQuebradosDoMundo.Instancia;
            int q = carros != null && carros.IsSpawned ? carros.MaisPerto(transform.position, out _) : -1;
            if (q < 0)
            {
                Avisar("Nenhum carro quebrado neste mundo");
                return;
            }
            TesteDoRefugioRpc(40, q);
            if (!IsServer) TeleportarAoCarroDoRecrutamento(carros, q);   // (no anfitrião, o próprio Rpc teleporta)
        }

        bool TeleportarAoCarroDoRecrutamento(CarrosQuebradosDoMundo carros, int q)
        {
            if (carros == null || !carros.Pose(q, out var carro, out _, out var fora)) return false;
            var movimento = GetComponent<MovimentoPrimeiraPessoa>();
            if (movimento == null) return false;
            if (fora.sqrMagnitude < 0.01f) fora = Vector3.right;
            var ponto = carro + fora * 6f;
            if (Physics.Raycast(ponto + Vector3.up * 5f, Vector3.down, out var chao, 20f, ~0, QueryTriggerInteraction.Ignore)) ponto = chao.point;
            float yaw = Quaternion.LookRotation(-fora).eulerAngles.y;
            movimento.Teleportar(ponto + Vector3.up * 0.05f, yaw);
            Avisar($"A 6 m do carro quebrado {q}");
            return true;
        }

        // no anfitrião (do TesteDoRefugioRpc): as ações 40 a 59 do recrutamento
        partial void TesteDoRecrutamento(byte acao, int n, ulong quem, ref string aviso)
        {
            var r = RefugioDoMundo.Instancia;
            var mundo = SobreviventesDoMundo.Instancia;
            if (r == null || mundo == null || !mundo.IsSpawned) { aviso = "Sem o refúgio neste mundo"; return; }
            var lista = mundo.Candidatos;
            switch (acao)
            {
                case 40:
                {
                    var carros = CarrosQuebradosDoMundo.Instancia;
                    if (carros == null || !carros.IsSpawned) { aviso = "Sem os carros quebrados neste mundo"; return; }
                    int q = n >= 0 && n < carros.Quantos ? n : carros.MaisPerto(transform.position, out _);
                    if (q < 0) { aviso = "Nenhum carro quebrado neste mundo"; return; }
                    carros.DefinirEstado(q, EstadoDoCarroQuebrado.Ajudados);
                    // (o dono no anfitrião, como o harness: o teleporte só vale no dono)
                    if (IsOwner) TeleportarAoCarroDoRecrutamento(carros, q);
                    aviso = $"O carro {q} ficou ajudado (os dois voltam já como amigos)";
                    break;
                }
                case 41:
                    RefugioDoMundo.ChanceForcada = n < 0 ? -1 : Mathf.Clamp(n, 0, 100);
                    aviso = RefugioDoMundo.ChanceForcada < 0 ? "A chance do convite voltou ao normal" : $"A chance do convite agora é {RefugioDoMundo.ChanceForcada}%";
                    break;
                case 42:
                {
                    int tirados = 0;
                    for (int k = lista.Count - 1; k >= 0; k--)
                        if (lista[k].estado == (byte)EstadoDoCandidato.Recusou)
                        {
                            lista.RemoveAt(k);
                            tirados++;
                        }
                    aviso = $"{tirados} recusas esquecidas";
                    break;
                }
                case 43:
                {
                    // (a revisão do fluxo: com o refúgio acima do limite, por exemplo 4/3 depois da ação 60, uma ficha só não abria
                    // vaga e o esperando ficava; agora morrem as fichas vivas, pela ordem, até sobrar uma vaga)
                    var fichas = mundo.Fichas;
                    int mortas = 0;
                    FichaNaRede ficha = default;
                    for (int i = 0; fichas != null && i < fichas.Count && (mortas == 0 || !r.TemVaga); i++)
                    {
                        if (fichas[i].estado == (byte)EstadoDoRecrutado.Morto) continue;
                        ficha = fichas[i];
                        ficha.estado = (byte)EstadoDoRecrutado.Morto;
                        ficha.voltaEm = RegrasDaParteB.HorasAgora;
                        fichas[i] = ficha;
                        mortas++;
                    }
                    if (mortas == 0) { aviso = "Nenhuma ficha viva para abrir a vaga"; return; }
                    aviso = mortas == 1
                        ? $"A ficha {ficha.id} ({NomesDosNpcs.Nome(ficha.semente, ficha.mulher != 0)}) morreu: uma vaga abriu ({r.Ocupadas}/{r.Vagas})"
                        : $"{mortas} fichas morreram até abrir uma vaga ({r.Ocupadas}/{r.Vagas})";
                    break;
                }
                case 44:
                {
                    if (n < 0 || n > (int)ArgumentoDoRecrutamento.Presente) { aviso = "Argumento de 0 a 3"; return; }
                    if (!RegrasDaParteB.Ligada) { aviso = "Agora não dá (desligado: o Dia 0, a fuga ou fora do Lakewood)"; return; }
                    Sobrevivente alvo = null;
                    float menor = 20f * 20f;
                    foreach (var s in Sobrevivente.Todos)
                    {
                        if (s == null || !s.PodeSerConvidado) continue;
                        float d = (s.transform.position - transform.position).sqrMagnitude;
                        if (d > menor) continue;
                        menor = d;
                        alvo = s;
                    }
                    if (alvo == null) { aviso = "Ninguém para convidar a 20 m (o carro ajudado ou a mata amiga)"; return; }
                    string resposta = r.Convidar(alvo, (ArgumentoDoRecrutamento)n, GetComponent<JogadorRede>(), GetComponent<InventarioJogador>());
                    aviso = $"{alvo.Nome}: \"{resposta}\"";
                    break;
                }
                case 45:
                {
                    int vencidos = 0;
                    for (int k = 0; k < lista.Count; k++)
                    {
                        var c = lista[k];
                        if (c.estado != (byte)EstadoDoCandidato.Esperando) continue;
                        c.desde -= 24f * RegrasDaParteB.DiasDeEspera + 0.1f;
                        lista[k] = c;
                        vencidos++;
                    }
                    aviso = vencidos == 0 ? "Ninguém esperando a vaga" : $"{vencidos} esperas vencidas (desistem em até 5 s)";
                    break;
                }
                case 46:
                {
                    int esperando = 0;
                    for (int k = 0; k < lista.Count; k++)
                        if (lista[k].estado == (byte)EstadoDoCandidato.Esperando) esperando++;
                    string onde = r.temRefugio ? $"fixo no núcleo em {r.refugio:F0}" : "ainda não fixado (sem morador)";
                    aviso = $"Refúgio {onde}; nível {ConstrucoesNoMundo.NivelDoRefugio()}; vagas {r.Ocupadas}/{r.Vagas}; {esperando} esperando";
                    break;
                }
                default:
                    aviso = $"Ação {acao} desconhecida";
                    break;
            }
        }
    }
}
