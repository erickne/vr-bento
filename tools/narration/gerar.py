#!/usr/bin/env python3
"""Gera (ou refaz) a voz do Bipe com o say do macOS e o efeito de robô do voz.sh. Tudo local, sem internet.

Lê as falas de:
  - Assets/Bento/Resources/Stories/<historinha>/narration/narration.json (intro, outro, mission);
  - docs/historia/cutscenes.json (a fala de cada cena; o áudio se chama <id>.mp3, ex.: cena-vale.mp3).
Grava <pasta narration da historinha>/<clip>.mp3 só quando falta o arquivo ou o texto falado (ou a voz) mudou.
O que já foi gerado fica em tools/narration/gerados.json (fala -> impressão do texto falado e da voz).

  python3 tools/narration/gerar.py                 # gera o que falta ou mudou
  python3 tools/narration/gerar.py --voz "Flo (Português (Brasil))" --tom 0.95   # outra voz ou tom (refaz tudo)
  python3 tools/narration/gerar.py --conferir      # só confere duração e volume dos áudios que existem
"""
import argparse
import hashlib
import json
import os
import re
import subprocess
import sys

# A voz do Bipe e o tom (1 = voz original; menor = mais grave). Trocar aqui (ou --voz/--tom) e rodar de novo
# refaz todas as falas, porque a impressão de cada uma inclui voz e tom.
VOICE = "bipe"     # personagem padrão; a voz de cada um está em kokoro_voz.py
TONE = "1"
EXT = ".mp3"
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
STORIES = os.path.join(ROOT, "Assets", "Bento", "Resources", "Stories")
CUTSCENES = os.path.join(ROOT, "docs", "historia", "cutscenes.json")
CHARACTERS = os.path.join(ROOT, "docs", "historia", "falas-personagens.json")
TRANSITIONS = os.path.join(ROOT, "docs", "historia", "transicoes.json")
MISSIONS = os.path.join(ROOT, "docs", "historia", "missoes.json")
SCRIPT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "voz.sh")
HASHES = os.path.join(os.path.dirname(os.path.abspath(__file__)), "gerados.json")

# Duração plausível por letra do texto (s) e volume: abaixo disto é silêncio, acima, estourou.
MIN_S_PER_CHAR, MAX_S_PER_CHAR = 0.05, 0.16
SILENT_MAX_DB = -30.0
CLIPPED_MAX_DB = -0.1

# Só para o texto falado (o manifesto fica como o documento): o que o say lê mal.
SPOKEN = [
    (r"\.\.\.", "... "),
    (r"\?!", "?"),
    (r"\bGrão-Capuz\b", "Grão Capúz"),
    (r"\bTrês-Olhos\b", "Três Ólhos"),
    (r"\bVaga-lume\b", "Vagalúme"),
    (r"\bBipe\b", "Bípi"),
    (r"\bZuca\b", "Zúca"),
    (r"\bIéti\b", "Iéti"),
    (r"\bZóio\b", "Zóio"),
    (r"\bHa, ha, ha\b", "Rá, rá, rá"),
]
NUMBERS = {"0": "zero", "1": "um", "2": "dois", "3": "três", "4": "quatro", "5": "cinco", "6": "seis",
           "7": "sete", "8": "oito", "9": "nove", "10": "dez", "11": "onze", "12": "doze"}


def spoken(text):
    """O texto que vai para o say: troca o que ele pronuncia mal."""
    out = text
    for pattern, repl in SPOKEN:
        out = re.sub(pattern, repl, out)
    out = re.sub(r"\b(\d+)\b", lambda m: NUMBERS.get(m.group(1), m.group(1)), out)
    return re.sub(r"\s+", " ", out).strip()


