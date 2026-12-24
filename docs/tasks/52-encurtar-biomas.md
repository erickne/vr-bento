# Cartão 52: fases dos biomas novos mais curtas e menos repetitivas

Você revisa as três fases de UM bioma novo (o seu prompt diz qual: `deserto`, `vulcao`, `gelo`, `pantano` ou `nuvens`).
Leia antes: `CLAUDE.md`, `docs/level-design.md` (inclusive "Peças dos biomas"), `tools/levels/levelkit.py` e os três roteiros `tools/levels/<bioma>_<n>.py`.

## O que o dono disse depois de jogar

"As fases ficaram um pouco longas e com os desafios muito repetitivos."

## O que fazer

- Só edite `tools/levels/<bioma>_<n>.py` (n de 1 a 3) e os JSON que eles geram. Nada de código, testes, `story.json` ou outras fases. Mantenha id, tema e o item escondido (`secret` com o mesmo `item=`) de cada fase.
- Cada fase passa a ter 5 a 7 missões e 4 a 6 minutos (hoje têm 10 a 12 missões). Corte trechos e missões que repetem o que a fase já pediu; fique com os trechos mais diferentes entre si e com as peças próprias do bioma. Pode encolher o mapa (até 44x30 células) ou deixar o resto fechado por terreno alto: o que importa é o caminho ficar mais curto.
- Sem dois trechos seguidos do mesmo tipo e sem duas missões seguidas com o mesmo tipo de meta. Nas três fases do bioma, a forma do percurso é diferente (anel, serpente, torre, espiral, ilhas).
- Mantenha: um `checkpoint` por trecho, dois `heart` por fase, a fase 1 apresentando cada peça do bioma sozinha e em lugar seguro, a fase 3 como a mais difícil.
- O teste exige 5 missões ou mais e que tudo seja alcançável na ordem das missões.

## Como trabalhar

1. Uma fase por vez: edite o roteiro, rode `python3 tools/levels/<bioma>_<n>.py` e olhe o mapa impresso.
2. `tools/test.sh edit` (espera a vez se outro Unity estiver rodando; rode em segundo plano e aguarde). Precisa terminar com `TEST OK`. `ReachabilityTests` agora confere as suas fases (elas estão no `story.json`): se reprovar, leia `Assets/Bento/Tests/EditMode/Content/ReachabilityTests.cs` e conserte a fase.
3. No fim: `git add tools/levels Assets/Bento/Resources/Stories && git commit -m "feat(content): fases do bioma <bioma> mais curtas"`. Sem push.

Relatório curto: para cada fase, forma do percurso, trechos e número de missões antes e depois; as últimas linhas de `tools/test.sh edit`; o que não conseguiu conferir (você não vê o jogo).
