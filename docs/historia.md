# A nave do Bipe: a história

**Personagem:** o Bipe, um robozinho azul de antena vermelha, simpático e atrapalhado. A criança é a ajudante dele.

**Mecânica de todos os mundos:** cinco bichos escondidos chamam com som 3D. A criança segue o som (e o radar), chega perto do bicho, ele entrega uma peça, e ela pega a peça. Com as cinco peças o mundo termina e a história avança.

**Entre os mundos:** uma cena dentro do jogo. A nave aparece no espaço com as peças já achadas, o Bipe flutua e fala.

## Capítulo 1: consertar a nave

| # | Mundo | O que a criança acha | Fala do Bipe na chegada |
|---|---|---|---|
| 1 | Floresta | motor (engrenagem dourada) | "Oi! Eu sou o Bipe. Minha nave caiu, e eu perdi umas peças. Os bichos da floresta guardaram o motor. Siga os sons para encontrar cada um deles!" |
| 2 | Caverna escura | bateria verde | "Muito bem! Agora falta a bateria. Ela está na caverna escura. Siga os sons dos bichinhos que brilham!" |
| 3 | Lago | antena azul | "Uau, a nave já tem motor e bateria! Agora vamos ao lago. A antena caiu na água, e os bichos do lago sabem onde ela está." |
| 4 | Montanha nevada | asas vermelhas | "Só faltam as asas da nave! Elas estão na montanha de neve. Está frio, mas os bichinhos vão ajudar." |

**Decolagem** (cena entre a Montanha e a Lua; a nave sobe devagar e acelera): "A nave está pronta! Segure firme. Três, dois, um... decolar! Vamos para o espaço!"

## Capítulo 2: viagem pelo espaço

| # | Mundo | O que a criança acha | Fala do Bipe na chegada |
|---|---|---|---|
| 5 | Lua | cristais de energia (dos alienzinhos) | "Estamos na Lua! Os alienzinhos perderam os cristais de energia. Siga os sons e ajude eles!" |
| 6 | Planeta Vermelho (deserto) | pedras de fogo (combustível) | "Agora o Planeta Vermelho. A nave precisa de combustível, e os bichos do deserto guardam as pedras de fogo." |
| 7 | Planeta dos Doces | doces mágicos | "Que lugar doce! Este é o Planeta dos Doces. Ache os doces mágicos para voltarmos para casa!" |

**Final:** "Voltamos para casa! Obrigado por ajudar o Bipe. Quer viver tudo de novo?" Depois disso a aventura recomeça na Floresta.

## Falas curtas durante o jogo

- Ao chegar perto de um bicho: "Você achou! Agora pegue a peça."
- Ao pegar uma peça: "Boa! Mais uma peça."
- Ao pegar a última peça: "Incrível! Você achou todas as peças. Você é um ótimo ajudante!"

## Como a história cresce

Um mundo novo é uma entrada em `Assets/VrBento/Scripts/Phases/Biomes.cs` (cores, cenário, cinco bichos com sons e a peça), mais uma fala em `tools/voices.sh`. A ordem da lista é a ordem da história.
