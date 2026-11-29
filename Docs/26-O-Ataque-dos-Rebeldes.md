# O ataque dos rebeldes (a proposta, 28/11/2026)

O pedido do Pedro (28/11/2026):

> Eles podem usar armadilhas que temos (as de latas, fogos, pregos para tentar bolar uma emboscada pra gente após pegarmos
> a caminhonete). Quando terminamos a missão de arrumar a caminhonete, aparecem uns npcs gritando, o capitão já começa a
> falar: "São eles, são eles", e a nossa missão principal muda para: sobreviva ao ataque. Com isso precisamos fugir, eles
> espalham armadilhas de pregos para tentar furar o pneu do carro, que precisamos desviar, também vão atirar na gente.
> Seria interessante a gente começar a programar aqui os npcs dirigindo já, onde poderíamos fazer uma espécie de
> perseguição. O carro deles poderia bater em um brutamonte, onde começaria a brigar com eles, poderia explodir o carro
> deles o brutamonte e encher de zumbi ao redor deles. [...] Nosso quadro quebrou, alguém morreu: a missão é fracassada e
> volta ao último checkpoint (que seria a última missão concluída). Depois disso voltamos ao bunker, contamos tudo o que
> aconteceu com o Gus e ele vê que está ficando mais perigoso o local por ter chance de mais invasões e ele nos explica
> quem são eles: liderados pelo rival (o Cris), uma rebelião que se instalou após a pandemia.

**Onde fica:** `D:\Zombiegame\Zombie-City-Cleaner`, branch `develop`; os caminhos são de `Assets/_Game/Scripts/`.

## O que já existe (e serve)

- **A campanha:** `World/CampanhaDeLakewood.cs` (as fases e os passos), `World/MundoDeLakewood.Missao.cs` (`ComecarAFase`,
  `Concluir`), o caderno das missões (mostra a fase nova sozinho) e o save da fase e do passo.
- **A missão "Retome a Woodcreek":** `World/LakewoodNaCena.Missao.cs`. O conserto da caminhonete fecha o passo 4; hoje
  vêm "Volte ao bunker" e "Conte ao Capitão".
- **O Capitão:** um sobrevivente aliado e imortal, que vai na caçamba (`Sobrevivente.Cacamba.cs`, `.Escolta.cs`) e fala
  com o texto em cima da cabeça (`Sobrevivente.Falar`).
- **Os pneus:** `PneusDoCarro` (furar no tiro, `FurarNoPrego`); o **tapete de pregos já fura os pneus dos carros**
  (`ConstrucoesNoMundo.Armadilhas.cs`, `RodasNosTapetes`); montar uma armadilha pelo código:
  `ConstrucoesNoMundo.ArmadilhasDoFilme.cs`.
- **Os rebeldes:** o jeito de pôr NPCs hostis pelo código (`EmboscadasDoMundo`, `PorOCapitao`), as falas
  (`FalasDosSobreviventes`), o combate, a proteção e a janela.
- **O Brutamonte:** já ataca NPCs (eles são alvos dos zumbis); `ZombieManager.NascerEspecial`, `FuriaAgora`, `Barulho`,
  `CriarHordaPerseguindo`.
- **O estouro do galão** (`ConstrucoesNoMundo.TiroNaCerca.cs`): o fogo no chão, o dano, o clarão e o barulho, preso à
  cerca de fogo.
- **A falha da fuga** (`MundoDeLakewood.Fuga.cs`): a tela, curar e recomeçar. Só serve de modelo (é presa à fuga).

## O que falta

- **NPC dirigindo:** hoje só o jogador dirige (o carro só aceita o comando do dono), e nenhum NPC senta no carro.
- **O carro que explode:** não existe (o carro só perde peças).
- **A batida no Brutamonte:** o carro não colide com os zumbis (a camada 11); a batida tem de ser feita no código.
- **A falha com checkpoint** fora da fuga.
- **As legendas** (a fala do Capitão embaixo da tela): não há um sistema geral.
- **O Gus falando da história** fora do tutorial.
- **Os NPCs jogando armadilha** e atirando nos pneus.

## A missão, como fica

1. **A caminhonete consertada** (o passo 4 de "Retome a Woodcreek"): na rua da casa, gritos. Os rebeldes chegam (a pé,
   do fim da rua, e nos carros). O Capitão: "São eles! São eles!" (legenda embaixo, sem caixa).
2. **A missão principal muda para "Sobreviva ao ataque":** "Fuja para o bunker". O caminho da casa ao bunker (~660 m)
   já está armado: tapetes de pregos na rua, uma barricada pegando fogo e latas de alarme (a emboscada deles).
3. **A perseguição:** dois carros dos rebeldes atrás da caminhonete. O motorista segue o nosso rastro e encosta; os
   outros atiram das janelas (em nós e às vezes nos pneus); quando um passa na frente, joga um tapete de pregos na
   pista, e é preciso desviar.
