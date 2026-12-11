# Os dois modos, o refúgio e as construções do mapa (o plano, 10/12/2026)

O pedido do Pedro (10/12/2026), em resumo:

1. **Dividir o jogo em dois modos** no "Iniciar novo jogo": o **Modo campanha** (tudo o que existe hoje: o D0, as missões,
   o bunker) e o **Modo sobrevivência**. A sobrevivência pula o D0 e as missões, deixa o bunker trancado e põe os carros
   em lugares certos do mapa: a moto numa garagem de oficina, a caminhonete na garagem do hospital e o resto pelas ruas e
   pelas fazendas.
2. **Depois, na sobrevivência:** a melhoria da base e o recrutamento de NPCs por quests secundárias. Os recrutados buscam
   recursos, exploram e protegem a base das invasões da base rival.
3. **As construções que faltam:** a base militar, as fazendas, as bases aliadas novas (como no print do assentamento de
   chapas e madeira), a base rival com a arena e a hidrelétrica.

O que ele lembrou depois, no mesmo dia:
- **O carro quebrado** (os NPCs pedindo ajuda para trocar o pneu) não aparece mais no mapa novo.
- **Acampamentos básicos na floresta:** umas tendas em volta de uma fogueira, com NPCs para conversar e até recrutar.
- **Todos os NPCs de missão secundária:** concluída a missão, um diálogo para convencê-lo a vir para o nosso refúgio.
  A quantidade de NPCs no refúgio é limitada pelo nível da base.

**Aprovado em 10/12/2026** ("ok, aprovo o seu plano"), com as respostas da seção 3. Cada etapa é testada no Play pelo MCP
(fotos e 0 erros) e termina com uma pausa para ele testar. Commit só com o OK dele.

---

## 1. Como está hoje (o que serve)

### O menu e o save
- **O "Iniciar novo jogo" no Lakewood** (`UI/MenuOnline.Lakewood.cs`): à esquerda, o MUNDO com o botão "COMEÇAR PELO DIA 0:
  SIM/NÃO" e o quadro dos MORADORES DO BUNKER; à direita, o PERSONAGEM (sempre um novo) e o JOGAR COM AMIGOS; embaixo, o
  "CRIAR O MUNDO".
- **O jogo salvo** (`Salvar/MundoSalvo.cs`): já guarda a fase e o passo da campanha, se ela teve o D0 e o bunker, as
  carteiras e as compras do dia. Não há um campo do **modo de jogo**.
- **O "COMEÇAR PELO DIA 0: NÃO"** já pula o D0, mas cai no tutorial do Gus dentro do bunker (`FaseDaCampanha.OBunker`).
- **O bug que o Pedro achou (10/12/2026):** no mapa novo, o mundo e os personagens não ficam salvos, e não dá para escolher
  os personagens criados antes.

### A campanha
- `World/CampanhaDeLakewood.cs`: as fases (DiaZero → Fuga → OBunker → RetomeAWoodcreek → SobrevivaAoAtaque → Livre).
- `World/MundoDeLakewood.DiaZero.cs`: o anfitrião decide, ao abrir a partida, se começa pelo D0, pela fuga (o save) ou pelo
  bunker.
- **A fase `Livre`** já é "o jogo livre" depois da última missão.

### Os veículos
São 5 prefabs da rede: a **caminhonete**, a **perua**, o **cupê**, a **moto cross** e a **Fat Boy**. O save já sabe qual é
qual (`QualDoCarro`) e guarda onde cada um está. Hoje eles nascem só na garagem do bunker ou no terreiro da casa de teste
(o F1).

### O mapa
- **Construídos:** a Woodcreek (com o hospital do condado e a **garagem das ambulâncias**), a cidade de Lakewood, o bunker,
  o acampamento da North Shore Highway, a base militar provisória (40 × 40 m em Fort Crowley) e **a hidrelétrica** por fora.
- **Só reservados, sem construção:** a Sullivan Farms, a Fairview, a Riverside, a Crowley Quarry, o aeroporto, a serraria,
  o Visitor Center, as ilhas.
- **Não existem:** a oficina mecânica, as fazendas em 3D, a base rival, a arena, os tanques, os helicópteros, os aviões e
  os zumbis com armadura.
- **Os modelos do mapa são feitos em código** (o kit das construções, a `MalhaDeObra`, a paleta da cidade).

