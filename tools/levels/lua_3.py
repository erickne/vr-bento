"""lua-3 "Escada de Meteoros": a fase mais difícil da Lua: buracos de 3, pedras de 4 degraus e dois alienzinhos.

Forma do percurso: ZIGUE-ZAGUE em três corredores. Sul para leste, meio para oeste, norte para leste até a nave;
paredões separam os corredores e as viradas ficam nas pontas.
6 trechos: buracos do sul -> pedras do sul (alien) -> raposas do meio -> botão e ponte -> pedras do meio (ronda)
-> corredor norte até a nave. 7 missões. Zona lowgravity no mapa todo.
Rode: python3 tools/levels/lua_3.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, ring, walls, moon_gravity, ship

L = level("lua-3", "Escada de Meteoros", "moon", 60, 28)

# ---------- corredor sul (fileiras 18 a 25), para leste ----------
L.fill(18, 1, 25, 8, 0)
L.fill(18, 12, 25, 20, 2)
L.fill(20, 15, 21, 16, 6)               # pedra alta
L.fill(18, 24, 25, 33, 1)
L.fill(18, 34, 25, 44, 4)
L.fill(21, 39, 22, 40, 8)               # pedra alta
L.fill(18, 45, 25, 58, 2)
L.fill(16, 52, 17, 58, 2)               # virada do leste
# ---------- corredor do meio (fileiras 10 a 15), para oeste ----------
L.fill(10, 45, 15, 58, 3)
L.fill(10, 33, 15, 41, 4)
L.fill(10, 22, 15, 29, 4)
L.fill(10, 14, 15, 21, 2)
L.fill(12, 17, 13, 18, 6)               # pedra alta
L.fill(10, 1, 15, 13, 1)
L.fill(8, 1, 9, 7, 1)                   # virada do oeste
# ---------- corredor norte (fileiras 2 a 7), para leste ----------
L.fill(2, 1, 7, 12, 1)
L.fill(2, 13, 7, 20, 4)
L.fill(2, 24, 7, 35, 4)
L.fill(4, 29, 5, 30, 8)                 # pedra alta
L.fill(2, 39, 7, 58, 3)
walls(L)
for r0, r1, cols in ((18, 25, (9, 10, 11, 21, 22, 23)), (10, 15, (42, 43, 44, 30, 31, 32)), (2, 7, (21, 22, 23, 36, 37, 38))):
    for c in cols:
        L.mark(r0, c, r1, c, ".")
ring(L)
moon_gravity(L)

# ---------- trecho 1: buracos do sul ----------
L.spawn(21, 3, yaw=90)
L.put(21, 12, "checkpoint")
L.put(20, 15, "crystal")
L.put(23, 30, "heart")

# ---------- trecho 2: pedras do sul ----------
L.put(21, 24, "checkpoint")
L.put(19, 26, "crystal")
L.put(21, 34, "checkpoint")
L.put(21, 39, "crystal")
L.put(24, 42, "chaser", "look=alien;speed=3;sight=8;leash=12")

# ---------- trecho 3: raposas do meio ----------
L.put(12, 50, "checkpoint")
L.put(11, 55, "creature", "species=fox;behavior=shy;roam=2")
L.put(14, 47, "creature", "species=fox;behavior=wander;roam=2")
L.put(12, 53, "pen", "radius=3")

# ---------- trecho 4: botão e ponte sobre o buraco de 3 ----------
L.put(12, 38, "checkpoint")
L.put(14, 36, "plate", "signal=ponte")
L.entity(12, 33, "bridge", "signal=ponte;length=6;width=3;yaw=270", y=4)

# ---------- trecho 5: pedras do meio, com ronda ----------
L.put(12, 27, "checkpoint")
L.put(11, 24, "crystal")
L.put(12, 17, "crystal")
L.put(12, 25, "patrol", "look=alien;speed=2.6;sight=7;leash=10;path=6,0|0,0")

# ---------- trecho 6: corredor norte até a nave ----------
L.put(4, 13, "checkpoint")
L.put(4, 16, "heart")
L.put(4, 29, "crystal")
L.put(4, 26, "checkpoint")
L.put(4, 40, "checkpoint")
L.put(6, 44, "crystal")
L.put(3, 46, "chaser", "look=alien;speed=3;sight=8;leash=12")
ship(L, 4, 56, 4, 52, yaw=270)

# ---------- missões ----------
L.mission("pedras", ("collect:crystal", 3, "crystal"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("raposas", ("deliver:fox", 2, "paw"))
L.mission("ponte", ("signal:ponte", 1, "jump"))
L.mission("meteoros", ("collect:crystal", 4, "crystal"))
L.mission("norte", ("checkpoint:*", 3, "flag"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
