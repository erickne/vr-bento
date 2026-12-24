# Pacotes: uma historinha nova sem mexer no motor

Uma historinha é uma pasta `Assets/Bento/Resources/Stories/<id>/` com:

- `story.json`: quem é a historinha e quais fases ela tem;
- `themes.json` (opcional): temas novos;
- `levels/<fase>.json`: as fases (formato de `Core/Level/LevelDef.cs`);
- mecânicas novas, se precisar, em classes de `Assets/Bento/Mechanics` (veja "Pacote de mecânicas").

Nada em `Core/` nem em `App/` muda. Exemplo pronto: `Assets/Bento/Tests/PlayMode/Pacotes/Resources/Stories/pacote-teste/`.

## story.json

| Campo | Para quê |
|---|---|
| `id` | nome da pasta (obrigatório) |
| `title` | nome para quem programa; a criança não lê |
| `listed` | `true` aparece para a criança escolher na abertura |
| `test` | `true` só aparece em teste (`StoryCatalog.Listed(true)`) |
| `order` | ordem no seletor (menor primeiro; padrão 100) |
| `icon` | ícone do botão no seletor (um nome de `Core/Hud/Icons.cs`) |
| `color` | cor do botão, `#RRGGBB` |
| `levels` | ids das fases, na ordem do mapa |
| `mechanics` | nomes de mecânicas que as fases usam; o App avisa no log se faltar algum |
| `characters` | personagens próprios (abaixo); sem eles valem os três robôs de sempre |
| `levelsPerPage` | fases por tela do mapa (padrão 5, no máximo 7) |
| `intro`, `ending` | quadros da abertura e do final, em ordem: `crash`, `repair`, `liftoff`, `cruise`, `party` (`Core/Menu/StoryFrames.cs`); sem eles, `crash` e `repair` |

Personagem: `id`, `body` (macacão), `accent` (mochila), `visor`, `head` (`round`, `square` ou `tall`) e `scale`
(tamanho do desenho; o corpo que colide não muda). Os personagens se repetem em roda pelos três perfis.
Personagem de historinha veste a criança também dentro das fases; os robôs de sempre só colorem os pedestais.
Personagem de historinha veste o macacão inteiro (tronco, barriga, quadril, braços e pernas na cor de `body`);
o capacete fica claro. Evite `body` branco ou cinza.

```json
{
  "id": "espaco", "title": "Viagem ao espaço", "listed": true, "order": 2,
  "icon": "star", "color": "#7A4DE0",
  "levels": ["lua-1", "lua-2"],
  "mechanics": ["nut", "jetpack"],
  "characters": [{ "id": "lunar", "body": "#33CC88", "accent": "#FFEE55", "visor": "#552288", "head": "square", "scale": 1.1 }]
}
```

Com uma historinha listada a abertura fica como sempre. Com duas ou mais aparece no alto uma fileira de botões
(cor e ícone, sem texto). A escolha fica no perfil; cada historinha guarda o seu progresso à parte
(`SaveData.stories`, `Core/Save/StoryProgress.cs`), então trocar não apaga nada. A dificuldade é do perfil.

## themes.json

`{ "themes": [ {...}, ... ] }`. Cada tema parte de outro (`from`, padrão `playground`) e troca só o que disser.
Cor vazia, número ausente e lista ausente ficam como no tema de partida. Os temas do jogo não podem ser trocados.

| Campo | O quê |
|---|---|
| `id`, `from`, `hour` | nome; tema de partida; hora do céu: `Day`, `Morning`, `Cold`, `Dusk`, `Night`, `Underground` |
| `top`, `side`, `water`, `sky`, `fog`, `zenith`, `sun`, `light`, `cloudColor`, `cloudShade`, `waterFoam` | cores `#RRGGBB` |
| `fogStart`, `fogEnd`, `dark`, `clouds`, `stars`, `sunScale`, `waterGlow`, `waterWaves`, `waterGlint` | números (metros, 0..1) |
| `trees`, `rocks`, `small`, `onWater` | peças de cenário |
| `treeSize`, `rockSize`, `smallSize` | tamanho em metros; `treesPer100`, `rocksPer100`, `smallPer100`, `waterPer100`: quantas por 100 células |
| `skyClouds` | `0` sem nuvens no céu, `1` com; `cloudTint`: cor das nuvens |
| `treeTint`, `rockTint`, `smallTint` | tom das árvores, pedras e plantinhas, `#RRGGBBAA` (`AA` = quanto da cor entra) |
| `ground` | chão no jeito de outro tema (textura, brilho, neve, veios) |
| `border`, `borderLow`, `borderHigh` | paredão no jeito de outro tema, e as duas cores dele |
| `particles` | camadas de partículas; `["none"]` = nenhuma |
| `ambience` | som de fundo; `music`: pastas de `Resources/Music` tocadas em sequência |

Nome que não existe (peça, partícula, som, tema) é ignorado com aviso no log.

```json
{ "themes": [ {
  "id": "lua", "from": "mountain", "hour": "Night",
  "top": "#D9D9E6", "side": "#8C8C99", "sky": "#0D0D26", "fog": "#0D0D26",
  "trees": ["rock_tallA"], "rocks": ["craterLarge", "@puff"], "small": ["rocksSmall"],
  "ground": "ice", "border": "cave", "particles": ["sparkles"], "ambience": "night", "music": ["night"]
} ] }
```

### Nomes que existem

