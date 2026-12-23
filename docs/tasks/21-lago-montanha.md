# Cartão 21: terceiro e quarto mundos, o Lago e a Montanha (conteúdo)

Área de teste: `Content`. Arquivos seus: `Resources/Stories/nave-do-bipe/levels/lago.json`, `montanha.json`, e `story.json`. Só JSON.

## Objetivo
Fechar a historinha "A nave do Bipe" com quatro mundos. No Lago a criança acha as asas da nave; na Montanha, o combustível, e a nave decola. Público: 6 anos, não lê; nada exige precisão; cair nunca pune.

## Como desenhar
Leia `floresta.json` e `caverna.json` na mesma pasta (são o padrão de qualidade: percurso guiado em áreas ligadas por corredores, cercado de paredes de altura `9`), `Assets/Bento/Core/Level/LevelDef.cs`, `Assets/Bento/Tests/EditMode/Content/ContentLevelsTests.cs` (todas as regras que o nível precisa cumprir) e os argumentos das mecânicas em `docs/tasks/05-mecanicas-basicas.md`, `06-captura.md`, `07-itens.md`.
Regras: 30 colunas por 22 linhas, `cell` 2, `step` 1, linha 0 é o norte, borda toda `9`; pulo simples sobe 1, duplo sobe 2, mais que isso exige `spring` a até 2 células; buraco com chão dos dois lados tem no máximo 1 célula; um só `S`; `checkpoint` na entrada de cada área a partir da segunda. O ponto de partida precisa de pelo menos 4 células livres atrás da criança (a câmera fica 6.5 m atrás): use o campo `"spawnYaw"` (graus; 0 = norte, 90 = leste) para a criança nascer olhando para o caminho e com espaço às costas.
Espécies que existem: `fox`, `bunny`, `bird`, `frog`. Comportamentos: `wander`, `shy`, `jumper`.

### `lago.json` (tema `lake`)
Ideia: muita água rasa (`~`) e ilhas. Áreas: (1) praia de chegada com 6 porcas; (2) arquipélago: 5 ilhas de altura 1 ou 2 espalhadas num lago grande, ligadas por água rasa, com porcas sobre a água e um `powerup` `stat=magnet` logo no começo; (3) ilha dos bichos: `pen` e 3 `frog` `jumper` e 2 `bird` `shy`, com `powerup` `stat=speed`; (4) cachoeira: degraus de 2 em 2 até altura 6 com água em cada patamar, `spring` como atalho; (5) ninho no alto (altura 6): 3 `gear`, um `chest` e a `zone` `id=asas`.
Missões: `praia` (`collect:nut` x6, `nut`), `ilhas` (`collect:nut` x12, `magnet`), `bichos` (`deliver:*` x4, `paw`), `subida` (`checkpoint:*` x2, `flag`), `asas` (`collect:gear` x3 `gear`, depois `zone:asas` x1 `star`). 45 porcas no mapa.

### `montanha.json` (tema `mountain`)
Ideia: subida em espiral até o cume, com neve. Áreas: (1) base com 6 porcas e uma `workshop` `ability=glide;cost=20`; (2) trilha em degraus de 1 e 2 que sobe de 0 a 4, com um buraco de 1 célula por lance; (3) platô dos bichos em altura 4: `pen`, 2 `fox` `shy`, 2 `bunny` `wander`, 1 `bird` `shy`; (4) paredão: três `spring` em sequência (alturas 4 para 6 para 8... como a altura máxima é dígito, use platôs em 4, 6 e 8, cada um alcançado pelo `spring` do anterior com `height` suficiente), `powerup` `stat=jump` no meio; (5) cume em altura 8: 3 `gear` e a `zone` `id=decolar` (`w=5;h=4;d=5`), com um `prop` de foguete se existir modelo (confira `ls Assets/VrBento/Resources/Kenney/ | grep -i -E "rocket|ship|craft"`), senão um `block` `w=3;h=5;d=3;color=d0d0e0`.
Atenção: paredes são `9`, então um platô de altura 8 vizinho de parede `9` tem diferença de 1 e a criança subiria na parede. Deixe os platôs de altura 7 ou 8 cercados por buraco (`.`) de 1 célula ou por células de altura 0 a 5 em vez de encostar na parede. Mesma atenção para qualquer chão de altura 7 ou 8.
Missões: `base` (`collect:nut` x6, `nut`), `trilha` (`checkpoint:*` x2, `flag`), `bichos` (`deliver:*` x4, `paw`), `paredao` (`collect:gear` x3, `gear`), `decolar` (`zone:decolar` x1, `star`). 45 porcas no mapa (20 fáceis antes da oficina).

### `story.json`
`"levels":["floresta","caverna","lago","montanha"]`.

Gere os mapas com um script Python que pinta retângulos numa grade iniciada em `9` (guarde o script fora do repositório), conferindo contagens e que tudo está sobre chão caminhável. Confira o caminho célula a célula entre as áreas.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam (não afrouxe nenhuma regra do teste), e o commit está feito. No relatório, cole os mapas `height` e `things` dos dois níveis e o caminho entre as áreas.
