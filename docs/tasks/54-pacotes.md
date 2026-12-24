# Cartão 54: o motor aceita uma historinha nova sem ser alterado (leva 10, parte 1)

Meta da leva 10: a "Historinha 2, a aventura no espaço" (Lua, Planeta Vermelho, Planeta dos Doces) precisa entrar no jogo **sem alterar nenhum arquivo de `Core/` nem de `App/`**, só acrescentando conteúdo (`Resources/Stories/<id>/`) e classes novas em `Mechanics/`. Hoje isso não é possível. Este cartão abre as portas; o cartão 55 fará a historinha.

Leia antes: `CLAUDE.md`, `App/GameApp.cs`, `Core/Level/LevelTheme.cs`, `Core/Scenery/ScenerySet.cs`, `Core/Art/Art.cs`, `Core/Fx/Ambient.cs`, `Core/Audio/Ambience.cs`, `Core/Audio/Music.cs`, `Core/Level/Border.cs`, `Core/Menu/TitleScreen.cs`, `Core/Menu/TitleStage.cs`, `Core/Menu/WorldMap.cs`, `Core/Player/*`, `Core/Cosmetics/*`, `Core/Save/*`.

## O que falta hoje (confira no código antes de mexer)

1. **Temas presos no código.** Os dez temas (`forest`, `cave`, `lake`, `mountain`, `night`, `desert`, `volcano`, `ice`, `swamp`, `clouds`) estão escritos em `switch`/tabelas dentro de sete arquivos do `Core`. Um tema novo exige editar todos.
2. **Historinha fixa.** `GameApp` tem `_story = "nave-do-bipe"`; não há como a criança escolher outra historinha.
3. **Mecânicas registradas à mão** em `GameApp.Awake` (`BasicMechanics.Register(...)`, ...). Um pacote novo de mecânicas exige editar `GameApp`.
4. **Personagens jogáveis fixos** (veja como `TitleScreen`/`TitleStage`/`PlayerAvatar` listam os robôs).
5. **Movimento**: não há como uma peça de fase mudar a gravidade do jogador nem dar empuxo contínuo para cima controlado pelo botão (mochila a jato). Veja o que `IPlayer.RequestTerrain` e `RequestRise` já oferecem e complete só o que faltar (por exemplo `RequestGravity(scale)` válido por um quadro, no mesmo estilo).

## O que fazer

1. **Registro de temas** (`Core/Level/ThemeRegistry.cs`, novo): um tema vira um objeto de dados (`ThemeDef`: cores de chão/parede/água, céu, luz, neblina, conjunto de cenário com pesos, partículas de ambiente, som ambiente, lista de músicas, tipo de borda). Os dez temas atuais passam a ser registrados por esse caminho (podem continuar definidos no `Core`, num arquivo `BuiltinThemes.cs`), e os sete arquivos passam a ler do registro em vez de `switch` por nome. Um tema desconhecido continua caindo no `forest`, como hoje.
   - Temas de pacote: carregue também de `Resources/Stories/<id>/themes.json` (lista de `ThemeDef` em JSON; cores em `#RRGGBB`), para que uma historinha traga temas sem código. As peças de cenário e partículas que um tema pode usar são as que já existem (referidas por nome); se o JSON citar uma que não existe, ignore-a e registre um aviso.
   - O visual dos dez temas atuais **não pode mudar**: os testes de aparência e as fotos antes/depois precisam bater.
2. **Descoberta de historinhas** (`Core/Level/StoryCatalog.cs`, novo, ou onde `LevelLoader` já lê): lista as pastas de `Resources/Stories/` que têm `story.json` com `"listed": true` (acrescente esse campo; `nave-do-bipe` vira `true`, `playground` fica fora). `story.json` ganha campos opcionais: `icon` (nome de ícone existente), `color`, `mechanics` (ver item 3), `characters` (ver item 4).
3. **Mecânicas por descoberta**: troque a lista manual em `GameApp.Awake` por descoberta automática de todas as classes que implementam uma interface nova e pequena (`IMechanicPack { void Register(MechanicRegistry r); }`) no assembly `Bento.Mechanics`, por reflexão, uma vez na partida. Converta os onze registradores atuais para essa interface sem mudar o que registram. Teste: o conjunto de tipos registrados depois da troca é idêntico ao de antes.
4. **Personagens extensíveis**: um registro (`Core/Player/CharacterRoster.cs`, novo) com os robôs atuais; uma historinha pode acrescentar personagens por dados em `story.json` (`characters`: id, cores do corpo/detalhe/visor, forma da cabeça entre as que existem, escala), sem código. A tela de abertura mostra os personagens da historinha escolhida.
5. **Escolha da historinha na abertura**: com uma só historinha listada, nada muda na tela. Com duas ou mais, a abertura mostra um seletor por imagem (ícone grande e cor de cada historinha, sem texto para a criança), e a escolha vale para o perfil e fica salva. O save já guarda `story`; confira que trocar de historinha não apaga o progresso da outra (progresso por historinha dentro do mesmo perfil).
6. **Movimento**: o que faltar para gravidade por zona e empuxo com botão segurado (item 5 da lista acima), com teste de lógica em EditMode.
7. **Prova**: um teste PlayMode que monta uma historinha de teste **só com arquivos** em `Assets/Bento/Tests/.../Resources/Stories/pacote-teste/` (um `story.json` listado, um `themes.json` com um tema novo, um personagem novo e uma fase mínima) e confirma que ela aparece no catálogo, abre, usa o tema novo (cor do chão esperada) e o personagem novo, sem nenhum tipo novo no `Core`.

## Regras

- É uma refatoração do motor: comportamento e aparência atuais não mudam. `tools/check.sh` dá `CHECK OK` e `tools/test.sh` (todos) dá `TEST OK`. Hoje são 179 de lógica e 312 de jogo; nenhum pode ser apagado ou afrouxado para passar.
- Tire fotos antes e depois de três fases de temas diferentes com `tools/shot.sh` (por exemplo `floresta-1`, `vulcao-1`, `nuvens-1`) e compare: têm de parecer iguais.
- Arquivos novos de C# com o `.meta` gerado pelo Unity, commitados juntos.
- Commits pequenos por item são bem-vindos. Mensagem final: `refactor(core): temas, historinhas, mecânicas e personagens por registro`. Sem push.
- Ao final, escreva em `docs/pacotes.md` (curto, para quem vai criar a Historinha 2): os campos de `story.json` e `themes.json` com um exemplo de cada, os nomes de peças de cenário/partículas/sons/bordas disponíveis, como registrar um pacote de mecânicas e como pedir gravidade e empuxo.

Relatório curto: o que mudou por item, últimas linhas dos testes, o que viu nas fotos, e o que ficou de fora ou não deu para conferir.
