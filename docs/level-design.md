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
- Estruturas: `deck`, `house`, `tunnel`, `ladder`.
- Arvorismo: `zipline`, `ropebridge`, `stumps`, `swing`.
- Bichos: `creature`, `pen`. Espécies por mundo: floresta `bunny`, `fox`, `squirrel`, `hedgehog`; caverna `frog`, `bat`, `mole`; lago `bird`, `duck`, `turtle`; montanha `goat`, `penguin`.
- Itens: `powerup`, `ability`, `workshop`, `secret`.
- Noite: `campfire`, `wood` (um `collectible` com `kind=wood`), `hider`, `hooded`, `saucer`.
- Vilões: `chaser`, `patrol`, `thief`.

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
