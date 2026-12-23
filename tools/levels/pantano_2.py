"""pantano-2 "Cipoal": serpente em três faixas. Sul: lagoa de folhas e lamaçal com bichos; meio: túnel oco com vilão;
alto: cipó até a mesa, botão e ponte, tirolesa até a nave. Heights só 0 a 8 (9 é a moita). Rode: python3 tools/levels/pantano_2.py"""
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


def void(L, r0, c0, r1, c1, ring=True):
    """Vazio (lagoa, sob deck). O anel de moita em volta impede que um buraco largo ligue dois chãos."""
    if ring:
        for r in range(r0 - 1, r1 + 2):
            for c in range(c0 - 1, c1 + 2):
                if 0 <= r < L.rows and 0 <= c < L.cols and L.h[r][c] == ".":
                    L.h[r][c] = "9"
    L.mark(r0, c0, r1, c1, ".")


L = Level("pantano-2", "Cipoal", "swamp", 60, 40)

# ---------- chão ----------
L.fill(31, 3, 37, 14, 0)                     # clareira de partida
L.fill(34, 15, 34, 15, 0)                    # portão da lagoa
L.fill(32, 27, 32, 27, 0)                    # portão do outro lado
L.fill(29, 28, 36, 46, 0)                    # lamaçal
L.fill(21, 44, 28, 48, 0)                    # subida para a faixa do meio
L.fill(19, 16, 23, 48, 0)                    # faixa do meio (túnel)
L.stairs(14, 17, 18, 19, 4, 0, along="r")    # escada do cipó: 4 a 0
L.fill(12, 17, 13, 19, 4)                    # patamar do cipó
L.fill(5, 20, 11, 48, 8)                     # mesa
L.fill(5, 28, 11, 29, 8)
L.mark(5, 30, 11, 30, "7")                   # degrau para dentro da vala
L.fill(5, 31, 11, 33, 6)                     # vala seca (2 degraus abaixo da mesa)
L.fill(5, 34, 11, 36, 8)                     # margem de lá
L.fill(14, 52, 19, 58, 0)                    # clareira da nave
thicket(L)
void(L, 31, 16, 37, 26)                      # lagoa de folhas
L.h[32][27] = "0"; L.h[34][15] = "0"          # portões (o anel não os cobre)
void(L, 9, 17, 11, 19)                       # vazio sob o deck do cipó
void(L, 9, 49, 13, 55)                       # vão da tirolesa

# ---------- 1. clareira ----------
L.spawn(34, 5, yaw=90)
L.line(34, 7, 34, 13, "nut", every=2)
L.put(33, 12, "checkpoint")
L.put(36, 5, "creature", "species=frog;behavior=wander;roam=2")
L.put(32, 4, "prop", "model=mushroom_redGroup;size=1.5")
L.put(37, 12, "prop", "model=rocks;size=2")
L.put(34, 14, "checkpoint")

# ---------- 2. lagoa de folhas (cai = volta ao portão) ----------
for r, c in [(34, 16), (34, 18), (33, 20), (33, 22), (32, 24), (32, 26)]:
    L.entity(r, c, "lilypad", "sink=3;r=1.2", y=0)
    L.entity(r, c, "nut", y=0.4)

# ---------- 3. lamaçal: bichos, caixas, cercado ----------
L.put(32, 29, "checkpoint")
L.put(33, 33, "mud", "size=3x3")
L.put(31, 38, "mud", "size=3x3")
L.put(34, 41, "mud", "size=3x3")
L.put(35, 31, "creature", "species=frog;behavior=jumper;roam=3")
L.put(30, 36, "creature", "species=turtle;behavior=wander;roam=3")
L.put(35, 37, "creature", "species=bird;behavior=shy;roam=3")
L.put(31, 44, "pen", "radius=3")
L.put(36, 29, "crate", "drop=nut;amount=3")
L.put(36, 33, "crate", "drop=nut;amount=3")
L.put(30, 31, "nut"); L.put(33, 36, "nut"); L.put(36, 40, "nut"); L.put(30, 41, "nut")
L.put(35, 45, "heart")
L.put(26, 46, "checkpoint")
L.line(28, 45, 22, 45, "nut", every=2)

# ---------- 4. faixa do meio: túnel oco e vilão ----------
L.entity(21, 36, "tunnel", "w=6;d=24;h=3;yaw=90")
L.put(21, 36, "chest", "kind=nut;amount=8")
L.put(20, 33, "secret", "id=pantano_capa")
L.put(22, 39, "gear")
L.put(21, 44, "checkpoint")
L.put(21, 26, "mud", "size=3x3")
L.put(21, 23, "chaser", "look=hooded;speed=3;sight=8;leash=10")
L.put(23, 20, "nut"); L.put(19, 20, "nut"); L.put(23, 29, "nut"); L.put(19, 30, "nut")
L.put(22, 17, "creature", "species=frog;behavior=wander;roam=2")
L.put(20, 18, "checkpoint")
L.put(23, 42, "heart")

# ---------- 5. cipó, mesa, botão e ponte ----------
L.put(18, 18, "nut"); L.put(16, 18, "nut")
L.put(13, 18, "checkpoint")
L.entity(12, 18, "vinewall", "height=4;yaw=0", y=4)
L.entity(10, 18, "deck", "w=6;d=6;rail=true;posts=true", y=8)
L.entity(10, 18, "zone", "id=torre;w=4;h=3;d=4", y=8)
L.entity(10, 17, "nut", y=8)
L.put(8, 24, "checkpoint")
L.put(8, 26, "plate", "signal=ponte;radius=1.1")
L.put(6, 24, "nut"); L.put(10, 24, "nut"); L.put(6, 27, "nut")
L.entity(8, 29, "bridge", "signal=ponte;length=9;width=2.4;yaw=90", y=8)
L.put(8, 34, "checkpoint")
L.put(6, 38, "gear"); L.put(10, 38, "nut"); L.put(8, 40, "nut")
L.put(6, 43, "creature", "species=bird;behavior=shy;roam=3")
L.put(10, 44, "prop", "model=rocks;size=2")
L.entity(8, 46.4, "zipline", "dx=14;dy=-8;dz=-16;speed=7", y=8, yaw=90)

# ---------- 6. clareira da nave ----------
L.put(16, 54, "checkpoint")
L.put(15, 57, "rocket", "tilt=20")
L.put(17, 56, "zone", "id=nave;w=5;h=3;d=5")
L.put(18, 53, "gear")
L.put(15, 53, "nut"); L.put(17, 54, "nut")

L.mission("porcas", ("collect:nut", 4, "nut"))
L.mission("lagoa", ("checkpoint:*", 2, "flag"))
L.mission("lama", ("collect:nut", 8, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("tunel", ("collect:nut", 8, "magnet"))
L.mission("vilao", ("collect:villain", 1, "villain"))
L.mission("torre", ("zone:torre", 1, "star"))
L.mission("botao", ("signal:ponte", 1, "hand"))
L.mission("mesa", ("checkpoint:*", 2, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
