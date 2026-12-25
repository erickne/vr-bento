<!-- Cópia do documento aprovado "A nave do Bipe: história completa e falas" (Claude Docs, revisão 31, lida em 24/12/2026).
     É a fonte das falas em Resources/Stories/*/narration/narration.json, da ordem em nave-do-bipe/story.json
     e de docs/historia/cutscenes.json. Mudou o documento? Atualize aqui e rode tools/narration/gerar.py. -->

# A nave do Bipe: história completa e falas

2026-12-24

**Aprovada pelo Erick em 24/12/2026.** Valem a história, a ordem nova das fases (a jornada recomeça do início, com cópia do progresso e com itens, roupas e álbum mantidos), os 9 chefões que estavam sem fase e a narração do Bipe. No mesmo dia ele pediu cutscenes no meio do jogo para aprofundar a história; o roteiro delas está na seção “Cutscenes no meio do jogo”, depois das falas curtas de momento.

## A história em poucas linhas

O Bipe voava para casa quando uma fumaça escura derrubou a nave e espalhou as engrenagens pelo mundo. Quem soltou a fumaça foi o Rei Magma, que acordou no fundo do vulcão e quer todas as engrenagens para a sua fábrica de bichos de lata. A criança e o Bipe atravessam oito regiões, fazem amigos, desmascaram a Turma do Capuz, desligam a fábrica e vencem o Rei Magma. A nave decola e a Historinha 2 é a viagem para a casa do Bipe, o Planeta Parafuso.

A história tem 8 capítulos nas 47 fases e mais 9 fases no espaço. Cada fase tem duas falas do Bipe: a **entrada** conta o resultado da fase anterior e o que fazer agora, e a **saída** fecha a fase e puxa a próxima. As falas estão ligadas ao identificador da fase (por exemplo `floresta-1`), em português falado, com frases curtas para uma criança de 6 anos.

Três regras seguidas em todas as falas:

- A nave está em toda fase: ela ainda não voa alto, só dá pulos de um lugar ao outro. Por isso toda fase termina levando engrenagens até ela.
- Vilão vencido encolhe e vai para a mochila. Ninguém se machuca, e vários viram amigos depois.
- Todo lugar sombrio tem uma frase de coragem do Bipe (“eu estou com você”).

Quem narra é o Bipe, que já tem voz no jogo. Nenhuma fase nova precisa ser construída: a história usa as fases, os vilões, os chefões e os itens que já existem. O que muda é a **ordem das fases** e a entrada, já aprovada, de 9 chefões que já estão no código e ainda não têm fase.

## Elenco

Tudo aqui já existe no jogo (ramo `feat/rebuild`, versão de 24/12 às 19h10). Os nomes entre parênteses são os do código. Os nomes de história (Ferrugem, Zóio, Grão-Capuz, Três-Olhos, Latinhas, Planeta Parafuso) são novos.

### Heróis e amigos

| Quem | Papel na história | Onde aparece |
|---|---|---|
| Bipe | Robozinho voador, dono da nave e narrador. Chama a criança de parceiro. | Todas as fases |
| O robô da criança | O herói. Pula, plana, joga bolha e usa os itens do cinto. | Todas as fases |
| Cervo Dourado (`chaser look=deer`, `hider`) | Guardião da floresta. Começa bravo, vira amigo no esconde-esconde. | `floresta-2`, `floresta-4` |
| Zuca (`racer`) | Guaxinim corredor. Quem ganha a corrida ganha um amigo. | `montanha-4` |
| Os Três-Olhos (`chaser look=alien`, `saucer`, `ridesaucer`) | Alienígenas que caíram como o Bipe. Perseguem por engano, depois emprestam o disco. | `gelo-3`, `nuvens-2`, `lago-4`, `nuvens-3` |
| Alienzinhos (`creature species=alien`) | Filhotes perdidos que a criança salva. | `floresta-4`, `floresta-7` |
| Os bichos (`creature`) | Coelho, raposa, esquilo, ouriço, pato, tartaruga, sapo, toupeira, morcego, cabra, pinguim, pássaro. Vão para o cercadinho. | Todas as fases |

### Vilões

| Quem | Papel na história | Onde aparece |
|---|---|---|
| Rei Magma (`boss_magma`) | O vilão maior. Acordou com a queda da nave e quer todas as engrenagens. | Citado desde a fase 8, enfrentado em `vulcao-4` |
| Ferrugem (`chaser look=rival`) | Robô enferrujado, capitão do Rei Magma. Muda de lado no fim. | `vulcao-3`, `deserto-5` |
| Turma do Capuz (`chaser look=hooded`, `thief`) | Vultos roxos que roubam engrenagens para o Rei Magma. | 14 fases, a partir de `lago-2` |
| Grão-Capuz (`hooded`) | O chefe assustador da Turma. De perto, é um coelhinho disfarçado. | `floresta-7` |
| Zóio (`chaser look=alien`) | O Três-Olhos teimoso que não quis fazer as pazes. | `nuvens-3` |
| Latinhas | Os bichos de lata da fábrica: javali (`charger`), sapo-robô (`hopper`), pássaro-drone (`bomber`), ventilador (`blower`), torre de robôs (`stack`), cavaleiro (`knight`), apitador (`whistler`), médico (`medic`), dupla do arremesso (`tossers`), palhaço-balão (`popper`), balão bravo (`balloonist`). | A partir de `pantano-1` |
| Bichos do lugar | Caranguejo, fantasma envergonhado, toupeira mineira, macaco, planta-canhão, tatu e tatu gigante, gigante e golem de pedra, boneco de neve, pernas-de-pau, duas-caras, pinguim, abelha, castor, macaquinho ladrão, baú de dentes, gaivota ladra, libélula, baiacu, peixe voador, polvo, aranha, centopeia, morcego, coruja, tubarão da areia, urubu, falcão, nuvenzinha brava, baleia das nuvens, gansos, lutador de sumô, bolha de lava. | Cada um citado na fala da fase em que aparece |

### Chefões

| Chefão | Código | Fase | Situação |
|---|---|---|---|
| Rainha Drone | `boss_bird` | `gelo-3` | Já existe na fase |
| Rei Javali de Lata | `boss_bull` | `vulcao-3` | Já existe na fase |
| Iéti | `boss_yeti` | `gelo-4` | Já existe na fase |
| Rainha Vaga-lume | `boss_glow` | `caverna-6` | Já existe na fase |
| Rei Magma | `boss_magma` | `vulcao-4` | Já existe na fase |
| Rei Geleca, Rei Sapo-Robô, Rainha Minhoca, Rei Águia, Irmãos Concha, Rainha Flor-Canhão, Rei Tatu, Rei Nuvem, Robozão | `boss_slime`, `boss_frog`, `boss_worm`, `boss_eagle`, `boss_duo`, `boss_flower`, `boss_armadillo`, `boss_storm`, `boss_robot` | Ver a seção dos chefões sem fase | No código, sem fase |

### Itens e lugares que a história cita

- Itens do cinto: bolha, ímã, pistola de gelo, bumerangue, canhão de tinta, soprador, mochila a jato.
- Oficinas do Bipe: melhoria do pulo (`floresta-5`) e planador (`caverna-5`, `lago-5`, `montanha-5`).
- Lugares grandes: farol, navio e naufrágio, pirâmide, mina, fabriquinha e Grande Fábrica, castelo de gelo, Castelo da Noite, masmorra, dirigível, vila nas árvores, moinho.
- Coletáveis: porcas, engrenagens, lenha, cristais, pedras de fogo e doces.

## Ordem nova das fases

As 47 fases continuam as mesmas; 40 mudam de posição. A ordem nova agrupa as fases por região da viagem, nunca repete o mesmo bioma duas vezes seguidas e deixa um chefão ou uma virada da história no fim de cada capítulo. As 12 fases mais novas (36 a 47) continuam no fim, e as quatro fases que ficaram depois da primeira oficina do planador continuam depois dela.

| Nova | Fase | Identificador | Atual | Capítulo |
|---|---|---|---|---|
| 1 | Clareira | `floresta-1` | 1 | 1. A queda |
| 2 | Ilhas e pontes | `lago-1` | 3 | 1 |
| 3 | Boca da Caverna | `caverna-1` | 2 | 1 |
| 4 | Rio das Molas | `floresta-2` | 7 | 1 |
| 5 | Atoleiro Manso | `pantano-1` | 6 | 1 |
| 6 | Palafitas | `lago-2` | 11 | 2. A Turma do Capuz |
| 7 | Salas dos Botões | `caverna-2` | 9 | 2 |
| 8 | Cipoal | `pantano-2` | 17 | 2 |
| 9 | Nas Copas | `floresta-3` | 14 | 2 |
| 10 | Vila de pescadores | `lago-3` | 18 | 2 |
| 11 | Coração do Pântano | `pantano-3` | 28 | 2 |
| 12 | Oásis de Partida | `deserto-1` | 4 | 3. O deserto e a fumaça |
| 13 | Abismo das Plataformas | `caverna-3` | 16 | 3 |
| 14 | Ruínas do Sol Poente | `deserto-2` | 15 | 3 |
| 15 | Cratera Acordada | `vulcao-1` | 12 | 3 |
| 16 | Pirâmide do Sol | `deserto-3` | 26 | 3 |
| 17 | Pé da Montanha | `montanha-1` | 5 | 4. A montanha branca |
| 18 | Planície Congelada | `gelo-1` | 8 | 4 |
| 19 | Teleféricos | `montanha-2` | 13 | 4 |
| 20 | Vila Congelada | `gelo-2` | 19 | 4 |
| 21 | Caverna de Gelo | `montanha-3` | 21 | 4 |
| 22 | Cume Gelado (chefão) | `gelo-3` | 30 | 4 |
| 23 | Noite na Floresta | `floresta-4` | 20 | 5. A noite dos discos |
| 24 | Pula-Nuvens | `nuvens-1` | 10 | 5 |
| 25 | Ruínas Esquecidas | `caverna-4` | 23 | 5 |
| 26 | Três Andares de Vento | `nuvens-2` | 22 | 5 |
| 27 | Invasão dos alienígenas | `lago-4` | 25 | 5 |
| 28 | Oficina do Pulo Duplo | `floresta-5` | 27 | 6. As oficinas e a grande decolagem |
| 29 | A Grande Chaminé | `caverna-5` | 31 | 6 |
| 30 | Castelo no Céu | `nuvens-3` | 32 | 6 |
| 31 | Oficina do planador | `lago-5` | 33 | 6 |
| 32 | Rio de Fogo | `vulcao-2` | 24 | 6 |
| 33 | Corrida até o Mirante | `montanha-4` | 29 | 6 |
| 34 | Boca do Vulcão (chefão) | `vulcao-3` | 34 | 6 |
| 35 | O Cume | `montanha-5` | 35 | 6 |
| 36 | A Floresta Gigante | `floresta-6` | 36 | 7. A terra dos gigantes |
| 37 | O Farol das Gaivotas | `lago-6` | 38 | 7 |
| 38 | O Moinho do Brejo | `pantano-4` | 40 | 7 |
| 39 | O Abismo das Dunas | `deserto-4` | 37 | 7 |
| 40 | As Cristas da Mina | `montanha-6` | 42 | 7 |
| 41 | O Castelo de Gelo e o Iéti (chefão) | `gelo-4` | 39 | 7 |
| 42 | O Dirigível das Tempestades | `nuvens-4` | 41 | 8. O Rei Magma |
| 43 | A Baía dos Gansos | `lago-7` | 45 | 8 |
| 44 | A Gruta do Vaga-lume Gigante (chefão) | `caverna-6` | 43 | 8 |
| 45 | O Castelo da Noite | `floresta-7` | 44 | 8 |
| 46 | A Fábrica do Deserto | `deserto-5` | 46 | 8 |
| 47 | O Coração do Vulcão (chefão final) | `vulcao-4` | 47 | 8 |

A Historinha 2 mantém a ordem atual das 9 fases.

Dois cuidados para quem aplicar a ordem no jogo:

- Dificuldade: algumas fases de entrada de região ficam mais fáceis que a anterior (por exemplo `montanha-1` na posição 17 e `nuvens-1` na 24). Elas funcionam como respiro depois do chefão, mas vale reforçar inimigos nelas.
- Progresso salvo: o filho do Erick está na fase 25 da ordem atual. Na ordem nova, as fases que ele já terminou ficam espalhadas até a posição 32. O mais simples é recomeçar a história do início, como o Erick já aceitou.

## Capítulo 1: A queda

A nave cai no vale verde. A criança aprende a andar, pular e usar a bolha, conhece o Cervo Dourado (ainda bravo) e vê o primeiro bicho de lata. O capítulo termina com a fumaça escura no horizonte. Clima: alegre e curioso.

**Abertura do jogo** (quadro `crash`, id `abertura`): “Oi! Eu sou o Bipe. Eu estava voando pra casa quando uma fumaça escura agarrou a minha nave. Ela caiu, e as engrenagens voaram pra todo lado! Você me ajuda a achar todas, parceiro?”

| Nº | Fase | Entrada | Saída |
|---|---|---|---|
| 1 | `floresta-1` Clareira | “A nave caiu bem aqui, na clareira. Vamos começar devagar: pegue as porcas, treine o pulo e a bolha, e leve os bichinhos pro cercadinho. Depois ache três engrenagens e traga pra nave!” | “O motor ligou! A nave ainda não voa alto, mas já dá uns pulinhos. Vamos pro lago!” |
| 2 | `lago-1` Ilhas e pontes | “O motor funcionou, e a nave pulou até o lago! Meu radar apita: tem engrenagem nas ilhas. Atravesse as pontes e suba no morro. Cuidado com os caranguejos: o casco é duro, pegue por trás!” | “Mais três engrenagens! Olha, uma rolou pra dentro daquela caverna...” |
| 3 | `caverna-1` Boca da Caverna | “As engrenagens do lago já estão na nave. Agora, a caverna. É escuro, mas as tochas mostram o caminho. Tem um fantasminha envergonhado aí dentro: é só olhar pra ele que ele para!” | “Você não teve medo do escuro! Opa... quem deixou essas pegadas de casco no chão?” |
| 4 | `floresta-2` Rio das Molas | “Saímos da caverna, do outro lado do rio. As pegadas são do Cervo Dourado, o guardião da floresta. Ele está bravo: acha que a gente veio bagunçar tudo. Use as molas, suba na torre e não deixe ele te pegar!” | “Ufa, o cervo ficou pra trás. Ele não é mau, só está assustado. Um dia a gente explica tudo pra ele.” |
| 5 | `pantano-1` Atoleiro Manso | “Fugindo do cervo, a nave pousou no pântano. Olha aquele sapo de lata! Ele não é bicho de verdade: alguém construiu. Leve os sapinhos pro cercadinho, suba no mirante e aperte o botão pra abrir a ponte.” | “Do mirante eu vi uma coisa estranha: fumaça escura lá longe, igual à que derrubou a nave. Quem será que faz aquilo?” |

## Capítulo 2: A Turma do Capuz

Vultos roxos de capuz começam a roubar engrenagens. A criança ganha a pistola de gelo, persegue a Turma por lago, caverna e pântano, prende o primeiro encapuzado e ouve pela primeira vez o nome do Rei Magma. Clima: mistério, com o pântano escuro no fim.

**Cena de capítulo** (id `cap2`): “Tem alguém seguindo a gente. Eu vi um capuz roxo atrás daquela árvore... Fique de olho, parceiro!”

| Nº | Fase | Entrada | Saída |
|---|---|---|---|
| 6 | `lago-2` Palafitas | “Chegamos nas casinhas em cima da água. Mas cuidado: tem um vulto roxo de capuz rondando por aqui. É a Turma do Capuz, e eles querem as nossas engrenagens! Pegue a pistola de gelo: ela congela os malvados.” | “Três engrenagens salvas! O encapuzado fugiu pra dentro da caverna. Vamos atrás!” |
| 7 | `caverna-2` Salas dos Botões | “Seguimos o encapuzado até aqui. Esta caverna é cheia de botões e pontes. Pise nos botões pra abrir o caminho, e cuidado com a planta que cospe lama!” | “Você abriu todas as pontes! O encapuzado deixou cair um mapa. Tem um xis bem no meio do pântano.” |
| 8 | `pantano-2` Cipoal | “O mapa da Turma do Capuz mostra este cipoal. Hoje a gente vai pegar um deles! Jogue a bolha no encapuzado: ele encolhe e vai pra mochila. Depois suba na torre.” | “Pegamos um! E ele contou tudo: a Turma rouba engrenagens pra um tal de Rei Magma. Quem é esse?” |
| 9 | `floresta-3` Nas Copas | “Pra descobrir quem é o Rei Magma, vamos subir bem alto, nas copas das árvores. Lá de cima se vê longe. Use as tirolesas, e cuidado com os pássaros de lata que soltam gosma!” | “Lá de cima eu vi: a fumaça escura sai de uma montanha de fogo, depois do deserto. É lá que mora o Rei Magma.” |
| 10 | `lago-3` Vila de pescadores | “No caminho tem uma vila de pescadores. Os bichos daqui estão tristes: a Turma do Capuz levou as engrenagens do moinho. Explore as casas, toque o gongo e ajude a vila!” | “O moinho voltou a girar! Os pescadores contaram: o esconderijo da Turma fica no coração do pântano.” |
| 11 | `pantano-3` Coração do Pântano | “Este é o coração do pântano. É escuro e cheio de barulhos estranhos... mas eu estou com você! Ache o esconderijo, pegue o encapuzado com a bolha e abra a ponte.” | “O esconderijo ficou vazio! A Turma do Capuz fugiu pro deserto com um saco de engrenagens. A gente não desiste!” |

## Capítulo 3: O deserto e a fumaça

A perseguição leva ao deserto. A criança ganha o bumerangue, chega perto do vulcão pela primeira vez, descobre a fabriquinha de onde saem os bichos de lata e recupera as engrenagens escondidas na pirâmide. Clima: aventura quente, com um susto no vulcão.

**Cena de capítulo** (id `cap3`): “As pegadas da Turma do Capuz vão pra areia. Lá longe, a montanha de fogo solta fumaça. Segura o chapéu, que vai esquentar!”

| Nº | Fase | Entrada | Saída |
|---|---|---|---|
| 12 | `deserto-1` Oásis de Partida | “Que calor! Chegamos no deserto, e as pegadas dos capuzes somem na areia. Leve a raposinha pro cercadinho e suba na duna grande pra olhar longe. Não pise na areia que afunda!” | “Da duna deu pra ver uma pirâmide enorme. Mas tem um buracão no caminho... vamos por baixo!” |
| 13 | `caverna-3` Abismo das Plataformas | “O caminho por baixo da areia é um abismo bem fundo. As plataformas se mexem sozinhas: espere a hora certa e pule. Se cair, não faz mal, eu te trago de volta!” | “Atravessamos o abismo! Você pula muito bem. Tem luz lá na frente: são ruínas antigas.” |
| 14 | `deserto-2` Ruínas do Sol Poente | “Saímos nas ruínas do sol poente. Olha, um bumerangue! Ele vai, acerta os malvados e volta pra sua mão. Leve a tartaruga pro cercadinho e suba a escada das ruínas.” | “Do alto das ruínas dá pra ver a montanha de fogo bem pertinho. Vamos espiar o que tem lá!” |
| 15 | `vulcao-1` Cratera Acordada | “Chegamos perto do vulcão. O chão é quente: não encoste na lava! Olha aquela fabriquinha soltando fumaça. É ali que nascem os bichos de lata! Salve as toupeiras e aperte o botão da ponte.” | “Agora eu entendi! O Rei Magma usa engrenagens pra fazer um exército de lata. E as que a Turma roubou foram pra pirâmide. Vamos buscar!” |
| 16 | `deserto-3` Pirâmide do Sol | “A Pirâmide do Sol! A Turma do Capuz escondeu nossas engrenagens aqui. Descanse no oásis, abra a ponte com o botão e cuidado com a pedra gigante que rola!” | “Recuperamos as engrenagens da pirâmide! A nave ficou mais forte. Agora ela consegue subir a montanha de neve.” |

## Capítulo 4: A montanha branca

O radar aponta engrenagens no alto da montanha de neve. A criança sobe por gelo, teleférico e caverna, voa com a mochila a jato e enfrenta o primeiro chefão, a Rainha Drone. No cume aparece um ser de três olhos que ninguém conhece. Clima: frio e vento, com luta no fim.

**Cena de capítulo** (id `cap4`): “Do deserto pra neve! Meu radar apita lá no alto da montanha. Vista o casaco, parceiro!”

| Nº | Fase | Entrada | Saída |
|---|---|---|---|
| 17 | `montanha-1` Pé da Montanha | “Brrr, que frio! Meu radar achou engrenagens lá no alto. Leve as cabras e os pinguins pro cercadinho. E cuidado: tem um gigante de pedra. Quando ele levantar o pé pra pisar, pule!” | “Subimos o primeiro pedaço! Lá em cima é tudo gelo. Segure firme!” |
| 18 | `gelo-1` Planície Congelada | “A planície congelada. O chão escorrega, então ande com calma. O boneco de neve joga bolinha: ela só deixa você devagar. A engrenagem está dentro da caverninha de gelo.” | “Mais uma engrenagem! Pra subir mais, só de teleférico. Você já andou num?” |
| 19 | `montanha-2` Teleféricos | “Hora de voar no teleférico! Segure na roldana e deixe ele levar. Tem uma mina velha no caminho, e um encapuzado tomando conta dela. Bolha nele!” | “Que passeio! E a mina tinha engrenagem. A Turma do Capuz também está subindo a montanha. Por quê?” |
| 20 | `gelo-2` Vila Congelada | “Uma vila inteira congelada! Os pinguins contaram que um vilão trancou a engrenagem no iglu. Pegue ele com a bolha, atravesse as pontes e use a pistola de gelo.” | “A vila está livre! Os pinguins disseram que uma rainha de lata manda nesta montanha. Ela mora no cume.” |
| 21 | `montanha-3` Caverna de Gelo | “O caminho pro cume passa por dentro da caverna de gelo. Pegue a mochila a jato: segure o botão e ela te levanta! Empurre a caixa pra alcançar o botão.” | “Saímos do outro lado, pertinho do cume. Estou ouvindo um zumbido no céu...” |
| 22 | `gelo-3` Cume Gelado | “O cume gelado! Quem manda aqui é a Rainha Drone, a maior passarona de lata do Rei Magma. E tem um ser de três olhos que eu nunca vi... Abra a ponte e vá até a arena. Quando a rainha pousar cansada, pule em cima dela!” | “Você venceu a Rainha Drone! A montanha é nossa. Mas quem era aquele de três olhos? Ele fugiu num disco voador, lá pra floresta...” |

## Capítulo 5: A noite dos discos

É o capítulo mais sombrio da primeira metade. De noite, na floresta, a criança acende a fogueira, salva os alienzinhos e faz as pazes com o Cervo Dourado. Nas ruínas, os desenhos contam por que o Rei Magma acordou. Os Três-Olhos invadem o lago atrás dos filhotes, e o capítulo termina em amizade. Clima: escuro e misterioso, com final feliz.

**Cena de capítulo** (id `cap5`): “Anoiteceu. O disco voador passou baixinho por cima das árvores e sumiu. Fique pertinho de mim, parceiro.”

| Nº | Fase | Entrada | Saída |
|---|---|---|---|
| 23 | `floresta-4` Noite na Floresta | “Está tudo escuro na floresta. Primeiro, junte lenha e acenda a fogueira: os fantasmas não chegam perto da luz. Tem alienzinhos perdidos no mato: leve eles pro cercadinho. E o Cervo Dourado está escondido... brinque de esconde-esconde com ele!” | “O cervo virou nosso amigo! E os alienzinhos estão quentinhos e seguros. Eles caíram do céu, igual a mim. Os pais devem estar procurando lá nas nuvens.” |
| 24 | `nuvens-1` Pula-Nuvens | “Pra achar os pais dos alienzinhos, subimos até as nuvens! Aqui a nuvem é fofa e faz pular alto. Suba no farol do céu, e cuidado pra não cair pela beirada.” | “Do farol eu vi o disco voador descer num buraco no chão. Tem ruínas antigas lá embaixo.” |
| 25 | `caverna-4` Ruínas Esquecidas | “Estas ruínas são muito antigas. Tem desenhos nas paredes, lá no alto. Vamos subir pra ver o que eles contam! Explore as casas de pedra e use o ímã pra puxar as porcas.” | “Agora a gente sabe tudo. O Rei Magma acordou com fome de engrenagens. E os de três olhos? Voltaram pro céu. Vamos atrás!” |
| 26 | `nuvens-2` Três Andares de Vento | “Três andares de nuvem, um em cima do outro! Ligue o elevador pra subir. Um Três-Olhos está te procurando: ele pensa que a gente levou os filhotes! Use o soprador pra empurrar ele pra longe.” | “Eu tentei explicar, mas ele não escutou. O disco foi em direção ao lago. Ih... acho que vem confusão.” |
| 27 | `lago-4` Invasão dos alienígenas | “Os Três-Olhos invadiram o lago! O disco solta um raio que puxa tudo pra cima, porque eles estão procurando os filhotes. Suba no farol e desligue o raio. Aí a gente mostra que os alienzinhos estão bem!” | “Você desligou o raio, e os alienzinhos correram pro colo dos pais! Os Três-Olhos pediram desculpa. Agora eles são nossos amigos, e também não gostam do Rei Magma.” |

## Capítulo 6: As oficinas e a grande decolagem

Com os novos amigos, a criança se prepara para o vulcão: passa pelas oficinas do Bipe, aprende a planar, pilota o disco voador e ganha a corrida do Zuca. Na Boca do Vulcão enfrenta o Ferrugem e o Rei Javali de Lata, e recupera a engrenagem grande. A nave decola do Cume, mas uma mão de fumaça do Rei Magma derruba tudo de novo. É a virada do meio da história. Clima: animado e heroico, com susto no final.

**Cena de capítulo** (id `cap6`): “Agora a gente tem amigos! Falta ficar forte pra enfrentar o vulcão. Vamos pras minhas oficinas!”

| Nº | Fase | Entrada | Saída |
|---|---|---|---|
| 28 | `floresta-5` Oficina do Pulo Duplo | “Aqui na vila das árvores fica a minha oficina! Junte porcas, e eu faço uma melhoria no seu pulo. Mas atenção: um capuzinho ladrão pega a engrenagem e sai correndo. Bolha nele!” | “Oficina funcionando e engrenagem de volta! Falta uma coisa pra enfrentar o vulcão: aprender a planar.” |
| 29 | `caverna-5` A Grande Chaminé | “Esta caverna é uma chaminé gigante: o caminho é só pra cima! Lá no alto tem outra oficina. Com as porcas, eu faço um planador: segure o pulo no ar e você desce devagarinho.” | “Você sabe planar! Agora dá pra ir a lugares bem altos. Os Três-Olhos chamaram a gente pro castelo deles, no céu.” |
| 30 | `nuvens-3` Castelo no Céu | “O castelo no céu! Mas um Três-Olhos teimoso, o Zóio, não quis fazer as pazes e trancou a engrenagem na torre. Pegue ele com a bolha. Depois... você vai pilotar um disco voador de verdade!” | “Você pilotou o disco! Lá de cima os Três-Olhos viram outra oficina minha, perto de um navio afundado no lago.” |
| 31 | `lago-5` Oficina do planador | “No lago tem um navio afundado e, do lado, uma oficina. Se ainda falta o planador, é aqui que eu faço. Pule nas folhas, ande na jangada e não deixe o ladrãozinho fugir com a engrenagem!” | “A nave está quase pronta pra voar alto! Só falta a engrenagem grande. E ela está com o Ferrugem, o capitão do Rei Magma, lá no vulcão.” |
| 32 | `vulcao-2` Rio de Fogo | “O rio de fogo. Pise só nas pedras e não encoste na lava! Na forja tem uma engrenagem nossa. Salve os morceguinhos, e quando o tatu gigante rolar, saia da frente!” | “Passamos o rio de fogo! A boca do vulcão é logo ali. Mas tem alguém no caminho querendo apostar corrida...” |
| 33 | `montanha-4` Corrida até o Mirante | “Este é o Zuca, o guaxinim mais rápido da montanha. Ele quer apostar corrida até o mirante! Se você ganhar, ele vira nosso amigo. Um, dois, três e... já!” | “Que corrida! O Zuca mostrou um atalho pra boca do vulcão. Respira fundo: o Ferrugem está esperando.” |
| 34 | `vulcao-3` Boca do Vulcão | “A boca do vulcão. Aquele robô enferrujado é o Ferrugem, e ele está com a nossa engrenagem grande! Pegue ele com a bolha. Depois vem o Rei Javali de Lata: fique perto dos pilares, e quando ele bater a cabeça e ficar tonto, pule nele!” | “Você venceu o Rei Javali, e o Ferrugem fugiu pingando óleo! A engrenagem grande é nossa. Vamos pro cume, que de lá a nave decola!” |
| 35 | `montanha-5` O Cume | “O ponto mais alto do mundo! É daqui que a nave vai decolar. Passe pelo castelo de gelo, pegue as últimas engrenagens e entre na nave. Está chegando a hora de voar pra casa!” | “Três, dois, um... decolar! Estamos voando! Mas... ah, não! Uma mão gigante de fumaça! É o Rei Magma! A nave está caindo de novo... segura firme, parceiro!” |

A saída da fase 35 pede uma cena curta: a nave sobe (quadro `liftoff`), a fumaça a agarra e ela cai (quadro `crash`). Os dois quadros já existem.

## Capítulo 7: A terra dos gigantes

A nave cai do outro lado do mundo, onde tudo é maior e os bichos são mais espertos. As engrenagens se espalharam de novo, mas agora a criança já sabe o que fazer. O capítulo passa por floresta, mar, brejo, deserto e mina, e termina no castelo do Iéti. Clima: aventura grande, com trechos sombrios no brejo e na mina.

**Cena de capítulo** (id `cap7`): “Ai, minha antena... Caímos longe, muito longe. Olha o tamanho dessas árvores! Mas a gente já fez isso uma vez, e faz de novo. Vamos, parceiro!”

| Nº | Fase | Entrada | Saída |
|---|---|---|---|
| 36 | `floresta-6` A Floresta Gigante | “Uma floresta onde tudo é gigante! As engrenagens se espalharam outra vez. Cuidado com o castor, que levanta muros de tronco, e com o macaquinho roxo, que rouba o que está na sua mão. Suba até a vila nas copas!” | “Primeira engrenagem de volta! Daqui de cima estou vendo um farol no mar.” |
| 37 | `lago-6` O Farol das Gaivotas | “O Farol das Gaivotas. Essas gaivotas são ladras: roubam porcas no voo! Jogue a bolha nelas. Tem um polvo enorme perto do navio: quando ele levantar o braço, saia de baixo.” | “Do alto do farol eu vi um moinho no meio do brejo. Meu radar apitou forte pra lá!” |
| 38 | `pantano-4` O Moinho do Brejo | “O brejo escuro. O moinho velho guarda uma engrenagem. Tem uma centopeia grande por aqui: só o rabinho que brilha sente o golpe. E pise nos blocos que tocam música!” | “O moinho girou e soltou a engrenagem! O vento está trazendo areia... o deserto é o próximo.” |
| 39 | `deserto-4` O Abismo das Dunas | “Um abismo gigante corta o deserto. Vamos atravessar de bondinho! Na areia nada um tubarão: quando o chão tremer, saia do lugar. E não fique parado, que o urubu joga ovo!” | “A pirâmide grande guardava mais uma engrenagem. Olha lá no alto da serra: luzes de uma mina.” |
| 40 | `montanha-6` As Cristas da Mina | “As cristas da montanha são bem fininhas: ande devagar. Tem plataformas que piscam e uma ponte invisível! O golem joga pedras: quando ele sentar cansado, é a sua vez.” | “Você atravessou a ponte invisível! Da mina dá pra ver um castelo todo de gelo. Tem um rugido vindo de lá...” |
| 41 | `gelo-4` O Castelo de Gelo e o Iéti | “O castelo de gelo! Aqui mora o Iéti, um monstrão peludo que guarda uma engrenagem. Acenda a fogueira pra se esquentar e suba o castelo. Na luta o chão escorrega: quando o Iéti cair de barriga, pule nele!” | “O Iéti perdeu, e sabe de uma coisa? Ele só estava com frio e de mau humor. Deixamos a fogueira acesa pra ele. Agora olhe o céu: o Rei Magma mandou uma tempestade.” |

## Capítulo 8: O Rei Magma

A reta final, e o capítulo mais sombrio. A criança toma o dirigível das tempestades, vence a Rainha Vaga-lume no escuro, desmascara o Grão-Capuz (um coelhinho com medo), desliga a Grande Fábrica com a ajuda do Ferrugem e desce ao Coração do Vulcão para enfrentar o Rei Magma. Clima: tenso e escuro, com alívio cômico no Castelo da Noite e festa no final.

**Cena de capítulo** (id `cap8`): “Faltam poucas engrenagens, e todas estão com o Rei Magma e os amigos dele. Chegou a hora, parceiro. Eu não saio do seu lado.”

| Nº | Fase | Entrada | Saída |
|---|---|---|---|
| 42 | `nuvens-4` O Dirigível das Tempestades | “Uma tempestade enorme, e no meio dela um dirigível do Rei Magma! Ande pelo arco-íris, pule nas pedras que flutuam e suba no dirigível. A baleia das nuvens sopra forte: fique longe da beirada!” | “O dirigível é nosso, e a tempestade acabou! Lá embaixo tem uma baía. Vamos descer.” |
| 43 | `lago-7` A Baía dos Gansos | “A Baía dos Gansos. Os gansos voam em fila buzinando: pule por cima! No navio naufragado tem uma engrenagem. Use as camas elásticas e os balões pra subir no penhasco.” | “Mais uma engrenagem! Só faltam quatro lugares. O próximo é escuro, bem escuro...” |
| 44 | `caverna-6` A Gruta do Vaga-lume Gigante | “A gruta mais escura de todas, mas eu ilumino o caminho. As corujas acordam no escuro, então passe rápido. Gire a manivela pra abrir a ponte. No fundo mora a Rainha Vaga-lume: quando ela acender forte e ficar tonta, é a hora!” | “A Rainha Vaga-lume perdeu, e a gruta toda se acendeu! Lá no fundo dá pra ver um castelo escuro. É a casa da Turma do Capuz.” |
| 45 | `floresta-7` O Castelo da Noite | “O Castelo da Noite. Passe pelas marretas e pelo corredor de vento. Lá dentro está o Grão-Capuz, o chefe da Turma, enorme e assustador... Chegue bem pertinho dele. Coragem, eu estou aqui!” | “Ha, ha, ha! O Grão-Capuz era só um coelhinho disfarçado! Ele tinha medo do Rei Magma, por isso roubava. Agora a Turma do Capuz está do nosso lado, e deu o mapa da fábrica.” |
| 46 | `deserto-5` A Fábrica do Deserto | “A Grande Fábrica do Rei Magma! É aqui que ele faz o exército de lata com as engrenagens roubadas. Ande na esteira, desvie das serrinhas e suba a escada que anda sozinha. Vamos desligar tudo!” | “A fábrica parou! Chega de bicho de lata. O Ferrugem viu que o Rei Magma nunca foi amigo dele... e pediu pra ajudar. Só falta um lugar. O último.” |
| 47 | `vulcao-4` O Coração do Vulcão | “O coração do vulcão. É aqui que mora o Rei Magma, com as últimas engrenagens. Atravesse o rio de lava, passe pela masmorra e suba quando a maré de lava descer. Na luta, espere ele esfriar e ficar cinza. Aí, pule! Eu acredito em você!” | “Você conseguiu! O Rei Magma esfriou, virou uma pedra quentinha e voltou a dormir. A fumaça sumiu, e o céu ficou azul!” |

**Final da história** (quadros `repair` e `liftoff`, id `final`): “A nave está inteira! Todos os amigos vieram dar tchau: o cervo, o Zuca, os Três-Olhos, o Ferrugem e até o coelhinho do capuz. Três, dois, um... decolar! Vamos pra minha casa, lá nas estrelas!”

## Historinha 2: Viagem ao espaço

A nave voa para o Planeta Parafuso, a casa do Bipe. O tanque é pequeno, então a viagem tem três voltas pelas mesmas três paradas: a Lua dá cristais de luz para o farol da nave, o Planeta Vermelho dá pedras de fogo para o combustível, e o Planeta dos Doces dá doces para a festa de chegada. Os perseguidores são Latinhas que se esconderam na nave antes da decolagem. Clima: leve e brincalhão; a parte sombria ficou para trás.

**Abertura** (quadros `liftoff` e `cruise`, id `espaco-abertura`): “Estamos no espaço! A minha casa é o Planeta Parafuso, bem longe daqui. Pra chegar lá, a nave precisa de três coisas: cristais de luz, pedras de fogo e... doces pra festa de chegada!”

| Nº | Fase | Entrada | Saída |
|---|---|---|---|
| 1 | `lua-1` Primeiros Pulos | “Primeira parada: a Lua! Aqui a gente fica levinho e pula bem alto. Pegue os cristais de luz pro farol da nave, leve os coelhos da lua pro cercadinho e abra a ponte.” | “O farol da nave acendeu! Agora ela precisa de combustível.” |
| 2 | `marte-1` Mochila a Jato | “O Planeta Vermelho! As pedras de fogo são o combustível da nave. Pegue a mochila a jato e encha ela nos postos. Cuidado: um bicho de lata se escondeu na nave e veio junto!” | “Tanque cheio! Ei... que cheiro bom é esse?” |
| 3 | `doces-1` Gelatina Pula-Pula | “O Planeta dos Doces! O chão de gelatina faz pular, e o caramelo gruda o pé. Junte doces pra festa lá em casa e leve os ouriços pro cercadinho. Não vale comer tudo!” | “Primeira volta completa! Mas a viagem é longa, e o farol já está piscando fraquinho. De volta à Lua!” |
| 4 | `lua-2` Volta na Cratera | “O outro lado da Lua, dentro de uma cratera enorme. Suba os degraus, desça de tirolesa e junte mais cristais. Os Três-Olhos mandaram um recado: estão esperando a gente lá na frente!” | “Farol forte de novo! Próxima parada, o cânion vermelho.” |
| 5 | `marte-2` Volta no Cânion | “Um cânion bem fundo no Planeta Vermelho. Voe com a mochila a jato de um lado pro outro e pegue as pedras de fogo. Salve as toupeiras: os latinhas fugidos estão atrás delas.” | “Combustível pra mais um pedaço! Agora, mais doces, que a festa vai ser grande.” |
| 6 | `doces-2` Praça dos Pirulitos | “A Praça dos Pirulitos! Abra a ponte com o botão e leve os patos pro cercadinho. Um latinha quer os doces só pra ele: não deixe!” | “Segunda volta completa! Já dá pra ver o Planeta Parafuso, pequenininho, lá longe. Falta só uma volta.” |
| 7 | `lua-3` Escada de Meteoros | “A última lua: uma escada de meteoros que sobe até o céu! Pule de pedra em pedra, abra a ponte e pegue os últimos cristais. Dois latinhas querem atrapalhar. Bolha neles!” | “Farol no máximo! Falta o último combustível.” |
| 8 | `marte-3` Serra Vermelha | “A Serra Vermelha, o ponto mais alto do Planeta Vermelho. Encha a mochila a jato, abra a ponte e pegue as últimas pedras de fogo. Estamos quase em casa!” | “Tanque cheinho até a tampa! Só falta o bolo da festa.” |
| 9 | `doces-3` Torre de Bolo | “A Torre de Bolo! Suba pelos andares de caramelo, pegue os últimos doces e desça com cuidado. É a última fase da viagem. Capricha, parceiro!” | “Pegamos tudo! Aperte o cinto: próxima parada, a minha casa!” |

**Final** (quadros `cruise` e `party`, id `espaco-final`): “Chegamos! Este é o Planeta Parafuso, a minha casa! Olha quanta gente esperando! Tem festa, tem bolo e tem todos os nossos amigos. Obrigado por nunca desistir de mim. Você é o melhor parceiro do universo! Quer viver tudo de novo?”

## Falas curtas de momento

São falas que tocam no meio da fase, quando algo da história acontece. As falas que o jogo já tem (pegar porca, bicho na bolha, fase concluída, tentar de novo) continuam valendo.

| Id sugerido | Quando toca | Fala |
|---|---|---|
| `chefe-chegou` | A criança entra numa arena | “Lá vem o chefão! Olhe bem o que ele faz antes de atacar.” |
| `chefe-fraco` | Primeira janela de fraqueza do chefão | “Agora! Ele está tonto. Pule nele!” |
| `chefe-venceu` | Chefão vencido | “Você venceu! Ele encolheu e foi pra mochila!” |
| `capuz-avistado` | Um encapuzado vê a criança | “Olha o capuz roxo! Bolha nele!” |
| `ladrao-pegou` | O ladrão pega a engrenagem | “Ei! Ele pegou a engrenagem! Corre atrás!” |
| `ladrao-largou` | O ladrão larga a engrenagem | “Ele largou! Pegue de volta, rápido!” |
| `vilao-na-mochila` | Um vilão de missão é capturado | “Peguei! Esse aí vai passear na mochila.” |
| `cervo-achou` | Cada esconderijo do cervo em `floresta-4` | “Achou! Olha, ele correu pra outro esconderijo.” |
| `cervo-amigo` | O cervo vira amigo | “Ele parou de fugir! O Cervo Dourado gostou de você.” |
| `fogueira-forte` | A fogueira fica forte | “Que fogueira linda! Os fantasmas já foram embora.” |
| `raio-desligado` | O raio do disco é desligado em `lago-4` | “O raio apagou! Olha os alienzinhos acenando pros pais!” |
| `disco-pilotar` | A criança sobe no disco em `nuvens-3` | “Você está pilotando! Mexa o direcional. Pra descer, aperte o pulo.” |
| `zuca-ganhou` | A criança ganha a corrida | “Você ganhou do Zuca! Agora ele é nosso amigo.” |
| `zuca-perdeu` | O Zuca ganha a corrida | “Quase! O Zuca é rápido. Vamos tentar de novo?” |
| `capuz-revelado` | O disfarce do Grão-Capuz cai em `floresta-7` | “Ué... é um coelhinho?!” |
| `oficina-pronta` | A oficina entrega a melhoria | “Prontinho! Experimenta só!” |
| `lugar-escuro` | A criança entra numa área escura (peça `mood`) | “Ficou escuro... mas eu estou aqui com você.” |
| `item-novo` | A criança pega um item do cinto pela primeira vez | “Um brinquedo novo! Ele já está na sua mão. Aperte o botão pra usar.” |

## Cutscenes no meio do jogo

São 25 cenas curtas que tocam dentro das fases, na hora em que algo importante acontece: 23 na história principal e 2 na viagem ao espaço. Juntas somam cerca de 5 minutos. Elas não repetem as falas de entrada e de saída; mostram o que essas falas só contam.

As cenas acrescentam cinco fios que atravessam o jogo inteiro:

- **A marca de fogo.** Todo bicho de lata e todo saco da Turma do Capuz tem o mesmo desenho de chama. A criança vê a marca na fase 5 e vai ligando os pontos até descobrir de quem ela é.
- **O Ferrugem.** Ele é o primeiro bicho de lata do Rei Magma, velho e enferrujado, e ninguém conserta ele. Aparece cedo, apanha, trava de ferrugem, recebe uma gota de óleo do Bipe e, na fábrica, escolhe o lado certo.
- **A saudade do Bipe.** Na fogueira ele conta que a família acende uma luz toda noite para ele achar o caminho. Na última fase do espaço, essa luz aparece no céu.
- **O Rei Magma sozinho.** Os desenhos das ruínas mostram que ele vivia no escuro e fazia bichos de lata para ter companhia. Por isso o final não é uma derrota: ele volta a dormir com os bichinhos de lata em volta.
- **Os amigos voltam.** Cada amigo feito no caminho reaparece antes da última luta: o Cervo Dourado, o Zuca, os Três-Olhos, o Ferrugem e o coelhinho.

### Regras de todas as cenas

- **Duração:** de 8 a 15 segundos. Só três passam disso e chegam a 20: a fogueira, a mão de fumaça e o coelhinho. Cada cena tem no máximo duas falas curtas.
- **Gatilho:** a cena toca quando uma missão da fase termina ou começa. O gatilho usa o identificador da missão que já está no arquivo da fase, escrito na tabela.
- **Uma vez só:** a cena toca na primeira vez que a criança chega àquele ponto em cada perfil. Ao repetir a fase, não toca.
- **Pular:** qualquer botão pula a cena depois de 2 segundos.
- **Criança protegida:** durante a cena, inimigos e perigos ficam parados e o herói não leva susto nem perde vida.
- **Volta ao jogo:** a câmera volta para trás do herói e a seta amarela aponta a próxima missão. Ninguém fica sem saber o que fazer.
- **Sem texto na tela.** Só o Bipe fala. Amigos e vilões se expressam com gesto e som: o Rei Magma ronca grave, o Ferrugem range, os Três-Olhos apitam.
- **Figurantes:** personagem que só aparece na cena entra e sai com ela, e não muda as missões da fase.
- **Uma cena por fase**, no máximo. A exceção é a última fase, que tem duas.

As cenas de capítulo (`cap2` a `cap8`), a abertura e os finais continuam como estão neste documento. As falas curtas de momento tocam antes da cena, quando as duas caem no mesmo instante.

### Cenas dos capítulos 1 a 4

Dez cenas apresentam a marca de fogo, a Turma do Capuz, o Ferrugem e os Três-Olhos. O número da fase é o da ordem nova.

| Id | Onde e quando | Duração | Quem aparece | O que se vê | Fala do Bipe |
|---|---|---|---|---|---|
| `cena-vale` | Fase 1, `floresta-1` Clareira. Toca quando termina a missão `colina`. | 9 s | Herói, Bipe | Do alto da colina, a câmera sobe e mostra o vale: a nave caída soltando fumacinha e três brilhos espalhados ao longe. | “Olha lá embaixo... a minha nave, toda quebradinha. E aqueles brilhos são engrenagens! Elas caíram pra todo lado.” |
| `cena-cervo-olha` | Fase 4, `floresta-2` Rio das Molas. Toca quando termina a missão `torre`. | 9 s | Herói, Bipe, Cervo Dourado | Do alto da torre, a câmera desce até o Cervo Dourado. Ele para de correr, olha para cima, inclina a cabeça e vai embora devagar. | “Olha, ele parou. Não está mais correndo... está só olhando. Acho que ele quer saber quem a gente é.” |
| `cena-marca-de-fogo` | Fase 5, `pantano-1` Atoleiro Manso. Toca quando termina a missão `mirante`. | 10 s | Herói, Bipe, sapo de lata, um sapinho de verdade | O sapo de lata pula até a beira da água, ao lado de um sapo de verdade. A câmera chega perto das costas dele: uma chave de corda e uma marca de chama pintada. | “Viu as costas do sapo de lata? Uma marca de fogo. Alguém fez ele e assinou com esse desenho. Guarde bem, parceiro.” |
| `cena-capuz-rouba` | Fase 6, `lago-2` Palafitas. Toca quando começa a missão `motor`. | 10 s | Herói, Bipe, um encapuzado (figurante) | No telhado de uma palafita, um vulto de capuz roxo pega uma engrenagem, guarda num saco com a marca de chama e some numa nuvem roxa. | “Ei! Aquela engrenagem era nossa! E olha o saco dele... a marca de fogo de novo!” |
| `cena-capuz-conta` | Fase 8, `pantano-2` Cipoal. Toca quando termina a missão `vilao`. | 12 s | Herói, Bipe, o encapuzado capturado | O encapuzado, pequenininho, põe a cabeça para fora da mochila, tremendo. Com um graveto, desenha na lama uma coroa com chamas e aponta para longe. | “Calma, ninguém vai te machucar. Quem mandou vocês roubarem? ... Uma coroa de fogo. Ele disse um nome: Rei Magma.” |
| `cena-sombra-grande` | Fase 11, `pantano-3` Coração do Pântano. Toca quando termina a missão `cipo`. | 12 s | Herói, Bipe, três encapuzados, a sombra do Grão-Capuz | Do alto da copa, a câmera desce até o esconderijo. À luz de um lampião, uma sombra enorme de capuz pontudo dá ordens. Os encapuzados saem correndo com um saco. | “Shhh... olha o tamanho daquela sombra! Deve ser o chefe deles, o Grão-Capuz. Ele é enorme... não é?” |
| `cena-montanha-olha` | Fase 14, `deserto-2` Ruínas do Sol Poente. Toca quando termina a missão `escada`. | 9 s | Herói, Bipe, o vulcão ao longe | Do alto das ruínas, o pôr do sol atrás da montanha de fogo. A fumaça se junta e, por um segundo, abre dois olhos de brasa. A areia treme com um ronco grave. | “Você ouviu esse ronco? A montanha... olhou pra gente? Fica pertinho de mim.” |
| `cena-fabriquinha` | Fase 15, `vulcao-1` Cratera Acordada. Toca quando termina a missão `bandeiras`. | 15 s | Herói, Bipe, javali de lata, Ferrugem (figurante, primeira aparição) | A câmera vai até a fabriquinha: uma engrenagem entra pela esteira e um javali de lata sai do outro lado, com a marca de chama. Um robô enferrujado confere, rangendo, olha para o herói e sai mancando. | “Uma engrenagem entra... e um bicho de lata sai! É assim que eles nascem. E aquele robô enferrujado mandando em tudo? Esse eu nunca vi.” |
| `cena-passarona` | Fase 19, `montanha-2` Teleféricos. Toca quando termina a missão `teleferico`. | 9 s | Herói, Bipe, Rainha Drone (figurante) | Uma sombra gigante de asas cruza a neve. A câmera sobe: a Rainha Drone passa voando com engrenagens nas garras, rumo ao cume. | “Abaixa! ... Era uma passarona de lata, gigante. E ela levou engrenagens lá pro cume.” |
| `cena-retrato` | Fase 22, `gelo-3` Cume Gelado. Toca quando termina a missão `chefe`. | 12 s | Herói, Bipe, um Três-Olhos, o disco voador | Depois da luta, um ser de três olhos espia de trás de uma pedra de gelo. Ele segura um retrato de três pequenininhos iguais a ele. Vê o herói, se assusta e foge no disco. | “Espera, não vai embora! ... Você viu? Ele segurava um retrato. Três pequenininhos, iguais a ele. Acho que ele perdeu alguém.” |

### Cenas dos capítulos 5 a 8

Treze cenas fecham os cinco fios. A fogueira, os desenhos e a gota de óleo preparam o que acontece na fábrica e no vulcão.

| Id | Onde e quando | Duração | Quem aparece | O que se vê | Fala do Bipe |
|---|---|---|---|---|---|
| `cena-fogueira` | Fase 23, `floresta-4` Noite na Floresta. Toca quando termina a missão `fogueira`. | 18 s | Herói, Bipe | O herói e o Bipe sentam perto da fogueira. O Bipe acende uma luzinha e projeta no ar um planeta em forma de porca, com robozinhos acenando. As faíscas sobem para as estrelas. | “Sabe, parceiro... lá em casa, no Planeta Parafuso, a minha família acende uma luz toda noite pra eu achar o caminho. Eu tenho saudade. Mas com você aqui, eu não tenho medo.” |
| `cena-desenhos` | Fase 25, `caverna-4` Ruínas Esquecidas. Toca quando termina a missão `subida`. | 16 s | Herói, Bipe, três pinturas na parede | O Bipe ilumina três pinturas, uma de cada vez. Na primeira, um rei de fogo, redondo e de coroa, dorme no vulcão, com bichinhos de lata em volta. Na segunda, uma estrela cai e ele acorda. Na terceira, ele está sozinho no escuro, olhando para uma engrenagem que brilha longe. | “No primeiro desenho, ele dormia quentinho. No segundo... é a minha nave caindo. Fui eu que acordei ele, parceiro. Sem querer. E no último, ele está sozinho no escuro.” |
| `cena-reencontro` | Fase 27, `lago-4` Invasão dos alienígenas. Toca quando termina a missão `raio`. | 15 s | Herói, Bipe, os Três-Olhos, três alienzinhos, o disco voador | O disco pousa na beira do lago. Os três alienzinhos correm para os pais e todos se abraçam. O maior faz uma reverência para o herói, aponta o disco e depois o vulcão, de cara fechada. | “Olha eles correndo pro colo! ... Ele está pedindo desculpa. E apontou pro vulcão: a fumaça do Rei Magma também derrubou o disco deles.” |
| `cena-mundo-do-alto` | Fase 30, `nuvens-3` Castelo no Céu. Toca quando termina a missão `nuvem`. | 12 s | Herói, Bipe, o disco voador | Com o herói no disco, a câmera sobe e mostra o mundo inteiro, como no mapa do jogo: a clareira, o pântano, o deserto, a montanha branca e, no meio, o vulcão soltando fumaça. | “Daqui de cima dá pra ver tudo que a gente já andou! A clareira, o deserto, a montanha... e lá no meio, o vulcão. É pra lá que a gente vai.” |
| `cena-ferrugem-range` | Fase 34, `vulcao-3` Boca do Vulcão. Toca quando termina a missão `chefe`. | 12 s | Herói, Bipe, Ferrugem | O Rei Javali encolhe. O Ferrugem pula para fora da mochila, cata um parafuso que caiu dele e olha para a cratera, que brilha vermelha e ronca. Ele treme, pinga óleo e sai mancando. | “O Ferrugem escapou! Escuta como ele range... está todo enferrujado. Por que será que o Rei Magma não conserta ele?” |
| `cena-mao-de-fumaca` | Fase 35, `montanha-5` O Cume. Toca quando termina a missão `decolar`. | 20 s | Herói, Bipe, a nave, o Cervo Dourado, o Zuca, os Três-Olhos, a mão de fumaça | A nave sobe e os amigos acenam do cume. O céu escurece. Uma mão de fumaça com dois olhos de brasa agarra a nave, que cai rodopiando do outro lado do mundo. As engrenagens voam. | “Três, dois, um... decolar! Estamos voando! Mas... ah, não! Uma mão gigante de fumaça! É o Rei Magma! Segura firme, parceiro!” |
| `cena-disco-procura` | Fase 36, `floresta-6` A Floresta Gigante. Toca quando termina a missão `copa`. | 10 s | Herói, Bipe, o disco voador (figurante) | Do alto das copas gigantes, o disco dos Três-Olhos cruza o céu bem longe, varrendo a floresta com um facho de luz. Passa sem ver os dois e some atrás das árvores. | “É o disco dos Três-Olhos! Eles estão procurando a gente. Aqui! Aqui em cima! ... Não viram. Mas os amigos não desistiram, parceiro.” |
| `cena-gota-de-oleo` | Fase 40, `montanha-6` As Cristas da Mina. Toca quando termina a missão `mina`. | 15 s | Herói, Bipe, Ferrugem (figurante) | Dentro da mina, o Ferrugem está travado, com o braço duro no ar, ao lado de um monte de bichos de lata velhos. O Bipe chega perto e pinga uma gota de óleo no ombro dele. O braço desce. Ele olha, sem entender, e vai embora olhando para trás. | “É o Ferrugem! Ele travou de tanta ferrugem... Espera, eu tenho uma gotinha de óleo. Pronto. Ninguém merece ficar preso, nem ele.” |
| `cena-ieti-fogueira` | Fase 41, `gelo-4` O Castelo de Gelo e o Iéti. Toca quando termina a missão `chefe`. | 10 s | Herói, Bipe, Iéti | O Iéti senta no chão, batendo os dentes. O herói acende a fogueira do salão. O Iéti estende as mãos para o fogo, sorri e entrega a engrenagem ele mesmo. | “Ele não era bravo. Era frio! Senta aqui pertinho do fogo, grandão.” |
| `cena-coelhinho` | Fase 45, `floresta-7` O Castelo da Noite. Toca quando o disfarce do Grão-Capuz cai, com o herói perto dele (a peça `hooded` avisa com o evento de máscara coletada). Não depende da missão `perseguidor`. | 18 s | Herói, Bipe, Grão-Capuz, a Turma do Capuz | O herói chega perto e a capa roxa e pontuda voa para longe: embaixo dela, um coelhinho, com o lampião que fazia a sombra. Os outros tiram o capuz, e são todos coelhos. Ele mostra o saco com a marca de chama e, com as patas, imita o fogo chegando perto de uma toca. | “Ué... é um coelhinho?! ... Ele contou que o Rei Magma ia queimar a toca deles se não levassem engrenagens. Chega de medo. Agora vocês estão com a gente.” |
| `cena-alavanca` | Fase 46, `deserto-5` A Fábrica do Deserto. Toca quando termina a missão `escada`. | 16 s | Herói, Bipe, Ferrugem, bichos de lata novos e velhos | No alto da fábrica, o Ferrugem vê a esteira: bichos de lata novinhos saem de um lado, e um velhinho é jogado no ferro-velho do outro. Ele olha para o próprio braço, para o ombro onde caiu a gota de óleo, e puxa a alavanca grande. Tudo para. | “O Ferrugem viu: o Rei Magma joga fora os bichos de lata velhinhos. Ele ia ser o próximo... Olha! Foi ele mesmo que puxou a alavanca!” |
| `cena-turma-toda` | Fase 47, `vulcao-4` O Coração do Vulcão. Toca quando começa a missão `chefe`. | 15 s | Herói, Bipe, Cervo Dourado, Zuca, os Três-Olhos no disco, Ferrugem, o coelhinho | O herói, pequeno, diante do portão da arena. Passos atrás dele: o Cervo Dourado chega num salto, depois o Zuca, o Ferrugem e o coelhinho. O disco acende um facho de luz no caminho até o portão. | “Você ouviu? Passos... É o cervo! E o Zuca, os Três-Olhos, o Ferrugem, o coelhinho! Todo mundo veio. Você não está sozinho, parceiro. Nunca esteve.” |
| `cena-magma-dorme` | Fase 47, `vulcao-4` O Coração do Vulcão. Toca quando termina a missão `chefe`. | 15 s | Herói, Bipe, Rei Magma, bichos de lata, Ferrugem | O Rei Magma esfria, fica cinza e vira uma pedra morna que ronca baixinho. Os bichos de lata, agora mansos, se aninham em volta dele. O Ferrugem deixa ao lado uma caixinha de música feita de engrenagem. A fumaça some e entra luz azul. | “Ele só queria companhia no escuro, igual no desenho. Dorme bem, Rei Magma. Agora você não está sozinho: os bichinhos de lata ficam com você.” |

Três encaixes com o resto do roteiro:

- A `cena-mao-de-fumaca` é a cena que a saída da fase 35 já pedia, agora com roteiro. A fala é a própria saída da fase, então ela não toca duas vezes.
- Em `floresta-7`, a fala curta `capuz-revelado` é a primeira frase da `cena-coelhinho` e não toca separada.
- Se o Robozão for criado em `deserto-5`, a `cena-alavanca` toca depois da luta, no lugar do gatilho da missão `escada`.

### Cenas da Historinha 2

Duas cenas. A segunda responde à fogueira da fase 23: a luz que a família do Bipe acende aparece no céu.

| Id | Onde e quando | Duração | Quem aparece | O que se vê | Fala do Bipe |
|---|---|---|---|---|---|
| `cena-clandestino` | Fase 5, `marte-2` Volta no Cânion. Toca quando termina a missão `toupeiras`. | 10 s | Herói, Bipe, um sapo de lata pequeno | Atrás de uma pedra vermelha, um sapo de lata pequeno, encolhido, olha para o céu cheio de estrelas. Ele vê o herói, levanta as patinhas e não ataca. | “Esse latinha não quer brigar. Ele só queria ver as estrelas de perto. Pode ficar, pequeno. Tem lugar na nave.” |
| `cena-luz-de-casa` | Fase 9, `doces-3` Torre de Bolo. Toca quando termina a missão `norte`. | 14 s | Herói, Bipe, o sapo de lata pequeno | Do alto da Torre de Bolo, a câmera vira para o céu. Entre as estrelas, uma luzinha pisca devagar, sempre no mesmo lugar. O Bipe pisca a luz dele de volta. | “Parceiro... olha aquela luzinha piscando. É a luz que a minha família acende toda noite. Eles nunca apagaram. Estão me esperando!” |

### O que precisa existir para filmar

Personagens e cenários são os que o jogo já tem. As cenas pedem só estas peças pequenas, todas de formas simples:

| Peça nova | Cenas que usam |
|---|---|
| Marca de chama, pintada nas costas dos bichos de lata e no saco da Turma | `cena-marca-de-fogo`, `cena-capuz-rouba`, `cena-fabriquinha`, `cena-coelhinho` |
| Saco de engrenagens da Turma do Capuz | `cena-capuz-rouba`, `cena-sombra-grande`, `cena-coelhinho` |
| Sombra grande de capuz projetada na parede, com lampião | `cena-sombra-grande`, `cena-coelhinho` |
| Dois olhos de brasa na fumaça e a mão de fumaça | `cena-montanha-olha`, `cena-mao-de-fumaca` |
| Retrato dos três alienzinhos | `cena-retrato` |
| Luz projetada do Planeta Parafuso, em forma de porca | `cena-fogueira` |
| Três pinturas na parede das ruínas | `cena-desenhos` |
| Gota de óleo e caixinha de música de engrenagem | `cena-gota-de-oleo`, `cena-magma-dorme` |
| Luzinha que pisca no céu | `cena-luz-de-casa` |

As cenas também pedem três coisas do motor do jogo: uma câmera que sai de trás do herói e volta, um jeito de parar inimigos e perigos enquanto a cena toca, e a lista de cenas já vistas guardada em cada perfil.

Duas escolhas ficam com a saída recomendada até o Erick dizer outra coisa:

| Escolha | Saída A | Saída B | Recomendada |
|---|---|---|---|
| Como filmar | Dentro da própria fase, com a câmera do jogo e os personagens que já estão lá. | Em quadros desenhados à parte, como a abertura. | A. A criança vê a cena acontecer no lugar onde está, e não é preciso desenhar 25 quadros. |
| Voz dos vilões | Só o Bipe fala e conta o que os outros disseram. | O Rei Magma e o Ferrugem ganham falas próprias. | A. Segue a narração já aprovada e mantém uma voz só para gravar. |

## Chefões sem fase: onde entrariam

Nove chefões estão prontos no código e ainda não aparecem em nenhuma fase. Cada um caberia no fim de uma fase que já existe, com uma arena acrescentada. Com eles a história teria 14 chefões. As falas das fases já funcionam sem eles; a fala abaixo entra só se o chefão for criado. A coluna de prioridade diz quais mais ajudam a história.

| Chefão | Código | Fase | Motivo na história | Fala antes da luta | Prioridade |
|---|---|---|---|---|---|
| Rei Geleca | `boss_slime` | 5 `pantano-1` | Primeiro chefão, fácil, fecha o capítulo 1. | “Uma geleca gigante de coroa! Quando ela pular e cair tonta, pule nela.” | Alta |
| Rei Sapo-Robô | `boss_frog` | 11 `pantano-3` | Guarda o esconderijo da Turma do Capuz. | “O guarda do esconderijo é um sapo de lata de coroa! Saia do alvo no chão e ataque quando ele ficar tonto.” | Alta |
| Rainha Minhoca | `boss_worm` | 16 `deserto-3` | Mora embaixo da pirâmide e engoliu as engrenagens. | “A areia está tremendo! É a Rainha Minhoca. Saia do anel, e pegue ela quando sair cansada.” | Alta |
| Rei Águia | `boss_eagle` | 26 `nuvens-2` | Dono do andar mais alto das nuvens. | “O Rei Águia manda neste céu! Quando ele mergulhar e prender o bico no chão, é a sua vez.” | Média |
| Irmãos Concha | `boss_duo` | 31 `lago-5` | Guardam o navio afundado. | “Dois irmãos de concha guardam o navio! Um luta e o outro descansa. Pegue o que ficar cansado.” | Média |
| Rainha Flor-Canhão | `boss_flower` | 36 `floresta-6` | A maior planta da Floresta Gigante. | “Uma flor gigante que cospe lama! Esconda atrás dos pilares e pule nela quando cansar.” | Média |
| Rei Tatu | `boss_armadillo` | 39 `deserto-4` | Dorme dentro da pirâmide grande. | “O Rei Tatu acordou! Enrolado, nada pega ele. Espere ele desenrolar cansado.” | Baixa |
| Rei Nuvem | `boss_storm` | 42 `nuvens-4` | É ele quem faz a tempestade do Rei Magma. | “O Rei Nuvem faz a tempestade! Saia dos alvos do raio e ataque quando ele descer sem fôlego.” | Alta |
| Robozão | `boss_robot` | 46 `deserto-5` | A máquina do Ferrugem, coração da fábrica. Vencê-la é o que faz o Ferrugem mudar de lado. | “O Ferrugem ligou o Robozão! A cada golpe cai uma peça dele. Continue até ele parar!” | Alta |

## Decisões

Decididas pelo Erick em 24/12/2026: ordem das fases (saída A), progresso salvo (saída A, guardando uma cópia do progresso e mantendo itens, roupas e álbum), chefões sem fase (os 9, começando pelos 5 de prioridade alta) e quem narra (saída A, só o Bipe). As outras três seguem a saída recomendada até ele dizer outra coisa.

| Decisão | Saída A | Saída B | Recomendada |
|---|---|---|---|
| Ordem das fases | Adotar a ordem nova deste documento. | Manter a ordem atual e reescrever as falas para ela. | A. Só com a ordem por regiões a história anda em linha reta; na ordem atual o jogador pula de bioma a cada fase sem motivo. |
| Progresso salvo | Recomeçar a história da fase 1 para todos os perfis. | Marcar como concluídas as fases já terminadas, pelo identificador, e deixar jogar a partir da primeira não terminada. | A. A história é nova e as primeiras fases são rápidas. B deixa buracos na narrativa. |
| Chefões sem fase | Criar os 5 de prioridade alta (Geleca, Sapo-Robô, Minhoca, Nuvem, Robozão). | Criar os 9. | A primeiro. Dá um chefão no fim dos capítulos 1, 2 e 3 e fecha a fábrica com luta. Os outros 4 entram depois. |
| Quem narra | Só o Bipe, em todas as falas. | Bipe narra e os vilões têm falas curtas próprias (Ferrugem, Grão-Capuz, Rei Magma). | A agora. Uma voz só é mais simples de gravar e de entender. B fica como melhoria. |
| Voz do Bipe | Manter a voz atual do Mac (Luciana) com um efeito leve de robô. | Trocar por uma voz neural infantil ou de desenho. | A para testar a história logo; B quando as falas estiverem aprovadas, para não gravar duas vezes. |
| Cenas entre capítulos | Usar os quadros que já existem (`crash`, `repair`, `liftoff`, `cruise`, `party`) com a fala por cima. | Criar um quadro novo por capítulo (mapa com o caminho andando). | A agora. B é a melhoria que mais ajuda a criança a ver o caminho, e pode usar a linha do tempo do storyboard. |
| Historinha 2 | Manter as três voltas Lua, Planeta Vermelho, Doces. | Agrupar por planeta (3 luas, 3 martes, 3 doces). | A. Evita três fases iguais seguidas, e as voltas têm motivo na história (tanque pequeno). |
