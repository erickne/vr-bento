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
- Vilões: `chaser`, `patrol`, `thief` e os do cartão 61 (abaixo).

## Vilões do cartão 61

Registrados por `VillainMechanics.Register(Game.Mechanics)`. Todos têm **vida** (bolinhas vermelhas aparecem na cabeça
no primeiro golpe): pisão, barrigada ou bolha tiram um ponto; o vilão pisca, voa para trás, fica atordoado e volta um
pouco mais bravo (12% mais rápido por ponto). Só o último ponto manda para a mochila (`collect:villain` conta aí).
Vida padrão no normal: pequeno 2, normal 3, grande 4, chefão 6; fácil um a menos (nunca menos de 2), difícil um a mais.
`hp=` na fase manda. **Vale também para `chaser` e `patrol`** (pedido do dono); velocidade e caminhos deles não mudaram.

Argumentos que todos aceitam: `hp`, `speed`, `sight`, `color=RRGGBB` (variação de bioma sem classe nova) e
`size=` (1 normal, até 4): maior fica mais lento (÷√size), ganha 2 pontos de vida por "1" a mais, alcança mais longe
e pousa mais pesado; de `size=1.8` para cima faz passos que se ouvem de longe.

Movimentos que qualquer vilão (inclusive `chaser`/`patrol`) liga por argumento: `jump=1` (pula muro baixo e buraco curto),
`superjump=1` (agacha tremendo, alvo no chão, onda que empurra, fica tonto), `sprint=1` (raspa o pé, faixa no chão,
corre reto, cansa; bate na parede e fica tonto mais tempo), `shoot=mud|nut|goo|coconut|snow` (aviso, arco com alvo no
chão; `straight=1` reto; `every=` segundos). Sem esses argumentos o vilão de sempre fica igual.
Regras de justiça: ninguém entra nem atira a 3 m do ponto de volta; 2 s sem pegar depois do respawn; no máximo
2 projéteis por vilão e 8 por fase. Fácil avisa mais tempo, descansa mais e anda mais devagar.

Cada tipo tem voz própria (`voice_<tipo>_idle|warn|hit|defeat|step`): resmunga a cada 7–13 s com a criança perto,
avisa antes de atacar (o som é parte do aviso), reclama do golpe e se despede.

