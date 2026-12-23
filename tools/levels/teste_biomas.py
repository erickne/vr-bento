"""teste-biomas: fase de teste só para fotografar as peças dos biomas lado a lado. Não entra no story.json.

Uso: python3 tools/levels/teste_biomas.py (grava o JSON), depois tools/shot.sh teste-biomas <pasta>.
Apague o JSON gerado antes de fazer commit: ele não faz parte do jogo.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("teste-biomas", "Teste dos biomas", "desert", 30, 24)
L.fill(0, 0, 23, 29, 0)
L.spawn(8, 14)
L.put(8, 16, "nut")
L.mission("m1", ("collect:nut", 1, "nut"))

# --- fileira 1: deserto e vulcão (norte) ---
L.put(4, 3, "quicksand", "size=3x2")
L.put(4, 9, "cactus")
L.put(5, 9, "cactus", "hurt=1")
L.put(4, 14, "sandwind", "dir=1,0;length=8;force=3;on=60;off=0")
L.put(4, 21, "geyser", "period=3;on=1.5;height=7")
L.put(4, 27, "lava", "size=3x2")

# --- fileira 2: geleira (meio) e a pedra que cai ---
L.mark(11, 2, 11, 4, ".")
L.entity(11, 3, "crumble", "w=2.5;d=2.5;delay=1;respawn=4", y=0)
L.put(11, 9, "ice", "size=3x2")
L.put(11, 14, "icicle", "h=3.2")
L.put(11, 19, "snowball", "path=8,0;r=0.8")
L.put(11, 27, "mud", "size=3x2")

# --- fileira 3: pântano e nuvens (sul) ---
L.mark(17, 2, 19, 6, "~")
L.entity(18, 3, "lilypad", "sink=3;r=1.2", y=0)
L.entity(18, 5, "lilypad", "sink=3;r=1.2", y=0)
L.fill(16, 11, 16, 11, 4)
L.put(18, 11, "vinewall", "height=4")
L.put(18, 16, "cloudbounce", "height=4.5")
L.put(18, 21, "updraft", "height=8;radius=1.5")
L.entity(18, 26, "drift", "path=-6,0,0;seconds=6", y=2)

L.save()
