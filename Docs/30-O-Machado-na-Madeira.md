# O machado na madeira: o corte onde o fio bate e o machado preso

Pedido do Pedro, de 05/12/2026, enquanto ele fazia as animações novas do machado com a sessão "O Oco":

> "eu queria incrementar uma coisa que eu tinha dito antes: O machado ficar preso em alguns hits na árvore. Eu também quero
> adicionar um negocio importante. Hoje no jogo quando batemos com o machado, não corresponde ao local exato que a árvore
> quebra ou se parte, seria interessante se isso existisse (Ou a gente coloca todos os hits no local onde a árvore se quebra
> - o mais facil a se fazer ou a árvore vai se quebrar onde batemos realmente)."

## As decisões do Pedro (05/12)

- **A árvore em pé se parte onde o fio bate.**
  - O entalhe fica exatamente onde o fio encosta: a 0,93 m do chão (a altura do golpe aprovado, o `Machado_Lateral`), no
    ângulo de onde o jogador está. Acabam os 4 lados fixos.
  - Ela se parte ali. O toco é a própria árvore até o corte, com a casca dela. A parte de cima cai a partir do corte.
  - O jogador se ajeita até 15 cm (ou dá um passo) para o fio casar com a casca. Isso entra com os clipes novos.
- **O tronco deitado se divide onde você bate.**
  - O primeiro golpe escolhe a divisa, com um tamanho mínimo de tora. Os golpes seguintes vão no mesmo entalhe.
  - Quando solta, a tora sai de verdade daquele ponto: o tronco fica mais curto e a tora vai para o lado.
- **O machado preso: clicar para puxar.**
  - Em cerca de 1 golpe a cada 4 na madeira (mais com o vigor baixo), o machado crava e fica.
  - Um clique puxa, com tranco e rangido. Preso, não golpeia nem troca de arma.
  - Andar para longe larga o cabo: o machado fica cravado na árvore e volta pelo E.
