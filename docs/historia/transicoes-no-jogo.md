# Como o jogo toca o `transicoes.json` (cartão 126)

`docs/historia/transicoes.json` é escrito pela conversa da história. O jogo não lê a pasta `docs/`. Por isso:

1. `python3 tools/narration/gerar.py` gera os mp3 das falas. Ele só gera o que falta e usa a voz de cada personagem.
2. `python3 tools/narration/cenas_transicao.py` copia as cenas para o bloco `films` do `narration.json` de cada
   historinha (`nave-do-bipe` e `espaco`). As cenas que já estavam lá com o prefixo `transicao-` são trocadas. Os
   filmes cap2..cap8 e o final ficam como estão.

Os dois passos precisam ser rodados de novo sempre que o `transicoes.json` mudar.

## Cada transição vira duas partes

| parte | id no jogo | onde e quando toca | falas |
|---|---|---|---|
| fim | `<id>-saida` | Na fase `de`, quando ela termina (depois da comemoração e da cena da última missão), antes do mapa | as da tomada 1 |
| mapa | — | A tela do mapa de sempre. A nave **não** pula entre os pontos do mapa, porque ainda não há essa animação. É o corte direto da tomada 1 para a 3, como as regras permitem | nenhuma |
| começo | `<id>-entrada` | Na fase `para`, na primeira entrada (depois que a criança escolhe a fase no mapa) | as da tomada 3 |

- Cada parte toca uma vez por perfil e fica marcada como vista quando acaba ou é pulada. O pulo vale depois de 2 s e
  só com um aperto novo.
- Na primeira vez, a parte "fim" substitui a fala de saída da fase e a parte "começo" substitui a fala de entrada da
  fase seguinte. Quando a criança repete a fase, toca só a fala de entrada antiga.
- `cena_de_capitulo`: a parte "começo" toca **no lugar** do filme do capítulo (cap2..cap8). Os dois nunca tocam juntos.
- Depois de vistas, as partes aparecem na fileira do cinema do título.

## Como a tomada vira cena

| no `transicoes.json` | no jogo |
|---|---|
| `camera: perto` | Close de quem fala; entre as falas, os dois |
| `camera: geral` | Plano aberto, girando devagar |
| `camera: aponta` | Os dois olham para o alvo (o elenco, ou a engrenagem mais perto) e a câmera sobe por trás |
| `camera: seguir` | O herói chega andando e a câmera acompanha os dois |
| fim da fase, com "a nave" em `quem` | Os dois ficam ao lado da nave. A engrenagem voa da mão do herói para a nave, o motor tosse fumaça e, na última fala, a nave dá dois pulinhos |
| começo da fase, com "pousa" em `acao` ou "a nave" em `quem` | A nave desce aos pulos e assenta com poeira. Os dois saem dela e depois vem a câmera da tomada |
| bichos em `quem` (caranguejo, cervo, Ferrugem, encapuzado, Zuca, disco, Três-Olhos, latinha, fantasma, iéti...) | O desenho do bicho fica de frente para o par. Se ele tem fala, a voz e o balão vão nele. Se não tem, ele passa andando de lado |
| Rei Magma | Nunca aparece: só a voz |
| quem fala e não está em `quem` | Só a voz (de longe) |
| sem `icones` na fala | Os desenhos do balão saem de palavras do texto (engrenagem, nave, radar, olha, amigo, corre, casa...) |

O texto de `acao` não é lido ao pé da letra. Ele só escolhe o jeito de encenar, pelas palavras da tabela acima.

## Fluxo de tela e segurança (rodada 3)

- Cena de saída: acaba (ou é pulada) **segurando o último quadro** — sem HUD, criança parada, sem voltar à câmera do jogo.
  A troca de tela para o mapa cobre esse quadro e para o filme por baixo dela (`ShowPage` chama `_films.Stop()`).
  Se ninguém cobrir em 3 s, o filme se encerra sozinho.
- Cena de entrada: começa na cobertura da troca de tela (mapa → fase); a primeira tomada já arma a câmera antes da
  tela abrir, então nenhum quadro de jogo nem HUD aparece antes do filme. No fim volta ao jogo (a fase começa).
- Cinema do título: também segura o último quadro até a troca de tela para o título.
- Qualquer erro numa tomada, filme que passa do tempo planejado + 5 s ou tela que nunca fica pronta
  (planejado + 15 s) encerra o filme pelo mesmo caminho do pulo: registra em `DebugCapture.Info`, devolve câmera,
  HUD e criança, e a fase/mapa/save seguem. Vale para a abertura (`OpeningFilm`), os filmes de história
  (`StoryFilm`) e as cenas montadas da fase (`CutsceneDirector`). Fala sem áudio vira balão com tempo.
## O final de cada historinha (cartão 128)

- `nave-do-bipe`: o filme `final` (roteiro à mão, `FinalFilm`), com as vozes de cada amigo.
- Outras historinhas: o filme `<historinha>-final` do `narration.json`, montado só pelos dados (`DataFilm`). O
  `espaco-final` pousa a nave no Planeta Parafuso, a turma comemora e o Bipe pergunta se quer viver tudo de novo.
- O jogo escolhe o id por `StoryFilms.FinalOf`. Sem o filme, toca o cartão desenhado de sempre.

## Cenas de dentro da fase com várias vozes (cartão 128)

`python3 tools/narration/cenas_vozes.py` copia as falas de `falas-personagens.json` para o campo `lines` de cada cena do
`cutscenes.json` da historinha. O `CutsceneDirector` toca as falas em fila, com 0,6 s de pausa entre elas, e a cena dura
o que elas pedem (as tomadas se esticam). O Bipe só mexe a boca nas falas dele. Fala sem áudio é pulada; cena sem `lines`
toca o áudio único `<id>.mp3`. Rode de novo sempre que o `falas-personagens.json` mudar.
