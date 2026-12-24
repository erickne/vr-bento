# Cartão 60: refazer os elementos animados dos biomas e criar novos

Pedido do dono: "Vários elementos de animação com géiser estalactites chão fervendo areia movediça ficaram bem ruim. Precisamos de mais elementos."

Leia antes: `CLAUDE.md`, tudo em `Mechanics/Biomes/` (`Geyser.cs`, `Icicle.cs`, `Lava.cs`, `Quicksand.cs`, `Mud.cs`, `BiomeArt.cs`, `BiomeMechanics.cs`), `Core/Art/Art.cs`, `Core/Look/` (materiais e contorno), `Core/Audio/IAudio.cs`, os testes em `Tests/*/Biomes/`, `docs/level-design.md` e `docs/guia-de-criacao.md`.

## Primeiro, veja como está
Fotografe cada elemento como ele é hoje, de perto e em movimento (várias fases do ciclo), com um teste PlayMode temporário que monta o elemento num chão de teste e grava imagens (veja como `Tests/PlayMode/App/AppSmokePlayTests.cs` grava `.ppm`; converta com `magick`). Olhe as imagens e escreva no relatório, em uma linha por elemento, o que está ruim (forma que não se lê, movimento duro, sem aviso antes do perigo, cor que some no chão, sem partícula, sem som).

## Refazer (mesmo nome registrado, mesmos argumentos, mesmo efeito de jogo)
Para cada um: forma que uma criança de 6 anos reconhece de longe, ciclo com **aviso claro antes do perigo** (pelo menos 0,8 s), movimento suave (curvas de aceleração, estica e amassa), partículas e som nos momentos certos, e leitura boa nas duas vistas (terceira e primeira pessoa).
- **Gêiser**: boca de pedra com borda; antes de subir, bolhas e tremor que crescem; coluna de água de verdade (corpo cheio que sobe, com topo arredondado e respingos caindo), vapor depois; a criança que pisa é levantada, como hoje.
- **Estalactite** (`Icicle` e o que mais for do tipo): pendurada com forma de gota comprida e brilho; treme e solta poeira antes de cair, sombra no chão que cresce marcando onde cai, quebra em cacos ao bater, e volta a crescer no teto.
- **Chão fervendo / lava**: superfície que se mexe (ondas, bolhas que crescem e estouram, brilho que pulsa), borda escura de pedra, ar tremendo ou faíscas subindo; o perigo é evidente sem texto.
- **Areia movediça**: redemoinho lento visível, grãos escorrendo para o centro, a criança afunda aos poucos com o corpo de fato descendo, e sai pulando repetido, como hoje.
- Revise também `Mud`, `SandWind`, `Updraft`, `Crumble`, `LilyPad`, `CloudBounce`, `Snowball` e `Cactus` com o mesmo olhar; melhore os que estiverem no mesmo nível ruim.

## Elementos novos (pelo menos 6, registrados e prontos para o gerador de fases usar)
Escolha os que rendem jogo diferente, por exemplo: pedra rolando ladeira abaixo; plataforma-balança que inclina com o peso; jato de vento lateral em rajadas; tronco girando sobre a água; flor-canhão que lança a criança num arco; pêndulo de machado de brinquedo (bate e empurra, não machuca); espinhos que sobem e descem em compasso; esteira/corrente de água que carrega; bolha gigante que sobe e estoura; cogumelo-trampolim em fila. Cada um com: classe em `Mechanics/Biomes/` (ou pasta nova se fizer sentido), registro pelo nome, argumentos por `Params`, aviso antes do perigo, teste PlayMode do efeito, e uma linha em `docs/guia-de-criacao.md` e `docs/level-design.md` dizendo nome, argumentos e para que serve. Os testes de alcance (`ReachabilityTests`) precisam conhecer os que mudam por onde se passa; veja como os atuais entram lá.

Regras: vilões e perigos sem sangue e sem morte (encostar no perigo chama `Player.Respawn()` ou o caminho de dano que já existe para corações; não invente outro). Tudo por código com `Art`. Cache estático só de material e malha. Não mexa nas fases neste cartão (outro cartão vai colocar os elementos novos nelas) nem em `Core/` além de sons novos em `Cue` (permitido aqui) e do que `Art` precisar.

## Como terminar
- `tools/check.sh` com `CHECK OK`; `tools/test.sh` com `TEST OK` (hoje 231 de lógica e 348 de jogo). Nenhum teste existente apagado ou afrouxado.
- Imagens de antes e depois de cada elemento refeito e de cada elemento novo; monte uma folha `docs/img/elementos/sheet-elementos.jpg` (com `magick montage -font "/System/Library/Fonts/Supplemental/Arial Bold.ttf"`) e faça commit dela. Apague o teste temporário das fotos.
- Commit final: `feat(biomas): elementos animados refeitos e elementos novos`. Sem push.

Relatório curto: a linha de "o que estava ruim" por elemento, o que mudou, a lista dos novos com nome registrado e argumentos, o que viu nas imagens, últimas linhas dos testes.
