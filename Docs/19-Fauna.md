# A fauna dos EUA (12/11/2026)

O pedido: a fauna americana no mapa que já existe (o lago e a mata), com a cadeia alimentar à vista, a caça (o tiro, a
carcaça, carnear com a faca, assar na fogueira) e os peixes americanos. O plano foi aprovado pelo Pedro em 5 etapas:

1. **a base e o veado** (feita, 12/11/2026): o gerenciador, a rede, a mente, os sentidos, o povoamento por região, a caça;
2. **os predadores** (feita, 12/11/2026): lobos e coiotes em matilha, os ursos e o coelho (a seção da etapa 2, abaixo);
3. **a água** (feita, 12/11/2026): os peixes americanos, o salmão, o urso pescando, o castor, o alce, os patos, os gansos e a
   águia (a seção da etapa 3, abaixo);
4. **a noite e os detalhes** (feita, 12/11/2026): o sapo, a cascavel, o guaxinim no lixo, o gambá (o cheiro chama os
   zumbis), o urubu nos restos, o esquilo, o peru, os vaga-lumes e os olhos na lanterna (a seção da etapa 4, abaixo);
5. **o futuro, a caça ao ver e os lugares** (feita, 13/11/2026): a cobra caça o sapo, o urso caça o salmão (e come deitado;
   desde 14/11, a mãe dá o peixe aos filhotes), o sapo come o vaga-lume; as cavernas dos ursos, as tocas dos coiotes e os brejos; o veado no farol,
   o atropelamento dos bichos e o filhote órfão (o gancho de domar) (a seção da etapa 5, abaixo).

As decisões do Pedro: a população cai com a caça, **nunca a zero**, e volta sozinha ("não quero que morram para sempre");
os zumbis não atacam os bichos, e os bichos fogem dos zumbis; os bichos não morrem de fome; o ambiente não favorece o
jogador, e a sorte conta (a investida do alfa é uma chance). **Os modelos são provisórios**: os três cervos vêm do
Blender, e o resto são caixas simples, só para diferenciar ("depois eu vou trocar todos por outros modelos").

## O que existe (a etapa 1)

- **`Fauna/Especies.cs`**: as 19 espécies (`Especie`), as variantes (adulto, macho, fêmea, filhote), o corpo (quadrúpede,
  ave, sapo, cobra, peixe), o jeito de viver (rebanho, matilha, sozinho, pequeno) e os `DadosDaEspecie`: os tamanhos, as
  velocidades, os sentidos (visão, ouvido, faro), a distância de fuga, o tamanho do grupo, o que a carcaça dá, os habitats
  e as marcas `noturno`, `domavel` e `noMundo`. Saem sozinhos no mundo o veado (etapa 1), o lobo, o coiote, os dois
  ursos e o coelho (etapa 2); as outras espécies existem para o F1 e as próximas etapas.
- **`Fauna/FaunaDoMundo.cs`** (um MonoBehaviour comum, não um NetworkBehaviour): nasce pelo `VigiaDaFauna` quando a rede
  está ouvindo e o `MundoDaPartida` está gerado e pronto. No anfitrião, ele pensa (de 0,3 a 3 s, pela distância), anda
  (até 170 m) e anima (até 140 m) cada bicho; nos clientes, segue as cópias.
  - `Acertar` (o tiro e o golpe), `Carnear`, `Matar`, `Golpear` (o ataque num jogador; a cabeçada do alfa);
  - o F1: `PorPerto` (um grupo a ~18 m, **distraído por 10 s**: o veado foge a 40 m), `FilaDeTodos` (um de cada espécie,
    parados lado a lado a 9 m), `MatarOMaisPerto`, `TirarTodos`, `Resumo`.
- **`Fauna/FaunaDoMundo.Rede.cs`**: a mensagem com nome "ZCC.Fauna" (anfitrião → clientes), 13 bytes por bicho: o id, a
  geração, a espécie, a variante, a posição em cm (relativa ao jogador que recebe), o giro, o estado (com os bits ferido,
  carneado e alfa) e a velocidade. Perto (até 30 m) vai todo pacote; até 90 m, um a cada 3; mais longe, um a cada 6. A
  cópia some se fica 2 s sem notícia. Os pedidos dos clientes (o acerto e o carnear) são RPCs do `JogadorRede.Fauna.cs`.
  **A `VersaoDaRede` foi para 22.**
- **`Fauna/FaunaDoMundo.Povoamento.cs`**: os veados nascem de 95 a 190 m dos jogadores (2 rebanhos por jogador, na beira
  da mata) e somem a 270 m. A população de cada região de 512 m cai com a caça (o piso é 15%) e volta 3,5% por hora do
  jogo (~1 dia para encher); fica no save do mundo (`MundoSalvo.fauna`).
- **`Fauna/FaunaDoMundo.Sentidos.cs`**: o faro com o vento (o `_ZccVento`), o ouvido (os passos, agachado, o Passos leves),
  a visão (a noite, a lanterna, embaixo das árvores, a linha de visão) e os zumbis (os não petrificados: 24 m de dia, 14 m
  à noite). Os bichos ouvem os barulhos do `ZombieManager.Barulho` no dobro do raio.
- **`Fauna/Bicho.cs` e `Bicho.Mente.cs`**: o bicho e a mente. O rebanho pasta, troca de pasto, faz a vigia (levanta a
  cabeça e olha em volta), deita à noite; o perigo no meio do caminho (da fuga à visão) dá o alerta (para, olha; a chance
  de fugir cresce com a aproximação); perto demais, foge (o grupo foge junto, atrás do líder). O alfa, com filhote no
  grupo, às vezes investe (`ChanceDaInvestida` 35%, 45 s entre uma e outra). O ferido sangra (o rastro de sangue no
  chão), foge mais cedo e pode morrer longe; às vezes estanca.
- **`Fauna/ModelosDosBichos.cs` e `AnimacaoDoBicho.cs`**: os modelos e a animação feita na hora (andar, trotar e galopar
  pelas fases das patas, a cabeça pela pose, a cauda em bandeira do veado, as orelhas, as aves, a cobra, o peixe, o sapo,
  a morte). Os cervos vêm dos prefabs `Art/Fauna/Resources/Fauna/Cervo_Macho|Femea|Filhote` (o `Blender/Fauna/familia.py`
  -- unity e o menu Zombie City Cleaner > Fauna > Montar os cervos); sem eles, e para as outras espécies, as caixas. Cada
  parte tem um colisor na camada 14 (Fauna) e um `ParteDoBicho` (a cabeça vale mais no tiro).
- **A caça**: o tiro e o golpe nos bichos (`ArmaJogador.Fauna.cs`); morto, o bicho vira a carcaça (`Carcaca`): com a faca
  na mão, segure E (8 s no veado; o filhote, 60%). O veado dá 4 carnes cruas, 1 couro e 1 gordura (o filhote, a metade);
  o que não cabe fica no chão. XP: 6 na caça grande, 1 na pequena, 2 por carnear. A carcaça apodrece em 48 h do jogo; a
  carneada some logo.
- **Os itens** (`Loot/Itens.cs`, 134 a 137): a carne crua (pode fazer mal, como o peixe cru), a carne assada (a receita de
  fogo: 1 crua na fogueira acesa), o couro e a gordura (para receitas futuras). Os modelos são provisórios, feitos no Play
  pelo `Loot/ItensDaCaca.cs`: caixinhas pintadas pela paleta, e o ícone e a foto desenhados delas.
- **O F1, aba Fauna** (`UI/MenuDoDesenvolvedor.Fauna.cs`): o resumo, um botão por espécie, matar ou ferir o mais perto, a
  faca na mochila, 3 carnes cruas, tirar todos, ver os nomes e os estados em cima dos bichos, a fila de todos e a região
  de volta a 100%.

## O teste no Play (12/11/2026)

Três roteiros (`D:\Zombiegame\Trabalho-Claude\fauna\teste_fauna*.cs`, fotos e registros em `play`, `play2`, `play3`):
o povoamento natural (16 veados em volta), o rebanho do F1 (distraído pasta a 10–18 m; sem a distração, foge na hora),
o alerta e a fuga a 9 m, o tiro (pelo caminho do dono, `AcertarBicho`), a carcaça, o carnear pela rede com a mochila
(4/1/1), o ferido fugindo e sangrando, a região a 95% depois de uma morte e a fila das 19 espécies. 0 erros.

