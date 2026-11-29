using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// O painel de teste dos zumbis (a pedido em 28/10/2026), ao lado do painel do Oco: criar um zumbi na frente (um por
    /// um, normal ou já de pedra), petrificar os de perto, soltar os de pedra, pular para o amanhecer (5h, com o relógio
    /// andando: os zumbis procuram abrigo antes de o sol vir), uma horda de 8 vindo atrás de você (o cerco), ligar e
    /// desligar o povoamento do mundo gerado, os rastejantes em todos os carros abandonados (em vez de 1 em 10) e um
    /// rastejante agora no carro mais perto (a etapa 5). O dia e a noite são os botões "Sempre de
    /// dia" e "Sempre de noite" do topo do F1 (a pedra só sobe de dia, no sol; as estátuas se soltam de 30 a 60 s depois
    /// de escurecer). Os pedidos vão para o anfitrião.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        Rect PainelDosZumbis(float u, Rect aoLado)
        {
            var area = new Rect(aoLado.xMax + 8 * u, aoLado.y, 250 * u, 454 * u);   // (440 + as 14 da linha do sol, 26/11/2026)
            var antes = GUI.color;
            GUI.color = new Color(0.08f, 0.08f, 0.075f, 0.92f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = new Color(0.72f, 0.58f, 0.2f, 0.9f);
            GUI.DrawTexture(new Rect(area.x, area.y, area.width, 2 * u), Texture2D.whiteTexture);
            GUI.color = antes;

            float x = area.x + 12 * u, w = area.width - 24 * u, y = area.y + 8 * u;
            GUI.Label(new Rect(x, y, w, 22 * u), "ZUMBIS (TESTE)", _titulo);
            y += 24 * u;
            var zm = ZombieManager.Instancia;
            string sol = zm == null ? "sem zumbis nesta cena" : zm.EDia ? "dia: o sol petrifica"
                : zm.Amanhecendo ? "amanhecendo: procuram abrigo" : "noite: as estátuas se soltam";
            // (26/11/2026, a pedido do Pedro: os textos cortados pela metade) a caixa com 3 linhas: "amanhecendo: procuram
            // abrigo" quebra a primeira, e a contagem de pé e de pedra saía cortada embaixo (eram 36, para 2). (26/11/2026, a
            // revisão dos textos cortados: 52, não 50; 3 linhas de 13 com o padding passam um pouco de 50; o botão continua no 54)
            GUI.Label(new Rect(x, y, w, 52 * u), $"{CicloDoDia.Relogio()} · {sol}\nde pé: {(zm != null ? zm.Vivos : 0)} · de pedra: {(zm != null ? zm.DePedra : 0)}", _texto);
            y += 54 * u;
            // (em pares, lado a lado, para caber o painel da trilha embaixo)
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Criar 1 zumbi", _botao))
            {
                CriarZumbiNaFrenteRpc(false);
                Avisar("Um zumbi 5 m à frente.");
            }
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Criar 1 de pedra", _botao))
            {
                CriarZumbiNaFrenteRpc(true);
                Avisar("Um zumbi de pedra 5 m à frente.");
            }
            y += 30 * u;
            // os especiais (01/11/2026): um na sua frente
            float terco = (w - 12 * u) / 3f;
            if (GUI.Button(new Rect(x, y, terco, 26 * u), "Corredor", _botao))
            {
                CriarEspecialRpc(TipoDeZumbi.Corredor);
                Avisar("Um Corredor 6 m à frente: frágil e muito rápido.");
            }
            if (GUI.Button(new Rect(x + terco + 6 * u, y, terco, 26 * u), "Long", _botao))
            {
                CriarEspecialRpc(TipoDeZumbi.Long);
                Avisar("Um Long 18 m à frente: fica longe e cospe a gosma. A lanterna nele, de perto, o petrifica.");
            }
            // (26/11/2026: a letra menor nos nomes que passam do botão, aqui e na fúria, no rastejante e no alarme)
            if (GUI.Button(new Rect(x + 2f * (terco + 6 * u), y, terco, 26 * u), "Brutamonte", BotaoQueCabe("Brutamonte", terco)))
            {
                CriarEspecialRpc(TipoDeZumbi.Brutamonte);
                Avisar("O Brutamonte brota da terra 9 m à frente. O ponto fraco é o olho nas costas, aberto.");
            }
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Petrificar (30 m)", _botao))
            {
                PedraRpc(true);
                Avisar("Os zumbis até 30 m viraram pedra.");
            }
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Soltar as pedras", _botao))
            {
                PedraRpc(false);
                Avisar("As estátuas se soltaram (no sol, a pedra volta a subir).");
            }
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Amanhecer (5h)", _botao))
            {
                AmanhecerRpc();
                Avisar("5h, com o relógio andando: os zumbis procuram abrigo; o sol petrifica a partir das ~6h30 (1 hora = 1 minuto).");
            }
            // a fúria do Brutamonte agora (05/11/2026: o golpe no chão; para testar e para gravar os vídeos)
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Fúria do Brutamonte", BotaoQueCabe("Fúria do Brutamonte", meio)))
            {
                FuriaDoBrutamonteRpc();
                Avisar("O Brutamonte mais perto (até 40 m) vira para você e bate no chão com os dois punhos, três vezes, onde está.");
            }
            y += 30 * u;
            // (29/11/2026, a etapa 2 do Mixamo) o salto do Brutamonte agora, para testar sem esperar o sorteio
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Salto do Brutamonte", BotaoQueCabe("Salto do Brutamonte", meio)))
            {
                SaltoDoBrutamonteRpc();
                Avisar("O Brutamonte mais perto (até 40 m) salta em você (até 12 m na sua direção) e cai com o golpe no chão.");
            }
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, w, 26 * u), "Horda de 8 vindo atrás de mim", _botao))
            {
                HordaRpc(8);
                Avisar("8 zumbis a 14 m à frente, vindo atrás de você (eles cercam).");
            }
            y += 30 * u;
            // a etapa 5: o mundo povoado e os rastejantes embaixo dos carros
            bool povoar = zm == null || zm.PovoarOMundo.Value, todos = zm != null && zm.RastejanteEmTodos.Value;
            if (GUI.Button(new Rect(x, y, w, 26 * u), povoar ? "Povoar o mundo: LIGADO" : "Povoar o mundo: DESLIGADO", _botao))
            {
                PovoarRpc(!povoar);
                Avisar(!povoar ? "O mundo volta a se povoar em volta (de 22 a 52 m)." : "Nenhuma célula nova se povoa (os que já estão ficam).");
            }
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, w, 26 * u), todos ? "Rastejantes: em TODOS os carros" : "Rastejantes: 1 em cada 10 carros", _botao))
            {
                RastejantesRpc(!todos);
                Avisar(!todos ? "Todo carro abandonado tem um rastejante: abra o capô, ponha o macaco ou tire uma roda."
                              : "Volta ao normal: um em cada 10 carros.");
            }
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Rastejante no carro", BotaoQueCabe("Rastejante no carro", meio)))
            {
                RastejanteAgoraRpc();
                Avisar("Sai um rastejante de baixo do carro abandonado mais perto (até 25 m).");
            }
            // o equilíbrio sem uma perna (31/10/2026): arranca uma perna do zumbi de pé mais perto
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Tirar 1 perna", _botao))
            {
                TirarUmaPernaRpc();
                Avisar("O zumbi de pé mais perto (até 25 m) perde uma perna: cai na hora ou cambaleia, e no chão tenta levantar ou rasteja.");
            }
            y += 30 * u;
            // o alarme dos carros (a pedido em 29/10/2026): em todos, para testar o tiro, o capô e o pneu; ou já tocando
            var pecas = Vehicles.PecasDosCarrosDoMundo.Instancia;
            bool alarmeEmTodos = pecas != null && pecas.IsSpawned && pecas.AlarmeEmTodos.Value;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), alarmeEmTodos ? "Alarme: TODOS" : "Alarme: 1 em 10", _botao))
            {
                AlarmesRpc(!alarmeEmTodos);
                Avisar(!alarmeEmTodos ? "Todo carro abandonado tem alarme: tiro nele, abrir o capô ou trocar o pneu dispara (40 s, ou até tirar a bateria)."
                                      : "Volta ao normal: um em cada 10 carros tem alarme.");
            }
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Alarme no + perto", BotaoQueCabe("Alarme no + perto", meio)))
            {
                AlarmeAgoraRpc();
                Avisar("O alarme do carro abandonado mais perto (até 25 m) dispara agora.");
            }
            y += 30 * u;
            // a etapa 6: quantos nascem, de dia e à noite (o padrão: ×2 e ×3), e povoar tudo de novo para ver
            for (int i = 0; i < 2; i++)
            {
                bool dia = i == 0;
                float atual = zm == null ? (dia ? 2f : 3f) : dia ? zm.DensidadeDeDia.Value : zm.DensidadeDeNoite.Value;
                if (GUI.Button(new Rect(x, y, w, 26 * u), $"Zumbis {(dia ? "de dia" : "à noite")}: ×{atual:0.#}", _botao))
                {
                    float proxima = ProximaDensidade(atual);
                    DensidadeRpc(dia, proxima);
                    Avisar($"{(dia ? "De dia" : "À noite")}, ×{proxima:0.#} (o padrão é ×{(dia ? 2 : 3)}). Vale para o que se povoar daqui em diante; \"Repovoar em volta\" refaz o de perto.");
                }
                y += 30 * u;
            }
            if (GUI.Button(new Rect(x, y, w, 26 * u), "Repovoar em volta agora", _botao))
            {
                RepovoarRpc();
                Avisar("Os de pé (menos quem está atrás de alguém) somem, e tudo em volta se povoa de novo, a partir de 22 m.");
            }
            return area;
        }

        [Rpc(SendTo.Server)]
        void CriarZumbiNaFrenteRpc(bool dePedra, RpcParams parametros = default)
        {
            if (!Aceita(parametros) || ZombieManager.Instancia == null) return;
            Vector3 frente = transform.forward;
            frente.y = 0f;
            frente.Normalize();
            // olhando para o jogador
            ZombieManager.Instancia.CriarUm(transform.position + frente * 5f, Quaternion.LookRotation(-frente).eulerAngles.y, dePedra);
        }

        // o amanhecer: 5h com o relógio andando (o sol petrifica a partir do meio do amanhecer, ~6h30)
        [Rpc(SendTo.Server)]
        void AmanhecerRpc(RpcParams parametros = default)
        {
            if (!Aceita(parametros) || CicloDoDia.Instancia == null) return;
            CicloDoDia.Instancia.SempreDeDia(false);
            CicloDoDia.Instancia.SempreDeNoite(false);
            CicloDoDia.MudarHora(5f);
        }

        // a horda: nasce junta 14 m à frente e já vem atrás do jogador (o cerco os espalha em volta)
        [Rpc(SendTo.Server)]
        void HordaRpc(byte quantos, RpcParams parametros = default)
        {
            if (!Aceita(parametros) || ZombieManager.Instancia == null) return;
            Vector3 frente = transform.forward;
            frente.y = 0f;
            frente.Normalize();
            ZombieManager.Instancia.CriarHordaPerseguindo(GetComponent<Player.JogadorRede>(), transform.position + frente * 14f, quantos);
        }

        [Rpc(SendTo.Server)]
        void CriarEspecialRpc(TipoDeZumbi tipo, RpcParams parametros = default)
        {
            if (Aceita(parametros) && ZombieManager.Instancia != null) ZombieManager.Instancia.CriarEspecialPerto(tipo, transform.position, transform.forward);
        }

        // a fúria do Brutamonte mais perto (até 40 m), onde ele está, virado para quem pediu
        [Rpc(SendTo.Server)]
        void FuriaDoBrutamonteRpc(RpcParams parametros = default)
        {
            var zm = ZombieManager.Instancia;
            if (!Aceita(parametros) || zm == null) return;
            Zumbi melhor = null;
            float menor = 40f * 40f;
            foreach (var z in zm.Ativos)
            {
                if (z == null || z.Morto || z.tipo != TipoDeZumbi.Brutamonte) continue;
                float d = (z.transform.position - transform.position).sqrMagnitude;
                if (d < menor) { menor = d; melhor = z; }
            }
            if (melhor != null) melhor.FuriaAgora(transform.position);
        }

        // (29/11/2026) o salto do Brutamonte mais perto (até 40 m) em quem pediu
        [Rpc(SendTo.Server)]
        void SaltoDoBrutamonteRpc(RpcParams parametros = default)
        {
            var zm = ZombieManager.Instancia;
            if (!Aceita(parametros) || zm == null) return;
            Zumbi melhor = null;
            float menor = 40f * 40f;
            foreach (var z in zm.Ativos)
            {
                if (z == null || z.Morto || z.tipo != TipoDeZumbi.Brutamonte) continue;
                float d = (z.transform.position - transform.position).sqrMagnitude;
                if (d < menor) { menor = d; melhor = z; }
            }
            if (melhor == null) Debug.Log("[Brutamonte] Nenhum Brutamonte a até 40 m para o salto.");
            else if (!melhor.SaltarAgora(transform.position)) Debug.Log("[Brutamonte] O salto não deu (brotando, sem o estado no controlador ou uma parede no caminho).");
        }

        // arranca a coxa (a perna inteira) de um lado sorteado do zumbi de pé, com as duas pernas, mais perto (até 25 m)
        [Rpc(SendTo.Server)]
        void TirarUmaPernaRpc(RpcParams parametros = default)
        {
            var zm = ZombieManager.Instancia;
            if (!Aceita(parametros) || zm == null) return;
            Zumbi melhor = null;
            float menor = 25f * 25f;
            foreach (var z in zm.Ativos)
            {
                if (z == null || z.Morto || z.Petrificado || z.Pernas != 0) continue;
                float d = (z.transform.position - transform.position).sqrMagnitude;
                if (d < menor) { menor = d; melhor = z; }
            }
            if (melhor == null) return;
            var membro = Random.value < 0.5f ? Membro.CoxaE : Membro.CoxaD;
            ZombieManager.Acertar(melhor.Id, melhor.Geracao, RegiaoDoCorpo.Perna, membro, zm.ajustes.vidaDoMembro,
                                  melhor.transform.position + Vector3.up * 0.5f, false, GetComponent<Player.JogadorRede>());
        }

        [Rpc(SendTo.Server)]
        void PovoarRpc(bool ligado, RpcParams parametros = default)
        {
            if (Aceita(parametros) && ZombieManager.Instancia != null) ZombieManager.Instancia.PovoarOMundo.Value = ligado;
        }

        [Rpc(SendTo.Server)]
        void RastejantesRpc(bool emTodos, RpcParams parametros = default)
        {
            if (Aceita(parametros) && ZombieManager.Instancia != null) ZombieManager.Instancia.RastejanteEmTodos.Value = emTodos;
        }

        // a roda de densidades do F1
        static readonly float[] Densidades = { 0.5f, 1f, 1.5f, 2f, 3f, 4f };

        static float ProximaDensidade(float atual)
        {
            foreach (float d in Densidades)
                if (d > atual + 0.01f) return d;
            return Densidades[0];
        }

        [Rpc(SendTo.Server)]
        void DensidadeRpc(bool dia, float densidade, RpcParams parametros = default)
        {
            var zm = ZombieManager.Instancia;
            if (!Aceita(parametros) || zm == null) return;
            densidade = Mathf.Clamp(densidade, 0.25f, 6f);
            if (dia) zm.DensidadeDeDia.Value = densidade;
            else zm.DensidadeDeNoite.Value = densidade;
        }

        [Rpc(SendTo.Server)]
        void RepovoarRpc(RpcParams parametros = default)
        {
            if (Aceita(parametros) && ZombieManager.Instancia != null) ZombieManager.Instancia.RepovoarEmVolta();
        }

        [Rpc(SendTo.Server)]
        void RastejanteAgoraRpc(RpcParams parametros = default)
        {
            if (Aceita(parametros) && ZombieManager.Instancia != null)
                ZombieManager.Instancia.RastejanteNoCarroMaisPerto(GetComponent<Player.JogadorRede>());
        }

        [Rpc(SendTo.Server)]
        void AlarmesRpc(bool emTodos, RpcParams parametros = default)
        {
            if (Aceita(parametros) && Vehicles.PecasDosCarrosDoMundo.Instancia != null) Vehicles.PecasDosCarrosDoMundo.Instancia.AlarmeEmTodosOsCarros(emTodos);
        }

        [Rpc(SendTo.Server)]
        void AlarmeAgoraRpc(RpcParams parametros = default)
        {
            if (Aceita(parametros) && Vehicles.PecasDosCarrosDoMundo.Instancia != null) Vehicles.PecasDosCarrosDoMundo.Instancia.DispararOMaisPerto(transform.position);
        }

        [Rpc(SendTo.Server)]
        void PedraRpc(bool petrificar, RpcParams parametros = default)
        {
            if (!Aceita(parametros) || ZombieManager.Instancia == null) return;
            if (petrificar) ZombieManager.Instancia.PetrificarPerto(transform.position, 30f);
            else ZombieManager.Instancia.SoltarTodos();
        }
    }
}
