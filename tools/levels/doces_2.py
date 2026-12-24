"""doces-2 "Praça dos Pirulitos": gelatina para subir, caramelo que atravessa o caminho e um alienzinho na ala leste.

Forma do percurso: ESTRELA de três braços. Da praça no sul: braço oeste (balas no caramelo, sobe pela gelatina),
braço leste (patos) e, por último, o braço norte (outra gelatina, faixa de caramelo e botão) até a nave.
5 trechos e 6 missões.
Rode: python3 tools/levels/doces_2.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, ring, walls, ship

L = level("doces-2", "Praça dos Pirulitos", "candy", 60, 26)

# ---------- chão ----------
L.fill(14, 22, 23, 37, 0)               # praça (sul, no meio)
L.fill(14, 1, 23, 21, 2)                # braço oeste: dois degraus acima
L.fill(14, 38, 23, 58, 1)               # braço leste: um degrau
L.fill(2, 22, 13, 37, 2)                # braço norte: dois degraus acima
L.fill(2, 38, 7, 47, 2)                 # pouso da nave (nordeste)
walls(L)
L.mark(9, 22, 9, 37, ".")               # valeta de uma célula antes do botão (a ponte cobre)
ring(L)

# ---------- trecho 1: praça ----------
L.spawn(21, 29, yaw=0)
L.put(18, 23, "bouncy", "height=4")

# ---------- trecho 2: braço oeste, caramelo no meio ----------
L.put(18, 19, "checkpoint")
L.put(18, 10, "sticky", "size=6x4")
L.put(17, 9, "candy")
L.put(19, 12, "candy")
L.put(15, 4, "candy")
L.put(22, 6, "candy")
L.put(21, 16, "heart")

# ---------- trecho 3: braço leste, patos ----------
L.put(18, 39, "checkpoint")
L.put(16, 47, "creature", "species=duck;behavior=wander;roam=2")
L.put(21, 54, "creature", "species=duck;behavior=shy;roam=2")
L.put(18, 51, "pen", "radius=3")
L.put(20, 44, "chaser", "look=alien;speed=2.6;sight=7;leash=10")

# ---------- trecho 4: braço norte, gelatina e faixa de caramelo ----------
L.put(15, 30, "bouncy", "height=4;color=#7BD3F7")
L.put(12, 29, "checkpoint")
L.put(11, 30, "sticky", "size=8x1")
L.put(11, 24, "heart")

# ---------- trecho 5: botão, ponte e nave ----------
L.put(7, 30, "checkpoint")
L.put(4, 25, "plate", "signal=ponte")
L.entity(10, 33, "bridge", "signal=ponte;length=3;width=3;yaw=0", y=2)
L.put(3, 33, "candy")
L.put(6, 36, "candy")
ship(L, 4, 45, 5, 41, yaw=270)

# ---------- missões ----------
L.mission("oeste", ("collect:candy", 4, "candy"))
L.mission("patos", ("deliver:duck", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("ponte", ("signal:ponte", 1, "jump"))
L.mission("norte", ("collect:candy", 2, "candy"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
