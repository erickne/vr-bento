"""montanha-5 "O Cume": fase longa que usa tudo (oficina, ponte, tirolesa, vilões, ladrão) e a nave decola do topo. Rode: python3 tools/levels/montanha_5.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

def skirt(L, base=0):
    """Preenche o que sobrou (buraco) com encostas de 2 em 2 degraus: parede para a criança, sem buraco largo."""
    D = "0123456789abcdefghijklmnopqrstuvwxyz"
    free = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.h[r][c] == "."]
    for r, c in free: L.h[r][c] = D[base]
    changed = True
    freeset = set(free)
    while changed:
        changed = False
        for r, c in free:
            best = base
            for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                rr, cc = r + dr, c + dc
                if 0 <= rr < L.rows and 0 <= cc < L.cols:
                    best = max(best, D.index(L.h[rr][cc]) - 2 if L.h[rr][cc] in D else 0)
            if best > D.index(L.h[r][c]):
                L.h[r][c] = D[best]; changed = True

L = Level("montanha-5", "O Cume", "mountain", 80, 50)

# ---------- chão ----------
L.fill(42, 33, 47, 46, 0)                      # campina de partida, ao sul
L.fill(42, 22, 47, 32, 0)                      # corredor oeste
L.fill(42, 47, 47, 57, 0)                      # corredor leste
L.stairs(41, 22, 28, 27, 0, 8, along="r")      # rampa oeste
L.stairs(41, 52, 28, 57, 0, 8, along="r")      # rampa leste
L.fill(20, 18, 27, 34, 8)                      # platô oeste (oficina)
L.fill(20, 45, 27, 61, 8)                      # platô leste (ruína)
L.stairs(19, 24, 12, 28, 9, 16, along="r")     # subida oeste
L.stairs(19, 50, 12, 54, 9, 16, along="r")     # subida leste
L.fill(6, 24, 11, 54, 16)                      # terraço do alto
L.fill(1, 37, 5, 41, 22)                       # cume, só de mola
skirt(L)

# ---------- partida ----------
L.spawn(45, 36, yaw=0)
L.line(43, 34, 43, 40, "nut", every=2)         # 4 porcas à vista
L.put(44, 44, "pen", "radius=3")
L.put(45, 40, "creature", "species=goat;behavior=wander;roam=3")
L.put(46, 34, "creature", "species=goat;behavior=shy;roam=3")
L.put(43, 45, "creature", "species=goat;behavior=jumper;roam=3")
L.line(46, 24, 46, 31, "nut", every=2)
L.line(46, 48, 46, 56, "nut", every=2)
L.put(40, 24, "checkpoint")
L.put(40, 54, "checkpoint")

# ---------- rampa e platô oeste: oficina, ladrão da vez, tirolesa ----------
L.line(39, 24, 29, 24, "nut", every=2)
L.put(22, 21, "workshop", "ability=glide;cost=20")
L.put(21, 26, "checkpoint")
L.put(26, 28, "chest", "kind=nut;amount=8")
L.put(21, 19, "gear")
L.put(24, 30, "creature", "species=goat;behavior=wander;roam=3")
L.entity(23, 32, "deck", "w=4;d=4;rail=true", y=8)
L.entity(23, 32, "nut", "amount=3", y=8)
L.line(25, 20, 25, 26, "nut", every=2)
L.entity(23, 35, "ropebridge", "length=19;width=1.6;yaw=90;gaps=5,11,17", y=8)

# ---------- rampa e platô leste: ruína com segredo, rival ----------
L.line(39, 55, 29, 55, "nut", every=2)
L.put(21, 50, "checkpoint")
L.entity(24, 56, "house", "w=6;d=6;h=3;look=ruin;door=n")
L.put(24, 56, "secret", "id=montanha_neve")
L.put(26, 59, "gear")
L.put(22, 48, "chaser", "look=hooded;speed=3.2;sight=9;leash=14")
L.put(25, 47, "creature", "species=penguin;behavior=wander;roam=3")
L.put(26, 52, "creature", "species=penguin;behavior=shy;roam=3")
L.put(22, 59, "creature", "species=penguin;behavior=wander;roam=3")
L.put(23, 51, "pen", "radius=3")
L.line(21, 54, 21, 60, "nut", every=2)

# ---------- subidas e terraço ----------
L.put(17, 26, "checkpoint")
L.put(17, 52, "checkpoint")
L.line(18, 27, 13, 27, "nut", every=2)
L.line(18, 51, 13, 51, "nut", every=2)
L.put(9, 30, "checkpoint")
L.put(9, 50, "checkpoint")
L.entity(8, 30, "tunnel", "w=6;d=10;h=3;yaw=90")
L.put(8, 28, "chest", "kind=nut;amount=8")
L.put(7, 32, "secret", "id=montanha_flocos")
L.put(9, 44, "patrol", "look=alien;speed=2.5;sight=7;leash=10;path=12,0|-12,0")
L.put(10, 48, "thief", "steal=gear;speed=3;camp=10,-4")
L.line(10, 26, 10, 36, "nut", every=2)
x0, z0 = L.xz(8, 54)
x1, z1 = L.xz(22, 58)
L.entity(8, 54, "zipline", f"dx={x1 - x0:g};dy=-8;dz={z1 - z0:g};speed=8", y=16, yaw=160)
L.put(10, 38, "gear")

# ---------- cume ----------
for c in (36, 39, 42): L.put(7, c, "spring", "height=8")
L.put(5, 39, "checkpoint")
L.put(2, 38, "gear")
L.put(4, 38, "nut")
L.put(4, 40, "nut")
L.put(3, 38, "zone", "id=decolar;w=8;h=4;d=8")
L.entity(3, 40, "rocket", "launch=true")

# ---------- missões ----------
L.mission("base", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("porcas", ("collect:nut", 20, "nut"))
L.mission("oficina", ("ability:glide", 1, "wing"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("ruina", ("collect:gear", 1, "gear"))
L.mission("terraco", ("collect:gear", 1, "gear"))
L.mission("subida", ("checkpoint:*", 3, "flag"))
L.mission("cume", ("collect:gear", 1, "gear"))
L.mission("decolar", ("zone:decolar", 1, "star"))

L.save()
