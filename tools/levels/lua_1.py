"""lua-1 "Primeiros Pulos": apresenta a gravidade da Lua sozinha, num caminho reto e com chão plano em volta.

Forma do percurso: RETA de oeste para leste, numa faixa larga; a nave está no fim, do outro lado.
5 trechos: bloco dos cristais -> buracos de 2 -> campo dos coelhos -> pedras da cratera -> botão e ponte até a nave.
6 missões, uma de cada tipo depois da outra. Na Lua todo pulo vai mais alto e mais longe (zona lowgravity no mapa todo).
Rode: python3 tools/levels/lua_1.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, ring, walls, moon_gravity, ship

L = level("lua-1", "Primeiros Pulos", "moon", 60, 16)

# ---------- chão: faixa de oeste a leste (fileiras 2 a 13) ----------
L.fill(2, 1, 13, 12, 0)                 # trecho 1: planície da chegada
L.fill(6, 6, 9, 8, 3)                   # bloco de 3 degraus: só o pulo lunar sobe
L.fill(2, 15, 13, 17, 0)                # trecho 2: ilha entre dois buracos de 2 células
L.fill(2, 20, 13, 22, 1)
L.fill(2, 23, 13, 34, 3)                # trecho 3: campo alto dos coelhos
L.fill(2, 35, 13, 36, 5)                # trecho 4: pedras da cratera
L.fill(2, 39, 13, 40, 6)
L.fill(2, 43, 13, 50, 4)                # trecho 5: beira do vale, botão
L.fill(2, 54, 13, 58, 4)                # do outro lado do vale: a nave
walls(L)
for c in (13, 14, 18, 19, 37, 38, 41, 42, 51, 52, 53):
    L.mark(2, c, 13, c, ".")
ring(L)
moon_gravity(L)

# ---------- trecho 1: o pulo lunar, sozinho e seguro ----------
L.spawn(8, 2, yaw=90)
L.line(7, 6, 7, 8, "crystal")           # missão 1: três cristais em cima do bloco
L.put(4, 9, "heart")

# ---------- trecho 2: buracos de 2 células ----------
L.put(8, 11, "checkpoint")
L.put(8, 16, "checkpoint")
L.put(4, 21, "crystal")

# ---------- trecho 3: coelhos para o cercado ----------
L.put(8, 23, "checkpoint")
L.put(5, 27, "creature", "species=bunny;behavior=wander;roam=2")
L.put(11, 28, "creature", "species=bunny;behavior=shy;roam=2")
L.put(8, 32, "pen", "radius=3")

# ---------- trecho 4: pedras da cratera, um cristal em cada ----------
L.put(8, 35, "checkpoint")
L.put(5, 36, "crystal")
L.put(10, 40, "crystal")
L.put(11, 44, "heart")

# ---------- trecho 5: botão que estende a ponte (o vale também se pula) ----------
L.put(8, 44, "checkpoint")
L.put(5, 47, "plate", "signal=ponte")
L.entity(8, 51, "bridge", "signal=ponte;length=6;width=3;yaw=90", y=4)
ship(L, 5, 57, 10, 56, tilt=0, yaw=270)

# ---------- missões ----------
L.mission("bloco", ("collect:crystal", 3, "crystal"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("coelhos", ("deliver:bunny", 2, "paw"))
L.mission("cratera", ("collect:crystal", 3, "crystal"))
L.mission("ponte", ("signal:ponte", 1, "jump"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
