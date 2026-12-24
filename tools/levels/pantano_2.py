"""pantano-2 "Cipoal": serpente em três faixas. Sul: lagoa de folhas e lamaçal com bichos; meio: túnel oco com vilão;
alto: cipó até a mesa, botão e ponte, tirolesa até a nave. Seis missões.
Heights só 0 a 8 (9 é a moita). Rode: python3 tools/levels/pantano_2.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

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
L.put(32, 4, "prop", "model=mushroom_redGroup;size=1.5")
L.put(34, 14, "checkpoint")

# ---------- 2. lagoa de folhas (cai = volta ao portão) ----------
for r, c in [(34, 16), (34, 18), (33, 20), (33, 22), (32, 24), (32, 26)]:
    L.entity(r, c, "lilypad", "sink=3;r=1.2", y=0)
    L.entity(r, c, "nut", y=0.4)

# ---------- 3. lamaçal: bichos, caixas, cercado ----------
L.put(32, 29, "checkpoint")
L.put(33, 33, "mud", "size=3x3")
L.put(34, 41, "mud", "size=3x3")
L.put(35, 31, "creature", "species=frog;behavior=jumper;roam=3")
L.put(30, 36, "creature", "species=turtle;behavior=wander;roam=3")
L.put(35, 37, "creature", "species=bird;behavior=shy;roam=3")
L.put(31, 44, "pen", "radius=3")
L.put(36, 29, "crate", "drop=nut;amount=3")
L.put(30, 31, "nut"); L.put(36, 40, "nut")
L.put(35, 45, "heart")
L.put(25, 45, "nut")

# ---------- 4. faixa do meio: túnel oco e vilão ----------
L.entity(21, 36, "tunnel", "w=6;d=24;h=3;yaw=90")
L.put(21, 36, "chest", "kind=nut;amount=8")
L.put(20, 33, "secret", "id=pantano_capa")
L.put(21, 44, "checkpoint")
L.put(21, 26, "mud", "size=3x3")
L.put(21, 23, "chaser", "look=hooded;speed=3;sight=8;leash=10")
L.put(23, 29, "nut"); L.put(19, 20, "nut")
L.put(23, 42, "heart")

# ---------- 5. cipó, mesa, botão e ponte ----------
L.put(17, 18, "nut")
L.put(13, 18, "checkpoint")
L.entity(12, 18, "vinewall", "height=4;yaw=0", y=4)
L.entity(10, 18, "deck", "w=6;d=6;rail=true;posts=true", y=8)
L.entity(10, 18, "zone", "id=torre;w=4;h=3;d=4", y=8)
L.entity(10, 17, "nut", y=8)
L.put(8, 24, "checkpoint")
L.put(8, 26, "plate", "signal=ponte;radius=1.1")
L.put(6, 24, "nut"); L.put(10, 24, "nut")
L.entity(8, 29, "bridge", "signal=ponte;length=9;width=2.4;yaw=90", y=8)
L.put(6, 38, "gear"); L.put(8, 40, "nut")
L.entity(8, 46.4, "zipline", "dx=17.2;dy=-8;dz=-16;speed=7;rise=2", y=8, yaw=90)

# ---------- 6. clareira da nave ----------
L.put(16, 54, "checkpoint")
L.put(15, 57, "rocket", "tilt=20")
L.put(17, 56, "zone", "id=nave;w=5;h=3;d=5")
L.put(18, 53, "gear")
L.put(15, 53, "nut")

# ---------- cartão 64A: tocos sobre o vão da tirolesa, macaco e planta cuspideira ----------
# Da clareira da nave, tocos sobem sobre o vazio até um ninho com baú (cair custa um coração).
L.entity(13.6, 54, "stumps", "count=3;gap=2.2;rise=0.8;radius=0.6;h=6;yaw=0", y=0.8)
L.entity(10.2, 54, "deck", "w=3;d=3;look=wood;rail=true;posts=true", y=3.2)
L.entity(9.8, 53.5, "chest", "kind=nut;amount=12", y=3.2)
L.entity(10.6, 54.5, "heart", y=3.2)
# vilões: macaco que joga cocos na mesa e planta cuspideira no lamaçal
L.put(6, 44, "monkey", "every=3")
L.put(30, 40, "spitter", "every=3")

# seis missões, nunca duas seguidas do mesmo tipo de meta
L.mission("porcas", ("collect:nut", 4, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("vilao", ("collect:villain", 1, "villain"))
L.mission("torre", ("zone:torre", 1, "star"))
L.mission("botao", ("signal:ponte", 1, "hand"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "ship"))
kit64a.save(L, items=["magnet", "jetpack", "icegun", "boomerang"])
