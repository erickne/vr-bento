"""lago-3 "Vila de pescadores": ESPIRAL. Um anel de caminho em volta de uma praça de pedra: sobe pelo oeste, atravessa o norte,
desce pelo leste, volta pelo sul e entra pela única porta da praça, onde ficam as casas, a torre de vigia e a nave.

1 praia de partida (plana); 2 cais do norte (primeiro gêiser, sozinho, jogando para um mirante com coração; cercado e bichos);
3 costa leste (lagoa com folhas para atravessar; vilão de ronda no sul); 4 a praça (casas de dois andares,
baú, item escondido, torre de rede de 9 degraus e a nave). Alturas só 0 a 8: o 9 é a pedra. Rode: python3 tools/levels/lago_3.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

L = Level("lago-3", "Vila de pescadores", "lake", 60, 40)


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
L.fill(2, 2, 38, 57, 9)
L.fill(3, 3, 37, 7, 1)                           # oeste
L.fill(33, 8, 37, 13, 1)                         # praia de partida
L.fill(3, 3, 7, 56, 1)                           # norte
L.fill(3, 52, 37, 56, 1)                         # leste
L.fill(33, 17, 37, 56, 1)                        # sul (a pedra de 14 a 16 separa do começo)
L.fill(10, 10, 30, 49, 1)                        # praça
L.fill(31, 30, 32, 34, 1)                        # a única porta da praça
# lagoa da costa leste: margens em colunas diferentes
L.mark(17, 52, 23, 56, ".")
L.fill(16, 52, 16, 53, 9)
L.fill(16, 54, 16, 56, 0)
L.fill(24, 54, 24, 56, 9)
L.fill(24, 52, 24, 53, 0)
kit64a.pit(L, 10, 10, 14, 13)                   # cartão 64A: poço fundo no canto noroeste da praça (rocha em dois lados)

# ---------- 1: praia de partida ----------
L.spawn(35, 5, yaw=0)
nuts((34, 9), (35, 11), (36, 8), (33, 5), (30, 4))
L.put(34, 7, "checkpoint")
L.put(36, 12, "prop", "model=barrel;size=1.2")
palms((31, 6), (36, 4))
nuts((26, 5), (22, 4), (18, 6), (14, 4), (10, 6))
L.put(8, 4, "heart")

# ---------- 2: cais do norte ----------
L.put(5, 10, "checkpoint")
nuts((4, 13), (6, 16), (4, 19), (6, 22))
L.put(5, 24, "geyser", "height=7;period=5;on=1.5")          # sozinho: só leva ao mirante
L.entity(4, 26, "deck", "w=4;d=4;rail=true;posts=true", y=6)
L.entity(4, 26, "heart", y=6)
L.entity(5, 27, "nut", y=6)
L.put(6, 31, "pen", "radius=3")
L.put(4, 34, "creature", "species=duck;behavior=wander;roam=3")
L.put(6, 38, "creature", "species=turtle;behavior=wander;roam=3")
L.put(4, 44, "creature", "species=bird;behavior=shy;roam=3")
nuts((5, 36), (4, 40), (6, 46), (5, 50))
palms((3, 29), (6, 42))

# ---------- 3: costa leste, lagoa de folhas e o vigia do sul ----------
L.put(12, 54, "checkpoint")
nuts((10, 53), (13, 55), (15, 54))
for r, c in [(17, 55), (19, 55), (21, 54), (23, 53)]:
    L.entity(r, c, "lilypad", "sink=3;r=1.2", y=0)
    L.entity(r, c, "nut", y=0.4)
L.put(26, 53, "checkpoint")
nuts((28, 55), (30, 53))
L.put(30, 54, "gear")
L.put(35, 54, "prop", "model=rocks;size=2")
L.put(35, 46, "patrol", "look=hooded;speed=2.8;sight=7;leash=9;path=-14,0")
nuts((34, 50), (36, 42), (35, 38), (36, 34))
L.put(34, 30, "checkpoint")

# ---------- 4: a praça ----------
L.put(29, 32, "checkpoint")
L.entity(14, 18, "house", "w=6;d=6;h=3;floors=2;door=s")
L.put(14, 18, "chest", "kind=nut;amount=8")
L.entity(14, 18, "secret", "id=lago_casco", y=4.0)
L.entity(14, 36, "house", "w=6;d=6;h=3;floors=1;door=s")
L.put(14, 36, "gear")
nuts((18, 14), (18, 24), (18, 30), (24, 28), (26, 36), (22, 44), (12, 28), (12, 44))
L.entity(26, 40, "ladder", "h=9;yaw=0;look=net")
L.entity(24, 40, "deck", "w=6;d=6;rail=true;posts=true", y=10)   # torre de vigia
L.entity(24, 40, "checkpoint", y=10)
deck_nuts(10, (23, 39), (23, 41), (25, 39))
L.entity(24, 41, "gear", y=10)
L.entity(25, 41, "chest", "kind=nut;amount=8", y=10)
L.put(26, 14, "rocket", "tilt=20")
L.put(24, 14, "zone", "id=nave;w=4;h=3;d=4")
palms((20, 12), (28, 20), (20, 48))

# ---------- cartão 64A: poço do pescador, moinho, gongo, vilões ----------
# Tocos sobem na diagonal sobre o poço até a laje do baú (cair custa um coração).
L.entity(15.2, 14.2, "stumps", "count=4;gap=2.2;rise=0.7;radius=0.6;h=7;yaw=315", y=1.6)
L.entity(11.3, 11.3, "deck", "w=3;d=3;look=wood;rail=true;posts=true", y=4)
L.entity(11, 11, "chest", "kind=nut;amount=12", y=4)
L.entity(11.7, 11.7, "heart", y=4)
# moinho de vento na praça (opcional: sobe-se por dentro até a janela das pás)
L.entity(18, 45, "mill", "floors=2;look=wood")
# gongo perto da porta da praça acende os dois braseiros
L.put(28, 25, "gong", "signal=gong")
L.put(29, 29, "brazier", "signal=gong"); L.put(29, 35, "brazier", "signal=gong")
# vilões: dois caranguejos na praça e um sapo-robô no cais do norte
L.put(20, 30, "crab"); L.put(27, 44, "crab")
L.put(5, 30, "hopper")

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("cais", ("checkpoint:*", 2, "flag"))
L.mission("casas", ("collect:nut", 10, "star"))
L.mission("praca", ("checkpoint:*", 2, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
kit64a.save(L, items=["magnet", "jetpack", "icegun", "boomerang"])
