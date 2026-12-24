"""gelo-2 "Vila Congelada" (anel): pista com estalactites, igloo de dois andares, subida com mola até o planalto com vilão,
escada de rede e ponte de corda no alto, tirolesa curta até o corredor e volta a pé até a nave (o percurso fecha um anel).
Rocha (altura 9) em volta; fosso de 1 célula só em volta de chão de altura 8. Rode: python3 tools/levels/gelo_2.py

Cartão 64A: o corredor da volta abre para o leste no Lago Gelado (opcional): pista de gelo com bolas de neve,
redemoinho, lampião que faz aparecer degraus até o baú alto, torre de gelo de três andares, troncos e pedras que
caem sobre a água gelada até a pistola de gelo, bonecos de neve, sapo-robô azul e pássaro-drone.
"""
import math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over, pool


def moat(level, min_height=8):
    """Abre um fosso de 1 célula em volta do chão alto: a rocha (9) fica fora do alcance do pulo simples."""
    marks = [(r, c) for r in range(level.rows) for c in range(level.cols)
             if level.h[r][c] != "9" and level.height(r, c) >= min_height]
    for r, c in marks:
        for rr in range(r - 1, r + 2):
            for cc in range(c - 1, c + 2):
                if 0 <= rr < level.rows and 0 <= cc < level.cols and level.h[rr][cc] == "9":
                    level.h[rr][cc] = "."


def nuts(L, *cells):
    for r, c in cells:
        L.put(r, c, "nut")


L = Level("gelo-2", "Vila Congelada", "ice", 60, 40)
L.fill(0, 0, 39, 59, 9)

# ---------- chão ----------
L.fill(3, 3, 10, 14, 0)                           # A: campina da nave (noroeste)
L.fill(11, 5, 24, 11, 0)                          # B: pista oeste
L.fill(25, 3, 36, 22, 0)                          # C: praça com o igloo
for i, h in enumerate((1, 2, 3)):                 # D: degraus até a mola
    L.fill(29, 23 + i, 31, 23 + i, h)
L.fill(24, 26, 36, 44, 8)                         # D: planalto
L.fill(3, 15, 6, 31, 0)                           # F: corredor da volta, onde a tirolesa pousa
L.fill(3, 32, 16, 56, 0)                          # G: Lago Gelado (cartão 64A), continua o corredor F
moat(L)

# ---------- A: campina ----------
L.spawn(6, 5, yaw=90)
L.line(6, 7, 6, 13, "nut", every=2)
L.put(4, 10, "zone", "id=nave;w=8;h=4;d=8")
L.entity(4, 10, "rocket", "tilt=35", yaw=40)
L.put(9, 12, "pen", "radius=3")
L.put(8, 5, "creature", "species=penguin;behavior=wander;roam=3")
L.put(5, 13, "creature", "species=penguin;behavior=shy;roam=3")
nuts(L, (9, 4), (3, 8))

# ---------- B: pista de gelo com estalactites no fim ----------
L.put(12, 8, "checkpoint")
L.put(17, 8, "ice", "size=3x8")                   # colunas 7-9, fileiras 13-20; margem de terra firme dos dois lados
L.line(13, 7, 20, 7, "nut", every=2)
L.line(14, 9, 20, 9, "nut", every=2)
L.line(13, 5, 21, 5, "nut", every=4)
L.line(13, 11, 21, 11, "nut", every=4)
L.put(22, 6, "icicle", "h=3.2")
L.put(22, 10, "icicle", "h=3.2")                  # o meio (colunas 7-9) fica livre

# ---------- C: praça e igloo ----------
L.put(26, 8, "checkpoint")
L.entity(31, 8, "house", "w=6;d=6;h=3;floors=2;look=tent;door=n", y=0)
L.put(31, 8, "gear")
L.entity(31, 8, "secret", "id=gelo_patins", y=4.0)
L.put(34, 15, "chest", "kind=nut;amount=8")
L.put(28, 17, "creature", "species=goat;behavior=wander;roam=3")
L.put(34, 4, "creature", "species=penguin;behavior=wander;roam=2")
L.put(35, 21, "heart")                           # desvio no canto
L.line(27, 12, 27, 20, "nut", every=2)
nuts(L, (33, 11), (35, 8))

