"""montanha-2 "Teleféricos": SERPENTE de quatro faixas empilhadas, ligadas nas pontas (escada, mola, escada).

Trechos, em ordem (a nave fica no canto sudoeste; a serpente sobe e volta de tirolesa):
  1 campina da nave (plana) e corredor de estalactites (`icicle`, lado sul livre)   2 estação da tenda: pinguins, baú
  3 teleférico: tirolesa sobre a vala e mola                             4 faixa do gelo (`ice`) e ponte com tábuas faltando
  5 cume e tirolesa longa de volta à nave
Faixas separadas por valas de 3 células: só se passa pelas peças de ligação. Peças novas: `icicle` (sozinha na primeira vez do
mundo, com caminho livre ao lado) e `ice`. Rode: python3 tools/levels/montanha_2.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

def moat(L, min_height=8):
    """Abre um fosso de 1 célula em volta do chão alto: a rocha (9) fica fora do alcance do pulo simples."""
    marks = [(r, c) for r in range(L.rows) for c in range(L.cols)
             if L.h[r][c] != "9" and L.height(r, c) >= min_height]
    for r, c in marks:
        for rr in range(r - 1, r + 2):
            for cc in range(c - 1, c + 2):
                if 0 <= rr < L.rows and 0 <= cc < L.cols and L.h[rr][cc] == "9":
                    L.h[rr][cc] = "."


L = Level("montanha-2", "Teleféricos", "mountain", 60, 40)

# ---------- chão: tudo é rocha (9) menos as faixas; só há alturas até 8 ----------
L.fill(0, 0, 39, 59, 9)
L.fill(31, 2, 37, 45, 0)                       # faixa 1 (sul, para leste)
L.stairs(30, 38, 28, 45, 1, 3, along="r")      # ligação 1
L.fill(21, 30, 27, 45, 4)                      # faixa 2, parte leste
L.fill(21, 2, 27, 21, 2)                       # faixa 2, parte oeste (rocha nas colunas 22 a 29: só a tirolesa passa)
L.fill(18, 3, 20, 6, 6)                        # ligação 2: o poço, 4 degraus acima da faixa 2 (mola)
L.fill(11, 2, 17, 15, 6)                       # faixa 3, parte oeste
L.fill(11, 22, 17, 45, 6)                      # faixa 3, parte leste
for col, h in zip(range(16, 22), (5, 4, 4, 4, 4, 5)):
    L.fill(11, col, 17, col, h)                # vala rasa sob a ponte de corda
L.stairs(10, 38, 8, 45, 6, 8, along="r")       # ligação 3
L.fill(1, 2, 7, 45, 8)                         # faixa 4 (cume, para oeste)
moat(L)
# cartão 64A: vale da mina a leste da faixa 1 e abismo a leste do cume
L.fill(21, 48, 37, 57, 0)                      # vale da mina
L.fill(33, 46, 35, 47, 0)                      # passagem da faixa 1 para o vale (com porteira)
kit64a.pit(L, 1, 47, 7, 57)                    # abismo: rocha em volta, só o cume encosta

# ---------- 1: campina e estalactites ----------
L.spawn(34, 4, yaw=90)
L.put(35, 6, "checkpoint")
L.line(34, 7, 34, 12, "nut", every=2)          # 3 porcas à vista
L.put(33, 3, "nut")
L.put(32, 12, "zone", "id=nave;w=8;h=4;d=8")
L.entity(32, 12, "rocket", "tilt=45", yaw=-30)
L.put(32, 6, "creature", "species=goat;behavior=wander;roam=3")
L.put(36, 9, "creature", "species=goat;behavior=shy;roam=3")
L.put(36, 15, "pen", "radius=3")
L.put(35, 19, "checkpoint")                    # começo do corredor
for c in (25, 30, 35):
    L.put(32, c, "icicle", "h=3.2")            # só na fileira norte; sul livre
L.line(35, 22, 35, 36, "nut", every=3)
L.put(37, 41, "heart")                         # canto sul, fora da rota

# ---------- 2: estação da tenda ----------
L.put(26, 43, "checkpoint")
L.entity(24, 41, "house", "w=6;d=6;h=3;look=tent;door=s")
L.put(24, 41, "chest", "kind=nut;amount=8")
L.put(26, 36, "creature", "species=penguin;behavior=wander;roam=3")
L.put(22, 36, "creature", "species=penguin;behavior=shy;roam=3")
L.put(24, 33, "pen", "radius=3")

# ---------- 3: teleférico e mola ----------
L.put(26, 31, "checkpoint")
x0, z0 = L.xz(24, 30)
x1, z1 = L.xz(24, 20)
L.entity(24, 30, "zipline", f"dx={x1 - x0:g};dy=-2;dz={z1 - z0:g};speed=8;rise=6;endrise=6", y=4, yaw=-90)
L.put(22, 14, "gear")
L.line(26, 8, 26, 18, "nut", every=5)
L.put(27, 3, "heart")                          # canto sudoeste da estação
L.put(22, 6, "checkpoint")
L.put(22, 4, "spring", "height=7")                # sobe a parede de 4 degraus até o poço

# ---------- 4: gelo, ponte com tábuas faltando, vilão ----------
L.put(16, 5, "checkpoint")
L.put(14, 11, "ice", "size=8x3")               # colunas 7-14, fileiras 13-15; duas fileiras livres de cada lado
L.line(12, 7, 12, 14, "nut", every=3)
L.entity(14, 16, "ropebridge", "length=11;width=1.6;yaw=90;gaps=3,7", y=6)
L.put(16, 14, "checkpoint")
L.put(14, 30, "chaser", "look=hooded;speed=3;sight=8;leash=12")
L.line(16, 24, 16, 36, "nut", every=4)
L.put(17, 44, "secret", "id=montanha_chifres")
L.put(14, 36, "gear")

# ---------- 5: cume e tirolesa longa ----------
L.put(7, 41, "checkpoint")
L.put(3, 34, "crate", "drop=nut;amount=3")
L.line(5, 40, 5, 26, "nut", every=7)
L.put(4, 22, "heart")
L.put(5, 14, "checkpoint")
L.put(3, 8, "gear")
x0, z0 = L.xz(4, 4)
x1, z1 = L.xz(37, 8)
L.entity(4, 4, "zipline", f"dx={x1 - x0:g};dy=-8;dz={z1 - z0:g};speed=9;rise=10;endrise=6", y=8, yaw=170)

# ---------- cartão 64A: mina, cabine sobre o abismo, vilões ----------
# Mina (opcional): porteira com alavanca na ponta da faixa 1; lá dentro tem carrinho, elevador e o baú da galeria.
L.entity(34, 46.5, "gate", "w=6;signal=mina")
L.put(36, 43, "lever", "signal=mina")
L.entity(26, 52.5, "mine", "size=small")
L.line(35, 49, 35, 56, "nut", every=3)
# Cabine do teleférico: uma plataforma vai e volta sobre o abismo até a laje do coração (cair custa um coração).
L.entity(4, 46.6, "platform", "dx=13;dz=0;seconds=4.5;wait=1.5;w=3;d=3", y=8)
L.entity(4, 55.4, "deck", "w=4;d=5;look=stone;rail=true", y=8)
L.entity(3.4, 55.4, "chest", "kind=nut;amount=12", y=8)
L.entity(4.8, 55.4, "heart", y=8)
# vilões: boneco de neve no cume e um rival que faz ronda na faixa 2
L.put(2, 28, "snowman", "every=4")
L.put(23, 10, "patrol", "look=rival;speed=2.4;sight=6;leash=9;path=8,0|-6,0")

# ---------- missões ----------
L.mission("caminho", ("collect:nut", 4, "nut"))
L.mission("cabras", ("deliver:goat", 2, "paw"))
L.mission("tenda", ("collect:nut", 8, "nut"))
L.mission("teleferico", ("checkpoint:*", 3, "flag"))
L.mission("estacao", ("collect:gear", 1, "gear"))
L.mission("pinguins", ("deliver:penguin", 2, "paw"))
L.mission("nave", ("collect:gear", 2, "gear"), ("zone:nave", 1, "star"))

kit64a.save(L, items=["magnet", "jetpack", "icegun"])
