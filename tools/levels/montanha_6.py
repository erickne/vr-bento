"""montanha-6 "As Cristas da Mina" (fase 42): cristas de pedra ligadas por travessias sobre o abismo.

Cada crista tem a beira na altura 9 (as travessias saem e chegam nela) e um morro no meio, subido por degraus.
Trechos, em ordem:
  1 crista do oeste: porcas, cabras e pinguins, cercado; morro com baú; bumerangue opcional
  2 caminho estreito em zigue-zague sobre o abismo (narrowpath)
  3 crista da mina: a mina (lugar grande para explorar, opcional: carrinho, elevador e galeria), golem, a engrenagem
  4 plataformas que piscam (blinkpads)
  5 crista do gigante: gigante que faz o chão tremer, lutador de barrigão, torre de vigia (opcional)
  6 ponte invisível (ghostbridge) até o pico, com nevasca (mood) e a nave
Rode: python3 tools/levels/montanha_6.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("montanha-6", "As Cristas da Mina", "mountain", 98, 56)
K = Keep()

# ---------- chão ----------
L.fill(30, 2, 53, 22, 9)             # crista do oeste
L.stairs(34, 8, 36, 12, 10, 12, along="c")
L.fill(31, 13, 36, 18, 12)           # morro do oeste
L.fill(18, 29, 53, 50, 9)            # crista da mina
L.fill(10, 57, 46, 76, 9)            # crista do gigante
L.stairs(14, 60, 18, 64, 10, 14, along="c")
L.fill(11, 65, 20, 74, 14)           # morro do gigante
L.fill(4, 82, 30, 95, 9)             # pico
L.stairs(22, 84, 26, 88, 10, 14, along="c")
L.fill(20, 89, 28, 94, 14)           # alto do pico

# ---------- 1: crista do oeste ----------
L.spawn(48, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(48, 8, 48, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 6, "creature", "species=goat;behavior=jumper;roam=3")
L.put(40, 18, "creature", "species=penguin;behavior=wander;roam=3")
L.put(51, 12, "creature", "species=goat;behavior=shy;roam=3")
L.put(51, 20, "pen", "radius=3")
L.put(33, 16, "chest", "kind=nut;amount=6")
L.put(32, 4, "itempickup", "id=boomerang")
L.put(44, 21, "checkpoint")

# ---------- 2: caminho estreito ----------
cross(L, K, 44, 22.5, 90, "narrowpath", "length=12;w=0.8;turns=3;zig=1.2", y=9, length=12, width=2)

# ---------- 3: crista da mina ----------
L.put(44, 30, "checkpoint")
L.entity(28, 40, "mine", "size=medium", y=9)       # entrada ao sul; opcional
L.put(40, 40, "gear")                              # na frente da boca da mina
L.line(50, 31, 50, 49, "nut", every=2)
L.put(44, 46, "golem")
L.put(22, 32, "chest", "kind=nut;amount=6")
L.put(36, 49, "checkpoint")

# ---------- 4: plataformas que piscam ----------
cross(L, K, 36, 50.5, 90, "blinkpads", "n=5;gap=2.4;beat=2.4;overlap=0.6", y=9, length=13)

# ---------- 5: crista do gigante ----------
L.put(36, 58, "checkpoint")
L.line(42, 58, 42, 74, "nut", every=2)
L.put(30, 70, "giant")
L.put(40, 66, "sumo")
L.entity(16, 70, "castletower", "floors=3;shape=square;roof=flat;door=w;look=light", y=14)   # opcional
L.put(13, 66, "chest", "kind=nut;amount=6")
L.put(44, 75, "heart")
L.put(24, 75, "checkpoint")

# ---------- 6: ponte invisível e pico ----------
cross(L, K, 24, 76.5, 90, "ghostbridge", "length=10;w=1.6;reveal=3", y=9, length=10)
L.put(24, 83, "checkpoint")
L.entity(16, 89, "mood", "theme=ice;w=28;h=10;d=52;dark=0.35;music=ice", y=9)
L.line(11, 84, 11, 94, "nut", every=2)
L.put(14, 86, "chaser")
L.put(12, 92, "snowman")
L.put(26, 92, "chest", "kind=nut;amount=6")
L.put(9, 84, "checkpoint")
ship_end(L, 6, 92, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("estreito", ("checkpoint:*", 3, "flag"))
L.mission("mina", ("collect:gear", 1, "gear"))
L.mission("piscar", ("checkpoint:*", 5, "flag"))
L.mission("gigante", ("collect:nut", 10, "nut"))
L.mission("invisivel", ("checkpoint:*", 7, "flag"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
