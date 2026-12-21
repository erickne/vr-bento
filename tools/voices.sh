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
speak intro "Oi! Eu sou o Bipe. Minha nave caiu, e eu perdi umas peças. Os bichos da floresta guardaram o motor. Siga os sons para encontrar cada um deles!"
speak achou "Você achou! Agora pegue a peça."
speak peca "Boa! Mais uma peça do motor."
speak completo "Incrível! O motor está completo. Você é um ótimo ajudante!"
