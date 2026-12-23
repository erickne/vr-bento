# Cartão 08: missões e save

Área de teste: `Missions` e `Save`. Arquivos seus: tudo em `Core/Missions/` e `Core/Save/` (pastas novas). Namespace `Bento.Core`.

## Objetivo
Missões escritas em dados que avançam escutando eventos, e o progresso da criança salvo em três perfis.

## O que criar

### `Core/Missions/GoalKey.cs` (classe estática, lógica pura)
`public static bool Matches(string goal, string key)`: `goal` é o texto do nível (`"collect:nut"`, `"deliver:*"`) e `key` é o que aconteceu (`"deliver:fox"`). Igual sem diferenciar maiúsculas, ou mesmo prefixo antes dos dois-pontos com `*` depois.

### `Core/Missions/MissionRunner.cs` (classe comum, `IDisposable`)
`public MissionRunner(GameContext game, string levelId, MissionDef[] missions)` e `public void Start()`.
- Missões em ordem; dentro de cada uma, passos em ordem. Um passo por vez.
- Traduz eventos em chaves e quantidades: `Collected` vira `collect:<Kind>` com `Amount`; `CreatureDelivered` vira `deliver:<Species>`; `CreatureBubbled` vira `bubble:<Species>`; `ZoneEntered` vira `zone:<Zone>`; `Signal` vira `signal:<Name>`; `AbilityGranted` vira `ability:<Ability>`; `CheckpointReached` vira `checkpoint:<Id>`. Os demais valem 1.
- Ao começar um passo: publica `MissionStepStarted { Mission, Step, Icon, Count }`.
- A cada avanço: `MissionProgressed { Mission, Step, Done, Count }` (com `Done` limitado a `Count`).
- Ao completar um passo: toca `Cue.MissionStep` e começa o próximo. Ao completar a missão: `MissionCompleted` e `Cue.MissionDone`. Depois da última missão: `LevelCompleted { Level = levelId }` e `Cue.LevelDone`.
- Sem missões: `Start()` não publica `LevelCompleted` (nível livre).
- `public string CurrentMission`, `public int CurrentStep`, `public int Done`, `public bool Finished`.
- `public void Restore(string missionId, int step)`: recomeça naquele passo, com `Done = 0` (para retomar do save).
- `Dispose()` solta todas as inscrições.

### `Core/Save/SaveData.cs`
`[Serializable] public sealed class SaveData` com: `int version = 1`, `string story`, `string level`, `string mission`, `int step`, `string[] abilities`, `Counter[] inventory` (`[Serializable] Counter { string kind; int total; }`), `string[] completedLevels`, `float respawnX, respawnY, respawnZ`, `bool hasRespawn`.
`ToJson()` e `static SaveData FromJson(string)` com `JsonUtility`. JSON inválido ou vazio devolve null.

### `Core/Save/ISaveStore.cs`
`public interface ISaveStore { SaveData Load(int slot); void Save(int slot, SaveData data); void Delete(int slot); bool Exists(int slot); }`
Mais duas implementações em arquivos próprios: `MemorySaveStore` (dicionário, para testes) e `PlayerPrefsSaveStore` (chave `bento.save.<slot>`, chama `PlayerPrefs.Save()`).

### `Core/Save/SaveService.cs` (classe comum, `IDisposable`)
`public SaveService(GameContext game, ISaveStore store, int slot, string story)`
- `public SaveData Capture(string level, MissionRunner missions)`: lê inventário (`game.Inventory.Counts`), habilidades (`game.Player.Abilities.Permanent`), missão e passo atuais, `RespawnPoint`, e mantém a lista de níveis concluídos.
- `public void Apply(SaveData data)`: `Inventory.Set` para cada contador e `Abilities.Grant` para cada habilidade. Não mexe em nível nem missão (isso é do App).
- `public void Bind(string level, MissionRunner missions)`: daí em diante salva sozinho em `CheckpointReached`, `AbilityGranted`, `MissionCompleted` e `LevelCompleted` (neste último acrescenta o nível em `completedLevels`).
- `public SaveData Current { get; }`, `Dispose()`.

## Testes obrigatórios
EditMode `Tests/EditMode/Missions/MissionsRunnerTests.cs` (publique eventos direto em `game.Events`):
1. `GoalKey.Matches`: `collect:nut` casa com `collect:nut`, não com `collect:gear`; `deliver:*` casa com `deliver:fox`, não com `collect:fox`.
2. Passo `collect:nut` x3: dois eventos de `Amount` 1 e 2 completam; `MissionProgressed.Done` nunca passa de 3.
3. Dois passos: o segundo só conta depois do primeiro (um `deliver` antes da hora é ignorado).
4. Duas missões: a ordem dos eventos publicados é `MissionStepStarted`, ..., `MissionCompleted`, `MissionStepStarted`, ..., `MissionCompleted`, `LevelCompleted`.
5. `Restore("m2", 1)` continua do passo certo.
6. Depois de `Dispose`, eventos não mudam mais nada.
EditMode `Tests/EditMode/Save/SaveServiceTests.cs` (com `FakePlayer` e `MemorySaveStore`):
1. `Capture` seguido de `Apply` num `GameContext` novo devolve o mesmo inventário e as mesmas habilidades.
2. `SaveData` vai e volta por JSON sem perder campos; `FromJson("lixo")` devolve null.
3. Com `Bind`, publicar `CheckpointReached` grava no store; publicar `LevelCompleted` inclui o nível em `completedLevels` sem duplicar.
4. `PlayerPrefsSaveStore`: salvar, `Exists`, carregar e `Delete` no slot 9 (limpe no fim do teste).

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
