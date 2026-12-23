# Cartão 24: álbum dos bichos

Área de teste: `Album`. Arquivo seu: `App/AlbumScreen.cs` (novo). Namespace `Bento.App`. Não mexa em `App/GameApp.cs`: quem liga o álbum ao jogo é o orquestrador.

## Objetivo
A criança captura bichos e não tem onde ver a coleção. O álbum é uma tela cheia com um quadrinho por espécie: quem já foi capturado aparece colorido com a contagem; quem falta aparece como silhueta escura. Sem texto além de números. Leia `Core/Menu/WorldMap.cs` e `Core/Menu/MenuKit.cs` como modelo de tela, `Core/Hud/UiKit.cs` para montar a interface e `Mechanics/Capture/CreatureLook.cs` para o bicho.

## O que criar
### `App/AlbumScreen.cs` (`MonoBehaviour`)
- `public static AlbumScreen Create(Transform parent)`: cria o canvas (ScreenSpaceOverlay, mesmo `CanvasScaler` do `WorldMap`, ordem acima do mapa) escondido.
- `public void Show(string[] species, IReadOnlyDictionary<string, int> captured)`: monta a grade (até 4 colunas, quadrinhos de 260 px com cantos, centralizada) e mostra. `public void Hide()`. `public bool Visible`. `public event Action BackRequested` (botão redondo de voltar no canto superior esquerdo, igual ao do `WorldMap`).
- Retrato de cada espécie: monte o bicho com `CreatureLook.Build` num lugar longe do nível (por exemplo y = -500), fotografe com uma câmera temporária numa `RenderTexture` de 256 x 256 com fundo transparente, e mostre num `RawImage`. Destrua o bicho e a câmera depois da foto; solte as `RenderTexture` em `Hide` e em `OnDestroy`. A câmera temporária é criada por código e desligada (`enabled = false`, use `Render()`); não use `Camera.main`.
- Capturado (contagem maior que zero): retrato colorido sobre fundo claro, e a contagem num círculo no canto inferior direito. Não capturado: o mesmo retrato com `RawImage.color` preto e alfa 0.55 sobre fundo cinza-escuro, sem contagem.
- No topo, ao centro: um ícone de pata e "capturadas / total" em número grande (por exemplo `3 / 12`).
- Para os testes: `public int TileCount`, `public int CapturedTiles`, `public bool IsCaptured(string species)`.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Album/AlbumPlayTests.cs`:
1. `Create` começa com `Visible` falso.
2. `Show` com 6 espécies e 2 capturadas: `TileCount` 6, `CapturedTiles` 2, `IsCaptured` certo para uma de cada tipo, `Visible` verdadeiro.
3. Cada quadrinho tem um `RawImage` com textura não nula.
4. Depois de `Show`, não sobra nenhum `CreatureLook` vivo na cena no quadro seguinte (os modelos da foto foram destruídos).
5. Apertar o botão de voltar (invoque o `onClick` do `Button`) dispara `BackRequested`.
6. `Show` duas vezes seguidas não duplica quadrinhos.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
