# Cartão 70: estilo único (material, luz, formas arredondadas) e fase de amostra

Pedido do dono em 24/12: "A qualidade gráfica dos elementos ainda está ruim. Como podemos melhorar." O plano está no documento do projeto, seção "Plano de melhoria gráfica": este cartão é as etapas G1 e G2 e a fase de amostra que ele vai aprovar.

Diagnóstico: quase tudo é primitivo do Unity (cubo, esfera, cilindro, cone) com cantos vivos; cor chapada com o mesmo acabamento para tudo; um sol só, sem luz de preenchimento nem ambiente por tema, sem sombra de contato; cada leva com paleta e proporção próprias.

Estilo alvo, "brinquedo de plástico e massinha": formas gordinhas de cantos arredondados; paleta curta por bioma (cinco cores e uma de destaque); perigo sempre vermelho/laranja, o que dá para mexer sempre amarelo, coletável dourado; material único com degradê de cima para baixo, borda clara e sombra de contato; contorno escuro fino só em personagens, inimigos e objetos de mexer.

Leia antes: `CLAUDE.md`, `Core/Art/Art.cs` (`Art.Paint`, `Art.Part`, `Art.Cone`), os shaders e materiais que o projeto já usa (procure o toon/contorno, o chão com relevo, a névoa `_VrFog*` e `Core/Look/LookSetup.cs`), `Core/Look/` e os temas (`BuiltinThemes`), `Core/Fx/BlobShadow`, `Core/Platform/GogglesDisplay.cs` (qualidade nos óculos), e as folhas em `docs/img/`.

## O que fazer
1. **G1, material único.** Um shader (Built-in RP, compatível com iOS, instancing e os óculos em estéreo de passada dupla ou única conforme o projeto usa) para tudo que `Art.Paint` pinta: luz em faixas suaves, degradê vertical no espaço do objeto, borda clara (rim), cor de ambiente e de sombra vindas do tema, névoa do projeto respeitada. Sem mudar a assinatura de `Art.Paint` (acrescente sobrecargas se precisar: acabamento "fosco", "brilhante", "metal", "emissivo"). Materiais em cache, uma instância por cor/acabamento.
2. **G1, luz por tema.** Sol, luz de preenchimento, cor de ambiente e de sombra por tema em `Core/Look`, com sombras suaves; e sombra de contato barata sob as peças grandes (reaproveite `BlobShadow` se servir).
3. **G2, formas arredondadas.** Malhas geradas por código e em cache (caixa chanfrada, cilindro e cone de bordas suaves, cápsula, meia-esfera) usadas por `Art.Part`/`Art.Cone` no lugar dos primitivos crus, mantendo tamanho, posição e **os colisores como estão** (nenhuma fase pode mudar de traçado, nenhum teste de alcance pode mudar). O chanfro é proporcional ao tamanho, com teto, e peças minúsculas ou muito longe ficam baratas.
4. **Paleta.** Tabela única de cores por bioma e das três cores com significado fixo, exposta para as mecânicas usarem; não precisa converter todas as mecânicas agora, só as da fase de amostra e o que for trivial.
5. **Medição.** Um teste/ferramenta que conta batches, triângulos e tempo de quadro numa fase cheia no editor, antes e depois, e um registro no aparelho (reaproveite a nota de fps que já existe) para ser lido depois num iPad. Diga os números no relatório.
6. **Fase de amostra** `amostra-visual` na história `playground` (não entra na história do menino): uns dois minutos, com floresta, uma caverna, uma ponte, lava, uma casa, um bicho e um inimigo, só com peças que existem. Fotos antes e depois lado a lado em `docs/img/estilo/sheet-estilo.jpg`: a amostra, e floresta-1, caverna-1, vulcao-1 e gelo-1 (olhe e refaça até a diferença ser evidente e bonita; se uma mudança piorar algo, volte atrás).

## Limites
Outros agentes estão mexendo em `Art.Model` e `Art.Ground` e nos modelos de cenário (cartão 69), criando `Core/Art/Rig` e refazendo personagens (cartão 68), e em vilões, desafios, movimentos e fases. Fique em `Art.Paint`/`Art.Part`/`Art.Cone`, arquivos novos de malha, shader, paleta e luz, `Core/Look` (só luz e ambiente), e a fase de amostra. Não edite as fases da história `nave-do-bipe`. Nada de pós-processamento de tela cheia (brilho, névoa de tela, correção de cor): fica para depois da medição no iPad.

## Como terminar
`tools/check.sh` e `tools/test.sh` verdes (hoje 379 e 497; nenhum teste afrouxado); a folha; a documentação do estilo em `docs/estilo.md` (regras curtas para quem cria peça nova). Commit final `feat(estilo): material, luz e formas arredondadas, com fase de amostra`. Sem push. Relatório curto: o que mudou, números da medição, o que viu nas imagens, últimas linhas dos testes, o que ficou de fora ou não foi conferido (óculos e aparelho real não dá para conferir daqui: diga isso).
