# Cartão 47: dificuldade e vidas

## Arquivos (só estes)

- `Assets/Bento/Core/Play/Difficulty.cs`, `Core/Play/Lives.cs`, `Core/Menu/DifficultyPicker.cs` (novos), `Core/Hud/Hud.cs` (só acrescentar os corações), `Core/Hud/Icons.cs` (só se faltar o ícone de coração), `Core/Events/GameEvents.cs` (pode acrescentar `LivesChanged` e `OutOfLives`), testes em `Tests/EditMode/Play/` e `Tests/PlayMode/Play/`.

## O que faz

O dono quer escolher a dificuldade e que a criança perca vidas. A criança tem 6 anos e não lê; ninguém "morre": vida é coração, e ficar sem coração só recomeça a fase.

- `Difficulty`: três níveis, `Easy`, `Normal`, `Hard`, salvos por perfil no `ISaveStore` (leia como `SessionClock` e `Wardrobe` salvam). `Easy`: corações infinitos, igual ao jogo de hoje, e é o padrão. `Normal`: 5 corações por fase. `Hard`: 3 corações por fase e vilões 20% mais rápidos (exponha `Difficulty.VillainSpeed` como multiplicador; quem aplica é o app, diga no relatório).
- `Lives`: criado por partida com o `GameContext` e a dificuldade. Escuta `PlayerRespawned` (cair, encostar em perigo, ser pega) e tira um coração; publica `LivesChanged { Left, Max }`. Pegar um coração no nível devolve um (trate o `Collected` com `Kind = "heart"`; a peça `heart` é de outro cartão, aqui só a contagem). Com zero, publica `OutOfLives` uma vez. Depois de perder um coração a criança fica 2 s sem perder outro. `Lives.Reset()` enche de novo.
- `Hud`: fileira de corações no alto, ao lado das porcas, cheios e vazios, que treme e pisca quando perde um; no `Easy` não aparece nada. Siga o jeito do `Hud` de expor o que mostra para teste (como `ShownVillains`).
- `DifficultyPicker`: componente de interface solto (`DifficultyPicker.Create(parent, store, slot)`), três botões grandes só com desenho: uma carinha tranquila com coração e infinito para o fácil, cinco corações para o normal, três corações e um raio para o difícil; o escolhido fica destacado. Evento `Changed`. Sem texto.
- O que o app precisa fazer (não edite `GameApp.cs`, só diga): criar `Lives` ao abrir a fase, recomeçar a fase em `OutOfLives` com uma animação curta (tela escurece, corações enchem de novo), montar o `DifficultyPicker` na tela de título.
- Testes: contagem por dificuldade, proteção de 2 s, `OutOfLives` uma vez só, salvar e ler por perfil, coração devolvido, corações do `Hud` acompanham.

Fotografe o `Hud` com corações numa fase (ligue no app só para a foto e desfaça).

## Contexto (o que o dono pediu depois de jogar, em 23/12/2026)

"Precisamos de mais pelo menos 5 biomas diferentes. Jogar várias fases iguais cansa e precisamos de desafios diferentes dentro das fases. [...] Já pode estilizar a abertura e seleção de personagem. E fechar o cerco da fase. Fazer montanhas gigantes ou outra coisa que bloqueie ao invés de ficar invisível. Além disso escolher níveis de dificuldade para o jogador perder vidas."

Os cinco biomas novos usam estes nomes de tema no JSON: `desert` (deserto), `volcano` (vulcão), `ice` (geleira), `swamp` (pântano), `clouds` (ilhas nas nuvens). Os temas que já existem: `forest`, `cave`, `night`, `lake`, `mountain`, `dusk`.

## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs (`-play`, `-wide0..4`, `-walk0..2`) que você abre com a ferramenta de leitura de arquivo. Ele espera a vez se outro Unity estiver rodando (o Mac só aguenta um). Fotografe antes e depois, olhe as fotos de verdade e ajuste até ficar bom: nada estourado, nada preto, a criança e os objetos fáceis de ver. O jogo roda num iPad: nada caro.

Regras: leia `CLAUDE.md`. Não edite `Assets/Bento/App/GameApp.cs` no commit (se precisar ligar algo para fotografar, ligue, fotografe e desfaça); diga no relatório exatamente o que o app precisa chamar. Outros quatro cartões rodam ao mesmo tempo em outras pastas: fique nos seus arquivos. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
