"""lua-2 "Volta na Cratera": a gravidade da Lua com buracos de 3, pedras altas e um alienzinho que vigia.

Forma do percurso: U. Sai pelo corredor sul indo para leste, sobe pela curva do leste (sapos) e volta pelo corredor
norte para oeste até a nave, que pousou do outro lado do paredão. A descida final é de tirolesa.
5 trechos: terraços -> campo de pedras (alien) -> curva dos sapos -> trilha norte (alien de ronda) -> tirolesa e nave.
5 missões. Zona lowgravity no mapa todo.
Rode: python3 tools/levels/lua_2.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, ring, walls, moon_gravity, ship, zipline

L = level("lua-2", "Volta na Cratera", "moon", 60, 24)

# ---------- chão ----------
L.fill(14, 1, 21, 12, 0)                # corredor sul: chegada
L.fill(14, 13, 21, 18, 3)               # terraço de 3 (pulo lunar)
L.fill(14, 22, 21, 44, 2)               # campo de pedras (depois de um buraco de 3)
for c in (26, 31, 36, 41):
    L.fill(15, c, 16, c + 1, 6)         # pedras altas: 4 degraus acima do campo
L.fill(10, 45, 21, 58, 2)               # curva do leste
L.fill(2, 45, 9, 58, 4)                 # topo da curva
L.fill(2, 33, 9, 44, 4)                 # trilha norte
L.fill(2, 22, 9, 29, 4)                 # depois do buraco de 3: mirante da tirolesa
L.fill(2, 14, 9, 21, 1)
L.fill(2, 1, 9, 13, 0)                  # pouso da nave
walls(L)
for c in (19, 20, 21):
    L.mark(14, c, 21, c, ".")
for c in (30, 31, 32):
    L.mark(2, c, 9, c, ".")
ring(L)
moon_gravity(L)

# ---------- trecho 1: terraços ----------
L.spawn(18, 3, yaw=90)
L.put(17, 13, "checkpoint")
L.line(16, 15, 16, 17, "crystal")

# ---------- trecho 2: campo de pedras, cristais em cima delas ----------
L.put(17, 22, "checkpoint")
L.put(15, 26, "crystal")
L.put(16, 36, "crystal")
L.put(15, 41, "crystal")
L.put(19, 27, "heart")
L.put(19, 35, "chaser", "look=alien;speed=2.6;sight=7;leash=10")

# ---------- trecho 3: curva dos sapos ----------
L.put(16, 47, "checkpoint")
L.put(19, 52, "creature", "species=frog;behavior=wander;roam=2")
L.put(13, 56, "creature", "species=frog;behavior=shy;roam=2")
L.put(16, 54, "pen", "radius=3")

# ---------- trecho 4: trilha norte, com ronda ----------
L.put(5, 47, "checkpoint")
L.put(5, 40, "patrol", "look=alien;speed=2.4;sight=7;leash=10;path=-8,0|0,0")
L.put(3, 36, "crystal")
L.put(8, 34, "crystal")
L.put(8, 42, "heart")

# ---------- trecho 5: buraco de 3, mirante e tirolesa até a nave ----------
L.put(5, 28, "checkpoint")
L.put(3, 24, "crystal")
zipline(L, 6, 23, 6, 9, 4, 0)
ship(L, 4, 4, 6, 7, yaw=90)

# ---------- missões ----------
L.mission("terracos", ("collect:crystal", 4, "crystal"))
L.mission("sapos", ("deliver:frog", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 4, "flag"))
L.mission("trilha", ("collect:crystal", 3, "crystal"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
