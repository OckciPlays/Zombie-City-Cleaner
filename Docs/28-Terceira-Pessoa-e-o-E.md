# Só terceira pessoa, a câmera dentro das casas e o E novo

Pedido do Pedro, de 04/12/2026, depois dos testes de terceira pessoa no projeto TesteArmas:

> "Eu vou deixar o jogo somente em terceira pessoa mesmo. Não vou importar nenhum desses objetos por hora agora dentro do
> nosso jogo. [...] quando entramos dentro das casas na terceira pessoa, parece que fica um pouco dificil de enxergar os
> objetos para abrir, para pegar também. Também seria interessante a gente adicionar um botão de proximidade [...]
> Pensei em fazer algo parecido com o gta 6 sabe? onde por exemplo, chegamos perto do carro e lá aparece a opção, E -
> Dirigir. Chego perto da caçamba aparece as opções: E - Montar (Ai em baixo parece como um subtítulo - Guardar itens,
> Macaco, Pneu.) E podemos ir rodando a bolinha do mouse (m3) para escolher as opções, isso vai precisar valer para tudo
> daqui pra frente."

E, no meio da etapa 1:

> "Acho que poderia mostrar que nem é no gta 6, uma bolinha em locais que tem interação, ai apareceria todas as opções"

## As decisões do Pedro (04/12)

- **A roda do mouse:** só escolhe as opções do E. A arma troca só pelas teclas 1, 2 e 3.
- **A lista:** presa ao objeto, com um pontinho no que vai ser usado (a gaveta, a porta, o carro).
  - Nunca todas as opções de uma vez. Na primeira, 2 linhas: a principal (como um título) e, menor, a próxima (como um
    subtítulo).
  - Descendo para a 2ª (que é exatamente a 2ª gaveta do móvel), 3 linhas: a de cima pequena, a do meio grande, a de baixo
    pequena. A de baixo só aparece se houver mais uma (a geladeira, com duas portas, não tem a terceira).
  - Num móvel com várias gavetas, as outras vêm pela roda.
- **As bolinhas:** cada coisa com interação por perto ganha um pontinho. O pontinho do alvo vira a lista.
- **As teclas:** tudo pelo E.
  - O que hoje é clique esquerdo (o macaco, pôr lenha, assar, recolher a cama, consertar a barricada) vira opção da lista.
  - As ações demoradas aparecem como "Segure E - Desmontar", com a barra de tempo.
  - O clique esquerdo fica só para a arma e o item na mão.
- **Dentro de casa:** a câmera mais perto e mais alta, e o corpo meio transparente de perto (em vez de sumir).
- **A mira (etapa 3):** segurar o direito = mirar com zoom em terceira pessoa; um clique = a mira da arma em primeira
  pessoa, sem braços; na sniper, o clique dá a luneta.

## Etapa 1: a câmera dentro das casas e o E na mira (feita em 04/12/2026)

**O que estava errado:**
- **O E pegava a gaveta do lado.** Na terceira pessoa, o raio do E saía da cabeça, na direção calculada pelo
  `CameraTerceiraPessoa.Apontar`. Colado no móvel (o ponto a menos de 0,5 m), o `Apontar` desistia e usava a direção da
  câmera a partir da cabeça: uma linha paralela à mira, uns 50 cm ao lado.
- **O corpo tapava a tela.** A câmera ficava 2,3 m atrás, só 15 cm acima da cabeça, e batia em tudo dentro de casa. Abaixo
  de 0,35 m o corpo sumia de uma vez, e a arma junto.

**O que mudou:**
- **O E pela linha da mira** (`ArmaJogador.ProcurarAlvo`):
  - na terceira pessoa, o raio sai da câmera, pelo meio da tela;
  - conta só o que fica depois da cabeça e a até 2,2 m dela (o alcance da mão);
  - o resto continua: o sólido para a busca, e o saque ganha da gaveta (`DeDentro`/`GanhaDe`);
  - **o desempate pela malha:** com duas partes do mesmo móvel juntas no raio (a gaveta em cima da porta), vale a que o
    raio pega de verdade (a caixa da malha dela), e não a sobra de 1,5 cm do gatilho (`PelaMalha`).
