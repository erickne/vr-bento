"""lago-4 "Invasão dos alienígenas": a nave pousou numa ilha. O casco é uma torre de três decks de pedra
ligados por escadas; bichos sequestrados andam nos decks, alienígenas vigiam, e lá no alto o disco voador
liga o raio (o botão vermelho desliga). Desenho próprio, não copia fase de outro jogo."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("lago-4", "Invasão dos alienígenas", "lake", 60, 40)
L.mark(1, 1, 38, 58, "~")


def nuts(*cells):
    for r, c in cells:
        L.put(r, c, "nut")


def deck_nuts(y, *cells):
    for r, c in cells:
        L.entity(r, c, "nut", y=y)


# ---------- terra ----------
L.fill(26, 2, 37, 20, 1)                        # ilha de partida e nave do Bipe (sudoeste)
L.fill(6, 28, 31, 56, 1)                        # ilha da nave alienígena

# ---------- começo: nave do Bipe e porcas à vista ----------
L.spawn(33, 6, yaw=90)
nuts((32, 9), (33, 11), (34, 9), (31, 12), (35, 13), (30, 8))
L.put(31, 10, "checkpoint")
L.put(28, 14, "rocket", "tilt=20")
L.put(30, 14, "zone", "id=nave;w=4;h=3;d=4")
for r, c in [(27, 5), (36, 4), (36, 16)]:
    L.put(r, c, "prop", "model=tree_palm;size=4")
L.put(35, 18, "prop", "model=rocks;size=2")

# ---------- ponte até a ilha da nave alienígena ----------
L.entity(31, 21, "ropebridge", "length=13;width=1.6;yaw=90", y=1)
for c in (22, 23, 24, 25, 26, 27):
    L.entity(31, c, "nut", y=1)
L.put(31, 29, "checkpoint")

# ---------- chão da ilha: crateras, antena, sentinelas ----------
nuts((28, 31), (28, 35), (26, 47), (26, 52), (30, 50), (10, 31), (10, 36), (9, 49), (12, 53), (22, 31), (14, 31))
for r, c, m, s in [(27, 33, "crater", 4), (11, 33, "craterLarge", 5), (12, 50, "crater", 4), (27, 51, "meteorFull", 2),
                   (8, 40, "satelliteDish", 3), (9, 44, "alien", 2), (28, 38, "robot", 2), (23, 52, "meteorHalf", 2)]:
    L.put(r, c, "prop", f"model={m};size={s}")
L.put(27, 45, "chaser", "look=alien;speed=3;sight=8;leash=9")
L.put(10, 38, "patrol", "look=alien;speed=2.6;sight=7;leash=9;path=14,0")
L.put(25, 37, "pen", "radius=3")
L.put(24, 41, "checkpoint")

# ---------- o casco: três decks de pedra, 1 degrau = 1 pulo, escadas de rede ----------
D1, D2, D3 = 4, 8, 12
L.entity(18, 41, "deck", "w=18;d=18;thick=0.4;look=stone;rail=true;posts=true", y=D1)    # linhas 14-22, colunas 37-45
L.entity(18, 41, "deck", "w=14;d=14;thick=0.4;look=stone;rail=true", y=D2)    # linhas 15-21, colunas 38-44
L.entity(18, 41, "deck", "w=10;d=10;thick=0.4;look=stone;rail=true", y=D3)    # linhas 16-20, colunas 39-43
L.entity(23, 41, "ladder", "h=3;yaw=0;look=net")                              # chão -> deck 1 (sul)
L.entity(18, 36, "ladder", "h=3;yaw=90;look=net")                             # chão -> deck 1 (oeste)
L.entity(22, 40, "ladder", "h=4;yaw=0;look=net", y=D1)                        # deck 1 -> deck 2
L.entity(21, 42, "ladder", "h=4;yaw=0;look=net", y=D2)                        # deck 2 -> deck 3
deck_nuts(D1, (15, 38), (15, 44), (21, 38), (21, 44), (18, 38))
deck_nuts(D2, (16, 39), (16, 43), (20, 39))
deck_nuts(D3, (17, 40), (17, 42), (19, 40))
L.entity(16, 40, "checkpoint", y=D1)
L.entity(17, 39, "checkpoint", y=D2)
L.entity(15, 41, "creature", "species=bird;behavior=shy;roam=3", y=D1)
L.entity(20, 43, "creature", "species=duck;behavior=wander;roam=2", y=D1)
L.entity(19, 42, "creature", "species=turtle;behavior=wander;roam=2", y=D2)
L.entity(14, 38, "patrol", "look=alien;speed=2.4;sight=6;leash=8;path=12,0", y=D1)
L.entity(16, 43, "chaser", "look=alien;speed=2.8;sight=6;leash=7", y=D2)
L.entity(18, 43, "gear", y=D3)
L.entity(15, 44, "gear", y=D1)
L.put(8, 52, "gear")
L.entity(17, 41, "saucer", "radius=3", y=D3)
L.entity(19, 41, "plate", "signal=raio;radius=1", y=D3)
L.entity(16, 42, "secret", "id=lago_patos", y=D2)                             # escondido no deck do meio, fora da rota

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("ponte", ("collect:nut", 6, "nut"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("ilha", ("collect:nut", 8, "magnet"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("casco", ("checkpoint:*", 2, "jump"))
L.mission("degraus", ("collect:nut", 8, "nut"))
L.mission("raio", ("signal:raio", 1, "check"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
L.save()
