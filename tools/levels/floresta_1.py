"""floresta-1 "Clareira": um ANEL em volta de uma rocha. Cinco trechos em fila (clareira, campina com lama, lagoa
com folhas, colina, cabana), cada um fechado por paredes de pedra com uma porta, e uma bandeira no começo de cada um.
Os primeiros passos são planos e sem perigo (tutorial); mud e lilypad aparecem aqui pela primeira vez, cada um sozinho."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

L = Level("floresta-1", "Clareira", "forest", 60, 40)
WALL = 9   # com só dígitos no mapa, '9' é parede: ninguém sobe


def zip_to(r0, c0, r1, c1):
    """Argumentos dx;dz de uma tirolesa que sai da célula (r0, c0) e chega à (r1, c1)."""
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return f"dx={x1 - x0:g};dz={z1 - z0:g}"


# --- chão: o anel (corredores de 10 a 12 células) em volta da rocha central ---
L.fill(2, 2, 37, 57, 0)
L.fill(12, 14, 27, 45, WALL)                 # rocha no meio do anel

# portas: parede de 2 células de espessura com uma abertura de 3 (altura 0)
L.fill(28, 18, 37, 19, WALL); L.fill(32, 18, 34, 19, 0)    # T1|T2 (antes dela, a valeta da col. 17)
L.mark(28, 17, 37, 17, ".")                                 # valeta de 1 célula: o primeiro pulo
L.fill(26, 46, 27, 57, WALL); L.fill(26, 50, 27, 52, 0)    # T2|T3
L.fill(10, 46, 11, 57, WALL); L.fill(10, 50, 11, 52, 0)    # T3|T4
L.fill(2, 14, 11, 15, WALL);  L.fill(5, 14, 7, 15, 0)      # T4|T5
L.fill(26, 2, 27, 13, WALL);  L.fill(26, 6, 27, 8, 0)      # T5|T1 (volta para a nave)

# --- T1: clareira da nave (plana, sem perigo: os primeiros 30 segundos) ---
L.spawn(34, 5, yaw=90)
L.put(31, 3, "rocket", "tilt=75")
L.put(30, 7, "zone", "id=motor;w=4;h=3;d=4")
L.line(34, 7, 34, 15, "nut", every=2)                       # 5 porcas à vista
L.put(36, 9, "checkpoint")                                   # começo do trecho 1
L.put(33, 16, "checkpoint")                                  # logo antes da valeta
L.put(36, 14, "nut")

# --- T2: campina dos bichos, com a primeira lama (sozinha, com um desvio livre dos dois lados) ---
L.put(33, 22, "checkpoint")                                  # começo do trecho 2
L.line(30, 23, 30, 37, "nut", every=2)
L.put(33, 30, "mud", "size=3x3")                             # a lama: três porcas em cima, chão limpo em volta
L.put(33, 29, "nut"); L.put(33, 31, "nut"); L.put(32, 30, "nut")
L.put(30, 42, "creature", "species=bunny;behavior=wander;roam=3")
L.put(35, 44, "creature", "species=fox;behavior=shy;roam=3")
L.put(31, 47, "creature", "species=squirrel;behavior=wander;roam=3")
L.put(36, 40, "creature", "species=hedgehog;behavior=wander;roam=2")
L.put(34, 54, "pen", "radius=3")
L.line(36, 46, 36, 52, "nut", every=2)
L.fill(39, 43, 39, 45, 0)                                    # beiral ao sul, depois de um vão de 1 célula
L.put(39, 44, "heart")
L.put(39, 43, "nut")

# --- T3: lagoa, com a primeira folha de vitória-régia (sozinha, em água rasa) ---
L.put(24, 51, "checkpoint")                                  # começo do trecho 3
L.mark(14, 48, 23, 55, "~")
L.fill(17, 50, 20, 53, 0)                                    # ilha
L.fill(14, 55, 14, 55, 0)                                    # ilhota da ponta
L.entity(19, 48, "lilypad", "r=1.2;sink=3", y=0)
L.entity(19, 49, "lilypad", "r=1.2;sink=3", y=0)
L.entity(19, 54, "lilypad", "r=1.2;sink=3", y=0)
L.entity(19, 55, "lilypad", "r=1.2;sink=3", y=0)
for c in (48, 49, 54, 55):
    L.entity(19, c, "nut", "", y=0.3)
L.put(18, 51, "gear")
L.put(19, 52, "nut")
L.put(14, 55, "heart")
L.line(13, 46, 24, 46, "nut", every=2)
L.line(13, 57, 24, 57, "nut", every=3)
L.put(22, 56, "creature", "species=bunny;behavior=wander;roam=2")

# --- T4: colina, de baixo até o topo (8 degraus, um por coluna) e de volta ao chão ---
L.put(8, 51, "checkpoint")                                   # começo do trecho 4
L.line(5, 48, 5, 56, "nut", every=2)
for i, c in enumerate(range(44, 36, -1)):
    L.fill(2, c, 11, c, i + 1)                               # subida (colunas 44 a 37)
L.fill(2, 28, 11, 36, 8)                                     # topo plano
for i, c in enumerate(range(27, 19, -1)):
    L.fill(2, c, 11, c, 7 - i)                               # descida (colunas 27 a 20)
L.put(6, 45, "checkpoint")                                   # pé da colina
L.put(6, 36, "checkpoint")                                   # topo
L.line(6, 44, 6, 37, "nut", every=1)
L.entity(4, 32, "deck", "w=4;d=4;rail=true;posts=true", y=8)
L.entity(4, 32, "secret", "id=floresta_chapeu", y=8)
L.put(9, 30, "gear")
L.entity(10, 28, "zipline", zip_to(10, 28, 8, 18) + ";dy=-8;speed=7", y=8)   # desce para a porta do trecho 5
L.put(4, 40, "creature", "species=bunny;behavior=wander;roam=2")

# --- T5: cabana e caminho de volta à nave ---
L.put(6, 12, "checkpoint")                                   # começo do trecho 5
L.entity(5, 6, "house", "w=6;d=6;h=3;look=cabin;door=s", y=0)
L.entity(5, 6, "chest", "kind=nut;amount=10", y=0)
L.put(4, 5, "gear")
L.line(10, 3, 10, 12, "nut", every=3)
L.put(14, 8, "creature", "species=squirrel;behavior=shy;roam=3")
L.put(19, 5, "creature", "species=hedgehog;behavior=wander;roam=2")
L.line(15, 12, 24, 12, "nut", every=3)
L.put(21, 9, "gear")
L.fill(15, 0, 17, 0, 0)                                      # beiral a oeste, depois de um vão de 1 célula
L.mark(15, 1, 17, 1, ".")
L.put(16, 0, "heart")
L.put(23, 7, "checkpoint")                                   # antes da porta que volta à nave

# --- cartão 64A: grota, vento, moinho, vilões e a porta da cabana ---
# Grota: um fosso dentro da rocha do meio. Do topo da colina sai uma beira; troncos que sobem, uma ponte com
# buraco e uma laje com baú. Cair no fosso volta à bandeira do topo (custa um coração no normal).
kit64a.pit(L, 14, 18, 23, 41)
kit64a.ledge(L, 12, 32, 8); kit64a.ledge(L, 13, 32, 8)
L.entity(11, 31, "brazier"); L.entity(11, 33, "brazier")
L.entity(14.1, 32, "stumps", "count=3;gap=2.2;rise=0.5;radius=0.6;h=5;yaw=180", y=8)
L.entity(17.4, 32, "gapbridge", "length=8;gap=1.6;w=2", y=9, yaw=180)
L.entity(22.4, 32, "deck", "w=4;d=2.8;look=wood;rail=true", y=9)
L.entity(22.4, 31, "chest", "kind=nut;amount=12", y=9)
L.entity(22.4, 33, "heart", y=9)
for r in (15.2, 16.3):
    L.entity(r, 32, "nut", y=9.2)
# Campina: a primeira rajada de vento (bandeira levanta antes) e um moinho para subir.
L.entity(32.5, 39, "gust", "length=8;width=4;force=2.5;on=2;off=3")
L.entity(35.6, 25, "mill", "floors=2;look=wood;speed=30", yaw=180)
# Cabana: a porta tem grade; a alavanca do lado de fora abre (a engrenagem de dentro é a quarta, sobra).
L.entity(7.1, 6, "gate", "w=3;signal=cabana")
L.put(8, 9, "lever", "signal=cabana")
# Vilões: sapo-robô sem super salto perto da cabana e um javali na colina (nenhum atira nas primeiras fases).
L.put(17, 6, "hopper", "superjump=0")
L.put(4, 34, "charger")

# --- missões (6, curtas; nunca o mesmo tipo de meta duas vezes seguidas) ---
L.mission("andar", ("collect:nut", 5, "nut"))
L.mission("pular", ("checkpoint:*", 2, "flag"))
L.mission("bolha", ("bubble:bunny", 1, "bubble"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("colina", ("checkpoint:*", 3, "flag"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
# Cartão 106: a mochila a jato (achada na fase 3) fica no cinto daqui em diante.
kit64a.save(L, items=["jetpack"])
