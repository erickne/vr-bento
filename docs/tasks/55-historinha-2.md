# Cartão 55: Historinha 2, "Viagem ao espaço" (leva 10, parte 2)

Uma segunda historinha, escolhida na abertura, com três mundos: **Lua** (gravidade baixa), **Planeta Vermelho** (mochila a jato) e **Planeta dos Doces** (chão que gruda e chão que quica). Enredo simples, sem texto para a criança: a nave do Bipe já foi consertada na primeira historinha e agora viaja; em cada mundo a criança junta o que a nave precisa para o próximo salto (cristais de energia na Lua, pedras de fogo no Planeta Vermelho, doces mágicos no Planeta dos Doces) e volta à nave.

**Regra de ouro (é o teste desta leva): nenhum arquivo de `Assets/Bento/Core/` nem de `Assets/Bento/App/` pode mudar.** Só entram: a pasta `Assets/Bento/Resources/Stories/espaco/`, classes novas em `Assets/Bento/Mechanics/Space/`, roteiros em `tools/levels/`, testes e docs. Se algo for impossível sem tocar no motor, **não toque**: pare aquele ponto, faça o resto e diga no relatório exatamente o que faltou no motor e por quê.

Leia antes: `CLAUDE.md`, `docs/pacotes.md` (como um pacote entra), `docs/level-design.md`, `tools/levels/levelkit.py` e um roteiro curto recente (`tools/levels/deserto_1.py`), `Assets/Bento/Mechanics/Biomes/` (modelo de mecânicas de zona), e o pacote de exemplo em `Assets/Bento/Tests/PlayMode/Pacotes/Resources/Stories/pacote-teste/`.

## O que fazer

1. **Pacote** `Resources/Stories/espaco/`: `story.json` (`listed: true`, `order: 2`, ícone e cor próprios, 9 fases na ordem `lua-1, marte-1, doces-1, lua-2, marte-2, doces-2, lua-3, marte-3, doces-3`, para alternar lugares), `themes.json` com três temas:
   - `moon`: chão cinza claro, céu preto com estrelas, crateras e pedras, sem nuvens, som e música calmos de noite;
   - `mars`: chão vermelho-alaranjado, céu rosado empoeirado, pedras altas e meteoros, partículas de areia;
   - `candy`: chão rosa e creme, céu lilás claro, cogumelos e árvores coloridas como pirulitos (use peças que existem), partículas de brilho, música animada.
   Use só nomes de peças, partículas, sons e músicas que existem (lista em `docs/pacotes.md`). O chão e o cenário pequeno precisam ficar calmos: o dono reclamou de "muitos itens pequenos e brilhosos confundindo a visão"; ponha poucos enfeites pequenos.
2. **Personagem novo** em `story.json` (`characters`): uma astronauta-robô de cores bem diferentes do azul atual (por exemplo macacão laranja, mochila branca, visor verde-água, cabeça `tall`), mais dois para os outros perfis.
3. **Mecânicas** em `Mechanics/Space/` (um `SpaceMechanics : IMechanicPack` com `[Preserve]`), todas pequenas e no estilo das de `Biomes/`:
   - `lowgravity`: zona (raio ou retângulo, veja como `mud`/`ice` definem área) onde vale `RequestGravity(0.3)`. Para a fase inteira da Lua, uma zona grande só.
   - `jetpack`: item que se pega (some do chão, fica com a criança até o fim da fase) e, enquanto ela tem, pede `RequestThrust` todo quadro; mostre um sinal visível simples (chama pequena nas costas enquanto o botão está segurado) sem mexer em `PlayerAvatar`.
   - `fuelpad`: plataforma que recarrega o jato; o jato tem um tanque curto (uns 2 s de empuxo) que só enche de novo pisando no chão por 0,5 s ou num `fuelpad` na hora, para o voo ser um pulo longo e não voo livre.
   - `sticky`: chão que gruda (anda devagar e o pulo sai baixo; use `RequestTerrain`).
   - `bouncy`: chão de gelatina que quica sozinho ao pousar (altura fixa por parâmetro, 3 a 6 m), diferente da mola e da nuvem-trampolim só no visual e em quicar sempre.
   - `collect` dos três tesouros: reaproveite a peça de coletar existente com `kind` novo se ela aceitar (`crystal`, `firestone`, `candy`); só crie classe nova se precisar de visual próprio, e nesse caso em `Mechanics/Space/`.
   Cada mecânica com teste PlayMode próprio (o que ela pede ao jogador e quando).
4. **Fases** (9, roteiros `tools/levels/lua_1.py` etc.): confira primeiro como `levelkit.py` escolhe a pasta de saída; se ele só grava em `nave-do-bipe`, acrescente um parâmetro de historinha sem mudar o comportamento atual. Siga as regras das fases curtas: 5 a 7 missões, 4 a 6 minutos, mapa 60 colunas (o teste de conteúdo exige), um `checkpoint` por trecho, dois `heart`, formato de percurso diferente entre as três fases do mesmo mundo, sem dois trechos seguidos do mesmo tipo e sem duas missões seguidas com a mesma meta. A fase 1 de cada mundo apresenta a mecânica do mundo sozinha, em lugar seguro, e é a mais fácil; a 3 é a mais difícil. Use também peças que já existem (bichos para capturar, cercado, botão e ponte, tirolesa, vilões alienígenas) para variar. Na Lua, aproveite a gravidade: vãos e degraus que só se vencem com o pulo lunar, mas **sempre** com um caminho que o teste de alcance entende (veja abaixo).
5. **Testes**: `ContentLevelsTests` e `ReachabilityTests` (em `Tests/EditMode/Content/`) hoje olham a historinha `nave-do-bipe`. Faça os dois cobrirem também `espaco` (parametrize por historinha em vez de copiar). O teste de alcance não conhece gravidade baixa nem jato: ensine a ele o mínimo (por exemplo, dentro de zona `lowgravity` o pulo alcança mais células de altura e de vão; com `jetpack` pego, idem) ou desenhe as fases com caminho alternativo que ele já entende. Diga no relatório qual dos dois fez. Acrescente um teste que prova a regra de ouro de forma prática: a historinha `espaco` aparece no catálogo, abre a primeira fase, usa o tema `moon` e o personagem novo.
6. **Fotos**: `tools/shot.sh` precisa conseguir abrir uma fase de `espaco` (veja como ele recebe a fase; se só abre `nave-do-bipe`, acrescente um argumento de historinha no script e no teste que ele usa, que ficam fora de `Core/` e `App/`... se o caminho passar por `App/`, não mexa e relate). Fotografe `lua-1`, `marte-1` e `doces-1` e olhe: os três lugares têm de ser bem diferentes entre si e dos dez que já existem, e legíveis.

## Como terminar

- `tools/check.sh` com `CHECK OK`; `tools/test.sh` (todos) com `TEST OK` (hoje: 195 de lógica e 313 de jogo; nenhum pode ser apagado ou afrouxado).
- Prove a regra de ouro: `git diff --stat feat/rebuild -- Assets/Bento/Core Assets/Bento/App` tem de sair vazio; cole a saída (vazia) no relatório.
- Commits pequenos são bem-vindos; o último: `feat(espaco): Historinha 2 com Lua, Planeta Vermelho e Planeta dos Doces`. Sem push.

Relatório curto: por mundo, as fases (formato, trechos, missões); as mecânicas e como o jato ficou; o que viu nas fotos; últimas linhas dos testes; a saída do diff da regra de ouro; tudo que não conseguiu conferir (você não joga: diga o que só dá para sentir jogando) e tudo que faltou no motor.
