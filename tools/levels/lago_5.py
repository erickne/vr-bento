"""lago-5 "Oficina do planador" (fase longa): do sul, sobe o penhasco de molas até a oficina, ganha o planador
e atravessa planando de torre em torre (cada uma mais baixa) até a ilha da nave. Cada torre tem uma escada de
resgate para quem cair na água; o verificador só entende escadas, então a planada é atalho, não obrigação."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("lago-5", "Oficina do planador", "lake", 80, 50)
L.mark(1, 1, 48, 78, "~")

MESA = (10, 14, 16, 20)       # topo plano do penhasco: linhas 10-16, colunas 14-20
TOP = 13


def mesa():
    """Penhasco: sobe 2 degraus por célula (só molas vencem); o verificador confere cada degrau de 2."""
    r0, c0, r1, c1 = MESA
    for r in range(r0 - 6, r1 + 7):
        for c in range(c0 - 6, c1 + 7):
            d = max(r0 - r, r - r1, c0 - c, c - c1, 0)
            h = TOP - 2 * d
            if h >= 1 and 1 <= r <= 48 and 1 <= c <= 78:
                L.fill(r, c, r, c, max(h, L.height(r, c)))


def nuts(*cells):
    for r, c in cells:
        L.put(r, c, "nut")


def deck_nuts(y, *cells):
    for r, c in cells:
        L.entity(r, c, "nut", y=y)


# ---------- terra ----------
L.fill(32, 3, 46, 26, 1)                        # ilha de partida (sudoeste)
L.fill(23, 15, 31, 19, 1)                       # istmo até o penhasco
mesa()
L.fill(5, 48, 24, 76, 1)                        # ilha da nave (leste)
L.fill(8, 60, 14, 66, 2)                        # morrinho da ilha da nave

# ---------- ilha de partida ----------
L.spawn(40, 6, yaw=90)
nuts((39, 8), (41, 8), (40, 10), (38, 7), (42, 7), (39, 12), (41, 12), (37, 10), (43, 10))
L.put(38, 9, "checkpoint")
L.entity(35, 18, "house", "w=6;d=6;h=3;door=s")
L.put(35, 18, "chest", "kind=nut;amount=8")
L.entity(42, 16, "tunnel", "w=4;d=8;h=3;yaw=90")
L.put(42, 15, "chest", "kind=nut;amount=8")
L.put(42, 17, "secret", "id=lago_azul")
L.put(38, 22, "pen", "radius=3")
L.put(36, 10, "creature", "species=duck;behavior=wander;roam=3")
L.put(44, 13, "creature", "species=turtle;behavior=wander;roam=3")
L.put(34, 23, "creature", "species=bird;behavior=shy;roam=3")
L.put(44, 24, "chaser", "look=hooded;speed=3;sight=8;leash=10")
nuts((33, 5), (33, 10), (34, 13), (36, 15), (37, 20), (40, 18), (44, 20), (45, 8), (45, 16), (36, 24), (41, 24), (33, 22), (44, 5), (35, 7))
for r, c in [(33, 8), (45, 11), (39, 24), (36, 5)]:
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.put(45, 22, "prop", "model=rocks;size=2")

# ---------- istmo e o penhasco de molas ----------
nuts((30, 17), (28, 17), (26, 17), (24, 16), (24, 18), (29, 15), (27, 19))
L.put(23, 17, "checkpoint")
L.put(22, 17, "spring", "height=6")             # do pé (1) para o degrau de 5
L.put(21, 15, "nut")
L.put(20, 15, "checkpoint")
L.put(20, 17, "spring", "height=6")             # do 5 para o 9
L.put(19, 19, "nut")
L.put(18, 17, "spring", "height=6")             # do 9 para o topo (13)
L.put(21, 19, "nut")
L.put(19, 15, "nut")
L.put(18, 14, "nut")
L.put(18, 20, "nut")

# ---------- topo: a oficina do planador ----------
L.put(13, 17, "workshop", "ability=glide;cost=20")
L.put(14, 15, "checkpoint")
L.put(11, 15, "chest", "kind=nut;amount=10")
L.put(11, 19, "gear")
nuts((12, 15), (12, 19), (14, 19), (15, 16), (15, 18), (13, 15))
L.put(10, 17, "prop", "model=rock_tallA;size=3")

# ---------- torres, cada uma mais baixa (a planada): escada de resgate na água ----------
towers = [(13, 30, 7), (13, 37, 4), (13, 44, 1)]
for r, c, y in towers:
    L.entity(r, c, "deck", "w=6;d=6;rail=true;posts=true", y=y)
L.entity(15, 30, "ladder", "h=7;yaw=0;look=net")
L.entity(15, 37, "ladder", "h=4;yaw=0;look=net")
deck_nuts(7, (12, 29), (12, 31), (14, 29), (14, 31))
deck_nuts(4, (12, 36), (12, 38), (14, 36), (14, 38))
L.entity(13, 37, "secret", "id=lago_bolhas", y=4)
deck_nuts(1, (12, 43), (14, 43), (13, 45))
L.entity(13, 30, "checkpoint", y=7)
L.entity(13, 44, "checkpoint", y=1)
L.entity(13, 30, "gear", y=7)

# ---------- ilha da nave ----------
L.put(9, 50, "checkpoint")
L.put(19, 64, "checkpoint")
L.put(11, 58, "thief", "steal=gear;speed=3.5;camp=8,8")
L.put(18, 58, "patrol", "look=hooded;speed=2.6;sight=7;leash=9;path=12,0")
L.put(7, 52, "creature", "species=bird;behavior=shy;roam=3")
L.put(21, 70, "creature", "species=duck;behavior=jumper;roam=3")
L.put(22, 56, "creature", "species=turtle;behavior=wander;roam=3")
L.put(20, 74, "gear")
nuts((8, 54), (10, 52), (16, 52), (20, 54), (22, 60), (21, 66), (17, 70), (9, 69), (7, 62), (16, 61), (23, 72), (6, 74))
for r, c in [(6, 56), (23, 63), (9, 74), (20, 51)]:
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.put(15, 68, "prop", "model=rocks;size=2")
L.put(10, 73, "rocket", "tilt=20")
L.put(12, 73, "zone", "id=nave;w=4;h=3;d=4")

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("casa", ("collect:nut", 8, "nut"))
L.mission("tunel", ("collect:nut", 8, "star"))
L.mission("penhasco", ("checkpoint:*", 3, "jump"))
L.mission("oficina", ("ability:glide", 1, "wing"))
L.mission("torres", ("collect:nut", 8, "wing"))
L.mission("ilha", ("checkpoint:*", 2, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
L.save()
