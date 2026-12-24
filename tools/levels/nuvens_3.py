"""nuvens-3 "Castelo no Céu": a fase mais alta. Rode: python3 tools/levels/nuvens_3.py

Planta (norte em cima): a nave fica no noroeste. Dois pula-nuvens levam à Ilha dos Ecos (túnel com baú, cabras). Volta-se ao norte,
quica para a passarela de pedras soltas (fendas de 1 célula no céu: cair volta ao último ponto seguro) e chega à base da torre, no nordeste
(casa com baú e item escondido, guarda, pássaros). Nove degraus levam à arena (vilão alado, botão). Dali o vento, a nuvem que sobe e a
rede de corda levam ao cume (31 m). Do cume, uma tirolesa comprida volta para a nave.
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


L = Level("nuvens-3", "Castelo no Céu", "clouds", 60, 40)

# ---------- chão ----------
L.fill(2, 8, 12, 19, 2)                        # campina da nave
L.fill(14, 18, 15, 21, 4)                      # degrau de nuvem 1 (pula-nuvem)
L.fill(17, 14, 24, 30, 8)                      # Ilha dos Ecos (pula-nuvem)
L.fill(1, 21, 3, 50, 4)                        # passarela de pedras soltas, junto da borda do céu
for c in (27, 32, 37):
    L.mark(1, c, 3, c, ".")                    # fendas de 1 célula: pular, ou cair e voltar ao ponto seguro
L.fill(4, 40, 12, 54, 4)                       # base da torre
L.stairs(13, 46, 20, 49, 5, 12, along="r")     # oito degraus até a arena
L.fill(21, 38, 27, 52, 12)                     # arena
sea(L)
for c in (27, 32, 37):                        # as fendas viram degraus baixos de 1 em 1 (o chão de nuvem é macio)
    for r in (1, 2, 3):
        L.h[r][c] = "3"
    L.h[4][c] = "1"

# ---------- campina da nave ----------
L.spawn(7, 10, yaw=90)
L.line(7, 12, 7, 18, "nut", every=2)           # 4 porcas à vista
L.put(9, 15, "zone", "id=nave;w=8;h=4;d=8")
L.entity(9, 15, "rocket", "tilt=40", yaw=-30)
L.put(4, 12, "pen", "radius=3")
L.put(5, 15, "creature", "species=bunny;behavior=wander;roam=3")
L.put(10, 17, "creature", "species=bunny;behavior=shy;roam=3")
L.put(8, 12, "creature", "species=bunny;behavior=jumper;roam=2")
L.put(6, 18, "checkpoint")
L.put(12, 19, "cloudbounce", "height=4.5")     # sobe para o degrau de nuvem
L.put(2, 19, "cloudbounce", "height=4.5")      # sobe para a passarela

# ---------- Ilha dos Ecos ----------
L.put(15, 19, "cloudbounce", "height=4.5")     # do degrau para a ilha
L.put(14, 20, "checkpoint")
L.put(18, 17, "checkpoint")
L.entity(21, 22, "tunnel", "w=4;d=8;h=3;yaw=90")
L.put(21, 20, "chest", "kind=nut;amount=8")
L.put(21, 22, "gear")
L.put(21, 24, "heart")
L.put(19, 26, "pen", "radius=3")
L.put(20, 18, "creature", "species=goat;behavior=wander;roam=3")
L.put(23, 27, "creature", "species=goat;behavior=shy;roam=3")
L.put(18, 22, "creature", "species=goat;behavior=jumper;roam=2")
L.line(23, 15, 23, 23, "nut", every=2)

# ---------- passarela de pedras soltas ----------
L.put(3, 24, "checkpoint")
L.put(3, 30, "checkpoint")
L.put(3, 35, "checkpoint")
L.line(2, 22, 2, 26, "nut", every=2)
L.line(2, 28, 2, 31, "nut", every=3)
L.line(2, 33, 2, 36, "nut", every=3)
L.line(2, 38, 2, 44, "nut", every=3)

# ---------- base da torre ----------
L.put(5, 41, "checkpoint")
L.put(7, 42, "zone", "id=torre;w=4;h=4;d=4")
L.entity(7, 49, "house", "w=6;d=6;h=3;floors=2;look=cabin;door=s")
L.put(7, 48, "chest", "kind=nut;amount=8")
L.put(7, 50, "secret", "id=nuvens_arcoiris")
L.put(10, 44, "patrol", "look=hooded;speed=2.4;sight=6;leash=10;path=12,0")
L.put(11, 42, "pen", "radius=3")
L.put(6, 45, "creature", "species=bird;behavior=wander;roam=3")
L.put(11, 52, "creature", "species=bird;behavior=shy;roam=3")
L.put(9, 53, "creature", "species=bird;behavior=jumper;roam=2")
L.line(11, 44, 11, 50, "nut", every=3)
L.put(12, 47, "checkpoint")

# ---------- arena ----------
L.put(21, 45, "checkpoint")
L.put(24, 46, "chaser", "look=alien;speed=3.2;sight=10;leash=16")
L.put(22, 51, "gear")
L.line(26, 40, 26, 50, "nut", every=2)
L.put(24, 39, "cloudbounce", "height=4.5")     # pula-nuvem solto na arena: leva ao coração
L.entity(22, 40, "heart", y=14)
L.put(25, 41, "updraft", "height=8;radius=1.5")                       # vento até a primeira nuvem
L.entity(25, 43, "deck", "w=6;d=4;rail=true;look=stone", y=19.5)
L.entity(25, 43, "plate", "signal=nuvem;radius=1.0", y=19.5)
L.entity(25, 45, "drift", "path=0,6,0;seconds=4;wait=2;w=3;d=3;signal=nuvem", y=19.5)  # nuvem que sobe
L.entity(25, 47, "deck", "w=6;d=4;rail=true;look=stone", y=25.5)
L.entity(25, 48, "ladder", "h=6;yaw=0;look=net", y=25.5)              # rede de corda até o cume
L.entity(23, 48, "deck", "w=4;d=4;rail=true;look=stone", y=31.5)
L.entity(23, 49, "gear", y=31.5)
L.entity(23, 47, "zipline", "dx=-68;dy=-29.5;dz=30;speed=9", y=31.5)  # volta voando para a nave

# ---------- missões ----------
L.mission("trilha", ("collect:nut", 4, "nut"))
L.mission("coelhos", ("deliver:bunny", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("ilha", ("collect:nut", 8, "nut"))
L.mission("engrenagem", ("collect:gear", 1, "gear"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("passarela", ("zone:torre", 1, "star"))
L.mission("passaros", ("deliver:bird", 2, "paw"))
L.mission("casa", ("collect:nut", 8, "nut"))
L.mission("vilao", ("collect:villain", 1, "villain"))
L.mission("nuvem", ("signal:nuvem", 1, "jump"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

L.save()
