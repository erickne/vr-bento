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

## Custo
- Medir com `StyleMeter.Measure(raiz, câmera, quadros)`. Sem pós-processamento de tela cheia até medir no iPad.
