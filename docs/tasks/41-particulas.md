# Cartão 41: partículas de ambiente e de ação

## Arquivos (só estes)

- `Assets/Bento/Core/Fx/Ambient.cs`, `Core/Fx/Dust.cs`, `Core/Fx/Sparkle.cs` (novos), `Core/Fx/FxDirector.cs` (acréscimos), `Assets/Bento/Mechanics/Night/Campfire.cs` (só acrescentar as faíscas), testes em `Tests/PlayMode/Fx/AmbientPlayTests.cs`.

## O que faz

Tudo com `ParticleSystem` criado por código, sem textura baixada (quadradinhos e losangos coloridos combinam com o estilo). Use um material simples sem iluminação; se `Art` não tiver um, crie o material no próprio arquivo com um shader embutido do Unity que exista no Built-in RP e confirme na foto que não saiu rosa.

- Ambiente por tema, numa caixa que segue a câmera (`Ambient.Create(game, parent)`, `SetTheme(string)`): `forest` folhas caindo devagar e pólen; `cave` poeira brilhante subindo; `lake` brilhos sobre a água; `mountain` neve caindo; `night` vaga-lumes que piscam. No máximo 120 partículas vivas.
- Ação (ligado no `FxDirector` aos eventos que já existem em `GameEvents.cs`): poeira ao aterrissar; anel de poeira na barrigada (`ActionMove` `pound`); rastro curto na arrancada (`dash`); estrelinhas ao pegar item escondido (`SecretFound`) e ao capturar vilão (`VillainCaptured`). Se faltar evento para algum, não invente: diga no relatório.
- Fogueira: faíscas subindo quando acesa.
- O `FxDirector` precisa saber o tema da fase: exponha `FxDirector.SetTheme(string)` (que repassa a `Ambient`) e diga no relatório que o app precisa chamar.


## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs que você abre com a ferramenta de leitura de arquivo. Fotografe ANTES de mudar qualquer coisa (para comparar) e DEPOIS, em pelo menos `floresta-1`, `floresta-4` (noite), `caverna-1`, `lago-1` e `montanha-1`. Olhe as fotos de verdade e ajuste até ficar bom: nada estourado de claro, nada preto, a criança e os objetos continuam fáceis de ver. O jogo roda num iPad: nada de efeito caro (sem render textures extras, sem laços longos no shader, sem mais de uma passada extra por objeto).

Regras: leia `CLAUDE.md`. Para este cartão vale uma exceção à regra 9: você pode criar e editar os arquivos em `Assets/VrBento/Resources/Shaders/` listados acima. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
