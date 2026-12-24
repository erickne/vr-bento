"""marte-1 "Mochila a Jato": apresenta a mochila a jato sozinha: pega no chão plano, prova num degrau de 3 e segue.

Forma do percurso: RETA de oeste para leste, numa faixa larga, até a nave no fim.
5 trechos: mochila e prateleira -> buraco de 3 -> mesa das cabras -> pedras altas (alien) -> pouso da nave.
6 missões. Segurar o pulo no ar liga o jato: pulo comprido, não voo livre; o tanque enche ao pisar no chão
ou numa plataforma de combustível.
Rode: python3 tools/levels/marte_1.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, ring, walls, ship

L = level("marte-1", "Mochila a Jato", "mars", 60, 16)

# ---------- chão ----------
L.fill(2, 1, 13, 12, 0)                 # trecho 1: chão plano da mochila
L.fill(2, 8, 5, 11, 3)                  # prateleira de 3 degraus: só com o jato
L.fill(2, 16, 13, 24, 1)                # trecho 2: depois do buraco de 3
L.fill(2, 25, 13, 36, 4)                # trecho 3: mesa das cabras
L.fill(2, 40, 13, 48, 2)                # trecho 4: pedras altas
L.fill(3, 44, 4, 45, 5)
L.fill(2, 49, 13, 58, 2)                # trecho 5: pouso da nave
walls(L)
for c in (13, 14, 15, 37, 38, 39):
    L.mark(2, c, 13, c, ".")
ring(L)

# ---------- trecho 1: a mochila, sozinha ----------
L.spawn(9, 2, yaw=90)
L.put(9, 5, "jetpack")
L.put(11, 9, "fuelpad")
L.put(3, 9, "firestone")
L.put(4, 11, "firestone")

# ---------- trecho 2: o primeiro pulo comprido ----------
L.put(8, 16, "checkpoint")
L.put(10, 20, "fuelpad")
L.put(4, 22, "firestone")
L.put(12, 23, "heart")

# ---------- trecho 3: cabras para o cercado ----------
L.put(8, 26, "checkpoint")
L.put(4, 30, "creature", "species=goat;behavior=wander;roam=2")
L.put(11, 33, "creature", "species=goat;behavior=shy;roam=2")
L.put(8, 32, "pen", "radius=3")

# ---------- trecho 4: pedras altas e um alien ----------
L.put(8, 40, "checkpoint")
L.put(10, 42, "fuelpad")
L.put(3, 44, "firestone")
L.put(11, 46, "firestone")
L.put(7, 46, "chaser", "look=alien;speed=2.4;sight=6;leash=8")

# ---------- trecho 5: a nave ----------
L.put(8, 50, "checkpoint")
L.put(3, 52, "heart")
ship(L, 6, 56, 10, 55, yaw=270)

# ---------- missões ----------
L.mission("mochila", ("collect:jetpack", 1, "jetpack"))
L.mission("prateleira", ("collect:firestone", 3, "firestone"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("pedras", ("collect:firestone", 2, "firestone"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
