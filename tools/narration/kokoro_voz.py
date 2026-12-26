#!/usr/bin/env python3
"""Voz neural local (Kokoro) dos personagens. Uso: kokoro_voz.py "<texto>" <saida.mp3> [personagem]

Fala frase por frase, devagar, e junta com silêncio entre as frases: as palavras ficam separadas e a pausa, clara.
O tom de cada personagem muda sem mexer na velocidade. Tudo local: o programa e o modelo ficam em BENTO_KOKORO.
Para trocar a voz de um personagem, mude só a tabela VOZES e rode tools/narration/gerar.py de novo.
"""
import os
import re
import subprocess
import sys
import tempfile

import numpy as np
import soundfile as sf
from kokoro_onnx import Kokoro

HOME = os.environ.get("BENTO_KOKORO", "/Volumes/ruby-ssd/projects/projects-personal/.tools/kokoro")

# personagem -> voz (uma, ou mistura de duas), velocidade da fala, tom (1 = original), efeito extra do ffmpeg.
VOZES = {
    "bipe":     {"voz": "pf_dora", "vel": 0.90, "tom": 1.10, "fx": ""},
    "heroi":    {"voz": "pm_alex", "vel": 0.92, "tom": 0.97, "fx": ""},
    "magma":    {"voz": "pm_santa", "vel": 0.74, "tom": 0.80, "fx": ",aecho=0.8:0.6:70:0.25", "pausa": 0.55},
    "ferrugem": {"voz": ("pm_santa", "pm_alex", 0.4), "vel": 0.84, "tom": 0.90, "fx": ",tremolo=f=9:d=0.35"},
    "capuz":    {"voz": "pf_dora", "vel": 0.98, "tom": 1.22, "fx": ""},
    "zuca":     {"voz": ("pf_dora", "pm_alex", 0.3), "vel": 1.00, "tom": 1.12, "fx": ""},
}
PAUSA = 0.34       # silêncio entre frases (s)
PAUSA_VIRGULA = 0.12


def partes(texto):
    """Frases do texto, cada uma com a pausa que vem depois dela."""
    texto = re.sub(r"\[\[slnc \d+\]\]", " ", texto)
    out = []
    for frase in re.findall(r"[^.!?…]+[.!?…]*", texto):
        frase = frase.strip(" ,")
        if frase:
            out.append(frase)
    return out


def main():
    texto, saida = sys.argv[1], sys.argv[2]
    quem = sys.argv[3] if len(sys.argv) > 3 and sys.argv[3] in VOZES else "bipe"
    v = VOZES[quem]
    k = Kokoro(os.path.join(HOME, "kokoro-v1.0.onnx"), os.path.join(HOME, "voices-v1.0.bin"))
    voz = v["voz"]
    if isinstance(voz, tuple):
        a, b, w = voz
        voz = k.get_voice_style(a) * (1 - w) + k.get_voice_style(b) * w
    sr = 24000
    pedacos = []
    pausa = v.get("pausa", PAUSA)
    for frase in partes(texto):
        s, sr = k.create(frase, voice=voz, speed=v["vel"], lang="pt-br")
        s = np.trim_zeros(np.where(np.abs(s) < 0.004, 0, s).astype(np.float32))
        pedacos += [s, np.zeros(int(sr * pausa), dtype=np.float32)]
    if not pedacos:
        sys.exit("texto vazio")
    som = np.concatenate(pedacos[:-1])
    with tempfile.TemporaryDirectory() as t:
        wav = os.path.join(t, "v.wav")
        sf.write(wav, som, sr)
        tom = v["tom"]
        filtro = f"asetrate={sr}*{tom},aresample=44100,atempo={1 / tom:.4f}{v['fx']},highpass=f=90,loudnorm=I=-18:TP=-2"
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", wav, "-af", filtro, "-ac", "1", "-ar", "32000",
                        "-b:a", "64k", saida], check=True)


if __name__ == "__main__":
    main()
