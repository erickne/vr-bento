# Objetos com volume (cartão 98)

Terceira etapa do gráfico novo. Mora em `Assets/Bento/Core/Scenery/Objetos*.cs` e em três shaders
(`Toy`, `Cliff`, `Terrain`). Só troca o desenho: colisores e tamanhos de jogo não mudam.

## O que muda

| Parte | Como | Onde |
|---|---|---|
| Árvore, moita, pedra, toco (modelos do Kenney e `Art.Rock`) | subdivisão de Loop por casca: a copa fica redonda e com gomos, o tronco fica como está; cor do vértice mais escura embaixo e entre os gomos | `ObjetosMesh` |
| Todo o cenário (filho `Scenery`) | malha marcada como cenário (quarto UV, x = 1; o material é o mesmo de antes, nenhum material novo): tom próprio pelo lugar da peça, copa com manchas largas, lado de baixo mais fundo, sol atravessando a folha, pé mais fundo e borda mais clara nas peças de quina, rajadas de vento | `ObjetosEstilo.Scenery(Mesh)`, `Toy.shader` |
| Chão de andar | manchas largas de tom, ondas de areia, manchas úmidas, brilho fraco de neve (só de perto) | `Terrain.shader` (`_ObGround`) |
| Miudezas do chão | tufos baixos e pedrinhas da cor do chão, numa malha só, sem colisor | `ObjetosDetail` |
| Parede de cada bioma | musgo nas camadas (floresta), faixas de arenito (deserto), blocos lisos de gelo, pedra molhada (caverna), colunas de basalto com lava nas juntas (vulcão), gomos de nuvem, lama e raízes (pântano), granito (montanha) | `Cliff.shader` (`_ObBase`, `_ObA`, `_ObB`), `ObjetosEstilo.Theme` |

O desenho da parede e do chão sai do `ThemeDef` (borda fofa, veios, brilho, mesa, troncos, neve), sem citar tema
pelo nome: tema novo em `themes.json` cai no mais parecido.

## Níveis do gráfico

| Nível | O que liga |
|---|---|
| Off | nada: as mesmas malhas e os mesmos materiais de antes (o componente nem monta nada) |
| Leve | só cor: material de cenário, parede do bioma e tom do chão |
| Médio e Completo | mais a malha redonda, o vento a mais e as miudezas do chão |

`BENTO_OBJETOS=0` deixa os objetos de antes em qualquer nível (fotos de comparação). O global `_VrFxObjetos`
(0, 1, 2) é o que os três shaders olham; em 0 eles fazem a conta de antes.

## Orçamento

Triângulos a mais por fase: malhas redondas até 10,5% (teto de 60 mil) e miudezas até 3% (teto de 12 mil) dos
triângulos da fase, ou seja, no máximo +13,5%. O teto das malhas reparte de perto do caminho para longe: primeiro
as copas com duas voltas de subdivisão (60% do teto), depois uma volta no resto. O que não coube fica com a malha
de antes e ganha só a cor.

Nenhum material novo por peça: o material de cenário é um por material de origem, e a variação por peça sai do
lugar dela no mundo dentro do shader (sem `MaterialPropertyBlock`).

## Fotos e testes

`BENTO_OBJETOS_FOTOS=pasta` liga `ObjetosFotoPlayTests` (antes, depois e Off das mesmas câmeras, e o custo).
`ObjetosPlayTests` cobre: Off igual a hoje, troca que vai e volta, colisores iguais, orçamento em todas as fases
e zero alocação por quadro.

## Segunda volta

