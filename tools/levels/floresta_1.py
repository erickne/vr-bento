"""floresta-1 "Clareira": andar, pular, juntar porcas, primeira captura, uma cabana e uma colina."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("floresta-1", "Clareira", "forest", 60, 40)

# --- chão ---
L.fill(28, 2, 38, 16, 0)            # clareira de partida (a nave pousou aqui)
L.fill(26, 18, 38, 36, 0)           # campina dos bichos (coluna 17 é um buraco: primeiro pulo)
L.fill(8, 2, 26, 19, 0)             # jardim com lagoa, ao norte
L.mark(12, 6, 22, 16, "~")          # lagoa rasa
L.fill(15, 10, 19, 12, 0)           # ilhota no meio da lagoa
L.fill(8, 20, 25, 37, 0)            # clareira da cabana
L.stairs(8, 38, 14, 46, 0, 8, along="c")   # colina: sobe 8 degraus, um por coluna
L.fill(4, 47, 14, 56, 8)            # topo da colina

# --- começo ---
L.spawn(34, 5, yaw=90)
L.line(34, 7, 34, 15, "nut", every=2)                       # 5 porcas à vista
L.put(30, 4, "rocket", "tilt=75")
L.put(30, 7, "zone", "id=motor;w=4;h=3;d=4")
L.put(36, 16, "checkpoint")
L.put(33, 19, "checkpoint")                                  # do outro lado do buraco

# --- campina e bichos ---
L.put(30, 24, "creature", "species=bunny;behavior=wander;roam=3")
L.put(35, 27, "creature", "species=bunny;behavior=wander;roam=3")
L.put(29, 31, "creature", "species=squirrel;behavior=shy;roam=3")
L.put(36, 30, "creature", "species=squirrel;behavior=wander;roam=2")
L.put(27, 22, "creature", "species=fox;behavior=shy;roam=3")
L.put(32, 34, "pen", "radius=3")
L.line(37, 20, 37, 28, "nut", every=2)
L.line(28, 26, 28, 30, "nut", every=2)

# --- jardim e lagoa ---
L.line(8, 4, 8, 16, "nut", every=3)
L.entity(17, 6, "stumps", "count=4;gap=2.2;yaw=90", y=0)    # troncos até a ilhota
L.entity(22, 11, "ropebridge", "length=5;width=1.4;yaw=0", y=0.8)   # ponte de corda para a ilhota
L.put(17, 11, "gear")
L.line(24, 4, 24, 14, "nut", every=2)

# --- cabana ---
L.entity(12, 28, "house", "w=6;d=6;h=3;look=cabin;door=s", y=0)
L.entity(12, 28, "chest", "kind=nut;amount=10", y=0)
L.put(11, 27, "gear")
L.line(20, 22, 20, 34, "nut", every=3)
L.put(18, 30, "creature", "species=hedgehog;behavior=wander;roam=3")

# --- colina ---
L.put(11, 38, "checkpoint")
L.line(9, 40, 13, 40, "nut", every=2)
L.put(11, 42, "nut")
L.put(11, 44, "nut")
L.put(11, 47, "checkpoint")
L.put(10, 52, "gear")
L.put(13, 51, "gear")
L.line(14, 49, 14, 55, "nut", every=2)
L.entity(6, 53, "deck", "w=4;d=4;rail=true;posts=true", y=8)
L.entity(6, 53, "secret", "id=floresta_chapeu", y=8)
L.entity(14, 48, "zipline", "dx=-24;dy=-8;dz=-28;speed=7", y=8)   # volta para a campina

# --- missões ---
L.mission("andar", ("collect:nut", 5, "nut"))
L.mission("pular", ("checkpoint:*", 2, "flag"))
L.mission("bolha", ("bubble:bunny", 1, "bubble"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("cabana", ("collect:nut", 10, "nut"))
L.mission("lagoa", ("collect:nut", 6, "nut"))
L.mission("colina", ("collect:nut", 8, "nut"))
L.mission("topo", ("collect:gear", 1, "gear"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
L.save()
