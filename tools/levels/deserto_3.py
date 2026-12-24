"""deserto-3 "Pirâmide do Sol": a fase mais difícil do bioma, uma pirâmide subida em ESPIRAL.

Forma: pátio de areia ao nível do chão (sul e leste), escada de 6 degraus no leste, andar do meio (altura 6) dado
em volta da pirâmide no sentido anti-horário (leste com vento contra cactos, norte com a tenda-túnel, oeste com
areia movediça, vento e o perseguidor), escada de 8 degraus até o cume (altura 14), cortado por um desfiladeiro com
botão e ponte; torre de escada de mão e ponte de corda, bichos e a nave no lado leste do cume.
Rode: python3 tools/levels/deserto_3.py

Cartão 64A (tudo opcional, no pátio de fora): a oeste a pirâmide pequena de verdade (corredor com tochas, câmara,
sala escondida e clima de tumba), com baú dentro e coração no templo do alto; a leste o poço de areia funda com
troncos e pedras que caem até a mochila a jato; bola gigante rolando no pátio sul, javali de lata, caranguejo,
torre de cocos e pássaro-drone.
"""
import math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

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


def climb(L, r0, c0, r1, c1, start, end, along):
    """Escada que sobe entre dois andares; o que fica ao lado dela e é bem mais baixo vira encosta, sem degrau alto vizinho."""
    L.stairs(r0, c0, r1, c1, start, end, along)
    n = (abs(c1 - c0) if along == "c" else abs(r1 - r0)) + 1
    for i in range(2, n):
        if along == "c":
            c = c0 + i * (1 if c1 >= c0 else -1)
            sides = ((min(r0, r1) - 1, c, r0 if r0 <= r1 else r1, c), (max(r0, r1) + 1, c, max(r0, r1), c))
        else:
            r = r0 + i * (1 if r1 >= r0 else -1)
            sides = ((r, min(c0, c1) - 1, r, min(c0, c1)), (r, max(c0, c1) + 1, r, max(c0, c1)))
        for sr, sc, tr, tc in sides:
            if L.height(tr, tc) - L.height(sr, sc) >= 3:
                L.mark(sr, sc, sr, sc, ".")


from fases_b import finish, tower_over, pool
L = Level("deserto-3", "Pirâmide do Sol", "desert", 60, 30)

# ---------- chão ----------
L.fill(3, 14, 22, 45, 6)                         # andar do meio (o pátio é o que sobra em volta, ao nível do chão)
L.mark(6, 21, 19, 40, ".")                       # encosta entre o andar do meio e o cume
L.fill(9, 24, 16, 37, 14)                        # cume
L.mark(9, 30, 16, 31, ".")                       # desfiladeiro (2 células de vala no meio do cume)
climb(L, 11, 17, 14, 24, 7, 14, "c")             # escada 2: do andar do meio ao cume (8 degraus)
climb(L, 14, 46, 17, 51, 6, 1, "c")              # escada 1: do pátio leste ao andar do meio (6 degraus)
skirt(L)
ring(L)

# ---------- 1. pátio sul e leste: chegada, cactos e a escada ----------
L.spawn(26, 30, yaw=90)
L.line(26, 32, 26, 38, "nut", every=2)           # missão 1, à vista
L.put(24, 31, "checkpoint")
L.put(24, 34, "creature", "species=turtle;behavior=wander;roam=2")
L.put(26, 44, "pen", "radius=3")
for r, c in ((22, 40), (25, 41), (20, 46), (23, 50), (19, 54)):
    L.put(r, c, "cactus")
L.put(21, 52, "cactus", "hurt=1"); L.put(20, 53, "cactus", "hurt=1")
L.put(22, 44, "sandwind", "dir=1,0;length=8;force=2;on=2;off=2")
L.put(18, 55, "gear")
L.put(6, 4, "secret", "id=deserto_capa")   # no canto do pátio, num desvio longo para o noroeste
L.line(24, 3, 12, 3, "nut", every=6)

