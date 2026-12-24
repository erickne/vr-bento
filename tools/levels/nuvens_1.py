"""nuvens-1 "Pula-Nuvens": primeira fase das ilhas nas nuvens. Rode: python3 tools/levels/nuvens_1.py

Planta (norte em cima): a nave fica no sudoeste; a trilha vai para o leste, quica para a praça (plataforma de 5),
sobe 9 degraus até o terraço da torre (14), atravessa a garganta numa nuvem que anda e volta voando de tirolesa.
Cada peça do bioma aparece sozinha antes de ser cobrada: o pula-nuvem na campina, o vento no terraço (coração),
a nuvem que anda na trilha (com porcas) e só depois a travessia de verdade.
O chão de nuvem baixo (altura 0) cobre o resto do mapa; as ilhas altas têm encosta de 2 em 2 degraus (a criança não sobe,
só quica ou usa os degraus). Só a borda e os cantos cortados são céu aberto.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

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


L = Level("nuvens-1", "Pula-Nuvens", "clouds", 60, 40)

# ---------- chão: ilhas altas; o resto vira chão de nuvem pelo sea() ----------
L.fill(29, 6, 36, 18, 1)                       # campina da nave
L.fill(32, 19, 36, 34, 1)                      # trilha
L.fill(26, 35, 36, 35, 3)                      # degrau de nuvem (só o pula-nuvem sobe)
L.fill(26, 36, 36, 47, 5)                      # praça
L.fill(24, 25, 29, 31, 6)                      # ilha do tesouro (só a ponte chega)
L.fill(30, 49, 32, 50, 9)                      # ilhota do coração (pula-nuvem da praça)
L.stairs(25, 40, 23, 43, 6, 8, along="r")      # subida, primeiro lance
L.fill(21, 38, 22, 45, 9)                      # descanso
L.stairs(20, 40, 17, 43, 10, 13, along="r")    # subida, segundo lance
L.fill(5, 34, 16, 52, 14)                      # terraço da torre
L.fill(5, 6, 16, 20, 14)                       # planalto oeste, do outro lado da garganta
sea(L)

# ---------- campina da nave ----------
L.spawn(33, 8, yaw=90)
L.line(33, 10, 33, 16, "nut", every=2)         # 4 porcas à vista
L.put(30, 9, "zone", "id=nave;w=8;h=4;d=8")
L.entity(30, 9, "rocket", "tilt=40", yaw=-30)
L.put(31, 14, "cloudbounce", "height=4.5")     # treino do pula-nuvem, sem perigo
for dr, dc, y in ((-1, 0, 5.5), (0, 0, 7.0), (1, 0, 5.5)):
    L.entity(31 + dr, 14 + dc, "nut", y=y)
L.put(33, 18, "checkpoint")

# ---------- trilha ----------
L.line(34, 21, 34, 31, "nut", every=2)
L.put(34, 28, "checkpoint")
L.entity(36, 22, "drift", "path=10,0,0;seconds=5;wait=1;w=3;d=3", y=1)    # treino da nuvem que anda
L.entity(36, 22, "nut", y=1)
L.put(33, 34, "cloudbounce", "height=4.5")     # sobe para a praça (degraus de 2: só quicando)
L.put(35, 34, "cloudbounce", "height=4.5")

# ---------- praça ----------
L.put(28, 38, "checkpoint")
L.line(29, 38, 29, 46, "nut", every=2)
L.put(31, 44, "pen", "radius=3")
L.put(30, 40, "creature", "species=bird;behavior=wander;roam=3")
L.put(33, 42, "creature", "species=bird;behavior=shy;roam=3")
L.put(34, 46, "creature", "species=bird;behavior=jumper;roam=2")
L.put(27, 46, "plate", "signal=ponte;radius=1.2")
L.entity(27, 36, "bridge", "signal=ponte;length=9;width=3;yaw=270", y=5)
L.put(31, 47, "cloudbounce", "height=4.5")     # desvio: ilhota do coração
L.put(31, 50, "heart")

# ---------- ilha do tesouro ----------
L.put(25, 28, "checkpoint")
L.put(26, 28, "chest", "kind=nut;amount=8")
L.put(27, 27, "gear")
L.line(28, 26, 28, 30, "nut", every=2)

# ---------- subida ----------
L.put(24, 41, "nut"); L.put(23, 42, "nut"); L.put(19, 41, "nut"); L.put(18, 42, "nut")
L.put(21, 41, "checkpoint")

# ---------- terraço da torre ----------
L.put(14, 42, "checkpoint")
L.put(12, 41, "zone", "id=topo;w=6;h=4;d=6")
L.line(6, 36, 6, 46, "nut", every=2)
L.entity(7, 48, "house", "w=6;d=6;h=3;look=cabin;door=s")
L.put(7, 48, "gear")
L.put(12, 48, "pen", "radius=3")
L.put(11, 44, "creature", "species=bunny;behavior=wander;roam=3")
L.put(13, 46, "creature", "species=bunny;behavior=shy;roam=3")
L.put(9, 46, "creature", "species=bunny;behavior=jumper;roam=2")
L.put(10, 38, "updraft", "height=6;radius=1.3")          # treino do vento, com coração lá em cima
L.entity(10, 36, "deck", "w=4;d=4;rail=true;look=stone", y=19.5)
L.entity(10, 36, "heart", y=19.5)
L.put(11, 35, "checkpoint")
L.entity(10, 34, "drift", "path=-28,0,0;seconds=14;wait=2;w=3;d=3", y=14)  # a travessia da garganta

# ---------- planalto oeste ----------
L.put(10, 19, "checkpoint")
L.line(7, 8, 7, 18, "nut", every=2)
L.entity(12, 9, "tunnel", "w=4;d=8;h=3;yaw=90")
L.put(12, 8, "chest", "kind=nut;amount=8")
L.put(12, 10, "secret", "id=nuvens_aureola")
L.put(8, 12, "updraft", "height=8;radius=1.5")
L.entity(8, 14, "deck", "w=4;d=4;rail=true;look=stone", y=21.5)
L.entity(8, 14, "gear", y=21.5)
L.entity(8, 15, "zipline", "dx=-4;dy=-20.5;dz=-46;speed=8", y=21.5)
L.put(14, 17, "heart")

# ---------- missões ----------
L.mission("trilha", ("collect:nut", 4, "nut"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("passaros", ("deliver:bird", 2, "paw"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("tesouro", ("collect:nut", 8, "nut"))
L.mission("engrenagem", ("collect:gear", 1, "gear"))
L.mission("subida", ("zone:topo", 1, "star"))
L.mission("coelhos", ("deliver:bunny", 2, "paw"))
L.mission("casa", ("collect:gear", 1, "gear"))
L.mission("garganta", ("checkpoint:*", 2, "flag"))
L.mission("tunel", ("collect:nut", 8, "nut"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

L.save()
