"""doces-3 "Torre de Bolo": a fase mais difícil dos doces: atravessar um campo de caramelo, subir por três gelatinas
e fugir de três alienzinhos.

Forma do percurso: CARACOL em volta do bolo gigante (paredão no meio), subindo a cada lado: sul (chão) para leste,
leste (+2) para norte, norte (+4) para oeste e oeste descendo até a nave, um pouco acima da chegada.
6 trechos e 7 missões.
Rode: python3 tools/levels/doces_3.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, ring, walls, ship

L = level("doces-3", "Torre de Bolo", "candy", 60, 26)

# ---------- chão ----------
L.fill(18, 1, 23, 58, 0)                # sul
L.fill(2, 48, 17, 58, 2)                # leste
L.fill(2, 40, 7, 47, 2)                 # norte, primeiro pedaço
L.fill(2, 12, 7, 37, 4)                 # norte, depois da gelatina
L.fill(2, 1, 10, 11, 4)                 # oeste
L.fill(11, 1, 15, 11, 3)                # pouso da nave
L.fill(16, 1, 17, 11, 2)                # beira: dá para descer, não para subir
walls(L)
L.mark(2, 30, 7, 30, ".")               # valeta de uma célula no norte (a ponte cobre)
L.mark(2, 38, 7, 39, "4")               # encosta da gelatina do norte
ring(L)

# ---------- trecho 1: chegada e campo de caramelo ----------
L.spawn(21, 3, yaw=90)
L.put(20, 22, "sticky", "size=10x6")
L.put(19, 20, "candy")
L.put(22, 24, "candy")
L.put(20, 28, "candy")

# ---------- trecho 2: depois do caramelo ----------
L.put(20, 33, "checkpoint")
L.put(21, 40, "chaser", "look=alien;speed=2.8;sight=8;leash=10")
L.put(19, 44, "heart")
L.put(20, 47, "checkpoint")

# ---------- trecho 3: gelatina do leste e esquilos ----------
L.put(19, 53, "bouncy", "height=4")
L.put(14, 53, "checkpoint")
L.put(11, 50, "creature", "species=squirrel;behavior=wander;roam=2")
L.put(6, 56, "creature", "species=squirrel;behavior=shy;roam=2")
L.put(9, 55, "pen", "radius=3")

# ---------- trecho 4: gelatina do norte, com ronda ----------
L.put(4, 45, "checkpoint")
L.put(4, 41, "bouncy", "height=5;color=#7BD3F7")
L.put(3, 36, "candy")
L.put(6, 34, "candy")
L.put(3, 34, "patrol", "look=alien;speed=2.6;sight=7;leash=9;path=4,0|0,0")
L.put(6, 26, "candy")

# ---------- trecho 5: botão e ponte ----------
L.put(4, 32, "plate", "signal=ponte")
L.entity(4, 31, "bridge", "signal=ponte;length=3;width=3;yaw=270", y=4)
L.put(4, 22, "checkpoint")
L.put(3, 15, "heart")
L.put(6, 18, "chaser", "look=alien;speed=3;sight=8;leash=10")

# ---------- trecho 6: oeste, descendo até a nave ----------
L.put(6, 6, "checkpoint")
L.put(12, 9, "checkpoint")
ship(L, 13, 3, 13, 8, yaw=90)

# ---------- missões ----------
L.mission("caramelo", ("collect:candy", 3, "candy"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("esquilos", ("deliver:squirrel", 2, "paw"))
L.mission("norte", ("collect:candy", 3, "candy"))
L.mission("ponte", ("signal:ponte", 1, "jump"))
L.mission("descida", ("checkpoint:*", 2, "flag"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
