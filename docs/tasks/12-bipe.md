# Cartão 12: Bipe, o robô companheiro

Área de teste: `Companion`. Arquivos seus: tudo em `Mechanics/Companion/` (pasta nova). Namespace `Bento.Mechanics`. Pode usar (sem editar) `Core/Hud/Icons.cs`.

## Objetivo
O Bipe voa ao lado da criança e mostra, num balão com um ícone, o que fazer agora. Ele substitui todo texto de instrução do jogo.

## O que criar
### `Mechanics/Companion/Bipe.cs` (`MonoBehaviour`)
`public static Bipe Attach(GameContext game, Transform parent)`.
- Visual com `Art.Part`, cerca de 0.6 m: corpo (esfera azul-clara achatada), cabeça (esfera branca), dois olhos (esferas ciano), antena (cilindro fino com bolinha vermelha), dois bracinhos. Sem pernas: ele flutua com um leve sobe e desce (0.08 m, 1.5 Hz).
- Segue a criança: fica 1.1 m à direita e 1.4 m acima dos pés dela, em relação à "frente" da câmera (`game.Camera.PlanarForward`), com `SmoothDamp` de 0.35 s. Em primeira pessoa fica 1.6 m à frente e 0.9 m à direita, na altura de 1.2 m, para caber no campo de visão. Sempre olha para a criança.
- Balão: um quadrado arredondado branco (0.5 m) acima da cabeça com o ícone do passo atual (`Icons.Get(icon)` num `SpriteRenderer`), sempre virado para a câmera. Aparece em `MissionStepStarted`, fica 6 s, some, e reaparece por 4 s a cada 20 s sem `MissionProgressed`. Se `Count` > 1, mostre embaixo do ícone `Count` bolinhas, cinza as que faltam e verdes as feitas (no máximo 8).
- Comemoração: em `MissionProgressed` dá uma pirueta (gira 360 graus em 0.5 s). Em `MissionCompleted` mostra `star` no balão por 3 s. Em `CreatureEscaped` mostra `bubble` por 3 s (dica: tente de novo).
- Em `Signal` com nome `workshop_need` mostra `nut` por 3 s (faltam porcas).
- `public string BalloonIcon` (vazio quando escondido), `public bool BalloonVisible`, `public int Spins` para os testes.
- O sprite do balão precisa de um material que apareça sem luz: use `new Material(Shader.Find("Sprites/Default"))`. É a única exceção à regra de não usar `Find` (é `Shader.Find`, não busca de objetos).

## Testes obrigatórios
PlayMode `Tests/PlayMode/Companion/CompanionPlayTests.cs` (`TestKit.Game`, `FakePlayer`, `FakeCamera`):
1. Depois de 1.5 s, o Bipe está entre 1 e 2.5 m do centro da criança; teleportar a criança 12 m e esperar 2 s mantém isso.
2. `MissionStepStarted` com `Icon = "nut"` deixa `BalloonVisible` e `BalloonIcon == "nut"`.
3. `MissionProgressed` aumenta `Spins`.
4. `MissionCompleted` troca o balão para `star`.
5. `Signal` `workshop_need` mostra `nut`.
6. Com `FakeCamera.FirstPerson = true`, o Bipe fica à frente da criança (produto escalar com `PlanarForward` maior que 0.5).

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
