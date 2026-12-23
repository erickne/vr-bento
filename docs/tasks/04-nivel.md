# Cartão 04: construtor de nível

Área de teste: `Level`. Arquivos seus: arquivos novos em `Core/Level/`. Não edite `LevelDef.cs`, `MechanicRegistry.cs` nem `MechanicBehaviour.cs`.
Você também cria `Resources/Stories/playground/levels/parquinho.json`.

## Objetivo
Transformar um `LevelDef` (dois mapas de letras) em chão sólido com alturas, e fazer nascer as coisas do nível pelo `MechanicRegistry`.

## O que criar

### `Core/Level/LevelTheme.cs`
Classe com as cores de um tema: `Top`, `Side`, `Water`, `Sky`, `Fog` (todas `Color`), `FogStart`, `FogEnd` (metros).
`public static LevelTheme For(string name)` com cinco temas: `playground` (grama clara, lateral marrom, céu azul claro), `forest`, `cave` (escuro, roxo e azul), `lake`, `mountain` (branco e azul). Nome desconhecido devolve `playground`.
`FogStart`/`FogEnd`: 40/110, e 18/60 na caverna.

### `Core/Level/TerrainMesher.cs` (classe estática, lógica pura)
`public static Mesh[] Build(LevelDef level)` devolve três malhas: `[0]` tampos, `[1]` laterais, `[2]` água (pode vir vazia).
- Cada célula com altura h >= 0 é uma coluna de `cell` x `cell` metros, do y = -2 até y = h * step, com centro em `level.CellCenter(row, column)`.
- Tampo: um quadrado em y = h * step. Laterais: só as faces expostas, isto é, onde a vizinha é mais baixa ou é buraco (desça a face até o topo da vizinha, ou até -2 se for buraco ou fora do mapa).
- Água (`~`): o chão fica em y = -0.5 (lateral e tampo normais nessa altura) e a malha de água é um quadrado em y = -0.1.
- Normais para fora, triângulos no sentido certo (`RecalculateNormals` depois de montar). Use `mesh.indexFormat = UInt32` se passar de 65 mil vértices.

### `Core/Level/LevelInstance.cs`
```csharp
public sealed class LevelInstance {
    public LevelDef Def; public Transform Root; public Vector3 SpawnPoint; public float SpawnYaw;
    public Bounds Bounds;              // caixa do chão em metros
    public List<GameObject> Spawned;   // o que nasceu pelo registro
}
```

### `Core/Level/LevelBuilder.cs` (classe estática)
`public static LevelInstance Build(GameContext game, LevelDef def, Transform parent)`
1. Cria `Root` (nome `Level:<id>`), filho de `parent`. Faz `game.LevelRoot = Root`.
2. Chão: três objetos filhos com `MeshFilter` + `MeshRenderer` (`Art.Paint` com as cores do tema). Tampos e laterais ganham `MeshCollider`. A água não tem colisor.
3. Tema: `Shader.SetGlobalColor("_VrFogColor", theme.Fog)` e `Shader.SetGlobalVector("_VrFogRange", new Vector4(theme.FogStart, theme.FogEnd, 0, 0))`. Sem isso tudo fica da cor da neblina. Se `game.Camera?.Camera != null`: `clearFlags = SolidColor` e `backgroundColor = theme.Sky`.
4. Mapa `things`: `S` define `SpawnPoint` (centro da célula, no topo do chão). Qualquer outra letra diferente de `.` é procurada na `legend` e nasce com `game.Mechanics.Spawn(type, contexto)` com `Position` = centro da célula no topo do chão, `Parent = Root`, `Args = new Params(args)`. Letra sem legenda: `Debug.LogWarning` e segue.
5. Lista `entities`: nasce em `(x, y, z)` com `yaw` e `args`.
6. Sem `S`: `SpawnPoint` é o centro da primeira célula com chão, e um aviso no log.
7. Adiciona em `Root` um `FallGuard` iniciado com `game` e o y mínimo.
8. Se `game.Player != null`: `Teleport(SpawnPoint, SpawnYaw)` e `RespawnPoint = SpawnPoint`.

`public static void Unload(GameContext game, LevelInstance level)`: destrói `Root` e zera `game.LevelRoot`.

### `Core/Level/FallGuard.cs` (`MonoBehaviour`)
Se `game.Player.Body.position.y` ficar abaixo de (menor altura do nível em metros - 8), chama `game.Player.Respawn()`. `public void Init(GameContext game, float floorY)`.

### `Core/Level/LevelLoader.cs` (classe estática)
`public static LevelDef Load(string story, string level)`: `Resources.Load<TextAsset>($"Stories/{story}/levels/{level}")` e `LevelDef.FromJson`. Devolve null com `Debug.LogError` se não achar.

### `Resources/Stories/playground/levels/parquinho.json`
Um nível de teste de 16 colunas por 12 linhas, tema `playground`, com: área plana de partida com `S`; uma escada de alturas 1, 2, 3; um buraco de 2 células de largura para pular; um lago de 3x2 células; um platô de altura 4.
Legenda (as mecânicas são de outros cartões, só escreva os nomes): `n` = `nut`; `g` = `gear`; `m` = `spring` com `height=5`; `c` = `checkpoint`; `f` = `creature` com `species=fox;behavior=shy`; `b` = `creature` com `species=bunny;behavior=wander`; `p` = `pen`; `v` = `powerup` com `stat=speed`; `d` = `ability` com `id=double_jump`; `o` = `workshop` com `ability=glide;cost=10`.
Espalhe 20 `n`, 3 `g`, 2 `m`, 2 `c`, 2 `f`, 2 `b`, 1 `p`, 1 `v`, 1 `d`, 1 `o`.
Missões: `{"id":"comeco","steps":[{"goal":"collect:nut","count":5,"icon":"nut"},{"goal":"deliver:*","count":2,"icon":"paw"},{"goal":"collect:gear","count":3,"icon":"gear"}]}`.

## Testes obrigatórios
EditMode `Tests/EditMode/Level/LevelMesherTests.cs`:
1. Uma célula `"1"` sozinha: tampo com 4 vértices em y = step, e 4 faces laterais.
2. Duas células `"11"`: não há face lateral entre elas (conte os triângulos das laterais: 6 faces).
3. `"1."`: a célula de buraco não gera nada.
4. `parquinho.json` carrega com `LevelLoader`, os dois mapas têm o mesmo tamanho, e existe exatamente um `S`.
PlayMode `Tests/PlayMode/Level/LevelBuilderPlayTests.cs`:
1. Com `"012"`, um `Physics.Raycast` de cima para baixo no centro de cada célula acerta y = 0, 1 e 2 (erro menor que 0.01) depois de um quadro.
2. Letras da legenda chamam uma mecânica de mentira registrada no teste, com a posição no topo do chão e os argumentos certos.
3. Letra sem legenda e mecânica desconhecida não lançam exceção (use `LogAssert.Expect` para os avisos).
4. Com `FakePlayer` abaixo do limite, `FallGuard` chama `Respawn` (confira `Respawns == 1`).
5. `Build` teleporta a criança para `SpawnPoint`; `Unload` destrói a raiz.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
