# Como desenhar uma fase

Quem joga tem 6 anos e não lê. A fase precisa se explicar sozinha: a seta amarela do guia aponta o próximo passo, a lista de tarefas mostra os ícones, e o Bipe fala. Nada de texto para a criança.

## Formato

Um arquivo `Assets/Bento/Resources/Stories/nave-do-bipe/levels/<id>.json` com os campos de `Core/Level/LevelDef.cs`. As fases são geradas por um roteiro Python em `tools/levels/<id com _>.py`, com `tools/levels/levelkit.py`; não edite o JSON à mão.

- `height`: uma linha de texto por fileira, todas do mesmo tamanho. A fileira 0 é o norte. Cada célula tem 2 m; cada degrau, 1 m.
  - `0` a `9` e `a` a `z` (10 a 35): altura do chão em degraus.
  - `.` buraco (cair volta ao último ponto seguro). `~` água rasa na altura 0.
  - `#` parede, sempre mais alta que o chão mais alto. Use pouco: céu aberto é melhor que corredor.
- `things`: mesma grade. `S` é onde a criança nasce. Cada letra da `legend` põe uma peça no chão daquela célula.
- `legend`: `{ "key": "n", "type": "nut", "args": "amount=1" }`. A chave tem um caractere só.
- `entities`: peças fora da grade, em metros (`x`, `y`, `z`, `yaw`). O centro da célula (fileira `r`, coluna `c`) fica em `x = (c - (colunas - 1) / 2) * 2`, `z = ((fileiras - 1) / 2 - r) * 2`, `y = altura`.
- `missions`: lista em ordem. Cada passo tem `goal`, `count` e `icon`.
  - Metas: `collect:<tipo>`, `checkpoint:*`, `deliver:<espécie ou *>`, `bubble:<espécie>`, `zone:<id>`, `signal:<nome>`, `ability:<nome>`.
  - Ícones: `nut`, `gear`, `flag`, `paw`, `bubble`, `jump`, `star` e os outros de `Core/Hud/Icons.cs`.
- `theme`: `forest`, `cave`, `lake`, `mountain`, `night`, `playground`.

## Tamanho e ritmo

- Fase normal: perto de 60 x 40 células. Fase longa (a última de cada mundo e a Noite na Floresta): até 80 x 50.
- De 8 a 12 missões. A primeira sempre é fácil e fica à vista de onde a criança nasce.
- Alterne os trechos: andar e juntar, subir (parkour), explorar um lugar fechado, capturar bichos, fugir de um vilão.
- Um `checkpoint` antes de cada trecho difícil e no começo de cada trecho alto. Cair nunca custa mais de 20 segundos de caminho.
- A última missão leva de volta à nave: junta as engrenagens e entra na `zone` dela.
- Borda do mapa: buraco (`.`) ou água, com o chão terminando em penhasco. Parede `#` só onde a história pede (dentro de caverna, fundo de vale).

## O que toda fase tem

| Item | Regra |
|---|---|
| Altura | Pelo menos um trecho que sobe 8 degraus ou mais, com mola, escada, troncos ou plataformas |
| Lugar para explorar | Pelo menos uma `house` ou um `tunnel` com algo dentro (baú, bicho, item escondido) |
| Arvorismo | Pelo menos duas peças entre `zipline`, `ropebridge`, `stumps`, `swing`, `deck`, `ladder` |
| Itens escondidos | `secret` com `id=<item do mundo>` de `Core/Cosmetics/CosmeticCatalog.cs`, fora do caminho principal: no topo do parkour, dentro de casa ou túnel, atrás de um botão. Cada mundo tem 6 itens e cada um aparece uma vez só: um em cada uma das fases 1 a 4 e dois na fase 5 |
| Bichos | 3 ou mais, de pelo menos 2 espécies do mundo, e um `pen` |
| Porcas | O bastante para pagar a oficina do mundo com folga de 50% |

## Peças

Os argumentos de cada peça estão nos cartões em `docs/tasks/` e no topo de cada classe em `Assets/Bento/Mechanics/`.

