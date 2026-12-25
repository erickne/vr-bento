# Revisão de som (cartão 103)

Passada completa no som do jogo: o que toca, de onde vem, quem dispara, em que volume, e o que estava mudo.
As tabelas grandes foram geradas por script a partir do código (antes = commit `c3a9dbd`; agora = este ramo).
Ninguém ouviu nada aqui: os níveis e durações foram **medidos** (ver "Como foi medido"). Quem for ouvir no aparelho deve
conferir principalmente as quatro músicas geradas e as vozes dos bichos.

## Resumo

| | Antes | Agora |
|---|---|---|
| Constantes em `Cue` | 366 | 414 (116 de efeito, 262 de voz de vilão, 36 de voz de bicho) |
| Constantes que ninguém tocava | 3 (`ui_close`, `villain_notice`, `villain_trapped`) | 2 (`villain_notice`, `villain_trapped`: sobraram, ver abaixo) |
| Eventos de `GameEvents.cs` sem som nenhum | 2 que deviam ter (`LivesChanged`, `OutOfLives`) + 3 mudos de propósito | 0 + 3 mudos de propósito |
| Mecânicas registradas sem som nenhum | 38 de 210 | 27 de 210 (todas cenário parado ou gatilho invisível) |
| Ações de cena (`CutsceneDirector`) com som | 1 de 10 (`shake`) | 9 de 10 (`lookat` fica mudo de propósito) + vinheta de abrir e fechar |
| Telas com som de abrir e fechar | guarda-roupa (só abrir) | pausa, mapa, álbum, guarda-roupa |
| Bichos com voz | 0 de 12 | 12 de 12 (chamado, entrou na bolha, chegou no cercadinho) |
| Lugares com música própria | 10 gravados + menu | 10 gravados + menu + Lua, Marte e Doce (geradas) |
| Música de chefão | nenhuma (a do lugar continuava) | `music_boss` (gerada) nas 14 arenas |
| Troca de faixa | corte seco | cruzada em 2 s; faixa gravada repete cruzando os últimos 2,5 s |
| Sons gravados | nenhum (tudo gerado) | 22 arquivos da Kenney (CC0): passos de grama, pedra, madeira e neve, cliques, porta, rangido |

## Mistura

- **Grupos.** Não há `AudioMixer` (seria asset binário): os grupos são regras do `SynthAudio`.
  - *Efeitos*: 8 vozes, volume `pedido × SfxVolume × mistura`. Com posição: 3D, cheio até 2 m, zero a 30 m, nem toca além de 28 m.
  - *Interface e cena* (`ui_*`, `scene_*`, missão, corações): sem posição, sem eco de caverna, sem o tom do lugar.
  - *Música*: `MusicVolume × 0,35 × abaixada × MusicFade`, dividida entre a faixa que entra e a que sai.
  - *Fundo* (camadas do lugar e fontes de lugar): `AmbienceVolume × SfxVolume × abaixada`.
  - *Narração e Bipe*: fontes próprias, volume 1.
- **A música fica por baixo.** Medido com `ffmpeg volumedetect`: as faixas gravadas têm média de −21 dB; a narração, −20,8 dB (mediana de 40 arquivos).
  A música toca a ×0,35 (−9 dB) e, com narração, fala do Bipe ou fala de cena, a ×0,35 de novo (−18 dB ao todo).
  `GameApp` liga isso com `_audio.Duck = _voice.Busy || _narration.Busy || _cutscene.Talking` (já existia; conferido).
- **Novo: efeito do mundo cede para a narração.** Enquanto alguém narra, os efeitos do mundo entram a ×0,75 (interface e sons importantes não).
- **Novo: muita coisa junta não estoura.** A partir da 4ª voz tocando, cada som novo entra mais baixo (÷ 1,12 por voz; com 8 vozes, ~62%).
  Sons de peso 3 (missão, captura, "ops", checkpoint) passam inteiros.
- **Novo: pausa por som.** Sons que insistem têm pausa mínima, venham de onde vierem: estalo de fogo, passarinho, rangido e gongo 0,3 s;
  ronco e esteira 0,4 s; bolha, chiado e canhão 0,15 s; água, clanque, sopro e estalo 0,1 s; voz de bicho 0,25 s; voz de vilão 0,1 s.
  (Já existia: o mesmo som no mesmo lugar em 35 ms toca uma vez; vilão resmunga a cada 7 a 13 s.)
- **Novo: corte dos mais fortes.** Medidos todos os 414 sons (pico e média). Os de pico 0,9, média acima de 0,27 ou muito agudos saem cortados:
  `confetti_pop` ×0,7; `boom` ×0,75; `slam`, `land_hard`, `villain_land`, `hammer`, `zap` ×0,8; `boss_sting`, `paint_splat`, `crack`, `sizzle`, `hiss` ×0,85.
  Depois do corte nenhum som passa de pico 0,8 nem de média 0,28 (teste `Som103SoundTests.NenhumSomSaiAltoDemais`).
  O tremor de cena (`rumble` no `shake`) desceu de 0,8 para 0,6.

## Música: o que toca onde

| Onde | Antes | Agora |
|---|---|---|
| Título e mapa | `menu` (3 faixas) | igual |
| forest, cave, night, lake, mountain, desert, volcano, ice, swamp, clouds | pasta própria, 2 faixas cada | igual |
| playground (1 fase de teste) | sem pasta: cai em `forest` | igual (**divide com forest**) |
| Lua (`moon`, 4 fases) | `night` (**dividia**) | `music_space` (gerada, própria, toca primeiro) e depois `night` |
| Marte (`mars`, 3 fases) | `volcano` + `desert` (**dividia**) | `music_mars` (gerada, própria, toca primeiro) e depois `volcano` |
| Doce (`candy`, 3 fases) | `clouds` + `lake` (**dividia**) | `music_candy` (gerada, própria, toca primeiro) e depois `clouds` |
| Arena de chefão (14 fases) | nenhuma: a do lugar seguia, só com `boss_sting` | `arena_start` + `music_boss` (gerada) cruzando por cima; ao vencer ou sair, a do lugar volta de onde parou |
| Zona com música (`mood music=`, 12 fases) | 1ª faixa da pasta pedida, em laço, cruzando em 1 s | igual; na luta, a de chefão manda e a da zona volta depois |
| Cena de história | a do lugar, abaixada a 35% | igual, mais vinheta de abrir (`scene_open`) e de fechar (`scene_close`) |
| Vitória | `mission_done` / `level_done` (fanfarras) abaixando a música | igual, mais o ronco e a subida da nave (`rumble`, `rocket_launch`) |
| Acabaram os corações | nada | `out_of_hearts` (três notas descendo e uma subindo) abaixando a música |

Ainda dividem faixa: playground com forest; Lua, Marte e Doce continuam com uma pasta emprestada **depois** da própria, para o rodízio
não ficar numa faixa só de 35 a 58 s (é uma linha por tema em `Stories/espaco/themes.json` para tirar).

**Músicas geradas** (`Music.Generated`, `Music.BuildTune`): frase de 4 compassos que se repete com outra resposta, baixo, e conforme a receita
sinos, acorde longo ou tambor macio. 16 compassos. O rabo das notas dá a volta (soma circular), então o laço emenda sem estalo.
Volume médio igualado ao das gravadas (−21 dB).

