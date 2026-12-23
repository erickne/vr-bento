# Cartão 34: a nave como base

Um lugar calmo para onde a criança volta: a nave do Bipe pousada numa clareira, com os bichos que ela já salvou soltos em volta e um espelho que abre o guarda-roupa. Leia `CLAUDE.md`, `docs/level-design.md`, `tools/levels/levelkit.py`, `Mechanics/Capture/` (como `creature` e `CreatureLook` funcionam), `Core/Events/GameEvents.cs`.

## Arquivos (só estes)

- `Assets/Bento/Mechanics/Hub/Sanctuary.cs`, `Mirror.cs`, `HubMechanics.cs` (novos).
- `tools/levels/nave.py` e o `levels/nave.json` que ele gera (não entra em `story.json`; o app abre pelo id).
- `Assets/Bento/Tests/PlayMode/Hub/HubPlayTests.cs`.

## Peças

- `sanctuary` (`radius=8`): ao nascer, lê o inventário (`Game.Inventory.Get("album:<espécie>")`) para as 12 espécies (`bunny, fox, squirrel, hedgehog, frog, bat, mole, bird, duck, turtle, goat, penguin`) e põe um bicho de cada espécie já salva passeando devagar dentro do raio (só o visual de `CreatureLook` com um passeio simples; não são capturáveis, não têm colisor). Também lê `villain:<look>` (`deer, hooded, alien, rival`) e põe cada vilão capturado, pequeno (escala 0,4), dentro de uma bolha parada num pedestal. Quando a criança chega a 1,5 m de um bicho, ele dá um pulinho e toca `Cue.PowerUp` (no máximo uma vez a cada 3 s por bicho). Propriedades: `int Animals`, `int Villains`.
- `mirror`: um espelho alto (moldura e vidro azul-claro). A 1,6 m, mostra uma estrela pulsando em cima; quando a criança aperta "usar" ali, publica `Signal { Name = "wardrobe" }` (uma vez por aperto).
- `HubMechanics.Register(MechanicRegistry)` registra `sanctuary` e `mirror`.

## A fase `nave`

Tema `forest`, 30 x 24: clareira plana, `rocket` no centro, `sanctuary` de um lado, `mirror` do outro, um `workshop` de enfeite não (não ponha oficina), algumas porcas, um trecho de `stumps` e um `deck` com `ladder` para brincar, sem vilão. Uma missão só, que nunca fecha sozinha: `zone:sair` numa `zone id=sair` na rampa da nave (é por ali que a criança volta ao mapa). Rode `python3 tools/levels/nave.py` e `tools/test.sh` (o `ContentLevelsTests` vai conferir `nave.json`: acrescente `sanctuary` e `mirror` aos tipos conhecidos NÃO; escreva no relatório que eu preciso acrescentar, e para o seu teste passar use `tools/test.sh play` e rode o EditMode sabendo que esse ponto reprova até eu ligar).

## Testes

Com 2 espécies e 1 vilão no inventário, `Animals == 2` e `Villains == 1`; sem nada, zero e nenhum erro; o espelho publica `wardrobe` só com a criança perto e o botão apertado.