- **O `Apontar`** decide pelo ângulo e não pelo comprimento: o ponto colado na cabeça não desvia mais a mira.
- **A câmera dentro de casa** (`CameraTerceiraPessoa`):
  - "dentro" é ter teto a até 2,4 m da cabeça (camadas 0 e 1, olhado a cada 0,2 s). A `AreaInterna` ficou de fora: a do
    bunker sobe acima do chão e pegava o pátio, a céu aberto;
  - dentro, o ombro passa aos poucos para `ombroDentro` (0,42; 0,32; −1,45) e, mirando, `ombroDentroMirando` (0,5; 0,2;
    −0,9).
- **O corpo transparente de perto:**
  - `Shaders/Roupas.shader` e `RoupasVidro.shader` ganharam a propriedade `_Desbotar` (0 a 1): um pontilhado na tela
    (Bayer 4×4) que descarta os pixels na cor, na profundidade e nas normais. A sombra fica inteira;
  - `JogadorRede.DesbotarCorpo(k)` põe o valor em cada peça pelo `MaterialPropertyBlock` (lendo o bloco antes, para não
    apagar as cores da roupa);
  - a câmera calcula o k pela distância até a cabeça ou o peito: começa a 0,9 m e chega a 78% a 0,3 m. Fica transparente
    rápido e volta devagar. O corpo só some (a sombra fica) com a câmera dentro da cabeça (0,12 m);
  - o equipamento, os curativos e a proteção (de outros shaders) somem acima de 50%. A arma na mão continua à vista.

**O teste no Play (04/12, pelo MCP, 4 rodadas, 0 erros):**
- Na casa do Dia 0 (o sobrado do lote 104), 8 móveis (guarda-roupa, pias, armários com gaveta e porta, geladeira), de pé a
  0,62 m e a 1 m de cada um: **o E pegou a parte da mira em 48 de 48**.
- Antes do desempate pela malha, colado no armário, a porta debaixo da gaveta dava a gaveta (7 de 8).
- De costas para a parede, com a câmera a 0,6–0,7 m da cabeça, o corpo ficou 23–39% transparente e não tapou a cozinha.
- **Ainda a ver com o Pedro:** colado num armário baixo, a câmera olha de cima e o tampo esconde as gavetas. A mira no
  tampo, logo acima delas, já dá "Abrir a gaveta". Se incomodar: a câmera chega mais perto quando se olha para baixo.

## Etapa 2: o E novo (a lista de opções e as bolinhas)

