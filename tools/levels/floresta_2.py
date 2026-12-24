"""floresta-2 "Rio das Molas": uma SERPENTE de quatro faixas, uma em cima da outra, ligadas por portas nas pontas.
T1 margem e rio de troncos; T2 torre de molas; T3 muralha de cipó (vinewall) e troncos podres (crumble); T4 bosque do
cervo, cercado e tirolesa de volta à nave. vinewall e crumble aparecem aqui pela primeira vez no mundo, cada um sozinho."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a

L = Level("floresta-2", "Rio das Molas", "forest", 60, 40)
WALL = 9   # com só dígitos no mapa, '9' é parede: ninguém sobe
X0, X1 = 8, 49


def zip_to(r0, c0, r1, c1):
    """Argumentos dx;dz de uma tirolesa que sai da célula (r0, c0) e chega à (r1, c1)."""
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return f"dx={x1 - x0:g};dz={z1 - z0:g}"


# --- chão: tudo parede, e as quatro faixas escavadas; portas de 3 células nas pontas ---
L.fill(2, X0, 37, X1, WALL)
L.fill(2, X0, 7, X1, 0)          # T4 (topo)
L.fill(10, X0, 16, X1, 0)        # T3
L.fill(19, X0, 25, X1, 0)        # T2
L.fill(28, X0, 37, X1, 0)        # T1 (nave)
L.fill(26, 9, 27, 11, 0)         # porta T1 -> T2 (oeste)
L.fill(17, 46, 18, 48, 0)        # porta T2 -> T3 (leste)
L.fill(8, 9, 9, 11, 0)           # porta T3 -> T4 (oeste)

# --- T1: margem, rio de troncos, margem oeste ---
L.spawn(34, 46, yaw=270)
L.put(36, 48, "rocket", "tilt=75")
L.put(31, 46, "zone", "id=motor;w=4;h=3;d=4")
L.put(33, 42, "checkpoint")                                  # começo do trecho 1
L.line(33, 40, 33, 36, "nut", every=2)
L.mark(28, 28, 37, 33, "~")                                  # rio raso
L.entity(33, 34, "stumps", "count=5;gap=2.2;yaw=270", y=0)
L.fill(34, 30, 35, 31, 0)                                    # ilhota no meio do rio
L.put(34, 30, "heart")
L.put(33, 26, "checkpoint")                                  # depois do rio
L.put(31, 18, "creature", "species=squirrel;behavior=shy;roam=3")
L.put(35, 14, "creature", "species=fox;behavior=shy;roam=3")
L.line(30, 12, 30, 24, "nut", every=3)
L.put(36, 10, "gear")

# --- T2: torre de molas (0 -> 5 -> 8), descida em degraus, caixas ---
L.put(24, 10, "checkpoint")                                  # começo do trecho 2
L.line(22, 9, 22, 13, "nut", every=2)
for c in range(16, 22): L.fill(19, c, 25, c, 5)              # andar 1
for c in range(22, 28):
    L.fill(19, c, 25, c, 7); L.fill(20, c, 24, c, 8)         # andar 2 (as bordas ficam em 7: não dá para pular na parede)
for i, c in enumerate(range(28, 35)): L.fill(19, c, 25, c, 7 - i)   # descida
for r in (20, 24):
    L.put(r, 14, "spring", "height=7")                       # 0 -> andar 1
    L.put(r, 20, "spring", "height=7")                       # andar 1 -> andar 2
L.put(22, 18, "checkpoint")
L.put(22, 25, "checkpoint")
L.line(21, 16, 21, 20, "nut", every=2)
L.put(22, 27, "gear")
L.entity(21, 23, "secret", "id=floresta_coroa", y=8)
for r, c in ((21, 40), (21, 43), (23, 41), (23, 44), (25, 42)):
    L.put(r, c, "crate", "drop=nut;amount=3")                # barrigada quebra
L.put(22, 48, "creature", "species=hedgehog;behavior=wander;roam=2")

# --- T3: muralha de cipó e troncos podres ---
L.put(14, 46, "checkpoint")                                  # começo do trecho 3
L.put(13, 42, "creature", "species=bunny;behavior=wander;roam=3")
L.line(12, 44, 12, 34, "nut", every=2)
L.fill(10, 30, 16, 31, WALL)                                 # muralha de 2 células, sem porta
L.entity(13, 32, "vinewall", "height=9;yaw=270", y=0)        # sobe pelo lado leste
L.entity(13, 30.5, "deck", "w=4;d=4;rail=true;posts=true", y=9)
L.entity(13, 29, "vinewall", "height=9;yaw=90", y=0)         # desce pelo lado oeste
L.entity(13, 30.5, "nut", "", y=9.3)
L.put(14, 27, "checkpoint")                                  # do outro lado da muralha
L.mark(10, 18, 16, 23, "~")                                  # riacho raso, com pedras que caem
for c in (23, 21, 19):
    L.entity(13, c, "crumble", "w=2.5;d=2.5;delay=1;respawn=4", y=0)
    L.entity(13, c, "nut", "", y=0.4)
L.put(11, 26, "gear")
# escada de troncos podres até um mirante com um coração (desvio opcional; cair não custa nada)
for i, (c, y) in enumerate(((16.0, 1), (14.4, 2), (12.8, 3), (11.2, 4))):
    L.entity(15, c, "crumble", "w=2.5;d=2.5;delay=1.2;respawn=3", y=y)
L.entity(15, 9.2, "deck", "w=3;d=3;rail=true;posts=true", y=5)
L.entity(15, 9.2, "heart", "", y=5)

# --- T4: bosque do cervo, cercado e tirolesa ---
L.put(5, 10, "checkpoint")                                   # começo do trecho 4
L.entity(3, 16, "house", "w=4;d=4;h=3;look=tent;door=s", y=0)
L.entity(3, 16, "chest", "kind=nut;amount=8", y=0)
L.put(6, 22, "creature", "species=fox;behavior=shy;roam=3")
L.put(3, 30, "creature", "species=squirrel;behavior=wander;roam=3")
L.put(6, 36, "creature", "species=bunny;behavior=wander;roam=3")
L.put(4, 40, "pen", "radius=3")
L.entity(4, 26, "chaser", "look=deer;speed=3.5;sight=8;leash=14;hp=1")
L.line(5, 24, 5, 34, "nut", every=2)
L.put(3, 46, "gear")
L.fill(0, 38, 0, 40, 0); L.mark(1, 38, 1, 40, ".")           # beiral ao norte, depois de um vão de 1 célula
L.put(0, 39, "heart")
L.entity(5, 45, "ladder", "h=8;yaw=90;look=rope", y=0)
L.entity(5, 47, "deck", "w=4;d=4;rail=true;posts=true", y=8)
L.entity(5, 47, "zipline", zip_to(5, 47, 35, 44) + ";dy=-8;speed=8;rise=7.5;endrise=6", y=8)   # volta para a nave

# --- cartão 64A: mochila-foguete, ilha no abismo, torre, vento e macaco ---
L.put(34, 40, "itempickup", "id=jetpack")                    # o segundo item do cinto, logo na saída da nave
# Ilha no abismo leste: da ponta de T2 sai uma ponte com vãos; do outro lado, uma laje com baú.
# Cair no abismo volta à bandeira (custa um coração); com a mochila dá para voar por cima.
L.entity(22, 49.4, "gapbridge", "length=8;gap=1.6;w=2", y=0, yaw=90)
L.entity(22, 55, "deck", "w=4;d=4;look=wood;rail=true", y=0)
L.entity(21.5, 55, "chest", "kind=nut;amount=12", y=0)
L.entity(23, 55, "heart", y=0)
# torre de pedra na campina da nave (opcional: lá em cima tem porcas)
L.entity(33.5, 21, "castletower", "floors=2;door=e")
for dc in (-1, 1):
    L.entity(33.5, 21 + dc, "nut", y=7.2)
# rajada de vento no corredor leste de T3 (empurra para o leste, longe da muralha)
L.entity(16, 38, "gust", "length=8;width=4;force=2.5;on=2;off=3")
# barraca com porteira: o botão do lado de fora abre
L.entity(5.3, 16, "gate", "w=3;signal=tenda")
L.put(6, 12, "button", "signal=tenda")
# vilões: macaco que joga cocos no alto do corredor de T3 e sapo-robô na margem do rio
L.put(10, 38, "monkey", "every=3")
L.put(36, 26, "hopper")

# --- missões ---
L.mission("andar", ("collect:nut", 5, "nut"))
L.mission("bolha", ("bubble:squirrel", 1, "bubble"))
L.mission("torre", ("checkpoint:*", 4, "flag"))
L.mission("caixas", ("collect:nut", 10, "nut"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
kit64a.save(L, items=["magnet", "jetpack"])
