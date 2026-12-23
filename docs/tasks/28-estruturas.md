# Cartão 28: andares, casas, túneis e escadas

Área de teste: `Structures`. Arquivos seus: pasta nova `Mechanics/Structures/` (`Deck.cs`, `House.cs`, `Tunnel.cs`, `Ladder.cs`, `StructureMechanics.cs`). Namespace `Bento.Mechanics`. Não edite nenhum arquivo existente.

## Objetivo
O chão do nível é uma grade de alturas, com um andar só. As fases novas precisam de andares por cima de caminhos, casas para entrar, cavernas no meio da fase e jeitos de subir. Tudo isso entra como peças colocadas por cima da grade. Leia `Mechanics/Basics/Bridge.cs`, `MovingPlatform.cs` e `Core/Level/MechanicBehaviour.cs` como modelo. `IPlayer` tem `Held`: enquanto verdadeiro a criança não cai nem anda, e a peça move `Player.Body`.

## O que criar (registro em `StructureMechanics.Register`)
### `Deck` (`deck`)
Laje parada no ar. Argumentos: `w`, `d` (padrão 4 x 4), `thick` (0.3), `yaw`, `look` (`wood` padrão, `stone`, `leaf`), `rail` (`true` põe guarda-corpo baixo, só visual, nas bordas longas), `posts` (`true` desenha quatro estacas até 12 m abaixo, sem colisor). `BoxCollider` no tampo; o topo fica no y da peça. Feita com poucas peças `Art.Part` (tábuas de 1 m).

### `House` (`house`)
Casinha para entrar. Argumentos: `w`, `d` (padrão 6 x 6), `h` (altura da parede, 3), `door` (`s` padrão, `n`, `l`, `o`: lado da porta, de 1.6 m), `floors` (1 ou 2; com 2 cria um piso com colisor a `h` e uma `ladder` por dentro), `look` (`cabin` padrão, `ruin` sem telhado e com paredes quebradas, `tent`).
- Paredes com `BoxCollider` (0.25 m de espessura), sem tapar a porta. Telhado de duas águas, só visual.
- Quando a criança está dentro (`PlayerWithin` na caixa da casa), o telhado e o piso de cima somem em 0.3 s, para a câmera ver; voltam quando ela sai. `public bool Inside`, `public bool RoofVisible`.

### `Tunnel` (`tunnel`)
Teto de caverna sobre um trecho da grade. Argumentos: `w`, `d` (padrão 4 x 8), `h` (altura do teto, 3), `yaw`. Teto de pedra com colisor e duas paredes laterais só visuais (o chão e as paredes de verdade são da grade). O teto some enquanto a criança está embaixo, como na casa. `public bool Inside`.

### `Ladder` (`ladder`)
Escada ou rede de subir. Argumentos: `h` (altura, 4), `look` (`ladder` padrão, `net`, `rope`), `yaw` (para onde a criança olha ao subir).
- Quando a criança encosta no pé (a menos de 0.7 m, no chão, andando contra a escada) ou cai do topo para ela, a peça segura: `Player.Held = true`, e move `Player.Body` para cima a 2.2 m/s com o comando para a frente e para baixo com o comando para trás (leia `Game.Input.Frame.Move.y`), com `Physics.SyncTransforms()`. No topo solta meio metro adiante, já em cima. Pulo solta na hora, com `Player.Launch` para trás. `public bool Climbing`.
- Sempre devolve `Held = false` ao soltar e em `OnDestroy`.

Sem inscrição de evento esquecida: solte tudo em `OnDestroy`.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Structures/StructuresPlayTests.cs` (`TestKit.Game`, `TestKit.At`, `FakePlayer`, `ScriptedInput`):
1. `deck`: um raio de cima para baixo acerta o tampo no y da peça; fora de `w` x `d` não acerta.
2. `house`: há colisor nas quatro paredes e um raio pelo meio da porta passa; com a criança dentro `RoofVisible` vira falso em até 0.5 s e volta ao sair.
3. `house` com `floors=2`: existe piso com colisor na altura `h` e uma `Ladder` filha.
4. `tunnel`: `Inside` acompanha a criança.
5. `ladder`: com a criança no pé e comando para a frente, em 2.5 s ela está acima de `h` e `Held` voltou a falso; com pulo no meio, `Held` volta a falso na hora.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
