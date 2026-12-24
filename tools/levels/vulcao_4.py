"""vulcao-4 "O Coração do Vulcão" (fase 47, a última): rio de lava, maré de lava, cascata, bolhas que pulam e o rei da lava.

A fase mais difícil da historinha. Os salões são ligados por passarelas de pedra (altura 9) sobre o vazio, e cada
passarela tem um desafio de lava; antes de cada uma há bandeira. No fim, a arena com chão de lava e o rei da lava
(boss_magma, com mais vida que o normal); vencido, a nave decola e vem o fim da historinha.
Trechos, em ordem:
  1 salão da entrada: porcas, toupeiras, sapos e morcegos-bicho, cercado; arma de gelo opcional
  2 rio de lava com pedras-jangada (lavariver)
  3 salão da masmorra: masmorra com praça por cima (lugar grande para explorar, opcional), bolhas de magma, golem;
    a engrenagem na praça
  4 maré de lava (lavatide): esperar a lava baixar e pular nas pedras
  5 salão da fumaça (clima escuro de vulcão, mood): gigante, perseguidor
  6 cascata de lava (lavafall) e bolhas que pulam (lavahop) na passarela do leste
  7 arena do rei da lava; depois a nave, que decola
Rode: python3 tools/levels/vulcao_4.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("vulcao-4", "O Coração do Vulcão", "volcano", 98, 56)
K = Keep()

# ---------- chão ----------
L.fill(30, 2, 53, 20, 9)             # salão da entrada
L.fill(41, 21, 47, 31, 9)            # passarela do rio (7 de largura)
L.fill(20, 32, 53, 52, 9)            # salão da masmorra
L.fill(35, 53, 37, 64, 9)            # passarela da maré (3 de largura)
L.fill(8, 65, 46, 78, 9)             # salão da fumaça
L.fill(9, 79, 11, 83, 9)             # passarela da cascata (3 de largura)
L.fill(2, 84, 53, 96, 9)             # salão da arena
L.fill(30, 2, 31, 7, 10)             # beirada da entrada, um degrau acima (mapa no formato novo)

# ---------- 1: salão da entrada ----------
L.spawn(48, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(48, 8, 48, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 6, "creature", "species=mole;behavior=shy;roam=3")
L.put(36, 14, "creature", "species=frog;behavior=jumper;roam=3")
L.put(33, 6, "creature", "species=bat;behavior=wander;roam=3")
L.put(51, 18, "pen", "radius=3")
L.put(33, 16, "chest", "kind=nut;amount=6")
L.put(38, 18, "itempickup", "id=icegun")
L.put(44, 20, "checkpoint")

# ---------- 2: rio de lava ----------
cross(L, K, 44, 22.5, 90, "lavariver", "lanes=3;span=14;drift=1", y=9, length=8, width=3)

# ---------- 3: salão da masmorra ----------
L.put(44, 29, "checkpoint")
L.entity(28, 42, "dungeon", "w=16;d=12;mood=cave", y=9)    # opcional: celas, tochas e a alavanca do fim
L.put(40, 42, "gear")
L.line(50, 33, 50, 51, "nut", every=2)
L.put(46, 46, "magma")
L.put(42, 36, "magma")
L.put(24, 50, "golem")
L.put(22, 34, "chest", "kind=nut;amount=6")
L.put(36, 52, "checkpoint")

# ---------- 4: maré de lava ----------
cross(L, K, 36, 53.5, 90, "lavatide", "n=4;gap=2;w=6;low=4;high=3", y=9, length=10, width=1)

# ---------- 5: salão da fumaça ----------
L.put(36, 66, "checkpoint")
L.entity(27, 71, "mood", "theme=volcano;w=28;h=10;d=76;dark=0.65;music=volcano", y=9)
L.line(42, 66, 42, 76, "nut", every=2)
L.put(30, 72, "giant")
L.put(20, 68, "chaser")
L.put(24, 76, "magma")
L.put(14, 74, "chest", "kind=nut;amount=6")
L.put(44, 77, "heart")
L.put(10, 77, "checkpoint")

# ---------- 6: cascata e bolhas que pulam ----------
cross(L, K, 10, 78.5, 90, "lavafall", "w=6;on=2;off=3", y=9)
cross(L, K, 10, 81, 90, "lavahop", "n=2;gap=2;every=3;w=6", y=9)
L.put(10, 86, "checkpoint")

# ---------- 7: arena e nave ----------
L.entity(26, 90, "arena", "boss=boss_magma;style=stone;floor=lava;hp=9;pillars=3;springs=2;theme=volcano", y=9, yaw=0)
L.line(6, 86, 6, 94, "nut", every=2)
L.put(40, 86, "checkpoint")
ship_end(L, 48, 92, launch=True, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("rio", ("checkpoint:*", 3, "flag"))
L.mission("masmorra", ("collect:gear", 1, "gear"))
L.mission("mare", ("checkpoint:*", 5, "flag"))
L.mission("fumaca", ("collect:nut", 10, "nut"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("cascata", ("checkpoint:*", 7, "flag"))
L.mission("chefe", ("signal:boss", 1, "star"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
