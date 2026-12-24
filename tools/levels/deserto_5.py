"""deserto-5 "A Fábrica do Deserto" (fase 46): esteira, a grande fábrica de robôs, serrinhas e a escada rolante.

Trechos, em ordem:
  1 acampamento da caravana (chão 9): porcas, raposas, ouriços e coelhos, cercado; jetpack opcional
  2 esteira (conveyor) sobre o vazio, levando para a frente
  3 pátio da fábrica: a fábrica grande (lugar grande para explorar, opcional: esteiras, passarela, elevador e o robô
    gigante), cavaleiro, tubarão de areia; a engrenagem na porta
  4 passarela das serrinhas (sawrun) sobre o vazio: elas param nas pontas e piscam antes de sair
  5 ferro-velho (vento de areia): palhaço-balão, arremessadores, perseguidor
  6 escada rolante que desce sozinha (autostairs) até a mesa da nave (altura 14)
Rode: python3 tools/levels/deserto_5.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("deserto-5", "A Fábrica do Deserto", "desert", 96, 56)
K = Keep()

# ---------- chão ----------
L.fill(30, 2, 53, 22, 9)             # acampamento
L.fill(12, 28, 53, 54, 9)            # pátio da fábrica
L.fill(39, 55, 41, 63, 9)            # passarela das serrinhas (3 células de largura)
L.fill(10, 64, 46, 78, 9)            # ferro-velho
L.fill(4, 85, 30, 95, 14)            # mesa da nave

# ---------- 1: acampamento ----------
L.spawn(48, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(48, 8, 48, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 6, "creature", "species=fox;behavior=shy;roam=3")
L.put(36, 14, "creature", "species=hedgehog;behavior=wander;roam=3")
L.put(33, 6, "creature", "species=bunny;behavior=jumper;roam=3")
L.put(51, 20, "pen", "radius=3")
L.entity(38, 18, "house", "w=6;d=6;h=3;door=w", y=9)
L.put(38, 18, "chest", "kind=nut;amount=6")
L.put(32, 14, "itempickup", "id=jetpack")
for r, c in ((31, 3), (44, 18), (52, 10)):
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.put(44, 21, "checkpoint")

# ---------- 2: esteira ----------
cross(L, K, 44, 22.5, 90, "conveyor", "length=10;w=2.4;speed=1.5", y=9, length=10)

# ---------- 3: pátio da fábrica ----------
L.put(44, 29, "checkpoint")
L.entity(22, 41, "factory", "size=large", y=9)      # entrada ao sul; opcional
L.put(36, 41, "gear")                              # na porta da fábrica, do lado de fora
L.line(50, 30, 50, 52, "nut", every=2)
L.put(44, 47, "knight")
L.put(46, 36, "sandshark")
L.put(14, 30, "chest", "kind=nut;amount=6")
L.put(40, 53, "checkpoint")

# ---------- 4: serrinhas ----------
cross(L, K, 40, 54.5, 90, "sawrun", "n=4;gap=2.5;w=3;speed=2;rest=1.5", y=9)

# ---------- 5: ferro-velho ----------
L.put(40, 65, "checkpoint")
L.entity(28, 71, "sandwind", "dir=0,1;length=12;force=2.5;on=2;off=3", y=9)
L.line(44, 66, 44, 76, "nut", every=2)
L.put(32, 68, "popper")
L.put(20, 74, "tossers")
L.put(26, 66, "chaser")
L.put(14, 66, "chest", "kind=nut;amount=6")
L.put(36, 76, "heart")
L.put(18, 77, "checkpoint")

# ---------- 6: escada rolante ----------
cross(L, K, 18, 78.5, 90, "autostairs", "h=5;length=8;speed=0.8;w=2.4", y=9, length=13)
L.put(18, 86, "checkpoint")
L.line(26, 86, 26, 94, "nut", every=2)
L.put(12, 90, "vulture")
L.put(8, 86, "checkpoint")
ship_end(L, 6, 92, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("esteira", ("checkpoint:*", 3, "flag"))
L.mission("fabrica", ("collect:gear", 1, "gear"))
L.mission("serrinhas", ("checkpoint:*", 5, "flag"))
L.mission("ferrovelho", ("collect:nut", 10, "nut"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("escada", ("checkpoint:*", 7, "flag"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
