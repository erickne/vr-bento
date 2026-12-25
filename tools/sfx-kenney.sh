#!/bin/bash
# Converte os sons da Kenney escolhidos para WAV mono 44,1 kHz 16 bits, com pico fixo e fim suave.
# uso: convert.sh <pasta dos pacotes extraídos> <pasta de saída>
set -eu
SRC="$1"; OUT="$2"; mkdir -p "$OUT"
one() { # origem, destino, pico em dB, duração máxima (s)
  local in="$SRC/$1" out="$OUT/$2.wav" peak="$3" max="$4"
  local dur; dur=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$in")
  local st; st=$(python3 -I -c "print(max(0.0, min($dur, $max) - 0.03))")
  local chain="afade=t=out:st=${st}:d=0.03"
  local cur; cur=$(ffmpeg -hide_banner -nostats -i "$in" -ac 1 -t "$max" -af "$chain,volumedetect" -f null - 2>&1 | sed -n 's/.*max_volume: \([-0-9.]*\) dB/\1/p')
  local gain; gain=$(python3 -I -c "print(round($peak - ($cur), 2))")
  ffmpeg -hide_banner -loglevel error -y -i "$in" -ac 1 -ar 44100 -t "$max" -af "$chain,volume=${gain}dB" -c:a pcm_s16le "$out"
  echo "$2.wav <- $1 (ganho ${gain} dB)"
}
for i in 0 1 2 3; do
  one "x-impact-sounds/Audio/footstep_grass_00$i.ogg" "step_grass_$i" -6 0.40
  one "x-impact-sounds/Audio/footstep_concrete_00$i.ogg" "step_stone_$i" -9 0.12
  one "x-impact-sounds/Audio/footstep_wood_00$i.ogg" "step_wood_$i" -9 0.25
  one "x-impact-sounds/Audio/footstep_snow_00$i.ogg" "step_snow_$i" -9 0.36
done
one "x-interface-sounds/Audio/click_001.ogg" "ui_tap_0" -8 0.10
one "x-interface-sounds/Audio/open_001.ogg" "ui_open_0" -12 0.15
one "x-interface-sounds/Audio/close_001.ogg" "ui_close_0" -12 0.15
one "x-rpg-audio/Audio/doorOpen_1.ogg" "door_0" -6 0.92
one "x-rpg-audio/Audio/creak1.ogg" "creak_0" -8 0.66
one "x-rpg-audio/Audio/creak2.ogg" "creak_1" -8 0.83
