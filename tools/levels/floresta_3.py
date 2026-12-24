"""floresta-3 "Nas Copas": quatro ILHAS em diagonal, do sudoeste ao nordeste, sem chão entre elas. Cada ilha pede um jeito
de passar: cipó + tirolesa (1 para 2), troncos podres sobre o vazio (2 para 3), mola até a ilha alta (3 para 4); no fim,
torre de cipó e uma tirolesa longa de volta à nave. vinewall, crumble e mud (esta, só em chão firme) aparecem aqui."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

L = Level("floresta-3", "Nas Copas", "forest", 60, 40)


def zip_to(r0, c0, r1, c1):
    """Argumentos dx;dz de uma tirolesa que sai da célula (r0, c0) e chega à (r1, c1)."""
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return f"dx={x1 - x0:g};dz={z1 - z0:g}"


# --- chão: quatro ilhas, nunca na mesma fileira nem na mesma coluna (só o alto ou os pulos ligam) ---
L.fill(30, 3, 37, 16, 0)            # I1 sudoeste (nave)
L.fill(20, 20, 27, 33, 0)           # I2
L.fill(10, 37, 17, 46, 0)           # I3
L.fill(3, 48, 8, 57, 5)             # I4, alta: só a mola chega

# --- I1: nave, cipó e tirolesa ---
L.spawn(35, 6, yaw=90)
L.put(36, 3, "rocket", "tilt=75")
L.put(32, 6, "zone", "id=motor;w=4;h=3;d=4")
L.put(35, 9, "checkpoint")                                  # começo da ilha 1
L.line(35, 8, 35, 14, "nut", every=2)                       # 4 porcas à vista
L.put(33, 4, "creature", "species=hedgehog;behavior=wander;roam=2")
L.put(31, 11, "gear")
L.entity(33, 14, "vinewall", "height=6;yaw=0", y=0)         # o cipó: sozinho, sobe até a deck
L.entity(32, 14, "deck", "w=4;d=4;rail=true;posts=true", y=6)
L.entity(32, 14, "checkpoint", "", y=6)
L.entity(32, 14, "zipline", zip_to(32, 14, 24, 22) + ";dy=-6;speed=7;rise=0.5", y=6)   # voa para a ilha 2
L.fill(39, 8, 39, 10, 0); L.mark(38, 8, 38, 10, ".")        # beiral ao sul, depois de um vão de 1 célula
L.put(39, 9, "heart")

# --- I2: lama, cercado e troncos podres para a ilha 3 ---
L.put(25, 23, "checkpoint")                                  # começo da ilha 2
L.put(23, 26, "mud", "size=3x3")                             # lama: porcas em cima, chão limpo em volta
L.put(23, 25, "nut"); L.put(23, 27, "nut"); L.put(22, 26, "nut")
L.put(26, 30, "pen", "radius=3")
L.put(21, 23, "creature", "species=bunny;behavior=wander;roam=3")
L.put(25, 28, "creature", "species=squirrel;behavior=shy;roam=3")
L.entity(22, 30, "house", "w=4;d=4;h=3;look=cabin;door=s", y=0)
L.entity(22, 30, "chest", "kind=nut;amount=8", y=0)
L.line(27, 21, 27, 28, "nut", every=2)
L.put(26, 22, "gear")
L.put(21, 32, "checkpoint")                                  # antes do vazio
L.entity(19.7, 34.0, "crumble", "w=2.5;d=2.5;delay=1;respawn=4", y=0)
L.entity(18.6, 35.0, "crumble", "w=2.5;d=2.5;delay=1;respawn=4", y=0)
L.entity(17.5, 36.0, "crumble", "w=2.5;d=2.5;delay=1;respawn=4", y=0)
L.entity(19.7, 34.0, "nut", "", y=0.4)
L.entity(18.6, 35.0, "nut", "", y=0.4)

# --- I3: patrulha, casa na árvore e mola ---
L.put(16, 38, "checkpoint")                                  # começo da ilha 3
L.entity(13, 41, "patrol", "look=deer;speed=3;sight=7;leash=12;hp=1;path=6,0|6,-6|0,-6|0,0")
L.put(14, 44, "creature", "species=fox;behavior=shy;roam=3")
L.line(16, 40, 16, 45, "nut", every=2)
L.entity(15, 38, "vinewall", "height=4;yaw=0", y=0)
L.entity(13.5, 38, "deck", "w=4;d=4;rail=true;posts=true", y=4)
L.entity(13.5, 39, "secret", "id=floresta_capa", y=4)
L.entity(13.5, 38, "heart", "", y=4)
L.put(11, 44, "checkpoint")
L.put(17, 43, "gear")                                  # no pé da mola
L.put(10, 46, "spring", "height=7")                         # lança para a ilha 4

# --- I4: torre de cipó e tirolesa longa de volta à nave ---
L.put(6, 50, "checkpoint")                                   # começo da ilha 4
L.line(7, 49, 7, 56, "nut", every=2)
L.put(4, 55, "gear")
L.fill(1, 52, 1, 54, 0); L.mark(2, 52, 2, 54, ".")          # beiral ao norte, depois de um vão de 1 célula
L.put(1, 53, "heart")
L.entity(5, 52, "vinewall", "height=4;yaw=0", y=5)
L.entity(4, 52, "deck", "w=4;d=4;rail=true;posts=true", y=9)
L.entity(4, 52, "zipline", zip_to(4, 52, 34, 11) + ";dy=-9;speed=9", y=9)    # de volta à nave

# --- cartão 64A: lampião das copas, cogumelo que quica, vilões ---
# Lampião na beira oeste da ilha 4: aceso, pedras sobem sobre o vazio até uma laje com baú (cair custa um coração).
L.entity(5, 48, "lantern", "n=4;step=2.5;rise=0.5", y=5, yaw=270)
L.entity(5, 41.3, "deck", "w=3;d=3;look=wood;rail=true;posts=true", y=7.3)
L.entity(4.6, 41, "chest", "kind=nut;amount=12", y=7.3)
L.entity(5.6, 41.6, "heart", y=7.3)
# cogumelo de gelatina na ponta oeste da ilha 2: quicando, dá para cair numa tábua com porcas
L.put(21, 21, "bouncy", "size=2x2;height=4")
L.entity(21, 18.6, "deck", "w=3;d=3;look=wood", y=3.2)
for dr in (-0.6, 0.6):
    L.entity(21 + dr, 18.6, "nut", y=3.5)
# vilões: o grandão de duas caras na ilha da nave e um pássaro-bomba sobre a ilha 2
L.put(37, 14, "twins")
L.put(24, 31, "bomber", "every=4")

# --- missões ---
L.mission("andar", ("collect:nut", 5, "nut"))
L.mission("bolha", ("bubble:bunny", 1, "bubble"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("copas", ("checkpoint:*", 6, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
kit64a.save(L, items=["magnet", "jetpack", "icegun"])
