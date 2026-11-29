# 10 – Os zumbis especiais, a lanterna com pilhas e as luzes (01/11/2026)

O que entrou depois do [09](09-Novidades-29-a-31-10.md): os três zumbis especiais (o Brutamonte, o Long e o Corredor, cada
um com 3 roupas), a lanterna que virou item, com as pilhas, e a luz maior da fogueira e da tocha. Para cada coisa: o que faz
no jogo, os números, onde está no código, como testar e o que ficou faltando. Os detalhes técnicos completos estão no
[`CLAUDE.md`](../CLAUDE.md) da raiz, na seção "Os zumbis especiais".

## Como testar

- **F1 (o menu do desenvolvedor), aba Zumbis:** os botões **Corredor**, **Long** e **Brutamonte** criam um na frente do
  jogador (o Corredor a 6 m, o Brutamonte a 9 m e o Long a 18 m). Na aba de itens estão a **Lanterna** e as **Pilhas**.
- **De noite fica mais fácil:** o Long só aparece de noite no jogo normal, e o Brutamonte aparece mais.
- **Os sons são provisórios:** foram feitos por síntese (`Ferramentas/especiais_sons.py`). Para trocar, ponha um `.wav` com o
  mesmo nome em `Assets/_Game/Audio/Resources/Especiais/`:
  - `Brutamonte_Terra`, `Brutamonte_Rugido`, `Brutamonte_Furia`, `Brutamonte_Baque`;
  - `Long_Grito`, `Long_Cuspe`, `Long_Agonia`;
  - `Gosma_Splash`.

## 1. O Brutamonte (o mini-chefe)

Um tanque cego e surdo, que não liga para a luz nem para o sol.

- **O modelo (desde 07/11/2026):** o **NovoBrutamonte**, o da cena de comparação (`Scenes/Exemplos/Comparacao_Zumbis`), no
  lugar dos três de antes (V1, V2 e V3, que ficaram no projeto só para a comparação). Ele tem as mesmas animações e o mesmo
  ciclo (o golpe no chão na fúria) e o avesso da roupa pintado. Todo Brutamonte do jogo agora é ele.

- **Vida:** 500.
- **O casco** tira quase todo o dano: cada tiro vale ×0,3.
- **O olho nas costas** é o único ponto fraco: ×3 (o mesmo da cabeça dos outros), e só vale aberto. Um tiro de sniper (100)
  no olho tira 300; uma pistola (30) tira 90.
- **Aparece:**
  - só um por mundo, brotando da terra (a terra se abre, ele sai e ruge);
  - a cada 3 minutos há uma chance: 30% de noite, 5% de dia;
  - fica enterrado no caminho de um jogador, a 25–40 m à frente; quem chega a 10 m ouve o chão roncar e vê a poeira, e ele
    sai da terra a uns 5 m, de costas (o olho já vê quem chegou) e avança (desde 05/11/2026; antes, nascia a 30–45 m, fora
    da vista, e era difícil de achar).
- **Volta para a terra:** sem ninguém a menos de 120 m por 1 minuto, ele afunda e guarda a vida que perdeu.
- **A barra de vida** ("O BRUTAMONTE") aparece no alto da tela de quem está a menos de 60 m.
- **O ciclo do olho:**
  1. **Procurando:** o olho aberto vasculha. Ele gira devagar no lugar e anda até onde viu alguém por último.
  2. **Travando:** viu um jogador por 1 s (até 35 m, atrás dele, até 110° de cada lado das costas). Ele ruge e o olho fecha.
  3. **Preparando:** 0,6 s virando para o ponto onde viu o jogador. É a deixa para sair da frente.
  4. **Avançando:** em linha reta até aquele ponto, a 9 m/s. Quem estiver no caminho leva 50, e as barricadas no caminho caem.
  5. **Fúria:** chegou sem bater em nada. Bate os braços por 3 s, e quem estiver a 2,6 m leva 35 a cada 0,6 s.
  6. **Cansado:** 2 s com o olho abrindo devagar, e volta a procurar.
  - **Tonto:** batendo numa parede ou num carro no avanço, fica 4 s tonto, com o olho aberto. É a hora de mirar.
  - **Acertar o olho** enquanto ele procura, está cansado ou está tonto faz ele travar em quem atirou.