- Básicas: `nut`, `gear`, `collectible`, `chest`, `spring`, `checkpoint`, `zone`, `hazard`, `block`, `prop`, `rocket`.
- Que se mexem: `platform`, `plate`, `bridge`.
- Movimentos: `crate`, `cracked`, `heavy`.
- Estruturas: `deck`, `house`, `tunnel`, `ladder`. Construções grandes, cavernas e zonas de clima: veja a seção própria abaixo.
- Arvorismo: `zipline`, `ropebridge`, `stumps`, `swing`.
- Bichos: `creature`, `pen`. Espécies por mundo: floresta `bunny`, `fox`, `squirrel`, `hedgehog`; caverna `frog`, `bat`, `mole`; lago `bird`, `duck`, `turtle`; montanha `goat`, `penguin`.
- Itens: `powerup`, `ability`, `workshop`, `secret`.
- Noite: `campfire`, `wood` (um `collectible` com `kind=wood`), `hider`, `hooded`, `saucer`.
- Vilões: `chaser`, `patrol`, `thief`.

## Peças dos biomas

Registradas por `BiomeMechanics.Register(Game.Mechanics)`. Temas novos: `desert`, `volcano`, `ice`, `swamp`, `clouds`.
`size=LxC` é largura x comprimento em **células** (2 m cada), com a peça no centro. Todas percebem a criança por distância; só `lava`, `icicle` e `cactus hurt=1` mandam ao ponto seguro.

| Peça | Bioma | O que faz | Argumentos (padrão) |
|---|---|---|---|
| `quicksand` | deserto | areia movediça: 40% da velocidade e pulo baixo; sai andando | `size=2x2` |
| `cactus` | deserto | empurra para trás com um pulinho; com `hurt=1` dá respawn | `hurt=0` |
| `sandwind` | deserto | corredor de vento que empurra de lado em rajadas, com grãos voando | `dir=1,0` (x,z no mundo); `length=8`; `force=3` m/s; `on=2`; `off=2` s; `offset=0` s |
| `lava` | vulcão | poça ou rio que borbulha; encostar dá respawn (pular por cima livra) | `size=2x2` |
| `geyser` | vulcão | a cada `period` liga um jato por `on` s que lança como mola; avisa 1 s antes com tremor e som | `height=7` m; `period=5`; `on=1.6`; `offset=0` |
| `crumble` | vulcão | plataforma de pedra: treme e cai `delay` s depois de pisada e volta depois de `respawn` s | `w=2.5`; `d=2.5`; `delay=1`; `respawn=4` |
| `ice` | geleira | gelo: a criança escorrega (acelera e freia devagar) | `size=2x2` |
| `icicle` | geleira | estalactite: treme 0,8 s quando a criança passa embaixo, cai, dá respawn se acertar, renasce em 3 s | `h=3` m (altura da raiz) |
| `snowball` | geleira | bola que rola indo e voltando; empurra de lado sem machucar; pular em cima quica | `path=8,0` (dx,dz em m); `r=0.8`; `speed=3` |
| `mud` | pântano | lama: 55% da velocidade, borbulha | `size=2x2` |
| `lilypad` | pântano | folha na água que afunda enquanto pisada e sobe depois; serve de ponte | `sink=3` s; `r=1.2` m |
| `vinewall` | pântano | parede de cipó que se sobe como a `ladder` (é uma `ladder` com visual de cipó) | `height=4` m; `yaw=0` |
| `cloudbounce` | nuvens | nuvem-trampolim; segurando o pulo quica 1,5x mais alto | `height=4.5` m; `radius=1.2` |
| `updraft` | nuvens | coluna de vento: sobe devagar (2,5 m/s) e, planando (precisa da habilidade), rápido (6,5 m/s) | `height=8` m; `radius=1.5` m |
| `drift` | nuvens | nuvem-plataforma que anda devagar e leva a criança (é uma `platform`) | `path=6,0,0` (dx,dy,dz em m); `seconds=6`; `wait=1.5`; `w=3`; `d=3` |

Como o teste de alcance enxerga cada uma: `lava` é chão que não se pisa; `lilypad` e `crumble` valem como `deck`;
`cloudbounce`, `geyser` e `updraft` valem como `spring` (leva até `height` menos meio metro); `vinewall` como `ladder`; `drift` como `platform`.
Ponha sempre uma volta sem a peça perigosa à vista, ou um checkpoint antes dela: ninguém "morre", mas voltar cansa.

## Construções grandes, cavernas e zonas de clima

