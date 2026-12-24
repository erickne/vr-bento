"""caverna-5 "A Grande Chaminé": subida em espiral, parkour vertical de 0 a 35 m.

Planta: a criança nasce na praça de baixo (sudoeste) e sobe uma espiral que gira para dentro,
sempre no sentido anti-horário: corredor do sul (túnel, escada de 8 degraus, ponte de corda),
lado leste (escada, troncos), corredor do norte (escada, vilão, ponte de corda), lado oeste (ladrão,
troncos) e, no alto, a oficina e a plataforma da nave. Dois nichos fora do caminho guardam os segredos.
Em volta do caminho é o vazio (buraco: cair leva ao último ponto seguro), com pilares de rocha só
onde um buraco comprido ligaria dois chãos. As valas têm 2 degraus a menos que as margens e uma mola.

Cartão 64A: do patamar B sai, sobre o vazio, uma escada de troncos e pedras que caem até o ímã (cair é voltar ao
ponto seguro); bola gigante no alto do norte (pilares para se esconder); toupeira, fantasma, planta-canhão de
gosma, caranguejo, gêmeos e pássaro-drone pelo caminho; tochas e braseiros na praça e no alto.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over
def pillars(level):
    """Mundo vazio: onde um buraco comprido liga dois chãos (fileira ou coluna), põe um pilar de rocha
    (altura 9, cenário) no meio, para o buraco acabar na rocha. Ele fica a 3 células ou mais de qualquer
    chão de 8 a 12 degraus, de onde se poderia subir ou pular nele; junto do chão mais baixo ou mais alto é só cenário."""
    rows, cols = level.rows, level.cols

    def ground(r, c):
        return level.h[r][c] not in (".", "9")

    def near_ground(r, c):
        return any(ground(rr, cc) and 8 <= level.height(rr, cc) <= 12 for rr in range(max(0, r - 2), min(rows, r + 3)) for cc in range(max(0, c - 2), min(cols, c + 3)))

    def runs(lines):
        for line in lines:
            k = 0
            while k < len(line):
                if level.h[line[k][0]][line[k][1]] != ".":
                    k += 1
                    continue
                e = k
                while e < len(line) and level.h[line[e][0]][line[e][1]] == ".":
                    e += 1
                if k > 0 and e < len(line) and e - k >= 2 and ground(*line[k - 1]) and ground(*line[e]):
                    yield line[k:e]
                k = e

    lines = [[(r, c) for c in range(cols)] for r in range(rows)] + [[(r, c) for r in range(rows)] for c in range(cols)]
    changed = True
    while changed:
        changed = False
        for run in runs(lines):
            for r, c in sorted(run, key=lambda rc: abs(rc[0] - run[len(run) // 2][0]) + abs(rc[1] - run[len(run) // 2][1])):
                if not near_ground(r, c):
                    level.h[r][c] = "9"
                    changed = True
                    break
            else:
                raise SystemExit(f"buraco curto demais para pilar entre {run[0]} e {run[-1]}")


L = Level("caverna-5", "A Grande Chaminé", "cave", 80, 50)

# ---------- chão ----------
L.fill(36, 3, 46, 24, 0)                     # praça de baixo, com o nascimento
L.fill(40, 25, 43, 36, 0)                    # corredor do túnel
L.stairs(40, 37, 43, 45, 0, 8, along="c")    # primeira escadaria: 8 degraus
L.fill(40, 46, 43, 50, 8)                    # patamar A
L.fill(40, 51, 43, 54, 6)                    # vala 1 (ponte de corda)
L.fill(40, 55, 43, 59, 8)                    # patamar B, com o cercado
L.stairs(40, 60, 43, 64, 8, 12, along="c")   # 4 degraus
L.fill(34, 64, 43, 67, 12)                   # quina sudeste
L.stairs(33, 64, 25, 67, 12, 20, along="r")  # segunda escadaria: 8 degraus
L.fill(21, 64, 24, 67, 20)                   # patamar C
L.fill(18, 64, 20, 67, 18)                   # vala 2 (troncos)
L.fill(14, 64, 17, 67, 20)                   # patamar D
L.stairs(13, 64, 9, 67, 20, 24, along="r")   # 4 degraus
L.fill(4, 64, 8, 67, 24)                     # quina nordeste
L.fill(5, 58, 8, 63, 24)                     # corredor do norte
L.stairs(5, 57, 8, 49, 24, 32, along="c")    # terceira escadaria: 8 degraus
L.fill(5, 44, 8, 48, 32)                     # patamar E, com o vilão
L.fill(5, 40, 8, 43, 32)                     # trecho plano (a ponte de corda só aparece uma vez)
L.fill(5, 34, 8, 39, 32)                     # patamar F
L.stairs(5, 33, 8, 31, 32, 34, along="c")    # 2 degraus
L.fill(4, 8, 8, 30, 34)                      # alto do norte, com a oficina
L.fill(9, 8, 14, 11, 34)                     # lado oeste, parte de cima
L.fill(15, 8, 17, 11, 34)                    # trecho plano
L.fill(18, 8, 23, 11, 34)                    # lado oeste, parte de baixo
L.fill(24, 8, 32, 26, 35)                    # plataforma da nave
L.fill(44, 46, 45, 47, 8)                    # nicho do segredo da pedra
L.fill(22, 68, 24, 70, 20)                   # nicho do segredo das faíscas
pillars(L)                                   # pilares de rocha só para cortar buracos compridos

# ---------- praça de baixo ----------
L.spawn(41, 5, yaw=90)
L.line(41, 8, 41, 14, "nut", every=2)        # missão 1: visível do nascimento
L.put(38, 6, "nut"); L.put(44, 6, "nut"); L.put(37, 12, "nut"); L.put(45, 13, "nut"); L.put(36, 18, "nut")
L.entity(43, 19, "house", "w=6;d=6;h=3;look=ruin;door=o", y=0)
L.put(43, 19, "chest", "kind=nut;amount=10")
L.put(38, 14, "creature", "species=frog;behavior=jumper;roam=2")
L.put(45, 9, "creature", "species=mole;behavior=wander;roam=3")
L.put(39, 17, "lava", "size=5x3")                # lava na praça: o caminho largo é o resto
for c in (16, 18):
    L.entity(39, c, "crumble", "w=2.5;d=2.5;delay=1.5;respawn=3", y=0)   # pedras que caem sobre a lava (opcional)
    L.entity(39, c, "nut", y=1)
L.put(37, 22, "prop", "model=rock_tallA;size=3")
L.put(45, 22, "prop", "model=mushroom_redGroup;size=1.5")
L.put(41, 23, "checkpoint")

# ---------- corredor do sul ----------
L.entity(41, 31, "tunnel", "w=6;d=16;h=3;yaw=90")
L.put(41, 29, "chest", "kind=nut;amount=10")
L.put(41, 33, "gear")
L.put(40, 28, "nut"); L.put(42, 28, "nut"); L.put(40, 34, "nut"); L.put(42, 34, "nut")
L.put(43, 40, "nut"); L.put(41, 42, "nut"); L.put(40, 44, "nut")
L.put(42, 46, "checkpoint")
L.put(40, 48, "nut"); L.put(43, 49, "nut")
L.put(45, 46, "secret", "id=caverna_pedra")
L.put(44, 47, "nut")
L.entity(41, 51, "ropebridge", "length=7;width=1.4;yaw=90", y=8)
L.put(43, 52, "spring", "height=4")
L.put(42, 55, "checkpoint")
L.put(41, 53, "heart")
L.put(28, 14, "heart")
L.put(41, 57, "pen", "radius=3")
L.put(43, 56, "creature", "species=frog;behavior=jumper;roam=2")
L.put(40, 50, "creature", "species=bat;behavior=shy;roam=3")
L.put(40, 58, "nut"); L.put(43, 58, "nut"); L.put(41, 62, "nut"); L.put(42, 63, "nut")
L.put(37, 65, "prop", "model=rock_largeB;size=2.5")

# ---------- lado leste ----------
L.put(35, 66, "checkpoint")
L.line(32, 65, 26, 65, "nut", every=2)
L.put(23, 66, "checkpoint")
L.put(22, 64, "nut"); L.put(24, 67, "nut")
L.put(23, 70, "secret", "id=caverna_faiscas")
L.put(22, 69, "nut")
L.entity(18, 65, "stumps", "count=3;gap=2;rise=0;radius=0.6;h=6;yaw=0", y=20)
L.put(19, 67, "spring", "height=4")
L.put(15, 65, "checkpoint")
L.put(16, 67, "chest", "kind=nut;amount=10")
L.put(14, 66, "gear")
L.put(21, 67, "creature", "species=mole;behavior=wander;roam=2")
L.put(15, 64, "nut"); L.put(17, 66, "nut")
L.put(11, 65, "nut"); L.put(9, 66, "nut")
L.put(21, 65, "prop", "model=mushroom_tan;size=1.5")

# ---------- corredor do norte ----------
L.put(6, 62, "checkpoint")
L.line(6, 61, 6, 59, "nut", every=2)
L.put(7, 54, "nut"); L.put(6, 52, "nut"); L.put(7, 50, "nut")
L.put(6, 47, "checkpoint")
L.put(6, 45, "chaser", "look=hooded;speed=3;sight=9;leash=14;hp=1")
L.put(8, 46, "creature", "species=frog;behavior=jumper;roam=2")
L.put(8, 44, "nut"); L.put(5, 48, "nut")
L.put(7, 38, "checkpoint")
L.put(5, 36, "gear")
L.put(8, 35, "creature", "species=bat;behavior=shy;roam=3")
L.put(6, 37, "nut"); L.put(8, 38, "nut")
L.put(7, 32, "nut")
L.put(5, 58, "prop", "model=rock_tallC;size=3")

# ---------- alto: oficina e lado oeste ----------
L.put(6, 28, "nut"); L.put(6, 24, "nut"); L.put(6, 20, "nut"); L.put(6, 16, "nut")
L.put(7, 26, "chest", "kind=nut;amount=10")
L.put(6, 12, "checkpoint")
L.put(7, 10, "workshop", "ability=glide;cost=20")
L.put(8, 18, "prop", "model=rock_largeA;size=2.5")
L.put(11, 9, "nut"); L.put(12, 10, "nut"); L.put(13, 9, "nut")
L.put(10, 9, "thief", "steal=gear;speed=3;camp=0,10")
L.put(14, 11, "checkpoint")
L.put(18, 10, "checkpoint")
L.put(20, 11, "nut"); L.put(22, 10, "nut")
L.put(23, 8, "gear")
L.put(26, 12, "creature", "species=mole;behavior=wander;roam=2")

# ---------- plataforma da nave ----------
L.put(25, 9, "checkpoint")
L.put(28, 22, "rocket", "tilt=75")
L.put(29, 18, "zone", "id=nave;w=5;h=4;d=5")
L.put(30, 12, "nut"); L.put(26, 18, "nut"); L.put(31, 24, "nut")

# ---------- cartão 64A: parkour sobre o vazio (opcional) ----------
L.put(40, 56, "checkpoint")
tower_over(L, 38.5, 57, 0, 8.0, "itempickup", "id=magnet", n=5, crumbles=2, kind="water")

# ---------- cartão 64A: mais vilões e fogo ----------
L.entity(5, 30, "boulder", "length=30;r=1.1;speed=5;period=8;hide=8,16,24", y=34, yaw=270)
L.put(44, 13, "mole")
L.put(7, 41, "ghost")
L.put(8, 36, "spitter", "shoot=goo;every=4;range=10")
L.put(42, 59, "crab")
L.put(27, 15, "twins")
L.entity(41, 40, "bomber", "every=4", y=4)
for r, c in ((36, 3), (46, 24), (4, 8), (24, 26)):
    L.put(r, c, "brazier")
L.put(36, 24, "torch"); L.put(8, 30, "torch")

# ---------- missões (7, tipos alternados) ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("subida", ("checkpoint:*", 3, "flag"))
L.mission("engrenagem", ("collect:gear", 1, "gear"))
L.mission("cume", ("checkpoint:*", 3, "flag"))
L.mission("planador", ("ability:glide", 1, "wing"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))
finish(L)
