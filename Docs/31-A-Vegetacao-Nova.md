# A vegetação nova: folhas no chão, mato, flores, mirtilos e cogumelos

Pedido do Pedro, de 06/12/2026, depois de aprovar no projeto separado `D:\Zombiegame\TesteVegetacao` três pacotes grátis
(o Low-Lying Plant Pack, os Mushrooms da DzenGames e o Cracked Tree Trunk):

- **pés de mirtilo** feitos no Blender;
- o fim do **piscar das folhas no chão**;
- **folhas caídas** no chão das matas (e, mais tarde, folhas secas nas cidades depois dos 5 anos, sem lag);
- uma **mata de teste dentro do jogo**, na cena da casa (`Scenes/Testes/TesteDoE.unity`), para ver a ambientação.

Ao sair, no meio do trabalho: *"deixe tudo certo na scene do teste 3d do jogo (aquele da casa que estavamos realizando o
teste) com uma pequena floresta, com esses matos e biomas agora. vamos ver como vai ficar."*

## As decisões do Pedro (06/12)

- **Colher e comer já:** os mirtilos e os cogumelos se colhem com o E e se comem. A moita fica pelada. O cogumelo venenoso
  faz mal por sorteio.
- **Fases separadas:** o Blender primeiro, com a Unity fechada; depois a Unity.
- **As folhas no chão já entram na mata do teste.**

## Por que as folhas piscavam

- As folhas chatas do pacote têm de 0 a 5 cm de altura e ficavam **no plano do chão** (y = 0). O chão e a folha brigavam
  pela profundidade (o z-fighting) a cada movimento da câmera.
- Somava-se o cintilar do recorte de alfa sem MSAA (na Baixa e na Média o MSAA é 1).

**A correção:**
- as folhas viraram **polígonos opacos** (o contorno do alfa recortado no Blender), sem recorte no shader;
- cada folha fica **no mínimo 6 mm acima do chão** na própria malha;
- a camada ainda **sobe de 1,2 a 2,4 cm pela normal** do chão, mais **4 mm por degrau** entre as que se cruzam (nenhuma folha
  no plano da outra), e nunca afunda;
- o shader tem **`Offset -1, -1`** nas folhas, nos passes de cor e de profundidade;
- o mato e as flores (com alfa) usam o **alpha-to-coverage** só onde há MSAA.

## O que foi feito

### O Blender (`Blender/Vegetacao/`)

| Script | O que sai |
|---|---|
| `comum.py` | os caminhos, a exportação FBX (Y para cima, escala aplicada, a cor do vértice linear) e as prévias de 640x400 |
| `folhas.py` | `FolhasDoChao.fbx`: 12 folhas opacas (35 a 152 triângulos), de 6 a 22 mm de altura, o atlas de 512 |
| `mato_flores.py` | `Mato.fbx` (capim, alho-mostarda com caule e folha, lúpulo) e `Flores.fbx` (dente-de-leão, orquídea, flor-fada) |
| `cogumelos_troncos.py` | `CogumelosDoChao.fbx` (Amanita 9 cm, Boletus 8 cm, Macrolepiota 12 cm), `CachosDeCogumelo.fbx` (3 de cima e 2 de lado), `TroncosCaidos.fbx` (6,3 m e 4,7 m, com a casca e o cerne) |
| `mirtilo.py` | `Mirtilo.fbx`: o arbusto A (0,60 m; 725 folhas, 3.980 triângulos; 95 frutos em 11 cachos, 1.995 triângulos) e o B (0,45 m; 659 folhas; 76 frutos), cada um com os frutos numa malha à parte (o arbusto colhido fica sem eles) |

- A cor do vértice é a do vento da grama: o R é a altura (0 no pé), o G a fase e o B o tremor.
- Os cogumelos do pacote vinham em FBX 6100, que o Blender não lê: viraram OBJ por uma Unity em lote no projeto do teste
  (`TesteVegetacao/Assets/Editor/ExportarObj.cs`).
