# Estado da frente 128 (cenas, vozes, instalação) — 26/12/2026 19h45

Onde parei: **c549abc instalado** no iPad e iPhone às 19h42 (liberação do Erick, com 5 itens do revisor em aberto). Ramo local `feat/rebuild`; GitHub `main` e `feat/rebuild` estavam em 76419af (push posterior precisa de liberação do Erick; foi negado pelo classificador antes).

## Como instalo
1. `tools/conferir.sh` completo (robô 10 fases + revisor; uns 14 min) no commit final; `--verificar` confere se já foi APROVADO. Só instalo com APROVADO ou com liberação do Erick, em palavras, anexada pelo servidor.
2. `/private/tmp/claude-501/s/229449644801/scratchpad/install2.sh` (cópia do save em `.backups/ipad-AAAAMMDD-HHMM`, build iOS, xcodebuild, instala iPad e iPhone, sem push). Depois comparo cópia contra `devicectl copy from` por perfil (fase, concluídas, porcas, engrenagens, álbum).
3. Unity só pelo `unity-slot.sh` (já corrigido o pgrep; cópia `.orig`). Nunca apagar locks na mão.

## Próxima leva (ordem pedida pelo coordenador)
- card/missoes-v2 e960218; fed7419 (ramo claude/project-thread-sjpgo2: progresso e controles, pode conflitar em WorldMap.cs); mini games card/minigames e909a58 (jogar uma fase até eles antes); depois velocidade de andar e boca animada (card/boca).
- Meu: vulcao-1, cena de conclusão depois das bandeiras com a câmera colada na parede laranja da fábrica (arrumar com a regra geral de enquadramento em `StoryFilm.Aim`/`DataFilm`).
- Vídeos finais (final-nave, final-espaco, cena-turma-toda) regenerar com `capturas-128/run.sh` + `video.sh` e copiar para a pasta do projeto.

## Feito nesta frente (resumo)
Seta do alvo acima da cabeça (GoalGuide.OverHead); splash removida e launch screen de cor lisa; enquadramento geral (StoryFilm); perfil novo começa do zero (Inventory.Clear, Play); ponto por fase (SaveData.levelPoints, SaveService.Remember); tutorial não abre em perfil com fases concluídas; passagens 26-27 e espaco-06-07; testes em `Tests/PlayMode/Finais128/Perfis128PlayTests.cs` (env BENTO_PERFIS_SAVE=save real).
