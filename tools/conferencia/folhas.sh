#!/bin/bash
# Monta as folhas de fotos (12 por folha, com o nome ponto@fase embaixo) a partir de <pasta>/robo/<tela>/*.ppm ou *.jpg.
# Folhas reduzidas (config revisor.folha_largura) para o revisor barato. Uso: folhas.sh <pasta do resultado>
set -u
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; RES="${1:?pasta}"; OUT="$RES/robo"
LARG=$(python3 -c "import json;print(json.load(open('$ROOT/docs/conferencia/config.json'))['revisor']['imagem_largura'])")
FOLHA=$(python3 -c "import json;print(json.load(open('$ROOT/docs/conferencia/config.json'))['revisor']['folha_largura'])")
mkdir -p "$RES/folhas"; rm -f "$RES"/folhas/*.jpg
for tela in ipad iphone; do
  ls "$OUT/$tela"/*.ppm >/dev/null 2>&1 && for f in "$OUT/$tela"/*.ppm; do magick "$f" -resize "${LARG}x" "${f%.ppm}.jpg" && rm -f "$f"; done
  ls "$OUT/$tela"/*.jpg >/dev/null 2>&1 || continue
  ls "$OUT/$tela"/*.jpg | split -l 12 - "$OUT/$tela/lote-"
  for l in "$OUT/$tela"/lote-*; do
    magick montage -font /System/Library/Fonts/Helvetica.ttc -label '%t' -pointsize 14 -tile 4x -geometry +4+4 $(cat "$l") miff:- | magick - -resize "${FOLHA}x>" -quality 70 "$RES/folhas/$tela-$(basename "$l" | sed 's/lote-//').jpg"; rm -f "$l"
  done
done