### Os NPCs
- **O carro quebrado existe no Lakewood** (`Sobreviventes/CarrosQuebradosDoMundo.cs`, `Mundo/Lakewood/BeiraDeLakewood.cs`),
  mas são **só 3** no mapa de 12 × 10 km, sempre nos mesmos acostamentos de rodovia, a 1,5 km ou mais um do outro, e os
  dois NPCs só aparecem a menos de 110 m. No mapa antigo eram cerca de um para cada duas rodovias.
- Os sobreviventes hostis, os acampamentos com comerciantes, a emboscada, a IA de combate, a escolta (o Capitão), o NPC
  dirigindo (`MotoristaNpc`), a conversa com as perguntas numeradas (`DiaZero/TelaDeConversa.cs`) e o ataque dos rebeldes
  (Docs/26) servem de base.
- O núcleo da base com 5 níveis, o muro e o portão de toras (Docs/24) são o começo do refúgio.

---

## 2. O plano em etapas (a ordem aprovada: os modos → os NPCs → o mapa)

### Parte A: os dois modos

**Etapa 1. O menu com os dois modos, o save e o bug dos personagens.**
- No "Iniciar novo jogo", a escolha **MODO CAMPANHA / MODO SOBREVIVÊNCIA**, com um texto curto de cada um.
  - **Campanha:** como hoje, com o "COMEÇAR PELO DIA 0" e o quadro da comunidade.
  - **Sobrevivência:** sem o botão do D0; o quadro dos moradores vira "O BUNKER ESTÁ TRANCADO".
- O modo vai para o jogo salvo (os saves de antes ficam como campanha) e para a rede (quem entra pelo código de um amigo
  joga no modo do anfitrião). O **Continuar** mostra o modo de cada mundo.
- **Os personagens separados por modo:** cada personagem é de um modo só; a lista do painel mostra só os do modo escolhido.
- **O bug:** o mundo e os personagens voltando a ser salvos no mapa novo, e a escolha dos personagens criados antes.
- O F1 ganha a linha do modo da partida.

**Etapa 2. A sobrevivência sem o D0, sem missões e com o bunker trancado, e a tela do lugar de nascer.**
- Sem o D0, a fuga e as fases: o caderno fica sem missão principal; nada do Gus, do Capitão, do tutorial, da caminhonete
  quebrada na casa da família e do ataque dos rebeldes.
- **O bunker trancado:** o portão e a portinhola fechados; o E mostra "Trancado por dentro". Os moradores do bunker não
  nascem.
- **A tela do lugar de nascer** (o pedido: "uma nova tela, onde vai aparecer o local de spawn que você deseja"):
  - o mapa dividido em **regiões** (a Woodcreek, a cidade de Lakewood, a Riverside, a Fairview, a Sullivan Farms, as matas do
    norte e as do sul, a beira do lago...); escolhida a região, um lugar sorteado dentro dela, sem perigo (longe das bases,
    fora da água);
  - no jogo novo da sobrevivência;
  - **e ao morrer sem um lugar para voltar** (sem cama e sem base), nos dois modos.
- A época é sempre a de depois; os chefes e os especiais nascem como na fase Livre.
- **Na campanha, depois da última missão,** o jogo solta o grupo no mapa e segue como a sobrevivência (a fase Livre).

**Etapa 3. Os veículos nos lugares certos.**

| Veículo | Onde | Como fica |
|---|---|---|
| Moto cross | a garagem da oficina mecânica nova, na Woodcreek | na rampa de conserto |
| Caminhonete | a garagem das ambulâncias do hospital da Woodcreek | ao lado da ambulância |
| Fat Boy | o estacionamento do motel | encostada na parede |
| Perua | uma das fazendas (até elas existirem: um sítio na beira da West Shore Highway) | no galpão |
| Cupê | a garagem de uma casa da cidade de Lakewood | com o portão aberto |

- Andando, mas com pouca gasolina e algum desgaste, e com a chave perto (na bancada, no balcão, no painel).
- A **oficina mecânica** nova na Woodcreek: o galpão com dois portões, a rampa, as bancadas, os pneus e as peças de saque.
- O mapa não mostra onde estão: é achar explorando.

### Parte B: os NPCs e o refúgio

**Etapa 4. Os carros quebrados de volta.**
- Mais carros quebrados pelas rodovias e pelas estradas secundárias (uns 10 a 12 no mapa), sorteados por partida.
- Um carro resolvido (ajudados, mortos ou hostis) dá lugar a outro, em outro trecho, depois de alguns dias.

**Etapa 5. Os acampamentos na floresta.**
- De 2 a 4 tendas em volta de uma fogueira, no meio da mata, com 2 a 4 NPCs neutros sentados ou fazendo alguma coisa
  (cozinhando, limpando a arma, cortando lenha).
