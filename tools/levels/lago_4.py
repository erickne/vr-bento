"""lago-4 "Invasão dos alienígenas": TORRE. Ilha da nave do Bipe a oeste, uma jangada até a ilha dos alienígenas, o campo de
crateras com lama e bichos sequestrados, e o casco: uma torre de três decks de pedra ligados por escadas de rede.
Lá em cima o disco voador liga o raio (o botão vermelho desliga) e uma tirolesa leva de volta à nave do Bipe.
Alturas só 0 a 8: o 9 é a pedra. Rode: python3 tools/levels/lago_4.py

Cartão 64A: ao norte da ilha da nave abriu a Enseada do Farol (opcional): farol de cinco andares com baú no alto,
lagoa com folhas e caranguejos, troncos e pedras que caem sobre a água até o bumerangue, planta-canhão de gosma,
sapo-robô e pássaro-drone; o campo de crateras ganhou caranguejo e bola gigante, o casco um pássaro-drone.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over, pool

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
L.fill(4, 3, 17, 20, 1)                          # cartão 64A: Enseada do Farol, colada no norte da ilha da nave
L.mark(5, 12, 10, 19, "~")                       # lagoa da enseada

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

# ---------- cartão 64A: Enseada do Farol (opcional) ----------
L.put(17, 8, "checkpoint")
L.entity(8, 6, "lighthouse", "floors=5;door=s", y=1)
L.entity(8, 6, "chest", "kind=nut;amount=12", y=1 + 5 * 3.5)
for c in (13, 15, 17):
    L.entity(8, c, "lilypad", "r=1.1;sink=3", y=0)
L.put(14, 9, "checkpoint")
tower_over(L, 15, 10, 90, 1.0, "itempickup", "id=boomerang", n=4, crumbles=2, kind="water")
pool(L, 15, 14, 7, 3, "water", base=1.0)
L.put(13, 4, "crab"); L.put(16, 18, "crab")
L.put(4, 10, "spitter", "shoot=goo;every=4;range=11")
L.put(12, 9, "hopper", "color=3F8FD9")
L.entity(7, 15, "bomber", "every=4", y=0)
for r, c in ((4, 19), (16, 3)):
    L.put(r, c, "prop", "model=tree_palm;size=4")

# ---------- cartão 64A: mais vilões no caminho de sempre ----------
L.put(34, 43, "crab")
L.put(22, 30, "bigroller")
L.entity(6, 44, "bomber", "every=5", y=0)

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("jangada", ("checkpoint:*", 3, "flag"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("casco", ("checkpoint:*", 3, "jump"))
L.mission("raio", ("signal:raio", 1, "check"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
# Cartão 106: mochila a jato ao lado da bandeira do meio (quem pulou a fase 3 acha aqui).
L.entity(23, 52, "itempickup", "id=jetpack")
finish(L)
