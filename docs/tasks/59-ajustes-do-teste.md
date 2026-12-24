# Cartão 59: defeitos e ajustes do teste de 24/12

Pedido do dono, depois de jogar no iPhone e no iPad: "Acho que vale mostrar o tempo de recarga. Tem vários bugs da tirolesa atravessando paredes. Assim como o telhado das casa some ao entrar nelas o que fica estranho. E o boneco pode subir nos telhados mas ele está sumindo. [...] Vale colocar estamina na corrida e deixar o botão de corrida como um toggle."

Leia antes: `CLAUDE.md`, `Mechanics/Adventure/Zipline.cs`, `Mechanics/Structures/House.cs` (e o resto de `Structures/`), `Mechanics/Capture/BubblerTool.cs`, `Core/Input/TouchInput.cs`, `GamepadInput.cs`, `InputFrame.cs`, `Core/Player/MotorModel.cs`, `MotorSettings.cs`, `PlayerMotor.cs`, `Core/Hud/Hud.cs`, `GogglesHud.cs`, `Core/Camera/ThirdPersonCamera.cs`, `tools/levels/` (gerador das fases) e os testes dessas áreas.

## 1. Tirolesa atravessando paredes
- Reproduza primeiro: ache nas fases (`Resources/Stories/*/levels/*.json`, geradas por `tools/levels/*.py`) toda tirolesa cujo trecho entre as pontas cruza um bloco, parede, casa ou morro. Escreva um teste de conteúdo (EditMode, junto de `ContentLevelsTests`) que falha para cada tirolesa cujo caminho do robô pendurado (com a folga do corpo) atravessa algo sólido da fase.
- Corrija as fases pelo gerador (mude as pontas ou a altura) e rode o gerador de novo; não edite o JSON na mão.
- Na mecânica: se, mesmo assim, o robô encostar em algo sólido no meio do caminho, ele solta da tirolesa em vez de atravessar. Teste PlayMode.

## 2. Casas: telhado que some e robô que some no telhado
- Hoje o telhado desaparece inteiro quando a criança entra, e o dono achou estranho. Troque por um corte que se lê bem: com a criança dentro, o telhado (e só a parede que fica entre a câmera e a criança) fica translúcido com fade suave de cerca de 0,25 s, e volta ao sair. Nada some de estalo.
- Em primeira pessoa (na tela ou no óculos) o telhado não muda: de dentro a criança vê o teto.
- O robô em cima do telhado some: descubra por quê (provável: a lógica de "está dentro" olha só a posição no chão e ignora a altura, ou a câmera entra no telhado). Em cima do telhado o robô e o telhado ficam visíveis e sólidos. Teste PlayMode: dentro da casa, em cima do telhado, fora.

## 3. Tempo de recarga do tiro visível
- O botão de disparo na tela mostra a recarga: um anel que enche em volta do botão enquanto recarrega, e o botão fica mais apagado até poder atirar. No joystick e no óculos o mesmo estado aparece no HUD (tela) e no painel do óculos, como um ícone pequeno de bolha com o mesmo anel. Sem texto.
- O dado sai da ferramenta por um caminho limpo: a ferramenta publica o quanto falta (fração de 0 a 1) num lugar que o Core lê sem citar `Bento.Mechanics` (um evento novo em `GameEvents.cs` é permitido neste cartão). Não mude `CooldownS` nem `QueueS`.

## 4. Corrida como liga e desliga, com estamina
- Hoje correr é segurar (gatilho esquerdo, clique do analógico) ou empurrar o direcional até o fim. Passa a ser liga e desliga: um botão de corrida na tela (ícone de tênis ou raio, perto do direcional, grande) e, no joystick, um toque no gatilho esquerdo ou no clique do analógico esquerdo ligam e desligam. Empurrar o direcional até o fim não liga mais a corrida sozinho.
- Estamina: correr gasta, andar ou parar recupera. Números no topo da classe (sugestão: 6 s de corrida cheia, 3 s para recuperar tudo, recuperação começa 0,5 s depois de parar de correr). Acabou: a corrida desliga sozinha e só religa com pelo menos 25% recuperado. Nada de punição: sem estamina a criança só anda.
- Barra de estamina sem texto: aparece perto do robô (ou no HUD) só quando não está cheia, some ao encher. Também no painel do óculos.
- O botão de corrida mostra o estado (ligado, desligado, sem estamina).
- A lógica mora no `MotorModel` (pura, testável em EditMode); o toggle mora na leitura dos comandos. `InputFrame.Run` continua existindo com o mesmo nome; decida se ele passa a ser "pedido de alternar" ou "corrida ligada" e ajuste todas as fontes (toque, joystick, teclado) e os testes de forma coerente. Explique a escolha no relatório.
- Confira as fases: se algum salto só fecha correndo, ele tem de caber dentro de uma estamina cheia (os testes de alcance em `ReachabilityTests` não podem afrouxar).

## Como terminar
- `tools/check.sh` com `CHECK OK`; `tools/test.sh` com `TEST OK` (hoje 231 de lógica e 348 de jogo). Nenhum teste existente apagado ou afrouxado; se um teste antigo descreve o comportamento que o dono pediu para mudar (correr segurando), reescreva-o para o comportamento novo e diga qual.
- Imagens: `tools/shot.sh <fase> <pasta>` numa fase com casa e numa com tirolesa; olhe as imagens (botões novos, anel de recarga, barra de estamina, casa com a criança dentro e em cima do telhado). Use um teste temporário se precisar de um ângulo específico, e apague-o.
- Commit final: `fix(jogo): tirolesa, casas, recarga visível e corrida com estamina`. Sem push.

Relatório curto por item: causa achada, o que mudou, o que viu nas imagens, últimas linhas dos testes, o que só dá para validar no aparelho.
