"""montanha-5 "O Cume": ILHAS de neve ligadas por ponte de corda, escada, vento e mola, até o cume e a decolagem.

Trechos, em ordem:
  1 ilha da nave (plana)                       2 ilha da oficina: gelo e a oficina do planador, ponte de corda de 20 m
  3 subida e faixa das estalactites            4 ponte com tábuas faltando até o terraço: bola de neve, ladrão, ruína e túnel com segredos
  5 coluna de vento até o terraço alto (estalactites)   6 cume: molas, zona de decolagem
Tudo que não é ilha é buraco. Peças: `ice`, `icicle`, `snowball` e `updraft`, cada uma num trecho. Rode: python3 tools/levels/montanha_5.py

Cartão 64A: a leste da ilha da nave, o Vale do Castelo (opcional): castelo pequeno de gelo (alavanca, ponte levadiça,
pátio, torres) com a pistola de tinta e um baú no pátio; troncos e pedras que caem sobre a água gelada até o coração;
pernas-de-pau, boneco de neve e torre de cocos no vale; javali de lata, macaco e pássaro-drone no caminho de sempre.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over, pool

def moat(L, min_height=8):
    """Abre um fosso de 1 célula em volta do chão alto: a rocha (9) fica fora do alcance do pulo simples."""
    marks = [(r, c) for r in range(L.rows) for c in range(L.cols)
             if L.h[r][c] != "9" and L.height(r, c) >= min_height]
    for r, c in marks:
        for rr in range(r - 1, r + 2):
            for cc in range(c - 1, c + 2):
                if 0 <= rr < L.rows and 0 <= cc < L.cols and L.h[rr][cc] == "9":
                    L.h[rr][cc] = "."


L = Level("montanha-5", "O Cume", "mountain", 80, 50)

# ---------- chão: tudo é rocha (9) menos as ilhas; só há alturas até 8 (o cume é um deque) ----------
L.fill(0, 0, 49, 79, 9)
L.fill(41, 33, 47, 48, 1)                      # ilha da nave
L.fill(36, 8, 46, 22, 1)                       # ilha da oficina
L.fill(41, 23, 46, 32, 0)                      # vala rasa sob a primeira ponte de corda
L.stairs(35, 9, 28, 15, 2, 6, along="r")       # subida de 8 degraus
L.fill(22, 8, 27, 24, 6)                       # faixa das estalactites
L.fill(19, 35, 27, 60, 6)                      # terraço do meio
for col, h in zip(range(25, 35), (5, 4, 4, 4, 4, 4, 4, 4, 4, 5)):
    L.fill(22, col, 27, col, h)                # vala rasa sob a segunda ponte de corda
L.fill(10, 52, 17, 66, 8)                      # terraço alto: só se chega pelo vento
L.fill(30, 49, 47, 77, 1)                      # cartão 64A: Vale do Castelo, colado na ilha da nave
moat(L)

# ---------- 1: ilha da nave (começo plano) ----------
L.spawn(45, 36, yaw=0)
L.put(44, 38, "checkpoint")
L.line(43, 34, 43, 40, "nut", every=2)         # 4 porcas à vista
L.line(46, 34, 46, 46, "nut", every=3)
L.put(44, 45, "pen", "radius=3")
L.put(45, 41, "creature", "species=goat;behavior=wander;roam=3")
L.put(42, 45, "creature", "species=goat;behavior=shy;roam=3")

# ---------- 2: ilha da oficina ----------
L.entity(44, 32, "ropebridge", "length=19;width=1.6;yaw=270", y=1)
L.put(44, 21, "checkpoint")
L.put(41, 14, "ice", "size=7x5")               # colunas 11-17, fileiras 39-43: gelo com chão firme em volta
L.line(41, 11, 41, 17, "nut", every=2)
L.line(37, 9, 37, 21, "nut", every=2)
L.line(45, 9, 45, 19, "nut", every=2)
L.put(38, 20, "chest", "kind=nut;amount=8")
L.put(44, 10, "workshop", "ability=glide;cost=20")
L.put(37, 10, "heart")

# ---------- 3: subida e estalactites ----------
L.put(34, 12, "checkpoint")
L.put(25, 10, "checkpoint")
for c in (14, 18, 22):
    L.put(22, c, "icicle", "h=3.2")            # fileira norte; as fileiras 24 a 27 ficam livres
L.line(26, 12, 26, 22, "nut", every=5)

# ---------- 4: ponte com tábuas faltando, terraço do meio ----------
L.entity(24, 25, "ropebridge", "length=19;width=1.6;yaw=90;gaps=5,11", y=6)
L.put(24, 36, "checkpoint")
L.put(20, 44, "snowball", "path=0,-12;r=0.8;speed=3")  # rola de norte a sul no terraço largo
L.put(25, 48, "thief", "steal=gear;speed=3;camp=8,-4")
L.entity(24, 52, "house", "w=6;d=6;h=3;look=ruin;door=s")
L.put(24, 52, "secret", "id=montanha_neve")
L.entity(21.5, 38.5, "tunnel", "w=4;d=8;h=3;yaw=90")
L.put(21, 38, "secret", "id=montanha_flocos")
L.put(23, 47, "creature", "species=penguin;behavior=wander;roam=3")
L.put(26, 50, "creature", "species=penguin;behavior=shy;roam=3")
L.put(26, 41, "pen", "radius=3")
L.line(26, 56, 26, 59, "nut", every=1)
L.put(21, 59, "gear")

# ---------- 5: coluna de vento e terraço alto ----------
L.put(20, 57, "checkpoint")
L.put(19, 58, "updraft", "height=6;radius=1.5")
L.put(16, 53, "checkpoint")
for c in (56, 60, 64):
    L.put(12, c, "icicle", "h=3.2")
L.line(15, 55, 15, 65, "nut", every=5)
L.put(16, 64, "heart")

# ---------- 6: cume (um deque alto sobre a rocha; só se chega de mola) ----------
L.put(10, 59, "spring", "height=8")
L.entity(7, 59, "deck", "w=8;d=6;rail=true;posts=true", y=14)
L.entity(7, 56, "checkpoint", "", y=14)
L.entity(6, 58, "gear", "", y=14)
L.entity(7, 59, "zone", "id=decolar;w=8;h=4;d=8", y=14)
L.entity(7, 62, "rocket", "launch=true", y=14)

# ---------- cartão 64A: Vale do Castelo (opcional) ----------
L.put(44, 50, "checkpoint")
L.entity(39, 66, "castle", "size=small;look=ice", y=1, yaw=90)
L.entity(39, 66, "itempickup", "id=paint", y=1)
L.entity(37, 66, "chest", "kind=nut;amount=12", y=1)
L.put(46, 52, "checkpoint")
tower_over(L, 46, 54, 0, 1.0, "heart", "", n=4, crumbles=2, kind="ice")
L.entity(31, 54, "chest", "kind=nut;amount=6", y=1)
pool(L, 42, 54, 3, 7, "ice", base=1.0)
L.put(32, 51, "giant")
L.put(47, 76, "snowman", "every=4")
L.put(30, 76, "tower", "every=4;range=10")

# ---------- cartão 64A: mais vilões no caminho de sempre ----------
L.put(39, 13, "charger", "color=8B6B4A")
L.entity(23, 57, "monkey", "every=4", y=6)
L.entity(15, 60, "bomber", "every=4", y=8)
L.put(25, 16, "snowman", "every=5")

# ---------- missões ----------
L.mission("base", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("oficina", ("ability:glide", 1, "wing"))
L.mission("ponte", ("checkpoint:*", 3, "flag"))
L.mission("ruina", ("collect:gear", 1, "gear"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("decolar", ("collect:gear", 1, "gear"), ("zone:decolar", 1, "star"))

finish(L)
