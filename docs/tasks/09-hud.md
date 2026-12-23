# Cartão 09: HUD e ícones

Área de teste: `Hud`. Arquivos seus: tudo em `Core/Hud/` (pasta nova). Namespace `Bento.Core`.

## Objetivo
O que a criança vê por cima do jogo, sem nenhuma palavra: quantas porcas tem, o que fazer agora, quanto falta, e os efeitos ativos.
O HUD só escuta eventos e lê o `GameContext`. Nunca conhece mecânicas.

## O que criar

### `Core/Hud/Icons.cs` (classe estática)
`public static Sprite Get(string name)`: desenha o ícone numa `Texture2D` 128x128 (transparente, borda suavizada), guarda em cache e devolve.
Nomes: `nut` (hexágono dourado com furo), `gear` (círculo laranja com 8 dentes e furo), `paw` (uma almofada grande e quatro pequenas, marrom), `bubble` (anel azul-claro com um brilho), `star` (amarela, 5 pontas), `flag` (mastro e triângulo verde), `jump` (seta para cima), `speed` (raio amarelo), `magnet` (ferradura vermelha), `wing` (asa branca), `pause` (duas barras), `play` (triângulo para a direita), `home` (casinha), `check` (visto verde), `circle` (disco branco), `ring` (anel branco).
Nome desconhecido devolve `circle`. Escreva um pequeno rasterizador: funções que testam se um pixel está dentro de círculo, polígono ou retângulo arredondado, com suavização de 1 pixel.
`public static IEnumerable<string> Names`.

### `Core/Hud/Hud.cs` (`MonoBehaviour`)
`public static Hud Create(GameContext game, Transform parent)`. `Canvas` Screen Space Overlay (`sortingOrder` 50), `CanvasScaler` em `ScaleWithScreenSize` com referência 1920x1080 e `matchWidthOrHeight = 1`.
Números com `UnityEngine.UI.Text` e a fonte `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`, negrito, tamanho 56, branca com `Outline` escuro.
- Canto superior esquerdo: pílula (retângulo arredondado escuro translúcido) com ícone `nut` + número e ícone `gear` + número. Atualiza em `InventoryChanged`. O número dá um pulinho de escala (1.3 voltando a 1 em 0.2 s) quando muda.
- Topo, no centro: cartão da missão. Em `MissionStepStarted` mostra o ícone do passo (`Icons.Get(Icon)`) e, se `Count` > 1, uma fileira de `Count` bolinhas (no máximo 8; acima disso mostra `Done/Count` em números). Em `MissionProgressed` as bolinhas preenchidas viram `check`. Em `MissionCompleted` o cartão mostra uma `star` grande por 2 s. Em `LevelCompleted` mostra três estrelas no centro da tela por 4 s.
- Canto superior direito, abaixo do espaço do botão de pausa (deixe 160 px livres no canto): um ícone por efeito ativo (`speed`, `jump`, `magnet`), cada um com uma barra que encolhe conforme `game.Player.Abilities.SecondsLeft(stat)`. Aparece em `BuffStarted`, some quando o tempo acaba. E um ícone fixo pequeno para cada habilidade permanente (`double_jump` usa `jump`, `glide` usa `wing`), acrescentado em `AbilityGranted`.
- `public void SetVisible(bool)`. `public int ShownNuts`, `public int ShownGears`, `public string MissionIcon`, `public int MissionDots`, `public int MissionDotsDone` para os testes.

### `Core/Hud/WristHud.cs` (`MonoBehaviour`)
`public static WristHud Create(GameContext game, Transform head)`. Para o óculos: um `Canvas` World Space pequeno (0.22 x 0.12 m), filho de `head`, em (-0.22, -0.2, 0.5) local, inclinado 35 graus para cima, mostrando só ícone `nut` + número e o ícone do passo atual com `Done/Count`. Mesmos eventos.

### `Core/Hud/PauseMenu.cs` (`MonoBehaviour`)
`public static PauseMenu Create(GameContext game, Transform parent)`. Canvas próprio (`sortingOrder` 200), escondido no começo.
- Em `Update`: `game.Input.Frame.PausePressed` alterna. Aberto: fundo escuro translúcido, botão grande `play` (voltar) e botão `home` (sair para o título). `game.Player.Frozen = true` enquanto aberto. Não use `Time.timeScale`.
- Botões são `UnityEngine.UI.Button` (funcionam com toque e mouse). Com joystick: `JumpPressed` escolhe `play`, `InteractPressed` escolhe `home`.
- `public bool IsOpen`, `public event Action HomeRequested`, `public void Open()`, `public void Close()`.
- Um `EventSystem` é necessário para os botões: crie um com `InputSystemUIInputModule` (namespace `UnityEngine.InputSystem.UI`) se `EventSystem.current == null`.

## Testes obrigatórios
EditMode `Tests/EditMode/Hud/HudIconsTests.cs`: todo nome de `Icons.Names` devolve um sprite 128x128 com pelo menos 500 pixels opacos e pelo menos 500 transparentes; nome desconhecido devolve o mesmo sprite que `circle`.
PlayMode `Tests/PlayMode/Hud/HudPlayTests.cs` (`TestKit.Game`):
1. Publicar `Collected` de 3 porcas faz `ShownNuts == 3` no quadro seguinte.
2. `MissionStepStarted` com `Count = 3` dá `MissionDots == 3`; `MissionProgressed` com `Done = 2` dá `MissionDotsDone == 2`.
3. `BuffStarted` cria um ícone de efeito que some depois que o tempo acaba (use `AddBuff(Stat.Speed, 1.5f, 0.3f)` e espere 0.5 s).
4. `PauseMenu`: `PausePressed` abre e congela a criança; `Close()` descongela; clicar em `home` dispara `HomeRequested`.
5. `WristHud.Create` monta sem exceção e mostra a contagem de porcas.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
