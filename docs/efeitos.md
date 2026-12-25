# Efeitos animados (cartão 97): levantamento e plano

Raiz do problema: quase tudo usa `Ambient.ParticleMaterial()` = `Sprites/Default` **sem textura**. Partícula em
billboard vira **quadrado chapado**; em modo malha (`BiomeArt.Particles`, riscos de vento) vira **bola lisa de 12
lados**. Nenhum efeito lê a luz do jogo (`_VrDark`, `_VrCave`, tochas), nem a neblina; todos escrevem alfa no
quadro (o brilho do cartão 96 acenderia fumaça e folha). Explosões (`Burst`, `Ring`) criam 6 a 24 GameObjects com
`Art.Part` por efeito (bolinhas de plástico com contorno, uma chamada de desenho cada).

Legenda do problema: Q = quadrado/bola chapada, P = aparece e some de repente, L = ignora luz/escuro/caverna,
N = sem neblina, A = escreve alfa (brilho errado), C = corta no chão sem suavizar, G = GameObjects por peça.

| Efeito | Onde | Como é hoje | Problema | Prio | O que fazer |
|---|---|---|---|---|---|
| Fumaça de chaminé | `DecorProps.Smoke` (`@hut` floresta, `@smoker` vulcão) | PS billboard, 12 vivas, Sprites/Default | Q L A, cinza chapado, sem vento | alta | `Fx.Smoke`: nuvens fofas (atlas 2x2 por código), sobe, cresce, gira, vai com o vento, some aos poucos |
| Fumaça de castelo/fábrica | `CastleSmoke` (Hall, Roof, Factory) | 4 esferas `Art.Part` em ciclo | Q G, bolas de plástico com contorno | alta | mesma `Fx.Smoke` |
| Fumaça de canhão, jetpack | `Cannon`, `JetpackTool` (Burst) | bolas | Q G | média | `Fx.Puff` (sopro de fumaça) |
| Fumaça/vapor da lava | `Lava` (Particles) | bolas lisas | Q L | média | via `BiomeArt.Particles` (automático) |
| Fogo: tocha, fogueira, braseiro, lampião, vaso | `FlameDance` (malhas de língua) + `GlowSource` | línguas que dançam, luz trêmula | sem halo, sem brasa, sem fumaça; contorno duro | alta | `Fx.Fire`: halo macio que pisca, brasas que sobem (brilham), fiozinho de fumaça; uma chamada no `FlameDance` cobre todas |
| Faíscas da fogueira | `Campfire.BuildSparks` | PS quadradinho laranja | Q A errado | alta | material de brasa do kit (brilha de propósito) |
| Brasas da lava, LavaHop, LavaFall, FlameJets, FirePot | `BiomeArt.Particles`, `ChallengeArt.Embers` | bolas | Q | média | automático: cor quente pequena = brasa que brilha |
| Gêiser | `Geyser` | coluna de malha translúcida + 3 PS de bolas | Q L, coluna parece poste; sem névoa | alta | coluna de spray (nuvens rápidas), névoa na base, vapor macio; aviso (bolhas) continua forte |
| Chão quente (HotFloor) | `HotFloor` | vapor de bolas | Q | média (sinal!) | automático; marcado como sinal (não some na qualidade 0) |
| Lama/areia movediça (respingo) | `SlowPatch` (cartão 92) | bolas | Q | baixa | automático |
| Poeira de pouso, barrigada, arrancada | `Dust` | PS quadradinho bege | Q P L | alta | `Fx.Dust`: nuvens baixas, cor pelo chão do tema, somem perto do chão |
| Poeira de correr | não existe | — | — | média | baforadas no pé ao correr rápido (no `FxDirector`) |
| Poeira de deslizar/derrubar (Baddie, Boulder, PushCrate, PlankRun, FallingTiles) | `Burst` flat | bolas | Q G | média | `Burst` refeito no kit (sem GameObject por peça) |
| Explosões de captura, entrega, coleta, buff | `FxDirector` → `Burst`, `Ring` | 8–24 bolinhas `Art.Part` | Q G, sem brilho | alta | `Burst` = bolinhas macias + estrelinhas no kit; `Ring` = anel macio deitado (1 partícula) |
| Estrelinhas (segredo, vilão, item) | `Sparkle` | losango chapado | Q | média | estrela de 4 pontas por código, brilha |
| Comemoração (missão, habilidade) | `FxDirector.Celebrate` | anel + bolinhas | fraco | média | + confete colorido que cai girando |
| Respingo na água | não existe (cartão 95 faz a água) | — | — | média | `Fx.Splash(parent, ponto, tamanho)` pronto para o 95 chamar |
| Névoa de abismo | `ChallengeArt.Abyss` | bolas azuis | Q | média | `Fx.Mist(parent, centro, caixa, cor)` (também oferecido ao 95) |
| Neve, flocos, chuva, areia, cinza | `Ambient` | PS quadradinho / risco | Q L A | alta | ponto macio aceso pela luz do tema; chuva continua risco esticado |
| Folhas | `Ambient` leaves | quadradinho girando | Q | média | folha desenhada por código |
| Vaga-lumes, faíscas, brilhos do lago | `Ambient` | quadradinho piscando | Q | média | ponto que brilha (alfa de brilho ligado) |
| Pólen, poeira no ar, pontinhos | `Ambient` | quadradinho | Q | baixa | ponto macio |
| Ondinhas, respingos de chuva, sombra de nuvem, pássaros | `Ambient` (malha anel/disco/V) | malhas próprias | ok | baixa | só o material novo |
| Riscos de vento (Gust, SandWind) | `ElementArt.Streaks` | bolas esticadas pela velocidade | Q | média | risco macio esticado |
| Redemoinho | `Whirlwind` (Particles) | bolas | Q | baixa | automático |
| Bolha de sabão (arma) | `Bento/Bubble` | shader próprio | ok | — | fica |
| Rastro do movimento especial | `PlayerAvatar` TrailRenderer | Sprites/Default | ok, um pouco duro | baixa | fica |
| Chefão: aviso, onda de choque | `Baddie`, `MagmaKing`, `ArenaStage` | Burst/Ring, malhas | Q G | média | via `Burst`/`Ring` novos |
| Mão de fumaça (montanha-5) | cartão 94 (marcador) | — | — | alta | `SmokeHand`: palma e 5 dedos de malha escura (shader `Bento/SmokeLimb`: miolo escuro, borda e nós em brasa), fumaça só em volta e no pulso; `Reach`, `Grab`, `Open`, `Dissolve` |

