"""gelo-3 "Cume Gelado" (espiral até a torre): a mais difícil e a mais alta. Pista de gelo com bolas de neve rolando,
escada de 9 degraus com estalactites, planalto com vilão, túnel de gelo, sala com botão pesado e ponte, e no fim a torre
(escada, troncos e deck) com a tirolesa comprida de volta à nave. O percurso gira para dentro no sentido anti-horário.
Rocha (9) em volta; fosso de 1 célula só em volta de chão de altura 8. Rode: python3 tools/levels/gelo_3.py

Cartão 64A: ao norte da campina da nave, a Arena de Gelo da Rainha Pássaro (chefão; missão nova "chefe" depois da
"nave", e "volta" para voltar à nave); no caminho até ela, troncos e pedras que caem sobre a água gelada até o
bumerangue. Bonecos de neve, javali de lata, sapo-robô e pássaro-drone no caminho de sempre.
"""
import math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over, pool


def moat(level, min_height=8):
    """Abre um fosso de 1 célula em volta do chão alto: a rocha (9) fica fora do alcance do pulo simples."""
    marks = [(r, c) for r in range(level.rows) for c in range(level.cols)
             if level.h[r][c] != "9" and level.height(r, c) >= min_height]
    for r, c in marks:
        for rr in range(r - 1, r + 2):
            for cc in range(c - 1, c + 2):
                if 0 <= rr < level.rows and 0 <= cc < level.cols and level.h[rr][cc] == "9":
                    level.h[rr][cc] = "."


def nuts(L, *cells):
    for r, c in cells:
        L.put(r, c, "nut")


L = Level("gelo-3", "Cume Gelado", "ice", 60, 40)
L.fill(0, 0, 39, 59, 9)

# ---------- chão ----------
L.fill(31, 44, 37, 57, 0)                         # A: campina da nave (sudeste)
L.fill(31, 28, 37, 43, 0)                         # B: pista dos rolos
for i in range(9):                                # C: escada norte, 9 degraus (alturas 0 a 8)
    L.fill(30 - i, 28, 30 - i, 31, i)
L.fill(13, 22, 21, 36, 8)                         # D: planalto do vilão
L.fill(15, 8, 17, 21, 7)                          # E: túnel de gelo (altura 7 dispensa o fosso)
L.fill(12, 3, 20, 7, 7)                           # E: sala sul (botão)
L.fill(10, 3, 11, 7, 6)                           # a vala sob a ponte
L.fill(5, 3, 9, 7, 7)                             # E: sala norte (escada)
L.fill(10, 40, 27, 57, 0)                         # F: pátio da arena (cartão 64A), ao norte da campina
L.fill(28, 48, 30, 51, 0)                         # passagem da campina para o pátio
moat(L)

# ---------- A: campina ----------
L.spawn(34, 46, yaw=270)
L.line(34, 48, 34, 54, "nut", every=2)
L.put(33, 52, "zone", "id=nave;w=8;h=4;d=8")
L.entity(33, 52, "rocket", "tilt=40", yaw=130)
L.put(36, 55, "pen", "radius=3")
L.put(32, 47, "creature", "species=penguin;behavior=wander;roam=3")
L.put(36, 49, "creature", "species=penguin;behavior=shy;roam=3")
nuts(L, (32, 55), (37, 45))

# ---------- B: pista dos rolos (gelo + bola de neve na mesma pista) ----------
L.put(34, 43, "checkpoint")
L.put(34, 36, "ice", "size=13x5")                 # colunas 30-42, fileiras 32-36; margem de terra firme em 31 e 37
L.put(32, 33, "snowball", "path=0,-8;r=0.8;speed=2.6")
L.put(36, 39, "snowball", "path=0,8;r=0.8;speed=2.6")
L.line(34, 31, 34, 41, "nut", every=2)
L.line(31, 30, 31, 42, "nut", every=3)
L.line(37, 30, 37, 42, "nut", every=3)
L.put(32, 40, "heart")                            # sobre o gelo, no caminho das bolas

# ---------- C: escada com estalactites ----------
L.put(30, 29, "checkpoint")
L.put(27, 28, "icicle", "h=3.2")
L.put(25, 31, "icicle", "h=3.2")
L.put(23, 28, "icicle", "h=3.2")
L.line(29, 30, 23, 30, "nut", every=2)            # no meio, longe das estalactites
L.put(26, 30, "creature", "species=goat;behavior=jumper;roam=1")

