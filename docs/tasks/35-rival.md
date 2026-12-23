# Cartão 35: Zuca, o rival que termina amigo

Zuca é um guaxinim esperto que aposta corrida com a criança. Não machuca nem assusta: é um rival de brincadeira. Leia `CLAUDE.md`, `Mechanics/Villains/Villain.cs` (use `VillainMotion` para andar sem cair), `Mechanics/Villains/VillainLook.cs`, `Core/Events/GameEvents.cs`.

## Arquivos (só estes)

- `Assets/Bento/Mechanics/Rival/Racer.cs`, `ZucaLook.cs`, `RivalMechanics.cs` (novos).
- `Assets/Bento/Tests/PlayMode/Rival/RivalPlayTests.cs`.

## A peça `racer`

Args: `path=x,z|x,z|...` (metros a partir de onde nasce, em eixos do mundo; o último ponto é a chegada), `speed=3.6`, `start=5` (distância em que ele percebe a criança), `id=corrida`.

Estados: `Waiting` (parado no começo, acenando: um braço sobe e desce), `Ready` (a criança chegou a `start` metros: ele dá três pulinhos, um por 0,5 s, com `Cue.MissionStep` em cada), `Racing` (corre pelo caminho; se a criança ficar mais de 14 m para trás, ele para e espera olhando para ela até ela chegar a 8 m: a corrida é sempre disputável), `Won` e `Lost`.

Chegada: quem entrar primeiro num raio de 2,5 m do último ponto ganha. Se a criança ganha: `Signal { Name = id + "_won" }`, Zuca chega, bate palmas (pulinhos) e solta 5 porcas (`Collected` não: crie 5 peças `nut` com `Game.Mechanics.Spawn("nut", ...)` em volta dele). Se Zuca ganha: `Signal { Name = id + "_lost" }`, ele comemora 2 s, volta ao começo andando e a corrida pode recomeçar (volta a `Waiting`). Em qualquer caso, depois de uma vitória da criança ele vira `Friend`: segue a criança a 3 m de distância pelo resto da fase, sem atrapalhar (propriedade `bool Friend`). `Answers("signal:" + id + "_won")` é verdadeiro enquanto a criança não ganhou, para a seta do guia apontar a chegada (devolva a posição da chegada no `transform` de um filho chamado `Goal`, e faça o guia mirar nele se o contrato permitir; se não, diga no relatório).

`ZucaLook.Build(Transform parent)`: guaxinim de pé feito com `Art.Part`/`Art.Cone`: corpo cinza, máscara preta nos olhos, rabo listrado (4 anéis), orelhas, olhos grandes e simpáticos, lenço vermelho. Sem colisores. `HeightM`.

`RivalMechanics.Register` registra `racer`.

## Testes

Fica `Waiting` longe; passa a `Ready` e depois `Racing` com a criança perto; para e espera quando a criança fica 15 m atrás; criança na chegada primeiro publica `<id>_won` uma vez, cria 5 porcas e `Friend` fica verdadeiro; Zuca primeiro publica `<id>_lost` e volta a `Waiting`.
