"""montanha-2 "Teleféricos": tirolesas longas e ponte de corda com tábuas faltando. Rode: python3 tools/levels/montanha_2.py"""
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

L = Level("montanha-2", "Teleféricos", "mountain", 60, 40)

# ---------- chão ----------
L.fill(28, 2, 37, 13, 0)                       # campina da nave
L.stairs(28, 14, 37, 23, 1, 6, along="c")      # subida até a primeira estação
L.fill(28, 24, 37, 29, 6)                      # estação 1
L.fill(26, 38, 38, 48, 3)                      # estação 2
L.fill(12, 36, 18, 50, 3)                      # cristas do norte
L.stairs(11, 38, 4, 43, 4, 11, along="r")      # subida das cristas
L.fill(2, 36, 3, 52, 11)                       # estação alta
L.fill(2, 8, 6, 13, 8)                         # mirante do oeste
L.stairs(7, 9, 27, 12, 8, 0, along="r")        # descida longa até a campina
skirt(L)

# ---------- começo ----------
L.spawn(33, 4, yaw=90)
L.line(33, 6, 33, 12, "nut", every=2)
L.put(31, 9, "zone", "id=nave;w=8;h=4;d=8")
L.entity(31, 9, "rocket", "tilt=45", yaw=-30)
L.put(32, 14, "checkpoint")
L.line(29, 15, 29, 22, "nut", every=2)

# ---------- estação 1 e primeira tirolesa ----------
L.put(32, 25, "checkpoint")
L.put(30, 26, "creature", "species=goat;behavior=wander;roam=3")
L.put(35, 27, "creature", "species=goat;behavior=shy;roam=3")
L.line(30, 28, 36, 28, "nut", every=2)
x0, z0 = L.xz(33, 29)
x1, z1 = L.xz(33, 41)
L.entity(33, 29, "zipline", f"dx={x1 - x0:g};dy=-3;dz={z1 - z0:g};speed=8", y=6, yaw=90)

# ---------- estação 2: tenda, pinguins, cercado, caixas ----------
L.put(32, 40, "checkpoint")
L.entity(30, 44, "house", "w=6;d=6;h=3;look=tent;door=s")
L.put(30, 44, "chest", "kind=nut;amount=8")
L.put(33, 40, "creature", "species=penguin;behavior=wander;roam=3")
L.put(36, 41, "creature", "species=penguin;behavior=shy;roam=3")
L.put(28, 40, "creature", "species=penguin;behavior=wander;roam=2")
L.put(37, 47, "creature", "species=goat;behavior=wander;roam=3")
L.put(35, 45, "pen", "radius=3")
L.put(28, 46, "crate", "drop=nut;amount=3")
L.put(36, 38, "crate", "drop=nut;amount=3")
L.entity(25, 42, "ropebridge", "length=13;width=1.6;yaw=0;gaps=4,9", y=3)

# ---------- cristas, vilão, subida ----------
L.put(17, 42, "checkpoint")
L.put(14, 38, "gear")
L.put(14, 46, "chaser", "look=hooded;speed=3;sight=8;leash=12")
L.line(16, 38, 16, 48, "nut", every=2)
L.put(14, 49, "secret", "id=montanha_chifres")
L.put(11, 44, "checkpoint")
L.line(10, 39, 6, 39, "nut", every=2)

# ---------- estação alta e segunda tirolesa ----------
L.put(3, 44, "checkpoint")
L.put(3, 40, "gear")
L.line(3, 46, 3, 50, "nut", every=2)
x0, z0 = L.xz(3, 36)
x1, z1 = L.xz(3, 12)
L.entity(3, 36, "zipline", f"dx={x1 - x0:g};dy=-3;dz={z1 - z0:g};speed=9", y=11, yaw=-90)

# ---------- mirante e descida ----------
L.put(4, 10, "gear")
L.put(3, 9, "checkpoint")
L.line(10, 10, 24, 10, "nut", every=3)

# ---------- missões ----------
L.mission("caminho", ("collect:nut", 4, "nut"))
L.mission("subida", ("checkpoint:*", 2, "flag"))
L.mission("tenda", ("collect:nut", 8, "nut"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("cabra", ("deliver:goat", 1, "paw"))
L.mission("ponte", ("checkpoint:*", 2, "flag"))
L.mission("crista", ("collect:gear", 1, "gear"))
L.mission("alto", ("collect:gear", 1, "gear"))
L.mission("mirante", ("collect:gear", 1, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))

L.save()
