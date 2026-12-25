# Gráfico novo (cartão 90): proposta, simulação e o que já está ligado

Este documento explica o que estava fraco no visual do jogo, o que mudou, quanto custa e quais são as escolhas daqui para a frente. O visual novo já está ligado por padrão, como você pediu. Existe uma chave para voltar ao visual antigo e o jogo desce a qualidade sozinho se o aparelho não aguentar.

## Recomendação

Ficar com o gráfico novo ligado (nível completo) no iPad e no iPhone, e com o nível leve no óculos. Não migrar para o URP agora. Depois de testar no iPad de verdade, o próximo passo que mais muda a cara do jogo é arredondar o terreno (as bordas quadradas do chão), que não coube neste cartão.

## O que estava fraco

1. A luz era chapada. Toda superfície recebia 74% de luz ambiente e só 40% de sol. Com isso a sombra e o lado iluminado ficavam quase iguais e nada parecia ter volume.
2. Nada "pousava" no chão. Casas, pedras e paredes não escureciam o chão em volta. Só o robô e os bichos tinham uma mancha de sombra.
3. Não havia nenhum acabamento de tela. Lava, cristal, fogo e moeda eram só cores fortes, sem brilho em volta. As cores saíam lavadas.
4. A água é um azul liso, com a espuma seguindo a borda quadrada de cada célula e sem reflexo do céu. Isto passou para o cartão 95 (veja abaixo).
5. O céu era um degradê simples com nuvens de borda dura.
6. O terreno é feito de quadrados com quinas vivas. Isto continua assim (veja "O que não coube").

## O que mudou

Tudo abaixo roda no motor atual (Built-in), sem pacote novo e sem arte de terceiros.

1. Luz com mais contraste. Menos luz ambiente e mais sol, sombra levemente fria e luz levemente quente. Vale para o chão, para as manchas de chão especial (areia movediça, lama, gelo) e para as peças.
2. Sombra de contato em tudo que é parado. Quando a fase abre, o jogo mede a altura de tudo que é sólido, visto de cima, e guarda num mapa pequeno. Com ele o chão escurece junto de paredes, casas e pedras, e o pé das paredes escurece nos cantos. Plataformas que andam, caixas e bichos ficam fora do mapa de propósito, para não deixarem sombra onde não estão mais. A medição leva cerca de meio segundo e é espalhada em vários quadros, sem engasgo.
3. Água: ficou de fora. Eu tinha feito uma primeira versão (margem clara, espuma seguindo a margem, céu refletido), mas o seu pedido novo de água virou o cartão 95, e para os dois trabalhos não brigarem a água deste cartão continua a de antes. O que eu deixei pronto para o cartão 95 usar: o mapa de altura (serve para achar a margem de verdade), as cores do céu e a direção do sol, todos no arquivo de luz compartilhado.
4. Céu. Bruma clara no horizonte, clarão largo em volta do sol e nuvens macias, com o lado do sol mais claro.
5. Folhas das árvores balançam devagar com o vento.
6. Acabamento de tela numa passada só: brilho em volta do que é emissivo (lava, cristal, fogo) e do que é muito claro, mais contraste, cores mais vivas, tom por tipo de fase (dia, entardecer, frio, noite, caverna) e cantos da tela levemente escuros.

O que eu considerei e cortei: efeitos que precisam da textura de profundidade (oclusão de tela, neblina por profundidade, desfoque de fundo). No motor atual isso obriga a desenhar a cena inteira uma segunda vez, e o ganho não paga esse custo no iPad. Contorno novo também ficou de fora, porque as peças já têm contorno.

## Simulação

Mesma câmera, mesmo quadro, à esquerda o visual antigo e à direita o novo.

![Lago 4](grafico/comparacao-lago-4.jpg)

![Floresta 1](grafico/comparacao-floresta-1.jpg)

![Caverna 4](grafico/comparacao-caverna-4.jpg)

