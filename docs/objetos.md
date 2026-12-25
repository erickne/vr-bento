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