Dois defeitos achados e corrigidos no teste: os 4 itens novos entraram sem nome de modelo e ficavam sem tamanho (não
cabiam na mochila, e a carne caía no chão); e o cubo das caixas estava do avesso (o triângulo 0-2-1: de fora se via o
lado de dentro), conferido com o `RecalculateNormals`.

## A etapa 2: os predadores (12/11/2026)

- **O papel na cadeia** (`Especies.Papel`): a presa foge (`Bicho.Mente.cs`, o `PensarPresa`), a matilha caça
  (`Bicho.Matilha.cs`) e o urso avisa e ataca (`Bicho.Urso.cs`). O `Bicho.Pensar` escolhe pela espécie. Cada espécie tem
  agora `gruposPorJogador`, `raridade` (a chance de um grupo que falta nascer a cada volta do povoamento: o lobo 0,02, o
  coiote 0,035, o urso-negro 0,015, o pardo 0,01; o coelho 0,4, até 3 grupos) e `mordida`.
- **Os sentidos** (`FaunaDoMundo.Sentidos.cs`): a parte das pessoas virou o `PerceberGente`. A presa foge do predador que
  caça (correndo: notado até a visão dela) ou que passa perto (60% da distância de fuga); o coiote foge do lobo e do urso;
  o lobo, do urso bem perto (`Teme`).
- **A matilha** (o lobo, 4 a 7 com o casal alfa e às vezes um filhote; o coiote, 3 a 5):
  - vaga atrás do líder (o pasto novo a 40–110 m) e deita de dia;
  - **a caça entre eles** (`TentarCaca`, a cada 15–30 s do líder): só com alguém a até 160 m para ver (os bichos não
    morrem de fome), por sorteio (de dia 15%, à noite 50%), a presa mais fácil a até 100 m (o filhote e o ferido valem
    como se estivessem mais perto; o lobo caça o veado, o coelho e o filhote do alce; o coiote, o coelho e o filhote do
    veado). À noite o lobo uiva antes (o uivo tira 2,5 da mente de quem está a até 250 m). A matilha **espreita** devagar
    de cabeça baixa até uns 32 m e então dispara de lado, cercando; cada um corre com o seu fôlego (80–97% da corrida) e
    cansa depois de 15 s; a presa cansa depois de 10 s de fuga. A mordida na presa a faz sangrar e fugir até cair (a
    morte natural não baixa a população da região). Depois come na carcaça de 1 a 3 minutos (o `Bicho.Restante` cai:
    carneada depois, dá menos carne e gordura; abaixo da metade, o couro rasgou);
  - **a gente**: de dia foge (a distância de fuga); à noite fica olhando de longe e acompanha a uns 30 m. Caçando, não
    para para olhar quem está longe e só foge de quem chega a menos da metade da fuga;
  - **o cerco** (`PodeAtacar`): só à noite (o escuro acima de 0,55), em matilha (2 adultos; o coiote, 3), quem está
    ferido (sangrando ou com menos de 50 de vida) ou sozinho (ninguém a 30 m), fora do carro e do teto, longe do fogo. O
    sorteio a cada 5 s (o lobo 60%, o coiote 35%, mais 20% no ferido) começa com o rosnado e o susto (4 a 7 na mente). A
    roda a 9 m (o coiote, 11 m) gira devagar; o líder manda um de cada vez dar o bote (a cada 2,5–5,5 s; o coiote 4–8 s),
    o que está mais atrás de quem é cercado. A mordida vai nas pernas (65%) e nos braços (o `TipoDeGolpe.Mordida`: a
    ferida e a infecção do sistema dos membros). No fogo (a lista de fogos do `ZombieManager`), a roda fica na beira dele e
    ninguém morde. Largam com o dia, o carro, o teto, a queda do jogador e a matilha sem 2 adultos;
  - **o tiro** espanta com chance (por tiro, a matilha toda: o coiote 55%, o lobo 25%); o ferido foge; **matar o alfa**
    (ou o líder) desfaz a matilha: todos fogem e não cercam ninguém por 5 minutos.
- **O urso** (o macho sozinho; a mãe com 1 ou 2 filhotes, que vão atrás dela e se escondem nas costas dela no perigo):
  - fuça o chão e dorme à noite (os filhotes deitam junto);
  - **quando ataca**: provocado (ferido por alguém: o negro 50%, o pardo 85%, direto, sem aviso), assustado de perto
    (alguém a menos de 12 m sem ele ter notado gente por 20 s: 35% / 70%) ou alguém a menos de 20 m dos filhotes
    (60% / 90%). Um sorteio por encontro. De resto, vai embora (o negro 65%, o pardo 35%) ou fica olhando de pé, e quem
    insiste chegando a 15 m pode levar o aviso;
  - **o aviso**: de pé, bufa e bate os dentes (1,5 a 3,5 s; o susto de 4 a 6 na mente). Quem se afasta a mais de 25 m o
    acalma; quem chega a 5 m ou sai correndo (70%) faz ele vir;
  - **o falso ataque** (o negro 50%, o pardo 30%; perto do fogo, metade das vezes o fogo o segura): corre e para a 3–5 m e
    volta a avisar;
  - **o ataque**: o rugido, a patada (60%, o corte) ou a mordida, de 2 a 4 golpes (a cada 1,1–1,7 s), com o empurrão que
    joga longe (o `JogadorRede.EmpurraoDoBicho`: o `Arremessar` e o tremor na máquina do dono); o pardo quebra um osso
    em 12% (o negro, 5%). Depois vai embora. Abaixo de 30% da vida, foge. O tiro faz o negro desistir às vezes (30%);
- **O golpe no jogador** (`FaunaDoMundo.Golpear`): o dano pela `mordida` da espécie (a fêmea 85%, o filhote 40%); a
  cabeçada do veado e do alce no tronco, com o empurrão.
- **Os sons provisórios** (`Fauna/SomDosBichos.cs`, feitos em código como os do `Combat/Efeitos.cs`): o bufo do veado (no
  alerta e na fuga), o uivo do lobo (ouvido a 420 m), o coro do coiote, o rosnado, a mordida, o bufo e os dentes do urso,
  o rugido, a patada e o guincho do coelho. O anfitrião toca e manda a quem está no alcance a mensagem "ZCC.FaunaSom"
  (`FaunaDoMundo.Sons.cs`). **A `VersaoDaRede` foi para 23.**
- **A animação**: o urso fica de pé no alerta (o corpo gira em volta do quadril; as patas de trás a prumo), e a matilha
  espreita de cabeça baixa.
- **O F1**: "Lobos caçando" e "Coiotes caçando" (as presas a 45 m na frente, a matilha a uns 70 m espreitando a mais fácil,
  e ninguém nota quem pediu por 45 s) e "A matilha mais perto me cerca" (vale de dia). O "Meia-noite" do F1 serve para
  ver a matilha decidir sozinha. Os nomes em cima dos bichos dizem "caçando", "cercando", "dando o bote", "comendo",
  "farejando", "de pé, avisando" e "atacando".

**O teste no Play (12/11/2026, `teste_fauna4.cs` e `teste_fauna5.cs`, fotos em `play4` e `play5`):** 0 erros. Os lobos
espreitaram, dispararam e derrubaram um filhote de veado em 18 s e comeram (a carcaça carneada depois deu 2 carnes e 1
couro, sem gordura); os coiotes pegaram um coelho depois de 20 s de zigue-zague. O cerco de dia pelo F1 mordeu de 10 a 12
por vez; matar o alfa fez os outros fugirem. À noite, a matilha posta pelo F1 decidiu sozinha cercar e morder. A ursa-parda
de surpresa ficou de pé, avisou e deu 4 patadas de 38 (com sangramento) e foi embora; a ursa-negra baleada veio direto, deu
2 patadas de 25 e saiu. No primeiro teste, a matilha parava para olhar o jogador longe em vez de caçar, e a presa a menos
de 40 m fugia dele: a caça passou na frente de olhar a gente, entrou a espreita e o F1 pôs tudo mais longe.

## A etapa 3: a água (12/11/2026)