| Parte | Como | Onde |
|---|---|---|
| Árvore e moita (modelos `tree_*`, `*bush*`) | copa de 3 a 5 bolas macias dentro da caixa da copa de antes (pinheiro: cones macios em pilha), tronco que afina e abre no pé; 8 lados de perto, 6 de longe; a sombra que a copa lança encolhe 14 cm para a bola não se sombrear em facetas | `ObjetosCopa.Tree`, passada `ShadowCaster` de `Toy.shader` |
| Enfeites de primitivos (`@snowpine`, `@twisted`, `@bigshroom`, `@burnt`) | uma malha nova por enfeite num filho `ObjetosProp`; as partes de antes ficam escondidas só no nível cheio; o colisor é o das partes de antes | `ObjetosCopa.Prop`, `Objetos.Remake` |
| Chão | textura pequena vista de cima (4 pontos por célula): trilha batida de onde a criança nasce até marcos, cercados e foguete (caminho mais curto), e sombra macia embaixo das árvores; grama mais alta só junto das paredes | `ObjetosChao`, `Terrain.shader` (`_ObMap`), `ObjetosDetail` |
| Parede da caverna e do pântano | caverna: camadas finas, fios de água que brilham, pontas de estalactite na beirada; pântano: barranco de lama, raízes grossas, musgo pendurado | `Cliff.shader` |
| Materiais | nenhum material novo por peça: o cenário é marcado na malha (quarto UV); só a folha do pinheiro de neve e da árvore torta ganha um material de folha por cor | `ObjetosEstilo.Scenery(Mesh)` |

## Terceira volta: formas macias e vida (como usar)

Tudo aqui é a base para os outros objetos ficarem como as árvores. Quem mexe numa peça usa só o que está nesta
seção; `Core/Art/*`, os shaders e `Core/Scenery/Objetos*.cs` não são editados pelos grupos.

Regras:

- **O colisor nunca mexe e nunca some.** A forma nova fica dentro do colisor de antes (pode afinar o colisor para
  caber melhor, nunca tirar). O que segura a criança só ganha movimento no desenho: marca do `Vida` (shader) ou
  `Balanco` num filho só de desenho.
- **`Vida.On` decide.** Se for falso (nível Off ou `BENTO_OBJETOS=0`), monte a peça de antes, igual a hoje. É o
  "antes" dos vídeos. A escolha é feita quando a fase é montada.
- As formas macias já vêm **em metros** (escala 1, a curva não deforma) e ficam em cache por tamanho (passos de
  1 cm): use poucos tamanhos diferentes. Nenhum material novo: `Art.Soft` usa os mesmos de `Art.Part`.
- Sem script por peça para movimento contínuo: é a marca do `Vida`. `Balanco` só roda nos instantes do golpe.

| Forma (`RoundMesh`) | Origem | Triângulos |
|---|---|---|
| `SoftBox(tamanho, raio, steps = 2)` | centro | 108 (steps 3: 204) |
| `Capsule(raio, altura)` | base em y = 0 | 192 |
| `Dome(raio, altura)` | base em y = 0 | 96 |
| `Torus(raioDoAro, raioDoTubo)` | centro, deitada | 256 |
| `Lathe(perfil)` | o y do perfil | 24 por ponto do perfil |
| `Roof(largura, altura, comprimento)` | base em y = 0, cumeeira no eixo z | 16 |
| `Cloth(largura, altura)` | lado preso em x = 0, centrado em y | 48 |

| `Vida.Kind` | O que faz | `amount` |
|---|---|---|
| `Sway` | balança com o vento, mais no alto | metros no topo |
| `Cloth` | pano que ondula a partir do lado preso | metros na ponta solta |
| `Breathe` | incha e desincha devagar | fração (0.03 = 3%) |
| `SpinBob` | gira no eixo y da peça e sobe e desce | metros de sobe e desce |
| `Wobble` | treme feito gelatina, mais no alto | metros no topo |

O quarto parâmetro de `Vida.Mark` é a velocidade (1 = normal). A sombra e o contorno acompanham.

Cinco exemplos para copiar (`parent` é o `Transform` da peça; `ObjetosFotoPlayTests.Sample` tem todos montados):

