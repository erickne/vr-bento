# Cartão 07: itens e oficina

Área de teste: `Items`. Arquivos seus: tudo em `Mechanics/Items/` (pasta nova). Namespace `Bento.Mechanics`.

## Objetivo
Itens que modificam a criança: efeitos temporários, habilidades permanentes, baús e a oficina do Bipe, onde porcas viram habilidades.
Toda mecânica herda de `MechanicBehaviour`. Leia `Core/Player/PlayerAbilities.cs`.

## O que criar
`Mechanics/Items/ItemMechanics.cs`: `public static class ItemMechanics { public static void Register(MechanicRegistry registry) }`.

| Nome | Classe | Argumentos (padrão) | Comportamento |
|---|---|---|---|
| `powerup` | `PowerUp` | `stat` (`speed`), `multiplier` (por stat), `seconds` (por stat), `respawn` (20) | Flutua e gira a 0.8 m. A menos de 1 m: `Player.Abilities.AddBuff(stat, multiplier, seconds)`, `Cue.PowerUp`, some e volta depois de `respawn` segundos. Padrões: `speed` 1.5x por 10 s (raio amarelo: dois cones); `jump` 1.4x por 10 s (mola verde: cilindros empilhados); `magnet` 4x por 15 s (ferradura vermelha: três cubos em U). |
| `ability` | `AbilityPickup` | `id` (`double_jump`) | Estrela grande (esfera com 5 cones) num pedestal. A menos de 1.2 m: `Player.Abilities.Grant(id)`, `Cue.PowerUp`, some para sempre. Se a criança já tem a habilidade quando o nível nasce ou quando chega perto, não mostra nada. |
| `chest` | `Chest` | `kind` (`nut`), `amount` (8) | Caixa com tampa. A menos de 2 m e com `InteractPressed`: a tampa abre (gira 100 graus em 0.3 s), publica `Collected { Kind, Amount }` uma vez, `Cue.CollectBig`. Não reabre. |
| `workshop` | `Workshop` | `ability` (`glide`), `cost` (10), `currency` (`nut`) | Bancada com uma engrenagem girando em cima. A menos de 2.5 m e com `InteractPressed`: se a criança já tem a habilidade, nada. Se `Game.Inventory.Spend(currency, cost)` der certo: `Grant(ability)`, `Cue.PowerUp`, publica `Signal { Name = "workshop_done" }`. Se faltar: publica `Signal { Name = "workshop_need" }` e toca `Cue.UiTap`. |

`chest` e `workshop` expõem `public bool PlayerNear { get; }` (a criança está no raio e ainda há o que fazer), para o HUD mostrar o botão de interagir.
`Mechanics/Items/Interactables.cs`: `public static class Interactables { public static bool AnyNear(GameContext game) }` que procura componentes `Chest` e `Workshop` em `game.LevelRoot` com `GetComponentsInChildren` e devolve se algum tem `PlayerNear`. (Só isso; o App usa para ligar o botão de toque.)

## Testes obrigatórios
PlayMode `Tests/PlayMode/Items/ItemsPlayTests.cs`, com `TestKit.Game`, `TestKit.At`, `FakePlayer`, `ScriptedInput`:
1. `powerup` `stat=jump`: ao encostar, `Abilities.Multiplier(Stat.Jump) == 1.4` e sai `BuffStarted`. O objeto fica invisível e, com `respawn=0.5`, volta a dar o efeito depois de 0.6 s.
2. `ability`: concede `double_jump`, publica `AbilityGranted` uma vez, e um segundo `ability` igual criado depois não aparece (sem `Renderer` ativo).
3. `chest`: sem apertar nada, nada; com `InteractPressed`, `game.Inventory.Get("nut") == 8`; apertar de novo não soma.
4. `workshop` com 4 porcas e `cost=10`: sai `Signal` `workshop_need` e nada é gasto. Com 12 porcas: sobra 2, a criança tem `glide`, sai `workshop_done`.
5. `Interactables.AnyNear` é verdadeiro perto de um baú fechado e falso depois de aberto.
6. `ItemMechanics.Register` registra os 4 nomes.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
