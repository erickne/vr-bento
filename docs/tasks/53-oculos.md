# Cartão 53: modo óculos completo (leva 9)

O modo óculos (Cardboard, primeira pessoa) já tem a base: `Core/Platform/GogglesDisplay.cs`, `ViewMode`, `Core/Camera/FirstPersonCamera.cs` (giro em degraus de 30 graus) e `CameraDirector`. Falta o que deixa o modo jogável e confortável. O jeito padrão de jogar continua sendo a tela; nada do que você fizer pode mudar o modo tela.

Leia antes: `CLAUDE.md`, `Core/Camera/*`, `Core/Platform/*`, `Core/Hud/Hud.cs`, `Core/Guide/*`, `App/GameApp.cs` (onde o modo é escolhido), e os testes em `Tests/PlayMode/Camera` e `Tests/PlayMode/Hud`.

## O que fazer

1. **HUD do óculos preso ao mundo e ao corpo** (arquivo novo `Core/Hud/GogglesHud.cs`, mais o que precisar em `Core/Hud/`). No modo óculos o HUD de tela (canvas overlay) não aparece: imagem dividida não mostra overlay direito e nada pode ficar fixo no centro da visão. No lugar dele:
   - um painel pequeno em espaço de mundo, preso ao pivô do corpo (não à cabeça), abaixo da linha do olhar (uns 35 graus para baixo, 0,8 m à frente), que a criança vê ao olhar para baixo: contador de porcas, corações (quando a dificuldade tem vidas) e os ícones das missões com a barra de progresso, reaproveitando os mesmos ícones e dados que `Hud` usa (ouça os mesmos eventos; não duplique regra de jogo);
   - a seta amarela que guia até o objetivo continua no mundo (já é do mundo; só confirme que aparece nas duas vistas).
   - sem texto para a criança, como no resto do jogo.
2. **Vinheta de conforto** (arquivo novo `Core/Camera/ComfortVignette.cs`): escurece as bordas da visão enquanto o personagem anda ou gira, e some parado. Só no modo óculos. Simples: um anel escuro em malha na frente da câmera (filho da cabeça, bem perto do plano próximo), com abertura que fecha conforme a velocidade horizontal (0 parado, máximo a partir de 4 m/s) e suaviza em 0,2 s. Nada de pós-processamento (Built-in RP, celular).
3. **Sem balanço de cabeça e pulo suave**: confirme em `FirstPersonCamera` que a cabeça não balança ao andar e que a altura do olho segue o corpo com suavização vertical (amortecer o tranco de pouso em uns 0,1 s). Ajuste se faltar.
4. **Comandos no óculos**: sem dedos na tela, o jogo é com joystick (`GamepadInput` já existe). Confirme que os botões de toque não são criados/mostrados no modo óculos e que o gatilho do visor (toque na tela) faz a ação principal (pular) quando não há joystick.
5. **Sair do óculos**: precisa existir um jeito de voltar para a tela sem tirar o celular e procurar menu: o botão de pausa do joystick abre a pausa (já existe?) e segurar o gatilho do visor por 2 s volta ao modo tela. Veja o que `GogglesDisplay.Tick` já faz com o gatilho segurado (recentraliza) e mantenha a recentralização em toque curto... se houver conflito, prefira: toque = pular, segurar 2 s = sair para a tela, e a recentralização acontece sozinha ao entrar no modo.
6. **Testes** (PlayMode, no editor, onde `GogglesDisplay.Supported` é falso: teste a lógica com `ViewMode.Goggles` forçado como os testes atuais de câmera fazem): o HUD de tela some e o do óculos aparece no modo óculos e o inverso no modo tela; o painel mostra o mesmo número de ícones de missão que o HUD de tela; a vinheta abre parada e fecha andando; os botões de toque não existem no modo óculos.

## Regras

- Camadas: tudo isso é `Core`. `App/GameApp.cs` só pode receber a fiação mínima (criar o `GogglesHud` e a vinheta quando o modo é óculos). Se precisar mexer em `GameApp.cs`, mexa o mínimo e diga exatamente o quê no relatório.
- Arquivo novo de C# precisa do `.meta` gerado pelo Unity (rode `tools/check.sh`, que importa) e commitado junto.
- `tools/check.sh` precisa dar `CHECK OK` e `tools/test.sh` (todos) `TEST OK`.
- Faça fotos com `tools/shot.sh` só se ele tiver como forçar o modo óculos; senão escreva um teste PlayMode temporário que grave uma imagem da câmera de primeira pessoa olhando para baixo (painel) e andando (vinheta), olhe as imagens, e apague o teste temporário.
- Commit: `feat(oculos): HUD no mundo, vinheta de conforto e comandos do modo óculos`. Sem push.

Relatório curto: o que mudou por arquivo, as últimas linhas dos testes, o que viu nas imagens e o que não conseguiu conferir (ninguém aqui tem o celular no óculos: diga o que só dá para validar no aparelho).
