# Guia de criação

Para quem programa e é novo neste código. Cada parte tem um passo a passo e um exemplo mínimo completo.
As tabelas de campos ficam em [`pacotes.md`](pacotes.md) (historinha, temas, mecânicas do espaço) e em
[`level-design.md`](level-design.md) (formato da fase, peças e regras de desenho). As regras gerais estão em
[`../CLAUDE.md`](../CLAUDE.md): leia antes de começar.

Três comandos servem para tudo:

```bash
tools/check.sh                                  # compila em 2 s, sem Unity; precisa terminar em CHECK OK
tools/test.sh [edit|play|all]                   # testes no Unity (1 a 5 min); precisa terminar em TEST OK
tools/shot.sh <fase> <pasta> [historinha]       # fotografa a fase rodando o jogo de verdade (1 a 2 min)
```

Só um Unity roda por vez na máquina: `test.sh` e `shot.sh` esperam a vez sozinhos. Feche o editor do Unity
antes de rodar. O `test.sh` também gera os `.meta` dos arquivos novos; faça commit deles.

O `shot.sh` grava `<fase>-play.png` (com HUD), `-wide0..4.png` e `-walk0..2.png`. Na mesma pasta ficam os brutos
`<fase>.ppm.title.ppm` (abertura), `.map.ppm` (mapa), `.wardrobe.ppm`, `.intro1.ppm`, `.intro2.ppm` e
`.ending.ppm`; para ver um deles: `magick <pasta>/<fase>.ppm.map.ppm <pasta>/mapa.png`.

---

## (a) Uma historinha

Uma historinha é só uma pasta de arquivos em `Assets/Bento/Resources/Stories/<id>/`. Não precisa mexer em
`Core/` nem em `App/`. O exemplo pronto mais completo é `Stories/espaco/`.

