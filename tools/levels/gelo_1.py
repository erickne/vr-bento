"""gelo-1 "Planície Congelada" (serpente): cada peça do gelo aparece sozinha, num lugar seguro, antes de cobrar.

Trechos, em ordem: campina da nave -> lago de gelo (escorrega, margem larga) -> corredor das estalactites
(caminho largo ao lado) -> escada de 9 degraus até o planalto da bola de neve -> caverna de gelo (túnel com baú,
pinguim e item escondido) -> escada de corda até o mirante e tirolesa de volta à nave.
O percurso vai para leste, sobe para o norte e volta numa tirolesa só. O resto do mapa é rocha (altura 9, que ninguém sobe);
um fosso de 1 célula afasta quem está no alto (altura 8) da rocha. Rode: python3 tools/levels/gelo_1.py
"""
import math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a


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
L.fill(4, 50, 11, 57, 8)                          # F: pátio da escada de corda
moat(L)
# cartão 64A: vale da gruta (atrás da campina) e fenda de gelo (ao norte do lago)
L.fill(13, 3, 27, 20, 0)                          # G: vale da gruta
L.fill(28, 5, 29, 7, 0)                           # passagem da campina para o vale
kit64a.pit(L, 19, 23, 27, 31)                     # H: fenda, só com rocha em volta
L.fill(28, 27, 29, 27, 0)                         # beira da fenda, saindo da margem norte do lago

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

# ---------- F: escada de corda até o mirante e tirolesa de volta à nave ----------
L.put(10, 54, "checkpoint")
nuts(L, (5, 52), (9, 56), (5, 56))
L.entity(8, 54, "ladder", "h=6;yaw=0;look=rope", y=8)
L.entity(6, 54, "deck", "w=6;d=6;rail=true;posts=true", y=14)
L.entity(6, 53, "gear", "", y=14)
x0, z0 = L.xz(6, 55)
x1, z1 = L.xz(35, 9)
L.entity(6, 55, "zipline", f"dx={x1 - x0:g};dy=-14;dz={z1 - z0:g};speed=9;rise=4.5;endrise=6", y=14,
         yaw=round(math.degrees(math.atan2(x1 - x0, z1 - z0))))

# ---------- cartão 64A: gruta, fenda com plataforma, boneco de neve ----------
# G: gruta pronta (opcional) no vale atrás da campina; lá dentro, um baú.
L.entity(27, 7, "cave", "size=small")
L.entity(20, 9, "chest", "kind=nut;amount=12", y=0)
L.line(25, 4, 25, 18, "nut", every=4)
# H: fenda. Uma plataforma vai e vem sobre o buraco até a laje do coração (cair custa um coração).
L.entity(27.3, 27, "platform", "dx=0;dz=8;seconds=3;wait=1.2;w=3;d=3", y=0)
L.entity(21, 27, "deck", "w=4;d=4;look=stone;rail=true", y=0)
L.entity(20.6, 26.2, "chest", "kind=nut;amount=10", y=0)
L.entity(21.4, 27.8, "heart", y=0)
# vilões do gelo: boneco de neve que joga bolas no planalto e um encapuzado de ronda no corredor
L.put(25, 56, "snowman", "every=3")
L.put(36, 32, "patrol", "look=hooded;speed=2.2;sight=6;leash=8;path=6,0|-4,0")

# ---------- missões (7; tipos de meta nunca se repetem em seguida) ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("mirante", ("zone:mirante", 1, "star"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("caverna", ("collect:gear", 1, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))

kit64a.save(L, items=["magnet", "jetpack"])
