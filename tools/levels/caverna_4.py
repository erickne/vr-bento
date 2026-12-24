"""caverna-4 "Ruínas Esquecidas": casas em ruínas para explorar e a arrancada pelas pontes de corda.

Planta: nave no canto sudoeste; corredor até a praça das ruínas (uma casa de dois andares com
a escada por dentro); escadaria de 8 degraus até o terraço do vilão; duas pontes de corda com tábuas
faltando (o vilão corre atrás) levam ao terraço leste; escada de volta e corredor até a toca
leste, e de lá o caminho de casa passa de novo pela praça.
Não há peça que derrube a ponte: a "arrancada" é a corrida do vilão atrás da criança sobre elas.

Cartão 64A (a criança está nesta fase: nada do traçado, das missões nem do ponto salvo da praça mudou):
cripta de lava aberta na rocha a oeste da praça (clima vermelho, troncos e pedras que caem até a laje do ímã),
alavanca que acende os braseiros da praça, chamas no corredor da toca, toupeira, caranguejo, fantasma,
planta-canhão no terraço, gêmeos e pássaro-drone na toca leste.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over
def moat(level, min_height=7, width=2):
    """Abre um vão de buraco em volta do chão alto: a rocha (altura 9) fica fora do alcance do pulo
    (e do pulo duplo), então ninguém sobe nela e passa por cima do cenário."""
    marks = []
    for r in range(level.rows):
        for c in range(level.cols):
            if level.h[r][c] != "9" and level.height(r, c) >= min_height:
                marks.append((r, c))
    for r, c in marks:
        for rr in range(r - width, r + width + 1):
            for cc in range(c - width, c + width + 1):
                if 0 <= rr < level.rows and 0 <= cc < level.cols and level.h[rr][cc] == "9":
                    level.h[rr][cc] = "."


L = Level("caverna-4", "Ruínas Esquecidas", "cave", 60, 40)

# ---------- chão ----------
L.fill(1, 1, 38, 58, 9)                      # massa de rocha
L.fill(30, 3, 37, 13, 0)                     # sala da nave
L.fill(32, 14, 34, 21, 0)                    # corredor
L.fill(22, 22, 36, 40, 0)                    # praça das ruínas
L.stairs(21, 30, 13, 32, 0, 8, along="r")    # escadaria: 8 degraus
L.fill(5, 24, 12, 40, 8)                     # terraço do vilão
L.fill(5, 41, 12, 44, 6)                     # primeira vala
L.fill(5, 45, 12, 48, 8)                     # terraço leste, parte 1
L.fill(5, 49, 12, 57, 8)                     # terraço leste, parte 2
L.fill(5, 38, 6, 39, 13)                     # topo da torre (sobe-se pela mola)
L.stairs(13, 54, 21, 56, 8, 0, along="r")    # desce para a toca
L.fill(22, 46, 36, 57, 0)                    # toca leste
L.fill(31, 41, 33, 45, 0)                    # corredor da toca à praça
moat(L)                                      # rocha só onde o pulo não alcança
L.fill(22, 10, 28, 21, 0)                    # cripta de lava (cartão 64A), aberta para a praça
L.fill(13, 43, 14, 43, 9)                    # pilar de rocha: separa as duas escadas pelo vão de buraco

# ---------- sala da nave ----------
L.spawn(34, 5, yaw=45)
L.line(34, 8, 34, 11, "nut")                 # missão 1
L.put(31, 4, "rocket", "tilt=75")
L.put(32, 8, "zone", "id=nave;w=5;h=4;d=5")
L.put(36, 11, "prop", "model=rock_tallB;size=3")
L.put(31, 12, "prop", "model=mushroom_redGroup;size=1.5")
L.put(36, 5, "nut"); L.put(31, 10, "nut")
L.put(33, 17, "checkpoint")

# ---------- praça das ruínas ----------
L.put(33, 23, "checkpoint")
L.put(34, 24, "pen", "radius=3")
L.entity(27, 27, "house", "w=8;d=8;h=3;floors=2;look=ruin;door=s", y=0)
L.put(27, 27, "gear")
L.entity(27, 28.5, "chest", "kind=nut;amount=10", y=3)            # andar de cima
L.entity(26, 28.5, "secret", "id=caverna_patins", y=3)            # andar de cima
L.entity(31, 36, "house", "w=6;d=6;h=3;look=ruin;door=o", y=0)
L.put(31, 36, "gear")
L.put(30, 35, "nut"); L.put(32, 37, "nut"); L.put(30, 37, "nut")
L.entity(24, 37, "house", "w=5;d=5;h=3;look=ruin;door=s", y=0)
L.put(24, 37, "chest", "kind=nut;amount=8")
L.put(24, 25, "creature", "species=frog;behavior=jumper;roam=2")
L.put(34, 31, "creature", "species=mole;behavior=wander;roam=3")
L.put(23, 33, "creature", "species=bat;behavior=shy;roam=3")
L.put(36, 36, "creature", "species=mole;behavior=wander;roam=2")
L.line(32, 26, 32, 34, "nut", every=2)
L.put(35, 28, "lava", "size=5x3")          # primeira lava do mundo, sozinha: o caminho largo é o resto da praça
L.put(33, 25, "heart")
L.line(22, 23, 22, 29, "nut", every=2)
L.put(29, 34, "nut"); L.put(25, 31, "nut"); L.put(33, 28, "nut")
L.put(36, 23, "prop", "model=rock_largeD;size=2.5")
L.put(28, 39, "prop", "model=rock_tallE;size=3")
L.put(22, 40, "prop", "model=mushroom_tanTall;size=1.5")

# ---------- escadaria e terraço do vilão ----------
L.put(21, 30, "checkpoint")
L.put(19, 31, "nut"); L.put(17, 30, "nut"); L.put(15, 32, "nut")
L.put(12, 31, "checkpoint")
L.put(6, 26, "nut"); L.put(6, 38, "gear"); L.put(11, 26, "nut")
L.put(7, 38, "spring", "height=6")        # a torre: a mola lança até o topo
L.put(5, 39, "heart")
L.entity(6, 39, "zipline", "dx=24;dy=-5;dz=0;speed=8", y=13, yaw=90)   # desce do topo até o terraço leste
L.line(9, 26, 9, 32, "nut", every=2)
L.put(8, 38, "nut")
L.put(8, 34, "chaser", "look=hooded;speed=3;sight=9;leash=14;hp=1")
L.put(10, 36, "creature", "species=bat;behavior=shy;roam=3")
L.put(5, 30, "prop", "model=rock_tallA;size=3")

# ---------- as duas pontes de corda ----------
L.entity(9, 41, "ropebridge", "length=7;width=1.4;yaw=90;gaps=4", y=8)
L.put(12, 42, "spring", "height=4")
L.put(9, 46, "checkpoint")
L.put(7, 46, "nut"); L.put(11, 46, "nut"); L.put(7, 47, "nut")
L.put(10, 47, "creature", "species=frog;behavior=jumper;roam=2")
L.put(9, 53, "checkpoint")
L.put(8, 55, "gear")
L.put(6, 54, "nut"); L.put(11, 54, "nut"); L.put(6, 56, "nut")

# ---------- toca leste ----------
L.put(22, 55, "checkpoint")
L.entity(32, 43, "tunnel", "w=6;d=10;h=3;yaw=90")
L.put(32, 43, "chest", "kind=nut;amount=10")
L.line(23, 49, 23, 55, "nut", every=2)
L.put(25, 52, "lava", "size=7x3")         # poça larga; a volta é pelos lados
for c in (50, 52, 54):
    L.entity(25, c, "crumble", "w=2.5;d=2.5;delay=1.5;respawn=3", y=0)
    L.entity(25, c, "nut", y=1)

L.put(30, 50, "creature", "species=mole;behavior=wander;roam=3")
L.put(28, 48, "creature", "species=frog;behavior=jumper;roam=2")
L.put(34, 54, "creature", "species=bat;behavior=shy;roam=3")
L.entity(29, 52, "house", "w=6;d=6;h=3;look=ruin;door=o", y=0)
L.put(29, 52, "gear")
L.put(28, 51, "nut"); L.put(30, 53, "nut")
L.put(36, 48, "prop", "model=rock_largeB;size=2.5")
L.put(23, 48, "prop", "model=mushroom_redTall;size=1.5")
L.put(35, 51, "nut"); L.put(23, 56, "nut")
L.put(32, 47, "checkpoint")

# ---------- cartão 64A: cripta de lava (opcional) ----------
L.put(25, 21, "checkpoint")
L.entity(25, 15.5, "mood", "theme=volcano;w=24;h=8;d=14;dark=0.6;music=volcano", y=0)
tower_over(L, 26, 20, 270, 0.0, "itempickup", "id=magnet", n=4, crumbles=2, kind="lava")
L.entity(25.5, 14, "lava", "size=9x6", y=0)
L.entity(22, 11, "chest", "kind=nut;amount=6", y=0)
L.put(22, 21, "brazier"); L.put(28, 21, "brazier")
L.put(23, 19, "ghost")
L.put(22, 13, "prop", "model=rock_tallC;size=2.5")

# ---------- cartão 64A: praça, terraço e toca mais vivos ----------
L.put(30, 25, "lever", "signal=luz")
for r, c in ((23, 26), (23, 34), (35, 33), (29, 40)):
    L.put(r, c, "brazier", "signal=luz")
L.put(28, 32, "mole")
L.put(25, 29, "crab")
L.put(5, 27, "spitter", "shoot=goo;every=4;range=12")
L.put(6, 29, "prop", "model=rock_largeA;size=2")
L.entity(31, 42, "flameline", "n=4;spacing=1.2;on=1.2;off=2.4;wave=0.3", y=0, yaw=90)
L.put(34, 50, "twins")
L.entity(27, 49, "bomber", "every=4", y=0)
L.put(24, 46, "torch"); L.put(36, 56, "torch")
for r, c, m in ((36, 39, "rock_tallD"), (22, 52, "mushroom_redGroup"), (35, 47, "rock_largeC"), (11, 57, "rock_tallA"),
                (5, 47, "mushroom_tanTall"), (36, 30, "mushroom_redGroup")):
    L.put(r, c, "prop", f"model={m};size=2")

# ---------- missões (6, tipos alternados) ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("subida", ("checkpoint:*", 2, "flag"))
L.mission("torre", ("collect:gear", 1, "gear"))
L.mission("ponte", ("checkpoint:*", 3, "flag"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))
finish(L)
