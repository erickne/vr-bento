# Cartão 37: save em arquivo com versão, e tempo de sessão na área dos pais

Leia `CLAUDE.md`, tudo em `Core/Save/`, `Core/Menu/ParentsPanel.cs`, `Core/Menu/TitleScreen.cs`, os testes em `Tests/EditMode/Save/` e `Tests/PlayMode/Menu/`.

## Arquivos (só estes)

- `Assets/Bento/Core/Save/FileSaveStore.cs` (novo), `SaveData.cs` (só acrescentar o campo `version`), `Core/Play/SessionClock.cs` (novo), `Core/Menu/ParentsPanel.cs` (acréscimos).
- `Assets/Bento/Tests/EditMode/Save/FileSaveStoreTests.cs`, `Tests/EditMode/Play/SessionClockTests.cs`, e acréscimos em `Tests/PlayMode/Menu/MenuPlayTests.cs` se preciso.

## Save

`FileSaveStore : ISaveStore`, mesmo contrato do `PlayerPrefsSaveStore`. Construtor `FileSaveStore(string folder)`; o app vai passar `Application.persistentDataPath`. Um arquivo por espaço: `save-<slot>.json`, com `"version": 2` e os mesmos dados. Gravação segura: escreve em `save-<slot>.json.tmp` e troca (`File.Replace` ou apagar e mover), para queda de energia não corromper. Leitura: arquivo ausente devolve o que o contrato manda para "sem save"; JSON quebrado ou versão maior que a conhecida: renomeia para `save-<slot>.bad-<n>.json`, devolve "sem save" e não lança. Migração: `static void Migrate(ISaveStore from, ISaveStore to)` copia cada espaço que existe em `from` e ainda não existe em `to` (o app chama uma vez com o `PlayerPrefsSaveStore` antigo); não apaga o antigo. Sem `Resources.Load`, sem estático de jogo.

## Tempo de sessão

`SessionClock` (classe pura, sem `MonoBehaviour`): `Tick(float dt)` soma só enquanto `Playing` é verdadeiro; `float TodaySeconds`, `float SessionSeconds`; guarda o total do dia em `PlayerPrefs` (`bento.play.<yyyyMMdd>`) a cada 30 s somados e em `Flush()`; o relógio do dia entra por parâmetro (`Func<DateTime>`), para teste; `int LimitMinutes` (0 = sem limite, salvo em `PlayerPrefs`), `bool OverLimit`.

`ParentsPanel`: uma linha nova com ícone de relógio (desenhe com `UiKit`: círculo e dois ponteiros) e o número de minutos jogados hoje, e ao lado botões `-` e `+` para o limite (passos de 10 min, de 0 a 120; 0 aparece como o símbolo de infinito ou um traço). `ParentsPanel.Bind(SessionClock clock)`. Só números e ícones.

## Testes

Grava e lê de volta igual; arquivo quebrado vira `.bad-1.json` e devolve vazio sem lançar; versão 99 idem; `Migrate` copia o que falta e não sobrescreve; nada de `.tmp` sobrando depois de gravar. Relógio: soma só jogando; vira o dia e zera `TodaySeconds`; `OverLimit` com limite 10 e 601 s; `Flush` grava.
