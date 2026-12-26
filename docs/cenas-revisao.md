# Revisão das cenas de história (cartão 108)

25 cenas (23 em `nave-do-bipe`, 2 em `espaco`). Fotos "antes" e "depois" por tomada, em 4:3 (2048x1536, iPad) e 16:9, ficam na pasta de trabalho do cartão (folhas por cena em `cenas/antes/folhas`, visão geral em `cenas/*/ov`). A tabela do que estava errado vem dessas fotos.

## O que estava errado, por categoria

| Marca | Significado |
|---|---|
| P | sujeito pequeno (criança e Bipe em ~15% da altura nas tomadas "hero") |
| C | cortado no 4:3 (alvo largo passava da largura) |
| T | câmera em geometria / sujeito tampado (cacto, parede, telhado) |
| L | luz chapada (sem destaque no sujeito) |
| E | personagens parados (só aceno e movimento) |
| V | quadro vazio ou só cenário |
| B | faixas de cinema de 11% da altura cada (22% da tela tapada; no 4:3 comia o sujeito) |
| S | silêncio entre a fala e as ações / sem virada de música |

| Cena | Antes | Depois |
|---|---|---|
| cena-vale | P B L V (vale vazio, hero longe) | hero mais perto, luz, Bipe aponta e faz balão (olho, estrela) |
| cena-cervo-olha | B L E | balão de coração no cervo, Bipe comemora, poeira ao pousar |
| cena-marca-de-fogo | B L E | balão olho, sapinho pula, estrela do Bipe |
| cena-capuz-rouba | B L E S | capuz ri, balão de engrenagem, Bipe se encolhe; música de tensão até o sumiço |
| cena-capuz-conta | B C L E | capuz ri, estrela na coroa, Bipe aponta |
| cena-sombra-grande | B L E S | vilão com balão, três capuzes se encolhem, tensão 0 a 7 s |
| cena-montanha-olha | B L E S | olhos com balão, Bipe se encolhe, tensão 3 a 6,8 s |
| cena-fabriquinha | B L E T | javali pula, Ferrugem ri, balão de engrenagem |
| cena-passarona | B L E S | tensão 0 a 6 s, balão de vilão, Bipe se encolhe |
| cena-retrato | B L E | alien ri, balão de coração |
| cena-fogueira | B P L E | Bipe comemora, estrela e coração |
| cena-desenhos | B P L E | Bipe aponta cada pintura e faz balão de olho |
| cena-reencontro | B L E | três filhotes pulam, mãe comemora, coração do pai |
| cena-mundo-do-alto | B P L E | estrela e comemoração do Bipe |
| cena-ferrugem-range | B L E T | balão de engrenagem |
| cena-mao-de-fumaca | B L E S | tensão 7 a 14 s, bichos se encolhem, filhote pula |
| cena-disco-procura | B L E V | balão olho no disco (agora macio), Bipe aponta |
| cena-gota-de-oleo | B L E | Ferrugem tonto, ri no fim, Bipe pula |
| cena-ieti-fogueira | B L E | Ieti comemora, coração |
| cena-coelhinho | B L E S | tensão até os capuzes sumirem, coelhos pulam (agora bichos de verdade, não esferas), coração |
| cena-alavanca | B L E T | coração no novo, Ferrugem aponta e comemora |
| cena-turma-toda | B L E | turma comemora, balão no disco |
| cena-magma-dorme | B L E S | tensão até o magma sumir, filhotes pulam, Ferrugem aponta |
| cena-clandestino | B L E | pulinho e coração |
| cena-luz-de-casa | B L E V | balão de casa e de coração no Bipe |

## O que mudou, por categoria

- **Quadro em qualquer formato**: `CutsceneCamera.Frame` agora recebe a proporção da tela e a largura do alvo e recua até ele ocupar no máximo 70% da largura; a tomada de criança (`hero`) recua só abaixo de 16:9 (`Widen`). Em 21:9 a altura manda e nada muda. Faixas de cinema de 120 px para 66 px em 1080 (a tela casa pela altura: vale em qualquer formato).
- **Criança maior**: `hero` de 4,2 m para 3,1 m e altura 1,25 m.
- **Luz**: `CutsceneLights`: chave quente à frente e contorno frio atrás, luzes de ponto que seguem o alvo, por nível de `Grafico` (Completo 1,1/0,9; Médio 0,9/0,7; Leve 0,6/0,5; antigo: nenhuma).
- **Câmera**: derivas lentas (5 cm, 0,35 graus) por cima da pose; os movimentos já eram suavizados.
- **Atores agem**: novas ações `gesture` (hop, jump, cower, dizzy, laugh, point, cheer; usam os `RigShot` e `RigMode` que já existem) e `emote` (balão de ícone, sem texto). Todo ator com esqueleto olha para a criança ao nascer; o aceno ganha pulinho e cara feliz; quem foge corre encolhido; piscar vem do próprio esqueleto.
- **Fx**: poeira atrás de quem anda no chão e ao pousar, estrelinhas nos balões de estrela, coração, engrenagem e porca.
- **Adereços macios**: coelho e sapo usam `CreatureLook`, capa usa `VillainLook` "hooded", disco usa o mesmo torneado do `Night/Saucer`. A rainha-drone já usava `BaddieLook`.
- **Som**: abertura e fechamento já existiam; agora também um sopro baixo a cada troca de tomada, som em cada gesto e balão, baque ao pousar. A música de tensão (a mesma do chefão, `Audio.Battle`) liga e desliga no ponto em que a história vira (campos `mood`, `moodAt`, `moodEnd`), com gongo na ida e sino na volta; ao fim da cena volta a música do lugar. A fala cobre o resto do tempo.