- **As animações do mutante do Mixamo (29/11/2026, a etapa 2 do plano do Mixamo):**
  - **O rugido:** travando e preparando, ele toca o começo do "Mutant Roaring" (o peito abrindo) no lugar do parado. O
    tempo do preparo não muda.
  - **O giro de 90°:** se o ponto onde viu o jogador está a mais de 60° da frente dele (quase sempre, porque o olho fica nas
    costas), o preparo vira o giro. Para a direita é o "Mutant Right Turn 90"; para a esquerda, o mesmo clipe gravado
    espelhado. Ele vira o ângulo inteiro nos 0,6 s do preparo, com o clipe no dobro do ritmo.
  - **O salto ("Mutant Jump Attack"):**
    - com o ponto de 5 a 12 m, metade das vezes ele salta em vez de avançar;
    - ele agacha (0,6 s), voa em linha reta (até 1,53 s) e pousa 0,65 m antes do ponto, para as mãos baterem onde o jogador
      estava;
    - a batida (1,7 s) é o golpe no chão mais forte da fúria (×1,35: 54 no meio, até 1,8 m; um quarto na borda, a 4,5 m),
      com a poeira, o estrondo e as barricadas caindo;
    - depois, cansado (o clipe inteiro dura 3,7 s);
    - com uma parede, um teto, um poste ou um tronco a menos de 0,6 m do caminho do voo (a 2,2 m de altura), ele
      avança, como antes;
    - no ar, ele passa por cima de carros e muros baixos (sai do NavMesh e volta no pouso).
  - **O tapa ("Mutant Swiping"):** procurando ou cansado, quem chegar a 2,2 m na frente dele (75° para cada lado) leva o
    tapa da mão esquerda, que acerta a 1,3 s: 30 de dano e um empurrão de 7 m/s. Ele é cego, mas sente. Vale para os
    jogadores e os NPCs; depois, ele anda para onde sentiu e espera 1,5 s para outro tapa. No tapa o olho fica aberto.
  - **Os músculos ("Mutant Flexing Muscles"):** depois de um golpe dele (o avanço, a fúria, o salto ou o tapa) que derrubou
    um jogador, ele se exibe por 2 s, com o olho aberto (um tiro no olho corta a exibição e o faz travar).
  - **Na rede:** o byte dele agora tem 4 bits de fase e 4 de vida (a barra em 16 degraus); a versão da rede subiu para 39.
  - **F1, aba Zumbis, "Salto do Brutamonte":** o mais perto (até 40 m) salta em você.
  - **Onde:** `Zombies/Zumbi.Brutamonte.Mixamo.cs`; os números novos em `AjustesDoBrutamonte` (`chanceDoSalto`,
    `saltoMinimo`, `saltoMaximo`, `alcanceDoTapa`, `danoDoTapa`, `empurraoDoTapa`); os clipes gravados pelo menu
    "Zombie City Cleaner/Zumbis/Gravar as animações do Mixamo (sem remontar)" (`Editor/MontagemDosZumbis.Mixamo.cs`).
  - **O olho trava de verdade (bug achado no teste, consertado):** antes, quando o olho via alguém, ele já começava a
    andar até a pessoa; andando, virava de frente para ela, e o olho, nas costas, a perdia antes de completar o 1 s. Quem
    ficava parado atrás dele quase nunca era travado (e sem travar não há avanço, giro nem salto). Agora, vendo alguém, ele
    fica parado e não gira até travar; só anda até o último lugar visto depois de perder a pessoa de vista. No teste, o
    olho travou em 1,06 s em todas as vezes (de 100° a 155° da frente, a 15 m).
  - **Testado no Play (29/11/2026, rodadas 2 a 7, `Trabalho-Claude/mixamo_bruto`):** o salto pelo F1 e 4 saltos de
    verdade, todos pousando no ponto, com 54 de dano; o tapa com 30 de dano e o empurrão (1,45 m); o giro para a direita
    (126° e 95°) e para a esquerda (134° e 155°), com o rugido no travar; os músculos por 2 s depois de derrubar o jogador e
    o cansado depois deles; a fase na rede igual em 722 amostras; 0 erros.
  - **Falta (a etapa 3):** a morte dele animada, com o corpo virando física no fim.
