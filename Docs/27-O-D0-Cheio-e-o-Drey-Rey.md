# O D0 cheio, o Drey Rey e a noite do colapso de verdade

Pedido do Pedro, de 02/12/2026:

> "No D0, precisamos colocar mais lojas, hoje existem bastante lojas que não tem nada lá dentro. Precisamos colocar alguns
> itens que não existem. E acho melhor dividir algumas coisas, como por exemplo uma loja de pesca (lá teria o caiaque por
> uns 5000 e algumas iscas, alguns trofeis de peixe), uma loja de moveis só para demonstração mesmo [...]. Também seria
> interessante, depois da gente assistir a televisão, aparecer um amigo chamado drey rey [...] ele poderia subir na
> caminhonete e ficar andando com a gente fazendo as compras, depois que ocorre tudo, ele bate na nossa porta na noite
> depois de 30 dias. A gente foge com ele por um percurso, e ele é atacado por uma horda de ocos, onde vão devorar ele [...]
> Eu também queria melhorar a ambientação desse dia 30, queria dar uma IA melhor para os NPC [...] que os zumbis realmente
> corressem atrás desses npcs. Queria que alguns ligassem os carros e tentaria fugir, sofressem acidentes. [...] No D0
> spawnou simplesmente um boss (o long) [...] os outros bosses também (o condutor..)"

## Como está hoje

- **As lojas da Woodcreek:** só a primeira loja comum vira a de roupas e a segunda vira a de ferragens. As outras ficam com
  o salão vazio. Os tipos que vendem: mercado, farmácia, armas, ferragens, roupas e a loja do posto (`LojaDoDia`).
- **A carteira do D0:** sempre $1.000 por jogador. O dinheiro guardado do personagem não entra. Com isso, ninguém compra
  o rifle ($4.000), a sniper ($5.000) nem o caiaque ($5.000).
- **A noite do colapso:** os 22 que fogem são desenhos que correm num trecho do caminho, ida e volta (`NpcDoDiaZero`, em
  cada máquina). Os Ocos que correm atrás deles também são desenhos (`FiguraDeOco`), e só viram zumbis de verdade quando
  um jogador chega a 14 m. Ninguém morre, ninguém dirige, nada bate.
- **O que já existe e dá para reaproveitar:**
  - o `Sobrevivente` aliado, com escolta e caçamba (o Capitão: segue o jogador, sobe e desce da caçamba);
  - o `MotoristaNpc` (o ataque dos rebeldes: o NPC dirige, desvia, freia, dá ré quando prende);
  - o `Zumbi.Devorar` (o Oco desce num corpo e come; até três num corpo);
  - os zumbis já atacam os sobreviventes (`ZombieManager.OutrosAlvos`).

## A etapa 0: os chefes e os especiais fora do D0 (feita em 02/12/2026)

O Condutor e os outros chefes já tinham a trava desde 27/11 (`SemChefesAgora`). Talvez a build v18 tenha saído antes dela.
O Long, o Brutamonte enterrado e o Long da fogueira não tinham trava nenhuma. Agora os quatro param no Dia 0 e na fuga
(`ZombieManager.Especiais`, `.Enterrado`, `.LongNaFogueira`). Os zumbis postos pela cena da fuga continuam.
Compilado fora da Unity; falta conferir no Play.

