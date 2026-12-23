# Cartão 45: desafios próprios de cada bioma

## Arquivos (só estes)

- `Assets/Bento/Mechanics/Biomes/` (novo: uma classe por arquivo e `BiomeMechanics.cs` com `Register`), `Assets/Bento/Core/Player/MotorSettings.cs`, `MotorModel.cs`, `PlayerMotor.cs`, `IPlayer.cs` e `PlayerAbilities.cs` (só se um efeito precisar, com o mínimo: veja abaixo), `Core/Testing/Fakes.cs` (acompanhar o contrato), `Assets/Bento/Tests/EditMode/Content/ContentLevelsTests.cs` e `ReachabilityTests.cs` (só para conhecer os tipos novos), `docs/level-design.md` (uma seção nova), testes em `Tests/PlayMode/Biomes/` e `Tests/EditMode/Biomes/`.

## O que faz

Peças novas, registradas pelo nome, com argumentos `chave=valor`. Todas percebem a criança por distância, nenhuma machuca de verdade: perigo chama `Player.Respawn()`.

Deserto:
- `quicksand`: mancha de areia (arg `size=LxC` em células) onde a criança anda a 40% da velocidade e não pula alto; sai andando.
- `cactus`: obstáculo espinhudo; encostar empurra a criança para trás com um pulinho e um som (não dá respawn). Arg `hurt=1` faz dar respawn.
- `sandwind`: corrente de vento num corredor (arg `dir=x,z;length=;force=`) que empurra de lado, com rajadas que ligam e desligam (arg `on=;off=` segundos) e partículas mostrando quando está soprando.

Vulcão:
- `lava`: poça ou rio (arg `size=LxC`) brilhante; encostar dá respawn. Borbulha.
- `geyser`: jato que liga por `on` segundos a cada `period`; ligado, lança a criança para cima (arg `height=` em m) como uma mola forte; desligado é só um buraco fumegando. Avisa 1 s antes com tremor e som.
- `crumble`: plataforma que treme e cai `delay` segundos depois de pisada e volta depois de `respawn` segundos.

Geleira:
- `ice`: mancha de gelo (arg `size=LxC`) onde a criança escorrega: acelera e freia devagar. Isto precisa do motor: acrescente o mínimo (por exemplo um multiplicador de aderência que a mecânica liga enquanto a criança está em cima) sem mudar assinatura existente; diga no relatório o que acrescentou.
- `icicle`: estalactite que treme quando a criança passa embaixo e cai 0,8 s depois; acertar dá respawn; ela renasce.
- `snowball`: bola de neve que rola indo e voltando num trilho (arg `path=`), empurra a criança sem machucar; pular em cima quica.

Pântano:
- `mud`: como `quicksand`, com visual de lama e bolhas, velocidade 55%.
- `lilypad`: folha na água que afunda devagar enquanto a criança está em cima (arg `sink=` segundos até afundar) e sobe de volta; serve de ponte.
- `vinewall`: parede de cipó que se sobe como a escada que já existe (veja `Mechanics/Structures`), arg `height=`.

Nuvens:
- `cloudbounce`: nuvem-trampolim, quica mais alto se a criança segurar o pulo (arg `height=`).
- `updraft`: coluna de vento para cima (arg `height=;radius=`): dentro dela a criança sobe devagar e, planando, sobe rápido.
- `drift`: nuvem-plataforma que anda devagar num caminho (arg `path=`) e leva a criança junto; se já existe `platform` que faz isso, reaproveite a lógica e só troque o visual.

- Todo visual feito com `Art`, com cor forte e forma clara para a criança entender sem texto: perigo é laranja ou vermelho e se mexe; ajuda é azul, verde ou branca.
- `ContentLevelsTests` passa a conhecer os tipos novos; `ReachabilityTests` trata `lava` como não pisável, `lilypad`, `crumble`, `drift`, `cloudbounce`, `geyser`, `updraft` e `vinewall` como ligações (o mesmo jeito que já trata `platform`, `spring` e `ladder`; leia o teste antes).
- `docs/level-design.md`: seção "Peças dos biomas" com uma linha por peça e seus argumentos.
- Testes: um por peça do que ela faz (com `TestKit`), mais os do motor para o gelo.
- Para fotografar, monte uma fase de teste `tools/levels/teste_biomas.py` (fora do `story.json`) com todas as peças lado a lado, e registre `BiomeMechanics` no app só durante a foto.

Diga no relatório a linha que o app precisa: `BiomeMechanics.Register(Game.Mechanics);`.

## Contexto (o que o dono pediu depois de jogar, em 23/12/2026)

"Precisamos de mais pelo menos 5 biomas diferentes. Jogar várias fases iguais cansa e precisamos de desafios diferentes dentro das fases. [...] Já pode estilizar a abertura e seleção de personagem. E fechar o cerco da fase. Fazer montanhas gigantes ou outra coisa que bloqueie ao invés de ficar invisível. Além disso escolher níveis de dificuldade para o jogador perder vidas."

Os cinco biomas novos usam estes nomes de tema no JSON: `desert` (deserto), `volcano` (vulcão), `ice` (geleira), `swamp` (pântano), `clouds` (ilhas nas nuvens). Os temas que já existem: `forest`, `cave`, `night`, `lake`, `mountain`, `dusk`.

## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs (`-play`, `-wide0..4`, `-walk0..2`) que você abre com a ferramenta de leitura de arquivo. Ele espera a vez se outro Unity estiver rodando (o Mac só aguenta um). Fotografe antes e depois, olhe as fotos de verdade e ajuste até ficar bom: nada estourado, nada preto, a criança e os objetos fáceis de ver. O jogo roda num iPad: nada caro.

Regras: leia `CLAUDE.md`. Não edite `Assets/Bento/App/GameApp.cs` no commit (se precisar ligar algo para fotografar, ligue, fotografe e desfaça); diga no relatório exatamente o que o app precisa chamar. Outros quatro cartões rodam ao mesmo tempo em outras pastas: fique nos seus arquivos. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
