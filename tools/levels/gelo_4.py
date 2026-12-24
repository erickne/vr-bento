"""gelo-4 "O Castelo de Gelo e o Iéti" (fase 39): acampamento, ponte que derrete, castelo de gelo e a arena do iéti.

Trechos, em ordem:
  1 acampamento do oeste (chão 9): porcas, pinguins e cabras, cercado; bumerangue opcional
  2 ravina: ponte de gelo que derrete atrás da criança (icebridge)
  3 campo do castelo: lago congelado escorregadio, boneco de neve, pinguim mau, pingentes que caem (avisam antes);
    o castelo de gelo médio (lugar grande para explorar, opcional) e a engrenagem na frente do portão
  4 plataformas que sobem e descem (liftpads) até o planalto (altura 11)
  5 planalto: arena de gelo com o iéti (chefão; chão de gelo); depois a nave
Rode: python3 tools/levels/gelo_4.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("gelo-4", "O Castelo de Gelo e o Iéti", "ice", 96, 56)
K = Keep()

# ---------- chão ----------
L.fill(28, 2, 53, 22, 9)             # acampamento
L.fill(18, 28, 53, 52, 9)            # campo do castelo
L.fill(4, 57, 46, 80, 11)            # planalto da arena
L.fill(4, 81, 14, 92, 11)            # mirante da nave

# ---------- 1: acampamento ----------
L.spawn(48, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(48, 8, 48, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 8, "creature", "species=penguin;behavior=wander;roam=3")
L.put(36, 12, "creature", "species=penguin;behavior=jumper;roam=3")
L.put(32, 18, "creature", "species=goat;behavior=shy;roam=3")
L.put(51, 20, "pen", "radius=3")
L.entity(38, 5, "house", "w=6;d=6;h=3;door=e", y=9)
L.put(38, 5, "chest", "kind=nut;amount=6")
L.put(30, 6, "itempickup", "id=boomerang")
L.put(30, 14, "campfire")
L.put(44, 21, "checkpoint")

# ---------- 2: ponte de gelo ----------
cross(L, K, 44, 22.5, 90, "icebridge", "length=10;w=1.8;melt=2.5", y=9, length=10)

# ---------- 3: campo do castelo ----------
L.put(44, 29, "checkpoint")
L.entity(30, 40, "castle", "size=medium;look=ice;spires=1", y=9)   # entrada ao sul; opcional
L.put(45, 40, "gear")                                               # na frente do portão, do lado de fora
L.entity(50, 36, "ice", "size=4x3", y=9)
L.line(51, 30, 51, 50, "nut", every=2)
L.put(47, 46, "snowman", "every=4")
L.put(41, 33, "penguin")
L.entity(48, 49, "icicle", "h=6", y=9)
L.entity(42, 50, "icicle", "h=6", y=9)
L.put(20, 30, "chest", "kind=nut;amount=6")
L.put(20, 50, "heart")
L.put(36, 51, "checkpoint")

# ---------- 4: plataformas que sobem ----------
cross(L, K, 36, 52.5, 90, "liftpads", "n=4;gap=2.2;h=2;period=4", y=9, length=10)

# ---------- 5: planalto e arena ----------
L.put(36, 58, "checkpoint")
L.line(42, 58, 42, 78, "nut", every=2)
L.entity(28, 70, "arena", "boss=boss_yeti;style=ice;floor=ice;springs=2;theme=ice", y=11, yaw=270)
L.put(16, 60, "creature", "species=goat;behavior=jumper;roam=3")
L.put(8, 60, "chest", "kind=nut;amount=6")
L.put(12, 78, "checkpoint")
ship_end(L, 8, 89, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("ponte", ("checkpoint:*", 3, "flag"))
L.mission("castelo", ("collect:gear", 1, "gear"))
L.mission("subida", ("collect:nut", 10, "nut"))
L.mission("chefe", ("signal:boss", 1, "star"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
