"""nuvens-2 "Três Andares de Vento": zigue-zague de andares. Rode: python3 tools/levels/nuvens_2.py

Planta (norte em cima): a nave fica no leste do andar de baixo (2). Vai para o oeste, quica numa mola até o andar do meio (8):
casa em ruínas com baú e guarda, elevador de nuvem que o botão liga, pássaros. No leste, 9 degraus levam ao andar de cima (17):
ponte de corda sobre um poço de molas (cair ali só quica de volta), vilão alado e a tirolesa comprida de volta para a nave.
O chão de nuvem baixo cobre o resto do mapa; as ilhas altas têm encosta de 2 em 2 degraus (a criança não sobe).
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

D = "0123456789abcdefghijklmnopqrstuvwxyz"


def sea(L, base=0, cut=8):
    """Enche o resto do mapa com chão de nuvem baixo e põe encosta de 2 em 2 degraus ao pé de cada ilha alta.
    A borda e os cantos cortados continuam vazios: lá é céu."""
    def sky(r, c):
        n, m = L.rows - 1, L.cols - 1
        return (r in (0, n) or c in (0, m) or r + c < cut or r + (m - c) < cut
                or (n - r) + c < cut or (n - r) + (m - c) < cut)
    free = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.h[r][c] == "." and not sky(r, c)]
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


L = Level("nuvens-2", "Três Andares de Vento", "clouds", 60, 40)

# ---------- chão ----------
L.fill(31, 8, 37, 50, 2)                       # andar de baixo
L.fill(35, 14, 36, 15, 4)                      # pedestal do coração (só o pula-nuvem sobe)
L.fill(19, 8, 27, 51, 8)                       # andar do meio
L.fill(30, 10, 30, 11, 2)                      # chão antes do degrau da mola
L.fill(29, 10, 29, 11, 3)                      # degrau da mola (sobe até o andar do meio)
L.stairs(18, 48, 10, 51, 9, 17, along="r")     # nove degraus até o andar de cima
L.fill(4, 35, 9, 54, 17)                       # andar de cima, leste
L.fill(4, 6, 9, 27, 17)                        # andar de cima, oeste
L.fill(4, 28, 9, 34, 14)                       # poço de molas entre os dois
sea(L)

# ---------- andar de baixo: a nave e o pula-pula ----------
L.spawn(34, 46, yaw=270)
L.line(35, 40, 35, 46, "nut", every=2)         # 4 porcas à vista
L.put(33, 47, "zone", "id=nave;w=8;h=4;d=8")
L.entity(33, 47, "rocket", "tilt=40", yaw=30)
L.put(34, 38, "checkpoint")
L.put(34, 34, "pen", "radius=3")
L.put(32, 41, "creature", "species=goat;behavior=wander;roam=3")
L.put(36, 36, "creature", "species=goat;behavior=shy;roam=3")
L.put(33, 30, "creature", "species=goat;behavior=jumper;roam=2")
L.line(34, 22, 34, 30, "nut", every=2)
L.put(34, 20, "checkpoint")
L.put(35, 12, "cloudbounce", "height=4.5")     # sobe para o pedestal do coração
L.put(35, 14, "heart")
L.put(32, 10, "checkpoint")
L.put(29, 10, "spring", "height=7")            # leva ao andar do meio

# ---------- andar do meio ----------
L.put(25, 12, "checkpoint")
L.line(26, 14, 26, 22, "nut", every=2)
L.entity(22, 20, "house", "w=6;d=6;h=3;floors=2;look=ruin;door=s")
L.put(22, 19, "chest", "kind=nut;amount=8")
L.put(22, 21, "secret", "id=nuvens_asas")
L.put(25, 24, "patrol", "look=hooded;speed=2.4;sight=6;leash=10;path=-16,0")
L.put(24, 30, "checkpoint")
L.put(21, 30, "plate", "signal=elevador;radius=1.2")
L.entity(20, 34, "drift", "path=0,8,0;seconds=5;wait=2;w=3;d=3;signal=elevador", y=8)
L.entity(20, 36, "deck", "w=6;d=4;rail=true;look=stone", y=16)
L.entity(20, 36, "gear", y=16)
L.put(21, 25, "creature", "species=bird;behavior=wander;roam=3")
L.put(25, 38, "creature", "species=bird;behavior=shy;roam=3")
L.put(22, 44, "creature", "species=bird;behavior=jumper;roam=2")
L.put(24, 42, "pen", "radius=3")
L.put(24, 46, "updraft", "height=8;radius=1.5")                 # vento até o coração
L.entity(23, 48, "deck", "w=4;d=4;rail=true;look=stone", y=15.5)
L.entity(23, 48, "heart", y=15.5)
L.put(20, 49, "checkpoint")

# ---------- andar de cima ----------
L.put(8, 49, "checkpoint")
L.put(6, 50, "zone", "id=cume;w=6;h=4;d=6")
L.line(5, 38, 5, 52, "nut", every=2)
L.put(6, 31, "heart")                                          # no fundo do poço
for r, c in ((5, 30), (8, 30), (5, 32), (8, 32)):
    L.put(r, c, "spring", "height=6")                           # cair no poço só quica de volta
L.entity(6, 35, "ropebridge", "length=15;width=1.6;yaw=270;gaps=4,9", y=17)
L.put(7, 26, "checkpoint")
L.put(6, 12, "chaser", "look=alien;speed=3;sight=9;leash=14")
L.put(5, 8, "gear")
L.line(8, 14, 8, 24, "nut", every=2)
L.entity(8, 10, "zipline", "dx=70;dy=-15;dz=-54;speed=9", y=17)  # volta voando para a nave

# ---------- missões ----------
L.mission("trilha", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("casa", ("collect:nut", 8, "nut"))
L.mission("elevador", ("signal:elevador", 1, "jump"))
L.mission("engrenagem", ("collect:gear", 1, "gear"))
L.mission("passaros", ("deliver:bird", 2, "paw"))
L.mission("cume", ("zone:cume", 1, "star"))
L.mission("vilao", ("collect:villain", 1, "villain"))
L.mission("alto", ("collect:nut", 6, "nut"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

L.save()