```csharp
// 1. Caixa macia no lugar de Art.Part(PrimitiveType.Cube...): mesma posição (centro), tamanho em metros.
if (Vida.On) Art.Soft(RoundMesh.SoftBox(new Vector3(0.9f, 0.5f, 0.6f), 0.1f), parent, new Vector3(0f, 0.25f, 0f), wood);
else Art.Part(PrimitiveType.Cube, parent, new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.6f), wood);

// 2. Poste de cápsula: a posição é o pé do poste (não o meio, como no cilindro do Art.Part).
Art.Soft(RoundMesh.Capsule(0.06f, 1.5f), parent, Vector3.zero, wood);

// 3. Peça de torno (vaso): pontos (raio, altura) de baixo para cima; ponto repetido = quina viva.
Art.Soft(RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.34f, 0.25f),
    new Vector2(0.3f, 0.5f), new Vector2(0.22f, 0.6f), new Vector2(0f, 0.6f) }), parent, Vector3.zero, clay);

// 4. Bandeira de pano que ondula: presa no poste em x = 0; 0.07 m de onda na ponta.
var flag = Art.Soft(RoundMesh.Cloth(0.8f, 0.5f), parent, new Vector3(0.05f, 1.15f, 0f), red);
Vida.Mark(flag, Vida.Kind.Cloth, 0.07f);

// 5. Balanco: o colisor fica em parent; o desenho vai num filho, e é o filho que amassa.
var visual = new GameObject("Visual").transform;
visual.SetParent(parent, false);
Art.Soft(RoundMesh.SoftBox(Vector3.one * 0.8f, 0.12f), visual, Vector3.up * 0.4f, wood);
var balanco = Balanco.On(visual);
// ...quando a criança cai em cima:        balanco.Squash();
// ...quando esbarra de lado:              balanco.Bump(game.Player.Center);
```

Mais: `Art.Soft(..., outline: false)` dá o material de cenário (sem contorno). `Art.Merge(raiz, "chave")` junta as
peças paradas debaixo de `raiz` numa malha por material (menos peças para desenhar); pula quem tem script e não
toca em colisor; chame no fim da montagem, antes de guardar referência a `Renderer`.

Vídeo de antes e depois (10 s, lado a lado):

```sh
BENTO_OBJETOS_VIDEO=<pasta> BENTO_OBJETOS_FASES=floresta-1 BENTO_OBJETOS_ALVO=House  # ou _VISTA=0..4, _ANDA=1, _AMOSTRA=1
# roda o teste Objetos_video (PlayMode) e depois: tools/objetos-video.sh <pasta> floresta-1 saida.mp4
```

`BENTO_OBJETOS_ALVO` enquadra o primeiro objeto da fase cujo nome contém o texto; `_ANDA=1` faz a criança andar;
`_SEGUNDOS` muda a duração; `_AMOSTRA=1` filma uma fileira com todas as formas e tipos de vida. O "antes" é
`Objetos.Off` (igual a `BENTO_OBJETOS=0`). Apague os quadros `.ppm` depois de juntar (quase 1 GB por fase).

### Grupo 1, parte (a): enfeites do tema

`DecorSoft` redesenha os enfeites de primitivos do `DecorProps` (cerca, placa, bandeirola, casinha, barraca,
lampião, pote, estátua, anel de cogumelos, cogumelo que brilha). O enfeite de antes continua montado, com os
colisores dele, e só some do desenho no nível cheio (Médio e Completo), como as árvores: `Objetos.Redraw` monta o
desenho novo num filho `ObjetosProp` com os materiais das partes de antes. Vida: placa e lanterna penduradas
balançam (`SceneryMotion`), bandeirola e toldo são pano com onda (`Vida.Kind.Cloth`), cogumelos balançam, e os
modelos postos pela fase (`prop`: palmeira, árvore, cogumelo) balançam ou respiram pela marca do `Vida`.

### Grupo 1, parte (b): casa e oficina

`House` ganhou duas coisas firmes e um enfeite. Firmes (peças do telhado, com colisor, ficam transparentes com
ele; valem em todo nível de gráfico e só saem com `BENTO_OBJETOS=0`): as duas empenas, que fecham as pontas do
telhado, e a chaminé. A chaminé entra no primeiro quadro, com a fase já montada, num canto do telhado (primeiro
os de trás) onde nenhuma outra peça da fase fica a menos de 0,9 m nem tem o caminho entre duas delas passando por
ali (`House.FreeChimneySpot`); sem canto livre a casa ganha uma boca de fogão só de desenho na parede de trás,
acima da cabeça. Os colisores de antes (paredes, lajes, piso de cima) não mudaram. Enfeite (`HouseTrim`, só
com `Vida.On`, sem colisor): telhas sobre as lajes no mesmo beiral, cumeeira, chapéu e fumaça da chaminé, cantos
roliços, viga no alto, batentes e verga, porta de duas folhas abertas e encostadas na parede (8 cm), janelas
acesas e a placa pendurada que balança, com o braço a 2,5 m e a ponta de baixo acima da cabeça do robô (1,2 m).
O enfeite some inteiro enquanto o telhado ou alguma parede está transparente. A tenda ganha mastro e bandeira de
pano. A fumaça é do kit de efeitos: só sai perto da câmera do jogo.