- Espalhados pelas matas do mapa, sorteados por partida.
- Conversa pelo E, com as perguntas numeradas; alguns têm um pedido (a missão secundária).

**Etapa 6. O recrutamento.**
- Todo NPC de missão secundária (o carro quebrado, o acampamento na floresta e os que vierem), depois de a missão acabar, tem
  um diálogo para vir para o refúgio.
- **Escolhas com chance:** 3 ou 4 argumentos (a segurança, a comida, a amizade, um presente); cada NPC prefere um, que
  aumenta a chance. Recusou: dá para tentar de novo outro dia.
- **O limite pelo nível do núcleo:** 3, 5, 8, 12 e 16 recrutados. Com o refúgio cheio, ele aceita, mas espera uma vaga.
- O recrutado vai para a base e fica nela (o save guarda quem é e como está).

**Etapa 7. A melhoria da base.**
- Construções novas que se montam dentro da área do núcleo: a oficina, a horta, a enfermaria, o depósito, a torre de vigia,
  o gerador e as camas dos recrutados. Algumas exigem o nível do núcleo.

**Etapa 8. Os recrutados trabalhando.**
- O **coletor** (sai e volta com recursos), o **explorador** (descobre lugares no mapa) e o **guarda** (fica na base, armado).
- Eles comem, dormem e podem morrer fora.

### Parte C: as construções do mapa

> **11/12/2026:** o plano detalhado e aprovado da Parte C, com a ordem nova (a base comum, as fazendas, o combate entre
> NPCs, a North Shore, a serraria, o clã rival por fora, Fort Crowley, a cidade da pedreira, a arena, a hidrelétrica), está
> no `Docs/33-A-Parte-C.md`. As etapas abaixo são o pedido original.

Valem nos dois modos. Na campanha, a base rival é a do Cristian e a hidrelétrica é a do capítulo 1. Os modelos são **feitos em
código**, no estilo e na paleta do jogo.

**Etapa 9. As fazendas.** Umas **8, espalhadas pelo mapa** em lugares diferentes (a Sullivan Farms, a Fairview, as estradas do
oeste e do norte): a casa de fazenda clássica, o **celeiro vermelho**, o **moinho**, o silo, as cercas, o trator largado e o
**milharal** em volta (que esconde zumbis). O saque: conservas, ferramentas, galões, munição de espingarda e o milho.

**Etapa 10. As bases aliadas novas.** Como o print: a cidadezinha apertada de chapas e madeira, passarelas, barris com fogo,
varais de luz, lonas e placas pintadas à mão, os comerciantes dentro das lojinhas, as conversas e a roda da fogueira. O
acampamento da North Shore Highway refeito assim, e o maior na **serraria** (Woodcreek Sawmill).

**Etapa 11. A base rival e a arena.** Na **pedreira (Crowley Quarry)**: muros altos de concreto, torres, portões de aço, muitos
NPCs hostis, os comércios apertados e a **arena estilo Mad Max** no fosso (as lutas dos zumbis e de um chefe preso).
Uma cidade de verdade lá dentro (o Pedro, 10/12/2026): os **lugares de comércio**, as **casas normais onde os NPCs moram**
e alguns NPCs **dentro das casas, fazendo coisas básicas** (cozinhando, comendo, dormindo, consertando, conversando).

**Etapa 12. A base militar.** Em **Fort Crowley**, aumentada para uns 600 m de raio, no lugar da provisória: enorme e de difícil
acesso, os aviões, os helicópteros e os tanques destruídos, os containers e as barracas; mais zumbis, mais chance de chefe e
zumbis com armadura militar; o saque em dobro e as armas fortes.

**Etapa 13. A hidrelétrica por dentro.** A casa de força com as turbinas, a sala de controle, as galerias e as escadas, com os
zumbis e o saque.

**Etapa 14. As invasões da base rival.** De tempos em tempos, um grupo da pedreira ataca o refúgio (a pé e de carro); os
guardas lutam junto e os muros seguram. Reaproveita o ataque dos rebeldes (Docs/26).

---

## 3. As respostas do Pedro (10/12/2026)

1. **Onde se nasce:** a tela nova das regiões (acima, na etapa 2), também ao morrer sem cama e sem base.
2. **Os veículos:** a tabela da etapa 3, andando com pouca gasolina e algum desgaste.
3. **O personagem entre os modos:** **não** serve nos dois: os personagens ficam separados por modo. E o bug do save do mapa
   novo entra na etapa 1.
