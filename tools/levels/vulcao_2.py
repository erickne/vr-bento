"""vulcao-2 "Rio de Fogo": subida por pedras que caem, forja em ruínas, plataforma sobre a lava, tirolesa, vilão e ponte de botão.

Trechos, em ordem: base da nave (sudoeste) -> escada de pedras que sobem sobre a lava -> forja (casa em ruína com baú, bichos e cercado)
-> plataforma que anda sobre o rio de lava -> mirante e tirolesa para a planície leste -> planície com vilão, gêiseres, túnel,
torre e mola -> botão pesado que levanta a ponte de volta à nave.
Todo chão de jogo fica acima do 'vale' (altura 0) para ninguém contornar a lava por baixo.
Rode: python3 tools/levels/vulcao_2.py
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


L = Level("vulcao-2", "Rio de Fogo", "volcano", 60, 40)

# ---------- chão ----------
L.fill(31, 3, 37, 21, 3)                       # base da nave + vão da ponte (colunas 17-21)
L.fill(20, 3, 30, 11, 3)                       # poço de lava sob as pedras
L.fill(5, 3, 19, 19, 5)                        # forja (2 degraus acima do poço)
L.stairs(5, 20, 13, 27, 5, 12, along="c")      # escadaria larga: 8 degraus
L.fill(5, 28, 13, 40, 12)                      # crista: vão da plataforma e mirante
L.fill(20, 22, 37, 49, 3)                      # planície leste
L.stairs(23, 50, 25, 58, 3, 11, along="c")     # torre: 8 degraus
L.fill(33, 45, 37, 49, 7)                      # saliência das molas
skirt(L)
L.mark(0, 0, 0, 59, "."); L.mark(39, 0, 39, 59, "."); L.mark(0, 0, 39, 0, "."); L.mark(0, 59, 39, 59, ".")

# ---------- trecho 1: base da nave ----------
L.spawn(34, 5, yaw=0)
L.line(35, 6, 35, 10, "nut", every=2)          # missão 1, à vista
L.put(34, 12, "zone", "id=nave;w=6;h=4;d=6")
L.put(32, 14, "rocket", "tilt=60")
L.put(32, 7, "checkpoint")
L.put(36, 15, "nut")

# ---------- trecho 2: pedras que caem sobre a lava ----------
L.put(25, 7, "lava", "size=9x11")
for i, row in enumerate((30, 28, 26, 24, 22, 20)):
    L.entity(row, 7, "crumble", "w=3;d=3;delay=2.5;respawn=3", y=4 if i < 3 else 5)
    if i % 2 == 1:
        L.entity(row, 7, "nut", "", y=(4 if i < 3 else 5) + 1)

# ---------- trecho 3: a forja (casa em ruína) ----------
L.put(18, 7, "checkpoint")
L.entity(10, 9, "house", "w=6;d=6;h=3;look=ruin;door=s")
L.put(10, 8, "gear")
L.put(9, 10, "chest", "kind=nut;amount=8")
L.put(11, 10, "heart")
L.put(8, 15, "pen", "radius=3")
L.put(15, 12, "creature", "species=bat;behavior=wander;roam=2")
L.put(7, 13, "creature", "species=bat;behavior=shy;roam=2")
L.line(17, 10, 17, 16, "nut", every=2)

# ---------- trecho 4: escadaria e rio de lava com plataforma ----------
L.put(9, 19, "checkpoint")
L.put(9, 31, "lava", "size=5x9")
L.entity(9, 28, "platform", "dx=12;dy=0;dz=0;seconds=5;wait=2;w=3;d=3", y=12)
L.put(12, 28, "checkpoint")
L.line(7, 36, 7, 40, "nut", every=2)

# ---------- trecho 5: mirante e tirolesa ----------
L.put(9, 36, "checkpoint")
L.put(12, 36, "creature", "species=frog;behavior=jumper;roam=2")
x0, z0 = L.xz(8, 38)
x1, z1 = L.xz(26, 40)
L.entity(8, 38, "zipline", f"dx={x1 - x0:g};dy=-9;dz={z1 - z0:g};speed=8", y=12, yaw=180)

# ---------- trecho 6: planície leste ----------
L.put(26, 38, "checkpoint")
L.put(27, 41, "chaser", "look=hooded;speed=3.2;sight=9;leash=14;hp=1")
L.put(25, 30, "geyser", "height=6;period=5;on=1.5")
L.put(25, 33, "lava", "size=3x3")
L.put(24, 31, "heart")
L.put(29, 28, "creature", "species=mole;behavior=wander;roam=3")
L.put(33, 36, "creature", "species=mole;behavior=shy;roam=3")
L.put(31, 33, "pen", "radius=3")
L.line(23, 36, 23, 46, "nut", every=2)
L.entity(29, 26, "tunnel", "w=6;d=10;h=3;yaw=90")
L.put(29, 24, "chest", "kind=nut;amount=8")
L.put(28, 28, "nut")
L.put(30, 27, "gear")
# mola + saliência
L.put(35, 43, "spring", "height=6")
L.put(31, 47, "spring", "height=6")
L.put(35, 47, "secret", "id=vulcao_botas")
L.put(34, 48, "heart")
# torre
L.put(24, 49, "checkpoint")
L.put(24, 58, "gear")
L.put(25, 56, "nut")

# ---------- trecho 7: botão pesado e ponte de volta ----------
L.put(34, 29, "checkpoint")
L.put(36, 26, "heavy", "signal=ponte")
L.put(35, 24, "checkpoint")
L.put(34, 25, "nut")
L.put(34, 20, "lava", "size=5x7")
L.entity(34, 22, "bridge", "signal=ponte;length=12;width=3;yaw=270", y=3)

# ---------- missões ----------
L.mission("cinzas", ("collect:nut", 3, "nut"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("forja", ("collect:gear", 1, "gear"))
L.mission("morcegos", ("deliver:bat", 2, "paw"))
L.mission("brasas", ("collect:nut", 14, "nut"))
L.mission("caminho", ("checkpoint:*", 5, "flag"))
L.mission("vilao", ("collect:villain", 1, "villain"))
L.mission("tunel", ("collect:gear", 1, "gear"))
L.mission("toupeiras", ("deliver:mole", 2, "paw"))
L.mission("torre", ("collect:gear", 1, "gear"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("nave", ("zone:nave", 1, "star"))

L.save()
