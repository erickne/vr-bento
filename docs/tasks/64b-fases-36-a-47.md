# Cartão 64B: fases novas 36 a 47 da Nave do Bipe

As 35 fases atuais ficam como estão (o dono joga com progresso salvo: não mude id, ordem nem missões delas). Este cartão acrescenta 12 fases novas no fim de `Resources/Stories/nave-do-bipe/story.json`, em mapas maiores, usando o que entrou nos cartões 60 a 71 e quase não aparece ainda: inimigos da segunda leva, os 40 desafios de travessia (`Mechanics/Challenges`), construções grandes e cavernas (`Mechanics/Castle`), zonas com clima e música próprios, itens e armas, `pickpocket`, e os chefes novos.

Leia `docs/level-design.md`, `docs/guia-de-criacao.md`, `docs/tasks/64a-fases-1-a-35.md`, os scripts em `tools/levels/` (as fases são geradas por eles: `kit64a.py`, `fases_b.py`) e confira no código o nome e os argumentos de cada peça antes de usar.

## O que fazer
1. Doze fases, ids novos seguindo o padrão (`floresta-6`, `caverna-6`, ...), dois ou três biomas por mundo para não cansar, cada uma com tema, clima e desafio principal diferentes da anterior. Mapa maior que os atuais (até onde o limite de 250 peças e o desempenho deixarem), com altura, parkour, travessias e um lugar grande para explorar por fase.
2. Chefe em arena a cada três ou quatro fases, com chefes que ainda não apareceram nas fases 30 e 34; a última fase fecha com o chefe mais difícil.
3. Dificuldade para uma criança de 6 anos que já passou de 25 fases: mais exigente que as atuais, mas todo perigo tem aviso, todo trecho de queda tem checkpoint antes, e o caminho principal nunca depende de um item opcional.
4. Sem texto. Missões no formato das atuais, com barra de progresso.
5. O final da historinha (cartão de encerramento) deve continuar tocando depois da última fase, agora a 47.

## Limites
Só `Resources/Stories/nave-do-bipe/` (fases novas e `story.json`, acrescentando no fim), `tools/levels/`, testes de conteúdo e documentação. Não mude peças: se alguma se comportar mal, escreva no relatório.

## Como terminar
Não rode `tools/test.sh`; só `tools/check.sh` e os seus verificadores offline (buraco, degrau, nomes registrados, alcance). Fotos em uma ou duas rodadas, folha em `docs/img/fases/sheet-fases-c.jpg`. Commits de quatro em quatro fases, para dar para juntar em partes. Sem push. Relatório curto: tabela das fases e o que não foi conferido.