| Nome | O que é | Como vencer | Trecho bom | Argumentos próprios |
|---|---|---|---|---|
| `hopper` | sapo-robô verde que anda aos pulos e dá super salto | sair do alvo; pisão ou bolha, melhor tonto | campo aberto | `superjump=0` |
| `charger` | javali de lata que dispara em linha reta | pular para o lado; parede deixa tonto | corredor com pilares | `dash` (m) |
| `spitter` | planta-canhão parada que cospe lama em arco | sair do alvo; pisar na flor ou bolha | atrás de cobertura | `shoot`, `straight`, `every`, `range` |
| `monkey` | macaco no alto jogando cocos; foge aos pulos | subir até ele; bolha de longe | plataformas altas | `every` |
| `bomber` | pássaro-drone que voa e solta gosma | só a bolha (pisão não alcança) | descampado | `every` |
| `crab` | caranguejo de casco na frente | dar a volta (bolha nas costas) ou pisão | arena pequena | — |
| `mole` | toupeira que vem por baixo da terra | sair quando a terra tremer; depois pisão/bolha | chão de terra | — |
| `ghost` | fantasma de lençol: só anda se ninguém olha | olhar para ele e chegar; pisão ou bolha | noite, caverna | — |
| `twins` | grandão de duas caras que vira dois pequenos | vencer o grande e depois os dois | sala média | `small=1` |
| `roller` | tatu que vira bola e rebate nas paredes | esperar desenrolar cansado | sala murada | `roll` (m) |
| `snowman` | boneco de neve: bola deixa lenta (não tira coração) | pisão ou bolha | montanha, gelo | `every` |
| `giant` | gigante de pedra (~4 m); pisa e solta anel no chão | pular o anel; pisão quando senta; bolha sempre | campo aberto | — |
| `bigroller` | tatu gigante que rola longe | esperar cansar; bolha | sala murada grande | — |
| `tower` | pernas-de-pau alto que joga coco longe e recua | bolha, ou pisão de um lugar alto | trilha longa | `range`, `every` |
| `boss` | chefão de bioma (todos os ataques em ordem) | golpe só na janela tonta/cansada | arena | `theme` |
| `boss_frog` | rei sapo: pulos e super salto; fase 2 gosma; 3 corrida | janela depois do salto/tiro | arena `stone` | — |
| `boss_bull` | rei javali: corrida; fase 2 super salto; 3 lama | fazer bater nos pilares | arena com `pillars=4` | — |
| `boss_flower` | rainha planta: lama em arco; fase 2 tiro reto; 3 salto | esconder atrás do pilar, bater quando cansa | arena `crystal` | — |
| `boss_armadillo` | rei tatu: rola rebatendo; fase 2 nozes; 3 salto | esperar desenrolar | arena `log` | — |
| `boss_bird` | rainha pássaro: voa soltando gosma, pousa cansada | pisão ou bolha quando pousa | arena `ice` com `springs` | — |
| `arena` | anel murado da luta com chefão | vencer o chefão: abre o portão e manda `signal:<signal>` | fim de mundo, a cada ~4 fases | `style=stone|log|crystal|ice`, `radius` (9), `boss` (`boss`), `theme`, `hp`, `signal` (`boss`), `pillars` (3), `springs` (0), `heart` (1), `floor=ice|lava`, `wind=1`, `dark=1` (cartão 66) |
| **Leva 2 (cartão 66): voadores** | | | | |
| `diver` | gavião que circula alto, grita, marca o chão e mergulha | sair do alvo; com o bico preso no chão, pisão ou bolha | descampado | — |
| `flock` | fila de quatro gansos que atravessa buzinando | sair da faixa; bolha leva um ganso por vez | ponte, corredor | `lane` (m) |
| `owl` | coruja que dorme de dia; no escuro acorda e dá rasante | de dia, pisão ou bolha; de noite, desviar e bater quando pousa | noite, caverna | `dark=1` |
| `bat` | morcego pendurado no teto; cai quando a criança passa embaixo | desviar; cansado, perto do chão, pisão ou bolha | caverna | — |
| `bee` | abelha que voa em zigue-zague e pica | pisão quando ela desce; bolha | jardim, flores | — |
| `dragonfly` | libélula que paira e dá bote reto | pular de lado; cansada, bolha | lago | — |
| `gull` | gaivota que rouba uma porca e foge | bolha nela: devolve a porca | praia, porto | — |
| `vulture` | urubu que espera a criança ficar parada e solta ovo | não ficar parado; descansando no galho, bolha | deserto | — |
| `balloonist` | sapinho de balão que solta pedras de cima | estourar o balão com bolhas (cada golpe desce um pouco) | vale, abismo | `shoot` (`rock`) |
| `flyfish` | peixe que salta da água e cai debatendo | sair do alvo; debatendo no chão, pisão ou bolha | beira d'água | — |
| **Leva 2: um ou dois por bioma** | | | | |
| `magma` | bolha de lava que sobe, cospe fogo e esfria | esperar a casca cinza; quente, tudo quica | vulcão | — |
| `penguin` | pinguim que escorrega de barriga e rebate | sair do caminho; tonto no fim, pisão | gelo | — |
| `sandshark` | barbatana na areia; pula de um anel | sair do anel; fora da areia, bolha ou pisão | deserto | — |
| `stormcloud` | nuvem que marca um raio e desce gasta | sair do alvo; gasta e baixinha, pisão ou bolha | nuvens | — |
| `spider` | aranha que desce do fio e cospe teia (deixa lento) | desviar; no chão descansando, pisão ou bolha | caverna | — |
| `puffer` | baiacu que incha e empurra (sem tirar coração) | esperar murchar, depois bolha | água, praia | — |
| **Leva 2: jeitos novos de atrapalhar** | | | | |
| `knight` | cavaleiro de escudo: a frente bloqueia | fazer correr e errar; de costas, bolha ou pisão | corredor | — |
| `mimic` | parece uma porca no chão; acorda quando a criança chega | desconfiar de porca solta; acordado, fugir e bater com bolha ou pisão | perto de coletáveis | — |
| `whistler` | apita e chama dois reforços | bolha no aviso cancela o apito | sala média | `call` (`bee`) |
| `medic` | enfermeiro que cura o vilão machucado | vencer o enfermeiro primeiro | junto de outros vilões | — |
| `beaver` | castor que ergue muros de madeira no caminho | dar a volta ou pular; o muro some com ele | trilha estreita | — |
| `sumo` | lutador que bate o pé e empurra para longe | ficar longe da beira; cansado, bolha | plataforma alta | — |
| `popper` | balão de confete que incha e estoura empurrando | correr na hora do tremor; murcho, pisão | festa, cidade | — |
| `tossers` | dupla: um joga o amigo no alvo | sair do alvo; sozinho, bolha | campo aberto | — |
| `stack` | torre de três bichos que tomba na linha | sair da linha; cada golpe tira uma peça | sala média | — |
| `blower` | ventilador que sopra para trás e depois puxa | segurar firme, pular de lado; trocando, bolha | ponte, beira | — |
| **Leva 2: grandes** | | | | |
| `centipede` | centopeia de gomos que segue a cabeça | só o rabo leva golpe; cada golpe tira um gomo | campo aberto | — |
| `octopus` | polvo que bate quatro braços em sequência | sair de cada alvo; cansado, bolha | praia, arena | — |
| `golem` | golem que joga três pedras e senta | sair dos alvos; sentado, bolha ou pisão | campo aberto | — |
| `cloudwhale` | baleia de nuvem que incha e sopra | segurar contra o vento; cansada, bolha | nuvens | — |
| **Leva 2: chefões** | | | | |
| `boss_eagle` | rei águia: voa alto, mergulha e prende o bico; fase 2 ovo; 3 mais rápido | derrubado no chão é a janela | arena `stone`, `wind=1` | — |
| `boss_magma` | rei da lava: some e sobe perto, cospe 2/3/4 fogos, esfria | casca cinza é a janela | arena `floor=lava` (o chão afunda) | — |
| `boss_yeti` | iéti: neve e corrida de barriga; fase 2 super salto; 3 mais neve | caído escorregando | arena `ice`, `floor=ice` | — |
| `boss_worm` | rainha minhoca: anda sob a areia, sai do anel; fase 2 sai 2×; 3 cospe | fora da areia, cansada | arena `log` | — |
| `boss_glow` | rainha vaga-lume: apaga, acende, rasante; fase 2 faíscas; 3 dois rasantes | tonta com a própria luz | arena `crystal`, `dark=1` | — |
| `boss_storm` | rei nuvem: sopra e marca 1/2/3 raios | sem fôlego, baixinho | arena `ice`, `wind=1` | — |
| `boss_duo` | irmãos de concha: um luta, o outro descansa na concha; trocam | quem correu fica cansado | arena `stone` | — |
| `boss_robot` | robô que perde peças: braços na fase 2, esteiras na 3 | cansado depois de cada ataque | arena `stone` | — |
| `boss_slime` | rei geleca: pula e cresce a cada fase; 3 cospe gosma | tonto depois do super salto | arena `crystal` | — |

