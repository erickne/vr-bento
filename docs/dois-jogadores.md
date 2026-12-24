# Jogar a dois na rede de casa

Dois aparelhos na mesma rede Wi-Fi jogam a mesma fase juntos. Sem servidor, sem conta, sem pacote novo:
só TCP do .NET (`System.Net.Sockets`). Código em `Assets/Bento/Core/Net/`.

## Como funciona

- **Anfitrião e convidado.** No mapa, o botão dos dois robôs abre a tela de jogar a dois.
  A antena faz este aparelho virar anfitrião (escuta na porta TCP 47571 e mostra o robô esperando).
  A porta faz o aparelho procurar o anfitrião; quando acha, mostra o robô do amigo e um botão de jogar.
- **Achar o anfitrião sem multicast** (`HostFinder`). O convidado tenta abrir TCP na porta do jogo em todos os
  253 vizinhos da sua sub-rede /24 ao mesmo tempo (500 ms de espera), lê o `Hello` de quem responde e confere a
  versão. Repete a cada 2 s enquanto a tela estiver aberta. Multicast/Bonjour no iOS exige permissão especial da Apple.
- **Mensagens** (`NetMessage`): cada uma tem 4 bytes de tamanho (até 4096) e 1 byte de tipo.
  `Hello` (versão do protocolo, historinha, perfil, fase), `Pose` (posição, direção, no chão ou no ar),
  `WorldEvent` (fase, chave, ação, peça, argumento, quantidade, ponto), `LevelChange`, `Bye`, `Ping` (1 por segundo).
  Versão diferente é recusada (o convidado desiste e o anfitrião volta a esperar).
- **Sessão** (`NetSession`): leitura e escrita em threads próprias, com filas; o jogo só lê as filas no `Update`
  da `NetBridge`. Nada de rede trava o quadro, e nenhuma exceção de socket sobe para o jogo.
  6 s sem ouvir o outro = caiu. O convidado tenta voltar a cada 2 s por até 30 s; o anfitrião volta a esperar.
  `Bye` encerra na hora, sem reconexão.
- **Cada aparelho simula o seu mundo.** Só viajam a pose (15 por segundo) e o que muda o jogo.
  A `NetBridge` escuta os eventos locais e manda; o que chega é aplicado aqui uma vez só (pela chave) e, enquanto é
  aplicado, a ponte não manda nada de volta (sem eco).
- **Ids das peças**: nome do objeto + posição de nascimento arredondada a 0,5 m + contador de repetidos,
  tirados de `LevelInstance.Spawned` logo depois de montar o nível. A ordem de montagem é a mesma nos dois aparelhos.
- **Peças que se repetem sozinhas** (`INetPiece`): a peça publica os eventos de sempre, então missão, inventário,
  álbum e save contam como se tivesse sido aqui. Hoje: porca/engrenagem/coração (`Collectible`), bicho (`Creature`:
  bolha segue o robô do amigo, estouro, entrega), vilão (`Villain`), botões (`PressurePlate`, `HeavyButton`),
  bandeira (`Checkpoint`, sem mudar o ponto seguro daqui).
- **O robô do amigo** (`RemotePlayer`): um `PlayerAvatar` sem motor e sem colisor que desliza até a pose recebida,
  vestido com o personagem do perfil do amigo. Não é o `Game.Player`, então nenhuma mecânica o vê.
- **Fase**: o anfitrião decide. O convidado que apertou jogar entra na fase do anfitrião quando ele entra numa
  (ou espera no mapa). Cada aparelho tem o seu save; bicho entregue entra nos dois álbuns.
- **Ícone no alto da tela** (`FriendBadge`): dois robôs em fundo verde com o amigo conectado; cinza, com um x e
  pulsando quando caiu.
- **Jogando sozinho nada muda**: sem sessão não existe `NetBridge`, nem socket, nem código de rede por quadro.
  O único acréscimo no mapa é o botão dos dois robôs.

## O que sincroniza

