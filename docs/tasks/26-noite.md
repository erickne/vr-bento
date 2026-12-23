# Cartão 26: peças da Noite na Floresta

Área de teste: `Night`. Arquivos seus, todos novos, em `Mechanics/Night/`: `Campfire.cs`, `Hider.cs`, `Hooded.cs`, `Saucer.cs`, `NightMechanics.cs`. Namespace `Bento.Mechanics`. Não mexa em nenhum arquivo existente: quem registra no jogo é o orquestrador.

## Objetivo
Uma fase longa de noite na floresta, para uma criança de 6 anos: nada assusta, ninguém se machuca. Quatro peças novas. Leia como modelo `Mechanics/Basics/Zone.cs`, `Mechanics/Basics/Collectible.cs`, `Mechanics/Capture/Pen.cs`, `Mechanics/Capture/CreatureIndex.cs`, `Mechanics/Capture/Creature.cs` e a base `Core/Level/MechanicBehaviour.cs` (inclusive `Answers`, `NeedsFirst` e `GoalPriority`, que fazem a seta do guia apontar para a peça). Visual só com `Art.Part`, `Art.Cone` e `Burst` (`Core/Fx`).

## O que criar
### `Campfire` (nome registrado `campfire`)
A fogueira que a criança mantém acesa com lenha. A lenha é um coletável comum de tipo `wood` (já existe: `collectible` com `kind=wood`), que vai para o inventário.
Argumentos: `need` (quantas lenhas no total para a fogueira ficar forte, padrão 6), `radius` (alcance para entregar, padrão 2.5).
- Visual: anel de 8 pedras cinza, 3 troncos marrons cruzados, chama de 3 cones (laranja, amarelo, vermelho) que tremula (escala varia com seno e ruído), e um disco amarelo translúcido no chão que mostra a luz (raio cresce com a lenha entregue: de 2 m a 7 m).
- Quando a criança está no raio e tem `wood` no inventário, gasta uma por vez a cada 0.25 s (`Game.Inventory.Spend("wood", 1)`), a chama cresce, toca `Cue.Collect` e solta faíscas (`Burst.Play`). A cada lenha publica `Collected { Kind = "fire", Amount = 1 }` (missões contam `collect:fire`).
- Ao chegar em `need`: publica `Signal { Name = "fire_strong" }` uma vez, toca `Cue.PowerUp`, a chama fica no tamanho máximo.
- `Answers("collect:fire")` é verdadeiro enquanto falta lenha e a criança tem pelo menos uma `wood`; `NeedsFirst("collect:fire")` devolve `"collect:wood"` enquanto falta lenha e ela não tem nenhuma.
- Para os testes: `public int Fed`, `public bool Strong`, `public float LightRadius`.

### `Hider` (nome registrado `hider`)
O cervo tímido que brinca de esconde-esconde.
Argumentos: `spots` (lista de deslocamentos em metros a partir do ponto inicial, no formato `x:z|x:z|x:z`, padrão `8:0|8:8|0:8`), `near` (distância em que ele percebe a criança, padrão 3.5), `speed` (m/s da corrida, padrão 7).
- Visual: cervo marrom-claro de formas simples (corpo, pescoço, cabeça, 4 patas finas, rabinho branco, dois chifres pequenos feitos de 2 a 3 peças cada, manchinhas claras nas costas), cerca de 1.2 m de altura, sem colisor.
- Fica parado, meio agachado (escala y 0.8). Quando a criança chega a menos de `near`: levanta, toca `Cue.BubblePop`, publica `Collected { Kind = "found", Amount = 1 }` e corre em linha reta até o próximo esconderijo da lista (ignorando o chão: mantém o y inicial). Enquanto corre não pode ser achado.
- No último esconderijo, ao ser achado, não foge mais: dá pulinhos de alegria, passa a seguir a criança a 2 m de distância e publica `Signal { Name = "deer_friend" }` uma vez.
- `Answers("collect:found")` é verdadeiro enquanto ainda falta achar e ele não está correndo.
- Para os testes: `public int Found`, `public bool Running`, `public bool Friend`, `public int SpotCount`.

