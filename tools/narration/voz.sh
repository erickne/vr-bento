#!/bin/bash
# Uso: voz.sh "<texto>" <saida.ogg|mp3> [voz] -> voz do Bipe: voz pt-BR do macOS mais efeito de robozinho. Tudo local.
set -e
V="${3:-Eddy (Português (Brasil))}"; T=$(mktemp -d); printf '%s' "$1" > "$T/t.txt"
say -v "$V" -r 165 -o "$T/r.aiff" -f "$T/t.txt"
R=$(ffprobe -v 0 -show_entries stream=sample_rate -of csv=p=0 "$T/r.aiff")
ffmpeg -v error -y -i "$T/r.aiff" -filter_complex "asetrate=$R*1.18,aresample=44100,atempo=0.92,asplit[a][b];[b]aphaser=in_gain=0.6:out_gain=0.7:delay=2:decay=0.3:speed=1.2,volume=0.55[c];[a][c]amix=inputs=2:normalize=0,aecho=0.8:0.6:28:0.18,highpass=f=180,alimiter=limit=0.9" -ac 1 -ar 32000 -b:a 64k "$2"
rm -rf "$T"
