# Cartão 02: comandos (toque, joystick, teclado)

Área de teste: `Input`. Arquivos seus: tudo em `Core/Input/` exceto `InputFrame.cs` (não edite).

## Objetivo
Transformar dedos, joystick Bluetooth e teclado no mesmo `InputFrame`. O toque é o modo padrão do jogo e precisa servir para uma mão de 6 anos.

## O que criar

### `Core/Input/GamepadInput.cs` (`IInputSource`, classe comum)
Lê `Gamepad.current` e, se existir, `Joystick.current` (controles HID genéricos).
- Move: analógico esquerdo ou direcional (o de maior tamanho), zona morta 0.2.
- Look: analógico direito, x * 120 graus/s, y * 80 graus/s.
- Jump: `buttonSouth` (Pressed e Held). Use: `buttonWest` ou `rightTrigger`. Interact: `buttonEast`. SwitchTool: `buttonNorth`. Pause: `startButton`. Run: `leftTrigger` ou `leftStickButton`, ou analógico acima de 0.9.
- `Joystick.current`: `stick` é Move, `trigger` é Jump.
- `Device = InputDeviceKind.Gamepad`.

### `Core/Input/KeyboardInput.cs` (`IInputSource`)
WASD/setas = Move; Espaço = Jump; F ou botão esquerdo do mouse = Use; E = Interact; Q = SwitchTool; Esc = Pause; Shift = Run;
Look = movimento do mouse com o botão direito apertado (0.15 grau por pixel, convertido para graus/s dividindo por `Time.unscaledDeltaTime`).
`Device = InputDeviceKind.Keyboard`.

### `Core/Input/TouchInput.cs` (`MonoBehaviour`, `IInputSource`)
`public static TouchInput Create(GameContext game, Transform parent)`. Cria um `Canvas` próprio (Screen Space Overlay, `sortingOrder` 100) com `CanvasScaler` e os controles. Use `UnityEngine.InputSystem.EnhancedTouch` (`EnhancedTouchSupport.Enable()` em `OnEnable`, `Disable()` em `OnDisable`).
- Direcional flutuante: o primeiro dedo que encosta na metade esquerda da tela vira o centro; arrastar até 12% da altura da tela dá Move de tamanho 1. Mostre uma base (círculo claro translúcido) e um pino (círculo menor). Some ao soltar. Move acima de 0.9 liga `Run`.
- Botões na direita, círculos com diâmetro `max(2 cm, 14% da altura da tela)` (cm para pixels com `Screen.dpi`, usando 160 se dpi for 0): Pular no canto inferior direito (ícone: triângulo para cima), Usar à esquerda e um pouco acima dele (ícone: círculo vazado, a bolha). Margem de 4% da altura.
- Botão Interagir: aparece acima do Pular só quando `ShowInteract` é verdadeiro (propriedade pública `bool ShowInteract { get; set; }`).
- Botão Pausa: pequeno, canto superior direito.
- Olhar: arrastar um dedo na metade direita, fora dos botões: Look = delta em pixels * 0.2 grau, convertido para graus/s.
- Toque rápido (menos de 0.25 s, menos de 20 px de movimento) na metade direita, fora dos botões: faz um raio da câmera (`game.Camera.Camera`, se existir) com `Physics.Raycast` até 60 m. Se acertar, `HasAimPoint = true`, `AimPoint` = ponto, e `UsePressed = true` naquele quadro.
- Ignore toques que começam a menos de 1.5% da largura das bordas esquerda e direita (palma apoiada).
- `public void SetVisible(bool)` mostra ou esconde o canvas inteiro. `Device = InputDeviceKind.Touch`.
- Desenhe círculos e ícones com sprites gerados por código (textura 128x128 com `Texture2D.SetPixels`, borda suavizada). Sem texto.
- Para ser testável, separe a matemática numa classe pura `TouchStickMath` com `static Vector2 Move(Vector2 start, Vector2 current, float radiusPixels)`.

### `Core/Input/InputRouter.cs` (`MonoBehaviour`, `IInput`, `[DefaultExecutionOrder(-100)]`)
`public static InputRouter Create(GameContext game, Transform parent, params IInputSource[] sources)`; faz `game.Input = this`.
- Em `Update`, chama `Read()` de todas as fontes uma vez. A fonte ativa passa a ser a primeira que teve atividade neste quadro (Move ou Look acima de 0.01, ou qualquer botão). `Frame` é o quadro da fonte ativa.
- Ao trocar de fonte ativa, publica `InputDeviceChanged`. `Device` é a da fonte ativa. Começa na primeira fonte da lista.
- `public static InputRouter CreateDefault(GameContext game, Transform parent)`: cria `TouchInput`, `GamepadInput` e `KeyboardInput`, nessa ordem, e mostra os controles de toque só enquanto `Device == Touch` (escute o próprio evento).

## Testes obrigatórios
EditMode `Tests/EditMode/Input/InputTouchMathTests.cs`: `TouchStickMath.Move` devolve zero no centro, tamanho 1 no raio, e nunca passa de 1.
PlayMode `Tests/PlayMode/Input/InputRouterPlayTests.cs`, com duas fontes de mentira (`ScriptedInput`):
1. Sem atividade, `Frame` vem da primeira fonte.
2. Atividade na segunda troca `Device` e publica `InputDeviceChanged` uma vez.
3. `JumpPressed` da fonte ativa aparece em `Frame` no mesmo quadro.
PlayMode `Tests/PlayMode/Input/InputTouchPlayTests.cs`: `TouchInput.Create` monta o canvas sem exceção, `SetVisible(false)` desliga o canvas, e `ShowInteract` liga e desliga o botão.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
