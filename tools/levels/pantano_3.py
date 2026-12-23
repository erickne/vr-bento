"""pantano-3 "Coração do Pântano": espiral para dentro, a mais alta e difícil.
Sul (de leste a oeste): clareira, lagoa de folhas com lama nas margens, lamaçal com bichos; oeste (para o norte): túnel com
vigia, lama no pé do cipó, dois cipós em torre; norte (mesa a 8 m): botão e ponte, casa, vilão; leste desce a escada
e a trilha de dentro leva à nave no miolo. Heights só 0 a 8 (9 é a moita). Rode: python3 tools/levels/pantano_3.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

WALKABLE = "012345678~"


def thicket(L):
    """Moita (altura 9) em volta de todo chão."""
    todo = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.h[r][c] == "."
            and any(0 <= r + dr < L.rows and 0 <= c + dc < L.cols and L.h[r + dr][c + dc] in WALKABLE
                    for dr in (-1, 0, 1) for dc in (-1, 0, 1))]
    for r, c in todo:
        L.h[r][c] = "9"


def void(L, r0, c0, r1, c1):
    """Vazio com anel de moita em volta."""
    for r in range(r0 - 1, r1 + 2):
        for c in range(c0 - 1, c1 + 2):
            if 0 <= r < L.rows and 0 <= c < L.cols and L.h[r][c] == ".":
                L.h[r][c] = "9"
    L.mark(r0, c0, r1, c1, ".")


L = Level("pantano-3", "Coração do Pântano", "swamp", 60, 40)

# ---------- chão ----------
L.fill(31, 44, 37, 56, 0)                    # clareira de partida (sudeste)
L.fill(34, 43, 34, 43, 0)                    # portão da lagoa (leste)
L.fill(32, 31, 32, 31, 0)                    # portão (oeste)
L.fill(30, 15, 36, 30, 0)                    # lamaçal
L.fill(31, 10, 36, 14, 0)                    # ligação
L.fill(20, 4, 36, 8, 0)                      # trilha oeste (túnel)
L.fill(15, 4, 19, 7, 0)
L.stairs(15, 4, 19, 7, 4, 0, along="r")      # escada do cipó: 4 a 0
L.fill(13, 4, 14, 7, 4)                      # patamar (lama + cipó)
L.fill(8, 8, 12, 50, 8)                      # mesa norte, a 8 m
L.fill(8, 24, 12, 25, 8)
L.mark(8, 26, 12, 26, "7")
L.fill(8, 27, 12, 29, 6)                     # vala seca da ponte
L.fill(8, 30, 12, 32, 8)
L.stairs(13, 46, 22, 50, 8, 0, along="r")    # escada de descida: 8 a 0
L.fill(22, 14, 26, 50, 0)                    # trilha de dentro até a nave
thicket(L)
void(L, 31, 32, 37, 42)                      # lagoa de folhas
L.h[34][43] = "0"; L.h[32][31] = "0"
void(L, 7, 5, 12, 7)                         # sob os dois decks do cipó

# ---------- 1. clareira ----------
L.spawn(34, 53, yaw=270)
L.line(34, 51, 34, 45, "nut", every=2)
L.put(33, 48, "checkpoint")
L.put(36, 55, "creature", "species=frog;behavior=wander;roam=2")
L.put(32, 54, "prop", "model=mushroom_redGroup;size=1.5")
L.put(34, 46, "mud", "size=3x3")              # lama na margem: devagar antes de saltar
L.put(34, 44, "checkpoint")

# ---------- 2. lagoa de folhas, com lama do outro lado ----------
for r, c in [(34, 42), (34, 40), (33, 38), (33, 36), (32, 34), (32, 32)]:
    L.entity(r, c, "lilypad", "sink=2.5;r=1.2", y=0)
    L.entity(r, c, "nut", y=0.4)
L.put(33, 29, "mud", "size=3x3")
L.put(32, 30, "checkpoint")

# ---------- 3. lamaçal ----------
L.put(35, 26, "mud", "size=3x3")
L.put(32, 21, "mud", "size=3x3")
L.put(34, 17, "pen", "radius=3")
L.put(31, 27, "creature", "species=frog;behavior=jumper;roam=3")
L.put(36, 22, "creature", "species=turtle;behavior=wander;roam=3")
L.put(31, 18, "creature", "species=bird;behavior=shy;roam=3")
L.put(34, 29, "creature", "species=frog;behavior=wander;roam=2")
L.put(36, 18, "crate", "drop=nut;amount=3")
L.put(30, 24, "nut"); L.put(34, 24, "nut"); L.put(33, 20, "nut"); L.put(36, 28, "nut")
L.put(36, 13, "heart")
L.put(33, 12, "checkpoint")

# ---------- 4. trilha oeste: túnel com vigia, lama e cipós ----------
L.entity(27, 6, "tunnel", "w=6;d=22;h=3;yaw=0")
L.put(27, 6, "chest", "kind=nut;amount=8")
L.put(25, 5, "gear")
L.put(31, 6, "patrol", "look=hooded;speed=2.8;sight=7;leash=9;path=0,10|0,-6")
L.put(34, 5, "checkpoint")
L.put(22, 5, "checkpoint")
L.put(30, 7, "nut"); L.put(23, 7, "nut"); L.put(21, 6, "nut")
L.put(18, 5, "nut")
L.entity(13.5, 5, "mud", "size=3x2", y=4)     # lama no pé do cipó (dois perigos juntos)
L.put(14, 7, "checkpoint")
L.entity(13, 6, "vinewall", "height=4;yaw=0", y=4)
L.entity(11, 6, "deck", "w=6;d=6;rail=true;posts=true", y=8)
L.entity(11, 6, "checkpoint", y=8)
L.entity(11, 5, "nut", y=8)
L.entity(10, 6, "vinewall", "height=4;yaw=0", y=8)
L.entity(8, 6, "deck", "w=6;d=6;rail=true;posts=true", y=12)
L.entity(8, 6, "zone", "id=copa;w=4;h=3;d=4", y=12)
L.entity(8, 5, "secret", "id=pantano_botas", y=12)
L.entity(8, 7, "heart", y=12)

# ---------- 5. mesa: botão, ponte, casa, vilão ----------
L.put(10, 10, "checkpoint")
L.line(9, 12, 9, 20, "nut", every=2)
L.put(11, 16, "mud", "size=3x3")
L.put(10, 22, "plate", "signal=ponte;radius=1.1")
L.entity(10, 25, "bridge", "signal=ponte;length=9;width=2.4;yaw=90", y=8)
L.put(10, 31, "checkpoint")
L.entity(10, 38, "house", "w=6;d=6;h=3;door=w")
L.put(10, 38, "chest", "kind=nut;amount=8")
L.put(9, 39, "gear")
L.put(10, 34, "chaser", "look=hooded;speed=3.2;sight=9;leash=12")
L.put(12, 35, "nut"); L.put(8, 35, "nut"); L.put(9, 43, "nut"); L.put(11, 43, "nut")
L.put(10, 47, "creature", "species=bird;behavior=shy;roam=3")
L.put(10, 49, "heart")
L.put(12, 46, "checkpoint")

# ---------- 6. descida e trilha de dentro: patrulha e a nave ----------
L.put(18, 48, "nut"); L.put(20, 48, "nut")
L.put(21, 49, "checkpoint")
L.put(24, 40, "patrol", "look=hooded;speed=2.8;sight=7;leash=9;path=-10,0|8,0")
L.put(24, 34, "mud", "size=3x3")
L.line(23, 44, 23, 20, "nut", every=4)
L.put(25, 28, "creature", "species=turtle;behavior=wander;roam=3")
L.put(25, 24, "gear")
L.put(24, 21, "checkpoint")
L.put(23, 17, "rocket", "tilt=20")
L.put(25, 17, "zone", "id=nave;w=5;h=3;d=5")
L.put(23, 15, "nut"); L.put(25, 15, "nut")

L.mission("porcas", ("collect:nut", 4, "nut"))
L.mission("lagoa", ("checkpoint:*", 2, "flag"))
L.mission("lama", ("collect:nut", 8, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("tunel", ("collect:gear", 1, "gear"))
L.mission("cipo", ("zone:copa", 1, "star"))
L.mission("botao", ("signal:ponte", 1, "hand"))
L.mission("casa", ("collect:nut", 8, "magnet"))
L.mission("vilao", ("collect:villain", 2, "villain"))
L.mission("mesa", ("checkpoint:*", 2, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
