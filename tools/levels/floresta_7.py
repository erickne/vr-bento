"""floresta-7 "O Castelo da Noite" (fase 44): floresta de noite, marretas, o castelo escuro, pilares e o túnel de vento.

Trechos, em ordem:
  1 acampamento (chão 9): porcas, raposa, ouriço e o bichinho alienígena, cercado; fogueira e tochas
  2 passarela das marretas (hammers) sobre o vazio: cada marreta treme e pisca antes de bater
  3 clareira do castelo: o castelo escuro médio (lugar grande para explorar, opcional), fantasma, corujas;
    a engrenagem na frente do portão
  4 pilares de alturas diferentes (pillars) sobre o vazio
  5 bosque fundo (mais escuro, mood): torre de robôs que tomba, palhaço-balão, encapuzado
  6 túnel de vento com obstáculos (gustcorridor) até a clareira da nave
Rode: python3 tools/levels/floresta_7.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("floresta-7", "O Castelo da Noite", "night", 96, 56)
K = Keep()

# ---------- chão ----------
L.fill(30, 2, 53, 22, 9)             # acampamento
L.fill(43, 23, 45, 31, 9)            # passarela das marretas (3 células de largura)
L.fill(16, 32, 53, 52, 9)            # clareira do castelo
L.fill(10, 60, 46, 76, 9)            # bosque fundo
L.fill(4, 82, 30, 95, 9)             # clareira da nave
L.fill(30, 2, 31, 8, 10)             # barranco do acampamento, um degrau acima (mapa no formato novo)

# ---------- 1: acampamento ----------
L.spawn(48, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(48, 8, 48, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 6, "creature", "species=fox;behavior=shy;roam=3")
L.put(36, 14, "creature", "species=hedgehog;behavior=wander;roam=3")
L.put(34, 6, "creature", "species=alien;behavior=jumper;roam=3")
L.put(51, 20, "pen", "radius=3")
L.put(40, 12, "campfire")
L.put(44, 18, "torch")
L.put(38, 18, "torch")
L.put(32, 18, "chest", "kind=nut;amount=6")
L.put(32, 12, "itempickup", "id=blower")
L.put(44, 21, "checkpoint")

# ---------- 2: marretas ----------
cross(L, K, 44, 22.5, 90, "hammers", "n=5;gap=3;w=3;up=2", y=9)

# ---------- 3: clareira do castelo ----------
L.put(44, 33, "checkpoint")
L.entity(28, 42, "castle", "size=medium;look=dark", y=9)    # entrada ao sul; opcional
L.put(44, 42, "gear")                                         # na frente do portão, do lado de fora
L.line(50, 34, 50, 50, "nut", every=2)
L.put(46, 48, "ghost")
L.put(40, 35, "owl")
L.put(40, 50, "owl")
L.put(18, 34, "chest", "kind=nut;amount=6")
L.put(36, 51, "checkpoint")

# ---------- 4: pilares ----------
cross(L, K, 36, 52.5, 90, "pillars", "n=6;gap=2.2;heights=0.6,1.2,1.8,1.2,1.8,0.8", y=9, length=15)

# ---------- 5: bosque fundo ----------
L.put(36, 61, "checkpoint")
L.entity(28, 68, "mood", "theme=night;w=34;h=10;d=72;dark=0.75;music=night", y=9)
L.line(42, 62, 42, 74, "nut", every=2)
L.put(30, 64, "stack")
L.put(22, 72, "popper")
L.put(16, 64, "hooded", "radius=6;roam=4")
L.put(34, 72, "chaser")
L.put(12, 62, "chest", "kind=nut;amount=6")
L.put(44, 74, "heart")
L.put(20, 76, "checkpoint")

# ---------- 6: túnel de vento ----------
cross(L, K, 20, 76, 90, "gustcorridor", "length=12;w=2.4;force=2.5", y=9, length=13)
L.put(20, 84, "checkpoint")
L.line(26, 84, 26, 94, "nut", every=2)
L.put(14, 90, "bat")
L.put(9, 84, "checkpoint")
ship_end(L, 6, 92, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("marretas", ("checkpoint:*", 3, "flag"))
L.mission("castelo", ("collect:gear", 1, "gear"))
L.mission("pilares", ("checkpoint:*", 5, "flag"))
L.mission("bosque", ("collect:nut", 10, "nut"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("vento", ("checkpoint:*", 7, "flag"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