- **Os peixes americanos** (`Loot/Itens.cs`, os mesmos números: o save não perde nada): a perca-sol (era o lambari), a
  truta-arco-íris (a tilápia), o black bass (o tucunaré) e a truta-dourada (o dourado). Os modelos e os ícones ainda são os
  antigos. **O bagre** é novo (o item 138): no fundo e à noite (de 3% no raso de dia a ~30% no fundo de noite,
  `PescaJogador.SortearPeixe`), assa na fogueira (2 peixes assados), faz mal cru como os outros, os comerciantes compram
  (8). O modelo, o ícone e a foto são provisórios (`Loot/ItensDaCaca.cs`). O Peixe grande e o Mestre pescador falam dos
  nomes novos.
- **O meio de cada um** (`Especies.Meio`): terra, água (o peixe: a terra é parede), anfíbio (o alce, o castor; as aves da
  água boiam) e ar (a águia). A altura de cada um (`Bicho.Agua.cs`, `AlturaDe`): o peixe uns 30 cm embaixo da superfície, a
  ave boiando, o anfíbio nadando onde não dá pé (o lombo a 80% da altura), o castor mergulhado, a ave voando. Os clientes
  acham a pose de nadar e de voar pela posição.
- **O lago** (`FaunaDoMundo.Agua.cs`): o mundo gerado tem um lago (`DadosDoMundo.Lago`). Os pontos na água pela fundura, a
  margem, a água mais perto. Os da água nascem no lago, se ele estiver no anel do povoamento (`LugarNaAgua`).
- **O salmão**: cardumes no raso (0,6 a 1,8 m), pulando de vez em quando (o respingo); foge de quem chega a 4 m.
- **O urso pescando** (`Bicho.Pesca.cs`): de dia, calmo, com um cardume a até 70 m, às vezes vai pescar: entra no raso (até
  0,9 m), espera de cabeça baixa e dá a patada na água (de 4 a 9 s); com um salmão a até 2,8 m, pega em 40%; leva até a
  margem e come (15 a 30 s).
- **O castor** (`Bicho.Castor.cs` e `FaunaDoMundo.Castores.cs`): a família vive na toca (no máximo 2 no lago, no raso),
  que cresce com os dias (5% por dia) e com os galhos (1,2% cada), e fica no save (`MundoSalvo.tocasDosCastores`). Um
  adulto vai roer uma árvore da beira (a até 35 m da toca): o tempo é da árvore (90 s somando os castores); ela cai pelo
  sistema do machado (`MundoDaPartida.DerrubarPeloCastor`, sem toras) e fica o toco roído em ponta de lápis
  (`MundoSalvo.arvoresRoidas`). Depois leva um galho até a toca. Assustado (a 15 m), corre para a água, bate a cauda e
  mergulha por 10 a 25 s. A represa fica para quando houver riacho.
- **As casas dos bichos** (a toca, o toco roído, o ninho): desenhadas em cada máquina (caixas); a mensagem "ZCC.FaunaCasas"
  manda a cada 3 s as que estão a até 320 m de cada cliente.
- **O alce**: o macho sozinho ou a mãe com o filhote (às vezes dois), na margem; come no raso metade das vezes e atravessa
  nadando. A mãe com filhote investe em quem chega a 22 m (60%), de orelhas para trás, e pisoteia (35, com o empurrão); o
  macho investe quando é ferido (60%). O mugido no alerta e na investida.
- **Os patos e os gansos**: o bando boia e mergulha a cabeça; com o tiro, gente a menos da fuga (25 m; o ganso 18 m), o
  zumbi ou o predador, decola grasnando (de 12 a 24 m de altura), voa uns 10 a 16 s e pousa em outro ponto do lago, longe
  do perigo (o bando junto). Metade dos bandos de gansos tem **o ninho** na margem: a fêmea choca, e o macho avança
  grasnando (de asas abertas) em quem chega a 9 m dele, bica (3, nas pernas, com um empurrão) e volta; larga quem se
  afasta a 15 m. **O V dos gansos**: de 4 a 9 minutos, de dia, um V de 7 a 11 passa a ~55 m por cima de um jogador.
- **A águia-careca**: roda a 40 m sobre o lago; de 25 a 70 s, mergulha num ponto fundo, sai com o peixe nas garras
  (o bit "carregando" vai pela rede) e volta a rodar depois de 15 a 25 s. O tiro perto a faz subir e ir embora.
- **Os sons provisórios novos**: o respingo, o pato, o ganso, o grito da águia, a cauda do castor e o mugido do alce.
- **O F1**: "Ir para o lago" (a margem mais perto), "Gansos em V", "Urso pescando" (um cardume no raso e um urso-pardo na
  margem, que vai pescar) e "Castor rói rápido" (a árvore cai em ~8 s de roída). Os botões das espécies da água põem o
  grupo no lago, perto de quem pediu.
- **A `VersaoDaRede` foi para 24.**

**O teste no Play (12/11/2026, `teste_fauna6.cs`, fotos em `play6`):** 0 erros. A ursa-parda entrou no raso, pegou um
salmão em 20 s e foi comer na margem; os patos decolaram com o tiro (a 15–25 m de altura) e pousaram de novo no lago; o V
de 8 gansos passou a 55 m; a águia rodou a 40 m, mergulhou e saiu com o peixe; 4 castores roeram uma árvore até cair (o
toco roído apareceu), levaram os galhos e, assustados, correram para a água e mergulharam; a mãe alce investiu a 7 m e
pisoteou (−27). O ninho dos gansos não saiu nesse teste (a margem era procurada a até 35 m do bando, que boiava mais
longe): agora ele vai na margem mais perto, na direção do bando. **Essa correção ainda não foi vista no Play.**

## A etapa 4: a noite e os detalhes (12/11/2026)

- **Os bichos da noite** (`FaunaDoMundo.Noite.cs`): o sapo, o guaxinim e o gambá só nascem à noite; de dia, os que sobraram
  somem quando ninguém está a 60 m.
- **O sapo** (`Bicho.Noite.cs`): na beira do lago, parado, pulando de vez em quando. O coro coaxa e cala por 20 a 35 s
  quando alguém chega a 12 m; ele foge para a água. Come o vaga-lume que passa perto (a língua estica por um instante).
- **A cascavel**: enrolada nas pedras e no campo. Com gente a 5 m, o chocalho (o aviso); a 1,6 m, o bote. **O veneno**
  (`Player/VidaJogador.Veneno.cs`, sem item novo): uma em quatro picadas é seca; nas outras, o membro picado perde de 25 a
  40 de vida em 240 s, com a dor na mente e o enjoo. O curativo não cura (passa sozinho), mas o veneno pode matar quem já
  está fraco. O símbolo "Envenenado" fica até passar. Ela também dá o bote no sapo e o engole.
- **O guaxinim**: à noite, vai às lixeiras da cidade (`DadosDoMundo.Objetos`), derruba (o barulho da lata) e revira; o lixo
  espalhado fica um dia do jogo (vai na mensagem "ZCC.FaunaCasas"). Com gente perto, sobe na árvore.
- **O gambá** (o de listra): com gente a 6 m, o aviso (a cauda levantada, as patas batendo). Quem chega a 3 m, ou ainda está
  a menos de 4,5 m atrás dele quando o aviso acaba, leva o espirro. **O cheiro** (`Player/JogadorRede.Fauna.cs`, o
  `Fedor`): 10 minutos reais (na água sai 6 vezes mais rápido); enquanto dura, os zumbis sentem o jogador de 70 m
  (`ZombieManager.Cheiro`, sem o evento da fauna). O símbolo "Fedendo".
- **Os restos dos corpos** (`Zombies/RestosDosCorpos.cs`, a decisão do Pedro no plano): o corpo do zumbi que ia afundar
  vira um resto parado (a malha congelada na pose, sem física). Ficam os últimos 20, por 10 minutos reais, e então afundam
  devagar. Cada máquina tem os seus (os corpos são só visuais).
- **O urubu**: o bando chega a um resto (o corpo do zumbi ou a carcaça) uns 25 s depois e roda alto; desce para comer
  quando ninguém está a 30 m e sobe quando alguém chega. A carcaça perde um pouco a cada bicada; o bando vai embora quando o
  resto some.
