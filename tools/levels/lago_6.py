"""lago-6 "O Farol das Gaivotas" (fase 38): ilhas no mar, um navio encalhado e o farol na névoa da noite.

As ilhas ficam na altura 2, cercadas de canais de água funda (água rasa '~' coberta por um perigo azul: quem cai
volta à última bandeira). A beira de cada ilha sobe direto da água (dois degraus), então andar pela água não
leva a lugar nenhum; o caminho é sempre a travessia.
Trechos, em ordem:
  1 praia do oeste: porcas, bichos e cercado, caranguejos; ímã opcional
  2 canal 1: tronco que rola (logroll)
  3 ilha do navio: navio pirata encalhado (lugar grande para explorar, opcional), gaivota ladra, a engrenagem
  4 canal 2: fila de passarões (birdline), com o peixe voador que pula do canal
  5 ilha do farol: névoa de noite em volta do farol (mood), libélula e baiacu
  6 canal 3: folhas no vento (leafride, só de ida) até a ponta leste, com o polvo e a nave
Rode: python3 tools/levels/lago_6.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("lago-6", "O Farol das Gaivotas", "lake", 100, 56)
K = Keep()


def channel(r0, c0, r1, c1):
    """Canal de água funda: água rasa com o perigo por cima."""
    L.fill(r0, c0, r1, c1, 0)
    L.mark(r0, c0, r1, c1, "~")
    pool(L, (r0 + r1) / 2, (c0 + c1) / 2, c1 - c0 + 1, r1 - r0 + 1, "water", base=0.0)


# ---------- chão ----------
L.fill(28, 2, 52, 22, 2)              # praia do oeste
channel(28, 23, 52, 27)
L.fill(22, 28, 52, 50, 2)             # ilha do navio
channel(22, 51, 52, 55)
L.fill(8, 56, 36, 74, 2)              # ilha do farol
channel(4, 75, 36, 79)
L.fill(4, 80, 30, 97, 2)              # ponta leste
L.fill(10, 60, 14, 64, 3)             # pedra do farol, um degrau acima

# ---------- 1: praia ----------
L.spawn(47, 4, yaw=90)
L.put(45, 6, "checkpoint")
L.line(47, 8, 47, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 8, "creature", "species=duck;behavior=wander;roam=3")
L.put(36, 14, "creature", "species=turtle;behavior=shy;roam=2")
L.put(32, 6, "creature", "species=bird;behavior=jumper;roam=3")
L.put(50, 18, "pen", "radius=3")
L.put(33, 18, "crab")
L.put(30, 10, "itempickup", "id=magnet")
L.put(30, 20, "chest", "kind=nut;amount=6")
for r, c in ((29, 3), (38, 20), (51, 8)):
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.put(40, 21, "checkpoint")

# ---------- 2: canal 1 ----------
cross(L, K, 40, 22.5, 90, "logroll", "length=10;r=0.9;push=0.8;flip=1", y=2, length=10)

# ---------- 3: ilha do navio ----------
L.put(40, 29, "checkpoint")
L.entity(37, 40, "ship", "size=medium", y=2)    # proa para o norte; prancha a oeste
L.put(48, 40, "gear")                           # na areia, ao sul do navio
L.line(50, 30, 50, 48, "nut", every=3)
L.put(26, 32, "gull")
L.put(46, 46, "crab")
L.put(24, 46, "chest", "kind=nut;amount=6")
L.put(29, 49, "checkpoint")

# ---------- 4: canal 2 ----------
cross(L, K, 29, 50.5, 90, "birdline", "n=4;gap=2.6;rise=0.3;bob=0.3", y=2, length=12)
L.entity(36, 53, "flyfish", "", y=0)

# ---------- 5: ilha do farol ----------
L.put(29, 57, "checkpoint")
L.entity(12, 62, "lighthouse", "floors=5;door=s", y=3)      # opcional: escada em caracol até a lanterna
L.entity(16, 65, "mood", "theme=night;w=24;h=10;d=20;dark=0.5;music=night", y=2)
L.line(33, 58, 33, 72, "nut", every=2)
L.put(22, 70, "dragonfly")
L.put(30, 68, "puffer")
L.put(20, 58, "heart")
L.put(26, 73, "checkpoint")

# ---------- 6: canal 3 e ponta leste ----------
cross(L, K, 26, 74.5, 90, "leafride", "length=10;n=3;speed=1.4;rise=0", y=2, length=10)
L.entity(10, 77, "octopus", "", y=0)
L.put(26, 81, "checkpoint")
L.line(22, 82, 22, 94, "nut", every=2)
L.put(16, 86, "chaser")
L.put(12, 84, "chest", "kind=nut;amount=6")
L.put(9, 90, "checkpoint")
ship_end(L, 7, 94, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("tronco", ("checkpoint:*", 3, "flag"))
L.mission("navio", ("collect:gear", 1, "gear"))
L.mission("passaros", ("checkpoint:*", 5, "flag"))
L.mission("farol", ("collect:nut", 10, "nut"))
L.mission("folhas", ("checkpoint:*", 8, "flag"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
