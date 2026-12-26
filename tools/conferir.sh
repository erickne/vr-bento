#!/bin/bash
# Conferência curta antes de instalar. Termina em APROVADO ou REPROVADO e grava o resultado.
# Uso: tools/conferir.sh [--ref <commit>] [--base <commit>] [--fases a,b] [--tudo] [--sem-robo] [--sem-revisor]
#      tools/conferir.sh --verificar [commit]   (sai com 0 só se esse commit já foi APROVADO e a árvore está limpa)
# Sem --ref confere a pasta de trabalho. Sem --base compara com a última versão aprovada (ou tudo, se nunca houve).
# Não é a bateria de testes do Unity (tools/test.sh): é só o que mudou. Não mexe em save nem em aparelho.
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$ROOT/tools/.out/conferencia"; mkdir -p "$OUT"
REG="$OUT/registro.tsv"
REF=""; BASE=""; FASES=""; TUDO=0; ROBO=1; REVISOR=1; VERIFICAR=0
while [ $# -gt 0 ]; do case "$1" in
  --ref) REF="$2"; shift;; --base) BASE="$2"; shift;; --fases) FASES="$2"; shift;;
  --tudo) TUDO=1;; --sem-robo) ROBO=0;; --sem-revisor) REVISOR=0;;
  --verificar) VERIFICAR=1; REF="${2:-}"; [ $# -gt 1 ] && shift;;
  *) echo "opção desconhecida: $1"; exit 2;; esac; shift; done

SHA="$(git -C "$ROOT" rev-parse --short "${REF:-HEAD}")"
if [ $VERIFICAR -eq 1 ]; then
  [ -z "$REF" ] && [ -n "$(git -C "$ROOT" status --porcelain -- Assets ProjectSettings Packages)" ] && { echo "NAO INSTALE: há mudança sem commit em Assets/ProjectSettings"; exit 1; }
  grep -q "^$SHA	.*	APROVADO" "$REG" 2>/dev/null && { echo "OK: $SHA foi APROVADO"; exit 0; }
  echo "NAO INSTALE: $SHA sem APROVADO (rode tools/conferir.sh)"; exit 1
fi

T0=$(date +%s); RES="$OUT/$SHA"; mkdir -p "$RES"
if [ -n "$REF" ]; then # confere um commit sem mexer na pasta de trabalho
  SRC="$RES/fonte"; mkdir -p "$SRC"
  git -C "$ROOT" archive "$REF" Assets/Bento ProjectSettings/ProjectSettings.asset | tar -x -C "$SRC"
else SRC="$ROOT"; fi

# O que mudou: lista de arquivos desde a base (vazia = tudo).
[ -z "$BASE" ] && BASE="$(awk -F'\t' '$3=="APROVADO"{s=$1} END{print s}' "$REG" 2>/dev/null)"
if [ $TUDO -eq 1 ] || [ -z "$BASE" ]; then : > "$RES/mudados.txt"; MUD=""; else
  git -C "$ROOT" diff --name-only "$BASE" "${REF:-HEAD}" > "$RES/mudados.txt" 2>/dev/null; MUD="--mudados $RES/mudados.txt"; fi
FALHOU=0; CHAMADAS=0

echo "== Conferência de $SHA (base: ${BASE:-nenhuma, confere tudo}) =="
# 1. compila (só na pasta de trabalho: o check.sh precisa do Library)
if [ -z "$REF" ]; then
  if "$ROOT/tools/check.sh" > "$RES/check.txt" 2>&1; then echo "OK        compila"; else echo "FALHA     compila (veja $RES/check.txt)"; FALHOU=1; fi
else echo "SEM-MEDIDA compila (só na pasta de trabalho)"; fi

# 2. regras fixas
python3 "$ROOT/tools/conferencia/regras.py" --raiz "$SRC" --saida "$RES/regras.json" $MUD $( [ $TUDO -eq 1 ] && echo --tudo ) | tee "$RES/regras.txt" | cut -c1-400
[ ${PIPESTATUS[0]} -ne 0 ] && FALHOU=1

# 3. robô que joga (etapa 3)
if [ $ROBO -eq 1 ] && [ -x "$ROOT/tools/conferencia/robo.sh" ] && [ -z "$REF" ]; then
  "$ROOT/tools/conferencia/robo.sh" "$RES" "$BASE" "$FASES" || FALHOU=1
else echo "SEM-MEDIDA robô que joga (desligado, só na pasta de trabalho ou ainda não montado)"; fi

# 4. revisor separado, só se houver folhas de fotos
if [ $REVISOR -eq 1 ] && ls "$RES"/folhas/*.jpg >/dev/null 2>&1; then
  "$ROOT/tools/conferencia/revisor.sh" "$RES" || FALHOU=1
  CHAMADAS=$(python3 -c "import json;print(json.load(open('$RES/revisor.json')).get('chamadas',0))" 2>/dev/null || echo 0)
else echo "SEM-MEDIDA revisor (sem folhas de fotos)"; fi

SEG=$(( $(date +%s) - T0 )); V=APROVADO; [ $FALHOU -ne 0 ] && V=REPROVADO
printf '%s\t%s\t%s\t%ss\t%s chamadas\n' "$SHA" "$(date '+%Y-%m-%d %H:%M')" "$V" "$SEG" "$CHAMADAS" >> "$REG"
echo "== $V  ($SHA, ${SEG}s, $CHAMADAS chamadas de modelo; resultado em ${RES#$ROOT/}) =="
[ "$V" = APROVADO ]