Registradas por `CastleMechanics` (`Mechanics/Castle/`), achado sozinho como os outros pacotes. Ponha o nome em `mechanics`
no `story.json`. Tudo fica com a entrada em **-z** (gire com `yaw` no nível). Medidas em metros, a partir do ponto da peça.
Todas montam por código, com colisores de caixa baratos; o que fica por cima da criança (tetos, andares de cima)
achata devagar quando ela entra, e a parede entre a câmera e ela também (só na terceira pessoa).

| Peça | O que é | Argumentos (padrão) | Ocupa |
|---|---|---|---|
| `castle` | castelo pronto: 4 torres nos cantos, muralhas com passarela, portão com grade, fosso com ponte levadiça, alavanca do lado de fora, pátio. `medium` ganha salão com sacada e estante secreta, elevador e escada na muralha; `large` ganha 2 torres do meio, torre de menagem quadrada de 5 andares, masmorra embaixo do salão e telhado andável | `size=small\|medium\|large`; `look=light\|dark\|wood\|ice\|sand` (gelo põe cone nas torres); `signal=gate`; `spires=0` | small 35 x 43 (x -17..17, z -26..17); medium 42 x 47; large 52 x 57; torres de 3 andares (10,5 m), 4 no grande |
| `tower` | torre redonda ou quadrada, cada andar andável, escada em caracol (ou escadas de mão), janelas, porta, ameias e bandeira, ou cone | `floors=3` (2 a 5); `shape=round\|square`; `roof=flat\|cone`; `climb=stairs\|ladder`; `door=s` (rumo ou graus); `exits=w2,s2` (portas nos andares); `flag=1`; `look` | 8,2 de diâmetro; 3,5 por andar |
| `castlewall` | muralha com passarela, ameias por fora e mureta por dentro | `length=12`; `h=7`; `access=none\|stairs\|ladder` (subida pelo lado de dentro, +z); `gaps=x,x` (vãos na mureta de dentro); `look` | length x 3,4 |
| `gate` | portão na muralha com grade que sobe pelo sinal; bastiões com tochas | `length=8`; `h=7`; `signal=gate`; `open=0`; `moat=0` (põe a ponte e o fosso na frente); `bridge`; `moatlen=14` | length x 3,4 (+ 6,6 de ponte) |
| `drawbridge` | ponte levadiça que desce pelo sinal, com correntes; com `moat=1`, fosso de água (cair na água volta ao ponto seguro) | `len=6.6`; `w=3.6`; `signal`; `open=0`; `moat=0`; `moatlen=14`; `look=wood` | w x len, para -z |
| `lever` | alavanca: encostar puxa e publica `Signal` | `signal=gate`; `once=0` | 1 x 1 |
| `lift` | elevador de plataforma com corda, roda e contrapeso: sobe quando a criança fica 0,7 s em cima e chama de qualquer andar | `h=7`; `w=2.4`; `d=2.4`; `look=wood` | w x d; entra-se embaixo por +z e sai-se em cima por -z |
| `secretdoor` | pedaço de parede que desliza para o lado quando a criança encosta (ou pelo sinal) | `w=1.8`; `h=2.8`; `span=6` (parede em volta); `signal`; `touch=1` | span x 0,5; passa-se de -z para +z |
| `bookcase` | estante de livros que gira (passagem secreta) | os do `secretdoor` | idem |
| `balcony` | sacada com corrimão e vaso | `h=3.5`; `w=3`; `d=1.6` | w x d para +z |
| `castleroof` | casinha com telhado andável, chaminé com fumaça e escada de mão | `w`, `d`, `h`; `ladder=1`; `base=1` | w x d |
| `courtyard` | pátio: poço com balde, feno, barris, barraca listrada, boneco de treino, estandartes | `w=20`; `d=20` | w x d |
| `hall` | salão de 2 andares: mezanino em U, colunas, escada larga, lustre de velas, lareira, mesa; opcional sacada, sala secreta atrás de estante, buraco de escada para a masmorra, telhado andável | `w=16`; `d=12`; `base=0` (altura do chão); `roof=gable\|walk`; `balcony=0`; `secret=0`; `stairdown=0` | 16 x 12 x 7 (+4,4 da sala secreta em -x) |
| `dungeon` | masmorra: escada descendo, corredor com tochas e correntes, 6 celas com grade que sobe pelo sinal ou pela alavanca do fundo; clima de caverna dentro | `w=16`; `d=12`; `roof=1` (praça por cima); `access=stairs` (escada por fora, no sul); `signal=cells`; `mood=cave` | 16 x 12 x 3,5 |
| `lighthouse` | farol listrado com escada em caracol, galeria e lanterna que gira e brilha | os da `tower` (`floors` até 6) | 8,2 de diâmetro (+4 de chão em volta) |
| `windmill` | moinho de madeira com telhado de cone e pás que giram do lado da porta | os da `tower`; `speed=35` (graus/s) | 8,2 de diâmetro; pás 5,2 m na frente |
| `pyramid` | pirâmide de degraus: escadas em zigue-zague até o templo do alto; dentro, corredor, câmara do sarcófago e sala escondida atrás de parede falsa; clima de tumba | `size=small\|medium\|large` (3, 4 ou 5 degraus); `look=sand`; `mood=cave` | 18, 22 ou 26 de lado; 3,5 por degrau |
| `ship` | navio pirata (ou naufrágio): prancha a bombordo, convés, alçapão para o porão (com porta de carga), tombadilho com timão, cabine com baú, mastros com velas e cesto da gávea | `size=small\|medium\|large` (18, 22, 26 de comprimento); `wreck=0`; `look=wood` | 7 x comprimento (+5,5 de prancha em -x); convés a 3, cesto a 10 |
| `treevillage` | vila nas árvores: plataformas de 6 x 6 em alturas diferentes, casinhas, escadas de mão do chão, pontes de tábua com corda | `size=small\|medium\|large` (3, 4 ou 6 árvores); `look=jungle` | small 26 x 9; medium 35 x 10; large 26 x 19 (fora as plataformas); alturas 4 a 9 |
| `mine` | mina: morro com boca, trilhos com carrinho que vai e volta levando a criança, escoras, lanternas, pepitas, elevador e escada até a galeria com o baú; torre de roldana do lado de fora | `size=small\|medium\|large` (fundo 16, 20, 26); `look=rock` | 14 x fundo (+8 de pátio em -z) |
| `factory` | fábrica de robôs: esteiras que levam a criança, engrenagens, braços de robô, escada e passarela em U a 4,5 m, elevador de carga, robô gigante; clima de oficina quente | `size=small\|medium\|large` (14 x 12, 18 x 14, 24 x 18); `look=metal`; `mood=volcano` | o tamanho + 3 de chão em volta; 8 de altura |
| `cave` | caverna pronta, feita de `cavepart`: boca, corredor, salão e salão de cristais (small); + lago subterrâneo (medium); + chaminé que sai lá no alto (large) | `size=small\|medium\|large`; `look=rock` | small x -6..24, z 0..28; medium x -26..24; large até z 41 (chaminé de 12 m) |
| `cavepart` | um pedaço de caverna com teto que some por dentro e vãos de 3,2 x 3,4 no meio dos lados pedidos | `kind=mouth\|chamber\|tunnel\|lake\|crystal\|chimney\|plain`; `w`, `d`, `h`; `open=s` (lados com vão: `n,e,s,w`); `mood=cave`; `music` | w x d (padrões: túnel 4,2 x 8; lago 14 x 14; salão 12 x 12; chaminé 7 x 7) |
| `mood` | zona de clima: caixa invisível; com a criança dentro, o visual vira o de outro tema em 1 s e a música e o ambiente trocam; volta ao sair; zonas dentro de zonas: vale a de dentro | `theme=cave`; `w=10`; `h=5`; `d=10` (base em y=0 da peça); `dark` (0 a 1; padrão do tema); `music` (tema da música; `none` mantém); `ambience` (`none` mantém) | w x d x h |

