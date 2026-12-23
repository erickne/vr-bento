# Cartão 27: botão de ação e movimentos combinados

Área de teste: `Moves`. Arquivos seus: `Core/Player/MotorModel.cs`, `Core/Player/MotorSettings.cs`, `Core/Player/PlayerMotor.cs`, tudo em `Core/Input/`, e a pasta nova `Mechanics/Moves/`. Não mexa em `PlayerAvatar.cs` (é de outro cartão). Namespaces `Bento.Core` e `Bento.Mechanics`.

## Objetivo
Hoje a criança só anda, pula, pula duplo e plana. Entra um terceiro botão, de ação, e movimentos que se combinam. `InputFrame` já tem `ActionPressed` e `ActionHeld`; `GameEvents.cs` já tem `ActionMove { Kind, Position, Power }`. Leia `MotorModel.cs` inteiro antes: é lógica pura, testada em EditMode, e é lá que os movimentos entram.

## O que criar
### Comando
- `TouchInput`: terceiro botão redondo, acima e à esquerda do botão de pulo, com um raio como ícone (desenhe em `TouchSprites`, no estilo dos outros). `KeyboardInput`: tecla F ou Shift esquerdo. `GamepadInput`: botão oeste (X/quadrado). Preencha `ActionPressed` e `ActionHeld`.
- `MotorCommand` ganha `ActionPressed`; `PlayerMotor` repassa.

### Movimentos (em `MotorModel`, com números em `MotorSettings`)
| Movimento | Quando | Efeito |
|---|---|---|
| Barrigada | ação no ar | para no ar 0.12 s e desce a `PoundSpeed` (22 m/s), sem controle horizontal. Ao tocar o chão publica `ActionMove { Kind = "pound", Power = 1 }` (Power = 2 se veio depois de um pulo duplo) |
| Quique | pulo até 0.25 s depois de uma barrigada pousar | pulo com `PoundBounceHeight` (2.6 m) |
| Arrancada | ação no chão, andando | `DashSpeed` (11 m/s) na direção do movimento por `DashSeconds` (0.3 s); publica `ActionMove { Kind = "dash" }`; espera de 0.6 s para repetir |
| Pulo longo | pulo durante a arrancada | mantém a velocidade horizontal da arrancada no ar e sobe `LongJumpHeight` (1.3 m) |
| Rolar | ação no chão, parada | publica `ActionMove { Kind = "roll" }` e anda 2.5 m para a frente em 0.4 s; durante isso `MotorModel.Rolling` é verdadeiro e o `PlayerMotor` baixa a altura do `CharacterController` para 0.6 m (volta ao normal só se houver espaço em cima) |
O modelo expõe `Pounding`, `Dashing`, `Rolling`, `PoundLandedThisStep`. Quem publica os eventos é o `PlayerMotor`. Janelas de tempo folgadas: a criança tem 6 anos. Pulo na parede fica fora deste cartão.

### Peças que pedem os movimentos (`Mechanics/Moves/`, registro em `MoveMechanics.Register`)
- `Crate` (`crate`): caixa de madeira de 1 m com `BoxCollider`. Quebra com `ActionMove` "pound" ou "dash" a menos de 1.8 m: some, solta o que estiver em `drop` (`nut` padrão, `amount=3`) publicando `Collected`, toca `Cue.PowerUp`. `public bool Broken`.
- `CrackedFloor` (`cracked`): laje rachada de `w` x `d` (padrão 2 x 2) com colisor. Quebra só com "pound" em cima dela; depois some e deixa passar. `public bool Broken`.
- `HeavyButton` (`heavy`): botão grande cinza. Só aperta com "pound" a menos de 1.2 m; publica `Signal { Name = signal }` uma vez. `Answers("signal:<nome>")` enquanto não apertado. `public bool Pressed`.

## Testes obrigatórios
EditMode `Tests/EditMode/Moves/MovesModelTests.cs`: barrigada desce a 22 m/s e marca `PoundLandedThisStep` ao pousar; quique sobe mais que o pulo normal; arrancada dura 0.3 s e respeita a espera; pulo longo cruza mais de 6 m; ação parada rola; nada disso acontece com `ActionPressed` falso (os testes antigos do modelo continuam passando).
PlayMode `Tests/PlayMode/Moves/MovesPlayTests.cs` (com `TestKit` e `FakePlayer`): `crate` quebra com "pound" perto e não longe; `cracked` não quebra com "dash" e quebra com "pound"; `heavy` publica o sinal uma única vez. Um teste com o `PlayerMotor` de verdade e `ScriptedInput`: pular, apertar ação no ar e conferir que um `ActionMove` "pound" foi publicado ao pousar.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