# ---------- 2. andar do meio, lado leste e norte: vento contra cactos, tenda-túnel ----------
L.put(12, 44, "checkpoint")
L.put(9, 43, "sandwind", "dir=0,1;length=8;force=3;on=2;off=2")
L.put(5, 43, "cactus", "hurt=1"); L.put(5, 44, "cactus", "hurt=1")
L.line(11, 45, 5, 45, "nut", every=2)
L.put(4, 38, "zone", "id=oasis;w=6;h=4;d=6")
L.entity(4, 30, "tunnel", "w=6;d=14;h=4;yaw=90")
L.put(4, 30, "chest", "kind=nut;amount=8")
L.put(4, 28, "gear")
L.line(4, 24, 4, 20, "nut", every=2)

# ---------- 3. andar do meio, lado oeste: areia movediça, vento e o perseguidor ----------
L.put(6, 18, "checkpoint")
L.put(9, 16, "quicksand", "size=3x3")
L.put(9, 20, "sandwind", "dir=-1,0;length=8;force=2.5;on=2;off=2")
L.put(7, 16, "chaser", "look=hooded;speed=3;sight=7;leash=9")
L.put(8, 14, "heart")
L.line(6, 20, 10, 20, "nut", every=2)

# ---------- 4. cume oeste: escada, botão, vigia e ponte que aparece ----------
L.put(12, 16, "checkpoint")
L.put(12, 26, "plate", "signal=ponte3;radius=1.2")
L.put(13, 28, "patrol", "look=hooded;speed=2.4;sight=6;leash=9;path=0,6|0,-6")
L.put(9, 25, "cactus", "hurt=1"); L.put(16, 28, "cactus", "hurt=1")
L.put(15, 26, "gear")
L.entity(12, 32, "bridge", "signal=ponte3;length=8;width=3;yaw=270", y=14)
L.put(10, 30, "spring", "height=6"); L.put(15, 31, "spring", "height=6")   # saída do desfiladeiro, se cair

# ---------- 5. cume leste: bichos, torre de corda e a nave ----------
L.put(12, 34, "checkpoint")
L.put(11, 35, "zone", "id=nave;w=8;h=4;d=8")
L.entity(11, 35, "rocket", "tilt=40", yaw=-50)
L.put(16, 33, "pen", "radius=3")
L.put(10, 33, "creature", "species=fox;behavior=wander;roam=2")
L.put(15, 34, "creature", "species=hedgehog;behavior=shy;roam=2")
L.put(9, 36, "creature", "species=bunny;behavior=jumper;roam=2")
L.put(16, 36, "ladder", "h=6;yaw=0")
L.entity(14, 36, "deck", "w=4;d=4;rail=true;posts=true", y=20)
L.entity(14, 36, "heart", "", y=20)
L.entity(14, 34, "ropebridge", "length=10;width=1.6;yaw=270", y=20)
L.entity(14, 28, "deck", "w=4;d=4;rail=true;posts=true", y=20)
L.entity(14, 28, "gear", "", y=20)
L.put(13, 33, "sandwind", "dir=0,1;length=6;force=2;on=2;off=2")
L.put(10, 37, "cactus", "hurt=1")

# ---------- cartão 64A: pirâmide pequena (pátio oeste, opcional) ----------
L.put(20, 6, "checkpoint")
L.entity(12, 6, "pyramid", "size=small", y=0)
L.entity(12, 6, "chest", "kind=nut;amount=10", y=0)
L.entity(12, 6, "heart", y=3 * 3.5)
L.put(19, 2, "charger", "color=C89A50")
L.put(3, 9, "roller")

# ---------- cartão 64A: poço de areia funda (pátio leste, opcional) ----------
L.put(12, 56, "checkpoint")
tower_over(L, 12, 53, 0, 0.0, "itempickup", "id=jetpack", n=4, crumbles=2, kind="sand")
pool(L, 8, 53, 5, 7, "sand")
L.put(3, 57, "tower", "every=4;range=10")
L.put(10, 49, "crab")
L.entity(6, 50, "bomber", "every=4", y=0)

# ---------- cartão 64A: pátio sul ----------
L.entity(27, 3, "boulder", "length=24;r=1.1;speed=4.5;period=8;hide=6,13,19", y=0, yaw=90)
L.put(25, 47, "hopper", "color=D8B060")

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("tartaruga", ("deliver:turtle", 1, "paw"))
L.mission("oasis", ("zone:oasis", 1, "star"))
L.mission("tenda", ("collect:nut", 8, "nut"))
L.mission("botao", ("signal:ponte3", 1, "jump"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))

finish(L)