- **O machado preso no zumbi** (o Pedro pela sessão "O Oco": "seria interessante também essa mecanica no zumbi, como se
  estivesse preso nas visceras dele"; as escolhas dele aqui):
  - **"Vivo, e ele leva":** o machado crava num zumbi vivo e o jogador solta na hora. O zumbi sai andando com ele na barriga;
    para recuperar, é preciso matá-lo e pegar o machado no chão, do lado do corpo, com o E.
  - **A chance: 1 em 10** golpes que pegam no tronco de um zumbi vivo.

## O que a sessão "O Oco" disse dos clipes (05/12)

Os clipes ficam em `D:\teste blender\Machado_3P` (fora do repositório). A integração está em `INTEGRACAO.md`, lá.

- Todos os clipes são a 30 fps, de corpo inteiro, no esqueleto do corpo de hoje.
  - `Machado_Segurar`, 2 s: **aprovado**.
  - `Machado_Lateral`, 1,0 s: **aprovado**.
  - `Machado_Diagonal` e `Machado_Vertical`, 1,0 s: **rascunhos**.
- **O acerto é no quadro 12 (0,40 s).** O jogo hoje usa 7/24 s.
- **No Lateral:** o fio a 0,93 m do chão; o centro do tronco 0,64 m à frente e 0,57 m à direita da raiz, com raio de 0,16 m; o
  fio entra 2 cm.
  - Crava no quadro 12, dá um tranco no 13, fica cravado até o 15 e sai da madeira no 16.
- **No Vertical (a tora):** o fio a 0,285 m; o centro da tora 0,62 m à frente e 0,40 m à direita, com raio de 0,15 m.
- **Os clipes trazem um osso "arma" filho do hand.R, animado.** O machado gira dentro das mãos.
  - Hoje o `MontagemDasArmas` joga fora as curvas desse osso e prende o machado com uma pegada fixa.
- **Os FBX só saem depois da aprovação do Pedro.**
- **Pedi ao O Oco** um laço `Machado_Preso` (1,0 s, o fio parado na madeira) e um `Machado_Puxar` (0,6 s, o fio sai no
  quadro 6). Também pedi a posição do fio quadro a quadro.

## O que existe hoje (e os desencontros)

- **O golpe** é uma esfera da mira (`ArmaJogador.Golpear`).
  - Na árvore, o cliente manda um dos 4 lados (norte, leste, sul, oeste) e a altura do ponto da mira (`GolpeNaArvore`).
  - O servidor limita a altura a 0,35–1,4 m e só conta os golpes por lado (`MundoDeLakewood.GolpeNaArvoreRpc`).
- **O entalhe** de cada lado fica na altura do primeiro golpe daquele lado, para sempre, e no ângulo fixo do lado.
  - Um golpe 40° para o lado ou 30 cm mais alto marca o entalhe longe de onde o machado bateu.
- **A árvore cai** inteira, girando pelo pé (que fica 15 cm abaixo do chão).
  - O toco é um cilindro escuro de 8 lados, igual para todas, de 0,48 m.
  - O entalhe estava a 0,9 m e some na queda.
- **O tronco deitado** se divide em divisas fixas (`TroncoNoChao.Corte(i)`). O ponto do golpe só serve para as lascas.
  - O tronco continua inteiro até sair a última tora.
- **Defeito visto de passagem:** de longe, a árvore deitada mostra o cartaz (LOD2) em pé.
- **O golpe do corpo** é o `Machado_Golpe` (0,9 s, na camada "Braços"). Não existe estado de "preso" na rede.

## Etapa 1: o entalhe onde o fio bate (árvore em pé)

- **O ponto do fio.** Uma classe nova, `Player/FioDoMachado.cs`, guarda as medidas dos clipes do O Oco: a altura do fio, o
  centro do tronco e da tora em relação à raiz, o quadro do acerto. O golpe na árvore passa a usar:
  - **o ângulo:** do centro do tronco até a raiz do jogador, em graus (0–360, no chão), sem arredondar para os 4 lados;
  - **a altura:** a raiz do jogador + 0,93 m, menos o pé da árvore.
- **No servidor**, cada árvore ganha até 4 entalhes livres, cada um com o ângulo, a altura e os golpes.
  - Um golpe a até 30° de um entalhe aprofunda esse.
  - Mais longe, abre um entalhe novo (com 4 já abertos, vai para o mais perto).
  - **A regra de cair continua a de hoje, com ângulos livres.** Um entalhe fundo e outro fundo a 120° ou mais dele derrubam
    a árvore, para o lado do primeiro que ficou fundo (o entalhe de abate).
  - **(A revisão de 05/12/2026)** ela cai longe de quem derrubou, puxada para o lado do de abate até 60°. O fio pega a casca
    de lado de onde o jogador está (uns 80° na distância do clipe; colado no tronco, até 175°). Caindo reto para o de abate,
    ou para o lado oposto ao corte que derrubou, ela podia cair em cima de quem cortava. Agora quem derruba fica sempre a
    120° ou mais da linha da queda.
  - Com 4 abertos, sai primeiro um que não derruba (o mais raso). Se todos derrubam e o golpe novo não derrubaria, ele não
    abre nada nem conta.
  - Os golpes por entalhe continuam pela altura da árvore: 1, 2 ou 3.
- **O desenho:**
  - o `CorteNaMadeira.Malha` ganha o ângulo livre (hoje só aceita os 4 lados);
  - o `LakewoodNaCena.MarcarEntalhe` desenha cada entalhe no ângulo e na altura dele;
  - as lascas e o tremor saem do ponto do fio.
- **Os avisos** passam a falar de "o corte" e "o lado oposto", sem "este lado 1 de 3".

## Etapa 2: a árvore se parte no corte

- **O corte da malha** (novo `World/CorteNoPinheiro.cs`):
  - corta a malha do pinheiro (legível, uma submalha só) num plano horizontal, sem mexer no asset;
  - fica a parte de baixo (o toco) ou a de cima (o que cai);
  - os triângulos que atravessam o plano são aparados;
  - os contornos da casca (cor A = 0) viram uma tampa de madeira numa submalha a mais, com os anéis (uma textura feita no
    jogo), num material URP/Lit;
  - os galhos (as cartas) só são aparados, sem tampa.
- **O toco:**
  - é a malha do LOD0 abaixo do corte, com a casca e o tom da própria árvore (o pivô é o mesmo: o tom não muda);
  - fica no lugar do cilindro escuro, com a altura de cada árvore;
  - as malhas ficam em cache por espécie e altura (de 2 em 2 cm).
- **A altura do toco vai pela rede e no save:**
  - uma lista nova `NetworkList<TocoDaArvore>` (`chave`, `altura`) no `MundoDeLakewood`;
  - no save, `tocosDasArvores`;
  - **num save antigo:** a árvore sem altura ganha um toco de 0,6 m do pé (uns 45 cm acima do chão);
  - **a roída pelo castor:** tem o toco roído dela, então fica sem esse toco.
- **A parte de cima cai na dobradiça.** O `TroncoNoChao` ganha:
  - `corte`: a altura do corte, do pé;
  - `dobra`: do centro até a dobradiça, para o lado da queda, que é a parte de madeira que sobra entre os dois entalhes.
  - Com isso:
    - `Pivo = pe + cima·corte + frente·dobra`;
    - `Ponto(s) = Pivo + Giro·(cima·(s − corte) − frente·dobra)`;
    - num save antigo (os dois em 0), tudo fica como hoje.
- **O pé escorrega do toco** (06/12/2026, a decisão do Pedro: "Escorrega para o chão"):
  - a árvore bate no chão com o pé ainda no toco; depois, em 0,5 s, o pé escorrega uns 25 cm para a frente e desce até
    o chão, e o tronco fica deitado reto, ao lado do toco (o som e a poeira no pé);
  - o anfitrião calcula onde ele para (`deslize` e `inclinacaoNoToco` no `TroncoNoChao`, pela rede e no save);
  - não escorrega a árvore cortada rente ao chão (a roída pelo castor, os saves de antes) nem a que cai morro acima,
    onde o chão já encosta;
  - assim o golpe Vertical do O Oco e o machado preso na tora pegam o tronco na altura do chão.
- **A árvore que cai:**
  - é o prefab com o LOD0 e o LOD1 trocados pela parte de cima, com a tampa;
  - o cartaz (LOD2) sai, e isso também conserta o cartaz em pé de longe;
  - gira na dobradiça;
  - o colisor e o obstáculo começam no corte.
- **O shader das árvores** (`ArvoreRealista.shader`) ganha `_PivoDaArvore`, para o tom e a fase do vento não mudarem
  enquanto a parte de cima gira.
  - Hoje o tom vem do pivô do objeto, que passaria a andar.
  - Vale só no objeto que cai, pelo `MaterialPropertyBlock`.

## Etapa 3: as toras se separam onde você bate

- **O `TroncoNoChao` ganha:**
  - `inicio`: onde o tronco que sobrou começa, do pé (no começo, o `corte`);
  - `ondeCorta`: o corte em andamento (0 = nenhum).
- **O golpe no tronco deitado:** o servidor projeta o ponto no eixo do tronco.
  - **Sem corte em andamento**, o golpe escolhe a divisa. A tora (do `inicio` até ali) precisa ter de 0,6 a 1,6 vezes a
    tora normal (o tronco dividido pelas toras de hoje, 2 ou 3), e no mínimo 1 m.
    - Curta demais: aviso "corte mais longe da ponta".
    - Comprida demais: aviso "corte mais perto da ponta".
    - Nos dois casos o golpe não conta.
  - **Com corte em andamento:** um golpe a até 60 cm da marca aprofunda o corte. Mais longe, aviso "volte ao corte começado".
  - **Fundo o bastante** (os golpes de hoje: 2, 3 ou 4):
    - a tora sai ao lado daquele trecho, e o tronco fica mais curto (o `inicio` vai para a divisa);
    - se o que sobra até a copa for menor que a tora mínima, vira gravetos (se tiver 0,5 m ou mais) e o tronco acaba (afunda,
      como hoje).
  - **A árvore pequena** (gravetos) continua com 2 golpes, mas o entalhe fica onde o golpe bate.
- **O desenho:**
  - a árvore deitada troca as malhas pela parte acima do `inicio`, e o colisor e o obstáculo encurtam;
  - o entalhe do corte de agora fica na marca (o lado de cima do tronco).
- **Save antigo, com cortes feitos nas divisas fixas:** o `inicio` vem das divisas de hoje.

## Etapa 4: o machado preso

- **A chance:** em cada golpe de machado que pega na madeira (árvore em pé ou tronco deitado), 25%; sem vigor, 40%.
- **Preso:**
  - o golpe para no instante do acerto: o estado "Atirar" da camada dos braços fica parado nesse tempo, em todas as máquinas,
    por uma `NetworkVariable<bool>` no `JogadorRede`;
  - o peito para de seguir o olhar;
  - o corpo não gira (a cabeça olha) e não anda.
- **Clique: puxa.** O resto do golpe toca, com o tranco e o rangido da madeira. Depois de 0,3 s o machado está livre.
- **Largar o cabo:** o machado fica cravado. Acontece quando você:
  - segura o andar por 0,4 s;
  - aperta o G;
  - toma um golpe forte (como o pneu);
  - ou entra na água, no carro, cai ou morre.
  - **(A revisão de 05/12/2026)** o dono avisa ao anfitrião onde o machado prendeu (a madeira e a pose da mão). No golpe
    forte, na queda e na morte, quem larga é o anfitrião, na hora, antes da mochila da morte, e o resultado é igual no
    anfitrião e no cliente. Antes, no cliente, o machado ia para a mochila da morte.
  - **(A verificação)** a pose guardada é a da hora em que prendeu (e a de quando assentou, no chão): largar no meio do pulo
    não crava o machado no ar. O golpe no meio do pulo não prende. Clicando para puxar, o anfitrião esquece na hora: um golpe
    forte no meio do puxão não crava o machado que está saindo, e morrer nesses 0,3 s leva o machado na mochila da morte. O
    puxão começado termina em 0,3 s mesmo com uma tela aberta.
  - No golpe que solta uma tora, vale o começo do tronco de antes do golpe: o machado sai na mão no quadro seguinte, igual
    no anfitrião e no cliente.
  - No tronco deitado, a referência do machado preso é o ponto onde o golpe bateu na casca, e não o fio. O fio fica na
    altura do chão. (Desde 06/12/2026 o pé do tronco escorrega do toco para o chão.)
- **Preso, ficam travados** o golpe, as teclas 1, 2 e 3, o X, o R, a mochila e o atalho. O E continua.
- **O machado cravado:**
  - uma lista nova no `MundoDeLakewood`: o machado, o desgaste, as cores, a chave da árvore (ou do tronco) e a posição e o
    giro 3D, com o fio no corte e o cabo para fora;
  - vai no save;
  - o E mostra "Pegar o machado";
  - se a árvore cair ou o tronco acabar, ele vira item no chão.
- **Os clipes `Machado_Preso` e `Machado_Puxar` do O Oco** entram no lugar da pose parada quando chegarem.

## Etapa 4b: o machado cravado no zumbi vivo

- **Quem decide:** o dono sorteia (10%) no golpe do machado no tronco de um zumbi vivo, sem pedra (`ArmaJogador.Preso.cs`,
  `TalvezCravarNoZumbi`). O anfitrião confere se ele continua vivo depois do golpe, que chegou antes; se o golpe matou,
  derrubou ou petrificou, o machado fica na mão. Os chefes não entram.
- **A pose:** a da peça na mão do corpo naquele instante, empurrada até a cabeça entrar 4 cm no ponto, local no osso da
  hitbox onde pegou. Vai pela rede o índice da hitbox, a posição e o giro locais. (O O Oco sugeriu isso no lugar de uma pose fixa
  do render; com o `fio_Diagonal.json`, a direção do empurrão passa a ser a do fio, o `fio_aponta`.)
- **A lista** fica no `ZombieManager` (`ZombieManager.Machados.cs`, até 3 por zumbi e 32 no total). Cada máquina desenha o
  machado no osso do zumbi ou da cópia dele (`Zumbi.Machado.cs`), e ele some e aparece com o corpo.
- **Para onde vai o machado:**
  - o zumbi morre: o machado cai **no chão, do lado do corpo** (a revisão de 05/12/2026: o corpo é um recipiente que some em
    10 min, tem teto e não vai no save; o item no chão fica e vai no save);
  - o zumbi volta ao pool sem morrer (longe de todos, o fim da partida): no chão, do lado dele;
  - o save: os zumbis não voltam do save, então o machado vai para o chão do save, no pé do zumbi.
- **O clipe do O Oco:** `Machado_Soltar_Zumbi` (0,4–0,5 s, saindo do Diagonal no quadro 12: as mãos escapam do cabo e os
  braços recuam). Até ele chegar, a mão só fica vazia.

## O que foi feito (05/12/2026)

Tudo compila fora da Unity (0 erros). **Ainda não foi testado no Play** (a Unity está fechada enquanto o Blender trabalha).

- **O fio:** `Player/FioDoMachado.cs` (o ponto do fio no tronco em pé e no deitado, a partir da raiz do jogador).
- **A árvore em pé:** `MundoDeLakewood.Arvores.cs` (os entalhes livres, até 4, o abate e o lado oposto a 120°, a reciclagem
  do entalhe menos útil para nunca travar), `LakewoodNaCena.Arvores.cs` (o entalhe desenhado no ângulo e na altura, o toco de
  verdade com `CorteNoPinheiro.Toco`), `FlorestaDoMundo.Corte.cs` (a altura de cada toco; os saves antigos, 0,6 m).
- **A queda:** `MundoDeLakewood.Troncos.cs` (`TroncoNoChao` com o corte, a dobra, o começo e a divisa), `LakewoodNaCena.Troncos.cs`
  (a copa recortada acima do corte, o LOD2 fora, a dobradiça), `Shaders/ArvoreRealista.shader` (`_PivoDaArvore`: a cor e o vento
  não mudam com o pivô da queda).
- **As toras:** o primeiro golpe escolhe a divisa (entre `ToraMinima` e `ToraMaxima`), a tora sai do começo até ali, e o tronco
  fica mais curto; a pequena vira gravetos.
- **O machado preso:** `ArmaJogador.Preso.cs`, `JogadorRede.Machado.cs`, `InventarioJogador.Machado.cs`,
  `MundoDeLakewood.Machados.cs` (o machado cravado na madeira, o E, o save); as travas em `InventarioJogador.cs` e
  `TelaDoInventario.cs`.
- **O machado no zumbi:** `ZombieManager.Machados.cs`, `Zumbi.Machado.cs`, `SaqueDosZumbis.cs`.
- **O F1, aba Habilidades:** "Prender o machado" (o próximo golpe na madeira prende, sem sorteio) e "Cravar no zumbi" (o próximo
  golpe no tronco de um zumbi vivo crava).
- **A rede:** `VersaoDaRede` 41.

## Etapa 5: os clipes novos (quando o Pedro aprovar e o O Oco exportar)

O `INTEGRACAO.md` do O Oco pede:

- a pegada nova e o osso "arma" animado (o `MontagemDasArmas` para de jogar fora as curvas dele);
- o acerto em 0,40 s e o intervalo de 1,0 s;
- a escolha do golpe pela mira: tora no chão → Vertical; árvore a até 4,5 m → Lateral; o resto → Diagonal;
- **o ajuste do jogador** nos quadros 0 a 8, para o fio casar com a casca: até 15 cm, ou um passo;
- o corpo travado no Lateral e no Vertical.
- **Os fios novos:** o O Oco gera de novo o `fio_Lateral.json`, o `fio_Vertical.json` e o `fio_Diagonal.json` quando o Pedro
  aprovar a v7. O Vertical mudou no quadro 12: a tora a 0,405 m à direita e 0,659 m à frente, o fio a 0,256 m do chão, entrando
  4,4 cm. Os números do `FioDoMachado` mudam com eles.
- **Os clipes do machado preso:** `Machado_Preso` e `Machado_Puxar` (árvore, do Lateral f14), `Machado_Preso_Tora` e
  `Machado_Puxar_Tora` (do Vertical), `Machado_Soltar_Zumbi` (do Diagonal f12).

### O que foi feito na etapa 5 (06/12/2026)

- **Os golpes em 3ª pessoa:** Lateral (árvore em pé), Vertical (tora no chão) e Diagonal (o resto, e andando), escolhidos pela
  mira (`ArmaJogador.GolpesDoMachado.cs`), com o ajuste de até 15 cm até a madeira; a rede leva o golpe (`MachadadaRpc`,
  `VersaoDaRede` 42).
- **O Preso e o Puxar no corpo** (`JogadorRede.GolpesDoMachado.cs`, `MontagemDasArmas.Machado3P.cs`):
  - o golpe segue até a metade (o acerto) e passa em 0,08 s para o `Machado_Preso` (árvore) ou o `Machado_Preso_Tora`
    (tora), em laço, nas duas camadas (Base e Braços);
  - o clique toca o `Machado_Puxar` / `Machado_Puxar_Tora` (0,6 s) e o corpo volta para a Locomoção e o Segurar;
  - largar o cabo (andar, pular, o G, um golpe forte) sai do Preso em 0,2 s, sem o puxão.
- **A revisão (06/12):** ao largar, o dono marca o bit 0x40 no `GolpeDoPreso`; o corpo sai da pose na hora em todas as
  máquinas, sem esperar o anfitrião confirmar (antes, o corpo andava, nadava ou pulava ainda na pose do machado preso).
- **A chance de prender pelo desgaste** (`ArmaJogador.Preso.cs`), **números confirmados pelo Pedro em 06/12/2026:**
  - o desgaste vai de 0 (novo) a 100 (quebrado); até 30% de desgaste o machado não prende;
  - `FatorDoDesgaste(d) = clamp01((d − 30) / 70)`: de 0 (com 30%) a 1 (todo gasto);
  - na árvore e na tora: 40% (60% sem vigor) vezes o fator;
  - no zumbi vivo: 15% vezes o fator (antes, 1 em 10 sempre);
  - exemplo: com 65% de desgaste, o fator é 0,5, e a chance na árvore fica em 20% (30% sem vigor).
- **As árvores do teste na cena `Scenes/Testes/TesteDoE`** (`LakewoodNaCena.Teste.cs`, `CenaDeTesteDoE.PorAsArvores`):
  - 5 pinheiros de verdade do Lakewood à esquerda da casa (alto, médio e pequeno numa fila; outro alto e outro médio atrás);
  - o mesmo caminho do jogo (entalhes, queda, toco, toras, machado preso e cravado), com o chão plano e sem o mapa;
  - nesse modo a cena não vira o Lakewood (`LakewoodNaCena.Instancia` e `MundoDeLakewood.Instancia` continuam vazios): as
    árvores usam o `DasArvores`, que no jogo é o próprio Lakewood.
- **Para derrubar:** um entalhe fundo de um lado (o de abate: ela range) e outro a 120° ou mais dele. Ela cai para o lado do
  de abate, longe de quem deu o último golpe. Golpes por entalhe: 1 (abaixo de 8 m), 2 (abaixo de 14 m), 3 (as altas).
  Bater sempre do mesmo lado não derruba.
- **As correções das rodadas de teste (06/12), achadas por uma revisão em três lentes e conferidas no Play:**
  - **o golpe que não juntava no mesmo entalhe:** o ponto do fio na casca pula até ~30° por golpe (o ajuste e a distância),
    e cada golpe abria um entalhe novo, sem nunca chegar ao fundo. Agora os golpes se juntam pelo **lado** de onde o jogador
    bate (o ângulo dele em volta do pé). A **cunha** vai para onde a lâmina entrou no último golpe que aprofundou (o fio muda
    de ângulo com a distância e o giro: até ~80° do lado do jogador, na distância do clipe), e a **altura** fica a do primeiro;
  - **o corpo escorregando de lado no Lateral:** o ajuste puxava o jogador uns 40 cm para o lado. Agora, fora do limite,
    ele só chega para a frente ou para trás, na direção do tronco (`FioDoMachado.AjusteNoLateral`);
  - **o ajuste que ia junto no teleporte:** o `Teleportar` zera o resto do ajuste, as travas do golpe e o giro da cabeça;
  - **o tronco deitado só encostava no toco pela ponta:** agora ele procura o apoio do corte até 92% da altura;
  - **o bit de largar apagava o do andando:** o `GolpeLargando` (0x40) virou constante, e só ele sai da conta do golpe parado
    (o Diagonal andando preso fica só nos braços, como antes).
  - **o Vertical que não acertava** (a rodada 7, quadro a quadro): o golpe era escolhido com a tora na mira, mas o ajuste
    leva o corpo 15 cm para a frente e a linha da mira (que não se mexe) passava por cima da tora no acerto. Com o olhar a
    ~40°, o golpe certo não fazia nada. Agora, se a esfera do acerto não pega nada (ou só pega o que está atrás dela), o golpe
    bate na madeira que a escolha viu, desde que ela esteja ao alcance de verdade (1,6 m mais o raio do golpe) e, na tora,
    ainda no mesmo lugar (uma tora pode ter saído nesses 0,4 s);
  - **o tranco na madeira** (o tremor da câmera quando o machado entra) nunca tocava: o `_naMadeira` era apagado antes. Agora
    toca.
- **Mirar a tora em 3ª pessoa:** o golpe vai pelo centro da tela. Para o Vertical, a cruz precisa estar na tora. A cada
  Vertical o corpo chega 15 cm mais perto, até a lâmina cair no eixo da tora (uns 0,7 m do eixo), e o olhar precisa descer
  junto: com a cruz passando por cima da tora, sai o Diagonal, que não corta.
- **As rodadas no Play** (`D:\Zombiegame\Trabalho-Claude\machado_na_madeira\rodada_arvores3` a `rodada_arvores10`):
  - a alta derrubada em 3 + 2 golpes, longe da casa, com a cunha seguindo a lâmina (o entalhe de abate a 306°, o do lado
    oposto a 126°, 180° um do outro);
  - a tora de 3 m saindo em 4 Verticais;
  - o `Machado_Preso_Tora` nas duas camadas, o `Machado_Puxar_Tora` no clique e o corpo de volta na Locomoção;
  - a rodada 10: 9 de 9 conferências e 0 erros do jogo.
- **Para o Pedro olhar:** o toco fica alto (o fio entra a 0,97–1,18 m do chão), e no pinheiro pequeno o toco de 1,18 m ainda
  leva um anel de galhos.

## Etapa 6: a v2 do O Oco, os golpes do Pedro (08/12/2026)

O Pedro posou de novo os três golpes com uma pegada nova, e o O Oco exportou os 9 clipes nela:
`D:\teste blender\Machado_3P\export\pedro\Personagem_PrincipalBloco_Machado3P_v2.fbx` (21:08, 3,98 MB). Ele substitui o FBX
de antes. O Pedro pediu para deixar tudo pronto com a Unity fechada: "tem como já ir compilando os machados? ai quando abro a
unity já fica tudo pronto".

**As medidas** (Blender sem janela, só lendo os FBX; `D:\Zombiegame\Trabalho-Claude\machado_na_madeira\v2_medidas`):
- O meio do fio fica no osso "arma" em (0; 0,536; -0,113) m. Esse ponto foi achado pelos `fio_*.json` de 06/12 contra o FBX que
  estava no jogo, com erro de 0,08 mm.
- Na v2 os golpes mudaram de verdade. As mãos e a arma andam até 62 cm do lugar de antes.

| Golpe | Onde o fio para (x direita, y cima, z frente) | Antes |
|---|---|---|
| Lateral (árvore) | quadro 12: (-0,08; 1,12; 0,71), na frente | quadro 12: (0,46; 0,93; 0,73), à direita |
| Vertical (tora) | quadro 11: (-0,07; 0,30; 0,58), na frente | quadro 12: (0,46; 0,25; 0,63), à direita |
| Diagonal (zumbi) | quadro 11: (0,45; 0,85; 0,74), à direita | quadro 12: (0,44; 0,81; 0,74) |

- O acerto passa a ser no quadro 11 (0,367 s), como o O Oco disse.
- O Preso e o Puxar saem do quadro 14 do golpe (antes 15).
- O fio sai da madeira por volta do quadro 6 no Puxar (0,2 s) e do 7 no Puxar_Tora, que agora tem 0,8 s.
- O Soltar_Zumbi começa no quadro 11 do Diagonal.

**O que mudou no código** (compilado fora da Unity, 0 erros):
- `FioDoMachado.cs`:
  - os três caminhos do fio, medidos na v2;
  - o acerto no quadro 11 e a preparação até o quadro 7;
  - a trava do Diagonal até o quadro 11;
  - a altura do corte na árvore, 1,12 m;
  - para onde o fio aponta no Lateral e no Diagonal.
- `Itens.cs`: o impacto do machado em 11/30 s.
- **O giro até a madeira:**
  - A mira de 3ª pessoa cai à direita, porque a câmera fica 0,5 m à direita da cabeça. O Lateral e o Vertical novos acertam na
    frente.
  - Na preparação (quadros 0 a 7) o corpo gira, até 75°, para a madeira da mira cair onde o fio crava. A cabeça gira ao
    contrário, então a câmera não mexe. No fim da trava (quadro 19) o corpo volta devagar, em ~0,25 s.
  - Código: `FioDoMachado.AjusteNoLateral` e `AjusteNaTora` (o `giro`), e `MovimentoPrimeiraPessoa.GirarNoGolpe`.
  - `FioDoMachado.SemGiroNoTeste` desliga o giro, para comparar.
- **O machado preso:**
  - o Preso entra no quadro 14;
  - o Puxar_Tora dura 0,8 s;
  - na tora o machado sai em 0,23 s.
- **O Machado_Soltar_Zumbi:**
  - Quando o anfitrião confirma que o machado ficou no zumbi, todos tocam o clipe. Ele segue no tempo do acerto, até a
    metade.
  - É de corpo inteiro. Andando, ou depois do Diagonal andando, toca só do peito para cima.
  - A mão fica vazia e o controlador troca, o que zera o Animator. Por isso o clipe é tocado de novo logo depois da troca.
- **A montagem** (`MontagemDasArmas.Machado3P.cs`):
  - a v2 como origem;
  - os estados `Machado_Soltar_Zumbi` (nas duas camadas) e `Machado_Soltar_Zumbi_Andando` (nos braços);
  - ao abrir a Unity, se a pasta do O Oco tem um FBX mais novo, a montagem roda sozinha uma vez, como o menu.
- As cópias de antes ficaram em `D:\Zombiegame\Trabalho-Claude\machado_na_madeira\v2_antes`.

**A revisão (workflow, 4 lentes e uma conferência por achado):** 8 achados, 6 confirmados e corrigidos:
- o golpe depois do Puxar_Tora não corta mais o fim dele, e o peito não dá tranco;
- o Soltar só toca de novo com a mão vazia (não com outra arma sacada logo depois);
- o corpo não pula para o outro lado quando o mouse mexe durante a trava;
- o `Olhar` (V, sentar no fogo, a proteção, o craft) zera o giro do golpe;
- a lanterna, vista pelos outros, segue a cabeça e não o corpo girado;
- o limite de altura do entalhe no Lakewood foi de 1,6 m para 2 m.

Tudo foi compilado de novo, com 0 erros.

**Falta (com a Unity aberta):**
- Conferir o console depois da montagem automática.
- No Play, testar:
  - o Lateral e o Vertical com a árvore e a tora na mira (o giro e o entalhe onde a lâmina bate);
  - o Preso e o Puxar, nos dois;
  - o Soltar_Zumbi pelo F1 "Cravar no zumbi", parado e andando.

### O teste no Play (09/12/2026)

As rodadas 1 a 7 rodaram pelo MCP na TesteDoE, com 0 erros do jogo. Os logs e as fotos estão em `D:\Zombiegame\Trabalho-Claude\machado_na_madeira\v2_jogo\rodada1` a `rodada7`.

**O que passou:**
- **Lateral na árvore em pé:** sai o Lateral, e o corpo gira uns 46° até o tronco enquanto a câmera fica parada (0,0°). Com o `SemGiroNoTeste`, não gira.
- **Derrubar:** 5 golpes de um lado e 3 do outro, e a árvore caiu.
- **Preso na árvore:** o Machado_Preso nas duas camadas. O puxão solta aos 0,25 s, e o Puxar toca até 0,78 s.
- **Vertical na tora:** sai o Vertical e conta na tora.
- **Preso_Tora:** nas duas camadas. O Puxar_Tora solta aos 0,23 s, toca até 0,85 s e o golpe seguinte só sai aos 0,75 s. O maior salto do peito num quadro é de 11,5° a 12,9°.
- **Soltar_Zumbi:** pelo pedido de cravar direto (`ZombieManager.PedirCravarMachado`), a mão fica vazia, o machado sai da mochila e o aviso aparece. O Soltar toca nas duas camadas e acaba em 0,65 s.

**Corrigido no teste:**
- **O giro na tora** (`FioDoMachado.AjusteNaTora`): o corpo girava até o ponto da mira. Com a mira na diagonal, o eixo ficava mais longe que o fio, e a lâmina batia no chão antes da tora. Agora o corpo gira até o ponto do eixo que o fio alcança, o mais perto da mira. Se o eixo estiver longe demais, fica de frente para ele. De perto (0,45 m da casca), a lâmina crava na tora.
- **A cápsula do corpo do zumbi** (a hitbox `Corpo`) também fica ligada de perto e pega parte dos golpes. Ali o machado nunca cravava. Agora vale o tronco se o ponto estiver a até 12 cm da hitbox do tronco (`ArmaJogador.TroncoPerto`).
- **`ArmaJogador.ParteNoTeste`** guarda a parte do zumbi que o último golpe pegou, para os testes.

**Achados para o Pedro decidir:**
- **De longe (0,8 m da casca), o Vertical cai antes da tora.** O fio do quadro 11 alcança 0,58 m à frente, e o ajuste anda no máximo 0,15 m. O golpe conta na tora, porque o acerto é a esfera da câmera, mas a lâmina bate no chão.
- **O machado quase nunca crava num zumbi atacando.** Em 30 golpes (de frente, de lado e por trás), o golpe pegou o braço ou a cabeça, nunca a barriga: o Oco vira na hora, e o bote põe a cabeça e os braços na frente.
- **A pose do machado no zumbi** (rodada 7) foi feita pelo roteiro, e não pela mão. Por isso o cabo ficou para fora. A pose de verdade, a da peça na mão, ainda não foi vista.

## As placas soltas em volta do corte (10/12/2026)

**O que o Pedro viu:** placas chatas cor de creme, em pé sobre a grama, perto de um tronco caído sendo cortado. Aconteceu uma vez só.

**Como o corte é desenhado:** a malha do corte (`CorteNaMadeira.Malha`) tem três partes:
- a **boca** (`EntalheBoca`): invisível, só marca o estêncil;
- a **madeira de dentro** (`EntalheDentro`): desenhada por cima de tudo, mas só onde a boca marcou;
- as **lascas**.

Se a boca sai para fora da casca, ela marca o estêncil por cima da grama, e a madeira de dentro aparece ali como placas soltas.

**As três causas, medidas uma por uma:**
1. **A tabela da casca batia nas cartas dos galhos.** O pinheiro leve tem uma submalha só, e o colisor da medida era a malha inteira. Nos pinheiros pequenos, de 394 a 473 ângulos davam um raio maior que o tronco. Agora a medida usa só o tronco (`SoOTronco`: a submalha 0, ou os triângulos com o A da cor abaixo de 128). Os tocos de galho saem pela mediana dos ângulos (até 1,12× da mediana) e pela mediana de 20 cm na vertical.
2. **O tronco do modelo entorta.** No alto do pinheiro alto, o centro fica de 10 a 15 cm fora do eixo reto, e de 25 a 47% da boca ficava no ar. Agora a tabela guarda o centro de cada altura (`CentrosDoTronco`, suavizado pela mediana de 20 cm, porque um anel de tocos puxava o centro 10 cm de uma vez). O corte é posto nesse centro (`CentroDaCasca`): em pé, no tronco caído, no golpe do jogador e na mira.
3. **A beira de cima do corte fica 20 cm acima do fundo.** Ali o pé alarga e o tronco já entortou. Agora a face inclinada, a beira de cima da boca e as lascas de cima usam o raio da altura delas (`raioNaAltura`), contado do centro do corte (`RaioDaCascaDoCorte`).

**Travas:** se a medida passar de 1,5× o raio do tronco, ou de 1,3× o raio da lista dentro do `CorteNaMadeira`, fica o raio de antes.

**Arquivos:** `World/LakewoodNaCena.Casca.cs`, `World/CorteNaMadeira.cs`, `World/LakewoodNaCena.Troncos.cs`, `World/LakewoodNaCena.Arvores.cs`, `World/MundoDeLakewood.Arvores.cs`, `Player/ArmaJogador.cs` e `Player/ArmaJogador.GolpesDoMachado.cs`. As cópias de antes estão em `Trabalho-Claude/machado_na_madeira/placas_antes/`.

**Testado no Play** (rodadas 8 a 8g, em `Trabalho-Claude/machado_na_madeira/v2_jogo/`):
- **Teste sistemático:** as 15 espécies, 2 sorteios de giro e escala, um corte a cada 30 cm de altura, 12 lados e 3 funduras. São 729 mil pontos da boca medidos contra o tronco de verdade:
  - antes das correções, de 25 a 47% da boca ficava no ar no alto dos pinheiros altos;
  - com só as duas primeiras causas corrigidas, de 0,5 a 1,8%, até 14 cm;
  - no fim, **0 pontos no ar**, com a maior folga de 2,3 cm (a boca é feita 1,2 cm para fora de propósito).
- **Tronco caído de verdade na cena** (rodada 8b): o meio da tora do pinheiro pequeno, a primeira tora do alto e 3 golpes na ponta. 0 pontos no ar e 0 erros do jogo.
- **A tabela** custa de 5 a 47 ms por espécie, uma vez, no primeiro golpe naquela espécie.

**Achados:**
- **O aviso "Tora comprida demais: corte mais perto da ponta do tronco"** pode confundir. O corte tem de ir para perto do pé do tronco (o `inicio`).
- **A tabela é montada no primeiro golpe de cada espécie**, um engasgo de até 47 ms. Dá para montar na entrada do mundo, se aparecer.

## Como conferir

- **Compilar fora da Unity** (`compilar.sh`), e depois a Unity sem erros no console.
- **No Play pelo MCP da Unity,** na fase Livre, num pinheiro médio e num alto:
  - golpes de dois lados (o entalhe no ângulo e na altura);
  - a queda (as fotos do toco com a casca e a tampa, a parte de cima girando na dobradiça);
  - o tronco deitado cortado em dois pontos escolhidos (a tora ao lado, o tronco mais curto);
  - o machado preso (o clique, o G, o andar);
  - o machado no zumbi (o F1 "Cravar no zumbi"; o zumbi andando com ele; matar e pegar o machado no chão, do lado do corpo);
  - o save e o load com o toco, o tronco cortado e o machado cravado.
- **Os saves de teste** ficam em `D:\Zombiegame\Trabalho-Claude\machado_na_madeira`.
- **Como sempre:**
  - nada de compilar com o Play rodando;
  - nada de abrir a Unity com o Blender trabalhando sem avisar o Pedro;
  - commit só com o OK do Pedro, sem `git add -A` e sem os vídeos.
