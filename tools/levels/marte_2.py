"""marte-2 "Volta no Cânion": a mochila a jato com buracos de 3 e degraus de 3 numa volta inteira.

Forma do percurso: ANEL em volta do cânion (paredão no meio). Sai do sudoeste para leste, sobe pelo leste,
volta pelo norte para oeste e desce até a nave, que está logo ao norte da chegada, do outro lado de um buraco largo.
5 trechos: chegada e mochila -> sul (pedras de fogo) -> toupeiras do sudeste -> subida do leste -> norte (ronda) e nave.
6 missões.
Rode: python3 tools/levels/marte_2.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, ring, walls, ship

L = level("marte-2", "Volta no Cânion", "mars", 60, 26)

# ---------- chão ----------
L.fill(18, 1, 23, 14, 0)                # chegada (sudoeste)
L.fill(18, 18, 23, 30, 1)               # sul, depois do buraco de 3
L.fill(18, 31, 23, 36, 4)               # degrau de 3
L.fill(18, 37, 23, 47, 2)               # toupeiras
L.fill(18, 48, 23, 58, 2)               # canto sudeste
L.fill(2, 48, 17, 58, 5)                # leste, um degrau de 3 acima
L.fill(2, 40, 7, 47, 5)                 # norte
L.fill(2, 28, 7, 36, 3)
L.fill(2, 12, 7, 24, 3)
L.fill(2, 1, 14, 11, 3)                 # oeste
L.fill(9, 1, 14, 11, 1)                 # pouso da nave
walls(L)
for r0, r1, c0, c1 in ((18, 23, 15, 17), (2, 7, 37, 39), (2, 7, 25, 27), (15, 17, 1, 11)):
    L.mark(r0, c0, r1, c1, ".")
ring(L)

# ---------- trecho 1: chegada e mochila ----------
L.spawn(21, 3, yaw=90)
L.put(20, 8, "jetpack")
L.put(22, 12, "fuelpad")

# ---------- trecho 2: sul ----------
L.put(20, 18, "checkpoint")
L.put(19, 22, "firestone")
L.put(22, 26, "firestone")
L.put(20, 29, "fuelpad")
L.put(19, 34, "firestone")
L.put(22, 33, "heart")

# ---------- trecho 3: toupeiras ----------
L.put(20, 37, "checkpoint")
L.put(19, 42, "creature", "species=mole;behavior=wander;roam=2")
L.put(22, 51, "creature", "species=mole;behavior=shy;roam=2")
L.put(21, 45, "pen", "radius=3")

# ---------- trecho 4: subida do leste ----------
L.put(16, 53, "checkpoint")
L.put(12, 50, "fuelpad")
L.put(9, 56, "firestone")
L.put(4, 52, "chaser", "look=alien;speed=2.8;sight=8;leash=10")

# ---------- trecho 5: norte, com ronda, e descida até a nave ----------
L.put(4, 44, "checkpoint")
L.put(5, 32, "patrol", "look=alien;speed=2.4;sight=7;leash=9;path=6,0|0,0")
L.put(3, 30, "firestone")
L.put(6, 20, "firestone")
L.put(4, 22, "checkpoint")
L.put(3, 14, "heart")
L.put(5, 6, "checkpoint")
ship(L, 11, 3, 12, 8, yaw=90)

# ---------- missões ----------
L.mission("mochila", ("collect:jetpack", 1, "jetpack"))
L.mission("sul", ("collect:firestone", 3, "firestone"))
L.mission("toupeiras", ("deliver:mole", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("norte", ("collect:firestone", 3, "firestone"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
