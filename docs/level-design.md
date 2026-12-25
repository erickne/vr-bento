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
| `arena` | anel murado da luta com chefão | vencer o chefão: abre o portão e manda `signal:<signal>` | fim de mundo, a cada ~4 fases | `style=stone|log|crystal|ice|room`, `radius` (9), `boss` (`boss`), `theme`, `hp`, `signal` (`boss`), `pillars` (3), `springs` (0), `heart` (1), `floor=ice|lava`, `wind=1`, `dark=1` (cartão 66) |
| **Leva 2 (cartão 66): voadores** | | | | |
| `diver` | gavião que circula alto, grita, marca o chão e mergulha | sair do alvo; com o bico preso no chão, pisão ou bolha | descampado | — |
| `geese` | fila de quatro gansos que atravessa buzinando | sair da faixa; bolha leva um ganso por vez | ponte, corredor | `lane` (m) |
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
| **Cartão 71** | | | | |
| `pickpocket` | macaquinho roxo: chega de mansinho, mostra o ícone do item da mão e dá o "!", depois um bote; leva o item por ~6 s (a mão fica com a bolha) e foge | qualquer golpe (bolha, pisão, arma) faz devolver; nunca leva a bolha | fase com `items` | `hold` (s, padrão 6) |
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

Armas, rasteira e dança nos vilões (cartão 71). Todo vilão (os de `Baddie`, `patrol`/`chaser` e `thief`) entende as
armas do cinto: o bumerangue tira 1 vida, mas no último ponto só atordoa (a mochila é sempre da bolha ou do pisão); o gelo
congela num bloco que é degrau, sem tirar vida; a tinta deixa perdido; o sopro empurra (quem cai da plataforma volta
para casa tonto) e para o vento do `blower`; o ímã arranca casco/escudo por uns segundos (`crab`, `knight`, `roller`:
aí bolha e pisão valem de qualquer lado), puxa a porca da `gull` e o item do `pickpocket`, e nos outros só atordoa.
Os chefões só sentem arma na janela de fraqueza e no máximo uma por janela (1 vida, nunca pula fase); fora dela, só a
fumacinha. A rasteira (`slide`) derruba por 1,6 s os vilões pequenos perto e no chão, sem tirar vida; os grandes nem
sentem. Mergulho e barrigada que caem em cima da cabeça já contam como pisão. Dançando perto (4 m), o vilão comum para
e olha, por no máximo 6 s seguidos; o chefão não liga. A tabela de forte e fraco por tipo está em
`docs/guia-de-criacao.md` ("Itens do cinto").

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
| `pushcrate` | caixa que anda 2 m para longe quando a criança anda contra ela (ou aperta usar perto), se houver chão livre | — |
| `gong` | gongo: usar toca e publica o sinal | `signal=gong` |
| `spitter` | canhão: usar carrega, usar de novo dispara; o acerto publica o sinal | `aim=0,0,10` (dx,dy,dz em m); `signal=` |
| `waterwheel` / `windmill` | roda d'água / moinho com plataformas que sobem e levam a criança; com `signal` espera o sinal | `r=4` m; `rpm=3`; `n=4`; `signal=` |
| `lantern` | lampião: usar acende e faz aparecer degraus de pedra, um a um | `n=4`; `step=2.5` m; `rise=0.5` m; `signal=` |

Todos os objetos de mexer valem como "signal:<nome>" numa missão. O teste de alcance vê `gapbridge`, `droptiles` e `lantern` como pontes,
`waterwheel` e `windmill` como subida até `2r`, e `whirlwind` como `spring` de `height`.

Como o teste de alcance enxerga cada uma: `lava` é chão que não se pisa; `lilypad` e `crumble` valem como `deck`;
`cloudbounce`, `geyser` e `updraft` valem como `spring` (leva até `height` menos meio metro); `vinewall` como `ladder`; `drift` como `platform`.
Ponha sempre uma volta sem a peça perigosa à vista, ou um checkpoint antes dela: ninguém "morre", mas voltar cansa.

### Enfeites e ambiente (cartão 60)

