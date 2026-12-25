# Sons (cartão 85)

> Revisão do cartão 103 em `docs/som-revisao.md`: tabelas de tudo que toca, vozes dos bichos, vinhetas de cena, músicas geradas
> (Lua, Marte, Doce, chefão), troca de faixa cruzada e as novas regras de mistura. Desde então há 22 sons gravados da Kenney
> (`Resources/Sfx`, licenças em `docs/licenses/`) e a música de zona do castelo já passa pelo ×0,35.

Todo som do jogo é gerado por código (`Core/Audio/Synth.cs`, `CueLibrary.cs`, `Ambience.cs`). Não entrou nenhum arquivo de som de terceiros
neste cartão (nada da Kenney), então não há licença nova em `docs/licenses/`. A música continua sendo os arquivos de `Resources/Music`.

## Como funciona

- **Efeitos** (`SynthAudio`): 8 vozes. Som pedido com todas ocupadas toma o lugar do mais fraco (volume × distância, caindo com o tempo
  tocado); se for mais fraco que todos, não toca. Mais longe que 28 m do ouvido: não toca. O mesmo som no mesmo lugar duas vezes em 35 ms: um só.
  Todo som varia ±3% de afinação; os repetidos (passo, moeda, pulo, bolha) ±7% de afinação, ±12% de volume e 2 a 4 versões, nunca a mesma em seguida.
- **Lugar muda o jeito**: caverna e vulcão têm eco (cópia em cache, `Synth.Echo`); caverna, vulcão, noite e pântano tocam 3% mais grave;
  floresta, lago, nuvens e doce 2% mais agudo. Interface e missão não mudam.
- **Passo pelo chão**: `Cue.Step` com posição vira `step_grass/stone/wood/sand/snow/metal/water` pela cor da peça debaixo do pé
  (`SurfaceSense`); no terreno, pelo lugar (caverna = pedra, deserto = areia, gelo = neve, espaço = metal).
- **Queda alta**: `PlayerLanded.FallSpeed > 10 m/s` troca o `land` por `land_hard`.
- **Fundo em camadas**: cada lugar soma 2 a 4 laços com durações diferentes (6 a 13 s, não repetem juntos), emenda cruzada de 0,5 s
  (sem estalo), a 22 kHz. Na troca de lugar cada camada vai ao volume novo em 1,5 s. Vento e rajada sobem até +0,6 quando a criança
  sobe 12 m acima do ponto mais baixo em que pisou no lugar (só ao ar livre).
- **Fontes de lugar**: `Game.Audio.Loop("fire" | "lavapool" | "waterfall", transform, ganho)`; só as 4 mais perto tocam (até 14 m), em 3D.
- **Abaixar a música**: `Game.Audio.Duck(nível, segundos)` (extensão; para a narração). Automático: missão completa 45% por 1,3 s,
  fase completa 40% por 2,3 s, segredo 55% por 1 s, aviso de chefão 50% por 1,3 s, passo de missão 70% por 0,5 s. Bipe falando: 35% (como antes).
- **Música mais baixa**: o que toca é `MusicVolume × 0,35` (≈ −9 dB, metade da altura percebida). O controle dos pais continua igual.
  A música de zona do castelo (`MoodDirector`, de outro cartão) usa `MusicVolume` direto e **não** passou pelo 0,35.

## Camadas de cada lugar

| Lugar | Camadas (ganho) | Clima |
|---|---|---|
| forest (e playground, dusk) | vento .45, passarinhos .8, bichinhos .3 | claro |
| lake | vento .35, água .9, passarinhos .4 | claro |
| clouds | vento .7, sininhos .55, passarinhos .2 | claro |
| candy (espaço) | sininhos .7, passarinhos .5, vento .25 | claro |
| mountain | rajada .85, vento .5, passarinhos .15 | ventoso |
| desert | vento .6, areia .7, rajada .25 | ventoso |
| mars (espaço) | areia .6, rajada .4, bipes .3 | ventoso |
| ice | vento gelado .7, vento .6, gelo estalando .5 | ventoso |
| night | grilos .8, corujas .55, vento .25 | escuro |
| swamp | sapos .8, lama .5, grilos .35, vento .15 | escuro |
| cave | ronco grave .6, gotas com eco .8 | escuro, eco |
| volcano | lava .9, ronco .4, vento .15 | escuro, eco |
| space (lua) | zumbido de nave .8, bipes .6 | metal |

`Resources/Stories/espaco/themes.json`: lua passou de `night` para `space`, marte de `desert` para `mars`, doce de `clouds` para `candy`.

