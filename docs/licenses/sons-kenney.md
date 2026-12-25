# Sons gravados (cartão 103)

Todos da Kenney (https://kenney.nl), licença CC0 1.0, baixados do site oficial em 2026-12-25 pelo botão de download de cada pacote.
A licença de cada pacote está nesta pasta. Os arquivos ficam em `Assets/Bento/Resources/Sfx/<som>_<versão>.wav`.
`tools/sfx-kenney.sh <pacotes extraídos> <saída>` refaz a conversão: mono, 44,1 kHz, 16 bits, corte no tempo máximo com 30 ms de
fim suave e pico fixo. Nada foi misturado nem alterado além disso. O resto dos sons do jogo é gerado por código (`CueLibrary`).

| Arquivo no jogo | Arquivo do pacote | Pacote | Licença | Pico |
|---|---|---|---|---|
| `step_grass_0..3.wav` | `Audio/footstep_grass_000..003.ogg` | Impact Sounds 1.0 (https://kenney.nl/assets/impact-sounds) | `kenney-impact-sounds-license.txt` | −6 dB |
| `step_stone_0..3.wav` | `Audio/footstep_concrete_000..003.ogg` | Impact Sounds 1.0 | `kenney-impact-sounds-license.txt` | −9 dB |
| `step_wood_0..3.wav` | `Audio/footstep_wood_000..003.ogg` | Impact Sounds 1.0 | `kenney-impact-sounds-license.txt` | −9 dB |
| `step_snow_0..3.wav` | `Audio/footstep_snow_000..003.ogg` | Impact Sounds 1.0 | `kenney-impact-sounds-license.txt` | −9 dB |
| `ui_tap_0.wav` | `Audio/click_001.ogg` | Interface Sounds 1.0 (https://kenney.nl/assets/interface-sounds) | `kenney-interface-sounds-license.txt` | −8 dB |
| `ui_open_0.wav` | `Audio/open_001.ogg` | Interface Sounds 1.0 | `kenney-interface-sounds-license.txt` | −12 dB |
| `ui_close_0.wav` | `Audio/close_001.ogg` | Interface Sounds 1.0 | `kenney-interface-sounds-license.txt` | −12 dB |
| `door_0.wav` | `Audio/doorOpen_1.ogg` | RPG Audio (https://kenney.nl/assets/rpg-audio) | `kenney-rpg-audio-license.txt` | −6 dB |
| `creak_0.wav`, `creak_1.wav` | `Audio/creak1.ogg`, `Audio/creak2.ogg` | RPG Audio | `kenney-rpg-audio-license.txt` | −10 dB |

A Kenney não tem pacote de música de fundo (só o "Music Jingles", de vinhetas curtas, que não entrou): as músicas novas deste cartão
são geradas por código (`Music.Generated`). As músicas gravadas que já existiam continuam listadas em `Assets/Bento/Resources/Music/CREDITOS.md`.