4. **Os lugares:** os recomendados (Fort Crowley, a pedreira, a North Shore Highway e a serraria), com **8 fazendas
   espalhadas** pelo mapa.
5. **Os modelos:** feitos em código.
6. **A ordem:** os modos → os NPCs → o mapa.
7. **A sobrevivência na campanha:** sim; terminadas as missões da campanha, o grupo é solto no mapa para viver a
   sobrevivência.
- **O limite do refúgio:** 3, 5, 8, 12 e 16 recrutados pelos 5 níveis do núcleo.
- **O convencimento:** as escolhas com chance (pode tentar de novo outro dia).

## 4. Cuidados técnicos

- **O `MapaDeLakewood.asset` é um arquivo só:** as etapas do mapa vão em fila, nunca duas sessões nele ao mesmo tempo.
- **A Unity é uma por vez:** conferir as outras sessões antes de compilar ou entrar no Play; nunca salvar .cs durante o Play.
- **O trabalho sem commit de outras sessões** (o machado, a vegetação, as armas) não é desfeito. Alguns arquivos da etapa 1
  (`MundoSalvo.cs`, `Salvamento.cs`, `PersonagemSalvo.cs`, `MundoDeLakewood*.cs`) já têm mudanças delas: no commit, eles vão
  juntos.
- **O save:** os campos novos ficam no fim do `MundoSalvo` e do `PersonagemSalvo`; os saves de antes são lidos como campanha.
- **A rede:** o modo é decidido só pelo anfitrião.
- **O enum das fases:** a sobrevivência não precisa de fase nova (fica na `Nenhuma`, com o modo dizendo o resto).

## 5. O andamento

**10/12/2026:** o levantamento, o plano, as respostas e a aprovação do Pedro.

**10/12/2026, a etapa 1 (feita e testada no Play, sem commit):**
- **O Novo jogo** tem o "MODO DE JOGO" com dois botões: CAMPANHA (o Dia 0, as missões e o bunker) e SOBREVIVÊNCIA (só o
  mapa). Na sobrevivência, a caixa de baixo diz que o bunker está trancado.
- **Os personagens voltaram ao Novo jogo**, separados por modo: os de antes contam como da campanha (31 no PC do Pedro); um
  personagem novo nasce do modo da tela. O campo `modoDeJogo` fica no `MundoSalvo` e no `PersonagemSalvo`.
- **A sobrevivência** começa sem o Dia 0, sem a fuga e sem fase (a `Nenhuma`, na época de depois); o save volta nela, sem ir
  para o bunker (`MundoDeLakewood.Modo.cs`; o `RestaurarACampanha` respeita o modo).
- **O bug do save, a causa achada:** desde a b5e3711b, o botão Continuar do Lakewood abria a tela do Novo jogo (com um
  personagem novo e um mundo novo), e não a lista dos jogos salvos. O `MenuOnline.OnGUI` agora olha o Continuar antes. A lista
  mostra o modo de cada jogo ("Sobrevivência · dia 1 · ...") e escolhe o personagem que jogou nele.
- **O F1:** o botão "Modo: ..." troca a partida entre a campanha (vai para o bunker, com o Gus) e a sobrevivência.
- **Os testes** (`D:\Zombiegame\Trabalho-Claude\dois_modos\rodada1`, `1b` e `1c`): 13 de 14, 5 de 5 e 4 de 4; o único "não"
  (a lista do Continuar não lia o modo do mundo) foi corrigido e conferido na 1b. Os saves de teste foram apagados, e os do
  Pedro estão iguais à cópia.
- **Ainda não:** na sobrevivência, os veículos continuam na garagem do bunker e a porta dele não está trancada de verdade
  (etapas 2 e 3); a tela das regiões é da etapa 2.
- **Bug visto, de antes:** o aviso "NetworkVariable is written to, but doesn't know its NetworkBehaviour yet" ao nascerem o
  Capitão e o Gus (`LakewoodNaCena.PorOCapitao`/`PorOGus`, a identidade escrita antes do spawn). Só um aviso; não mexi.

**10/12/2026, a etapa 2 (feita e testada no Play, sem commit):**
- **A tela "ONDE VOCÊ COMEÇA"** (`Player/TelaDoLugarDeNascer.cs`): o mapa do M com as 8 regiões clicáveis e a lista ao lado
  (Woodcreek, Lakewood, Riverside, Fairview, Sullivan Farms, Matas do norte, Matas do sul, Beira do lago). O lugar dentro da
  região é sorteado (`World/LugaresDeNascer.cs`): em terra, fora dos lotes nas cidades, a 200 m da borda, fora das ilhas e
  longe de Fort Crowley, da pedreira e do laboratório; o jogador espera o chão carregar e cai num ponto plano, fora de
  telhados e da água.
