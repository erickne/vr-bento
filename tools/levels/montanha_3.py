"""montanha-3 "Caverna de Gelo": ESPIRAL quadrada que sobe para dentro, do canto da nave até o mirante do centro.

Trechos, em ordem (cinco braços separados por rocha; a criança só muda de braço andando pela ponta):
  1 campina da nave com bola de neve (caminho livre ao lado)   2 rampa leste, a subida
  3 túnel de gelo com pinguins, baú e item escondido; ao lado, a coluna de vento (`updraft`) leva a uma ponta com coração
  4 rampa oeste   5 braço do alto, escada de corda até o mirante e tirolesa gigante de volta à nave
Peças novas: `updraft` (sozinha e segura, na primeira vez do mundo) e `snowball`. Rode: python3 tools/levels/montanha_3.py

Cartão 64A (tudo opcional, a leste do braço 1): o Platô do Boneco de Neve, com troncos e pedras que caem sobre a
água gelada, caixa de empurrar até o botão que abre o nicho do baú; e, do outro lado do abismo, por uma ponte com
buraco no meio e vento de lado, o Mirante do Gigante com a mochila a jato e o pernas-de-pau. No caminho de sempre:
clima de gruta gelada no túnel, javali de lata no braço 3 e pássaro-drone no braço 1.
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


L = Level("montanha-3", "Caverna de Gelo", "mountain", 60, 40)

# ---------- chão: tudo é rocha (9) menos os braços; só há alturas até 8 ----------
L.fill(0, 0, 39, 59, 9)
L.fill(2, 2, 6, 40, 0)                         # braço 1: norte, para leste
L.fill(7, 22, 8, 24, 0)                        # nicho do coração, ao sul do braço 1
L.stairs(7, 36, 25, 40, 0, 4, along="r")       # braço 2: leste, para o sul, sobe 4
L.fill(26, 8, 30, 40, 4)                       # braço 3: sul, para oeste
L.stairs(25, 8, 17, 12, 4, 7, along="r")       # braço 4: oeste, para o norte, sobe mais 3
L.fill(12, 8, 16, 30, 8)                       # braço 5: o alto, para leste
L.fill(10, 14, 11, 16, 8)                      # nicho do coração, ao norte do braço 5
L.fill(22, 30, 24, 34, 7)                      # ponta da coluna de vento (só se chega pelo vento)
L.fill(2, 41, 6, 42, 0)                        # cartão 64A: passagem do braço 1 para o leste
L.fill(2, 43, 14, 49, 0)                       # A: Platô do Boneco de Neve
L.fill(2, 50, 3, 51, 0)                        # nicho do baú, atrás da grade
L.mark(4, 50, 30, 57, ".")                     # abismo (rocha em volta: nenhum chão alinhado do outro lado)
L.mark(15, 43, 30, 51, ".")
L.fill(18, 52, 30, 57, 0)                      # B: Mirante do Gigante, na diagonal do platô
moat(L)

# ---------- 1: campina e bola de neve ----------
L.spawn(4, 4, yaw=90)
L.put(3, 5, "checkpoint")
L.line(5, 6, 5, 12, "nut", every=2)            # 4 porcas à vista
L.put(3, 12, "zone", "id=nave;w=8;h=4;d=8")
L.entity(3, 12, "rocket", "tilt=30", yaw=60)
L.put(5, 16, "creature", "species=goat;behavior=wander;roam=3")
L.put(3, 18, "creature", "species=goat;behavior=shy;roam=3")
L.put(6, 20, "pen", "radius=3")
L.put(5, 26, "snowball", "path=12,0;r=0.8;speed=3")   # rola na fileira 5; as fileiras 2 a 4 ficam livres
L.line(3, 24, 3, 32, "nut", every=4)
L.put(4, 35, "checkpoint")

# ---------- 2: rampa leste ----------
L.line(10, 38, 24, 38, "nut", every=5)
L.put(8, 38, "checkpoint")

# ---------- 3: túnel de gelo e coluna de vento ----------
L.put(27, 38, "checkpoint")
L.entity(28, 22, "tunnel", "w=6;d=24;h=3;yaw=90")
L.put(28, 28, "creature", "species=penguin;behavior=wander;roam=2")
L.put(29, 24, "creature", "species=penguin;behavior=shy;roam=2")
L.put(27, 18, "secret", "id=montanha_mochila")
L.put(29, 20, "chest", "kind=nut;amount=8")
L.put(30, 33, "pen", "radius=3")
L.put(26, 32, "updraft", "height=8;radius=1.5")
L.put(23, 32, "heart")
L.put(8, 23, "heart")                          # nicho ao sul do braço 1
L.put(10, 15, "heart")                         # nicho ao norte do braço 5
L.put(23, 31, "nut"); L.put(23, 33, "nut")

# ---------- 4: rampa oeste ----------
L.put(26, 10, "checkpoint")
L.line(24, 10, 18, 10, "nut", every=3)

# ---------- 5: o alto, escada de corda e tirolesa ----------
L.put(14, 10, "checkpoint")
L.put(15, 17, "creature", "species=goat;behavior=jumper;roam=3")
L.put(14, 16, "patrol", "look=alien;speed=2.5;sight=7;leash=10;path=0,10|0,-10")
L.line(13, 12, 13, 28, "nut", every=4)
L.put(14, 29, "checkpoint")
L.entity(14, 30, "ladder", "h=6;yaw=90;look=rope", y=8)
L.entity(14, 33, "deck", "w=6;d=6;rail=true;posts=true", y=14)
L.entity(14, 33, "gear", "", y=14)
x0, z0 = L.xz(14, 33)
x1, z1 = L.xz(2, 8)
L.entity(14, 33, "zipline", f"dx={x1 - x0:g};dy=-14;dz={z1 - z0:g};speed=9;rise=6.5;endrise=1.5", y=14, yaw=-110)

# ---------- cartão 64A: A, Platô do Boneco de Neve ----------
L.put(5, 43, "checkpoint")
tower_over(L, 4, 47, 180, 0.0, "chest", "kind=nut;amount=10", n=4, crumbles=2, kind="ice")
pool(L, 8, 47, 5, 7, "ice")
L.put(13, 44, "snowman", "every=4")
L.put(10, 44, "button", "signal=nicho")
L.put(10, 46, "pushcrate")
L.entity(2.5, 49.5, "gate", "w=4;signal=nicho", y=0, yaw=90)
L.put(2, 51, "heart"); L.put(3, 51, "nut", "amount=4")

# ---------- cartão 64A: ponte com buraco sobre o abismo, com vento de lado ----------
L.put(13, 48, "checkpoint")
L.entity(14.4, 49.4, "gapbridge", "length=10;gap=1.6;w=2.2", y=0, yaw=143)
L.entity(14.4, 49.4, "gust", "length=10;width=3;force=1.5;on=1.2;off=3.5", y=0, yaw=143)

# ---------- cartão 64A: B, Mirante do Gigante ----------
L.put(19, 53, "checkpoint")
L.put(26, 55, "giant")
L.put(22, 56, "tower", "every=4;range=10")
L.put(29, 56, "itempickup", "id=jetpack")
L.put(29, 53, "chest", "kind=nut;amount=8")
L.put(18, 57, "prop", "model=rock_tallA;size=2")

# ---------- cartão 64A: caminho de sempre mais vivo ----------
L.entity(28, 24, "mood", "theme=ice;w=26;h=5;d=10;dark=0.45;music=ice", y=4)
L.put(27, 13, "charger", "color=8B6B4A")
L.entity(4, 31, "bomber", "every=4", y=0)
L.put(15, 25, "snowman", "every=5")

# ---------- missões ----------
L.mission("campo", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("subida", ("checkpoint:*", 3, "flag"))
L.mission("gelo", ("deliver:penguin", 2, "paw"))
L.mission("topo", ("collect:gear", 1, "gear"))
L.mission("nave", ("zone:nave", 1, "star"))

finish(L)
