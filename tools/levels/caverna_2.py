"""caverna-2 "Salas dos Botões": percurso em SERPENTE de quatro faixas, uma em cima da outra.

Forma: S. Faixa A (sul, nave, vai para leste) -> sobe 3 degraus no leste -> faixa B (vai para oeste) -> sobe no oeste ->
faixa C (vai para leste) -> sobe no leste -> faixa D (vai para oeste) -> corredor estreito de rocha no extremo oeste
(8 degraus para baixo) devolve a criança à nave. Rocha (altura 9) entre as faixas: ninguém corta caminho.
Trechos: A nave e gêiser (peça nova, sozinha) / A túnel e caixas / B botão pesado e ponte / B casa e bichos /
C estalactites, laje rachada e troncos / D vilão e ponte de corda / volta.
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

L = Level("caverna-2", "Salas dos Botões", "cave", 60, 40)

# ---------- chão ----------
L.fill(1, 1, 38, 58, 9)                      # massa de rocha
L.fill(31, 2, 36, 57, 0)                     # faixa A (sul): nave, gêiser, túnel, caixas
L.fill(28, 19, 29, 26, 4)                    # prateleira do gêiser (rochas dos dois lados)
L.stairs(27, 52, 30, 57, 3, 0, along="r")    # sobe de A para B (3 degraus)
L.fill(21, 8, 26, 57, 3)                     # faixa B
L.fill(21, 27, 26, 32, 1)                    # vala da ponte 1 (2 abaixo, com molas)
L.stairs(17, 8, 20, 13, 6, 3, along="r")     # sobe de B para C (3 degraus)
L.fill(11, 8, 16, 57, 6)                     # faixa C
L.fill(11, 40, 16, 42, 4)                    # vala dos troncos
L.fill(13, 33, 14, 34, 5)                    # poço sob a laje rachada
L.fill(13, 33, 13, 34, 4)
L.stairs(8, 52, 10, 57, 8, 6, along="r")     # sobe de C para D (2 degraus)
L.fill(2, 2, 7, 57, 8)                       # faixa D (norte)
L.fill(2, 22, 7, 27, 6)                      # vala da ponte de corda
L.stairs(8, 2, 30, 3, 8, 0, along="r")       # corredor da volta: 8 degraus para baixo, até a nave

moat(L)                                      # rocha só onde o pulo não alcança
for c in range(4, 52):
    L.h[10][c] = "9"                         # a fileira de rocha junto da faixa C volta a ser parede (sem buraco de 3 células)
# cartão 64A: fenda escura na rocha entre B e C, com uma beira só (saindo de B)
kit64a.pit(L, 18, 22, 19, 42)
L.fill(20, 37, 20, 39, 3)

# ---------- A1: a nave (plano) ----------
L.spawn(34, 6, yaw=0)
L.line(34, 9, 34, 15, "nut", every=2)        # missão 1
L.put(32, 4, "rocket", "tilt=75")
L.put(33, 9, "zone", "id=nave;w=5;h=4;d=5")
L.put(36, 12, "prop", "model=rock_tallD;size=3")
L.put(32, 13, "prop", "model=mushroom_redGroup;size=1.5")
L.put(36, 7, "nut"); L.put(32, 11, "nut")

# ---------- A2: gêiser sozinho, com prateleira de prêmio ----------
L.put(33, 17, "checkpoint")
L.put(31, 22, "geyser", "height=6;period=5;on=1.6")
L.put(29, 22, "heart")
L.put(28, 24, "chest", "kind=nut;amount=8")
L.put(29, 20, "nut")
L.put(35, 20, "nut"); L.put(35, 24, "nut")
L.put(36, 22, "prop", "model=rock_largeC;size=2.5")

# ---------- A3: túnel e sala das caixas ----------
L.entity(33.5, 32, "tunnel", "w=6;d=10;h=3;yaw=90")
L.put(32, 32, "chest", "kind=nut;amount=8")
L.put(34, 30, "creature", "species=mole;behavior=wander;roam=2")
L.line(33, 28, 33, 35, "nut", every=3)
L.put(33, 38, "checkpoint")
L.put(32, 41, "crate", "drop=nut;amount=3")
L.put(35, 44, "crate", "drop=nut;amount=3")
L.put(33, 47, "crate", "drop=nut;amount=3")
L.put(35, 41, "creature", "species=frog;behavior=jumper;roam=2")
L.put(32, 46, "creature", "species=mole;behavior=wander;roam=2")
L.put(36, 49, "prop", "model=mushroom_tanTall;size=1.5")
L.put(31, 54, "checkpoint")                  # pé da subida para B
L.put(29, 54, "nut"); L.put(28, 55, "nut")

# ---------- B1: botão pesado e ponte 1 ----------
L.put(24, 55, "checkpoint")
L.line(22, 54, 22, 46, "nut", every=2)
L.put(24, 44, "nut")
L.put(22, 40, "heavy", "signal=ponte1")
L.put(25, 37, "prop", "model=rock_tallB;size=3")
L.put(25, 28, "spring", "height=4")           # saída da vala
L.put(22, 31, "spring", "height=4")
L.entity(23.5, 27, "bridge", "signal=ponte1;length=11;width=2;yaw=90", y=3)

# ---------- B2: casa em ruínas e bichos ----------
L.put(23, 25, "checkpoint")
L.put(21, 23, "nut"); L.put(25, 22, "nut"); L.put(22, 20, "nut")
L.put(22, 18, "pen", "radius=3")
L.put(24, 21, "creature", "species=mole;behavior=wander;roam=2")
L.put(25, 16, "creature", "species=frog;behavior=jumper;roam=2")
L.put(22, 15, "creature", "species=bat;behavior=shy;roam=3")
L.entity(23.5, 11, "house", "w=6;d=6;h=3;look=ruin;door=e", y=3)
L.put(23, 11, "gear")
L.put(22, 10, "nut"); L.put(24, 12, "nut")
L.put(25, 8, "nut")

# ---------- C: estalactites, laje rachada e troncos ----------
L.put(15, 10, "checkpoint")
for r, c in ((12, 16), (14, 20), (12, 24)):
    L.put(r, c, "icicle", "h=3.2")           # faixa de 6 fileiras: dá para desviar
L.line(15, 14, 15, 26, "nut", every=3)
L.put(13, 29, "checkpoint")
L.entity(13.5, 33.5, "cracked", "w=4;d=4", y=6)
L.put(13, 33, "secret", "id=caverna_morcego")
L.put(12, 36, "nut"); L.put(15, 36, "nut")
L.put(13, 37, "checkpoint")
L.entity(13.5, 40, "stumps", "count=3;gap=2;rise=0;radius=0.6;h=6;yaw=90", y=6)
L.put(15, 41, "spring", "height=4")
L.put(12, 41, "heart")
L.put(13, 47, "checkpoint")
L.put(11, 45, "creature", "species=bat;behavior=shy;roam=3")
L.put(15, 50, "nut"); L.put(12, 50, "nut")
L.put(13, 55, "gear")
L.put(15, 56, "prop", "model=rock_largeA;size=2.5")

# ---------- D: vilão, ponte 2 e ponte de corda ----------
L.put(5, 55, "checkpoint")
L.put(6, 48, "nut"); L.put(4, 52, "nut")
L.put(4, 34, "checkpoint")
L.put(5, 31, "chaser", "look=hooded;speed=3;sight=9;leash=12;hp=1")
L.put(3, 33, "nut"); L.put(6, 35, "nut")
L.put(6, 26, "spring", "height=4")
L.put(3, 23, "spring", "height=4")
L.entity(4.5, 27, "ropebridge", "length=11;width=1.4;yaw=270", y=8)
L.put(5, 19, "checkpoint")
L.put(4, 15, "gear")
L.put(3, 8, "gear")
L.put(6, 12, "nut"); L.put(3, 17, "nut"); L.put(5, 6, "nut")
L.put(6, 21, "prop", "model=rock_tallE;size=3")

# ---------- volta pelo corredor de rocha ----------
L.put(12, 2, "checkpoint")
L.put(16, 3, "nut"); L.put(21, 2, "nut"); L.put(26, 3, "nut")
L.put(24, 2, "checkpoint")

# ---------- cartão 64A: fenda escura, planta cuspideira, toupeira ----------
# Lajotas que caem levam da beira até uma laje com baú, por cima da fenda (cair custa um coração).
L.entity(18.5, 37.6, "droptiles", "n=7;w=2;delay=0.7;respawn=3", y=3, yaw=270)
L.entity(18.5, 28.5, "deck", "w=5;d=3.4;look=stone;rail=true", y=3)
L.entity(18.5, 27.6, "chest", "kind=nut;amount=12", y=3)
L.entity(18.5, 29.6, "heart", y=3)
L.entity(18.5, 35, "nut", y=3.4); L.entity(18.5, 33, "nut", y=3.4)
L.entity(20, 36, "torch"); L.entity(20, 40, "torch")
# vilões: planta cuspideira no fim da sala das caixas e toupeira na faixa B
L.put(36, 53, "spitter", "every=3")
L.put(25, 50, "mole")

# ---------- missões (6, tipos alternados) ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("geiser", ("checkpoint:*", 2, "flag"))
L.mission("botao", ("signal:ponte1", 1, "jump"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("subida", ("checkpoint:*", 3, "flag"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))
kit64a.save(L, items=["magnet", "jetpack"])
