# Cartão 20: bichos com cara, patas e vida

Área de teste: `Critter`. Arquivos seus: `Mechanics/Capture/CreatureLook.cs` (novo) e uma troca pequena em `Mechanics/Capture/Creature.cs` (só a parte "Visual": `BuildVisual` passa a chamar `CreatureLook.Build`). Namespace `Bento.Mechanics`.

## Objetivo
Os bichos são duas bolas com olhos. Cada espécie precisa ser reconhecível de longe por uma criança de 6 anos e parecer viva: patas que andam, orelhas e rabo que balançam, olhos que piscam, susto quando a criança chega perto. Sem assets: `Art.Part` e `Art.Cone`.

## O que criar
### `Mechanics/Capture/CreatureLook.cs` (`MonoBehaviour`)
`public static CreatureLook Build(Transform visualRoot, string species, Color color)`: monta o bicho como filho de `visualRoot` e devolve o componente (colocado no próprio `visualRoot`). Tamanho total em torno de 0.8 m, pés em y = 0, olhando para +Z.
- `fox`: corpo alongado laranja, peito e ponta do rabo brancos, focinho pontudo com nariz preto, orelhas triangulares com miolo escuro, rabo grosso (pivô na base) que balança, 4 patas escuras.
- `bunny`: corpo redondo branco, orelhas compridas (pivôs) com miolo rosa, rabinho de pompom, bochechas, nariz rosa, 4 patas curtas; anda aos pulinhos (o corpo sobe 0.12 m a cada passo).
- `bird`: corpo oval azul, barriga clara, bico laranja, duas asas (pivôs nos lados) que batem quando se move, crista de 3 penas, 2 pernas finas laranja.
- `frog`: corpo largo verde, barriga clara, olhos grandes no alto da cabeça, boca larga (uma faixa escura fina), 4 patas dobradas; quando se move estica as de trás.
- Espécie desconhecida: um bichinho roxo redondo com duas antenas.
- Vida, medindo o próprio movimento no mundo por diferença de posição a cada quadro (como o `PlayerAvatar` faz em `Core/Player/PlayerAvatar.cs`: leia como modelo): patas balançam em pares cruzados com amplitude e frequência proporcionais à velocidade; parado, respira (escala y do corpo mais ou menos 3%, 0.5 Hz) e o rabo ou as orelhas mexem devagar; pisca a cada 2 a 5 s.
- `public void SetScared(bool scared)`: olhos crescem 30% e as orelhas (ou crista, ou antenas) ficam em pé. `public void SetHappy(bool happy)`: dá pulinhos no lugar (0.15 m, 3 Hz). `Creature` chama `SetScared` quando entra em fuga ou é preso na bolha (veja os estados que já existem no arquivo) e `SetHappy` quando é entregue no cercado; se não houver um ponto claro para isso no código, chame só onde for óbvio e conte no relatório.
- Para os testes: `public float StepDegrees`, `public int Blinks`, `public bool Scared`, `public bool Happy`, `public int PartCount`.
- No máximo 22 peças por bicho (são muitos na tela). Materiais compartilhados pelo `Art.Paint` (já é assim).

## Testes obrigatórios
PlayMode `Tests/PlayMode/Critter/CritterPlayTests.cs`:
1. Para cada espécie (`fox`, `bunny`, `bird`, `frog`, `x`): `Build` cria entre 8 e 22 peças e nenhuma tem colisor.
2. As quatro espécies conhecidas têm silhuetas diferentes: a caixa envolvente (`Renderer.bounds` somadas) difere em pelo menos uma dimensão por mais de 0.05 m entre quaisquer duas.
3. Movendo a raiz a 2 m/s por 0.5 s, `StepDegrees` passa de 10; parado por 0.5 s, volta a menos de 3.
4. `SetScared(true)` liga `Scared` e aumenta a escala dos olhos; `SetHappy(true)` faz a altura do corpo variar ao longo de 0.5 s.
5. Em 6 s, `Blinks` é pelo menos 1.
6. Os testes antigos de captura (cartão 06) continuam passando.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
