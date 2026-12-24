#!/bin/bash
# Fotografa uma fase rodando o jogo de verdade. Uso: tools/shot.sh <fase> <pasta de saída> [historinha]
# Sem historinha vale a nave do Bipe; com ela (ex.: espaco) o jogo abre já nessa historinha.
# Gera <pasta>/<fase>-play.png (com HUD), -wide0..4.png (vistas gerais sem HUD) e -walk0..2.png. Leva 1 a 2 minutos.
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/MacOS/Unity"
LEVEL="${1:?fase}"; DEST="${2:?pasta}"; STORY="${3:-}"; mkdir -p "$DEST"
LOCK="/private/tmp/bento-unity.lock"
for i in $(seq 1 480); do mkdir "$LOCK" 2>/dev/null && break; sleep 5; done
trap 'rmdir "$LOCK" 2>/dev/null' EXIT
BENTO_SHOT="$DEST/$LEVEL.ppm" BENTO_LEVEL="$LEVEL" BENTO_STORY="$STORY" "$UNITY" -batchmode -projectPath "$ROOT" -runTests -testPlatform PlayMode \
  -assemblyNames Bento.Tests.PlayMode -testFilter AppSmokePlayTests -testResults "$DEST/$LEVEL.xml" -logFile "$DEST/$LEVEL.log" >/dev/null 2>&1
[ -s "$DEST/$LEVEL.ppm" ] || { echo "SHOT FALHOU (veja $DEST/$LEVEL.log)"; grep -E "error CS|Exception" "$DEST/$LEVEL.log" | sort -u | head -10; exit 1; }
magick "$DEST/$LEVEL.ppm" "$DEST/$LEVEL-play.png"
for v in wide0 wide1 wide2 wide3 wide4 walk0 walk1 walk2; do [ -s "$DEST/$LEVEL.ppm.$v.ppm" ] && magick "$DEST/$LEVEL.ppm.$v.ppm" -resize 960x "$DEST/$LEVEL-$v.png"; done
echo "SHOT OK: $DEST/$LEVEL-play.png e as vistas -wide*.png, -walk*.png (os .ppm brutos ficam na pasta)"