- **O esquilo**: no chão perto das árvores; com perigo, corre para o tronco mais perto, sobe (de 3 a 6 m) e chia o alarme.
- **O peru**: o bando no campo (como a presa) e o glu-glu; à noite, dorme nas árvores.
- **Os vaga-lumes** (`Fauna/VagaLumes.cs`, em cada máquina): ao anoitecer e à noite, no campo, na rebrota e na beira da
  mata, até 70 pontinhos em volta da câmera (de 4 a 40 m), boiando perto do chão e piscando cada um no seu ritmo. A chuva
  apaga todos.
- **Os olhos na lanterna** (`Fauna/Bicho.Olhos.cs`, em cada máquina): à noite, quando a lanterna do jogador desta máquina
  aponta para o bicho (num cone de ~16°, até 70 m, sem nada na frente, o bicho virado para cá), os dois olhos brilham na
  cor de cada um (o veado verde-branco, o lobo e o coiote amarelo-verde, o urso laranja, o guaxinim amarelo...).
- **Os sons provisórios novos**: o coaxar, o chocalho, o chiado do esquilo, o glu-glu, a lata, o espirro e o urubu.
- **O F1**: os botões dos bichos novos e "Urubus no corpo mais perto" (o bando agora, sem esperar). Os bichos de terra que
  o F1 põe perto procuram o chão seco (antes, perto do lago, podiam cair na água).
- **A `VersaoDaRede` foi para 25.**

**Os testes no Play (12/11/2026, `teste_fauna7.cs` e `teste_fauna8.cs`, fotos em `play7` e `play8`):** 0 erros. Os
vaga-lumes acenderam à noite (7 em volta); a cascavel picou (o veneno de 240 s tirou vida aos poucos); o gambá avisou e
espirrou (o cheiro de 600 s); o guaxinim derrubou a lixeira (o lixo espalhado apareceu); os olhos do veado acenderam na
lanterna quando ele olhou para cá; 5 urubus chegaram à carcaça, rodaram a 35 m, pousaram com o jogador a 43 m, comeram e
subiram quando ele chegou; o esquilo subiu no tronco (a 3,2 m); os 9 perus dormiram nas árvores (a ~5 m). Duas correções
depois dos testes: o ganso macho do ninho nascia no lago com o bando (a ~50 m do ninho) e só via quem os sentidos
percebiam; agora nasce do lado do ninho e vigia quem chega a 9 m dele. E as aves não têm mais os olhos na lanterna (como
na vida real, quase não brilham).

## As velocidades mais lentas (13/11/2026, a pedido)

O Pedro testou: "os animais estão extremamente rápidos ... para pelo menos acompanharmos". Eles corriam na velocidade
de verdade (o veado a 12 m/s, o lobo e o coiote a 15), três vezes o jogador (que anda a 2,0 e corre a 4,2 m/s). Agora
a corrida fica perto da do jogador: a presa ainda escapa um pouco, e o predador ainda alcança quem foge a pé.

| Bicho | Andar | Trotar | Correr (antes) |
|---|---|---|---|
| Veado, alce | 1,3–1,4 | 2,6–2,8 | 6 (12–13) |
| Lobo / coiote | 1,5 / 1,4 | 3 / 2,8 | 6,8 / 6,4 (15) |
| Urso-negro / urso-pardo | 1,2 / 1,3 | 2,6 / 2,8 | 5,8 / 6 (13–14) |
| Coelho | 0,8 | 2,2 | 5,5 (12) |
| Peru | 1 | 2,5 | 5 (7) |
| Guaxinim, esquilo | 0,9–1 | 2–2,2 | 4,5 (6) |
| Salmão | 0,6 | 1,5 | 3 (4) |
| Voando: pato, ganso, urubu, águia | — | — | 7, 7,5, 6, 9 (12, 13, 10, 15) |

O castor, o sapo, a cascavel e o gambá não mudaram. As passadas da animação usam como referência o maior entre a
corrida e 3,2 vezes o trote (`Bicho.cs`): sem isso, o trote já saía galopando. A matilha agora só dispara a 22 m da presa
(era 32) e a corrida dura de 26 a 38 s (era de 20 a 32), senão a caçada quase nunca dava certo. **Ainda não foi visto no
Play.** Os próximos ajustes do Pedro: o nascimento dos bichos.

## Os ajustes do teste do Pedro no Lakewood (13/11/2026, a pedido)

O mapa fixo do Gustavo (o Lakewood, 12 × 10 km) já trazia as manchas de cada ponto para os bichos
(`FaunaDoMundo.Terreno.cs`): a cidade (o quintal e o baldio), a beira da água, a mata (as coníferas e a mista), a rebrota,
o campo, a lavoura e a serra; cada espécie nasce nas manchas dela. O que faltava, e foi feito:

- **O corpo cai** (`Bicho.Cair`, em `Bicho.Agua.cs`): "quando mato algum pato voando o corpo dele fica lá em cima". O bicho
  morto no ar (a ave abatida voando, o peru no galho, o esquilo no tronco) cai com a gravidade até o chão; na água, a ave e
  o peixe boiam (o respingo) e o resto afunda até o meio do corpo. A águia solta o peixe.
- **O alcance na altura** (`Bicho.Alcance.cs`): "quando estou voando no F2, o urso consegue me bater mesmo estando bem alto"
  (e um dia haverá lugares altos para subir e se esconder). O golpe só olhava a distância no chão. Agora cada um alcança até
  uma altura acima dos pés: o urso de pé ~2 vezes a altura dele (2,2 m o negro, 2,6 m o pardo), o lobo e o coiote pulando
  (1,5 e 1,3 m), o alce e o veado na altura da cabeça, o ganso e a cascavel só nas pernas. Quem está mais alto não leva o
  golpe. O bicho espera embaixo (o urso de pé, bufando; a matilha rodando) e, depois de 8 a 20 s (sorteado), desiste e vai
  embora. A investida do alce e do veado para embaixo; o ganso e a cascavel nem tentam.
- **Os rios** (`FaunaDoMundo.Rios.cs`): os bichos da água sorteavam qualquer água em volta e o reservatório quase sempre
  ganhava. Agora o salmão sobe os riachos (3 em 4 vezes, nos rios de 4 a 30 m), os patos boiam nos rios também (2 em 5) e
  **os castores fazem a família nos riachos** (de 4 a 16 m de largura; no máximo 4 tocas nos rios, além das 2 do lago),
  longe das pontes: **a represa** atravessada no rio, de margem a margem, e a toca uns 10 m acima dela, no remanso. A
  represa cresce com os dias (8% por dia) e com os galhos: mais da metade dos galhos roídos vai para ela, e de tempo em
  tempo um adulto vai remendá-la (de cabeça baixa por uns segundos). Ela tem colisor (dá para atravessar o rio por cima) e
  fica no save, junto da toca (`TocaDoCastor.noRio`, o meio, o giro, a largura e o quanto já foi feita). A água não sobe
  atrás dela (o rio do mapa é fixo): fica para depois.
- **O lixo da cidade** (`LixoDaCidade.cs`): antes a lixeira de cada casa existia só para o guaxinim (não era desenhada).
  Agora a Woodcreek tem o lixo à vista: a lata na frente de cada casa (e de 40% das cabanas), as sacolas pretas e verdes do
  lado de metade delas, a caçamba atrás das lojas, do posto e da loja de armas (com as sacolas em volta) e uns montes de
  sacolas em 30% dos lotes vazios. Sai do sorteio de cada lote (o mesmo em todas as máquinas: nada vai pela rede) e é
  desenhado só até 140 m de quem joga.
- **O guaxinim na cidade**: mora nos quintais e nos baldios e, na cidade, anda de dia também (`deDiaNaCidade`: cinco anos
  depois, sem gente, os bichos da cidade ficaram atrevidos); fora dela, só à noite, como antes. Ele derruba a lata (o
  barulho), rasga as sacolas ou bate a tampa da caçamba, e remexe por 15 a 35 s com o barulho do plástico e das latinhas. O
  barulho chama os zumbis perto (18 m a lata, 25 m a caçamba, 8 m a sacola). O lixo espalhado fica um dia do jogo; a lata
  e as sacolas somem ali (o lixo espalhado mostra a lata deitada e os sacos rasgados). Mais guaxinins: até 2 grupos por
  jogador, de 1 a 3.
