# Cartão 63: castelos e construções grandes de vários andares

Pedido do dono: "Faça construções maiores também, como castelos com vários andares para explorar; nesse caso, mapas maiores."

Leia antes: `CLAUDE.md`, `Mechanics/Structures/` inteiro (`House.cs`, `Deck.cs`, `Ladder.cs`, `Tunnel.cs`, `StructureMechanics.cs`: como uma construção é montada, registrada e como a câmera lida com o interior), `Core/Camera/ThirdPersonCamera.cs` (como evita paredes), `Core/Level/LevelDef.cs`, `MechanicRegistry.cs`, os testes de alcance (`ReachabilityTests` e os ganchos que as estruturas usam), `docs/level-design.md`, `docs/guia-de-criacao.md`, `tools/levels/` (como as fases são geradas) e a fase `parquinho`.

## Limites
- "Atenção para não apagar os mapas que foram até agora pois ele já está jogando. Só corrija os erros." Nenhuma fase atual muda. As peças novas só serão usadas em fases novas, feitas depois por outro cartão. Só o `parquinho` de teste pode ganhar exemplos.
- Outro agente está agora mexendo em `House.cs` (telhado que some, robô que some no telhado), na tirolesa, nas pontes, no HUD, no toque/joystick e no motor do personagem; outros dois em `Mechanics/Biomes/` (e temas) e `Mechanics/Villains/`. **Não edite nenhum arquivo que já existe em `Mechanics/Structures/`, `Adventure/`, `Basics/`, `Biomes/`, `Villains/`, nem câmera, HUD, entrada ou motor.** Trabalhe em arquivos novos numa pasta nova `Mechanics/Castle/` (com o próprio arquivo de registro, no modelo de `StructureMechanics.cs`; a única linha que você pode acrescentar fora da pasta é a chamada desse registro onde os outros são chamados). Se precisar de algo desses arquivos, copie a ideia para o seu código ou pare e relate.
- Como o telhado/teto se comporta com a câmera de terceira pessoa é justamente o que o outro agente está corrigindo em `House.cs` (o dono achou estranho o telhado sumir de uma vez). No castelo, resolva do seu jeito dentro da sua pasta, com a mesma intenção: quem está dentro vê o andar em que está (o que fica entre a câmera e o robô esmaece suave, não some de estalo), e quem está no telhado ou nas muralhas continua vendo o robô. Deixe isso numa classe pequena e isolada para depois ser unificada.

## O que construir (peças registradas, com argumentos por `Params`)
Peças que se combinam numa grade simples, para uma fase montar castelos diferentes:
1. **Torre** de 2 a 5 andares (argumento), redonda ou quadrada, com escada em caracol ou escadas de mão por dentro, janelas, porta, ameias no topo e bandeira que balança. Cada andar é um piso de verdade onde se anda e onde cabem coletáveis, bichos e vilões.
2. **Muralha** com passarela em cima (andável, com ameias que seguram o robô), de comprimento por argumento, que liga torres.
3. **Portão** com grade que sobe (abre por sinal, como as portas atuais: veja como `signal:` é usado) e **ponte levadiça** sobre um fosso (abaixa por sinal).
4. **Salão** grande de dois andares com mezanino, colunas, escadaria larga e lustre; **masmorra** no subsolo (escada para baixo, corredores, celas com grade que abre); **pátio** interno.
5. **Passagem secreta**: parede falsa que abre ao encostar ou por alavanca, estante que gira; **sacada** e **telhado andável** com chaminé; **elevador** de plataforma entre andares (corda e contrapeso à vista).
6. Um **castelo pronto** (`castle` com `size=small|medium|large`) que monta um conjunto coerente dessas peças de uma vez, para quem faz fase não precisar montar tudo na mão; e as peças soltas para variar. Variações de material por argumento (pedra clara, pedra escura, madeira/forte, gelo, areia), sem duplicar classe, para servir a biomas diferentes.

Regras: tudo com `Art` (sem assets); colisores simples (caixas) e baratos; nada de vão em que o robô fique preso; todo andar alcançável e com volta (escada, elevador ou queda segura); alturas e larguras em constantes no topo; números de desempenho contidos (o alvo é iPad: junte malhas estáticas onde der, ou conte os objetos e diga o total no relatório). Os ganchos de alcance das estruturas atuais precisam valer para as novas, para os testes de fase conseguirem provar que tudo é alcançável.

## Como terminar
- Testes PlayMode: subir a torre até o topo andando/escalando; atravessar a muralha sem cair pelas ameias; portão e ponte levadiça abrem por sinal; elevador leva de um andar a outro; passagem secreta abre; o castelo pronto em cada tamanho monta sem erro e tem caminho do portão ao topo. EditMode para a lógica de montagem. `tools/check.sh` com `CHECK OK`, `tools/test.sh` com `TEST OK`; nenhum teste existente apagado ou afrouxado; `git diff --stat` nas fases vazio fora o `parquinho`.
- Imagens: teste temporário que monta cada peça e os três castelos e grava vistas de fora, de cima e de dentro de cada andar em terceira pessoa (veja como `Tests/PlayMode/App/AppSmokePlayTests.cs` grava `.ppm`). Olhe com olho crítico (parece um castelo que dá vontade de explorar? dá para ver o robô dentro?) e refaça o que estiver fraco. Monte `docs/img/castelos/sheet-castelos.jpg` (com `magick montage -font "/System/Library/Fonts/Supplemental/Arial Bold.ttf"`), faça commit dela e apague o teste temporário.
- Documente cada registro em `docs/guia-de-criacao.md` e `docs/level-design.md` (argumentos, tamanho ocupado, como ligar por sinal, onde pôr coletáveis).
- Commit final: `feat(castelo): torres, muralhas, portão, salão, masmorra e castelo pronto`. Sem push.

Relatório curto: registros e argumentos, o que viu nas imagens, últimas linhas dos testes, o que ficou de fora.