1. Crie a pasta `Assets/Bento/Resources/Stories/fundo-do-mar/` com `story.json`:

   ```json
   {
     "id": "fundo-do-mar",
     "title": "Fundo do mar",
     "listed": true,
     "order": 3,
     "icon": "bubble",
     "color": "#2E8FD6",
     "levelsPerPage": 3,
     "intro": ["liftoff", "cruise"],
     "ending": ["cruise", "party"],
     "levels": ["recife-1"],
     "mechanics": ["nut", "checkpoint", "zone", "rocket"]
   }
   ```

   - `id` igual ao nome da pasta. `title` é só para você; a criança não lê.
   - `icon` é um nome de `Core/Hud/Icons.cs`; `color` é a cor do botão no seletor da abertura.
   - `levelsPerPage`: quantas fases por tela do mapa (padrão 5, no máximo 7).
   - `intro` e `ending`: quadros da abertura e do final, em ordem. Os quadros que existem estão em
     `Core/Menu/StoryFrames.cs`: `crash` (a nave cai e as engrenagens voam), `repair` (as engrenagens voltam e a
     nave vai embora), `liftoff` (a nave decola do chão), `cruise` (a nave voa entre planetas) e `party` (o Bipe
     acena e chove confete). Sem `intro`/`ending` vale a nave do Bipe (`crash` e `repair`).
   - `mechanics`: os nomes de peça que as fases usam. Se faltar um pacote, o jogo avisa no log ao abrir.
   - A tabela completa dos campos está em [`pacotes.md`](pacotes.md#storyjson).

2. Crie cada fase listada em `levels` (veja a parte (e)). Os níveis vão em `Stories/fundo-do-mar/levels/`.
3. O botão da nave no mapa abre a fase `nave` da historinha: copie `Stories/espaco/levels/nave.json` para
   `Stories/fundo-do-mar/levels/nave.json` (a nave não entra em `levels`; o app abre pelo id).
4. Tema próprio (opcional): `Stories/fundo-do-mar/themes.json`. Cada tema parte de outro e troca só o que disser:

   ```json
   { "themes": [ {
     "id": "recife", "from": "lake", "hour": "Morning",
     "top": "#E8D9A8", "sky": "#7FC8F0", "fog": "#9AD3F2",
     "rocks": ["rock_largeA", "@lilypad"], "rockTint": "#F08A7AA0",
     "particles": ["bubbles"], "ambience": "lake", "music": ["lake"]
   } ] }
   ```

   `rockTint`, `treeTint` e `smallTint` mudam o tom das pedras, das "árvores" e das plantinhas:
   `#RRGGBBAA`, onde `AA` é quanto da cor entra (`FF` tudo, `80` metade). Nomes de peças, partículas e sons
   estão em [`pacotes.md`](pacotes.md#nomes-que-existem).
5. Para o teste de alcance andar pelas suas fases, ponha o id em `ContentStories.Stories`
   (`Assets/Bento/Tests/EditMode/Content/ContentStories.cs`).

**Testar e fotografar.** `tools/check.sh`, depois `tools/test.sh edit` (confere legenda, missões, alcance) e
`tools/test.sh` inteiro. Foto: `tools/shot.sh recife-1 /tmp/fotos fundo-do-mar`. Olhe a abertura
(`.title.ppm`: o botão novo aparece no alto quando há duas historinhas ou mais), o mapa (`.map.ppm`: três fases por
tela) e as cenas (`.intro1.ppm`, `.intro2.ppm`, `.ending.ppm`).

---

## (b) Um personagem

Personagens de historinha moram no `story.json`, em `characters`. Eles aparecem nos três pedestais da abertura
(em roda pelos perfis) e vestem a criança dentro das fases daquela historinha. Quem lê o campo é
`Core/Level/StoryCatalog.cs`; quem desenha é `Core/Player/PlayerAvatar.cs`.

1. Acrescente ao `story.json`:

   ```json
   "characters": [
     { "id": "mergulhadora", "body": "#18A0A8", "accent": "#FFD23F", "visor": "#FF6F91", "head": "round", "scale": 1.0 },
     { "id": "polvo", "body": "#B04DE0", "accent": "#F4F4F6", "visor": "#3FD9C8", "head": "square", "scale": 1.1 },
     { "id": "coral", "body": "#FF6B4A", "accent": "#2E8FD6", "visor": "#FFC93C", "head": "tall", "scale": 0.95 }
   ]
   ```

   - `body` pinta o macacão inteiro (tronco, barriga, quadril, braços e pernas); `accent` é a mochila;
     `visor` é o vidro do capacete. O capacete, as luvas e as botas ficam claros.
   - `head`: `round`, `square` ou `tall`. `scale` muda só o desenho; o corpo que colide é o mesmo.
   - Escolha três cores de `body` bem diferentes entre si e do azul da primeira historinha (`#4080F2`).
     Evite `body` branco ou cinza: some contra o capacete.
2. Sem `characters`, valem os três robôs de sempre (`CharacterRoster.Builtin`), que só colorem os pedestais;
   dentro da fase a criança usa o macacão azul clássico.

**Testar e fotografar.** `tools/test.sh` (os testes de `Tests/EditMode/Acabamento` conferem que os personagens de
historinha vestem o macacão inteiro e que os robôs de sempre não mudam). Foto da primeira fase:
`tools/shot.sh recife-1 /tmp/fotos fundo-do-mar`; o `-play.png` mostra a criança de costas. Os pedestais só
aparecem vestidos com perfil salvo; perfil vazio mostra o robô cinza dormindo.

---

## (c) Um item de guarda-roupa

Os itens são código, em `Core/Cosmetics/CosmeticCatalog.cs` (lista `Items`). Cada item tem um id, um encaixe
(`CosmeticSlot`: `head`, `back`, `feet`, `body`, `trail`), o mundo onde fica escondido (`CosmeticWorld`) e uma
função que monta as peças com `Art.Part` / `Art.Cone` (ou, no encaixe `body`, só duas cores). A criança acha o
item encostando num baú `secret` na fase.

1. Escreva a função de desenho junto das outras do mesmo encaixe. As medidas são do boneco (1,2 m de altura;
   o encaixe da cabeça fica no centro da cabeça, raio 0,24 m):

   ```csharp
   // ---- cabeça ----
   private static void Snorkel(Transform b)
   {
       P(b, PrimitiveType.Cube, 0, 0.02f, 0.25f, 0.36f, 0.14f, 0.04f, Cyan);          // máscara
       P(b, PrimitiveType.Cylinder, 0.2f, 0.18f, 0.1f, 0.05f, 0.18f, 0.05f, Orange);   // tubo
   }
   ```

2. Acrescente o item na lista `Items`, no bloco do mundo:

   ```csharp
   new Cosmetic("lago_snorkel", CosmeticSlot.Head, CosmeticWorld.Lake, Snorkel),
   ```

   Item só de cor (encaixe `body`): `new Cosmetic("lago_coral", CosmeticSlot.Body, CosmeticWorld.Lake, null,
   new Color(1f, 0.45f, 0.3f), new Color(1f, 0.9f, 0.6f))`.
3. Esconda o baú numa fase do mundo, no roteiro Python: `L.entity(10, 32, "secret", "id=lago_snorkel", y=6)`
   (ou `L.put(10, 32, "secret", "id=lago_snorkel")` no chão). Rode o roteiro para gerar o JSON.
4. Atualize os números que os testes conferem: `WardrobeTests` (`Tests/EditMode/Wardrobe/`) conta 39 itens e
   o comentário no topo de `CosmeticCatalog` também diz quantos são.

**Testar e fotografar.** `tools/test.sh`. O `shot.sh` destrava um a cada cinco itens e veste o primeiro antes de
fotografar o guarda-roupa (`.wardrobe.ppm`); para ver o seu, ponha-o no começo da lista só durante a foto, ou
olhe o baú na fase (`-walk*.png`).

---

## (d) Uma mecânica nova

Mecânica é uma classe em `Assets/Bento/Mechanics/` (assembly `Bento.Mechanics`) que herda `MechanicBehaviour`
(`Core/Level/MechanicBehaviour.cs`). Ela monta o próprio visual com `Art`, lê argumentos `"chave=valor;..."`
(`Core/Util/Params.cs`), percebe a criança por distância (`PlayerWithin`) e avisa o resto do jogo publicando
eventos de `Core/Events/GameEvents.cs`. Missões, HUD, som e save só escutam eventos.

1. A classe (um `MonoBehaviour` por arquivo, com o nome do arquivo), por exemplo
   `Assets/Bento/Mechanics/Sea/Shell.cs`:

   ```csharp
   using Bento.Core;
   using UnityEngine;

   namespace Bento.Mechanics
   {
       /// <summary>Concha que se abre quando a criança chega perto e solta uma pérola (conta como "collect:pearl").</summary>
       public sealed class Shell : MechanicBehaviour
       {
           private const float OpenRadiusM = 1.5f;   // distância para abrir, em metros
           private static readonly Color ShellPink = new Color(1f, 0.7f, 0.75f);

           private int _amount;
           /// <summary>Verdadeiro depois de aberta.</summary>
           public bool Opened { get; private set; }

           protected override void OnInit(Params args)
           {
               _amount = args.GetInt("amount", 1);
               Art.Part(PrimitiveType.Sphere, transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, 0.35f, 0.7f), ShellPink);
           }

           private void Update()
           {
               if (Opened || !PlayerWithin(OpenRadiusM)) return;
               Opened = true;
               Game.Events.Publish(new Collected { Kind = "pearl", Amount = _amount });
               Game.Audio.Play(Cue.PowerUp, transform.position);
           }

           public override bool Answers(string goal) => !Opened && GoalKey.Matches(goal, "collect:pearl");
       }
   }
   ```

   `Answers` faz a seta do guia apontar para a concha enquanto a missão pede pérolas.
2. O pacote que registra o nome (achado sozinho, sem mexer no App), em `Sea/SeaMechanics.cs`:

   ```csharp
   using Bento.Core;

   namespace Bento.Mechanics
   {
       /// <summary>Registra as peças do Fundo do mar.</summary>
       [UnityEngine.Scripting.Preserve]   // o iOS não pode jogar a classe fora
       public sealed class SeaMechanics : IMechanicPack
       {
           void IMechanicPack.Register(MechanicRegistry registry) =>
               registry.Register("shell", c => MechanicBehaviour.Create<Shell>(c, "Shell"));
       }
   }
   ```

3. Use na fase: `L.put(8, 12, "shell", "amount=2")` e a missão `L.mission("conchas", ("collect:pearl", 2, "bubble"))`.
   Ponha `"shell"` em `mechanics` no `story.json`.
4. Se o teste de alcance precisar entender a peça (por exemplo, se ela faz pular), os números ficam em
   `Tests/EditMode/Content/ContentStories.cs`.
5. Precisa de um ícone novo para a missão? Acrescente um desenho em `Core/Hud/Icons.cs` (dicionário `Painters`)
   no mesmo estilo (cores lisas; o contorno escuro e a luz são postos sozinhos) e use o nome no `icon` do passo.

**Testar e fotografar.** Um teste de jogo em `Assets/Bento/Tests/PlayMode/Sea/SeaPlayTests.cs` (namespace
`Bento.Tests`, classe começando pelo nome da área), montado com `TestKit` (`Core/Testing/Fakes.cs`):

```csharp
[UnityTest]
public IEnumerator ConchaAbreEContaPerola()
{
    var game = TestKit.Game(out var player, out _);
    game.Mechanics.Register("shell", c => MechanicBehaviour.Create<Shell>(c, "Shell"));
    var collected = 0;
    game.Events.Subscribe<Collected>(e => { if (e.Kind == "pearl") collected += e.Amount; });
    game.Mechanics.Spawn("shell", TestKit.At(game, Vector3.zero, "amount=2"));
    player.Body.position = new Vector3(0f, 0f, 0.5f);   // o centro fica 0,6 m acima dos pés
    yield return null;
    Assert.AreEqual(2, collected);
    Object.Destroy(game.LevelRoot.gameObject);
    Object.Destroy(player.Body.gameObject);
}
```

As assinaturas de `TestKit` e `FakePlayer` estão em `Core/Testing/Fakes.cs`; veja um teste parecido (por exemplo
`Tests/PlayMode/Space/SpacePlayTests.cs`). Depois `tools/test.sh play` e uma foto de uma fase que use a peça.

**Elementos do cartão 60 (exemplos para copiar).** Em `Assets/Bento/Mechanics/Elements/`, registrados por
`ElementMechanics.Register` (chamado de `BiomeMechanics.Register`); cada um tem teste em `BiomesElementsPlayTests`:
- `boulder`: bola gigante que rola com aviso e pilastras para se esconder (`Boulder.cs`).
- `droptiles`: lajotas que caem e voltam (`FallingTiles.cs`).
- `gapbridge`: ponte com buraco e corrimão de corda (`GapBridge.cs`).
- `flameline`: fileira de chamas com aviso (`FlameJets.cs`); `torch` e `brazier` (`Torch.cs`, `Brazier.cs`, base `FirePot.cs`).
- `gust`, `sidewind`, `whirlwind`, `headwind`, `tailwind`: ventos visíveis (`Gust.cs`, `SideWind.cs`, `Whirlwind.cs`, `HeadWind.cs`, `TailWind.cs`).
- `lever`, `gate`, `crank`, `button`, `pushcrate`, `gong`, `cannon`, `lantern`: objetos de mexer com o botão usar, ligados por `signal` (base `UseObject.cs`); a `pushcrate` também anda quando a criança anda contra ela.
- `waterwheel`, `windmill`: rodas com plataformas (`WaterWheel.cs`, `Windmill.cs`, base `Wheel.cs`).
Fogo reutilizável: `FlameDance.Create(...)`; vento visível: `ElementArt.Streaks(...)` e `WindFlag.Create(...)`.

**Desafios do cartão 67 (exemplos para copiar).** Em `Assets/Bento/Mechanics/Challenges/`, registrados por `ChallengeMechanics`
(descoberto sozinho, não precisa de linha em outro lugar). Toda peça herda de `Challenge.cs`, que já faz o trabalho chato:
- `AddPad(...)` cria um piso; quem está em cima é levado junto quando ele se mexe, e `Belt` empurra (esteira, tronco).
- `Hurt(...)` tira um coração e volta ao ponto seguro; `SafePoint(...)` guarda a beira; `FellInto(...)` é a queda de 3 m no vão.
- `Shadow(...)` põe sombra embaixo do que voa; `Sound(...)` só toca perto; `UsePressed`/`UseHeld`/`JumpPressed` leem os botões.
- `SpawnPiece("gust", ...)` monta um combinado com peças já registradas (os ventos do cartão 60).
- Desenho comum em `ChallengeArt.cs` (tábua, corda, poste, pedra flutuante, lava, abismo, piscar de aviso).
Exemplos: ponte que anda (`SwayBridge.cs`), perigo com aviso (`Hammers.cs`), carona segurando (`Balloons.cs`, `SoapBubbles.cs`),
queda no vão (`Chasm.cs`). Ao criar um, declare o caminho em `ChallengeReach.cs` e ponha o nome em `ChallengeMechanics.Names`
(o teste `ChallengesReachTests` reprova quem esquece). Testes em `Tests/PlayMode/Challenges/`; foto: `BENTO_DESAFIOS_SHOT=<pasta>`
com o filtro `ChallengesPhotoPlayTests`.
Enfeites animados do cenário (sem colisor, só na borda) ficam em `Core/Scenery/DecorProps.cs`, uma lista por tema.
### Itens do cinto: mochila a jato, armas de brinquedo e discos voadores

A criança carrega um item de uso por vez; o botão de usar (o mesmo da bolha) vale só para o item na mão.
Com mais de um item na fase aparece, no alto no meio do HUD (abaixo da missão), a fileira de ícones (o da mão grande e aceso):
tocar num ícone troca; no joystick o botão de cima (`SwitchToolPressed`) passa para o próximo; no óculos o anel
de recarga mostra o ícone do item da mão. O cinto mora em `Core/Items/ItemBelt.cs` (`Game.Items`): cada item é
uma mecânica que se registra com nome e ícone (`Game.Items.Register`), o Core nunca cita as mecânicas.

**O campo `items` da fase.** Lista opcional, no topo do JSON do nível, dos itens que valem ali além da bolha:

```json
"items": ["jetpack", "icegun", "magnet", "boomerang", "paint", "blower"]
```

Sem o campo vale só a bolha. Na historinha 2 valem só os cinco itens do cartão 105 (as botas de mola ficam fora da
Lua: com gravidade 0,3 o pulão passaria por cima das paredes). A criança guarda no
save os itens que achou (`items` e `activeItem` no `SaveData`; save antigo sem esses campos abre só com a bolha),
mas numa fase sem o campo eles não aparecem e não disparam.

**Achar um item.** Peça `itempickup`, arg `id` = `jetpack`, `icegun`, `magnet`, `boomerang`, `paint`, `blower`,
`springboots`, `umbrella`, `lantern`, `shield` ou `skate`:
o ícone do item girando num pedestal. Pegar põe no cinto e já na mão; quem já tem não vê a peça. Meta de missão
`item:<id>`. Ponha o mesmo nome em `items` da fase, senão a criança pega e não pode usar.

| Item (`id`) | O que faz | Forte contra | Fraco contra |
|---|---|---|---|
| `jetpack` | segurar usar sobe enquanto tem combustível; soltar no ar desce devagar | | |
| `icegun` | raio reto: congela o vilão num bloco de gelo de pisar (4 s); não tira vida | vilão | ladrão |
| `magnet` | puxa as coisas de pegar de ~10 m por 3 s; arranca a peça do ladrão | ladrão | vilão |
| `boomerang` | vai e volta em arco, acerta vários e tira 1 vida de cada (o último golpe é da bolha ou do pisão) | | |
| `paint` | bola lenta em arco: vilão pintado fica sem ver e anda perdido (5 s); mancha o chão, que some | ladrão | |
| `blower` | vento em cone: empurra vilões e coisas leves; quem cai da plataforma reaparece em casa, tonto | ladrão | vilão |
| `springboots` | do chão, um pulão de 5,5 m (o pulo comum sobe 2,2 m); a mola arma de novo em 4 s | | |
| `umbrella` | no ar, segurar usar abre e desce devagar (até 4 s por voo); pousar deixa pronto de novo | | |
| `lantern` | 8 s de luz grande que anda com a criança; ao acender, vilão a menos de 7 m leva um susto e recua | | |
| `shield` | bolha por 8 s que aguenta um encostão ou tiro de vilão, estoura e empurra quem está perto; buraco e lava continuam valendo | | |
| `skate` | 5 s andando 1,7 vez mais rápido, com a prancha no pé | | |

Os cinco de baixo são do cartão 105 (`Mechanics/Tools/SpringBootsTool.cs` e vizinhos). O guarda-roupa mostra todos os
itens de uso numa prateleira embaixo do boneco: aceso o que a criança já achou, apagado e com cadeado o que falta.

A coluna "forte/fraco" acima é dos vilões antigos (`patrol`, `chaser`, `thief`). Desde o cartão 71 cada tipo de vilão
tem a sua linha numa tabela só (`ToyTargets.Table`, em `Mechanics/Tools/ToyTargets.cs`); quem não está lá vale 1 com
toda arma. Forte = 1,6 (efeito mais longo), fraco = 0,4:

| Arma | Forte contra | Fraco contra |
|---|---|---|
| `icegun` | lava (`magma`, chefão de lava) | gelo e neve (`snowman`, `penguin`, iéti) |
| `paint` | quem mira e atira (`cannon`, `monkey`, `tossers`, `spider`, `octopus`, `golem`, `tower`, `bomber`, `balloonist`, `snowman`), `ghost` | |
| `blower` | voadores e leves (`bomber`, `balloonist`, `diver`, `flock`, `owl`, `bat`, `bee`, `dragonfly`, `vulture`, `flyfish`, `stormcloud`, `popper`, `puffer`, `ghost`, `gull`, `pickpocket`, `monkey`, `spider`) | grandes (`giant`, `boulder`, `centipede`, `cloudwhale`, `sumo`, `octopus`, `golem`, `tower`, `snowman`, `crab`, `knight`, iéti, robô) |
| `magnet` | metal e escudo (`knight`, `crab`, `charger`, `roller`, `blower`, robô), quem carrega coisa (`gull`, `pickpocket`) | |
| `boomerang` | | |

O chefão usa a linha do seu visual (`Look`: `magma`, `yeti`, `robot`...) e nunca passa de 1. O que cada arma faz no
vilão: bumerangue tira 1 vida (no último ponto só atordoa), gelo congela num degrau, tinta deixa perdido, sopro empurra,
ímã arranca a guarda ou o que ele levava (senão atordoa). Num tipo novo de `Baddie`: `HasGuard` (o ímã desarma),
`Strip()` (o ímã tira algo que ele carrega), `ToyStruck(hit)` (reação própria, como o `blower` parando o vento),
`Airborne` (voa: sopro sem chão), `Trippable` (a rasteira derruba; padrão: pequeno) e `WatchesDance` (padrão: não chefão).

Forte aparece com estrelinhas douradas e efeito mais longo; fraco com fumacinha cinza e efeito curto. Ninguém se
machuca: o vilão só vai para a mochila pela bolha ou pelo pisão, como sempre. A mira usa a mesma ajuda da bolha.
O anel em volta do ícone mostra a recarga de cada arma; com a mochila a jato ele é a barra de combustível.

**Mochila a jato** (`Mechanics/Tools/JetpackTool.cs`). Tanque de `TankS` = 2,5 s, sobe a `RiseMps` = 4,5 m/s, teto
de `MaxHeightM` = 7 m acima do chão de onde decolou e `MaxAirS` = 6 s no ar com o jato. Enche devagar no chão e
na hora num **posto de combustível**: a peça `fuelpad` (a mesma da historinha 2) também enche esta mochila.
A mochila da historinha 2 (`jetpack` no `legend`, que estica o pulo) é outra peça e continua igual.

**Disco voador de hoje** (`saucer`). Agora dá para ficar em pé em cima dele, e ele leva a criança no sobe e desce
sem escorregar. `Tests/EditMode/Itens/ItensSaucerShortcutTests.cs` confere, em toda fase conferida, que do topo
do disco o pulo não alcança chão que do chão não se alcançaria (sem atalho).

**Disco voador de pilotar** (`ridesaucer`). A criança pula na cúpula e embarca; o direcional (ou o direcional
da tela) move no plano, numa altura fixa, devagar, sem atravessar parede; o pulo desce. A câmera só acompanha,
sem girar. Sombra suave e translúcida no chão (a mesma do robô, `BlobShadow`). Args: `area` (raio da área de voo, m, padrão 8), `height` (altura do voo acima
do ponto da peça, m, padrão 2,5), `speed` (m/s, padrão 3). O disco nunca sai do círculo de raio `area` em volta
de onde nasceu: use isso para que ele não leve a um atalho.

O `parquinho` (historinha de teste) tem o campo `items` com tudo, as seis peças de achar, um posto, um disco de
pilotar, um vilão (`patrol`, 3 vidas) e um ladrão para experimentar as armas.

---

### Vilões novos (cartão 61)

A lista completa de nomes, argumentos e como vencer cada um está em `docs/level-design.md` ("Vilões do cartão 61").
Para criar um tipo novo: herde de `Baddie` (`Mechanics/Villains/Baddie.cs`), escreva `Type`, `Think` e, se quiser,
`Setup` (ligue movimentos com `EnsureKit()`: `Hop`, `SuperJump`, `Sprint`, `Shoot`), `Size` (vida padrão),
`StompWorks`/`BubbleWorks` (quando o golpe conta) e um visual em `BaddieLook`. Acrescente as vozes
`voice_<tipo>_idle|warn|hit|defeat` em `Cue` e o tom em `CueLibrary.Voices`. Registre em `VillainMechanics`.
Para um chefão: herde de `Boss`, diga `Look`, `Voice`, `Configure` (ataques da fase 1) e `OnPhase` (o que entra depois).
Toda regra de justiça (zona segura, 2 s depois do respawn, teto de projéteis) já vem de `Fairness` e `MoveKit`.

### Paredes e sinal de fraqueza (cartão 74)

Nenhum vilão muda `transform.position` direto. Quem anda usa `Walk` (que chama `VillainMotion.TryStep`: varre uma
cápsula do corpo, desliza ao longo da parede, não sobe degrau maior que 0,6 m nem sai do chão); quem voa usa
`FlyToward` (varre uma esfera, para em parede e teto); empurrões usam `TryStep` com `out wall` (parede para o
empurrão). Travado contra parede por 1,5 s, o vilão desiste: fica 4 s sem ver a criança e volta para casa.
Quem só cai numa janela (casco aberto, de costas, cansado) diz `HasWindow => true`; se o jeito tem regra própria,
sobrescreva `WeakNow` e `WeakSpot`. A seta amarela (`WeakSign`) fica num filho `WeakSign` da raiz, fora do visual, e
acende sozinha quando a janela abre. Fora os chefões, a vida padrão não passa de `Baddie.NonBossMaxHits` (6);
quem precisa de menos sobrescreve `MaxHits` (o caranguejo: 3).

### Leva 2 (cartão 66)

Os tipos novos ficam em `Mechanics/Villains/Wave2/`, um por arquivo, e o visual de cada um em
`BaddieLook.Wave2.cs` (parte da mesma classe `BaddieLook`). Para um voador, herde de `Flyer` (`FlyHeightM`, `Begin`,
`FlyTo`, `Above`, `Flap`): ele cai para perto do chão quando atordoado e o pisão só vale baixo. `Baddie` ganhou
`Shove` (empurra sem tirar coração), `Heal` e `Grow`; `StompPoint` e `BubbleCenter` podem mudar onde o golpe conta
(a centopeia usa o rabo). Quem cria vilões ou muros usa `VillainCaps` (teto de vivos por fase). Chefões novos usam os
mesmos `Look`/`Configure`/`OnPhase`; o `Look` pode ser qualquer visual da leva 2, e a coroa vem sozinha.

## (e) Uma fase com o `levelkit`

As fases são geradas por roteiros Python; não edite o JSON à mão. O formato, as peças e as regras de desenho
(tamanho, ritmo, checkpoints, o que toda fase tem) estão em [`level-design.md`](level-design.md).

1. Crie `tools/levels/recife_1.py` (nome da fase com `_`):

   ```python
   """recife-1: chão plano, três pérolas, uma ponte e a nave no fim.
   Rode: python3 tools/levels/recife_1.py (na raiz do repositório)
   """
   import sys, os
   sys.path.insert(0, os.path.dirname(__file__))
   from levelkit import Level

   L = Level("recife-1", "Primeiro mergulho", "recife", 30, 12, story="fundo-do-mar")

   L.fill(1, 1, 10, 12, 0)                 # chegada (fileiras 1 a 10, colunas 1 a 12, altura 0)
   L.fill(1, 15, 10, 28, 1)                # do outro lado do vão, um degrau acima
   L.spawn(5, 2, yaw=90)                   # nasce olhando para o leste
   L.put(4, 5, "checkpoint")
   L.line(7, 4, 7, 8, "nut", "amount=1", every=2)
   L.put(3, 10, "shell", "amount=1")
   L.put(5, 18, "shell", "amount=1")
   L.put(8, 24, "shell", "amount=1")
   L.put(5, 11, "plate", "signal=ponte")
   L.entity(5, 13.5, "bridge", "signal=ponte;length=6;width=3;yaw=90", y=1)
   L.entity(5, 26, "rocket", yaw=270)
   L.put(5, 24, "zone", "id=nave;w=6;h=4;d=6")

   L.mission("conchas", ("collect:pearl", 3, "bubble"))
   L.mission("ponte", ("signal:ponte", 1, "jump"))
   L.mission("nave", ("zone:nave", 1, "ship"))
   L.save()
   ```

   - `fill(r0, c0, r1, c1, altura)`: chão; o que não for preenchido é buraco. Fileira 0 é o norte; cada célula
     tem 2 m e cada degrau 1 m.
   - `put` põe uma peça no chão da célula (a letra da legenda é escolhida sozinha); `line` repete na fileira;
     `entity` põe uma peça fora da grade, em metros (`y` é a altura).
   - `mission(id, (meta, quantidade, ícone), ...)`: as missões em ordem. A primeira fica à vista de onde a criança
     nasce; a última leva à `zone` da nave.
   - Para a Viagem ao espaço há ajudantes prontos em `tools/levels/espaco_kit.py` (`ring`, `walls`,
     `moon_gravity`, `ship`).
2. Rode na raiz: `python3 tools/levels/recife_1.py`. Ele grava
   `Assets/Bento/Resources/Stories/fundo-do-mar/levels/recife-1.json` e imprime o mapa em texto para você conferir.
   (Rodado de dentro de `tools/levels`, ele grava no lugar errado.)
3. Ponha `"recife-1"` em `levels` no `story.json`.

**Testar e fotografar.** `tools/test.sh edit` roda `ContentLevelsTests` (legenda, buracos, peças conhecidas,
missões) e `ReachabilityTests` (cada passo de missão alcançável em ordem, se a historinha estiver em
`ContentStories.Stories`). Depois `tools/shot.sh recife-1 /tmp/fotos fundo-do-mar` e olhe `-wide*.png` (a fase
de cima) e `-play.png` (com o HUD e os ícones das missões à esquerda).

---

## (f) Uma construção grande, uma caverna ou uma zona de clima

As peças de `Mechanics/Castle/` (lista, argumentos e medidas em [`level-design.md`](level-design.md), seção
"Construções grandes") são montadas de pedaços que outras peças podem reaproveitar:

- `CastlePiece` é a base: cria o canteiro `Site` (`CastleBuild`) com a paleta do argumento `look` (`CastleStyle`:
  `light`, `dark`, `wood`, `ice`, `sand`, `red`, `metal`, `rock`, `jungle`) e chama `Make(args)`. `Child<T>(nome, ponto, yaw,
  args)` cria outra peça dentro (o castelo é feito assim: torres, muralhas, portão, ponte, pátio, salão, masmorra).
- `Site.Block` (desenho + colisor), `Site.Cube`/`Shape` (só desenho), `Site.Solid` (só colisor; caixas com a mesma guinada
  moram num objeto só, para sair barato), `Site.Ramp` (colisor inclinado de escada), `Site.Torch` (tocha que tremula e
  ilumina o escuro). `CastleParts` tem parede com vãos, ameias, corrimão de guarda (alto e invisível, para não cair),
  escada reta, piso, escada de mão, coluna.
- Para o alcance, cada peça anota `Site.Pad` (pisos andáveis) e `Site.Link` (passagens: porta, escada, ponte, elevador,
  com `signal` quando só abrem por sinal). **Pisos não se ligam por encostar**: sem passagem anotada não há caminho.
  `CastleReach.CanReach` responde se dá para ir de um ponto a outro; `CastleLayoutTests` confere cada construção.
- O que deve sumir quando a criança entra vai num grupo: `var g = Site.Group("Andar1", Vector3.up * 3.5f);
  Site.See().Add(g, true)` (o `true` é "some quando ela está embaixo", para tetos e andares de cima; `false` é "some
  quando fica entre a câmera e ela", para paredes). `CastleSeeThrough` achata o grupo devagar (0,4 s) e só na terceira
  pessoa; no óculos e na primeira pessoa nada some. Os colisores ficam onde estão.
- Coisas que se mexem: `CastleMotion` (girar, balançar, boiar), `CastleFire`, `CastleFlag`, `CastleSmoke`.

**Exemplo mínimo: um poço com escada de mão.**

```csharp
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Torre d'água: caixa com escada de mão até a laje de cima. Args: h (m), look.</summary>
    public sealed class WaterTower : CastlePiece
    {
        private const float SideM = 4f;

        protected override void Make(Params args)
        {
            var h = Mathf.Max(3f, args.GetFloat("h", 6f));
            Site.Block(new Vector3(0f, h * 0.5f, 0f), new Vector3(SideM, h, SideM), Style.Wall);
            CastleParts.Floor(Site, Vector3.up * h, SideM, SideM, Style.Floor, Site.Art, "top");
            CastleParts.Ladder(Site, new Vector3(0f, 0f, -SideM * 0.5f - 0.05f), 0f, h);
            Site.Walk(new Vector3(0f, 0f, -SideM * 0.5f - 1.5f));
        }
    }
}
```

e uma linha no `CastleMechanics.Register`: `registry.Register("watertower", c => MechanicBehaviour.Create<WaterTower>(c, "WaterTower"));`.

**Zona de clima (`mood`).** Uma caixa (`w`, `h`, `d`, base em y=0 da peça) com o tema de dentro (`theme`). A primeira zona
de um nível cria o `MoodDirector` na raiz do nível; ele acha a zona mais de dentro onde a criança está (a de menor volume) e
mistura em 1 s o visual do nível com o do tema: névoa, tons de céu e chão, luz do sol, luz ambiente, cor de fundo e escuro
(`dark`; com escuro, as luzinhas `GlowSource` acendem, como nos níveis de caverna). A música do nível abaixa enquanto a
da zona (`music`, o nome de uma pasta de `Resources/Music`) sobe, e o ambiente (`ambience`) troca. Ao sair, tudo volta;
ao renascer, o clima já começa certo, sem mistura. O mesmo vale na primeira pessoa e no óculos (o maestro olha onde a
criança está, não a câmera). Toda `cavepart`, a `dungeon`, a `pyramid`, a `mine`, a `factory` e o porão do `ship` já trazem
a zona deles; para um lugar seu, ponha uma `mood` em volta.

Dois ganchos pequenos no motor sustentam isso: `SynthAudio.MusicFade` (fração da música do nível, 1 normalmente) e
`LookSetup.Tints(theme, out sky, out ground)` (os tons de céu e chão que o `LookSetup.Apply` já calculava).

**Testar e fotografar.** Construções novas ganham um caso em `CastleLayoutTests` (caminho do chão até o alto e de volta)
e, se mexem a criança, um teste em `Tests/PlayMode/Castle/CastlePlayTests.cs` com o corpo de verdade
(`PlayerMotor.Create`) e o piloto `CastlePilot.Walk`, que anda pelos pontos de `Site.Walk`.
## (f) Movimentos especiais e dancinhas

Tudo vive no motor (`Core/Player`). A conta é `MotorModel` (testada sem Unity em
`Tests/EditMode/Movimentos/MovimentosComboTests.cs`); `PlayerMotor` traz os comandos, as sondas de degrau e de
parede, os sons e os avisos; `PlayerAvatar` faz as poses. Os números ficam em `MotorSettings`, na parte
"Combinações com a corrida".

**Combinações.** "Correndo" quer dizer corrida ligada **ou** o botão de correr apertado até `ComboWindow`
(0,35 s) antes. Sem fôlego (`Exhausted`), nada de combinação. Quando a combinação usou o aperto de correr, a
corrida fica ligada no fim (o aperto não a desliga).

| Movimento | Como | O que faz | Aviso (`ActionMove.Kind`) | Som |
|---|---|---|---|---|
| Mergulho | pular correndo, andando | salto comprido e baixo (`DiveHeight`, `DiveSpeed`), gasta fôlego, soltar não encurta | `dive` | `Cue.Dive` |
| Cambalhota | correndo, pular de novo no ar | impulsinho (`SpinHeight`, `SpinBoost`), uma vez por pulo, depois do pulo duplo | `spin` | `Cue.Spin` |
| Escorregão | correndo, ação | carrinho baixo (`SlideSpeed`, `SlideSeconds`), gasta fôlego, abaixa o corpo | `slide` (a cada 0,12 s no caminho) | `Cue.Slide` |
| Pulo de parede | correndo, no ar, encostado numa parede, pular | empurra para longe da parede; uma vez por parede até pousar | `walljump` | `Cue.WallJump` |
| Barrigada | no ar, ação (depois do pulo duplo é a forte) | a de sempre; a forte agora tem som próprio | `pound` | `Cue.Land` / `Cue.Slam` |

Regras que seguram as fases:

- Correndo **na direção de um degrau** (algo a até 3 m na frente, entre 0,45 m e 1,95 m de altura), o pulo
  fica sempre o alto de sempre, para subir.
- Pular e logo apertar correr (dentro da janela, ainda subindo, sem degrau na frente) também vira mergulho.
- Nenhuma combinação vai mais longe que o pulo longo que já existia (arrancada + pulo, uns 6,3 m no plano):
  `CombosNeverReachFartherThanTheOldDashLongJump` reprova quem mudar isso. Se uma fase ficar furável, ajuste o
  movimento, não a fase.
- A cambalhota perto do topo sobe um pouquinho; já caindo, só freia a queda (apertar tarde não dá mais alcance).
- Caixa (`crate`) quebra com `slide`. Quem quiser reagir a outro movimento escuta `ActionMove` pelo `Kind`.

No toque, enquanto a criança corre de verdade pela primeira vez, os botões Pular e Correr piscam juntos de leve
(até o primeiro mergulho ou 10 s somados): é a dica, sem texto.

**Dancinhas.** Quatro, de 4 batidas de 0,4 s em laço, cada uma com corpo inteiro (braços, pernas, cabeça e
antena) e uma musiquinha (`Cue.Dance1..4`) que toca a cada laço:

| Seta / tecla | Dança |
|---|---|
| cima / 1 | robô (braços em L aos trancos) |
| direita / 2 | pião (gira com os braços abertos) |
| baixo / 3 | agachadinho (sobe e desce) |
| esquerda / 4 | tchauzinho (balança com os braços para cima) |

- Joystick: o direcional dança, o analógico anda. Um controle sem analógico continua andando pelo direcional:
  `GamepadInput` só passa a dançar depois de ver o analógico esquerdo mexer. Os menus continuam navegando pelo
  direcional (`InputFrame.Move`); só o robô o ignora (`InputFrame.MoveIsDpad`).
- Teclado: teclas 1 a 4.
- Toque: segurar o dedo parado em cima do robô por meio segundo; cada vez, a próxima dança. Arrastou, vira
  andar ou olhar como sempre.
- Só dança parado no chão. Andar, pular, ação, correr, usar, interagir, trocar item ou pausar interrompe.
- Na terceira pessoa o robô vira de frente para a câmera. Na primeira pessoa e no óculos a câmera não mexe:
  toca o som, o Bipe vem dançar no meio da frente e o painel do pulso balança de leve.
- Quem dança junto lê `PlayerMotor.Dancing`, `DanceIndex` e `DanceTime` (para bater no ritmo):
  o Bipe (`Bipe.Dancing`), os bichos a até 6 m (`Creature.WatchingDance`: param, olham e pulam) e o `WristHud`.

**Fotos.** `MovimentosShotPlayTests` fotografa 3 quadros de cada movimento e dança quando `BENTO_MOVES` aponta uma
pasta (rode o Unity com `-testFilter MovimentosShotPlayTests`, sob a trava `/private/tmp/bento-unity.lock`, como
o `tools/shot.sh`). A folha fica em `docs/img/movimentos/sheet-movimentos.jpg`.