# ---------- D: planalto do vilão (sem gelo nem estalactites: o trecho é desviar do alienzinho) ----------
L.put(21, 30, "checkpoint")
L.line(20, 24, 20, 34, "nut", every=2)
L.put(14, 34, "zone", "id=cume;w=6;h=4;d=6")
L.put(14, 24, "chaser", "look=alien;speed=3;sight=8;leash=11;hp=1")
L.put(20, 22, "checkpoint")
L.put(16, 35, "gear")
L.put(20, 36, "heart")
L.put(15, 26, "crate", "drop=nut;amount=3")
L.put(19, 31, "crate", "drop=nut;amount=3")

# ---------- E: túnel, sala do botão, escada e troncos ----------
L.entity(16, 14.5, "tunnel", "w=6;d=28;h=3;yaw=90", y=7)
L.put(16, 20, "checkpoint")
L.put(15, 16, "chest", "kind=nut;amount=8")
L.put(17, 12, "secret", "id=gelo_cachecol")
L.put(16, 18, "creature", "species=penguin;behavior=wander;roam=2")
L.put(16, 10, "gear")
L.line(16, 12, 16, 17, "nut", every=2)
L.put(18, 5, "heavy", "signal=ponte")             # só a barrigada aperta
L.put(14, 4, "pen", "radius=3")
L.put(13, 6, "creature", "species=goat;behavior=wander;roam=2")
L.put(19, 4, "creature", "species=goat;behavior=shy;roam=2")
L.put(13, 3, "checkpoint")
L.entity(11, 5, "bridge", "signal=ponte;length=3;width=3;yaw=0", y=7)
L.put(8, 4, "checkpoint")
L.entity(8, 5, "ladder", "h=7;yaw=0;look=rope", y=7)
L.entity(6, 5, "deck", "w=6;d=6;rail=true;posts=true", y=14)
L.entity(6, 4, "nut", y=14)
L.entity(6, 7.5, "stumps", "count=5;gap=2.2;rise=0.5;radius=0.8;yaw=90", y=14)
L.entity(6, 14.5, "deck", "w=4;d=4;rail=true;posts=true", y=16)
L.entity(6, 14.5, "gear", y=16)
L.entity(6, 14.5, "checkpoint", y=16)
x0, z0 = L.xz(6, 15.5)
x1, z1 = L.xz(37, 51)
L.entity(6, 15.5, "zipline", f"dx={x1 - x0:g};dy=-16;dz={z1 - z0:g};speed=9;rise=1;endrise=6", y=16,
         yaw=round(math.degrees(math.atan2(x1 - x0, z1 - z0))))

# ---------- F: arena da Rainha Pássaro e o bumerangue (cartão 64A) ----------
L.put(29, 50, "checkpoint")
L.entity(17, 50, "arena", "boss=boss_bird;style=ice;springs=2;theme=ice", y=0, yaw=180)
L.put(27, 41, "checkpoint")
tower_over(L, 26, 42, 0, 0.0, "itempickup", "id=boomerang", n=4, crumbles=2, kind="ice")
pool(L, 22, 42, 3, 7, "ice")
L.put(11, 56, "chest", "kind=nut;amount=8")
L.put(26, 56, "snowman", "every=4")
L.put(11, 42, "brazier"); L.put(27, 56, "brazier")

# ---------- cartão 64A: mais vilões no caminho de sempre ----------
L.put(36, 52, "snowman", "every=5")
L.put(18, 28, "charger", "color=8B6B4A")
L.put(19, 6, "hopper", "color=8FD3FF")
L.entity(33, 36, "bomber", "every=4", y=0)
L.put(17, 9, "roller")

# ---------- missões (7; tipos de meta nunca se repetem em seguida) ----------
L.mission("nozes", ("collect:nut", 4, "nut"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("cume", ("zone:cume", 1, "star"))
L.mission("vilao", ("collect:villain", 1, "star"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("nave", ("zone:nave", 1, "star"))
L.mission("chefe", ("signal:boss", 1, "star"))     # cartão 64A: o chefão, depois de tudo
L.mission("volta", ("zone:nave", 1, "star"))
finish(L)
