"""montanha-3 "Caverna de Gelo": túnel no meio da subida, pinguins, escada e decks no alto. Rode: python3 tools/levels/montanha_3.py"""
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

L = Level("montanha-3", "Caverna de Gelo", "mountain", 60, 40)

# ---------- chão ----------
L.fill(2, 2, 11, 13, 0)                        # campina da nave, no canto noroeste
L.fill(12, 7, 19, 9, 0)                        # trilha para o sul
L.fill(18, 10, 20, 15, 0)                      # corredor até a boca da caverna
L.stairs(18, 16, 20, 19, 0, 2, along="c")      # entrada
L.fill(18, 20, 20, 31, 2)                      # dentro da caverna
L.stairs(18, 32, 20, 41, 2, 8, along="c")      # saída e subida
L.fill(12, 42, 24, 50, 8)                      # platô do leste
skirt(L)

# ---------- campina ----------
L.spawn(6, 4, yaw=90)
L.line(6, 6, 6, 12, "nut", every=2)            # primeira missão à vista
L.put(4, 10, "zone", "id=nave;w=8;h=4;d=8")
L.entity(4, 10, "rocket", "tilt=30", yaw=60)
L.put(4, 6, "creature", "species=goat;behavior=wander;roam=3")
L.put(9, 5, "creature", "species=goat;behavior=shy;roam=3")
L.put(9, 11, "pen", "radius=3")
L.put(10, 8, "checkpoint")
L.line(13, 8, 17, 8, "nut", every=2)

# ---------- caverna de gelo ----------
L.put(19, 15, "checkpoint")
L.entity(19, 25.5, "tunnel", "w=6;d=24;h=3;yaw=90")
L.put(19, 22, "creature", "species=penguin;behavior=wander;roam=2")
L.put(18, 26, "creature", "species=penguin;behavior=shy;roam=2")
L.put(20, 28, "creature", "species=penguin;behavior=wander;roam=2")
L.put(19, 24, "checkpoint")
L.put(18, 30, "gear")
L.put(20, 30, "chest", "kind=nut;amount=8")
L.put(18, 31, "secret", "id=montanha_mochila")
L.line(19, 26, 19, 29, "nut", every=1)

# ---------- subida e platô do leste ----------
L.put(19, 33, "checkpoint")
L.line(19, 35, 19, 40, "nut", every=2)
L.put(19, 43, "checkpoint")
L.put(22, 48, "gear")
L.put(16, 44, "patrol", "look=alien;speed=2.5;sight=7;leash=10;path=0,10|0,-10")
L.line(22, 44, 22, 46, "nut")
L.line(20, 43, 20, 49, "nut", every=2)
L.put(15, 48, "creature", "species=goat;behavior=jumper;roam=3")

# ---------- escada e decks ----------
L.put(13, 46, "checkpoint")
L.entity(12, 46, "ladder", "h=6;yaw=0;look=rope", y=8)
L.entity(10, 46, "deck", "w=6;d=6;rail=true;posts=true", y=14)
L.entity(10, 49, "deck", "w=4;d=4;rail=true", y=15)
L.entity(10, 52, "deck", "w=4;d=4;rail=true;posts=true", y=16)
L.entity(10, 46, "nut", "", y=14)
L.entity(10, 49, "nut", "", y=15)
L.entity(10, 52, "gear", "", y=16)

# ---------- missões ----------
L.mission("campo", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("gelo", ("deliver:penguin", 3, "paw"))
L.mission("lanterna", ("collect:gear", 1, "gear"))
L.mission("bau", ("collect:nut", 8, "nut"))
L.mission("subir", ("checkpoint:*", 2, "flag"))
L.mission("platô", ("collect:gear", 1, "gear"))
L.mission("topo", ("collect:gear", 1, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))

L.save()