### `Hooded` (nome registrado `hooded`)
Um "fantasminha" encapuzado que na verdade é um coelho brincando.
Argumentos: `radius` (distância em que o disfarce cai, padrão 1.8), `roam` (raio do passeio, padrão 3).
- Visual: cone roxo-escuro de 1.1 m (o manto) com dois olhos amarelos redondos e um capuz pontudo; passeia devagar (1 m/s) em volta do ponto inicial e balança de leve.
- Quando a criança chega a menos de `radius`: o manto voa para cima e some em 0.4 s com um `Burst`, aparece um coelho branco simples (corpo, cabeça, duas orelhas compridas) que dá pulinhos no lugar; toca `Cue.Deliver` e publica `Collected { Kind = "mask", Amount = 1 }` uma vez.
- `Answers("collect:mask")` é verdadeiro enquanto está disfarçado.
- Para os testes: `public bool Unmasked`.

### `Saucer` (nome registrado `saucer`)
O disco voador que recebe os alienzinhos perdidos. Os alienzinhos são bichos comuns (`creature` com `species=alien`), capturados com a bolha como os outros.
Argumentos: `radius` (padrão 3).
- Visual: disco cinza-claro achatado de 3 m de diâmetro, cúpula azul translúcida em cima, 6 luzes coloridas em volta que piscam em sequência, flutuando a 2.2 m do chão com um balanço lento, e um cone de luz verde-clara translúcido até o chão.
- Funciona como o `Pen` (copie a lógica, não mude o `Pen`): bicho na bolha de espécie `alien` que chega a `radius + 1` m do centro é entregue com `creature.Deliver(centro, radius)` e toca `Cue.Deliver`. Bichos de outra espécie são ignorados.
- `Answers("deliver:alien")` é verdadeiro quando existe um `alien` na bolha; `GoalPriority` 1.
- Para os testes: `public int Received`.

### `NightMechanics`
`public static void Register(MechanicRegistry registry)` registra os quatro nomes, no padrão de `Mechanics/Basics/BasicMechanics.cs`.

Inscrições em eventos são soltas em `OnDestroy`. Números de ajuste em constantes no topo.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Night/NightPlayTests.cs` (use `TestKit.Game`, `TestKit.At`, `FakePlayer`; registre `NightMechanics`, e `CaptureMechanics` quando precisar de bicho):
1. `campfire`: com 3 `wood` no inventário e a criança ao lado, em 1.5 s `Fed` é 3, o inventário de `wood` é 0 e foram publicados 3 `Collected` de tipo `fire`; `LightRadius` cresceu.
2. `campfire` com `need=2`: depois de 2 lenhas `Strong` é verdadeiro e o sinal `fire_strong` saiu exatamente uma vez.
3. `campfire`: `Answers("collect:fire")` é falso sem lenha e verdadeiro com lenha; `NeedsFirst` devolve `"collect:wood"` sem lenha.
4. `hider` com `spots=6:0|6:6`: criança longe, `Found` 0; criança perto, `Found` 1 e `Running`; em 2 s parou a menos de 0.5 m do primeiro esconderijo.
5. `hider`: achado em todos os esconderijos, `Friend` é verdadeiro e o sinal `deer_friend` saiu uma vez.
6. `hooded`: criança longe, `Unmasked` falso; perto, `Unmasked` verdadeiro e um único `Collected` de tipo `mask` mesmo ficando 1 s.
7. `saucer`: um `creature` com `species=alien` colocado na bolha (use a API pública de `Creature`) e posto ao lado do disco é entregue (`Received` 1 e um `CreatureDelivered` com `Species` "alien"); um `fox` na bolha no mesmo lugar não é.
8. Nenhuma das quatro peças tem colisor que barre a criança, exceto as pedras da fogueira se você quiser (opcional).

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
