"""pantano-1 "Atoleiro Manso": um anel de trilhas no brejo, da nave para leste, norte, oeste e de volta.

Trechos: clareira da nave; trilha de lama (a lama aparece sozinha, com faixa seca ao lado) e uma vala de uma célula
com folhas; brejo dos sapos (captura); morro com escada, parede de cipó e mirante; tirolesa até a casa do sapo;
botão e ponte sobre a vala; trilha oeste de volta à nave.
Heights: só 0 a 8 (o 9 é a moita que fecha a trilha). Rode: python3 tools/levels/pantano_1.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

WALKABLE = "012345678~"


def thicket(L):
    """Moita (altura 9) em volta de todo chão: a trilha vira corredor e ninguém cai pela borda."""
    todo = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.h[r][c] == "."
            and any(0 <= r + dr < L.rows and 0 <= c + dc < L.cols and L.h[r + dr][c + dc] in WALKABLE
                    for dr in (-1, 0, 1) for dc in (-1, 0, 1))]
    for r, c in todo:
        L.h[r][c] = "9"


def void(L, r0, c0, r1, c1):
    """Buraco (vazio embaixo de deck, vala de folhas)."""
    L.mark(r0, c0, r1, c1, ".")


L = Level("pantano-1", "Atoleiro Manso", "swamp", 60, 40)

# ---------- chão ----------
L.fill(29, 3, 37, 16, 0)            # clareira da nave
L.fill(32, 17, 36, 34, 0)           # trilha de lama
L.fill(24, 35, 37, 46, 0)           # brejo dos sapos
L.fill(20, 36, 23, 38, 0)           # nicho do coração
L.fill(18, 43, 23, 45, 0)           # entrada do morro
L.stairs(15, 43, 17, 45, 3, 1, along="r")   # escada do morro: 3, 2, 1
L.fill(11, 43, 14, 45, 4)           # patamar do cipó
L.fill(4, 28, 14, 38, 0)            # clareira da casa
L.fill(7, 27, 11, 27, 1)            # degrau antes do barranco
L.fill(7, 25, 11, 26, 2)            # barranco de cá
L.fill(7, 24, 11, 24, 1)            # degrau para dentro da vala
L.mark(7, 21, 11, 23, "~")          # vala: de dentro não se sobe no outro lado
L.fill(7, 19, 11, 20, 2)            # barranco de lá (2 degraus acima da vala)
L.fill(7, 18, 11, 18, 1)
L.fill(7, 11, 11, 17, 0)            # trilha oeste
L.fill(7, 6, 28, 10, 0)             # trilha oeste desce até a nave

thicket(L)
void(L, 8, 42, 10, 46)              # vazio sob o mirante (deck a 8 m)
void(L, 9, 38, 9, 41)              # vão da tirolesa
void(L, 32, 27, 36, 27)             # vala de uma célula com folhas

# ---------- 1. clareira da nave ----------
L.spawn(34, 5, yaw=90)
L.entity(31, 6, "rocket", "tilt=25", yaw=-30)
L.put(31, 9, "zone", "id=nave;w=5;h=3;d=5")
L.line(34, 7, 34, 13, "nut", every=2)                  # missão 1: quatro porcas à vista
L.put(34, 15, "checkpoint")
L.put(36, 8, "prop", "model=mushroom_redGroup;size=1.5")
L.put(30, 14, "prop", "model=rocks;size=2")
L.put(31, 13, "creature", "species=frog;behavior=wander;roam=2")

# ---------- 2. trilha de lama (a lama aparece sozinha; as faixas de cima e de baixo são secas) ----------
L.put(34, 22, "mud", "size=3x3")
L.put(34, 31, "mud", "size=3x3")
L.line(32, 19, 32, 25, "nut", every=2); L.line(32, 29, 32, 33, "nut", every=2)   # faixa seca de cima
L.put(34, 21, "nut"); L.put(34, 23, "nut"); L.put(34, 30, "nut"); L.put(34, 32, "nut")   # porcas na lama
L.put(36, 25, "prop", "model=rocks;size=1.5")
L.put(35, 18, "checkpoint")
# vala de uma célula, com duas folhas (cabem porcas em cima); a criança também cruza pulando
L.entity(33, 27, "lilypad", "sink=3;r=1.2", y=0)
L.entity(35, 27, "lilypad", "sink=3;r=1.2", y=0)
L.entity(33, 27, "nut", y=0.4)
L.entity(35, 27, "nut", y=0.4)
L.put(33, 25, "creature", "species=frog;behavior=jumper;roam=2")

# ---------- 3. brejo dos sapos ----------
L.put(33, 36, "checkpoint")
L.put(33, 44, "pen", "radius=3")
L.put(28, 39, "creature", "species=frog;behavior=jumper;roam=3")
L.put(35, 40, "creature", "species=turtle;behavior=wander;roam=3")
L.put(27, 44, "creature", "species=bird;behavior=shy;roam=3")
L.put(30, 42, "mud", "size=3x3")
L.line(26, 37, 26, 41, "nut", every=2)
L.put(36, 45, "nut"); L.put(31, 37, "nut")
L.put(22, 37, "heart")                                  # desvio: nicho ao norte
L.put(21, 37, "nut"); L.put(21, 36, "nut")
L.put(25, 45, "prop", "model=mushroom_tanTall;size=1.5")

# ---------- 4. morro: escada, cipó, mirante e tirolesa ----------
L.put(21, 44, "checkpoint")
L.put(19, 43, "nut"); L.put(19, 45, "nut"); L.put(23, 44, "nut")
L.put(16, 44, "nut")
L.put(13, 44, "checkpoint")
L.entity(11, 44, "vinewall", "height=4;yaw=0", y=4)
L.entity(9, 44, "deck", "w=6;d=6;rail=true;posts=true", y=8)
L.entity(9, 44, "zone", "id=topo;w=4;h=3;d=4", y=8)
L.entity(9, 45, "gear", y=8)
L.entity(8, 43, "nut", y=8); L.entity(10, 45, "nut", y=8)
L.entity(9, 43, "checkpoint", y=8)
L.entity(9, 42.4, "zipline", "dx=-24;dy=-8;dz=0;speed=7", y=8, yaw=-90)

# ---------- 5. casa do sapo, botão e ponte ----------
L.entity(7, 32, "house", "w=6;d=6;h=3;door=s")
L.put(7, 32, "chest", "kind=nut;amount=8")
L.put(6, 31, "secret", "id=pantano_chapeu")             # escondido dentro da casa
L.put(6, 33, "gear")
L.put(9, 29, "checkpoint")
L.put(12, 33, "plate", "signal=ponte;radius=1.1")
L.put(12, 31, "nut"); L.put(12, 35, "nut"); L.put(10, 35, "nut"); L.put(13, 36, "nut")
L.put(5, 36, "creature", "species=frog;behavior=wander;roam=2")
L.put(13, 29, "prop", "model=rocks;size=1.5")
L.put(5, 29, "heart")
L.entity(9, 25, "bridge", "signal=ponte;length=9;width=2.4;yaw=270", y=2)
L.put(9, 26, "spring", "height=3")                      # volta à beira para quem caiu na vala
L.put(8, 19, "checkpoint")

# ---------- 6. trilha oeste: arena final de volta à nave ----------
L.put(9, 14, "nut"); L.put(8, 16, "nut"); L.put(10, 16, "nut"); L.put(8, 12, "nut")
L.put(16, 8, "checkpoint")
L.put(14, 8, "gear")
L.put(20, 8, "creature", "species=turtle;behavior=wander;roam=2")
L.line(18, 7, 26, 7, "nut", every=2)
L.put(24, 9, "prop", "model=mushroom_redTall;size=1.5")
L.put(27, 8, "checkpoint")

# ---------- missões ----------
L.mission("porcas", ("collect:nut", 4, "nut"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("lama", ("collect:nut", 8, "nut"))
L.mission("sapos", ("deliver:frog", 2, "paw"))
L.mission("mirante", ("zone:topo", 1, "star"))
L.mission("engrenagem", ("collect:gear", 1, "gear"))
L.mission("bau", ("collect:nut", 8, "magnet"))
L.mission("botao", ("signal:ponte", 1, "hand"))
L.mission("ponte", ("checkpoint:*", 2, "flag"))
L.mission("motor", ("collect:gear", 2, "gear"))
L.mission("nave", ("zone:nave", 1, "ship"))

L.save()
