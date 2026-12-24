"""nuvens-2 "Três Andares de Vento": serpente de andares. Rode: python3 tools/levels/nuvens_2.py

Forma do percurso: serpente. Três andares empilhados e três pernas que se viram: o de baixo corre para o oeste (a nave fica no leste),
uma mola leva ao andar do meio, que corre para o leste, e uma escada de 9 degraus leva ao andar de cima, que volta para o oeste;
dali uma tirolesa comprida desce de volta para a nave.
Seis trechos, nenhum igual ao vizinho, um checkpoint em cada: pasto das cabras (capturar, coração no pedestal do pula-nuvem),
ruínas (explorar a casa, com guarda), elevador de nuvem (botão e nuvem que sobe), mirante dos pássaros (capturar, coração no vento),
cume (escada e zona do topo), ponte e fuga (ponte de corda sobre o poço de molas, vilão alado, tirolesa).
O chão de nuvem baixo cobre o resto do mapa; as ilhas altas têm encosta de 2 em 2 degraus (a criança não sobe).

Cartão 64A: o mar de nuvem a oeste virou o Campo da Tempestade (opcional): nuvem de chuva no chão (cair nela manda
de volta), lajotas que caem por cima dela, troncos e pedras até o soprador, redemoinho até a laje do baú, rajadas de
vento, pássaros-drone e sapo-robô; no caminho de sempre, macaco no andar do meio e sapo-robô no andar de baixo.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over, pool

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
L.fill(31, 24, 37, 50, 2)                      # andar de baixo
L.fill(35, 30, 36, 31, 4)                      # pedestal do coração (só o pula-nuvem sobe)
L.fill(19, 24, 27, 51, 8)                      # andar do meio
L.fill(30, 26, 30, 27, 2)                      # chão antes do degrau da mola
L.fill(29, 26, 29, 27, 3)                      # degrau da mola (sobe até o andar do meio)
L.stairs(18, 48, 10, 51, 9, 17, along="r")     # nove degraus até o andar de cima
L.fill(4, 35, 9, 54, 17)                       # andar de cima, leste
L.fill(4, 12, 9, 27, 17)                       # andar de cima, oeste
L.fill(4, 28, 9, 34, 14)                       # poço de molas entre os dois
sea(L)

# ---------- trecho 1: pasto das cabras (capturar) ----------
L.spawn(34, 46, yaw=270)
L.line(35, 40, 35, 46, "nut", every=2)         # 4 porcas à vista
L.put(33, 47, "zone", "id=nave;w=8;h=4;d=8")
L.entity(33, 47, "rocket", "tilt=40", yaw=30)
L.put(34, 36, "pen", "radius=3")
L.put(32, 40, "creature", "species=goat;behavior=wander;roam=3")
L.put(36, 38, "creature", "species=goat;behavior=shy;roam=3")
L.put(33, 33, "creature", "species=goat;behavior=jumper;roam=2")
L.put(34, 29, "checkpoint")
L.put(35, 28, "cloudbounce", "height=4.5")     # sobe para o pedestal do coração
L.put(35, 30, "heart")
L.put(29, 26, "spring", "height=7")            # leva ao andar do meio

# ---------- trecho 2: ruínas (explorar) ----------
L.put(25, 26, "checkpoint")
L.line(26, 28, 26, 34, "nut", every=2)
L.entity(22, 32, "house", "w=6;d=6;h=3;floors=2;look=ruin;door=s")
L.put(22, 31, "chest", "kind=nut;amount=8")
L.put(22, 33, "secret", "id=nuvens_asas")
L.put(25, 36, "patrol", "look=hooded;speed=2.4;sight=6;leash=10;path=-12,0")

# ---------- trecho 3: elevador de nuvem (botão e nuvem que sobe) ----------
L.put(24, 38, "checkpoint")
L.put(21, 38, "plate", "signal=elevador;radius=1.2")
L.entity(20, 41, "drift", "path=0,8,0;seconds=5;wait=2;w=3;d=3;signal=elevador", y=8)
L.entity(20, 43, "deck", "w=6;d=4;rail=true;look=stone", y=16)
L.line(26, 40, 26, 44, "nut", every=2)

# ---------- trecho 4: mirante dos pássaros (capturar e vento) ----------
L.put(22, 46, "checkpoint")
L.put(25, 44, "pen", "radius=3")
L.put(21, 45, "creature", "species=bird;behavior=wander;roam=3")
L.put(26, 47, "creature", "species=bird;behavior=shy;roam=3")
L.put(24, 50, "creature", "species=bird;behavior=jumper;roam=2")
L.put(21, 49, "updraft", "height=8;radius=1.5")                 # vento até o coração
L.entity(21, 51, "deck", "w=4;d=4;rail=true;look=stone", y=15.5)
L.entity(21, 51, "heart", y=15.5)

# ---------- trecho 5: cume (subir) ----------
L.put(8, 49, "checkpoint")
L.put(6, 52, "zone", "id=cume;w=6;h=4;d=6")
L.line(5, 40, 5, 52, "nut", every=3)

# ---------- trecho 6: ponte e fuga (atravessar e correr) ----------
for r, c in ((5, 30), (8, 30), (5, 32), (8, 32)):
    L.put(r, c, "spring", "height=6")                           # cair no poço só quica de volta
L.entity(6, 35, "ropebridge", "length=15;width=1.6;yaw=270;gaps=4,9", y=17)
L.put(7, 26, "checkpoint")
L.put(6, 20, "chaser", "look=alien;speed=3;sight=9;leash=14")
L.line(8, 16, 8, 24, "nut", every=2)
L.put(5, 14, "gear")
x0, z0 = L.xz(8, 18)
x1, z1 = L.xz(32, 50)
L.entity(8, 18, "zipline", f"dx={x1 - x0:g};dy=-15;dz={z1 - z0:g};speed=9;rise=0.5;endrise=3", y=17)  # volta voando para a nave

# ---------- cartão 64A: Campo da Tempestade (oeste, tudo opcional) ----------
L.put(30, 21, "checkpoint")
L.entity(30.5, 14, "mood", "theme=clouds;w=30;h=10;d=18;dark=0.4;music=clouds", y=0)
pool(L, 33, 9, 9, 5, "storm")
tower_over(L, 33, 15, 270, 0.0, "itempickup", "id=blower", n=4, crumbles=2, kind="storm")
pool(L, 24, 9, 3, 9, "storm")
L.entity(28.5, 9, "droptiles", "n=6;w=2;delay=0.7;respawn=3", y=0.4)
L.entity(19, 9, "chest", "kind=nut;amount=8", y=0)
L.put(22, 16, "whirlwind", "r=1.4;height=6;rise=6")
L.entity(22, 18, "deck", "w=3;d=3;look=stone", y=6)
L.entity(22, 18, "heart", y=6)
L.entity(26, 4, "gust", "length=12;width=4;force=2;on=1.5;off=3", y=0, yaw=0)
L.entity(20, 13, "bomber", "every=4", y=0)
L.entity(35, 4, "bomber", "every=5", y=0)
L.put(27, 18, "hopper", "color=E8F0FF")
L.put(18, 6, "cloudbounce", "height=4.5")

# ---------- cartão 64A: mais vilões no caminho de sempre ----------
L.put(32, 37, "hopper", "color=B8D8FF")
L.put(20, 29, "monkey", "every=4")

# ---------- missões ----------
L.mission("trilha", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("casa", ("collect:nut", 8, "nut"))
L.mission("elevador", ("signal:elevador", 1, "jump"))
L.mission("passaros", ("deliver:bird", 2, "paw"))
L.mission("cume", ("zone:cume", 1, "star"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
