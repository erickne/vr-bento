# Cartão 06: bichos, bolha e cercadinho

Área de teste: `Capture`. Arquivos seus: tudo em `Mechanics/Capture/` (pasta nova). Namespace `Bento.Mechanics`.

## Objetivo
A captura sem violência: a criança lança uma bolha, o bicho flutua dentro dela e a segue, e é entregue num cercadinho onde fica feliz.
Bicho nunca se machuca nem some. Se a bolha estoura, ele volta para casa.

## O que criar
`Mechanics/Capture/CaptureMechanics.cs`: `public static class CaptureMechanics { public static void Register(MechanicRegistry registry) }` registra `creature` e `pen`.

### `Creature` (`MechanicBehaviour`, nome `creature`)
Argumentos: `species` (`fox`), `behavior` (`wander`), `color` (por espécie), `roam` (4).
- Visual por `Art.Part`, cerca de 0.7 m: corpo (esfera), cabeça, dois olhos, e orelhas conforme a espécie: `fox` laranja com orelhas de cone; `bunny` branco com orelhas compridas; `bird` azul com bico; `frog` verde com olhos no topo; qualquer outra, só corpo e cabeça da cor pedida.
- Estados: `Free`, `Bubbled`, `Delivered`. `public CreatureState State { get; }`, `public string Species { get; }`.
- `Free`, por `behavior`: `wander` passeia a 1.2 m/s até pontos aleatórios dentro de `roam` metros de casa, parando 1 a 2 s. `shy` passeia igual, mas com a criança a menos de 5 m foge na direção oposta a 3.2 m/s (a criança corre a 5.5, então alcança), sem sair de 3 * `roam` de casa. `sleepy` fica parado. `jumper` passeia aos pulinhos de 0.6 m.
- Fica colado no chão: `Physics.Raycast` para baixo a partir de 3 m acima (ignore gatilhos). Sem chão a menos de 1 m abaixo do próximo passo, não dá o passo (não cai em buraco).
- `public void Bubble(Transform follow)`: vira `Bubbled`, publica `CreatureBubbled`, flutua a 1.2 m do chão seguindo `follow` a 1.6 m de distância (mais 0.8 m por posição na fila, o `BubblerTool` informa a posição) com suavização. Visual da bolha: 10 esferas pequenas azul-claras em anel girando em volta dele. Depois de 25 s sem entrega: `Escape()`.
- `public void Escape()`: publica `CreatureEscaped`, toca `Cue.BubblePop`, volta para casa (teleporte direto) e para `Free`.
- `public void Deliver(Vector3 penCenter, float penRadius)`: vira `Delivered`, publica `CreatureDelivered`, vai para um ponto aleatório dentro do cercadinho e fica dando pulinhos felizes ali para sempre.

### `CreatureIndex`
Classe comum (não estática) com a lista dos bichos vivos de uma partida. Um por `GameContext`: guarde num `Dictionary<GameContext, CreatureIndex>` estático fraco? Não. Faça assim: `CreatureIndex.For(GameContext game)` procura um componente `CreatureIndex` (`MonoBehaviour`) em `game.LevelRoot` e cria se não houver. `Creature` se registra em `OnInit` e sai em `OnDestroy`. `public IReadOnlyList<Creature> All`.

### `BubblerTool` (`MonoBehaviour`)
`public static BubblerTool Attach(GameContext game, Transform parent)`. É a ferramenta da mão; o App a liga quando a partida começa.
- Em `Update`, com `game.Input.Frame.UsePressed`, fora da espera de 0.45 s e com `game.Player` e `game.Camera` presentes: dispara.
- Mira: se `Frame.HasAimPoint`, direção = do `AimOrigin` até `AimPoint`. Senão, `AimDirection`, com ajuda: o bicho `Free` mais próximo a até 14 m e dentro de um cone de 30 graus (12 em primeira pessoa) em volta da mira vira o alvo, e a direção aponta para ele.
- Publica `ToolUsed { Tool = "bubbler" }` e toca `Cue.BubbleShot`.
- Cria uma `Bubble`: esfera azul-clara de 0.5 m que voa a 14 m/s por até 16 m. Se tem alvo, persegue o alvo (curva suave). A cada quadro, se algum bicho `Free` está a menos de 0.9 m: `creature.Bubble(game.Player.Body)`, `Cue.BubbleCatch`, e a bolha some. Some também no fim do alcance (`Cue.BubblePop`, volume 0.4).
- No máximo 3 bichos na fila. Com 3, o disparo não captura (a bolha passa direto).
- `public int Carrying { get; }`, `public IReadOnlyList<Creature> Carried`.

### `Pen` (`MechanicBehaviour`, nome `pen`)
Argumentos: `radius` (2.5). Visual: cerca baixa em círculo (12 estacas marrons) com chão de palha (cilindro amarelo fino).
Quando um bicho `Bubbled` está a menos de `radius + 1` do centro: `creature.Deliver(...)` e `Cue.Deliver`.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Capture/CapturePlayTests.cs`, com `TestKit.Game`, `TestKit.Floor`, `FakePlayer`, `FakeCamera` e `ScriptedInput`:
1. Bicho `sleepy` a 6 m na frente; `UsePressed` por um quadro: em até 2 s sai `CreatureBubbled` e `tool.Carrying == 1`.
2. Com `HasAimPoint` apontando para um bicho fora do cone da mira, ele é capturado.
3. Bicho na bolha segue a criança: teleportar a criança 10 m e esperar 2 s deixa o bicho a menos de 4 m dela.
4. Com um `pen` a 3 m, o bicho na bolha é entregue: sai `CreatureDelivered` com a espécie certa, e `Carrying` volta a 0.
5. `Escape()` publica `CreatureEscaped` e devolve o bicho para casa em estado `Free`.
6. `shy`: com a criança a 3 m, depois de 1 s o bicho está mais longe do que estava.
7. `wander` por 3 s não sai de `roam` + 1 m de casa nem atravessa o chão (y perto de 0).

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
