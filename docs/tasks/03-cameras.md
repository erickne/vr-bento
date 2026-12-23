# Cartão 03: câmeras e modo óculos

Área de teste: `Camera`. Arquivos seus: tudo em `Core/Camera/` exceto `ICameraRig.cs`, e tudo em `Core/Platform/` (pasta nova).

## Objetivo
Duas câmeras atrás da mesma interface `ICameraRig`: terceira pessoa para a tela (padrão) e primeira pessoa para o óculos Cardboard (opcional). O jogo abre sempre na tela.

## O que criar

### `Core/Camera/ThirdPersonCamera.cs` (`MonoBehaviour`, `ICameraRig`)
`public static ThirdPersonCamera Create(GameContext game, Transform parent)`. Cria um objeto com `Camera` (near 0.1, far 120, campo de visão 60) e `AudioListener`.
- Órbita em volta de `player.Center + (0, 0.6, 0)`: distância 6.5, inclinação inicial 22 graus, guinada inicial igual à do corpo.
- `LateUpdate`: `Look.x` gira a guinada, `Look.y` muda a inclinação (limite 5 a 60 graus). Leia `game.Input.Frame` se houver.
- Alinhamento automático: se a criança anda e não mexe no Look há 1.2 s, a guinada vai devagar (90 graus/s no máximo) para trás do corpo. Não alinhe quando ela anda em direção à câmera (ângulo entre movimento e frente da câmera maior que 120 graus), para não dar reviravolta.
- Suavização da posição do foco com `Vector3.SmoothDamp` (0.08 s). No eixo Y use 0.2 s, para o pulo não sacudir a tela.
- Colisão: `Physics.SphereCast` do foco até a posição desejada (raio 0.25). Se bater, aproxima a câmera (mínimo 1.2 m). Ignore colisores que são gatilho.
- `FirstPerson = false`. `PlanarForward` = frente da câmera sem Y, normalizada. `AimOrigin` = `player.Center`. `AimDirection` = frente do corpo da criança.
- `Snap()` coloca a câmera direto na posição final.

### `Core/Camera/FirstPersonCamera.cs` (`MonoBehaviour`, `ICameraRig`)
`public static FirstPersonCamera Create(GameContext game, Transform parent)`.
- Um pivô segue a posição da criança (pés) e guarda a guinada do corpo. A cabeça (com `Camera`, near 0.05, far 120, e `AudioListener`) é filha do pivô, a 1.05 m de altura.
- No aparelho (`#if !UNITY_EDITOR`): adicione `UnityEngine.InputSystem.XR.TrackedPoseDriver` na cabeça, só rotação, ligado a `<XRHMD>/centerEyeRotation`. Veja como o protótipo antigo fazia com `git show feat/forest-prototype:Assets/VrBento/Scripts/Player/PlayerRig.cs`.
- No editor: `Look` gira a cabeça (guinada no pivô, inclinação na cabeça, limite de 70 graus).
- Giro em degraus pelo joystick: quando `Look.x` passa de 60 graus/s (em módulo), gira o pivô 30 graus de uma vez e só aceita outro giro depois que `Look.x` voltar para menos de 20. Giro contínuo dá enjoo.
- `FirstPerson = true`. `PlanarForward` = frente da cabeça sem Y. `AimOrigin` = posição da cabeça. `AimDirection` = frente da cabeça.

### `Core/Platform/ViewMode.cs`
`public enum ViewMode { Screen, Goggles }`

### `Core/Platform/GogglesDisplay.cs` (classe estática)
Liga e desliga a imagem dividida do Cardboard.
- `public static bool Supported`: falso no editor; no aparelho, verdadeiro se a tela tem menos de 6.9 polegadas de diagonal (`Screen.dpi`), como em `git show feat/forest-prototype:Assets/VrBento/Scripts/Platform/CardboardSession.cs`.
- `public static void Set(bool on)`: pega os `XRDisplaySubsystem` com `SubsystemManager.GetSubsystems` e chama `Start()` ou `Stop()` em cada um. No editor não faz nada.
- `public static void Prepare()`: uma vez, no aparelho, grava o perfil padrão do visor se `!Api.HasDeviceParams()` (o óculos da família não tem QR code): `Api.SaveDeviceParams("https://g.co/cardboard"); Api.ReloadDeviceParams();`.
- `public static void Tick()`: no aparelho e com o óculos ligado, `Api.UpdateScreenParams()`, recarrega parâmetros se `Api.HasNewDeviceParams()`, e `Api.Recenter()` se `Api.IsTriggerHeldPressed`.
Todo uso de `Google.XR.Cardboard.Api` fica dentro de `#if !UNITY_EDITOR`.

### `Core/Camera/CameraDirector.cs` (`MonoBehaviour`)
`public static CameraDirector Create(GameContext game, Transform parent, ViewMode mode = ViewMode.Screen)`.
- Mantém uma câmera viva por vez e faz `game.Camera` apontar para ela. `public ViewMode Mode { get; }`.
- `public void Switch(ViewMode mode)`: destrói a câmera atual, cria a outra, chama `Follow(game.Player)` e `Snap()`, e `GogglesDisplay.Set(mode == ViewMode.Goggles)`. Pedir `Goggles` quando `!GogglesDisplay.Supported` fora do editor mantém `Screen`.
- `Start`: `GogglesDisplay.Prepare()` e `GogglesDisplay.Set(Mode == Goggles)`. Espere 1 s antes do primeiro `Set` no aparelho: o subsistema de vídeo só existe depois que o XR termina de iniciar. `Update`: `GogglesDisplay.Tick()`.
- Se `game.Player` mudar de nulo para alguém, a câmera passa a segui-lo (confira em `LateUpdate`).

## Testes obrigatórios
PlayMode `Tests/PlayMode/Camera/CameraPlayTests.cs` (use `TestKit.Game`, `FakePlayer`, `TestKit.Floor`):
1. Terceira pessoa: após `Follow` e `Snap`, a câmera está entre 5 e 8 m do centro da criança e acima dela.
2. Teleportar a criança 10 m e esperar 1 s: a câmera acompanhou (distância de novo entre 5 e 8 m).
3. Com uma parede (cubo com colisor) entre a posição desejada e a criança, a câmera fica mais perto que a parede.
4. `Look.x = 90` por 1 s gira `PlanarForward` entre 70 e 110 graus.
5. Primeira pessoa: `AimOrigin` fica entre 0.9 e 1.2 m acima dos pés; `FirstPerson` é verdadeiro.
6. `CameraDirector.Switch` troca `game.Camera` de tipo e sobra exatamente uma `Camera` viva sob o diretor.

## Pronto quando
`tools/check.sh` (ele compila também sem `UNITY_EDITOR`) e `tools/test.sh` passam, e o commit está feito.