# ---------- D: degraus, mola e planalto ----------
L.put(30, 22, "checkpoint")
L.put(30, 25, "spring", "height=6")
L.put(28, 29, "checkpoint")
L.put(30, 28, "zone", "id=alto;w=6;h=4;d=6")
L.put(26, 31, "patrol", "look=hooded;speed=2.6;sight=7;leash=10;path=8,0")
L.put(34, 30, "pen", "radius=3")
L.put(32, 33, "creature", "species=goat;behavior=jumper;roam=3")
L.put(26, 28, "creature", "species=goat;behavior=wander;roam=3")
L.line(35, 27, 35, 34, "nut", every=2)
L.put(30, 31, "crate", "drop=nut;amount=3")
L.put(32, 28, "crate", "drop=nut;amount=3")
L.put(30, 40, "chest", "kind=nut;amount=8")
L.put(36, 44, "heart")
L.put(27, 42, "checkpoint")
nuts(L, (28, 40), (32, 42), (34, 40))

# ---------- E: escada de rede, deck e ponte de corda ----------
L.entity(24, 41, "ladder", "h=6;yaw=0;look=net", y=8)
L.entity(21.5, 41, "deck", "w=6;d=6;rail=true;posts=true", y=14)
L.entity(21.5, 41, "checkpoint", y=14)
L.entity(21, 40, "nut", y=14)
L.entity(19, 41, "ropebridge", "length=12;width=1.6;yaw=0", y=14)
L.entity(11.5, 41, "deck", "w=6;d=6;rail=true;posts=true", y=14)
L.entity(11.5, 41, "checkpoint", y=14)
L.entity(12, 42, "gear", y=14)
x0, z0 = L.xz(11.5, 43)
x1, z1 = L.xz(3, 24)
L.entity(11.5, 43, "zipline", f"dx={x1 - x0:g};dy=-14;dz={z1 - z0:g};speed=8;rise=6.5;endrise=0.5", y=14,
         yaw=round(math.degrees(math.atan2(x1 - x0, z1 - z0))))

# ---------- F: volta pelo corredor ----------
L.put(4, 24, "checkpoint")
L.put(4, 19, "creature", "species=penguin;behavior=wander;roam=2")
L.line(4, 17, 4, 29, "nut", every=4)

# ---------- G: Lago Gelado (cartão 64A, tudo opcional) ----------
L.put(5, 33, "checkpoint")
L.put(4, 39, "ice", "size=6x3")
L.entity(6, 38, "snowball", "path=10,0;r=0.8;speed=2.5", y=0)
L.entity(4, 47, "lantern", "n=5;step=2.2;rise=0.95", y=0, yaw=90)
L.entity(4, 54.4, "deck", "w=3;d=3.4;look=stone", y=4.9)
L.entity(4, 54.4, "chest", "kind=nut;amount=10", y=4.9)
L.put(7, 51, "whirlwind", "r=1.4;height=5")
L.entity(11.5, 36, "castletower", "floors=3;shape=round;roof=cone;climb=stairs;door=s;look=ice", y=0)
L.entity(11.5, 36, "heart", y=10.6)
L.entity(11.5, 36.8, "nut", "amount=3", y=10.6)
L.put(14, 40, "checkpoint")
tower_over(L, 12, 41, 90, 0.0, "itempickup", "id=icegun", n=5, crumbles=2, kind="ice")
pool(L, 12, 45, 9, 7, "ice")
L.put(15, 33, "brazier"); L.put(3, 56, "brazier")
L.put(9, 44, "snowman")
L.put(14, 52, "snowman", "every=4")
L.put(6, 43, "hopper", "color=8FD3FF")
L.entity(10, 53, "bomber", "every=4", y=0)
L.put(16, 47, "prop", "model=rock_tallA;size=2"); L.put(3, 44, "prop", "model=rock_largeA;size=1.5")

# ---------- mais vida no caminho de sempre ----------
L.put(33, 19, "snowman", "every=5")
L.put(34, 37, "roller")
L.put(15, 6, "prop", "model=rock_tallC;size=1.5")

# ---------- missões (7; tipos de meta nunca se repetem em seguida) ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("igloo", ("collect:gear", 1, "gear"))
L.mission("planalto", ("zone:alto", 1, "star"))
L.mission("vilao", ("collect:villain", 1, "star"))
L.mission("pontes", ("checkpoint:*", 2, "flag"))
L.mission("nave", ("zone:nave", 1, "star"))
finish(L)