- **O esquilo**: nasce também nos baldios (as árvores dos lotes vazios da cidade) e, de tempo em tempo (de 20 a 60 s, mais
  ou menos metade das vezes), sobe numa árvore perto por conta própria, sem o chiado do alarme, e desce depois de 6 a 16 s.
- **Os sons provisórios novos**: a sacola mexida, o remexer (as latinhas) e a tampa da caçamba.
- **O F1**: "Ir para o riacho" (a margem do riacho mais perto), "Castores no riacho" (a família, a toca e a represa), "Ir
  para o lixo" (uma lata da Woodcreek) e "Guaxinim no lixo" (um guaxinim a 12 m do lixo mais perto, que vai revirá-lo).
- **A `VersaoDaRede` foi para 26** (a represa na mensagem das casas e os sons novos).
- **O sangramento** (achado no teste): cada decisão tirava pelo menos 0,3 s de sangue, e quem investe decide a cada 0,08 s;
  o urso ferido investindo sangrava quase 4 vezes mais rápido (morria em 12 s em vez de ~40 s). Agora conta o tempo de
  verdade.

**Os testes no Play (13/11/2026, no Lakewood, `teste_fauna10.cs` e `teste_fauna11.cs`, fotos em `play10` e `play11`):** 0
erros. A águia abatida a 41 m caiu em 3 s e boiou no reservatório; 7 lobos cercaram o jogador numa plataforma a 4 m, não
morderam nenhuma vez e desistiram em ~12 s; o urso-pardo ferido veio até embaixo da plataforma, não acertou (a vida ficou em
100) e foi embora; a família de 4 castores nasceu no riacho com a toca e a represa (a foto mostra a represa de margem a
margem) e os 4 levaram galhos até ela; o salmão nasceu no riacho; a rua da Woodcreek tem as latas, as sacolas e as caçambas;
o guaxinim revirou uma lata (o lixo espalhado apareceu e a lata em pé sumiu) e, assustado, subiu numa árvore; o esquilo da
cidade subiu sozinho até 4,5 m. Depois do teste, a paciência do urso e da matilha passou a contar só de perto (o urso a
6 m, a matilha a 15 m): antes ela corria enquanto ele ainda vinha. **Isso não foi visto no Play.**

## A etapa 5: a caça ao ver, os lugares e os ganchos (13/11/2026, a pedido)

O pedido: "uma func igual do minecraft (o lobo que vê o esqueleto vai caçar)": a cobra que vê o sapo, o urso que vê o
salmão (sentado comendo, com os filhotes juntos) e o sapo que vê o vaga-lume (com 1 minuto de espera para cada sapo); e
"vamos criar umas áreas específicas para os animais? ... cavernas ... ursos, algumas tocas dos coiotes, também criar um
bioma de pântano para os sapos, cobras, vagalumes". As decisões do Pedro: o pântano vai por cima do mapa (sem mexer no
terreno do Gustavo) e dá para entrar nas cavernas.

- **A cobra caça o sapo** (`Bicho.Noite.cs`): sente o sapo a até 10 m (o calor e o tremor do chão) e vai atrás, devagar;
  a 0,8 m, o bote; engole (uns 8 s) e fica de 2 a 4 minutos digerindo, sem caçar. O sapo às vezes percebe a cobra a 1,5 m
  e pula para longe (35% a cada decisão: a sorte do sapo).
- **O urso caça o salmão** (`Bicho.Pesca.cs`): olha a água de 3 em 3 a 6 em 6 s e, vendo um salmão a até 35 m, vai pescar,
  de dia ou de noite (antes, só de dia e no sorteio). Pegou: leva até a margem e **come sentado** (o estado novo
  `Sentado`, o 7, o último que cabe nos 3 bits da rede; a pose em `AnimacaoDoBicho.cs`: o corpo inclinado, a anca no chão,
  as patas de trás dobradas), com o peixe nas patas. **Os filhotes** sentam do lado dela e comem junto. De barriga cheia,
  fica de 2 a 4 minutos sem pescar.
- **O sapo come o vaga-lume** (`VagaLumes.cs` e `Bicho.Noite.cs`): à noite, o sapo do anfitrião pula atrás do vaga-lume que
  vê (a até 4 m); a língua pega o que passa a 1,3 m da boca; cada sapo espera 1 minuto para comer outro (em cada máquina).
- **Os lugares dos bichos** (`FaunaDoMundo.Lugares.cs`, o desenho em `LugaresNaTela.cs`): um sorteio fixo sobre o mapa (a
  semente da partida), o mesmo em todas as máquinas (nada vai pela rede nem no save), feito aos poucos nos primeiros
  segundos; no Lakewood, ~8 cavernas, ~12 tocas e ~7 brejos (pela área).
  - **A caverna**: na serra e na mata, num chão quase plano, longe da água, das estradas, das cidades e das árvores. O
    relevo do mapa é sólido (não dá para cavar a encosta), então a caverna é um morro de pedras em cima do chão: o piso de
    pedra (com a rampa na boca), o túnel (3 m de largura, 3 m de altura, 5 m) e o salão (7 x 9 m, 4 m de altura); tudo
    com colisor (dá para entrar, e para subir nas pedras de fora). **O urso mora nela** (~70% das cavernas, no sorteio de
    cada uma de 5 em 5 minutos): dorme no salão no meio do dia (das 11h às 17h) e na madrugada (da 1h às 5h), os filhotes
    junto; no resto do tempo sai e anda por perto (até ~250 m). Quem entra com ele lá dentro leva a surpresa de perto (a
    mente do urso).
  - **A toca dos coiotes**: no campo, na rebrota e na lavoura: o monte de terra com o buraco, a terra revirada e uns ossos.
    A matilha descansa deitada em volta dela de dia (das 8h às 18h) e sai para caçar no fim da tarde.
  - **O brejo**: os pontos planos da beira da água: as poças de água parada (com os nenúfares), o barro, as moitas de
    taboa e as árvores mortas (de pé e caídas). As poças são só o desenho (não molham). **Os sapos moram nele** (de dia
    também), as cascavéis às vezes, e **os vaga-lumes se juntam nele** (perto de um brejo, dois terços nascem dentro dele).
- **O veado no farol** (`Bicho.Futuro.cs`): à noite, o veado na frente de um carro de farol aceso (a até 45 m, no cone de
  ~22°) fica parado olhando a luz, de 2,5 a 7 s (7 em 10; os outros correm na hora), e depois dispara.
- **O atropelamento dos bichos** (`Carro.cs`, `Atropelar`): antes, cada bicho era um muro parado para o carro (até um coelho
  o segurava) e não levava dano. Agora o bicho leva o acerto pela velocidade (como o zumbi); o carro passa pelos pequenos e
  pelos médios (a colisão com aquele bicho fica ignorada); o grande (o veado, o urso, o lobo: 90 pontos ou mais) amassa a
  frente (o radiador, como numa batida) e freia o carro; o alce, enorme, segura o carro de verdade.
- **O filhote órfão** (o gancho de domar): o último adulto do grupo morreu; o filhote fica perto da carcaça da mãe,
  chorando de vez em quando, foge de quem chega a 8 m e volta. As espécies que dá para domar (o lobo e os ursos) já
  estavam marcadas (`domavel`); `Bicho.PodeDomar` é o lugar da habilidade futura (sem nada na tela). O couro já dizia
  "vai virar a armadura de couro (em breve)".
- **O F1**: "Caverna", "Toca" e "Brejo" (ir para o lugar mais perto, do lado de fora) e "Os bichos do lugar mais perto" (o
  urso dormindo no salão, os coiotes na toca, os sapos e a cascavel no brejo). O resumo da fauna conta os lugares.
- **A `VersaoDaRede` foi para 27** (o estado `Sentado`).

