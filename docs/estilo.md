# Estilo "brinquedo de plástico e massinha" (cartão 70)

Regras curtas para quem cria peça nova. Os blocos estão em `Assets/Bento/Core/Art/`.

## Forma
- Nada de canto vivo: caixa, cilindro e cone saem de `RoundMesh.For(forma, escala no mundo)`. O chanfro é 22% do lado
  menor, no máximo 14 cm; peças com menos de 12 cm ficam com o primitivo (não se vê a diferença e custa menos).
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
- O degradê de cima para baixo vem da malha arredondada (alfa da cor do vértice). Modelos do Kenney ficam sem degradê.

## Contorno
- Só em personagens, inimigos, coletáveis e objetos de mexer (`contorno = true`). Cenário nunca tem contorno:
  o contorno é o aviso de "isto é importante".

## Luz e sombra
- Sol quente com rumo visível (`Palette.Biome.SunPitch/SunYaw`), sombra própria fria e colorida (`Shadow`),
  preenchimento fraco de trás do sol (`Fill`) e hemisfério de céu e chão do tema (LookSetup). `ToyLook.ApplyLight` liga tudo.
- Sombra do sol suave (a do Unity) e sombra de contato sob cada peça parada (`ToyLook.ContactShadow`), uma vez só.
  Peças que andam usam `BlobShadow`.

## Custo
- Medir com `StyleMeter.Measure(raiz, câmera, quadros)`. Sem pós-processamento de tela cheia até medir no iPad.
