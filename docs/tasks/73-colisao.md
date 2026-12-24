# Cartão 73: revisão completa de colisão das peças

O dono jogou a versão de 24/12 e relatou: telhado das casas atravessável, farol (`lighthouse`, `Mechanics/Castle`) em que ele "atravessou um degrau inteiro", escada atravessável. Ele pediu revisão completa de todos os elementos, não só desses.

## O que fazer
1. Escrever uma varredura automática (teste PlayMode em `Tests/PlayMode/Colisao/`) que constrói cada peça registrada que tem volume sólido (casas, `Mechanics/Castle` inteiro: castelo, farol, pirâmide, navio, vila na árvore, mina, fábrica, caverna, torres, portões, escadas, andares; pontes; plataformas; `Mechanics/Challenges`; elementos do cartão 60) com os argumentos padrão e as variações usadas nas fases, e confere:
   - toda superfície visível grande (parede, piso, degrau, telhado, corrimão) tem colisor do mesmo tamanho e lugar: lançar raios numa grade contra os `Renderer` e comparar com os colisores, listando onde há malha sem colisor ou colisor sem malha, com tolerância pequena;
   - nenhum colisor é fino a ponto de ser atravessado: espessura mínima que segure o robô na velocidade máxima (corrida, arrancada, mergulho, mochila a jato, queda) num passo de física;
   - toda escada e rampa pode ser subida pelo robô de verdade (motor real, não o falso): degrau dentro do limite de subida do `CharacterController`, sem vão, e o robô chega em cima andando e pulando;
   - telhado: ou é sólido e dá para andar em cima, ou some de forma coerente quando a criança entra; nunca atravessável pela lateral;
   - o robô real, andando e correndo contra cada parede e descendo/subindo cada escada, não atravessa nem fica preso.
2. Rodar a varredura (aqui pode e deve rodar o Unity: use só a sua classe de teste, com filtro, uma rodada por vez; a máquina só aguenta um Unity, trava em /private/tmp/bento-unity.lock, espere a vez) e corrigir todos os defeitos encontrados nas peças. Conferir também o motor do robô (`Core/Player`): detecção de colisão contínua ou passo limitado para velocidade alta, se for essa a causa de atravessar degrau.
3. Deixar a varredura como teste permanente: peça nova que falhar reprova.

## Limites
Não mude o desenho das fases nem a posição de peças nas fases, nem a aparência dos vilões. Pode mexer nas peças (`Mechanics/Castle`, `Mechanics/Challenges`, casas, pontes, elementos) e no motor do robô se a causa estiver lá, com cuidado para não mudar altura de pulo nem velocidade. Outro agente cuida de como os vilões respeitam paredes (cartão 74): não mexa em `Mechanics/Villains`.

## Como terminar
`tools/check.sh` a cada mudança. Rode só os seus testes (filtro), não a bateria inteira. Commits em etapas. Sem push. Relatório: quantos defeitos a varredura achou, em quais peças, quantos corrigidos, o que ficou, e a saída real da última rodada dos seus testes.