def load(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


def clip_name(line):
    if line.get("clip"):
        return line["clip"]
    if line.get("kind") == "mission":
        return f"{line.get('level', '')}-m{line.get('mission', '')}"
    return f"{line.get('level', '')}-{line.get('kind', '')}"


def jobs():
    """(historinha, clip, texto) de toda fala que precisa de áudio próprio."""
    out = []
    for story in sorted(os.listdir(STORIES)):
        manifest = os.path.join(STORIES, story, "narration", "narration.json")
        if not os.path.exists(manifest):
            continue
        book = load(manifest)
        # A abertura (cena de começo da jornada) tem as falas em "opening", uma por tomada.
        for line in book.get("lines", []) + book.get("opening", []):
            if line.get("cutscene"):   # a cena diz esta fala; o áudio é o da cena
                continue
            if (line.get("text") or "").strip():
                out.append((story, clip_name(line), line["text"].strip()))
    stories = {}
    if os.path.exists(CUTSCENES):
        for scene in load(CUTSCENES):
            stories[scene["id"]] = scene["historia"]
            out.append((scene["historia"], scene["id"], scene["fala"].strip()))
    # As falas por personagem (cada cena vira uma conversa): um áudio por fala, com a voz de quem fala.
    if os.path.exists(CHARACTERS):
        for scene in load(CHARACTERS)["cenas"]:
            story = stories.get(scene["id"], "espaco" if scene["id"].startswith("espaco") else "nave-do-bipe")
            for line in scene["falas"]:
                out.append((story, line["clip"], line["texto"].strip(), line["personagem"]))
    # As transições entre fases (cartão 126): o mesmo formato de fala por personagem.
    for path in (TRANSITIONS, MISSIONS):
        if not os.path.exists(path):
            continue
        for scene in load(path)["cenas"]:
            story = scene.get("historia") or "nave-do-bipe"
            for line in scene["falas"]:
                out.append((story, line["clip"], line["texto"].strip(), line["personagem"]))
    return out


def stamp(text, voice, tone):
    with open(os.path.join(os.path.dirname(SCRIPT), "kokoro_voz.py"), "rb") as f:
        effect = hashlib.sha1(f.read()).hexdigest()[:8]
    return hashlib.sha1(f"{voice}\n{tone}\n{effect}\n{spoken(text)}".encode("utf-8")).hexdigest()[:16]


def probe(path):
    """(segundos, volume máximo em dB, volume médio em dB) do áudio."""
    seconds = float(subprocess.run(
        ["ffprobe", "-v", "0", "-show_entries", "format=duration", "-of", "csv=p=0", path],
        capture_output=True, text=True, check=True).stdout.strip())
    log = subprocess.run(["ffmpeg", "-v", "info", "-i", path, "-af", "volumedetect", "-f", "null", "-"],
                         capture_output=True, text=True).stderr
    peak = float(re.search(r"max_volume: (-?[\d.]+) dB", log).group(1))
    mean = float(re.search(r"mean_volume: (-?[\d.]+) dB", log).group(1))
    return seconds, peak, mean


def check(story, clip, text):
    """Lista de problemas do áudio (vazia se está bom)."""
    path = os.path.join(STORIES, story, "narration", clip + EXT)
    if not os.path.exists(path):
        return [f"FALTA {path}"]
    seconds, peak, mean = probe(path)
    chars = len(text)
    problems = []
    if not MIN_S_PER_CHAR * chars <= seconds <= MAX_S_PER_CHAR * chars:
        problems.append(f"duração {seconds:.1f}s para {chars} letras ({seconds / chars:.3f} s/letra)")
    if peak < SILENT_MAX_DB:
        problems.append(f"quase mudo (pico {peak} dB)")
    if peak > CLIPPED_MAX_DB:
        problems.append(f"estourado (pico {peak} dB)")
    return problems, seconds, peak, mean


def main():
    parser = argparse.ArgumentParser(description="Gera a voz do Bipe (say + ffmpeg, local).")
    parser.add_argument("--voz", default=VOICE, help=f"voz do say (padrão: {VOICE})")
    parser.add_argument("--tom", default=TONE, help=f"tom da voz, 1 = original (padrão: {TONE})")
    parser.add_argument("--conferir", action="store_true", help="não gera nada, só confere os áudios")
    parser.add_argument("--tudo", action="store_true", help="refaz tudo, mesmo o que não mudou")
    args = parser.parse_args()

    hashes = load(HASHES) if os.path.exists(HASHES) else {}
    todo = jobs()
    made = 0
    if not args.conferir:
        for story, clip, text, *who in todo:
            voice = who[0] if who else args.voz
            key = f"{story}/{clip}"
            path = os.path.join(STORIES, story, "narration", clip + EXT)
            want = stamp(text, voice, args.tom)
            if not args.tudo and os.path.exists(path) and hashes.get(key) == want:
                continue
            os.makedirs(os.path.dirname(path), exist_ok=True)
            subprocess.run([SCRIPT, spoken(text), path, voice], check=True, env={**os.environ, "BIPE_TOM": args.tom})
            hashes[key] = want
            made += 1
            print(f"gerado {key}")
        with open(HASHES, "w", encoding="utf-8") as f:
            json.dump(dict(sorted(hashes.items())), f, ensure_ascii=False, indent=1)
            f.write("\n")

    bad = 0
    total_s = 0.0
    for story, clip, text, *_ in todo:
        result = check(story, clip, text)
        if isinstance(result, list):
            bad += 1
            print(f"{story}/{clip}: {result[0]}")
            continue
        problems, seconds, _, _ = result
        total_s += seconds
        if problems:
            bad += 1
            print(f"{story}/{clip}: " + "; ".join(problems))
    print(f"{len(todo)} falas, {made} geradas agora, {total_s / 60:.1f} min de voz")
    print("VOZ OK" if bad == 0 else f"VOZ: {bad} áudio(s) para ver")
    return 0 if bad == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