4. **O Brutamonte:** no meio do caminho, um carro dos rebeldes bate nele. O Brutamonte briga com eles, estoura o carro (a
   explosão, o fogo) e os zumbis vêm pelo barulho, em volta deles. A cena acontece de propósito à vista de quem foge.
5. **A falha:** alguém caído (a vida a zero) ou a caminhonete quebrada (virada, o motor fervido ou dois pneus furados).
   A tela "A MISSÃO FALHOU" e todos voltam ao checkpoint: a caminhonete consertada na casa, todos curados, o Capitão na
   caçamba, os rebeldes, as armadilhas e os zumbis da tentativa recolhidos. O save no meio do ataque volta para lá também.
6. **A chegada ao bunker:** a missão vira "Conte ao Gus". O Gus, na conversa: o lugar está ficando perigoso (podem vir
   mais invasões) e quem são eles, os rebeldes de Cristian ("o Cris"), uma rebelião que se instalou depois da pandemia.
   A conversa fecha a missão (a fase Livre) e põe "Os rebeldes de Cristian" nas ANOTAÇÕES do caderno.

## As etapas

**Etapa 1: a missão nova, as legendas, a falha e o Gus** (sem a perseguição ainda: os rebeldes a pé)
- A fase "Sobreviva ao ataque", depois do conserto, no lugar de "Volte ao bunker" e "Conte ao Capitão" (no fim do enum,
  para os saves de antes continuarem lendo a fase certa).
- As legendas embaixo da tela (sem caixa, a cor forte, como no cinema), para o Capitão e os gritos.
- Os rebeldes chegando a pé na rua da casa, gritando (as falas novas).
- A falha e o checkpoint (a tela, curar, a caminhonete de volta consertada, recolher tudo), também no save.
- O Gus no bunker com a conversa da história, e as ANOTAÇÕES.
- **Teste:** a missão do começo ao fim (consertar, fugir, chegar, conversar); a falha por alguém caído e pela caminhonete;
  salvar e voltar no meio.

**Etapa 2: os NPCs dirigindo** (a maior)
- O motorista NPC no anfitrião: o carro deles passa a aceitar o comando dele (acelerar, virar, frear), seguindo o rastro
  da caminhonete (os pontos por onde ela passou) e as ruas, freando nas curvas, reto quando perde o rastro.
- Os NPCs sentados: o motorista e até três passageiros, no lugar dos bancos (o corpo sentado, pela rede); o carro parado
  ou batido, eles descem e viram o combate a pé de sempre.
- O carro deles é um dos do jogo (a perua e o sedã), com a cor e a lataria dos rebeldes.
- **Teste:** dois carros seguindo a caminhonete pela Woodcreek (as curvas, a distância, as batidas), com fotos.

**Etapa 3: os tiros e as armadilhas na perseguição**
- Os passageiros atiram pela janela (em nós; de vez em quando, nos pneus).
- O carro que passa na frente joga um tapete de pregos na pista.
- A emboscada armada no caminho: os tapetes, a barricada em chamas (o fogo da cerca) e as latas.
- As armadilhas da missão somem no fim (não ficam no save).
- **Teste:** os pneus furando nos pregos e no tiro, desviar dá certo, e a falha com dois pneus furados.

**Etapa 4: o Brutamonte e a explosão**
- A batida feita no código: o carro deles e o Brutamonte (que fica tonto e depois furioso), os rebeldes descendo e
  atirando nele.
- O estouro do galão vira uma explosão geral (o fogo, o dano, o clarão, o barulho), e o carro que explode fica queimado.
- Os zumbis chegando pelo barulho, em volta deles.
- **Teste:** a cena inteira, com fotos de onde a caminhonete passa.

## As decisões para o Pedro (com a minha recomendação)

1. **A falha pela caminhonete:** virada, o motor fervido **ou dois pneus furados** (com um só furado ela anda puxando
   para o lado, e dá para seguir). *Recomendo assim.*
2. **Quantos rebeldes:** 4 a pé na rua da casa e **2 carros com 3 em cada** (o motorista e dois atirando). *Recomendo
   assim; com mais jogadores, um carro a mais.*
3. **O Cristian:** só citado pelo Gus nesta missão (ele aparece na base inimiga, depois). *Recomendo assim.*
4. **O clã rival desde o começo:** no modo história de 16/11, o clã rival parecia amigo até a traição na hidrelétrica.
   Agora os rebeldes do Cristian são inimigos desde o começo. *Recomendo: a traição na hidrelétrica fica para outro grupo
   (ou sai), e os rebeldes são sempre inimigos, como já estava na reputação ("o clã rival sempre inimigo").*
5. **A ordem das etapas:** 1, 2, 3, 4, com uma pausa para testar depois de cada uma. *Recomendo assim.*

## Como conferir (cada etapa)

