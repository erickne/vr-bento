"""gelo-1 "Planície Congelada": cada peça do gelo aparece sozinha, num lugar seguro, antes de cobrar.

Trechos, em ordem: campina da nave -> lago de gelo (escorrega, margem larga) -> corredor das estalactites
(caminho largo ao lado) -> escada de 9 degraus até o planalto da bola de neve -> caverna de gelo (túnel com baú,
pinguim e item escondido) -> botão que faz aparecer a ponte -> escada de corda até o mirante e tirolesa de volta à nave.
O resto do mapa é rocha (altura 9, que ninguém sobe); um fosso de 1 célula afasta quem está no alto (altura 8)
da rocha. Rode: python3 tools/levels/gelo_1.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level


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


L = Level("gelo-1", "Planície Congelada", "ice", 60, 40)
L.fill(0, 0, 39, 59, 9)                           # massa de rocha: o que não é chão é parede

# ---------- chão ----------
L.fill(30, 2, 37, 13, 0)                          # A: campina da nave
L.fill(30, 14, 37, 27, 0)                         # B: lago de gelo
L.fill(31, 28, 37, 41, 0)                         # C: corredor das estalactites
L.fill(27, 33, 30, 36, 0)                         # nicho do coração (ao norte do corredor)
for i in range(9):                                # D: escada de 9 degraus (1 por célula): alturas 0 a 8
    L.fill(33, 42 + i, 35, 42 + i, i)
L.fill(24, 51, 37, 57, 8)                         # D: planalto da bola de neve
L.fill(12, 52, 23, 56, 7)                         # E: caverna de gelo (altura 7 dispensa o fosso)
L.fill(4, 50, 11, 57, 8)                          # F: pátio do botão
L.fill(4, 38, 11, 43, 8)                          # F: pátio do outro lado da ponte
L.fill(4, 49, 11, 49, 7)                          # a vala sob a ponte: desce 1 degrau de cada lado
L.fill(4, 44, 11, 44, 7)
L.fill(4, 45, 11, 48, 6)
moat(L)

# ---------- A: campina ----------
L.spawn(34, 4, yaw=90)
L.line(34, 6, 34, 12, "nut", every=2)             # primeira missão, à vista
L.put(31, 9, "zone", "id=nave;w=8;h=4;d=8")
L.entity(31, 9, "rocket", "tilt=40", yaw=-50)
L.put(35, 11, "pen", "radius=3")
L.put(32, 5, "creature", "species=penguin;behavior=wander;roam=3")
L.put(36, 7, "creature", "species=penguin;behavior=shy;roam=3")
nuts(L, (32, 12), (36, 3), (31, 3))

# ---------- B: lago de gelo (a pista é larga e a margem de terra firme corre dos dois lados) ----------
L.put(33, 14, "checkpoint")
L.put(33, 20, "ice", "size=9x5")                  # colunas 16-24, fileiras 31-35
L.line(32, 16, 32, 24, "nut", every=2)            # porcas em cima do gelo
L.line(30, 15, 30, 26, "nut", every=3)            # porcas na margem norte
L.line(37, 15, 37, 26, "nut", every=3)            # porcas na margem sul
L.put(34, 26, "chest", "kind=nut;amount=8")
L.put(37, 20, "creature", "species=goat;behavior=wander;roam=2")

# ---------- C: estalactites, com o caminho do sul sempre livre ----------
L.put(35, 29, "checkpoint")
for c in (31, 35, 39):
    L.put(32, c, "icicle", "h=3.2")               # só na metade norte do corredor
L.line(31, 29, 31, 40, "nut", every=2)            # porcas perto das estalactites (a 2 m, fora do alcance)
L.line(35, 30, 35, 40, "nut", every=2)            # porcas no caminho largo do sul
L.put(28, 35, "heart")                            # desvio pelo nicho
L.put(36, 38, "creature", "species=penguin;behavior=wander;roam=2")

# ---------- D: escada e planalto com a bola de neve ----------
L.put(34, 42, "checkpoint")
L.line(34, 43, 34, 49, "nut", every=2)
L.put(34, 53, "zone", "id=mirante;w=6;h=4;d=6")
L.put(36, 52, "checkpoint")
L.put(30, 52, "snowball", "path=10,0;r=0.8;speed=3")   # rola na fileira 30; o planalto é largo dos dois lados
L.line(27, 52, 27, 56, "nut", every=2)
L.put(35, 55, "pen", "radius=3")
L.put(33, 53, "creature", "species=goat;behavior=wander;roam=3")
L.put(26, 55, "creature", "species=goat;behavior=jumper;roam=2")
L.put(37, 57, "heart")

# ---------- E: caverna de gelo ----------
L.put(24, 54, "checkpoint")
L.entity(17.5, 54, "tunnel", "w=10;d=24;h=3;yaw=0", y=7)
L.put(20, 54, "chest", "kind=nut;amount=8")
L.put(14, 53, "gear")
L.put(22, 52, "secret", "id=gelo_gorro")         # no canto do túnel, fora do caminho
L.put(18, 56, "creature", "species=penguin;behavior=shy;roam=2")
L.line(22, 55, 22, 56, "nut")
L.line(16, 52, 16, 56, "nut", every=2)

# ---------- F: botão e ponte ----------
L.put(10, 54, "checkpoint")
L.put(7, 55, "plate", "signal=ponte;radius=1.2")
L.entity(7, 49, "bridge", "signal=ponte;length=11;width=3;yaw=270", y=8)
nuts(L, (5, 52), (9, 56), (5, 56))
L.put(8, 41, "checkpoint")
L.put(10, 42, "gear")
nuts(L, (5, 42), (10, 39), (6, 44))

# ---------- G: escada de corda até o mirante e tirolesa de volta à nave ----------
L.entity(8, 40, "ladder", "h=6;yaw=0;look=rope", y=8)
L.entity(6, 40, "deck", "w=6;d=6;rail=true;posts=true", y=14)
L.entity(6, 39, "gear", "", y=14)
x0, z0 = L.xz(6, 41)
x1, z1 = L.xz(31, 10)
L.entity(6, 41, "zipline", f"dx={x1 - x0:g};dy=-14;dz={z1 - z0:g};speed=9", y=14, yaw=-120)

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("estalactites", ("collect:nut", 6, "nut"))
L.mission("mirante", ("zone:mirante", 1, "star"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("caverna", ("collect:gear", 1, "gear"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("motor", ("collect:gear", 2, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))

L.save()