- **Onde:**
  - `Zombies/Zumbi.Brutamonte.cs`;
  - os números estão em `AjustesDeZumbi` > `brutamonte` (`TipoDeZumbi.cs`);
  - o nascer e o voltar estão em `ZombieManager.Especiais.cs`;
  - a barra é `UI/BarraDoChefe.cs`.

## 2. O Long (o cuspidor)

Não mata: ajuda as hordas.

- **Vida:** 150; cada braço e perna, 60.
- **Aparece:** só de noite e raro. A cada 2 minutos há 35% de chance, a 35–50 m de um jogador e fora da vista. No máximo 2 ao
  mesmo tempo.
- **O Long da fogueira** (05/11/2026): à noite, com 6 ou mais zumbis caçando em volta de uma fogueira acesa e um jogador
  parado nela há 1 minuto, um Long nasce a uns 20 m e vem cuspir nela (e a apaga). Nessa hora a coragem da horda na
  fogueira espera 90 s.
- **A distância:**
  - fica de 14 a 30 m de quem vê;
  - mais perto, ele se afasta;
  - mais longe, chega;
  - sem ver ninguém, mas com alguém a menos de 50 m, vai na direção dele até ver (ele nasce fora da vista).
- **O cuspe:** a cada 6–9 s, a gosma preta do papo, até 26 m.
  - **Primeiro nas luzes:** a fogueira acesa, a tocha na mão de alguém, o farol do carro. A gosma apaga a fogueira e a tocha
    e suja os faróis por 75 s.
  - **Depois no jogador mais perto.**
  - **Quem leva em cheio fica preso:** segure E por 2 s para se soltar.
  - **A poça** (2,2 m, 20 s) apaga a lanterna de quem pisa nela. A lanterna só volta trocando as pilhas.
- **O grito:** ferido sem morrer, ele grita (no máximo a cada 20 s).
  - Os zumbis a até 60 m vêm: os de perto atrás de quem o feriu, os outros vão ver.
  - Chegam mais 5 a 9 de fora da vista, já atrás de quem o feriu.
- **O papo é um ponto fraco:** acertado, estoura. Ele não cospe mais, e a gosma cai em volta dele.
- **Ele odeia a luz:** a lanterna nele, de perto (até 7 m), por 2 s, o petrifica. Ele grita de agonia e se desfaz.
- **Onde:**
  - `Zombies/Zumbi.Long.cs`;
  - a gosma (o voo, a poça, apagar e sujar) está em `ZombieManager.Gosma.cs`;
  - o grito está em `ZombieManager.Especiais.cs`;
  - os números estão em `AjustesDeZumbi` > `cuspidor`.

## 3. O Corredor

- **Vida:** 60; cada braço e perna, 30. É frágil, com o mesmo desmembramento dos Ocos.
- **Velocidade:** corre atrás a 3,8 m/s e dá o bote a 4,6 m/s nos últimos 4 m. Só no bote ele é mais rápido que o jogador
  correndo (4,2 m/s): quem foge em linha reta antes de ele chegar a 4 m escapa. Vagando, anda 1,6 vez mais rápido que um Oco.
