# Cartão 44: cinco biomas novos (cores, céu, cenário, partículas, som)

## Arquivos (só estes)

- `Assets/Bento/Core/Level/LevelTheme.cs`, `Core/Scenery/ScenerySet.cs`, `Core/Scenery/SceneryBuilder.cs`, `Core/Look/Sky.cs` (se precisar), `Core/Art/Art.cs` (só o bloco `Ground`/`Water` no fim), `Core/Fx/Ambient.cs` (só novas entradas de tema), `Core/Audio/Ambience.cs` (só novas entradas), `Assets/VrBento/Resources/Shaders/Terrain.shader` e `Water.shader` (só se um bioma precisar de um parâmetro novo), fases de amostra `tools/levels/amostra_<bioma>.py` e o JSON que elas geram (fora do `story.json`), testes em `Tests/PlayMode/Look/BiomesPlayTests.cs`.

## O que faz

Cada bioma tem de parecer outro lugar à primeira vista: outra cor de chão, outro céu, outras plantas e pedras, outro ar.

- `desert`: areia laranja-clara com dunas (manchas), céu de meio-dia quente e quase sem nuvens, cactos, ossos grandes, pedras de arenito, arbustos secos; partículas de areia soprando de lado; som de vento seco.
- `volcano`: rocha cinza-escura com veios quentes, "água" é lava laranja brilhante que emite luz (use `BentoGlow` ou o que o shader de água permitir; ela continua sendo só a cor do líquido, o perigo é do cartão 45), céu de entardecer avermelhado com fumaça, pedras pretas, cristais laranja, árvores queimadas; fagulhas subindo; som grave de borbulha.
- `ice`: gelo azul-claro liso e brilhante (diferente da neve fosca de `mountain`), céu frio e limpo com aurora se der barato, blocos de gelo, cristais, pinheiros com neve, iglus pequenos; flocos e brilhos; vento agudo.
- `swamp`: lama verde-escura, água verde opaca, névoa baixa e perto (neblina começa cedo), céu nublado esverdeado, árvores tortas com cipós, cogumelos grandes, juncos, vitórias-régias de enfeite; vaga-lumes e bolhas; sapos e grilos (sintetizados como os outros sons).
- `clouds`: chão de nuvem branca e rosada, sem água embaixo (o vazio é céu), céu de manhã bem aberto, arco-íris ou sol grande se der barato, nuvenzinhas fofas, estrelas de enfeite, balões; brilhos subindo; vento leve com sininhos.
- Cada tema entra em todos os lugares onde os temas atuais entram: `LevelTheme.For`, `ScenerySet`, `Art.Ground`, `Ambient`, `Ambience`. Procure por `"mountain"` no código para achar todos; se achar um lugar fora da sua lista de arquivos, não edite: diga no relatório.
- Enfeites novos em `SceneryBuilder` feitos com `Art` (primitivas e cones), sem colisor nos pequenos, com colisor nos grandes como já é feito.
- Uma fase de amostra pequena por bioma (`amostra-desert` etc., 20x14 células, com alguns degraus, água e moedas) só para fotografar; siga `docs/level-design.md` e `tools/levels/levelkit.py`.
- Testes: os cinco temas existem e diferem entre si e dos antigos na cor do chão e do céu; cada um tem cenário, partículas e som próprios; a fase de amostra de cada um monta sem erro.

Fotografe as cinco amostras e compare lado a lado com `floresta-1`: se duas parecerem o mesmo lugar, mude até não parecer.

## Contexto (o que o dono pediu depois de jogar, em 23/12/2026)

"Precisamos de mais pelo menos 5 biomas diferentes. Jogar várias fases iguais cansa e precisamos de desafios diferentes dentro das fases. [...] Já pode estilizar a abertura e seleção de personagem. E fechar o cerco da fase. Fazer montanhas gigantes ou outra coisa que bloqueie ao invés de ficar invisível. Além disso escolher níveis de dificuldade para o jogador perder vidas."

Os cinco biomas novos usam estes nomes de tema no JSON: `desert` (deserto), `volcano` (vulcão), `ice` (geleira), `swamp` (pântano), `clouds` (ilhas nas nuvens). Os temas que já existem: `forest`, `cave`, `night`, `lake`, `mountain`, `dusk`.

## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs (`-play`, `-wide0..4`, `-walk0..2`) que você abre com a ferramenta de leitura de arquivo. Ele espera a vez se outro Unity estiver rodando (o Mac só aguenta um). Fotografe antes e depois, olhe as fotos de verdade e ajuste até ficar bom: nada estourado, nada preto, a criança e os objetos fáceis de ver. O jogo roda num iPad: nada caro.

Regras: leia `CLAUDE.md`. Não edite `Assets/Bento/App/GameApp.cs` no commit (se precisar ligar algo para fotografar, ligue, fotografe e desfaça); diga no relatório exatamente o que o app precisa chamar. Outros quatro cartões rodam ao mesmo tempo em outras pastas: fique nos seus arquivos. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