**A cena de teste** (pedido do Pedro, 04/12: "vamos fazer uma scene separada, acho que vai ficar mais facil para visualizar
e testar, pode ser só uma casa com movéis e um carro também para testar. A gente precisa tomar cuidado com itens dropado no
chão, zumbis e loots no chão"):
- `Scenes/Testes/TesteDoE.unity`, montada pelo menu **Zombie City Cleaner > Testes > Montar a cena do teste do E**
  (`Editor/MontagemDaCenaDoE.cs`). Ela copia do Lakewood só o necessário: o sol, o pós-processamento, a câmera do menu, o
  clima, a rede, os efeitos, os pontos de nascimento, os itens, as construções e os zumbis; da raiz das obras, só a mobília
  nova, as portas e as estantes; do mundo, só as mochilas. Sem o mapa, sem o mundo e sem o save: entra em segundos.
- No Play, o `World/CenaDeTesteDoE.cs` monta o chão, uma casa nova do jogo (a planta pela semente, com a mobília nova, o
  saque e as portas vivas), o NavMesh, e hospeda sozinho. Na frente da casa: a caminhonete (macaco e estepe), 6 itens no
  chão (4 na frente, 2 logo depois da porta), uma mochila caída, 2 corpos de zumbi para revistar e 1 zumbi vivo a uns 25 m.
- Ela **não** entra na lista do build. O `PortasDoMundo.UsarMaterial` dá a ela o material das folhas (sem o mapa, ele não
  existia).

**O modelo** (sem mudar a rede: cada opção chama os pedidos que já existem):
- `Player/Interagivel.cs` ganha `Opcoes(ArmaJogador, List<OpcaoDoE>)`, `UsarOpcao(ArmaJogador, int id)` e `Ancora` (o
  ponto da bolinha). Cada opção tem o texto sem a tecla, o tempo de segurar (0 = toque), o texto da barra, um id e quem
  executa.
- A versão padrão embrulha o `Dica`/`Usar`/`Segurar` de hoje: nada quebra enquanto as 43 classes não forem convertidas.

**Quem é o alvo** (`Player/ArmaJogador.ListaDoE.cs`, uma parte do `ArmaJogador`):
1. **Na mira:** o raio do meio da tela da etapa 1.
2. **Por perto,** quando a mira não pega nada e o direito não está segurado: um `OverlapSphere` de ~1,8 m em volta do
   peito; só o que fica na frente (até ~50° da mira) e à vista da cabeça; o alvo só troca se o novo for claramente melhor.
3. **Mãos livres e o direito segurado:** o zoom de mirar, e o alvo é só o da mira (o auxílio para o armário exato).

**A tela** (OnGUI, no jeito do HUD: `EstilosDoHud`, a sombra de 1,5u, as cores creme):
- **As bolinhas:** um pontinho discreto em cada coisa com interação por perto (uns 4 m, à vista, na frente da câmera). Somem
  de longe e com a arma mirando.
- **A lista:** ao lado da bolinha do alvo, 2 ou 3 linhas (a regra lá em cima), sem dar a volta. A barra de segurar vai
  embaixo dela.

**As teclas:** a roda anda uma opção por dente (a barra de armas sai da roda); no controle, `Player/Previous` e `Next` (as
setas), sem as teclas 1 e 2; o E toca ou segura pela opção escolhida.

**As conversões, por ordem:**
1. As gavetas e portas dos móveis, com os nomes de verdade pela posição ("a gaveta de cima", "a porta da esquerda").
2. O carro (dirigir, os bancos livres), a caçamba e o porta-malas (guardar itens, o macaco, o estepe), o capô, o tanque e
   a roda.
3. As portas e janelas das casas (abrir, destrancar, barricar, arrombar).
4. O que se pega e se revista (itens, saque, mochilas, corpos, lixo, carnear).
5. O que o jogador monta (fogueira, cama, barricada, armadilhas, núcleo, portão, mesa).
6. O resto (conversas, comércio, bunker, oficina, sinuca, papéis, caiaque, Dia 0, tratar o amigo).

Pausas para o Pedro testar depois de 1 a 3 e depois do resto.

**O que já foi convertido (04/12/2026, 1 a 3):**
- **As gavetas e portas dos móveis** (`World/ParteDoMovel.cs`): o nome pela posição; com mais de 3 colunas (o guarda-roupa
  de 4 portas), todas pelo número, da esquerda para a direita ("a 1ª porta"... "a 4ª porta"). A bolinha da gaveta fica na
  frente dela (antes, no meio da caixa, lá dentro do móvel: no fogão, ela aparecia em cima do forno).
- **A porta do carro** (`Vehicles/PortaDoCarro.cs`): uma opção por banco livre, na ordem dos bancos ("Dirigir", "Entrar no
  banco do passageiro", "Entrar no banco de trás, à esquerda/à direita", "Subir na caçamba"), só os de porta a até 3,3 m (o
  anfitrião aceita 3,5 m). Cada opção é da porta do banco dela (a bolinha fica nela), e a escolha começa na porta da mira.
  As portas do carro são uma bolinha só de longe. Com o macaco na roda ou o pneu nas mãos, a linha diz o porquê.
- **A caçamba e o porta-malas** (`Vehicles/PortaMalasDoCarro.cs`): a caçamba lista "Subir na caçamba", "Guardar itens na
  caçamba (n coisas)", o macaco ("Pegar"/"Guardar") e o estepe ("Pegar o estepe (n%)"/"Guardar o pneu"), nessa ordem (o
  pedido: "E - Montar (... subtítulo - Guardar itens, Macaco, Pneu.)"). O porta-malas: fechado, "Abrir o porta-malas";
  aberto, "Fechar o porta-malas" primeiro (depois de abrir, a escolha fica nele, como nas gavetas), o macaco e o estepe. A
  bolinha do macaco e a do estepe ficam na malha de cada um. Saiu a escolha pelo lado onde se está e pela peça na mira.