## Solver de tomada (`CutsceneShotSolver`)

Look, closeup e orbit escolhem o lugar da câmera uma vez no começo da tomada (e de novo, misturando em 0,8 s, quando alguém do grupo aparece ou some, o alvo cresce ou a tela muda de formato). Tenta 16 giros em volta do autor (de 15 em 15 graus perto dele, de 30 em 30 longe) × 3 alturas × 4 distâncias e dá nota a cada um:

- tamanho: um alvo com 35 a 55% da altura útil (ou o fill pedido); grupo com 60 a 95% da largura útil, medida pela soma dos retângulos de cada um, e cada um com pelo menos 25% da altura;
- corte na borda; raios do alvo até a lente (ator e criança tampando custam muito, enfeite um pouco menos);
- coisa na frente: peça toda na frente cobrindo mais de 6% da tela, do lado do alvo mais de 20%, ator (ou enfeite pequeno) cortado pela beira do quadro;
- câmera dentro de colisor que não some (parede, morro) ou sem chão embaixo: proibido; dentro de cacto ou árvore pode (ele some);
- fugir do giro, da altura e da distância do autor (afastar custa mais), e pular a linha da cena;
- a tampa é conferida no começo, meio e fim do movimento da tomada e onde o alvo, os atores e o Bipe vão parar (move e runaway), metade média, metade o pior momento.

O lugar do autor fica se a melhor nota não for claramente melhor (1,5 vez mais 1 ponto). Alvo do tamanho de um mundo (mapa, arena) fica com o enquadramento de antes. A passagem entre tomadas corta seco se atravessaria um ator, a criança, o Bipe ou uma parede.

## Câmera "autor" (sem solver)

O campo `"cam": "autor"` numa tomada (ou na cena inteira) faz a câmera daquela tomada ser exatamente a de antes do cartão 108: a distância e a altura de antes na tomada de criança, o enquadramento só pela altura (sem recuo de formato nem grupo `also`), o giro de 7 lados que foge de cacto e de ator na lente, e a passagem sempre misturando. Luz, gestos, balões, clima da música e faixas finas continuam. Está ligado em cena-coelhinho e cena-fabriquinha (a cena toda), cena-capuz-conta s2, cena-ieti-fogueira s1, cena-alavanca s0 e s1, cena-magma-dorme s1 e s2, cena-ferrugem-range s2: nelas o solver ficava pior que o original.

## Ainda fraco

- cena-alavanca, cena-ferrugem-range, cena-fabriquinha: cactos e pilares ainda cortam o quadro em algumas tomadas (as peças sem colisor só somem quando tampam o alvo).
- cena-coelhinho: os três coelhos ficam espalhados 4,4 m; cabendo todos no 4:3, cada um fica pequeno (antes um ficava cortado e os outros grandes).
- Primeira tomada `hero` com o Bipe falando: o balão do Bipe fica grande por causa da câmera mais perto.
- O corpo da criança não tem esqueleto: ela só ganha balão, não gesto.
- Som: sem arquivos novos, então os gestos reaproveitam sons de cena.

## Entrada do chefão (cartão 113)

Toda arena toca a mesma entrada (`BossIntro`, sem JSON): anel, chegada do chefão (drop, rise, walk ou fly, pela tabela em `BossIntro`), pouso com tremor, poeira, rugido e música de luta própria do chefão (`Music.BossTrack`), corte na criança e no Bipe e um close em que a cena fica parada (`CutsceneDef.hold`). A luta começa com qualquer botão de rosto, gatilho, tecla (espaço/enter) ou toque (depois de 0,5 s de espera; o canto da pausa e a pausa não contam). Ao perder e voltar na mesma sessão, vale a versão curta. Sem diretor ou com ele ocupado, a luta começa na hora, como antes.
