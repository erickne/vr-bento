# Cartões de tarefa

Cada cartão é uma tarefa fechada para um agente que começa do zero. Leia `CLAUDE.md` na raiz antes.
O cartão diz o que construir, em quais arquivos, e o que precisa passar. Fora disso, não mexa.

| Cartão | Área | Pasta que é sua |
|---|---|---|
| 01 | Personagem e pulo | `Core/Player` |
| 02 | Comandos: toque, joystick, teclado | `Core/Input` |
| 03 | Câmeras e modo óculos | `Core/Camera`, `Core/Platform` |
| 04 | Construtor de nível | `Core/Level` (arquivos novos) |
| 05 | Mecânicas básicas | `Mechanics/Basics` |
| 06 | Bichos, bolha e cercadinho | `Mechanics/Capture` |
| 07 | Itens e oficina | `Mechanics/Items` |
| 08 | Missões e save | `Core/Missions`, `Core/Save` |
| 09 | HUD e ícones | `Core/Hud` |
| 10 | Som | `Core/Audio` (arquivos novos) |

Todos os caminhos abaixo são relativos a `Assets/Bento/`. Testes vão em `Tests/EditMode/<Area>/` e `Tests/PlayMode/<Area>/`.
Medidas em metros e segundos. A criança tem 1,2 m; uma célula do nível tem 2 m; um degrau tem 1 m.