- **Quando abre:** na sobrevivência, para quem chega sem um lugar salvo neste mundo (`MundoDeLakewood.VigiarOsQueChegam`); e,
  nos dois modos, ao renascer sem cama e sem núcleo de base ("ONDE VOCÊ RECOMEÇA"). Na campanha, a lista começa com "O
  bunker". Com cama, o renascer vai para a cama; sem cama e com núcleo, para perto do núcleo (`ConstrucoesNoMundo.NucleoDe`).
- **A sobrevivência sem a campanha** (`World/LakewoodNaCena.Sobrevivencia.cs`): sem o Capitão, o Gus, os moradores do bunker e
  o ataque dos rebeldes; o portão, a portinhola e a porta da casinha ficam trancados por dentro (o E diz "Trancado por dentro";
  usar dá "Ninguém responde."; o anfitrião recusa e fecha de novo); os veículos não vão para a garagem trancada (etapa 3); os
  pontos de volta (quem cai do mapa) ficam no pátio, na frente do portão.
- **O fim da campanha:** ao entrar na fase Livre vindo de uma missão, todos recebem o aviso "As missões acabaram por enquanto:
  o condado é de vocês. Agora é sobreviver." O caderno diz o mesmo na Livre e explica o modo sobrevivência.
- **O F1:** o botão "A tela das regiões (onde nascer)" abre a tela para quem está testando.
- **O teste** (`D:\Zombiegame\Trabalho-Claude\dois_modos\rodada2`): 23 de 23, 0 erros. A tela abriu no jogo novo; a Woodcreek
  e a Beira do lago deram lugares de pé no chão; 20 sorteios por região, todos em terra e longe de Fort Crowley; o renascer sem
  cama abriu a tela (sem o bunker na sobrevivência, com o bunker na campanha), e "O bunker" voltou à sala de operações. Os
  saves de teste foram apagados, e os do Pedro estão iguais à cópia.
- **Para o Pedro decidir:** o jogo novo da sobrevivência começa às 21:04 do dia 1 (o relógio de sempre do mundo novo): à noite,
  no meio da mata. Pode começar de manhã?
- **Bug visto, de antes:** de novo o aviso "NetworkVariable is written to…" ao voltar o Capitão (o F1 para a campanha).

**10/12/2026, a etapa 3 (feita e testada no Play, sem commit):**
- **Os dois lugares novos** (`Mundo/Lakewood/EspeciaisDeLakewood.cs`, os especiais "oficina" e "sitio"; gravados no
  `MapaDeLakewood.asset` pelo menu *Zombie City Cleaner/Lakewood/Docs 32: a oficina e o sítio*, `Editor/Lakewood/VeiculosDoMapaNoEditor.cs`):
  - **A oficina mecânica da Woodcreek** ("WOODCREEK AUTO REPAIR"), no lote vazio 134 da East Shore Highway, entre o posto e a
    loja de armas, de frente para o motel: o galpão com dois portões, a rampa da moto, o elevador de carro, a bancada, os pneus,
    os tambores, o compressor, o escritório, o depósito e o banheiro. Refazer a Woodcreek (`WoodcreekDeLakewood`) põe a oficina de novo.
  - **O sítio da West Shore Highway** (o lugar da perua até as fazendas existirem): um lote novo de 30 × 30 m em (1498; 4854)
    do mapa, numa lavoura plana (0,2 m de desnível), com o celeiro vermelho "FARM", a bancada, os fardos, a cerca e o bebedouro.
- **Os veículos** (`World/LakewoodNaCena.VeiculosDoMapa.cs`), só na sobrevivência: a moto cross na rampa da oficina, a
  caminhonete na garagem das ambulâncias do hospital (na vaga livre), a Fat Boy encostada na parede da recepção do motel, a
  perua no celeiro do sítio e o cupê na garagem aberta de uma casa da Lakewood (o lote 2711; sem o carro parado de sempre).
  Cada um nasce quando alguém chega a 150 m (com a obra já pronta), com 6 a 16% de gasolina e algum desgaste (vela, bateria,
  radiador, pneus, às vezes sem estepe ou sem macaco), e a chave perto: na bancada (oficina, sítio), na máquina de gelo
  (motel) ou no chão da garagem (hospital, cupê). O mapa não mostra onde estão. O save guarda quais já nasceram
  (`MundoSalvo.veiculosDoMapa`), e os veículos ficam salvos como os outros carros.
