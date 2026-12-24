"""lago-4 "Invasão dos alienígenas": TORRE. Ilha da nave do Bipe a oeste, uma jangada até a ilha dos alienígenas, o campo de
crateras com lama e bichos sequestrados, e o casco: uma torre de três decks de pedra ligados por escadas de rede.
Lá em cima o disco voador liga o raio (o botão vermelho desliga) e uma tirolesa leva de volta à nave do Bipe.
Alturas só 0 a 8: o 9 é a pedra. Rode: python3 tools/levels/lago_4.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("lago-4", "Invasão dos alienígenas", "lake", 60, 40)


def nuts(*cells):
    for r, c in cells:
        L.put(r, c, "nut")


def deck_nuts(y, *cells):
    for r, c in cells:
        L.entity(r, c, "nut", y=y)


# ---------- chão ----------
L.fill(2, 2, 38, 57, 9)
L.fill(18, 2, 37, 20, 1)                         # ilha da nave do Bipe
L.fill(27, 28, 37, 57, 1)                        # campo de crateras
L.fill(25, 52, 26, 57, 1)                        # porta para o casco
L.fill(4, 28, 24, 57, 1)                         # ilha do casco
L.mark(27, 21, 37, 27, ".")                      # canal da jangada
L.fill(32, 20, 37, 20, 9)                        # oeste: só as fileiras 27 a 31 têm chão
L.fill(27, 28, 32, 28, 9)                        # leste: só as fileiras 33 a 37 têm chão
L.fill(38, 40, 38, 42, 1)                        # nicho do coração

# ---------- trecho 1: ilha da nave do Bipe ----------
L.spawn(34, 6, yaw=90)
nuts((33, 9), (35, 11), (34, 13), (32, 8), (36, 9))
L.put(33, 10, "checkpoint")
L.put(22, 10, "rocket", "tilt=20")
L.put(24, 10, "zone", "id=nave;w=4;h=3;d=4")
nuts((29, 6), (27, 12), (21, 14))
for r, c in [(30, 4), (36, 17), (20, 5)]:
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.put(29, 17, "checkpoint")                      # antes da jangada
L.entity(30, 20, "drift", "path=16,0,-10;seconds=7;wait=1.5;w=3;d=3", y=1)
L.entity(30, 20, "nut", y=1)

# ---------- trecho 2: campo de crateras ----------
L.put(35, 30, "checkpoint")
L.put(31, 36, "mud", "size=3x3")                 # lama com faixa seca em volta
L.put(35, 46, "mud", "size=3x3")
nuts((29, 32), (35, 34), (29, 42), (36, 40), (30, 50), (35, 54), (32, 44))
for r, c, m, s in [(29, 38, "crater", 4), (36, 52, "meteorFull", 2), (33, 40, "crater", 3), (28, 46, "meteorHalf", 2)]:
    L.put(r, c, "prop", f"model={m};size={s}")
L.put(33, 51, "pen", "radius=3")
L.put(30, 42, "creature", "species=bird;behavior=shy;roam=3")
L.put(36, 38, "creature", "species=duck;behavior=wander;roam=3")
L.put(29, 54, "creature", "species=turtle;behavior=wander;roam=2")
L.put(31, 48, "chaser", "look=alien;speed=2.8;sight=7;leash=9")
L.put(38, 41, "heart")
L.put(32, 55, "gear")
L.put(26, 55, "checkpoint")

# ---------- trecho 3 e 4: o casco, três decks de pedra, 1 degrau = 1 pulo ----------
L.put(22, 54, "checkpoint")
nuts((22, 46), (20, 32), (8, 32), (8, 54), (22, 34))
for r, c, m, s in [(8, 36, "satelliteDish", 3), (20, 52, "alien", 2), (6, 48, "robot", 2)]:
    L.put(r, c, "prop", f"model={m};size={s}")
D1, D2, D3 = 4, 8, 12
L.entity(14, 40, "deck", "w=14;d=14;thick=0.4;look=stone;rail=true;posts=true", y=D1)
L.entity(14, 40, "deck", "w=10;d=10;thick=0.4;look=stone;rail=true", y=D2)
L.entity(14, 40, "deck", "w=6;d=6;thick=0.4;look=stone;rail=true", y=D3)
L.entity(19, 40, "ladder", "h=3;yaw=0;look=net")                       # chão -> deck 1
L.entity(16, 38, "ladder", "h=4;yaw=0;look=net", y=D1)                 # deck 1 -> deck 2
L.entity(15, 41, "ladder", "h=4;yaw=0;look=net", y=D2)                 # deck 2 -> deck 3
deck_nuts(D1, (11, 37), (11, 43), (17, 43))
deck_nuts(D2, (12, 38), (12, 42))
deck_nuts(D3, (13, 39), (13, 41))
L.entity(18, 42, "checkpoint", y=D1)
L.entity(17, 37, "checkpoint", y=D2)
L.entity(11, 40, "patrol", "look=alien;speed=2.4;sight=6;leash=8;path=10,0", y=D1)
L.entity(13, 43, "gear", y=D1)
L.entity(15, 38, "secret", "id=lago_patos", y=D2)
L.entity(13, 40, "saucer", "radius=3", y=D3)
L.entity(15, 40, "plate", "signal=raio;radius=1", y=D3)
L.entity(14, 39, "gear", y=D3)
L.entity(14, 41, "heart", y=D3)
L.entity(13, 39, "zipline", "dx=-48;dy=-11;dz=-24;speed=9;rise=0.5;endrise=6", y=D3)       # de volta à nave do Bipe

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("jangada", ("checkpoint:*", 3, "flag"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("casco", ("checkpoint:*", 3, "jump"))
L.mission("raio", ("signal:raio", 1, "check"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
L.save()
