"""floresta-2 "Rio das Molas": rio largo, torre de molas, troncos, ponte de corda longa, caixas e um vilão."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("floresta-2", "Rio das Molas", "forest", 60, 40)

# --- chão ---
L.fill(20, 40, 38, 57, 0)           # margem leste (nascimento)
L.mark(20, 30, 38, 39, "~")         # rio raso
L.fill(20, 6, 38, 29, 0)            # margem oeste
L.fill(12, 46, 19, 50, 6)           # torre, andar 1 (6 degraus)
L.fill(3, 46, 10, 50, 12)           # torre, andar 2 (12 degraus); a fileira 11 é um vão de 1 célula

# --- margem leste: começo ---
L.spawn(35, 54, yaw=270)
L.line(33, 52, 33, 44, "nut", every=2)                       # porcas à vista, a caminho do rio
L.put(37, 52, "zone", "id=motor;w=4;h=3;d=4")
L.put(37, 55, "rocket", "tilt=75")
L.put(30, 50, "checkpoint")
L.put(26, 45, "creature", "species=bunny;behavior=wander;roam=3")
L.put(28, 53, "creature", "species=hedgehog;behavior=wander;roam=2")
L.line(23, 52, 23, 56, "nut", every=2)

# --- torre de molas ---
L.put(21, 48, "spring", "height=7")                         # leva ao andar 1
L.put(15, 48, "checkpoint")
L.line(13, 47, 18, 47, "nut", every=2)
L.put(12, 48, "spring", "height=7")                         # leva ao andar 2, por cima do vão
L.put(6, 48, "checkpoint")
L.put(4, 49, "gear")
L.line(5, 47, 9, 47, "nut", every=2)
L.entity(4, 46, "secret", "id=floresta_coroa", y=12)         # escondido no canto da torre
# ponte de corda longa até um deck solto no ar, e tirolesa para a margem oeste
L.entity(6, 45, "ropebridge", "length=17;width=1.4;yaw=270", y=12)
L.entity(6, 36, "deck", "w=4;d=4;rail=true;posts=true", y=12)
dx, dz = L.xz(26, 16)[0] - L.xz(6, 36)[0], L.xz(26, 16)[1] - L.xz(6, 36)[1]
L.entity(6, 36, "zipline", f"dx={dx:g};dy=-12;dz={dz:g};speed=7", y=12)
L.entity(6, 36, "nut", "", y=12.2)

# --- rio ---
L.entity(33, 39, "stumps", "count=8;gap=2.2;yaw=270", y=0)  # troncos de uma margem à outra
L.line(24, 32, 24, 38, "nut", every=3)
L.put(36, 33, "creature", "species=squirrel;behavior=shy;roam=2")

# --- margem oeste ---
L.put(26, 28, "checkpoint")
L.put(30, 12, "pen", "radius=3")
for r, c in ((24, 14), (24, 16), (26, 15), (26, 17), (28, 16)):
    L.put(r, c, "crate", "drop=nut;amount=3")                # barrigada quebra
L.put(24, 22, "creature", "species=squirrel;behavior=shy;roam=3")
L.put(34, 10, "creature", "species=fox;behavior=shy;roam=3")
L.put(28, 24, "creature", "species=bunny;behavior=wander;roam=3")
L.entity(36, 20, "house", "w=4;d=4;h=3;look=tent;door=s", y=0)
L.entity(36, 20, "chest", "kind=nut;amount=8", y=0)
L.put(35, 19, "gear")
L.put(22, 8, "gear")
L.put(37, 8, "gear")
L.put(34, 29, "gear")
L.line(33, 6, 33, 8, "nut", every=1)
L.entity(32, 8, "chaser", "look=deer;speed=3.5;sight=8;leash=14;hp=1")

# --- missões ---
L.mission("andar", ("collect:nut", 5, "nut"))
L.mission("molas", ("checkpoint:*", 3, "flag"))
L.mission("torre", ("collect:gear", 1, "gear"))
L.mission("rio", ("collect:nut", 6, "nut"))
L.mission("bolha", ("bubble:squirrel", 1, "bubble"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("caixas", ("collect:nut", 10, "nut"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
L.save()
