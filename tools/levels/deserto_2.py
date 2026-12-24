"""deserto-2 "Ruínas do Sol Poente": SERPENTE de três faixas lado a lado, cada uma mais alta que a anterior.

Forma: sobe a faixa oeste (altura 0: lagoa de areia com plataforma e cactal com guarda), escada de 8 degraus no
alto dela, desce a faixa do meio (altura 8: ruína de dois andares e tendas dos bichos com vento e cactos), tocos
sobre a fenda e sobe a faixa leste (altura 12: mirante com tirolesa, arena do vilão e a nave no topo).
Rode: python3 tools/levels/deserto_2.py
"""
import math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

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


L = Level("deserto-2", "Ruínas do Sol Poente", "desert", 60, 30)

# ---------- chão ----------
L.fill(5, 3, 27, 16, 0)                         # faixa oeste, de baixo para cima
L.stairs(5, 17, 9, 24, 1, 8, along="c")         # escada: 8 degraus, um por coluna
L.fill(5, 25, 27, 38, 8)                        # faixa do meio, de cima para baixo
L.fill(4, 43, 27, 57, 12)                       # faixa leste, de baixo para cima
skirt(L)
ring(L)
# cartão 64A: poço do templo na faixa oeste. Paredão de rocha (9) no norte e no oeste; entra-se pelo sul e pelo leste.
L.fill(17, 16, 17, 22, 9); L.fill(18, 16, 22, 16, 9)
kit64a.pit(L, 18, 17, 22, 21)

# ---------- 1. lagoa de areia com plataforma ----------
L.spawn(27, 4, yaw=90)
L.line(27, 6, 27, 12, "nut", every=2)           # missão 1, à vista
L.put(25, 6, "creature", "species=turtle;behavior=wander;roam=2")
L.put(25, 14, "pen", "radius=3")
L.put(24, 5, "checkpoint")
L.entity(21.5, 11, "quicksand", "size=10x6", y=0)
L.entity(25, 11, "platform", "dx=0;dy=0;dz=14;seconds=5;wait=1.5;w=3;d=3", y=0)
L.line(24, 11, 20, 11, "nut", every=2)          # porcas sobre a areia: só para quem vai na plataforma
L.line(24, 4, 18, 4, "nut", every=3)            # e pelo caminho seco do oeste
# (cartão 64A: o coração daqui foi para a laje do poço do templo)

# ---------- 2. cactal com guarda ----------
L.put(16, 5, "checkpoint")
for r, c in ((15, 7), (15, 13), (12, 5), (12, 11), (10, 14), (8, 8)):
    L.put(r, c, "cactus")
for r, c in ((14, 14), (13, 14), (14, 13)):
    L.put(r, c, "cactus", "hurt=1")
L.put(11, 8, "patrol", "look=hooded;speed=2.4;sight=6;leash=9;path=6,0|-6,0")
L.put(7, 6, "gear")
L.put(14, 9, "nut")

# ---------- 3. ruína de dois andares ----------
L.put(8, 26, "checkpoint")
L.put(7, 28, "zone", "id=topo;w=6;h=4;d=6")
L.entity(12, 32, "house", "w=8;d=8;h=3;floors=2;look=ruin;door=s")
L.put(12, 31, "chest", "kind=nut;amount=8")
L.put(13, 33, "gear")
L.put(11, 32, "secret", "id=deserto_sandalias")
L.entity(12, 32, "heart", "", y=11)

# ---------- 4. tendas dos bichos, vento e cactos ----------
L.put(17, 27, "checkpoint")
L.put(19, 28, "pen", "radius=3")
L.put(18, 33, "creature", "species=fox;behavior=wander;roam=3")
L.put(21, 29, "creature", "species=hedgehog;behavior=jumper;roam=2")
L.put(24, 34, "creature", "species=bunny;behavior=wander;roam=2")
L.put(22, 31, "sandwind", "dir=0,1;length=10;force=3;on=2;off=2")
L.put(20, 36, "cactus", "hurt=1"); L.put(23, 27, "cactus", "hurt=1")
L.line(19, 30, 19, 35, "nut", every=1)
L.put(25, 30, "gear")
# tocos subindo de 8 para 12 sobre a fenda; as molas na fenda devolvem quem cair
L.entity(26, 39, "stumps", "count=5;gap=2.4;rise=1;yaw=90", y=8)
for r in (8, 14, 20, 24):
    L.put(r, 39, "spring", "height=6")

# ---------- 5. faixa leste: mirante, tirolesa, arena do vilão e a nave ----------
L.put(24, 46, "checkpoint")
L.put(23, 50, "ladder", "h=4;yaw=0")
L.entity(21, 50, "deck", "w=4;d=4;rail=true;posts=true", y=16)
L.entity(21, 50, "gear", "", y=16)
L.entity(20, 50, "zipline", "dx=0;dy=-4;dz=18;speed=7", y=16, yaw=0)
L.line(18, 46, 12, 46, "nut", every=2)
L.put(8, 47, "chaser", "look=hooded;speed=3.2;sight=9;leash=14")
L.put(7, 52, "sandwind", "dir=1,0;length=10;force=2.5;on=2;off=2")
L.put(9, 55, "cactus", "hurt=1"); L.put(5, 49, "cactus", "hurt=1")
L.put(4, 50, "gear")
L.put(5, 54, "zone", "id=nave;w=8;h=4;d=8")
L.entity(5, 54, "rocket", "tilt=40", yaw=-50)

# ---------- cartão 64A: bumerangue, poço do templo, vilões ----------
L.put(25, 9, "itempickup", "id=boomerang")      # o quarto item do cinto, perto da nave
# Poço do templo: ponte de corda com tábuas faltando até uma laje no meio do poço (cair custa um coração).
L.entity(23.4, 19, "ropebridge", "length=5;width=1.4;gaps=2,3;yaw=180", y=0)
L.entity(19.6, 19, "deck", "w=4;d=3.4;look=stone;rail=true", y=0)
L.entity(19.3, 18.2, "chest", "kind=nut;amount=12", y=0)
L.entity(19.3, 19.8, "heart", y=0)
L.entity(17.6, 17, "torch"); L.entity(17.6, 21, "torch")
# vilões: planta cuspideira na beira da faixa do meio e sapo-robô de super salto na faixa leste
L.put(14, 36, "spitter", "every=3")
L.put(16, 51, "hopper")

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("tartaruga", ("deliver:turtle", 1, "paw"))
L.mission("cactal", ("collect:gear", 1, "gear"))
L.mission("escada", ("zone:topo", 1, "star"))
L.mission("ruina", ("collect:nut", 8, "nut"))
L.mission("tendas", ("deliver:*", 2, "paw"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))

kit64a.save(L, items=["magnet", "jetpack", "icegun", "boomerang"])