| Faixa | Andamento | Escala | Duração | Pico | Média | Salto na emenda |
|---|---|---|---|---|---|---|
| `music_space` (Lua) | 66 bpm, sinos lentos e acorde longo | ré maior pentatônica | 58,2 s | 0,32 | 0,089 | 0,009 |
| `music_mars` (Marte) | 92 bpm, baixo marcado e tambor macio | mi menor pentatônica | 41,7 s | 0,37 | 0,089 | 0,000 |
| `music_candy` (Doce) | 108 bpm, sininhos em colcheias | dó maior pentatônica (aguda) | 35,6 s | 0,35 | 0,089 | 0,004 |
| `music_boss` (chefão) | 126 bpm, baixo em colcheias e tambor | lá menor pentatônica | 30,5 s | 0,42 | 0,089 | 0,000 |

**Troca e emenda.** `SynthAudio` tem duas fontes de música. Trocar de faixa (próxima do rodízio, outro lugar, luta) cruza as duas em 2 s com
potência igual. Faixa gravada não usa mais `loop`: faltando 2,5 s para acabar, a próxima (ou ela mesma, se for a única) já entra cruzando,
então não existe emenda seca nem o silêncio do fim do mp3. Faixa gerada sozinha usa `loop` (emenda exata por construção).

A Kenney não tem pacote de música de fundo (só "Music Jingles", vinhetas curtas, que não entrou): por isso as novas são geradas.

## Fundo e passos por lugar

Conferido, sem mudança: os 13 lugares (forest, cave, lake, mountain, night, desert, volcano, ice, swamp, clouds, space, mars, candy) têm fundo
próprio em 2 a 4 camadas (`Ambience`, tabela em `docs/sons.md`), com troca cruzada em 1,5 s; `playground` e `dusk` usam o da floresta.
O passo muda pelo chão em 7 superfícies (grama, pedra, madeira, areia, neve, metal, água), 4 versões cada; grama, pedra, madeira e neve
agora são gravações. Novas fontes de lugar: vento nos túneis de vento, no redemoinho e na coluna de vento; água na roda-d'água; lava no rio de lava.

## Eventos (`Core/Events/GameEvents.cs`)

| Evento | Som | Quem toca | Situação |
|---|---|---|---|
| `Collected` | `collect` / `collect_big` | `Collectible`, `Chest` | tocava |
| `InventoryChanged` | — | — | mudo de propósito (o `Collected` já soou) |
| `CreatureBubbled` | `bubble_catch` + `creature_<bicho>_caught` | `BubblerTool`, `Creature` | tocava; voz do bicho é nova |
| `CreatureEscaped` | `bubble_pop` + `creature_escape` | `Creature`, `SynthAudio` | tocava |
| `CreatureDelivered` | `deliver` + `creature_<bicho>_happy` | `Pen`, `Saucer`, `Creature` | tocava; voz do bicho é nova |
| `AbilityGranted` | `power_up` | `AbilityPickup`, `Workshop` | tocava |
| `BuffStarted` | `power_up`, `magnet_pull` | `PowerUp`, `MagnetTool` | tocava |
| `PlayerJumped` | `jump` / `double_jump` | `PlayerMotor` | tocava |
| `PlayerLanded` | `land` / `land_hard` | `PlayerMotor`, `SynthAudio` | tocava |
| `PlayerLaunched` | o som de quem lança (`spring`, `whoosh`, voz do vilão...) | mola, gêiser, nuvem, vilões | tocava |
| `PlayerRespawned` | `respawn` | `PlayerMotor` | tocava |
| `LivesChanged` | `heart_lost` quando diminui (ganhar coração já toca `collect`) | `SynthAudio` | **estava mudo**; agora toca |
| `OutOfLives` | `out_of_hearts` | `SynthAudio` | **estava mudo**; agora toca |
| `CheckpointReached` | `checkpoint` | `Checkpoint` | tocava |
| `ZoneEntered` | — | — | mudo de propósito (gatilho de missão; o passo da missão soa) |
| `ActionMove` | `dive`, `spin`, `slide`, `dash`, `roll`, `slam`, `wall_jump` | `PlayerMotor` | tocava |
| `SecretFound` | `secret_found` | `Secret` | tocava |
| `VillainCaptured` | `villain_captured` + `voice_<tipo>_defeat` | `Baddie` | tocava |
| `PlayerCaught` | `hurt` | `SynthAudio` | tocava |
| `Signal` | quem manda (`clank`, `plate`, `ui_tap`) e agora quem recebe (portão, ponte levadiça, celas) | alavanca, placa, botão; `CastleGate`, `Drawbridge`, `Dungeon` | tocava em quem manda; quem recebe é novo |
| `ToolUsed` | `bubble_shot`, `ice_shot`, `paint_shot`, `boomerang_throw`, `blower_gust`, `jetpack_puff` | cada ferramenta | tocava |
| `BeltChanged` | `item_switch` | `ItemBar` | tocava |
| `ItemGranted` | `power_up` | `ItemPickup` | tocava |
| `ToolRecharge` | `bubble_ready` | `SynthAudio` | tocava |
| `MissionStepStarted` / `MissionProgressed` | `mission_step` ao fechar cada passo | `MissionRunner` | tocava |
| `MissionCompleted` | `mission_done` | `MissionRunner` | tocava |
| `LevelCompleted` | `level_done`; agora também `rumble` + `rocket_launch` na nave | `MissionRunner`, `Rocket` | tocava; nave é nova |
| `InputDeviceChanged` | — | — | mudo de propósito |
| `VillainWarned` | `voice_<tipo>_warn`; chefão: `boss_sting` (pausa de 5 s) | `BaddieVoice`, `SynthAudio` | tocava |

## Vilões, chefões e bichos

- **Vilões e chefões**: 60 classes com tipo ou voz própria; todas têm entrada em `CueLibrary.Voices` (conferido por script; 64 vozes).
  Cada voz tem: resmungo (`idle`, a cada 7 a 13 s, até 16 m), "hã?" ao ver a criança (`notice`, até 10 m, pausa de 8 s), aviso de ataque (`warn`),
  golpe (`hit`), preso na bolha (`trapped`), indo para a mochila (`defeat` + `villain_captured`) e passo dos grandes (`step`).
  O ataque em si usa os sons de golpe (`villain_charge`, `villain_dash`, `villain_shoot`, `villain_land`, `villain_blow`...). Nada faltava aqui.
- **Ladrão de peça (`thief`)**: fugia e ficava tonto em silêncio. Agora `voice_monkey_warn` ao fugir e `villain_dizzy` ao ser atordoado.
- **Bichos (`creature`)**: não tinham voz. Agora cada um dos 12 tem a sua (`CueLibrary.Creature`): guincho (coelho, raposa, ouriço), pio
  (esquilo, morcego, passarinho), coaxo (sapo, toupeira, tartaruga), "quac" (pato, pinguim) e balido (cabra).
  Chamado a cada 6 a 14 s só com a criança a até 12 m (volume 0,45), "ui?" ao entrar na bolha e dois chamados alegres ao chegar no cercadinho (0,6).
  Todas curtas (menos de 0,6 s) e de pico abaixo de 0,5.

## Cenas de história (`CutsceneDirector`)

Todos sem posição (a câmera está longe da criança) e baixos (0,4 a 0,45), para ficar por baixo da narração.

