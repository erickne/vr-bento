#!/bin/bash
# Uso: voz.sh "<texto>" <saida.mp3> [personagem] -> voz neural local (Kokoro) do personagem (bipe se não disser).
# A tabela de vozes, tons e pausas fica em kokoro_voz.py. Tudo local, sem internet.
set -e
K="${BENTO_KOKORO:-/Volumes/ruby-ssd/projects/projects-personal/.tools/kokoro}"
exec "$K/venv/bin/python" "$(dirname "$0")/kokoro_voz.py" "$1" "$2" "${3:-bipe}"
