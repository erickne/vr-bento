"""floresta-4 "Noite na Floresta": fase longa com fogueira, lenha, cervo, encapuzados, alienzinhos e disco voador."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("floresta-4", "Noite na Floresta", "night", 80, 50)


def zip_to(r0, c0, r1, c1):
    """Argumentos dx;dz de uma tirolesa que sai da célula (r0, c0) e chega à (r1, c1)."""
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return f"dx={x1 - x0:g};dz={z1 - z0:g}"


# --- chão: floresta inteira, com valeta, lagoa e uma colina cercada por vão de 1 célula ---
L.fill(4, 3, 46, 76, 0)
L.mark(30, 26, 46, 26, ".")                  # valeta ao lado do começo: pulo simples
L.mark(18, 30, 26, 50, "~")                  # lagoa rasa
L.fill(21, 36, 23, 40, 0)                    # ilhota
# colina: topo plano de 5 x 5 a 8 degraus e encosta de 1 degrau por célula em volta (nenhum vão, nenhuma mola)
HILL_R, HILL_C, HILL_HALF, HILL_TOP = 14, 64, 2, 8
for r in range(4, 47):
    for c in range(3, 77):
        d = max(abs(r - HILL_R), abs(c - HILL_C)) - HILL_HALF
        if d < HILL_TOP:
            L.fill(r, c, r, c, HILL_TOP - max(0, d))

# --- começo (sudoeste) ---
L.spawn(42, 7, yaw=90)
L.put(44, 4, "rocket", "tilt=75")
L.put(40, 5, "zone", "id=motor;w=4;h=3;d=4")
L.line(42, 9, 42, 17, "nut", every=2)                         # 5 porcas à vista
L.put(38, 14, "collectible", "kind=wood")
L.put(45, 15, "collectible", "kind=wood")
L.put(36, 20, "collectible", "kind=wood")
L.put(43, 22, "checkpoint")
L.put(36, 9, "creature", "species=bunny;behavior=wander;roam=3")
L.put(46, 20, "creature", "species=hedgehog;behavior=wander;roam=2")

# --- campina da fogueira (centro-sul) ---
L.put(40, 36, "campfire", "need=6;radius=2.5")
for r, c in ((34, 30), (44, 31), (47 - 1, 40), (33, 44), (39, 47), (44, 52), (36, 54)):
    L.put(r, c, "collectible", "kind=wood")
L.put(37, 28, "checkpoint")
L.put(36, 42, "hider", "near=3.5;speed=7;spots=10:0|10:-8|0:-8")
L.put(41, 46, "creature", "species=fox;behavior=shy;roam=3")
L.put(33, 34, "creature", "species=squirrel;behavior=wander;roam=3")
L.put(44, 26 + 4, "pen", "radius=3")
L.put(38, 32, "hooded", "radius=1.8;roam=3")
L.put(42, 50, "hooded", "radius=1.8;roam=3")
L.put(31, 40, "hooded", "radius=1.8;roam=3")

# --- lagoa ---
L.line(17, 30, 17, 50, "nut", every=2)
L.entity(27, 44, "stumps", "count=3;gap=2.2;yaw=0", y=0)       # troncos para a ilhota
L.entity(22, 30, "ropebridge", "length=11;width=1.4;yaw=90", y=0.8)
L.put(22, 38, "gear")
L.put(21, 36, "nut")

# --- noroeste: casa velha ---
L.entity(12, 14, "house", "w=6;d=6;h=3;look=ruin;door=s", y=0)
L.entity(12, 14, "chest", "kind=nut;amount=10", y=0)
L.put(11, 13, "gear")
L.put(15, 12, "checkpoint")
L.put(8, 8, "creature", "species=bunny;behavior=wander;roam=3")
L.put(20, 20, "hooded", "radius=1.8;roam=3")
L.put(7, 22, "hooded", "radius=1.8;roam=3")
L.line(7, 5, 7, 20, "nut", every=3)
L.put(16, 24, "collectible", "kind=wood")
L.entity(14, 30, "chaser", "look=hooded;speed=3.5;sight=8;leash=14;hp=1")

# --- colina e disco voador ---
L.put(14, 53, "checkpoint")
L.put(14, 57, "checkpoint")
L.put(14, 61, "checkpoint")
for r, c in ((14, 55), (12, 58), (16, 58), (14, 59), (11, 62), (17, 62)):
    L.put(r, c, "nut")
L.put(14, 64, "saucer", "radius=3")
L.put(30, 58, "creature", "species=alien;behavior=wander;roam=3")
L.put(28, 70, "creature", "species=alien;behavior=wander;roam=3")
L.put(22, 52, "creature", "species=alien;behavior=jumper;roam=2")
L.entity(24, 66, "patrol", "look=alien;speed=2.5;sight=7;leash=12;hp=1;path=8,0|8,6|0,6|0,0")
L.put(16, 66, "gear")
L.put(36, 62, "gear")
L.put(6, 40, "gear")
L.entity(12, 64, "ladder", "h=6;yaw=0;look=rope", y=8)
L.entity(10, 64, "deck", "w=4;d=4;rail=true;posts=true", y=14)
L.entity(10, 64, "secret", "id=floresta_molas", y=14)
L.entity(10, 65, "zipline", zip_to(10, 65, 32, 56) + ";dy=-14;speed=8", y=14)   # desce para a campina

# --- missões ---
L.mission("andar", ("collect:nut", 5, "nut"))
L.mission("lenha", ("collect:wood", 6, "nut"))
L.mission("fogueira", ("signal:fire_strong", 1, "star"))
L.mission("cervo", ("signal:deer_friend", 1, "paw"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("lagoa", ("collect:nut", 10, "nut"))
L.mission("colina", ("checkpoint:*", 3, "flag"))
L.mission("aliens", ("deliver:alien", 3, "paw"))
L.mission("engrenagem", ("collect:gear", 1, "gear"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
L.save()
