"""floresta-4 "Noite na Floresta": uma ESPIRAL de corredores entre paredes de pedra, de fora para dentro: campina
com lenha, lagoa com folhas, ruína com lama e encapuzado, campina da fogueira e, no centro, o salão do disco voador
com os alienzinhos, o cervo e a torre de cipó (vinewall) de onde uma tirolesa volta à nave."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("floresta-4", "Noite na Floresta", "night", 80, 50)
WALL = 9   # com só dígitos no mapa, '9' é parede: ninguém sobe


def zip_to(r0, c0, r1, c1):
    """Argumentos dx;dz de uma tirolesa que sai da célula (r0, c0) e chega à (r1, c1)."""
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return f"dx={x1 - x0:g};dz={z1 - z0:g}"


# --- chão: bloco de parede com a espiral escavada ---
L.fill(8, 14, 41, 65, WALL)
L.fill(8, 14, 13, 65, 0)         # anel de fora, lado norte
L.fill(36, 14, 41, 65, 0)        # lado sul (começo)
L.fill(8, 14, 30, 19, 0)         # lado oeste (para antes de chegar ao começo)
L.fill(8, 60, 41, 65, 0)         # lado leste
L.fill(23, 20, 25, 21, 0)        # porta para o anel de dentro
L.fill(16, 22, 26, 26, 0)        # anel de dentro, oeste
L.fill(16, 22, 20, 57, 0)        # norte
L.fill(16, 53, 33, 57, 0)        # leste
L.fill(29, 34, 33, 57, 0)        # sul (para antes de fechar o anel)
L.fill(27, 38, 28, 41, 0)        # porta para o salão
L.fill(23, 29, 26, 50, 0)        # salão do disco voador

# --- T1: campina de partida (plana), lenha à vista ---
L.spawn(39, 17, yaw=90)
L.put(41, 15, "rocket", "tilt=75")
L.put(37, 18, "zone", "id=motor;w=4;h=3;d=4")
L.put(39, 21, "checkpoint")                                  # começo do trecho 1
L.line(39, 23, 39, 31, "nut", every=2)
L.put(38, 26, "collectible", "kind=wood")
L.put(40, 33, "collectible", "kind=wood")
L.put(37, 38, "collectible", "kind=wood")
L.put(38, 44, "creature", "species=bunny;behavior=wander;roam=3")
L.put(40, 50, "creature", "species=hedgehog;behavior=wander;roam=2")
L.fill(43, 38, 43, 40, 0)                                    # beiral ao sul, depois de um vão de 1 célula
L.put(43, 39, "heart")

# --- T2: lagoa, com folhas de vitória-régia ---
L.put(34, 62, "checkpoint")                                  # começo do trecho 2
L.put(35, 60, "collectible", "kind=wood")
L.mark(18, 61, 30, 64, "~")
for c in (61, 62, 63, 64):
    L.entity(24, c, "lilypad", "r=1.2;sink=3", y=0)
    L.entity(24, c, "nut", "", y=0.3)
L.line(21, 60, 31, 60, "nut", every=3)
L.put(26, 65, "gear")
L.fill(30, 67, 30, 67, 0)                                    # beiral a leste, depois de um vão de 1 célula
L.put(30, 67, "heart")
L.put(15, 62, "checkpoint")
L.put(12, 62, "creature", "species=squirrel;behavior=shy;roam=2")
L.put(14, 64, "collectible", "kind=wood")

# --- T3: ruína, lama e o encapuzado ---
L.put(10, 60, "checkpoint")                                  # começo do trecho 3
L.entity(10, 44, "house", "w=6;d=6;h=3;look=ruin;door=s", y=0)
L.entity(10, 44, "chest", "kind=nut;amount=10", y=0)
L.put(9, 43, "gear")
L.put(12, 52, "collectible", "kind=wood")
L.put(11, 32, "mud", "size=3x3")
L.put(11, 31, "nut"); L.put(11, 33, "nut"); L.put(10, 32, "nut")
L.entity(11, 38, "chaser", "look=hooded;speed=3.5;sight=8;leash=14;hp=1")
L.put(9, 50, "hooded", "radius=1.8;roam=3")
L.put(12, 24, "hooded", "radius=1.8;roam=3")
L.put(12, 20, "collectible", "kind=wood")
L.line(14, 16, 28, 16, "nut", every=3)
L.put(10, 17, "creature", "species=bunny;behavior=wander;roam=2")

# --- T4: anel de dentro, campina da fogueira ---
L.put(24, 24, "checkpoint")                                  # começo do trecho 4
L.put(18, 38, "campfire", "need=6;radius=2.5")
L.put(20, 24, "collectible", "kind=wood")
L.put(18, 48, "checkpoint")
L.line(18, 26, 18, 34, "nut", every=2)
L.put(26, 55, "creature", "species=fox;behavior=shy;roam=3")
L.put(24, 55, "hooded", "radius=1.8;roam=3")
L.line(31, 52, 31, 38, "nut", every=3)
L.put(31, 36, "gear")

# --- T5: salão do disco voador, cervo, cercado e a torre de cipó ---
L.put(25, 40, "checkpoint")                                  # começo do trecho 5
L.put(24, 44, "pen", "radius=3")
L.put(24, 35, "creature", "species=alien;behavior=wander;roam=3")
L.put(25, 47, "creature", "species=alien;behavior=wander;roam=3")
L.put(26, 33, "creature", "species=alien;behavior=jumper;roam=2")
L.entity(25, 36, "hider", "near=3.5;speed=7;spots=6:0|12:0|18:0", y=0)
L.put(24, 48, "saucer", "radius=3")
L.entity(24, 30, "vinewall", "height=8;yaw=90", y=0)
L.entity(24, 31.5, "deck", "w=4;d=4;rail=true;posts=true", y=8)
L.entity(24, 31.5, "secret", "id=floresta_molas", y=8)
L.entity(25, 31.5, "gear", "", y=8.2)
L.entity(24, 31.5, "zipline", zip_to(24, 31.5, 40, 20) + ";dy=-8;speed=9;rise=6.5;endrise=6", y=8)   # volta à nave

# --- missões ---
L.mission("lenha", ("collect:wood", 6, "nut"))
L.mission("fogueira", ("signal:fire_strong", 1, "star"))
L.mission("anel", ("checkpoint:*", 6, "flag"))
L.mission("aliens", ("deliver:alien", 3, "paw"))
L.mission("cervo", ("signal:deer_friend", 1, "paw"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
L.save()
