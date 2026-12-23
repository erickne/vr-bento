#!/bin/bash
# Roda os testes no Unity em modo batch. Uso: tools/test.sh [edit|play|all]  (padrão: all)
# Leva de 1 a 3 minutos. Saída: resumo e a lista dos testes que falharam. Código 0 só se tudo passar.
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/MacOS/Unity"
OUT="$ROOT/tools/.out"; mkdir -p "$OUT"
WHAT="${1:-all}"; STATUS=0
# A máquina só aguenta um Unity por vez: espera a vez (até 40 minutos).
LOCK="/private/tmp/bento-unity.lock"
for i in $(seq 1 480); do mkdir "$LOCK" 2>/dev/null && break; sleep 5; done
trap 'rmdir "$LOCK" 2>/dev/null' EXIT
run() { # EditMode|PlayMode
  local xml="$OUT/results-$1.xml" log="$OUT/unity-$1.log"
  : > "$xml"
  "$UNITY" -batchmode -nographics -projectPath "$ROOT" -runTests -testPlatform "$1" \
    -assemblyNames "Bento.Tests.$1" -testResults "$xml" -logFile "$log" >/dev/null 2>&1
  if [ ! -s "$xml" ]; then
    echo "$1: o Unity não gerou resultados. Erros de compilação ou projeto aberto em outro Unity:"
    grep -E "error CS|Scripts have compiler errors|another Unity instance" "$log" | sort -u | head -30
    STATUS=1; return
  fi
  python3 - "$xml" "$1" <<'PY' || STATUS=1
import sys, xml.etree.ElementTree as ET
root = ET.parse(sys.argv[1]).getroot()
print(f"{sys.argv[2]}: total={root.get('total')} passed={root.get('passed')} failed={root.get('failed')} skipped={root.get('skipped')}")
bad = [c for c in root.iter('test-case') if c.get('result') == 'Failed']
for c in bad:
    msg = (c.findtext('failure/message') or '').strip().replace('\n', ' ')[:400]
    print(f"  FALHOU {c.get('fullname')}: {msg}")
sys.exit(1 if bad else 0)
PY
}
[ "$WHAT" = edit ] || [ "$WHAT" = all ] && run EditMode
[ "$WHAT" = play ] || [ "$WHAT" = all ] && run PlayMode
[ $STATUS -eq 0 ] && echo "TEST OK" || echo "TEST FALHOU"
exit $STATUS