O cenário põe sozinho enfeites sem colisor fora dos caminhos e longe das peças (`DecorProps.For(tema)`), em três grupos:
moitas pequenas (8 por 100 células), peças médias (5 por 100) e marcos grandes vistos de longe (2 a 6 por fase:
ruína, arco, estátua grande, tronco gigante caído, placa de figuras, torre, totem). Doces, Marte e Lua têm os seus
(pirulito, bengala, cupcake, rosquinha; antena, jipe, domo; bandeira, módulo de pouso, antena parabólica).
Nada disso muda a fase: as mesmas sementes, as mesmas posições de árvore e nuvem.

O ambiente (`Ambient`) junta ao tema partículas que seguem a câmera, com teto por camada (metade no óculos):
pássaros no céu e sombra de nuvem no chão (floresta, lago, montanha), chuva com respingos (pântano),
vaga-lumes na caverna, ondinhas no lago, poeira no deserto, além das folhas, neve, brasas e cinzas que já existiam.

## Construções grandes, cavernas e zonas de clima

Registradas por `CastleMechanics` (`Mechanics/Castle/`), achado sozinho como os outros pacotes. Ponha o nome em `mechanics`
no `story.json`. Tudo fica com a entrada em **-z** (gire com `yaw` no nível). Medidas em metros, a partir do ponto da peça.
Todas montam por código, com colisores de caixa baratos; o que fica por cima da criança (tetos, andares de cima)
achata devagar quando ela entra, e a parede entre a câmera e ela também (só na terceira pessoa).

