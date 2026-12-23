# Cartão 39: água viva, neve limpa e chão com mais vida

## Arquivos (só estes)

- `Assets/VrBento/Resources/Shaders/Water.shader` (novo), `Assets/VrBento/Resources/Shaders/Terrain.shader`, `Assets/Bento/Core/Art/Art.cs` (acréscimos), `Assets/Bento/Core/Level/LevelBuilder.cs` (só a parte da água e do material do chão), testes em `Tests/PlayMode/Look/WaterPlayTests.cs`. Nenhuma textura baixada.

## O que faz

- Água: hoje é um plano de cor chapada. Faça um shader com ondinhas que se mexem (deslocamento leve de vértice ou só de cor), brilho do sol e cor que muda com o tema (lago azul, caverna verde-escuro). Espuma clara perto das margens só se for barata (sem textura de profundidade). Translúcida só se não der ordenação errada com os objetos.
- Neve: no tema `mountain` a textura de grama tingida de branco aparece como um chuvisco colorido. Corrija: neve branca e macia, com azulado leve na sombra, sem ruído colorido. Confira também `cave` (rocha roxa) e `lake` (areia): a textura não pode parecer chiado.
- Chão com mais vida no `forest`: variação suave de tom em manchas grandes, para o gramado não parecer um tapete repetido. Sem custo relevante.


## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs que você abre com a ferramenta de leitura de arquivo. Fotografe ANTES de mudar qualquer coisa (para comparar) e DEPOIS, em pelo menos `floresta-1`, `floresta-4` (noite), `caverna-1`, `lago-1` e `montanha-1`. Olhe as fotos de verdade e ajuste até ficar bom: nada estourado de claro, nada preto, a criança e os objetos continuam fáceis de ver. O jogo roda num iPad: nada de efeito caro (sem render textures extras, sem laços longos no shader, sem mais de uma passada extra por objeto).

Regras: leia `CLAUDE.md`. Para este cartão vale uma exceção à regra 9: você pode criar e editar os arquivos em `Assets/VrBento/Resources/Shaders/` listados acima. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
