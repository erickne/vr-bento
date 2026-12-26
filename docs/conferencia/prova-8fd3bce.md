# Prova: a conferência reprova a versão 8fd3bce (instalada às 16h10 de 26/12)

Os três defeitos que o Erick achou, e quem os pega. Rodadas feitas em 26/12 com `tools/conferir.sh`.

| Defeito | Quem pega | Resultado em 8fd3bce |
|---|---|---|
| Corrida (e relógio) na primeira fase | regra `primeira-fase-sem-especial-nem-relogio` (sem Unity) | FALHA: floresta-1 tem missão especial race, relógio (time=) e a missão 'andar' pede race:trilha |
| Missão sem voz | regra `voz-antes-da-missao` (sem Unity) e robô (voz tocada durante a cena) | FALHA: nenhum áudio missao-<tipo>-1 para race, chase, escape, defend, targets, rescue; o código não toca fala; no jogo nenhuma fala missao-* tocou nas cenas de 8,1 s |
| Seta atravessando o robô com a câmera atrás | robô: sobreposição da seta na tela com o robô nas 8 direções | FALHA em `seta-frente` (seta atrás do robô, 100% sobre ele, iPad e iPhone); as outras 7 direções passam |

## Regras fixas sobre o commit 8fd3bce (`tools/conferir.sh --ref 8fd3bce --sem-robo`, 37 s, 0 chamadas de modelo)
```
FALHA     voz-antes-da-missao                      MechanicIntro não toca a fala da missão (nenhum "missao-<tipo>-N" no código); nave-do-bipe: missão 'race' (fases floresta-1,pantano-1) sem áudio missao-race-1.mp3; nave-do-bi
FALHA     primeira-fase-sem-especial-nem-relogio   nave-do-bipe/floresta-1 tem missão especial: race; nave-do-bipe/floresta-1 tem relógio (time=); nave-do-bipe/floresta-1 missão 'andar' pede race:trilha
OK        um-tipo-novo-por-fase                    
OK        troca-de-tela-muda                       
OK        pulo-no-A                                
OK        oculos-nunca-abre-sozinho                
OK        agua-mata                                
OK        save-antigo-valido                       
OK        id-do-app                                
OK        sem-chiado                               521 áudios medidos; 
SEM-MEDIDA objeto-solido-tem-colisao                medido pelo robô (etapa 3)
```

## Robô na pasta de trabalho (8fd3bce mais as ferramentas), fase pantano-1, iPad e iPhone
```
FALHA ipad voz voz-da-missao-race@pantano-1: NENHUMA fala missao-* tocou durante a cena (cena durou 8.1 s)
FALHA ipad seta seta-frente@pantano-1: atrás do robô=True sobreposição=1.00
FALHA iphone voz voz-da-missao-race@pantano-1: NENHUMA fala missao-* tocou durante a cena (cena durou 8.1 s)
FALHA iphone seta seta-frente@pantano-1: atrás do robô=True sobreposição=1.00
```

Quadros lentos, erros e sons tocados desta rodada: `robo-registro.txt` (0 erros do jogo; 11 quadros acima de 0,1 s, pior 1,17 s).

## Revisor (Haiku; Sonnet só no que ficou em dúvida)
Rodada de teste sobre as folhas: 2 chamadas (1 Haiku, 1 Sonnet), cerca de 1 minuto. Reprovou os mesmos defeitos pela imagem (missão sem voz, seta na altura errada) e achou por conta própria um extra (cena de vitória com a câmera colada num tronco e o robô fora do quadro).

## Tempo
Regras: 37 s. Robô: cerca de 2 min por fase em duas telas, sem contar a fila do Unity (na rodada com fila foram 33 min). Revisor: cerca de 1 min. Sem fila, uma conferência de 1 a 2 fases leva uns 5 minutos.