| Peça | O que é | Argumentos (padrão) | Ocupa |
|---|---|---|---|
| `castle` | castelo pronto: 4 torres nos cantos, muralhas com passarela, portão com grade, fosso com ponte levadiça, alavanca do lado de fora, pátio. `medium` ganha salão com sacada e estante secreta, elevador e escada na muralha; `large` ganha 2 torres do meio, torre de menagem quadrada de 5 andares, masmorra embaixo do salão e telhado andável | `size=small\|medium\|large`; `look=light\|dark\|wood\|ice\|sand` (gelo põe cone nas torres); `signal=gate`; `spires=0` | small 35 x 43 (x -17..17, z -26..17); medium 42 x 47; large 52 x 57; torres de 3 andares (10,5 m), 4 no grande |
| `castletower` | torre redonda ou quadrada, cada andar andável, escada em caracol (ou escadas de mão), janelas, porta, ameias e bandeira, ou cone | `floors=3` (2 a 5); `shape=round\|square`; `roof=flat\|cone`; `climb=stairs\|ladder`; `door=s` (rumo ou graus); `exits=w2,s2` (portas nos andares); `flag=1`; `look` | 8,2 de diâmetro; 3,5 por andar |
| `castlewall` | muralha com passarela, ameias por fora e mureta por dentro | `length=12`; `h=7`; `access=none\|stairs\|ladder` (subida pelo lado de dentro, +z); `gaps=x,x` (vãos na mureta de dentro); `look` | length x 3,4 |
| `castlegate` | portão na muralha com grade que sobe pelo sinal; bastiões com tochas | `length=8`; `h=7`; `signal=gate`; `open=0`; `moat=0` (põe a ponte e o fosso na frente); `bridge`; `moatlen=14` | length x 3,4 (+ 6,6 de ponte) |
| `drawbridge` | ponte levadiça que desce pelo sinal, com correntes; com `moat=1`, fosso de água (cair na água volta ao ponto seguro) | `len=6.6`; `w=3.6`; `signal`; `open=0`; `moat=0`; `moatlen=14`; `look=wood` | w x len, para -z |
| `castlelever` | alavanca: encostar puxa e publica `Signal` | `signal=gate`; `once=0` | 1 x 1 |
| `lift` | elevador de plataforma com corda, roda e contrapeso: sobe quando a criança fica 0,7 s em cima e chama de qualquer andar | `h=7`; `w=2.4`; `d=2.4`; `look=wood` | w x d; entra-se embaixo por +z e sai-se em cima por -z |
| `secretdoor` | pedaço de parede que desliza para o lado quando a criança encosta (ou pelo sinal) | `w=1.8`; `h=2.8`; `span=6` (parede em volta); `signal`; `touch=1` | span x 0,5; passa-se de -z para +z |
| `bookcase` | estante de livros que gira (passagem secreta) | os do `secretdoor` | idem |
| `balcony` | sacada com corrimão e vaso | `h=3.5`; `w=3`; `d=1.6` | w x d para +z |
| `castleroof` | casinha com telhado andável, chaminé com fumaça e escada de mão | `w`, `d`, `h`; `ladder=1`; `base=1` | w x d |
| `courtyard` | pátio: poço com balde, feno, barris, barraca listrada, boneco de treino, estandartes | `w=20`; `d=20` | w x d |
| `hall` | salão de 2 andares: mezanino em U, colunas, escada larga, lustre de velas, lareira, mesa; opcional sacada, sala secreta atrás de estante, buraco de escada para a masmorra, telhado andável | `w=16`; `d=12`; `base=0` (altura do chão); `roof=gable\|walk`; `balcony=0`; `secret=0`; `stairdown=0` | 16 x 12 x 7 (+4,4 da sala secreta em -x) |
| `dungeon` | masmorra: escada descendo, corredor com tochas e correntes, 6 celas com grade que sobe pelo sinal ou pela alavanca do fundo; clima de caverna dentro | `w=16`; `d=12`; `roof=1` (praça por cima); `access=stairs` (escada por fora, no sul); `signal=cells`; `mood=cave` | 16 x 12 x 3,5 |
| `lighthouse` | farol listrado com escada em caracol, galeria e lanterna que gira e brilha | os da `castletower` (`floors` até 6) | 8,2 de diâmetro (+4 de chão em volta) |
| `mill` | moinho de madeira com telhado de cone e pás que giram do lado da porta | os da `castletower`; `speed=35` (graus/s) | 8,2 de diâmetro; pás 5,2 m na frente |
| `pyramid` | pirâmide de degraus: escadas em zigue-zague até o templo do alto; dentro, corredor, câmara do sarcófago e sala escondida atrás de parede falsa; clima de tumba | `size=small\|medium\|large` (3, 4 ou 5 degraus); `look=sand`; `mood=cave` | 18, 22 ou 26 de lado; 3,5 por degrau |
| `ship` | navio pirata (ou naufrágio): prancha a bombordo, convés, alçapão para o porão (com porta de carga), tombadilho com timão, cabine com baú, mastros com velas e cesto da gávea | `size=small\|medium\|large` (18, 22, 26 de comprimento); `wreck=0`; `look=wood` | 7 x comprimento (+5,5 de prancha em -x); convés a 3, cesto a 10 |
| `treevillage` | vila nas árvores: plataformas de 6 x 6 em alturas diferentes, casinhas, escadas de mão do chão, pontes de tábua com corda | `size=small\|medium\|large` (3, 4 ou 6 árvores); `look=jungle` | small 26 x 9; medium 35 x 10; large 26 x 19 (fora as plataformas); alturas 4 a 9 |
| `mine` | mina: morro com boca, trilhos com carrinho que vai e volta levando a criança, escoras, lanternas, pepitas, elevador e escada até a galeria com o baú; torre de roldana do lado de fora | `size=small\|medium\|large` (fundo 16, 20, 26); `look=rock` | 14 x fundo (+8 de pátio em -z) |
| `factory` | fábrica de robôs: esteiras que levam a criança, engrenagens, braços de robô, escada e passarela em U a 4,5 m, elevador de carga, robô gigante; clima de oficina quente | `size=small\|medium\|large` (14 x 12, 18 x 14, 24 x 18); `look=metal`; `mood=volcano` | o tamanho + 3 de chão em volta; 8 de altura |
| `cave` | caverna pronta, feita de `cavepart`: boca, corredor, salão e salão de cristais (small); + lago subterrâneo (medium); + chaminé que sai lá no alto (large) | `size=small\|medium\|large`; `look=rock` | small x -6..24, z 0..28; medium x -26..24; large até z 41 (chaminé de 12 m) |
| `cavepart` | um pedaço de caverna com teto que some por dentro e vãos de 3,2 x 3,4 no meio dos lados pedidos | `kind=mouth\|chamber\|tunnel\|lake\|crystal\|chimney\|plain`; `w`, `d`, `h`; `open=s` (lados com vão: `n,e,s,w`); `mood=cave`; `music` | w x d (padrões: túnel 4,2 x 8; lago 14 x 14; salão 12 x 12; chaminé 7 x 7) |
| `mood` | zona de clima: caixa invisível; com a criança dentro, o visual vira o de outro tema em 1 s e a música e o ambiente trocam; volta ao sair; zonas dentro de zonas: vale a de dentro | `theme=cave`; `w=10`; `h=5`; `d=10` (base em y=0 da peça); `dark` (0 a 1; padrão do tema); `music` (tema da música; `none` mantém); `ambience` (`none` mantém) | w x d x h |

