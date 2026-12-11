# O pneu nas mãos

Pedido do Pedro, de 05/12/2026, com a foto do boneco do Character Animation System (Kinemation, Asset Store; não comprado
nem baixado) segurando um barril azul na frente do corpo:

> "Ok, eu estava vendo naquele pack do asset store e ele segura o balde desse jeito, e ele estava fazendo tudo pelo IK,
> será que a gente consegue fazer uma posição parecida para o pneu? eu também quero fazer o seguinte, todo o pneu que vamos
> pegar, eles devem ficar nas mãos e não no inventário, acho q isso ficaria mais legal. ainda mais se a gente conseguisse
> fazer uma animação parecida com essa (ou a pose)"

## As decisões do Pedro (05/12)

- **Apanhando:** golpe forte solta o pneu (o tapa do Brutamonte, a queda, cair ferido, desmaiar). A mordida comum de um
  Oco não solta.
- **As teclas 1, 2 e 3:** largam o pneu aos pés e sacam a arma do atalho.
- **A caçamba guarda pneus** pelo E. O porta-malas dos outros carros continua só com o estepe.
- **O G** (nas palavras dele): "Poderia ser os dois primeiros (aos pés e empurram rolando). Aos pés é o normal, vai
  acontecer sempre que soltamos. O Empurra rolando, aqui eu queria fazendo um ajuste, ao invés de empurrar, só sair rolando
  seria interessante. Isso poderia acontecer nos momentos onde os golpes fortes o soltariam da mão".
  - O G larga aos pés.
  - O golpe forte solta o pneu, e ele sai rolando sozinho.

## O que já existia

- O pneu nas mãos já existia: a `NetworkVariable<byte> InventarioJogador.PneuNasMaos` (o anfitrião escreve; 255 =
  `SemPneu`; o valor é o estado em %). Mas só valia quando o pneu não cabia na mochila.
- O pneu era uma malha solta presa à raiz do jogador, a 0,98 m, sem mãos e sem IK.
- Os bloqueios já existiam:
  - a arma, o soco, comer pela mão e mirar;
  - correr e pular (o jogador anda a 0,55× da velocidade; 0,8× com o Borracheiro);
  - tratar-se e tratar o amigo;
  - entrar no carro, na moto e subir na caçamba.
- O save já guardava o pneu das mãos (`PersonagemSalvo.pneu`).
- **O rig do corpo é Generic:** não há `OnAnimatorIK` nem Animation Rigging. A pose é feita à mão no `LateUpdate`, como o
  volante, o violão e o pandeiro do `PassageiroDoCarro`.

## O que foi feito

### 1. Todo pneu vai para as mãos

- **O `Receber`** (`Player/InventarioJogador.cs`) não procura mais lugar na mochila para o `Item.Pneu`. Com as mãos livres,
  ele vai para elas. Com outro pneu nelas, não entra, e o motivo é "Você já carrega um pneu nas mãos".
- **Os caminhos que punham o pneu direto na grade** agora mandam o pneu para as mãos:
  - `PorNaGrade` (`InventarioJogador.Estante.cs`);
  - `VestirComItens` (`InventarioJogador.Personagem.cs`, a troca de mochila no chão);
  - a mochila do chão, um item de cada vez e o "pegar tudo" (`Loot/MochilasNoChao.cs`);
  - as estantes do bunker (`World/EstantesDoBunker.cs`).
- **O save de antes** (`InventarioJogador.Personagem.Aplicar`): os pneus que estavam na mochila saem dela. O melhor vai para
  as mãos (se estiverem livres), e os outros ficam no chão, aos pés de onde o personagem vai aparecer
  (`Salvamento.OndeVaiAparecer`).
- **O comerciante compra o pneu das mãos** (o Id 0: `AcampamentosDoMundo.Comercio.cs`, `TelaDoComerciante.cs`).
- **Os NPCs do carro quebrado** não acham mais que você está armado quando você traz o pneu
  (`CarrosQuebradosDoMundo.Armado`). Antes, a arma guardada no atalho contava: eles ficavam hostis e recusavam o pneu.
- **O F1** dava um pneu de 1% quando as mãos estavam ocupadas. Isso foi corrigido.

