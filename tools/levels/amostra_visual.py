"""amostra-visual: fase de amostra do estilo (cartão 70). Fica no parquinho, fora da história do menino.

Uns dois minutos: floresta, uma caverna, uma ponte sobre um abismo, lava, uma casa, um bicho e um inimigo,
só com peças que já existem. Serve para o dono aprovar o visual numa fase só.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

import sys as _s
VOLCANO = len(_s.argv) > 1 and _s.argv[1] == "volcano"
THEME = "volcano" if VOLCANO else "forest"
L = Level("amostra-visual-vulcao" if VOLCANO else "amostra-visual", "Amostra do estilo", THEME, 26, 16, story="playground")

# --- chão: planície baixa, morro da caverna ao norte, abismo no meio ---
L.fill(0, 0, 15, 25, 0)
L.fill(0, 14, 7, 25, 2)              # platô da caverna e da casa
L.stairs(8, 16, 9, 16, 1, 1)         # degrau de subida para o platô
L.fill(8, 17, 9, 19, 1)
L.mark(0, 10, 15, 11, ".")           # abismo de norte a sul

# --- caverna: corredor entre paredes, com teto e clima de caverna ---
L.mark(1, 15, 2, 23, "#")
L.mark(5, 15, 6, 23, "#")
L.entity(3.5, 19, "tunnel", "w=4;d=18;h=3;yaw=90", y=2)
L.entity(3.5, 19, "mood", "theme=cave;w=18;h=4;d=4", y=2)

# --- floresta a oeste do abismo ---
TREES = ["rock_tallB", "rock_largeA", "rock_tallB"] if VOLCANO else ["tree_default", "tree_fat", "tree_oak"]
for r, c, m, s in [(1, 1, "tree_default", 4.5), (3, 6, "tree_fat", 4), (6, 2, "tree_oak", 5), (2, 8, "tree_default", 3.5),
                   (9, 7, "tree_fat", 4.2), (14, 1, "tree_default", 4.8), (11, 0, "tree_oak", 4)]:
    m = TREES[["tree_default", "tree_fat", "tree_oak"].index(m)]
    L.put(r, c, "prop", f"model={m};size={s}")
L.put(5, 5, "prop", "model=mushroom_redGroup;size=1.5")
L.put(12, 6, "prop", "model=rock_tallB;size=2")

# --- lava a sudoeste: o caminho passa ao lado ---
L.put(13, 4, "lava", "size=5x3")

# --- peças ---
L.spawn(8, 2, yaw=90)
L.put(8, 4, "checkpoint")
L.line(4, 3, 4, 8, "nut", every=2)
L.put(9, 9, "nut")
L.entity(10, 10.5, "ropebridge", "length=7;width=1.6;yaw=90", y=0)
L.put(10, 13, "checkpoint")
L.put(9, 17, "nut")
L.line(3, 16, 3, 22, "nut", every=3)
L.put(4, 23, "gear")
L.entity(11, 21, "house", "w=6;d=6;h=3;look=cabin;door=w", y=0)
L.put(13, 14, "creature", "species=bunny;behavior=wander;roam=2")
L.mark(11, 20, 14, 24, "~")           # lagoa
L.put(14, 15, "patrol", "look=hooded;speed=2.2;sight=5;leash=7;path=6,0")
L.put(12, 8, "spring", "height=4")
L.put(8, 6, "creature", "species=fox;behavior=shy;roam=2")

L.mission("juntar", ("collect:nut", 6, "nut"), ("collect:gear", 1, "gear"))
L.save()
