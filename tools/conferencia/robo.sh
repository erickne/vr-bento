#!/bin/bash
# Robô que joga: roda o teste ConferenciaRoboPlayTests no Unity só nas fases que mudaram, fotografa pontos fixos em 4:3 (iPad) e em
# tela larga (iPhone), mede o que dá e monta as folhas de fotos. Uso: robo.sh <pasta do resultado> [base] [fases a,b]
# O Unity só roda segurando uma vaga (unity-slot.sh; BENTO_UNITY_SLOT escolhe o caminho). Nunca usa save nem aparelho.
set -u
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; RES="${1:?pasta}"; FASES="${3:-}"
UNITY="/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/MacOS/Unity"
SLOT="${BENTO_UNITY_SLOT:-/private/tmp/claude-501/s/229449644801/scratchpad/unity-slot.sh}"
LARG=$(python3 -c "import json;print(json.load(open('$ROOT/docs/conferencia/config.json'))['revisor']['imagem_largura'])")
if [ -z "$FASES" ]; then # as fases que mudaram; sem nada claro, a fase 1 e a quinta
  FASES="$(grep -oE 'Stories/[^/]+/levels/[a-z0-9-]+\.json' "$RES/mudados.txt" 2>/dev/null | sed 's|.*/||; s|\.json||' | grep -v '^amostra' | sort -u | head -12 | paste -sd, -)"
  [ -z "$FASES" ] && FASES="floresta-1,pantano-1"
fi
echo "robô: fases $FASES"
OUT="$RES/robo"; mkdir -p "$OUT" "$RES/folhas"
[ -d "$ROOT/Library" ] || { echo "FALHA     robô: sem Library (copie com: cp -Rc <checkout>/Library $ROOT/Library)"; exit 1; }
IGN=$(python3 -c "import json;print(','.join(json.load(open('$ROOT/docs/conferencia/config.json'))['robo']['ignorar_cortado_prefixos']))")
run() { BENTO_CONF_IGNORAR="$IGN" BENTO_CONF_DIR="$OUT" BENTO_CONF_FASES="$FASES" "$UNITY" -batchmode -projectPath "$ROOT" -runTests -testPlatform PlayMode \
  -assemblyNames Bento.Tests.PlayMode -testFilter ConferenciaRoboPlayTests -testResults "$OUT/resultado.xml" -logFile "$OUT/unity.log" >/dev/null 2>&1; }
T0=$(date +%s)
if [ -x "$SLOT" ]; then "$SLOT" bash -c "$(declare -f run); ROOT='$ROOT'; UNITY='$UNITY'; OUT='$OUT'; FASES='$FASES'; IGN='$IGN'; run"; else
  for i in $(seq 1 480); do mkdir /private/tmp/bento-unity.lock 2>/dev/null && break; sleep 5; done; trap 'rmdir /private/tmp/bento-unity.lock 2>/dev/null' EXIT; run; fi
[ -s "$OUT/medidas.jsonl" ] || { echo "FALHA     robô: o Unity não gerou medidas (veja $OUT/unity.log)"; grep -E "error CS|Exception" "$OUT/unity.log" | sort -u | head -5; exit 1; }
cp "$OUT/robo-registro.txt" "$RES/robo-registro.txt"
# fotos → folhas por tela, com nome ponto@fase embaixo de cada foto
for tela in ipad iphone; do
  ls "$OUT/$tela"/*.ppm >/dev/null 2>&1 || continue
  for f in "$OUT/$tela"/*.ppm; do magick "$f" -resize "${LARG}x" "${f%.ppm}.jpg" && rm -f "$f"; done
  ls "$OUT/$tela"/*.jpg | split -l 12 - "$OUT/$tela/lote-"
  for l in "$OUT/$tela"/lote-*; do
    magick montage -font /System/Library/Fonts/Helvetica.ttc -label '%t' -pointsize 14 -tile 4x -geometry +4+4 $(cat "$l") "$RES/folhas/$tela-$(basename "$l" | sed 's/lote-//').jpg"; rm -f "$l"
  done
done
python3 - "$OUT/medidas.jsonl" <<'PY'
import json, sys
ms = [json.loads(l) for l in open(sys.argv[1]) if l.strip()]
ruins = [m for m in ms if not m["ok"]]
for m in ruins: print("FALHA     robô: %s %s %s@%s: %s" % (m["tela"], m["tipo"], m["o_que"], m["fase"], m["detalhe"]))
print("%s         robô: %d medidas, %d falhas" % ("FALHA" if ruins else "OK", len(ms), len(ruins)))
sys.exit(1 if ruins else 0)
PY
RC=$?; echo "robô levou $(( $(date +%s) - T0 )) s"; exit $RC
