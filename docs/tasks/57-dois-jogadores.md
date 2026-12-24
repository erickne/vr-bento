# Cartão 57: dois jogadores na rede de casa (leva 11)

Dois aparelhos na mesma rede Wi-Fi jogam a mesma fase juntos: cada criança vê o robô da outra, e o que uma pega, captura ou entrega vale para as duas (mesmas missões, mesmo álbum). Sem internet, sem conta, sem texto para a criança.

Leia antes: `CLAUDE.md`, `App/GameApp.cs`, `Core/Events/*`, `Core/Missions/*`, `Core/Save/*`, `Core/Player/PlayerAvatar.cs`, `Core/Menu/WorldMap.cs`, `Mechanics/Basics/Collectible.cs`, `Mechanics/Capture/*`, e `Assets/VrBento/Editor/BuildCommands.cs`.

## Decisões já tomadas (não reabra)

- **Sem pacote de rede novo.** Sockets TCP do .NET (`System.Net.Sockets`), um anfitrião e um convidado. Motivo: o jogo é pequeno, o projeto roda num Mac de 8 GB e um pacote de rede grande traria objetos de rede, geração de código e risco no build de iOS.
- **Achar o anfitrião sem multicast.** No iOS, broadcast/multicast UDP exige uma permissão especial da Apple que este projeto não tem. Então o convidado procura o anfitrião tentando conectar por TCP na porta do jogo em todos os endereços da própria sub-rede /24 (254 tentativas em paralelo, tempo limite curto, repetindo a cada poucos segundos enquanto a tela de entrar estiver aberta). Isso só precisa da permissão comum de rede local.
- **Cada aparelho simula o próprio jogador e o próprio mundo.** Só viajam pela rede: (a) a pose do jogador (posição, direção, estado de animação) umas 15 vezes por segundo, mostrada no outro aparelho como um segundo robô que não colide nem ativa nada; (b) os acontecimentos que mudam o jogo, identificados pela peça: coisa coletada, bicho capturado, bicho entregue, botão/ponte acionado, checkpoint, vilão derrotado, passo de missão concluído, fase concluída. Quem recebe aplica o mesmo efeito de forma idempotente (aplicar duas vezes não muda nada). Vilões e plataformas móveis rodam em cada aparelho por conta própria e podem ficar um pouco diferentes; isso é aceito e deve ficar escrito no doc.
- O anfitrião decide a fase; o convidado entra na fase em que o anfitrião está (ou espera no mapa do anfitrião). O progresso salvo é o de cada aparelho: ao terminar, cada um grava no próprio perfil, e os bichos entregues entram no álbum dos dois.

## O que fazer

1. `Core/Net/` (novo): `NetMessage` (formato binário simples com tamanho na frente; tipos: Hello com versão do protocolo, historinha e fase; Pose; WorldEvent com id da peça e tipo; LevelChange; Bye), `NetSession` (anfitrião ou convidado; leitura e escrita em threads próprias com filas, entregando mensagens na thread do Unity no `Update`), `HostFinder` (a varredura da sub-rede), reconexão simples e fim limpo quando o outro sai (o jogo continua sozinho, sem travar).
2. **Robô da outra criança**: um `PlayerAvatar` sem motor, com interpolação entre poses e a cor/personagem do perfil dela (viaja no Hello).
3. **Ponte de eventos** (`Core/Net/NetBridge.cs`): escuta os eventos locais do `Game.Events` que mudam o jogo, envia, e ao receber aplica no mundo local. Veja como cada peça é identificada (se as peças não têm id estável por fase, crie um derivado da posição na célula e do tipo, igual nos dois aparelhos) e como marcar um evento como "veio da rede" para não reenviar em eco.
4. **Telas, sem texto**: no mapa, um botão novo com ícone de dois robôs (crie o ícone em `Core/Hud/Icons.cs`). Tocar abre uma tela com dois botões grandes: "chamar" (ícone de antena: vira anfitrião e mostra um robô esperando) e "entrar" (ícone de porta: procura; quando acha, mostra o robô do anfitrião e um botão de jogar). Durante o jogo a dois, um ícone pequeno no HUD mostra que o amigo está conectado e muda quando cai.
5. **Build**: o iOS precisa de `NSLocalNetworkUsageDescription` no Info.plist (escreva um passo de pós-build em `Assets/VrBento/Editor/`; texto em português: "Para jogar a dois com outro aparelho da sua casa."). O Android precisa da permissão `INTERNET` (confira como o projeto declara permissões).
6. **Testes**: EditMode para o formato das mensagens (ida e volta de cada tipo, mensagem cortada, versão diferente recusada). PlayMode com anfitrião e convidado no mesmo processo por `127.0.0.1`: conecta, a pose de um aparece no outro, um coletável pego num lado some no outro e conta na missão dos dois uma vez só, um bicho entregue entra no álbum dos dois, a queda da conexão não trava o jogo. `HostFinder` testado contra o loopback (a varredura real de sub-rede não dá para testar aqui: diga isso).
7. `docs/dois-jogadores.md`: como funciona, o que é sincronizado e o que não é, limites conhecidos, e o roteiro de teste em casa com dois aparelhos (passo a passo curto).

## Regras

- Jogar sozinho não pode mudar em nada: sem sessão aberta, nenhum socket é criado e nenhum código de rede roda por quadro.
- `App/GameApp.cs` recebe só a fiação mínima.
- Nada de bloquear a thread do Unity com rede; nada de exceção de socket derrubando o jogo.
- `tools/check.sh` com `CHECK OK`; `tools/test.sh` (todos) com `TEST OK` (hoje 216 de lógica e 332 de jogo; nenhum apagado ou afrouxado).
- Foto da tela nova (teste PlayMode temporário que grave a imagem, se o `tools/shot.sh` não chegar nela; apague depois).
- Commit final: `feat(net): dois jogadores na rede de casa`. Sem push.

Relatório curto: o que mudou por item, últimas linhas dos testes, o que viu na foto, e com destaque o que só dá para validar com dois aparelhos de verdade.
