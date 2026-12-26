#!/usr/bin/env python3
"""Leva as cenas de transição (docs/historia/transicoes.json) para o narration.json de cada historinha (cartão 126).

Uso: python3 tools/narration/cenas_transicao.py [transicoes.json]

Cada transição vira dois filmes no bloco "films":
  <id>-saida   na fase "de", com as falas da tomada 1 (fim da fase), antes do mapa;
  <id>-entrada na fase "para", com as falas da tomada 3 (começo da fase), na primeira entrada.
A tomada 2 (o mapa) não tem falas: o jogo corta direto da 1 para a 3, passando pelo mapa de sempre.
O jeito de encenar vem da câmera da tomada (perto, geral, aponta, seguir) e de "quem" (a nave, os bichos).
Os filmes que já estavam com o prefixo transicao- são trocados; os outros (cap2..cap8, final) ficam como estão.
"""
import json
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HISTORIAS = os.path.join(RAIZ, 'Assets/Bento/Resources/Stories')
PREFIXO = 'transicao-'
# A câmera da história vira a câmera do jogo (DataFilm).
CAMERA = {'perto': 'close', 'geral': 'aberto', 'aponta': 'sobe', 'seguir': 'dois'}
PRESET = {'perto': 'conversa', 'geral': 'conversa', 'aponta': 'horizonte', 'seguir': 'chegada'}
# Quem aparece: palavra em "quem" -> desenho de StoryProps. O Rei Magma nunca aparece (só a voz).
ELENCO = [
    ('ferrugem', 'ferrugem'), ('grão-capuz', 'hooded'), ('encapuzado', 'hooded'), ('coelhinho', 'bunny'),
    ('cervo', 'deer'), ('zuca', 'zuca'), ('disco', 'saucer'), ('três-olhos', 'alienkid'), ('alienzinho', 'alienkid'),
    ('caranguejo', 'crab'), ('sapo de lata', 'tinfrog'), ('latinha', 'tinbaby'), ('fantasma', 'ghost'),
    ('boneco de neve', 'snowman'), ('gigante de pedra', 'giant'), ('toupeira', 'mole'), ('iéti', 'yeti'),
    ('rainha drone', 'dronequeen'), ('engrenagem', 'gear'),
]
# Os desenhos do balão de cada fala (a criança não lê): palavra do texto -> ícone, na ordem em que aparecem.
ICONES = [('engrenage', 'gear'), ('peça', 'gear'), ('nave', 'ship'), ('voa', 'ship'), ('radar', 'antenna'), ('apita', 'antenna'),
          ('olha', 'eye'), ('amig', 'friends'), ('capuz', 'villain'), ('magma', 'villain'), ('obrigad', 'heart'),
          ('corre', 'speed'), ('rápid', 'speed'), ('casa', 'home'), ('estrela', 'star'), ('conseg', 'check'), ('boa', 'check')]
FALA = {'ferrugem': 'ferrugem', 'hooded': 'capuz', 'bunny': 'capuz', 'zuca': 'zuca'}


def icones(texto):
    t = texto.lower()
    achados = sorted((t.index(p), i) for p, i in ICONES if p in t)
    out = []
    for _, i in achados:
        if i not in out: out.append(i)
    return out[:2]


def elenco(quem):
    q = quem.lower()
    return [kind for palavra, kind in ELENCO if palavra in q]


def tomada(t, segundos, ponta):
    cam = t.get('camera', 'perto')
    quem, acao = t.get('quem', '').lower(), t.get('acao', '').lower()
    preset = PRESET.get(cam, 'conversa')
    if ponta == 'fim' and 'nave' in quem: preset = 'nave'
    if ponta == 'comeco' and ('pousa' in acao or 'nave' in quem): preset = 'pouso'
    look = 'elenco' if elenco(quem) and cam == 'aponta' else 'engrenagem'
    return {'preset': preset, 'camera': CAMERA.get(cam, ''), 'look': look, 'seconds': round(segundos, 1)}


def parte(cena, ordem, sufixo, fase, ponta):
    t = next(x for x in cena['tomadas'] if x['ordem'] == ordem)
    falas = [f for f in sorted(cena['falas'], key=lambda f: f['ordem']) if f['tomada'] == ordem]
    kinds = elenco(t.get('quem', ''))
    filme = {'id': cena['id'] + sufixo, 'level': fase, 'chapter': cena.get('cena_de_capitulo', '') if ponta == 'comeco' else '',
             'cast': ['heroi', 'bipe'] + [FALA[k] + '=' + k if k in FALA else k for k in kinds],
             'shots': [tomada(t, cena.get('segundos', 12) * 0.45, ponta)],
             'lines': [{'clip': f['clip'], 'speaker': f['personagem'], 'shot': 1, 'text': f['texto'], 'icons': f.get('icones') or icones(f['texto'])} for f in falas]}
    # "fala=desenho": quem fala e é do elenco usa o desenho dele (a voz e o balão vão nele); fora do elenco, só a voz.
    return filme


def linha(d):
    return json.dumps(d, ensure_ascii=False)


def bloco(f):
    cabeca = {'id': f['id'], 'level': f.get('level', '')}
    extra = ''
    if f.get('chapter'): extra += ', "chapter": %s' % linha(f['chapter'])
    if f.get('cast') or f.get('shots'):
        extra += ', "cast": %s, "shots": [\n%s\n    ]' % (linha(f.get('cast', [])), ',\n'.join('      ' + linha(s) for s in f.get('shots', [])))
    falas = ',\n'.join('      ' + linha({k: l[k] for k in ('clip', 'speaker', 'shot', 'text', 'icons') if k in l}) for l in f.get('lines', []))
    return '    ' + linha(cabeca)[:-1] + extra + ', "lines": [\n' + falas + '\n    ]}'


def grava(historia, novos):
    caminho = os.path.join(HISTORIAS, historia, 'narration', 'narration.json')
    texto = open(caminho, encoding='utf-8').read()
    dados = json.loads(texto)
    filmes = [f for f in dados.get('films', []) if not f.get('id', '').startswith(PREFIXO)] + novos
    if '  "films": [' in texto:
        saida = texto[:texto.index('  "films": [')]
    else:
        saida = texto.rstrip()[:-1].rstrip() + ',\n'
    saida += '  "films": [\n' + ',\n'.join(bloco(f) for f in filmes) + '\n  ]\n}\n'
    json.loads(saida)
    open(caminho, 'w', encoding='utf-8').write(saida)
    return len(novos)


def main():
    fonte = sys.argv[1] if len(sys.argv) > 1 else os.path.join(RAIZ, 'docs/historia/transicoes.json')
    cenas = json.load(open(fonte, encoding='utf-8'))['cenas']
    por = {}
    for c in cenas:
        if not re.match(r'^transicao-(espaco-)?\d\d-\d\d$', c['id']): sys.exit('cenas_transicao: id estranho ' + c['id'])
        por.setdefault(c.get('historia', 'nave-do-bipe'), []).extend([
            parte(c, 1, '-saida', c['de']['fase'], 'fim'),
            parte(c, 3, '-entrada', c['para']['fase'], 'comeco')])
    for historia, novos in sorted(por.items()):
        print('cenas_transicao: %s, %d filmes' % (historia, grava(historia, novos)))


if __name__ == '__main__':
    main()