**Os ajustes do primeiro teste do Pedro (13/11/2026, à noite):** "não encontrei os castores spawnados, mesma coisa pra
caverna dos ursos, não tem ninguém e dos coiotes também. Inclusive, a caverna dos ursos spawnou no meio de uma pista,
coisa que não pode acontecer com nenhuma dessas novas construções".
- **Os moradores nascem em casa** (`FaunaDoMundo.MoradoresDosLugares`): quando alguém chega a 230 m de um lugar vazio, os
  moradores nascem nele: o urso no salão da caverna (75% das cavernas), os coiotes na toca (80%), os sapos no brejo
  (sempre) e a cascavel nele (50%), e a família de castores na toca do lago ou do riacho (85%). O sorteio é de cada lugar
  por dia do jogo (a caverna vazia hoje continua vazia até amanhã). Antes eles dependiam do anel de 95 a 190 m e da
  raridade de cada espécie (o castor, 5% a cada 2,5 s): quem ia direto ao lugar o achava vazio.
- **O urso fica mais na caverna**: dorme nela das 9h às 18h e das 22h às 6h (sai de manhã cedo e no fim da tarde).
- **Nenhum lugar perto de estrada**: a área inteira de cada lugar, com folga (a planta da caverna, 25 m; a toca, 20 m; o
  brejo inteiro, 15 m), longe da beira do asfalto (no Lakewood, pela distância de verdade da estrada), dos lotes, das
  cidades, das bases militares e dos acampamentos. Antes só uns pontos em volta do meio eram olhados, e a pista passava
  entre eles. A represa e a toca do riacho ficam a 30 m da estrada (era 14). O sorteio dos lugares mudou (os lugares do
  mapa são outros).
- **O brejo não põe nada no rio**: as poças, o barro e as árvores mortas só na terra; as taboas na terra ou no raso (até
  0,35 m). Na foto do Pedro, uma moita de taboas aparecia no meio do riacho.
- O tipo dos lugares virou `TipoDeLugarDoBicho` (o mapa do Gustavo já tem um `TipoDeLugar`).

**O teste no Play (13/11/2026, no Lakewood, `teste_fauna13.cs`, fotos em `play13`):** 0 erros. Os 25 lugares (6 cavernas, 12
tocas e 7 brejos) ficaram todos a mais de 60 m da beira do asfalto. Chegando de longe (a 150 m, sem o F1): o urso-negro
dormia no salão da caverna (entrando, ele acordou e saiu sem atacar: o negro foge mais); 3 coiotes estavam na toca (e
fugiram de quem chegou perto); o brejo tinha os sapos e a cascavel, e um sapo comeu o vaga-lume; os castores sumiram com o
jogador a 600 m e a família estava na toca do riacho na volta; no farol do carro, até 5 veados ficaram parados na luz.
Duas coisas falharam e foram corrigidas (**ainda não vistas no Play**):
- **O urso não chegava ao raso** para pescar e dava voltas na margem do reservatório (os 100 s inteiros): o desvio olhava
  uns 2 m à frente do destino, e na margem funda essa ponta caía na água funda (o urso não entra). Agora o desvio olha só
  até o destino; e quem não chega ao ponto em 25 s pesca da margem onde está (se a água estiver ao alcance da pata) ou
  desiste. O filhote, que ficava para trás (144 m), agora segue a mãe que se afasta mais de 12 m.
- **A cobra não achava os sapos** (estavam a 43 m dela, espalhados no brejo): agora o brejo tem até 3 grupos de sapos,
  juntos perto do meio de cada grupo, e a cascavel nasce perto de um deles (de 5 a 8 m).

**Os testes no Play que conferiram essas correções (13/11/2026, à noite, `teste_fauna14.cs` a `teste_fauna17.cs`, fotos em
`play15` e `play17`):** 0 erros. O brejo teve 12 sapos em 3 grupos; a cascavel posta perto deles foi atrás do sapo mais
perto e o comeu (o sorteio do dia deixou um dos brejos sem cobra: normal). O urso pescando ainda passou dois testes sem
pegar nada: **o salmão fugia de todo urso a 6 m** (ele é presa, e a presa foge de todo predador), então a patada nunca o
alcançava. Agora o peixe não nota o urso parado na água (`FaunaDoMundo.Teme`: só o urso que se mexe o espanta); o urso
pescando entra até 1,1 m de água (até a barriga); a patada pega o salmão a até 3,5 m (45%) e, com o cardume a até 8 m, às
vezes um que passa perto (12%). Com isso a ursa pegou um salmão em 16 s, levou até a margem, **sentou e comeu** por uns
25 s com o peixe nas patas, e **o filhote sentou do lado dela** (a 0,7 m) e comeu junto. O filhote não fica mais dando
voltas na margem quando a mãe está na água: espera na beira, no ponto seco mais perto dela.

