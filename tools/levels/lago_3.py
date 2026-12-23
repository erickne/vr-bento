"""lago-3 "Vila de pescadores": vila em meia-lua em volta de uma baía, casas de dois andares,
cais de tábuas e uma torre de vigia em espiral de decks (1 degrau por pulo) com tirolesa até a nave."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("lago-3", "Vila de pescadores", "lake", 60, 40)
L.mark(1, 1, 38, 58, "~")


def nuts(*cells):
    for r, c in cells:
        L.put(r, c, "nut")


def deck_nuts(y, *cells):
    for r, c in cells:
        L.entity(r, c, "nut", y=y)


# ---------- terra: a vila abraça a baía ----------
L.fill(2, 2, 37, 12, 1)                         # rua oeste
L.fill(2, 2, 9, 26, 1)                          # rua norte
L.fill(31, 2, 37, 28, 1)                        # rua sul
L.fill(28, 38, 35, 52, 1)                       # pedra dos pescadores (sudeste)
L.fill(8, 42, 14, 54, 1)                        # ilhota da nave (nordeste)

# ---------- começo ----------
L.spawn(30, 8, yaw=0)
nuts((29, 6), (28, 9), (27, 5), (26, 9), (30, 11), (31, 4))
L.put(28, 8, "checkpoint")
L.put(34, 5, "pen", "radius=3")
L.put(33, 8, "creature", "species=duck;behavior=wander;roam=3")
L.put(36, 18, "creature", "species=turtle;behavior=wander;roam=3")
for r, c in [(27, 11), (36, 3), (32, 15)]:
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.put(37, 10, "prop", "model=barrel;size=1.2")

# ---------- casas de dois andares ----------
L.entity(6, 9, "house", "w=6;d=6;h=3;floors=2;door=s")
L.put(6, 9, "gear")                                             # engrenagem no térreo da casa A
L.entity(6, 20, "house", "w=6;d=6;h=3;floors=2;door=s")
L.entity(6, 20, "secret", "id=lago_casco", y=4.0)               # no andar de cima, fora do caminho
L.entity(16, 6, "house", "w=6;d=6;h=3;floors=2;door=l")
L.put(16, 6, "chest", "kind=nut;amount=8")
L.entity(25, 6, "house", "w=6;d=6;h=3;floors=2;door=l")
L.put(25, 6, "chest", "kind=nut;amount=8")
L.entity(34, 13, "house", "w=6;d=6;h=3;floors=1;door=n")
L.put(34, 13, "gear")
L.entity(34, 24, "house", "w=6;d=6;h=3;floors=2;door=n")
L.put(34, 24, "chest", "kind=nut;amount=6")
nuts((12, 4), (13, 10), (21, 4), (21, 10), (30, 12), (36, 22), (36, 27), (32, 20), (32, 26))

# ---------- rua norte e o vigia ----------
L.put(8, 14, "checkpoint")
L.put(13, 9, "checkpoint")
L.put(34, 18, "checkpoint")
L.put(3, 14, "patrol", "look=hooded;speed=2.8;sight=7;leash=9;path=16,0")
L.put(4, 25, "creature", "species=bird;behavior=shy;roam=3")
L.put(12, 3, "creature", "species=duck;behavior=jumper;roam=2")
nuts((4, 5), (4, 11), (3, 17), (8, 18), (8, 24), (4, 22), (7, 4))

# ---------- cais e torre de vigia em espiral ----------
for c in (15, 18, 21, 24, 27):
    L.entity(20, c, "deck", "w=3;d=6;yaw=90;rail=true;posts=true", y=1)
deck_nuts(1, (20, 14), (20, 16), (20, 18), (20, 20), (20, 22), (20, 24), (20, 26))
L.entity(20, 28, "checkpoint", y=1)
spiral = [(20, 30, 2), (20, 32, 3), (20, 34, 4), (18, 34, 5), (16, 34, 6), (16, 32, 7), (16, 30, 8), (18, 30, 9)]
for r, c, y in spiral:
    L.entity(r, c, "deck", "w=3;d=3;rail=true", y=y)
deck_nuts(3, (20, 32))
deck_nuts(5, (18, 34))
deck_nuts(7, (16, 32))
deck_nuts(9, (18, 30))
L.entity(18, 32, "deck", "w=4;d=4;rail=true;posts=true", y=10)   # topo da torre
L.entity(18, 32, "checkpoint", y=10)
L.entity(17, 33, "gear", y=10)
deck_nuts(10, (19, 31), (19, 33), (17, 31))
L.entity(18, 33, "zipline", "dx=32;dy=-8;dz=14;speed=8", y=10)   # do topo até a ilhota da nave

# ---------- pedra dos pescadores ----------
L.put(31, 40, "checkpoint")
L.entity(31, 45, "tunnel", "w=4;d=8;h=3;yaw=0")
L.put(31, 45, "chest", "kind=nut;amount=8")
L.put(33, 41, "pen", "radius=3")
L.put(30, 42, "creature", "species=turtle;behavior=wander;roam=3")
L.put(33, 49, "creature", "species=duck;behavior=wander;roam=3")
nuts((29, 40), (29, 50), (34, 45), (34, 50), (30, 48))
L.put(34, 40, "prop", "model=rocks;size=2")
L.put(35, 51, "prop", "model=tree_palm;size=4")

# ---------- ilhota da nave ----------
L.put(11, 44, "checkpoint")
L.put(13, 47, "gear")
nuts((9, 44), (9, 52), (13, 52), (11, 49), (10, 46))
L.put(10, 51, "rocket", "tilt=20")
L.put(12, 50, "zone", "id=nave;w=4;h=3;d=4")

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("rua", ("collect:nut", 8, "nut"))
L.mission("bichos", ("deliver:*", 4, "paw"))
L.mission("casas", ("collect:nut", 8, "star"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("cais", ("collect:nut", 6, "speed"))
L.mission("torre", ("checkpoint:*", 2, "jump"))
L.mission("topo", ("collect:nut", 6, "nut"))
L.mission("pedra", ("collect:nut", 8, "magnet"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
L.save()
