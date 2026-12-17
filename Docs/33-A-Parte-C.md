# A Parte C: os lugares do mapa (o plano aprovado, 11/12/2026)

**Aprovado pelo Pedro em 11/12/2026** ("aprovo assim"): a ordem nova das 14 etapas e as recomendações das 5 perguntas da
seção 5 viram as decisões. As cópias de trabalho (os mapas do código e os três planos) estão em
`D:\Zombiegame\Trabalho-Claude\parte_c\`.

As etapas 9 a 14 do `Docs/32-Os-Dois-Modos-e-o-Mapa.md`: as fazendas, as bases aliadas novas, a base rival na pedreira com a
arena e a cidade dentro, Fort Crowley, a hidrelétrica por dentro e as invasões. Este plano junta os três planos desta pasta
(`plano_reuso.md`, `plano_jogador.md` e `plano_risco.md`), lidos junto com os cinco mapas (`mapa_*.md`), o Docs/32 e o
`parte_b\projeto.md`. Foi escrito só lendo: nada no projeto foi mexido. Os caminhos curtos partem de `Assets/_Game/Scripts/`.

---

## 0. A escolha (as notas dos três planos)

Notas de 1 a 10 em cada critério.

| Plano | Rapidez e reuso | O jogador sente cedo | Risco e desempenho | Não fecha portas | Média |
|---|---|---|---|---|---|
| **Risco** (`plano_risco.md`) | 7 | 7 | **10** | 8 | **8,0** |
| **Jogador** (`plano_jogador.md`) | 6 | **9** | 6 | 8 | 7,25 |
| **Reuso** (`plano_reuso.md`) | **9** | 5 | 7 | 8 | 7,25 |

- **A espinha é o plano do risco.** Ele corta cada lugar em fatias que se jogam e se medem, mede antes de crescer, põe o
  combate entre NPCs cedo (o pedaço mais arriscado, no arquivo mais partilhado) e trata os saves velhos e os imortais com um
  teste próprio. O ponto fraco dele é o começo comprido sem nada para ver e as invasões de carro tarde demais.
- **Do plano do jogador** vêm a ordem "a ameaça antes da revelação" (a pedreira por fora e as invasões antes da cidade e da
  arena), Fort Crowley antes da cidade (as armas fortes antes de encarar a pedreira) e a lista dos momentos para conferir.
- **Do plano do reuso** vêm a planta única para três lugares (a "cidadela": a North Shore, a serraria e a cidade da pedreira),
  a marca "do lugar" testada barata no espantalho, o kit de peças em paralelo e os "lotes dos lugares" feitos em código, que
  tiram o `MapaDeLakewood.asset` da fila depois das fazendas.
- **O que ficou de fora de propósito:** fazer o kit inteiro antes de qualquer lugar (o reuso: muito trabalho sem ninguém ver e
  peças que talvez não sirvam), a etapa C3 do jogador grande demais (a pedreira por fora, o combate e as invasões juntos), as
  apostas e a confiança em 3 degraus agora (ficam como ideia, para não adiantar a Parte D).

---

## 1. As etapas na ordem nova

A ordem é a do Play (a fila da Unity). O código de várias etapas anda antes, em paralelo (a última coluna).
O tamanho: **P** até ~400 linhas, **M** de 400 a ~1.200, **G** acima disso. A Parte B (8.600 linhas) é a régua.

| Nº | Etapa | Docs/32 | O que o jogador ganha | Tam. | Depende de | Pode ir junto com |
|---|---|---|---|---|---|---|
| 1 | Os contratos e a régua | — | nada visível; o F1 ganha a aba "Lugares" e os números do FPS de hoje | M | a pergunta 2 (o checkpoint) | o kit de peças; a escrita da 4 |
| 2 | O perigo e o saque do lugar | — | nada ainda; é o que dá zumbis, saque, caixas e silhueta de longe a cada lugar | M/G | 1 | a escrita da 4 e da 6; o kit |
| 3 | **Uma fazenda inteira** (a Sullivan) | 9 | o moinho e o silo sobre o milharal; Ocos acordados no milho de dia; o espantalho que acorda | M | 1, 2 | a escrita da 4 e da 6 |
| 4 | O chão dos lugares (um dono só) | — | a cava, os pátios e os terreiros planos e sem árvore (visto na prova da pedreira) | M | 1 | escrito desde a 1; Play aqui |
| 5 | As 8 fazendas e a perua | 9 | o oeste e o norte com fazendas diferentes; a perua numa delas | P/M | 3 | a escrita da 6 e da 7 |
| 6 | **O combate entre NPCs e a invasão do refúgio** | 14 (metade) | os invasores atacam os guardas, os guardas se protegem e morrem; o relatório no caderno | M/G | 1 | a escrita da 7 e da 9 |
| 7 | **A North Shore refeita** (a cidadela aliada) | 10 | a cidadezinha de chapa, as lojinhas, a roda da fogueira, as conversas, a portaria | M/G | 1, 2, 6 | a escrita da 8 e da 9 |
| 8 | A serraria (a base aliada grande) | 10 | a maior base aliada, com o comércio de madeira; nada dela no Dia 0 e na fuga | M | 4, 7 e a pergunta 3 | a escrita da 9 |
| 9 | **O clã rival chega**: a pedreira por fora e as invasões de carro | 11 (por fora) + 14 | a fumaça preta e o holofote no leste; muros, torres, portão; "Carros na estrada!" | G | 2, 4, 6 | a escrita da 10 |
| 10 | **Fort Crowley, a base que caiu** (10a chão e cerca, 10b setores, 10c soldados) | 12 | o lugar mais perigoso e mais rico; o Oco de capacete; as armas fortes por chance | G | 2, 4 e a pergunta 4 | a escrita da 11 e da 13 |
| 11 | A cidade da pedreira e a conquista | 11 (por dentro) | gente morando nas casas (cozinha, come, dorme); pegar de surpresa; tomar a base | G | 6, 7, 9 | a escrita da 12 |
| 12 | A arena | 11 (a arena) | as lutas no fosso, o chefe acorrentado, o alto-falante, espiar da borda | M/G | 11 e a pergunta 5 | a escrita da 13 |
| 13 | A hidrelétrica por dentro (13a salão e sala de controle, 13b galerias) | 13 | a masmorra escura, os Ocos acordados de dia, a porta trancada | G | 2 | **escrita desde a 6**; só o Play no fim |
| 14 | A regressão, o teste com cliente e a build v18 | — | tudo junto, conferido com um amigo e fora do Editor | M | tudo | — |

**As pausas para o Pedro testar** (a regra do Docs/32): depois da 5 (as fazendas), da 7 (o combate e a North Shore), da 9
(o clã rival chega), da 10 (Fort Crowley), da 12 (a pedreira por dentro) e da 14. Durante a pausa, o código da etapa
seguinte anda; só o Play espera.

**A conta:** perto de 17 mil linhas (duas vezes a Parte B) e de 26 a 32 rodadas de Play de até 25 minutos.

**Sempre em fila:** o `MapaDeLakewood.asset` (só a etapa 3, uma vez, com cópia antes), o `ChaoDeLakewood*.cs` (só a etapa 4),
o `Sobrevivente.Cabeca.cs` (a 6 é a dona; a 7 e a 11 só acrescentam o ramo delas no fim, com o "estado final" escrito antes,
como na Parte B §3.3), o `ZombieManager.*` (a 2 é a dona; a 10 só pluga o soldado), o prefab do soldado (a Unity) e todo o Play.

---

## 2. Cada etapa em detalhe

Em todas as etapas, o "pronto" inclui: compila (`verificar.py` e `verificar_cs.py` para o Editor); 0 erros no Play; a régua
rodada no fim e comparada com a base; um jogo novo **e um save velho da Parte B** abertos; fotos (perto, longe, de noite e na
qualidade Baixa); uma linha no F1 com a situação pronta; `git diff --stat` antes e depois; a cópia dos saves antes do Play.

### 1. Os contratos e a régua (M)

**Entra:**
- `ContratosDaParteC.cs`: o **estado de cada lugar** (um byte: Fechado, Hostil, Amigo, Vazio, Conquistado, Apagada, Ligada…);
  `RegrasDaParteC.Ligada` = `RegrasDaParteB.Ligada` e, na campanha, "já passou do ataque" (`CampanhaDeLakewood.Ordem`).
  **Nada amarrado a `Fase == Livre`.**
- **O registro dos lugares** (`LugaresDaParteC`): nome, centro, contorno, "sem fauna", "sem nascer", a unidade de saque e o
  estado. A fauna, o `LugaresDeNascer`, o povoamento e o explorador leem esta lista, e não o raio do asset.
- **Os lotes dos lugares** (`ChaoDeLakewood.TodosOsLotes`): os lotes do asset mais os lotes feitos em código pelos lugares
  (a serraria, a pedreira, Fort Crowley), somados **só na memória**, sempre no fim e sempre na mesma ordem. Os 5 leitores de
  `mapa.lotes` (`ChaoDeLakewood.Lotes.cs`, `ObrasDeLakewood.cs`, `PaineisDeLakewood.cs`, `PintorDeLakewood.cs`,
  `LakewoodNaCena.Jogo.cs`) passam a ler essa lista. Nunca se escreve na instância do asset. **A prova** fica nesta etapa: um
  lote de teste feito em código aparece com porta, mobília e saque. Se falhar, volta-se ao menu do asset para esses lugares.
- O save: `lugaresDaParteC` no fim do `MundoSalvo` (o nome, o estado, os mortos numa lista ou num `long`, o dia do reforço,
  descoberto, o dia da próxima invasão), com `CopiarAParteC`/`RestaurarAParteC` e um `try/catch` por lugar, aplicado no
  primeiro quadro ligado (o bug 1 da Parte B). **A chave é o nome.**
- A rede: a `VersaoDaRede` de 43 para 44, uma vez. O estado dos lugares numa `NetworkList` de bytes num partial do
  `SobreviventesDoMundo` (nenhum NetworkBehaviour novo).
- Os enums só crescem **no fim**: `PapelDoSobrevivente` (Rival, MoradorDaBase), `AtividadeDoNpc` (Lendo, Rezando, LavandoLouca,
  Fumando, Estante: os clipes já existem), `UsoDoLote` se precisar.
- As faixas de grupo: 7000 a pedreira, 8000 as bases aliadas novas, 9000 os invasores, 10000 Fort Crowley, 7900 o Cristian.
- Os consertos pequenos que destravam o resto: o `LugaresDeNascer.Evitar` vira uma lista (hoje a mata o ocupa); o
  `AcampamentoDeLakewood.Fazer` apaga só o lote dele; os `mortos` dos acampamentos de `int` para `long`; o spawner partilhado
  que escreve a `Identidade` depois do spawn (some o aviso "NetworkVariable is written to…", que se multiplicaria na pedreira).
- O F1: a 10ª aba, **"Lugares"**, com um `partial void` por etapa.
- **A régua** (`parte_c\regua\roteiro.cs`, fora de `Assets`): grava o Awake e a tela de entrada; visita pontos fixos (a
  Woodcreek, a North Shore, Fort Crowley, a pedreira, a usina, a Sullivan Farms, um refúgio de teste) com a câmera junto do
  jogador; em cada ponto, 20 s de quadros (mediana, p99, o máximo), triângulos, batches, NPCs, zumbis e memória. E calibra o
  custo de 1 NPC (10, 20 e 30) e de 1 zumbi (30, 60 e 120). Roda **duas vezes**.
- **Guardar agora** uma cópia de um save da Parte B com a mata, o refúgio e o estoque da North Shore
  (`parte_c\saves_de_antes\`), para abrir em toda etapa.

**Reaproveita:** o M0 da Parte B (`ContratosDoRefugio.cs`, `SobreviventesDoMundo.ParteB.cs`, `MenuDoDesenvolvedor.Refugio*.cs`),
os ganchos do `Salvamento.cs`, os roteiros `terceira_pessoa_jogo\rodada17\roteiro.cs` e `dois_modos\rodada3b\roteiro.cs`, as
medições de 27/11 (`Trabalho-Claude\desempenho\`).

**Pronto e teste no Play (1 rodada):** um jogo novo nos dois modos e o save velho abrem sem erro; a parte C grava e volta
vazia; a aba aparece; o lote de teste em código aparece com saque; o aviso de rede some nos da mata e nos recrutados; a
regressão curta da Parte B (8 casos) passa; `parte_c\regua\base.md` sai com os números e os tetos da seção 6 ajustados.

### 2. O perigo e o saque do lugar (M/G)

**Entra:**
- `ZombieManager.Lugares.cs` (no molde do `ZombieManager.Hospital.cs`): por lugar, a densidade, o teto, os tipos e a chance de
  cada especial; o povoamento comum não nasce dentro; os que saem guardam o lugar.
- **A marca "do lugar"**: fora da conta de um chefe por mundo (`ZombieManager.Chefes.cs:190`), do "vai embora sem ninguém",
  do Recolher e do Brutamonte único; o troféu só na primeira morte. E o **"preso"**: parado no ponto até um gatilho (a
  distância, o barulho ou o roteiro).
- A **zona segura com recorte** (para o fosso da arena), o gancho `SobOMilho` no `ZombieManager.Sol.cs`, o gancho da armadura em
  `Zumbi.LevarTiro` (lido de um dado do modelo; o soldado só pluga na 10).
- As unidades de saque: Fazenda 1010, Militar 1011, Usina 1012, Rival 1013, com a exceção do `FatorDe` só na Militar.
- A **Caixa** (`TipoDeRecipiente.Caixa`, no fim): o baú, o armário, a caixa de munição; abre pelo E e fica "revirada" no save,
  como o lixo.
- **O montador por pedaços** (`MontadorDeLugar`): o lugar é uma lista de pedaços com raio de montar e de sair; monta numa Task e
  entra na cena em fatias de até 3 ms por quadro; pede o `NavMeshDoMundo.Mudou`; obedece à época.
- **A silhueta de longe** (`LongeDoLugar`, no molde da `TorreDeLonge`) e **o farol** (`FarolDoLugar`: o `FumacaDaMata`
  generalizado, com cor, altura, colunas e brilho à noite, desenhado a 85% do far).
- A fauna evita os lugares novos (`FaunaDoMundo.Lugares.cs`).

**Reaproveita:** `ZumbisDoHospital.cs`, `NascerEspecial`, `NascerChefe`, `CriarHordaPeloBarulho`, `EquipamentoNoCorpo`,
`MoveisDaObra.cs:35`, `CatalogoDoSaque.cs`, `MochilasNoChao.CriarRecipiente`, `FaunaDoMundo.Lixo.cs`, `FumacaDaMata.cs`,
`ObrasDeLakewood.cs:932` (a `TorreDeLonge`).

**Pronto e teste no Play (1 rodada):** pelo F1, "um lugar de teste aqui" com 3 pedaços monta e desmonta andando (nenhum quadro
acima de 3 ms a mais); a silhueta aparece a 400 m; os zumbis nascem até o teto e o povoamento comum não entra; um Oco "preso"
fica parado até o jogador chegar a 6 m; um chefe "do lugar" vivo não impede o chefe do mundo; 50 sorteios de cada unidade dentro
das chances; a caixa revirada continua revirada depois do Continuar; a régua com 40 zumbis do lugar perto.

### 3. Uma fazenda inteira, a Sullivan (M)

**Entra:**
- **O menu único da Parte C** (`Editor/Lakewood/LugaresDaParteCNoEditor.cs`, copiado do `VeiculosDoMapaNoEditor`): acha as
  **8 fazendas de uma vez** (células de Lavoura na beira das rodovias e das secundárias do oeste e do norte, a 400 m das cidades,
  250 m dos lugares, 60 m dos lotes e 80 m dos acampamentos da mata, o menor desnível; duas na Sullivan Farms, uma perto da
  Fairview). Cópia do asset antes; apaga só os lotes dele; rodar de novo dá o mesmo; `cidade = "Farm N"`, fora de `mapa.cidades`.
  É **a única escrita no asset da Parte C**. Só a sessão principal, fora do Play.
- Nesta etapa, só a fazenda da Sullivan ganha o desenho inteiro: os especiais `"fazenda"` (a casa clássica com varanda, interior
  e saque) e `"celeiro"` (o galpão do kit pintado de vermelho, com o baú), cada um num partial novo (3 linhas no `switch`).
- Nos `Extras`, as peças do kit (feitas em paralelo): o silo, o moinho (as pás girando por um transform), as cercas, o cocho, o
  trator largado (com o rastejante às vezes embaixo) e os fardos.
- **O milharal** em instâncias (as malhas `Milho_A/B` e `Fardo` do `Cidade_Arvores.fbx`, no molde da `GramaDensa`): 60 a 90 m
  conforme a qualidade, células de 25 m, até 4.000 pés desenhados e até 1 ms de CPU. Ele amassa com a pisada nova e conta como
  sombra (`SobOMilho` ligado). De dia, 3 a 8 Ocos acordados e parados dentro dele.
- **O espantalho que acorda** (a marca "preso" testada aqui, antes da arena).
- A unidade Fazenda e o ofício "Fazendeiro" no `SaqueDosZumbis.DoOficio`.
- A Sullivan desenhada um pouco maior, com o lugar de uma banca vazia e a cerca reforçável (para virar a fazenda ocupada depois).

**Reaproveita:** `EspeciaisDeLakewood` (`Sitio`, `ExtrasDoSitio`), `ObrasDeLakewood.MontarGalpao`, `VeiculosDoMapaNoEditor.cs`,
`FlorestaDoMundo.cs:287` (o milho do mundo sorteado), as cores `MilhoSeco`, `Palha`, `Feno` da `Paleta`.

**Pronto e teste no Play (2 rodadas):** o log do menu lista as 8 com o desnível (< 1,5 m) e o `git diff --stat` do asset mostra
só os lotes novos no fim; a Sullivan de pé no chão; o silo e o moinho vistos a 400 m e sem pulo ao chegar; de dia, Ocos parados
no milho que não viram estátua, e o jogador agachado escondido; o espantalho acorda a 6 m; o saque sai da casa, do celeiro e do
baú e fica pego no Continuar; a régua na fazenda de dia e de noite e **chegando de carro a 80 km/h**; entrar e sair 3 vezes sem
a memória crescer; no save velho, nenhum acampamento da mata a 60 m do lote.

### 4. O chão dos lugares (M, um dono só)

**Entra:** um modificador genérico no `ChaoDeLakewood` (`ChaoDeLakewood.Patios.cs`, um partial), tirado dos pátios da usina
(`UsinaDeLakewood.cs:124`, que já tem o `Corte`). Os tipos: **Patamar** (com talude), **Corte** (a cava em degraus, até 12 m
por nível, com rampa), **Sem árvores**, **Cascalho/Terra** (a cor). Lido pelo `Altura`, pelas `Plantas()`, pela grama e pelas
cores, depois do bunker e antes dos lotes. Os pátios **vêm do código** de cada lugar (o registro da etapa 1), não do asset. O
**relevo de longe abaixado** dentro dos cortes (o molde do `LongeDoBunker`). O círculo fixo de 36 m da base militar vira um pátio
comum, com o mesmo resultado. A lista é fixa depois do Awake (é lida em várias threads).

**Reaproveita:** os pátios da usina, `ChaoDeLakewood.Longe.cs`, o `NaBaseMilitar`.

**Pronto e teste no Play (1 rodada):** o roteiro tira 2.000 alturas das estradas, a altura do bunker e os patamares de todos os
lotes antes e depois: tudo igual fora dos pátios novos (uma soma de conferência); a base provisória igual ao círculo de antes;
uma **cava de prova na pedreira** sem a terra de longe dentro, com a colisão no fundo e um NPC de teste chegando ao fundo pelo
NavMesh; nenhuma árvore dentro; o Awake com +0,1 s no máximo.

### 5. As 8 fazendas e a perua (P/M)

**Entra:** as outras 7 com **três desenhos** (a leiteira: celeiro grande e silo; a do milho: moinho e milharal grande; o sítio
de feno: casa pequena, fardos, trator) e **quatro estados** pela semente (intacta, saqueada, queimada, fortificada e abandonada
com `AbandonoDaObra.Fortificar` e um bilhete). O milharal alto, colhido ou queimado. A perua vai para a leiteira; num save velho
com o bit `veiculosDoMapa` ligado ela fica onde está, e o sítio continua como a 9ª fazenda. Ao carregar, um acampamento da mata
em cima de um lote novo é sorteado de novo (com log). O explorador recrutado passa a descobrir as fazendas.

**Pronto e teste no Play (1 rodada):** os 8 lotes no mapa M depois de descobertos; uma volta de carro passando por 3 delas sem
quadro acima de 100 ms; a régua em 2 fazendas; o Awake com as 8 silhuetas (+0,1 s no máximo); a perua no jogo novo e no save
velho. **Foto do momento 1** (o moinho sobre o milharal, da estrada, ao fim da tarde).

### 6. O combate entre NPCs e a invasão do refúgio (M/G)

**Por que aqui:** é a maior lacuna da IA, mexe no arquivo mais partilhado (`Sobrevivente.Cabeca.cs`, 1.174 linhas sem commit) e
nos imortais, e não precisa de construção nenhuma: o refúgio da Parte B e os invasores do F1 (a ação 71) já existem. A North
Shore, a pedreira, Fort Crowley e as invasões usam o que sai daqui.

**Entra:**
- O hostil enxerga e escolhe um NPC aliado (`Olhar`, `Cabeca.cs:285`; `EscolherOAlvo`, `Combate.cs:84`), por uma lista de alvos
  perto por região, **atualizada 4 vezes por segundo**, nunca "todos contra todos" a cada quadro.
- O tiro do hostil fere o aliado (`Disparar`, `Cabeca.cs:999`), **nunca** os `Imortal`, os moradores do bunker, o Capitão e o Gus.
- O guarda luta com o `Combater` de verdade (a proteção, a rajada, a recarga escondida) no lugar do `CombaterOInvasor` parado.
- O invasor vai ao núcleo e bate no portão e no muro (como o `GolpeNaBarricada`); o galão que explode tira vida das construções no
  raio (`Explosao.cs:72`).
- **O cérebro lento** (a ideia 1): o NPC numa pose, sem inimigo perto, pensa a cada 0,3 a 0,5 s, não a cada quadro
  (`Sobrevivente.cs:262`).
- A luz à noite para os guardas dos lugares novos (`Cabeca.cs:201`) e o campo "do lugar" no `GrupoDeSobreviventes` (não sai
  explorando).
- O gerente `InvasoesDoMundo`, por enquanto **a pé** (3 a 6, nascendo na borda da âncora, fora da vista) e com a origem genérica
  (a direção da pedreira). **A invasão no papel** no tique por hora do `RefugioDoMundo` (o resultado pela força: guardas, torre,
  muros, nível do núcleo), com **o relatório no caderno**. O aviso (a legenda do guarda), o save e o F1.
- O ritmo: a primeira só depois de alguns dias com o refúgio, depois a cada 3 a 6 dias, mais forte com o nível do núcleo. Na
  campanha, só com `RegrasDaParteC.Ligada`; param pelo **estado** da pedreira, e não pelos dias.

**Reaproveita:** `RefugioDoMundo.Corpos.cs:349` (os invasores de teste), `Sobrevivente.Refugio.cs:317-350`,
`LakewoodNaCena.Ataque.cs:288` (o `PensarOGrupo`, copiado), `ConstrucoesNoMundo.Barricadas.cs:199`, `.Explosao.cs`, o tique do
`RefugioDoMundo.Trabalhos.cs`, `UI/LegendasNaTela.cs`.

**Pronto e teste no Play (2 rodadas):** uma invasão de 4 contra um refúgio N2 com 3 guardas, 5 vezes: guardas feridos e às vezes
mortos, invasores mortos, o muro perdendo vida; **o teste dos imortais** (um hostil atirando no Capitão, num morador do bunker e no
Gus: zero de dano); 20 invasões no papel com relatórios coerentes; a régua durante o tiroteio (p99 até 33 ms); a régua de 20 NPCs
sentados com o cérebro lento (o ganho medido); a regressão do C8 da Parte B; o save no meio da invasão.

### 7. A North Shore refeita: a cidadela aliada (M/G)

**Entra:**
- `PlantaDaCidadela` no estilo **Aliada**: as ruelas, os barracos de chapa (ferrugem, madeira, lona), as lojinhas com balcão no lugar
  das bancas, a passarela sobre a entrada, os barris com fogo, os varais de luz, as lonas, as placas pintadas (`Letreiro`). Ela
  preenche as mesmas listas da `PlantaDoAcampamento` (Guardas, Bancas, Moradores, Esconderijos, Fogueiras, Barracas): **o comércio,
  a zona segura, a hostilidade e o save vêm de graça** do `AcampamentosDoMundo`. O raio deixa de ser preso em 45 m
  (`LakewoodNaCena.Jogo.cs:119`) quando o estilo é Cidadela.
- **O mesmo lote e o mesmo índice:** os saves velhos caem no lugar certo; as 7 bancas continuam 7. Nenhuma escrita no asset.
- **A montagem do acampamento em fatias** (pelo montador da etapa 2): corrige também o engasgo de hoje ao chegar.
- A vida: o papel Morador e o Comerciante no `AtividadeNoAnimador` (`Atividade.cs:60`); o `FicarNoLugar` genérico (postos de dia e
  de noite, a pose trocando a cada 60 a 120 s, copiado do `FicarNaMata`); **a roda da fogueira**; os clipes novos ligados.
- `ConversaDoLugar` (o molde da `ConversaDaMata`), os pedidos (o molde do `AcampamentosDaMata.Pedidos.cs`), o "Cuidado com a mira!"
  da mata no lugar da hostilidade na hora, a **portaria em degraus** e a **especialidade** da base (munição de sucata e remédio).
  Um contador de pedidos feitos por base (um byte), sem reputação ainda. Um recrutado por base, depois de um pedido.
- **A identidade fixa por posto** (a semente do lugar e do posto), para o mesmo rosto aparecer na pedreira se for a traidora.
- As luzes: até 4 de verdade, sem sombra; o resto brilha pela cor. O farol: fumaça branca.

**Reaproveita:** `AcampamentosDoMundo*.cs`, `PlantaDoAcampamento.cs`, `TelaDoComerciante.cs`, `PrecosDosSobreviventes.cs`,
`ConversaDaMata.cs`, `Sobrevivente.Mata.cs`, `Sobrevivente.Estrada.cs` (a desconfiança do carro quebrado), `ModelosDaEstrada`,
`Letreiro`, `FumacaDaMata`, o kit (barracos, passarela, barril, varal, placa).

**Pronto e teste no Play (2 a 3 rodadas):** a régua na North Shore **comparada com a de hoje no mesmo ponto** (o maior quadro ao
chegar menor que o de hoje; até 14 NPCs perto com a mediana acima de 60 FPS); o save velho com estoque, hostilidade e mortos
abre certo; de dia a roda tem gente sentada, à noite dormindo, com o vigia de lanterna; a conversa e um pedido; mirar num
guarda dá bronca e depois hostil; o primeiro tiro sem querer dá "Cuidado com a mira!"; na campanha, nada no Dia 0 e na fuga;
**foto do momento 3** (as luzes acendendo e a roda).

### 8. A serraria: a base aliada grande (M) — depois da pergunta 3

**Entra (com a resposta padrão "fica na serraria"):** os lotes da serraria **em código** (os lotes dos lugares da etapa 1: o
galpão da serra, o pátio das toras, o escritório), o patamar pelo chão da etapa 4 **sem `aplainar`** (o bunker a 264 m tem a
altura fixa), a `PlantaDaCidadela` maior (o limite de 64 pessoas), a especialidade (tábuas, pregos, lenha, o kit do muro), o
lenhador da mata virando serrador. **No Dia 0, no antes e na fuga, ela é a serraria funcionando** (só os galpões limpos) e a
cidadela não monta; depois do ataque (campanha) ou sempre (sobrevivência), a cidadela cobre a serraria. Na sobrevivência, os
preços começam altos (é o vizinho óbvio de quem nasce na Woodcreek).

**Pronto e teste no Play (2 rodadas):** **a fuga rápida inteira** (`ComecarAFuga` → o portão do bunker) sem a serraria de depois;
a altura do bunker e as da Sawmill Road iguais; a régua na serraria e **dentro do bunker**; o save velho com a North Shore no
índice 0; a cidadela aparece na sobrevivência e depois do ataque na campanha.

### 9. O clã rival chega: a pedreira por fora e as invasões de carro (G)

**Entra:**
- **O casco:** a cava em degraus do chão (a borda, o degrau do meio reservado à cidade, o fosso no fundo), os muros de concreto
  (T-wall), 4 torres, os holofotes e o portão de aço, montados por setores de ~80 m em fatias (até 2 setores montados), com
  colisão de caixas. **Mais de uma entrada:** o portão na Quarry Road, a trilha pela borda e o cano de drenagem.
- Os guardas das torres e do portão (`PensarParado`, grupo 7000, até 8) e o alto-falante que avisa antes de atirar.
- Dentro, por enquanto, um pátio com barracas, fogueiras e guardas, e **a arena já construída e vazia**, vista de cima da borda.
  O fosso fora da zona segura (o recorte da etapa 2).
- O farol: a fumaça preta dos barris e o holofote varrendo o céu à noite (desenhados a 85% do far). A silhueta (até 3.000
  triângulos).
- **As invasões de carro:** extrair do `LakewoodNaCena` o `PorOsCarros`, o `Descer`, o `RecolherOCarro`
  (`Perseguicao.cs:283`) e a rota `PelasRuasAte` (`Rotas.cs:111`) para o `InvasoesDoMundo`. A perua sai pela Quarry Road, segue
  as ruas até o ponto mais perto do refúgio, e a turma desce e segue a pé. **A missão do ataque da campanha passa a chamar o
  gerente.** A origem passa a ser a pedreira; o fim, o estado dela.
- **Os olheiros** (a ideia 5) no dia antes de uma invasão.
- O líder: só preparado (o grupo 7900 reservado e a casa do chefe); o Cristian nasce só pelo roteiro do capítulo 3.

**Reaproveita:** `PlantaDaBase` e `BasesMilitaresDoMundo.Construcao.cs` (o molde, agora em fatias), `EmboscadasDoMundo` (os
atiradores parados), `PorOsRebeldes` (o visual, as armas de sucata, as falas), `MotoristaNpc`, `Sobrevivente.Banco.cs`,
`FumacaDaMata`, `LegendasNaTela`, o kit (concreto, aço, grade, arquibancada, holofote, alto-falante).

**Pronto e teste no Play (3 rodadas):** a régua em 3 pontos (a borda, o portão, o fundo); a volta inteira por fora sem buraco na
colisão; a terra de longe não aparece na cava; os guardas atiram do alto depois do aviso; a arena vazia vista da borda; uma
invasão de carro até um refúgio na mata (o carro preso é recolhido); **a regressão do ataque dos rebeldes da campanha** (os
bugs 189 e 190), porque a extração mexe nele; o save no meio do caminho; entrar e sair 3 vezes; **fotos dos momentos 4 e 5**
(a fumaça preta e o holofote vistos do refúgio; a primeira invasão à noite).

### 10. Fort Crowley, a base que caiu (G, em três fatias) — depois da pergunta 4

**10a. O chão, a cerca e os portões (M).** O perímetro **em gota**, até ~600 m para o norte, o leste e o oeste e ~330 m para o sul,
com o portão principal na Crowley Road **antes** da junção da Quarry Road (a 372 m): a Quarry Road passa por fora, colada na
cerca. **Sem mudar o raio no asset nem o `EsbocoDeLakewood.cs`.** As construções num miolo de 300 a 350 m. A cerca dupla com
concertina montada só perto de quem está. Os pátios pelo chão da etapa 4. A folga do `LugaresDeNascer` pelo registro. A
provisória trocada **só no Lakewood** (`IMundoDoJogo.BasesMilitares`), com o índice 0 no save. **A fila da evacuação** na Crowley
Road e **os urubus** fixos sobre a base (as ideias 7 e 6). Nenhuma fumaça: o silêncio de longe já conta a história.

**10b. Os setores (G).** Setores de ~120 m montados por distância (até 2 montados): o portão com o posto de controle, a triagem
(barracas médicas, sacos de corpos, cartazes "EVACUATION CENTER"), os quartéis (lotes do lugar em código, com a unidade 1011), o
hangar e a pista com o avião de carga partido, o heliponto com o helicóptero caído (o pátio aberto para um chefe), os tanques
queimados, o depósito (as caixas de munição abríveis) e **o posto de comando com a sala trancada** (o rádio, os mapas e os
documentos para o capítulo 2) e a mensagem de evacuação em loop (a ideia 8). Cada destroço com até 5.000 triângulos. Os
militares, pela resposta padrão: **um bolsão de até 8 entrincheirados no posto de comando**, lutando com os zumbis de graça.

**10c. Os soldados, o chefe e o saque forte (M e o prefab).** O prefab `Zumbi_Oco_Soldado` (a sessão principal, entre rodadas de
Play): capacete e colete feitos em código presos aos ossos (o molde da mochila dos 8%), o capacete segura o primeiro tiro na
cabeça e cai, o colete corta o tronco; o ofício "Soldado" (ração, ataduras, às vezes 9 mm ou 5,56, raramente o `Colete_Tatico` e
o `Capacete_Militar`). O povoamento por setor: ~3 vezes a cidade, 30 a 40% soldados, Corredores à noite, o **chefe do lugar** no
heliponto. O saque em dobro, as armas fortes **por chance** (uma caixa pode estar vazia, arrombada antes), com o fator da
pergunta 4. O **setor limpo** com a marca "CLEAR" (a ideia 14).

**Reaproveita:** `BasesMilitaresDoMundo*.cs`, `PlantaDaBase.cs` (`Barraca`, `Guarita`, `Caixas`, `Mastro`), `ModelosDaEstrada`
(o caminhão militar e o blindado), `Zumbi.Mochila.cs`/`EquipamentoNoCorpo`, `SaqueDosZumbis.cs:67`, `FaunaDoMundo.Noite.cs:196`
(os urubus), `NavMeshDoMundo.Ancorar` (uma âncora por setor), o kit (destroços, contêineres, sacos de areia, torres).

**Pronto e teste no Play (3 rodadas):** passar de carro pelos portões; as alturas das estradas iguais fora dos pátios; a régua em
cada setor e **andando em diagonal pela base inteira** (nenhum quadro acima de 100 ms na troca dos setores); 40 a 60 zumbis do
lugar no pátio com a mediana acima de 60 FPS; um soldado perde o capacete no primeiro tiro e morre no segundo; o chefe do
heliponto não bloqueia o do mundo; 20 caixas abertas no log, com as armas na proporção combinada, e reviradas depois do
Continuar; a sala de comando não abre; ninguém renasce dentro do perímetro; o save velho com a provisória; **fotos dos momentos
6 e 7** (a fila de carros com os urubus; o capacete caindo).

### 11. A cidade da pedreira e a conquista (G)

**Entra:**
- 8 a 12 casas e 4 a 6 lojinhas como **lotes do lugar em código**, com `cidade = "Crowley Quarry"` fora de `mapa.cidades` (sem os
  grupos de busca e o povoamento de cidade), com saque e portas, no degrau do meio da cava. A `PlantaDaCidadela` no estilo **Rival**.
- O `LugaresDaCasa` (o `LugaresDoBunker.Calcular` aplicado aos `PontoDeMovel` de uma casa do kit: o sofá, a cadeira, a cama dos dois
  lados, o fogão, a pia, a bancada) e uma agenda curta por hora (cozinha, come, dorme, conserta, conversa). O papel Rival.
- **O povoamento casa por casa:** a casa a até 45 m de um jogador e com a obra montada; o teto de vivos perto pela régua (o padrão
  é 14); as âncoras por bairro (até 2). O cérebro lento da etapa 6 faz o resto.
- Quem está dentro com a porta fechada não vê quem está fora; um tiro põe a casa toda em combate (o `grupo.Ver`); atirar da janela
  (`Sobrevivente.Janela.cs`).
- Os mortos por casa no save (pelo nome do lote) e o reforço em dias.
- **A conquista** (o padrão da pergunta 5): o estado vai de Hostil para Conquistado; os que sobram trocam de estilo e viram
  neutros, as lojinhas abrem e as invasões param. As lojinhas são desenhadas para servir aos dois lados.
- O ajuste da fala do Gus ("eles não plantam nem consertam nada", `ConversaDoGus.cs:109-110`), com o Pedro.

**Reaproveita:** `Casa.cs:58` (`moveis`), `LugaresDoBunker.cs`, `Sobrevivente.Atividade.cs`, `AgendaDoMorador.Programada`,
`Sobrevivente.Janela.cs`, `AcampamentosDoMundo.Comercio.cs`, `DefinirHostil` (`AcampamentosDoMundo.cs:217`), a planta da etapa 7.

**Pronto e teste no Play (2 rodadas):** a régua **no pior ponto (a praça do meio) com a cidade cheia**; o NPC contado nunca passa
do teto; numa casa, de dia alguém cozinha e outro conserta, à noite dormem nas camas certas; um tiro dentro põe a casa em combate
e a do lado não; matar 3, sair, voltar: continuam mortos; a conquista pelo F1 abre as lojinhas, para as invasões e volta no
Continuar.

### 12. A arena (M/G) — depois da pergunta 5

**Entra:** o fosso (o corte da etapa 4, ~35 m de diâmetro e até 7 m de fundo, largo para o braço do Alongado a 12 m e a investida
do Blindado), o NavMesh fechado e a âncora no fundo; a grade, a arquibancada nos degraus, os holofotes; os zumbis "presos" nas
jaulas e **o chefe preso** (a marca "do lugar"). **A luta como evento:** à noite, de tempos em tempos, o alto-falante anuncia (a
legenda ouvida a até 300 m), os rivais vão para a borda (até 6 NPCs), os figurantes do Dia 0 enchem a arquibancada alta atrás da
grade (locais, baratos), os zumbis são soltos, um gladiador (`Sobrevivente` com arma branca) luta, e o barulho chama os de fora.
O capítulo 3 usa o mesmo evento. **O mirante na borda** (a ideia 9), de onde a luneta mostra o chefe acorrentado.

**Reaproveita:** `ZombieManager.Chefes.cs`, `Sobrevivente.Branca.cs`, `NpcDoDiaZero.cs` (a plateia), `LegendasNaTela`,
`CriarHordaPeloBarulho`.

**Pronto e teste no Play (2 rodadas):** 3 eventos com a régua durante a luta; o chefe fica 10 minutos sem ninguém perto e não vai
embora; **um chefe do mundo nasce em outro lugar com o da arena vivo**; 30 zumbis empurrados contra a parede e nenhum sai do fosso;
o chefe morto segue a regra da pergunta 5 depois do save; **foto do momento 8** (a luta espiada da borda, de noite).

### 13. A hidrelétrica por dentro (G, escrita desde a etapa 6, Play no fim)

**13a. O salão das turbinas e a sala de controle.** A casa de força vira casca (a colisão de bloco maciço sai,
`UsinaDeLakewood.Edificios.cs:140` e `:178-184`). O interior **por distância** (até 60 m, numa Task, no molde do Hospital, menor),
**nunca no Awake**. O salão alto e largo (a toca do monstro do capítulo 1), as passarelas sobre os 4 geradores, o mezanino, a
oficina, a escada. **A sala de controle com o estado** (apagada, tomada, ligada) e os postos de trabalho marcados (o operador
futuro), sem a lógica de religar. `AreaInterna` em tudo (os Ocos acordados de dia, a lanterna como defesa). Os corpos dos que
vieram antes, com saque. **O gerador da masmorra** (a ideia 12): um galão acende o salão por alguns minutos e o barulho acorda
as galerias.

**13b. As galerias e as escadas.** As galerias 1 e 2 e a de serviço abertas por dentro, as escadas entre os níveis, os zumbis por
cômodo (as salas fechadas de 2 a 3), a unidade Usina nos armários (caixas) e a porta "RESTRICTED AREA" **trancada** (o túnel do
capítulo 4). **Corte possível:** se a Parte C passar do tempo, a 13b vira a primeira etapa do capítulo 1.

**Reaproveita:** `UsinaDeLakewood*.cs` (as coordenadas u/v da casa de força e das galerias), `Mundo/Construcoes/Hospital*.cs`,
`World/HospitalDoMundo.cs`, `ZombieManager.Hospital.cs`, `ZumbisDoHospital.cs`, `World/AreaInterna.cs`, `ZombieManager.Luz.cs`, o
gerador da Parte B, o kit (a turbina e a escada de ferro).

**Pronto e teste no Play (2 a 3 rodadas):** **o Awake igual ao de antes**; a tela de entrada não cresce; entrar pela porta e pelas
duas bocas das galerias sem cair pela casca; ao meio-dia, os Ocos acordados lá dentro e a lanterna os afasta; o gerador acende e
chama uma horda; a régua no salão (até 80 mil triângulos) e nas galerias; o saque fica pego; a porta diz "Trancada"; o estado da
sala volta no Continuar; **foto do momento 9**.

### 14. A regressão, o teste com cliente e a build v18 (M)

A regressão da Parte B (75 casos), a do Docs/26 (o ataque dos rebeldes) e uma linha por etapa da Parte C, com o save e o Continuar.
**Um teste com cliente** pelo Multiplayer Play Mode (instalado e nunca usado), só com o OK do Pedro e com a memória do PC medida
antes: o cliente vê os mesmos lugares, os estados, o soldado, a invasão e a arena. **A build v18 com a régua dentro**, porque o
Editor é mais lento e a build dá o FPS de verdade. A pausa final para o Pedro.

**O kit de peças (em paralelo o tempo todo).** Funções puras em `MalhaDeObra`, só com as cores da `Paleta` que já existem
(Concreto, Ferrugem, Metal, Madeira, Terra, Entulho, Barreira, Grade, MilhoSeco, Palha, Feno…), sem cor nova e sem pacote. Feito
**por lote, uma etapa à frente** (as peças da fazenda durante a 1 e a 2; os barracos durante a 5 e a 6; o concreto e a arena
durante a 7; os destroços durante a 8 e a 9; a turbina durante a 10), e não tudo antes. Uma vitrine no F1 ("Lugares → Vitrine do
kit") e uma tabela de triângulos (a régua: um barraco abaixo de 1.500, um silo abaixo de 800). Agentes sem a Unity, rascunho fora
de `Assets`, `verificar.py` com a trava.

---

## 3. O que mudou do Docs/32 e por quê

A ordem do Docs/32 era 9 fazendas, 10 bases aliadas, 11 base rival e arena, 12 base militar, 13 hidrelétrica, 14 invasões.

| Mudança | Por quê |
|---|---|
| **Uma base comum antes** (as etapas 1, 2 e 4: os contratos, a régua, o perigo e o saque, o chão) | Cinco dos seis lugares precisam do mesmo chão, dos mesmos zumbis "do lugar", do mesmo saque e da mesma silhueta de longe. Feito uma vez, cada lugar vira quase só montagem. A régua mede antes de crescer: se 1 NPC custar mais que o previsto, os tetos baixam antes de a pedreira ser desenhada |
| **As fazendas continuam primeiro**, mas uma inteira antes das 8 | É o lugar sem gente: prova o kit, a silhueta, o saque por lugar e a marca "preso" (no espantalho) com o menor risco. O jogador vê algo novo já na 3ª rodada |
| **A etapa 14 foi partida em duas e subiu** | O combate entre NPCs (sem ele, os guardas são imortais contra os invasores) é o maior risco, no arquivo mais partilhado, e já pode ser testado no refúgio da Parte B. Vem como a etapa 6, antes das bases aliadas, que também usam guardas que lutam. As invasões de carro vão junto com a pedreira por fora (etapa 9), quando existe de onde elas saem |
| **A etapa 10 foi partida em duas** | A North Shore sai sem mexer no asset nem nos saves (o mesmo lote e índice). A serraria espera a resposta sobre o lugar dela (a 264 m do bunker, dentro da quarentena) |
| **A etapa 11 foi partida em três** (por fora, a cidade, a arena) | A ameaça antes da revelação: a fumaça preta, o holofote e as invasões fazem o clã rival ser sentido no mapa todo, mesmo por quem nunca foi lá. A cidade e a arena são a parte mais pesada em NPCs; ficam para depois, com a régua já calibrada na North Shore |
| **Fort Crowley (12) antes da cidade e da arena** | Dá as armas fortes antes de o jogador encarar a pedreira, e os setores ensinam a montar por pedaços antes da cidade cheia de gente. Não depende do clã rival |
| **Fort Crowley com 600 m sem mudar o raio do asset** | O perímetro em gota é feito no código, com o portão antes da junção da Quarry Road. Nada de refazer o esboço, desviar estradas ou fechar 1,3 km de nascer |
| **A hidrelétrica (13) por último no Play, mas escrita desde cedo** | É a maior (do tamanho do Hospital), fica a 6 km de tudo e não toca no asset, no chão nem no cérebro dos NPCs. Pode subir se o Pedro quiser o capítulo 1 antes |
| **O asset só para as fazendas** | Os lotes da serraria, da pedreira e de Fort Crowley são feitos em código e somados na memória. O `MapaDeLakewood.asset` sai da fila depois da etapa 3 |

---

## 4. As ideias

As 14 melhores dos três planos, sem repetir. **★ = as 4 que eu mais recomendo.** Custo: P até ~300 linhas, M de 300 a 900.

| # | A ideia | Custo | Etapa |
|---|---|---|---|
| 1 ★ | **O cérebro lento:** o NPC sentado, dormindo ou cozinhando, sem inimigo perto, pensa 2 a 3 vezes por segundo, e não a cada quadro. É o que mais abre espaço para "muitos NPCs" na pedreira e na cidadezinha. | P | 6 (a régua mede na 1) |
| 2 ★ | **O espantalho que é um Oco:** na cruz, com o chapéu de palha; de perto ele vira a cabeça e acorda. Um susto barato que testa a marca "preso" da arena num lugar sem gente. | P | 3 |
| 3 ★ | **O farol de cada lugar:** fumaça branca nas aliadas, fumaça preta e o holofote na pedreira, e nada em Fort Crowley, só o bando de urubus rodando. O jogador aprende a ler o horizonte, e quem joga na Baixa também acha os lugares. | P | 2, 7, 9, 10 |
| 4 ★ | **O relatório da invasão no caderno:** quem estava longe lê o que aconteceu, com os nomes ("Vieram de noite. A Sara segurou o portão. Levaram 6 latas."). O mundo seguiu sem o jogador. | P | 6 |
| 5 | **Os olheiros antes da invasão:** um dia antes, dois rivais com binóculo na mata a ~120 m do refúgio; matá-los adia a invasão. Um aviso e uma escolha. | M | 9 |
| 6 | **O milho que denuncia:** o milho balança e amassa onde um Oco passa, com o farfalhar. O jogador vê o perigo antes, mas também faz barulho ao andar nele. | P | 3 |
| 7 | **A fila da evacuação:** carros civis em fila na Crowley Road até a cancela, portas abertas e malas no chão. Conta a história de Fort Crowley antes de chegar. | P | 10a |
| 8 | **O rádio em loop:** no posto de comando, a mensagem de evacuação repetindo (a legenda), com uma frase que aponta para a Ilha Central. Uma pista do capítulo 4 quase de graça. | P | 10b |
| 9 | **Espiar a arena da borda:** um mirante fora do muro, de onde a luneta mostra o chefe acorrentado e a plateia. Prepara o capítulo 3 sem diálogo. | P | 9 (vazia), 12 |
| 10 | **A especialidade de cada base aliada:** a North Shore vende munição de sucata e remédio; a serraria, tábuas, pregos e o kit do muro. Rotas de troca, e não a mesma loja em todo lugar. | P | 7, 8 |
| 11 | **A portaria em degraus:** "Fica aí" a 25 m, "Abaixa essa arma" a 10 m; mirar num guarda por 2 s vira hostil. | P | 7 |
| 12 | **O gerador da masmorra:** um galão acende o salão das turbinas por alguns minutos, e o barulho acorda as galerias. Ver ou ser ouvido. | M | 13a |
| 13 | **Os bilhetes em cadeia:** a fazenda fortificada tem "Fomos para Fort Crowley, lá tem exército"; o jogador vai e a base caiu. Liga os lugares sem marcador e sem resolver nada. | P | 5, 10 |
| 14 | **O setor limpo:** limpar um setor de Fort Crowley pinta "CLEAR" no portão dele, salvo no jogo; ele demora dias para se encher de novo. Progresso visível e menos zumbis para a CPU. | P | 10c |

Ficaram para depois (boas, mas maiores ou fora da Parte C): as apostas da arena, a confiança em 3 degraus por base, o médico com
chance, a base aliada que cai sem ajuda, a sirene de Fort Crowley, o comerciante itinerante, o dia de feira, os ofícios dos
recrutados nos lugares (serrador, fazendeiro, operador) e a fazenda ocupada na Sullivan.

---

## 5. As perguntas ao Pedro

Só as que mudam o plano. Cada uma tem a recomendação, que vira o padrão se a resposta demorar (o trabalho não para).

1. **A ordem nova pode ser esta?** (fazendas → combate entre NPCs → North Shore → serraria → o clã rival por fora com as invasões →
   Fort Crowley → a cidade da pedreira → a arena → a hidrelétrica). **Recomendo:** sim, com a hidrelétrica no fim; ela sobe para
   antes da cidade da pedreira se você quiser começar o capítulo 1 cedo.
2. **Um commit de checkpoint antes de começar?** Hoje são 459 arquivos sem commit (a Parte A, a Parte B, o machado, a vegetação,
   as armas). Sem ele, um erro da Parte C não tem volta limpa. **Recomendo:** sim, um commit com o seu OK antes da etapa 1.
3. **As bases aliadas: a serraria e a traição.** A base grande fica na serraria (a 264 m do bunker: a serraria de verdade no Dia 0
   e na fuga, a cidadela só depois do ataque)? E quem trai na hidrelétrica é uma base aliada vendida ao Cristian, que depois vai
   morar na pedreira? **Recomendo:** a base grande fica na serraria (o posto de cima da comunidade do Gus); a traidora é a North
   Shore, que já nasce com os rostos fixos e pronta para virar hostil por roteiro, sem roteiro agora.
4. **Fort Crowley: o tamanho, os militares e as armas.** Os 600 m são a cerca (com as construções num miolo de 300 a 350 m)? Os
   militares continuam donos ou a base caiu? Quanto ela dá de armas reais? **Recomendo:** a cerca até 600 m e o miolo menor; a
   base caiu, com um bolsão de até 8 militares no posto de comando; as armas a metade do fator só no depósito e no comando.
5. **A pedreira e o chefe preso.** Na sobrevivência, a pedreira pode ser tomada (as lojas abrem e as invasões param) ou ela se
   refaz depois de dias? E o chefe preso da arena, morto, volta? **Recomendo:** dá para tomar nos dois modos; o chefe preso volta
   em 3 dias enquanto a pedreira for hostil, larga a cabeça de troféu só na primeira morte e, com a pedreira tomada, fica morto.

---

## 6. Os riscos e como medir o desempenho

### Os riscos que mais pesam

| Risco | O que pode acontecer | Como o plano corta |
|---|---|---|
| **Gente demais** | cada NPC é um objeto de rede com navegação, o corpo inteiro e um "pensar" a cada quadro: a pedreira e a cidadezinha derrubam o FPS | a régua mede o custo de 1 NPC antes; um teto de vivos perto por lugar; casa por casa e setor por setor; o cérebro lento |
| **Engasgo ao chegar** | a base e o acampamento de hoje montam inteiros num quadro; 600 m de base seriam um engasgo enorme | tudo novo monta em fatias de até 3 ms por quadro, por setor; a North Shore já passa a montar assim |
| **O jogo demorando para abrir** | o Awake do Lakewood (6 a 14 s) fica fora da tela de entrada e soma para todos | nada novo no Awake além das silhuetas (+0,3 s no máximo na Parte C toda); o interior da usina por distância |
| **O chão** | uma cava mostra a terra de longe no buraco; um `aplainar` novo mexe nas estradas e no bunker | um dono só; pátios em código; 2.000 alturas comparadas antes e depois |
| **O asset único** | corrompido, ou um lugar sumindo sem ninguém ver | uma escrita só (as fazendas), com cópia antes; os outros lotes em código. **Atenção:** os lotes em código vêm depois dos do asset; se outra sessão somar lotes ao asset depois, o saque salvo desses lotes pode mudar de dono. A chave do saque deles deve ser o nome do lugar e a posição, e não o número na lista |
| **Os saves de antes** | o estoque na banca errada, uma fazenda em cima de um acampamento da mata, a perua sumindo | lugares novos salvos pelo nome; a North Shore no mesmo índice; um save velho aberto em toda etapa |
| **As regras globais dos zumbis** | a arena trava os chefes do mapa todo ou vira fábrica de troféus | a marca "do lugar" e a zona segura com recorte, testadas na etapa 2 e no espantalho |
| **Os imortais** | o hostil passa a ferir o Capitão, o Gus ou os moradores do bunker | a etapa 6 mexe no combate uma vez, com o "estado final" escrito antes, e um teste que tenta ferir cada um |
| **A época** | barracos de chapa na Woodcreek de antes; a fuga quebrada | uma pergunta só (`RegrasDaParteC.Ligada`); a fuga rápida testada na 8 e na 14 |
| **A memória do PC** | malha que não é destruída ao desmontar; o PC já caiu | "entrar e sair 3 vezes" em cada lugar; uma rodada por vez; nada de vídeo junto |
| **A rede nunca testada com cliente** | funciona sozinho e quebra com um amigo | a versão sobe uma vez; listas pequenas de bytes; o teste com cliente na 14, com o OK do Pedro |
| **O `enum Item` cheio** | um item novo quebra a reserva das roupas | a Parte C não cria item: Milho, Galao, Ferramenta, Municao12, Colete_Tatico, Capacete_Militar |

### Os orçamentos (cada etapa tem de caber)

A base de hoje: 75 FPS depois da entrada (13,3 ms), a tela de entrada de 13 a 14 s, o Awake de 6 a 14 s. A régua grava os
números de verdade antes de começar.

| O quê | O limite |
|---|---|
| O quadro no pior ponto de cada lugar (Alta, no PC do Pedro, no Editor) | mediana ≥ 60 FPS, p99 ≤ 33 ms, **nenhum quadro acima de 100 ms** chegando, andando dentro e saindo |
| A montagem na thread principal | até 3 ms por quadro |
| O Awake do Lakewood | **+0,3 s no máximo** na Parte C inteira |
| A tela de entrada | sem mudança |
| Os triângulos perto | fazenda 35 mil; cidadezinha 60 mil; pedreira 200 mil (com até 8 casas montadas); setor de Fort Crowley 60 mil (até 2 setores); salão da usina 80 mil |
| A silhueta de longe | até 1.000 triângulos por fazenda; até 3.000 por lugar grande |
| Os draw calls a mais | até 40 por lugar |
| As luzes de verdade | até 4 por lugar, **sem sombra** |
| Os NPCs vivos perto (o ponto de partida; a régua ajusta) | fazenda 0; cidadezinha 14; pedreira 14 (+6 na plateia); Fort Crowley 8 a 10; invasão 6 + os guardas; **30 no mundo todo** |
| Os zumbis do lugar | fazenda 8; arena 12 + o chefe; setor de Fort Crowley 40; usina 10 por sala |
| As âncoras do NavMesh | até 2 ativas por lugar; a cava e o fosso com até 12 m de fundo por nível, ou a âncora no fundo |
| A memória | +300 MB no máximo dentro do maior lugar; **+0 MB (± 50) depois de entrar e sair 3 vezes** |

### Como medir

- **A régua** (etapa 1) roda no fim de toda etapa, nos mesmos pontos e mais no lugar novo: 20 s parado e o caminho de ida e volta
  **andando** (é o que pega os picos; teleportar esconde), com a câmera junto do jogador (o Lakewood monta em volta da
  `Camera.main`). Grava a mediana, o p99 e o maior quadro, os triângulos, os batches, os NPCs, os zumbis e a memória.
- **Sempre duas vezes**, porque o custo de primeira vez do Editor some na segunda.
- **A Baixa também:** a régua troca a qualidade num passo e tira a foto no seguinte (os lugares têm de ser achados na Baixa).
- **O Profiler só depois de parar** (ler gravando já derrubou a Unity) e nada de vídeo junto.
- **Os casos que pedem tempo** (a invasão, o reforço, os dias) pelas ações do relógio do F1 e "a próxima invasão agora"; a
  invasão no papel com 20 sorteios num quadro só.
- **A comparação A/B:** a North Shore tem a medida de hoje no mesmo ponto; a refeita tem de chegar com o maior quadro menor.
- **O número final na build v18**, porque o Editor é mais lento.

## 6. O andamento

**11/12/2026, o lote 1 (as etapas 1 a 5) pronto e testado no Play, sem commit.** A base comum (os contratos, o save, a rede 44, a
aba Lugares do F1 e a régua), o perigo e o saque dos lugares, a Sullivan com o kit da fazenda, o chão dos pátios (a cava de prova
ficou a 60 m da Quarry Road, não a 40, porque a 40 a estrada passava por dentro dela) e as 8 fazendas. Os testes T1 a T5 passaram
sem erro do jogo nas rodadas finais; a rede com cliente não foi testada. O `MapaDeLakewood.asset` ganhou os 16 lotes das fazendas
pelo menu do C3 (a cópia de antes em `Trabalho-Claude\parte_c\lote1\backup_asset\`) e a cena `Lakewood.unity` ganhou o milharal.
O resumo para o Pedro, com as fotos, a régua de antes e depois e as perguntas, está em
`Trabalho-Claude\parte_c\lote1\RESUMO_PARA_O_PEDRO.md`. O que pesa: o milharal soma +600 a +940 mil triângulos (o teto era +35 mil,
o FPS não cai) e há picos isolados de 100 a 380 ms de carro perto das fazendas.

**Os lotes 2 (etapas 6 a 9) e 3 (etapas 10 a 14):** os projetos estão prontos e criticados em `Trabalho-Claude\parte_c\lote2\` e
`lote3\`. Os 9 módulos do lote 2 estão escritos em rascunho e compilam juntos numa cópia (`lote2\aplicar_tudo.py`), sem tocar em
Assets. Do lote 3, o kit do Fort Crowley e da cidade está em rascunho; os conferidores acharam medidas a acertar no projeto (os
lotes de 17 × 15 m não cabem as casas, o alambrado com 11 m de queda). O lote 3 ficou dividido em duas ondas (o forte e a cidade;
depois a arena, a usina e a feira).

**12/12/2026, o lote 2 (as etapas 6 a 9) pronto e testado no Play, sem commit.** A briga entre NPCs (as facções, o cérebro lento),
as invasões do refúgio (na vista a pé ou de perua, ou no papel com o relatório no caderno; os olheiros), a cidadela aliada da North
Shore (a portaria em degraus, a praça, as lojinhas, os pedidos, a especialidade), a serraria como a base aliada grande (antes e depois
do ataque) e a pedreira do clã por fora (o muro de T-walls, as 4 torres, o portão, os 8 guardas com o alto-falante, a fumaça preta e o
feixe de noite). A `VersaoDaRede` foi para 45. Os testes TA e TB acharam e consertaram 7 defeitos (a invasão que nunca nascia, o erro
no `Combater`, as caras que mudavam entre partidas, a invasão que não aparecia num refúgio no morro, entre outros). A régua ficou igual
à base (a mediana de 13,4 ms). O resumo para o Pedro: `Trabalho-Claude\parte_c\lote2\RESUMO_PARA_O_PEDRO.md`. A rede com cliente não
foi testada. Em 12/12 o Pedro avisou que o Gustavo saiu do projeto: as bases militares (o Fort Crowley do lote 3) são nossas.

**13 a 15/12/2026, o lote 3 (as etapas 10 a 13) em Assets, compilado fora da Unity, sem teste no Play e sem commit.** A onda 1 (o
Fort Crowley, a cidade do clã na pedreira e os moradores; a `VersaoDaRede` foi para 46) entrou em 12/12 e foi revisada (um tranco de
meio segundo nos setores do forte, consertado); o teste TC dela ficou pela metade, com a rodada 2 pronta. A onda 2 entrou em 15/12, na
ordem K3b, F13, F12, F11c e R3: a casa de força da hidrelétrica com o galão no gerador, a arena da pedreira (o chefe acorrentado, a
plateia, o gladiador, o mirante com a luneta), a feira da cidade conquistada e a régua dos pontos novos. A revisão consertou os
feirantes, que não voltavam ao começo numa partida nova. No mesmo dia saiu o conserto da água que flutuava perto da represa (bug de
antes da Parte C): o vale do Lakewood River baixava a beira do lago no colo oeste, na junção da West Shore Highway com a Dam West Road,
e deixava a água até 3,6 m no ar; o `RelevoDeLakewood` agora guarda o piso da beira dos lagos (a junção sobe de 141 m para 150,5 m). O
relevo de longe (uns 6 m abaixo do de perto) ainda deixa as beiras no ar à distância, o que pede uma etapa à parte. O que testar no
Play, em ordem e com o tempo de cada: `Trabalho-Claude\parte_c\lote3\PARA_O_PLAY.md`. Falta a etapa 14 (a regressão e a build).

**16/12/2026, o lote 3 testado no Play e a build v19, sem commit.** Os testes TC (o forte), TD1 (a cidade), TE (a usina, a arena, a
feira) e o da água acharam 20 defeitos do jogo; 18 foram consertados e testados de novo (27 arquivos `.cs`), entre eles a vala depois
das escadas da cidade, os moradores presos na escada do sobrado, o chefe do heliponto que só nascia depois de 18 mortes, a perua que
capotava no Editor a partir do segundo Play, o teto do clã passando de 14 e o galão aceito de longe (agora até 5 m do gerador). A
regressão (TF: a Parte B, a campanha, a fuga, os saves V, Vc, L1, L2 e da onda 1, a régua duas vezes com a mediana de 13,4 ms) não
achou defeito. A `VersaoDaRede` foi para 47 e saiu a build `Builds/v19.zip` (554 MB), aberta sem erro no Player.log. Ficaram para o
Pedro decidir: o rombo do alambrado de noite, os 208 mil triângulos da pedreira, o gladiador que mata o chefe acorrentado, o relevo
de longe da água e a porta da usina, que andou 10 m. O resumo com as fotos e as 22 perguntas:
`Trabalho-Claude\parte_c\lote3\RESUMO_PARA_O_PEDRO.md`. A rede com cliente não foi testada.