- **O teste** (`D:\Zombiegame\Trabalho-Claude\dois_modos\rodada3`, `3b` e `3c`): na 3b, 22 de 23 e 0 erros; os 5 nasceram no
  lugar, parados e de pé, com pouca gasolina, e o save guardou os 5. A falha: a chave que fica em cima de um móvel caía no chão,
  porque a colisão do móvel ainda não existia; agora ela fica na altura do tampo (a 3c deu 4 de 4). Antes disso, a Cross e a
  Fat Boy estavam trocadas (o índice 2 é a Cross, o 3 é a Fat Boy), corrigido na 3b. Os saves de teste foram apagados, e os do
  Pedro estão iguais à cópia.
- **Para o Pedro ver:** as fotos na `rodada3b` (a oficina por dentro e por fora, o motel, o hospital, o cupê e o sítio).

**10/12/2026, a etapa 4 (feita e testada no Play, sem commit):**
- **As vagas:** o plano do Lakewood (`Mundo/Lakewood/BeiraDeLakewood.cs`) não marca mais 3 quebrados fixos; ele dá as vagas
  (`ObjetosDaEstrada.Candidatos`): todo carro do acostamento das **rodovias e das secundárias** a mais de 400 m da casa da
  partida (39 no mapa de hoje). A cópia no mundo (`World/BeiraDoMapa.cs`) leva as vagas junto.
- **O sorteio por partida** (`Sobreviventes/CarrosQuebradosDoMundo.cs`): o anfitrião sorteia de **10 a 12** vagas pela semente
  da partida, a 900 m ou mais umas das outras (sem vagas bastantes, 600 m), e manda para todos (`_vagas`, uma NetworkList);
  cada máquina aplica (`ObjetosDaEstrada.PorOsQuebrados`, e o `PecasDosCarrosDoMundo` refaz o macaco erguido e a roda sem pneu).
- **A mudança de lugar:** um carro resolvido (ajudados, mortos ou hostis) começa a contar os dias; depois de **2 a 4 dias**,
  dá lugar a outro, numa vaga livre a 1 km ou mais da velha, quando ninguém está a menos de 300 m da velha nem a 600 m da nova.
  O carro velho fica como estava (`PecasDosCarrosDoMundo.Fixar`: o macaco e a roda sem pneu continuam lá). A cena nova
  recomeça esperando um pneu.
- **O save:** cada carro quebrado guarda a vaga, o dia em que se resolveu e a espera (`CarroQuebradoSalvo.vaga/resolvido/espera`).
  Um save de antes (os 3 fixos, sem vaga) recomeça as cenas em lugares sorteados.
- **O F1** (aba Gente, CARRO QUEBRADO): o texto diz em quantos dias o carro muda; o botão "Mudar de lugar agora" troca o mais
  perto sem esperar.
- **E mais:** o rastejante não aparece embaixo do carro quebrado também no Lakewood (`ZombieManager.Povoamento`).
- **O teste** (`D:\Zombiegame\Trabalho-Claude\dois_modos\rodada4`): 19 de 19, 0 erros. 11 sorteados entre 39 vagas, a 923 m ou
  mais uns dos outros, todos com o macaco erguido; os dois apareceram no carro; resolvido, com o jogador perto não mudou, e
  longe mudou para outro trecho a 4,8 km, com o velho como estava; o save e o Continuar trouxeram as mesmas vagas. Os saves
  de teste foram apagados, e os do Pedro estão iguais à cópia.
- **Visto no teste:** ao carregar um mundo salvo, o log diz uma vez "11 sorteados" antes de o save trocar pelas vagas dele (o
  sorteio sai igual, pela semente da partida). Não atrapalha.

**10–11/12/2026, as etapas 5 a 8, a Parte B inteira (feitas e testadas no Play, sem commit):**
- **O projeto** ficou em `D:\Zombiegame\Trabalho-Claude\parte_b\projeto.md` (13 seções: os donos dos arquivos, os contratos, os
  números, os textos, o save, o F1 e o plano de teste). Vale nos dois modos, mas nada aparece no Dia 0, na Woodcreek de antes nem
  na fuga (`RegrasDaParteB.Ligada`). A `VersaoDaRede` passou de 42 para 43. O F1 ganhou a aba **Refúgio** (as ações de teste
  0 a 82; 80–82 mexem no relógio).
