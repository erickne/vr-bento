# Cartão 46: abertura e seleção de personagem com cara de jogo

## Arquivos (só estes)

- `Assets/Bento/Core/Menu/TitleScreen.cs`, `Core/Menu/MenuKit.cs`, `Core/Menu/TitleStage.cs` (novo, o cenário 3D atrás do menu), `Core/Hud/UiKit.cs` (só acrescentar), testes em `Tests/PlayMode/Menu/` (os que já existem da tela de título têm de continuar passando; ajuste só o que a mudança visual exigir).

## O que faz

A tela de abertura hoje é um painel chapado com botões. Leia `TitleScreen.cs` inteiro antes: ela tem três perfis (os "personagens" que a criança escolhe), o botão de jogar, o do óculos e a engrenagem dos pais. Mantenha toda a API pública (`Slot`, `Goggles`, `PlayRequested`, `PlayButton`, `GogglesButton`, `ProfileButtons`, `Parents`, `GearProgress`, `ShowGoggles`, `Create`, `Show`, `Hide`, `Select`, `SetGoggles`).

- Fundo vivo: um palco 3D pequeno (`TitleStage`) atrás do menu, feito com `Art` e as peças que já existem (céu do tema `forest`, um morrinho, a nave do Bipe pousada, árvores, nuvens passando), com a câmera fazendo um vai e vem lento. Sem texto: o "logo" é o robô grande acenando em cima do morrinho com a nave atrás e estrelas girando. Entrada animada (as coisas chegam quicando, em menos de 2 s).
- Seleção de personagem: três pedestais com o robô de cada perfil em 3D (use `PlayerAvatar.Create` e o guarda-roupa salvo daquele perfil se houver como ler pelo `ISaveStore`; se não houver, cada perfil ganha uma cor de corpo fixa diferente), cada um com as estrelas ou fases feitas daquele perfil em ícones e números. Tocar num pedestal seleciona: o robô pula, gira e fica iluminado; os outros escurecem um pouco. Perfil vazio mostra o robô cinza dormindo com um "+".
- Botão de jogar grande, redondo, pulsando, com o ícone `play`; óculos e engrenagem pequenos nos cantos, com os ícones novos e `UiKit.Card` nos painéis.
- Som: use os `Cue` que já existem para toque e seleção.
- Tudo responde a toque e a controle (o foco anda entre pedestais e o botão de jogar, como já anda hoje).
- Deixe um lugar livre, embaixo dos pedestais, de uns 420x110 px de tela de referência, e exponha `public RectTransform ExtraSlot`: outro cartão vai pôr ali o seletor de dificuldade.
- Custo: o palco some (`SetActive(false)`) quando a tela de título esconde.

A captura `tools/shot.sh floresta-1 <pasta>` deixa um `floresta-1.title.ppm` bruto na pasta (converta com `magick` para PNG para olhar). Fotografe antes e depois e descreva o que viu. Se a captura do título não mostrar o palco 3D (ela pode pegar só a interface), diga isso e descreva como conferiu.

## Contexto (o que o dono pediu depois de jogar, em 23/12/2026)

"Precisamos de mais pelo menos 5 biomas diferentes. Jogar várias fases iguais cansa e precisamos de desafios diferentes dentro das fases. [...] Já pode estilizar a abertura e seleção de personagem. E fechar o cerco da fase. Fazer montanhas gigantes ou outra coisa que bloqueie ao invés de ficar invisível. Além disso escolher níveis de dificuldade para o jogador perder vidas."

Os cinco biomas novos usam estes nomes de tema no JSON: `desert` (deserto), `volcano` (vulcão), `ice` (geleira), `swamp` (pântano), `clouds` (ilhas nas nuvens). Os temas que já existem: `forest`, `cave`, `night`, `lake`, `mountain`, `dusk`.

## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs (`-play`, `-wide0..4`, `-walk0..2`) que você abre com a ferramenta de leitura de arquivo. Ele espera a vez se outro Unity estiver rodando (o Mac só aguenta um). Fotografe antes e depois, olhe as fotos de verdade e ajuste até ficar bom: nada estourado, nada preto, a criança e os objetos fáceis de ver. O jogo roda num iPad: nada caro.

Regras: leia `CLAUDE.md`. Não edite `Assets/Bento/App/GameApp.cs` no commit (se precisar ligar algo para fotografar, ligue, fotografe e desfaça); diga no relatório exatamente o que o app precisa chamar. Outros quatro cartões rodam ao mesmo tempo em outras pastas: fique nos seus arquivos. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
