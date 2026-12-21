# A nave do Bipe: a história

**Personagem:** o Bipe, um robozinho azul de antena vermelha, simpático e atrapalhado. A criança é a ajudante dele.

**Mecânica de todos os mundos:** cinco bichos escondidos chamam com som 3D. A criança segue o som (e o radar), chega perto do bicho, ele entrega uma peça, e ela pega a peça. Com as cinco peças o mundo termina e a história avança.

**Entre os mundos:** uma cena dentro do jogo. A nave aparece no espaço com as peças já achadas, o Bipe flutua e fala.

## Capítulo 1: consertar a nave

| # | Mundo | O que a criança acha | Fala do Bipe na chegada |
|---|---|---|---|
| 1 | Floresta | motor (engrenagem dourada) | "Oi! Eu sou o Bipe. Minha nave caiu, e eu perdi umas peças. Os bichos da floresta guardaram o motor. Siga os sons para encontrar cada um deles!" |
| 2 | Caverna escura | bateria verde | "Muito bem! Agora falta a bateria. Ela está na caverna escura, e lá não se enxerga nada. Pegue a lanterna: ela mostra o caminho!" |
| 3 | Lago | antena azul | "Uau, a nave já tem motor e bateria! Agora vamos ao lago. Os bichos do lago são tímidos e ficam quietinhos. Toque o sininho, e eles respondem!" |
| 4 | Montanha nevada | asas vermelhas | "Só faltam as asas da nave! Elas estão na montanha de neve. Tem nevasca, e o radar fica bagunçado. Use a bússola: a setinha vermelha aponta o caminho!" |

**Decolagem** (cena entre a Montanha e a Lua; a nave sobe devagar e acelera): "A nave está pronta! Segure firme. Três, dois, um... decolar! Vamos para o espaço!"

## Capítulo 2: viagem pelo espaço

| # | Mundo | O que a criança acha | Fala do Bipe na chegada |
|---|---|---|---|
| 5 | Lua | cristais de energia (dos alienzinhos) | "Estamos na Lua! É o lado escuro, e os alienzinhos estão quietos. Troque entre a lanterna e o sininho para achar os cristais!" |
| 6 | Planeta Vermelho (deserto) | pedras de fogo (combustível) | "Agora o Planeta Vermelho. Tem tempestade de areia, e os bichos do deserto estão quietos. Use a bússola e o sininho para achar as pedras de fogo!" |
| 7 | Planeta dos Doces | doces mágicos | "Que lugar doce! Mas é escuro, quieto e cheio de névoa de açúcar. Use a lanterna, o sininho e a bússola para achar os doces mágicos!" |

**Final:** "Voltamos para casa! Obrigado por ajudar o Bipe. Quer viver tudo de novo?" Depois disso a aventura recomeça na Floresta.

## Desafios e ferramentas

Cada mundo tem um desafio, vencido com uma ferramenta que a criança segura na mão direita (X usa, Y troca):
Floresta sem ferramenta; Caverna escura com a lanterna; Lago de bichos quietos com o sininho; Montanha com nevasca e a bússola; Lua com lanterna e sininho; Planeta Vermelho com bússola e sininho; Planeta dos Doces com as três.

## Missões e checkpoints

Antes de os bichos chamarem, cada mundo pede algo diferente: achar frutas (Floresta), acender cristais com a lanterna (Caverna e Lua), repetir melodias (Lago e Planeta dos Doces). Na Montanha e no Planeta Vermelho o desafio é o frio e o calor, com fogueiras e oásis como abrigo.
Lago, Montanha, Planeta Vermelho e Planeta dos Doces também têm borboletas fujonas, que se pegam com a rede (uma bolha, sem violência): elas correm de quem chega perto.
Cada peça entregue planta uma bandeirinha e grava o checkpoint: ao reabrir o jogo, a criança volta dali.

## Falas curtas durante o jogo

- Ao chegar perto de um bicho: "Você achou! Agora pegue a peça."
- Ao pegar uma peça: "Boa! Mais uma peça."
- Ao pegar a última peça: "Incrível! Você achou todas as peças. Você é um ótimo ajudante!"

## Como a história cresce

Um mundo novo é uma entrada em `Assets/VrBento/Scripts/Phases/Biomes.cs` (cores, cenário, cinco bichos com sons e a peça), mais uma fala em `tools/voices.sh`. A ordem da lista é a ordem da história.
