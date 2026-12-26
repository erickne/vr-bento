# VR Bento: regras para quem programa aqui

Jogo de plataforma e captura (vilões de desenho animado, sem sangue e sem morte) para uma criança de 6 anos que ainda não lê.
Unity 6000.3.31f1, Built-in RP, Input System, C# 9. Joga-se na tela (toque ou joystick, terceira pessoa)
e, opcionalmente, no óculos Cardboard (primeira pessoa). O plano completo está em `docs/tasks/README.md`.

## As três camadas

| Camada | Pasta | Pode citar | Papel |
|---|---|---|---|
| Motor | `Assets/Bento/Core` (`Bento.Core`) | só Unity | personagem, câmera, comandos, nível, missões, HUD, som, save |
| Mecânicas | `Assets/Bento/Mechanics` (`Bento.Mechanics`) | Core | peças de jogo: coletável, mola, bicho, bolha, item |
| App | `Assets/Bento/App` (`Bento.App`) | Core e Mechanics | liga tudo e escolhe a historinha |
| Conteúdo | `Assets/Bento/Resources/Stories/<historinha>` | nada (é JSON) | níveis e missões |

O Core nunca cita `Bento.Mechanics` nem `Bento.App`. O conteúdo cita mecânicas pelo nome registrado, nunca por classe.
`tools/check.sh` reprova quem quebra isso.

## Contratos que já existem (leia antes de escrever)

- `Core/Events/GameEvents.cs`: todos os eventos. Mecânicas publicam em `Game.Events`; missões, HUD, som e save escutam.
- `Core/Game/GameContext.cs`: os serviços da partida (`Events`, `Inventory`, `Mechanics`, `Audio`, `Input`, `Player`, `Camera`, `LevelRoot`).
- `Core/Input/InputFrame.cs`: `InputFrame`, `IInputSource`, `IInput`.
- `Core/Player/IPlayer.cs`, `Core/Player/PlayerAbilities.cs` (`Ability`, `Stat`).
- `Core/Camera/ICameraRig.cs`.
- `Core/Level/LevelDef.cs` (formato do nível), `MechanicRegistry.cs` (`SpawnContext`), `MechanicBehaviour.cs` (base de toda mecânica).
- `Core/Audio/IAudio.cs` (`Cue` tem os nomes dos sons).
- `Core/Art/Art.cs`: `Art.Paint`, `Art.Part`, `Art.Cone`, `Art.Model`. Todo visual é feito por código com isso.
- `Core/Util/Params.cs`: argumentos `"chave=valor;chave=valor"`.
- `Core/Testing/Fakes.cs`: `TestKit.Game(...)`, `FakePlayer`, `ScriptedInput`, `FakeCamera`, `TestKit.Floor()`, `TestKit.At(...)`.

Não mude a assinatura de nada disso. Se o contrato não basta, pare e escreva no seu relatório final o que falta.
Acrescentar um evento novo em `GameEvents.cs` ou uma constante nova em `Cue` é permitido só se o seu cartão disser.

## Regras de código

1. Tudo é montado por código. Não crie cenas, prefabs, ScriptableObjects nem assets binários. Só `.cs`, `.json` e os `.meta` que o Unity gerar.
2. Nada de estado estático de jogo (singletons, listas estáticas de objetos). Tudo chega pelo `GameContext`. Cache estático de material ou malha pode.
3. Nenhum texto para a criança ler. Só ícones, formas, cores e números.
4. Vilões existem (perseguem, assustam, roubam peças), mas sem sangue e sem morte: bichos nunca se machucam, a criança nunca "morre". Cair, encostar num perigo ou ser pega chama `Player.Respawn()`.
5. Mecânica percebe a criança por distância (`PlayerWithin`), não por `OnTriggerEnter`.
6. Números de ajuste (velocidades, raios, tempos) ficam em constantes ou campos no topo da classe, com nome e unidade.
7. Sem `Find`, sem `FindObjectOfType`, sem `Camera.main`, sem `Time.timeScale`, sem `Resources.Load` fora de `Art` e do carregador de nível.
8. Um `MonoBehaviour` por arquivo; o arquivo tem o nome da classe. Comentários e documentação em português, curtos, dizendo o porquê.
9. Não instale pacotes e não edite `Packages/`, `ProjectSettings/`, `Assets/VrBento/` nem arquivos fora dos listados no seu cartão.
10. Toda classe pública tem `/// <summary>` de uma linha.

## Testes

- Teste de lógica pura: `Assets/Bento/Tests/EditMode/<Area>/`. Teste que precisa de quadros, física ou `Update`: `Assets/Bento/Tests/PlayMode/<Area>/`, com `[UnityTest]`.
- Namespace `Bento.Tests`. O nome da classe de teste começa com o nome da área do cartão, para não colidir com outro cartão.
- Em PlayMode, crie tudo dentro do teste e destrua no fim (`Object.Destroy` nos objetos criados, inclusive `game.LevelRoot` e `player.Body`).
- Use tempo de jogo, não relógio de parede: `yield return null` ou `new WaitForSeconds`. Nenhum teste passa de 10 segundos.

## Comandos

```bash
tools/check.sh
```
Compila tudo em 2 segundos, sem Unity. Rode a cada mudança. Precisa terminar com `CHECK OK`.

```bash
tools/test.sh
```
Roda os testes no Unity (1 a 5 minutos; espera se outro Unity estiver rodando). Precisa terminar com `TEST OK`.
Rode antes de dar o trabalho por pronto. Ele também gera os `.meta` dos seus arquivos novos: faça commit deles.

## Como entregar um cartão

1. Trabalhe só na pasta do seu worktree. Não troque de ramo.
2. Leia o cartão inteiro e os contratos que ele cita.
3. Escreva o código e os testes. `tools/check.sh` a cada passo; `tools/test.sh` no fim.
4. `git add -A && git commit -m "feat(<área>): <o que faz>"` no seu ramo. Sem push, sem PR.
5. Relatório final curto: o que ficou pronto, a saída de `tools/test.sh`, e o que você não conseguiu ou achou estranho.
   Não diga que passou se não rodou.

## Conferência antes de instalar

**Ninguém instala sem APROVADO.** Antes de instalar em qualquer aparelho:

```bash
tools/conferir.sh            # confere a pasta de trabalho; termina em APROVADO ou REPROVADO e grava o resultado
tools/conferir.sh --verificar # sai com 0 só se este commit já foi APROVADO (o instalador deve chamar isto)
```

É uma conferência curta do que mudou, não a bateria do Unity (`tools/test.sh`). Ela roda, nesta ordem: compilação (`tools/check.sh`),
regras fixas (`tools/conferencia/regras.py`, sem Unity), o robô que joga e tira fotos (`tools/conferencia/robo.sh`) e o revisor separado
(`tools/conferencia/revisor.sh`, roteiro em `docs/conferencia/revisor.md`). O resultado fica em `tools/.out/conferencia/<commit>/` e
uma linha em `tools/.out/conferencia/registro.tsv`.

- Cada pedido do Erick vira um item em `docs/conferencia/criterios.json` (o que pediu, como se confere, última prova). Pedido novo entra lá no mesmo dia.
- O que o Erick corrigir uma vez vira regra em `regras.py`: não volta. Modelos e limites ficam só em `docs/conferencia/config.json`.
- Mudou id ou passos de missão? Declare em `docs/conferencia/save-migracoes.json` (fase/missão: motivo) ou a conferência reprova. `regras.py --atualizar-baseline` regrava a base depois de instalar.
- Conferir um commit já feito sem mexer na pasta: `tools/conferir.sh --ref <commit>`.