Argumentos de arena do cartão 66 (desligados por padrão): `floor=ice` deixa o chão escorregadio dentro do anel;
`floor=lava` faz um anel de lava em volta do chão firme, que encolhe a cada fase do chefão (85%, 70%, 55% do raio) e
manda de volta quem pisa nela; `wind=1` sopra rajadas de lado de tempos em tempos; `dark=1` passa `dark=1` ao chefão e
põe cogumelos que brilham na beira (a luz do jogo não escurece de verdade: os materiais não leem a luz ambiente).
Tetos: no máximo 24 vilões vivos por fase (os reforços do `whistler` respeitam isso), 2 chamadas por `whistler` e 3 muros por `beaver`.

Fases dos chefões: a cada terço da vida perdida ele ruge e ganha um ataque novo. A arena fecha o portão quando a criança
entra, chama o chefão do outro lado, põe o ponto de volta perto do portão (do lado de dentro) e mostra a vida dele em
bolinhas grandes no alto. Sem corações (`OutOfLives`) ou saindo do anel, a luta recomeça do zero na próxima entrada.
Para a fase exigir o chefão: missão com `goal: "signal:boss"` (ou o `signal=` escolhido).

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

### Elementos do cartão 60

Também registrados por `BiomeMechanics.Register` (via `ElementMechanics`), servem em qualquer tema. A peça corre ao longo do seu +z (gire com `yaw`); todo perigo avisa pelo menos 0,8 s antes com brilho, som e partícula.

