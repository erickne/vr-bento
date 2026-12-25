# Estilo da interface (cartão 109)

Uma só língua para HUD, pausa e controles de toque: brinquedo de plástico, cantos bem redondos, contorno escuro,
brilho no alto e sombra embaixo. Tudo em `Assets/Bento/Core/Ui/` (código, sem arte). Tamanhos em pixels da tela de
referência 1920x1080 (o canvas casa com a altura).

## Paleta (`Estilo`)
| Nome | Uso |
|---|---|
| `Ink` | contorno e texto escuro |
| `Surface` / `WellColor` | painel ameixa / trilho fundo de barra e buraco |
| `Cream` | ficha acesa, ícone ligado |
| `Primary` | ação principal, vista, som |
| `Accent` | o que está ativo agora (tarefa, foco, recarga) |
| `Good` / `Warn` / `Bad` | feito e continuar / atenção e recomeçar / perdido e sair |
| `Locked` | o que ainda não se tem (silhueta, botão apagado) |

## Medidas
- Cantos: painel 28, ficha 18. Contorno 3,5. Anel de recarga 11.
- Espaços: 4, 8, 14, 20, 32 (`Space1..5`); margem da borda 36 dentro da área segura (`SafeArea`).
- Toque: mínimo 88 (`TouchMin`), botão grande da pausa 150 (`TouchBig`).
- Números: 64 / 46 / 34 (`NumberBig/Mid/Small`). Pílula do HUD 84, barra 18.
- Tempos: salto de número 0,22 s a 1,28x; aperto de botão 0,08 s a 0,92x; barra anda 0,25 s; respiro de foco 1,6 Hz.

## Peças (`Estilo.*`)
`SpritePanel/Pill/Disc/Well/Ring(espessura)` (textura de 2 px por px de referência, cache por cor, fatiados),
`Panel`, `Pill`, `Well`, `Button` (disco com ícone, aperto e aro de foco), `ProgressBar` (`Bar.Set/Tick`),
`RingGauge` (anel radial), `NumberBadge`, `LockedIcon`, `Number` (texto só para números), `Glyph` (desenhos novos:
som, música, recomeçar, cadeado, controle, mapa, aceno, tique e um por bioma; o resto cai em `Icons.Get`).
`PressFx` dá o aperto; `StageFit` encolhe um palco fixo para caber (4:3 a 21:9); `SafeArea` ajusta um retângulo à
área segura do aparelho.

## Pausa
Palco 1400x920. Em cima: bioma, número da fase, corações e dificuldade (estrelas), tempo. No meio: tarefas (ícone,
barra, tique ou contagem), mapa de cima da fase (chão, água, bandeiras, alvos e a criança), porcas / engrenagens /
bichinhos, silhuetas dos segredos e itens (acesos ou trancados). Embaixo: sair (pergunta com ✓ e ✗), recomeçar
do ponto salvo (sem perder coração), ajuda dos controles, continuar, som, música e vista.
Joystick: empurrar para o lado move o foco, pulo aperta o botão com foco, interagir pergunta se quer sair.
`LevelBrief` junta tudo isso (lê o nível montado, as missões e os eventos; não grava nada no save).

## Regra para tela nova
Use `Estilo` para cores, cantos e medidas; não crie cor solta nem retângulo chapado. Sem texto: ícone, forma, cor e número.
