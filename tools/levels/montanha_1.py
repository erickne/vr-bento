"""montanha-1 "Pé da Montanha": neve, cabras, primeiros penhascos. Rode: python3 tools/levels/montanha_1.py"""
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

L = Level("montanha-1", "Pé da Montanha", "mountain", 60, 40)

# ---------- chão ----------
L.fill(27, 2, 37, 15, 0)                      # campina onde a nave caiu
L.fill(25, 16, 37, 31, 1)                     # planície com cabana e lagoa
L.mark(34, 27, 37, 31, "~")                   # lagoa rasa
L.stairs(24, 17, 13, 22, 2, 8, along="r")     # rampa da subida: 2 a 8, uma casa por fileira
L.fill(6, 14, 12, 36, 8)                      # platô alto
L.fill(2, 24, 5, 26, 13)                      # pico, só se chega de mola
for col, h in zip(range(37, 43), (7, 6, 5, 5, 6, 7)):
    L.fill(6, col, 12, col, h)                # vale entre os dois platôs
L.fill(6, 43, 12, 56, 8)                      # platô do leste
L.stairs(13, 46, 25, 52, 7, 2, along="r")     # descida para as terras baixas
L.fill(26, 44, 37, 58, 1)                     # terras baixas
L.fill(28, 32, 36, 43, 1)                     # corredor de volta para a planície

skirt(L)

# ---------- começo ----------
L.spawn(33, 4, yaw=90)
L.line(33, 6, 33, 12, "nut", every=2)         # 4 porcas à vista: primeira missão
L.put(29, 11, "zone", "id=nave;w=8;h=4;d=8")
L.entity(29, 11, "rocket", "tilt=60", yaw=20)

# ---------- planície: cabana, cabras, cercado ----------
L.line(28, 18, 28, 22, "nut")
L.entity(31, 25, "house", "w=6;d=6;h=3;look=cabin;door=s")
L.put(31, 25, "chest", "kind=nut;amount=8")
L.put(29, 19, "creature", "species=goat;behavior=wander;roam=3")
L.put(35, 21, "creature", "species=goat;behavior=shy;roam=3")
L.put(27, 24, "creature", "species=goat;behavior=jumper;roam=3")
L.put(33, 29, "creature", "species=penguin;behavior=wander;roam=2")
L.put(36, 24, "creature", "species=penguin;behavior=shy;roam=2")
L.put(27, 28, "pen", "radius=3")
L.put(26, 19, "checkpoint")

# ---------- subida ----------
L.line(23, 19, 14, 19, "nut", every=3)
L.put(12, 19, "checkpoint")

# ---------- platô alto, pico e ponte ----------
L.line(8, 16, 8, 30, "nut", every=2)
L.put(7, 31, "gear")
L.put(7, 25, "spring", "height=7")
L.put(3, 25, "gear")
L.put(3, 24, "nut")
L.put(3, 26, "nut")
L.put(4, 25, "nut")
L.put(9, 33, "creature", "species=goat;behavior=jumper;roam=3")
L.put(9, 35, "checkpoint")
L.entity(9, 37, "ropebridge", "length=11;width=1.6;yaw=90", y=8)

# ---------- platô do leste e descida ----------
L.line(9, 46, 9, 54, "nut", every=2)
L.put(9, 44, "checkpoint")
L.line(14, 49, 24, 49, "nut", every=2)
L.put(26, 48, "checkpoint")

# ---------- terras baixas: túnel com segredo, pinguins, cercado ----------
L.entity(30.5, 54.5, "tunnel", "w=4;d=8;h=3;yaw=0")
L.put(30, 54, "chest", "kind=nut;amount=6")
L.put(31, 55, "secret", "id=montanha_gorro")
L.put(35, 48, "pen", "radius=3")
L.put(33, 50, "creature", "species=penguin;behavior=wander;roam=3")
L.put(36, 53, "creature", "species=penguin;behavior=shy;roam=3")
L.put(36, 57, "creature", "species=goat;behavior=wander;roam=3")
L.line(34, 52, 34, 57, "nut", every=2)
L.put(35, 57, "gear")
L.line(32, 33, 32, 42, "nut", every=3)

# ---------- missões ----------
L.mission("neve", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("cabana", ("collect:nut", 8, "nut"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("subida", ("collect:gear", 1, "gear"))
L.mission("pico", ("collect:gear", 1, "gear"))
L.mission("ponte", ("checkpoint:*", 2, "flag"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

L.save()
