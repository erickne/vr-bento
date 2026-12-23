"""caverna-2 "Salas dos Botões": botões pesados que fazem aparecer pontes, caixas e chão rachado.

Planta: o salão da nave ao sul; túnel a oeste, sala das caixas, escada até o patamar alto;
botão grande liga a ponte que leva ao segundo patamar; uma descida de mão única (2 degraus)
devolve a criança ao salão; um segundo botão liga a ponte do corredor leste, que leva à
toca do vilão. Lá no alto da toca, ponte de corda e a última engrenagem.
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

L = Level("caverna-2", "Salas dos Botões", "cave", 60, 40)

# ---------- chão ----------
L.fill(1, 1, 38, 58, 9)                      # massa de rocha
L.fill(28, 24, 37, 39, 0)                    # salão da nave
L.fill(31, 12, 33, 23, 0)                    # túnel oeste
L.fill(24, 3, 36, 11, 0)                     # sala das caixas
L.stairs(23, 6, 15, 9, 0, 8, along="r")      # escada para o patamar alto (8 degraus)
L.fill(8, 3, 14, 20, 8)                      # patamar oeste (N1)
L.fill(10, 14, 10, 15, 6)                    # poço sob a laje rachada
L.fill(11, 14, 11, 15, 7)
L.fill(8, 21, 14, 26, 6)                     # vala da primeira ponte
L.fill(8, 27, 14, 40, 8)                     # patamar leste (N2)
L.stairs(15, 37, 21, 39, 8, 2, along="r")    # escorregador: desce até 2
L.fill(22, 37, 27, 39, 0)                    # cai 2 degraus no salão: só se volta pela ponte
# corredor leste: sobe, vala da segunda ponte, desce
L.fill(32, 40, 34, 40, 1)
L.fill(32, 41, 34, 41, 2)
L.fill(32, 42, 34, 45, 0)
L.fill(32, 46, 34, 46, 2)
L.fill(32, 47, 34, 47, 1)
L.fill(22, 48, 37, 57, 0)                    # toca
L.stairs(21, 49, 13, 50, 0, 8, along="r")    # escada para o alto da toca
L.fill(6, 48, 12, 51, 8)                     # alto oeste
L.fill(6, 52, 12, 54, 6)                     # vala da ponte de corda
L.fill(6, 55, 12, 57, 8)                     # alto leste

moat(L)                                      # rocha só onde o pulo não alcança

# ---------- salão da nave ----------
L.spawn(34, 27, yaw=0)
L.line(34, 30, 34, 36, "nut", every=2)       # missão 1
L.put(29, 28, "rocket", "tilt=75")
L.put(30, 31, "zone", "id=nave;w=5;h=4;d=5")
L.put(36, 25, "prop", "model=rock_tallD;size=3")
L.put(29, 38, "prop", "model=mushroom_redGroup;size=1.5")
L.put(36, 38, "nut"); L.put(30, 36, "nut")

# ---------- túnel oeste e sala das caixas ----------
L.put(32, 22, "checkpoint")
L.entity(32, 17.5, "tunnel", "w=6;d=24;h=3;yaw=90")
L.line(32, 14, 32, 20, "nut", every=2)
L.put(31, 16, "chest", "kind=nut;amount=8")
L.put(33, 18, "creature", "species=mole;behavior=wander;roam=2")
L.put(32, 10, "checkpoint")
L.put(28, 5, "crate", "drop=nut;amount=3")
L.put(30, 8, "crate", "drop=nut;amount=3")
L.put(34, 9, "crate", "drop=nut;amount=3")
L.put(27, 9, "creature", "species=frog;behavior=jumper;roam=2")
L.put(35, 5, "creature", "species=mole;behavior=wander;roam=2")
L.put(25, 4, "prop", "model=rock_largeC;size=2.5")
L.put(36, 11, "prop", "model=mushroom_tanTall;size=1.5")
L.put(24, 7, "checkpoint")                  # pé da escada
L.put(20, 7, "nut"); L.put(18, 8, "nut"); L.put(16, 7, "nut")

# ---------- patamar oeste (N1) ----------
L.put(14, 7, "checkpoint")
L.entity(9, 5, "deck", "w=3;d=3;rail=true;posts=true", y=9)   # mirante
L.entity(9, 5, "chest", "kind=nut;amount=8", y=9)
L.entity(10.5, 14.5, "cracked", "w=4;d=4", y=8)               # laje rachada sobre o poço
L.put(10, 14, "secret", "id=caverna_morcego")
L.line(13, 5, 13, 12, "nut", every=2)
L.put(9, 17, "nut"); L.put(13, 17, "nut")
L.put(12, 18, "checkpoint")
L.put(11, 19, "heavy", "signal=ponte1")
L.entity(11, 21, "bridge", "signal=ponte1;length=11;width=2;yaw=90", y=8)
L.put(14, 22, "spring", "height=4")

# ---------- patamar leste (N2) ----------
L.put(12, 29, "checkpoint")
L.line(9, 29, 9, 37, "nut", every=2)
L.put(13, 33, "nut"); L.put(11, 35, "nut")
L.put(10, 33, "creature", "species=bat;behavior=shy;roam=3")
L.put(9, 39, "gear")
L.put(12, 38, "heavy", "signal=ponte2")
L.put(8, 31, "prop", "model=rock_tallB;size=3")
L.put(18, 38, "nut"); L.put(16, 38, "nut")
L.put(25, 38, "checkpoint")

# ---------- corredor leste ----------
L.put(33, 38, "checkpoint")
L.entity(33, 42, "bridge", "signal=ponte2;length=7;width=3;yaw=90", y=2)
L.put(33, 42, "spring", "height=4")

# ---------- toca ----------
L.put(33, 49, "checkpoint")
L.put(24, 53, "pen", "radius=3")
L.put(26, 50, "creature", "species=mole;behavior=wander;roam=3")
L.put(25, 56, "creature", "species=frog;behavior=jumper;roam=2")
L.put(30, 50, "creature", "species=bat;behavior=shy;roam=3")
L.put(33, 55, "chaser", "look=hooded;speed=3;sight=9;leash=12;hp=1")
L.put(26, 49, "crate", "drop=nut;amount=3")
L.put(29, 56, "crate", "drop=nut;amount=3")
L.put(36, 50, "crate", "drop=nut;amount=3")
L.entity(35, 53, "house", "w=6;d=6;h=3;look=ruin;door=o", y=0)
L.put(35, 53, "gear")
L.put(34, 52, "nut"); L.put(36, 54, "nut")
L.line(23, 49, 23, 52, "nut")
L.put(22, 57, "prop", "model=rocksTall;size=2.5")
L.put(20, 49, "checkpoint")
L.put(17, 50, "nut"); L.put(15, 49, "nut")

# ---------- alto da toca ----------
L.put(8, 49, "checkpoint")
L.line(7, 49, 7, 51, "nut")
L.entity(9, 52, "ropebridge", "length=5;width=1.4;yaw=90", y=8)
L.put(12, 52, "spring", "height=4")
L.put(9, 56, "gear")
L.put(7, 56, "nut"); L.put(11, 56, "nut"); L.put(11, 57, "nut")

# ---------- missões ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("subida", ("checkpoint:*", 2, "flag"))
L.mission("botao1", ("signal:ponte1", 1, "jump"))
L.mission("ilha", ("collect:nut", 8, "nut"))
L.mission("botao2", ("signal:ponte2", 1, "jump"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("caixas", ("collect:nut", 6, "nut"))
L.mission("engrenagem", ("collect:gear", 1, "gear"))
L.mission("alto", ("checkpoint:*", 2, "flag"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))
L.save()