- **As portas e janelas das casas** (`World/PortaDaCasa.cs`, `World/JanelaDaCasa.cs`, `World/PortasDoMundo.ListaDoE.cs`):
  a principal ("Abrir", "Fechar", "Destrancar e abrir" por dentro, "Segure E - Arrombar com a gazua (sem barulho)" na
  trancada sabida com a ferramenta, ou o porquê: "Trancada: uma gazua ou um pé de cabra arromba", "Porta barricada do
  outro lado: não abre") e, embaixo, "Segure E - Barricar com as tábuas". Acabou o "toque abre, segurar prega" na mesma
  linha.
- **A bolinha por opção** (`OpcaoDoE.ponto`): a opção pode pôr a bolinha num lugar que não é o do dono (o macaco, o
  estepe, a subida da caçamba).
**O que foi convertido depois (04/12/2026, 4 a 6):**
- **O que se pega e se revista:**
  - o item no chão ("Pegar ...", ou o porquê, que não faz nada);
  - o saque dentro do móvel: mirando um item da gaveta aberta, a lista traz "Pegar" dele, os outros itens da mesma gaveta e
    as linhas do móvel ("Fechar a gaveta de cima"...). Acabou o mirar num canto vazio para fechar. Mirando a frente da
    gaveta aberta, os "Pegar" vêm logo depois do "Fechar" dela;
  - a mochila no chão ("Revistar", um toque) e o corpo do zumbi ("Segure E - Revistar o corpo ...", 1,3 s);
  - o lixo: "Segure E - Revirar a caçamba / as sacolas / o lixo", depois "Ver o que tem no lixo", ou "O lixo já foi revirado";
  - a carcaça: "Segure E - Carnear o veado macho" com a faca na mão, ou "Veado macho morto (com a faca na mão: carnear)".
    Uma bolinha só por bicho.
- **O que o jogador monta** (`Loot/ConstrucoesNoMundo*.cs`):
  - a fogueira: pôr lenha, acender, assar no espeto ou esquentar na panela com a comida na mão, "Segure E - Sentar em
    volta da fogueira". A comida no fogo entra na lista da fogueira;
  - a cama, as barricadas (o conserto é "Segure E - Consertar a barricada de tábuas", antes no clique), as armadilhas, o
    núcleo, o muro, o portão (uma bolinha só) e a mesa.
- **O carro:**
  - as rodas e o macaco, do carro e da cidade: "Apoiar o macaco", "Levantar o carro" e "Baixar o carro" (antes no clique),
    "Tirar a roda", "Pôr o pneu", "Pegar o macaco";
  - o tanque (a gasolina numa linha, o abastecer em outra), o caiaque (o casco e a escotilha numa lista só) e o carro
    quebrado da estrada ("Dar o pneu", "Falar com eles"). Na caminhonete, o gatilho da subida da caçamba cobre a tampa do
    tanque: com a mira na tampa, vale o tanque (`TanqueDoCarro.GanhaDe`);
  - o capô e o motor da moto continuam na linha de antes (uma ação só), agora com uma bolinha só por carro.
- **O resto:** a TV, as chaves da casa e a porta do abrigo do Dia 0, o painel de sucata e a sinuca. Os de uma ação só
  (os produtos e a caixa da loja, a conversa, o comércio, o computador, as estantes, os interruptores, as portas do bunker,
  a vaga de arma, o caiaque da vitrine, o papel, a bancada, a cama de dormir) ficam na linha de antes, que já sai limpa.
- **Tratar o amigo** (`Player/AmigoNaMira.cs`): cada curativo que dá para fazer é uma opção, e o acordar também. A roda
  escolhe e segurar o E (0,35 s) aplica; o toque não troca mais o curativo. Com o amigo inteiro, nada aparece. De pé, só
  pela mira; deitado, também por perto.
- **O clique esquerdo saiu das coisas** (`Interagivel.UsaClique`/`Clicar` e o `ArmaJogador.SegurarOClique`): o botão
  esquerdo é só da arma e do item na mão.
- **A escolha que fica** (`Interagivel.CompartimentoDoE`): se a roda escolheu uma opção (o "Fechar a gaveta") e a mira
  escorrega para outra coisa do mesmo compartimento (o outro item da mesma gaveta aberta, a frente da própria gaveta), a
  escolha continua nela. Um relance sem nada na mira de até meio segundo também não a desfaz. Mirando outra gaveta do
  mesmo móvel, vale a mira de novo (a lista vai para a gaveta mirada). Cada gaveta ou porta é um compartimento, o saque
  é do compartimento da parte onde está, e o resto usa o grupo (o carro inteiro, por exemplo).
- **O alcance da mão:** de pé, uma coisa no chão (o tapete de pregos, um item) entra na lista a até ~1,5 m dos pés (a
  cabeça a até 2,35 m dela); a bolinha aparece antes, de até 4 m, para mostrar onde há o que fazer.

### As correções de 05/12 (a revisão da etapa 2)

- **Sem a lista do E** (`ArmaJogador.SemAlvoDoE`): preso na gosma do Gosmento, sentado no caiaque, montando uma
  construção, fazendo um curativo, comendo ou bebendo, nada na mira nem por perto, e as bolinhas somem no mesmo quadro.
  Antes, na gosma, o mesmo E que soltava o jogador usava uma opção da lista; no caiaque de mãos livres, o E que sai do
  caiaque também usava a coisa do lado; montando, no curativo e comendo, a lista aparecia sem funcionar.
- **A roda dente por dente** (`ArmaJogador.RodaDoE`): o giro da roda é somado até dar um dente inteiro (1 no padrão do
  Input System; com o "KeepPlatformSpecificInputRange", 120 no Windows). Num mouse de roda fina (ou de giro livre), que
  manda pedaços de dente em vários quadros, a lista andava uma opção por quadro. A soma zera depois de 0,35 s parada,
  também quando a lista volta depois da mochila, do menu ou de montar.
- **A gaveta do fogão** (`ArmaJogador.PelaMalha`/`NaMalha`): de lado, a mira na bolinha da gaveta pegava o forno, porque a
  caixa da porta do forno é folgada na frente (o puxador) e o raio passava por ela antes de chegar à gaveta. Agora o raio
  é medido nos triângulos de cada parte (as 153 malhas das partes que abrem são legíveis e pequenas), numa janela de 60 cm.
  Na rodada 13b, 9 de 10 miras certas por 5 ângulos. A que erra é a do canto: com a câmera atrás da frente do fogão, a
  frente da gaveta nem aparece, e vale o forno (a gaveta fica na lista, pela roda).
- **O zoom de mãos livres no teste:** o `ArmaJogador.MirarNoTeste` também liga o `ZoomDasMaos`, para o teste pelo MCP.
- **As lojas do Dia 0:** os produtos de cada prateleira e as roupas de cada móvel são um grupo, como as gavetas: uma
  bolinha só por móvel, e vale a fileira da mira (pela proximidade, ganhava sempre a fileira na altura do peito). Onde a
  caixa sólida do móvel cobre as fileiras (a geladeira e a vitrine da lanchonete da Woodcreek, a mesa das mochilas da
  loja de roupas), a mira que bate nela a até 30 cm do produto vale o produto (`ProdutoNaPrateleira.GanhaDe`).
- **Os textos que ainda falavam do jeito antigo:** o assar na aba Criar ("escolha \"Assar no espeto\" na lista do E" da
  fogueira, e não "clique no fogo": o clique com a carne na mão agora come), o barricar nas tábuas, na habilidade, no
  menu do desenvolvedor e no detalhe da mochila ("escolha \"Barricar com as tábuas\" na lista do E e segure E"), a tabela
  de controles do `README` (a roda, o direito, o X e o E) e o resumo da barra de atalhos. Na habilidade, também saiu o
  engano da ferramenta: as tábuas são feitas à mão, com o machado na mochila, e o desmontar não pede ferramenta nenhuma.

### A segunda revisão (05/12)

- **A janela de 60 cm acaba na parede** (`ArmaJogador.PelaMalha`/`TapaOE`): o raio que passava pela sobra do gatilho do
  espelho-armário do banheiro, sem tocar na porta dele, atravessava a parede e abria o espelho-armário do apartamento
  vizinho (os banheiros de dois apartamentos ficam dos dois lados da mesma parede, na mesma altura). Agora a busca pela
  malha para no primeiro sólido depois da parte, e uma parte só vale se o raio pega a malha dela antes desse sólido.
- **Os produtos nas lojas giradas** (`ProdutoNaPrateleira.JuntoDoGatilho`): os 30 cm eram medidos na caixa do mundo do
  gatilho, e as lojas da Woodcreek ficam de 7 a 13° fora do eixo, então a caixa de uma fileira comprida crescia até 27 cm.
  Mirando a divisória da gôndola, ia para o carrinho o produto do outro corredor, que nem aparecia. Agora a medida é na
  caixa girada, e o ponto atrás da fileira (do outro lado da gôndola ou da parede da loja) não vale. As roupas usam a
  frente da fileira delas (`RoupaNaLoja.fileira`).

## Etapa 3: só terceira pessoa (feita em 05/12/2026)

### As decisões do Pedro (05/12)

- "Eu quero realmente colocar o jogo em terceira pessoa [...] mas não exclua o sistema, se futuramente precisarmos, vai
  ter." A primeira pessoa fica liberada "somente e exclusivamente" nos veículos (carros e motos), para dar a partida.
- **O botão direito: tudo em terceira pessoa.** Segurar = o zoom por cima do ombro, com qualquer arma e de mãos livres. O
  clique só abre a luneta, nas armas que têm luneta (a sniper); nas outras, o clique não faz nada a mais.

### O que foi feito

- **A primeira pessoa a pé, guardada:** `CameraTerceiraPessoa.PrimeiraPessoaAPe` (começa cada Play com a constante
  `PrimeiraPessoaAPeDeSaida = false`). Com ela false: a pé sempre a terceira pessoa, o V não troca a pé, a luneta é pelo
  clique. Para religar tudo como antes, basta pôr a constante em true. As escolhas estáticas voltam ao começo em cada Play
  (`SubsystemRegistration`), porque o domínio não recarrega.
- **Os veículos:** a câmera de trás é a de começo (`PassageiroDoCarro.CameraDeTrasNoVeiculo`); o V troca para a primeira
  pessoa só lá dentro (a ignição, a ligação direta, o mostrador da chave). Na câmera de trás, a cabeça (o pivô de onde sai a
  lanterna do dono) vai para o olho no banco olhando para a frente, e não para o chão.
- **A luneta pelo clique, vista da terceira pessoa:** o círculo fica no meio; a cruz vai para onde o tiro vai (o tremor do
  braço, a febre) e fica laranja quando algo perto da cabeça bloqueia o tiro. O corpo do dono some com ela aberta.
- **O capô e a sinuca** saem de trás do ombro (antes pulavam para dentro da cabeça), sem os braços da primeira pessoa.
- **A proteção:** o espiar pela quina passa a câmera de terceira pessoa para o lado livre; mirar ali não leva mais à
  primeira pessoa.

### Os textos sobrepostos (o pedido do Pedro: "vi isso na geladeira")

- **No veículo:** a linha dos comandos e a dica da chave ficavam por cima da barra das armas; agora sobem para cima dela
  (`InventarioJogador.TopoDaBarra`). Com o capô aberto, a barra sai da tela (a caixa das instruções do capô fica embaixo).
- **O piloto armado da moto:** a munição ficava por cima do velocímetro; o velocímetro sobe para cima do HUD da arma
  (`ArmaJogador.TopoDoHudDaArma`).
- **Os avisos do carro (4 ou mais) e os símbolos dos estados:** os símbolos sobem para cima do canto do motorista
  (`PassageiroDoCarro.TopoDoCanto`), e também para cima da linha dos comandos quando ela sobe com o aviso da barra.
- **Numa tela estreita (4:3),** o aviso do carro que cairia na altura da linha dos comandos pula para cima dela.
- **A lista do E** não fica mais em cima da cruz da mira quando não cabe embaixo, e o XP fica acima da cruz.

### As revisões (05/12)

- **A primeira (14 achados, todos corrigidos):** a cabeça e a lanterna na câmera de trás; o capô; a sinuca; o espiar
  entrando no carro (a câmera ia para a cabeça); a cruz bloqueada e o corpo na luneta; a mira do rifle de sucata (a
  dispersão sem a luneta); o FOV e a luneta na rede quando a arma desliga; o tremor mostrado na luneta; os estáticos da
  lista do E; o XP em cima da cruz; a câmera na água (não entra nem sai da água sozinha); o carro dos rebeldes "alcançando"
  na frente da câmera do anfitrião.
- **A verificação (9 achados confirmados, todos corrigidos):**
  - com o capô aberto, os avisos do inventário (a recusa da peça, o "Jogo salvo.") vão para o rodapé do capô;
  - o corpo fica transparente e some no caminho da câmera até o motor (antes ela passava por dentro dele, opaco);
  - fechando a luneta colado numa parede, o corpo volta já transparente (sem piscar opaco);
  - a cruz da luneta não passa mais do círculo, e a marca de acerto vai na cruz;
  - o zoom das mãos solta quando a arma desliga (o banco do caiaque, o pulo da janela);
  - no modo antigo, o olho da primeira pessoa volta para a cabeça quando o controle sai (o desmaio, o pânico, o sono);
  - os símbolos dos estados e a linha dos comandos do motorista;
  - o carro dos rebeldes e o cliente: para onde ele olha no veículo agora vai pela rede (`JogadorRede.OlharNoVeiculo`).
- **A segunda revisão (6 achados confirmados e 3 derrubados; os 6 corrigidos):**
  - **o rodapé do motorista arrumado uma vez por quadro** (`PassageiroDoCarro.ArrumarORodape`):
    - a linha dos comandos tem margem dos dois lados: 182u (os medidores da fome e da sede acabam em 170u); com a
      silhueta do corpo na tela (`CorpoNoHud.NaTela`, `AreaDaSilhueta`), começa depois dela;
    - quando sobe para a faixa dos porquês ("MANCANDO:", "MIRA TREMENDO:"), fica na coluna da barra de atalhos;
    - se não cabe: a letra 12 e depois a quebra nos "·", subindo a partir de baixo;
    - a dica da chave segue a mesma margem e a mesma quebra, e o `TopoDoCanto` sobe junto;
  - **o piloto armado da moto:** a linha também sobe para cima do aviso da arma (quebrada ou emperrada, em H-122u);
  - **os avisos da direita** só desviam da linha quando o maior aviso possível chegaria nela (antes pulavam em 16:9 sem
    nada no caminho, ao apertar V ou ligar o motor);
  - **na caçamba,** o olhar vai pela rede em relação ao banco (antes chegava invertido, 180°);
  - **o olhar vai pela rede em toda fase** (entrando, dentro e saindo), e não só sentado;
  - **ao abrir o capô,** a transparência do corpo parte do valor de agora (antes voltava opaco por um instante).
- **Visto no teste da 4:3 (antigo, corrigido):** os porquês em cima da silhueta ("MANCANDO: PERNA ESQ. TORCIDA") quebravam
  no meio da palavra ("MANCAND" / "O:"), porque a coluna até a barra de atalhos tem só uns 68u. Agora, quando a frase não
  cabe numa linha, a letra desce (10, 9, 8) até a maior palavra caber (`CorpoNoHud.LinhaDoPorQue`/`MaiorPalavra`). Em 16:9
  a frase cabe inteira e nada muda.

### Os testes (no Play, cena `Scenes/Testes/TesteDoE`)

- Rodadas 15, 15b, 16 e 17 (`D:\Zombiegame\Trabalho-Claude\terceira_pessoa_jogo`): o começo em terceira pessoa, o V a
  pé sem efeito, a câmera de trás do carro e a primeira pessoa dentro dele, o rodapé do motorista, o capô, a luneta (livre,
  bloqueada, desligada, colada na parede), o espiar entrando no carro, o olhar no veículo pela rede, o zoom das mãos e o
  modo antigo guardado.
- Rodadas 18, 18b e 18c (a segunda revisão): o rodapé do motorista com a silhueta, com os porquês e com o aviso da barra
  (a linha sobe e fica na coluna da barra, em 2 linhas na letra 12), a tela 4:3 com e sem a silhueta, os porquês na 4:3
  sem quebrar no meio da palavra, e o olhar na caçamba com a câmera a 180°, 0° e 90° (o anfitrião calcula 0,0° de
  diferença). 16 conferências certas, 0 erradas, 0 erros do jogo.
- **Não testado no Play:** a moto (o piloto armado, e a linha acima do aviso da arma quebrada), a água, a sinuca (a cena
  de teste não tem água nem mesa), o tremor na luneta (não dá para forçar o tremor no teste), duas máquinas de verdade (o
  olhar do cliente vai pela rede, mas só o anfitrião foi testado), a luneta colada a menos de 0,515 m da parede (a câmera
  só chegou a 0,55 m).

### O que fica para depois

- O ouvido (`AudioListener`) continua na câmera.
- O molotov a pé já sai da cabeça, e os sons do golpe que usam a posição da câmera tocam sem posição (2D) só para o
  dono, então não mudam. Falta conferir o molotov jogado de dentro do veículo, com a câmera de trás.
- Os testes antigos em `_TestesDoClaude` que ligam e desligam a terceira pessoa pelo `Ligada` (a pé, agora não muda nada).
- Não há tecla para religar a primeira pessoa a pé (é a constante).
- O medo: a terceira pessoa deixa ver por cima dos muros; conferir nas fotos.

## A primeira pessoa na pesca e no caiaque (16/12/2026)

A pedido do Pedro ("na pesca eu quero que deixe em primeira pessoa também, igual o mecanismo do carro"; "o caiaque também
pode ter primeira pessoa"): com uma vara na mão a pé, e sentado no caiaque, o V troca entre a terceira e a primeira pessoa,
como no carro. A primeira pessoa é a que a pesca já tinha (os braços da vara, a linha saindo da ponta na tela); no caiaque,
a do remo de 07/11 (o corpo sem a cabeça).

- O código: `Player/CameraTerceiraPessoa.Pesca.cs` (a escolha `PrimeiraNaPesca`, o `PodeTrocarNaPesca`, o aviso "V: 1ª
  pessoa"/"V: de fora") e três trocas no `CameraTerceiraPessoa.cs`; no `JogadorRede.CorpoDoDono`, o peixe pesado no corpo
  tratado como o pneu. Nada pela rede.
- A escolha é uma só para a pesca e o caiaque, separada da do carro, e começa cada Play na terceira pessoa.
- Volta à terceira (e o V não troca): sem vara a pé, com arma, com o pneu ou o peixe pesado nas mãos (também sentado), nadando,
  na proteção, no craft, caído. Sacar a vara de novo volta à escolha lembrada.
- Testado no Play (3 rodadas, `Trabalho-Claude\pesca_primeira_pessoa\teste_play`): o lance, a boia, a briga e a pegada nas
  duas vistas, trocar com a boia na água e no meio da briga, o caiaque remando e pescando, o carro e a pistola como antes.
- Para o Pedro: na primeira pessoa no caiaque, olhando para trás (até 150°), o ombro e a mochila cobrem metade da tela.
- O giro limitado (16/12/2026, o Pedro: "limitar o giro"): na primeira pessoa no caiaque o olhar vai até 110° para os
  lados (`PassageiroDoCaiaque.GiroNaPrimeira`); na terceira, 150°. Trocar pelo V olhando a 150° já sai a 110°, sem deslizar.
  Com a vara a 110° a tela fica limpa; remando, o ombro e a manga ainda cobrem 4–25% da tela (quase igual de 60° a 110°):
  em 17/12 o Pedro decidiu deixar como está.
  Testado no Play (`Trabalho-Claude\nado_e_caiaque`).

## O nado sem o sapo (16/12/2026)

O Pedro: "as pernas abrem demais, parece um sapo". O `Nadar.anim` e o `Boiar.anim` (do Blender, `agua_animacoes.py`) tinham
a pernada de peito: os joelhos abriam até 0,73 m nadando e 0,79 m boiando (o quadril mede 0,19 m). Agora as pernas são
reescritas na Unity pelo `Editor/MontagemDaAgua.PernasDoNado.cs` (menu "Zombie City Cleaner > Jogador > Corrigir as pernas
do nado", e no fim do "Montar o nado e a remada", para o sapo não voltar): no Nadar, a pernada alternada de crawl, pequena,
3 batidas de cada perna por braçada; no Boiar, as pernas juntas pedalando. Os braços, o tronco e o quadril não mudaram
(ainda o nado de peito). Os números ficam nas structs `PernasDoNadar` e `PernasDoBoiar`. Joelhos a 0,22 m, coxas abrindo 2–3°.
Testado no Play (nadar, rápido, boiar, mergulho, entrar e sair, visto por outro jogador); as cópias de antes em
`Trabalho-Claude\nado_e_caiaque\antes`.