- **O golpe correndo** (02/11/2026): no bote ele vem reto e, a 1,6 m, golpeia sem parar de correr; o dano sai 0,2 s depois.
  Antes, ele rodeava o jogador para cercar, parava para bater e o golpe saía tarde demais (dava para encostar nele
  correndo sem levar golpe).
- **O sol** o petrifica mais rápido (5 s). De dia, ele foge para as casas como os Ocos.
- **Aparece** no lugar de um Oco: 2% de dia e 8% de noite (com as hordas).
- **Os sentidos** são os do Oco: de noite e no escuro, ele só percebe de perto ou com a luz nele.
- **Onde:** os números estão em `AjustesDeZumbi` > `corredor`; o resto é o código do Oco, com os números dele
  (`Zumbi.Especiais.cs`).

## 4. As animações dos especiais

Feitas no Blender, pose a pose, no esqueleto do Oco (`Blender/especiais_animacoes.py`, que usa o `equilibrio_oco.py`). Saem
em `Art/Characters/Oco/Oco_AnimacoesEspeciais.fbx` (Humanoid) e são gravadas em cada um dos 21 modelos.

| Clipe | De quem | O que é |
|---|---|---|
| `Correr` | Corredor e Brutamonte | a disparada (laço de 0,67 s, a 3,8 m/s): curvado, os braços em garra. No avanço do Brutamonte, toca 1,8 vez mais rápido |
| `Emergir` | Brutamonte | 3,6 s: a mão direita fura o chão, depois a esquerda; ele se puxa, põe o pé na borda, sobe e ruge |
| `Furia` | Brutamonte | laço de 1,2 s: duas braçadas, de pernas abertas, o tronco girando |
| `Cuspir` | Long | 1,1 s: a cabeça vai para trás e chicoteia para a frente; a gosma sai aos 0,45 s |
| `Gritar` | Long | 1,7 s: se encolhe, explode para trás de braços abertos e treme |

- **No `Zombie.controller`:**
  - o estado **"Andar dos especiais"** (`Pernas` = 7): o andar do Oco com o `Correr` a 3,8 m/s. Só o Corredor e o Brutamonte
    usam, então os Ocos andam como antes;
  - os estados `Emergir`, `Furia`, `Cuspir` e `Gritar` (`Pernas` = 6, sem transição: o código entra neles).
- **Para mexer:**
  1. Mude as chaves no script.
  2. Rode `blender -b --factory-startup --python Blender/especiais_animacoes.py`.
  3. Na Unity, rode o menu **Zombie City Cleaner > Zumbis > Gravar as animações dos especiais (sem remontar)**.

## 5. A lanterna e as pilhas

- **A lanterna virou item** (com modelo 3D e ícone). Sem ela na mochila, o F não acende nada.
  - Ela vai presa no peito: F liga e desliga.
  - **Pilhas novas duram 8 minutos acesa** (mais ou menos uma noite). A barra de desgaste na mochila mostra a carga.
  - Acabando, a luz pisca e apaga.
- **Trocar as pilhas:** no menu do botão direito da lanterna, na mochila. Gasta um par de pilhas.
- **No começo da partida**, uma lanterna e dois pares de pilhas aparecem no chão, na frente de quem nasce.
- **No saque**, a lanterna e as pilhas aparecem pelas casas.
- **Onde:**
  - `Player/InventarioJogador.cs` (a parte "a lanterna e as pilhas");
  - `Player/LanternaJogador.cs`;
  - `Player/TelaDoInventario.cs`;
  - os modelos em `Blender/loot.py`.

## 6. A luz da fogueira e da tocha

- **A fogueira** ilumina até 16 m (era 7), com a luz tremendo.
- **A tocha** ilumina até 14 m (era 8).
- **Desde 05/11/2026,** os zumbis ficam longe delas (a tocha 4 m, a fogueira 8 m) e a chuva as apaga: veja o CLAUDE.md, "O
  carro ligado, o fogo e a chuva". O Long continua cuspindo no fogo (e o apaga); o Brutamonte não liga.