### 2. A pose (como o barril)

`Player/PassageiroDoCarro.Pneu.cs`, uma parte nova do `PassageiroDoCarro` (ordem 100), no `LateUpdate`, em cada máquina.
Só o `PneuNasMaos` vai pela rede.

- **O pneu fica em pé na frente da barriga,** com a calota para a frente.
  - O meio dele fica a 0,92 m do chão e 0,25 m à frente da raiz.
  - O topo fica a 1,22 m, abaixo da lanterna do peito (1,28 m). A lanterna não fica atrás do pneu.
- **As mãos ficam dos lados,** na banda de rodagem, 32° acima do meio, com os cotovelos dobrados para fora.
  - O IK é o do violão: `DoisOssos` com a dobradiça, `Palma`, `Mao` e `Dedos`.
- **O corpo troca para o controlador das mãos livres** (`JogadorRede.AtualizarControladorDoCorpo`). A arma fica guardada e
  não puxa os braços para a pose dela.
- **O peito quase não dobra com o olhar** (0,15 do pitch, contra 0,5). Olhando para cima, os ombros iam para trás e as mãos
  não alcançavam o pneu.
- **Andando,** o pneu balança um pouco com os passos.
- **Agachado:**
  - o pneu desce só metade do que o quadril desce e vai um pouco para a frente;
  - se um joelho ficar embaixo dele, o pneu sobe até ficar 7 cm acima do joelho.
- **Caído, desmaiado ou dormindo,** a pose se desliga e a malha do pneu some. É só uma proteção: esses estados derrubam o
  pneu.

### 3. Largar

- **O G larga aos pés,** logo na frente (`InventarioJogador.LargarPneu`, `PontoNaFrenteDosPes`). Antes, ia para onde a
  mira apontava, até 4 m.
- **As teclas 1, 2 e 3** largam aos pés e sacam a arma do atalho.
- **Nadando,** o G não larga e avisa "Saia da água para largar o pneu". O raio não acha o fundo, e o pneu ficava boiando.

### 4. O golpe forte e o pneu rolando

**O que derruba** (só no anfitrião, `InventarioJogador.DerrubarPneu`):
- `VidaJogador.GolpeForte`: o esmagamento (o Brutamonte), a queda, o tornado, o raio e o golpe que quebra ou torce um osso;
- cair ferido (`ConferirAVida`, antes da mochila da morte; o pneu não vai nela);
- desmaiar (`VidaJogador.Desmaio.cs`);
- o golpe dos chefes (`ZombieManager.Chefes.cs`) e a explosão (`ConstrucoesNoMundo.Explosao.cs`);
- o empurrão forte de bicho (`JogadorRede.EmpurraoDoBicho`: a patada do urso, o alce). O ganso e o lobo não derrubam;
- o sono forçado (a exaustão): ele derruba o pneu atrás do corpo antes de deitar.

**O que não derruba:**
- a mordida comum de um Oco;
- nadando, nada derruba: rolando na água, o pneu ia para o fundo.

**O pneu rolando** (`Player/PneuRolando.cs`, novo):
- Ele sai em pé, de onde está nas mãos (agachado, mais baixo), e rola sozinho a 3,2 m/s, para longe de quem bateu, até
  tombar.
- **Batido de frente,** ele rola para trás e sai de trás do corpo, sem atravessar quem o largou. Sem espaço atrás (uma
  parede), sai para o lado.
- **Ao parar** (ou aos 7 s), vira o pneu do chão (`ItensNoMundo.Criar`), com o mesmo estado.
- **Cada máquina faz a própria física,** e a do anfitrião é a que vale. Quando a dele para, as outras somem
  (`PneuParouRpc`). Sem esse aviso, somem sozinhas aos 12 s.
- **A camada 17** (sem uso antes) colide com o cenário, os carros, os zumbis, os jogadores e os bichos. Ela não colide com
  os braços da primeira pessoa, o retrato, os corpos nem a cabeça. Os raios do largar (`MascaraDoCenario`) não a veem.

### 5. A caçamba

`Vehicles/PortaMalasDoCarro.cs` e `World/EstantesDoBunker.cs`.

