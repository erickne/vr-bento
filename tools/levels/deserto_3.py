"""deserto-3 "Pirâmide do Sol": a fase mais alta do bioma, uma pirâmide de três andares subida em espiral.

Planta (anel que sobe, sentido anti-horário): pátio de areia ao nível do chão (sul), faixa leste com a escada
de 6 degraus, andar do meio (altura 6) dado em volta da pirâmide: lado leste com vento empurrando para os
cactos, lado norte com tenda-túnel e tirolesa, lado oeste com areia movediça e vento, lado sul até a escada
de 8 degraus; cume (altura 14) cortado por um desfiladeiro com botão e ponte, torre com escada de mão e ponte
de corda, e a nave no canto leste. Rode: python3 tools/levels/deserto_3.py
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


L = Level("deserto-3", "Pirâmide do Sol", "desert", 60, 40)

# ---------- chão ----------
L.fill(1, 1, 38, 58, 0)                          # pátio em volta da pirâmide
L.mark(5, 5, 34, 54, ".")                        # vala da encosta entre o pátio e o andar do meio
L.fill(7, 7, 32, 52, 6)                          # andar do meio
L.mark(11, 11, 28, 48, ".")                      # encosta entre o andar do meio e o cume
L.fill(14, 14, 25, 29, 14)                       # cume, lado oeste
L.fill(14, 34, 25, 45, 14)                       # cume, lado leste
L.fill(14, 30, 25, 30, 13); L.fill(14, 33, 25, 33, 13)   # bordas do desfiladeiro (2 células de vala no meio)
climb(L, 25, 58, 22, 53, 1, 6, "c")              # escada 1: do pátio leste ao andar do meio (6 degraus)
climb(L, 31, 24, 24, 27, 7, 14, "r")             # escada 2: do andar do meio ao cume (8 degraus)
skirt(L)
ring(L)

# ---------- 1. pátio sul: chegada e criaturas ----------
L.spawn(36, 4, yaw=90)
L.put(36, 5, "checkpoint")
L.line(36, 6, 36, 14, "nut", every=2)            # missão 1, à vista
L.put(37, 12, "pen", "radius=3")
L.put(36, 9, "creature", "species=turtle;behavior=wander;roam=2")
L.put(37, 15, "creature", "species=hedgehog;behavior=shy;roam=2")
L.put(35, 18, "creature", "species=bunny;behavior=jumper;roam=2")
L.put(35, 8, "cactus"); L.put(38, 7, "cactus")
L.put(2, 2, "secret", "id=deserto_pergaminho")   # no canto do pátio, num desvio longo para o norte
L.line(30, 2, 6, 2, "nut", every=6)
L.put(8, 3, "heart")

# ---------- 2. pátio sul leste: areia movediça com plataforma ----------
L.put(36, 24, "checkpoint")
L.put(36, 33, "quicksand", "size=7x2")
L.entity(37.5, 28, "platform", "dx=10;dy=0;dz=0;seconds=4;wait=1.5;w=3;d=3", y=0)
L.line(35, 30, 35, 36, "nut", every=2)
L.put(38, 40, "sandwind", "dir=1,0;length=8;force=2;on=2;off=2")
L.put(36, 44, "cactus"); L.put(38, 47, "cactus")
L.put(36, 50, "creature", "species=fox;behavior=wander;roam=2")
L.put(35, 52, "gear")

# ---------- 3. faixa leste do pátio até a escada ----------
L.put(33, 57, "checkpoint")
L.line(31, 57, 27, 57, "nut", every=2)
L.line(24, 57, 5, 57, "nut", every=6)

# ---------- 4. andar do meio, lado leste: vento contra cactos ----------
L.put(21, 51, "checkpoint")
L.put(17, 50, "sandwind", "dir=0,1;length=8;force=3;on=2;off=2")
L.put(12, 50, "cactus", "hurt=1"); L.put(12, 51, "cactus", "hurt=1")
L.line(20, 52, 8, 52, "nut", every=2)

# ---------- 5. andar do meio, lado norte: tenda-túnel e tirolesa ----------
L.put(8, 48, "checkpoint")
L.put(8, 46, "zone", "id=oasis;w=6;h=4;d=6")
L.entity(8, 38, "tunnel", "w=6;d=14;h=4;yaw=90")
L.put(8, 38, "chest", "kind=nut;amount=8")
L.put(8, 36, "gear")
L.put(10, 30, "pen", "radius=3")
L.put(9, 33, "creature", "species=fox;behavior=shy;roam=2")
L.put(8, 26, "creature", "species=hedgehog;behavior=wander;roam=2")
L.entity(9, 44, "zipline", f"dx={(22 - 44) * 2};dy=-1;dz=0;speed=7", y=6, yaw=270)
L.put(10, 20, "chaser", "look=hooded;speed=3;sight=7;leash=9")
L.put(8, 14, "heart")

# ---------- 6. andar do meio, lado oeste: areia movediça com vento ----------
L.put(12, 9, "checkpoint")
L.put(20, 8, "quicksand", "size=3x6")
L.put(20, 10, "sandwind", "dir=-1,0;length=8;force=2;on=2;off=2")
L.line(14, 10, 18, 10, "nut", every=2)
L.line(22, 10, 29, 10, "nut", every=2)
L.put(25, 7, "cactus")

# ---------- 7. andar do meio, lado sul até a escada ----------
L.put(30, 10, "checkpoint")
L.put(30, 15, "cactus", "hurt=1"); L.put(32, 18, "cactus", "hurt=1")
L.line(31, 11, 31, 22, "nut", every=2)
L.put(29, 20, "gear")
L.put(31, 26, "checkpoint")

# ---------- 8. cume oeste: botão, patrulha, casa de dois andares ----------
L.put(24, 22, "checkpoint")
L.entity(20, 21, "house", "w=8;d=8;h=3;floors=2;look=ruin;door=s")
L.put(20, 22, "chest", "kind=nut;amount=6")
L.put(15, 18, "plate", "signal=ponte3;radius=1.2")
L.put(18, 26, "patrol", "look=hooded;speed=2.4;sight=6;leash=9;path=-6,0|6,0")
L.line(23, 16, 23, 28, "nut", every=2)
L.put(16, 15, "gear")

# ---------- 9. desfiladeiro: ponte que aparece ----------
L.entity(19, 34, "bridge", "signal=ponte3;length=8;width=3;yaw=270", y=14)
L.put(17, 31, "spring", "height=6"); L.put(22, 31, "spring", "height=6")

# ---------- 10. cume leste: torre, corda e a nave ----------
L.put(19, 36, "checkpoint")
L.put(21, 43, "ladder", "h=6;yaw=0")
L.entity(19, 43, "deck", "w=4;d=4;rail=true;posts=true", y=20)
L.entity(19, 43, "heart", "", y=20)
L.entity(19, 41, "ropebridge", "length=10;width=1.6;yaw=270", y=20)
L.entity(19, 35, "deck", "w=4;d=4;rail=true;posts=true", y=20)
L.entity(19, 35, "gear", "", y=20)
L.put(15, 41, "sandwind", "dir=0,-1;length=6;force=2;on=2;off=2")
L.put(16, 44, "cactus", "hurt=1")
L.put(24, 41, "zone", "id=nave;w=8;h=4;d=8")
L.entity(24, 41, "rocket", "tilt=40", yaw=-50)
L.line(24, 36, 24, 38, "nut", every=1)

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("tartaruga", ("deliver:turtle", 1, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("pecas", ("collect:gear", 1, "gear"))
L.mission("oasis", ("zone:oasis", 1, "star"))
L.mission("tenda", ("collect:nut", 8, "nut"))
L.mission("botao", ("signal:ponte3", 1, "jump"))
L.mission("bolha", ("bubble:bunny", 1, "bubble"))
L.mission("torre", ("collect:gear", 1, "gear"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("cume", ("checkpoint:*", 2, "flag"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))

L.save()
