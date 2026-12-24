# Cartão 58: modo primeira pessoa na tela, à escolha

Pedido do dono, depois de testar no iPhone: "Além disso precisamos de modo primeira pessoa. Pode escolher". Hoje há dois jeitos de ver: `ViewMode.Screen` (terceira pessoa, com os dedos na tela) e `ViewMode.Goggles` (primeira pessoa, imagem dividida do Cardboard, cabeça pelo sensor, sem botões na tela). Falta o terceiro: **primeira pessoa na tela**, sem óculos, jogada com os dedos como a terceira pessoa, em qualquer aparelho (iPad e iPhone).

Leia antes: `CLAUDE.md`, `Core/Platform/ViewMode.cs`, `Core/Platform/GogglesDisplay.cs`, `Core/Camera/*`, `Core/Input/TouchInput.cs`, `Core/Hud/Hud.cs` e `GogglesHud.cs`, `Core/Camera/ComfortVignette.cs`, `Core/Tutorial/TutorialCoach.cs`, `Core/Menu/TitleScreen.cs`, `Core/Menu/PauseMenu.cs` (ou onde a pausa mora), `App/GameApp.cs`, e os testes em `Tests/PlayMode/Camera`, `Tests/PlayMode/Oculos`, `Tests/PlayMode/Menu`.

## O problema de base

Vários lugares decidem "estou no óculos" olhando `Game.Camera.FirstPerson` (HUD de mundo no lugar do HUD de tela, botões de toque escondidos, qualquer toque vira pulo, vinheta, tutorial escondido). Com primeira pessoa na tela isso fica errado: a câmera é de primeira pessoa, mas os dedos estão na tela. Separe os dois conceitos: `ICameraRig.FirstPerson` (onde está a câmera) e um novo "é óculos" (por exemplo `ICameraRig.Goggles` ou `GameContext.View`), e troque cada uso para o conceito certo. Procure todos os usos; não deixe nenhum por achar.

## O que fazer

1. `ViewMode` ganha `FirstPerson`. `CameraDirector.Switch` usa a `FirstPersonCamera` sem ligar o estéreo (`GogglesDisplay.Set(false)`).
2. `FirstPersonCamera` em primeira pessoa na tela: a cabeça **não** segue o sensor do aparelho (o `TrackedPoseDriver` só vale no óculos; desligue-o fora dele), e o olhar vem do `Look` do toque (arrastar na metade direita da tela), contínuo e suave nos dois eixos, com limite de 70 graus para cima e para baixo, como já existe para o editor. Sem giro em degraus neste modo (o degrau é regra de conforto do óculos). O personagem anda para onde a câmera olha, como hoje.
3. Neste modo vale tudo que vale na tela: HUD de tela, botões de toque, tutorial, pausa. Não há HUD de mundo nem "qualquer toque pula". A vinheta de conforto fica desligada. O corpo do próprio robô não deve tapar a visão (veja o que o óculos já faz com o avatar em primeira pessoa e faça igual).
4. **Escolha, sem texto:**
   - Na abertura, um botão de vista com ícone (um olho = primeira pessoa; um robô visto de trás = terceira; crie os ícones em `Core/Hud/Icons.cs`), visível em todos os aparelhos, que alterna entre as duas vistas e mostra a escolhida. O botão dos óculos continua existindo onde já aparece (só iPhone) e, ligado, vale no lugar da vista escolhida.
   - Na pausa, o mesmo botão de vista, para trocar no meio da fase sem voltar à abertura (a troca vale na hora).
   - A escolha é do perfil e fica salva (veja como a dificuldade é guardada por perfil e faça igual).
5. **Defeito relatado junto**: no iPhone, tocar no botão dos óculos na abertura "avança de tela". A causa já foi corrigida no ramo (`TouchInput.Playing`: os controles de toque escondidos atrás do menu liam o toque como pulo, e pulo na abertura é jogar). Acrescente um teste PlayMode que prove: com a abertura visível, um toque na posição do botão de pulo não gera `JumpPressed` e não dispara o jogar; e confira que o botão novo de vista, que fica na mesma região, também não sofre disso.
6. Testes PlayMode: trocar entre as três vistas; em primeira pessoa na tela o HUD de tela e os botões de toque estão visíveis, o painel do óculos e a vinheta não; o olhar por toque gira a câmera e respeita o limite; a escolha salva por perfil volta ao reabrir; a troca pela pausa funciona. Nenhum teste existente apagado ou afrouxado.

## Como terminar

- `tools/check.sh` com `CHECK OK`; `tools/test.sh` (todos) com `TEST OK` (hoje 228 de lógica e 340 de jogo).
- Imagens: um teste PlayMode temporário que grave a visão em primeira pessoa na tela dentro de `floresta-1` (olhando para a frente e para baixo), a abertura com o botão novo e a pausa com o botão novo; olhe as imagens e apague o teste.
- `App/GameApp.cs` só com a fiação mínima.
- Commit final: `feat(camera): primeira pessoa na tela, à escolha na abertura e na pausa`. Sem push.

Relatório curto: o que mudou por item, a lista dos usos de "primeira pessoa = óculos" que você trocou, o que viu nas imagens, últimas linhas dos testes e o que só dá para validar no aparelho.