## 7. Montar as construções (já existia)

A barricada, a cama e a fogueira já se montam com a sombra (feita em 31/10):

1. Na mochila, clique com o botão direito no kit e escolha **"Montar no chão"**.
2. A sombra segue a mira: verde onde cabe, vermelha onde não cabe.
3. R ou a roda giram; o clique esquerdo monta; o botão direito, G ou ESC desistem.

Isso foi conferido no Play em 01/11: a sombra verde apareceu e o clique montou a fogueira acesa.

## 8. As mortes animadas (29/11/2026, a etapa 3 do plano do Mixamo)

Antes, o zumbi morto virava na hora o corpo com física, o jogador tombava duro 90° para trás e o NPC desabava com física.
Agora cada um toca uma morte do Mixamo e só depois vira física (ou, no jogador, fica na última pose até renascer).

- **Os Ocos:**
  - **quando:** na morte comum, de pé e inteiros. O tiro na cabeça, o arremesso, a pedra, o que corria e o sem membro caem
    como antes;
  - **para que lado:** o tiro pela frente o derruba de costas ("Oco_Morte_Costas", 3 s); o tiro pelas costas, para a
    frente ("Oco_Morte_Frente", 3,3 s);
  - **o fim:** no último quadro, deitado, ele vira o corpo com física, parado ali;
  - **onde:** é o próprio corpo que cai (`Zombies/CorpoDeZumbi.Morte.cs`). Os clipes são gravados em cada modelo pela
    gravação do Mixamo e ligados nos prefabs `Corpo_<modelo>`.
- **O Brutamonte:** a morte dele, de costas ("Bruta_Morte", 4,6 s), em qualquer tiro que não o arremesse (o tiro no olho
  também).
- **O jogador** (`Player/VidaJogador.Morte.cs`, `Player/MorteDoCorpo.cs`):
  - **para que lado:** pelo golpe que matou. Golpe por trás, ou sem direção (fome, sede, infecção), cai para a frente;
    pela direita, cai para a esquerda; pela esquerda, para a direita (a da direita espelhada no Blender);
  - **o golpe de frente:** tomba como antes (decidido em 29/11/2026: o clipe de cair de costas fica para depois);
  - **até renascer:** fica na última pose;
  - **o que não muda:** o desmaio e o sono deitam como antes;
  - **na rede:** o rumo do golpe vai num valor novo (`GolpeQueMatou`); a versão da rede subiu para 40.
- **Os NPCs** (`Sobreviventes/Sobrevivente.cs`): a mesma morte do jogador, pelo empurrão do tiro ou do golpe, e no fim o
  boneco com física, já deitado. Quem já chega morto (entrando no jogo depois) desaba na hora.
- **Quando não toca:** em todos, se o caminho da queda bate em algo (uma parede, um carro, uma árvore) ou o chão de lá é um
  degrau, ele cai como antes (a física na hora).
- **Nada novo na rede para os zumbis e os NPCs:** cada máquina decide pelo que já ia (a direção do tiro e o jeito da morte).
- **Testado no Play (29/11/2026, `Trabalho-Claude/mortes`):**
  - os Ocos de frente e de costas e o Brutamonte animaram. Ao virar física, o quadril andou só de 2 a 18 cm (sem tranco);
  - o tiro na cabeça caiu como antes;
  - o jogador: por trás, pelos dois lados e sem golpe;
  - dois NPCs animaram e viraram boneco no fim; o terceiro tinha algo no caminho e desabou como antes;
  - 0 erros.

## 9. As armas e o abaixar no corpo (29/11/2026, a etapa 4 do plano do Mixamo)

O que os outros veem do jogador (e dos NPCs), sem nada pesado novo na rede:

- **A recarga vista de fora:**
  - antes, só os braços da primeira pessoa recarregavam; agora cada recarga (cada cartucho, na espingarda) dispara o
    "Reload" do corpo em todas as máquinas, com o clipe da arma (o do Blender, que segura a arma certa);
  - no jogador, por um aviso de rede (`Player/JogadorRede.Recarga.cs`); no NPC, pelo anfitrião
    (`Sobreviventes/Sobrevivente.Recarga.cs`);
  - a versão da rede continua 40 (ela ainda não saiu).
- **Parado com a arma longa:** com o rifle, a espingarda e a sniper, as pernas e o quadril do "Rifle Aiming Idle" (os pés
  abertos) no lugar do parado comum. Do peito para cima continua a camada dos braços, com a arma.
- **Girar no lugar** (o jogador e os NPCs):
  - parado e girando, os pés dão os passos do "Rifle Turn 45", para a direita ou para a esquerda;
  - o ritmo dos passos acompanha a velocidade do giro;
  - o giro do corpo saiu do clipe no Blender (o `retarget.py`, o modo "-semgiro"), porque o jogo já gira a raiz.
- **Agachar e levantar parado** (o jogador): o pedaço do "Agachar" e do "Levantar" do Mixamo, apertado nos 0,25 s de sempre,
  no lugar da mistura das poses.
- **A proteção baixa** (o jogador): ao mirar, ele sobe com o pedaço do "Cover To Shooting"; ao soltar, desce com o outro
  pedaço (0,33 s cada). Os NPCs espiam meio agachados e continuam com a mistura.
- **Onde:**
  - `Player/MovimentosDoCorpo.cs`, posto em cada corpo pelo `CorpoDoPersonagem`;
  - os estados entram no controlador do corpo pela `Editor/MontagemDosMovimentosDoCorpo.cs`, chamada pela montagem do
    Mixamo no jogador;
  - o parado do rifle, pelo `TrasDasArmasLongas`.
- **Testado no Play:**
  - o giro (34 a 50°/s, para os dois lados), o agachar, o levantar, a proteção baixa e as duas recargas;
  - 0 erros nos testes que terminaram;
  - na primeira rodada, a Unity caiu no Animator, logo depois de os controladores serem mexidos na mesma sessão. Reaberta,
    o mesmo teste rodou duas vezes sem cair;
  - ainda não testados no Play: o parado do rifle e o girar dos NPCs.

## 10. Os Ocos: o alerta e o devorar (29/11/2026, a etapa 5 do plano do Mixamo)

Só os Ocos (os especiais e os chefes têm os deles). Tudo em `Zombies/Zumbi.Devorar.cs`.

- **O alerta** (o "Zombie Transition", o clipe `Oco_Alerta`, 1,17 s):
  - o Oco calmo (parado, vagando, procurando ou investigando) que passa a perseguir endireita o tronco e se curva;
  - só se o jogador mais perto estiver a mais de 8 m (de perto, ele já vai para o golpe);
  - fica na camada das ações (do tronco para cima): as pernas já correm atrás, sem atrasar a perseguição;
  - em cada máquina, pela troca do estado que já vai na rede (nada novo na rede).
- **O devorar** (o "Descer para morder", o clipe `Oco_Descer_Morder`, 6,93 s, e a mordida no chão de sempre):
  - **quando:** o Oco calmo, sem jogador a 12 m, com o corpo de um NPC a menos de 6 m (o que ele mesmo matou, ou um que
    achou), confere a cada ~1 s;
  - **o caminho:** ele anda até o quadril do corpo (no passo de vagar), para ao lado e fica de frente para ele;
  - **a descida:** o pedaço da descida do clipe (0,35 a 1,05 s), e então a mordida no chão em laço;
  - **o estado novo:** `Devorando`, que vai pela rede como os outros;
  - **no máximo três** Ocos num corpo;
  - **fora:** os corpos dentro das zonas seguras (o bunker, os acampamentos) e os que estão mais de 1,5 m acima ou abaixo;
  - **o que o acorda:** um jogador a 12 m, um barulho (o Investigar de sempre) ou o chamado de outro Oco;
  - **o levantar:** o pedaço do fim do clipe (4,2 a 6,4 s, no dobro do ritmo: 1,1 s), parado; depois vai para onde o
    acordaram;
  - os NPCs vivos não acordam quem come.