**Sinais.** O castelo abre a grade e baixa a ponte com o `signal` dele (padrão `gate`); a alavanca do lado de fora publica
esse sinal, e qualquer peça que publica `Signal` serve (`plate`, `lever`, o botão pesado). As celas da masmorra abrem com
`cells`. Para uma missão "abrir o castelo", ponha um `plate signal=gate` ou deixe a alavanca. Paredes falsas e estantes abrem
por encostar; dê a elas um `signal` para abrir de longe.

**Onde pôr coletáveis.** No alto das torres (o topo plano fica em `floors x 3,5`), no mezanino e na sala secreta do salão,
nas celas da masmorra (atrás de grade: bom para "abrir e pegar"), na sala escondida da pirâmide e no templo do alto, no
cesto da gávea e na cabine do navio, nas casinhas das árvores, na galeria da mina, na passarela da fábrica, na ilha do lago
e no alto da chaminé da caverna. Ponha sempre um em lugar fácil (pátio, convés, chão) para a criança ver que tem.

**Como o teste de alcance das fases vê isso.** Ainda não vê: o `ReachabilityTests` das fases conhece só as peças da
seção "Peças". Cada construção daqui anota os próprios pisos e passagens e tem o próprio teste (`CastleLayoutTests`) que
confere o caminho de fora até o alto e de volta. Numa fase, deixe as missões pedirem coisas fora delas ou na entrada, até o
teste de alcance aprender estas peças.

