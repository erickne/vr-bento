# Cartão 66: três vezes mais inimigos e pelo menos 10 chefes

Pedido do dono: "pode fazer muito mais inimigos. pelo menos 3x do que está previsto e ao menos 10 chefões. [...] pássaros (temos poucos elementos voando)".

O cartão 61 já está no ramo: leia `docs/tasks/61-inimigos.md`, a seção "Vilões do cartão 61" em `docs/level-design.md`, e todo o código em `Mechanics/Villains/` (`Baddie`, `BaddieLook`, `BaddieVoice`, `Moves/`, `Types/`, `Arena`, `VillainMechanics`), os testes em `Tests/*/Villains/` e a folha `docs/img/inimigos/sheet-inimigos.jpg`. Hoje há 14 tipos novos (11 normais e 3 grandes) e 6 chefes (`boss` genérico e 5 com nome). Siga o mesmo modelo: aviso antes de cada ataque, marca no chão, vida com bolinhas, voz própria, jeito claro de vencer, nada de sangue nem morte.

## O que fazer
1. **Pelo menos 28 tipos novos** (para passar de 42 no total), de verdade diferentes no jeito de se mover e de atacar, não só troca de cor. Faltam principalmente:
   - **Voadores** (pelo menos 8): pássaro que mergulha e volta, bando que cruza a fase em formação, coruja que só ataca no escuro, morcego de caverna que cai do teto, abelha que persegue em zigue-zague, libélula que paira e dá bote, gaivota que rouba coletável e foge voando, urubu que circula e marca quem está parado, balão-vilão que solta coisas, peixe-voador que salta da água em arco.
   - **De água, lava, gelo, areia, nuvem e caverna** (um ou dois por bioma, usando o terreno: sai da lava, desliza no gelo, some na areia, anda em parede/teto).
   - **De comportamento novo**: o que carrega escudo e vira de costas; o que só anda quando a criança não olha; o que imita coletável e acorda; o que chama reforço com um apito (vencer primeiro); o que cura os outros; o que constrói barreira; o que empurra a criança para fora da plataforma sem tirar coração; o que explode em confete e empurra; dupla que joga um ao outro; torre de três empilhados que desmonta; o que rouba a arma por alguns segundos; o que inverte o vento.
   - **Mais grandes** (pelo menos 4): cobra/centopeia comprida em segmentos, polvo de braços que batem em sequência, golem que arremessa pedras da arena, baleia de nuvem que sopra.
2. **Pelo menos 10 chefes com nome no total** (hoje 5; faça 6 ou mais novos), cada um ligado a um bioma e a um jeito de lutar que não repete: voador que precisa ser trazido ao chão, chefe de lava com piso que afunda, chefe de gelo com chão escorregadio, chefe de areia que some, chefe de caverna no escuro com brilho, chefe de nuvem com vento, chefe duplo (dois que se revezam), chefe-máquina com peças que se soltam, chefe que cresce a cada fase. Três fases cada, janelas de fraqueza claras, vida conforme a dificuldade. A `arena` ganha o que esses chefes precisarem (piso de lava ou gelo, vento, escuro) por argumento, sem quebrar o que existe.
3. Nomes registrados: confira o registro inteiro antes de escolher (já houve choque de `cannon` e `boulder` com elementos do cartão 60; os vilões passaram a `spitter` e `bigroller`). Acrescente os nomes novos à lista do teste de conteúdo.

## Limites
- Só `Mechanics/Villains/`, sons novos (`Cue`/`CueLibrary`), eventos novos se precisar, testes e documentação. Outros agentes estão em `Mechanics/Elements`, `Mechanics/Biomes`, cenário, `Mechanics/Castle`, `Mechanics/Challenges`, armas/HUD/itens e motor/entrada: não mexa neles. Não edite fases.
- Os vilões que já existem continuam se comportando igual.
- Teto de projéteis e de vilões vivos por fase em constantes; alvo é iPad.

## Como terminar
Testes por tipo e por chefe como no cartão 61; `tools/check.sh` e `tools/test.sh` verdes (hoje 299 e 472); folha `docs/img/inimigos/sheet-inimigos-2.jpg` com parado e atacando de cada um (olhe e refaça os fracos; os voadores precisam aparecer grandes na foto); documentação nas mesmas seções. Commit final `feat(viloes): leva 2, voadores, tipos por bioma e chefes novos`. Sem push. Relatório curto com a lista, como vencer cada um, o que viu nas imagens e as últimas linhas dos testes.