- No Play pelo MCP, com as fotos e o log dos erros (0 erros), no mundo novo com a missão adiantada até o conserto.
- Os saves "Teste" apagados no fim; o resto devolvido.
- Commit só quando o Pedro pedir.

## O andamento

**Etapa 1: feita e testada no Play (28/11/2026), sem commit.**
- **A fase:** "Sobreviva ao ataque" (`FaseDaCampanha.SobrevivaAoAtaque`, no fim do enum), com 2 submissões: "Fuja dos
  rebeldes: leve a caminhonete e o Capitão até o bunker." e "Conte ao Gus o que aconteceu, no pátio do bunker." O conserto
  da caminhonete fecha a "Retome a Woodcreek" e começa ela; um save antigo em "Volte ao bunker"/"Conte ao Capitão" cai nela.
- **O começo:** os rebeldes do Cristian chegam a pé pela rua da casa (4, mais 1 por jogador a mais), do lado longe do
  bunker, a uns 46–60 m, com as armas de sucata (2 rifles, o resto pistola e submetralhadora). Primeiro o grito deles na
  legenda ("Rebelde: É a caminhonete! Pega eles!", outro a cada tentativa), depois o Capitão ("São eles! São eles! Todo
  mundo na caminhonete, agora!") e, 3,6 s depois, "Pro bunker! Eu cubro a traseira, não parem por nada!".
- **As legendas:** `UI/LegendasNaTela.cs`, sem caixa, o nome em dourado, a fala em branco com a sombra, até duas linhas,
  logo acima do aviso do HUD (140 de baixo, na conta do HUD).
- **A falha:** alguém caído, ou a caminhonete quebrada (sumiu há 3 s, virada há 4 s, o motor fervido, ou dois pneus
  furados/sem roda). A tela "A MISSÃO FALHOU" (`World/AtaqueNaTela.cs`) com o porquê; para quem caiu, a tela de morte com
  "A missão falhou: em instantes, o ataque recomeça na casa da família, sem perder nada" (a mochila não fica no chão).
- **O checkpoint (3,5 s depois):** os rebeldes e os zumbis recolhidos, a caminhonete de novo na entrada da garagem,
  arrumada de fábrica e com 60% no tanque, todos de pé e curados ao lado dela, o Capitão junto. O save no meio do ataque (ou
  a fase começando com a caminhonete longe da casa) também volta para lá.
- **A chegada:** a caminhonete consertada e o Capitão a menos de 45 m do portão do bunker. O Capitão volta ao posto; os
  rebeldes que ficaram para trás saem quando ninguém está a menos de 140 m.
- **O Gus:** espera no pátio a fase inteira (o morador Gus fica fora do bunker nela). "Fomos atacados na casa da família.
  Gente armada, não Ocos." fecha a missão: "os rebeldes do Cristian, o Cris... isso vai trazer mais ataques. De hoje em
  diante, ninguém sai sozinho, e o portão fica vigiado dia e noite." "Quem é esse Cristian?" conta a rebelião depois da
  pandemia. O caderno (ANOTAÇÕES) põe a fase na lista e, na Livre, o aviso sobre os rebeldes do Cristian.
- **Na rede:** a versão 38 (a tentativa, a falha, a legenda e a volta ao checkpoint na `MundoDeLakewood`).
- **Testado (o mundo novo, a missão adiantada até o conserto):** o conserto vira o ataque; as falhas por dois pneus, por
  alguém caído e pelo motor fervido; o checkpoint (as fitas na mochila: 2 → 2); a chegada; a conversa com o Gus fechando
  a fase; a fase começando longe da casa (como no save). 0 erros nas rodadas finais.
- **Para o Pedro julgar:** os rebeldes acertam muito de longe (parado na rua, a vida foi de 73 a 18 em uns 6 s).

**Etapas 2, 3 e 4:** esperando o teste do Pedro na etapa 1.

**Etapa 2: feita e testada no Play (28/11/2026), sem commit.**
- **Os carros:** 3,5 s depois do começo da tentativa, 2 peruas dos rebeldes (3 com mais de um jogador) param na rua da
  casa, do lado longe do bunker, a uns 70–110 m pela estrada do mapa (`PelaRua`, que segue as curvas e os cruzamentos), com
  o motor ligado, a lataria grafite (`Carro.DosRebeldes`) e 3 rebeldes sentados em cada: o motorista (pistola), o do lado
  (rifle) e um atrás (submetralhadora), todas de sucata.
- **Sentados de verdade** (`Sobrevivente.Banco.cs`): presos ao banco em todas as máquinas, com a animação de sentado do
  corpo (o motorista com as mãos no volante), sem a cápsula; ninguém entra no lugar de um NPC.
- **A perseguição:** quando a caminhonete anda 10 m (ou 25 s depois), o Capitão grita "Carros atrás de nós! Pisa fundo!" e
  eles arrancam com o `MotoristaNpc` (o carro aceita os comandos do NPC: `Carro.Npc.cs`): seguem o caminho pela rua e
  depois o rastro da caminhonete, até 68 km/h na reta, freando nas curvas; vendo-a a menos de 25 m, vão direto; guardam
  10 m (o segundo, 19 m); desviam com três raios na frente e dão ré quando presos ou com o alvo para trás.
- **Descendo:** o carro virado, o motorista morto, preso 3 vezes, quebrado, ou parado há 3 s com um jogador a 30 m: a
  turma desce e luta a pé.
- **Desistindo:** a caminhonete a menos de 160 m do portão do bunker, eles freiam e ficam; quem está a mais de 140 m de
  todos sai. No checkpoint, tudo sai e volta ao fim da rua.
- **Testado (4 rodadas, a caminhonete dirigida pelo teste pela rua, com o jogador ao lado e o Capitão na caçamba):** os 2
  carros a 2 m do meio da rua, alcançando a caminhonete (de 96 m até 5–10 m), a 40–67 km/h, sem sair da rua; as duas turmas
  descendo quando ela parou ("parou perto de nós"); o checkpoint com os carros de volta (2 carros, 6 sentados). 0 erros.
- **Falta (etapa 3):** os rebeldes não atiram em quem está dentro do carro (bug 162), os tiros pela janela e os pregos.
- **Não testado:** a desistência perto do bunker; duas máquinas de verdade.

**Etapa 3: feita e testada no Play (28/11/2026), sem commit.**
- **O tiro e o carro com gente dentro** (`Vehicles/Carro.Tiros.cs`): a cabine é vidro (do quadril do motorista + 35 cm para
  cima; a perua a 0,93 m, a caminhonete a 1,35 m). No carro com gente dentro, a bala passa pela janela e para na porta e na
  lataria; o carro vazio continua sendo proteção. O jogador sentado ganha um corpo que só o tiro dos NPCs vê
  (`JogadorRede.CorpoNoCarro`), e os NPCs o enxergam pela janela (o peito, ou a cabeça quando a caçamba tapa o peito). Dentro
  do carro, 40% do tiro passa. O jogador também acerta os rebeldes dentro do carro deles pelo vidro.
- **Os rebeldes atirando pela janela** (`Sobrevivente.Banco.cs`): o do lado e o de trás (o motorista só dirige) escolhem
  quem está do lado da janela deles, giram o tronco para lá (até 120°, para todos pela rede), levantam a arma em 0,6 s e
  atiram, menos certeiros que a pé (o carro andando). De 3,5 a 6 s, 20% de chance de mirar num pneu do carro do alvo (a
  menos de 28 m).
- **Os pneus no tiro:** a bala dos NPCs fura pneu (como a do jogador). No ataque, no máximo um por tentativa, e só com os
  quatro bons: o segundo pneu fica para os pregos.
- **O Capitão fere os rebeldes:** o tiro do aliado agora fere quem é hostil (antes, a bala de um NPC não feria outro).
- **Os pregos jogados na pista** (`LakewoodNaCena.Emboscada.cs`, `MotoristaNpc`): na reta (a rua 90 m à frente sem curva),
  o carro mais perto, a até 24 m atrás da caminhonete, emparelha pela outra mão, passa na frente, abre uns 28 m e solta
  dois tapetes de pregos atrás de si, na mão dela; o Capitão grita "Pregos na pista! Desvia!", e o carro sai para o lado e
  freia até ela passar. Até duas vezes por tentativa, 20 s entre uma e outra.
- **A emboscada no caminho:** pela busca nas ruas do mapa (`LakewoodNaCena.Rotas.cs`, A*), da casa até a rua mais perto do
  portão (1.079 m, a 37 m dele), três pontos, cada um no trecho mais reto perto da distância pedida e com uma mão livre:
  três tapetes na mão da direita (a uns 120 m da casa); a barricada em chamas na da esquerda (duas estacas com as pontas
  para a casa e a cerca de fogo na frente, acesa quando a caminhonete chega a 110 m); e, a uns 140 m do bunker, quatro
  barbantes de latas atravessando a rua (o carro que passa faz tocar) e três tapetes na direita, logo depois.
- **As armadilhas dos rebeldes** (`ConstrucoesNoMundo.DonoDosRebeldes`): não furam os carros deles, não vão no save, saem no
  checkpoint (e voltam armadas na tentativa nova) e, depois da chegada, quando ninguém está a 60 m.
- **A falha diz como:** "Dois pneus furados: a caminhonete não anda mais.", "A caminhonete virou.", "O motor da caminhonete
  ferveu." ou "A caminhonete ficou para trás.".
- **O motorista NPC** freia pela distância chegando no alvo parado (não bate mais nele).
- **Testado (7 rodadas; a caminhonete dirigida pelo teste com o jogador ao lado e o Capitão na caçamba):** sem desviar,
  os pregos furam os dois pneus de um lado e a missão falha; o checkpoint tira as 13 armadilhas e arma de novo; desviando,
  a emboscada não fura nada; a barricada pega fogo; as latas tocam (2 e 3 vezes); 180 a 420 tiros pela janela por fuga;
  um pneu furado a bala por tentativa; duas ultrapassagens com os pregos a 29 e 32 m (o teste desviou dos primeiros e pegou
  os segundos); um carro desistiu perto do bunker; o save no meio do ataque com 0 das 13 armadilhas; a chegada ao bunker
  pela rota nova. 0 erros.
- **Para o Pedro julgar:** o dano do tiro pela janela (o último ajuste, uns 0,6 de vida por segundo, não foi medido de
  novo), a força do Capitão e o tempo para desviar dos pregos jogados (uns 2 s a 45 km/h).
- **Não testado:** duas máquinas de verdade (o giro do tronco e o tiro pela janela vistos de outra máquina); um jogador
  dirigindo de verdade (o teste usa o mesmo motorista NPC, que encalha em carros largados).

**Etapa 4: feita e testada no Play (28 e 29/11/2026), sem commit.**
- **Onde** (`World/LakewoodNaCena.Brutamonte.cs`): dois lugares na rota da emboscada, o trecho mais reto perto de 31% e de
  69% dela (332 e 742 m da casa), longe das armadilhas. Vale o primeiro em que um carro dos rebeldes vem perseguindo a até
  130 m atrás da caminhonete; sem carro nenhum, a cena não acontece naquela tentativa. Os carros não passam na frente dela
  perto do lugar.
- **O NavMesh do lugar:** uma área parada de 110 m em cima dele (`NavMeshDoMundo.Ancorar`), pedida com a caminhonete a 260 m;
  a cena acontece atrás dela, longe da área dos jogadores. Sai quando a cena acaba e ninguém está a menos de 260 m.
- **O Brutamonte brota** na beira da rua, na mão da caminhonete (a uns 6 m do meio da rua), com ela a 75 m: a terra abre à
  vista de quem foge, e o Capitão: "Brutamonte saindo do chão, na beira da rua! Passa reto, não para!". Por 20 s ele fica
  distraído (`Zumbi.Distrair`): não trava em ninguém e os NPCs não atiram nele (o jogador pode; um tiro no olho o faz travar).
- **A batida:** a caminhonete passa, ele dá uns passos para a rua, e o carro de trás vai reto nele
  (`MotoristaNpc.investida`, a até 34 m). O carro quase para e empina, o radiador se acaba e o motor pega fogo
  (`Carro.BaterForte`: o estrondo, a poeira); a turma se machuca (12 a 26) e desce para brigar com ele, sem ir atrás da
  caminhonete por 14 s. Ele leva o dano da batida no casco ((km/h − 10) × 5 × 0,3), fica tonto 1 s e entra na fúria virado
  para o carro (`Zumbi.BateuUmCarro`). O Capitão: "Eles bateram no Brutamonte! Acelera, acelera!".
- **A explosão:** o primeiro golpe da fúria sacode o carro; no segundo (uns 2,4 s depois da batida, ou 6 s depois, o fogo
  chegando ao tanque), ele explode (`Carro.Explodir`). O Capitão: "O carro deles explodiu! Esse barulho vai chamar os Ocos
  todos!".
- **A explosão geral** (`Loot/ConstrucoesNoMundo.Explosao.cs`; o estouro do galão virou um caso dela, com os números de
  sempre): os zumbis perto pegam fogo (o Brutamonte não), os moradores e os jogadores levam o dano (o carro: até 7 m, 90 no
  meio e 12 na beira, os NPCs uma vez e meia; a parede protege, o carro que explode não), o barulho a 110 m, o fogo no chão
  (3,4 m por 35 s), a bola de fogo, o clarão, o bafo de fumaça preta e o metal estourando; a tela de quem está perto treme.
- **O carro queimado** (`Vehicles/Carro.Explosao.cs`, pela rede): pula e gira, fica preto e fosco, sem pneus, sem as peças do
  motor e sem gasolina (não anda nem acende); as chamas por 35 s e a coluna de fumaça por mais 2 min. Sai com todos a mais
  de 260 m (os outros carros dos rebeldes, a 140 m).
- **Os Ocos pelo barulho:** duas levas (7 na hora e 4 seis segundos depois; mais 2 por jogador a mais), de 24 a 34 m do
  carro, por trás, por fora da rua e pelo outro lado (nunca pela frente, por onde a caminhonete foge), atrás dos rebeldes
  que sobraram ou para ver o fogo. Nascem já ativos e engajados por 30 s (longe dos jogadores, eles não andavam).
- **O Brutamonte aparece de mais longe:** todo Brutamonte é desenhado até o dobro da distância dos outros zumbis (ele é
  gigante; antes sumia brigando com o carro lá atrás).
- **O checkpoint:** o Brutamonte e os zumbis saem com os outros, o carro queimado sai com os carros dos rebeldes, o NavMesh do
  lugar sai, e a cena se arma de novo.
- **Testado (5 rodadas; o robô dirigindo a caminhonete com o jogador ao lado e o Capitão na caçamba; de dia e de noite):**
  - o Brutamonte brotou com a caminhonete a 66–67 m;
  - a batida a 47–69 km/h, com a caminhonete a 10–67 m à frente;
  - a explosão 2,4 s depois, com a caminhonete a 31–95 m, matando os 3 rebeldes da turma;
  - 11 Ocos nas duas levas: de noite, 10 deles a 10–20 m do carro queimando, dos 12 aos 24 s depois;
  - o checkpoint depois da explosão: 0 Brutamontes, 0 zumbis, 0 carros queimados, o NavMesh do lugar fora, as 13 armadilhas
    e a cena armadas de novo;
  - a chegada ao bunker depois da cena ("Conte ao Gus");
  - 0 erros nas rodadas 2 a 5.
- **Para o Pedro julgar:**
  - de dia, os Ocos do barulho fogem do sol (a roda em volta do fogo é de noite);
  - a força da explosão (quem está a 2–3 m do carro morre; o jogador colado nele leva 90);
  - os sons da explosão: o estouro do galão, a labareda grande e o metal da batida, juntos (há uma explosão de granada no
    FreeWeaponSFX, se quiser uma maior).
- **Não testado:** duas máquinas de verdade (o carro queimado e a explosão vistos de outra máquina); um jogador dirigindo de
  verdade.
- **Na rede:** a versão 38 (a NetworkVariable da queima e o RPC da batida forte no Carro; o tamanho no RPC do estouro).

### Os ajustes depois do teste da etapa 4 (29/11/2026)

O Pedro pediu: "Os carros estão muito longe parece que não alcançam a gente", tirar o dano do Capitão nos jogadores, não
ferir os NPCs do bunker (mas com a reação de dor e eles pedindo para parar), a noite A, o começo sem a lanterna (a tocha
pela missão do Gus) e a arma dos rebeldes bem rara.

- **Os carros alcançam** (`World/MotoristaNpc.cs` e `World/LakewoodNaCena.Perseguicao.cs`):
  - longe da caminhonete, eles correm a velocidade dela mais até 9 m/s (a toda a 60 m ou mais; nada a 20 m), no máximo 28
    m/s (100 km/h), em todo o caminho (antes, só na reta de menos de 15°, quase nunca);
  - a freada de verdade antes das curvas: cada ponto do rastro à frente tem a velocidade que a curva aguenta
    (`VelocidadeNaCurva`: até 15°, nada; a esquina de 90°, 9,5 m/s; a volta, 6 m/s), e eles só freiam o que precisam para
    chegar nela, a 5 m/s² (antes, a maior curva dos próximos 30 a 40 m freava tudo de uma vez, até 6 m/s: eles passavam as
    esquinas a uns 26 km/h);
  - o rastro seguido mais junto: o ponto que eles miram (de 7 a 22 m à frente) não corta mais por cima do que a caminhonete
    contornou (o caminho até ele não sai mais de 1,5 m da linha reta); e o raio do desvio vai até 34 m e freia pelo que
    ainda dá para parar (6 m/s²);
  - **o carro que ficou para trás** (preso, batido ou mais lento nas curvas), a mais de 80 m da caminhonete pelo rastro e
    fora da vista de todos (a linha da cabeça até ele e até o lugar novo tapada, ou fora de 75° para os lados de onde o
    jogador olha), é adiantado no rastro para 45 m dela (o segundo, 59 m), já andando na velocidade dela
    (`AdiantarSeFicouLonge`, `Carro.AdiantarComNpc`, `MotoristaNpc.SeguirDe`); no máximo uma vez a cada 6 s por carro, não
    nos primeiros 8 s, nem na cena do Brutamonte;
  - a regra dos carros na rua (`CarrosNaRua`) passou de 90 para 68 m.
- **O Capitão não fere os jogadores:** a bala do aliado e a de quem não morre atravessam os jogadores
  (`Sobrevivente.Cabeca.cs`, o `Raio`).
- **Os NPCs do bunker não se ferem, mas sentem:** o soco e o tiro no Capitão e nos moradores (`Combat/ReacaoDeDor.cs`: o
  tronco, o pescoço e a cabeça dobram para trás pelo lado do golpe, 0,55 s), o gemido da voz deles e uma fala a cada 2,5 s
  (`FalasDosSobreviventes`, a frase `Apanhou`: "Ai! Para com isso!", "Ei! Melhor não fazer isso.", "Para! Tá maluco?", "De
  novo não! Para!", "Isso dói, sabia? Para!"). Os moradores não têm colisor de golpe: o acerto neles é pela conta da
  cápsula do corpo (`Player/ArmaJogador.Moradores.cs`); o anfitrião confere a distância (4 m no soco, 150 m no tiro) e manda
  para todos (`CorpoDoMorador.ApanhouDeJogadorRpc` → `ApanhouRpc`; o Capitão, `Sobrevivente.ApanhouRpc`).
- **A noite A** (a das fotos de 26/11, entre a de antes e a B): `AmbienteDoDia.cs` e as cenas Lakewood, Demo_Cidade, Mundo
  e Video; `Demo_Volume.asset` (a exposição 0,9 e o contraste 8).
- **O começo sem a lanterna:** saiu a do personagem novo (`InventarioJogador`) e a da gaveta na fuga
  (`LakewoodNaCena.Fuga.cs`); a luz do começo é a tocha do tutorial do Gus.
- **A arma dos rebeldes:** 3% (`SobreviventesDoMundo.ChanceDaArmaDosRebeldes`); os outros civis continuam em 30%.
- **Testado (rodadas 6 a 10, em D:\Zombiegame\Trabalho-Claude\ataque\ajustes):**
  - o personagem novo só com a pistola (sem lanterna e sem pilhas);
  - a noite A medida (o brilho da floresta 0,063, 85% escuro, igual à foto de 26/11);
  - o soco e o tiro no Ygayr e no Capitão: a vida 150 → 150, a reação e as falas;
  - o Capitão ferindo 0 jogadores (um rebelde no mesmo lugar, 1);
  - 7 rebeldes mortos, 1 arma nas 7 mochilas;
  - a perseguição com a caminhonete a 86 km/h (dirigida pelo motorista NPC, o jogador indo junto, olhando para a frente):
    antes dos ajustes, o carro mais perto chegou a 53 m (rodada 7) e a 31 m (rodada 8, só com a caminhonete encalhada),
    a uns 26 km/h nas esquinas; com a freada nas curvas, eles passaram a correr a 73–81 km/h, mas a 80 km/h bateram no que
    a caminhonete tinha contornado (rodada 9, o mais perto a 54 m); com o rastro mais junto e o adiantar (rodada 10): o
    carro mais perto a 10 m (a menos de 25 m aos 16 s), um carro a 60 m ou menos em 20 dos 39 s de perseguição, 3 vezes
    adiantados fora da vista, nenhum virado; a cena do Brutamonte e a explosão aconteceram (o carro a 69 km/h);
  - 0 erros.
- **Não testado:** um jogador dirigindo de verdade (o teste usa a caminhonete dirigida pelo mesmo motorista NPC) e duas
  máquinas (o carro adiantado visto de outra máquina).
- **Na rede:** a versão 38 (os RPCs da dor no Sobrevivente e no CorpoDoMorador).

### O bug 189: as batidas do motorista NPC a 70–80 km/h (29/11/2026)

O Pedro pediu para consertar antes do teste dele. Um vigia no teste (a velocidade de cada carro dos rebeldes, o que a frente
dele vê, os números do motorista e um "ouvido" das colisões em cada carro; rodadas 11 a 18) achou cinco causas:

1. **O carro da frente era parede:** o desvio tomava a outra perua, andando à frente na mesma velocidade, por um obstáculo
   parado: o carro de trás freava forte e virava para o lado, a 65 km/h (e o adiantado caía 13 m atrás do outro).
2. **O raio do desvio era um fio:** do meio do para-choque, com o carro de 1,72 m de largura; o carro largado ou a barreira
   meio de lado passava fora dele, e o canto da frente pegava.
3. **Os bichos na pista:** o carro só passa pelos bichos pequenos e médios no `Carro.Atropelar`, e ele só valia com um
   jogador no volante; para o carro do NPC, qualquer bicho era um muro (de 91 para 4 km/h em menos de 0,1 s).
4. **Os painéis de sucata no asfalto** (a chapa, a porta e a placa, de 8 a 15 cm, com a caixa sólida da mira): a 80 km/h, a
   roda e a lataria baixa da perua (o fundo a 0,23 m) pegavam nele como num meio-fio, e o tranco jogava o carro na beira
   (as duas batidas fortes da rodada 16 começaram assim).
5. **Colado atrás do outro:** com 8 m fixos, o de trás bateu a 73 km/h no da frente, que tinha acabado de bater.

O que mudou:
- `World/MotoristaNpc.cs`: o desvio varre uma caixa (`MeiaCaixaDoDesvio`: 1,9 m de largura, de 0,45 a 1,05 m do chão, na
  inclinação do carro; o toque inicial no chão embaixo dela não conta); o carro que anda à frente para o mesmo lado (mais
  de 4 m/s) não é parede: ele segue atrás, a `AtrasDoOutroCarro` (8 m) mais `TempoAtrasDoOutroCarro` (0,9 s) da
  velocidade (a 72 km/h, 26 m); o bicho que segura o carro (de 2,4 m ou mais, o alce) entra no desvio, o menor não; e os
  números da última conta, para os testes (`UltimaVelocidadeQuerida`, `UltimaDasCurvas`, `UltimoAngulo`, `UltimoLivre`).
- `Vehicles/Carro.cs`: o `Atropelar` também com o NPC no volante (no anfitrião), só para os bichos: o carro passa pelos
  menores que `BichoQuePassa` (2,4 m) e acerta todos, sem autor (`FaunaDoMundo.Acertar`); a caixa dos bichos vai mais à
  frente quanto mais rápido (dois passos da física: a 90 km/h, o carro anda meio metro por passo); e a
  `VelocidadeNoMundo`.
- `Vehicles/Carro.Npc.cs`: `PassarPorCimaDosPaineis` (com o NPC no volante, a colisão entre o carro e o painel fica
  ignorada; o carro do jogador continua sentindo o painel).
- `World/LakewoodNaCena.Perseguicao.cs`: os carros adiantados a `EntreOsAdiantados` (25 m, era 14) um do outro, e nunca a
  menos de `LongeDoOutroAdiantado` (20 m) de outra perua.
- **Testado (rodadas 11 a 18, em D:\Zombiegame\Trabalho-Claude\ataque\ajustes):**
  - rodada 11 (o código de antes, com o vigia): o segundo carro freou de 65 para 42 km/h atrás do primeiro; os dois
    encalharam na beira onde o robô do teste foi empurrado;
  - rodada 12 (a caixa, seguir o da frente, os 25 m): 0 batidas; o segundo andou de 10 a 18 m atrás do primeiro, a 48–77
    km/h, sem as freadas;
  - rodada 13 (outro rastro, a caminhonete a 79 km/h): uma parada de 91 para 4 km/h, sem nada no raio (um bicho);
  - rodadas 14 e 15 (os bichos): dois capotamentos no mesmo trecho da Creek Street, a 75–80 km/h, e uma parada de 45 para
    4 km/h;
  - rodada 16 (o ouvido): os painéis no asfalto, o canto da frente nos carros largados e o de trás no da frente (as causas
    4, 2 e 5);
  - rodada 17 (os painéis, a caixa de 1,9 m e a distância pela velocidade; a 79 km/h): 0 colisões com painéis, 0 virados,
    nenhuma batida forte fora o jogador do teste; um carro a 60 m ou menos em 53 dos 61 s, o mais perto a 9 m, a até 89
    km/h, sem precisar adiantar nenhum;
  - rodada 18 (o rastro da 12, a 86 km/h): 0 colisões com painéis, 0 virados; o mais perto a 13 m, a até 98 km/h; sobraram
    raspões de lado a 17–26 km/h numa coisa da beira onde o rastro do robô passa colado, e um no canto a 63 km/h (sem
    parar o carro);
  - 0 erros em todas;
  - do teste, não do jogo: o jogador do teste, posto 6 m atrás da caminhonete a cada segundo, foi atropelado algumas vezes.
- **Fica para depois (na lista de bugs):** o painel no asfalto ainda dá o tranco no carro do jogador; a lataria baixa da
  perua raspa no chão nas emendas da estrada (sem parar o carro).

### O bug 190: o carro dos rebeldes atropela os Ocos (29/11/2026)

Antes, o carro dos rebeldes passava por dentro dos Ocos: a camada do carro não bate na dos zumbis, e o atropelamento deles (o
dano e o arremesso) só valia com um jogador no volante. O Pedro respondeu "Sim, atropelar".

- `Vehicles/Carro.cs` (`Atropelar`): com o NPC no volante, no anfitrião, os zumbis na frente do carro levam o mesmo acerto do
  carro do jogador (o dano pela velocidade, (km/h − 10) × 5; o arremesso acima de 29 km/h; a estátua quebra; o carro perde
  um pouco da velocidade a cada um; os ossos podem furar o pneu), com o motorista NPC como autor (`ZombieManager.Acertar`,
  sem XP); menos o Brutamonte (que tem a cena da batida) e os chefes.
- `Vehicles/Carro.Npc.cs`: `NpcNoVolante` (o Sobrevivente do `MotoristaNpc`, vivo; sem ele, como o robô dos testes, os
  zumbis continuam passando).
- **Testado (rodada 19, à noite, em D:\Zombiegame\Trabalho-Claude\ataque\ajustes\rodada19):** 12 Ocos postos no rastro à
  frente dos carros (6 aos 9 s e 6 aos 24 s); 6 atropelados, a 45–57 km/h (5 dos 6 do segundo grupo pelo mesmo carro, que
  seguiu perdendo uns 5 km/h); o primeiro grupo ficou quase todo para trás, porque o adiantar pôs os dois carros na frente
  dele; 0 pneus furados pelos ossos; 0 carros virados; 0 erros. A tentativa terminou aos 36 s com a caminhonete de dois pneus
  furados pelos pregos dos rebeldes (o jogo funcionando).

**As 4 etapas, os ajustes e os bugs 189 e 190 estão feitos:** esperando o teste do Pedro (e o commit, quando ele pedir).
