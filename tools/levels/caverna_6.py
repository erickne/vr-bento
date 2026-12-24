"""caverna-6 "A Gruta do Vaga-lume Gigante" (fase 43): ponte de botão, a grande caverna, carrossel e a arena de cristal.

Trechos, em ordem:
  1 salão da entrada (chão 9): porcas, toupeiras, sapos e morcegos-bicho, cercado; tinta opcional
  2 ponte que aparece ao pisar no botão (buttonbridge)
  3 salão grande: a caverna grande (lugar grande para explorar, opcional: lago, cristais e a chaminé), fantasma,
    aranha no fio, morcego; a engrenagem na boca da caverna
  4 carrossel de plataformas (spinpads) sobre o abismo
  5 gruta dos cristais (clima escuro, mood): corujas que acordam no escuro
  6 ponte levadiça de manivela (crankbridge) até a arena de cristal escura com o vaga-lume gigante (chefão); a nave
Rode: python3 tools/levels/caverna_6.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("caverna-6", "A Gruta do Vaga-lume Gigante", "cave", 96, 56)
K = Keep()

# ---------- chão ----------
L.fill(30, 2, 53, 22, 9)             # salão da entrada
L.fill(14, 28, 53, 50, 9)            # salão grande
L.fill(14, 54, 46, 70, 9)            # gruta dos cristais
L.fill(4, 76, 40, 95, 9)             # arena
L.fill(14, 54, 17, 58, 10)           # beirada dos cristais, um degrau acima (e o mapa fica no formato novo: 9 é chão)

# ---------- 1: salão da entrada ----------
L.spawn(48, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(48, 8, 48, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 6, "creature", "species=mole;behavior=shy;roam=3")
L.put(36, 14, "creature", "species=frog;behavior=jumper;roam=3")
L.put(33, 6, "creature", "species=bat;behavior=wander;roam=3")
L.put(51, 20, "pen", "radius=3")
L.put(32, 18, "chest", "kind=nut;amount=6")
L.put(38, 20, "itempickup", "id=paint")
for r, c in ((31, 3), (40, 12), (52, 14)):
    L.put(r, c, "prop", "model=mushroom_tanTall;size=2")
L.put(44, 21, "checkpoint")

# ---------- 2: ponte de botão ----------
cross(L, K, 44, 22.5, 90, "buttonbridge", "length=10;w=1.8;stay=6", y=9, length=10)

# ---------- 3: salão grande ----------
L.put(44, 29, "checkpoint")
L.entity(26, 39, "cave", "size=large;look=rock", y=9)      # boca ao sul; opcional
L.put(40, 39, "gear")                                       # na frente da boca da caverna
L.line(50, 30, 50, 48, "nut", every=2)
L.put(46, 44, "ghost")
L.put(42, 34, "spider")
L.put(38, 47, "bat")
L.put(16, 30, "chest", "kind=nut;amount=6")
L.put(36, 49, "checkpoint")

# ---------- 4: carrossel ----------
cross(L, K, 36, 51.6, 90, "spinpads", "n=3;r=3.2;speed=20", y=9, length=8)

# ---------- 5: gruta dos cristais ----------
L.put(36, 55, "checkpoint")
L.entity(30, 62, "mood", "theme=cave;w=34;h=8;d=66;dark=0.75;music=cave", y=9)
L.line(42, 56, 42, 68, "nut", every=2)
L.put(26, 58, "owl", "dark=1")
L.put(20, 66, "owl", "dark=1")
L.put(32, 68, "chaser")
L.put(16, 56, "chest", "kind=nut;amount=6")
L.put(44, 66, "heart")
L.put(24, 69, "checkpoint")

# ---------- 6: ponte de manivela e arena ----------
L.put(26, 69, "crank", "signal=ponte")
cross(L, K, 24, 70.5, 90, "crankbridge", "length=10;w=2;seconds=4;signal=ponte", y=9, length=10)
L.put(24, 77, "checkpoint")
L.entity(28, 87, "arena", "boss=boss_glow;style=crystal;dark=1;pillars=4;theme=cave", y=9, yaw=270)
L.line(38, 78, 38, 92, "nut", every=2)
L.put(10, 80, "checkpoint")
ship_end(L, 7, 91, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("botao", ("checkpoint:*", 3, "flag"))
L.mission("caverna", ("collect:gear", 1, "gear"))
L.mission("carrossel", ("checkpoint:*", 5, "flag"))
L.mission("cristais", ("collect:nut", 10, "nut"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("chefe", ("signal:boss", 1, "star"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