- **Com o pneu nas mãos,** a primeira opção da caçamba é "Guardar o pneu na caçamba (n%)". Sem lugar, aparece "Não cabe
  mais um pneu na caçamba".
- **De mãos livres:** "Pegar o pneu da caçamba (n%)", ou, com vários, "Pegar um pneu da caçamba (n%; k pneus)". Vem
  sempre o melhor.
- **Na tela do inventário,** arrastar o pneu da caçamba para a grade manda ele para as mãos. O menu diz "Pegar (para as
  mãos)".
- **O porta-malas dos outros carros** continua só com o estepe.

### 6. O que fica bloqueado com o pneu nas mãos

| O quê | O que aparece |
|---|---|
| Entrar no caiaque | "Largue o pneu (G) para entrar no caiaque". Antes, o E falhava calado. |
| Sentar na fogueira | O porquê, na lista do E |
| Dormir (a cama do bunker e a cama montada) | "Largue o pneu (G) para dormir" |
| A proteção (encostar na quina) | Não entra |
| Tocar um instrumento, o salmão na lança | Não toca. Se estava tocando, a música para ao pegar o pneu. |
| O craft | Sai na hora, sem a animação do martelo |
| O cigarro | As peças do fumo somem com a mão escondida. Aceso, a bituca cai; acendendo, ele volta ao maço. |

Os bloqueios de antes continuam: a arma, correr, pular, o carro, a moto, subir na caçamba, tratar-se e tratar o amigo.

## A revisão (05/12)

Três revisores, cada um com um foco, e cada achado conferido por um cético que tentava derrubá-lo. **15 achados reais**
(alguns repetidos entre os revisores) e 2 derrubados. Todos os 15 foram corrigidos:

1. **O pneu rolando atravessava os carros.** Ele estava na camada 2, que não colide com a 11 (os veículos). Agora é a
   camada 17. Ao parar, o raio do chão ignora os carros, e o pneu nunca vira item em cima da lataria nem dentro dela.
2. **Salvar ou sair durante os até 7 s em que o pneu rola perdia o pneu.** Agora o `Salvamento.Salvar` grava os pneus que
   ainda rolam (`PneuRolando.ParaSalvar`) como pneus do chão.
3. **Batido de frente, o pneu saía na frente do peito e atravessava o corpo.** Agora, rolando para trás, ele sai de trás
   do corpo (`PneuRolando.Origem`).
4. **Dormindo com o pneu nas mãos, o pneu ficava em pé no ar sobre o corpo deitado** (achado 4 vezes):
   - a cama não deixa dormir com ele ("Largue o pneu (G) para dormir"), nem pelo E (`CamaDeDormir`, `ConstrucoesNoMundo`);
   - o sono forçado derruba o pneu (`VidaJogador.Sono.cs`);
   - e a malha some se a pose não valer.
5. **Agachado, os joelhos e as coxas atravessavam o pneu.** Agora ele desce só metade e sobe acima dos joelhos.
6. **Largar ou derrubar o pneu nadando** fazia a arma reaparecer na mão do corpo que nada, e o pneu ficava no meio da água.
   Agora, nadando, o G é recusado, o golpe forte não solta, e a mão continua escondida (`PneuQueSeVe`).
7. **Com o maço na mão escolhida, as peças do fumo continuavam no corpo** enquanto ele carregava o pneu. Agora somem com a
   mão escondida (`FumoJogador`), e pegar o pneu apaga o cigarro como trocar de item (`ArmaJogador`).
8. **Arrastar o pneu da caçamba para a grade pedia 3×3 livres na mochila,** e o menu dizia "para a mochila". Agora vai
   para as mãos, e com outro nelas a linha fica apagada (`TelaDoInventario.cs`, `TelaDoInventario.Estante.cs`,
   `EstantesDoBunker.PegarRpc`).
9. **O "pegar tudo" da mochila do chão avisava "Nem tudo coube na sua mochila"** quando só o pneu ficou, por já haver outro
   nas mãos. Agora são três avisos:
   - **outros itens e o pneu ficaram:** "Nem tudo coube na sua mochila, e o pneu fica: suas mãos já têm um.";
   - **só outros itens:** "Nem tudo coube na sua mochila.";
   - **só o pneu:** "Você já carrega um pneu nas mãos."
