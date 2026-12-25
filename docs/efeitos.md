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
| Mão de fumaça (montanha-5) | cartão 94 (marcador) | — | — | alta | `SmokeHand`: palma e 5 dedos de nuvens em ossos, escura com brasa dentro; `Reach`, `Grab`, `Open`, `Dissolve` |

## O kit (Core/Fx)
- Shader `Bento/Fx`: textura macia por código, luz do jogo (céu, noite, caverna, 8 tochas) e neblina; some perto do
  chão (altura acima do chão, sem textura de profundidade) e perto da câmera; alfa 0 no quadro, salvo material de
  brilho (brasa, vaga-lume, estrela).
- `Fx`: `Quality` 0..3, `Paused`, materiais e emissores prontos (`Smoke`, `Fire`, `Dust`, `Splash`, `Mist`, `Puff`,
  `Confetti`, `Shock`).
- `FxField` na raiz do nível (como o `GlowField`): teto global de partículas vivas, só os emissores mais perto da
  câmera soltam tudo, os longe param; emissores de sinal (perigo) nunca somem.
