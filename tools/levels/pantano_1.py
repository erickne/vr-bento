"""pantano-1 "Atoleiro Manso": um anel de trilhas no brejo, da nave para leste, norte, oeste e de volta.

Trechos (cada um de um tipo): clareira da nave (andar e juntar); trilha de lama com a vala de folhas (peças do bioma, uma por vez);
brejo dos sapos (captura); morro com escada, cipó e mirante (subir); tirolesa até a casa do sapo (explorar);
botão e ponte sobre a vala; trilha oeste curta de volta à nave. Seis missões.
Heights: só 0 a 8 (o 9 é a moita que fecha a trilha). Rode: python3 tools/levels/pantano_1.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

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
L.fill(31, 22, 31, 22, 0)           # cartão 64A: brecha no mato que dá para o brejo fundo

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
L.line(32, 19, 32, 25, "nut", every=3)                 # faixa seca de cima
L.put(34, 21, "nut"); L.put(34, 23, "nut")             # porcas na lama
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
L.put(26, 39, "nut"); L.put(36, 45, "nut")
L.put(22, 37, "heart")                                  # desvio: nicho ao norte
L.put(21, 37, "nut")

# ---------- 4. morro: escada, cipó, mirante e tirolesa ----------
L.put(19, 44, "nut"); L.put(16, 44, "nut")
L.put(13, 44, "checkpoint")
L.entity(11, 44, "vinewall", "height=4;yaw=0", y=4)
L.entity(9, 44, "deck", "w=6;d=6;rail=true;posts=true", y=8)
L.entity(9, 44, "zone", "id=topo;w=4;h=3;d=4", y=8)
L.entity(8, 45, "nut", y=8)
L.entity(9, 43, "checkpoint", y=8)
L.entity(9, 42.4, "zipline", "dx=-24;dy=-8;dz=0;speed=7", y=8, yaw=-90)

# ---------- 5. casa do sapo, botão e ponte ----------
L.entity(7, 32, "house", "w=6;d=6;h=3;door=s")
L.put(7, 32, "chest", "kind=nut;amount=8")
L.put(6, 31, "secret", "id=pantano_chapeu")             # escondido dentro da casa
L.put(6, 33, "gear")
L.put(9, 29, "checkpoint")
L.put(12, 33, "plate", "signal=ponte;radius=1.1")
L.put(12, 31, "nut"); L.put(12, 35, "nut")
L.put(5, 29, "heart")
L.entity(9, 25, "bridge", "signal=ponte;length=9;width=2.4;yaw=270", y=2)
L.put(9, 26, "spring", "height=3")                      # volta à beira para quem caiu na vala
L.put(8, 19, "checkpoint")

# ---------- 6. trilha oeste: arena final de volta à nave ----------
L.put(9, 14, "nut"); L.put(9, 12, "nut")
L.put(14, 8, "gear")
L.line(19, 7, 25, 7, "nut", every=3)

# ---------- cartão 64A: brejo fundo, areia que puxa, sapos-robô ----------
# Brejo fundo: pela brecha no mato, folhas que afundam levam a uma ilha de tábuas com baú.
# Cair entre as folhas volta à bandeira da trilha (custa um coração).
for i, r in enumerate((29.6, 28.2, 26.8, 25.4)):
    L.entity(r, 22 + (0.6 if i % 2 else -0.6), "lilypad", "sink=2.5;r=1.1", y=0)
L.entity(22.6, 22, "deck", "w=4;d=4;look=wood;rail=true", y=0.2)
L.entity(22.2, 21.4, "chest", "kind=nut;amount=12", y=0.2)
L.entity(23, 22.8, "heart", y=0.2)
L.entity(23, 21.2, "nut", y=0.4); L.entity(21.8, 22.8, "nut", y=0.4)
# corda de balanço sobre a vala da casa do sapo: atalho para quem quer voar
L.entity(9, 22, "swing", "length=4;arc=45;yaw=90", y=6.5)
# areia que puxa no canto do brejo (fora do caminho do cercado)
L.put(26, 45, "quicksand", "size=2x3")
# vilões do pântano: sapo-robô no brejo e um encapuzado que faz ronda na trilha oeste
L.put(29, 42, "hopper", "superjump=0")
L.put(18, 8, "patrol", "look=hooded;speed=2.2;sight=6;leash=8;path=0,8|0,-8")

# ---------- missões (seis, nunca duas seguidas do mesmo tipo de meta) ----------
L.mission("porcas", ("collect:nut", 4, "nut"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("sapos", ("deliver:frog", 2, "paw"))
L.mission("mirante", ("zone:topo", 1, "star"))
L.mission("botao", ("signal:ponte", 1, "hand"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "ship"))

kit64a.save(L, items=["magnet", "jetpack"])  # cartão 106: a mochila fica no cinto
