#!/bin/bash
# Uso: voz.sh "<texto>" <saida.ogg|mp3> [voz] -> voz do Bipe: voz pt-BR do macOS mais efeito de robozinho. Tudo local.
set -e
V="${3:-Luciana}"; F="${BIPE_TOM:-0.94}"; T=$(mktemp -d); printf '%s' "$1" > "$T/t.txt"
say -v "$V" -r 172 -o "$T/r.aiff" -f "$T/t.txt"
R=$(ffprobe -v 0 -show_entries stream=sample_rate -of csv=p=0 "$T/r.aiff")
A=$(python3 -c "print(round(1/$F,4))")
ffmpeg -v error -y -i "$T/r.aiff" -filter_complex "asetrate=$R*$F,aresample=44100,atempo=$A,asplit[a][b];[b]aphaser=in_gain=0.6:out_gain=0.7:delay=2:decay=0.25:speed=0.8,volume=0.22[c];[a][c]amix=inputs=2:normalize=0,aecho=0.9:0.5:22:0.10,highpass=f=120,alimiter=limit=0.9" -ac 1 -ar 32000 -b:a 64k "$2"
rm -rf "$T"
