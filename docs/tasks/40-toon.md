# Cartão 40: aparência de desenho com contorno

O pai acha o visual "poligonal demais". Dê a todos os objetos a mesma cara de desenho animado: luz em faixas suaves, brilho de borda e um contorno escuro fino.

## Arquivos (só estes)

- `Assets/VrBento/Resources/Shaders/LowPoly.shader`, `Assets/VrBento/Resources/Shaders/BentoLight.cginc` (só acrescentar funções; não mude as que existem, outros cartões usam), `Assets/Bento/Core/Art/Art.cs` (só se precisar de um parâmetro novo de material; outro cartão também acrescenta coisas nesse arquivo, então mexa o mínimo e em um bloco só), testes em `Tests/PlayMode/Look/ToonPlayTests.cs`.

## O que faz

- Luz em 2 ou 3 faixas com transição macia (não degrau duro), mantendo sombras recebidas e o escuro e as luzes do tema noite (`BentoShade`, `BentoGlow`).
- Brilho de borda (rim) discreto, para personagens e bichos se destacarem do chão.
- Contorno: casca invertida numa passada extra, espessura parecida na tela de perto e de longe, cor escura puxada da cor do objeto (não preto puro), desligável por material (`_Outline` 0 ou 1). Ligado em personagens, bichos, vilões, coletáveis e peças; desligado no chão, na água e em partículas. Descubra como `Art.Paint` e `Art.Model` criam materiais e escolha o jeito mais simples de ligar nos certos. Malhas de quinas duras abrem frestas na casca: trate (por exemplo, casca a partir da posição normalizada em relação ao centro, ou normais suavizadas) ou diga no relatório onde ficou feio.
- O objetivo é o conjunto parecer intencional, de brinquedo, e não inacabado.


## Como conferir o visual

Você não vê o jogo rodando, mas pode fotografar: `tools/shot.sh <fase> <pasta>` (por exemplo `tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/<seu-cartão>`) gera PNGs que você abre com a ferramenta de leitura de arquivo. Fotografe ANTES de mudar qualquer coisa (para comparar) e DEPOIS, em pelo menos `floresta-1`, `floresta-4` (noite), `caverna-1`, `lago-1` e `montanha-1`. Olhe as fotos de verdade e ajuste até ficar bom: nada estourado de claro, nada preto, a criança e os objetos continuam fáceis de ver. O jogo roda num iPad: nada de efeito caro (sem render textures extras, sem laços longos no shader, sem mais de uma passada extra por objeto).

Regras: leia `CLAUDE.md`. Para este cartão vale uma exceção à regra 9: você pode criar e editar os arquivos em `Assets/VrBento/Resources/Shaders/` listados acima. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`. Relatório curto: o que mudou, as últimas linhas do teste, o que você viu nas fotos (inclusive o que não ficou bom) e o que não conseguiu conferir.