![Vulcão 1](grafico/comparacao-vulcao-1.jpg)

![Gelo 1](grafico/comparacao-gelo-1.jpg)

Há também dois vídeos do robô andando no Lago 4, fora do repositório: um só com o visual novo e outro com os dois lado a lado.

Avaliação honesta do resultado: o salto é grande no vulcão (a lava passa a brilhar) e é visível em qualquer lugar com sol, sombra e parede. Na caverna quase nada muda, porque lá a luz antiga foi mantida de propósito e os cristais não são marcados como emissivos. No gelo a neve ao sol ficou quase branca e perdeu o tom azulado, o que eu considero um ponto a ajustar. Em chão aberto de dia, como a areia do lago, a mudança é de cor e contraste e é mais discreta. O que ainda denuncia o jogo como "quadrado" é a forma do terreno e a água, que este cartão não mexeu.

## Custo

Medido neste Mac (M1), em 1600x900 com suavização de borda 4x, média de 30 quadros, duas câmeras por fase. O tempo inclui a placa de vídeo terminar o quadro. A variação entre medidas iguais é de mais ou menos 1,5 ms, então diferenças menores que isso não significam nada.

| Fase | Antigo | Leve | Médio | Completo |
|---|---|---|---|---|
| floresta-1 | 9,9 e 11,9 ms | 10,0 e 12,1 ms | 10,5 e 12,6 ms | 11,0 e 13,2 ms |
| lago-4 | 6,9 e 7,6 ms | 6,7 e 7,5 ms | 6,8 e 7,7 ms | 8,1 e 8,3 ms |
| caverna-4 | 9,8 e 9,1 ms | 10,9 e 9,3 ms | 11,0 e 10,5 ms | 11,7 e 10,7 ms |
| vulcao-1 | 7,4 e 8,0 ms | 7,7 e 8,6 ms | 7,6 e 8,6 ms | 8,5 e 9,7 ms |
| gelo-1 | 8,3 e 10,8 ms | 8,7 e 11,2 ms | 8,9 e 11,4 ms | 9,7 e 12,2 ms |

Leitura: no Mac o nível completo custa entre 1 e 2 ms a mais por quadro, o médio cerca de 1 ms e o leve fica dentro do ruído da medida. O orçamento para 60 quadros por segundo é 16,7 ms.

Peças, triângulos e chamadas de desenho da cena não mudam, porque o visual novo não cria nenhum objeto na fase. A referência medida no motor atual é: floresta-1 com 1020 chamadas de desenho, 610 trocas de material e 508 mil triângulos; lago-4 com 617 chamadas e 362 trocas. O nível completo soma 10 passadas de tela pequenas (a maior tem meia tela) e o médio soma 1. Não consegui ler as chamadas de desenho de dentro do teste com confiança (o contador do editor devolvia sempre o mesmo valor), então não apresento esses números por nível.

Estimativa para o iPad, não medida: num iPad antigo (chip A10 ou A12) o acabamento de tela deve custar entre 2 e 4 ms por quadro, porque a tela tem muito mais pontos que a do teste. A leitura do mapa de altura deve custar menos de 1 ms. É por isso que existe a queda automática. No óculos (duas vistas no iPhone) o nível é o leve, sem acabamento de tela, e a estimativa é de menos de 1 ms a mais.

## Níveis de qualidade

| Nível | O que tem | Onde é usado |
|---|---|---|
| Completo | Tudo | Padrão no iPad e no iPhone |
| Médio | Tudo menos o brilho em volta das luzes | Primeira queda |
| Leve | Luz, sombra de contato, céu e folhas. Sem acabamento de tela | Segunda queda, e teto no óculos |
| Antigo | O visual de antes, ponto por ponto | Última queda, ou pela chave |

Queda automática: se o jogo passar 4 segundos seguidos abaixo de cerca de 38 quadros por segundo, desce um nível. Os 3 primeiros segundos de cada fase não contam. Ele não sobe de volta sozinho na mesma sessão, para não ficar oscilando. Ao abrir o jogo de novo, começa no completo.

