"""deserto-1 "Oásis de Partida": areia movediça, cactos e vento, um de cada vez e em lugar seguro.

Forma: ANEL, sentido anti-horário, 5 trechos curtos. Faixa sul de areia (nave, lagoa de areia, cactal com bichos,
corredor de vento), duna grande subindo pelo leste (10 degraus), planalto do norte (tenda com tesouros e botão que
levanta a ponte sobre a vala), mirante (escada de mão, deck, ponte de corda) e tirolesa que desce de volta à nave.
O miolo do mapa é uma serra que ninguém sobe. Rode: python3 tools/levels/deserto_1.py
"""
import math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

D = "0123456789abcdefghijklmnopqrstuvwxyz"


def skirt(L, base=0):
    """Preenche o que sobrou (buraco) com encostas de 2 em 2 degraus: parede para a criança, sem buraco largo."""
    free = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.h[r][c] == "."]
    for r, c in free:
        L.h[r][c] = D[base]
    changed = True
    while changed:
        changed = False
        for r, c in free:
            best = base
            for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                rr, cc = r + dr, c + dc
                if 0 <= rr < L.rows and 0 <= cc < L.cols and L.h[rr][cc] in D:
                    best = max(best, D.index(L.h[rr][cc]) - 2)
            if best > D.index(L.h[r][c]):
                L.h[r][c] = D[best]
                changed = True


def ring(L):
    """Borda do mapa: uma fileira de buraco em volta, o chão acaba em penhasco."""
    for r in range(L.rows):
        L.h[r][0] = L.h[r][L.cols - 1] = "."
    for c in range(L.cols):
        L.h[0][c] = L.h[L.rows - 1][c] = "."


def yaw_to(L, r0, c0, r1, c1):
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return round(math.degrees(math.atan2(x1 - x0, z1 - z0)))




L = Level("deserto-1", "Oásis de Partida", "desert", 60, 30)

# ---------- chão ----------
L.fill(20, 2, 27, 55, 0)                        # faixa sul: nave, lagoa, cactal, vento
L.stairs(19, 49, 10, 54, 1, 10, along="r")      # duna grande: 10 degraus, um por fileira
L.fill(3, 4, 10, 35, 10)                        # planalto oeste
L.fill(3, 40, 10, 55, 10)                       # planalto leste (vala de 4 células no meio)
L.fill(14, 6, 17, 45, 6)                        # serra do miolo (ninguém sobe)
skirt(L)
ring(L)

# ---------- 1. campina da nave e lagoa de areia (a primeira peça, sozinha) ----------
L.spawn(24, 4, yaw=90)
L.line(24, 6, 24, 12, "nut", every=2)           # missão 1, à vista
L.put(22, 9, "zone", "id=nave;w=8;h=4;d=8")
L.entity(22, 9, "rocket", "tilt=40", yaw=-50)
L.put(24, 15, "checkpoint")
L.put(23, 21, "quicksand", "size=3x3")
L.line(21, 18, 21, 24, "nut", every=2)          # caminho seco ao norte
L.line(26, 18, 26, 24, "nut", every=2)          # e ao sul
L.put(23, 20, "nut"); L.put(23, 22, "nut")      # isca dentro da areia: só atrasa
L.put(25, 22, "creature", "species=turtle;behavior=wander;roam=2")

# ---------- 2. cactal com bichos (a segunda peça) ----------
L.put(24, 27, "checkpoint")
for r, c in ((22, 29), (26, 29), (24, 32), (21, 35), (26, 35), (25, 37)):
    L.put(r, c, "cactus")
L.put(26, 31, "creature", "species=fox;behavior=wander;roam=3")
L.put(22, 33, "creature", "species=hedgehog;behavior=shy;roam=2")
L.put(27, 34, "heart")
L.put(23, 38, "pen", "radius=3")
L.line(24, 28, 24, 31, "nut", every=2)

# ---------- 3. corredor de vento (a terceira peça) e a duna ----------
L.put(24, 42, "checkpoint")
L.put(22, 44, "sandwind", "dir=1,0;length=8;force=2.5;on=2;off=2")
L.put(26, 47, "sandwind", "dir=0,1;length=8;force=2;on=2;off=2;offset=1")
L.put(22, 50, "gear")
L.line(24, 44, 24, 48, "nut", every=2)
L.line(18, 51, 12, 51, "nut", every=2)
L.put(9, 52, "zone", "id=topo;w=6;h=4;d=6")

# ---------- 4. planalto: tenda com tesouros, botão e ponte sobre a vala ----------
L.put(8, 46, "checkpoint")
L.entity(5, 49, "house", "w=6;d=6;h=3;look=tent;door=s")
L.put(5, 48, "chest", "kind=nut;amount=8")
L.put(5, 50, "gear")
L.put(6, 49, "secret", "id=deserto_turbante")
L.put(4, 43, "plate", "signal=ponte;radius=1.2")
L.entity(7, 40, "bridge", "signal=ponte;length=10;width=3;yaw=270", y=10)
L.put(4, 37, "spring", "height=7"); L.put(9, 38, "spring", "height=7")   # saída da vala, se cair
L.put(9, 44, "nut"); L.put(8, 42, "nut")

# ---------- 5. mirante (escada de mão, deck, ponte de corda) e tirolesa de volta à nave ----------
L.put(7, 33, "checkpoint")
L.put(6, 31, "creature", "species=bunny;behavior=jumper;roam=2")
L.put(9, 28, "ladder", "h=4;yaw=0")
L.entity(7, 28, "deck", "w=4;d=4;rail=true;posts=true", y=14)
L.entity(7, 28, "gear", "", y=14)
L.entity(7, 26, "ropebridge", "length=10;width=1.6;yaw=270", y=14)
L.entity(7, 20, "deck", "w=4;d=4;rail=true;posts=true", y=14)
L.entity(7, 20, "heart", "", y=14)
L.line(9, 33, 9, 30, "nut", every=1)
L.entity(8, 12, "zipline", f"dx={(6 - 12) * 2};dy=-10;dz={(8 - 25) * 2};speed=8;rise=2.5", y=10, yaw=yaw_to(L, 8, 12, 25, 6))

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("raposa", ("deliver:fox", 1, "paw"))
L.mission("duna", ("zone:topo", 1, "star"))
L.mission("tenda", ("collect:nut", 8, "nut"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))

L.save()
