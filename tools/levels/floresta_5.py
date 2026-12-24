"""floresta-5 "Oficina do Pulo Duplo": uma TORRE no meio (pirâmide de degraus de 2 que só o pulo duplo sobe), cercada
por um anel de pedra e quatro quadrantes em cruz, ligados em roda: nave (vala), oficina e lama, brejo com folhas e
troncos podres, acampamento do ladrão e cipó. Só do último quadrante se entra na torre; no topo, tirolesa de volta.

Cartão 64A: espinheiro no quadrante da nave com troncos e pedras que caem até a pistola de tinta (opcional);
vila nas árvores no quadrante sul-leste; bola gigante no corredor norte; macaco no alto do cipó, sapo-robô,
javali de lata, planta-canhão, gêmeos e pássaro-drone espalhados pelos quadrantes."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over, pool

L = Level("floresta-5", "Oficina do Pulo Duplo", "forest", 80, 50)
WALL = 9   # com só dígitos no mapa, '9' é parede: ninguém sobe


def zip_to(r0, c0, r1, c1):
    """Argumentos dx;dz de uma tirolesa que sai da célula (r0, c0) e chega à (r1, c1)."""
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return f"dx={x1 - x0:g};dz={z1 - z0:g}"


# --- chão: cruz de paredes, anel em volta da torre e portas em roda (SO -> SE -> NE -> NO -> torre) ---
L.fill(2, 4, 47, 75, 0)
L.fill(2, 40, 13, 41, WALL); L.fill(5, 40, 7, 41, 0)         # braço norte, porta NE -> NO
L.fill(36, 40, 47, 41, WALL); L.fill(43, 40, 45, 41, 0)      # braço sul, porta SO -> SE
L.fill(24, 4, 25, 25, WALL)                                  # braço oeste (sem porta)
L.fill(24, 55, 25, 75, WALL); L.fill(24, 66, 25, 68, 0)      # braço leste, porta SE -> NE
L.fill(14, 26, 35, 54, WALL)                                 # anel da torre
L.fill(17, 26, 19, 27, 0)                                    # porta do anel (a partir do quadrante noroeste)
L.mark(26, 18, 47, 18, ".")                                  # vala de 1 célula perto do começo: pulo simples

# torre: degraus de 2 em 2 (0, 2, 4, 6, 8), faixas de 2 células. Só o pulo duplo sobe.
for k, h in enumerate((0, 2, 4, 6, 8)):
    L.fill(16 + 2 * k, 28 + 2 * k, 33 - 2 * k, 52 - 2 * k, h)

# --- SO: nave e vala ---
L.spawn(43, 9, yaw=90)
L.put(46, 6, "rocket", "tilt=75")
L.put(40, 7, "zone", "id=motor;w=4;h=3;d=4")
L.put(43, 12, "checkpoint")                                  # começo do trecho 1
L.line(41, 10, 41, 16, "nut", every=2)
L.put(43, 21, "checkpoint")                                  # depois da vala
L.line(45, 22, 45, 34, "nut", every=3)
L.put(30, 10, "creature", "species=bunny;behavior=wander;roam=3")
L.put(44, 30, "creature", "species=hedgehog;behavior=wander;roam=2")
L.put(28, 22, "gear")
L.fill(49, 10, 49, 12, 0); L.mark(48, 10, 48, 12, ".")       # beiral ao sul, depois de um vão de 1 célula
L.put(49, 11, "heart")

# --- SE: oficina, lama e cercado ---
L.put(44, 44, "checkpoint")                                  # começo do trecho 2
L.put(40, 48, "mud", "size=3x3")                             # lama: porcas em cima, chão limpo em volta
L.put(40, 47, "nut"); L.put(40, 49, "nut"); L.put(39, 48, "nut")
L.put(32, 62, "workshop", "ability=double_jump;cost=15")
L.line(38, 58, 38, 72, "nut", every=2)
L.put(30, 70, "pen", "radius=3")
L.put(46, 50, "creature", "species=squirrel;behavior=shy;roam=3")
L.put(36, 66, "creature", "species=bunny;behavior=jumper;roam=3")
L.put(28, 58, "creature", "species=hedgehog;behavior=wander;roam=3")
L.put(45, 72, "gear")

# --- NE: brejo com folhas e troncos podres ---
L.put(22, 67, "checkpoint")                                  # começo do trecho 3
L.line(21, 72, 6, 72, "nut", every=3)
L.mark(5, 48, 12, 66, "~")
L.fill(8, 56, 10, 60, 0)                                     # ilha do brejo
L.entity(9, 49, "lilypad", "r=1.2;sink=3", y=0)
L.entity(9, 51, "lilypad", "r=1.2;sink=3", y=0)
L.entity(9, 53, "crumble", "w=2.5;d=2.5;delay=1;respawn=4", y=0)
L.entity(9, 54.8, "crumble", "w=2.5;d=2.5;delay=1;respawn=4", y=0)
for c, y in ((49, 0.3), (51, 0.3), (53, 0.4), (54.8, 0.4)):
    L.entity(9, c, "nut", "", y=y)
L.put(9, 58, "gear")
L.put(10, 59, "heart")
L.entity(3, 60, "patrol", "look=hooded;speed=2.5;sight=7;leash=12;hp=1;path=8,0|8,-4|0,-4|0,0")
L.put(3, 50, "checkpoint")

# --- NO: acampamento do ladrão, cipó e a toca ---
L.put(6, 38, "checkpoint")                                   # começo do trecho 4
L.line(11, 36, 11, 24, "nut", every=3)
L.put(8, 28, "creature", "species=fox;behavior=shy;roam=3")
L.entity(10, 16, "thief", "steal=gear;speed=3.5;camp=0,12")
L.put(11, 12, "gear")
L.entity(5, 10, "vinewall", "height=8;yaw=0", y=0)
L.entity(3.5, 10, "deck", "w=4;d=4;rail=true;posts=true", y=8)
L.entity(3.5, 10, "heart", "", y=8)
L.entity(19, 12, "tunnel", "w=4;d=8;h=3;yaw=90", y=0)
L.entity(19, 12, "chest", "kind=nut;amount=10", y=0)
L.entity(18, 13, "secret", "id=floresta_folhas", y=0)
L.put(22, 8, "gear")
L.line(16, 6, 22, 6, "nut", every=3)
L.put(18, 23, "checkpoint")                                  # antes da porta da torre

# --- torre ---
L.put(18, 29, "checkpoint")
L.put(19, 31, "checkpoint")
L.put(21, 33, "checkpoint")
L.put(23, 35, "checkpoint")
L.entity(32, 40, "chaser", "look=hooded;speed=3.5;sight=8;leash=14;hp=1")
for r, c in ((19, 36), (19, 44), (21, 38), (21, 46), (23, 38), (23, 44), (24, 38), (25, 42)):
    L.put(r, c, "nut")
L.put(22, 36, "gear")
L.entity(24.5, 40, "deck", "w=4;d=4;rail=true;posts=true", y=8)
L.entity(24.5, 40, "secret", "id=floresta_verde", y=8)
L.entity(24.5, 40, "zipline", zip_to(24.5, 40, 43, 9) + ";dy=-8;speed=9;rise=8", y=8)   # volta para a nave

# --- cartão 64A: espinheiro no quadrante da nave (opcional) ---
L.put(36, 5, "checkpoint")
tower_over(L, 34, 5, 90, 0.0, "itempickup", "id=paint", n=4, crumbles=2, kind="thorns")
pool(L, 34, 9, 7, 3, "thorns")
L.put(37, 22, "hopper", "color=4A8A3A")
L.put(28, 14, "spitter", "shoot=goo;every=4;range=10")

# --- cartão 64A: vila nas árvores (quadrante sul-leste, opcional) ---
L.entity(43, 54, "treevillage", "size=small", y=0)
L.put(46, 60, "chest", "kind=nut;amount=8")
L.put(34, 73, "charger", "color=7A5A3A")
L.entity(41, 70, "bomber", "every=4", y=0)

# --- cartão 64A: corredor norte, brejo e acampamento ---
L.entity(3, 44, "boulder", "length=26;r=1.1;speed=5;period=8;hide=7,15", y=0, yaw=90)
L.entity(3.5, 11.2, "monkey", "every=4", y=8)
L.put(20, 18, "twins")
L.put(14, 62, "spitter", "shoot=goo;every=5;range=10")
for r, c, m in ((27, 4, "tree_palm"), (47, 38, "mushroom_redGroup"), (2, 75, "rock_tallA"), (13, 4, "mushroom_tanTall")):
    L.put(r, c, "prop", f"model={m};size=2")

# --- missões ---
L.mission("porcas", ("collect:nut", 12, "nut"))
L.mission("bolha", ("bubble:bunny", 1, "bubble"))
L.mission("oficina", ("ability:double_jump", 1, "jump"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("topo", ("checkpoint:*", 6, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
finish(L)