## O kit (Core/Fx)
- Shader `Bento/Fx`: textura macia por código, luz do jogo (céu, noite, caverna, 8 tochas) e neblina; some perto do
  chão (altura acima do chão, sem textura de profundidade) e perto da câmera; alfa 0 no quadro, salvo material de
  brilho (brasa, vaga-lume, estrela).
- `Fx`: `Quality` 0..3, `Paused`, materiais e emissores prontos (`Smoke`, `Fire`, `Dust`, `Splash`, `Mist`, `Puff`,
  `Confetti`, `Shock`).
- `FxField` na raiz do nível (como o `GlowField`): teto global de partículas vivas, só os emissores mais perto da
  câmera soltam tudo, os longe param; emissores de sinal (perigo) nunca somem.

## Como usar (o que ficou pronto)

| Quero | Chamada |
|---|---|
| Fumaça contínua | `Fx.Smoke(parent, localAt, cor, escala = 1, força = 1, alfa = 0.55f)` |
| Fogo em camadas | `Fx.Fire(parent, localAt, alturaM)` (o `FlameDance.Create` já chama sozinho) |
| Respingo d'água | `Fx.Splash(qualquerPecaDoNivel, pontoMundo, tamanho = 1, cor = null)` |
| Névoa baixa (abismo, cachoeira) | `Fx.Mist(parent, centroLocal, caixaM, cor, densidade = 1)` |
| Sopro de fumaça | `Fx.Puff(peca, pontoMundo, cor, nuvens = 6, tamanhoM = 0.6f, velocidade = 1.2f)` |
| Confete | `Fx.Confetti(peca, pontoMundo, pedaços = 30)` |
| Onda de aviso no chão | `Fx.Shock(peca, pontoMundo, cor, raioM, segundos = 0.6f)` |
| Deixar um ParticleSystem com o visual do kit | `Fx.Style(ps, Fx.Look.Puff/Dot/Star/Leaf/Ring/Paper/Flame/Drop, lit, glow, chãoY = NaN, aditivo = 0, força = 1)` |
| Marcar sinal de perigo (nunca some) | `FxEmitter.Attach(ps, signal: true)` |
| Mudar a emissão respeitando teto e qualidade | `BiomeArt.Rate(ps, porSegundo)` ou `FxEmitter.BaseRate` |
| Mão de fumaça (cena) | `var mao = SmokeHand.Create(parent, pulsoLocal, tamanhoM); mao.Reach(alvo, s); mao.Grab(); mao.Open(); mao.Dissolve(s);` |

- `BiomeArt.Particles` escolhe o visual sozinho: cor quente e pequena vira brasa que brilha; grande e sem gravidade vira
  nuvem (fumaça, vapor, névoa); o resto vira ponto macio. As ~25 peças que usam isso melhoraram sem mexer nelas.
- `Burst`, `Ring`, `Dust` e `Sparkle` mantêm a mesma chamada; por dentro usam o atlas macio e o pool do `FxField`.
- Teto: o `FxField` vive na raiz (nível ou raiz `Fx` do diretor), não é estático; cada raiz tem o seu teto.
- A qualidade segue o gráfico: `GraficoLevel.Sync` põe `Fx.Quality = Grafico.FxQuality(Grafico.Effective(game))`
  (Off=0 … Completo=3; no óculos, Leve=1). Quando a queda automática desce um nível, a fumaça desce junto.
- O pai escolhe o nível na área dos pais: botão de brilho de três raios (`VisualButton`), cada toque desce um nível
  (Completo → Médio → Leve → antigo → Completo). `Grafico.Choose` vale na hora e guarda em `PlayerPrefs`
  (`bento.visual`, como os volumes). A queda automática só desce dessa escolha, nunca sobe.
- Rodada 2: o quadrado claro em volta das nuvens era o atlas (nuvem com alfa mínimo 0,18 em todo o quadro por
  `Mathf.SmoothStep`, que não é limiar); a chama macia e o halo não apareciam porque o Unity congela sistema local
  sem câmera que "veja" (agora `AlwaysSimulate`). Na chama, a malha vira só o miolo a partir da qualidade 1.
- Neve e chuva têm uma camada de perto (caixa de 5 m em volta da câmera, 1,3 a 6,3 m à frente), dentro do teto de 120.

## Cena e pausa
- Na cena `cena-mao-de-fumaca` o prop `smokehand` (StoryProps) agora é a `SmokeHand` do kit com `SmokeHandProp`:
  abre e aponta os dedos para onde a cena empurra a mão (palma para baixo), fecha quando ela para.
- `GameContext.Pause` (cena de história): fumaça, fogo e enfeites continuam vivos; emissores de sinal
  (`FxEmitter.Signal`, como o aviso do gêiser) congelam junto com a mecânica. `Fx.Paused` congela tudo.