## Regras que o teste confere

`tools/test.sh edit` roda `ContentLevelsTests` e `ReachabilityTests`:

- Toda fileira de `height` e de `things` tem o mesmo tamanho, e existe um `S`.
- Toda letra usada em `things` está na `legend`, e todo tipo é conhecido.
- Cada passo de cada missão dá para cumprir, na ordem, andando como a criança anda:
  - sobe 1 degrau por pulo (2 depois que o mundo entrega o pulo duplo);
  - cruza um buraco de 1 célula no mesmo nível;
  - `spring` leva a qualquer célula a até 2 de distância que esteja abaixo de `height` menos meio metro;
  - `ladder`, `stumps`, `ropebridge`, `bridge`, `platform` e `zipline` ligam a célula onde estão à célula onde terminam;
  - `deck` vale como chão na altura dele para as células vizinhas.
- O caminho das missões nunca depende de `secret`, de vilão atordoado nem de movimento que a criança ainda não ganhou.

## As 20 fases

| # | id | Mundo | Tema | O que a fase apresenta |
|---|---|---|---|---|
| 1 | `floresta-1` | Floresta | forest | Andar, pular, juntar porcas, primeira captura. Uma cabana |
| 2 | `floresta-2` | Floresta | forest | Molas, troncos e ponte de corda. Barrigada em caixas |
| 3 | `floresta-3` | Floresta | forest | Arvorismo nas copas: decks, tirolesa, escada de corda. Casa na árvore |
| 4 | `floresta-4` | Floresta | night | Noite na Floresta, fase longa: fogueira, lenha, cervo, encapuzados, alienzinhos e disco |
| 5 | `floresta-5` | Floresta | forest | Oficina do pulo duplo, ladrão de engrenagem, conserto do motor |
| 6 | `caverna-1` | Caverna | cave | Lanterna no escuro, túneis, toupeiras e morcegos |
| 7 | `caverna-2` | Caverna | cave | Botões pesados e pontes que aparecem, chão rachado |
| 8 | `caverna-3` | Caverna | cave | Plataformas que andam sobre o abismo, patrulha de vilões |
| 9 | `caverna-4` | Caverna | cave | Ruínas para explorar, arrancada por pontes que caem |
| 10 | `caverna-5` | Caverna | cave | Subida da grande chaminé: fase longa de parkour vertical |
| 11 | `lago-1` | Lago | lake | Ilhas e pontes, patos e tartarugas |
| 12 | `lago-2` | Lago | lake | Palafitas e decks sobre a água, tirolesas entre ilhas |
| 13 | `lago-3` | Lago | lake | Vila de pescadores: casas de dois andares para explorar |
| 14 | `lago-4` | Lago | lake | Invasão dos alienígenas: escalar a nave, soltar os bichos, desligar o raio |
| 15 | `lago-5` | Lago | lake | Oficina do planador, travessia longa planando entre torres |
| 16 | `montanha-1` | Montanha | mountain | Neve, cabras, primeiros penhascos |
| 17 | `montanha-2` | Montanha | mountain | Teleféricos (tirolesas longas) e pontes de corda com tábuas faltando |
| 18 | `montanha-3` | Montanha | mountain | Caverna de gelo no meio da subida, pinguins |
| 19 | `montanha-4` | Montanha | mountain | Corrida contra o rival até o mirante |
| 20 | `montanha-5` | Montanha | mountain | Cume: fase longa que usa tudo, e a nave decola |
