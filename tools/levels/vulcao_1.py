"""vulcao-1 "Cratera Acordada": apresenta lava, gêiser e pedra que cai, cada um sozinho e com volta segura ao lado.

Trechos, em ordem: campina de cinzas (nave) -> planície com poças de lava e um gêiser -> subida de 12 degraus ->
cume com túnel (baú, engrenagem, item escondido) -> poço de lava com pedras que caem (e caminho largo ao lado) ->
botão pesado que faz aparecer a ponte sobre a lava -> mirante e tirolesa de volta à campina.
Rode: python3 tools/levels/vulcao_1.py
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


L = Level("vulcao-1", "Cratera Acordada", "volcano", 60, 40)

# ---------- chão ----------
L.fill(30, 2, 38, 17, 0)                       # campina de cinzas (nave)
L.fill(28, 18, 38, 46, 0)                      # planície das poças
L.fill(28, 36, 31, 40, 2)                      # prateleira do gêiser (só se chega pelo jato)
L.fill(28, 36, 31, 40, 2)
L.stairs(27, 42, 16, 47, 1, 12, along="r")     # subida: 12 degraus, um por fileira
L.fill(23, 48, 25, 50, 4)                      # prateleira de desvio (coração)
L.fill(7, 14, 15, 52, 12)                      # cume e saliência oeste
L.fill(1, 14, 6, 24, 12)                       # mirante (norte) e o vão da ponte
skirt(L)
L.mark(0, 0, 0, 59, "."); L.mark(39, 0, 39, 59, "."); L.mark(0, 0, 39, 0, "."); L.mark(0, 59, 39, 59, ".")

# ---------- trecho 1: campina de cinzas ----------
L.spawn(35, 4, yaw=90)
L.line(34, 7, 34, 11, "nut", every=2)         # missão 1, à vista
L.put(32, 4, "nut")
L.put(33, 14, "zone", "id=nave;w=6;h=4;d=6")
L.put(31, 16, "rocket", "tilt=60")
L.put(35, 9, "pen", "radius=3")
L.put(36, 6, "creature", "species=mole;behavior=wander;roam=2")
L.put(32, 10, "creature", "species=mole;behavior=shy;roam=2")
L.put(37, 13, "nut")

# ---------- trecho 2: planície das poças (lava sozinha, gêiser sozinho) ----------
L.put(34, 19, "checkpoint")
L.put(29, 25, "lava", "size=9x3")              # poça ao norte: o caminho largo é o resto da planície
L.put(37, 28, "lava", "size=5x3")              # poça ao sul
L.line(34, 22, 34, 32, "nut", every=2)
L.put(33, 24, "creature", "species=bat;behavior=wander;roam=2")
L.put(34, 36, "checkpoint")
L.put(33, 38, "geyser", "height=7;period=5;on=1.5")    # avisa com tremor antes
L.put(30, 38, "heart")                         # na prateleira: só o jato leva até lá
L.put(35, 41, "gear")
L.put(30, 44, "nut")

# ---------- trecho 3: subida ----------
L.put(29, 45, "checkpoint")
L.line(26, 44, 18, 44, "nut", every=2)
L.put(24, 49, "heart")                         # desvio na prateleira
L.put(22, 45, "checkpoint")

# ---------- trecho 4: cume, túnel com tesouro ----------
L.put(14, 45, "checkpoint")
L.entity(10, 47, "tunnel", "w=6;d=10;h=3;yaw=90")
L.put(10, 44, "chest", "kind=nut;amount=8")
L.put(10, 47, "gear")
L.put(9, 50, "secret", "id=vulcao_capacete")
L.line(14, 36, 14, 42, "nut", every=2)

# ---------- trecho 5: poço de lava com pedras que caem (caminho largo ao sul) ----------
L.put(13, 33, "checkpoint")
L.put(9, 29, "lava", "size=7x5")
for c in (32, 30, 28, 26):
    L.entity(9, c, "crumble", "w=2.5;d=2.5;delay=2;respawn=3", y=12)
    L.entity(9, c, "nut", "", y=13)
L.line(13, 31, 13, 26, "nut", every=2)
L.put(11, 25, "heart")                         # na margem oeste do poço

# ---------- trecho 6: botão pesado e ponte sobre a lava ----------
L.put(13, 22, "checkpoint")
L.put(11, 18, "heavy", "signal=ponte")
L.put(13, 20, "pen", "radius=3")
L.put(10, 16, "creature", "species=frog;behavior=jumper;roam=2")
L.put(14, 18, "creature", "species=frog;behavior=wander;roam=2")
L.put(5, 19, "lava", "size=11x3")
L.entity(7, 19, "bridge", "signal=ponte;length=8;width=3;yaw=0", y=12)
L.line(8, 22, 8, 17, "nut", every=1)

# ---------- trecho 7: mirante e tirolesa ----------
L.put(2, 19, "checkpoint")
L.put(2, 22, "gear")
L.line(3, 15, 1, 15, "nut")
x0, z0 = L.xz(2, 17)
x1, z1 = L.xz(32, 9)
L.entity(2, 17, "zipline", f"dx={x1 - x0:g};dy=-11;dz={z1 - z0:g};speed=8", y=12, yaw=200)

# ---------- missões ----------
L.mission("cinzas", ("collect:nut", 3, "nut"))
L.mission("toupeiras", ("deliver:mole", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("pedra-quente", ("collect:gear", 1, "gear"))
L.mission("subida", ("checkpoint:*", 5, "flag"))
L.mission("tesouro", ("collect:gear", 1, "gear"))
L.mission("ras", ("deliver:frog", 2, "paw"))
L.mission("brasas", ("collect:nut", 12, "nut"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("mirante", ("collect:gear", 1, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))

L.save()