Junto, a pedido ("quero retirar aquele carro parado dentro da garagem da casa onde ficamos, ele está atrapalhando guardar
os itens e guardar a caminhonete também"): a casa da família não entra mais no sorteio dos carros parados na garagem ou na
vaga (`LakewoodNaCena.Obras`, `EhACasaDaFamilia`), nem no antes nem no depois.

## As decisões do Pedro (02/12/2026)

- **As lojas novas:** a pesca, os móveis, o camping, os eletrônicos, a lanchonete e os brinquedos. E mais gente na cidade:
  "npcs entrando nas lojas, fazendo compras, na lanchonete por exemplo".
- **O caiaque:** "apenas estético". Quem compra fica com ele marcado no personagem (os veteranos). Depois dos 5 anos, a
  loja de pesca tem o caiaque destruído, sem uso. Quem não comprou ganha o caiaque numa missão futura.
- **Os troféus de peixe:** só enfeite, nas paredes da loja de pesca.
- **A carteira:**
  - o personagem novo recebe $1.000;
  - o personagem já feito (que passou pelo D0, pela noite do colapso e chegou ao bunker) entra no D0 de outro mundo com o
    dinheiro e os itens que tem, sem os $1.000 a mais;
  - no fim do D0, ele perde tudo do mesmo jeito: vai para o armazém e volta só depois das primeiras missões do bunker.

## As etapas

1. **As lojas novas.** Os tipos novos do `LojaDoDia`, cada um com os móveis, os produtos e o nome na fachada. As lojas
   comuns da Woodcreek são sorteadas entre eles, sem repetir, até acabarem.
   - **A pesca:** as varas, as iscas, a garrafa térmica, o caiaque ($5.000, marcado no personagem, com a etiqueta
     "VENDIDO" depois da compra) e os troféus de peixe na parede. Depois dos 5 anos, o caiaque destruído na loja.
   - **Os móveis:** só vitrine. Os móveis da `MobiliaNova` arrumados como num showroom, com as etiquetas de preço.
   - **O camping:** o lampião, a corda, a garrafa térmica e as mochilas à venda; a barraca e o saco de dormir na vitrine.
   - **Os eletrônicos:** as pilhas, as lanternas e o rádio à venda; as TVs e os computadores na vitrine.
   - **A lanchonete:** as mesas, o balcão e a chapa, com lanches para comprar.
   - **Os brinquedos:** só ambiente, prateleiras cheias de caixas coloridas.
   Os itens novos (o rádio e os lanches) entram nos números livres do `Item`.
2. **Mais gente na cidade.** NPCs que entram nas lojas, andam entre as prateleiras, levam a cesta ao caixa, sentam na
   lanchonete e comem, e saem com as sacolas. Os atendentes atrás do balcão.
3. **A carteira do veterano.** O personagem que chegou ao bunker num mundo fica marcado. No D0 de outro mundo, ele entra
   com o dinheiro e os itens dele. Na chegada ao bunker, tudo vai para o armazém, como hoje.
4. **O Drey Rey no D0.** Depois do jornal da TV, ele bate na porta e entra na sala. Na conversa, explica que é melhor
   guardar comida e recursos. Depois ele anda com a gente: segue o jogador, sobe na caçamba quando a caminhonete sai e
   desce nas lojas. No fim do dia, vai para casa. É um `Sobrevivente` aliado, sem arma, igual em todas as máquinas.
5. **A noite do colapso com o Drey.** Depois da tela dos 30 dias, ele bate na nossa porta, à noite. Na rua, vai na frente
   por um percurso, um desvio do caminho de hoje. Num ponto marcado, uma horda de Ocos sai do escuro e pega ele. Os Ocos
   ficam comendo o corpo (a animação nova do `Zumbi.Devorar`), e a gente foge até o bunker. Se ficarmos perto, eles largam
   o corpo e vêm atrás.
6. **Os NPCs vivos na noite do colapso.** Os 22 que fogem viram `Sobreviventes` civis, sem arma, em todas as máquinas.
   - Eles fogem dos Ocos de verdade: correm para casa, trancam a porta, gritam, tropeçam.
   - Os Ocos correm atrás deles, derrubam e comem (o `Zumbi.Devorar`, sem o desenho de hoje).
   - Alguns chegam ao bunker antes de nós e entram pelo portão.
   - Os Ocos nascem perto dos NPCs, mesmo longe dos jogadores, com um limite para o PC aguentar.
7. **Os carros fugindo.** Alguns NPCs correm até um carro, ligam e saem pelo `MotoristaNpc` até a saída mais perto. Outros
   batem: num poste, num carro parado, num grupo de Ocos ou um no outro. Uns pegam fogo. Na barreira da polícia, a fila
   de carros buzinando, e os Ocos chegando por trás.
8. **A conferência geral e a build.** O D0 inteiro com dois jogadores, a memória e o FPS na noite do colapso. Depois, a
   build para o teste com os amigos.

Cada etapa é testada no Play pelo MCP, com fotos e 0 erro, e fica pronta para o teste do Pedro antes da próxima.

## O andamento

**A etapa 1, as lojas novas (02/12/2026): feita e testada no Play (4 testes, 0 erro); espera o teste do Pedro.**
- **O sorteio** (`WoodcreekDoDiaZero.SortearOsTipos`, o mesmo em todas as máquinas e também depois dos 5 anos): as lojas
  comuns, na ordem dos lotes, viram a de roupas, a de ferragens, a pesca, a lanchonete, o camping, os eletrônicos, os
  móveis e os brinquedos. Sobrando loja, de novo a lanchonete, os móveis, os brinquedos, os eletrônicos e o camping. Cada
  uma com o nome na fachada (`NomeDaFachada`: "PESCA DO LAGO", "CASA & MÓVEIS", "CAMPING & TRILHA", "RÁDIO & TV",
  "LANCHES DA MARY", "MUNDO DOS BRINQUEDOS"…).
- **O que vende** (`PrecosDoDiaZero`):
  - a pesca: as varas, as minhocas, as ovas, a garrafa térmica, a faca, a corda, a lanterna, as pilhas e uns lanches;
  - o camping: o lampião, a corda, a garrafa térmica, as três mochilas, a faca, o machado, a fita e comida;
  - os eletrônicos: as pilhas, a lanterna, os fios, a fita e a ferramenta;
  - a lanchonete: o hambúrguer e o cachorro-quente (os itens novos 251 e 250, de caixinhas:
    `Loot/ItensDaCaca.Lanchonete.cs`), os refrigerantes, o suco, a água, o leite e os salgadinhos;
  - os móveis e os brinquedos: nada (só vitrine). O atendente diz que o estoque não veio.
- **As vitrines** (`DiaZero/WoodcreekDoDiaZero.Vitrines.cs`), com os móveis da `MobiliaNova`:
  - a pesca: o caiaque num cavalete no meio, com a placa do preço; os troféus de peixe na parede do fundo (o muskie, o
    lúcio, o esturjão, a Anciã, o bagre e o steelhead, em placas de madeira); a cabeça de cervo e o quadro do barco;
  - os móveis: o showroom (os sofás, as camas, as mesas com as cadeiras, o guarda-roupa, o rack com a TV, a cômoda, a
    estante, a penteadeira, a lareira), cada conjunto com a placa do preço na frente. Sem as prateleiras;
  - o camping: a barraca montada no meio, a fogueira de mentira na frente, o saco de dormir, o colchonete, o fogareiro e
    os galões; a cabeça de cervo e o mapa na parede;
  - os eletrônicos: dois racks com TV, a mesa com o computador, a estação de rádio e duas TVs de parede;
  - a lanchonete: a cozinha no fundo (o fogão industrial com a coifa, a geladeira grande, a pia, a máquina de lanches e a
    chapa), as mesas redondas e as de refeitório com as cadeiras e os bancos, e perto do caixa a geladeira das bebidas e a
    vitrine dos lanches. Sem as prateleiras;
  - os brinquedos: as prateleiras e as gôndolas cheias de caixas coloridas (uma malha só), o tapete redondo e uma planta.
  As camas da vitrine não salvam, e as portas dos móveis não abrem.
- **Só a Woodcreek** (`CidadeDaFamilia`): o chão do mapa tem também a cidade de Lakewood. No primeiro teste, as ~690 lojas comuns
  dela viraram lojas do Dia 0, com 730 NPCs na rua. Agora só as lojas da cidade da casa da família entram no sorteio: uma
  de cada tipo novo (e duas lanchonetes), e a rua com 40 NPCs, como antes.
- **O caiaque** (`CaiaqueNaVitrine`, `DiaZeroDaPartida.Caiaque.cs`): E compra por $5.000 da carteira do Dia 0. O anfitrião
  cobra, e quem comprou fica com o `PersonagemSalvo.caiaque` (gravado na hora). Depois dos 5 anos, a loja que era a de pesca
  tem o caiaque de borco no chão, com a rachadura e as lascas (`World/LakewoodNaCena.Caiaque.cs`), sem nada a pegar. A loja de
  pesca fica a uns 480 m do bunker, fora do limite do tutorial do Gus (300 m): ele só é visto depois do tutorial.
- **Conferido no Play:** as fachadas e as vitrines das seis lojas (fotos), a compra do caiaque recusada com $1.000 e feita
  com $5.000 (marcada no personagem), os 9 produtos da lanchonete com lugar, a conversa dos atendentes novos e o caiaque
  destruído depois dos 5 anos. Os especiais fora do D0 e a garagem sem o carro só foram compilados.

**A etapa 2, a gente nas lojas (02/12/2026): feita e testada no Play (2 testes, 0 erro); espera o teste do Pedro.**
- **Os clientes** (`DiaZero/ClientesDasLojas.cs`): quando a obra de uma loja entra, ela ganha os clientes dela, filhos da
  obra (saem com ela). Como os outros NPCs do Dia 0, cada um está onde o relógio da partida diz, igual em todas as
  máquinas, sem nada pela rede.
  - **Quem compra** (`Rotina.Cliente`): vem pela calçada, entra pela porta, para em duas ou três prateleiras (a mão na
    altura da fileira: o "Estante_Chao/Baixo/Meio/Alto" do controlador dos moradores), para no caixa e sai com a sacola de
    papel na mão, seguindo pela calçada até o outro lado. Depois volta, como outra pessoa. No mercado são 3, no posto 1,
    nas outras lojas 2.
  - **Nas lojas só de vitrine:** nos móveis, 2 que olham os conjuntos do showroom e saem sem sacola; nos brinquedos, 1
    que para em três prateleiras e não passa no caixa.
  - **Na lanchonete:** de 4 a 6 sentados nas cadeiras e nos bancos das mesas (o "Sentado_Cadeira" e o "Comer"), com o
    hambúrguer e a lata de refrigerante na mesa, e 1 que compra no balcão.
- **Os lugares na loja** (`LojaDoDiaZero`): os pontos de compra na frente de cada fileira (com a altura), os do caixa, as
  portas (por fora e por dentro), as calçadas dos dois lados, os assentos das mesas e os pontos na frente dos conjuntos
  do showroom (`WoodcreekDoDiaZero.Vitrines`: `PorOsMoveis`, `Showroom`).
- **O andar com paradas** (`NpcDoDiaZero.AndarComParadas`): o caminho com o tempo parado em cada ponto, a ação e o lado
  para onde olha. O "Estante_*" toca uma vez e volta sozinho para a locomoção; com tempo sobrando na prateleira, ele pega
  mais uma coisa. O Speed fica em 0 em todo estado parado (senão, de volta à locomoção, ele andaria no lugar na frente da
  prateleira). A sacola é filha do NPC e vai na mão direita (no `LateUpdate`).
- **Na noite do colapso** (`WoodcreekDoDiaZero.VirarAFuga`), os clientes saem com os outros NPCs do dia.
- **Conferido no Play:** o mercado com 3 clientes e 180 pontos de compra, a farmácia e a pesca com 2, a lanchonete com 4
  comendo sentados e 1 no balcão, os móveis com 2 olhando; os clientes parando nas prateleiras e saindo com a sacola
  (fotos); nenhum na noite do colapso.

## Cuidados

- O PC caiu por falta de memória em 24/11, com a Unity em ~6 GB. As etapas 4 e 5 põem muita coisa na rua de uma vez: a
  conferência mede a memória e o FPS, e o limite de NPCs e Ocos sai disso.
- O `Item` é um byte, e restam uns 17 números livres (do 233 ao 249; o 250 e o 251 são os lanches).
- A `VersaoDaRede` sobe na etapa 4 (o Drey e as NetworkVariables novas). Os clientes das lojas (etapa 2) não passam pela rede.