10. **Os pneus de sobra de um save antigo nasciam no ponto de entrada,** antes do salto para o lugar salvo. Agora nascem
    aos pés de onde o personagem vai aparecer (`Salvamento.OndeVaiAparecer`).

**Derrubados:**
- **O aviso de que o pneu parou depende de quem o derrubou estar na partida.** Com 3 máquinas ou mais, quem sai logo depois
  de derrubar deixa nos outros um pneu de mentira por até 12 s, que depois some sozinho. Nada se perde nem duplica.
- **Morrer no Dia 0 ou na fuga do ataque derruba o pneu,** quando a regra dessas fases é "não se perde nada". O pedido manda
  derrubar ao cair ferido, e o pneu não some: fica no chão onde ele caiu. **Para o Pedro decidir:** se, nessas fases, o
  pneu deve ficar nas mãos, a mudança é uma linha em `VidaJogador.ConferirAVida`.

## A segunda revisão (05/12, depois das correções)

Três revisores de novo, com os focos na conservação do pneu, na rede e nas travas e telas. Cada achado foi conferido por um
cético. **5 achados reais**, nenhum derrubado, e todos corrigidos:

1. **Com o pneu nas mãos, o E ainda usava o item escondido da mão.**
   - **O que acontecia:**
     - com o taco no atalho, jogava a partida de sinuca inteira com o pneu de pé nas mãos;
     - com a faca, carneava o bicho;
     - com a comida, a fogueira oferecia "Assar no espeto" e gastava a comida da mão escondida.
   - **A causa:** o pneu só mexe no `PneuNasMaos`, e o `NaMao` continua sendo o item do atalho (é ele que volta quando o
     pneu sai).
   - **O que mudou:**
     - o `InventarioJogador.NaMaoParaUsar` é o item da mão que dá para usar (com o pneu, nenhum);
     - **a sinuca:** "Largue o pneu (G) para jogar sinuca", e o anfitrião recusa;
     - **a carcaça:** "Largue o pneu (G) para carnear", e o anfitrião recusa;
     - **a fogueira:** não oferece assar, e o anfitrião recusa com "Largue o pneu (G) para assar";
     - **o painel de armas do bunker:** não guarda a arma escondida.
   - **Do mesmo tipo, achados na varredura depois da revisão:**
     - a tocha guardada continuava se gastando;
     - o ícone da isca aparecia no canto com a vara guardada.
2. **O pneu que ainda rolava continuava vivo depois de sair da partida** (a cena não recarrega entre as partidas).
   - **O que acontecia:** ao parar, ele virava um pneu do chão na partida seguinte. Com o save de "saindo", eram dois
     pneus; num outro mundo, um pneu nas coordenadas do mundo antigo.
   - **O que mudou:** sem o anfitrião, o `PneuRolando` some na hora. O save de "saindo" já o guardou.
3. **Trocar de roupa ou de capacete com o pneu nas mãos fazia a arma (ou o maço) reaparecer na mão,** atravessando o pneu,
   em todas as máquinas. Agora o `JogadorRede.AplicarAparencia` não mostra a mão com o pneu, e o `PneuQueSeVe` a esconde de
   novo se alguém a mostrar.
4. **Nadando com o pneu, o caiaque e o HUD mandavam largar com G,** e na água o G é recusado.
   - **O caiaque:** "Saia da água para largar o pneu (G)".
   - **O HUD:** "SAIA DA ÁGUA PARA LARGAR" no lugar do "G: LARGAR".
5. **Pegar o pneu com a linha de pesca na água** deixava a boia e a linha lá, saindo da vara escondida. Agora a linha volta
   (`PescaJogador`).

## Os testes (no Play, cena `Scenes/Testes/TesteDoE`, pelo MCP)

**Rodada 19** (antes das correções): 17 certas e 3 erradas.
- **O que deu certo:**
  - pegar o pneu do chão vai para as mãos (80%), não para a mochila;
  - com o pneu, o corpo usa o controlador das mãos livres;
  - as duas mãos na banda de rodagem (erro de 0,000 m): em pé, olhando para cima e para baixo, agachado e andando;
  - a mordida comum não solta o pneu;
  - o golpe forte tira o pneu das mãos, e ele rola, tomba e vira o pneu do chão (80%), longe de quem apanhou;
  - desmaiar solta o pneu, e ele fica no chão;
  - a caçamba: guardar com o pneu nas mãos, e pegar de mãos livres (vai para as mãos).
