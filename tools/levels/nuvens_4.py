"""nuvens-4 "O Dirigível das Tempestades" (fase 41): arco-íris, pedras flutuantes, dirigível e o redemoinho até o topo.

Tudo é ilha no céu. As ilhas de baixo ficam na altura 9 (rocha das fases novas: o vão entre elas passa no teste
de buraco); a ilha do dirigível fica em 13 e o topo em 19.
Trechos, em ordem:
  1 ilha do começo: porcas, coelhos, pássaros e cabras, cercado; jetpack opcional
  2 ponte de arco-íris que pisca e some (esperar ela voltar)
  3 ilha da baleia: baleia das nuvens que sopra, balão bravo, a engrenagem
  4 pedras flutuantes até a ilha da tempestade (nuvem escura com relâmpagos de mentira, mood), falcão
  5 dirigível da ilha da tempestade até a ilha alta (altura 13)
  6 redemoinho (vortexlift) até o topo (altura 19), com a nave
Rode: python3 tools/levels/nuvens_4.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("nuvens-4", "O Dirigível das Tempestades", "clouds", 98, 56)
K = Keep()

# ---------- chão ----------
L.fill(32, 2, 53, 20, 9)             # ilha do começo
L.fill(28, 26, 53, 46, 9)            # ilha da baleia
L.fill(22, 54, 46, 72, 9)            # ilha da tempestade
L.fill(4, 54, 14, 76, 13)            # ilha do dirigível
L.fill(2, 78, 16, 95, 19)            # topo

# ---------- 1: ilha do começo ----------
L.spawn(48, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(48, 8, 48, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 6, "creature", "species=bunny;behavior=jumper;roam=3")
L.put(38, 14, "creature", "species=bird;behavior=wander;roam=3")
L.put(34, 8, "creature", "species=goat;behavior=shy;roam=3")
L.put(51, 18, "pen", "radius=3")
L.put(34, 18, "itempickup", "id=jetpack")
L.put(36, 4, "chest", "kind=nut;amount=6")
L.put(40, 19, "checkpoint")

# ---------- 2: arco-íris ----------
cross(L, K, 40, 20.5, 90, "rainbow", "length=10;w=2;on=5;off=2.5;arc=1", y=9, length=10)

# ---------- 3: ilha da baleia ----------
L.put(40, 27, "checkpoint")
L.put(46, 40, "gear")
L.line(51, 28, 51, 44, "nut", every=2)
L.entity(32, 38, "cloudwhale", "", y=13)
L.put(44, 32, "balloonist")
L.put(30, 30, "cloudbounce")
L.entity(30, 33, "deck", "w=4;d=4;look=stone;rail=0", y=12.5)        # opcional: nuvem alta com baú
L.entity(30, 33, "chest", "kind=nut;amount=6", y=12.5)
L.put(36, 45, "checkpoint")

# ---------- 4: pedras flutuantes ----------
cross(L, K, 36, 46.5, 90, "floatrocks", "n=5;gap=2.6;rise=0.3", y=9, length=14)
L.put(36, 55, "checkpoint")
L.entity(34, 63, "mood", "theme=clouds;w=36;h=10;d=48;dark=0.55;music=clouds", y=9)
L.put(30, 66, "stormcloud")
L.put(40, 70, "diver")
L.line(44, 56, 44, 70, "nut", every=2)
L.put(42, 70, "heart")
L.put(24, 62, "checkpoint")

# ---------- 5: dirigível ----------
cross(L, K, 21.5, 62, 0, "airship", "dx=0;dy=4;dz=14;arc=3;seconds=8;wait=3", y=9, length=16)

# ---------- 6: ilha do dirigível e o redemoinho ----------
L.put(12, 62, "checkpoint")
L.line(6, 56, 6, 74, "nut", every=2)
L.put(10, 70, "chaser")
L.put(5, 58, "chest", "kind=nut;amount=6")
L.put(9, 74, "checkpoint")
cross(L, K, 9, 76, 90, "vortexlift", "height=6.8;r=2.4", y=13, length=4)
L.put(9, 81, "checkpoint")
L.line(14, 80, 14, 92, "nut", every=3)
L.put(4, 86, "stormcloud")
ship_end(L, 6, 92, launch=False, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("arcoiris", ("checkpoint:*", 3, "flag"))
L.mission("baleia", ("collect:gear", 1, "gear"))
L.mission("pedras", ("checkpoint:*", 5, "flag"))
L.mission("tempestade", ("collect:nut", 10, "nut"))
L.mission("dirigivel", ("checkpoint:*", 7, "flag"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