- Temas (para `from`, `ground`, `border`): `forest`, `cave`, `night`, `lake`, `mountain`, `dusk`, `desert`,
  `volcano`, `ice`, `swamp`, `clouds`, `playground`.
- Peças feitas por código: `@bones`, `@drybush`, `@burnt`, `@crystal_hot`, `@crystal_ice`, `@iceblock`, `@snowpine`,
  `@igloo`, `@twisted`, `@bigshroom`, `@reeds`, `@lilypad`, `@puff`, `@star`, `@balloon`.
- Peças do Kenney (`Assets/VrBento/Resources/Kenney`): `alien`, `astronaut`, `barrel`, `cactus_short`, `cactus_tall`,
  `crater`, `craterLarge`, `flower_purpleA`, `flower_redA`, `flower_yellowA`, `grass_large`, `log`, `meteorFull`,
  `meteorHalf`, `mushroom_*`, `plant_bush*`, `robot`, `rock_large*`, `rock_small*`, `rock_tall*`, `rocks`,
  `rocksSmall`, `rocksTall`, `satelliteDish`, `stump_old`, `tree_*` (veja a pasta para a lista inteira).
- Peças novas do cartão 69 (`Assets/Bento/Resources/Kenney`, CC0, licenças em `docs/licenses/`): mais árvores
  (`tree_detailed*`, `tree_tall*`, `tree_plateau*`, `tree_pineTall*_detailed`...), pedras e paredões (`rock_small*`,
  `rock_tall*`, `stone_*`, `cliff_*`), plantas, toras e tocos (`plant_bush*`, `grass_leafs*`, `log_stack*`, `stump_*`),
  acampamento e cerca (`tent_*`, `campfire_*`, `fence_*`, `canoe`, `crop_*`, `statue_*`), e duas subpastas com
  textura de paleta (o `Art.Model` separa a malha pelas cores): `Town/...` (lanterna, carroça, bandeira, poço...) e
  `Pirate/...` (barril, caixote, baú, barquinho).
- Campos novos do `ScenerySet` em C# (cartão 69; ainda sem chave no `themes.json`): `TreeTints` (tons de árvore variando por célula), `Under` (mato baixo,
  sem colisor, na borda ou em cima das paredes), `UnderFill`, `UnderSize`, e `WallRock` (cor das pedras facetadas
  que cobrem a face das paredes de cenário). Nenhum deles muda onde as árvores e as nuvens ficam.
- Partículas: `leaves`, `pollen`, `motes`, `glints`, `snow`, `fireflies`, `sand`, `sparks`, `ash`, `flakes`,
  `glitter`, `swamp-fireflies`, `bubbles`, `sparkles`.
- Sons de fundo: `forest`, `cave`, `lake`, `mountain`, `night`, `desert`, `volcano`, `ice`, `swamp`, `clouds`.

## Pacote de mecânicas

Uma classe no assembly `Bento.Mechanics` que implementa `IMechanicPack` (com construtor sem argumentos)
é achada sozinha uma vez por partida (`MechanicPacks.RegisterAll`). Não precisa mexer no App.

```csharp
[UnityEngine.Scripting.Preserve]   // o iOS não pode jogar a classe fora
public sealed class SpaceMechanics : IMechanicPack
{
    public void Register(MechanicRegistry registry)
    {
        registry.Register("jetpack", c => MechanicBehaviour.Create<Jetpack>(c, "Jetpack"));
    }
}
```

## Gravidade e jato

Pedidos de um quadro, como `RequestTerrain` e `RequestRise`: quem pede repete a cada quadro enquanto vale.

- `Player.RequestGravity(0.3f)`: gravidade da zona (multiplica a gravidade no ar; 0.3 é Lua). Vale o menor pedido.
  O impulso do pulo não muda, então o pulo vai mais alto e cai mais devagar.
- `Player.RequestThrust(40f)`: jato em m/s², só no ar e com o botão de pulo segurado, até
  `MotorSettings.ThrustMaxRiseSpeed` (4 m/s). Vale o maior pedido.

```csharp
private void Update()
{
    if (PlayerWithin(Radius)) Game.Player.RequestGravity(MoonGravity);
}
```

## Peças do espaço (`Mechanics/Space`, historinha `espaco`)

| Nome | O que faz | Argumentos |
|---|---|---|
| `lowgravity` | zona de gravidade baixa (Lua); sem visual | `size=LxC` em células ou `radius` em m; `g` (0.3); `top` (40 m) |
| `jetpack` | mochila a jato: pega encostando, vai para as costas; segurar o pulo no ar empurra (22 m/s² por 2 s de tanque); o tanque enche ao pisar no chão | `thrust`, `tank` |
| `fuelpad` | plataforma de combustível: enche o tanque na hora | `size=LxC` (1x1) |
| `sticky` | caramelo: anda devagar e pula baixo em cima | `size=LxC` (2x2) |
| `bouncy` | gelatina: quica sozinho sempre na mesma altura | `size=LxC` (2x2), `height` de 3 a 6 m (4), `color` |
| `crystal`, `firestone`, `candy` | tesouros dos três mundos (coletáveis com esses tipos) | `amount` |

Missões: `collect:jetpack`, `collect:crystal`, `collect:firestone`, `collect:candy`.
O teste de alcance entende a Lua (dentro de `lowgravity`: sobe 4 degraus, cruza 3 células), o jato (depois de alcançar a
mochila: sobe 3, cruza 3), o caramelo (não sobe nada) e a gelatina (como mola). Os números ficam em
`Tests/EditMode/Content/ContentStories.cs`.
