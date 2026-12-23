"""vulcao-3 "Boca do Vulcão": a mais alta. Lago de lava com pedras que caem e gêiser, escadaria de 12 degraus, casa em ruína,
botão pesado e ponte, corredor de lava com gêiseres e vilão, escada de mão até o deck do cume, onde a nave decola.

Trechos, em ordem: base e bichos (sudoeste) -> lago de lava (lava + crumble + geyser juntos) -> subida leste -> casa em ruína
com patrulha -> botão e ponte sobre a lava -> corredor de lava e gêiseres com perseguidor -> escada de mão e deck do cume.
Rode: python3 tools/levels/vulcao_3.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level


def skirt(L, base=0):
    """Preenche o que sobrou (buraco) com encostas de 2 em 2 degraus: parede para a criança, sem buraco largo."""
    D = "0123456789abcdefghijklmnopqrstuvwxyz"
    free = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.h[r][c] == "."]
    for r, c in free: L.h[r][c] = D[base]
    changed = True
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


L = Level("vulcao-3", "Boca do Vulcão", "volcano", 60, 40)

# ---------- chão ----------
L.fill(31, 3, 37, 56, 3)                       # faixa sul: base, lago de lava, pé da subida
L.fill(32, 38, 36, 41, 5)                      # prateleira do gêiser (2 degraus acima: só o jato leva)
L.stairs(30, 50, 19, 55, 3, 14, along="r")     # subida: 12 degraus, um por fileira
L.fill(12, 10, 18, 56, 14)                     # corredor alto (ponte no meio) e saliência leste
skirt(L)
L.mark(0, 0, 0, 59, "."); L.mark(39, 0, 39, 59, "."); L.mark(0, 0, 39, 0, "."); L.mark(0, 59, 39, 59, ".")

# ---------- trecho 1: base e bichos ----------
L.spawn(34, 5, yaw=90)
L.line(34, 8, 34, 14, "nut", every=2)          # missão 1, à vista
L.put(32, 5, "checkpoint")
L.put(35, 11, "pen", "radius=3")
L.put(33, 9, "creature", "species=mole;behavior=wander;roam=2")
L.put(36, 15, "creature", "species=mole;behavior=shy;roam=2")
L.put(32, 17, "creature", "species=bat;behavior=wander;roam=2")
L.put(36, 19, "creature", "species=frog;behavior=jumper;roam=2")
L.put(33, 20, "checkpoint")
L.put(34, 21, "gear")

# ---------- trecho 2: lago de lava (lava + pedras que caem + gêiser) ----------
L.put(34, 29, "lava", "size=11x7")
for c in (24, 26, 28, 30, 32, 34):
    L.entity(34, c, "crumble", "w=2.5;d=2.5;delay=1.5;respawn=3", y=3)
    if c % 4 == 0:
        L.entity(34, c, "nut", "", y=4)
L.put(33, 36, "geyser", "height=6;period=4;on=1.4")
L.put(34, 39, "heart")                         # na prateleira
L.put(35, 40, "secret", "id=vulcao_coroa")
L.put(36, 36, "checkpoint")
L.line(36, 42, 36, 48, "nut", every=2)

# ---------- trecho 3: subida leste ----------
L.put(32, 51, "checkpoint")
L.line(29, 52, 21, 52, "nut", every=2)
L.put(25, 54, "checkpoint")
L.put(20, 54, "heart")                         # desvio no fim da escadaria

# ---------- trecho 4: casa em ruína com patrulha ----------
L.put(18, 52, "checkpoint")
L.entity(15, 52, "house", "w=6;d=6;h=3;floors=2;look=ruin;door=s")
L.put(15, 51, "gear")
L.put(14, 53, "chest", "kind=nut;amount=8")
L.put(13, 55, "nut")
L.put(17, 47, "patrol", "look=alien;speed=2.6;sight=7;leash=10;path=0,8|0,-8")

# ---------- trecho 5: botão pesado e ponte sobre a lava ----------
L.put(17, 46, "checkpoint")
L.put(16, 45, "heavy", "signal=ponte")
L.put(15, 40, "lava", "size=5x7")
L.entity(15, 43, "bridge", "signal=ponte;length=12;width=3;yaw=270", y=14)
L.line(13, 44, 13, 47, "nut")

# ---------- trecho 6: corredor de lava e gêiseres, com perseguidor ----------
L.put(15, 36, "checkpoint")
L.put(15, 29, "lava", "size=5x3")
L.put(13, 27, "geyser", "height=6;period=4;on=1.4")
L.put(17, 31, "geyser", "height=6;period=4;on=1.4;offset=2")
L.line(12, 31, 12, 36, "nut", every=2)
L.put(16, 22, "chaser", "look=rival;speed=3.4;sight=9;leash=13;hp=1")
L.put(13, 19, "heart")
L.put(16, 17, "chest", "kind=nut;amount=8")
L.put(15, 13, "checkpoint")
L.line(18, 16, 18, 22, "nut", every=2)

# ---------- trecho 7: escada de mão e deck do cume ----------
L.entity(15, 10, "ladder", "h=6;yaw=270;look=ladder")
L.entity(15, 7, "deck", "w=6;d=6;rail=true;posts=true", y=20)
L.entity(15, 7, "gear", "", y=20)
L.entity(15, 6, "zone", "id=nave;w=5;h=4;d=5", y=20)
L.entity(14, 5.5, "rocket", "launch=true", y=20)
L.entity(16, 8, "nut", "amount=2", y=20)

# ---------- missões ----------
L.mission("cinzas", ("collect:nut", 3, "nut"))
L.mission("toupeiras", ("deliver:mole", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("brasa", ("collect:gear", 1, "gear"))
L.mission("pedras", ("collect:nut", 14, "nut"))
L.mission("subida", ("checkpoint:*", 7, "flag"))
L.mission("patrulha", ("collect:villain", 1, "villain"))
L.mission("ruina", ("collect:gear", 1, "gear"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("cume", ("collect:gear", 1, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))

L.save()
