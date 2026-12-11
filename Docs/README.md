# Zombie City Cleaner: documentação

Jogo de sobrevivência online (até 4 jogadores, cada um é um membro da família) numa cidade infestada de zumbis. É low-poly, com cores sólidas e o clima sombrio do Silent Hill: neblina pesada de dia e noites escuras com luz de poste. É feito na Unity 6 (URP), com a arte no Blender.

Esta pasta explica o que o jogo vai ser, o que já está pronto e como trabalhar no projeto.

| Arquivo | O que tem |
|---|---|
| [01 – Visão do jogo](01-Visao-do-Jogo.md) | o conceito completo, as decisões já tomadas, a direção de arte e a paleta |
| [02 – Plano da demo](02-Plano-da-Demo.md) | a demo em partes (0 a 9), o que está feito e o que falta, e as fases depois dela |
| [03 – Histórico](03-Historico.md) | o que foi feito em cada parte, com os commits, as mudanças de rumo e as medições |
| [04 – Arquitetura](04-Arquitetura.md) | como o projeto Unity está organizado: a cena, os sistemas, a rede, os zumbis, as armas e os scripts de montagem |
| [05 – Arte e pipeline](05-Arte-e-Pipeline.md) | os modelos do Blender (feitos por script) e como eles chegam na Unity |
| [06 – Como colaborar](06-Como-Colaborar.md) | o git, as regras do projeto, como testar (inclusive online) e o checklist antes do commit |
| [07 – Ideias do modo história](07-Ideias-do-Modo-Historia.md) | as ideias para depois da demo (Dia 0, escolhas e finais, o carro, a floresta e os dois acampamentos), divididas em frentes de trabalho |
| [08 – Vídeos de divulgação](08-Videos-de-Divulgacao.md) | os vídeos curtos do Instagram: o roteiro do primeiro, as tomadas em partes e como gravar pela cena `Video.unity` |
| [Arte](Arte/README.md) | a cópia das notas da pasta de arte: o `CLAUDE.md` de lá (as convenções de cada modelo do Blender) e os planos da demo, do mapa, da mobília, do mapa fixo, das roupas e do personagem |
| [09 – O que mudou de 29 a 31/10](09-Novidades-29-a-31-10.md) | para o Gustavo: as armas novas, as armas brancas, a vida em 100, o saque e a fabricação, e o zumbi sem uma perna |
| [10 – Os zumbis especiais](10-Zumbis-Especiais.md) | o Brutamonte, o Long e o Corredor (os números, as animações, como testar), a lanterna com pilhas e as luzes maiores da fogueira e da tocha |
| [11 – O desgaste do carro e a gasolina](11-Desgaste-do-Carro.md) | os pneus que gastam e furam (um problema por vez), a vela, o radiador, as batidas, a gasolina e o galão; como testar pelo F1 |
| [12 – O Dia 0](12-Dia-Zero.md) | o começo do jogo novo: a introdução na TV, a rua normal com os NPCs (os 5 doentes), as lojas e os 1.000 dólares, a porta do abrigo e os 5 anos depois; o F1 do Dia 0 |
| [13 – Os sobreviventes e os acampamentos](13-Sobreviventes-e-Acampamentos.md) | os grupos de busca armados nas cidades (como aparecem, como lutam, o tiro na cabeça, a mochila de quem morre, a tela do saque) e os acampamentos (a casa fortificada, os guardas, a zona segura, os comerciantes, os preços, o estoque, a hostilidade) e o carro quebrado na estrada (os dois trocando o pneu, a desconfiança, a ajuda com os zumbis chegando, o pagamento); o F1 "Gente" |
| [15 – Os ajustes da primeira partida](15-Ajustes-da-Primeira-Partida.md) | o que mudou depois da primeira partida com os amigos (03/11/2026): os bugs (o jogo fechando no acampamento, o "globo", as armas do Dia 0, a janela), os civis de arma branca e com menos saque, os militares e a base provisória, a tela de morte com o botão de renascer, as roupas na mochila, o fogo amigo, o minimapa, os pings e as anotações; o que fica para a próxima fase |
| [18 – A árvore de habilidades, o lago e a oficina](18-Habilidades.md) | o XP das ações e os pontos livres (06/11/2026): as 45 habilidades, a aba HABILIDADES (K), a ligação direta como a ponta do Ladrão; nadar, o fôlego e o afogamento; o caiaque de dois lugares; a pesca; o machado cortando árvores; a mesa de oficina e as receitas novas; o outono do lago |
| [17 – A mente](17-A-Mente.md) | a sanidade (06/11/2026): o que abala e o que acalma, o monitor cardíaco no lugar da barra da vida e o cérebro no HUD; os efeitos, o sono, o calmante e o vício vêm nas etapas 2 e 3 |
| [16 – O corpo e os ferimentos](16-Corpo-e-Ferimentos.md) | o sistema de vida novo (05/11/2026): a vida que não volta sozinha, as 6 partes do corpo, as feridas que sangram, a queda com a entorse e as fraturas, a tala, o kit médico e as bandagens, e o saque ajustado |
| [14 – O save](14-Save.md) | as três formas de salvar, o personagem de cada um (que vai para qualquer mundo), o mundo de quem hospeda, a lista do Continuar e o dinheiro do Dia 0 que agora fica |

A referência técnica mais detalhada é o [`CLAUDE.md`](../CLAUDE.md) da raiz do repositório. Ele é escrito para o assistente de IA que trabalha no projeto, mas é um texto comum, em português, e descreve cada sistema em detalhe. Esta pasta é o resumo para gente.

