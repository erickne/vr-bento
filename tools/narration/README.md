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

Mostra `FALTA` (fala sem áudio), `SOBRA` (áudio que nenhuma fala usa), avisos de fase ou missão inexistente e de
fala sem texto. Termina com `NARRACAO OK` quando está tudo certo. Não chama internet nem serviço nenhum: gerar a voz
é um passo à parte, feito com a lista do `--lista`.
