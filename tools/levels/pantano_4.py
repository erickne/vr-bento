"""pantano-4 "O Moinho do Brejo" (fase 40): vitórias-régias, o moinho, blocos que cantam e bolhas de sabão.

O chão do brejo fica na altura 0; os brejos fundos são água rasa '~' com um perigo verde por cima (quem cai volta à
bandeira). As travessias passam por cima deles.
Trechos, em ordem:
  1 vila do oeste: porcas, sapos, tartarugas e pássaros, cercado; tinta opcional
  2 brejo 1: vitórias-régias que afundam devagar (pular sem parar)
  3 ilha do moinho: o moinho de vento (lugar grande para explorar, opcional: escada até as pás), aranha no fio,
    centopeia, baú que morde, lama; a engrenagem na porta do moinho
  4 brejo 2: blocos que cantam (songblocks) subindo até o morro (altura 2), com o apitador que chama abelhas
  5 morro da névoa (clima de pântano escuro) com o robô médico e um perseguidor
  6 brejo 3: bolhas de sabão (só de ida) até a ponta leste e a nave
Rode: python3 tools/levels/pantano_4.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from kit64b import Keep, cross, fix_holes, pool, ship_end, finish

L = Level("pantano-4", "O Moinho do Brejo", "swamp", 96, 56)
K = Keep()


def bog(r0, c0, r1, c1):
    """Brejo fundo: água rasa com o perigo verde por cima."""
    L.fill(r0, c0, r1, c1, 0)
    L.mark(r0, c0, r1, c1, "~")
    pool(L, (r0 + r1) / 2, (c0 + c1) / 2, c1 - c0 + 1, r1 - r0 + 1, "goo", base=0.0)


# ---------- chão ----------
L.fill(28, 2, 53, 20, 0)             # vila
bog(28, 21, 53, 31)
L.fill(18, 32, 53, 54, 0)            # ilha do moinho
bog(18, 55, 53, 61)
L.fill(8, 62, 40, 80, 2)             # morro
L.fill(14, 66, 20, 72, 3)            # topo do morro
bog(4, 81, 40, 84)
L.fill(4, 85, 30, 94, 2)             # ponta leste

# ---------- 1: vila ----------
L.spawn(48, 4, yaw=90)
L.put(46, 6, "checkpoint")
L.line(48, 8, 48, 16, "nut", every=2)            # missão 1: à vista do nascimento
L.put(42, 6, "creature", "species=frog;behavior=jumper;roam=3")
L.put(36, 12, "creature", "species=turtle;behavior=wander;roam=2")
L.put(32, 6, "creature", "species=bird;behavior=shy;roam=3")
L.put(51, 18, "pen", "radius=3")
L.entity(38, 16, "house", "w=6;d=6;h=3;door=w", y=0)
L.put(38, 16, "chest", "kind=nut;amount=6")
L.put(30, 10, "itempickup", "id=paint")
for r, c in ((31, 3), (45, 19), (52, 9)):
    L.put(r, c, "prop", "model=mushroom_redGroup;size=2")
L.put(44, 19, "checkpoint")

# ---------- 2: brejo 1 ----------
for c in range(21, 32, 2):
    L.entity(44, c, "lilypad", "r=1.2;sink=3", y=0.3)

# ---------- 3: ilha do moinho ----------
L.put(44, 33, "checkpoint")
L.entity(30, 43, "mill", "floors=4;door=s;speed=30", y=0)          # opcional
L.put(36, 43, "gear")                                                # na porta do moinho, do lado de fora
L.line(50, 34, 50, 52, "nut", every=2)
L.put(42, 38, "spider")
L.put(26, 50, "centipede")
L.put(46, 48, "mimic")
L.entity(40, 50, "mud", "size=3x3", y=0)
L.put(22, 34, "chest", "kind=nut;amount=6")
L.put(22, 52, "heart")
L.put(34, 53, "checkpoint")

# ---------- 4: brejo 2 ----------
cross(L, K, 34, 54.5, 90, "songblocks", "n=6;gap=2.3;rise=0.4;play=3;rest=2", y=0, length=15)

# ---------- 5: morro da névoa ----------
L.put(34, 63, "checkpoint")
L.entity(24, 71, "mood", "theme=swamp;w=34;h=8;d=60;dark=0.55;music=swamp", y=2)
L.line(38, 64, 38, 78, "nut", every=2)
L.put(28, 66, "whistler", "call=bee")
L.put(20, 76, "medic")
L.put(12, 70, "chaser")
L.put(17, 69, "chest", "kind=nut;amount=6")
L.put(24, 79, "checkpoint")

# ---------- 6: brejo 3 e ponta leste ----------
cross(L, K, 24, 80.5, 90, "soapbubbles", "drift=1.5;life=6;every=2", y=2, length=10)
L.put(24, 87, "checkpoint")
L.line(28, 86, 28, 93, "nut", every=2)
L.put(16, 90, "spitter")
L.put(9, 88, "checkpoint")
ship_end(L, 7, 91, yaw=270)

fix_holes(L, K)

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 5, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("folhas", ("checkpoint:*", 3, "flag"))
L.mission("moinho", ("collect:gear", 1, "gear"))
L.mission("blocos", ("checkpoint:*", 5, "flag"))
L.mission("morro", ("collect:nut", 10, "nut"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
