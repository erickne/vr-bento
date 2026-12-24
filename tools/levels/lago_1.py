"""lago-1 "Ilhas e pontes": ANEL. Um caminho em volta de um maciço de pedra, no sentido horário, em seis trechos.

1 praia da nave (sudoeste, plana, porcas à vista); 2 lagoa das folhas (primeira vitória-régia, sozinha, com bandeira antes);
3 praia dos patos (primeira lama, sozinha, com faixa seca ao lado; captura de bichos); 4 morro do farol (escada de 7 degraus,
escada de rede até o mirante); 5 casa do pescador (casa, baú, item escondido);
6 praia da nave de volta (sudeste). Uma rocha no meio do sul separa o começo do fim: ninguém corta caminho.
Alturas só de 0 a 8: o 9 é a rocha. Rode: python3 tools/levels/lago_1.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("lago-1", "Ilhas e pontes", "lake", 60, 40)


def nuts(*cells):
    for r, c in cells:
        L.put(r, c, "nut")


def palms(*cells):
    for r, c in cells:
        L.put(r, c, "prop", "model=tree_palm;size=4")


# ---------- chão: maciço no meio, caminho de 6 células de largura em volta ----------
L.fill(9, 9, 30, 50, 9)                          # maciço de pedra (e as paredes de dentro)
L.fill(3, 3, 8, 56, 1)                           # faixa norte
L.fill(3, 51, 36, 56, 1)                         # faixa leste
L.fill(31, 3, 36, 56, 1)                         # faixa sul
L.fill(3, 3, 36, 8, 1)                           # faixa oeste
L.fill(31, 28, 36, 31, 9)                        # rocha do sul: separa a praia do começo da praia do fim

# ---------- trecho 2: lagoa das folhas (a faixa oeste vira lagoa; só as folhas atravessam) ----------
L.mark(23, 3, 28, 8, ".")                        # água funda
L.fill(22, 3, 22, 6, 9)                          # a margem norte só tem portão a leste
L.fill(29, 5, 29, 8, 9)                          # a margem sul só tem portão a oeste
L.fill(22, 7, 22, 8, 0)                          # portão norte, ao nível da água
L.fill(29, 3, 29, 4, 0)                          # portão sul

# ---------- trecho 4: morro do farol (sobe 7 degraus em 8 células e desce) ----------
L.stairs(3, 18, 8, 25, 1, 8)
L.fill(3, 26, 8, 33, 8)                          # topo do morro
L.stairs(3, 34, 8, 41, 8, 1)

# ---------- nichos escondidos (cada um guarda um coração: desvio de poucos passos) ----------
L.fill(14, 9, 16, 11, 1)                         # nicho do coração, praia dos patos
L.fill(19, 49, 21, 50, 1)                        # nicho do coração, costa leste

# ---------- trecho 1: praia da nave, tudo à vista ----------
L.spawn(34, 6, yaw=0)
nuts((33, 8), (34, 11), (35, 8), (32, 13), (33, 16), (35, 18))
L.put(33, 10, "checkpoint")
L.put(33, 23, "powerup", "stat=magnet")
nuts((32, 20), (34, 22), (35, 25), (32, 26))
palms((32, 5), (36, 14), (36, 24), (31, 22))
L.put(36, 20, "prop", "model=rocks;size=2")

# ---------- trecho 2: lagoa das folhas ----------
L.put(30, 5, "checkpoint")
nuts((30, 7))
for r, c in [(28, 4), (26, 5), (24, 6), (23, 7)]:
    L.entity(r, c, "lilypad", "sink=3;r=1.2", y=0)
    L.entity(r, c, "nut", y=0.4)
L.put(21, 4, "nut")

# ---------- trecho 3: praia dos patos (a lama sozinha, com a faixa seca ao lado) ----------
L.put(20, 6, "checkpoint")
L.put(17, 4, "mud", "size=3x3")
L.put(12, 6, "mud", "size=3x3")
L.put(19, 7, "creature", "species=duck;behavior=wander;roam=2")
L.put(14, 4, "creature", "species=turtle;behavior=wander;roam=2")
L.put(9, 7, "creature", "species=duck;behavior=shy;roam=2")
L.put(10, 4, "pen", "radius=3")
nuts((18, 7), (15, 7), (13, 4), (11, 8))
L.put(15, 10, "heart")
L.put(21, 7, "prop", "model=rocks;size=2")

# ---------- canto noroeste ----------
nuts((7, 5), (5, 7), (4, 4))
L.put(6, 7, "creature", "species=bird;behavior=shy;roam=3")
palms((7, 7), (4, 6))

# ---------- trecho 4: morro do farol ----------
L.put(5, 12, "checkpoint")
nuts((4, 14), (7, 15), (5, 16), (6, 21), (4, 23))
L.put(5, 27, "checkpoint")
nuts((7, 28), (4, 28), (6, 33), (4, 37), (7, 39))
L.entity(6, 30, "ladder", "h=4;yaw=0;look=net", y=8)
L.entity(4, 30, "deck", "w=6;d=4;rail=true;posts=true", y=12)      # o mirante do farol
L.entity(4, 29, "gear", y=12)
L.entity(4, 31, "nut", y=12)
L.entity(5, 31, "chest", "kind=nut;amount=10", y=12)
L.put(7, 31, "prop", "model=rock_tallA;size=3")

# ---------- canto nordeste ----------
nuts((4, 49), (7, 50), (5, 54))
palms((4, 53), (7, 55))

# ---------- trecho 5: casa do pescador, vau e troncos ----------
L.put(11, 53, "checkpoint")
L.entity(15, 54, "house", "w=6;d=6;h=3;door=s")
L.put(15, 53, "chest", "kind=nut;amount=8")
L.put(15, 55, "secret", "id=lago_touca")
L.put(16, 54, "gear")
nuts((11, 55), (12, 52), (18, 52), (18, 56), (21, 54))
L.put(20, 49, "heart")
L.put(19, 52, "creature", "species=turtle;behavior=wander;roam=2")
L.put(25, 54, "gear")
nuts((25, 53), (26, 55), (30, 52), (23, 54), (28, 53))
palms((19, 55), (30, 56))

# ---------- trecho 6: praia da nave de volta ----------
L.put(32, 50, "checkpoint")
nuts((34, 45), (35, 49), (33, 54), (36, 52), (34, 38), (35, 34))
L.put(34, 36, "creature", "species=duck;behavior=jumper;roam=3")
L.put(36, 33, "prop", "model=rocks;size=2")
L.put(33, 52, "rocket", "tilt=20")
L.put(34, 54, "zone", "id=nave;w=4;h=3;d=4")

# ---------- missões (curtas: sete passos, nenhum tipo repetido em seguida) ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("morro", ("collect:nut", 8, "star"))
L.mission("farol", ("checkpoint:*", 3, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
L.save()