| Acontecimento | Como |
|---|---|
| Pegar porca, engrenagem, coração | some do outro lado e conta nas duas missões, uma vez |
| Bicho na bolha / estourou / entregue | a bolha segue o robô do amigo; entrega entra nos dois álbuns |
| Vilão vencido | some do outro lado e vai para a mochila dos dois |
| Botão, placa de pressão (e pontes ligadas a eles) | afunda e manda o mesmo `Signal` lá |
| Outros sinais do nível (`signal:x` nas missões, `signal=x` nas peças) | o `Signal` vai para o outro lado |
| Bandeira | fica verde lá e conta para a missão |
| Passo de missão que só anda "estando lá" | o mais atrasado pula para o passo do outro |
| Fase terminada | termina nos dois |

## O que não sincroniza (limites conhecidos)

- **Vilões em movimento, plataformas que andam, bichos soltos** andam por conta em cada aparelho e podem ficar em
  lugares diferentes. Só o resultado (vencido, entregue) viaja.
- **Caixas, baús, ladrões e outras fontes de itens** sem `INetPiece`: o item conta dos dois lados, mas a caixa não
  some do outro lado.
- **Sinais de cada criança** (`wardrobe`, falas do Bipe) não viajam, de propósito.
- As duas crianças precisam estar na **mesma historinha**; se não, a tela mostra um x no lugar do jogar.
- A procura só cobre a **sub-rede /24** do convidado (redes de casa típicas). Redes /16 ou com isolamento de
  clientes (Wi-Fi de visitas) não acham o anfitrião.
- Só **dois** aparelhos: um terceiro que conecta recebe `Bye`.
- Reconexão: o que acontece enquanto a conexão caiu fica guardado (até 256 acontecimentos) e é mandado quando volta.
  Depois de 30 s sem voltar, o convidado desiste e cada um segue sozinho.
- A primeira vez no iOS aparece o pedido de permissão de rede local (`NSLocalNetworkUsageDescription`,
  escrito por `Assets/VrBento/Editor/IosLocalNetworkPatch.cs`). Se a criança negar, a procura não acha nada.
  No Android a permissão `INTERNET` já é forçada em `ProjectSetup.cs` (`forceInternetPermission`).

## Testes automáticos

- `Tests/EditMode/Net/NetMessageTests.cs`: ida e volta de cada tipo, mensagem cortada, lixo, versão diferente.
- `Tests/PlayMode/Net/NetPlayTests.cs`: anfitrião e convidado no mesmo processo, só por 127.0.0.1.
  Conecta; pose chega; porca some do outro lado e conta uma vez nas duas missões; bicho entregue nos dois álbuns;
  anfitrião sai e o convidado segue jogando; versão diferente recusada; `HostFinder` acha o anfitrião no loopback.
- A varredura da sub-rede de verdade **não** é testada (os testes nunca tocam a rede real).

## Roteiro de teste em casa (dois aparelhos)

1. Os dois aparelhos na mesma rede Wi-Fi (não a de visitas). Instale a mesma versão nos dois.
2. Nos dois: escolha um perfil diferente (cores diferentes ajudam a ver quem é quem) na mesma historinha.
3. Aparelho A: no mapa, toque nos dois robôs e na antena. No iOS, aceite o pedido de rede local.
   Deve aparecer o robô de A e o robô cinza esperando.
4. Aparelho B: dois robôs, depois a porta. No iOS, aceite o pedido. Em até uns 3 s deve aparecer o robô de A
   colorido e o botão verde de jogar. Toque nele.
5. Em A, feche a tela e entre numa fase. B deve entrar na mesma fase sozinho.
6. Ande com A: o robô de A aparece em B e anda junto. Faça o contrário.
7. Pegue uma porca em A: some em B, e o número da missão sobe nos dois uma vez só.
8. Ponha um bicho na bolha em A e entregue: em B ele segue o robô de A e entra no cercadinho; abra o álbum nos dois.
9. Aperte um botão de ponte em B: a ponte aparece em A.
10. Desligue o Wi-Fi de A por 10 s: em B o ícone fica cinza e o robô some; o jogo de B continua.
    Religue: o ícone volta a ficar verde em até alguns segundos.
11. Feche o jogo em A: em B o ícone fica cinza e B continua sozinho.
