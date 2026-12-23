# Cartão 42: ícones e telas com desenho próprio

Os ícones do HUD e dos menus são formas básicas. Redesenhe para ficarem bonitos e claros para uma criança que não lê.

## Arquivos (só estes)

- `Assets/Bento/Core/Hud/Icons.cs` e os arquivos de desenho que ele usa em `Core/Hud/` (não mude nomes de ícones nem assinaturas), `Core/Hud/UiKit.cs` (acréscimos), testes em `Tests/EditMode/Hud/IconsTests.cs`.

## O que faz

- Cada ícone existente continua com o mesmo nome, desenhado por código em resolução maior (128 px ou mais, bordas suavizadas), com contorno escuro arredondado e um toque de luz, todos no mesmo estilo: porca, engrenagem, pata, bolha, estrela, bandeira, casa, pulo, velocidade, asa, cadeado e os outros que o arquivo tiver. Muitos lugares pintam o ícone com `Image.color`: confira como os ícones são tingidos hoje e não quebre isso (se o ícone é branco para ser tingido, o contorno precisa sobreviver ao tingimento ou ficar de fora nesses casos; decida e explique).
- Ícones novos: `backpack` (mochila), `hanger` (cabide), `ship` (foguete), `clock`, `villain` (carinha zangada simpática), `hand` (mão apontando). Não troque onde os ícones são usados em outros arquivos: eu faço isso depois.
- Painéis: acrescente `UiKit.Card` (borda clara, sombra suave, cantos bem redondos, sprite 9-slice gerado por código). Não mude a aparência de `UiKit.Panel`.
- Para ver o resultado: além de `tools/shot.sh`, monte uma folha com todos os ícones lado a lado num PNG na sua pasta de rascunho (um teste EditMode que grava o PNG serve) e olhe.


## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs que você abre com a ferramenta de leitura de arquivo. Fotografe ANTES de mudar qualquer coisa (para comparar) e DEPOIS, em pelo menos `floresta-1`, `floresta-4` (noite), `caverna-1`, `lago-1` e `montanha-1`. Olhe as fotos de verdade e ajuste até ficar bom: nada estourado de claro, nada preto, a criança e os objetos continuam fáceis de ver. O jogo roda num iPad: nada de efeito caro (sem render textures extras, sem laços longos no shader, sem mais de uma passada extra por objeto).

Regras: leia `CLAUDE.md`. Para este cartão vale uma exceção à regra 9: você pode criar e editar os arquivos em `Assets/VrBento/Resources/Shaders/` listados acima. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