**O urso parado e o filhote correndo na água (13/11/2026, à noite, a pedido: "tem alguns bugs que o urso fica parado e o
filhote corre dentro da água"):**
- **O urso parado na água**: o desvio barrava todo rumo "fundo demais" para o bicho de terra; o urso que parava de pescar
  no meio da água (o limite voltava de 1,25 m para 0,45 m) achava todos os rumos fundos, inclusive o da margem, e ficava
  dando meia-volta parado. Agora (`Bicho.AguaBarra` com a fundura de onde o bicho está) o de terra só não vai para onde fica
  mais fundo que o limite **e** mais fundo que onde ele já está: quem está na água sempre sai para o raso.
- **O filhote correndo na água**: a patada na água da mãe pescando usa a pose do ataque (`Investindo`), e o filhote
  entendia como perigo e corria para trás dela (para dentro da água). Agora a patada de pesca não é perigo, e o "atrás da
  mãe" que cai na água vira ficar onde está, olhando. O limite de água dos bichos de terra também passou a ser 70% da altura
  deles (no máximo 0,45 m): o filhote e os pequenos não entram na água acima da barriga.
- **Os testes** (`teste_fauna18.cs` e `teste_fauna19.cs`): 0 erros. O filhote ficou o tempo todo na beira (água 0,00 m),
  olhando a mãe pescar; o urso entrou até 1,14 m, pegou o salmão, saiu, comeu sentado na margem e foi embora andando, sem
  nenhum momento parado na água fora da pesca.

## Os animais do Tripo do Gustavo na Unity (14/11/2026, a pedido: "pode ir para a unity")

Os 24 animais do Gustavo (`Blender/Fauna/Animais/Animais.blend`: o Tripo com o esqueleto e as ações dele) substituem as
caixas e os cervos antigos. Ficaram de fora, por enquanto: o ganso, o esquilo, a cascavel e o salmão (continuam de caixas)
e o filhote de veado (continua o `Cervo_Filhote` do `familia.py`, até o Gustavo fazer o novo).

- **O export** (`Blender/Fauna/Animais/exportar_unity.py`, num Blender sem janela, com o `.blend` antes do `--python`):
  cada bicho sai sozinho na origem, na pose de repouso, com o preset dos cervos (a frente em +Z e o alto em +Y na Unity),
  para `Assets/_Game/Art/Fauna/Tripo/<Nome>.fbx`, com a textura `<Nome>_Cor.jpg` ao lado. As ações do Gustavo vão no FBX
  como takes (uma por faixa de NLA, com o nome da ação), mas a Unity ainda não importa os clipes (a importação de animação
  está desligada até a fase 2). O `Medidas.json` traz de cada bicho as caixas do corpo (os vértices do tronco: o quadril, a
  pelve, a coluna, o peito e as omoplatas) e da cabeça (a cabeça e a mandíbula, sem as orelhas e a galhada), a boca, a
  altura (a do lombo da tabela do Gustavo; nas aves, no sapo e no coelho, o alto da cabeça) e o comprimento.
- **Os prefabs** (`Editor/MontagemDosAnimais.cs`, o menu **Zombie City Cleaner > Fauna > Montar os animais do Tripo**):
  `Art/Fauna/Resources/Fauna/Tripo/<Nome>.prefab`, um material URP Lit por bicho (a textura com filtro e mipmap, no máximo
  1024), sem o Animator e com o `Fauna/MedidasDoModelo` (as medidas acima). A montagem confere os ossos contra o Blender.
- **O código** (`ModelosDosBichos.NomeDoPronto` e `DoModeloPronto`): cada variante usa o modelo dela; o lobo adulto e o
  urso adulto usam o do macho; o coiote é um modelo só (a fêmea e o filhote menores, pelo `Especies.Escala`), e os pequenos
  também (o filhote do castor a 0,5). Com as medidas, os colisores saem do modelo, e a altura (a mira, os sentidos, o
  passo da animação) é a dele. A cauda pega todos os ossos (`Cauda_1` … `Cauda_n`), e as asas são o `Asa.L` e o `Asa.R`.
  A carga ganhou dois pontos nos eixos do bicho: a **boca** (presa na cabeça: o galho do castor e o salmão do urso) e a
  **barriga** (presa no corpo: o peixe da águia). O pulo do sapo sobe pelo alto do bicho (o osso do FBX tem outros eixos).
  A fila do F1 mostra todas as variantes, em duas fileiras (os grandes a ~11 m, os pequenos a ~6 m).
- **Do jeito que vieram:** a águia e o urubu vêm do Tripo de asas abertas no repouso (o pato e o peru, fechadas):
  servem no voo, e pousados ficam de asas meio abertas até as ações do Gustavo entrarem. O filhote de urso do Gustavo é
  maior que o do jogo (0,48 e 0,58 m no lombo, contra 0,38 e 0,46): valem os tamanhos dele.
- **Os testes** (`D:\Zombiegame\Trabalho-Claude\fauna_tripo`, `teste_tripo1.cs`, fotos em `play1`): 0 erros no Play
  do Lakewood. A fila com as 32 variantes (uma foto de cada), os bichos andando e pastando (o veado, o lobo, o urso, o
  alce, o coelho, o pato na água, o sapo e o guaxinim) e o veado morto deitado de lado. No editor, os tiros de lado, de
  frente e por trás nas 27 combinações com modelo do Tripo acertam a cabeça e o corpo certos (0 falhas). Não testado: os
  olhos na lanterna, o voo das aves com os modelos novos, o galho na boca do castor e o salmão na boca do urso (os pontos
  foram conferidos pelas medidas).

### O urso comendo o salmão: sozinho come, com filhotes dá (14/11/2026, a pedido)

O Pedro, no teste: "O urso está realizando uma movimentação como se fosse dar alimento para o filhote, porém esse urso
não tem filhote ... sem filhotes ele come. Com filhotes ele dá a comida. E está um pouco bugada essa animação, ele fica no
alto, estranha e quando há filhotes, eles não vêm comer quando o urso fica nessa posição".

- **O salmão no chão:** desde que os corpos no ar caem (`Bicho.Cair`, 13/11), o salmão morto na boca do urso também caía a
  cada quadro, e ficava no chão na frente do urso (parecia que ele oferecia). Agora o peixe levado por um urso
  (`Bicho.Levado`) não cai.
- **Sozinho, ele come:** na margem, o urso deita de barriga, com as patas da frente esticadas e o salmão no chão embaixo da
  boca, e come puxando o peixe (de 18 a 32 s). O estado 7 da rede (era `Sentado`) virou `DeitadoComendo`, com a pose nova
  em `AnimacaoDoBicho` (o deitado com as pernas da frente para a frente, as de trás para trás e a cabeça puxando): o mesmo
  valor, então a `VersaoDaRede` não mudou. A pose sentada saiu (no modelo do Gustavo ela levantava o urso nas patas de trás).
- **Com filhotes, ela dá:** a mãe com filhotes a até 40 m larga o salmão no chão, na frente dela, e deita ali, olhando;
  cada filhote deita num lado do peixe, de frente para ele, e come (de 25 a 40 s depois que o primeiro chega). Se nenhum
  filhote chegar em 25 s (ou se eles somem), ela mesma come.
- **Conferido no editor** (um laboratório de poses: os modelos montados abaixo do mapa, a animação rodada e fotografada,
  `D:\Zombiegame\Trabalho-Claude\fauna_tripo\poses2`) e no Play (`teste_urso_come.cs`, fotos em `play2` a `play4`): 0
  erros. Sozinho, o urso-pardo levou o salmão na boca até a margem (o peixe a 0,77 m do chão, sem cair), deitou e comeu com o peixe no chão a 11 cm da boca; em 26 s o peixe acabou. Com o filhote, a mãe largou o peixe e deitou; o
  filhote veio, deitou no peixe e comeu, e o peixe acabou em ~30 s. Num teste antes do ajuste, o filhote parava de pé
  ao lado (o `Andar` chega a ~0,5 m do ponto, e o filhote pedia 0,4 m) e a mãe comeu sozinha depois de 25 s: o plano B
  também ficou conferido. A pesca de verdade depende da sorte da patada (numa das vezes, a mãe pescou 100 s sem pegar
  nada); para testar, o F1 ganhou **"O urso mais perto pega um salmão"** (`FaunaDoMundo.UrsoPegaOSalmao`).

## O guaxinim nas latas e na caçamba, e o lixo revirado (23/11/2026, a pedido)

O pedido, trazido pela sessão da campanha: "faça os códigos do guaxinim revirando as latas menores (elas caindo após) e
entrando nas latas grandes (não caindo, mas com eles dentro e depois quando chegamos perto ou mexemos no lixo eles saem
correndo com um jump scare no jogador, com um barulho alto por exemplo), também daria para lootear os lixos ... restos de
comida, bebidas, sucatas, pregos e parafusos (esses dois itens ... ficariam em lugares de oficina, e poderia ser encontrado
em lixos)". Sobre os pregos e os parafusos, o Pedro escolheu a munição que já existe (`MunicaoPrego` e `MunicaoParafuso`,
a das armas de sucata).

- **A lata da casa** (o carrinho e a lata de metal; `Bicho.Cacamba.cs`, `MexendoNaLata`): o guaxinim chega, fica de 1,6 a
  3 s mexendo nela, e ela balança. O balanço é desenhado em cada máquina pelo `LixoDaCidade.Balancar`, que vê o guaxinim
  parado do lado. Depois ela **tomba**: o lixo espalhado novo começa com a lata de pé, onde ela estava, e ela cai em volta
  da beirada do fundo (`FaunaDoMundo.QuedaDaLata`):
  - mais rápido no fim, como caindo, com um tranco ao bater no chão;
  - o carrinho cai de lado; a lata de metal perde a tampa, que voa para o lado da boca;
  - quando ela bate, aparecem os restos e as sacolas rasgadas e soam as latas (as gravadas das armadilhas,
    `SomDoBicho.LataCaindo`).

  A idade do lixo espalhado vai na mensagem das casas, e só o lixo novo, de até 4 s, mostra a queda. A lata caída agora
  fica junto de onde ela estava, e não a 0,7 m.
- **A caçamba das lojas**: o guaxinim não espalha mais o lixo do lado. Ele vai até a beirada, pula para dentro (um arco
  por cima da borda de 1,3 m) e fica lá de 4 a 10 minutos, parado no fundo, escondido pelas paredes. Cabem 3 por caçamba,
  e o grupo entra junto. De vez em quando ele remexe, um barulho baixo que dá para ouvir chegando perto, e a caçamba dá um
  tranco pequeno.
  - **O susto**: quem chega a menos de 2,6 m da caçamba (`FaunaDoMundo.SustoPerto`), ou segura E nela, faz todos os de
    dentro saírem num pulo, um atrás do outro, para o lado de quem chegou, de viés, e correndo dali. Soam a tampa batendo
    alto (`SomDoBicho.SustoNaCacamba`, que se ouve a 90 m) e as latas, e os zumbis a até 25 m ouvem.
  - Quem está a até 7 m leva o susto na mente (de −3 a −8, `MotivoDaMente.Susto`). Na máquina dele, a câmera sacode e o
    coração dispara (`MonitorCardiaco.Sobressalto`, de +25 a +55 bpm, que somem em uns 15 s).
  - Sozinho, ele sai calmo e joga um pouco de lixo do lado.
- **Revirar o lixo** (`LixoNaMira`, `FaunaDoMundo.Lixo.cs`): segure E na lata, nas sacolas, na caçamba (que demora mais,
  2,2 s) ou no lixo espalhado. O anfitrião confere a distância e sorteia o que se acha:
  - a comida largada (o salgadinho, o chocolate, as latas de comida), as bebidas, a sucata e a munição de prego e de
    parafuso; às vezes pano, pilhas, fios, fita, cigarros;
  - a caçamba tem mais sucata, peças, pregos e parafusos; nada acontece em 15 a 30% das vezes;
  - a lata que o guaxinim já revirou tem pouca comida (ele comeu);
  - o que não cabe na mochila cai aos pés; dá 1 XP de saque; o aviso diz o que achou.

  Revirar a lata e as sacolas derruba e espalha como o guaxinim, e faz um pouco de barulho (8 a 12 m). Com guaxinim dentro
  da caçamba, é só o susto: o lixo fica para depois.
