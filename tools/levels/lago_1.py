"""lago-1 "Ilhas e pontes": arquipélago, patos e tartarugas, um morro alto com farol e uma casa de pescador."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("lago-1", "Ilhas e pontes", "lake", 60, 40)
L.mark(1, 1, 38, 58, "~")                       # lago raso: dá para vadear, as pontes são atalho e graça


def hill(r0, c0, r1, c1, top, base=1):
    """Morro com topo plano no retângulo e encosta de 1 degrau por célula (nunca mais que isso)."""
    for r in range(r0 - top, r1 + top + 1):
        for c in range(c0 - top, c1 + top + 1):
            d = max(r0 - r, r - r1, c0 - c, c - c1, 0)
            h = top - d
            if h >= base and 1 <= r <= 38 and 1 <= c <= 58:
                L.fill(r, c, r, c, max(h, L.height(r, c)))


def nuts(*cells):
    for r, c in cells:
        L.put(r, c, "nut")


# ---------- terra ----------
L.fill(27, 3, 37, 19, 1)                        # praia de partida (sudoeste)
L.fill(21, 9, 26, 12, 1)                        # istmo até a ilha dos patos
L.fill(14, 4, 23, 16, 1)                        # ilha dos patos
L.fill(18, 9, 20, 11, 2)                        # montinho do cercado
hill(13, 33, 15, 35, 10)                        # morro do farol: sobe de 1 a 10
L.fill(28, 26, 37, 53, 1)                       # ilha leste
L.fill(17, 49, 22, 55, 1)                       # ilhota dos troncos
L.fill(3, 48, 14, 57, 1)                        # ilha da nave
L.fill(5, 51, 9, 56, 2)                         # plataforma da nave

# ---------- começo: tudo à vista ----------
L.spawn(33, 6, yaw=60)
nuts((31, 8), (31, 10), (32, 12), (34, 12), (30, 6), (33, 9))
L.put(30, 14, "powerup", "stat=magnet")
L.put(29, 16, "checkpoint")

# ---------- ilha dos patos ----------
L.put(19, 10, "pen", "radius=3")
L.put(17, 7, "creature", "species=duck;behavior=wander;roam=3")
L.put(22, 14, "creature", "species=duck;behavior=shy;roam=3")
L.put(15, 6, "creature", "species=turtle;behavior=wander;roam=2")
L.put(17, 14, "checkpoint")
nuts((24, 10), (22, 10), (20, 6), (21, 14), (16, 10))
for r, c in [(15, 13), (22, 5), (16, 4)]:
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.entity(18, 16, "ropebridge", "length=13;width=1.6;yaw=90", y=1)   # da ilha dos patos ao pé do morro
nuts((17, 19), (17, 21), (19, 20), (19, 22))

# ---------- morro do farol ----------
L.put(14, 26, "checkpoint")
L.put(16, 29, "checkpoint")
L.put(14, 34, "chest", "kind=nut;amount=10")
L.put(15, 35, "gear")
nuts((12, 30), (10, 31), (8, 28), (16, 27), (18, 28), (20, 26))
L.put(7, 30, "prop", "model=rock_tallA;size=3")
L.entity(14, 44, "ropebridge", "length=7;width=1.6;yaw=90", y=1)   # do morro à ilha da nave
nuts((14, 46), (13, 40), (15, 41))

# ---------- ilha leste ----------
L.put(31, 32, "checkpoint")
L.entity(32, 42, "house", "w=6;d=6;h=3;door=s")
L.put(32, 41, "chest", "kind=nut;amount=8")
L.put(32, 43, "secret", "id=lago_touca")
L.put(30, 36, "creature", "species=turtle;behavior=wander;roam=3")
L.put(35, 48, "creature", "species=bird;behavior=shy;roam=3")
L.put(34, 38, "creature", "species=duck;behavior=jumper;roam=3")
nuts((30, 30), (30, 44), (30, 46), (35, 30), (35, 34), (36, 42), (36, 44), (34, 50), (31, 50))
for r, c in [(29, 38), (35, 46), (33, 28), (36, 52)]:
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.entity(27, 52, "stumps", "count=5;gap=2.2;rise=0;radius=0.7;yaw=0", y=1)   # troncos até a ilhota
nuts((26, 52), (24, 52), (22, 52))
L.put(19, 52, "gear")
L.put(20, 50, "prop", "model=rocks;size=2")

# ---------- ilha da nave ----------
L.put(10, 50, "checkpoint")
nuts((12, 50), (12, 54), (4, 50), (4, 56), (9, 49))
L.put(11, 53, "gear")
L.put(6, 53, "rocket", "tilt=20")
L.put(8, 53, "zone", "id=nave;w=4;h=3;d=4")

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("bandeira", ("checkpoint:*", 1, "flag"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("ponte", ("collect:nut", 8, "nut"))
L.mission("farol", ("checkpoint:*", 3, "flag"))
L.mission("topo", ("collect:nut", 10, "star"))
L.mission("troncos", ("collect:nut", 8, "nut"))
L.mission("ilhas", ("collect:nut", 6, "magnet"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
L.save()
