# Cartão 72: inimigos novos no esqueleto de animação

O cartão 68 criou o sistema de animação por código (`Assets/Bento/Core/Art/Rig/`, guia em `docs/personagens.md`) e refez bichos, Bipe e os vilões antigos (`VillainLook`). Os vilões dos cartões 61 e 66 (`Mechanics/Villains/BaddieLook*.cs`, `Types/`, `Wave2/`, chefes) continuam com o visual e o balanço antigos. `docs/personagens.md` explica como levar o `BaddieLook` para o esqueleto: comece por lá.

## O que fazer
1. Levar todos os visuais do `BaddieLook` (primeira e segunda leva e os chefes) para o `Rig`: formas arredondadas do `Shapes`, olhos que piscam e seguem a criança, andar sem pé escorregando (ou voo, pulo, flutuação, conforme o tipo), aviso com antecipação antes do ataque, atordoado, preso na bolha, e reação ao levar golpe. Manter a silhueta, as cores e o tamanho que já identificam cada tipo, e a API pública que `Baddie` e os tipos usam.
2. Chefes: mesma coisa, com mais peso (movimento mais lento e maior) e a janela de fraqueza bem visível.
3. Limite de peças por vilão e nenhum colisor novo no visual, como no cartão 68. Longe da câmera a animação já reduz sozinha.

## Limites
Só `Mechanics/Villains` (visual), testes e documentação. Não mude regras, vida, velocidade nem colisores dos vilões, nem `Core/Art/Rig` (se faltar algo lá, escreva no relatório), nem fases.

## Como terminar
Não rode `tools/test.sh`; só `tools/check.sh` (CHECK OK). Fotos: uma ou duas rodadas, folha antes e depois em `docs/img/inimigos/sheet-inimigos-rig.jpg`. Commits em etapas (primeira leva, segunda leva, chefes) para dar para juntar em partes. Sem push. Relatório curto e honesto.