- **No controlador** (a `MontagemDosZumbis.Mixamo`): os estados "DescendoParaComer", "Comendo" e "LevantandoDoChao" na
  base (pelo "Pernas" 10, 12 e 11) e o "Alerta" na camada das ações, nos 19 modelos. Sem eles, nada muda.
- **Testado no Play** (o roteiro `etapa5`):
  - o alerta: o Oco a 15 m passou a perseguir, com o Vazio → Alerta → Vazio no tronco enquanto andava;
  - o devorar: um grupo de NPCs morto e um Oco a 4 m: Vagando → Devorando, a descida e a mordida em laço;
  - o jogador a 10 m: ele levantou (o levantar segurou 1,6 s) e foi atrás, andando;
  - fora da câmera, o Animator dos zumbis não anda (o culling de sempre): a animação só vale olhando para ele;
  - 0 erros.
- **A boca no corpo** (29/11/2026, depois do primeiro teste, em que ele mordia perto das pernas):
  - no "MorderNoChao", a cabeça fica 0,44 m à direita e 0,38 m à frente da raiz (medido no Oco_Original);
  - por isso ele vai até o ponto de onde a boca alcança o corpo (`LugarDeComer`) e fica virado 49° para a esquerda dele
    (`GiroParaComer`);
  - ao acordar, ele para na hora: antes, escorregava uns centímetros até o levantar começar.
  - Testado à noite: ele mordeu em cima do tronco de um dos NPCs, levantou e foi atrás (0 erros). Ao meio-dia, o Oco do teste
    fugiu do sol e virou pedra antes, como deve.
- **Na noite do colapso (o Dia 0)** (29/11/2026, o Pedro: "no D0 agora, da para colocar alguns zumbis na posição de
  devorando alguns npcs"):
  - **as figuras** (`DiaZero/WoodcreekDoDiaZero.Colapso.cs`, `FiguraDeOco`):
    - todas de quatro, mordendo, na pose do Oco que come os NPCs (antes, metade ficava de pé, curvada);
    - com a boca no tronco do corpo, a 1 m dos pés, ou na coxa (antes, ficavam em volta dos pés);
    - num a cada três corpos, dois Ocos, um de cada lado: são 16 devoradores nos 12 corpos;
  - **a troca:** com um jogador a 30 m, a figura dá lugar a um Oco de verdade **ainda comendo** (`Zumbi.ComerAqui`):
    - ele nasce já na mordida, sem a descida;
    - quem entra no meio, ou o vê pela primeira vez, também o vê já comendo;
  - **o acordar:** um jogador a 14 m (como antes), um barulho ou o chamado de outro Oco. Ele se levanta do corpo (1,1 s,
    parado) e vem;
  - **testado no Play:**
    - fluxo: o Dia 0, a casa trancada e a noite da fuga; os corpos 1, 2 (com dois) e 4;
    - a 40 m: as figuras; a 22 m: os Ocos de verdade comendo, com a cabeça a 9–31 cm do meio do corpo;
    - a 10 m: eles levantaram em 0,1 a 1,1 s e vieram andando;
    - 0 erros nas duas rodadas;
    - não testado: com dois jogadores, o que o outro vê (só pela leitura do código).

## O que ficou faltando

- **O som do Corredor** (um guincho na disparada).
- **Uma animação própria de "tonto" para o Brutamonte:** hoje ele fica parado na pose do Idle.
- **Testar com dois jogadores:** a barra do Brutamonte, a gosma, o cuspe e o grito vistos de outra máquina.
- **O balanço:** os números são os combinados, mas só o jogo vai dizer. Todos ficam no `AjustesDeZumbi`.
