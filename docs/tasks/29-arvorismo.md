# Cartão 29: circuito de arvorismo

Área de teste: `Adventure`. Arquivos seus: pasta nova `Mechanics/Adventure/` (`Zipline.cs`, `RopeBridge.cs`, `Stumps.cs`, `SwingRope.cs`, `AdventureMechanics.cs`). Namespace `Bento.Mechanics`. Não edite nenhum arquivo existente.

## Objetivo
As fases novas têm trechos altos ligados por peças de arvorismo. Leia `Mechanics/Basics/Spring.cs`, `MovingPlatform.cs` e `Core/Level/MechanicBehaviour.cs` como modelo. `IPlayer.Held`: enquanto verdadeiro a criança não cai nem anda, e a peça move `Player.Body` (use `Physics.SyncTransforms()` depois). Sempre devolva `Held = false` ao soltar e em `OnDestroy`.

## O que criar (registro em `AdventureMechanics.Register`)
### `Zipline` (`zipline`)
Argumentos: `dx`, `dy`, `dz` (onde o cabo termina, em relação ao começo; padrão `dx=12;dy=-3`), `speed` (7 m/s).
- Dois postes de 2.2 m e um cabo fino entre os topos (cilindro esticado). Uma roldana amarela no começo.
- A criança encosta na roldana (a menos de 1 m do pé do poste de partida, no chão ou no ar) e é levada: `Held = true`, pendurada 1.3 m abaixo do cabo, acelerando suave até `speed`. No fim solta com `Player.Launch` na direção do cabo (4 m/s) e a roldana volta ao começo em 1.5 s.
- Pulo no meio solta na hora (cai onde estiver). `public bool Riding`, `public float Progress` (0 a 1).

### `RopeBridge` (`ropebridge`)
Argumentos: `length` (8), `width` (1.4), `yaw`, `gaps` (lista de índices de tábua que faltam, separados por vírgula, ex. `3,4,9`).
- Uma tábua a cada 0.8 m, cada uma com `BoxCollider` próprio, menos as de `gaps`. Duas cordas de corrimão, só visuais. As tábuas balançam de leve (até 3 graus) só no visual; o colisor não se mexe.
- `public int PlankCount` (as que existem).

### `Stumps` (`stumps`)
Travessia de troncos. Argumentos: `count` (5), `gap` (distância entre centros, 2.2 m), `yaw`, `rise` (quanto cada tronco sobe em relação ao anterior, 0), `radius` (0.6), `h` (altura do tronco abaixo do topo, 6).
- Cilindros com colisor; o topo do primeiro fica no y da peça.

### `SwingRope` (`swing`)
Argumentos: `length` (4 m), `yaw` (plano do balanço), `arc` (graus para cada lado, 50).
- Corda pendurada num galho (o ponto da peça é o galho, no alto). Balança sozinha como pêndulo. Quando a criança chega a menos de 0.9 m da ponta, no ar, a corda segura (`Held = true`) e a leva; pulo solta com `Player.Launch` na velocidade da ponta mais 3 m/s para cima. Solta sozinha depois de 6 s. Depois de soltar, não segura de novo por 1 s.
- `public bool Holding`.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Adventure/AdventurePlayTests.cs` (`TestKit.Game`, `TestKit.At`, `FakePlayer`, `ScriptedInput`):
1. `zipline` com `dx=8;dy=-2;speed=8`: criança no começo vira `Riding`, `Held` verdadeiro; em 2 s chegou a menos de 1.5 m do fim em x, `Held` falso e houve um `Launch`.
2. Pulo no meio da tirolesa solta: `Held` falso no quadro seguinte.
3. `ropebridge` com `length=8;gaps=2,3`: `PlankCount` é o total menos 2; raio para baixo acerta uma tábua que existe e não acerta onde falta.
4. `stumps` com `count=4;rise=0.5`: quatro colisores, o último 1.5 m acima do primeiro.
5. `swing`: criança parada na ponta, no ar, vira `Holding`; com pulo solta, `Held` falso e `Launch` com y positivo.
6. Destruir a peça com a criança segurada devolve `Held = false`.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
