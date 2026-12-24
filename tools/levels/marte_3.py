"""marte-3 "Serra Vermelha": a fase mais difícil de Marte: pedras de 6 degraus (dois jatos seguidos), buracos de 3,
um alien que persegue e outro de ronda.

Forma do percurso: SERPENTE de norte a sul em quatro corredores: desce o primeiro, sobe o segundo, desce o terceiro
e sobe o quarto até a nave; os paredões separam os corredores e as passagens ficam nas pontas, uma em cima e outra embaixo.
6 trechos e 7 missões.
Rode: python3 tools/levels/marte_3.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, ring, walls, ship

L = level("marte-3", "Serra Vermelha", "mars", 60, 26)
LANES = ((1, 13), (15, 28), (30, 43), (45, 58))

# ---------- chão: cada corredor em três patamares, com um buraco de 3 fileiras ----------
def lane(i, north, south, low):
    c0, c1 = LANES[i]
    L.fill(2, c0, 8, c1, north)
    L.fill(12, c0, 17, c1, low)
    L.fill(18, c0, 23, c1, south)

lane(0, 0, 3, 2)
lane(1, 4, 3, 5)
lane(2, 4, 5, 2)
lane(3, 3, 5, 2)
L.fill(14, 6, 15, 7, 5)                 # pedras altas, no meio dos corredores
L.fill(14, 21, 15, 22, 8)
L.fill(19, 36, 20, 37, 8)
L.fill(20, 14, 23, 14, 3)               # passagens
L.fill(2, 29, 5, 29, 4)
L.fill(18, 44, 21, 44, 5)
walls(L)
for c0, c1 in LANES:
    L.mark(9, c0, 11, c1, ".")
ring(L)

# ---------- trecho 1: chegada e mochila (corredor 1, descendo) ----------
L.spawn(4, 4, yaw=180)
L.put(5, 8, "jetpack")
L.put(7, 11, "fuelpad")
L.put(14, 6, "firestone")
L.put(20, 4, "checkpoint")
L.put(22, 10, "heart")

# ---------- trecho 2: pedra alta e pássaros (corredor 2, subindo) ----------
L.put(20, 17, "checkpoint")
L.put(14, 21, "firestone")
L.put(16, 26, "fuelpad")
L.put(13, 17, "creature", "species=bird;behavior=wander;roam=2")
L.put(5, 25, "creature", "species=bird;behavior=shy;roam=2")
L.put(5, 19, "pen", "radius=3")

# ---------- trecho 3: botão e ponte (corredor 3, descendo) ----------
L.put(4, 32, "checkpoint")
L.put(6, 40, "plate", "signal=ponte")
L.entity(8, 36, "bridge", "signal=ponte;length=6;width=3;yaw=180", y=4)
L.put(14, 33, "fuelpad")
L.put(15, 40, "firestone")

# ---------- trecho 4: pedra alta com alien de ronda ----------
L.put(16, 36, "checkpoint")
L.put(19, 36, "firestone")
L.put(22, 33, "patrol", "look=alien;speed=2.6;sight=7;leash=9;path=8,0|0,0")

# ---------- trecho 5: subida final (corredor 4) ----------
L.put(20, 47, "checkpoint")
L.put(22, 55, "heart")
L.put(14, 50, "firestone")
L.put(15, 55, "chaser", "look=alien;speed=3;sight=8;leash=10")
L.put(13, 46, "fuelpad")

# ---------- trecho 6: a nave ----------
L.put(7, 51, "checkpoint")
L.put(3, 47, "firestone")
ship(L, 4, 56, 5, 52, yaw=270)

# ---------- missões ----------
L.mission("mochila", ("collect:jetpack", 1, "jetpack"))
L.mission("pedras", ("collect:firestone", 3, "firestone"))
L.mission("passaros", ("deliver:bird", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("ponte", ("signal:ponte", 1, "jump"))
L.mission("serra", ("collect:firestone", 3, "firestone"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