**Sinais.** O castelo abre a grade e baixa a ponte com o `signal` dele (padrão `castlegate`); a alavanca do lado de fora publica
esse sinal, e qualquer peça que publica `Signal` serve (`plate`, `castlelever`, o botão pesado). As celas da masmorra abrem com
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

### Desafios do cartão 67

Em `Assets/Bento/Mechanics/Challenges/`, registrados sozinhos por `ChallengeMechanics` (um `IMechanicPack`). Servem em qualquer
tema. A peça corre ao longo do seu +z a partir da origem (gire com `yaw`); a criança entra pelo lado `z<0`. Todo perigo avisa
antes (pisca branco ou laranja, faz tique-taque, chia ou ronca) e o que custa coração tem a área marcada no chão.
O que cai do céu ou balança tem sombra. Sobre o vão, cair 3 m abaixo da borda volta à última beira (um coração).
Foto de todas: `docs/img/desafios/sheet-desafios.jpg`.

| Peça | O que faz | Argumentos (padrão) |
|---|---|---|
| `swaybridge` | ponte pênsil: afunda e balança onde a criança pisa, range | `length=10`; `w=1.6`; `sway=0.2` m |
| `plankrun` | tábuas que caem uma a uma depois que se pisa na primeira; cada uma treme e range 1 s antes; voltam depois | `n=8`; `w=1.8`; `pace=0.9` s por tábua |
| `spinbridge` | viga sobre um pilar que gira 90° (fecha a passagem); lâmpadas verdes, piscam amarelo com tique antes | `length=8`; `w=1.8`; `open=4`; `closed=3` s; `offset` |
| `buttonbridge` | botão no chão 1,2 m antes; pisar faz as tábuas brotarem; some `stay` s depois, piscando, nunca debaixo da criança | `length=8`; `w=1.8`; `stay=10` s |
| `icebridge` | blocos de gelo derretem só com a criança parada em cima (estalo na metade); andando, nenhum cai; voltam a congelar | `length=8`; `w=1.8`; `melt=2.5` s |
| `crankbridge` | ponte levadiça em pé; segurar usar na manivela baixa aos poucos (catraca); `signal` baixa sozinha | `length=8`; `w=2`; `seconds=2.5`; `signal=` |
| `rainbow` | arco-íris que fica `on` s, pisca 1,5 s com tique, some `off` s e volta | `length=8`; `w=1.8`; `arc=0.8` m; `on=5`; `off=2.5`; `offset` |
| `logroll` | tronco que rola e empurra para o lado; com `flip` troca de lado, parando antes | `length=8`; `r=0.6`; `push=1` m/s; `flip=0` s |
| `pillars` | pilares de alturas diferentes (degrau ≤ 1 m) | `n=6`; `gap=2.2`; `rise=0.6`; `heights=` (lista em m) |
| `blinkpads` | plataformas pares e ímpares se revezam, sempre com um momento em que as duas estão lá; piscam antes | `n=6`; `gap=2.4`; `beat=6` s (ciclo); `overlap=1.2` s; `offset` |
| `spinpads` | carrossel de discos em volta de um mastro | `n=4`; `r=2.4`; `speed=30` °/s |
| `liftpads` | plataformas que sobem e descem em contratempo, com paradas em cima e embaixo | `n=4`; `gap=2.2`; `h=2`; `period=5` s |
| `conveyor` | esteira (negativo = contra) | `length=8`; `w=1.8`; `speed=2` m/s |
| `trampolines` | camas elásticas que jogam até a próxima | `n=4`; `gap=3` (até 3,2) m; `height=3` m; segurar para a frente leva à próxima, solto pula no lugar |
| `pendulums` | tábuas penduradas balançando de lado, vizinhas em contratempo | `n=3`; `gap=2.4`; `swing=30` °; `chain=4` m |
| `hammers` | marretas de brinquedo batem na faixa vermelha; tremem, piscam e fazem tique 1 s antes; ficam `up` s erguidas | `n=3`; `gap=3`; `w=2.4`; `up=2.5` s |
| `sawrun` | serrinhas de espuma correm de lado num trilho à vista; param `rest` s em cada ponta e piscam antes de sair | `n=3`; `gap=2.5`; `w=3`; `speed=2`; `rest=1.6` |
| `songblocks` | blocos-nota existem só enquanto a caixinha de música toca; piscam no fim; o bloco sob a criança espera | `n=5`; `gap=2.3`; `rise=0.4`; `play=6`; `rest=2.5` |
| `autostairs` | escada rolante que desce; andando se sobe, parada se desce | `h=2`; `length=6`; `w=1.8`; `speed=1.2` m/s |
| `lavariver` | rio de lava com pedras-jangada (faixas em sentidos opostos) | `lanes=3`; `span=10`; `drift=1.2` m/s |
| `lavatide` | maré de lava cobre as pedras baixas; ronca e borbulha 2 s antes; ilhas altas sempre seguras | `n=4`; `gap=2`; `w=3`; `low=5`; `high=3` s |
| `lavafall` | cascata de lava atravessando o caminho; pinga e chia antes de cair | `w=3`; `on=3`; `off=3` s; `offset` |
| `lavahop` | bolhas de lava pulam de um poço ao outro por cima do caminho; anel no chão acende 1 s antes | `n=2`; `gap=2.5`; `w=3`; `every=3` s |
| `hotfloor` | fileiras de ladrilho esquentam em vez (morno → quente → frio); a outra fileira é segura | `n=6`; `w=3`; `warm=1.5`; `hot=1.5` s |
| `chasm` | abismo com pedras de pisar (vão ≤ 1,7 m) | `span=7`; `w=4`; `stones=` |
| `narrowpath` | viga estreita em zigue-zague sobre o vazio, bolinhas-guia | `length=8`; `w=0.7`; `zig=1.2`; `turns=3` |
| `ghostbridge` | ponte invisível que aparece perto da criança com poeirinha | `length=8`; `w=1.6`; `reveal=3` m |
| `chainlift` | elevador de correntes com grade, espera embaixo e em cima | `h=6`; `seconds=4`; `wait=3` |
| `cablecar` | bondinho entre duas estações | `dz=14`; `dy=3`; `seconds=6`; `wait=3` |
| `birdline` | passarões em fila: as costas são plataforma, sobem e descem, cantam | `n=4`; `gap=2.6`; `rise=0.3`; `bob=0.4` |
| `flock` | bando de passarinhos cruza o caminho e empurra de lado (não machuca); pia e faz sombra antes | `span=10`; `depth=2`; `every=5`; `push=1.5` m |
| `balloons` | usar agarra o cacho e sobe até a plataforma lá em cima; pular solta | `h=4`; `dz=4`; `seconds=3` |
| `soapbubbles` | bolha gigante prende quem encosta, anda para a frente e estoura depois de tremer; pular estoura | `drift=1.5`; `life=5`; `every=6` s |
| `leafride` | folhas gigantes planam do começo ao fim e voltam | `n=4`; `length=12`; `speed=1.3`; `rise=0` |
| `airship` | dirigível com convés e grade, do píer até o destino em arco | `dx=0`; `dy=2`; `dz=14`; `arc=2`; `seconds=8`; `wait=3` |
| `floatrocks` | ilhotas flutuantes em escada (degrau ≤ 1 m), balançando | `n=5`; `gap=2.6`; `rise=0.6` |
| `voidwind` | passarela sobre o vazio com `gust` de lado; atravessa na pausa | `length=10`; `w=1.6`; `force=2`; `on=1.5`; `off=3` |
| `gustcorridor` | `headwind` com blocos para pular e pilares para contornar | `length=12`; `w=3`; `force=1.2` |
| `windferry` | duas ilhas com vão longo e `tailwind` por cima que estica o pulo | `gap=4.5`; `force=4`; `rise=0` |
| `vortexlift` | `whirlwind` num pátio com ilha alta à frente; `ramp=0` tira a rampa de volta | `height=6`; `r=1.6`; `ramp=1` |