## Auditoria

Legenda: **antes** = tinha som próprio antes do cartão; **agora** = o que toca agora. "clique" = caía no clique padrão (bug).

| Evento | Antes | Agora |
|---|---|---|
| Passo | ruído igual em todo chão | 7 chãos × 4 versões |
| Pulo / pulo duplo | sim | sim, 2 versões |
| Pouso | sim | 3 versões + baque forte em queda alta |
| Corrida (dash) | não | `dash` |
| Mergulho, giro, deslize, pulo na parede, barrigada, dancinhas 1–4 | **clique** (caso no lugar errado do `switch`) | sons próprios (consertado) |
| Troca de item, jetpack, gelo, ímã, bumerangue, tinta, soprador | **clique** (mesmo bug) | sons próprios (consertado) |
| Rolar | não | `roll` |
| Escada: pegar / degrau | não | `grab` / `climb` a cada 0,45 m |
| Tirolesa | não | `zipline` |
| Cipó | não | `swing` |
| Cansou (força acabou) | não | `stamina_empty` |
| Pego por vilão | só o `respawn` | `hurt` ("ops") + `respawn` |
| Volta ao ponto seguro | sim | sim |
| Tiro de bolha / bolha pega / estoura | sim | sim (estouro com 3 versões) |
| Arma recarregada | não | `bubble_ready` (ao zerar a recarga; jetpack fora) |
| Coletar / coletar grande / entregar | sim | sim |
| Checkpoint | sim | sim |
| Passo da missão / missão / fase | sim | sim, abaixando a música |
| Segredo achado | `power_up` genérico | `secret_found` |
| Roupa nova (guarda-roupa) | não | `wardrobe`; abrir: `ui_open` |
| Bipe | só fala gravada | `bipe_happy` no passo da missão, `bipe_chirp` ao mostrar ícone |
| Vilão: resmungo / aviso / golpe / mochila / passo grande | sim (por tipo) | sim |
| Vilão repara na criança (entra em 10 m) | não | `voice_<tipo>_notice`, pausa 8 s |
| Vilão preso na bolha | não | `voice_<tipo>_trapped` (abafado) |
| Vilão capturado | `power_up` genérico | `villain_captured` |
| Ponto fraco abre / fecha | não | `weak_open` / `weak_close` |
| Chefão vai atacar | aviso da voz | + `boss_sting` (com pausa de 5 s) abaixando a música |
| Ganso (`geese`) e batedor de carteira (`pickpocket`) | **clique** (voz sem entrada) | vozes próprias |
| Bichinho escapou | não | `creature_escape` |
| Placa de pressão | `checkpoint` | `plate` |
| Martelos | `clank` | `hammer` |
| Serras | só tique de aviso | + `saw` com a criança perto |
| Cama elástica | não | `spring` |
| Porta secreta do castelo | não | `door` |
| Fogueira | estalo ao alimentar | + laço `fire` no lugar |
| Lava (poça) | bloop de vez em quando | + laço `lavapool` no lugar |
| Pontes, chão que cai, gelo, lava, gêiser, teleférico, balões, alavancas | sim (já tinham) | sim |
| Fundo de cada lugar | 1 laço de 8 s por tema | camadas, troca suave, vento na altura |

Contagem: **38 linhas** na tabela (algumas juntam vários eventos); **16 tinham algum som antes** (alguns só genérico ou igual para tudo), **22 não tinham** (não, clique por bug, só genérico); **38 têm som próprio agora**.

## Sem som ainda (de propósito ou por falta de gancho)

Cartão 97 (rodada 3) ligou: esteira (`conveyor` a cada 0,55 s com a criança a até 9 m da beira), plataformas `LiftPads`
(`lift` quando cada uma sai da parada, até 12 m) e elevador do castelo (`lift` quando sai). Tochas e potes de fogo já estalam
(`crackle` perto, só acesos). A música de zona do castelo (`MoodDirector`) agora passa pelo × 0,35 como a do jogo.

Ainda sem som: `VortexLift` (o redemoinho que ele monta tem o próprio vento), rolos (`roller`/`bigroller` têm voz, mas não ronco
de rolar) e cachoeira: não há peça de cachoeira no jogo (o laço `waterfall` existe para quando houver).

## Gravações para conferir

`/private/tmp/claude-501/s/229449644801/scratchpad/sons/`: `cue_*.wav` (efeitos), `cue_*_eco.wav` (com eco), `layer_*.wav` (cada camada),
`place_*.wav` (20 s de cada lugar com todas as camadas). Ninguém ouviu no aparelho ainda.
