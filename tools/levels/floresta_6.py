"""floresta-6 "A Floresta Gigante" (fase 36): ravinas, vila nas árvores e a copa lá no alto.

Trechos, em ordem:
  1 clareira do sudoeste (chão 9): porcas, bichos, cabana com baú; bumerangue opcional
  2 ravina 1 (vazio): ponte pênsil que balança (caminho) ou tábuas que caem (atalho ao norte, opcional)
  3 campina das flores: abelhas, castor, sapo-robô; a vila nas árvores (lugar grande para explorar, opcional) e a engrenagem
  4 subida de 8 degraus até a copa (altura 17); troncos opcionais com coração
  5 vale dos espinhos: tábuas de balanço (pêndulos) sobre o vale; cair volta à bandeira de antes
  6 copa do norte: macaco, macaquinho que pega o item da mão, esquilos e cercado; ponte que gira até a nave
A altura 9 é o chão de todas as beiras de ravina: buraco largo entre chãos 9 passa no teste (ver kit64b).
Rode: python3 tools/levels/floresta_6.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("floresta-6", "A Floresta Gigante", "forest", 90, 56)
K = Keep()

# ---------- chão ----------
L.fill(2, 2, 53, 22, 9)              # clareira e bosque do oeste
L.fill(28, 28, 53, 52, 9)            # campina das flores (leste da ravina 1)
L.fill(2, 28, 27, 40, 9)             # bosque do norte, a leste da ravina (atalho das tábuas)
L.stairs(40, 53, 44, 60, 10, 17, along="c")   # subida de 8 degraus (10 a 17)
L.fill(36, 61, 48, 74, 17)           # copa do sul
L.fill(31, 61, 35, 74, 9)            # vale dos espinhos (rochas lá embaixo)
L.fill(8, 58, 30, 76, 17)            # copa do norte
L.fill(4, 80, 14, 87, 17)            # mirante da nave (depois da ponte que gira)
L.fill(3, 77, 15, 79, 9)             # fosso entre a copa e o mirante (espinhos lá embaixo)
# a ravina 1 (colunas 23 a 27) e o resto ficam vazios

# ---------- 1: clareira ----------
L.spawn(47, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(47, 8, 47, 16, "nut", every=2)          # missão 1: à vista do nascimento
L.put(44, 10, "creature", "species=bunny;behavior=wander;roam=3")
L.put(50, 12, "creature", "species=hedgehog;behavior=shy;roam=3")
L.put(42, 15, "creature", "species=squirrel;behavior=jumper;roam=3")
L.put(50, 19, "pen", "radius=3")
L.entity(41, 7, "house", "w=6;d=6;h=3;door=s", y=9)
L.put(41, 7, "chest", "kind=nut;amount=6")
L.put(37, 4, "itempickup", "id=boomerang")
L.line(34, 8, 34, 16, "nut", every=4)
L.put(30, 12, "hopper")
# gruta do bosque (opcional, com clima de caverna): boca ao sul, salões para o norte
L.entity(31, 8, "cave", "size=small;look=rock", y=9)
L.entity(22, 12, "chest", "kind=nut;amount=8", y=9)
L.entity(20, 6, "heart", "", y=9)
L.line(6, 4, 6, 20, "nut", every=4)                         # sapo-robô no bosque, longe do nascimento
L.put(24 - 2, 21, "checkpoint")                 # beira da ravina, ao norte (atalho)
L.put(47, 21, "checkpoint")                     # beira da ravina, no caminho

# ---------- 2: ravina 1 ----------
cross(L, K, 47, 22.5, 90, "swaybridge", "length=10;w=1.8", y=9, length=10)
cross(L, K, 22, 22.5, 90, "plankrun", "n=8;w=1.8;pace=1.1", y=9, length=10)   # opcional: atalho ao bosque do norte
L.line(12, 31, 12, 37, "nut", every=3)
L.entity(8, 34, "chest", "kind=nut;amount=6", y=9)
L.put(18, 36, "beaver")

# ---------- 3: campina das flores e vila nas árvores ----------
L.put(47, 29, "checkpoint")
L.entity(40, 30, "treevillage", "size=medium;look=jungle", y=9)   # x 30 a 62 m: colunas 28 a 46; opcional
L.entity(39, 50, "chest", "kind=nut;amount=8", y=9)
L.put(45, 38, "gear")                           # engrenagem no chão, na frente da vila
L.line(50, 31, 50, 49, "nut", every=3)
L.put(51, 44, "bee")
L.put(46, 48, "bee")
L.put(52, 36, "beaver")
L.put(34, 49, "whistler", "call=bee")
cross(L, K, 52, 40, 90, "flock", "span=8;depth=2;every=6;push=1.2", y=9)
L.put(44, 45, "pickpocket", "hold=6")
L.put(49, 41, "creature", "species=fox;behavior=shy;roam=3")

# ---------- 4: subida ----------
L.put(42, 52, "checkpoint")
L.line(41, 54, 41, 60, "nut", every=2)
L.put(39, 64, "checkpoint")                     # no alto da copa do sul
L.put(46, 66, "charger", "color=7A5A3A")
L.put(46, 72, "heart")
# opcional: pilares sobre o vazio até uma laje com baú (cair volta à bandeira da copa)
L.entity(42, 74.5, "pillars", "n=5;gap=2.2;heights=0.6,1.2,1.8,1.4,2.0", y=17, yaw=90)
L.entity(42, 81, "deck", "w=4;d=4;look=wood;rail=0", y=19)
L.entity(42, 81, "chest", "kind=nut;amount=6", y=19)

# ---------- 5: vale dos espinhos ----------
pool(L, 33, 67.5, 14, 5, "thorns", base=9.0)    # cair nos espinhos volta à bandeira da copa do sul
cross(L, K, 35.5, 66, 0, "pendulums", "n=4;gap=2.4;swing=25;chain=4", y=17, length=11)
L.put(37, 66, "checkpoint")

# ---------- 6: copa do norte ----------
L.put(29, 66, "checkpoint")
L.line(26, 60, 26, 74, "nut", every=2)
L.entity(20, 70, "castletower", "floors=3;shape=round;roof=cone;flag=1;door=s;look=wood", y=17)  # opcional
L.entity(20, 70, "chest", "kind=nut;amount=6", y=17 + 10.5)
L.put(14, 62, "creature", "species=squirrel;behavior=jumper;roam=3")
L.put(12, 70, "creature", "species=squirrel;behavior=wander;roam=3")
L.put(16, 74, "creature", "species=bunny;behavior=shy;roam=3")
L.put(24, 62, "pen", "radius=3")
L.put(18, 61, "monkey", "every=5")
L.put(10, 66, "hopper", "superjump=1")
L.put(15, 66, "mimic")
L.put(28, 72, "itempickup", "id=jetpack")
L.put(22, 75, "bomber", "every=5")
L.put(11, 76, "checkpoint")
pool(L, 9, 78, 3, 13, "thorns", base=9.0)
cross(L, K, 10, 76.5, 90, "spinbridge", "length=6;w=1.8;open=5;closed=3", y=17, length=6)

# ---------- fim ----------
L.put(8, 81, "checkpoint")
ship_end(L, 7, 85, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("ravina", ("checkpoint:*", 3, "flag"))
L.mission("vila", ("collect:gear", 1, "gear"))
L.mission("subida", ("collect:nut", 10, "nut"))
L.mission("copa", ("checkpoint:*", 3, "flag"))
L.mission("esquilos", ("deliver:squirrel", 2, "paw"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
