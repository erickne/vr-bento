# Cartão 15: luz, relevo e céu

Área de teste: `Look`. Arquivos seus: `Core/Look/` (pasta nova), `Assets/VrBento/Resources/Shaders/LowPoly.shader` (exceção à regra 9, só este arquivo), `Core/Level/TerrainMesher.cs`, e uma chamada nova em `Core/Level/LevelBuilder.cs`. Namespace `Bento.Core`.

## Objetivo
Hoje tudo é cor lisa: o chão é uma chapa verde e as paredes são chapas escuras. O jogo precisa parecer um lugar. Sem texturas de arquivo e sem luzes de cena (o celular é fraco e o build remove variantes de sombra): tudo por cor de vértice e pelo shader.

## O que fazer
### Shader `LowPoly`
- Aceitar cor de vértice (`COLOR`), multiplicada por `_Color`. Malha sem cor de vértice continua branca (o Unity entrega branco), então nada que existe muda de cor.
- Luz de hemisfério: além da luz direcional fixa que já existe, misture um tom de céu por cima e um tom de chão por baixo usando a normal (`_VrSkyTint`, `_VrGroundTint`, globais; padrão branco e cinza 0.75). Faces viradas para baixo ficam mais escuras e levemente azuladas.
- Mantenha instancing, estéreo (`UNITY_VERTEX_OUTPUT_STEREO`), a neblina própria e o `_ZTest`. Continue sem depender de luzes de cena.

### `TerrainMesher`
- Topos: cada vértice recebe a cor do tema variada por um ruído estável da posição no mundo (`Mathf.PerlinNoise` em duas escalas), mais ou menos 8% de brilho, para o gramado não ser uma chapa. Células vizinhas compartilham o valor nos cantos (o ruído depende só de x e z), sem costura.
- Laterais: gradiente vertical. No alto, uma faixa de 0.35 m com a cor do topo escurecida 15% (a "barra de grama"); abaixo, a cor de lateral escurecendo até 35% na base. Para isso cada face lateral vira dois quads (faixa e resto). Use `Color32` na malha (`mesh.colors32`).
- Não mude colisores nem a assinatura pública. Os testes do cartão 04 continuam passando.

### `Core/Look/SkyDome.cs` (`MonoBehaviour`)
`public static SkyDome Create(Transform parent, Color horizon, Color zenith)`. Uma meia esfera virada para dentro (malha feita por código, 16 x 8 segmentos, raio 400) com cor de vértice do horizonte ao zênite, material próprio com `Art.Paint(Color.white)`... não: precisa de um material que ignore a neblina, então crie um material novo com o shader `LowPoly` e ponha `_VrFogRange` fora de alcance não dá (é global). Solução: o shader ganha a propriedade `_NoFog` (0 ou 1) e o domo usa 1. Segue a câmera em `LateUpdate` (recebe a câmera por `Follow(Transform)`), sem girar. `renderQueue` 1000 (Background), sem escrever profundidade se for simples (`ZWrite` como propriedade `_ZWrite`, padrão 1).
### `Core/Look/LookSetup.cs` (classe estática)
`public static void Apply(GameContext game, LevelTheme theme, Transform root)`: define `_VrSkyTint` e `_VrGroundTint` a partir do tema (céu clareado, cor do topo escurecida), cria o `SkyDome` (horizonte = `theme.Fog`, zênite = `theme.Sky` 25% mais escuro e saturado) como filho de `root` e manda seguir `game.Camera.Camera.transform` se a câmera existir. `LevelBuilder.Build` chama isso depois de definir a neblina.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Look/LookPlayTests.cs`:
1. A malha `Tops` do `parquinho` tem `colors32` do mesmo tamanho de `vertices`, e pelo menos 5 cores diferentes.
2. Na malha `Sides`, um vértice na base de uma lateral alta é mais escuro que um no alto dela.
3. Dois vértices de topo na mesma posição (canto compartilhado por células vizinhas) têm a mesma cor.
4. `SkyDome.Create` gera malha com normais para dentro (produto escalar da normal com a posição é negativo) e segue o alvo depois de um quadro.
5. `LookSetup.Apply` define `Shader.GetGlobalColor("_VrSkyTint")` diferente de preto.
6. Todos os testes antigos passam.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito. O shader não é compilado pelo `check.sh`: confira no log do Unity (`tools/test.sh` mostra o caminho do log) que não há `Shader error`.