- O trabalho fica em `D:\Zombiegame\Trabalho-Claude\vegetacao\para_o_jogo\`. As malhas e as texturas do jogo ficam em
  `Assets/_Game/Art/Floresta/Rasteiras/{Chao,Mato,Flores,Mirtilo,Cogumelos,TroncoCaido}/`, com nenhuma textura acima de 512.

### A Unity

- **O shader** `Shaders/PlantaRasteira.shader`: uma cópia do `GramaDensa.shader` (que não mudou), com o `Offset` e o `Cull`
  por material, o recorte opcional (`_RECORTE`), o alpha-to-coverage só com MSAA e o `_Cima` pelo "cima" de cada peça.
- **O catálogo** `Mundo/Floresta/VegetacaoDaMata.cs` e o asset `Art/Floresta/VegetacaoDaMata.asset`: as camadas (as folhas,
  o mato e as flores), as peças com peso e escala, os mirtilos, os cogumelos, os troncos e os materiais.
- **A montagem:** o menu *Zombie City Cleaner > Floresta > Montar a vegetação nova*
  (`Editor/Floresta/MontagemDaVegetacaoNova.cs`) acerta a importação, cria os materiais em `Rasteiras/Materiais/`, preenche
  o catálogo e grava um relatório em `D:\Zombiegame\Trabalho-Claude\vegetacao\relatorio_unity.txt`.
- **As camadas do chão** `Mundo/Floresta/CamadasDoChao.cs` (a irmã da `GramaDensa`): células de 8 m montadas nas threads,
  várias camadas numa passada, manchas para as flores saírem em grupos, o sal na semente (não repete os tufos da grama), o
  alcance pela qualidade gráfica (`Graficos.Rasteiras`) e só até 10 m dentro do carro.
- **A colheita:**
  - `Mundo/Floresta/ChaveDaColheita.cs`: a chave de cada ponto pela posição, de 25 em 25 cm;
  - `Fauna/ColheitaDoMundo.cs`: os tipos (mirtilo, cacho do tronco, cogumelo do chão, amanita) e os pontos;
  - `Fauna/FaunaDoMundo.Colheita.cs`: o anfitrião guarda o que foi colhido e manda a lista pela rede ("ZCC.Colhidos"),
    também para quem entra depois;
  - `Fauna/ColheitaNaMira.cs`: o E ("Segure E - Colher os mirtilos", 1,5 s; "Pegar os cogumelos", 1,2 s; "Pegar o cogumelo",
    0,8 s);
  - `Fauna/ColheitaNaTela.cs`: desenha os arbustos, os frutos e os cogumelos em lotes, e põe os gatilhos do E só até 8 m.
- **Os itens** (`Loot/Itens.cs`, `Loot/ItensDaCaca.Colheita.cs`): o punhado de mirtilos (249; pilha 10, fome 5, sede 3), os
  cogumelos (248; pilha 5, fome 10) e a amanita (247; pilha 4, fome 6), com o modelo e o ícone provisórios.
- **Comer** (`Player/VidaJogador.Enjoo.cs`, `InventarioJogador.ConsumirRpc`): os cogumelos crus caem mal em 15% das vezes (o
  enjoo do peixe cru); a amanita em 80% (tira 28 de vida em 90 s, abala a mente e faz vomitar três vezes). Um enjoo novo
  nunca alivia o que já está agindo.

### A mata da cena do teste do E (`World/CenaDeTesteDoE.Mata.cs`)

- **Onde:** atrás da casa, num retângulo de 40 x 37,5 m (x de -20 a 20, z de 0,5 a 38 contado da parede de trás; o chão da mata
  começa colado na casa, para não ficar uma faixa de grama de teste entre a casa e a mata).
- **O que tem:**
  - o chão do Lakewood (terra, folhas sob as árvores, capim na clareira e uma trilha) no lugar da grama de teste;
  - 10 pinheiros, além dos 5 do machado;
  - 3 troncos caídos com 12 cachos de cogumelo;
  - uma clareira no meio (2, 18), de 4,5 m de raio, com a grama do jogo e as flores em grupos;
  - as folhas caídas sob as árvores e o mato em manchas;
  - 10 pés de mirtilo (6 na borda do lado da casa, 4 em volta da clareira), de 1,1 a 1,4 vez o modelo (de 0,5 a 0,85 m: no
    tamanho real eles liam como uma touceira na câmera de 3ª pessoa), 3 Amanitas e 5 cogumelos do chão, tudo colhível;
  - o vento.
- **Para pôr na cena:** o menu *Zombie City Cleaner > Testes > Pôr a mata na cena do teste do E*
  (`MontagemDaCenaDoE.PorAMata()`). Ele recusa com o Play, a compilação ou a cena com mudanças, e grava a cena. **Já rodado em
  06/12.**
- **No F1, aba Fauna:**
  - "Ir para a mata", "Ir para os mirtilos" e "Ir para o tronco com cogumelos";
  - "Colheita de volta", "Mirtilos e cogumelos na mochila" e "Cogumelo sempre faz mal: sim/não";
  - "Folhas sem a correção" (para comparar o piscar), "Vento calmo/normal" e "Mata ligar/desligar".

## Os testes (06/12)

### O mirtilo, refeito duas vezes no Blender

- **1ª versão:** ralo (uma vassoura de caules com tufos nas pontas) e os frutos sumiam a 3-4 m.
- **A revisão por um revisor independente (até 3 rodadas):** a copa fechada (71% do contorno tapado de lado, 86% de cima), os
  frutos de 9 a 10 mm em cachos de 4 a 10 pendurados na parte de fora, o azul-pó claro (mais luz que a folha, para aparecer na
  câmera do jogo). A cheia e a pelada ficam claramente diferentes (5 a 7% dos pixels da moita mudam em 1080p).
- **O que o revisor ainda recusou:** de perto, o fruto parecia um "dadinho azul com uma estrela preta" (4 lados, a coroinha
  quase preta e grande, o azul saturado demais). **Corrigido por mim depois:** 5 lados (20 triângulos), a pruína
  azul-acinzentada fosca e a coroinha pequena, da cor da casca, com só o buraquinho escuro. Na foto de perto ele lê como
  mirtilo de verdade (`D:\Zombiegame\Trabalho-Claude\vegetacao\para_o_jogo\previas\mirtilo_close.png`).
- **Ficou fora da faixa pedida, de propósito:** 725 folhas no A (o pedido era 350 a 600), para fechar a copa dentro do teto
  de 4.000 triângulos.

### O clarão branco (um bug achado no teste e já corrigido)

- **O que se via:** numa parte da mata, um clarão branco enorme com pontinhos pretos.
- **A causa:** o material do mirtilo tem `_Cima` = 0,5, e o shader fazia `normalize(lerp(-n, n, 0.5))`, que é
  `normalize(0)`: NaN. O bloom do URP espalha o NaN pela tela.
- **A correção:** no `PlantaRasteira.shader`, a função `DirecaoSegura` (normaliza só se o vetor tem tamanho; se não, usa o
  "cima"), nos passes de cor e de profundidade e normais. Depois dela, 0% de pixels brancos.
- **Ainda latente:** o `GramaDensa.shader:238` tem a mesma conta. A grama de hoje usa outro `_Cima` e não acontece, mas um
  material novo com 0,5 acenderia o mesmo clarão. **Não mexi** (a grama é de outra parte).

### No Play (TesteDoE, pelo RunCommand, 1280x720, qualidade Alta)

As rodadas ficam em `D:\Zombiegame\Trabalho-Claude\vegetacao\rodada1` a `rodada6` (o roteiro, o log e as fotos).

**A rodada 4, a final: 24 conferências certas, 0 erradas, 0 erros do jogo.**

| O que | Resultado |
|---|---|
| A mata montou | 15 pinheiros (5 do machado + 10), 3 troncos, 30 pontos de colheita (10 mirtilos, 12 cachos, 5 do chão, 3 Amanitas) |
| O chão | de 1.100 a 3.100 peças visíveis (folhas até 22 m, mato até 30, flores até 35), 29 lotes, 36 células |
| O mirtilo | "[Segure E] Colher os mirtilos", 1,5 s, 1 linha na lista; +3 punhados (de 2 a 4); a dica some; o arbusto fica sem os frutos |
| De novo no mesmo pé | "Alguém já colheu aqui." |
| O cacho do tronco | "Pegar os cogumelos", 1,2 s, +2 Cogumelos (de 1 a 2) |
| O cogumelo do chão | "Pegar o cogumelo", 0,8 s, +1 |
| A Amanita | "Pegar o cogumelo" e o aviso "+1 cogumelo" (o texto não diz que é venenosa), +1 Amanita |
| Os gatilhos do E | 3 ligados perto, 0 longe (a 40 m), sem duplicar na volta |
| A mochila cheia | 70 pilhas de Amanita até encher; o mirtilo colhido cai aos pés: "+2 punhados de mirtilos (sem lugar: ficou aos seus pés)" |
| Comer o mirtilo | fome 77,8 → 82,8 (+5), sede 66,7 → 69,7 (+3) |
| Comer a Amanita (com "sempre faz mal") | "A amanita era venenosa: o estômago revira e a cabeça gira"; vida 100 → 97 em 12 s (cai devagar) |
| O "Colheita de volta" | o Rebrotar devolve o mirtilo |
| O FPS no Editor | 119,9 com a mata, 119,7 sem ela, 119,8 no meio da clareira (o limite de 120 do Editor: a mata não pesa a ponto de aparecer) |
| O piscar | 0,46% dos pixels mudam entre fotos com a câmera girando 0,02° (a meta era < 0,5%) |
| Os testes de editor | 11 de 11 (CamadasTestes 6, ColheitaTestes 5) e o "Conferir a colheita" sem problema |

**As fotos** (rodada 4 e 6): a entrada da trilha, a clareira com flores e capim, as folhas no chão, a mata olhando para a casa,
a mata de longe, o tronco com os cogumelos (a bolinha e o "Segure E - Pegar os cogumelos"), a frente da casa, o pôr do sol e
os pés de mirtilo cheios e colhidos ao lado do jogador.

## O que fica em aberto (para o Pedro decidir)

- **O piscar sem a correção não serve de comparação:** com o botão "Folhas sem a correção" deu 0,43%, o mesmo que com ela.
  As malhas novas já têm as folhas de 6 a 22 mm acima do chão (a correção principal está no Blender), então desligar só a
  parte do shader não traz o piscar antigo de volta. A medida que vale é a sua, olhando no jogo.
- **Os frutos de longe:** com a câmera de 3ª pessoa a uns 4 m, o pé de mirtilo aparece (bate na cintura), mas os frutos azuis
  só se distinguem chegando perto ou com o zoom do botão direito. Dá para aumentar os frutos ou clarear mais o azul, mas aí de
  perto eles viram bolas de gude. Prefiro como está; diga se quer que apareçam mais.
- **O tamanho dos pés:** aumentei para 1,1 a 1,4 vez o modelo (de 0,5 a 0,85 m). No tamanho real eles pareciam touceiras.
- **As emendas dos lados da mata:** nos lados (x = ±20 m) o chão da mata encontra a grama de teste numa linha reta. Atrás da
  casa eu colei o chão na parede.
- **O nome da Amanita no inventário:** ao colher, o aviso diz só "+1 cogumelo", mas na mochila o item se chama "Amanita" (o que
  já entrega que é a venenosa). Se quiser o susto, o item pode se chamar "Cogumelo vermelho".
- **O caule do alho sem alfa:** a montagem avisa que `Mato/AlhoCaule.png` não tem alfa (o caule é opaco e fica certo; o aviso é
  só do material marcado com recorte).
- **O material do mirtilo desenha os dois lados** (`_Cull` 0): as folhas são polígonos finos e precisam. Custa pouco.
- **Os itens do teste:** o F1 "Mirtilos e cogumelos na mochila" põe os itens novos; o `DarOsItensDoTeste` da cena (a mochila do
  começo) não ganhou os itens novos.

## A parte 2 (06/12/2026, à noite): o resto do pacote, a toca e os itens da colheita

O Pedro importou os 3 pacotes crus (Low-Lying Plant Pack, Mushrooms e Cracked Tree Trunk). Eles ficam fora do git, no
`.git/info/exclude`. Os FBX e as texturas passaram pelos scripts do Blender (`Blender/Vegetacao/flores_extra.py`,
`toca.py` e `loot_colheita.py`). Só o resultado entrou em `Art/Floresta/Rasteiras/FloresExtra/`, em `Rasteiras/Toca/`, em
`Art/Characters/Jogador/Loot_Colheita.fbx` e nos ícones em `Art/UI/Icones/`.

### As camadas novas (`Editor/Floresta/MontagemDaVegetacaoNova.cs`)

| Camada | Fonte | Mínimo | Densidade | Manchas | Alcance | O que tem |
|---|---|---|---|---|---|---|
| Mato (mais peças) | a de antes | 0,25 | 0,35/m² | sim | 30 m | + o capim em tufo (0,36–0,6 m) e os lúpulos coloridos (0,25–0,45 m) |
| **Moitas** (nova) | Mata | 0,3 | **0,22/m²** | 7 m | 40 m | 37 peças: hortelã, cardo, hostas, coleus, flecha, espinheiro, salgueiro, arvoreta de salgueiro (1,7–2,3 m, rara) e a moita de fada |
| **FloresDoCampo** (nova) | Clareira | **0,95** | **1/m²** | **não** | 35 m | as espigas de 9 cores (0,55–0,8 m) e o girassol (1,1–1,5 m, raro) |
| Flores (as de antes) | Clareira | 0,15 | 0,6/m² | sim | 35 m | a orquídea agora com 0,45–0,65 m e a fada com 0,4–0,6 m (eram 0,3–0,45 e 0,25–0,4) |

Os materiais novos são `FloresExtra_Folhas`, `FloresExtra_Espigas`, `LupuloCores` e `FloresExtra_Arbustos`, todos no
`PlantaRasteira`. São recortados, com os dois lados e com o vento pela cor do vértice. Nenhuma textura passa de 512.

### A toca do guaxinim

- **O modelo:** o toco oco em pé, de 3,55 m, refeito do Cracked Tree Trunk.
  - De perto: 3.185 triângulos. De longe: 1.595.
  - O colisor é uma malha própria de 196 triângulos, não convexa.
  - As texturas: a cor em 1024 e o normal em 512, no lugar do mapa de 67 MB.
- **O catálogo:** `VegetacaoDaMata.toca`, `tocaDeLonge`, `colisorDaToca` e `materialDaToca`, mais a `bocaDaToca`, lida do
  objeto `BocaDaToca` do FBX.
- **Na cena:** `CenaDeTesteDoE.Mata.cs` (`PorATocaDoGuaxinim`). A toca fica à esquerda da clareira, com a boca virada para a
  trilha. Tem o LODGroup e é estática.
- **O F1:** a linha nova "Ir para a toca do guaxinim", na aba Fauna.
- **Achado:** a boca do FBX sai no **-Z** na Unity, embora o relatório do Blender diga +Z. O giro agora é calculado pela própria
  boca (`ForaDaToca`), então não depende do eixo.

### Os itens da colheita (`Editor/Floresta/MontagemDaColheita.cs`)

| Item | Loot | Malha | Tamanho |
|---|---|---|---|
| Punhado de mirtilos | 122 | `Malhas/Loot_Mirtilos.asset` | 10,5 x 3,4 x 7 cm |
| Cogumelos | 123 | `Malhas/Loot_Cogumelos.asset` | 9,4 x 8,1 x 10,4 cm |
| Amanita | 124 | `Malhas/Loot_Amanita.asset` | 8,1 x 11,5 x 8,2 cm |

- **Por que um arquivo novo:** o `MontagemDasArmas.cs` tem mudanças de outra frente, sem commit, e ficou intocado.
- **O menu** "Itens > Montar a colheita da mata" faz quatro coisas:
  1. importa o FBX como os outros do saque;
  2. junta as 3 malhas;
  3. põe só os 3 ícones e as 3 fotos no `Jogador.prefab`, que passa de 122 para 125 ícones;
  4. põe as 3 malhas no "Itens no mundo" da cena aberta (a TesteDoE foi de 55 para 125).
- **Os 3 itens continuam no `ItensDaCaca.Todos`.** Uma cena sem as malhas novas mostra a caixinha de antes.
- **Em lote, com a Unity fechada:** `MontagemDaColheita.EmLoteNaCenaDoE`.

### Os testes (rodadas 7, 8 e 8b, no Play da TesteDoE)

- **Rodada 7:** 18/18 conferências certas e 0 erros.
  - A toca está no lugar, com as 2 malhas no LODGroup, e o colisor bate num raio de trás.
  - Os 3 itens largados aparecem com o modelo novo.
  - A mochila mostra os 3 ícones novos.
  - **Achado:** as flores do campo não apareciam.
    - Só 5 das 42 caíam na clareira. As outras nasciam na trilha, onde o aberto vale 0,8, e na orla.
    - Com 28 a 45 cm elas sumiam no capim da clareira, de uns 50 cm.
  - **Achado:** as moitas eram poucas (45).
- **Rodada 8**, depois do mínimo 0,85, das flores mais altas e das moitas em 0,22/m²: 9/10 certas e 0 erros.
  - As moitas foram para 130.
  - Nada nasce dentro do pé da toca.
  - Os itens largados atrás da casa caem do lado de fora.
  - 120 FPS na clareira, com 3.675 peças no chão.
  - **Achado:** as flores do campo continuavam poucas, 7 na clareira. As manchas de 4 m, com a clareira de 9 m, caíam quase
    todas fora dela.
- **Rodada 8b**, sem as manchas e com o mínimo 0,95: 2/2 certas e 0 erros.
  - 64 flores do campo na clareira, 24 na franja da orla e 95 no total.
  - Nas fotos, as espigas rosa, azuis e lilases saem do capim.
  - **Ficam discretas:** são finas e o capim é cheio.

As fotos e os logs estão em `D:\Zombiegame\Trabalho-Claude\vegetacao\rodada7`, `rodada8` e `rodada8b`.

### A planta que crescia e pulsava com o jogador em cima (achado pelo Pedro, 06/12/2026, à noite)

O Pedro viu as plantas novas ficarem maiores e pulsando quando o jogador pisava nelas. Eram as moitas, o lúpulo e as
folhas grandes. Havia duas causas:

1. **A conta da pisada nos shaders (`Dobrar`).** Ela veio da grama do jogo e empurrava cada vértice até 0,5 m para longe
   do pé, qualquer que fosse o tamanho da planta. Uma hortelã de 12 cm se abria num leque, e um coleus de 50 cm chegava a
   1,3 m de largura. Os 5 pontos (o pé e os 4 do rastro) somavam os empurrões.
2. **O rastro na cena de teste (`Mundo/Floresta/GramaDensa.cs`, o `Dobradores`).** Na TesteDoE, quem escreve os pontos é a
   `GramaDensa`, porque o `FlorestaDoMundo` não está na cena. Ela tinha dois problemas:
   - guardava um ponto a cada 0,2 s com o rastro de 1,2 s, e o mais velho era trocado aos 0,8 s, ainda com um terço do
     raio: as folhas voltavam num pulo;
   - parado, os 4 pontos caíam no mesmo lugar, com raios diferentes, e o empurrão mudava a cada 0,2 s: era o pulsar.

**O conserto.** A pedido do Pedro ("Sim, na grama também"), a conta nova está igual nos três shaders: o
`PlantaRasteira.shader`, que desenha as plantas novas, e o `GramaDensa.shader` e o `Vegetacao.shader`, que desenham a grama
e a vegetação do jogo.

- **O peso de cada ponto** cai em linha reta do centro até a borda do raio, como antes. Abaixo de 0,4 m de raio ele cai
  também com o raio, e o ponto velho do rastro perde a força aos poucos.
- **Vale o ponto que mais empurra**, não a soma. Pontos repetidos no mesmo lugar não mudam nada.
- **O teste de altura usa o pé da planta, não a folha.** A taboa e o milho do mapa abaixam juntos, sem a base afundar
  enquanto o topo fica parado. A distância no chão continua sendo a de cada folha.
- **A direção é a média pesada, sem normalizar.** Com o pé bem embaixo da folha, o empurrão para o lado vai a zero aos
  poucos, em vez de virar 180° de um quadro para o outro.
- **O vértice abaixa e deita pouco:**
  - abaixa até 55% da altura, no máximo 0,35 m;
  - deita para longe só 0,08 vez a altura;
  - não se afasta do eixo da planta mais que 15% (ou 3 cm), e a taboa e a espiga, altas e finas, não se abrem em leque;
  - nunca fica mais longe do pé da planta do que estava.
- **O rastro:**
  - a `GramaDensa.cs` passou a gravar um ponto a cada rastro / 4, como o `FlorestaDoMundo` já fazia;
  - nos dois scripts, o raio de cada ponto cresce nos primeiros 0,2 m longe do pé. Antes, os pontos a menos de 0,2 m eram
    pulados e entravam de uma vez, quase cheios, e a folha saltava (até 26 cm correndo pela taboa);
  - o ponto em cima do pé, com o jogador parado, continua sem ocupar uma das 24 vagas.

**As revisões.** Três rodadas de revisores independentes acharam problemas, todos corrigidos antes desta versão:

- a direção ainda virava quando o pé passava por baixo da folha;
- o ponto velho do rastro empurrava com força total até sumir;
- a copa e a haste das plantas altas desciam e esticavam;
- o carro (um ponto só, com raio de 2,2 m) deixava um disco de borda dura;
- o limite de abertura fazia a haste fina da taboa saltar de lado;
- a porta de 0,2 m do rastro fazia o ponto entrar de uma vez;
- a taboa e a espiga ainda se abriam até 74% sem o limite pelo eixo.

O compilador não acha erro de HLSL nem risco de NaN, e os 4 passes de cada shader usam a mesma posição. Os três shaders
foram importados numa Unity em lote, sem erro.

**A simulação.** A mesma conta dos shaders, em Python, com o rastro do jogo, está em
`Trabalho-Claude/vegetacao/pisada/igual_ao_shader.py`, e o resultado em `simulacao_final.txt`. Na tabela, "pulo" é o maior
salto de uma folha entre dois quadros, a 60 FPS:

| Caso | Antes | Depois |
|---|---|---|
| Coleus de 50 cm, pé em cima | 0,50 m vira 0,94 m | 0,55 m, sem pulo |
| Capim de 40 cm, pé em cima, com vento | pulo de 25,6 cm | pulo de 0,5 cm |
| Coleus passando a 1,4 m/s | até 1,32 m de largura, pulo de 23,7 cm | até 0,55 m, pulo de 1,7 cm |
| Flecha de 90 cm passando | até 1,58 m, pulo de 48,6 cm | até 0,69 m, pulo de 2,7 cm |
| Arvoreta de 2 m passando | pulo de 45,9 cm | pulo de 3,3 cm |
| Taboa de 2,3 m passando | até 1,03 m, pulo de 49,6 cm | até 0,35 m, pulo de 5,3 cm; a haste não estica |
| Taboa de 2,3 m e espiga de 1,2 m, pé em cima | 0,85 m e 1,08 m de largura | 0,35 m e 0,23 m |
| Correndo a 5,5 m/s, contado a 600 FPS (um salto de verdade não diminui) | até 151 cm | de 2 a 3,6 cm |

**O teste no Play (06/12/2026, à noite, na TesteDoE, `Trabalho-Claude/vegetacao/pisada/play1`).**

O roteiro levou o jogador a três lugares:
- uma moita de 0,72 m;
- a espiga mais alta da clareira (0,83 m);
- o meio da grama da clareira.

Em cada um, ele ficou parado em cima e depois passou andando (1,4 m/s) e correndo (5,5 m/s). A cada quadro, o roteiro leu as globais de verdade (`_ZccDobradores`) e fez a mesma conta do shader. A conta valeu para plantas de mentira de vários tamanhos em volta do pé: folha de moita de 0,5 m, taboa de 2,3 m, espiga de 1,2 m e grama de 0,6 m.

| Situação | O que deu |
|---|---|
| Parado em cima, 600 a 780 quadros | 1 ponto nas globais; **nenhum movimento de um quadro para o outro (0,00 cm)**; nenhuma planta cresce; a moita a 0,2 m desce de 50 para 23 cm |
| Andando a 1,4 m/s, 120 FPS | até 5 pontos; o maior pulo num quadro 3,7 cm (a ponta da taboa); nada cresce; nada se abre além do limite; tudo volta ao lugar depois do rastro |
| Correndo a 5,5 m/s, 120 FPS | o maior pulo num quadro 10,2 cm na ponta da taboa e 7,9 cm na espiga, quando o pé passa bem em cima da raiz |
| Fotos paradas, 3 em seguida, sem vento | só o corpo do jogador (respirando) e o grão da tela mudam; as plantas no pé ficam iguais |

- Os pulos correndo não são saltos: eles crescem junto com a velocidade. O pulo dividido pelo que o jogador anda num quadro dá ~2,2 correndo e ~3 andando.
  - O que acontece é que a ponta de uma planta alta passa de um lado para o outro do eixo (no máximo 15% ou 3 cm) quando o pé passa por cima da raiz.
  - Um salto de verdade, como os 26 cm da porta antiga, não cresce com a velocidade.
- O jogo não teve nenhum erro.
- O aviso "use of potentially uninitialized variable (Vento)" nos três shaders já existia antes. Ele está na função do vento, não na dobra.
- As fotos de lado (pastas `play2` e `play3`) não serviram:
  - a câmera extra não desenha as camadas nem a grama, que são feitas só para a câmera do jogo;
  - a câmera do jogo presa de lado cruzou com o teste das armas de outra sessão, que rodou no mesmo Play.
| Carro parado: o capim de 0,95 m a 1,4 m / 1,9 m do centro | desce 0,13 / 0,05 m | desce 0,16 / 0,03 m |

**Ainda não visto no Play.** A Unity estava fechada.

**O que já era assim antes, sem mudar:**
- Na Lakewood, só o jogador local amassa a grama densa: o `GramaDensa.cs` não põe os carros, os NPCs nem os outros jogadores.
- Embaixo do carro, o capim alto ainda passa do assoalho (a descida é de no máximo 0,35 m).

### O que ficou em aberto na parte 2

- **As espigas no capim:** aparecem, mas discretas. Se o Pedro quiser mais cor, dá para afinar o capim da clareira ou
  subir as espigas mais um pouco.
- **A toca vista de lado** parece um toco quebrado com duas pontas. A boca só se vê de frente.
- **O `Jogador.prefab`** já tinha mudanças de outra frente sem commit, por isso o diff dele é grande. A parte desta frente são
  só as listas `iconesDeLoot` e `fotosDeLoot`.
- **O Mundo, o Lakewood e as outras cenas** ainda guardam o `malhasDeLoot` antigo e mostram as caixinhas da colheita. A
  "Montar só o saque" e a montagem de cada cena trazem as malhas pelo caminho.
- **Cuidado:** a montagem da cena do teste do E (`MontagemDaCenaDoE`) refaz o "Itens no mundo" dela. Depois dela, é preciso
  rodar de novo "Montar a colheita da mata".
- **O preto nas bordas** do `FloresExtra_Arbustos`: o "Espalhar" da cor foi aplicado, mas vale conferir de perto no
  girassol.
- **Os guaxinins morando na toca** ficam para depois.

## Fica para depois

- **O Lakewood:** as camadas no mapa de verdade pelo `ChaoDeLakewood` (a altura e a normal exatas), a colheita por blocos de
  64 m e os troncos caídos com cogumelos.
- **O save e a rebrota:** o `ColheitaParaSalvar`/`RestaurarColheita` existe, mas ainda não está ligado ao save. A rebrota
  proposta é de ~72 h no mirtilo e ~48 h nos cogumelos (a confirmar).
- **As folhas secas nas cidades depois dos 5 anos:** só no "depois", nos quintais, no asfalto e nas calçadas, perto do
  jogador, com decals de longe.
- **A toca do guaxinim:** os guaxinins morando nela (o modelo, o LOD e o colisor já estão na mata do teste).
- **Ainda sem lugar:** o cogumelo assado na fogueira, o preço dos itens novos nos comerciantes e as frutas no Dia 0.
- **A licença:** os pacotes são grátis. O Gustavo só precisa pôr os 3 no My Assets da conta dele.
