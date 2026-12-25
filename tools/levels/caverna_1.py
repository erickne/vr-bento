"""caverna-1 "Boca da Caverna": percurso em ANEL em volta de um maciço de rocha, com seis trechos.

Forma: anel no sentido horário. Nave no sudoeste -> corredor sul (pedras que caem) -> salão dos bichos (sudeste)
-> escadaria e saliência das estalactites (leste) -> faixa norte com troncos e ponte de corda -> ruínas (noroeste)
-> escada de volta à nave. O maciço do meio e as paredes de rocha (altura 9) impedem de cortar caminho.
Peças novas, cada uma sozinha e com volta segura: `crumble` (corredor sul: se cair, cai numa vala com molas) e
`icicle` (saliência larga: dá para desviar).
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a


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
L.fill(1, 1, 38, 58, 9)                  # massa de rocha (o maciço do meio fica assim)
L.fill(29, 3, 37, 15, 0)                 # T1: entrada, com a nave
L.fill(32, 16, 35, 16, 1)                # T2: corredor sul, 2 degraus acima da entrada
L.fill(32, 17, 35, 32, 2)
L.fill(32, 33, 35, 33, 1)
L.fill(32, 22, 35, 26, 0)                # vala das pedras que caem (2 abaixo, com molas para sair)
L.fill(28, 29, 31, 31, 2)                # nicho escondido (item secreto)
L.fill(24, 34, 37, 53, 0)                # T3: salão dos bichos
L.fill(20, 36, 23, 39, 3)                # nicho do coração (só por mola)
L.stairs(13, 47, 23, 52, 8, 0, along="r")  # T4: escadaria, 8 degraus
L.fill(4, 44, 12, 57, 8)                 # T4: saliência das estalactites
L.fill(4, 39, 12, 43, 8)
L.fill(4, 36, 12, 38, 6)                 # T5: vala dos troncos (2 abaixo)
L.fill(4, 30, 12, 35, 8)
L.fill(4, 24, 12, 29, 6)                 # vala da ponte de corda (2 abaixo)
L.fill(4, 8, 12, 23, 8)                  # T6: ruínas
L.stairs(13, 8, 28, 13, 8, 0, along="r")   # escada de volta: 8 degraus

moat(L)                                  # rocha só onde o pulo não alcança

# ---------- T1: entrada e nave (plano e simples) ----------
L.spawn(34, 5, yaw=60)
L.line(34, 8, 34, 14, "nut", every=2)    # missão 1, à vista de quem nasce
L.put(30, 4, "rocket", "tilt=75")
L.put(31, 8, "zone", "id=nave;w=5;h=4;d=5")
L.put(36, 13, "prop", "model=rock_tallA;size=3")
L.put(30, 13, "prop", "model=mushroom_redGroup;size=1.5")
L.put(36, 9, "nut"); L.put(32, 12, "nut")
L.put(33, 15, "checkpoint")

# ---------- T2: corredor das pedras que caem (primeira `crumble`, sozinha) ----------
L.put(33, 18, "checkpoint")
L.line(33, 17, 33, 20, "nut", every=3)
L.put(33, 23, "spring", "height=4")      # saída da vala, se a pedra cair
L.put(34, 25, "spring", "height=4")
for c, nut_y in ((22.6, 3.0), (24.5, 3.0), (26.4, 3.0)):
    L.entity(33.5, c, "crumble", "w=2.5;d=6;delay=1.5;respawn=3", y=2)
    L.entity(33.5, c, "nut", "", y=nut_y)
L.put(33, 28, "checkpoint")
L.put(34, 30, "creature", "species=mole;behavior=wander;roam=2")
L.entity(33.5, 31, "tunnel", "w=6;d=8;h=3;yaw=90", y=2)
L.put(32, 31, "chest", "kind=nut;amount=10")
L.put(35, 30, "nut")
# nicho escondido ao lado do corredor
L.put(29, 30, "secret", "id=caverna_capacete")
L.put(28, 31, "nut"); L.put(30, 29, "nut")

# ---------- T3: salão dos bichos ----------
L.put(33, 35, "checkpoint")
L.put(35, 38, "powerup", "stat=magnet")
L.line(26, 36, 26, 44, "nut", every=2)
L.line(36, 40, 36, 46, "nut", every=2)
L.put(28, 42, "creature", "species=mole;behavior=wander;roam=3")
L.put(35, 43, "creature", "species=mole;behavior=wander;roam=3")
L.put(30, 45, "creature", "species=bat;behavior=shy;roam=3")
L.put(34, 50, "creature", "species=frog;behavior=jumper;roam=2")
L.put(29, 50, "pen", "radius=3")
L.put(25, 52, "nut"); L.put(36, 52, "nut"); L.put(31, 37, "nut")
L.put(37, 36, "prop", "model=rock_tallC;size=3")
L.put(25, 47, "prop", "model=rocksTall;size=2.5")
L.put(25, 38, "spring", "height=4")      # leva ao nicho do coração
L.put(21, 37, "heart")
L.put(22, 38, "nut")

# ---------- T4: escadaria e saliência das estalactites (primeira `icicle`, sozinha) ----------
L.put(23, 49, "checkpoint")
L.put(21, 49, "nut"); L.put(18, 50, "nut"); L.put(15, 49, "nut")
L.put(12, 50, "checkpoint")
for r, c in ((6, 49), (9, 52), (6, 54)):
    L.put(r, c, "icicle", "h=3.2")       # saliência de 9 fileiras de largura: dá para desviar
L.line(11, 46, 11, 56, "nut", every=2)
L.put(5, 56, "gear")
L.put(8, 46, "creature", "species=bat;behavior=shy;roam=3")
L.put(5, 45, "prop", "model=rock_tallE;size=3")

# ---------- T5: faixa norte, troncos e ponte de corda ----------
L.put(8, 41, "checkpoint")
L.put(6, 40, "nut"); L.put(10, 40, "nut")
L.entity(8, 36, "stumps", "count=3;gap=2;rise=0;radius=0.6;h=6;yaw=90", y=8)
L.put(12, 37, "spring", "height=4")
L.put(10, 37, "heart")                   # no fundo da vala: desvio
L.put(8, 33, "checkpoint")
L.line(5, 31, 11, 31, "nut", every=3)
L.put(7, 33, "creature", "species=frog;behavior=jumper;roam=2")
L.entity(8, 29, "ropebridge", "length=11;width=1.4;yaw=270", y=8)
L.put(12, 27, "spring", "height=4")
L.put(10, 26, "heart")                   # fundo da vala da ponte

# ---------- T6: ruínas e volta ----------
L.put(8, 22, "checkpoint")
L.entity(8, 16, "house", "w=6;d=6;h=3;look=ruin;door=l", y=8)
L.put(8, 16, "gear")
L.put(7, 15, "nut"); L.put(9, 17, "nut"); L.put(9, 15, "nut")
L.put(5, 10, "gear")
L.put(11, 20, "pen", "radius=3")
L.put(10, 12, "creature", "species=bat;behavior=shy;roam=3")
L.put(6, 19, "creature", "species=frog;behavior=jumper;roam=2")
L.line(12, 10, 12, 20, "nut", every=2)
L.put(15, 10, "checkpoint")
L.put(18, 11, "nut"); L.put(22, 10, "nut"); L.put(26, 12, "nut")

# ---------- cartão 64A: poço do lampião, chamas, gongo e vilões da caverna ----------
# Poço do lampião: um fosso na rocha ao lado do nicho do coração. Acender o lampião faz aparecer pedras
# sobre o fosso, subindo; troncos levam a uma laje alta com baú. Cair no poço volta à bandeira (um coração).
kit64a.pit(L, 16, 24, 23, 35)
L.entity(22, 36, "lantern", "n=5;step=2.5;rise=0.6", y=3, yaw=270)
L.entity(22, 28.4, "stumps", "count=2;gap=2.2;rise=0.6;radius=0.6;h=5;yaw=270", y=6.5)
L.entity(21.5, 25.5, "deck", "w=3;d=4;look=stone;rail=true", y=7.5)
L.entity(21, 25.5, "chest", "kind=nut;amount=12", y=7.5)
L.entity(22.5, 25.5, "heart", y=7.5)
L.entity(20, 36, "torch"); L.entity(23, 39, "torch")
# Ruínas: uma fileira de chamas que acendem em onda protege a engrenagem do canto (dá para dar a volta).
L.entity(6, 8.6, "flameline", "n=5;spacing=1.5;on=1.5;off=2.2;wave=0.3", yaw=90)
# Salão: o gongo acende dois braseiros.
L.put(36, 48, "gong", "signal=gong")
L.put(27, 48, "brazier", "signal=gong"); L.put(27, 52, "brazier", "signal=gong")
L.entity(33, 19, "torch"); L.entity(34, 27, "torch")
# Vilões: fantasma de lençol nas ruínas (só anda se ninguém olha) e uma toupeira no chão de terra do salão.
L.put(7, 12, "ghost")
L.put(32, 46, "mole")

# ---------- missões (6, tipos alternados) ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("pedras", ("checkpoint:*", 2, "flag"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("saliencia", ("collect:gear", 1, "gear"))
L.mission("troncos", ("checkpoint:*", 3, "flag"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))
# ---------- cartão 106: a mochila a jato logo na fase 3 ----------
# Pedestal com luz no caminho das nozes, à vista de quem nasce; ao lado, um pilar alto demais para o pulo
# (5 m) com três nozes em cima: o primeiro lugar que pede a mochila.
L.entity(33, 10, "itempickup", "id=jetpack")
L.entity(29, 11, "block", "w=3;h=5;d=3")
L.entity(29, 10.5, "nut", y=6); L.entity(29, 11, "nut", y=6); L.entity(29, 11.5, "nut", y=6)
kit64a.save(L, items=["jetpack"])
