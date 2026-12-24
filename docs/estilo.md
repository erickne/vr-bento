# Estilo "brinquedo de plástico e massinha" (cartão 70)

Regras curtas para quem cria peça nova. Os blocos estão em `Assets/Bento/Core/Art/`.

## Onde o jogo já usa
- `Art.Paint(cor)`: plástico do estilo com contorno, cor intacta (peças de jogo e personagens); a luz deles é quase
  neutra (`_Neutral`), para o robô, o Bipe e o amarelo de mexer terem a mesma cor em todo bioma.
- `Art.Part` (cubo, cilindro) e `Art.Cone`: malha arredondada do mesmo tamanho; esfera e cápsula ficam como estão.
- `Art.Model` e `Art.Rock`: cenário sem contorno, textura pela cor (`ToyLook.KindOf`), normais lisas e degradê
  (`ToyLook.Smooth`); enfeite com menos de 60 cm fica com a cor original (nada berrante no chão onde se anda).
- `Art.Ground(tema)`: textura mais fraca e desfocada, manchas grandes.
- `LookSetup`: sol do tema esquentado pelo bioma (`Palette.For(tema)`), sombra fria, preenchimento, ruído.
- `ToyLook.Off = true` volta ao visual antigo nas peças montadas depois; serve só para a foto de antes e depois
  (`EstiloPreviewPlayTests`, com `BENTO_PREVIEW=pasta`).

## Forma
- Nada de canto vivo: caixa, cilindro e cone saem de `RoundMesh.For(forma, escala no mundo)`. O chanfro é 22% do lado
  menor, no máximo 14 cm; peças com menos de 35 cm ficam com o primitivo (não se vê a diferença e custa menos).
- A caixa é chanfrada com 44 triângulos (face, tira de aresta, triângulo de quina; cartão 77) e ocupa exatamente o cubo
  do Unity. A grade antiga tinha 108 e passava de 1,3 vez os triângulos do visual antigo nas fases cheias (lago-4).
- `Art.Part` de cubo ou cilindro cinza com mais de 2 m (parede, torre, plataforma) ganha textura de pedra
  (`ToyLook.KindOf` = Stone). Madeira não: o veio esticado numa chapa grande vira zigue-zague. Cores vivas seguem plástico.
- Proporção gordinha: cabeça grande, pé largo, poucas peças grandes em vez de muitas pequenas.

## Cor
- Paleta curta por bioma em `Palette.For(tema)`: chão claro, chão escuro, folha, madeira, pedra e um destaque.
- Três cores com significado fixo, iguais em todo bioma: `Palette.Danger` (vermelho-laranja: lava, espinho, fogo),
  `Palette.Interactive` (amarelo: alavanca, mola, botão, caixa de empurrar), `Palette.Collectible` (dourado: porca, engrenagem).
  Nenhuma outra peça usa essas três cores, para a criança aprender o que cada cor quer dizer.
- Nada de preto ou branco chapado: `Palette.Toyify` puxa a cor para o estilo sem mudar o matiz.

## Material
- Um shader só, `Bento/Toy`, por `ToyLook.Paint(cor, acabamento, tipo, contorno)`; um material por combinação, em cache.
- Acabamento: `Matte` (cenário), `Glossy` (robô, Bipe, inimigos, coisas de mexer), `Metal` (coletável), `Emissive` (fogo, cristal).
- Tipo de textura: `Wood` (tábua, tronco), `Stone` (pedra, parede), `Leaf` (copa, arbusto), `Fur` (bichos), `Plastic` (o resto).
  A textura é um ruído de 128 px feito por código, uma amostra por pixel; não há arquivo de imagem.
- O degradê de cima para baixo vem do alfa da cor do vértice: malha arredondada e `ToyLook.Smooth` já o trazem.

## Contorno
- Só em personagens, inimigos, coletáveis e objetos de mexer (`contorno = true`). Cenário nunca tem contorno:
  o contorno é o aviso de "isto é importante".

## Luz e sombra
- Sol quente no rumo do tema (hora do dia), sombra própria fria e colorida (`Shadow`),
  preenchimento fraco de trás do sol (`Fill`) e hemisfério de céu e chão do tema (LookSetup). `ToyLook.ApplyLight` liga tudo.
- Sombra do sol suave (a do Unity). `ToyLook.ContactShadow` existe para peça parada que precisar; o jogo ainda não a põe
  sozinho (custa uma peça a mais por objeto). Peças que andam usam `BlobShadow`.
- Sem sol na cena (menus), o shader usa o sol fixo do jogo e luz branca.
- Pedra (`Kind.Stone`) pega só 30% do matiz da sombra do bioma: parede grande de pedra não vira azul-marinho.

## Caverna (cartão 77)
- Global `_VrCave` (0 a 1), por `ToyLook.SetCave`: 1 nos temas de subsolo (`Palette.Biome.Underground`) e dentro das zonas
  de clima de subsolo (`MoodZone` theme=cave: caverna dentro de fase, mina, masmorra, porão do navio), misturado pelo
  `MoodDirector` ao entrar e sair.
