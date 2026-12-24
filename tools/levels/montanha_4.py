"""montanha-4 "Corrida até o Mirante": TORRE. Um maciço de pedra no meio e uma escada de quatro lados que o contorna subindo.

Trechos, em ordem:
  1 planície da nave: corrida do Zuca (reta e plana) e cabras         2 lado sul: gelo (`ice`) numa subida suave
  3 lado leste: bola de neve (`snowball`) que rola ao longo da faixa  4 lado norte: estalactites (`icicle`) com o sul livre
  5 lado oeste e mirante no alto (7 degraus); tirolesa de volta à nave
O Zuca corre da largada até a bandeira de chegada, na entrada da torre, sempre no plano. Rode: python3 tools/levels/montanha_4.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

def moat(L, min_height=8):
    """Abre um fosso de 1 célula em volta do chão alto: a rocha (9) fica fora do alcance do pulo simples."""
    marks = [(r, c) for r in range(L.rows) for c in range(L.cols)
             if L.h[r][c] != "9" and L.height(r, c) >= min_height]
    for r, c in marks:
        for rr in range(r - 1, r + 2):
            for cc in range(c - 1, c + 2):
                if 0 <= rr < L.rows and 0 <= cc < L.cols and L.h[rr][cc] == "9":
                    L.h[rr][cc] = "."


L = Level("montanha-4", "Corrida até o Mirante", "mountain", 60, 40)

# ---------- chão: tudo é rocha (9); o maciço da torre fica no meio (fileiras 9 a 20, colunas 22 a 36) ----------
L.fill(0, 0, 39, 59, 9)
L.fill(27, 2, 37, 45, 0)                       # planície da nave
L.fill(26, 14, 26, 14, 0)                      # a única passagem da planície para a torre
L.stairs(22, 14, 25, 21, 0, 2, along="c")      # lado sul: entrada, sobe devagar
L.fill(22, 22, 25, 36, 2)                      # lado sul: patamar do gelo
L.stairs(25, 37, 9, 41, 2, 6, along="r")       # lado leste
L.fill(4, 37, 8, 41, 6)                        # canto nordeste
L.stairs(4, 36, 8, 17, 6, 7, along="c")        # lado norte
L.fill(9, 17, 20, 21, 7)                       # lado oeste e mirante, no alto da torre
moat(L)

# ---------- 1: planície e corrida ----------
L.spawn(32, 4, yaw=90)
L.put(33, 6, "checkpoint")
L.line(30, 6, 30, 12, "nut", every=2)          # 4 porcas à vista
L.put(29, 11, "zone", "id=nave;w=8;h=4;d=8")
L.entity(29, 11, "rocket", "tilt=40", yaw=-50)
# Zuca aposta corrida pela faixa sul, no plano, até a entrada da torre.
L.put(36, 5, "racer", "id=corrida;speed=3.6;start=5;path=14,0|28,0")
L.put(34, 20, "checkpoint")
L.put(31, 24, "creature", "species=goat;behavior=wander;roam=3")
L.put(34, 28, "creature", "species=goat;behavior=jumper;roam=3")
L.put(30, 32, "pen", "radius=3")
L.entity(32.5, 42.5, "tunnel", "w=4;d=8;h=3;yaw=0")
L.put(32, 42, "secret", "id=montanha_botas")
L.put(37, 44, "heart")

# ---------- 2: lado sul, gelo ----------
L.put(24, 19, "checkpoint")
L.put(24, 30, "ice", "size=8x3")               # colunas 26-33, fileiras 23-25; a fileira 22 fica livre
L.line(22, 26, 22, 34, "nut", every=4)

# ---------- 3: lado leste, bola de neve ----------
L.put(24, 39, "checkpoint")
L.put(16, 37, "snowball", "path=8,0;r=0.8;speed=3")
L.line(20, 39, 10, 39, "nut", every=5)
L.put(14, 41, "heart")

# ---------- 4: lado norte, estalactites ----------
L.put(6, 38, "checkpoint")
for c in (31, 26, 21):
    L.put(4, c, "icicle", "h=3.2")             # fileira norte; as fileiras 6 a 8 ficam livres
L.line(7, 34, 7, 20, "nut", every=5)
L.put(6, 18, "gear")

# ---------- 5: lado oeste e mirante ----------
L.put(10, 18, "checkpoint")
L.put(13, 19, "creature", "species=penguin;behavior=wander;roam=2")
L.put(16, 18, "chest", "kind=nut;amount=8")
L.put(18, 19, "zone", "id=mirante;w=6;h=4;d=6")
L.put(19, 20, "gear")
x0, z0 = L.xz(19, 18)
x1, z1 = L.xz(36, 9)
L.entity(19, 18, "zipline", f"dx={x1 - x0:g};dy=-7;dz={z1 - z0:g};speed=9;rise=7", y=7, yaw=-170)

# ---------- missões ----------
L.mission("trilha", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("corrida", ("checkpoint:*", 3, "flag"))
L.mission("estalactites", ("collect:gear", 1, "gear"))
L.mission("mirante", ("zone:mirante", 1, "star"))
L.mission("nave", ("collect:gear", 1, "gear"), ("zone:nave", 1, "star"))

L.save()