| Ação | Som | Situação |
|---|---|---|
| começo da cena | `scene_open` (três sininhos subindo) | novo |
| fim da cena | `scene_close` (dois sininhos descendo) | novo |
| `spawn` | `scene_pop` (só para quem aparece depois do instante zero; o cenário inicial é montado calado) | **estava mudo** |
| `appear` | `scene_pop` | **estava mudo** |
| `hide` | `scene_puff` | **estava mudo** |
| `wave` | `scene_wave` | **estava mudo** |
| `tilt` | `creak` | **estava mudo** |
| `move` | `scene_move`; o Bipe faz `bipe_chirp` | **estava mudo** |
| `runaway` | `scene_scurry` (patinhas sumindo) | **estava mudo** |
| `glow` | `chime` | **estava mudo** |
| `shake` | `rumble` (0,8 → 0,6) | tocava |
| `lookat` | — | mudo de propósito (virar a cabeça não faz barulho) |

## Interface

| Ação | Som | Situação |
|---|---|---|
| Botões do título (perfil, historinha, dificuldade) | `ui_tap` | tocava |
| Abrir a pausa / fechar a pausa | `ui_open` / `ui_close` | **estava mudo** |
| Pausa: botão de casa | `ui_tap` | **estava mudo** |
| Pausa: trocar de vista | `ui_tap` | tocava |
| Mapa: mudar a fase escolhida, escolher fase, trocar de mundo, ir para a nave | `ui_tap` | **estava mudo** |
| Mapa: fase com cadeado | `tick` (e balança, como antes) | **estava mudo** |
| Mapa: voltar | `ui_close` | **estava mudo** |
| Mapa: abrir álbum, amigos | `ui_open` | **estava mudo** |
| Álbum: fechar | `ui_close` | **estava mudo** |
| Guarda-roupa: abrir / fechar / vestir | `ui_open` / `ui_close` / `wardrobe` | abrir e vestir tocavam; fechar **estava mudo** |
| Trocar de item no cinto | `item_switch` | tocava |
| Painel dos pais, tela de amigos (por dentro) | — | mudos: são telas de adulto, sem `GameContext` de som no painel dos pais |

## Sons (todas as constantes de efeito)

Pico e média são do som gerado (0 a 1), antes do volume pedido e do corte da mistura.