| Peça | O que faz | Argumentos (padrão) |
|---|---|---|
| `bigroller` | bola gigante rola pelo trilho; ronco e sombra 1,4 s antes; esconda-se atrás das pilastras (`hide`); encostar dá respawn | `length=16` m; `r=1.2`; `speed=6`; `period=7`; `offset=0`; `hide=` (lista de z em m) |
| `droptiles` | fileira de lajotas: pisada treme `delay` s, cai e volta `respawn` s depois | `n=6`; `w=2` m; `delay=0.6`; `respawn=3` |
| `gapbridge` | ponte com corrimão de corda visível e um buraco no meio para pular | `length=10` m; `gap=2` m; `w=2` |
| `flameline` | fileira de chamas que se acendem em onda; avisam 0,9 s antes; encostar acesa dá respawn | `n=5`; `spacing=1.2` m; `on=1.5`; `off=2` s; `wave=0` s; `offset=0` |
| `torch` / `brazier` | tocha de parede / braseiro de pé, com fogo e luz; com `signal` começa apagado e acende no sinal | `signal=` |
| `gust` | rajada de lado (+x): bandeira sobe e assobia 1 s antes | `length=8`; `width=4` m; `force=3.5` m/s; `on=2`; `off=2.5`; `offset=0` |
| `sidewind` | vento de lado constante (é um `gust` com `off=0`) | os mesmos de `gust` |
| `whirlwind` | redemoinho que levanta a criança girando | `r=1.6`; `height=6` m; `rise=5` m/s; `spin=3` |
| `headwind` | túnel de vento contra: anda mais devagar e é empurrado para trás | `length=10`; `width=3`; `force=1.2`; `slow=0.6` |
| `tailwind` | túnel de vento a favor: empurra para a frente, pulos mais longos | `length=10`; `width=3`; `force=4` |
| `lever` | alavanca: botão usar puxa e publica o sinal | `signal=` |
| `gate` | grade que desce no chão quando chega o sinal; `hold=1` fecha em `<sinal>:off` | `w=3`; `signal=porta`; `hold=0` |
| `crank` | manivela: segurar usar enche 5 luzes e publica o sinal | `signal=`; `seconds=2` |
| `button` | botão grande de chão: apertado pela criança ou por uma caixa; publica `<sinal>` e `<sinal>:off` | `signal=` |
| `pushcrate` | caixa que anda 2 m para longe a cada usar, se houver chão livre | — |
| `gong` | gongo: usar toca e publica o sinal | `signal=gong` |
| `spitter` | canhão: usar carrega, usar de novo dispara; o acerto publica o sinal | `aim=0,0,10` (dx,dy,dz em m); `signal=` |
| `waterwheel` / `windmill` | roda d'água / moinho com plataformas que sobem e levam a criança; com `signal` espera o sinal | `r=4` m; `rpm=3`; `n=4`; `signal=` |
| `lantern` | lampião: usar acende e faz aparecer degraus de pedra, um a um | `n=4`; `step=2.5` m; `rise=0.5` m; `signal=` |

Todos os objetos de mexer valem como "signal:<nome>" numa missão. O teste de alcance vê `gapbridge`, `droptiles` e `lantern` como pontes,
`waterwheel` e `windmill` como subida até `2r`, e `whirlwind` como `spring` de `height`.

Como o teste de alcance enxerga cada uma: `lava` é chão que não se pisa; `lilypad` e `crumble` valem como `deck`;
`cloudbounce`, `geyser` e `updraft` valem como `spring` (leva até `height` menos meio metro); `vinewall` como `ladder`; `drift` como `platform`.
Ponha sempre uma volta sem a peça perigosa à vista, ou um checkpoint antes dela: ninguém "morre", mas voltar cansa.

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
