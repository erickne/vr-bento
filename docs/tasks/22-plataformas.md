# Cartão 22: plataforma que anda, botão de pisar e ponte

Área de teste: `Movers`. Arquivos seus: `Mechanics/Basics/MovingPlatform.cs`, `Mechanics/Basics/PressurePlate.cs`, `Mechanics/Basics/Bridge.cs` (novos) e três linhas de registro em `Mechanics/Basics/BasicMechanics.cs`. Namespace `Bento.Mechanics`.

## Objetivo
Os mundos só têm chão parado. Faltam peças que se mexem, para as fases novas: uma plataforma que leva a criança, um botão de pisar e uma ponte que aparece quando o botão é pisado. Leia `Mechanics/Basics/Spring.cs`, `Block.cs` e `Zone.cs` como modelo e `Core/Level/MechanicBehaviour.cs` para a base.

## O que criar
### `MovingPlatform` (nome registrado `platform`)
Argumentos: `dx`, `dy`, `dz` (metros, deslocamento do ponto final em relação ao inicial; padrão `dx=6`), `seconds` (tempo de ida, padrão 3), `wait` (pausa em cada ponta, padrão 1), `w` e `d` (tamanho do tampo, padrão 3 x 3), `signal` (opcional: se dado, só começa a andar depois de um `Signal` com esse nome).
- Tampo de 0.3 m de espessura com `BoxCollider`, cor amarela com borda laranja (duas peças `Art.Part`).
- Vai e volta com aceleração suave (smoothstep). Move em `Update`.
- Leva a criança: se os pés dela (`Player.Body.position`) estão sobre o tampo (dentro de `w` x `d`, até 0.3 m acima do topo) e ela está no chão, some o deslocamento do quadro à posição dela com `Player.Body.position += delta` seguido de `Physics.SyncTransforms()`. Veja em `Core/Player/PlayerMotor.cs` como o `CharacterController` é movido e, se `position +=` não funcionar com ele, use o método público que existir no `IPlayer`; se não houver nenhum que sirva, pare e relate.
- Para os testes: `public float Progress` (0 a 1), `public bool Running`, `public bool Carrying`.

### `PressurePlate` (nome registrado `plate`)
Argumentos: `signal` (nome do sinal, obrigatório), `radius` (padrão 0.9).
- Disco vermelho baixo (0.12 m). Quando a criança está em cima e no chão, afunda 0.08 m, fica verde, publica `Signal { Name = signal }` uma única vez e toca `Cue.Checkpoint`. Fica apertado para sempre.
- `public bool Pressed`. `Answers(goal)` devolve verdadeiro para `signal:<nome>` enquanto não foi apertado (assim a seta do guia aponta para ele).

### `Bridge` (nome registrado `bridge`)
Argumentos: `signal` (obrigatório), `length` (metros, padrão 4), `width` (padrão 2), `yaw` (graus, padrão 0: comprimento ao longo de +Z).
- Começa invisível e sem colisor. Ao receber o `Signal` com o nome, as tábuas (uma a cada 0.5 m, marrom) aparecem uma depois da outra em 0.8 s e o `BoxCollider` (0.3 m de espessura, topo em y = 0 da peça) liga no início. Toca `Cue.PowerUp`.
- `public bool Open`.

Inscrições em eventos são soltas em `OnDestroy`.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Movers/MoversPlayTests.cs` (use `TestKit.Game`, `TestKit.At`, `FakePlayer` de `Core/Testing/Fakes.cs`, como em `Tests/PlayMode/Basics/BasicsPlayTests.cs`):
1. `platform` com `dx=4;seconds=1;wait=0.2`: em 1.1 s está a mais de 3.5 m do começo; em mais 1.4 s voltou a menos de 0.5 m.
2. Com a criança parada em cima e no chão, depois de 0.8 s ela se deslocou junto (mais de 1.5 m em x) e `Carrying` é verdadeiro.
3. `platform` com `signal=go` não anda em 0.5 s; depois de publicar `Signal { Name = "go" }`, anda.
4. `plate`: criança longe, `Pressed` falso e nenhum sinal; criança em cima, publica o sinal exatamente uma vez mesmo ficando 0.5 s.
5. `bridge`: antes do sinal não tem colisor ligado; depois do sinal `Open` é verdadeiro e existe um `BoxCollider` ligado.
6. `plate.Answers("signal:x")` é verdadeiro antes de apertar e falso depois.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
