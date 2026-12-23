# Cartão 01: personagem e pulo

Área de teste: `Player`. Arquivos seus: tudo em `Core/Player/` exceto `IPlayer.cs` e `PlayerAbilities.cs` (não edite esses dois).

## Objetivo
O corpo da criança: anda, corre, pula e cai de um jeito gostoso e que perdoa erro. É a peça mais importante do jogo.

## O que criar

### `Core/Player/MotorSettings.cs`
Classe simples (não MonoBehaviour) com campos públicos e estes padrões:
`WalkSpeed = 3.5`, `RunSpeed = 5.5`, `Acceleration = 30` (m/s²), `AirControl = 0.6` (fração da aceleração no ar),
`JumpHeight = 1.7`, `DoubleJumpHeight = 1.4`, `Gravity = 25`, `FallGravityMultiplier = 1.6`,
`JumpCutMultiplier = 0.5` (soltar o botão cedo corta a subida), `CoyoteTime = 0.15`, `JumpBuffer = 0.15`,
`GlideFallSpeed = 2`, `MaxFallSpeed = 20`, `TurnSpeed = 720` (graus/s).

### `Core/Player/MotorModel.cs`
Lógica pura, sem física do Unity, para ser testada em EditMode.
```csharp
public struct MotorCommand { public Vector3 MoveWorld; public bool Run; public bool JumpPressed; public bool JumpHeld; }
public sealed class MotorModel {
    public MotorModel(MotorSettings settings, PlayerAbilities abilities);
    public Vector3 Velocity { get; set; }
    public bool JumpedThisStep { get; }        // verdadeiro só no passo em que um pulo começou
    public bool DoubleJumpedThisStep { get; }
    /// Avança um passo. grounded é o que a física disse no fim do passo anterior.
    public Vector3 Step(MotorCommand command, bool grounded, float deltaTime);
    public void Launch(Vector3 velocity);      // troca a velocidade e cancela coiote e pulo guardado
}
```
Regras:
- `MoveWorld` é a direção desejada no plano, tamanho 0..1. Velocidade alvo = `MoveWorld * (Run ? RunSpeed : WalkSpeed) * abilities.Multiplier(Stat.Speed)`. A velocidade horizontal vai até o alvo com `Acceleration` (no ar, multiplicada por `AirControl`).
- Pulo: velocidade inicial `sqrt(2 * Gravity * JumpHeight * abilities.Multiplier(Stat.Jump))`.
- Coiote: pode pular até `CoyoteTime` depois de sair do chão sem ter pulado.
- Pulo guardado: `JumpPressed` até `JumpBuffer` antes de tocar o chão pula ao tocar.
- Pulo duplo: no ar, fora do coiote, com `abilities.Has(Ability.DoubleJump)`, uma vez por voo. Zera a velocidade vertical antes de aplicar `DoubleJumpHeight`.
- Altura variável: subindo e com `JumpHeld` falso, multiplica a velocidade vertical por `JumpCutMultiplier` uma única vez por pulo.
- Caindo, a gravidade é `Gravity * FallGravityMultiplier`. Limite `MaxFallSpeed`.
- Planar: caindo, com `JumpHeld` e `abilities.Has(Ability.Glide)`, a queda não passa de `GlideFallSpeed`.
- No chão e sem pular, a velocidade vertical fica em `-2` (cola no chão em descidas).

### `Core/Player/PlayerMotor.cs`
`public sealed class PlayerMotor : MonoBehaviour, IPlayer`, com `public static PlayerMotor Create(GameContext game, Transform parent)`.
- `Create` adiciona um `CharacterController` (altura 1.2, raio 0.3, centro (0, 0.6, 0), `stepOffset` 0.35, `slopeLimit` 50), cria `Abilities = new PlayerAbilities(game.Events)`, o `MotorModel`, o `PlayerAvatar`, e faz `game.Player = this`.
- `Update`: se `Frozen` ou `game.Input == null`, não anda (mas a gravidade continua). Lê `game.Input.Frame`. Direção no mundo = `Move.y * frente + Move.x * direita`, onde frente é `game.Camera.PlanarForward` (ou `Vector3.forward` se não houver câmera) e direita é `Vector3.Cross(Vector3.up, frente)`.
- Chama `Abilities.Tick`, `model.Step`, `controller.Move(velocity * dt)`. Se bater a cabeça (`CollisionFlags.Above`) subindo, zera a velocidade vertical.
- Rotação: se `game.Camera != null && game.Camera.FirstPerson`, o corpo aponta para `PlanarForward`. Senão gira até a direção do movimento com `TurnSpeed`.
- Eventos e sons: `PlayerJumped` + `Cue.Jump` ou `Cue.DoubleJump`; ao tocar o chão vindo do ar, `PlayerLanded` (com a velocidade de queda) + `Cue.Land`; `Cue.Step` a cada 1.4 m andados no chão.
- `Center` = posição + (0, 0.6, 0). `Teleport` desliga o controller, move, religa e zera a velocidade. `Launch` chama `model.Launch` e publica `PlayerLaunched`. `Respawn` teleporta para `RespawnPoint`, publica `PlayerRespawned` e toca `Cue.Respawn`.
- `RespawnPoint` começa na posição em que `Teleport` foi chamado pela primeira vez.

### `Core/Player/PlayerAvatar.cs`
`MonoBehaviour` com `public static PlayerAvatar Create(Transform body)`. Boneco de criança astronauta feito com `Art.Part`:
corpo (cápsula azul), cabeça (esfera clara), visor (esfera escura achatada na frente), mochila (cubo laranja nas costas), dois pés (esferas).
Total 1,2 m de altura, pés em y = 0, olhando para +Z. `public void SetVisible(bool)`.
Estica 15% na subida do pulo e achata 20% por 0.12 s ao pousar: `public void OnJump()` e `public void OnLand()`.
O `PlayerMotor` esconde o avatar quando a câmera é em primeira pessoa (confira a cada quadro, é barato).

## Testes obrigatórios
EditMode `Tests/EditMode/Player/PlayerMotorModelTests.cs`:
1. Um pulo completo (segurando) chega a `JumpHeight` com erro menor que 0.15 m (simule com passos de 1/60).
2. Soltar o botão no primeiro passo dá um pulo com menos de 60% da altura.
3. Coiote: sair do chão e apertar pulo 0.1 s depois pula; 0.3 s depois não pula.
4. Pulo guardado: apertar 0.1 s antes de tocar o chão pula ao tocar.
5. Sem a habilidade, o segundo aperto no ar não faz nada; com ela, faz uma vez só.
6. `Stat.Speed` com multiplicador 1.5 aumenta a velocidade de cruzeiro em 50%.
7. Planar limita a queda a `GlideFallSpeed`.

PlayMode `Tests/PlayMode/Player/PlayerMotorPlayTests.cs` (use `TestKit.Floor()` e `ScriptedInput`):
1. Andar para frente por 1 s desloca entre 2.5 e 3.6 m em +Z.
2. Pular publica `PlayerJumped` e depois `PlayerLanded`, e termina `Grounded`.
3. `Respawn` volta ao ponto e publica `PlayerRespawned`.
4. `Launch(Vector3.up * 12)` sobe mais de 2.5 m.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
