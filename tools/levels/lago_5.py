"""lago-5 "Oficina do planador" (fase longa): ILHAS. Três ilhas separadas por água funda.

1 ilha da partida (túnel com baú e item escondido, bichos e cercado); 2 lagoa das folhas (quatro vitórias-régias até a ilha do meio);
3 o morro da oficina (duas molas sobem em degraus de terraço, a oficina entrega o planador, uma escada de rede leva ao mirante
e do outro lado uma escadaria desce); 4 jangada até a ilha da nave (ladrão de engrenagem, ronda e a nave).
O verificador só entende escadas, molas e jangadas: a planada do mirante até a ilha da nave é atalho, não obrigação.
Alturas só 0 a 8: o 9 é a pedra. Rode: python3 tools/levels/lago_5.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("lago-5", "Oficina do planador", "lake", 80, 50)


def nuts(*cells):
    for r, c in cells:
        L.put(r, c, "nut")


def palms(*cells):
    for r, c in cells:
        L.put(r, c, "prop", "model=tree_palm;size=4")


# ---------- chão ----------
L.fill(2, 2, 47, 77, 9)
L.fill(34, 3, 45, 22, 1)                         # ilha 1
L.fill(34, 22, 39, 22, 9)                        # só as fileiras 40 a 45 têm chão na margem leste
L.fill(40, 22, 45, 22, 0)
L.mark(34, 23, 45, 29, ".")                      # lagoa das folhas
L.fill(34, 30, 39, 30, 0)                        # portão da ilha do meio
L.fill(30, 31, 39, 40, 1)                        # ilha 2, parte baixa
L.fill(33, 41, 37, 44, 4)                        # terraço 1 (só a mola sobe)
L.fill(33, 45, 37, 48, 7)                        # terraço 2: o morro da oficina
L.stairs(33, 49, 37, 54, 7, 2)                   # escadaria de volta ao chão
L.fill(33, 55, 37, 58, 1)                        # beira leste
L.mark(33, 59, 44, 64, ".")                      # canal da jangada
L.fill(20, 66, 46, 77, 1)                        # ilha 3
L.fill(40, 65, 44, 65, 1)                        # portão da ilha 3
L.fill(47, 10, 47, 12, 1)                        # nicho do coração (ilha 1)
L.fill(18, 70, 19, 72, 1)                        # nicho do coração (ilha 3)

# ---------- ilha 1 ----------
L.spawn(40, 6, yaw=90)
nuts((39, 8), (41, 8), (40, 10), (38, 7), (42, 7), (39, 12), (41, 12))
L.put(38, 9, "checkpoint")
L.entity(41, 16, "tunnel", "w=4;d=8;h=3;yaw=90")
L.put(41, 15, "chest", "kind=nut;amount=8")
L.put(41, 17, "secret", "id=lago_azul")
L.put(40, 16, "gear")
L.put(37, 18, "pen", "radius=3")
L.put(36, 10, "creature", "species=duck;behavior=wander;roam=3")
L.put(44, 13, "creature", "species=turtle;behavior=wander;roam=3")
L.put(36, 20, "creature", "species=bird;behavior=shy;roam=3")
nuts((35, 6), (43, 5), (44, 19), (38, 14), (43, 10), (36, 16), (44, 8), (35, 12))
palms((35, 8), (44, 16), (43, 21))
L.put(47, 11, "heart")
L.put(42, 21, "checkpoint")

# ---------- lagoa das folhas ----------
for r, c in [(43, 23), (41, 25), (39, 27), (38, 29)]:
    L.entity(r, c, "lilypad", "sink=3;r=1.2", y=0)
    L.entity(r, c, "nut", y=0.4)

# ---------- ilha 2: o morro da oficina ----------
L.put(36, 32, "checkpoint")
nuts((32, 33), (35, 35), (37, 37), (31, 38), (38, 33))
L.put(34, 39, "chest", "kind=nut;amount=10")
L.put(35, 40, "spring", "height=6")              # do chão para o terraço 1
L.put(35, 44, "spring", "height=6")              # do terraço 1 para o morro
nuts((34, 42), (36, 43))
L.put(35, 46, "checkpoint")
L.put(35, 47, "workshop", "ability=glide;cost=20")
nuts((34, 46), (36, 46), (34, 48))
L.entity(36, 47, "ladder", "h=6;yaw=0;look=net", y=7)
L.entity(34, 47, "deck", "w=4;d=4;rail=true;posts=true", y=13)       # mirante: dali se planaria até a ilha 3
L.entity(34, 46, "gear", y=13)
L.entity(34, 48, "heart", y=13)
L.entity(35, 47, "secret", "id=lago_bolhas", y=13)
for r, c in [(33, 52), (36, 53)]:
    L.put(r, c, "nut")
palms((31, 36), (38, 40))

# ---------- jangada e ilha 3 ----------
L.put(36, 56, "checkpoint")
L.entity(36, 58, "drift", "path=14,0,-12;seconds=8;wait=1.5;w=3;d=3", y=1)
L.entity(36, 58, "nut", y=1)
L.put(42, 67, "checkpoint")
L.put(38, 72, "thief", "steal=gear;speed=3.5;camp=8,8")
L.put(32, 70, "patrol", "look=hooded;speed=2.6;sight=7;leash=9;path=12,0")
nuts((43, 69), (40, 72), (35, 68), (30, 74), (27, 68), (22, 70), (25, 75))
L.put(30, 71, "gear")
L.put(44, 74, "gear")
L.put(19, 71, "heart")
L.put(21, 74, "rocket", "tilt=20")
L.put(23, 74, "zone", "id=nave;w=4;h=3;d=4")
palms((45, 69), (28, 76), (22, 67))

# ---------- missões ----------
L.mission("andar", ("collect:nut", 4, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("folhas", ("checkpoint:*", 2, "flag"))
L.mission("oficina", ("ability:glide", 1, "wing"))
L.mission("jangada", ("checkpoint:*", 2, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
L.save()
