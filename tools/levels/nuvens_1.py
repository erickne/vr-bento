"""nuvens-1 "Pula-Nuvens": primeira fase das nuvens, em ilhas. Rode: python3 tools/levels/nuvens_1.py

Forma do percurso: ilhas. Cinco ilhas altas num mar de chão de nuvem baixo, ligadas por quicadas e uma travessia:
campina da nave (sudoeste) -> trilha -> praça dos pássaros (quica) -> escada de 9 degraus -> terraço da torre (norte)
-> nuvem que anda pela garganta -> planalto do oeste (túnel, coelhos) -> tirolesa de volta para a nave.
Cinco trechos, um de cada tipo, um checkpoint em cada: andar e juntar, capturar, subir, atravessar, explorar.
Cada peça do bioma aparece sozinha e em lugar seguro antes de ser cobrada: o pula-nuvem na campina, a nuvem que anda na
trilha, o vento no terraço (coração) e só depois a travessia de verdade.
O chão de nuvem baixo cobre o resto do mapa; as ilhas altas têm encosta de 2 em 2 degraus (a criança não sobe,
só quica ou usa os degraus). Só a borda e os cantos cortados são céu aberto.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

D = "0123456789abcdefghijklmnopqrstuvwxyz"


def sea(L, base=0, cut=6):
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


L = Level("nuvens-1", "Pula-Nuvens", "clouds", 60, 30)

# ---------- chão: ilhas altas; o resto vira chão de nuvem pelo sea() ----------
L.fill(18, 4, 25, 15, 1)                       # campina da nave
L.fill(20, 16, 24, 27, 1)                      # trilha
L.fill(20, 28, 24, 28, 3)                      # degrau de nuvem (só o pula-nuvem sobe)
L.fill(16, 29, 24, 40, 5)                      # praça
L.fill(20, 42, 21, 43, 9)                      # ilhota do coração (pula-nuvem da praça)
L.stairs(15, 33, 7, 36, 6, 14, along="r")      # subida: nove degraus
L.fill(2, 28, 7, 52, 14)                       # terraço da torre
L.fill(2, 4, 11, 20, 14)                       # planalto oeste, do outro lado da garganta
sea(L, cut=6)
kit64a.pit(L, 21, 48, 28, 58)                  # cartão 64A: abismo de céu no canto sudeste (sem chão de nuvem)

# ---------- trecho 1: campina e trilha (andar e juntar) ----------
L.spawn(22, 6, yaw=90)
L.line(22, 8, 22, 14, "nut", every=2)          # 4 porcas à vista
L.put(19, 8, "zone", "id=nave;w=8;h=4;d=8")
L.entity(19, 8, "rocket", "tilt=40", yaw=-30)
L.put(24, 11, "cloudbounce", "height=4.5")     # treino do pula-nuvem, sem perigo
for dr, y in ((-1, 5.5), (0, 7.0), (1, 5.5)):
    L.entity(24 + dr, 11, "nut", y=y)
L.put(21, 15, "checkpoint")
L.entity(23, 18, "drift", "path=10,0,0;seconds=5;wait=1;w=3;d=3", y=1)    # treino da nuvem que anda
L.entity(23, 18, "nut", y=1)
L.line(21, 20, 21, 26, "nut", every=2)
L.put(22, 27, "cloudbounce", "height=4.5")     # sobe para a praça (degraus de 2: só quicando)

# ---------- trecho 2: praça dos pássaros (capturar) ----------
L.put(22, 30, "checkpoint")
L.put(21, 36, "pen", "radius=3")
L.put(19, 32, "creature", "species=bird;behavior=wander;roam=3")
L.put(23, 34, "creature", "species=bird;behavior=shy;roam=3")
L.put(18, 38, "creature", "species=bird;behavior=jumper;roam=2")
L.line(17, 30, 17, 38, "nut", every=2)
L.put(20, 40, "cloudbounce", "height=4.5")     # desvio: ilhota do coração
L.put(20, 43, "heart")

# ---------- trecho 3: subida e terraço (subir) ----------
L.put(11, 34, "checkpoint")
L.put(13, 35, "nut"); L.put(9, 35, "nut")
L.put(4, 40, "zone", "id=topo;w=6;h=4;d=6")
L.line(5, 40, 5, 50, "nut", every=2)
L.put(3, 31, "updraft", "height=6;radius=1.3")           # treino do vento, com coração lá em cima
L.entity(3, 29, "deck", "w=4;d=4;rail=true;look=stone", y=19.5)
L.entity(3, 29, "heart", y=19.5)

# ---------- trecho 4: garganta (atravessar) ----------
L.put(5, 30, "checkpoint")
L.entity(6, 28, "drift", "path=-16,0,0;seconds=9;wait=2;w=3;d=3", y=14)   # a travessia da garganta

# ---------- trecho 5: planalto oeste (explorar e capturar) ----------
L.put(7, 19, "checkpoint")
L.entity(3, 9, "tunnel", "w=4;d=8;h=3;yaw=90")
L.put(3, 8, "chest", "kind=nut;amount=8")
L.put(3, 10, "secret", "id=nuvens_aureola")
L.put(8, 13, "pen", "radius=3")
L.put(6, 16, "creature", "species=bunny;behavior=wander;roam=3")
L.put(9, 17, "creature", "species=bunny;behavior=shy;roam=3")
L.put(5, 12, "creature", "species=bunny;behavior=jumper;roam=2")
L.line(6, 6, 6, 12, "nut", every=2)
L.put(10, 8, "gear")
# a tirolesa desce do planalto até a campina da nave
x0, z0 = L.xz(10, 6)
x1, z1 = L.xz(21, 11)
L.entity(10, 6, "zipline", f"dx={x1 - x0:g};dy=-13;dz={z1 - z0:g};speed=8;rise=1.5")

# ---------- cartão 64A: farol, abismo de céu, vento de frente e pássaro-bomba ----------
L.entity(15, 52, "lighthouse", "floors=4")                # farol no mar de nuvens (opcional, mirante alto)
L.entity(15, 49, "nut"); L.entity(15, 55, "nut")
# Abismo: uma nuvem que anda leva até uma ilha de pedra com baú. Cair volta à bandeira (custa um coração).
L.put(23, 44, "checkpoint")
L.entity(23, 46.6, "drift", "path=9,0,0;seconds=4;wait=1.2;w=3;d=3", y=0)
L.entity(23, 53.5, "deck", "w=4;d=4;look=stone;rail=true", y=0)
L.entity(22.6, 53, "chest", "kind=nut;amount=12", y=0)
L.entity(23.6, 54.2, "heart", y=0)
# vento de frente na trilha: anda-se mais devagar, sem perigo
L.entity(22, 16.5, "headwind", "length=10;width=4;force=2", yaw=90)
# vilões do céu: pássaro-bomba sobre o terraço e um encapuzado na praça
L.put(3, 47, "bomber", "every=4")
L.put(23, 38, "patrol", "look=hooded;speed=2.2;sight=6;leash=8;path=-6,0|0,0")

# ---------- missões ----------
L.mission("trilha", ("collect:nut", 4, "nut"))
L.mission("passaros", ("deliver:bird", 2, "paw"))
L.mission("subida", ("zone:topo", 1, "star"))
L.mission("garganta", ("checkpoint:*", 2, "flag"))
L.mission("coelhos", ("deliver:bunny", 2, "paw"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

kit64a.save(L, items=["magnet", "jetpack"])
