"""deserto-4 "O Abismo das Dunas" (fase 37): oásis, um abismo, a grande pirâmide, o chão que esquenta e o bondinho.

Trechos, em ordem:
  1 oásis do oeste (chão 9): porcas, bichos e cercado; palmeiras e água rasa
  2 abismo 1: pedras que balançam sobre o abismo (chasm), com bandeira antes
  3 campo das dunas: tubarão de areia e areia movediça; a grande pirâmide (lugar grande para explorar, opcional)
  4 chão que esquenta (hotfloor) sobre o vazio até as ruínas: cavaleiro, arremessadores, urubu e a engrenagem
  5 bondinho (cablecar) das ruínas até a mesa alta (altura 14), com o vento de areia
  6 mesa alta: porcas, perseguidor e a nave
Rode: python3 tools/levels/deserto_4.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("deserto-4", "O Abismo das Dunas", "desert", 96, 56)
K = Keep()

# ---------- chão ----------
L.fill(28, 2, 53, 24, 9)             # oásis
L.fill(24, 30, 53, 56, 9)            # campo das dunas
L.fill(20, 61, 50, 74, 9)            # ruínas
L.fill(3, 58, 11, 92, 14)            # mesa alta
L.fill(36, 10, 40, 16, 0)            # lagoa do oásis (água rasa, rebaixada)
L.mark(36, 10, 40, 16, "~")

# ---------- 1: oásis ----------
L.spawn(48, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(48, 8, 48, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 6, "creature", "species=fox;behavior=shy;roam=3")
L.put(44, 20, "creature", "species=hedgehog;behavior=wander;roam=3")
L.put(32, 8, "creature", "species=bunny;behavior=jumper;roam=3")
L.put(51, 20, "pen", "radius=3")
L.put(33, 20, "chest", "kind=nut;amount=6")
L.put(31, 14, "itempickup", "id=icegun")
for r, c in ((34, 4), (42, 18), (50, 12), (30, 22)):
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.put(35, 18, "cactus")

# ---------- 2: abismo 1 ----------
L.put(44, 23, "checkpoint")
cross(L, K, 44, 24.5, 90, "chasm", "span=10;stones=4;w=3", y=9, length=10)

# ---------- 3: dunas e pirâmide ----------
L.put(44, 31, "checkpoint")
L.entity(34, 43, "pyramid", "size=large;look=sand", y=9)       # opcional: por dentro, câmara e sala escondida
L.line(50, 32, 50, 54, "nut", every=3)
L.put(46, 52, "sandshark")
L.entity(48, 44, "quicksand", "size=3x2", y=9)
L.put(43, 36, "creature", "species=turtle;behavior=wander;roam=2")
L.put(26, 32, "chest", "kind=nut;amount=8")
L.put(27, 54, "heart")
L.put(42, 55, "checkpoint")

# ---------- 4: chão que esquenta ----------
cross(L, K, 42, 56.5, 90, "hotfloor", "n=5;w=3;warm=1.2;hot=1.0", y=9, length=8)
L.put(42, 62, "checkpoint")
L.put(40, 68, "gear")
L.put(30, 66, "knight")
L.put(46, 72, "tossers")
L.put(26, 72, "vulture")
L.entity(34, 67, "sandwind", "dir=1,0;length=10;force=3;on=2;off=3", y=9)
L.line(48, 63, 48, 73, "nut", every=2)
L.put(22, 63, "checkpoint")

# ---------- 5: bondinho até a mesa alta ----------
cross(L, K, 19.5, 66, 0, "cablecar", "dy=5;dz=14;seconds=7;wait=2", y=9, length=17)

# ---------- 6: mesa alta ----------
L.put(9, 66, "checkpoint")
L.line(7, 60, 7, 80, "nut", every=2)
L.put(5, 74, "chaser")
L.put(10, 78, "spitter")
L.put(4, 70, "chest", "kind=nut;amount=6")
L.put(9, 84, "checkpoint")
ship_end(L, 6, 89, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("abismo", ("checkpoint:*", 3, "flag"))
L.mission("dunas", ("collect:nut", 8, "nut"))
L.mission("ruina", ("collect:gear", 1, "gear"))
L.mission("bondinho", ("checkpoint:*", 6, "flag"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
