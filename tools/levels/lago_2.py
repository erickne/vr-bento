"""lago-2 "Palafitas": caminho de tábuas sobre a água para o norte, torre de rede e tirolesa entre ilhas."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("lago-2", "Palafitas", "lake", 60, 40)
L.mark(1, 1, 38, 58, "~")


def nuts(*cells):
    for r, c in cells:
        L.put(r, c, "nut")


def deck_nuts(y, *cells):
    """Porcas em cima de um deck: peça fora da grade, na altura dele."""
    for r, c in cells:
        L.entity(r, c, "nut", y=y)


# ---------- ilhas ----------
L.fill(31, 23, 37, 37, 1)                       # ilha de partida (sul)
L.fill(14, 24, 20, 36, 1)                       # ilha da torre (centro)
L.fill(20, 5, 27, 16, 1)                        # ilhota da casa palafita (oeste)
L.fill(3, 40, 9, 52, 1)                         # ilha da nave (nordeste)
L.fill(30, 44, 34, 54, 1)                       # ilhota dos patos (sudeste)

# ---------- começo ----------
L.spawn(35, 30, yaw=0)
nuts((34, 27), (34, 33), (32, 30), (36, 24), (36, 36))
L.put(31, 29, "checkpoint")
L.put(34, 35, "pen", "radius=3")
L.put(33, 25, "creature", "species=duck;behavior=wander;roam=3")
L.put(36, 31, "creature", "species=turtle;behavior=wander;roam=2")
L.put(37, 28, "prop", "model=barrel;size=1.2")
for r, c in [(32, 24), (36, 37)]:
    L.put(r, c, "prop", "model=tree_palm;size=4")

# ---------- passarela de tábuas ----------
for r in (28, 25, 22):
    L.entity(r, 30, "deck", "w=3;d=6;rail=true;posts=true", y=1)
deck_nuts(1, (29, 30), (27, 30), (26, 30), (24, 30), (23, 30), (21, 30))
# ramal oeste: tábuas até a ilhota da casa
L.entity(26, 22, "deck", "w=3;d=6;yaw=90;rail=true;posts=true", y=1)
L.entity(26, 16, "deck", "w=3;d=6;yaw=90;rail=true;posts=true", y=1)
deck_nuts(1, (26, 23), (26, 21), (26, 18), (26, 15))

# ---------- ilha da torre ----------
L.put(18, 30, "checkpoint")
nuts((19, 26), (19, 34), (16, 25), (16, 35), (17, 28), (17, 32))
L.entity(16, 30, "ladder", "h=9;yaw=0;look=net")
L.entity(14, 30, "deck", "w=6;d=6;rail=true;posts=true", y=10)
L.entity(14, 30, "checkpoint", y=10)
deck_nuts(10, (13, 29), (13, 31), (15, 29), (15, 31), (14, 29), (14, 31))
L.entity(14, 31, "gear", y=10)
L.entity(13, 30, "zipline", "dx=28;dy=-7;dz=14;speed=7", y=10)     # da torre até a ilha da nave
L.put(20, 24, "prop", "model=rock_largeA;size=3")

# ---------- ilhota da casa palafita ----------
L.entity(23, 10, "house", "w=6;d=6;h=3;door=l")
L.put(23, 10, "chest", "kind=nut;amount=8")
L.put(22, 9, "secret", "id=lago_cilindro")
L.put(24, 16, "checkpoint")
L.put(21, 7, "creature", "species=bird;behavior=shy;roam=3")
L.put(25, 12, "chaser", "look=hooded;speed=3;sight=8;leash=10")
L.put(26, 7, "gear")
nuts((22, 14), (26, 14), (21, 12), (25, 6))
L.put(20, 15, "prop", "model=barrel;size=1.2")

# ---------- ilha da nave ----------
L.put(6, 42, "checkpoint")
L.put(7, 47, "creature", "species=duck;behavior=jumper;roam=3")
L.put(8, 47, "gear")
nuts((4, 43), (4, 46), (8, 43), (8, 50), (6, 45), (5, 48))
L.put(4, 50, "rocket", "tilt=20")
L.put(6, 50, "zone", "id=nave;w=4;h=3;d=4")
L.put(3, 41, "prop", "model=tree_palm;size=4")

# ---------- ilhota dos patos ----------
L.put(32, 48, "creature", "species=duck;behavior=wander;roam=3")
nuts((31, 46), (33, 50), (32, 52), (31, 53))
L.put(34, 45, "prop", "model=rocks;size=2")
L.entity(33, 40, "deck", "w=3;d=6;yaw=90;rail=true;posts=true", y=1)
L.entity(33, 43, "deck", "w=3;d=3;yaw=90;rail=true;posts=true", y=1)
deck_nuts(1, (33, 39), (33, 41), (33, 43))

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("tabuas", ("collect:nut", 8, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("casa", ("collect:nut", 8, "star"))
L.mission("torre", ("collect:nut", 6, "jump"))
L.mission("tirolesa", ("checkpoint:*", 2, "flag"))
L.mission("ilhas", ("collect:nut", 8, "magnet"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
L.save()
