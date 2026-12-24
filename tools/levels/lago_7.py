"""lago-7 "A Baía dos Gansos" (fase 45): camas elásticas, o naufrágio, os balões até o penhasco e o vento de lado.

Como no lago-6, as ilhas baixas ficam na altura 2 e os canais são água rasa com perigo azul por cima. O penhasco e
a ponta da nave ficam na altura 9 (a água encosta nele: o teste de degrau não olha a altura 9).
Trechos, em ordem:
  1 praia (altura 2): porcas, patos, tartarugas e pássaros, cercado; soprador opcional
  2 canal 1: camas elásticas (trampolines, só de ida)
  3 ilha do naufrágio: navio grande naufragado (lugar grande para explorar, opcional), gansos em V, o grandão de
    duas caras, caranguejo; a engrenagem na areia
  4 cacho de balões (balloons) que sobe ao penhasco (altura 9)
  5 penhasco: gruta do mar (caverna média, opcional), polvo na água
  6 passarela com vento de lado (voidwind) até a ponta da nave, com pôr do sol (mood)
Rode: python3 tools/levels/lago_7.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("lago-7", "A Baía dos Gansos", "lake", 98, 56)
K = Keep()


def channel(r0, c0, r1, c1):
    """Canal de água funda: água rasa com o perigo por cima."""
    L.fill(r0, c0, r1, c1, 0)
    L.mark(r0, c0, r1, c1, "~")
    pool(L, (r0 + r1) / 2, (c0 + c1) / 2, c1 - c0 + 1, r1 - r0 + 1, "water", base=0.0)


# ---------- chão ----------
L.fill(28, 2, 52, 20, 2)             # praia
channel(28, 21, 52, 28)
L.fill(22, 29, 52, 52, 2)            # ilha do naufrágio
channel(22, 53, 52, 55)
L.fill(8, 56, 40, 74, 9)             # penhasco
L.fill(8, 56, 10, 62, 10)            # topo do penhasco, um degrau acima (mapa no formato novo)
L.fill(4, 81, 30, 95, 9)             # ponta da nave

# ---------- 1: praia ----------
L.spawn(47, 4, yaw=90)
L.put(45, 6, "checkpoint")
L.line(47, 8, 47, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 8, "creature", "species=duck;behavior=wander;roam=3")
L.put(36, 14, "creature", "species=turtle;behavior=shy;roam=2")
L.put(32, 6, "creature", "species=bird;behavior=jumper;roam=3")
L.put(50, 18, "pen", "radius=3")
L.put(30, 14, "itempickup", "id=blower")
L.put(30, 19, "chest", "kind=nut;amount=6")
for r, c in ((29, 3), (38, 19), (51, 9)):
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.put(40, 19, "checkpoint")

# ---------- 2: camas elásticas ----------
cross(L, K, 40, 20.5, 90, "trampolines", "n=5;gap=3;height=3", y=2, length=17)

# ---------- 3: ilha do naufrágio ----------
L.put(40, 30, "checkpoint")
L.entity(34, 42, "ship", "size=large;wreck=1", y=2)    # opcional: convés, porão, cabine e cesto da gávea
L.put(50, 42, "gear")                                  # na areia, ao sul do navio
L.line(50, 31, 50, 39, "nut", every=2)
L.entity(46, 40, "geese", "lane=16", y=2)
L.put(28, 48, "twins")
L.put(46, 33, "crab")
L.put(24, 32, "chest", "kind=nut;amount=6")
L.put(44, 51, "heart")
L.put(30, 51, "checkpoint")

# ---------- 4: balões ----------
cross(L, K, 30, 52, 90, "balloons", "h=7;dz=8;seconds=5", y=2, length=8)

# ---------- 5: penhasco ----------
L.put(30, 57, "checkpoint")
L.entity(24, 66, "cave", "size=medium;look=rock", y=9)     # gruta do mar; opcional
L.line(38, 58, 38, 72, "nut", every=2)
L.entity(46, 54, "octopus", "", y=0)
L.put(14, 58, "chaser")
L.put(12, 72, "chest", "kind=nut;amount=6")
L.put(14, 73, "checkpoint")

# ---------- 6: vento de lado ----------
cross(L, K, 14, 74.5, 90, "voidwind", "length=12;w=1.6;force=3;on=2;off=3", y=9, length=12)
L.put(14, 82, "checkpoint")
L.entity(16, 88, "mood", "theme=night;w=28;h=10;d=52;dark=0.35;music=lake", y=9)
L.line(24, 82, 24, 94, "nut", every=2)
L.put(18, 90, "gull")
L.put(8, 84, "checkpoint")
ship_end(L, 6, 92, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("camas", ("checkpoint:*", 3, "flag"))
L.mission("naufragio", ("collect:gear", 1, "gear"))
L.mission("baloes", ("checkpoint:*", 5, "flag"))
L.mission("penhasco", ("collect:nut", 10, "nut"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("vento", ("checkpoint:*", 7, "flag"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
