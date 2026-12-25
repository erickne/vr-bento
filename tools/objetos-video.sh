#!/bin/zsh
# uso: video.sh <pasta dos quadros> <fase> <saida.mp4>
# Junta pasta/<fase>-antes e pasta/<fase>-depois lado a lado, com uma faixa de legenda em cima (o ffmpeg daqui
# não tem drawtext: a legenda é uma imagem feita pelo ImageMagick).
set -e
D=$1; F=$2; OUT=$3
[ -f "$D/$F-antes/f0000.ppm" ] && [ -f "$D/$F-depois/f0000.ppm" ] || { echo "faltam quadros em $D/$F-antes ou $D/$F-depois"; exit 1; }
W=$(magick identify -format %w "$D/$F-antes/f0000.ppm")
magick -size $((W*2))x44 xc:'#202020' -font /System/Library/Fonts/Helvetica.ttc -pointsize 26 -fill white \
  -gravity West -annotate +20+0 "ANTES  ($F)" -gravity Center -annotate +$((W/2))+0 "DEPOIS" "$D/$F-legenda.png"
ffmpeg -hide_banner -loglevel error -y -framerate 30 -i "$D/$F-antes/f%04d.ppm" -framerate 30 -i "$D/$F-depois/f%04d.ppm" \
  -loop 1 -framerate 30 -i "$D/$F-legenda.png" \
  -filter_complex "[0:v][1:v]hstack=inputs=2[v];[2:v][v]vstack=inputs=2:shortest=1[o]" -map "[o]" \
  -c:v libx264 -pix_fmt yuv420p -crf 20 "$OUT"
ls -la "$OUT"
