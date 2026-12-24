"""deserto-1 "Oásis de Partida": areia movediça, cactos e vento, um de cada vez e em lugar seguro.

Planta (anel, sentido anti-horário): campina da nave e lagoa de areia (sul, oeste), cactal, corredor de vento,
duna grande (escada de 11 degraus no leste), planalto do norte com tenda, botão e ponte, mirante com escada de
mão e ponte de corda, tirolesa de volta pelo oeste. O miolo do mapa é uma serra baixa que ninguém sobe.
Rode: python3 tools/levels/deserto_1.py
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


L = Level("deserto-1", "Oásis de Partida", "desert", 60, 40)

# ---------- chão ----------
L.fill(28, 2, 35, 56, 0)                        # faixa sul: campina, lagoa, cactal, vento
L.fill(38, 1, 38, 58, 6)                        # duna comprida ao sul: parede para a criança
for col in (26, 42):                            # dois portões de duna entre os trechos, vão de 4 fileiras
    for r0, r1, taper in ((28, 29, 30), (35, 34, 33)):
        for dc, h in ((-2, 2), (-1, 4), (0, 4), (1, 4), (2, 2)):
            L.fill(r0, col + dc, r1, col + dc, h)
        L.fill(taper, col - 1, taper, col + 1, 2)
L.stairs(27, 50, 18, 55, 1, 10, along="r")      # duna grande: 10 degraus, um por fileira
L.fill(5, 4, 12, 39, 10)                        # planalto oeste
L.fill(5, 44, 12, 57, 10)                       # planalto leste (vala de 4 células no meio)
L.fill(13, 46, 17, 57, 10)                      # chegada da escada
L.fill(17, 12, 25, 40, 6)                       # serra baixa do miolo (ninguém sobe)
skirt(L)
ring(L)

# ---------- 1. campina da nave ----------
L.spawn(33, 4, yaw=90)
L.line(33, 6, 33, 12, "nut", every=2)           # missão 1, à vista
L.put(31, 9, "zone", "id=nave;w=8;h=4;d=8")
L.entity(31, 9, "rocket", "tilt=40", yaw=-50)
L.put(34, 14, "pen", "radius=3")
L.put(35, 8, "nut")

# ---------- 2. lagoa de areia (a primeira peça, sozinha) ----------
L.put(32, 17, "checkpoint")
L.put(32, 22, "quicksand", "size=3x3")
L.line(29, 18, 29, 22, "nut", every=2)          # caminho seco ao norte
L.line(35, 18, 35, 22, "nut", every=2)          # e ao sul
L.put(32, 21, "nut"); L.put(32, 23, "nut")      # isca dentro da areia: só atrasa
L.put(34, 23, "creature", "species=turtle;behavior=wander;roam=2")

# ---------- 3. cactal (a segunda peça) ----------
L.put(32, 28, "checkpoint")
for r, c in ((30, 31), (34, 31), (32, 34), (29, 37), (34, 37), (33, 39)):
    L.put(r, c, "cactus")
L.put(34, 33, "creature", "species=fox;behavior=wander;roam=3")
L.put(30, 35, "creature", "species=hedgehog;behavior=shy;roam=2")
L.put(35, 36, "heart")
L.put(31, 40, "pen", "radius=3")
L.line(32, 29, 32, 33, "nut", every=2)

# ---------- 4. corredor de vento (a terceira peça) ----------
L.put(32, 44, "checkpoint")
L.put(31, 44, "sandwind", "dir=1,0;length=8;force=2.5;on=2;off=2")
L.put(35, 47, "sandwind", "dir=0,1;length=8;force=2;on=2;off=2;offset=1")
L.put(30, 49, "gear")
L.line(32, 46, 32, 48, "nut", every=2)

# ---------- 5. duna grande ----------
L.put(29, 52, "checkpoint")
L.line(26, 52, 19, 52, "nut", every=2)
L.put(16, 52, "zone", "id=topo;w=6;h=4;d=6")

# ---------- 6. planalto: tenda com tesouros ----------
L.put(15, 49, "checkpoint")
L.entity(8, 51, "house", "w=6;d=6;h=3;look=tent;door=s")
L.put(8, 50, "chest", "kind=nut;amount=8")
L.put(8, 52, "gear")
L.put(9, 51, "secret", "id=deserto_turbante")
L.put(14, 56, "nut"); L.put(12, 55, "nut")

# ---------- 7. botão e ponte sobre a vala ----------
L.put(11, 46, "checkpoint")
L.put(6, 46, "plate", "signal=ponte;radius=1.2")
L.entity(8, 44, "bridge", "signal=ponte;length=10;width=3;yaw=270", y=10)
L.put(6, 38, "checkpoint")
L.put(8, 36, "creature", "species=bunny;behavior=jumper;roam=2")

# ---------- 8. mirante: escada de mão, deck, ponte de corda ----------
L.put(9, 31, "ladder", "h=4;yaw=0")
L.entity(7, 31, "deck", "w=4;d=4;rail=true;posts=true", y=14)
L.entity(7, 31, "gear", "", y=14)
L.entity(7, 29, "ropebridge", "length=10;width=1.6;yaw=270", y=14)
L.entity(7, 23, "deck", "w=4;d=4;rail=true;posts=true", y=14)
L.entity(7, 23, "heart", "", y=14)
L.line(10, 35, 10, 25, "nut", every=2)
L.put(11, 28, "cactus"); L.put(11, 33, "cactus")

# ---------- 9. planalto oeste e tirolesa ----------
L.put(8, 16, "checkpoint")
L.line(6, 14, 6, 6, "nut", every=2)
L.entity(9, 11, "zipline", f"dx={(5 - 11) * 2};dy=-10;dz={(9 - 21) * 2};speed=8", y=10, yaw=yaw_to(L, 9, 11, 21, 5))

# ---------- 10. descida pelo oeste: vento a favor, bichos ----------
L.put(22, 5, "checkpoint")
L.put(19, 5, "sandwind", "dir=0,-1;length=8;force=2;on=2;off=2")
L.put(24, 6, "creature", "species=fox;behavior=wander;roam=2")
L.put(21, 3, "creature", "species=bunny;behavior=shy;roam=2")
L.put(18, 3, "heart")
L.put(26, 4, "nut"); L.put(26, 8, "nut")

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("raposa", ("deliver:fox", 1, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("vento", ("collect:gear", 1, "gear"))
L.mission("duna", ("zone:topo", 1, "star"))
L.mission("tenda", ("collect:nut", 8, "nut"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("bolha", ("bubble:bunny", 1, "bubble"))
L.mission("mirante", ("collect:gear", 1, "gear"))
L.mission("bichos", ("deliver:*", 2, "paw"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

L.save()
