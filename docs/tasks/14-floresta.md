# Cartão 14: primeiro mundo, a Floresta (conteúdo)

Área de teste: `Content`. Arquivos seus: `Resources/Stories/nave-do-bipe/` (pasta nova) e `Tests/EditMode/Content/`. Você não escreve código de jogo, só JSON e um teste que valida o conteúdo.

## Objetivo
O primeiro nível de verdade da historinha "A nave do Bipe": a nave caiu na Floresta e perdeu o motor. A criança aprende, nesta ordem, a andar, pular, coletar, usar a mola, capturar bichos com a bolha, e termina achando as peças do motor.
Público: 6 anos, não lê. Nada pode exigir precisão. Todo buraco tem no máximo 1 célula de largura (2 m; o pulo alcança uns 4 m). Cair nunca pune: há um `checkpoint` antes de cada desafio.

## O que criar
### `Resources/Stories/nave-do-bipe/story.json`
`{"id":"nave-do-bipe","title":"A nave do Bipe","levels":["floresta"]}`

### `Resources/Stories/nave-do-bipe/levels/floresta.json`
Formato: leia `Assets/Bento/Core/Level/LevelDef.cs` e use `Resources/Stories/playground/levels/parquinho.json` como exemplo. Tema `forest`, `cell` 2, `step` 1. Mapa de 30 colunas por 22 linhas. Todas as linhas de `height` e de `things` com exatamente 30 caracteres.
Desenhe o percurso em cinco áreas ligadas, do sul (linhas de baixo) para o norte:
1. **Clareira de chegada** (plana, altura 0): `S`, 6 porcas em fila mostrando o caminho, a nave caída é um `prop` (`model=rocket_baseA`... confira com `ls Assets/VrBento/Resources/Kenney/` qual modelo de foguete ou nave existe e use esse; se não houver nenhum, use `block` com `w=3;h=4;d=3;color=d0d0e0`).
2. **Degraus**: uma subida de alturas 1 e 2 com porcas em cima, e um buraco de 1 célula com uma porca flutuando no meio (ensina o pulo). `checkpoint` antes.
3. **Molas**: um platô de altura 5 que só se alcança com `spring` (`height=6`). Em cima, a primeira `gear` e um `chest`.
4. **Campina dos bichos**: área plana grande com um `pen` no centro, 2 `creature` `species=bunny;behavior=wander`, 2 `creature` `species=fox;behavior=shy`, 1 `creature` `species=frog;behavior=jumper`, um `powerup` `stat=speed`. `checkpoint` na entrada.
5. **Oficina e final**: um `workshop` (`ability=double_jump;cost=15`), um lago raso de 3x3 para atravessar, e do outro lado um degrau de altura 3 que só o pulo duplo alcança, com as duas últimas `gear` e uma `zone` (`id=motor;w=4;h=3;d=4`).
Espalhe 45 porcas no total (as 15 da oficina precisam ser fáceis de juntar antes de chegar nela), 3 `gear`, 2 `spring`, 3 `checkpoint`.
Missões, nesta ordem:
- `andar`: `collect:nut` x6 (ícone `nut`).
- `pular`: `checkpoint:*` x2 (ícone `flag`).
- `bichos`: `deliver:*` x3 (ícone `paw`).
- `oficina`: `ability:double_jump` x1 (ícone `jump`).
- `motor`: `collect:gear` x3 (ícone `gear`), depois `zone:motor` x1 (ícone `star`).

### `Tests/EditMode/Content/ContentLevelsTests.cs`
Valida TODO nível de TODA historinha em `Resources/Stories` (use `Resources.LoadAll<TextAsset>("Stories")` e separe os que têm `"height"` no texto):
1. `height` e `things` têm o mesmo número de linhas, e todas as linhas têm o mesmo comprimento.
2. Existe exatamente um `S`, numa célula com chão.
3. Toda letra de `things` diferente de `.` e `S` está na legenda.
4. Nenhuma coisa está sobre buraco (`.` em `height`).
5. Todo `type` da legenda e de `entities` está nesta lista de mecânicas conhecidas: `collectible`, `nut`, `gear`, `spring`, `checkpoint`, `zone`, `hazard`, `block`, `prop`, `creature`, `pen`, `powerup`, `ability`, `chest`, `workshop`.
6. Todo `goal` de missão tem a forma `palavra:algo` com palavra em `collect`, `deliver`, `bubble`, `zone`, `signal`, `ability`, `checkpoint`.
7. Para cada passo `collect:nut` ou `collect:gear`, o nível tem pelo menos essa quantidade daquela coisa (conte as letras da legenda no mapa e some `amount` de baús do mesmo `kind`).
8. Nenhum buraco tem mais de 1 célula de largura na direção leste-oeste ou norte-sul quando há chão dos dois lados (vale só para níveis de tema diferente de `playground`).
9. Vizinhas com diferença de altura maior que 2 degraus só são aceitas se houver um `spring` a até 2 células de distância, ou se a diferença for de 3 (pulo duplo). Diferenças de 4 ou mais sem mola por perto falham. (Vale só para tema diferente de `playground`. Bordas do platô que não fazem parte do caminho também contam, então ponha a mola perto.)
`floresta.json` precisa passar em todos.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito. No relatório, cole o mapa `height` e o mapa `things` finais.
