# Cartão 31: equipamentos, skins e itens escondidos

Área de teste: `Wardrobe`. Arquivos seus: pasta nova `Core/Cosmetics/` (`Cosmetic.cs`, `CosmeticCatalog.cs`, `Wardrobe.cs`), `Core/Player/PlayerAvatar.cs` (só acrescentar pontos de encaixe e troca de cor), `Mechanics/Items/Secret.cs` com uma linha de registro em `Mechanics/Items/ItemMechanics.cs`, e `App/WardrobeScreen.cs`. Não edite `GameApp.cs`.

## Objetivo
A criança acha equipamentos e skins escondidos pelos mundos e monta o personagem do jeito dela numa sala antes de jogar. Cada lugar mostra o que já foi achado e o que falta. Sem texto: só ícones, formas, cores e números. Leia `Core/Player/PlayerAvatar.cs`, `App/AlbumScreen.cs` (modelo de tela com retratos e silhuetas) e `Core/Hud/UiKit.cs`.

## O que criar
### Catálogo (`Core/Cosmetics`)
- `Cosmetic`: `Id`, `Slot` (`head`, `back`, `feet`, `body`, `trail`), `World` (`floresta`, `caverna`, `lago`, `montanha`), e um construtor de visual `Action<Transform>` ou a cor do corpo.
- `CosmeticCatalog.All`: 24 itens fixos, 6 por mundo, feitos por código com `Art.Part`/`Art.Cone` (4 a 10 peças cada, sem colisor). Sugestão: `head` chapéu de explorador, capacete de mineiro com lanterna, coroa de folhas, touca de mergulho, gorro de neve, capacete de astronauta, orelhas de coelho, chifres de cabra; `back` mochila-foguete, asas de morcego, casco de tartaruga, capa vermelha, cilindro de mergulho, mochila de alpinista; `feet` botas de mola, pés de pato, botas de neve, patins; `body` (só cor: duas cores) verde-floresta, cinza-pedra, azul-lago, branco-neve; `trail` (rastro de partículas simples atrás dos pés) folhas, bolhas. Ajuste para fechar 6 por mundo.
- `CosmeticCatalog.Find(id)`, `ForWorld(world)`, `ForSlot(slot)`.
- `Wardrobe` (classe comum, recebe `GameContext`): guarda tudo no inventário, que já entra no save: achado = `Inventory.Get("skin:<id>") > 0`; em uso = `Inventory.Get("wear:<slot>:<id>") > 0` (um por slot; trocar zera o anterior com `Inventory.Set`). Métodos: `Owns(id)`, `Unlock(id)`, `Worn(slot)`, `Wear(id)` (só se `Owns`), `Clear(slot)`, `Apply(PlayerAvatar)` que veste o boneco com o que está em uso, `OwnedCount(world)`, `TotalCount(world)`. Escuta `SecretFound` e chama `Unlock`. `IDisposable`.

### `PlayerAvatar`
Acrescente, sem mudar o que existe: `public Transform HeadAnchor`, `BackAnchor`, `FeetAnchor` (filhos da cabeça, do tronco e da raiz, que acompanham a animação), `public void SetBodyColors(Color main, Color accent)` (troca o azul e o laranja do macacão; guarde os renderizadores ao construir) e `public void ResetBodyColors()`. Os testes do `Avatar` continuam passando.

### `Secret` (`secret`)
Argumentos: `id` (obrigatório, um id do catálogo).
- Um baú-presente pequeno e brilhante girando devagar, com o próprio item em miniatura flutuando em cima. Se o item já é da criança, aparece apagado e translúcido (cinza) e não faz nada.
- Ao encostar (1.1 m): publica `SecretFound { Id = id }`, toca `Cue.PowerUp`, solta partículas (veja como outra peça faz) e some. `public bool Found`. Não responde a meta de missão (é opcional).

### `WardrobeScreen` (`App`)
Tela cheia sobre fundo de nave, no molde do `AlbumScreen`: `Create(Transform parent)`, `Show(Wardrobe wardrobe)`, `Hide()`, `event Action BackRequested`, `Button BackButton`.
- No meio, o personagem grande girando devagar (retrato ao vivo com uma câmera própria para `RenderTexture`, numa camada longe do mundo, como o álbum faz), já vestido com o que está em uso.
- À esquerda, cinco abas de slot com ícone. À direita, a grade dos itens do slot: achado = quadrinho claro com o retrato do item; não achado = silhueta escura com um cadeado; em uso = borda amarela. Tocar num achado veste e atualiza o personagem na hora; tocar no que está em uso tira.
- Em cima, quatro contadores, um por mundo, com o ícone do mundo e `achados/total` em números.
- Para os testes: `public IReadOnlyList<Button> Tiles`, `public string SelectedSlot`, `public void SelectSlot(string)`.
- Funciona com toque e com joystick/teclado (esquerda e direita trocam o item, cima e baixo trocam a aba, pulo veste, interagir volta), lendo `Game`... a tela não tem `GameContext`: receba um `IInput` opcional em `Create`.

## Testes obrigatórios
EditMode `Tests/EditMode/Wardrobe/WardrobeTests.cs`: catálogo tem 24 ids únicos, 6 por mundo, todo slot tem ao menos 2; `Unlock` + `Wear` + `Worn`; `Wear` de item não achado não faz nada; trocar no mesmo slot deixa um só; `SecretFound` desbloqueia; um `Wardrobe` novo sobre o mesmo inventário lê o mesmo estado.
PlayMode `Tests/PlayMode/Wardrobe/WardrobePlayTests.cs`: `secret` publica `SecretFound` uma vez e some; `secret` de item já achado não publica; `Apply` põe filhos nos pontos de encaixe e `Clear` + `Apply` tira; `SetBodyColors` muda a cor de ao menos um renderizador; a tela mostra 24 quadrinhos somando as abas, tocar num achado faz `Worn` devolver o id e tocar de novo limpa; item não achado não veste.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
