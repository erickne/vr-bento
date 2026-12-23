# Cartão 33: tutorial jogável, sem texto

Na primeira fase (`floresta-1`), o jogo ensina os comandos mostrando, não escrevendo. Leia `CLAUDE.md`, `Core/Input/TouchInput.cs`, `Core/Input/InputFrame.cs`, `Core/Hud/UiKit` e `Icons`, `Core/Events/GameEvents.cs`.

## Arquivos (só estes)

- `Assets/Bento/Core/Tutorial/TutorialCoach.cs` e `TutorialStep.cs` (novos).
- `Assets/Bento/Tests/PlayMode/Tutorial/TutorialPlayTests.cs`.

## O que faz

`TutorialCoach.Create(GameContext game, Transform parent)` cria um canvas próprio (por cima do HUD) e fica parado até `Begin()`. `Begin()` roda os passos em ordem; cada passo mostra uma dica e termina quando a criança faz a coisa:

1. Andar: uma mão (círculo claro com um dedo, feito de `UiKit.Picture`) desliza sobre o lado esquerdo da tela, onde fica o direcional. Termina quando a criança andou 3 m.
2. Pular: anel pulsando sobre o botão de pulo. Termina no primeiro pulo (`Game.Input.Current.JumpPressed` ou o evento que o motor publica; use o que existir).
3. Olhar: a mão desliza no lado direito da tela. Termina quando a câmera girou 40 graus (compare `Game.Camera.Camera.transform.eulerAngles.y`).
4. Ação: anel sobre o botão de ação. Termina no primeiro `ActionMove`.
5. Bolha: anel sobre o botão de usar. Termina no primeiro `InputFrame.InteractPressed` (ou o nome que o contrato tiver para "usar").

Regras: nada de texto; cada passo some sozinho depois de 12 s sem a criança conseguir e volta 6 s depois (nunca trava o jogo); com teclado ou controle (sem toque na tela) mostra só o ícone do passo no centro inferior, sem a mão. Propriedades públicas para teste e para o app: `bool Running`, `int StepIndex`, `bool Finished`, `event Action Completed`, `void Skip()`. As posições dos botões vêm de `TouchInput` (leia como ele expõe os retângulos; se não expõe, use âncoras fixas iguais às dele e diga no relatório).

## Testes (PlayMode, com `TestKit.Game`, `ScriptedInput`, `FakePlayer`, `FakeCamera`)

Começa no passo 0 só depois de `Begin`; andar 3 m passa ao passo 1; pulo passa ao 2; `ActionMove` no passo certo passa adiante e fora de ordem não; depois do último, `Finished` e `Completed` uma vez; `Skip` termina na hora; o passo esconde depois de 12 s e reaparece.
