# Cartão 69: modelos de cenário de uso livre e texturas dos temas fracos

Pedido do dono: modelos prontos, de uso livre, para árvores, pedras, casas e pontes; e as texturas/cenário de floresta, pântano e montanha, que quase não mudaram, e a rocha das cavernas novas, que parece nuvem roxa.

Leia antes: `CLAUDE.md`, `Core/Art/Art.cs` (`Art.Model`, `Art.Ground(theme)`, `Art.Water`), `Core/Look/`, `Core/Scenery/` (`SceneryBuilder`, `DecorProps`, `DecorLandmarks`, paredes de cenário), `Resources/Textures`, os modelos em `Assets/VrBento/Resources/Kenney` e as licenças em `docs/licenses/`, `Mechanics/Castle/CavePart.cs` e `CastleStyle.cs`, `Mechanics/Structures` (casas, pontes), `Mechanics/Adventure` (ponte de corda), `docs/img/elementos/sheet-elementos.jpg` e `docs/img/castelos/sheet-castelos.jpg`.

## O que fazer
1. **Modelos CC0**: baixe só dos sites oficiais da Kenney (kenney.nl) e do Quaternius (quaternius.com), só pacotes com licença CC0, e copie cada licença para `docs/licenses/`. Escolha um conjunto coeso e leve (árvores de vários tipos por bioma, pedras e penhascos, arbustos, troncos, casas e partes de casa, cercas, pontes, barcos, cristais, ruínas). Só os arquivos que forem usados entram no repositório (alvo: menos de 15 MB no total). Nada de dados pessoais nas requisições. Se um site recusar o acesso automático, não insista nem contorne: use os modelos Kenney que já estão no projeto e anote no relatório.
2. **Uso**: árvores, pedras e enfeites dos temas passam a usar os modelos (com variação de tamanho, giro e cor por tema), mantendo posições e colisores para nenhuma fase mudar de traçado; casas e pontes ganham visual novo sem mudar onde se pisa. Tudo por `Art.Model` (amplie se precisar, sem quebrar quem chama), com instâncias baratas para iPad e a opção antiga como reserva se um modelo faltar.
3. **Temas fracos**: floresta, pântano e montanha precisam mudar de verdade nas fotos (chão com mais variação, bordas e paredes de cenário com modelos, vegetação em camadas, cor e luz próprias de cada um). A floresta hoje é um mar de árvores iguais com uma fileira repetida de cabanas junto ao muro: quebre a repetição.
4. **Rocha das cavernas** (`cave`/`cavepart`) e das paredes de caverna: cara de pedra (facetas, estratos, estalactites, cor de rocha com variação), não bolhas.
5. Brilho, névoa por tema e correção de cor ficam de fora (dependem de medir no iPad); anote ideias no relatório.

## Limites
Não edite fases, `Mechanics/Villains`, `Elements`, `Biomes`, `Challenges`, `Tools`, motor do jogador nem personagens (outros agentes estão neles). Em `Mechanics/Castle` só a aparência de rocha/caverna. Posições de árvores e nuvens geradas não podem mudar (testes de alcance das fases).

## Como terminar
`tools/check.sh` e `tools/test.sh` verdes; fotos antes e depois com `tools/shot.sh` de floresta-1, floresta-4, pantano-1, montanha-1, caverna-1, lago-1, deserto-1, gelo-1 e de uma caverna nova, numa folha `docs/img/cenario/sheet-cenario.jpg` (olhe e refaça o que não mudou à vista); tamanho dos arquivos novos; documentação. Commit final `feat(cenario): modelos CC0 e temas refeitos`. Sem push. Relatório curto com fontes e licenças, o que viu nas imagens, últimas linhas dos testes e o que ficou de fora.
