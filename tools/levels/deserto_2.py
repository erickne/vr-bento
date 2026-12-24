"""deserto-2 "Ruínas do Sol Poente": três faixas de baixo para cima (sul, meio, norte), cada uma mais alta.

Planta: faixa sul (altura 0) com acampamento, lagoa de areia com plataforma e cactal com guarda; escada de
8 degraus no leste; faixa do meio (altura 8) com ruína de dois andares, pátio de caixas, botão pesado e ponte,
tendas de bichos com vento e cactos; tocos até a faixa norte (altura 12) com túnel, tirolesa sobre a vala e
a arena final com a nave. Rode: python3 tools/levels/deserto_2.py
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


def dune(L, r0, r1, c, taper_row, top=4):
    """Pilar de duna no vão de uma faixa: sobe de 2 em 2 e afina na ponta, para a criança passar pelo vão."""
    for dc, h in ((-2, 2), (-1, top), (0, top), (1, top), (2, 2)):
        L.fill(r0, c + dc, r1, c + dc, h)
    L.fill(taper_row, c - 1, taper_row, c + 1, 2)


L = Level("deserto-2", "Ruínas do Sol Poente", "desert", 60, 40)

# ---------- chão ----------
L.fill(30, 2, 37, 57, 0)                        # faixa sul
L.fill(26, 2, 27, 48, 6)                        # duna comprida entre a faixa sul e a escada
L.stairs(29, 50, 22, 55, 1, 8, along="r")       # escada: 8 degraus, um por fileira
L.fill(14, 4, 21, 29, 8)                        # faixa do meio, lado oeste
L.fill(14, 34, 21, 57, 8)                       # faixa do meio, lado leste (vala de 4 células entre elas)
L.fill(3, 4, 9, 28, 12)                         # faixa norte, lado oeste
L.fill(3, 33, 9, 57, 12)                        # faixa norte, lado leste (outra vala, de 4 células)
skirt(L)
ring(L)

# ---------- 1. acampamento ----------
L.spawn(33, 4, yaw=90)
L.line(33, 6, 33, 12, "nut", every=2)           # missão 1, à vista
L.put(35, 8, "creature", "species=turtle;behavior=wander;roam=2")
L.put(36, 12, "creature", "species=bunny;behavior=shy;roam=2")
L.put(31, 12, "pen", "radius=3")
L.put(36, 4, "nut")

# ---------- 2. lagoa de areia com plataforma ----------
L.put(33, 17, "checkpoint")
L.entity(33.5, 25, "quicksand", "size=9x4", y=0)
L.entity(33.5, 20, "platform", "dx=20;dy=0;dz=0;seconds=6;wait=1.5;w=3;d=3", y=0)
L.line(34, 22, 34, 28, "nut", every=2)          # porcas sobre a areia: só para quem vai na plataforma
L.line(30, 20, 30, 30, "nut", every=5)          # caminho seco ao norte (duas fileiras)
L.put(31, 25, "heart")
L.put(37, 22, "cactus"); L.put(37, 28, "cactus")

# ---------- 3. cactal com guarda ----------
L.put(33, 35, "checkpoint")
for r, c in ((31, 38), (35, 38), (32, 44), (36, 43), (30, 46), (34, 47)):
    L.put(r, c, "cactus")
for r, c in ((36, 40), (37, 41), (36, 42)):
    L.put(r, c, "cactus", "hurt=1")
L.put(37, 38, "heart")
L.put(33, 41, "patrol", "look=hooded;speed=2.4;sight=6;leash=9;path=0,6|0,-6")
L.put(35, 46, "gear")
L.put(34, 50, "nut")

# ---------- 4. escada ----------
L.put(32, 50, "checkpoint")
L.line(28, 52, 23, 52, "nut", every=2)

# ---------- 5. ruína de dois andares ----------
L.put(20, 50, "checkpoint")
L.put(19, 53, "zone", "id=topo;w=6;h=4;d=6")
L.entity(16, 50, "house", "w=8;d=8;h=3;floors=2;look=ruin;door=s")
L.put(16, 49, "chest", "kind=nut;amount=8")
L.put(17, 52, "gear")
L.put(15, 51, "secret", "id=deserto_sandalias")
L.entity(16, 50, "heart", "", y=11)
L.put(19, 45, "chaser", "look=alien;speed=3;sight=8;leash=12")

# ---------- 6. pátio das caixas, botão pesado e ponte ----------
L.put(17, 43, "checkpoint")
for r, c in ((15, 39), (19, 39), (15, 41), (20, 41)):
    L.put(r, c, "crate", "drop=nut;amount=3")
L.put(17, 37, "heavy", "signal=ponte2")
L.entity(17, 34, "bridge", "signal=ponte2;length=8;width=3;yaw=270", y=8)
L.put(17, 31, "spring", "height=6"); L.put(17, 32, "spring", "height=6")   # saída do poço, se cair

# ---------- 7. tendas dos bichos, vento e cactos ----------
L.put(17, 28, "checkpoint")
L.put(18, 20, "pen", "radius=3")
L.put(16, 24, "creature", "species=fox;behavior=wander;roam=3")
L.put(20, 22, "creature", "species=turtle;behavior=shy;roam=2")
L.put(15, 17, "creature", "species=hedgehog;behavior=jumper;roam=2")
L.put(19, 9, "creature", "species=bunny;behavior=wander;roam=2")
L.put(21, 14, "sandwind", "dir=0,1;length=10;force=3;on=2;off=2")
L.put(16, 12, "cactus", "hurt=1"); L.put(16, 16, "cactus", "hurt=1")
L.line(19, 12, 19, 17, "nut", every=1)
L.put(14, 22, "heart")
L.put(16, 6, "checkpoint")
L.put(19, 5, "gear")
# tocos subindo de 8 para 12 até a faixa norte; a mola embaixo devolve quem cair
L.entity(14, 7, "stumps", "count=5;gap=2.2;rise=1;yaw=0", y=8)
L.put(13, 8, "spring", "height=6")

# ---------- 8. faixa norte: túnel com tesouro ----------
L.put(8, 7, "checkpoint")
L.entity(6, 13, "tunnel", "w=6;d=14;h=4;yaw=90")
L.put(6, 11, "chest", "kind=nut;amount=6")
L.put(5, 16, "creature", "species=fox;behavior=shy;roam=1")
L.put(7, 18, "gear")
L.line(6, 9, 6, 18, "nut", every=3)

# ---------- 9. mirante e tirolesa sobre a vala ----------
L.put(7, 22, "checkpoint")
L.put(8, 25, "ladder", "h=4;yaw=0")
L.entity(6, 25, "deck", "w=4;d=4;rail=true;posts=true", y=16)
L.entity(6, 25, "heart", "", y=16)
L.entity(5, 28, "zipline", "dx=12;dy=-1;dz=0;speed=7", y=12, yaw=90)
L.put(5, 30, "spring", "height=6"); L.put(5, 31, "spring", "height=6")     # saída do poço da vala
L.put(8, 28, "nut")

# ---------- 10. arena final ----------
L.put(5, 36, "checkpoint")
L.put(6, 40, "sandwind", "dir=1,0;length=10;force=2.5;on=2;off=2")
L.put(8, 40, "cactus", "hurt=1"); L.put(4, 42, "cactus", "hurt=1")
L.put(5, 46, "checkpoint")
L.put(7, 47, "chaser", "look=hooded;speed=3.2;sight=9;leash=14")
L.put(4, 50, "gear")
L.put(6, 54, "zone", "id=nave;w=8;h=4;d=8")
L.entity(6, 54, "rocket", "tilt=40", yaw=-50)
L.line(7, 36, 7, 44, "nut", every=2)

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("tartaruga", ("deliver:turtle", 1, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("cactal", ("collect:gear", 1, "gear"))
L.mission("escada", ("zone:topo", 1, "star"))
L.mission("ruina", ("collect:nut", 8, "nut"))
L.mission("botao", ("signal:ponte2", 1, "jump"))
L.mission("bolha", ("bubble:fox", 1, "bubble"))
L.mission("engrenagem", ("collect:gear", 1, "gear"))
L.mission("tendas", ("deliver:*", 2, "paw"))
L.mission("norte", ("checkpoint:*", 2, "flag"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))

L.save()
