# Cartão 49: música no clima de cada lugar

## O que o dono pediu

"As músicas precisam ser adaptadas para a temática também. Músicas um pouco mais lentas e pesadas e animadas em cada um dos lugares."
Antes ele tinha pedido: "pega uma aberta de uso livre na internet, coloca algumas rotacionando no fundo".

## Arquivos (só estes)

- `Assets/Bento/Resources/Music/<tema>/*.mp3` (novos) e `Assets/Bento/Resources/Music/CREDITOS.md`, `Assets/Bento/Core/Audio/Music.cs` (acrescentar), testes em `Tests/EditMode/Audio/MusicThemeTests.cs`.

## O que faz

- Hoje há 4 músicas alegres em `Resources/Music` que tocam em rodízio em todo lugar (leia `CREDITOS.md` para ver de onde vieram e como foram tratadas).
- Ache no OpenGameArt (opengameart.org) músicas em laço com licença **CC0** (domínio público; confira a licença na página de cada uma, não aceite CC-BY nem outra) e baixe uma ou duas por tema, no clima do lugar:
  - `forest` alegre e leve (pode reaproveitar as que já existem: mova para `Music/forest/`)
  - `cave` lenta e misteriosa; `night` lenta, tensa mas não assustadora (criança de 6 anos)
  - `lake` calma e ensolarada; `mountain` aventura, animada
  - `desert` ritmo marcado, clima de deserto; `volcano` pesada e grave, com tambores
  - `ice` cristalina e lenta; `swamp` meio torta e engraçada, lenta; `clouds` leve, sonhadora e animada
  - menu (título e mapa): uma alegre em `Music/menu/` (pode ser uma das atuais)
- Baixe só de opengameart.org, só arquivos de áudio, cada um numa pasta nova e vazia fora do projeto antes de converter. Converta para MP3 mono ou estéreo a 96-128 kbps com `ffmpeg` (se não houver `ffmpeg` nem `afconvert` que sirva, diga no relatório e pare), nivele o volume parecido com as atuais, e mantenha cada arquivo abaixo de 1,5 MB (corte em laço se for longa). Total novo abaixo de 15 MB.
- `CREDITOS.md`: uma linha por arquivo com música, autor e página, como já está.
- `Music.cs`: `Music.PlaylistFor(string theme)` devolve as músicas de `Resources/Music/<tema>`; tema sem pasta cai em `forest`; `Music.Playlist()` continua funcionando (devolve as de `menu`, ou as de `forest` se não houver).
- Não edite `GameApp.cs` nem `SynthAudio.cs`: diga no relatório o que o app precisa chamar (trocar a lista ao abrir a fase e ao voltar ao mapa).
- Testes: cada um dos 10 temas tem pelo menos uma música; tema desconhecido cai em `forest`; nenhum arquivo passa de 1,5 MB.
- Você não ouve: diga no relatório, para cada música, por que acha que serve (descrição da página, andamento, instrumentos) e marque as que tem menos certeza.

Regras: leia `CLAUDE.md`. Nunca mande nada do projeto para fora (só baixe). `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto.
