"""caverna-3 "Abismo das Plataformas": plataformas que andam sobre o abismo com pedras que caem em degraus e estalactites na sala leste.

Planta: nave no canto nordeste; túnel para oeste até o salão da patrulha; corredor e escada
(8 degraus) até a beira do abismo; quatro plataformas e três ilhas de madeira levam ao lado
leste (sala da casa em ruínas, outra patrulha); a volta é por uma escada de mão única que
desce até o salão da nave. O abismo é buraco de verdade: cair volta ao último ponto seguro.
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

L = Level("caverna-3", "Abismo das Plataformas", "cave", 60, 40)

# ---------- chão ----------
L.fill(1, 1, 38, 58, 9)                      # massa de rocha
L.fill(3, 46, 12, 57, 0)                     # sala da nave
L.fill(7, 30, 9, 45, 0)                      # túnel
L.fill(3, 14, 14, 29, 0)                     # salão da patrulha
L.fill(8, 8, 10, 13, 0)                      # corredor oeste
L.stairs(11, 8, 19, 10, 0, 8, along="r")     # escada até a beira do abismo
L.fill(20, 8, 22, 15, 8)                     # beira oeste
L.mark(19, 16, 35, 44, ".")                  # abismo (rocha em volta de todos os lados)
L.fill(32, 45, 34, 46, 8)                    # beira leste
L.fill(26, 47, 37, 57, 8)                    # sala da casa em ruínas
L.stairs(25, 51, 13, 53, 8, 2, along="r")    # volta: desce até 2 e cai 2 degraus na sala da nave

moat(L)                                      # rocha só onde o pulo não alcança
# cartão 64A: escada escondida da beira oeste até o lago subterrâneo (altura 4, longe do topo da rocha)
L.fill(23, 9, 23, 10, 7); L.fill(24, 9, 24, 10, 6); L.fill(25, 9, 25, 10, 5)
L.fill(24, 8, 24, 8, 9); L.fill(24, 11, 24, 11, 9)   # rocha dos lados do degrau: o abismo segue sem chão
L.fill(26, 3, 34, 12, 4)                     # sala do lago

# ---------- sala da nave ----------
L.spawn(9, 49, yaw=270)
L.line(7, 49, 7, 55, "nut", every=2)         # missão 1
L.put(4, 55, "rocket", "tilt=75")
L.put(6, 53, "zone", "id=nave;w=5;h=4;d=5")
L.put(11, 54, "prop", "model=rock_tallA;size=3")
L.put(4, 48, "prop", "model=mushroom_redGroup;size=1.5")
L.put(11, 50, "nut"); L.put(5, 51, "nut")
L.put(8, 46, "checkpoint")

# ---------- túnel ----------
L.entity(8, 37.5, "tunnel", "w=6;d=32;h=3;yaw=90")
L.line(8, 32, 8, 36, "nut", every=2)
L.put(8, 40, "gear")
L.put(7, 43, "chest", "kind=nut;amount=8")
L.put(9, 34, "creature", "species=frog;behavior=jumper;roam=2")

# ---------- salão da patrulha ----------
L.put(8, 28, "checkpoint")
L.put(5, 26, "pen", "radius=3")
L.put(13, 18, "creature", "species=mole;behavior=wander;roam=3")
L.put(5, 17, "creature", "species=bat;behavior=shy;roam=3")
L.put(12, 26, "creature", "species=frog;behavior=jumper;roam=2")
L.put(12, 22, "patrol", "look=hooded;speed=2.6;sight=7;leash=10;path=-10,0|-10,12|0,12|0,0")
L.line(4, 15, 4, 24, "nut", every=3)
L.line(14, 15, 14, 27, "nut", every=3)
L.put(9, 24, "nut"); L.put(8, 20, "nut")
L.put(3, 22, "prop", "model=rock_largeA;size=2.5")
L.put(13, 28, "prop", "model=mushroom_tan;size=1.5")

# ---------- corredor e escada ----------
L.put(9, 11, "checkpoint")
L.put(10, 8, "nut")
L.put(12, 9, "checkpoint")
L.put(14, 9, "nut"); L.put(16, 10, "nut"); L.put(18, 8, "nut")

# ---------- beira oeste, plataformas e ilhas (tudo na altura 8) ----------
L.put(21, 10, "checkpoint")
L.put(20, 12, "nut"); L.put(22, 12, "nut")
L.entity(21, 15, "platform", "dx=18;dy=0;dz=-8;seconds=4;wait=1.5;w=3;d=3", y=8)
L.entity(25, 24, "deck", "w=4;d=4;look=stone;rail=true", y=8)
L.entity(25, 24, "nut", y=8)
# rio de pedras que caem (primeira `crumble` do mundo está na caverna-1; aqui em degraus na diagonal)
for r, c in ((26, 26.3), (27, 28.4), (28, 30.2)):
    L.entity(r, c, "crumble", "w=2.5;d=2.5;delay=2;respawn=3", y=8)
    L.entity(r, c, "nut", y=9)
L.entity(29, 32, "deck", "w=4;d=4;look=stone;rail=true", y=8)
L.entity(29, 31.5, "gear", y=8)
L.entity(28, 33, "nut", y=8)
L.entity(29, 33.5, "platform", "dx=11;dy=0;dz=-6;seconds=4;wait=1.5;w=3;d=3", y=8)
L.entity(32, 39, "deck", "w=4;d=4;look=stone;rail=true", y=8)
L.entity(32, 38.5, "nut", y=8)
L.entity(32, 40.5, "platform", "dx=11;dy=0;dz=-2;seconds=4;wait=1.5;w=3;d=3", y=8)
# ilha escondida, só para quem se aventura pela plataforma extra
L.entity(30.5, 32, "platform", "dx=-2;dy=0;dz=-7;seconds=3;wait=2;w=3;d=3", y=8)
L.entity(34, 31, "deck", "w=3;d=3;look=stone;rail=true", y=8)
L.entity(34, 31, "secret", "id=caverna_foguete", y=8)
L.entity(34, 32, "heart", "", y=8)

# ---------- beira leste e sala da casa ----------
L.put(33, 47, "checkpoint")
L.put(34, 50, "nut"); L.put(32, 50, "nut")
L.entity(31, 53, "house", "w=6;d=6;h=3;look=ruin;door=s", y=8)
L.put(31, 53, "gear")
L.put(30, 52, "nut"); L.put(30, 54, "nut")
L.put(28, 49, "chest", "kind=nut;amount=10")
L.put(27, 55, "creature", "species=mole;behavior=wander;roam=2")
L.put(37, 57, "heart")
L.put(36, 49, "creature", "species=bat;behavior=shy;roam=3")
for r, c in ((29, 56), (34, 52), (36, 56)):
    L.put(r, c, "icicle", "h=3.2")       # sala larga: dá para desviar
L.line(37, 48, 37, 56, "nut", every=4)
L.put(27, 57, "prop", "model=rock_tallC;size=3")
L.put(28, 52, "checkpoint")
L.put(22, 52, "nut"); L.put(18, 52, "nut"); L.put(15, 52, "nut")
L.put(20, 53, "checkpoint")

# ---------- cartão 64A: lago subterrâneo, passagem secreta, vilões ----------
# A parede no alto da escada desliza quando a criança encosta; lá embaixo, o lago de cristal com baú e coração.
L.entity(22.6, 9.5, "secretdoor", "w=4;h=2.6;span=0;look=rock", y=8, yaw=180)
L.entity(30.5, 7.5, "cavepart", "kind=lake;w=18;d=16;open=n;mood=cave")
L.put(29, 5, "chest", "kind=nut;amount=12")
L.put(32, 10, "heart")
L.line(27, 4, 27, 12, "nut", every=4)
# vilões: fantasma no salão da patrulha e javali de lata na sala da casa
L.put(5, 20, "ghost")
L.put(33, 50, "charger")

# ---------- missões (6, tipos alternados) ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("subida", ("checkpoint:*", 2, "flag"))
L.mission("ilhas", ("collect:gear", 1, "gear"))
L.mission("volta", ("checkpoint:*", 3, "flag"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))
kit64a.save(L, items=["magnet", "jetpack", "icegun", "boomerang"])