- **O refúgio** é um lugar fixo: o primeiro núcleo da base que teve um morador. Fica no save e não pula para outro núcleo.
  Enquanto houver gente morando, o núcleo não pode ser apagado ("Tem gente morando neste refúgio …"), e o E no núcleo mostra
  "Refúgio: 4 de 8 moradores".
- **Etapa 5, os acampamentos da mata** (`Sobreviventes/AcampamentosDaMata*.cs`, `PlantaDaMata.cs`, `FumacaDaMata.cs`,
  `ConversaDaMata.cs`, `Sobrevivente.Mata.cs` e `.Atividade.cs`):
  - de 8 a 12 por partida, sorteados pela semente, a 800 m ou mais uns dos outros, na mata ou no campo, longe da estrada;
  - quando o sorteio estrito não chega a 8, ele afrouxa em degraus: clareira > 0,5, depois > 0,4, depois 600 m entre
    acampamentos. O log `[Mata]` diz o degrau usado. Em 300 sementes, todas deram entre 8 e 12;
  - cada um tem de 2 a 4 barracas em volta da fogueira e de 2 a 4 pessoas: o vigia de pé com a arma, os outros sentados,
    cozinhando, consertando ou cortando lenha, e dormindo à noite. As peças montam a 160 m e saem a 210 m; as pessoas, a 110 m;
  - **a fumaça** é vista de dia até 700 m e o brilho da fogueira à noite até 400 m. Ela é desenhada a no máximo 85% do far da
    câmera (150 m), do mesmo tamanho na tela, como os raios do clima, com o shader `ClimaParticula`;
  - **os pedidos:** comida, remédio, um item ou limpar os zumbis (uma horda de 8 a 12). Cumprido, o acampamento vira amigo e dá
    a dica de outro acampamento (uma marca no mapa). Os dois do carro quebrado, depois do pneu, às vezes contam da fumaça;
  - um tiro sem querer dá só "Cuidado com a mira!"; um segundo acerto em 10 s, ou uma morte, deixa o acampamento hostil para
    sempre. Um acampamento sem ninguém fica vazio: a fogueira apagada e a marca "Acampamento vazio";
  - ninguém renasce a menos de 80 m de um acampamento (`LugaresDeNascer.Evitar`).
- **Etapa 6, o recrutamento** (`RefugioDoMundo.cs` e `.Recrutamento.cs`, `ConversaDeRecrutar.cs`,
  `SobreviventesDoMundo.Recrutamento.cs`, `Sobrevivente.Partida.cs`):
  - quem foi ajudado (os do carro depois do pneu, os da mata depois do pedido) ganha "Tenho um refúgio. Quer vir com a gente?";
  - são 4 argumentos com a chance escrita (segurança, comida, amizade e presente, que gasta 1 item). A base é 35 no carro e 25
    na mata, +40 no preferido e −15 no oposto, entre 5% e 95%. A saudação dá a dica do preferido;
  - sem núcleo, a pessoa explica e o HUD diz como fazer um. Se recusar, só tenta de novo no dia seguinte, e o carro dela não muda
    de lugar enquanto isso. Se aceitar, sai andando e some sem ninguém ver, e horas depois chega ao refúgio, com aviso;
  - com o refúgio cheio, ela espera no lugar por até 5 dias. O limite é 3, 5, 8, 12 ou 16, pelo nível do núcleo do refúgio.
- **Etapa 7, as construções do refúgio** (`Loot/ConstrucoesNoMundo.Refugio.cs` e `.Refugio.Malhas.cs`, os itens 241 a 246):
  - os 6 kits saem da mesa de oficina, todos com o fantasma, o giro (R e a roda) e o clique novo, e só montam dentro da área de
    um núcleo (o anel laranja no chão):
    - bancada de conserto (N1): tira 30 do desgaste da arma por 2 sucatas, nunca abaixo de 20;
    - depósito 10 × 8 (N1): uma estante virtual de número 63000+;
    - horta (N2): 3 latas de milho a cada 24 h;
    - enfermaria (N2): 1 atadura trata 35 de vida (50 com o gerador), a cada 6 h por personagem;
    - torre de vigia (N3): a plataforma a 3,2 m, com a escada;
    - gerador (N3): o galão abastece, acende as luzes no escuro, gasta 0,5 L/h e faz barulho;
  - a cama de sempre, montada na área, vira cama de recrutado.