`Workshop`: bancada de cantos redondos com gavetas, caixa de ferramentas e martelo (uma malha por cor, dentro do
mesmo colisor), a seta gira no desenho (`Vida.Kind.SpinBob`; no nível Off continua o giro do script) e a bancada
amassa (`Balanco`) na troca e quando faltam porcas.

Vídeo com volta em torno do alvo: `BENTO_OBJETOS_ORBITA=150 BENTO_OBJETOS_ANGULO=105 BENTO_OBJETOS_PERTO=1`
(graus da volta, de onde começa, e a criança vai para perto do alvo para os efeitos saírem).

### Grupo 1, parte (c): construções grandes (Mechanics/Castle)

Tudo só no desenho e só com `Vida.On`; sem gráfico (ou com `BENTO_OBJETOS=0`) volta a montagem antiga, com o
movimento por script. Nenhum colisor mudou e nenhuma peça firme nova entrou.

- **Peças paradas ficam soltas**: juntar o grupo `Art` numa malha por cor foi desfeito. A varredura de colisão
  mede cada peça (vareta, peça fina, área mínima por peça) e a malha juntada perdia essas isenções.
- **Bandeira** (`CastleFlag`): um `RoundMesh.Cloth` com `Vida.Kind.Cloth`; o script das faixas fica desligado.
- **Moinho**: armação das pás juntada, pano de verdade em cada pá (ondula na beira); o giro continua do `CastleMotion`.
- **Farol**: o facho são dois cones de luz (`RoundMesh.Lathe`) no lugar das duas ripas; mesmo giro, mesmo alcance.
- **Navio**: velas de pano presas na verga, a barra de baixo ondula devagar; o balanço do conjunto continua.
- **Fábrica**: engrenagem com aro, raios, miolo e dentes (uma malha por cor), girando como antes.
- **Pirâmide**: os degraus grandes ganham quina gasta (`SoftBox` do mesmo tamanho, arredondado para dentro).
- **Vila na árvore**: as copas balançam no vento (`Vida.Kind.Sway`); o colisor da copa fica parado.
- **Pano visto de frente**: a onda do `Vida.Kind.Cloth` ia só na direção da normal e de frente não aparecia;
  agora a beira solta também sobe e desce (`VidaClothFlap` em `Vida.cginc`). Vale para todo pano do jogo.

Vídeo de construção alta: `BENTO_OBJETOS_RECUO=1.5` afasta a câmera da volta (com `BENTO_OBJETOS_ORBITA`).

### Bateria final: o que se vê segura (enfeites refeitos)

O desenho novo de um enfeite não pode sair do colisor, e o colisor é o mesmo em qualquer nível do gráfico
(mora no `ScenerySolid.Decor`, não no `Objetos`):

- **Casinha** (`@hut`): o telhado de telhas tem um prisma firme da mesma forma (medidas em `ScenerySolid.HutRoof*`,
  usadas também pelo `DecorSoft`) e a chaminé tem caixa em qualquer tamanho.
- **Barraca** (`@stall`): o toldo novo ficou quase reto, em cima da tábua que já segurava.
- **Cogumelo gigante e árvore torta**: cápsula no pé e no tronco (no tamanho pequeno eram varetas sem colisor).
- **Árvore queimada**: a malha nova é só o tronco; os galhos ficam os de antes (varetas de atravessar).
- **Lampião**: braço curto e lanterna estreita, para caber no lampião de antes.
- **Placa da casa**: mora num grupo `Live` (balança sozinha).

Teste que confere os dois desenhos de cada um: `Objetos_enfeite_refeito_segura_o_que_desenha_no_desenho_de_antes_e_no_novo`.