O teste de alcance lê de `ChallengeReach.Link` o começo e o fim de cada desafio (como ponte), e de `ChallengeReach.Hazard`
o chão de lava de `lavariver` e `lavatide`. Quem cria um desafio novo declara os dois ali.

### Salas amarelas: a fase escondida (cartão 104)

A fase `oculta` não está no `story.json`: não aparece no mapa nem conta na jornada. Entra-se por uma passagem
escondida numa fase de fora e sai-se pela porta de saída, que devolve a criança ao mesmo lugar. Depois de achada
(`secret:oculta` no inventário), o mapa mostra uma porta amarela, sem número, que leva direto. O tema `oculta`
mora em `Resources/Stories/nave-do-bipe/themes.json`; as peças, em `Mechanics/Oculta`.

| Peça | O que é | Argumentos (padrão) | Tamanho |
|---|---|---|---|
| `owall` | célula de parede amarela de 4 m; as vizinhas viram uma parede só, com rodapé, e um teto cobre a fase toda | `pillar=0` (pilar fino solto) | 1 célula |
| `olight` | painel de luz no teto | `flicker=0` (pisca); `off=0` (queimada); `signal` (nasce apagada e acende pelo sinal) | 1 célula |
| `odoor` | porta num vão de uma célula; abre pelo sinal | `signal`; `yaw=0` (90 para parede norte-sul) | 1 célula |
| `oswitch` | interruptor gigante: chegar perto vira (uma vez) e publica `Signal` | `signal` | 1 x 1 |
| `oprop` | móvel ou enfeite: `desk`, `shelf`, `cabinet` (seguram a criança), `plant`, `cooler`, `vent`, `arrow` | `kind=desk`; `h=2` (estante); `yaw` | até 2 x 1 |
| `opool` | piscina rasa de azulejo com ilha e boia; a água não faz nada | `w=16`; `d=10` | w x d |
| `oentrance` | a passagem escondida: laje sem colisor encostada na parede, com lâmpada fria que zumbe, e que pisca amarela; andar para dentro dela leva à fase `oculta` | `color` (cor da pedra); olha para +z | 2,2 x 0,2 |
| `oexit` | porta de saída acesa; andar para dentro dela volta para a fase de fora (ou para o mapa) | olha para +z | 2 x 0,2 |

