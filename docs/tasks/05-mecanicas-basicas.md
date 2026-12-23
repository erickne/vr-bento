# Cartão 05: mecânicas básicas

Área de teste: `Basics`. Arquivos seus: tudo em `Mechanics/Basics/` (pasta nova). Namespace `Bento.Mechanics`.

## Objetivo
As peças simples de plataforma: coletáveis, mola, bandeira de checkpoint, zona, perigo, bloco e enfeite.
Toda mecânica herda de `MechanicBehaviour` (leia `Core/Level/MechanicBehaviour.cs`) e percebe a criança com `PlayerWithin`.

## O que criar
`Mechanics/Basics/BasicMechanics.cs`: `public static class BasicMechanics { public static void Register(MechanicRegistry registry) }` que registra todos os nomes abaixo.

| Nome | Classe | Argumentos (padrão) | Comportamento |
|---|---|---|---|
| `collectible` | `Collectible` | `kind` (`nut`), `amount` (1), `radius` (0.9), `color` | Gira e flutua a 0.7 m do chão. Se a criança está a menos de `1.5 * Multiplier(Stat.Magnet)` m, voa até ela a 9 m/s. Ao chegar a `radius`: publica `Collected`, toca `Cue.Collect` (ou `Cue.CollectBig` se `amount` > 1 ou `kind` não é `nut`) e se destrói. |
| `nut` | `Collectible` | os mesmos | Atalho: `kind=nut`. Visual: cilindro dourado achatado de 0.35 m (uma porca). |
| `gear` | `Collectible` | os mesmos | Atalho: `kind=gear`. Visual: cilindro laranja de 0.6 m com 6 cubinhos em volta (dentes). Não é puxado pelo imã. |
| `spring` | `Spring` | `height` (5), `radius` (0.8) | Base vermelha com tampo amarelo. Quando a criança está dentro do raio, perto do topo (menos de 0.6 m acima) e descendo ou no chão: `Player.Launch(up * sqrt(2 * 25 * height))` mantendo a velocidade horizontal atual, `Cue.Spring`, e o tampo estica por 0.2 s. Espera 0.3 s antes de lançar de novo. |
| `checkpoint` | `Checkpoint` | `id` (vazio), `radius` (1.5) | Mastro com bandeira cinza. Na primeira vez que a criança entra no raio: `Player.RespawnPoint = posição`, a bandeira fica verde, publica `CheckpointReached`, toca `Cue.Checkpoint`. Só uma vez. |
| `zone` | `Zone` | `id`, `w` (4), `h` (3), `d` (4) | Invisível. Publica `ZoneEntered` cada vez que a criança entra na caixa (não a cada quadro). Caixa centrada em (0, h/2, 0). |
| `hazard` | `Hazard` | `w` (2), `h` (1), `d` (2), `color` (roxo) | Poça de lama ou espinheiro de mentira: caixa baixa colorida. Ao entrar: `Player.Respawn()`. Sem dano, sem contagem. |
| `block` | `Block` | `w` (2), `h` (1), `d` (2), `color` (cinza) | Bloco sólido (`BoxCollider`) com a base no chão. Para plataformas extras. |
| `prop` | `Prop` | `model` (`tree_oak`), `size` (3), `solid` (false), `tint` | Enfeite com `Art.Model`. Se o modelo não existir, não cria nada. |

Lance uma vez por entrada: guarde se a criança estava dentro no quadro anterior.
Os nomes dos modelos disponíveis estão em `Assets/VrBento/Resources/Kenney/` (use `ls`).

## Testes obrigatórios
PlayMode `Tests/PlayMode/Basics/BasicsPlayTests.cs`, com `TestKit.Game`, `TestKit.At` e `FakePlayer` (mova com `player.Teleport`):
1. `nut`: com a criança a 5 m nada acontece; teleportada para cima da porca, em até 3 quadros sai `Collected` com `Kind == "nut"` e o objeto é destruído. `game.Inventory.Get("nut") == 1`.
2. Imã: com `AddBuff(Stat.Magnet, 4, 10)` e a criança a 4 m, a porca chega e é coletada em menos de 2 s.
3. `gear` com `amount=1` publica `Kind == "gear"`.
4. `spring`: com a criança em cima, `player.LastLaunch.y` fica entre 15 e 16.5 para `height=5`.
5. `checkpoint`: muda `RespawnPoint` e publica `CheckpointReached` só uma vez, mesmo saindo e voltando.
6. `zone`: entrar, sair e entrar publica `ZoneEntered` duas vezes.
7. `hazard`: entrar chama `Respawn` uma vez.
8. `BasicMechanics.Register` registra os 9 nomes.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
