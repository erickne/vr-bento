#!/usr/bin/env python3
"""Leva as falas por personagem (docs/historia/falas-personagens.json) para o cutscenes.json de cada historinha.

Uso: python3 tools/narration/cenas_vozes.py

Cada cena de dentro da fase (tipo "cutscene") ganha o campo "lines": uma entrada por fala, com o "clip" (o mp3 que o
gerar.py faz) e quem fala ("speaker"). O CutsceneDirector toca as falas em fila, com uma pausa entre elas, e a cena
dura o que as falas pedem. Cena sem "lines" continua tocando o áudio único <id>.mp3.
O jogo não lê a pasta docs/: rode de novo sempre que o falas-personagens.json mudar.
"""
import json
import os
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FALAS = os.path.join(RAIZ, 'docs/historia/falas-personagens.json')
HISTORIAS = os.path.join(RAIZ, 'Assets/Bento/Resources/Stories')


def main():
    cenas = {c['id']: c for c in json.load(open(FALAS, encoding='utf-8'))['cenas'] if c['tipo'] == 'cutscene'}
    faltam = []
    for historia in sorted(os.listdir(HISTORIAS)):
        pasta = os.path.join(HISTORIAS, historia)
        caminho = os.path.join(pasta, 'cutscenes.json')
        if not os.path.exists(caminho): continue
        livro = json.load(open(caminho, encoding='utf-8'))
        n = 0
        for cena in livro['scenes']:
            falas = cenas.get(cena['id'])
            if not falas: continue
            cena['lines'] = [{'clip': f['clip'], 'speaker': f['personagem']} for f in sorted(falas['falas'], key=lambda f: f['ordem'])]
            n += 1
            for f in cena['lines']:
                if not os.path.exists(os.path.join(pasta, 'narration', f['clip'] + '.mp3')): faltam.append((historia, f['clip']))
        with open(caminho, 'w', encoding='utf-8') as out:
            out.write(json.dumps(livro, indent=1, ensure_ascii=False))
        print(historia + ': ' + str(n) + ' cenas com várias vozes')
    for h, c in faltam: print('FALTA o áudio ' + h + '/' + c + '.mp3 (rode tools/narration/gerar.py)')
    sys.exit(1 if faltam else 0)


if __name__ == '__main__':
    main()