O chefão é o `boss_shadow`, a sombra grande, numa `arena` com `boss=boss_shadow;style=room;fires=0;pillars=0;bar=3.4;barscale=0.5` (`style=room` faz
a arena virar uma sala redonda de papel de parede com carpete, `fires=0` tira os braseiros, `bar` e `barscale` baixam e
encolhem a vida grande para caber embaixo do teto de 4 m). Ela ronda no escuro, incha (aviso) e dá um bote devagar; em
volta do meio da arena nascem três placas de pisar, e cada uma acende por 9 s o painel do teto em cima dela. Com
painéis bastantes acesos ao mesmo tempo (1 na fase 1, 2 na fase 2, 3 na fase 3) ela tapa os olhos, tonta: é a janela.
Na fase 3 dá dois botes seguidos. O prêmio é um `secret` com `signal=boss`: só aparece quando ela é vencida.
A missão `signal:boss` vem primeiro na lista, porque sinal só conta na missão da vez.

A sombra tímida é um `creature` com `species=sombra;behavior=shadow`: fica parada e encolhida enquanto a criança
olha para ela, vem atrás quando não olha, para a uns passos e nunca encosta. Vai para a bolha e para o cercadinho
como os outros bichos, e só então ganha página no álbum.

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

## As fases 36 a 47 (cartão 64B)

