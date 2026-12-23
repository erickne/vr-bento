# Cartão 16: resposta visual a tudo o que a criança faz

Área de teste: `Fx`. Arquivos seus: `Core/Fx/` (pasta nova). Namespace `Bento.Core`. Não edite outros arquivos.

## Objetivo
Cada ação precisa de uma resposta que se vê: pegar uma porca solta faíscas, pousar levanta poeira, ganhar habilidade faz um clarão. Hoje as coisas somem em silêncio visual.

## O que criar
### `Core/Fx/Burst.cs` (`MonoBehaviour`)
Efeito de partículas sem `ParticleSystem` (o build remove módulos não usados e não temos assets): N pecinhas feitas com `Art.Part` (esferas ou cubos pequenos) que saem do centro, sobem, caem com gravidade, encolhem e somem.
`public static Burst Play(Transform parent, Vector3 position, Color color, int count, float speed, float seconds, float size = 0.12f, float gravity = 9f, bool flat = false)`. `flat` espalha só no plano horizontal (poeira). Direções com `new System.Random(seed)` onde a seed vem da posição, para ser estável em teste. Destrói a si mesmo ao terminar. `public int Alive`, `public bool Finished`. No máximo 24 peças por explosão.

### `Core/Fx/Ring.cs` (`MonoBehaviour`)
Anel que cresce e some no chão (cilindro achatado oco não existe: use 12 esferinhas num círculo que se afasta e encolhe). `public static Ring Play(Transform parent, Vector3 position, Color color, float radius, float seconds)`.

### `Core/Fx/FxDirector.cs` (`MonoBehaviour`)
`public static FxDirector Create(GameContext game, Transform parent)`. Escuta os eventos e dispara os efeitos (leia `Core/Events/GameEvents.cs` para os campos de cada evento; use a posição que o evento traz, ou `game.Player.Center` quando não traz):
- `Collected`: `Burst` amarelo (porca), laranja (engrenagem) ou branco (outros), 8 peças.
- `PlayerLanded`: `Burst` `flat` bege claro nos pés, 6 peças, só se a queda foi relevante (o evento traz a velocidade ou altura; se não trouxer, sempre).
- `PlayerJumped`: `Ring` branco pequeno nos pés.
- `PlayerLaunched` (mola): `Burst` 12 peças ciano para cima e `Ring`.
- `CreatureBubbled`: `Burst` azul-claro 10 peças. `CreatureDelivered`: `Burst` rosa e amarelo 14 peças (dois bursts). `CreatureEscaped`: `Ring` azul-claro.
- `AbilityGranted`, `MissionCompleted`: `Ring` dourado grande em volta da criança e `Burst` dourado 20 peças.
- `CheckpointReached`: `Ring` verde. `PlayerRespawned`: `Ring` branco.
- `BuffStarted`: `Burst` da cor do efeito (velocidade amarelo, pulo verde, ímã vermelho).
- Limite: no máximo 6 efeitos vivos ao mesmo tempo; os que passarem disso são ignorados. `public int Live`, `public int Played`.
Tudo vira filho de um objeto `Fx` criado por ele (não do nível, para não morrer junto no meio da animação), e ele limpa a lista quando os efeitos terminam.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Fx/FxPlayTests.cs` (`TestKit.Game`, `FakePlayer`):
1. `Burst.Play` com 8 peças: `Alive == 8` no primeiro quadro; depois de `seconds + 0.2` o objeto foi destruído.
2. Duas chamadas na mesma posição dão as mesmas direções (compare a posição da primeira peça após 3 quadros com tolerância de 0.05... simplifique: compare logo após criar, expondo `public Vector3 FirstVelocity`).
3. `flat: true` dá `FirstVelocity.y` igual a 0.
4. `FxDirector`: publicar `Collected` aumenta `Played`; publicar 10 de uma vez deixa `Live` em no máximo 6.
5. `MissionCompleted` e `PlayerLaunched` aumentam `Played` em 2 cada.
6. Destruir o `FxDirector` solta as inscrições (publicar depois não lança erro).

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
