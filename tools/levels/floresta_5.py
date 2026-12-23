"""floresta-5 "Oficina do Pulo Duplo": oficina no centro, ladrão de engrenagem, pirâmide de degraus de 2 que só o pulo duplo sobe."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("floresta-5", "Oficina do Pulo Duplo", "forest", 80, 50)


def zip_to(r0, c0, r1, c1):
    """Argumentos dx;dz de uma tirolesa que sai da célula (r0, c0) e chega à (r1, c1)."""
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return f"dx={x1 - x0:g};dz={z1 - z0:g}"


# --- chão ---
L.fill(6, 4, 46, 75, 0)
L.mark(34, 28, 46, 28, ".")                  # valeta perto do começo: pulo simples
L.mark(30, 56, 42, 72, "~")                  # brejo raso a leste
L.fill(35, 62, 38, 66, 0)                    # ilhota do brejo

# pirâmide ao norte: degraus de 2 em 2 (de 10 no topo até 0), faixas de 2 células. Só o pulo duplo sobe.
PYR_R, PYR_C, PYR_HR, PYR_HC, PYR_TOP = 13, 44, 1, 3, 10
for r in range(6, 47):
    for c in range(4, 76):
        d = max(abs(r - PYR_R) - PYR_HR, abs(c - PYR_C) - PYR_HC)
        if d < PYR_TOP:
            L.fill(r, c, r, c, max(0, PYR_TOP - 2 * ((max(0, d) + 1) // 2)))


def hp(r, c):
    return L.height(r, c)


# --- começo (sudoeste) ---
L.spawn(43, 9, yaw=90)
L.put(46, 6, "rocket", "tilt=75")
L.put(41, 7, "zone", "id=motor;w=4;h=3;d=4")
L.line(43, 11, 43, 25, "nut", every=2)                       # 8 porcas à vista
L.put(40, 22, "checkpoint")
L.put(38, 31, "checkpoint")                                  # depois da valeta
L.put(37, 12, "creature", "species=bunny;behavior=wander;roam=3")
L.put(45, 19, "creature", "species=hedgehog;behavior=wander;roam=2")
L.line(37, 30, 37, 36, "nut", every=2)

# --- oficina (centro) ---
L.put(30, 38, "workshop", "ability=double_jump;cost=15")
L.put(30, 31, "gear")
L.line(33, 34, 33, 46, "nut", every=2)
L.put(28, 46, "creature", "species=squirrel;behavior=shy;roam=3")
L.put(32, 50, "pen", "radius=3")
L.put(26, 30, "checkpoint")

# --- oeste: acampamento do ladrão e a toca de tronco ---
L.entity(26, 14, "tunnel", "w=4;d=8;h=3;yaw=90", y=0)
L.entity(26, 14, "chest", "kind=nut;amount=10", y=0)
L.entity(25, 15, "secret", "id=floresta_folhas", y=0)
L.put(24, 8, "gear")
L.entity(20, 10, "thief", "steal=gear;speed=3.5;camp=0,12")
L.line(18, 6, 18, 20, "nut", every=2)
L.line(31, 6, 31, 20, "nut", every=3)
L.put(33, 10, "creature", "species=fox;behavior=shy;roam=3")
L.put(14, 8, "checkpoint")
L.entity(9, 24, "house", "w=6;d=6;h=3;look=ruin;door=s", y=0)
L.entity(9, 24, "chest", "kind=nut;amount=10", y=0)

# --- leste: brejo ---
L.put(38, 66, "gear")
L.put(34, 58, "creature", "species=bunny;behavior=jumper;roam=3")
L.put(40, 70, "creature", "species=hedgehog;behavior=wander;roam=3")
L.entity(36, 55, "ropebridge", "length=9;width=1.4;yaw=90", y=0.8)
L.entity(40, 58, "stumps", "count=5;gap=2.2;yaw=90", y=0)
L.line(32, 58, 32, 70, "nut", every=3)
L.line(44, 58, 44, 70, "nut", every=3)
L.entity(44, 60, "patrol", "look=hooded;speed=2.5;sight=7;leash=12;hp=1;path=8,0|8,-6|0,-6|0,0")

# --- pirâmide ---
L.put(24, 44, "checkpoint")
L.put(19, 44, "checkpoint")
L.entity(24, 40, "chaser", "look=hooded;speed=3.5;sight=8;leash=14;hp=1")
for r, c in ((21, 40), (21, 48), (17, 38), (17, 50), (15, 36), (15, 52), (11, 38), (11, 50)):
    L.put(r, c, "nut")
L.put(17, 44, "gear")
L.put(14, 46, "gear")
L.entity(12, 44, "deck", "w=4;d=4;rail=true;posts=true", y=PYR_TOP)
L.entity(12, 44, "secret", "id=floresta_verde", y=PYR_TOP)
L.entity(12, 45, "zipline", zip_to(12, 45, 30, 42) + f";dy=-{PYR_TOP};speed=8", y=PYR_TOP)   # desce para a oficina

# --- missões ---
L.mission("andar", ("collect:nut", 8, "nut"))
L.mission("caminho", ("checkpoint:*", 2, "flag"))
L.mission("bolha", ("bubble:bunny", 1, "bubble"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("porcas", ("collect:nut", 12, "nut"))
L.mission("oficina", ("ability:double_jump", 1, "jump"))
L.mission("ladrao", ("collect:gear", 1, "gear"))
L.mission("piramide", ("collect:nut", 8, "nut"))
L.mission("topo", ("checkpoint:*", 4, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
L.save()
