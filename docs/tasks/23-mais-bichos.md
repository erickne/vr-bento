# Cartão 23: oito bichos novos

Área de teste: `Zoo`. Arquivo seu: `Mechanics/Capture/CreatureLook.cs` (só acrescentar). Namespace `Bento.Mechanics`.

## Objetivo
Há quatro espécies (`fox`, `bunny`, `bird`, `frog`) e elas se repetem nos quatro mundos. Cada mundo precisa de bichos próprios. Acrescente oito espécies no mesmo padrão das que existem: leia o arquivo inteiro antes, e siga o jeito de montar (`BuildFox` e companhia), os pivôs, o limite de peças (`MaxParts`) e a animação que já está lá. Não mude o que as quatro espécies antigas fazem.

## Espécies novas (reconhecíveis de longe por uma criança de 6 anos)
- `squirrel` (floresta): marrom-avermelhado, rabo enorme enrolado para cima, orelhas pequenas, barriga creme.
- `hedgehog` (floresta): corpo baixo creme com 5 a 6 espinhos (cones marrons) nas costas, focinho pontudo.
- `bat` (caverna): roxo-escuro, duas asas largas e finas que batem, orelhas grandes pontudas; o corpo fica 0.5 m acima do chão (voa).
- `mole` (caverna): cinza-escuro gordinho, focinho rosa grande, patas da frente largas, olhos minúsculos.
- `duck` (lago): amarelo, bico laranja achatado, asas pequenas, pés laranja.
- `turtle` (lago): casco verde-escuro em cúpula com 3 placas mais claras, cabeça e patas verde-claras; anda devagar (a animação das patas tem metade da frequência).
- `goat` (montanha): branco, dois chifres curvos cinza, barbicha, patas finas.
- `penguin` (montanha): preto com barriga branca, bico e pés laranja, em pé (mais alto que largo), anda balançando de um lado para o outro (rolagem do corpo de mais ou menos 8 graus no ritmo do passo).

Cada uma com olhos que piscam, susto (`SetScared`) e alegria (`SetHappy`) funcionando como nas antigas. A cor passada em `Build` pode ser ignorada para as espécies novas (cada uma tem a sua).

## Testes obrigatórios
PlayMode `Tests/PlayMode/Zoo/ZooPlayTests.cs` (modelo: `Tests/PlayMode/Critter/CritterPlayTests.cs`):
1. Para cada uma das oito: `Build` cria entre 8 e `MaxParts` peças, nenhuma com colisor, e a caixa envolvente total tem entre 0.4 e 1.4 m na maior dimensão.
2. As doze espécies têm silhuetas diferentes duas a duas (caixa envolvente difere em pelo menos uma dimensão por mais de 0.04 m) ou cor principal diferente (cor do material da maior peça).
3. `bat`: a peça mais baixa fica a pelo menos 0.3 m do chão.
4. Movendo a raiz a 2 m/s por 0.5 s, `StepDegrees` passa de 5 em todas as oito.
5. Os testes antigos de `Critter` continuam passando.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
