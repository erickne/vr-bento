"""nuvens-3 "Castelo no Céu": a fase mais alta e mais difícil. Rode: python3 tools/levels/nuvens_3.py

Forma do percurso: torre. A nave fica no noroeste; uma passarela de pedras soltas leva para o leste, à base da torre (casa, guarda,
pássaros); nove degraus levam à arena (vilão alado); dali o vento, a nuvem que sobe (um botão a liga) e a rede de corda levam ao
cume (31 m). Do cume, uma tirolesa comprida volta para a nave.
Cinco trechos, nenhum igual ao vizinho, um checkpoint em cada: campina dos coelhos (capturar), passarela (atravessar, com um coração
numa ilhota que só o pula-nuvem alcança), base da torre (explorar a casa, capturar pássaros), arena (subir e fugir do vilão),
torre (parkour vertical com vento, nuvem que sobe e rede).
O chão de nuvem baixo cobre o resto do mapa; as ilhas altas têm encosta de 2 em 2 degraus (a criança não sobe).

Cartão 64A: o mar de nuvem do sudoeste virou a Praça do Disco (opcional): disco voador de pilotar até a laje do
coração, torre de vigia de quatro andares com baú no alto, troncos e pedras que caem sobre a nuvem de chuva até a
mochila a jato, pássaros-drone, sapo-robô e macaco; rajada de vento na passarela e mais vilões na base da torre.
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


L = Level("nuvens-3", "Castelo no Céu", "clouds", 60, 30)

# ---------- chão ----------
L.fill(2, 6, 12, 17, 2)                        # campina da nave
L.fill(1, 19, 3, 41, 4)                        # passarela de pedras soltas, junto da borda do céu
for c in (24, 34):
    L.mark(1, c, 3, c, ".")                    # fendas de 1 célula: pular, ou cair e voltar ao ponto seguro
L.fill(5, 28, 6, 29, 8)                        # ilhota do coração (só o pula-nuvem da passarela sobe)
L.fill(4, 40, 12, 54, 4)                       # base da torre
L.stairs(13, 46, 20, 49, 5, 12, along="r")     # oito degraus até a arena
L.fill(21, 38, 27, 52, 12)                     # arena
sea(L)
for c in (24, 34):                            # as fendas viram degraus baixos de 1 em 1 (o chão de nuvem é macio)
    for r in (1, 2, 3):
        L.h[r][c] = "3"
    L.h[4][c] = "1"

# ---------- trecho 1: campina dos coelhos (capturar) ----------
L.spawn(6, 8, yaw=90)
L.line(6, 10, 6, 16, "nut", every=2)           # 4 porcas à vista
L.put(9, 12, "zone", "id=nave;w=8;h=4;d=8")
L.entity(9, 12, "rocket", "tilt=40", yaw=-30)
L.put(4, 10, "pen", "radius=3")
L.put(4, 14, "creature", "species=bunny;behavior=wander;roam=3")
L.put(9, 16, "creature", "species=bunny;behavior=shy;roam=3")
L.put(8, 9, "creature", "species=bunny;behavior=jumper;roam=2")
L.put(7, 16, "checkpoint")
L.put(3, 17, "cloudbounce", "height=4.5")      # sobe para a passarela

# ---------- trecho 2: passarela de pedras soltas (atravessar) ----------
L.put(3, 22, "checkpoint")
L.line(2, 20, 2, 22, "nut", every=2)
L.line(2, 26, 2, 32, "nut", every=3)
L.line(2, 36, 2, 39, "nut", every=3)
L.put(3, 28, "cloudbounce", "height=4.5")      # desvio: ilhota do coração
L.put(5, 29, "heart")
L.put(3, 40, "zone", "id=torre;w=4;h=4;d=4")

# ---------- trecho 3: base da torre (explorar e capturar) ----------
L.put(5, 43, "checkpoint")
L.entity(7, 49, "house", "w=6;d=6;h=3;floors=2;look=cabin;door=s")
L.put(7, 48, "chest", "kind=nut;amount=8")
L.put(7, 50, "secret", "id=nuvens_arcoiris")
L.put(10, 44, "patrol", "look=hooded;speed=2.4;sight=6;leash=10;path=8,0")
L.put(11, 42, "pen", "radius=3")
L.put(6, 46, "creature", "species=bird;behavior=wander;roam=3")
L.put(11, 52, "creature", "species=bird;behavior=shy;roam=3")
L.put(9, 53, "creature", "species=bird;behavior=jumper;roam=2")
L.line(11, 45, 11, 50, "nut", every=3)

# ---------- trecho 4: arena (subir e fugir) ----------
L.put(21, 45, "checkpoint")
L.put(24, 46, "chaser", "look=alien;speed=3.2;sight=10;leash=16")
L.line(26, 40, 26, 50, "nut", every=2)
L.put(24, 39, "cloudbounce", "height=4.5")     # pula-nuvem solto na arena: leva ao coração
L.entity(22, 40, "heart", y=14)

# ---------- trecho 5: torre (parkour vertical) ----------
L.put(25, 41, "updraft", "height=8;radius=1.5")                       # vento até a primeira nuvem
L.entity(25, 43, "deck", "w=6;d=4;rail=true;look=stone", y=19.5)
L.entity(25, 42, "checkpoint", y=19.5)
L.entity(25, 43, "plate", "signal=nuvem;radius=1.0", y=19.5)
L.entity(25, 45, "drift", "path=0,6,0;seconds=4;wait=2;w=3;d=3;signal=nuvem", y=19.5)  # nuvem que sobe
L.entity(25, 47, "deck", "w=6;d=4;rail=true;look=stone", y=25.5)
L.entity(25, 48, "ladder", "h=6;yaw=0;look=net", y=25.5)              # rede de corda até o cume
L.entity(23, 48, "deck", "w=4;d=4;rail=true;look=stone", y=31.5)
L.entity(23, 49, "gear", y=31.5)
x0, z0 = L.xz(23, 47)
x1, z1 = L.xz(7, 12)
L.entity(23, 47, "zipline", f"dx={x1 - x0:g};dy=-29.5;dz={z1 - z0:g};speed=9", y=31.5)  # volta voando para a nave

# ---------- cartão 64A: Praça do Disco (sudoeste, opcional) ----------
L.put(14, 16, "checkpoint")
L.entity(18, 10, "castletower", "floors=4;shape=round;roof=cone;climb=stairs;door=e;look=light", y=0)
L.entity(18, 10, "chest", "kind=nut;amount=12", y=4 * 3.5)
L.put(21, 22, "ridesaucer", "area=15;height=7;speed=3")
L.entity(26, 27, "deck", "w=4;d=4;rail=true;look=stone", y=7)
L.entity(26, 27, "heart", y=7)
L.entity(26.5, 27.5, "nut", "amount=4", y=7)
L.put(27, 7, "checkpoint")
tower_over(L, 27, 4, 0, 0.0, "itempickup", "id=jetpack", n=4, crumbles=2, kind="storm")
pool(L, 23.5, 4, 4, 7, "storm")
L.entity(16, 24, "bomber", "every=4", y=0)
L.entity(26, 14, "bomber", "every=5", y=0)
L.put(22, 17, "hopper", "color=E8F0FF")

# ---------- cartão 64A: mais desafio no caminho de sempre ----------
L.entity(2, 26, "gust", "length=12;width=3;force=1.2;on=1.2;off=4", y=4, yaw=90)
L.put(5, 52, "monkey", "every=4")
L.put(12, 47, "hopper", "color=B8D8FF")
L.entity(26, 50, "bomber", "every=4", y=12)

# ---------- missões ----------
L.mission("trilha", ("collect:nut", 4, "nut"))
L.mission("coelhos", ("deliver:bunny", 2, "paw"))
L.mission("passarela", ("zone:torre", 1, "star"))
L.mission("passaros", ("deliver:bird", 2, "paw"))
L.mission("vilao", ("collect:villain", 1, "villain"))
L.mission("nuvem", ("signal:nuvem", 1, "jump"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

finish(L)
