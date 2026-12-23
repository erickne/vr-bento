# Cartão 38: céu com sol, lua e nuvens, e luz por hora do dia

Hoje o céu é uma cor chapada. Faça um céu de verdade, barato.

## Arquivos (só estes)

- `Assets/VrBento/Resources/Shaders/Sky.shader` (novo), `Assets/Bento/Core/Look/Sky.cs` (novo), `Core/Look/LookSetup.cs` e `Core/Level/LevelTheme.cs` (acréscimos), testes em `Tests/PlayMode/Look/SkyPlayTests.cs`.

## O que faz

- Skybox procedural por shader: degradê do horizonte ao zênite, disco do sol com halo (ou lua, à noite), nuvens macias de desenho animado que andam devagar (ruído barato, 2 oitavas no máximo), estrelas à noite. Parâmetros por tema.
- `LevelTheme` ganha a hora: `forest` dia claro, `lake` manhã azul, `mountain` dia frio e limpo, `cave` sem céu (teto escuro, sem sol nem nuvens), `night` noite com lua e estrelas, e um tema novo `dusk` (entardecer laranja e rosa) para uso futuro. A cor e a direção da luz principal, a luz ambiente e a névoa acompanham a hora (entardecer: luz baixa e quente; noite: azulada e fraca, sem mudar a regra de escuro do tema `night` que já existe).
- `Sky.Apply(theme)` é chamado por `LookSetup` quando a fase abre; trocar de fase troca o céu. Sem estado estático de jogo (cache de material pode).


## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs que você abre com a ferramenta de leitura de arquivo. Fotografe ANTES de mudar qualquer coisa (para comparar) e DEPOIS, em pelo menos `floresta-1`, `floresta-4` (noite), `caverna-1`, `lago-1` e `montanha-1`. Olhe as fotos de verdade e ajuste até ficar bom: nada estourado de claro, nada preto, a criança e os objetos continuam fáceis de ver. O jogo roda num iPad: nada de efeito caro (sem render textures extras, sem laços longos no shader, sem mais de uma passada extra por objeto).

Regras: leia `CLAUDE.md`. Para este cartão vale uma exceção à regra 9: você pode criar e editar os arquivos em `Assets/VrBento/Resources/Shaders/` listados acima. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
