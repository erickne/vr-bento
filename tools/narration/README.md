# Narração do Bipe

O Bipe conta a história fase a fase: no começo da fase diz o que aconteceu antes e o que fazer agora,
no fim diz o resultado. A criança não lê: o texto nunca aparece na tela, só a voz (e ícones no balão do Bipe).

## Onde ficam os arquivos

```
Assets/Bento/Resources/Stories/<historinha>/narration/
  narration.json            manifesto (opcional, mas é ele que a ferramenta confere)
  <fase>-intro.wav          começo da fase, depois da animação de entrada
  <fase>-outro.wav          fase terminada, antes de voltar ao mapa
  <fase>-m<missão>.wav      começo de uma missão (id da missão no JSON da fase)
```

Exemplo: `Stories/nave-do-bipe/narration/floresta-1-intro.wav`, `floresta-1-mjuntar.wav`.
Qualquer áudio que o Unity importa serve (`.wav`, `.mp3`, `.ogg`, `.aiff`...). Um nome por fala: o Unity ignora a extensão.
Fala sem arquivo é silêncio, sem espera nenhuma. Os ids de fase e missão são os do `story.json` e dos `levels/*.json`.

## narration.json

```json
{
  "story": "nave-do-bipe",
  "lines": [
    { "level": "floresta-1", "kind": "intro",   "text": "O que o Bipe diz aqui.", "icons": ["gear", "star"] },
    { "level": "floresta-1", "kind": "mission", "mission": "juntar", "text": "..." },
    { "level": "floresta-1", "kind": "outro",   "text": "...", "clip": "nome-diferente" }
  ]
}
```

- `kind`: `intro`, `outro` ou `mission` (`mission` precisa de `mission`).
- `text`: para quem gera a voz (e, no futuro, legenda em ícones). Nunca aparece para a criança.
- `icons` (opcional): ícones de `Core/Hud/Icons.cs` que o balão do Bipe mostra enquanto ele fala, em partes iguais da fala.
- `clip` (opcional): outro nome de arquivo; sem ele vale a convenção acima.
- `cutscene` (opcional): id de uma cena de `docs/historia/cutscenes.json` que já diz esta fala. A narração não a toca
  (a saída de `montanha-5` é a fala da `cena-mao-de-fumaca`) e ela não precisa de áudio próprio.

A lista `opening` (opcional) tem as falas da abertura em 3D da jornada (`OpeningFilm`, cartão 121): uma por tomada,
na ordem, com `clip`, `text` e `icons`. Sem ela a historinha abre com o cartão desenhado (`StoryCard`). O `gerar.py` gera
esses áudios junto com os outros.

As cenas (`docs/historia/cutscenes.json`) têm a fala do Bipe na mesma pasta: `<id da cena>.mp3`, por exemplo
`Stories/nave-do-bipe/narration/cena-vale.mp3`. O `narracao.py` confere esses áudios também.

## Como o jogo toca

- Uma fala por vez, em fila. Começo e fim da fase seguram a criança parada no máximo o tamanho da fala; o pulo pula
  (depois de 0,8 s, para não cortar quem já vinha pulando). Fala de missão não segura ninguém.
- Música e ambiente abaixam enquanto o Bipe fala; o Bipe mexe o corpo e mostra os ícones.
- Missão terminada: o som de vitória ganha (corta a fala de missão e espera 1,2 s antes da próxima).
- Cada fala toca uma vez por perfil e historinha (fica no save, campo `heard`). Jogar a fase de novo não repete.

## Ferramenta

```bash
python3 tools/narration/narracao.py                 # confere todas as historinhas com pasta narration
python3 tools/narration/narracao.py nave-do-bipe    # só uma
python3 tools/narration/narracao.py --lista         # arquivo<TAB>texto do que falta gravar
```

## Gerar a voz (local, sem internet)

```bash
python3 tools/narration/gerar.py              # gera só o que falta ou cujo texto mudou (tools/narration/gerados.json)
python3 tools/narration/gerar.py --voz "Flo (Português (Brasil))" --tom 0.95   # outra voz ou tom: refaz tudo
python3 tools/narration/gerar.py --conferir   # só confere: duração por letra e volume (mudo ou estourado)
```

Usa o `say` do macOS (voz e tom nas constantes `VOICE` e `TONE` do `gerar.py`: hoje Luciana um pouco mais grave) e o efeito de robô do `voz.sh` (ffmpeg).
O texto falado passa por uma tabelinha de pronúncia (`SPOKEN`: reticências viram pausa, "Grão-Capuz", "Bipe"...);
o manifesto continua com o texto do documento `docs/historia/historia.md`. Termina com `VOZ OK`.

Mostra `FALTA` (fala sem áudio), `SOBRA` (áudio que nenhuma fala usa), avisos de fase ou missão inexistente e de
fala sem texto. Termina com `NARRACAO OK` quando está tudo certo. Não chama internet nem serviço nenhum: gerar a voz
é um passo à parte, feito com a lista do `--lista`.