- **Etapa 8, os recrutados trabalhando** (`RefugioDoMundo.Fichas.cs`, `.Trabalhos.cs` e `.Corpos.cs`,
  `Sobrevivente.Refugio.cs`, `ConversaDoRecrutado.cs`, `UI/CadernoDeMissoes.Refugio.cs`):
  - cada um tem uma ficha (nome, roupa, preferência, trabalho, fome, cansaço e vida) e um tique por hora do jogo;
  - comem do depósito (o milho primeiro) e dormem nas camas das 22 h às 6 h; o guarda dorme das 10 h às 18 h;
  - os trabalhos:
    - **coletor** (8 h–17 h): traz material, metade das vezes comida, e morre fora com 6% de chance;
    - **explorador** (7 h–19 h): marca um lugar novo no mapa M e morre fora com 9% de chance;
    - **guarda:** fica no portão, na torre ou num posto da borda, e luta com zumbis e gente hostil, sem atirar nos jogadores;
    - **descanso:** fica na base e colhe a horta;
  - também dá para dispensar um recrutado;
  - os corpos aparecem a 150 m e somem a 180 m, com uma âncora do NavMesh no refúgio. Quem sai anda até sumir sem ninguém ver;
  - o caderno de missões tem a página do refúgio (os moradores, os trabalhos e quem está fora).
- **Os testes no Play** (pastas `teste_C5`, `teste_C7`, `teste_C6`, `teste_C8`, `conserto_fumaca`, `conserto_sorteio_saida` e
  `regressao`, em `D:\Zombiegame\Trabalho-Claude\parte_b\`): os 71 casos da seção 9 do projeto passaram (no C5.15, as peças saem a 210 m e não a 200 m, como o código manda). A regressão final deu
  75 de 75, com 0 erros do jogo, e o save e o Continuar trouxeram tudo de volta: a mata, as construções, o depósito, os
  candidatos, as fichas e os corpos. Os saves de teste foram apagados, e os do Pedro estão iguais à cópia. **A rede com um
  cliente não foi testada**, porque o harness tem só o anfitrião.
- **Os bugs achados no Play e corrigidos:**
  - a fumaça invisível: o cone soltava de lado, a coluna ficava além do far, havia a neblina e o material era duro;
  - quem aceitava o convite num morro ficava parado à vista, porque o destino estava fora do NavMesh (`SaidaPeloNavMesh`);
  - quem chegava a uma borda antes dos 60 m ficava ali para sempre;
  - o morador que saía e o dispensado tinham o mesmo problema;
  - quem voltava da coleta nascia fora do NavMesh num morro;
  - o guarda não chegava ao posto num morro, porque o posto estava no ar;
  - o guarda ignorava zumbis a mais de 9 m (`Sobrevivente.Cabeca.cs:319`);
  - a escada da torre não subia com o chão mais baixo na frente (ganhou 3 degraus enterrados);
  - o log "[Mata] Fumaça: 0 colunas" saía no menu.
- **Para o Pedro decidir:**
  - **os padrões do projeto:**
    - a chance em % na conversa;
    - a luz do gerador não afasta os Ocos;
    - a enfermaria gasta atadura;
    - o milho é a lata;
    - os recrutados ficam separados dos moradores do bunker;
  - **a torre:**
    - ela nasce virada para quem monta, com a escada em cima dele (o `GiroDaSombra` de 180°);
    - desmontar pelo pé da escada não funciona (o limite de 4,5 m do `DesmontarDaBaseRpc`);
    - "Suba pela escada" aparece mesmo em cima;
    - com mais de ~0,8 m de desnível, a escada não sobe e o fantasma aceita;
  - **o guarda:**
    - a pistola de sucata com pente de 1 quase não mata da torre, e os pinheiros tapam;
    - um zumbi a mais de 40 m de todo jogador é ignorado;
    - os invasores também atiram no jogador perto do guarda;
    - o cansaço dele vai até 96;
    - quem vira guarda à tarde vai dormir na hora;
  - um NPC olhado o tempo todo às vezes não some.
- **Bugs vistos, sem conserto:**
  - com a conversa aberta, a entrega mostra "(você tem 0)" até reabrir;
  - no cliente, as perguntas podem ficar velhas logo depois de uma resposta (sem teste com cliente);
  - o aviso "NetworkVariable is written to…" quando nascem os da mata e os recrutados (a identidade escrita antes do spawn, o
    mesmo padrão dos spawners antigos): só um aviso.

**11/12/2026, o plano da Parte C:** feito a partir de 5 leituras do código e 3 planos comparados (o de menos risco foi
a espinha), e aprovado pelo Pedro com as recomendações: está no `Docs/33-A-Parte-C.md`. Antes da etapa 1, um commit com todo
o trabalho pendente (as Partes A e B e o das outras sessões), sem os vídeos.
