#!/bin/sh
# Gera as falas do Bipe com a voz em português do macOS.
set -e
out="$(dirname "$0")/../Assets/VrBento/Resources/Voice"
mkdir -p "$out"
speak() {
  say -v Luciana -r 165 -o "$out/tmp.aiff" "$2"
  afconvert -f WAVE -d LEI16@22050 -c 1 "$out/tmp.aiff" "$out/$1.wav"
  rm "$out/tmp.aiff"
}
# As falas ficam em Assets/VrBento/Resources/Story/lines.txt (id|título|texto); o jogo mostra o texto na tela.
while IFS='|' read -r id title text; do
  [ -n "$id" ] && speak "$id" "$text"
done < "$(dirname "$0")/../Assets/VrBento/Resources/Story/lines.txt"
