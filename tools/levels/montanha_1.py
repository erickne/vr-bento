"""montanha-1 "Pé da Montanha": ANEL em volta de um maciço de pedra, com seis trechos e uma tirolesa de volta à nave.

Trechos, em ordem (sentido horário a partir da nave, no canto sudoeste):
  1 campina da nave (plana: porcas, cabras, cercado)     2 lago congelado (gelo, margens largas dos dois lados)
  3 subida de 8 degraus, cabana e pico de mola           4 platô norte: bola de neve e ponte de corda sobre a vala
  5 descida leste (escada)  6 terras baixas: túnel com segredo, pinguins, e tirolesa até a nave
Peças novas, uma por trecho e sozinhas: `ice` (trecho 2) e `snowball` (trecho 4).
Rode: python3 tools/levels/montanha_1.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

def moat(L, min_height=7):
    """Abre um fosso de 1 célula em volta do chão alto: a rocha (9) fica fora do alcance do pulo simples."""
    marks = [(r, c) for r in range(L.rows) for c in range(L.cols)
             if L.h[r][c] != "9" and L.height(r, c) >= min_height]
    for r, c in marks:
        for rr in range(r - 1, r + 2):
            for cc in range(c - 1, c + 2):
                if 0 <= rr < L.rows and 0 <= cc < L.cols and L.h[rr][cc] == "9":
                    L.h[rr][cc] = "."


L = Level("montanha-1", "Pé da Montanha", "mountain", 60, 40)

# ---------- chão: tudo é rocha (9) menos os caminhos; só há alturas até 8 ----------
L.fill(0, 0, 39, 59, 9)
L.fill(29, 2, 37, 14, 0)                       # 1 campina da nave
L.fill(18, 2, 28, 10, 0)                       # 2 lago congelado (faixa oeste)
L.stairs(17, 2, 10, 10, 1, 5, along="r")       # 3 subida, um degrau por fileira
L.fill(2, 2, 9, 32, 5)                         # 3-4 platô norte, parte oeste
for col, h in zip(range(33, 39), (4, 3, 2, 2, 3, 4)):
    L.fill(2, col, 10, col, h)                 # vala rasa sob a ponte de corda
L.fill(2, 39, 10, 57, 5)                       # 4 platô norte, parte leste
L.fill(2, 3, 4, 5, 8)                          # pico: só se chega de mola
L.fill(2, 2, 4, 2, 9); L.fill(2, 6, 4, 6, 9)   # rocha ao lado do pico: ele só encosta no platô pelo sul
L.stairs(11, 49, 14, 57, 4, 1, along="r")      # 5 descida leste
L.fill(15, 49, 28, 57, 0)                      # 6 faixa leste das terras baixas
L.fill(29, 25, 37, 57, 0)                      # 6 faixa sul
L.stairs(29, 20, 37, 24, 4, 0, along="c")      # rampa que sobe até a plataforma da tirolesa
L.fill(29, 16, 37, 19, 4)                      # plataforma da tirolesa
L.mark(29, 15, 37, 15, ".")                    # um buraco de 1 célula a separa da campina: ninguém sobe, só desce
L.fill(26, 31, 28, 38, 0)                      # nicho do coração
moat(L)
# cartão 64A: fenda no maciço (fosso com uma beira só, no platô norte) e gruta de gelo atrás do nicho
kit64a.pit(L, 11, 14, 22, 26)
kit64a.ledge(L, 10, 20, 5)
L.fill(18, 31, 24, 38, 0)                      # gruta de gelo
L.fill(25, 34, 25, 35, 0)                      # porta da gruta (2 células, com grade)

# ---------- 1: campina da nave (plana; os primeiros 30 segundos) ----------
L.spawn(34, 4, yaw=90)
L.put(35, 6, "checkpoint")
L.line(34, 7, 34, 12, "nut", every=2)          # 3 porcas à vista: primeira missão
L.put(31, 12, "zone", "id=nave;w=8;h=4;d=8")
L.entity(31, 12, "rocket", "tilt=60", yaw=20)
L.put(32, 5, "creature", "species=goat;behavior=wander;roam=3")
L.put(36, 9, "creature", "species=goat;behavior=shy;roam=3")
L.put(36, 13, "pen", "radius=3")
L.put(33, 4, "nut")

# ---------- 2: lago congelado (a peça `ice` aparece sozinha, com chão firme em volta) ----------
L.put(28, 6, "checkpoint")
L.put(23, 6, "ice", "size=5x7")                # colunas 4-8, fileiras 20-26
L.line(21, 4, 21, 8, "nut", every=2)           # porcas em cima do gelo
L.put(19, 3, "nut"); L.put(27, 3, "nut"); L.put(27, 9, "nut")
L.put(19, 9, "checkpoint")

# ---------- 3: subida de 8 degraus, cabana no alto e pico de mola ----------
L.put(16, 4, "nut"); L.put(14, 8, "nut"); L.put(12, 4, "nut")
L.put(17, 7, "checkpoint")
L.put(8, 6, "checkpoint")
L.entity(5, 16, "house", "w=6;d=6;h=3;look=cabin;door=s")
L.put(5, 16, "chest", "kind=nut;amount=8")
L.put(6, 4, "spring", "height=7")              # leva ao pico (altura 13)
L.put(3, 4, "gear")
L.put(3, 3, "heart")                           # no pico: pede o desvio da mola
L.put(6, 10, "zone", "id=mirante;w=6;h=4;d=6")
L.put(9, 19, "creature", "species=goat;behavior=jumper;roam=3")

# ---------- 4: bola de neve (sozinha, no platô largo) e ponte de corda ----------
L.put(7, 22, "checkpoint")
L.put(8, 27, "snowball", "path=0,12;r=0.8;speed=3")   # rola de sul a norte, entre as fileiras 8 e 3
L.line(4, 20, 4, 30, "nut", every=2)
L.put(6, 31, "checkpoint")
L.entity(6, 33, "ropebridge", "length=11;width=1.6;yaw=90", y=5)
L.put(6, 41, "checkpoint")
L.line(8, 42, 8, 55, "nut", every=3)

# ---------- 5: descida leste e terras baixas: túnel com segredo ----------
L.put(7, 52, "heart")                          # no canto do platô, fora da rota
L.put(16, 53, "checkpoint")
L.line(17, 51, 17, 56, "nut", every=2)
L.entity(22.5, 53.5, "tunnel", "w=4;d=8;h=3;yaw=0")
L.put(22, 53, "chest", "kind=nut;amount=6")
L.put(23, 54, "secret", "id=montanha_gorro")

# ---------- 6: faixa sul: cercado, pinguins, tirolesa até a nave ----------
L.put(31, 53, "checkpoint")
L.put(27, 54, "nut")
L.line(33, 52, 33, 28, "nut", every=4)
L.put(35, 38, "pen", "radius=3")
L.put(33, 46, "creature", "species=penguin;behavior=wander;roam=3")
L.put(36, 42, "creature", "species=penguin;behavior=shy;roam=3")
L.put(36, 30, "creature", "species=goat;behavior=wander;roam=3")
L.put(27, 35, "heart")                         # no nicho, fora da rota
L.put(30, 26, "checkpoint")
L.put(33, 17, "gear")
x0, z0 = L.xz(33, 16)
x1, z1 = L.xz(33, 8)
L.entity(33, 16, "zipline", f"dx={x1 - x0:g};dy=-4;dz={z1 - z0:g};speed=8", y=4, yaw=-90)

# ---------- cartão 64A ----------
# Fenda: da beira do platô, ponte de corda com tábuas faltando até uma laje; lajotas que caem levam à laje
# do baú. Cair na fenda volta à bandeira do platô (custa um coração).
L.entity(11, 20, "ropebridge", "length=9;width=1.4;gaps=4,5,10,11;yaw=180", y=5)
L.entity(16.4, 20, "deck", "w=4;d=3;look=stone;rail=true", y=5)
L.entity(16.4, 21.6, "droptiles", "n=3;w=2;delay=0.7;respawn=3", y=5, yaw=90)
L.entity(16.4, 25, "deck", "w=3;d=4;look=stone;rail=true", y=5.5)
L.entity(16, 25, "chest", "kind=nut;amount=12", y=5.5)
L.entity(17.3, 25, "heart", y=5.5)
# vento de lado na ponte de corda do caminho (o corrimão segura)
L.entity(6, 33, "gust", "length=12;width=4;force=2;on=2;off=3", yaw=90)
# Gruta de gelo: empurrar a caixa até o botão abre a grade; dentro, cristais, baú e coração.
L.entity(21.5, 34.5, "cavepart", "kind=crystal;w=12;d=12;open=s;mood=cave")
L.entity(25, 34.5, "gate", "w=4;signal=gruta")
L.put(26, 33, "button", "signal=gruta")
L.put(26, 35, "pushcrate")
L.put(20, 34, "chest", "kind=nut;amount=10"); L.put(21, 36, "heart"); L.put(22, 33, "nut")
# vilões: gigante de pedra na faixa sul larga e sapo-robô no platô norte
L.put(34, 34, "giant")
L.put(4, 46, "hopper", "superjump=0")

# ---------- missões ----------
L.mission("neve", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("pico", ("collect:gear", 1, "gear"))
L.mission("mirante", ("zone:mirante", 1, "star"))
L.mission("ponte", ("checkpoint:*", 3, "flag"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

kit64a.save(L, items=["magnet", "jetpack"])  # cartão 106: a mochila fica no cinto