A chave: `Grafico.Tier = Grafico.Level.Off` no código volta ao visual antigo na hora, também no meio da fase. A variável de ambiente `BENTO_GRAFICO` (0 a 3) fixa o nível em testes e fotos. Ainda não há um botão para isso na tela de ajustes.

O acabamento de tela fica desligado no óculos por dois motivos: custa em dobro (duas vistas) e eu não verifiquei como ele se comporta com a lente do Cardboard.

## Veredito sobre o URP

Ficar no motor atual. Testei o URP numa cópia descartável do projeto, com as fases floresta-1 e lago-4 rodando de verdade.

1. A imagem fica igual. O URP sozinho não deixa nada mais bonito, porque os materiais do jogo são escritos à mão e teriam de ser reescritos para dar o mesmo resultado.
2. O desempenho fica parecido. Na floresta-1 o motor atual levou de 10,2 a 12,0 ms e o URP de 8,9 a 10,1 ms. No lago-4 o motor atual levou 7,3 ms e o URP de 7,2 a 9,1 ms. O acabamento de tela do próprio URP custou mais que o meu e quase não mostrou brilho.
3. O risco é alto. O plugin do Cardboard só funciona desenhando cada olho em separado e não tem suporte declarado ao URP. Migrar levaria de 6 a 9 dias de trabalho de agente para chegar na mesma imagem de hoje.

O motor atual está marcado como obsoleto pela Unity, mas continua suportado na versão que o jogo usa. Vale reavaliar só se o Cardboard ganhar suporte ao URP.

## Para valer nas 56 fases

Já vale. Nada é feito fase a fase: o mapa de altura é medido quando qualquer fase abre e o tom de tela vem do tipo de fase. O que falta é olhar. Eu fotografei 5 fases de 5 temas (floresta, lago, caverna, vulcão, gelo). Deserto, montanha, nuvens e a nave não foram fotografados neste cartão. O limiar do brilho sobe sozinho em chão claro (neve, areia, nuvem) para a fase não virar um clarão, mas isso precisa ser conferido com os olhos.

## Riscos

1. iPad antigo. O custo lá é estimativa. Se ficar lento, a queda automática resolve, mas a criança verá o visual mudar uma vez no meio da fase.
2. Chão muito claro. No gelo a neve ao sol ficou quase branca. Nuvens e deserto, que não foram vistos, podem ter o mesmo problema.
3. Fases muito grandes. O mapa de altura tem no máximo 384 pontos de lado. Numa fase com mais de 125 m de lado a sombra de contato fica mais borrada.
4. Coisas paradas que começam a se mexer depois do primeiro meio segundo deixam a sombra de contato no lugar antigo. Não encontrei um caso assim nas fases que olhei.
5. As partículas do ar (folhas, vaga-lumes) agora brilham um pouco. Em vaga-lume fica bom, em folha pode parecer estranho.

## O que não coube

0. A água nova, que é o cartão 95.
1. Arredondar o terreno (as quinas dos quadrados de chão). É a mudança de forma que falta, e é a que mais mexeria na cara do jogo.
2. Medir no iPad e no iPhone de verdade.
3. Um botão na tela de ajustes para escolher o nível.
4. Fotografar as outras fases e temas.

## Escolhas

1. Recomendada: manter o gráfico novo ligado, testar no iPad e, se estiver fluido, abrir um cartão para arredondar o terreno.
2. Manter o gráfico novo, mas começar no nível médio (sem o brilho em volta das luzes) até medir no iPad. Perde a parte mais vistosa no vulcão e na caverna e ganha folga de desempenho.
3. Voltar ao visual antigo como padrão e deixar o novo só pela chave. É uma linha de código, e faz sentido só se o teste no iPad for ruim mesmo no nível leve.