- Com ela, o `Bento/Toy` troca a sombra azul por cinza-quente, tira o azul da luz de cima e do preenchimento, apaga a
  borda clara longe das luzes, escurece o cenário 0,15 além do escuro do tema e deixa as poças de luz (`GlowSource`,
  lanterna da criança) mais quentes. Só o cenário: peças de jogo e personagens (`_Neutral`) ficam como no resto do
  jogo, então robô, porcas e amarelo de mexer continuam fáceis de ver. Emissivo (fogo, cristal) não escurece.
- O chão da caverna (`Art.Ground("cave")`) fica mais fundo e sem bege, mas mais claro que as paredes: o caminho se lê.
- Nada de pós-processamento: tudo é conta no shader que já roda.

## Luzes de ponto (cartão 79)

Tochas, braseiros, fogueiras, lampiões, cristais e lava são pontos de luz (`GlowSource`, com cor, força e tremor).
Pode haver dezenas por nível: o `GlowField` na raiz do nível guarda as inscritas e, a cada quadro, manda ao shader
só as **8 mais perto da criança** (`_VrGlow`, `_VrGlowColor`, `_VrGlowCount`; a distância conta até a borda da poça).
A última da lista apaga aos poucos quando outra chega perto da vaga, e longe de tudo (40 m) a luz some: não há pulo.

- **Por quê assim:** o Built-in em forward só acende uma luz de ponto do Unity por passada extra (o `Toy` nem tinha
  essa passada), e cada luz com sombra de verdade desenha a cena de novo seis vezes. Somar 8 luzes num laço dentro do
  shader que já existe custa um pouco de conta por pixel e nenhuma passada nova.
- **Como acende:** queda macia até o raio, luz que dá a volta na peça (o lado de trás não fica preto), cor quente.
  No escuro e na caverna vale inteira; de dia vale um pouco mais que a metade e menos ainda no sol direto (o sol manda).
  Peças de jogo e personagens pegam a luz mais clara que colorida (o amarelo e o robô continuam legíveis).
- **Lanterna da criança:** no escuro ela leva uma luz própria, que acende o robô por inteiro e cede onde uma tocha já
  ilumina (assim a sombra da criança na luz da tocha não some).
- **Sombra barata (padrão):** a criança (corpo e cabeça) e os bichos mais perto (`LightBlocker`) viram bolas; o shader
  escurece o que está atrás da bola em relação às duas luzes mais perto. É sombra suave e curta, só de personagem: o
  cenário não faz sombra nas tochas. Fica discreta quando a tocha está longe do chão.
- **Sombra de verdade (desligada):** `GlowField.RealShadowsDefault` liga um mapa de sombra do Unity na luz mais perto,
  só no escuro e na caverna. Projeta criança, bichos e cenário, e fica bem melhor nas fotos, mas custou no Mac +0,3 a
  +1,5 ms de placa de vídeo na vista mais cheia. Ligar só depois de medir no iPad.
- **Peças novas de enfeite:** `standtorch` (tocha de pé), `lamppost` (poste de lampião) e `bonfire` (fogueira com roda
  de pedras). Não queimam e não são missão; têm cápsula de colisor do tamanho do desenho. A `torch` de parede continua
  sem colisor, encostada na parede. A `campfire` é missão: não use como enfeite.

## Arena do chefão e bolha (cartão 82)
- Entrando na luta, o `MoodDirector` do nível põe o clima de luta por cima do visual do lugar (`SetDrama`): escuro
  mínimo 0,72 (fase escura ganha +0,15, teto 0,88), sol a 40 %, ambiente a 50 %, névoa roxo-escura de 22 a 62 m,
  céu sem sol e com estrelas. Entra e sai em 1 s; respawn troca na hora. Sai ao vencer, ao sair do anel, sem
  corações e quando o nível acaba (o `OnDestroy` devolve o visual de antes).
- `ArenaStage`: 7 braseiros de pedra na beira do anel (menos no portão) acendem um a um; cada um é uma `GlowSource`
  de 7,5 m que só entra no campo aceso. Luz clara em cima do chefão. Na vitória o fogo cresce e troca de cor por 3 s
  e fica aceso. Chão de lava é emissivo: perigo sempre à vista.
- Bolha: shader `Bento/Bubble` (fila transparente, sem escrever profundidade, sem sombra), borda clara com um pouco de
  arco-íris, dois reflexos e balanço mole. `SoapBubble.Build` mede o bicho e cobre o corpo inteiro.
- Custo medido (Mac, 1200x900, 4x AA): luta no gelo 6,4 -> 8,9 ms, na caverna 2,7 -> 4,0 ms. Medir no iPad.

## Custo
- Medir com `StyleMeter.Measure(raiz, câmera, quadros)`. Sem pós-processamento de tela cheia até medir no iPad.
