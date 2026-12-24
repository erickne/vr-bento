"""lago-2 "Palafitas": SERPENTE. Três faixas de pedra, uma em cima da outra: a criança vai para o leste, volta para o oeste
e vai de novo para o leste, subindo de faixa pelas pontas.

A praia da nave (primeira lama, sozinha, com faixa seca); B canal da jangada (primeira jangada, sozinha, com bandeira antes;
bichos e cercado do lado de cá); C palafitas (torre de rede, casa com baú e item escondido, vilão, tirolesa) e a nave no fim.
Alturas só 0 a 8: o 9 é a pedra. Rode: python3 tools/levels/lago_2.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

L = Level("lago-2", "Palafitas", "lake", 60, 40)


def nuts(*cells):
    for r, c in cells:
        L.put(r, c, "nut")


def deck_nuts(y, *cells):
    for r, c in cells:
        L.entity(r, c, "nut", y=y)


def palms(*cells):
    for r, c in cells:
        L.put(r, c, "prop", "model=tree_palm;size=4")


# ---------- chão ----------
L.fill(2, 2, 38, 57, 9)                          # pedra em tudo; as faixas são escavadas
L.fill(27, 2, 37, 57, 1)                         # A (sul)
L.fill(15, 2, 25, 57, 1)                         # B
L.fill(3, 2, 13, 57, 1)                          # C (norte)
L.fill(26, 52, 26, 57, 1)                        # A sobe para B pela ponta leste
L.fill(14, 2, 14, 7, 1)                          # B sobe para C pela ponta oeste
# canal da jangada: água funda de lado a lado; margens em fileiras diferentes (nada de buraco largo entre dois chãos)
L.mark(15, 28, 25, 33, ".")
L.fill(15, 34, 19, 34, 1)
L.fill(20, 34, 25, 34, 9)                        # leste: só as fileiras 15 a 19 têm chão
L.fill(15, 27, 20, 27, 9)                        # oeste: só as fileiras 21 a 25 têm chão
L.fill(38, 20, 38, 22, 1)                        # nicho do coração
L.fill(26, 10, 26, 10, 1)                        # cartão 64A: passagem secreta na rocha entre A e B

# ---------- A: praia da nave ----------
L.spawn(33, 6, yaw=90)
L.line(33, 9, 33, 15, "nut", every=2)
L.put(32, 11, "checkpoint")
L.put(32, 24, "mud", "size=3x3")                 # a lama sozinha: faixa seca em cima e embaixo
nuts((29, 22), (35, 26), (29, 30), (35, 32), (32, 38), (34, 44))
L.put(33, 48, "powerup", "stat=magnet")
L.put(38, 21, "heart")
L.put(34, 36, "creature", "species=duck;behavior=wander;roam=3")
L.put(36, 8, "prop", "model=barrel;size=1.2")
palms((29, 4), (36, 28), (30, 44))
L.put(29, 54, "checkpoint")

# ---------- B: canal da jangada (anda para oeste) ----------
L.put(24, 54, "checkpoint")
L.put(22, 46, "pen", "radius=3")
L.put(19, 42, "creature", "species=turtle;behavior=wander;roam=3")
L.put(24, 40, "creature", "species=bird;behavior=shy;roam=3")
nuts((18, 52), (21, 50), (17, 46), (23, 38), (19, 38))
L.put(17, 37, "checkpoint")                      # antes da jangada: cair volta para cá
L.entity(17, 34, "drift", "path=-14,0,-12;seconds=8;wait=1.5;w=3;d=3", y=1)
L.entity(17, 34, "nut", y=1)
L.put(23, 25, "checkpoint")
nuts((22, 22), (24, 18), (20, 12), (23, 8))
L.put(19, 6, "prop", "model=rocks;size=2")
palms((22, 14), (17, 10))

# ---------- C: palafitas, tirolesa e a nave (anda para leste) ----------
L.put(12, 5, "checkpoint")
nuts((10, 8), (11, 12), (9, 16), (12, 20))
L.entity(10, 24, "ladder", "h=9;yaw=0;look=net")
L.entity(8, 24, "deck", "w=6;d=6;rail=true;posts=true", y=10)       # torre
L.entity(8, 24, "checkpoint", y=10)
deck_nuts(10, (7, 23), (7, 25), (9, 23), (9, 25))
L.entity(7, 24, "gear", y=10)
L.entity(9, 24, "heart", y=10)
L.entity(7, 25, "zipline", "dx=16;dy=-9;dz=0;speed=7", y=10)         # da torre até a casa
for c in (28, 31):
    L.entity(5, c, "deck", "w=3;d=6;yaw=90;rail=true;posts=true", y=1)
L.put(11, 30, "chaser", "look=hooded;speed=3;sight=8;leash=10")
L.entity(7, 40, "house", "w=6;d=6;h=3;door=s")
L.put(7, 39, "chest", "kind=nut;amount=8")
L.put(7, 41, "secret", "id=lago_cilindro")
L.put(8, 40, "gear")
nuts((10, 36), (5, 36), (10, 44), (4, 44), (10, 48))
L.put(10, 47, "checkpoint")
L.put(6, 54, "rocket", "tilt=20")
L.put(8, 54, "zone", "id=nave;w=4;h=3;d=4")
L.put(5, 50, "gear")
palms((12, 40), (3, 52))

# ---------- cartão 64A: canhão de gelo, palafita do canal, passagem secreta, caranguejos ----------
L.put(35, 10, "itempickup", "id=icegun")         # o terceiro item do cinto, na praia da nave
# Palafita alta no canto do canal: troncos que sobem saindo da margem leste. Cair na água funda custa um coração.
L.entity(15.4, 33.1, "stumps", "count=3;gap=2.2;rise=0.8;radius=0.6;h=6;yaw=270", y=1.6)
L.entity(15.6, 29, "deck", "w=3;d=2.4;look=wood;rail=true;posts=true", y=3.6)
L.entity(15.6, 28.4, "chest", "kind=nut;amount=12", y=3.6)
L.entity(15.6, 29.7, "heart", y=3.6)
# um pedaço da rocha entre a praia e o canal desliza quando a criança encosta: atalho escondido
L.entity(26, 10, "secretdoor", "w=1.8;h=2.6;span=6;look=rock")
# vilões da praia: dois caranguejos e um javali de lata
L.put(30, 36, "crab"); L.put(36, 46, "crab")
L.put(31, 18, "charger")

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("jangada", ("checkpoint:*", 3, "flag"))
L.mission("torre", ("collect:nut", 8, "jump"))
L.mission("vigia", ("checkpoint:*", 2, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
kit64a.save(L, items=["magnet", "jetpack", "icegun"])
