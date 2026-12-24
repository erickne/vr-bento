# Cartão 62: itens escolhidos no HUD, mochila a jato e disco voador em que dá para subir

Pedido do dono: "Temos disco voador, mas não dá para subir. [...] O robô pode ter um jet pack, o jogador seleciona no hud os itens que quer usar."

Começa só depois do cartão 59 estar no ramo (ele mexe em HUD, toque, joystick e motor; parta do ramo já com ele).

Leia antes: `CLAUDE.md`, `Mechanics/Space/Jetpack.cs` e `fuelpad` (a mochila a jato que já existe na Historinha 2), `IPlayer.RequestThrust/RequestGravity`, `MotorSettings.ThrustMaxRiseSpeed`, `Mechanics/Night/Saucer.cs`, `Mechanics/Capture/BubblerTool.cs`, `Core/Hud/Hud.cs`, `GogglesHud.cs`, `Core/Input/*` (`SwitchToolPressed` já existe no joystick), `Core/Player/PlayerAbilities.cs`, `Core/Save/*`, `Mechanics/Items/*`, os testes de alcance (`ReachabilityTests`) e `docs/guia-de-criacao.md`.

## Limite do dono (vale para tudo)
"Atenção para não apagar os mapas que foram até agora pois ele já está jogando. Só corrija os erros." As fases atuais continuam jogando igual e o progresso salvo continua valendo. Nada aqui pode permitir pular as missões das fases atuais.

## 1. Itens de uso, escolhidos no HUD
- Um "cinto de itens": a criança tem itens de uso (hoje, a bolha; agora também a mochila a jato; deixe o caminho pronto para outros). Um item fica ativo por vez; o botão de usar (disparo) usa o item ativo.
- No HUD, sem texto: uma fileira pequena de ícones dos itens que a criança tem, com o ativo destacado; tocar num ícone troca. No joystick, `SwitchToolPressed` (botão de cima) passa para o próximo. No óculos, o painel mostra o ativo e o joystick troca.
- Só aparece a fileira quando há mais de um item; com um só, o HUD fica como hoje.
- O estado (quais itens tem, qual está ativo) entra no save do perfil sem quebrar saves antigos (save antigo = só a bolha).
- A estrutura mora no Core (lista de itens registrados por nome, ícone, evento de troca); cada item é uma mecânica que se registra, como a bolha. O Core não cita `Bento.Mechanics`.

## 2. Mochila a jato como item
- Generalize a mochila da Historinha 2 para ser um item do cinto em qualquer historinha: segurar o botão de usar com ela ativa empurra para cima enquanto há combustível; solta, cai com controle. Barra de combustível sem texto perto do robô ou no HUD; recarrega no chão (devagar) e em postos de combustível (rápido). Chama, fumaça e som.
- **Onde vale**: a mochila só funciona em fases que a permitem (um campo novo e opcional no nível, por exemplo `"items": ["jetpack"]`, ausente = só a bolha). Nenhuma fase atual da Nave do Bipe ganha esse campo: nelas a mochila não aparece no cinto, e assim nenhuma missão atual pode ser pulada. A Historinha 2, que já usa a mochila do jeito dela, continua igual (confira com os testes dela).
- A criança ganha a mochila achando-a numa fase nova (um item de pegar, como as habilidades); deixe a peça de pegar registrada e documentada, e ponha-a no `parquinho` de teste para poder experimentar.
- Teto de altura e de tempo no ar por constante, para a fase poder ser desenhada em volta dela.

## 3. Disco voador em que dá para subir
- Veja o que o disco faz hoje (`Saucer.cs`) e em quais fases atuais ele aparece. Nelas, passa a dar para subir em cima dele e andar junto (a criança é carregada como numa plataforma móvel, sem escorregar), **sem mudar o percurso**: confira com os testes de alcance que subir no disco nessas fases não abre atalho para pular missão; se abrir, nessas fases ele continua só de enfeite/vilão como hoje e o subir fica para a variante nova.
- Variante nova para fases novas (`saucer` com argumento, ou registro novo): disco de passeio que a criança pilota. Sobe na cúpula, o direcional move o disco no plano, pular sai. Altura fixa ou com dois níveis, velocidade calma, não atravessa paredes, área de voo limitada por argumento, sombra forte no chão para saber onde está. Ponha um no `parquinho`.
- Em primeira pessoa e no óculos a câmera vai junto sem enjoar (sem giro brusco).

## Como terminar
- Testes: EditMode para o cinto e o save (inclusive carregar um save antigo); PlayMode para trocar item por toque e joystick, voar e gastar combustível, mochila ausente em fase sem o campo, subir no disco e ser carregado, pilotar a variante nova. `tools/check.sh` com `CHECK OK`; `tools/test.sh` com `TEST OK`. Nenhum teste existente apagado ou afrouxado; `git diff --stat` em `Resources/Stories/nave-do-bipe/levels` vazio, fora o `parquinho`.
- Imagens (`tools/shot.sh parquinho <pasta>` e testes temporários): HUD com a fileira de itens, a mochila em uso, o disco com a criança em cima e pilotando; olhe e ajuste; apague os testes temporários.
- Documente em `docs/guia-de-criacao.md`: o campo `items`, a mochila, o posto, os dois discos.
- Commit final: `feat(itens): cinto de itens no HUD, mochila a jato e disco voador de subir`. Sem push.

Relatório curto por item, com o que só dá para validar no aparelho.