| Som | Origem | Quem toca | Mistura | Pico / média | Situação |
|---|---|---|---|---|---|
| `jump` | gerado (`CueLibrary`) | PlayerMotor, RideSaucer, SynthAudio, TitleScreen | mundo (3D com posição); peso 1 | 0,44 / 0,23 | tocava |
| `double_jump` | gerado (`CueLibrary`) | PlayerMotor | mundo (3D com posição); peso 1 | 0,44 / 0,23 | tocava |
| `land` | gerado (`CueLibrary`) | Balloons, Cactus, MoveKit, PlayerMotor, PushCrate (+2) | mundo (3D com posição); peso 1 | 0,50 / 0,15 | tocava |
| `step` | gerado (`CueLibrary`) | PlayerMotor, SynthAudio | mundo (3D com posição); peso 1 | 0,20 / 0,06 | tocava |
| `collect` | gerado (`CueLibrary`) | Campfire, Collectible, Lantern, Pickpocket, SynthAudio (+2) | mundo (3D com posição); peso 2 | 0,44 / 0,23 | tocava |
| `collect_big` | gerado (`CueLibrary`) | Chest, Collectible, SynthAudio | mundo (3D com posição); peso 2 | 0,44 / 0,24 | tocava |
| `spring` | gerado (`CueLibrary`) | Bouncy, CloudBounce, Snowball, Spring, StoryCard (+1) | mundo (3D com posição); peso 1 | 0,44 / 0,26 | tocava |
| `bubble_shot` | gerado (`CueLibrary`) | BubblerTool, SynthAudio | mundo (3D com posição); peso 1 | 0,48 / 0,25 | tocava |
| `bubble_catch` | gerado (`CueLibrary`) | Baddie, BubblerTool, SoapBubbles, SynthAudio, Thief (+1) | mundo (3D com posição); peso 2 | 0,69 / 0,24 | tocava |
| `bubble_pop` | gerado (`CueLibrary`) | Baddie, BubbleProjectile, Creature, Hider, RainbowBridge (+5) | mundo (3D com posição); peso 1 | 0,57 / 0,21 | tocava |
| `deliver` | gerado (`CueLibrary`) | Hooded, Pen, Saucer, SynthAudio, Thief | mundo (3D com posição); peso 2 | 0,58 / 0,20 | tocava |
| `power_up` | gerado (`CueLibrary`) | AbilityPickup, Bridge, Campfire, CrackedFloor, Crate (+11) | mundo (3D com posição); peso 2 | 0,44 / 0,24 | tocava |
| `checkpoint` | gerado (`CueLibrary`) | Checkpoint, HeavyButton, Racer, SynthAudio | mundo (3D com posição); peso 3 | 0,44 / 0,25 | tocava |
| `respawn` | gerado (`CueLibrary`) | Arena, Baddie, PlayerMotor, SynthAudio, Villain (+1) | mundo (3D com posição); peso 3 | 0,39 / 0,23 | tocava |
| `mission_step` | gerado (`CueLibrary`) | Crank, MissionRunner, Racer, SynthAudio, Villain | interface (sem eco, sem tom do lugar); peso 3 | 0,44 / 0,24 | tocava |
| `mission_done` | gerado (`CueLibrary`) | Arena, MissionRunner, Racer, SynthAudio | interface (sem eco, sem tom do lugar); peso 3 | 0,66 / 0,24 | tocava |
| `level_done` | gerado (`CueLibrary`) | MissionRunner, StoryCard, SynthAudio | interface (sem eco, sem tom do lugar); peso 3 | 0,64 / 0,24 | tocava |
| `ui_tap` | gravado Kenney `Sfx/ui_tap_0.wav` (reserva gerada) | CastleLever, PauseMenu, SynthAudio, TitleScreen, Workshop (+1) | interface (sem eco, sem tom do lugar); peso 2 | 0,40 / 0,13 | tocava; agora também em WorldMap |
| `rumble` | gerado (`CueLibrary`) | Arena, Boulder, Crumble, CutsceneDirector, FallingTiles (+12) | mundo (3D com posição); peso 1; pausa 0,4 s | 0,71 / 0,23 | tocava; agora também em Rocket, SynthAudio |
| `hiss` | gerado (`CueLibrary`) | Balloonist, Cloudwhale, Gust, MagmaBlob, MagmaKing (+4) | mundo (3D com posição); peso 1; corte ×0,85; pausa 0,15 s | 0,30 / 0,18 | tocava; agora também em SynthAudio |
| `splash` | gerado (`CueLibrary`) | Flyfish, Geyser, IceBridge, LavaFall, LavaHop (+5) | mundo (3D com posição); peso 1; pausa 0,1 s | 0,67 / 0,26 | tocava |
| `crack` | gerado (`CueLibrary`) | Cannon, Crumble, FallingTiles, IceBridge, Icicle (+2) | mundo (3D com posição); peso 1; corte ×0,85; pausa 0,1 s | 0,60 / 0,21 | tocava; agora também em SynthAudio |
| `crackle` | gerado (`CueLibrary`) | Campfire, FirePot, FlameJets, MagmaBlob, MagmaKing (+1) | mundo (3D com posição); peso 1; pausa 0,3 s | 0,35 / 0,08 | tocava |
| `whoosh` | gerado (`CueLibrary`) | ArenaStage, Baddie, Balloons, Blower, Challenge (+14) | mundo (3D com posição); peso 1; pausa 0,1 s | 0,50 / 0,20 | tocava; agora também em Pendulums, SynthAudio |
| `clank` | gerado (`CueLibrary`) | Baddie, Beaver, BigButton, Blower, ButtonBridge (+13) | mundo (3D com posição); peso 1; pausa 0,1 s | 0,75 / 0,16 | tocava; agora também em CastleGate, Drawbridge, Dungeon, SynthAudio |
| `gong` | gerado (`CueLibrary`) | Airship, CableCar, ChainLift, Gong, SynthAudio | mundo (3D com posição); peso 1; pausa 0,3 s | 0,45 / 0,16 | tocava; agora também em SynthAudio |
| `boom` | gerado (`CueLibrary`) | Cannon, SynthAudio | mundo (3D com posição); peso 1; corte ×0,75; pausa 0,15 s | 0,90 / 0,26 | tocava; agora também em SynthAudio |
| `bloop` | gerado (`CueLibrary`) | Flyfish, Lava, LavaHop, MagmaBlob, MagmaKing (+5) | mundo (3D com posição); peso 1; pausa 0,15 s | 0,35 / 0,18 | tocava |
| `creak` | gravado Kenney `Sfx/creak_0..1.wav` (reserva gerada) | CutsceneDirector, Drawbridge, LogRoll, PlankRun, RopeBridge (+2) | mundo (3D com posição); peso 1; pausa 0,3 s | 0,26 / 0,13 | tocava; agora também em CutsceneDirector, Drawbridge, RopeBridge, SynthAudio |
| `tick` | gerado (`CueLibrary`) | BlinkPads, ButtonBridge, Hammers, HotFloor, LogRoll (+4) | mundo (3D com posição); peso 1 | 0,50 / 0,17 | tocava; agora também em WorldMap |
| `tweet` | gerado (`CueLibrary`) | BirdLine, Flock, SynthAudio | mundo (3D com posição); peso 1; pausa 0,3 s | 0,26 / 0,14 | tocava; agora também em SynthAudio |
| `sizzle` | gerado (`CueLibrary`) | HotFloor, LavaFall, SynthAudio | mundo (3D com posição); peso 1; corte ×0,85; pausa 0,15 s | 0,28 / 0,16 | tocava; agora também em SynthAudio |
| `chime` | gerado (`CueLibrary`) | Balloons, ButtonBridge, CutsceneDirector, GhostBridge, IceBridge (+3) | mundo (3D com posição); peso 1 | 0,31 / 0,16 | tocava; agora também em CutsceneDirector |
| `villain_charge` | gerado (`CueLibrary`) | Arena, Mimic, MoveKit | mundo (3D com posição); peso 1 | 0,35 / 0,22 | tocava |
| `villain_land` | gerado (`CueLibrary`) | DiveHawk, EagleKing, Giant, Golem, Mole (+7) | mundo (3D com posição); peso 1; corte ×0,8 | 0,90 / 0,28 | tocava; agora também em SynthAudio |
| `villain_dash` | gerado (`CueLibrary`) | Dragonfly, MoveKit, Pickpocket, Sumo | mundo (3D com posição); peso 1 | 0,40 / 0,16 | tocava |
| `villain_shoot` | gerado (`CueLibrary`) | MoveKit | mundo (3D com posição); peso 1 | 0,39 / 0,21 | tocava |
| `shot_splat` | gerado (`CueLibrary`) | VillainShot | mundo (3D com posição); peso 1 | 0,45 / 0,13 | tocava |
| `villain_dizzy` | gerado (`CueLibrary`) | Baddie, BirdQueen, Cloudwhale, Crab, DiveHawk (+11) | mundo (3D com posição); peso 1 | 0,44 / 0,24 | tocava; agora também em Thief |
| `shell_block` | gerado (`CueLibrary`) | Baddie, DuoKings, MoveKit | mundo (3D com posição); peso 1 | 0,35 / 0,16 | tocava |
| `mole_dig` | gerado (`CueLibrary`) | Mole | mundo (3D com posição); peso 1 | 0,30 / 0,08 | tocava |
| `villain_screech` | gerado (`CueLibrary`) | CaveBat, DiveHawk, EagleKing, Pickpocket, ThiefGull (+1) | mundo (3D com posição); peso 1 | 0,31 / 0,18 | tocava |
| `villain_buzz` | gerado (`CueLibrary`) | Dragonfly, ZigzagBee | mundo (3D com posição); peso 1 | 0,44 / 0,19 | tocava |
| `villain_hoot` | gerado (`CueLibrary`) | NightOwl | mundo (3D com posição); peso 1 | 0,35 / 0,20 | tocava |
| `whistle` | gerado (`CueLibrary`) | Whistler | mundo (3D com posição); peso 1 | 0,31 / 0,18 | tocava |
| `confetti_pop` | gerado (`CueLibrary`) | Popper, SynthAudio | mundo (3D com posição); peso 1; corte ×0,7 | 0,90 / 0,34 | tocava; agora também em SynthAudio |
| `heal_chime` | gerado (`CueLibrary`) | Medic | mundo (3D com posição); peso 1 | 0,44 / 0,24 | tocava |
| `villain_blow` | gerado (`CueLibrary`) | Arena, Blower, Cloudwhale, StormKing | mundo (3D com posição); peso 1 | 0,53 / 0,21 | tocava |
| `zap` | gerado (`CueLibrary`) | StormKing, Stormcloud, SynthAudio | mundo (3D com posição); peso 1; corte ×0,8 | 0,60 / 0,19 | tocava; agora também em SynthAudio |
| `villain_honk` | gerado (`CueLibrary`) | GooseFlock | mundo (3D com posição); peso 1 | 0,35 / 0,19 | tocava |
| `part_fall` | gerado (`CueLibrary`) | Centipede, RobotKing | mundo (3D com posição); peso 1 | 0,75 / 0,21 | tocava |
| `rocket_launch` | gerado (`CueLibrary`) | Rocket | mundo (3D com posição); peso 1 | 0,59 / 0,16 | novo neste cartão |
| `float` | gerado (`CueLibrary`) | LowGravity | mundo (3D com posição); peso 1 | 0,31 / 0,11 | novo neste cartão |
| `heart_lost` | gerado (`CueLibrary`) | SynthAudio | interface (sem eco, sem tom do lugar); peso 1 | 0,31 / 0,17 | novo neste cartão |
| `out_of_hearts` | gerado (`CueLibrary`) | SynthAudio | interface (sem eco, sem tom do lugar); peso 3 | 0,33 / 0,17 | novo neste cartão |
| `scene_open` | gerado (`CueLibrary`) | CutsceneDirector | interface (sem eco, sem tom do lugar); peso 1 | 0,26 / 0,15 | novo neste cartão |
| `scene_close` | gerado (`CueLibrary`) | CutsceneDirector | interface (sem eco, sem tom do lugar); peso 1 | 0,24 / 0,14 | novo neste cartão |
| `scene_pop` | gerado (`CueLibrary`) | CutsceneDirector | interface (sem eco, sem tom do lugar); peso 1 | 0,55 / 0,19 | novo neste cartão |
| `scene_puff` | gerado (`CueLibrary`) | CutsceneDirector | interface (sem eco, sem tom do lugar); peso 1 | 0,50 / 0,12 | novo neste cartão |
| `scene_move` | gerado (`CueLibrary`) | CutsceneDirector | interface (sem eco, sem tom do lugar); peso 1 | 0,36 / 0,09 | novo neste cartão |
| `scene_scurry` | gerado (`CueLibrary`) | CutsceneDirector | interface (sem eco, sem tom do lugar); peso 1 | 0,44 / 0,09 | novo neste cartão |
| `scene_wave` | gerado (`CueLibrary`) | CutsceneDirector | interface (sem eco, sem tom do lugar); peso 1 | 0,26 / 0,13 | novo neste cartão |
| `arena_start` | gerado (`CueLibrary`) | Arena, SynthAudio | mundo (3D com posição); peso 3 | 0,74 / 0,21 | novo neste cartão |
| `item_switch` | gerado (`CueLibrary`) | ItemBar, SynthAudio | interface (sem eco, sem tom do lugar); peso 1 | 0,44 / 0,20 | tocava |
| `jetpack_puff` | gerado (`CueLibrary`) | JetpackTool | mundo (3D com posição); peso 1 | 0,52 / 0,16 | tocava |
| `ice_shot` | gerado (`CueLibrary`) | IceRayTool | mundo (3D com posição); peso 1 | 0,57 / 0,21 | tocava |
| `magnet_pull` | gerado (`CueLibrary`) | MagnetTool | mundo (3D com posição); peso 1 | 0,57 / 0,24 | tocava |
| `boomerang_throw` | gerado (`CueLibrary`) | BoomerangTool | mundo (3D com posição); peso 1 | 0,31 / 0,16 | tocava |
| `paint_shot` | gerado (`CueLibrary`) | PaintTool | mundo (3D com posição); peso 1 | 0,44 / 0,23 | tocava |
| `paint_splat` | gerado (`CueLibrary`) | PaintBall, SynthAudio | mundo (3D com posição); peso 1; corte ×0,85 | 0,81 / 0,28 | tocava; agora também em SynthAudio |
| `blower_gust` | gerado (`CueLibrary`) | BlowerTool | mundo (3D com posição); peso 1 | 0,45 / 0,14 | tocava |
| `dive` | gerado (`CueLibrary`) | PlayerMotor | mundo (3D com posição); peso 1 | 0,64 / 0,28 | tocava |
| `spin` | gerado (`CueLibrary`) | PlayerMotor | mundo (3D com posição); peso 1 | 0,39 / 0,21 | tocava |
| `slide` | gerado (`CueLibrary`) | PlayerMotor | mundo (3D com posição); peso 1 | 0,35 / 0,16 | tocava |
| `wall_jump` | gerado (`CueLibrary`) | PlayerMotor | mundo (3D com posição); peso 1 | 0,44 / 0,22 | tocava |
| `slam` | gerado (`CueLibrary`) | PlayerMotor, SynthAudio | mundo (3D com posição); peso 1; corte ×0,8 | 0,90 / 0,31 | tocava; agora também em SynthAudio |
| `dance_1` | gerado (`CueLibrary`) | PlayerMotor (Cue.DanceOf) | mundo (3D com posição); peso 1 | 0,44 / 0,26 | tocava |
| `dance_2` | gerado (`CueLibrary`) | PlayerMotor (Cue.DanceOf) | mundo (3D com posição); peso 1 | 0,44 / 0,26 | tocava |
| `dance_3` | gerado (`CueLibrary`) | PlayerMotor (Cue.DanceOf) | mundo (3D com posição); peso 1 | 0,44 / 0,27 | tocava |
| `dance_4` | gerado (`CueLibrary`) | PlayerMotor (Cue.DanceOf) | mundo (3D com posição); peso 1 | 0,44 / 0,26 | tocava |
| `step_grass` | gravado Kenney `Sfx/step_grass_0..3.wav` (reserva gerada) | SynthAudio (passo pelo chão) | mundo (3D com posição); peso 0,5 | 0,35 / 0,11 | tocava |
| `step_stone` | gravado Kenney `Sfx/step_stone_0..3.wav` (reserva gerada) | SynthAudio (passo pelo chão) | mundo (3D com posição); peso 0,5 | 0,46 / 0,16 | tocava |
| `step_wood` | gravado Kenney `Sfx/step_wood_0..3.wav` (reserva gerada) | SynthAudio (passo pelo chão) | mundo (3D com posição); peso 0,5 | 0,41 / 0,15 | tocava |
| `step_sand` | gerado (`CueLibrary`) | SynthAudio (passo pelo chão) | mundo (3D com posição); peso 0,5 | 0,28 / 0,12 | tocava |
| `step_snow` | gravado Kenney `Sfx/step_snow_0..3.wav` (reserva gerada) | SynthAudio (passo pelo chão) | mundo (3D com posição); peso 0,5 | 0,36 / 0,08 | tocava |
| `step_metal` | gerado (`CueLibrary`) | SynthAudio (passo pelo chão) | mundo (3D com posição); peso 0,5 | 0,30 / 0,06 | tocava |
| `step_water` | gerado (`CueLibrary`) | SynthAudio (passo pelo chão) | mundo (3D com posição); peso 0,5 | 0,38 / 0,14 | tocava |
| `land_hard` | gerado (`CueLibrary`) | SynthAudio (queda acima de 10 m/s) | mundo (3D com posição); peso 1; corte ×0,8 | 0,90 / 0,29 | tocava |
| `dash` | gerado (`CueLibrary`) | PlayerMotor | mundo (3D com posição); peso 1 | 0,59 / 0,24 | tocava |
| `roll` | gerado (`CueLibrary`) | PlayerMotor | mundo (3D com posição); peso 1 | 0,59 / 0,19 | tocava |
| `grab` | gerado (`CueLibrary`) | Ladder | mundo (3D com posição); peso 1 | 0,52 / 0,17 | tocava |
| `climb` | gerado (`CueLibrary`) | Ladder, SynthAudio | mundo (3D com posição); peso 0,5 | 0,37 / 0,09 | tocava |
| `zipline` | gerado (`CueLibrary`) | Zipline | mundo (3D com posição); peso 1 | 0,49 / 0,13 | tocava |
| `swing` | gerado (`CueLibrary`) | SwingRope | mundo (3D com posição); peso 1 | 0,45 / 0,13 | tocava |
| `hurt` | gerado (`CueLibrary`) | SynthAudio | mundo (3D com posição); peso 3 | 0,71 / 0,17 | tocava |
| `bubble_ready` | gerado (`CueLibrary`) | SynthAudio | mundo (3D com posição); peso 1 | 0,26 / 0,10 | tocava |
| `stamina_empty` | gerado (`CueLibrary`) | PlayerMotor | mundo (3D com posição); peso 1 | 0,47 / 0,18 | tocava |
| `secret_found` | gerado (`CueLibrary`) | Secret, SynthAudio | mundo (3D com posição); peso 3 | 0,35 / 0,10 | tocava |
| `wardrobe` | gerado (`CueLibrary`) | WardrobeScreen | mundo (3D com posição); peso 1 | 0,66 / 0,27 | tocava |
| `bipe_chirp` | gerado (`CueLibrary`) | Bipe, CutsceneDirector | mundo (3D com posição); peso 1 | 0,26 / 0,12 | tocava; agora também em CutsceneDirector |
| `bipe_happy` | gerado (`CueLibrary`) | Bipe | mundo (3D com posição); peso 1 | 0,26 / 0,14 | tocava |
| `villain_notice` | gerado (`CueLibrary`) | — | mundo (3D com posição); peso 1 | 0,35 / 0,18 | **sem uso** (ver "O que continua mudo") |
| `weak_open` | gerado (`CueLibrary`) | Baddie | mundo (3D com posição); peso 1 | 0,29 / 0,09 | tocava |
| `weak_close` | gerado (`CueLibrary`) | Baddie | mundo (3D com posição); peso 1 | 0,20 / 0,06 | tocava |
| `villain_trapped` | gerado (`CueLibrary`) | — | mundo (3D com posição); peso 1 | 0,48 / 0,21 | **sem uso** (ver "O que continua mudo") |
| `villain_captured` | gerado (`CueLibrary`) | Baddie, SynthAudio | mundo (3D com posição); peso 3 | 0,79 / 0,16 | tocava |
| `boss_sting` | gerado (`CueLibrary`) | SynthAudio | mundo (3D com posição); peso 3; corte ×0,85 | 0,90 / 0,23 | tocava |
| `saw` | gerado (`CueLibrary`) | SawRun | mundo (3D com posição); peso 1 | 0,38 / 0,14 | tocava |
| `hammer` | gerado (`CueLibrary`) | Drawbridge, Hammers, SynthAudio | mundo (3D com posição); peso 1; corte ×0,8 | 0,90 / 0,27 | tocava; agora também em Drawbridge, SynthAudio |
| `lift` | gerado (`CueLibrary`) | CastleGate, Lift, LiftPads, MovingPlatform | mundo (3D com posição); peso 1 | 0,42 / 0,13 | tocava; agora também em CastleGate, MovingPlatform |
| `door` | gravado Kenney `Sfx/door_0.wav` (reserva gerada) | SecretDoor | mundo (3D com posição); peso 1 | 0,77 / 0,16 | tocava |
| `plate` | gerado (`CueLibrary`) | PressurePlate | mundo (3D com posição); peso 1 | 0,57 / 0,12 | tocava |
| `conveyor` | gerado (`CueLibrary`) | AutoStairs, Conveyor, SynthAudio | mundo (3D com posição); peso 1; pausa 0,4 s | 0,26 / 0,06 | tocava; agora também em AutoStairs, SynthAudio |
| `creature_escape` | gerado (`CueLibrary`) | SynthAudio | mundo (3D com posição); peso 1 | 0,40 / 0,16 | tocava |
| `ui_open` | gravado Kenney `Sfx/ui_open_0.wav` (reserva gerada) | GameApp, PauseMenu, WorldMap | interface (sem eco, sem tom do lugar); peso 1 | 0,26 / 0,14 | tocava; agora também em PauseMenu, WorldMap |
| `ui_close` | gravado Kenney `Sfx/ui_close_0.wav` (reserva gerada) | GameApp, PauseMenu, WorldMap | interface (sem eco, sem tom do lugar); peso 1 | 0,26 / 0,14 | **estava mudo** (ninguém tocava); agora toca |

