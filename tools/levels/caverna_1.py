"""caverna-1 "Boca da Caverna": lanterna no escuro, túnel, toupeiras e morcegos.

Planta: a nave caída a oeste; túnel comprido para leste até o salão dos bichos;
escadaria de 8 degraus para o mirante; troncos e ponte de corda até as ruínas;
escada de volta para a nave. Rocha (altura 9) em volta de tudo, como parede de gruta.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level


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

L = Level("caverna-1", "Boca da Caverna", "cave", 60, 40)

# ---------- chão ----------
L.fill(1, 1, 38, 58, 9)                  # massa de rocha
L.fill(24, 3, 37, 18, 0)                 # entrada, com a nave
L.fill(32, 19, 34, 36, 0)                # corredor e túnel
L.fill(22, 37, 38, 52, 0)                # salão dos bichos
L.mark(22, 47, 33, 47, ".")              # rachadura de 1 célula no salão (começa na rocha)
L.fill(28, 30, 31, 31, 0)                # nicho escondido ao lado do túnel
L.stairs(21, 40, 13, 43, 0, 8, along="r")  # escadaria: 8 degraus
L.fill(6, 28, 12, 43, 8)                 # mirante oeste
L.fill(6, 44, 12, 46, 6)                 # vala dos troncos (2 abaixo)
L.fill(6, 47, 12, 53, 8)                 # mirante leste
L.fill(6, 22, 12, 27, 6)                 # vala da ponte (2 abaixo)
L.fill(6, 10, 12, 21, 8)                 # ruínas
L.stairs(13, 12, 23, 15, 8, 0, along="r")  # escada de volta para a entrada

moat(L)                                      # rocha só onde o pulo não alcança

# ---------- peças ----------
L.spawn(35, 5, yaw=60)
L.line(35, 8, 35, 14, "nut", every=2)    # missão 1, à vista de quem nasce
L.put(27, 4, "rocket", "tilt=75")
L.put(28, 7, "zone", "id=nave;w=5;h=4;d=5")
L.put(26, 10, "prop", "model=rock_tallA;size=3")
L.put(36, 16, "prop", "model=mushroom_redGroup;size=1.5")
L.put(25, 16, "prop", "model=rock_largeB;size=2.5")
L.put(30, 5, "nut"); L.put(31, 8, "nut"); L.put(29, 13, "nut")

# corredor e túnel
L.put(33, 20, "checkpoint")
L.entity(33, 29.5, "tunnel", "w=6;d=28;h=3;yaw=90")
L.line(33, 24, 33, 30, "nut", every=2)
L.put(32, 33, "chest", "kind=nut;amount=10")
L.put(34, 34, "creature", "species=mole;behavior=wander;roam=2")
L.put(32, 22, "prop", "model=mushroom_tanTall;size=1.5")
# nicho escondido
L.put(29, 30, "secret", "id=caverna_capacete")
L.put(28, 31, "nut"); L.put(30, 31, "nut"); L.put(31, 30, "nut")

# salão dos bichos
L.put(33, 38, "checkpoint")
L.put(35, 40, "powerup", "stat=magnet")
L.line(25, 39, 25, 45, "nut")
L.line(37, 39, 37, 45, "nut", every=2)
L.line(28, 38, 32, 38, "nut", every=2)
L.put(27, 41, "creature", "species=mole;behavior=wander;roam=3")
L.put(36, 43, "creature", "species=mole;behavior=wander;roam=3")
L.put(30, 43, "creature", "species=bat;behavior=shy;roam=3")
L.put(35, 50, "creature", "species=frog;behavior=jumper;roam=2")
L.put(30, 50, "pen", "radius=3")
L.put(24, 51, "nut"); L.put(37, 51, "nut")
L.put(38, 38, "prop", "model=rock_tallC;size=3")
L.put(23, 50, "prop", "model=rocksTall;size=2.5")

# escadaria e mirante oeste
L.put(22, 42, "checkpoint")
L.put(19, 41, "nut"); L.put(17, 42, "nut"); L.put(15, 41, "nut"); L.put(14, 43, "nut")
L.put(11, 41, "checkpoint")
L.line(8, 30, 8, 38, "nut", every=2)
L.line(11, 31, 11, 37, "nut", every=2)
L.put(6, 40, "prop", "model=rock_tallE;size=3")

# troncos para o mirante leste
L.entity(9, 44, "stumps", "count=3;gap=2;rise=0;radius=0.6;h=6;yaw=90", y=8)
L.put(12, 45, "spring", "height=4")
L.put(9, 50, "gear")
L.put(7, 49, "nut"); L.put(11, 49, "nut"); L.put(7, 52, "nut"); L.put(11, 52, "nut")
L.put(6, 50, "prop", "model=mushroom_redTall;size=1.5")

# ponte de corda para as ruínas
L.put(9, 30, "checkpoint")
L.entity(9, 27, "ropebridge", "length=11;width=1.4;yaw=270", y=8)
L.put(12, 27, "spring", "height=4")
L.put(9, 19, "checkpoint")

# ruínas
L.entity(9, 14, "house", "w=6;d=6;h=3;look=ruin;door=l", y=8)
L.put(9, 14, "gear")
L.put(8, 13, "nut"); L.put(10, 15, "nut"); L.put(10, 13, "nut")
L.put(7, 11, "gear")
L.line(12, 11, 12, 20, "nut", every=2)
L.put(7, 19, "creature", "species=frog;behavior=jumper;roam=2")
L.put(11, 18, "creature", "species=bat;behavior=shy;roam=3")
L.put(16, 13, "nut"); L.put(19, 14, "nut"); L.put(22, 13, "nut")
L.put(26, 14, "checkpoint")

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("corredor", ("checkpoint:*", 2, "flag"))
L.mission("salao", ("collect:nut", 10, "magnet"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("subida", ("checkpoint:*", 2, "flag"))
L.mission("troncos", ("collect:gear", 1, "gear"))
L.mission("ponte", ("checkpoint:*", 2, "flag"))
L.mission("ruinas", ("collect:nut", 8, "nut"))
L.mission("mais_bichos", ("deliver:*", 2, "paw"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))
L.save()
