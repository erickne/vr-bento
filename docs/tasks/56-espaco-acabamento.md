# Cartão 56: acabamento da Historinha 2 e guia de criação (leva 10, parte 3)

A Historinha 2 (`Resources/Stories/espaco/`, cartão 55) entrou sem alterar o motor, e isso está provado e commitado. Agora o motor **pode** mudar, para fechar o que ficou faltando. Leia `CLAUDE.md`, `docs/pacotes.md`, `docs/tasks/55-historinha-2.md` e veja a foto `docs/img/fases/sheet-espaco.jpg`.

## O que fazer

1. **Personagem com cor de verdade.** Na foto a astronauta "laranja" aparece quase toda branca/cinza, só com braços e mochila coloridos. Veja `Core/Player/PlayerAvatar.SetCharacter` e `CharacterDef`: `body` precisa pintar o macacão inteiro (tronco, braços e pernas) e o capacete continua claro, de modo que os três personagens de `espaco` (laranja, rosa, verde) sejam diferentes entre si e do azul da primeira historinha à primeira vista, na fase e nos pedestais da abertura. Os robôs da primeira historinha não podem mudar de aparência.
2. **Ícones dos tesouros e do jato** em `Core/Hud/Icons.cs`: `crystal`, `firestone`, `candy`, `jetpack`, no mesmo estilo dos 26 que existem. Faça as missões de `espaco` mostrarem esses ícones em vez da estrela (veja como uma missão escolhe o ícone; se for por tipo de meta, acrescente o mapeamento por dados, não por `if` com nome de historinha).
3. **Cartões de história por historinha.** Hoje a introdução e o final (`StoryCard`) contam a queda da nave do Bipe em qualquer historinha. Torne isso dado da historinha (`story.json`: por exemplo `intro` e `ending` como listas de quadros escolhidos entre os desenhos que o `StoryCard` já sabe fazer, mais um ou dois quadros novos simples para o espaço: nave decolando, nave entre planetas). `nave-do-bipe` fica exatamente como está. Sem texto para a criança.
4. **Mapa por mundo.** `GameApp.LevelsPerWorld = 5` quebra as 9 fases em 5 + 4. Torne o tamanho da página dado da historinha (`story.json`: `levelsPerPage`, padrão 5); `espaco` usa 3.
5. **Tom do cenário em `themes.json`**: aceite `rockTint` e `treeTint` (cores), que o cartão 55 não conseguiu definir.
6. **Guia de criação** em `docs/guia-de-criacao.md`, em português simples, para o dono do jogo (programador, mas novo neste código): passo a passo, com um exemplo mínimo completo de cada, de como criar (a) uma historinha, (b) um personagem, (c) um item de guarda-roupa, (d) uma mecânica nova, (e) uma fase com o `levelkit`, e como testar e fotografar cada um. Aponte para `docs/pacotes.md` e `docs/level-design.md` em vez de repetir tabelas. Confira cada passo contra o código antes de escrever.

## Como terminar

- `tools/check.sh` com `CHECK OK`; `tools/test.sh` (todos) com `TEST OK` (hoje 205 de lógica e 325 de jogo; nenhum apagado ou afrouxado; acrescente testes para os itens 1 a 5).
- Fotos com `tools/shot.sh lua-1 <pasta> espaco` e `tools/shot.sh floresta-1 <pasta>`: olhe o personagem, os ícones das missões, a abertura e o mapa das duas historinhas.
- Commit final: `feat(espaco): cores do personagem, ícones, cartões e mapa por historinha; guia de criação`. Sem push.

Relatório curto: o que mudou por item, o que viu nas fotos, últimas linhas dos testes, o que não conseguiu conferir.