## Estado atual (24/10/2026)

- **Feito:** as Partes 0 a 6, a Parte 8 (a arte final, que veio antes da 7 a pedido), os "ajustes antes da Parte 7" (tiro novo, 4 modelos de zumbi com ragdoll, 4 armas e o suporte de armas no bunker), a ambientação da cidade e, a pedido, as armas rebalanceadas, a sniper com luneta e o desmembramento (branch `feature/armas-sniper`), o bunker maior (o salão alto, 4 quartos, o depósito, o painel de armas, a porta que isola o som e os interruptores) e o começo do saque: o inventário, a comida e a água pelas casas, a fome e a sede, os passos e o menu de opções. Por último, a mochila em grade (TAB) com a barra de 3 atalhos e o menu do desenvolvedor (F1), esperando o teste do usuário. Fora do jogo, a base da cena dos vídeos de divulgação (veja o [08](08-Videos-de-Divulgacao.md)).
- **Próximo:** o resto da Parte 7 (o saque nos móveis, a munição, dormir e salvar). Depois, a Parte 9 (o fechamento da demo).
- **O que dá para fazer hoje:**
  - hospedar uma partida (pelo Relay da Unity, com código, ou em rede local) e jogar com até 4 pessoas;
  - nascer no bunker embaixo da casa da família e sair para a cidade (5 casas e um prédio de 4 andares, onde dá para entrar);
  - viver o ciclo de dia e noite (um dia inteiro leva 24 minutos);
  - enfrentar 1.000 zumbis que vagam, percebem, perseguem, atacam e desistem;
  - usar 5 armas (pistola, rifle, submetralhadora, espingarda e sniper com luneta), pegas no painel de armas do bunker, e arrancar braços e pernas dos zumbis;
  - guardar armas, latas de comida e garrafas de água numa mochila em grade (cada coisa ocupa o seu espaço), com 3 atalhos para a mão, achar comida e água nas casas e no prédio e comer e beber, porque a fome e a sede apertam.

## Começando

1. **Instale:**
   - a Unity **6000.6.5f1** pelo Unity Hub (a mesma versão evita reimportar tudo);
   - o Git com o **Git LFS**. Os modelos, texturas e sons vão pelo LFS (veja o `.gitattributes`).
2. **Clone a branch da demo:**

   ```bash
   git lfs install
   git clone https://github.com/OckciPlays/Zombie-City-Cleaner.git
   cd Zombie-City-Cleaner
   git checkout feature/demo-cidade
   ```

3. **Abra a pasta no Unity Hub.** A primeira abertura importa tudo e demora alguns minutos.
4. **Abra a cena** `Assets/_Game/Scenes/Demo_Cidade.unity` (a única da build) e dê Play.
5. **No menu do jogo:**
   - "Hospedar local" joga sem internet (IP direto, porta 7777);
   - "Hospedar partida" cria a partida pelo Relay e mostra um código; quem vai entrar digita o código e clica em "Entrar".
   - O Relay usa os serviços da Unity do projeto ("Zombie City Cleaner" na Unity Cloud). Se der erro de serviços na sua máquina, peça para ser adicionado ao projeto na Unity Cloud e, enquanto isso, use o modo local.

## Controles

| Tecla | Ação |
|---|---|
| W A S D | andar |
| Shift | correr |
| Espaço | pular |
| Mouse | olhar |
| Botão esquerdo | atirar (o rifle e a submetralhadora atiram com o botão apertado); com comida ou água na mão, comer ou beber; com a mão vazia, socar |
| Botão direito | mirar (aproxima a câmera); de mãos livres, o zoom ajuda a pôr a mira na gaveta ou na porta certa |
| R | recarregar (a espingarda põe um cartucho por vez) |
| Roda do mouse | andar pelas opções da lista do E (no controle, as setas esquerda e direita); montando uma construção, girar o fantasma |
| 1, 2, 3 | escolher um atalho (um vazio deixa a mão vazia, com os punhos em guarda); a roda não troca mais a arma |
| X | guardar as armas (as mãos livres); o X de novo volta à de antes |
| G | largar o que está na mão (no chão, ou na mesa para onde a mira aponta) |
| TAB | a mochila: arrastar para mover, para um atalho ou para fora (larga); segurando um item, R gira ele; clique mostra os detalhes; G larga o escolhido; arrastar o boneco gira ele. TAB, ESC ou o X fecham |
| F1 | menu do desenvolvedor (só no Editor e nas builds de desenvolvimento): criar itens, contar, criar e matar zumbis |
| F | lanterna |
| E | usar a opção escolhida na lista do E. Cada coisa com interação por perto tem uma bolinha; a da mira (ou, sem nada na mira, a mais perto à frente) abre a lista dela, e a roda escolhe a opção. "E - …" é um toque; "Segure E - …" pede segurar, com a barra (revistar o corpo, barricar a porta, desmontar) |
| ESC | menu (o mundo continua rodando, é online), com as opções: volume, limite de FPS e mostrar o FPS |

Controle (gamepad) também funciona: as ações estão em `Assets/InputSystem_Actions.inputactions`.

**Teclas de teste:**

- **F3:** no anfitrião, os zumbis por nível de LOD e o tráfego de rede; num cliente, as cópias de zumbis que ele recebe;
- **F9** (só no anfitrião): o benchmark dos zumbis (troca a população por 50, 100, 250 e 500 e mede);
- **Page Up / Page Down** (só no anfitrião): avança ou volta 1 hora do dia.
