# Cartão 51: mais variedade nas cinco fases de um mundo antigo

Você revisa as cinco fases de UM mundo que já existe (o seu prompt diz qual: `floresta`, `caverna`, `lago` ou `montanha`).
Leia antes: `CLAUDE.md`, `docs/level-design.md` inteiro (inclusive "Peças dos biomas"), `tools/levels/levelkit.py` e os cinco roteiros `tools/levels/<mundo>_<n>.py`.

## O que o dono disse depois de jogar

"Jogar várias fases iguais cansa e precisamos de desafios diferentes dentro das fases. Joguei duas de floresta aberta e já deu uma cansada."

## O que fazer

- Só edite `tools/levels/<mundo>_<n>.py` (n de 1 a 5) e os JSON que eles geram. Nada de código, testes, `story.json` ou outras fases. Mantenha o id, o tema, o tamanho e os itens escondidos (`secret`) de cada fase.
- Em cada fase, troque campo aberto por caminho com trechos: pelo menos 4 trechos bem diferentes em sequência, cada um com um desafio próprio, e um `checkpoint` no começo de cada trecho. Paredes de terreno alto, valas e água separam os trechos, para a criança não cortar caminho.
- As cinco fases do mundo não podem ter o mesmo desenho: mude a forma do percurso de uma para outra (anel, serpente, espiral, torre, ilhas).
- Acrescente em cada fase pelo menos duas peças novas que combinem com o mundo, apresentadas sozinhas e em lugar seguro na primeira vez que aparecem no mundo:
  - floresta: `mud`, `vinewall`, `lilypad`, `crumble` (tronco podre)
  - caverna: `crumble`, `icicle` (estalactite), `geyser`, `lava` só nas fases 4 e 5 e com caminho largo ao lado
  - lago: `lilypad`, `mud`, `drift` (jangada), `geyser` (chafariz)
  - montanha: `ice`, `snowball`, `icicle`, `updraft`
- Dois ou três `heart` por fase em lugares que pedem um desvio.
- **Fase mais curta** (pedido novo do dono: "as fases ficaram um pouco longas e com os desafios muito repetitivos"): 5 a 7 missões e 4 a 6 minutos. Corte o que repete: se a fase pede a mesma coisa duas vezes (pegar porcas de novo, outro bicho igual), fique só com a melhor. O teste agora exige 5 missões ou mais.
- Missões: sem repetir o mesmo tipo de meta duas vezes seguidas; aproveite as que existem e reordene pela rota nova.
- A fase 1 da floresta é a primeira do jogo e tem o tutorial: mantenha o começo dela simples e plano (os primeiros 30 segundos), e só depois varie.
- Não deixe a fase mais difícil que hoje nas fases 1 e 2.

## Como trabalhar

1. Uma fase por vez: edite o roteiro, rode `python3 tools/levels/<mundo>_<n>.py` (grava o JSON e imprime o mapa; olhe o mapa).
2. `tools/test.sh edit` (espera a vez se outro Unity estiver rodando; rode em segundo plano e aguarde). Precisa terminar com `TEST OK`. `ReachabilityTests` confere as fases do `story.json`, inclusive as suas: se reprovar, leia `Assets/Bento/Tests/EditMode/Content/ReachabilityTests.cs` para ver como ele trata cada peça e conserte a fase, sem entortar o desenho.
3. No fim: `git add tools/levels Assets/Bento/Resources/Stories && git commit -m "feat(content): mais variedade nas fases do mundo <mundo>"`. Sem push.

Relatório curto: para cada fase, a forma do percurso e os trechos em uma linha, as peças novas usadas, as últimas linhas de `tools/test.sh edit`, e o que não conseguiu conferir (você não vê o jogo).
