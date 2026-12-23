# Cartão 17: segundo mundo, a Caverna (conteúdo)

Área de teste: `Content`. Arquivos seus: `Resources/Stories/nave-do-bipe/levels/caverna.json`, `Resources/Stories/nave-do-bipe/story.json`, e, se precisar, casos novos em `Tests/EditMode/Content/ContentLevelsTests.cs`. Só JSON e teste.

## Objetivo
O segundo nível da historinha "A nave do Bipe": a segunda peça da nave (a antena) caiu numa caverna de cristais. A criança chega já com pulo duplo. Aqui ela aprende o item de pulo alto, o ímã, plataformas mais altas e bichos novos. Público: 6 anos, não lê; nada exige precisão; cair nunca pune.

## Como desenhar
Leia primeiro `Resources/Stories/nave-do-bipe/levels/floresta.json` (é o modelo de qualidade: um percurso guiado em áreas ligadas por corredores, cercado por paredes) e `Assets/Bento/Core/Level/LevelDef.cs`. Leia os argumentos das mecânicas em `docs/tasks/05-mecanicas-basicas.md`, `06-captura.md`, `07-itens.md`.
Regras do mapa (o teste de conteúdo reprova o resto):
- Tema `cave`, `cell` 2, `step` 1, 30 colunas por 22 linhas, toda linha com 30 caracteres. Linha 0 é o norte.
- Altura `9` é parede de cenário: cerca todo o percurso, ninguém sobe. Toda a borda do mapa é `9`.
- Pulo simples sobe 1 degrau, pulo duplo sobe 2. Diferença maior entre vizinhas caminháveis exige `spring` a até 2 células.
- Buraco (`.`) com chão dos dois lados tem no máximo 1 célula. Água (`~`) é rasa e atravessável.
- Nada em cima de buraco. Um só `S`.
Cinco áreas, do sul para o norte, com um `checkpoint` na entrada de cada uma a partir da segunda:
1. **Entrada**: `S`, 6 porcas em fila.
2. **Escadaria de cristal**: degraus de 2 em 2 (pulo duplo) até altura 4, com porcas; descida do outro lado.
3. **Lago subterrâneo**: água 4x4 com 3 ilhotas de altura 1 e um `powerup` `stat=magnet` na entrada; 10 porcas espalhadas sobre a água e as ilhotas (o ímã puxa).
4. **Salão dos bichos**: área plana com `pen` no centro, 2 `creature` `species=bat;behavior=shy`, 2 `species=mole;behavior=wander`, 1 `species=frog;behavior=jumper`. Se `bat` ou `mole` não existirem no código (confira em `Assets/Bento/Mechanics/Capture/Creature.cs` quais espécies têm visual), use as que existem.
5. **Torre da antena**: um `powerup` `stat=jump` na base, um platô de altura 7 alcançado por `spring` (`height=8`), com as 3 `gear` e a `zone` (`id=antena;w=4;h=3;d=4`) em cima; um `chest` (`kind=nut;amount=10`) num canto.
Total: 40 porcas no mapa, 3 `gear`, 4 `checkpoint`, pelo menos 2 `spring`.
Missões, nesta ordem: `entrar` (`collect:nut` x6, ícone `nut`), `escada` (`checkpoint:*` x2, ícone `flag`), `lago` (`collect:nut` x10, ícone `magnet`), `bichos` (`deliver:*` x3, ícone `paw`), `antena` (`collect:gear` x3 ícone `gear`, depois `zone:antena` x1 ícone `star`).
Gere o mapa com um script (Python) que desenha retângulos, como foi feito na floresta, e confira as contagens no próprio script antes de gravar.

### `story.json`
`"levels":["floresta","caverna"]`.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam (não afrouxe nenhuma regra do teste para o nível passar), e o commit está feito. No relatório, cole os mapas `height` e `things`.
