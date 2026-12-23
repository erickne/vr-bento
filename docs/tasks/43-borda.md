# Cartão 43: borda visível da fase

## Arquivos (só estes)

- `Assets/Bento/Core/Level/Border.cs` (novo), `Assets/Bento/Core/Level/LevelBuilder.cs` (só a chamada), testes em `Tests/PlayMode/Level/BorderPlayTests.cs`.

## O que faz

Hoje a fase termina num abismo vazio: o chão acaba e não há nada em volta. O dono quer que a fase seja fechada por algo que se vê e que bloqueia.

- `Border.Build(def, theme, parent)` cerca o retângulo da grade com um anel de paredões gigantes, logo depois da última fileira de células (sem vão entre o chão e o paredão), bem mais altos que o ponto mais alto da fase (pelo menos 12 m acima), com silhueta irregular (picos de alturas e larguras diferentes, uma segunda fileira mais alta atrás), feitos com `Art` (malha gerada ou primitivas combinadas, poucos objetos: junte em poucas malhas).
- Com colisor: a criança não passa nem sobe (parede vertical, sem degrau). Onde a borda da grade é água ou buraco, o paredão desce até o fundo, para não sobrar fresta por onde cair para fora.
- Visual por tema, numa tabela dentro de `Border.cs` (não mexa em `LevelTheme.cs`): `forest` e `dusk` montanhas verdes com rocha no alto; `night` o mesmo, escuro; `cave` paredões de rocha roxa que sobem até sumir no teto; `lake` falésias de areia e rocha; `mountain` e `ice` picos com neve; `desert` chapadas de arenito laranja; `volcano` rocha quase preta com veios laranja; `swamp` barrancos escuros com árvores grossas; `clouds` muralha de nuvens fofas (bloqueia do mesmo jeito). Tema desconhecido: montanhas cinza.
- A câmera em terceira pessoa não pode entrar na parede nem ficar tapada por ela quando a criança anda encostada na borda: confira nas fotos `-walk` e descreva o que viu. Se precisar, afaste o anel 1 ou 2 m e preencha o vão com chão da mesma cor.
- Não cubra o céu inteiro: de dentro da fase ainda se vê céu acima dos picos.
- A nave (`nave.json`) também ganha a borda. Se o `LevelDef` tiver como desligar por fase sem mudar o formato, não crie: todas as fases ganham.
- Testes: o anel existe e tem colisor nos quatro lados; um corpo empurrado contra a borda não passa; a altura passa o topo da fase; o número de objetos criados é pequeno (diga quanto).

Fotografe `floresta-1`, `caverna-1`, `lago-1`, `montanha-1`, `floresta-4`.

## Contexto (o que o dono pediu depois de jogar, em 23/12/2026)

"Precisamos de mais pelo menos 5 biomas diferentes. Jogar várias fases iguais cansa e precisamos de desafios diferentes dentro das fases. [...] Já pode estilizar a abertura e seleção de personagem. E fechar o cerco da fase. Fazer montanhas gigantes ou outra coisa que bloqueie ao invés de ficar invisível. Além disso escolher níveis de dificuldade para o jogador perder vidas."

Os cinco biomas novos usam estes nomes de tema no JSON: `desert` (deserto), `volcano` (vulcão), `ice` (geleira), `swamp` (pântano), `clouds` (ilhas nas nuvens). Os temas que já existem: `forest`, `cave`, `night`, `lake`, `mountain`, `dusk`.

## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs (`-play`, `-wide0..4`, `-walk0..2`) que você abre com a ferramenta de leitura de arquivo. Ele espera a vez se outro Unity estiver rodando (o Mac só aguenta um). Fotografe antes e depois, olhe as fotos de verdade e ajuste até ficar bom: nada estourado, nada preto, a criança e os objetos fáceis de ver. O jogo roda num iPad: nada caro.

Regras: leia `CLAUDE.md`. Não edite `Assets/Bento/App/GameApp.cs` no commit (se precisar ligar algo para fotografar, ligue, fotografe e desfaça); diga no relatório exatamente o que o app precisa chamar. Outros quatro cartões rodam ao mesmo tempo em outras pastas: fique nos seus arquivos. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
