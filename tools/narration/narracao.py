#!/usr/bin/env python3
"""Confere a narração do Bipe sem Unity e sem internet.

Lê Assets/Bento/Resources/Stories/<historinha>/narration/narration.json e diz:
  - FALTA:  fala do manifesto sem áudio na pasta;
  - SOBRA:  áudio na pasta que nenhuma fala usa (nem pela convenção);
  - AVISO:  fala sem texto, fase que não está no story.json, missão que não existe na fase, tipo errado.
Com --lista, imprime "arquivo<TAB>texto" das falas que faltam (para gerar a voz depois, à mão ou por outra ferramenta).
Não chama nenhum serviço: só lê arquivos.
"""
import argparse
import json
import os
import sys

AUDIO = {".wav", ".mp3", ".ogg", ".aif", ".aiff", ".flac", ".m4a", ".mod", ".it", ".s3m", ".xm"}
KINDS = {"intro", "outro", "mission"}
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
STORIES = os.path.join(ROOT, "Assets", "Bento", "Resources", "Stories")
# As cenas (cutscenes) têm a fala do Bipe na mesma pasta da narração: <id>.mp3 (ex.: cena-vale.mp3).
CUTSCENES = os.path.join(ROOT, "docs", "historia", "cutscenes.json")


def clip_name(line):
    """O mesmo nome que Narration.ClipName / NarrationLine.Clip no jogo."""
    if line.get("clip"):
        return line["clip"]
    level, kind = line.get("level", ""), line.get("kind", "")
    if kind == "mission":
        return f"{level}-m{line.get('mission', '')}"
    return f"{level}-{kind}"


def load_json(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


def cutscenes(story):
    """{id: fala} das cenas desta historinha (docs/historia/cutscenes.json)."""
    if not os.path.exists(CUTSCENES):
        return {}
    return {c["id"]: c.get("fala", "") for c in load_json(CUTSCENES) if c.get("historia") == story}


def level_missions(story_dir, level):
    path = os.path.join(story_dir, "levels", level + ".json")
    if not os.path.exists(path):
        return None
    return {m.get("id") for m in load_json(path).get("missions", [])}


def check_story(story, listing):
    story_dir = os.path.join(STORIES, story)
    folder = os.path.join(story_dir, "narration")
    manifest = os.path.join(folder, "narration.json")
    problems = 0
    # Com --lista, a saída padrão fica só com a lista; os avisos vão para o stderr.
    def say(text):
        print(text, file=sys.stderr if listing else sys.stdout)

    if not os.path.exists(manifest):
        if os.path.isdir(folder):
            say(f"[{story}] AVISO sem narration.json: só a convenção vale, nada a conferir de texto")
        return 0

    levels = set(load_json(os.path.join(story_dir, "story.json")).get("levels", [])) \
        if os.path.exists(os.path.join(story_dir, "story.json")) else set()
    audio = {}
    for name in os.listdir(folder):
        base, ext = os.path.splitext(name)
        if ext.lower() in AUDIO:
            audio.setdefault(base, []).append(name)

    lines = load_json(manifest).get("lines", [])
    scenes = cutscenes(story)
    used, seen = set(), set()
    for i, line in enumerate(lines):
        clip = clip_name(line)
        where = f"[{story}] fala {i} ({clip})"
        if line.get("cutscene"):
            # A cena diz esta fala (e a narração não toca): basta a cena existir.
            if line["cutscene"] not in scenes:
                say(f"{where} AVISO a cena '{line['cutscene']}' não está em docs/historia/cutscenes.json")
                problems += 1
            continue
        if clip in seen:
            say(f"{where} AVISO áudio repetido em duas falas")
        seen.add(clip)
        used.add(clip)
        if line.get("kind") not in KINDS:
            say(f"{where} AVISO kind deve ser intro, outro ou mission")
            problems += 1
        if levels and line.get("level") not in levels:
            say(f"{where} AVISO a fase '{line.get('level')}' não está no story.json")
            problems += 1
        if line.get("kind") == "mission":
            missions = level_missions(story_dir, line.get("level", ""))
            if missions is not None and line.get("mission") not in missions:
                say(f"{where} AVISO a missão '{line.get('mission')}' não existe na fase")
                problems += 1
        if not (line.get("text") or "").strip():
            say(f"{where} AVISO sem texto")
        if clip not in audio:
            problems += 1
            if listing:
                print(f"{clip}\t{(line.get('text') or '').strip()}")
            else:
                say(f"{where} FALTA áudio")
        elif len(audio[clip]) > 1:
            say(f"{where} AVISO mais de um arquivo com esse nome: {', '.join(audio[clip])} (o Unity pega um só)")

    for scene, text in sorted(scenes.items()):
        used.add(scene)
        if scene not in audio:
            problems += 1
            if listing:
                print(f"{scene}\t{text.strip()}")
            else:
                say(f"[{story}] cena {scene} FALTA áudio")

    for base, names in sorted(audio.items()):
        if base not in used:
            say(f"[{story}] SOBRA {', '.join(names)}: nenhuma fala usa")
            problems += 1
    own = [line for line in lines if not line.get("cutscene")]
    total = len(own) + len(scenes)
    ready = sum(1 for line in own if clip_name(line) in audio) + sum(1 for s in scenes if s in audio)
    if not listing:
        say(f"[{story}] {ready}/{total} falas com áudio ({len(scenes)} de cenas)")
    return problems


def main():
    parser = argparse.ArgumentParser(description="Confere áudios da narração contra o narration.json.")
    parser.add_argument("historinha", nargs="*", help="ids das historinhas (padrão: todas com pasta narration)")
    parser.add_argument("--lista", action="store_true", help="só imprime arquivo<TAB>texto das falas sem áudio")
    args = parser.parse_args()
    stories = args.historinha or sorted(
        d for d in os.listdir(STORIES) if os.path.isdir(os.path.join(STORIES, d, "narration")))
    if not stories:
        print("nenhuma historinha tem pasta narration ainda")
        return 0
    problems = sum(check_story(s, args.lista) for s in stories)
    if args.lista:
        return 0
    print("NARRACAO OK" if problems == 0 else f"NARRACAO: {problems} coisa(s) para ver")
    return 0 if problems == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