As 262 constantes `voice_<tipo>_<fala>` e as 36 `creature_<bicho>_<fala>` não estão linha a linha: são todas geradas pelas duas tabelas
(`CueLibrary.Voices` e `CueLibrary.Creatures`), todas tocam (`BaddieVoice`, `Creature`) e todas passam no teste de pico e média.

## Mecânicas (todas as registradas)

"Sons" lista o que a classe (e as classes de que herda) toca. `loop:` é fonte de lugar (`Game.Audio.Loop`). `voz` é `BaddieVoice`.

| Mecânica | Classe | Sons | Situação |
|---|---|---|---|
| `ability` | AbilityPickup | PowerUp | tocava |
| `airship` | Airship | Gong, Whoosh | tocava |
| `arena` | Arena | ArenaStart, MissionDone, Respawn, Rumble, VillainBlow, VillainCharge | tocava; novo: ArenaStart |
| `autostairs` | AutoStairs | Conveyor, Whoosh | tocava; novo: Conveyor |
| `balcony` | Balcony | — | muda de propósito: cenário parado |
| `balloonist` | Balloonist | BubbleCatch, BubblePop, Clank, Hiss, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `balloons` | Balloons | Chime, Land, Whoosh | tocava |
| `bat` | CaveBat | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainScreech, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `beaver` | Beaver | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `bee` | ZigzagBee | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainBuzz, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `bigroller` | BigRoller | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `birdline` | BirdLine | Tweet, Whoosh | tocava |
| `blinkpads` | BlinkPads | Tick, Whoosh | tocava |
| `block` | Block | — | muda de propósito: cenário parado |
| `blower` | Blower | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainBlow, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `bomber` | Bomber | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `bonfire` | Bonfire | Crackle, Whoosh | tocava |
| `bookcase` | Bookcase | Door | tocava |
| `boss` | Boss | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_armadillo` | ArmadilloKing | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_bird` | BirdQueen | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_bull` | BullKing | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_duo` | DuoKings | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_eagle` | EagleKing | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainLand, VillainScreech, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_flower` | FlowerQueen | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_frog` | FrogKing | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_glow` | GlowQueen | BubbleCatch, BubblePop, Clank, PowerUp, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_magma` | MagmaKing | Bloop, BubbleCatch, BubblePop, Clank, Crackle, Hiss, Respawn, Rumble, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_robot` | RobotKing | BubbleCatch, BubblePop, Clank, PartFall, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_slime` | SlimeKing | Bloop, BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_storm` | StormKing | BubbleCatch, BubblePop, Clank, Respawn, Rumble, ShellBlock, VillainBlow, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, Zap, voz | tocava |
| `boss_worm` | WormQueen | BubbleCatch, BubblePop, Clank, Respawn, Rumble, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boss_yeti` | YetiKing | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `boulder` | Boulder | Rumble | tocava |
| `bouncy` | Bouncy | Spring | tocava |
| `brazier` | Brazier | Crackle, Whoosh | tocava |
| `bridge` | Bridge | PowerUp | tocava |
| `button` | BigButton | Clank | tocava |
| `buttonbridge` | ButtonBridge | Chime, Clank, Tick, Whoosh | tocava |
| `cablecar` | CableCar | Clank, Gong, Whoosh | tocava |
| `cactus` | Cactus | Land | tocava |
| `campfire` | Campfire | Collect, Crackle, PowerUp, loop:fire | tocava |
| `cannon` | Cannon | Boom, Clank, Crack | tocava |
| `castle` | Castle | — | muda de propósito: conjunto: os sons vêm das peças (portão, ponte levadiça, alavanca, tochas) |
| `castlegate` | CastleGate | Clank, Lift | **estava muda**; agora toca |
| `castlelever` | CastleLever | UiTap | tocava |
| `castleroof` | CastleRoof | — | muda de propósito: cenário parado |
| `castletower` | CastleTower | — | muda de propósito: cenário parado |
| `castlewall` | CastleWall | — | muda de propósito: cenário parado |
| `cave` | Cave | — | muda de propósito: conjunto de `cavepart`; o som é o fundo de caverna da zona |
| `cavepart` | CavePart | — | muda de propósito: só o teto some (visual) |
| `centipede` | Centipede | BubbleCatch, BubblePop, Clank, PartFall, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `chainlift` | ChainLift | Clank, Gong, Whoosh | tocava |
| `charger` | Charger | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `chaser` | Villain | BubbleCatch, MissionStep, PowerUp, Respawn, voz | tocava |
| `chasm` | Chasm | Whoosh | tocava |
| `checkpoint` | Checkpoint | Checkpoint | tocava |
| `chest` | Chest | CollectBig | tocava |
| `cloudbounce` | CloudBounce | Spring | tocava |
| `cloudwhale` | Cloudwhale | BubbleCatch, BubblePop, Clank, Hiss, Respawn, ShellBlock, VillainBlow, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `collectible` | Collectible | Collect, CollectBig | tocava |
| `conveyor` | Conveyor | Conveyor, Whoosh | tocava |
| `courtyard` | Courtyard | — | muda de propósito: cenário parado |
| `crab` | Crab | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `cracked` | CrackedFloor | PowerUp | tocava |
| `crank` | Crank | Clank, MissionStep | tocava |
| `crankbridge` | CrankBridge | Clank, Whoosh | tocava |
| `crate` | Crate | PowerUp | tocava |
| `creature` | Creature | BubblePop, CreatureVoice | tocava; novo: CreatureVoice |
| `crumble` | Crumble | Crack, Rumble | tocava |
| `deck` | Deck | — | muda de propósito: cenário parado |
| `diver` | DiveHawk | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainLand, VillainScreech, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `dragonfly` | Dragonfly | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainBuzz, VillainCaptured, VillainDash, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `drawbridge` | Drawbridge | Clank, Creak, Hammer | **estava muda**; agora toca |
| `droptiles` | FallingTiles | Crack, Rumble | tocava |
| `dungeon` | Dungeon | Clank | **estava muda**; agora toca |
| `factory` | Factory | — | muda de propósito: conjunto: esteira e prensas têm som nas peças próprias |
| `flameline` | FlameJets | Crackle, Whoosh | tocava |
| `floatrocks` | FloatRocks | Whoosh | tocava |
| `flock` | Flock | Tweet, Whoosh | tocava |
| `flyfish` | Flyfish | Bloop, BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, Splash, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `fuelpad` | FuelPad | PowerUp | tocava |
| `gapbridge` | GapBridge | — | muda de propósito: ponte parada (as pontas só balançam no desenho) |
| `gate` | Gate | Clank, Rumble | tocava |
| `gear` | Gear | Collect, CollectBig | tocava |
| `geese` | GooseFlock | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainHonk, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `geyser` | Geyser | Rumble, Splash, Whoosh | tocava |
| `ghost` | Ghost | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `ghostbridge` | GhostBridge | Chime, Whoosh | tocava |
| `giant` | Giant | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainLand, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `golem` | Golem | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainLand, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `gong` | Gong | Gong | tocava |
| `gull` | ThiefGull | BubbleCatch, BubblePop, Clank, Collect, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainScreech, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `gust` | Gust | Hiss, Whoosh | tocava |
| `gustcorridor` | GustCorridor | Whoosh | tocava |
| `hall` | Hall | — | muda de propósito: cenário parado |
| `hammers` | Hammers | Hammer, Tick, Whoosh | tocava |
| `hazard` | Hazard | — | muda de propósito: encostar chama `Player.Respawn()`, que toca `respawn` |
| `headwind` | HeadWind | loop:gust | **estava muda**; agora toca |
| `heart` | Heart | Collect, CollectBig | tocava |
| `heavy` | HeavyButton | Checkpoint | tocava |
| `hider` | Hider | BubblePop | tocava |
| `hooded` | Hooded | Deliver | tocava |
| `hopper` | Hopper | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `hotfloor` | HotFloor | Sizzle, Tick, Whoosh | tocava |
| `house` | House | — | muda de propósito: cenário parado |
| `ice` | Ice | — | muda de propósito: chão: o passo já muda pelo chão |
| `icebridge` | IceBridge | Chime, Crack, Splash, Whoosh | tocava |
| `icicle` | Icicle | Crack | tocava |
| `itempickup` | ItemPickup | PowerUp | tocava |
| `jetpack` | Jetpack | PowerUp | tocava |
| `knight` | Knight | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `ladder` | Ladder | Climb, Grab | tocava |
| `lamppost` | LampPost | Crackle, Whoosh | tocava |
| `lantern` | Lantern | Collect, Whoosh | tocava |
| `lava` | Lava | Bloop, Whoosh, loop:lavapool | tocava |
| `lavafall` | LavaFall | Sizzle, Splash, Whoosh | tocava |
| `lavahop` | LavaHop | Bloop, Splash, Whoosh | tocava |
| `lavariver` | LavaRiver | Whoosh, loop:lavapool | tocava; novo: loop:lavapool |
| `lavatide` | LavaTide | Rumble, Whoosh | tocava |
| `leafride` | LeafRide | Whoosh | tocava |
| `lever` | Lever | Clank | tocava |
| `lift` | Lift | Lift | tocava |
| `liftpads` | LiftPads | Lift, Whoosh | tocava |
| `lighthouse` | Lighthouse | — | muda de propósito: cenário parado |
| `lilypad` | LilyPad | Splash | tocava |
| `logroll` | LogRoll | Creak, Tick, Whoosh | tocava |
| `lowgravity` | LowGravity | Float | **estava muda**; agora toca |
| `magma` | MagmaBlob | Bloop, BubbleCatch, BubblePop, Clank, Crackle, Hiss, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `medic` | Medic | BubbleCatch, BubblePop, Clank, HealChime, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `mill` | MillTower | — | muda de propósito: cenário parado (as pás giram só no desenho) |
| `mimic` | Mimic | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainCharge, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `mine` | Mine | — | muda de propósito: cenário parado |
| `mirror` | Mirror | — | muda de propósito: abre o guarda-roupa, que toca `ui_open` |
| `mole` | Mole | BubbleCatch, BubblePop, Clank, MoleDig, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainLand, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `monkey` | Monkey | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `mood` | MoodZone | — | muda de propósito: zona invisível: troca o fundo e a música |
| `mud` | Mud | Bloop, Splash | tocava |
| `narrowpath` | NarrowPath | Whoosh | tocava |
| `nut` | Nut | Collect, CollectBig | tocava |
| `octopus` | Octopus | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, Splash, VillainCaptured, VillainDizzy, VillainLand, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `owl` | NightOwl | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainHoot, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `patrol` | Villain | BubbleCatch, MissionStep, PowerUp, Respawn, voz | tocava |
| `pen` | Pen | Deliver | tocava |
| `pendulums` | Pendulums | Whoosh | tocava |
| `penguin` | Penguin | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `pickpocket` | Pickpocket | BubbleCatch, BubblePop, Clank, Collect, Respawn, ShellBlock, VillainCaptured, VillainDash, VillainDizzy, VillainScreech, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `pillars` | Pillars | Whoosh | tocava |
| `plankrun` | PlankRun | Chime, Crack, Creak, Whoosh | tocava |
| `plate` | PressurePlate | Plate | tocava |
| `platform` | MovingPlatform | Lift | **estava muda**; agora toca |
| `popper` | Popper | BubbleCatch, BubblePop, Clank, ConfettiPop, Hiss, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `powerup` | PowerUp | PowerUp | tocava |
| `puffer` | Puffer | Bloop, BubbleCatch, BubblePop, Clank, Hiss, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `pushcrate` | PushCrate | Land, Rumble | tocava |
| `pyramid` | Pyramid | — | muda de propósito: cenário parado |
| `quicksand` | Quicksand | Splash | tocava |
| `racer` | Racer | Checkpoint, MissionDone, MissionStep, PowerUp | tocava |
| `rainbow` | RainbowBridge | BubblePop, Chime, Tick, Whoosh | tocava |
| `ridesaucer` | RideSaucer | Jump, PowerUp | tocava |
| `rocket` | Rocket | RocketLaunch, Rumble | **estava muda**; agora toca |
| `roller` | Roller | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `ropebridge` | RopeBridge | Creak | **estava muda**; agora toca |
| `sanctuary` | Sanctuary | PowerUp | tocava |
| `sandshark` | Sandshark | BubbleCatch, BubblePop, Clank, Respawn, Rumble, ShellBlock, VillainCaptured, VillainDizzy, VillainLand, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `sandwind` | SandWind | Hiss, Whoosh | tocava |
| `saucer` | Saucer | Deliver | tocava |
| `sawrun` | SawRun | Saw, Tick, Whoosh | tocava |
| `secret` | Secret | SecretFound | tocava |
| `secretdoor` | SecretDoor | Door | tocava |
| `ship` | Ship | — | muda de propósito: cenário parado |
| `sidewind` | SideWind | Hiss, Whoosh | tocava |
| `snowball` | Snowball | Land, Spring | tocava |
| `snowman` | Snowman | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `soapbubbles` | SoapBubbles | Bloop, BubbleCatch, BubblePop, Whoosh | tocava |
| `songblocks` | SongBlocks | BubblePop, Chime, Whoosh | tocava |
| `spider` | CaveSpider | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `spinbridge` | SpinBridge | Clank, Tick, Whoosh | tocava |
| `spinpads` | SpinPads | Whoosh | tocava |
| `spitter` | CannonPlant | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `spring` | Spring | Spring | tocava |
| `stack` | StackTower | BubbleCatch, BubblePop, Clank, Respawn, Rumble, ShellBlock, VillainCaptured, VillainDizzy, VillainLand, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `standtorch` | StandTorch | Crackle, Whoosh | tocava |
| `sticky` | Sticky | Splash | tocava |
| `stormcloud` | Stormcloud | BubbleCatch, BubblePop, Clank, Respawn, Rumble, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, Zap, voz | tocava |
| `stumps` | Stumps | — | muda de propósito: cenário parado |
| `sumo` | Sumo | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDash, VillainDizzy, VillainLand, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `swaybridge` | SwayBridge | Creak, Whoosh | tocava |
| `swing` | SwingRope | Swing | tocava |
| `tailwind` | TailWind | loop:gust | **estava muda**; agora toca |
| `thief` | Thief | BubbleCatch, Collect, Deliver, VillainDizzy, VoiceMonkeyWarn | tocava; novo: VillainDizzy, VoiceMonkeyWarn |
| `torch` | Torch | Crackle, Whoosh | tocava |
| `tossers` | Tossers | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainLand, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `tower` | Tower | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `trampolines` | Trampolines | Spring, Whoosh | tocava |
| `treevillage` | TreeVillage | — | muda de propósito: cenário parado |
| `tunnel` | Tunnel | — | muda de propósito: só o teto some (visual) |
| `twins` | Twins | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `updraft` | Updraft | loop:wind | **estava muda**; agora toca |
| `voidwind` | VoidWind | Whoosh | tocava |
| `vortexlift` | VortexLift | Whoosh | tocava |
| `vulture` | Vulture | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, VillainScreech, WeakClose, WeakOpen, Whoosh, voz | tocava |
| `waterwheel` | WaterWheel | Clank, loop:water | tocava; novo: loop:water |
| `whirlwind` | Whirlwind | loop:gust | **estava muda**; agora toca |
| `whistler` | Whistler | BubbleCatch, BubblePop, Clank, Respawn, ShellBlock, VillainCaptured, VillainDizzy, WeakClose, WeakOpen, Whistle, Whoosh, voz | tocava |
| `windferry` | WindFerry | Whoosh | tocava |
| `windmill` | Windmill | Clank | tocava |
| `workshop` | Workshop | PowerUp, UiTap | tocava |
| `zipline` | Zipline | Zipline | tocava |
| `zone` | Zone | — | muda de propósito: gatilho invisível de missão |

Também ganharam som sem mudar de linha na tabela (já tocavam alguma coisa pela classe base): pêndulos (`whoosh` ao cruzar o meio, só o de perto),
escada rolante (`conveyor`), rio de lava (`loop:lavapool`), roda-d'água (`loop:water`), túneis de vento (`loop:gust`), ponte de cordas
(`creak` enquanto a criança anda nela), plataforma que anda (`lift` ao sair de cada parada).

## O que continua mudo, e por quê

- `villain_notice` e `villain_trapped` (constantes): sobraram de antes das vozes por tipo. Hoje quem toca é `voice_<tipo>_notice` e
  `voice_<tipo>_trapped`. Ficam na biblioteca (têm som e passam nos testes); nada no jogo as pede.
- 27 mecânicas de cenário parado ou gatilho invisível (tabela acima, "muda de propósito").
- `lookat` nas cenas; `InventoryChanged`, `ZoneEntered`, `InputDeviceChanged` nos eventos.
- Painel dos pais e o interior da tela de amigos.
- Passos de areia, metal e água continuam gerados: a Kenney não tem passo desses chãos nos pacotes baixados.

## Sons gravados

22 arquivos em `Assets/Bento/Resources/Sfx`, todos da Kenney (CC0), dos pacotes Impact Sounds, Interface Sounds e RPG Audio.
Origem arquivo a arquivo e licenças: `docs/licenses/sons-kenney.md`. `CueLibrary.Get` usa a gravação quando existe (com eco de caverna,
aplica o mesmo eco numa cópia) e cai no som gerado se o arquivo sumir. Convertidos com `tools/sfx-kenney.sh` (mono, 44,1 kHz, 16 bits,
pico fixo: grama −6 dB, outros passos −9 dB, clique −8 dB, abrir e fechar −12 dB, porta −6 dB, rangido −10 dB).

## Como foi medido (ninguém ouviu)

- Gravações (Kenney, músicas, narração): `ffprobe` para a duração e `ffmpeg -af volumedetect` para pico e média.
- Sons e músicas gerados: um programinha fora do repositório carrega `Bento.Core.dll` (o mesmo que `tools/check.sh` compila), chama
  `CueLibrary.Samples` e `Music.BuildTune`, calcula pico, média (RMS), duração e o salto entre a última e a primeira amostra, e grava WAV
  para o `ffmpeg` medir também por faixa de frequência (acima de 250 Hz as geradas ficaram entre −22,4 e −23,9 dB; as gravadas, entre −21,7 e −25,7 dB).
- Os testes `Som103SoundTests` repetem as medidas de pico, média, duração e emenda dentro do Unity.
- O que isso **não** diz: se as melodias geradas são bonitas, se a voz de cada bicho lembra o bicho, se os passos gravados combinam com o
  ritmo do boneco, e como tudo soa no alto-falante do iPad. Isso só ouvindo.