Ficam no fim do `story.json`, depois das 35 de antes (ids, ordem e missões das antigas não mudaram). Mapas de 90 a
100 colunas por 56 fileiras, 58 a 93 peças, 7 a 10 missões. Cada fase é uma sequência de áreas ligadas por desafios
de travessia do cartão 67, com bandeira antes de cada um; o lugar grande para explorar é sempre opcional e a
engrenagem das missões fica do lado de fora dele. Os scripts estão em `tools/levels/<fase>.py` e usam
`tools/levels/kit64b.py`; `python3 tools/levels/check64b.py` confere as doze sem Unity (formato, nomes, argumentos
que o código lê, buraco, degrau, alcance na ordem das missões e as 35 antigas intactas).

| # | Id | Tema | Lugar grande | Travessias | Destaques |
|---|---|---|---|---|---|
| 36 | `floresta-6` | forest | vila nas árvores, gruta | ponte pênsil, tábuas que caem, pêndulos, ponte que gira | abelhas, castor, macaquinho que pega o item |
| 37 | `deserto-4` | desert | pirâmide grande | abismo, chão que esquenta, bondinho | tubarão de areia, cavaleiro, urubu, vento de areia |
| 38 | `lago-6` | lake | navio, farol | tronco que rola, passarões, folhas no vento | gaivota ladra, peixe voador, polvo, névoa da noite |
| 39 | `gelo-4` | ice | castelo de gelo médio | ponte que derrete, plataformas que sobem | **chefão iéti** (arena de gelo, chão de gelo) |
| 40 | `pantano-4` | swamp | moinho | vitórias-régias, blocos que cantam, bolhas de sabão | aranha, centopeia, baú que morde, médico, apitador |
| 41 | `nuvens-4` | clouds | — (céu aberto) | arco-íris, pedras flutuantes, dirigível, redemoinho | baleia das nuvens, balão bravo, nuvem de raio, falcão |
| 42 | `montanha-6` | mountain | mina | caminho estreito, plataformas que piscam, ponte invisível | golem, gigante, lutador, nevasca |
| 43 | `caverna-6` | cave | caverna grande | ponte de botão, carrossel, ponte de manivela | **chefão vaga-lume** (arena de cristal escura), corujas |
| 44 | `floresta-7` | night | castelo escuro médio | marretas, pilares, túnel de vento | fantasma, torre de robôs, palhaço-balão, encapuzado |
| 45 | `lago-7` | lake | naufrágio grande, gruta do mar | camas elásticas, balões, vento de lado | gansos, grandão de duas caras, pôr do sol |
| 46 | `deserto-5` | desert | fábrica grande | esteira, serrinhas, escada rolante | cavaleiro, palhaço-balão, arremessadores |
| 47 | `vulcao-4` | volcano | masmorra | rio de lava, maré de lava, cascata, bolhas que pulam | **rei da lava** (chão de lava, vida 9); a nave decola e vem o fim |

Truques que os testes pedem, usados nessas fases:
- A altura 9 conta como chão para a criança, mas não para o teste de buraco nem para o de degrau. Por isso as beiras
  das travessias ficam na altura 9: o vão largo entre duas beiras 9 passa no teste.
- Um mapa sem `#` e sem letra (alturas 10 ou mais) é lido pelo teste de alcance no formato antigo, em que 9 é parede.
  Toda fase nova tem pelo menos um trecho na altura 10 ou mais.
- Canais de água funda são água rasa `~` com um `hazard` por cima; a beira das ilhas sobe direto da água (dois
  degraus), então só a travessia leva adiante.
- Desafios de chão (marretas, serrinhas, cascata e bolhas de lava, rio e maré de lava) não fazem piso próprio: ficam
  numa passarela de terra; os que fazem piso (esteira, escada rolante, túnel de vento, chão que esquenta, pilares,
  camas elásticas) podem ficar sobre o vazio.