- **Cada lixo se revira uma vez**: os revirados vão a todos pela mensagem `ZCC.LixoRevirado`, e quem entra recebe a lista
  inteira. No save do mundo (`MundoSalvo.lixosRevirados`), cada um vai pela chave do lugar no mapa, de meio em meio
  metro, e não pela ordem na lista. Assim, o save continua certo quando a cidade ganha lotes. Depois de revirado, a dica
  diz "Lixo já revirado".
- **A oficina**: a munição de prego (incomum, de 6 a 20) e a de parafuso (rara, de 3 a 10) entram no saque das
  ferramentas, nos mesmos lugares da sucata: a bancada, as prateleiras e as estantes do porão, da garagem e do depósito.
- **O F1**: "Ir para a caçamba" (6 m na frente da caçamba mais perto) e "Guaxinim na caçamba" (2 guaxinins já dentro da
  caçamba mais perto, a mais de 4 m do jogador).
- **A `VersaoDaRede` foi para 35**: os RPCs de revirar e do susto, a mensagem dos revirados e os 2 sons novos.

**Os testes no Play (23/11/2026, no Lakewood, `Trabalho-Claude/lixo/teste_lixo1.cs`, fotos e logs em `lixo/teste`):** 0
erros.
- Os 2 guaxinins do F1 foram até a lata, a lata balançou com eles mexendo e tombou com a queda desenhada.
- Revirar a lata deu um chocolate, e revirar de novo não deu nada. A caçamba deu sucata e pano; as sacolas, sucata e um
  energético. A dica "[Segure E] Revirar a caçamba" apareceu.
- No susto da caçamba, os guaxinins saíram e subiram numa árvore a 8 m, o coração foi a 111 bpm e a mente caiu 5.
- A munição de prego e a de parafuso estão no saque da oficina.

O pulo para dentro e para fora e a queda da lata não foram vistos quadro a quadro nas fotos.

## Um bando de urubus por horda (02/12/2026, a pedido)

O pedido: "quando limpamos uma horda em uma cidade, vem um rebanho por cadáver ... um rebanho para uma horda inteira, aí
cada animal ficaria em um corpo, ou dividiria o mesmo".

- **Antes:** a cada 2,5 s, com 35% de chance, nascia um bando de 3 a 6 urubus para cada resto sem bando a 20 m. Uma horda
  de 12 Ocos podia chamar 12 bandos.
- **Agora** (`FaunaDoMundo.Noite.cs`, a seção dos urubus):
  - **Um bando junta a horda inteira:** todos os restos e carcaças a 60 m do primeiro, até 16.
  - **Cada urubu tem o seu prato** (`Bicho.PratoDoUrubu`, um índice em `Grupo.restos`), espalhados pelos corpos. Com
    mais urubus que corpos, eles dividem. Se o prato some, o urubu vai para o próximo resto do bando.
  - **Corpos novos entram no bando que já está ali:** um corpo que cai na área a cada passada não chama outro bando.
  - **Os limites:** no máximo 2 bandos e 12 urubus no mundo, e um bando novo no mínimo 120 s depois do anterior.
  - **O tamanho do bando:** de 3 a 7, mais com mais corpos.
  - **A carcaça do bicho** só chama urubu se for de um bicho que vale 15 pontos ou mais, e nunca a de outro
    urubu.
- **O `Grupo`** (`Bicho.Mente.cs`) troca o `restoBicho` pelas listas `restos` e `carcacas`; o `resto` é o meio do
  bando, onde ele roda alto.
- **O som:** o urubu e o peru decolavam com o grasnado do ganso. Agora cada ave tem o seu (`Bicho.Decolar`), e a pasta
  `Bichos/Urubu` voltou com sons novos (`Docs/22-Os-Sons.md`).
- **O F1** ("Urubus no corpo mais perto") monta o bando do mesmo jeito, sem esperar os 25 s nem os limites.

**O teste no Play (02/12/2026, `RoteiroDeTeste.Urubus.cs`, "urubus"; fotos em `Trabalho-Claude/urubus_teste/2`):**
- **O cenário:** duas hordas de 12 Ocos, com 11 mortos em cada, a 110 m uma da outra; o jogador ficou no meio, a 55 m de cada.
- **O que aconteceu:**
  - O 1º bando chegou à horda A em 38 s: 6 urubus para 8 restos, cada um num corpo diferente.
  - Os urubus rodaram alto (35 a 44 m), pousaram em uns 70 s e comeram, os 6 juntos.
  - O 2º bando chegou à horda B em 158 s, 120 s depois do 1º: 6 urubus em 6 dos 11 restos, que desceram e comeram.
  - No máximo houve 2 bandos e 12 urubus no mundo. Nenhum terceiro bando apareceu.
- **Conferido também:** os sons carregaram (urubu 8, ganso 7, braçadas 4), e o log teve 0 erros.

### O ganso novo (17/12/2026, a pedido)

O Pedro fez um ganso branco novo no Tripo (de asa aberta, com o rig automático do Tripo) e pediu as asas batendo no voo,
como nas outras aves novas (o pato, o urubu e a águia, que vêm do `aves_prontas.py` da sessão das aves, em
`D:\teste blender\Fauna\scripts`, e do menu **Zombie City Cleaner > Fauna > Montar as aves novas**).
- **O Blender** (`D:\Zombiegame\Trabalho-Claude\ganso\scripts\ganso_pronto.py`, o mesmo método): os ossos do Tripo
  com os nomes do jogo (o `Right` do Tripo fica em +X, que é a esquerda do bicho; as duas caudas viraram a `Cauda_1`), o
  tamanho do jogo (0,8 m de comprimento: 1,24 m de envergadura, 0,85 m até o alto da cabeça), a textura de 1024 e as
  ações `Ganso_Aberta`, `Ganso_AsaFechada` e `Ganso_Bater`. Na asa fechada, a ponta e as penas também vão para trás (sem
  isso, ficavam de lado).
- **No jogo:** `Art/Fauna/Aves/Ganso.fbx` e `Ganso_Cor.png`, a entrada "Ganso" no `Aves/Medidas.json` e a linha no
  `ModelosDosBichos.NomeDoPronto` (a fêmea, a 0,92 do macho). O outro modelo que o Pedro mandou (o ganso de asa fechada,
  sem rig) ficou só como referência da asa fechada, em `D:\Zombiegame\Trabalho-Claude\ganso\fontes`.
- **Conferido** (o menu Montar as aves novas: as 18 peças da asa com a pose fechada; o laboratório de poses no editor; e o
  Play, com 0 erros, fotos em `D:\Zombiegame\Trabalho-Claude\ganso\play3`): no lago, os 10 gansos de asa fechada; no
  V do F1, os 7 a ~55 m batendo as asas, com as pernas penduradas. Já era assim antes: na água, o ganso e o pato boiam com
  as patas por cima da superfície (o corpo não afunda).

## O que ficou para depois

- O "derrubar" do urso é o empurrão com o tremor (o jogador não fica caído no chão: não há queda sem morrer no jogo).
- O veado parado no farol do carro e a batida (a etapa 5).
- A habilidade de domar o filhote órfão (o gancho está pronto: `Bicho.PodeDomar`) e a armadura de couro.
- Os modelos de verdade das cavernas, das tocas e dos brejos (hoje, caixas); um pântano de verdade no relevo do Lakewood, se o
  Gustavo fizer (os bichos passam a usar o dele).
- Os modelos e os ícones dos peixes americanos (hoje, os dos peixes antigos).
- A água subindo atrás da represa do castor (o lago dos castores); o rio do mapa hoje é fixo.
- Os bichos subindo nos lugares altos (o urso-negro sobe em árvore de verdade).
- A fase 2 dos modelos do Gustavo: tocar as ações dele (o uivo, a patada, o pulo do sapo, as aves pousando de asas
  fechadas) pelo estado do bicho, o que pede o byte do "gesto" na mensagem da fauna; e os modelos que faltam (o ganso, o
  esquilo, a cascavel, o salmão e o filhote de veado novo).
