using UnityEngine;
using ZombieCityCleaner.Network;
using ZombieCityCleaner.Salvar;

namespace ZombieCityCleaner.UI
{
    // O Novo jogo no Lakewood (12/11/2026, a pedido: "vamos ajustar para que o lakewood seja o mapa que aparece no jogo
    // normal, vamos deixar desligado a parte de selecionar os NPCs já que não temos bunker por enquanto"). Na cena Lakewood,
    // o menu é o do jogo (o título, o vídeo e a trilha do menu: o MenuPrincipal), e o "Iniciar novo jogo" abre esta tela, no
    // estilo da do mundo sorteado (MenuOnline.NovoJogo.cs):
    //  - à esquerda, o MUNDO (o mapa é um só: o Condado de Lakewood, sem o nome, o tamanho e a semente) e os MORADORES DO
    //    BUNKER, desligados (as cartas, a TelaDosMoradores, continuam no código: voltam quando o bunker vier para o Lakewood);
    //  - à direita, o PERSONAGEM (desde 10/12/2026, um dos salvos do modo escolhido ou um novo) e o JOGAR COM AMIGOS;
    //  - embaixo, o voltar, o erro da conexão e o "Criar o mundo", que hospeda direto (pelo Relay ou na rede local).
    // Desde 12/11/2026 (a parte 8 do "O jogo do mundo sorteado no Lakewood"), o jogo novo salva sozinho (a cada 5 minutos e
    // ao sair) e entra no Continuar do menu principal, que no Lakewood mostra só os jogos dele (com o personagem salvo).
    // Desde 25/11/2026 (o save do Dia 0), ele salva também no Dia 0 e na fuga, e o Continuar volta neles.
    public partial class MenuOnline
    {
        void TelaDoNovoJogoNoLakewood()
        {
            Quadro();
            EstilosNovos();
            Retangulo(new Rect(0, 0, Screen.width, Screen.height), Cores.Escuro);
            bool conectando = _sessao.Atual == SessaoOnline.Estado.Conectando;
            GUI.enabled = !conectando;
            GUI.Label(R(40, 16, 700, 50), "NOVO JOGO", _eTitulo);
            // (10/12/2026, a etapa 1 do Docs/32, a pedido do Pedro: "não dá para escolher os jogadores que criamos
            // anteriormente") o personagem volta a ser escolhido no painel, entre os do modo de jogo escolhido; antes, era
            // sempre um novo
            bool sobrevivencia = _jogoNovo == ModoDeJogo.Sobrevivencia;

            // à esquerda: o mundo e o modo de jogo
            const float L = 40, LW = 590, cx = L + 14, cw = LW - 28;
            Caixa(L, 78, LW, 340, "MUNDO");
            GUI.Label(R(cx, 112, cw, 30), "Condado de Lakewood", _eMundo);
            GUI.Label(R(cx, 144, cw, 22), "12 × 10 km em volta do reservatório da hidrelétrica", _eDetalheDoMundo);
            // (10/12/2026) o modo de jogo: a campanha (o D0, as missões, o bunker) ou a sobrevivência (só o mapa)
            Sub(cx, 176, cw, "MODO DE JOGO");
            float hw = (cw - 10) / 2f;
            if (Escolha(cx, 196, hw, 54, "CAMPANHA", "o Dia 0, as missões e o bunker", !sobrevivencia)) _jogoNovo = ModoDeJogo.Campanha;
            if (Escolha(cx + hw + 10, 196, hw, 54, "SOBREVIVÊNCIA", "só o mapa e o que você achar", sobrevivencia)) _jogoNovo = ModoDeJogo.Sobrevivencia;
            sobrevivencia = _jogoNovo == ModoDeJogo.Sobrevivencia;
            if (sobrevivencia)
                GUI.Label(R(cx, 262, cw, 84), "Sem o Dia 0 e sem missões: vocês só andam pelo mapa e sobrevivem. O bunker da comunidade " +
                                               "está trancado, e os carros e as motos estão em lugares do mapa, esperando quem os ache.", _eDica);
            else
            {
                // o Dia 0 (22/11/2026, a etapa 4 do Docs/23): o começo na casa da família, na Woodcreek de antes
                bool d0 = World.MundoDeLakewood.ComecarPeloDiaZero;
                GUI.Label(R(cx, 262, cw, 64), d0
                    ? "Você começa no Dia 0: na casa da família, na Woodcreek de antes do apocalipse, com o jornal na TV, $ 1.000 e as " +
                      "lojas abertas. As compras vão para a caçamba da caminhonete."
                    : "Você começa no bunker da comunidade, cavado na encosta do lago, na ponta da Woodcreek, a vila do nordeste, com " +
                      "os carros e as motos na garagem.", _eDica);
                if (Botao(cx, 330, 300, 30, d0 ? "COMEÇAR PELO DIA 0: SIM" : "COMEÇAR PELO DIA 0: NÃO")) World.MundoDeLakewood.ComecarPeloDiaZero = !d0;
            }
            // (25/11/2026, o save do Dia 0: antes, "o Dia 0 não é salvo")
            GUI.Label(R(cx, 370, cw, 40), sobrevivencia ? "O jogo salva sozinho a cada 5 minutos e ao sair da partida, e volta pelo Continuar."
                : "O jogo salva sozinho a cada 5 minutos e ao sair da partida, também no Dia 0 e na fuga, e volta pelo Continuar.", _eDica);

            // à esquerda: o bunker (22/11/2026, a etapa 2 do Docs/23: a comunidade do bunker já vem sorteada, sem as cartas)
            if (sobrevivencia)
            {
                Caixa(L, 430, LW, 160, "O BUNKER", "TRANCADO");
                GUI.Label(R(cx, 468, cw, 96), "A porta do bunker da beira do lago está trancada por dentro. Ninguém responde. O refúgio de " +
                                               "vocês vai ser o que vocês construírem.", _eDica);
            }
            else
            {
                Caixa(L, 430, LW, 160, "MORADORES DO BUNKER", "A COMUNIDADE");
                GUI.Label(R(cx, 468, cw, 96), "O bunker não é de vocês: é de uma comunidade, com o líder que o construiu, um major " +
                                               "do Exército e uns seis sobreviventes. Vocês chegam como a nova equipe de exploradores.", _eDica);
            }

            // à direita: o personagem (os do modo escolhido e o novo) e os amigos
            PainelDoPersonagem(650, 78, 590, 206);
            PainelDosAmigos(650, 296, 590, 294, true);

            // embaixo: o voltar, o erro e o criar (direto, sem a tela das cartas)
            if (Botao(40, 644, 150, 44, "‹  VOLTAR")) Voltar();
            Erro();
            if (BotaoVermelho(880, 630, 360, 64, conectando ? "CONECTANDO..." : _redeLocal ? "CRIAR LOCAL" : "CRIAR O MUNDO", !conectando))
                ComecarNoLakewood();
            GUI.enabled = true;
        }

        // hospeda o Lakewood: um personagem novo (a tela de criar abre ao entrar) e um jogo salvo novo (12/11/2026, a parte 8:
        // ele salva sozinho a cada 5 minutos e ao sair, e entra no Continuar depois do primeiro salvamento)
        void ComecarNoLakewood()
        {
            AplicarAEscolha();   // (10/12/2026: o escolhido no painel, ou um novo do modo escolhido; antes, sempre um novo)
            Salvamento.Atual = MundoSalvo.NovoNoLakewood(ModoDeSalvar.Automatico, _jogoNovo);
            if (_redeLocal) _sessao.HospedarLocal();
            else _sessao.Hospedar();
        }
    }
}