- **O que deu errado** (o G e a tecla 2): era o teste, não o jogo. Com a Unity sem foco, o teclado de mentira não chegava
  ao jogo. Na rodada 20, as teclas entraram pelo `InputSystem.onBeforeUpdate`.

**Rodada 20** (depois das correções): **17 certas, 0 erradas, 0 erros no console.**
- **A pose:**
  - em pé e agachado, as mãos no pneu (erro de 0,000 m);
  - agachado, a base do pneu 7 cm acima dos joelhos que estão embaixo dele;
  - andando com o W (0,63 m), as mãos continuam no pneu.
- **O G** larga aos pés (a 0,60 m). **A tecla 2** larga aos pés e escolhe o atalho 2.
- **O golpe de frente:**
  - o pneu sai de trás do corpo (z −1,70 m);
  - ele entra no save enquanto rola (camada 17);
  - rola 5 m, para em 3,75 s e vira o pneu do chão.
- **De costas para a caminhonete:**
  - o golpe manda o pneu para ela;
  - ele bate e para a 1,35 m do meio dela (a lataria vai até ~0,97 m). Não atravessa.
- **A cama:**
  - mostra "Largue o pneu (G) para dormir";
  - dormir de propósito não acontece;
  - o sono forçado derruba o pneu, e ele fica no chão.

**Rodada 21** (depois da segunda revisão): **12 certas, 0 erradas, 0 erros no console.**
- **A faca no atalho e o pneu nas mãos:**
  - a faca continua no atalho, mas não está para usar;
  - a carcaça do veado diz "Largue o pneu (G) para carnear", e o anfitrião recusa (a carne crua continua 2);
  - sem o pneu, aparece "Carnear o veado macho" (segurar 8 s): o teste vale.
- **Refazer a aparência** (como ao trocar de roupa) com o pneu: a mão continua escondida, e nas fotos a faca não aparece.
- **A carne crua na mão e o pneu, na fogueira acesa:**
  - só "Pôr lenha" e "Largue o pneu (G) para sentar";
  - o anfitrião recusa assar (a carne e os espetos continuam 2);
  - sem o pneu, aparece "Assar no espeto (60 s)": o teste vale.
- **O anfitrião sai da partida com o pneu rolando:**
  - o pneu some em 0,8 s, e o `ParaSalvar` fica vazio;
  - 7 s depois, nenhum pneu sobrou.

As fotos e os registros ficam em `D:\Zombiegame\Trabalho-Claude\pneu_nas_maos\` (rodada19, rodada20, rodada21; as folhas
`folha_A.png`, `folha_1.png` a `folha_3.png` e `folha_G.png`).

## O que não deu para testar aqui

- Duas máquinas de verdade (o pneu rolando em cada uma, o aviso de que parou).
- Carregar um save com o pneu rolando, e um save antigo com pneus na mochila.
- Nadar com o pneu.
- O cigarro com o pneu.
- A tela do inventário (arrastar da caçamba), a estante do bunker e o "pegar tudo" da mochila.
- O comerciante comprando o pneu das mãos e os NPCs do carro quebrado recebendo o pneu.
- A sinuca e o painel de armas com o pneu (a cena de teste não tem nenhum dos dois).
- O caiaque e o HUD nadando com o pneu, a linha de pesca, a tocha e o ícone da isca (só compilados).

## Os cuidados

- **A camada 17 não tem nome** no `TagManager` (ele não foi mexido). O código a chama de `PneuRolando.Camada`.
- **Por até 7 s, o pneu rolando** fica visível aos raios cujas máscaras não tiram a camada 17 (a câmera, os tiros, o E). Um
  tiro pode bater nele, e a câmera pode se aproximar dele.
- **Nadando, o pneu fica nas mãos** de qualquer jeito: o G avisa para sair da água, e o golpe forte não solta.
