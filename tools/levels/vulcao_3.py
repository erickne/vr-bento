"""vulcao-3 "Boca do Vulcão": a mais difícil. Lago de lava com pedras que caem e gêiser, subida em degraus, casa em ruína com patrulha,
botão pesado e ponte, corredor de lava e gêiseres com perseguidor, escada de mão até o deck do cume, onde a nave decola.

Forma do percurso: TORRE, três andares empilhados (chão 3, depois 9, depois 15 e o deck do cume a 21), cada um ligado ao seguinte por 6 degraus
ou pela escada de mão: base e lago de lava (sul) -> escadaria para o norte -> andar da casa em ruína e da ponte (meio) -> escadaria para
o oeste -> andar do corredor de lava (alto) -> escada de mão -> deck do cume.
6 missões, de tipos diferentes um depois do outro. Mapa de 60 colunas (mínimo do teste) por 30 fileiras.
Rode: python3 tools/levels/vulcao_3.py

Cartão 64A: no sudeste, a Arena do Rei Javali (chefão com quatro pilares; missão nova "chefe" depois da "nave": da nave
desce-se pelo mesmo caminho). Pela beirada leste chega-se ao nordeste (opcional): troncos e pedras que caem sobre a
lava até o bumerangue. No caminho de sempre: javali de lata, pernas-de-pau, planta-canhão de lama, bola gigante,
pássaro-drone e chamas que acendem e apagam no corredor de lava.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over


def skirt(L, base=0):
    """Preenche o que sobrou (buraco) com encostas de 2 em 2 degraus: parede para a criança, sem buraco largo."""
    D = "0123456789abcdefghijklmnopqrstuvwxyz"
    free = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.h[r][c] == "."]
    for r, c in free: L.h[r][c] = D[base]
    changed = True
    while changed:
        changed = False
        for r, c in free:
            best = base
            for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                rr, cc = r + dr, c + dc
                if 0 <= rr < L.rows and 0 <= cc < L.cols:
                    best = max(best, D.index(L.h[rr][cc]) - 2 if L.h[rr][cc] in D else 0)
            if best > D.index(L.h[r][c]):
                L.h[r][c] = D[best]; changed = True


L = Level("vulcao-3", "Boca do Vulcão", "volcano", 60, 30)

# ---------- chão ----------
L.fill(21, 3, 27, 45, 3)                       # base e lago de lava (andar 1)
L.fill(22, 31, 24, 33, 5)                      # prateleira do gêiser (2 degraus acima: só o jato leva)
L.stairs(20, 40, 15, 42, 4, 9, along="r")      # escadaria para o norte: 6 degraus
L.fill(8, 30, 14, 52, 9)                       # andar 2: casa em ruína, botão e ponte
L.stairs(10, 29, 12, 24, 10, 15, along="c")    # escadaria para o oeste: 6 degraus
L.fill(3, 9, 14, 23, 15)                       # andar 3: corredor de lava e perseguidor
L.fill(20, 47, 28, 58, 0)                      # cartão 64A: pátio da arena (sudeste)
skirt(L)
L.mark(0, 0, 0, 59, "."); L.mark(29, 0, 29, 59, "."); L.mark(0, 0, 29, 0, "."); L.mark(0, 59, 29, 59, ".")

# ---------- trecho 1: base e bichos ----------
L.spawn(24, 4, yaw=90)
L.line(22, 6, 22, 12, "nut", every=2)          # missão 1, à vista
L.put(26, 9, "pen", "radius=3")
L.put(23, 8, "creature", "species=mole;behavior=wander;roam=2")
L.put(26, 13, "creature", "species=mole;behavior=shy;roam=2")
L.put(22, 15, "creature", "species=bat;behavior=wander;roam=2")
L.put(24, 14, "checkpoint")

# ---------- trecho 2: lago de lava (lava + pedras que caem + gêiser) ----------
L.put(24, 22, "lava", "size=9x7")
for c in (26, 24, 22, 20, 18):
    L.entity(24, c, "crumble", "w=2.5;d=2.5;delay=1.5;respawn=3", y=3)
for c in (24, 20):
    L.entity(24, c, "nut", "", y=4)
L.put(23, 28, "checkpoint")
L.put(25, 29, "geyser", "height=6;period=4;on=1.4")
L.put(24, 32, "heart")                         # na prateleira
L.put(22, 32, "secret", "id=vulcao_coroa")
L.line(26, 32, 26, 38, "nut", every=2)
L.put(22, 38, "checkpoint")

# ---------- trecho 3: escadaria e casa em ruína com patrulha (andar 2) ----------
L.line(19, 41, 16, 41, "nut", every=3)
L.put(13, 41, "checkpoint")
L.entity(11, 47, "house", "w=6;d=6;h=3;floors=2;look=ruin;door=s")
L.put(11, 46, "gear")
L.put(13, 49, "chest", "kind=nut;amount=8")
L.put(9, 50, "nut")
L.put(11, 40, "patrol", "look=alien;speed=2.6;sight=7;leash=10;path=0,8|0,-8")

# ---------- trecho 4: botão pesado e ponte sobre a lava ----------
L.put(13, 37, "heavy", "signal=ponte")
L.put(11, 33, "lava", "size=3x7")
L.entity(11, 35, "bridge", "signal=ponte;length=8;width=3;yaw=270", y=9)
L.put(9, 31, "checkpoint")
L.line(11, 28, 11, 25, "nut", every=3)

# ---------- trecho 5: corredor de lava e gêiseres, com perseguidor (andar 3) ----------
L.put(12, 22, "checkpoint")
L.put(9, 17, "lava", "size=3x3")
L.put(6, 20, "geyser", "height=6;period=4;on=1.4")
L.put(12, 15, "geyser", "height=6;period=4;on=1.4;offset=2")
L.put(5, 14, "chaser", "look=rival;speed=3.4;sight=9;leash=13;hp=1")
L.put(4, 12, "heart")
L.put(13, 11, "chest", "kind=nut;amount=8")
L.line(12, 20, 12, 17, "nut", every=3)

# ---------- trecho 6: escada de mão e deck do cume ----------
L.entity(8, 13, "ladder", "h=6;yaw=270;look=ladder")
L.entity(8, 10, "deck", "w=6;d=6;rail=true;posts=true", y=21)
L.entity(8, 10, "gear", "", y=21)
L.entity(8, 9, "zone", "id=nave;w=5;h=4;d=5", y=21)
L.entity(7, 8.5, "rocket", "launch=true", y=21)
L.entity(9, 11, "nut", "amount=2", y=21)

# ---------- cartão 64A: arena do Rei Javali ----------
L.put(24, 46, "checkpoint")
L.entity(24, 53, "arena", "radius=8;boss=boss_bull;pillars=4;style=stone;theme=volcano", y=0, yaw=270)

# ---------- cartão 64A: nordeste, troncos sobre a lava (opcional) ----------
L.put(4, 57, "checkpoint")
L.entity(2, 51, "lava", "size=5x3", y=0)
tower_over(L, 2, 55, 270, 0.0, "itempickup", "id=boomerang", n=4, crumbles=2, kind="lava")
L.put(2, 32, "chest", "kind=nut;amount=8")

# ---------- cartão 64A: mais vilões e fogo no caminho de sempre ----------
L.put(25, 40, "charger", "color=8A3A2A")
L.put(9, 44, "giant")
L.put(4, 20, "spitter", "shoot=mud;every=4;range=11")
L.put(27, 18, "bigroller")
L.entity(12, 34, "bomber", "every=4", y=9)
L.entity(6, 16, "flameline", "n=3;spacing=1.6;on=1.2;off=2.6;wave=0.4", y=15, yaw=90)
L.put(27, 3, "brazier"); L.put(21, 44, "brazier"); L.put(3, 22, "torch")

# ---------- missões (cada meta de um tipo diferente da anterior) ----------
L.mission("cinzas", ("collect:nut", 3, "nut"))
L.mission("lago", ("checkpoint:*", 3, "flag"))
L.mission("ruina", ("collect:gear", 1, "gear"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("perseguidor", ("collect:villain", 1, "villain"))
L.mission("nave", ("zone:nave", 1, "star"))
L.mission("chefe", ("signal:boss", 1, "star"))     # cartão 64A: o chefão, depois de tudo

finish(L)
