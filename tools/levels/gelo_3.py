"""gelo-3 "Cume Gelado": a mais difícil e a mais alta. Pista de gelo com bolas de neve rolando (gelo + bola),
escada de 9 degraus com estalactites, planalto de gelo com estalactites (gelo + estalactite), túnel, sala com botão
pesado e ponte, escada, troncos e tirolesa comprida até a nave. Rocha (9) em volta; fosso de 1 célula só em volta de chão
de altura 8. Rode: python3 tools/levels/gelo_3.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level


def moat(level, min_height=8):
    """Abre um fosso de 1 célula em volta do chão alto: a rocha (9) fica fora do alcance do pulo simples."""
    marks = [(r, c) for r in range(level.rows) for c in range(level.cols)
             if level.h[r][c] != "9" and level.height(r, c) >= min_height]
    for r, c in marks:
        for rr in range(r - 1, r + 2):
            for cc in range(c - 1, c + 2):
                if 0 <= rr < level.rows and 0 <= cc < level.cols and level.h[rr][cc] == "9":
                    level.h[rr][cc] = "."


def nuts(L, *cells):
    for r, c in cells:
        L.put(r, c, "nut")


L = Level("gelo-3", "Cume Gelado", "ice", 60, 40)
L.fill(0, 0, 39, 59, 9)

# ---------- chão ----------
L.fill(31, 44, 37, 57, 0)                         # A: campina da nave (sudeste)
L.fill(31, 28, 37, 43, 0)                         # B: pista dos rolos
for i in range(9):                                # C: escada norte, 9 degraus (alturas 0 a 8)
    L.fill(30 - i, 28, 30 - i, 31, i)
L.fill(12, 22, 21, 40, 8)                         # D: planalto de gelo
L.fill(15, 8, 17, 21, 7)                          # E: túnel de gelo (altura 7 dispensa o fosso)
L.fill(12, 3, 20, 7, 7)                           # E: sala sul (botão)
L.fill(10, 3, 11, 7, 6)                           # a vala sob a ponte
L.fill(5, 3, 9, 7, 7)                             # E: sala norte (escada)
moat(L)

# ---------- A: campina ----------
L.spawn(34, 46, yaw=270)
L.line(34, 48, 34, 54, "nut", every=2)
L.put(33, 52, "zone", "id=nave;w=8;h=4;d=8")
L.entity(33, 52, "rocket", "tilt=40", yaw=130)
L.put(36, 55, "pen", "radius=3")
L.put(32, 47, "creature", "species=penguin;behavior=wander;roam=3")
L.put(36, 49, "creature", "species=penguin;behavior=shy;roam=3")
nuts(L, (32, 55), (37, 45))

# ---------- B: pista dos rolos (gelo + bola de neve na mesma pista) ----------
L.put(34, 43, "checkpoint")
L.put(34, 36, "ice", "size=13x5")                 # colunas 30-42, fileiras 32-36; margem de terra firme em 31 e 37
L.put(32, 33, "snowball", "path=0,-8;r=0.8;speed=2.6")
L.put(36, 39, "snowball", "path=0,8;r=0.8;speed=2.6")
L.line(34, 31, 34, 41, "nut", every=2)
L.line(31, 30, 31, 42, "nut", every=3)
L.line(37, 30, 37, 42, "nut", every=3)
L.put(32, 40, "heart")                            # sobre o gelo, no caminho das bolas

# ---------- C: escada com estalactites ----------
L.put(30, 29, "checkpoint")
L.put(27, 28, "icicle", "h=3.2")
L.put(25, 31, "icicle", "h=3.2")
L.put(23, 28, "icicle", "h=3.2")
L.line(29, 30, 23, 30, "nut", every=2)            # no meio, longe das estalactites
L.put(26, 30, "creature", "species=goat;behavior=jumper;roam=1")

# ---------- D: planalto, gelo + estalactites ----------
L.put(21, 30, "checkpoint")
L.put(16, 31, "ice", "size=11x3")                 # colunas 26-36, fileiras 15-17
for r, c in ((14, 28), (14, 34), (18, 30), (18, 36)):
    L.put(r, c, "icicle", "h=3.2")                # bordas do gelo: escorregar até elas dá respawn
L.line(20, 24, 20, 38, "nut", every=2)
L.put(13, 38, "zone", "id=cume;w=6;h=4;d=6")
L.put(13, 24, "chaser", "look=alien;speed=3;sight=8;leash=11;hp=1")
L.put(20, 22, "checkpoint")
L.put(16, 38, "gear")
L.put(21, 39, "heart")
L.put(15, 24, "crate", "drop=nut;amount=3")
L.put(19, 33, "crate", "drop=nut;amount=3")

# ---------- E: túnel, sala do botão, escada e troncos ----------
L.entity(16, 14.5, "tunnel", "w=6;d=28;h=3;yaw=90", y=7)
L.put(16, 20, "checkpoint")
L.put(15, 16, "chest", "kind=nut;amount=8")
L.put(17, 12, "secret", "id=gelo_cachecol")
L.put(16, 18, "creature", "species=penguin;behavior=wander;roam=2")
L.put(16, 10, "gear")
L.line(16, 12, 16, 17, "nut", every=2)
L.put(18, 5, "heavy", "signal=ponte")             # só a barrigada aperta
L.put(14, 4, "pen", "radius=3")
L.put(13, 6, "creature", "species=goat;behavior=wander;roam=2")
L.put(19, 4, "creature", "species=goat;behavior=shy;roam=2")
L.put(13, 3, "checkpoint")
L.entity(11, 5, "bridge", "signal=ponte;length=3;width=3;yaw=0", y=7)
L.put(8, 4, "checkpoint")
L.entity(8, 5, "ladder", "h=7;yaw=0;look=rope", y=7)
L.entity(6, 5, "deck", "w=6;d=6;rail=true;posts=true", y=14)
L.entity(6, 4, "nut", y=14)
L.entity(6, 7.5, "stumps", "count=5;gap=2.2;rise=0.5;radius=0.8;yaw=90", y=14)
L.entity(6, 14.5, "deck", "w=4;d=4;rail=true;posts=true", y=16)
L.entity(6, 14.5, "gear", y=16)
L.entity(6, 14.5, "checkpoint", y=16)
x0, z0 = L.xz(6, 15.5)
x1, z1 = L.xz(34, 51)
L.entity(6, 15.5, "zipline", f"dx={x1 - x0:g};dy=-16;dz={z1 - z0:g};speed=9", y=16, yaw=110)

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("pista", ("collect:nut", 6, "nut"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("cume", ("zone:cume", 1, "star"))
L.mission("vilao", ("collect:villain", 1, "star"))
L.mission("tunel", ("collect:gear", 1, "gear"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("torre", ("checkpoint:*", 2, "flag"))
L.mission("motor", ("collect:gear", 2, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))
L.save()
