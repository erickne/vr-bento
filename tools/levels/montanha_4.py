"""montanha-4 "Corrida até o Mirante": zigue-zague de rampas, rival no caminho, mirante no alto. Rode: python3 tools/levels/montanha_4.py"""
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

L = Level("montanha-4", "Corrida até o Mirante", "mountain", 60, 40)

# ---------- chão: três rampas em zigue-zague; a encosta entre elas é feita pelo skirt ----------
L.fill(33, 2, 37, 10, 0)                       # campina da nave
L.stairs(33, 11, 37, 40, 0, 6, along="c")      # rampa 1, para o leste
L.fill(23, 41, 37, 44, 6)                      # curva leste (ponto de encontro)
L.stairs(23, 40, 27, 6, 6, 12, along="c")      # rampa 2, para o oeste
L.fill(13, 2, 27, 5, 12)                       # curva oeste
L.stairs(13, 6, 17, 40, 12, 18, along="c")     # rampa 3, para o leste
L.fill(8, 41, 17, 48, 18)                      # mirante
skirt(L)

# ---------- começo ----------
L.spawn(35, 3, yaw=90)
# Zuca aposta corrida pela borda sul, no plano: quem ganha leva porcas e um amigo.
L.put(39, 5, "racer", "id=corrida;speed=3.6;start=5;path=14,0|28,0")
L.line(36, 5, 36, 9, "nut")
L.put(34, 8, "zone", "id=nave;w=8;h=4;d=8")
L.entity(34, 8, "rocket", "tilt=40", yaw=-50)

# ---------- rampa 1 ----------
L.put(35, 12, "checkpoint")
L.line(34, 14, 34, 38, "nut", every=4)
L.put(36, 20, "creature", "species=goat;behavior=wander;roam=3")
L.put(35, 31, "creature", "species=goat;behavior=jumper;roam=3")
L.put(36, 36, "creature", "species=goat;behavior=shy;roam=3")
L.put(35, 26, "checkpoint")

# ---------- curva leste: cercado e primeira engrenagem ----------
L.put(34, 42, "pen", "radius=3")
L.put(30, 43, "gear")
L.put(29, 42, "checkpoint")
L.put(36, 43, "creature", "species=penguin;behavior=wander;roam=2")

# ---------- rampa 2: túnel com segredo, rival ----------
L.entity(25, 18, "tunnel", "w=6;d=14;h=5;yaw=90")
L.put(24, 20, "chest", "kind=nut;amount=8")
L.put(26, 15, "secret", "id=montanha_botas")
L.put(25, 31, "creature", "species=penguin;behavior=shy;roam=3")
L.put(26, 36, "creature", "species=penguin;behavior=wander;roam=3")
L.put(25, 26, "chaser", "look=rival;speed=3.6;sight=10;leash=16")
L.line(24, 34, 24, 40, "nut", every=2)
L.put(25, 8, "checkpoint")

# ---------- curva oeste ----------
L.put(20, 3, "gear")
L.put(19, 4, "checkpoint")
L.line(26, 3, 22, 3, "nut", every=2)

# ---------- rampa 3 e mirante ----------
L.put(15, 14, "patrol", "look=rival;speed=2.5;sight=7;leash=10;path=12,0|-12,0")
L.line(14, 8, 14, 38, "nut", every=5)
L.put(15, 30, "checkpoint")
L.put(13, 45, "zone", "id=mirante;w=6;h=4;d=6")
L.entity(10, 45, "deck", "w=6;d=6;rail=true;posts=true", y=18)
L.entity(10, 45, "gear", "", y=18)
L.put(14, 42, "checkpoint")
x0, z0 = L.xz(13, 44)
x1, z1 = L.xz(15, 30)
L.entity(13, 44, "zipline", f"dx={x1 - x0:g};dy=-2;dz={z1 - z0:g};speed=8", y=18, yaw=-90)

# ---------- missões ----------
L.mission("trilha", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("curva", ("collect:gear", 1, "gear"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("tunel", ("collect:nut", 8, "nut"))
L.mission("corrida", ("checkpoint:*", 3, "flag"))
L.mission("oeste", ("collect:gear", 1, "gear"))
L.mission("mirante", ("zone:mirante", 1, "star"))
L.mission("vista", ("collect:gear", 1, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))

L.save()
