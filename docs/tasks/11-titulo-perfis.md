# Cartão 11: tela de título e perfis

Área de teste: `Menu`. Arquivos seus: tudo em `Core/Menu/` (pasta nova). Namespace `Bento.Core`. Pode usar (sem editar) `Core/Hud/Icons.cs`, `Core/Hud/UiKit.cs`, `Core/Save/*`, `Core/Platform/*`.

## Objetivo
A primeira tela do jogo, para quem não lê: um botão grande de jogar, três perfis, o botão do óculos e a área dos pais.

## O que criar
### `Core/Menu/TitleScreen.cs` (`MonoBehaviour`)
`public static TitleScreen Create(GameContext game, ISaveStore store, Transform parent)`. Canvas Screen Space Overlay próprio (`sortingOrder` 150), fundo de cor sólida azul-céu, sem texto.
- Três perfis embaixo, no centro: círculos grandes (laranja, azul, roxo) com um rostinho de robô (dois olhos brancos). O perfil escolhido tem anel amarelo. Perfil com save (`store.Exists(slot)`) mostra uma `star` pequena. Começa escolhido o primeiro perfil que tem save, ou o 0.
- Botão jogar: círculo amarelo grande no centro com o ícone `play`.
- Botão óculos: no canto inferior direito, ícone de óculos (desenhe dois anéis lado a lado com `Icons.Get("ring")`). Só aparece se `ShowGoggles` for verdadeiro. Tocar alterna `Goggles` (ligado = anel amarelo em volta).
- Engrenagem dos pais: canto superior direito, ícone `gear` pequeno. Só abre segurando 2 s (crianças não abrem sem querer): mostre um anel que se enche enquanto segura. Abre o `ParentsPanel`.
- Com joystick ou teclado (leia `game.Input.Frame`): `Move.x` troca de perfil (uma troca por empurrão), `JumpPressed` joga, `SwitchToolPressed` alterna o óculos.
- `public event Action<int, ViewMode> PlayRequested` (slot e modo). `public int Slot`, `public bool Goggles`, `public bool ShowGoggles { get; set; }`, `public void Show()`, `public void Hide()`, `public bool Visible`.
- Crie um `EventSystem` com `InputSystemUIInputModule` se não houver.

### `Core/Menu/ParentsPanel.cs` (`MonoBehaviour`)
Painel por cima do título. Aqui pode haver texto curto em português, porque é para adultos.
- Dois controles deslizantes (`UnityEngine.UI.Slider`): "Música" e "Sons", de 0 a 1. `public event Action<float> MusicChanged`, `SfxChanged`. Valores guardados em `PlayerPrefs` (`bento.music`, `bento.sfx`), padrão 0.35 e 1.
- Para cada perfil com save: botão "Apagar perfil N" que pede um segundo toque para confirmar ("Tem certeza?") e chama `store.Delete(slot)`.
- Botão "Fechar". `public void Open()`, `public void Close()`, `public bool IsOpen`.
- `public static float SavedMusic`, `public static float SavedSfx` (leem `PlayerPrefs`).

## Testes obrigatórios
PlayMode `Tests/PlayMode/Menu/MenuPlayTests.cs` (`TestKit.Game`, `MemorySaveStore`, `ScriptedInput`):
1. Sem saves, `Slot == 0`; com save só no slot 2, `Slot == 2`.
2. `Move.x = 1` por um quadro e depois 0 passa ao próximo perfil; manter apertado por 10 quadros troca só uma vez.
3. `JumpPressed` dispara `PlayRequested` com o slot e `ViewMode.Screen`; com `Goggles` ligado, `ViewMode.Goggles`.
4. `ShowGoggles = false` desliga o botão do óculos.
5. `ParentsPanel`: mudar o slider de música dispara `MusicChanged` e grava em `PlayerPrefs`; apagar perfil precisa de dois cliques e então `store.Exists` é falso. Limpe as chaves de `PlayerPrefs` no fim.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
