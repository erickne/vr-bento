# Cartão 13: cenário, céu e sombras

Área de teste: `Scenery`. Arquivos seus: `Core/Scenery/` (pasta nova) e duas edições pequenas em `Core/Level/LevelBuilder.cs` e `Core/Level/LevelTheme.cs` (descritas abaixo). Namespace `Bento.Core`.

## Objetivo
O nível deixa de ser uma laje lisa: ganha árvores, pedras e flores conforme o tema, nuvens, e uma sombra redonda embaixo de tudo o que se mexe (sem ela é difícil julgar o pulo).

## O que criar
### `Core/Scenery/BlobShadow.cs` (`MonoBehaviour`)
`public static BlobShadow Attach(Transform target, float radius)`. Um disco escuro (cilindro de altura 0.01, cor preta com 60% de cinza: `new Color(0.12f, 0.14f, 0.12f)`) que NÃO é filho do alvo (para não girar nem escalar junto): é filho do pai do alvo.
- Em `LateUpdate`: `Physics.Raycast` do alvo (0.3 m acima da posição dele) para baixo, até 12 m, ignorando gatilhos e colisores que pertençam ao próprio alvo. O disco fica 0.02 m acima do ponto. O raio encolhe com a altura: `radius * Mathf.Lerp(1f, 0.45f, altura / 6f)`. Sem chão embaixo, esconde.
- Se o alvo for destruído, a sombra se destrói.

### `Core/Scenery/ScenerySet.cs`
Classe com o que cada tema usa: `string[] Trees`, `string[] Rocks`, `string[] Small` (flores, cogumelos, grama), `float TreeSize`, `int TreesPer100Cells`, `int RocksPer100Cells`, `int SmallPer100Cells`.
`public static ScenerySet For(string theme)`. Escolha nomes de modelos que existem em `Assets/VrBento/Resources/Kenney/` (rode `ls` e leia a lista inteira antes). `playground` e `forest`: árvores e flores; `cave`: pedras e cogumelos, sem árvores; `lake`: plantas e pedras; `mountain`: pinheiros e pedras. Tema desconhecido usa `playground`.

### `Core/Scenery/SceneryBuilder.cs` (classe estática)
`public static Transform Build(LevelDef def, Transform root, int seed)` cria um filho `Scenery` e espalha os modelos com `Art.Model`:
- Só em células com chão (não em buraco nem água) e que estejam vazias no mapa `things` (`.`), e nunca na célula do `S` nem nas 8 vizinhas dela.
- Árvores e pedras só em células da borda do mapa ou vizinhas de um buraco de borda... simplifique: árvores só em células cuja distância até a borda do mapa é 0 ou 1; pedras e miúdos em qualquer célula livre. Uma coisa grande por célula.
- Posição dentro da célula com deslocamento aleatório de até 30% do lado; rotação aleatória; tamanho variando mais ou menos 20%. Árvores e pedras com `solid: true`.
- Determinístico: mesmo `seed`, mesmo resultado (`new System.Random(seed)`).
- Nuvens: 12 nuvens (3 a 5 esferas brancas achatadas cada) entre 25 e 40 m de altura, espalhadas até 1.5 vez o tamanho do nível. Tema `cave` não tem nuvens.
- Devolve o `Transform` criado. `public static int LastTreeCount`, `LastRockCount`, `LastSmallCount` NÃO: sem estado estático. Em vez disso devolva os números num componente `SceneryInfo` (`MonoBehaviour` simples com `Trees`, `Rocks`, `Small`, `Clouds`) colocado no objeto `Scenery`.

### Edições permitidas
- `LevelBuilder.Build`: depois de criar o chão, chame `SceneryBuilder.Build(def, Root, def.id.GetHashCode())`. Use um hash estável: some os códigos dos caracteres de `def.id` (o `GetHashCode` de string muda entre execuções).
- `LevelTheme`: nada obrigatório; só mexa se precisar de uma cor nova.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Scenery/SceneryPlayTests.cs`:
1. `BlobShadow` sob um alvo a 3 m do `TestKit.Floor()`: depois de 2 quadros o disco está em y entre 0 e 0.05 e mais estreito que com o alvo a 0.5 m.
2. Sem chão embaixo, a sombra fica inativa. Destruir o alvo destrói a sombra no quadro seguinte.
3. `SceneryBuilder.Build` no `parquinho` (carregue com `LevelLoader`): há pelo menos 4 árvores, nenhuma coisa sólida a menos de 2.5 m do ponto de partida (`S`), e nenhum objeto de cenário sobre célula de buraco ou água.
4. Mesmo seed duas vezes dá as mesmas posições; seed diferente dá posições diferentes.
5. Tema `cave` não cria nuvens nem árvores.
6. Os testes do cartão 04 continuam passando (rode tudo).

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
