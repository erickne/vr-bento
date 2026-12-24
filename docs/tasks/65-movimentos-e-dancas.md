# Cartão 65: movimento especial com pulo e corrida, e dancinhas no direcional

Pedido do dono: "Inclua combinações de movimento com pulo e corrida ao mesmo tempo para ele fazer um movimento especial. [...] Seria legal ele também poder fazer dancinhas ao usar o d-pad do joystick." Antes: "pode ter uma combinação de movimentos como pulo duplo e barrigada, ou outras combinações."

Começa depois do cartão 59 estar no ramo (ele mexe em entrada, motor e HUD: corrida virou liga/desliga com estamina).

Leia antes: `CLAUDE.md`, `Core/Player/` (`PlayerMotor`, `MotorModel`, `MotorSettings`, `PlayerAbilities`, `PlayerAvatar` e as animações dele), `Core/Input/` (`InputFrame`, `GamepadInput`, `TouchInput`, `KeyboardInput`, `InputRouter`), `Mechanics/Moves/`, os movimentos combinados que já existem (procure barrigada/"slam", pulo duplo, botão de ação), `Core/Audio/IAudio.cs`, os testes de alcance.

## 1. Movimentos especiais por combinação
- **Pulo + corrida ao mesmo tempo** (corrida ligada ou botão de corrida apertado junto com o pulo, no chão): salto longo em mergulho, mais comprido e baixo que o pulo normal, com rastro, pose própria e som; gasta estamina. No ar, corrida + pulo de novo: um giro/cambalhota que dá um pequeno impulso extra uma vez.
- Mais combinações, no mesmo espírito, usando os botões que já existem (pulo, corrida, ação, usar): corrida + ação = investida/escorregão que derruba caixas e atordoa vilão pequeno; pulo na parede correndo = pulo de parede (uma vez por parede); pulo duplo + ação = barrigada (confira a que existe e deixe coerente). Cada uma com aviso visual claro de que saiu (pose, rastro, som), janela de tempo generosa (a criança tem 6 anos: apertar "quase junto" vale; constante com nome e unidade) e funcionando igual em toque, joystick e teclado.
- Nenhuma combinação pode quebrar as fases atuais: os testes de alcance precisam continuar passando, e o salto longo não pode permitir pular uma missão (confira com os testes de conteúdo; se alguma fase ficar "furável", ajuste o alcance do movimento, não a fase).
- No HUD de toque, quando a combinação está disponível, os dois botões piscam juntos de leve na primeira fase em que isso vale, como dica sem texto.

## 2. Dancinhas no direcional
- No joystick, o direcional (d-pad) deixa de andar (o analógico anda) e passa a fazer quatro dancinhas, uma por lado, com o robô parado no chão: animação em laço curta e engraçada de corpo inteiro (braços, pernas, cabeça, antena), música/efeito curtinho no ritmo, e o Bipe (companheiro) dança junto. Qualquer outro comando interrompe. Controle sem analógico (só direcional) continua andando pelo direcional: detecte e mantenha.
- No toque: um botão pequeno de dança no menu de pausa ou segurando o robô com o dedo (escolha o que ficar melhor e conte no relatório). No teclado: teclas 1 a 4.
- Bichos por perto reagem (olham, pulam), vilões pequenos ficam distraídos por um instante: é brincadeira, não mecânica obrigatória.
- Em primeira pessoa e no óculos o robô não aparece: toque o som, faça o Bipe dançar na frente da câmera e balance de leve as mãos/HUD, sem mexer a câmera (enjoo).
- O cartão 62 (cinto de itens) usa o botão de cima do joystick para trocar de item, não o direcional; confirme no código que não há conflito.

## Como terminar
- Testes EditMode para a lógica das combinações (janela de tempo, estamina, uma vez no ar) e PlayMode para cada combinação e cada dança em toque e joystick de mentira. `tools/check.sh` com `CHECK OK`, `tools/test.sh` com `TEST OK`; nenhum teste existente apagado ou afrouxado.
- Imagens em sequência (3 quadros) de cada movimento e de cada dança; olhe e ajuste; folha em `docs/img/movimentos/sheet-movimentos.jpg`.
- Documente em `docs/guia-de-criacao.md`. Commit final: `feat(movimentos): combinações com pulo e corrida e dancinhas no direcional`. Sem push.
