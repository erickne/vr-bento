# Cartão 19: mapa dos mundos

Área de teste: `WorldMap`. Arquivos seus: `Core/Menu/WorldMap.cs` (novo) e os testes. Pode usar (sem editar) `Core/Menu/MenuKit.cs`, `Core/Hud/UiKit.cs`, `Core/Hud/Icons.cs`, `Core/Hud/Raster.cs`. Namespace `Bento.Core`.

## Objetivo
Entre o título e o jogo, e ao terminar um nível, a criança vê um caminho com os mundos da historinha: os já terminados com estrela, o atual pulsando, os próximos com cadeado. Tocar num mundo aberto entra nele. Sem texto.

## O que criar
### `Core/Menu/WorldMap.cs` (`MonoBehaviour`)
`public static WorldMap Create(GameContext game, Transform parent)`. Canvas Screen Space Overlay próprio (`sortingOrder` 140, com `GraphicRaycaster`), fundo azul-escuro com umas 30 "estrelas" (pontinhos brancos de tamanhos variados, posições com `System.Random` de seed fixa).
- `public void Show(string[] levels, string[] completed, string current)`: desenha um nó por nível, da esquerda para a direita, em zigue-zague suave (alternando 80 px para cima e para baixo), espaçados para caber até 6 na largura de 1440 (o iPad é 4:3: a largura útil do canvas é 1440 quando a altura de referência é 1080). Entre os nós, uma trilha de bolinhas brancas pequenas.
  - Nó terminado: círculo verde grande com `star`.
  - Nó atual (o `current`; se for nulo, o primeiro não terminado): círculo amarelo com `play`, pulsando (escala 1 a 1.12, 1.2 Hz), com um anel branco em volta.
  - Nó fechado (depois do atual e não terminado): círculo cinza com um cadeado (desenhe com `Raster` ou componha com duas `Image`: um retângulo arredondado e um anel em cima).
  - Cada nó tem um número grande embaixo (1, 2, 3...). Números podem; palavras não.
- Tocar num nó terminado ou no atual dispara `public event Action<string> LevelChosen`. Tocar num fechado dá uma tremidinha (desloca 10 px e volta em 0.25 s) e não dispara nada.
- Botão de voltar no canto superior esquerdo (círculo com uma seta para a esquerda: use o ícone `play` girado 180 graus). `public event Action BackRequested`.
- Com joystick ou teclado (`game.Input.Frame`): `Move.x` anda a seleção entre os nós abertos (uma vez por empurrão), `JumpPressed` escolhe, `InteractPressed` volta. O nó selecionado ganha o anel branco.
- `public void Hide()`, `public bool Visible`, `public int Selected`, `public string[] Open` (ids abertos, na ordem), `public Button NodeButton(int index)`, `public Button BackButton`.
- Chame `MenuKit` para garantir o `EventSystem`, como a `TitleScreen` faz (leia `Core/Menu/TitleScreen.cs`).

## Testes obrigatórios
PlayMode `Tests/PlayMode/WorldMap/WorldMapPlayTests.cs` (`TestKit.Game`, `ScriptedInput`):
1. `Show(["a","b","c"], [], null)`: `Open` é `["a"]`; clicar no nó 0 dispara `LevelChosen("a")`; clicar no nó 1 não dispara.
2. `Show(["a","b","c"], ["a"], null)`: `Open` é `["a","b"]` e `Selected` é 1.
3. `Show(..., ["a"], "a")`: o atual é "a" mesmo estando terminado, e "b" continua aberto.
4. `Move.x = 1` por um quadro passa a seleção ao próximo aberto e para no último; manter por 10 quadros anda uma vez só.
5. `JumpPressed` dispara `LevelChosen` com o selecionado; `InteractPressed` dispara `BackRequested`.
6. `Hide()` desliga; `Show` de novo com outra lista refaz os nós (sem sobrar nós antigos).

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
