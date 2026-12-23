"""floresta-3 "Nas Copas": decks no alto, escadas de corda, ponte, tirolesas, casa na árvore. Chão em duas ilhas."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("floresta-3", "Nas Copas", "forest", 60, 40)


def zip_to(r0, c0, r1, c1):
    """Argumentos dx;dz de uma tirolesa que sai da célula (r0, c0) e chega à (r1, c1)."""
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return f"dx={x1 - x0:g};dz={z1 - z0:g}"


# --- chão: duas ilhas que não dividem fileira nem coluna (só o alto liga as duas) ---
L.fill(22, 3, 38, 28, 0)            # ilha sudoeste, com a nave
L.mark(30, 15, 38, 15, ".")         # valeta de 1 célula: pulo simples
L.fill(3, 34, 16, 57, 0)            # ilha nordeste

# --- sudoeste: começo ---
L.spawn(35, 6, yaw=90)
L.put(33, 3, "rocket", "tilt=75")
L.put(31, 6, "zone", "id=motor;w=4;h=3;d=4")
L.line(35, 8, 35, 13, "nut", every=1)                       # 6 porcas à vista
L.put(34, 17, "checkpoint")
L.line(33, 18, 33, 26, "nut", every=2)
L.put(32, 20, "creature", "species=bunny;behavior=wander;roam=3")
L.put(36, 22, "creature", "species=squirrel;behavior=shy;roam=3")
L.put(25, 14, "creature", "species=hedgehog;behavior=wander;roam=2")
L.put(25, 8, "pen", "radius=3")
L.line(24, 4, 24, 12, "nut", every=2)
L.put(37, 4, "gear")

# --- subida 1: escada de corda até o deck D1 (4 m), ponte de corda, deck D2 ---
L.put(31, 22, "checkpoint")
L.entity(30, 22, "ladder", "h=4;yaw=0;look=rope", y=0)
L.entity(28, 22, "deck", "w=4;d=4;rail=true;posts=true", y=4)
L.entity(28, 22, "checkpoint", "", y=4)
L.entity(28, 24, "ropebridge", "length=9;width=1.4;yaw=90", y=4)
L.entity(28, 29, "deck", "w=4;d=4;rail=true;posts=true", y=4)
for c in (25, 26.5, 28):
    L.entity(28, c, "nut", "", y=4.2)
L.entity(29, 29, "nut", "", y=4.2)

# --- subida 2: escada até a casa na árvore (deck D3 a 8 m) ---
L.entity(27, 29, "ladder", "h=4;yaw=0;look=rope", y=4)
L.entity(24, 29, "deck", "w=8;d=8;rail=true;posts=true;look=wood", y=8)
L.entity(23, 29, "house", "w=6;d=6;h=3;look=cabin;door=s", y=8)
L.entity(23, 29, "chest", "kind=nut;amount=8", y=8)
L.entity(23, 28, "gear", "", y=8)
L.entity(22, 30, "secret", "id=floresta_capa", y=8)
L.entity(25, 31, "nut", "", y=8.2)
L.entity(26, 27, "nut", "", y=8.2)
L.entity(24, 31, "zipline", zip_to(24, 31, 10, 44) + ";dy=-8;speed=7", y=8)   # voa para a ilha nordeste

# --- nordeste ---
L.put(9, 42, "checkpoint")
L.line(5, 38, 5, 52, "nut", every=2)
L.put(6, 40, "creature", "species=fox;behavior=shy;roam=3")
L.put(12, 48, "creature", "species=bunny;behavior=wander;roam=3")
L.put(4, 54, "creature", "species=squirrel;behavior=wander;roam=3")
L.put(9, 50, "pen", "radius=3")
L.put(4, 56, "gear")
L.put(15, 55, "gear")
L.put(14, 45, "gear")
L.line(15, 38, 15, 44, "nut", every=2)
L.entity(8, 46, "patrol", "look=deer;speed=3;sight=7;leash=12;hp=1;path=8,0|8,-8|0,-8|0,0")
L.entity(14, 37, "ladder", "h=6;yaw=0;look=rope", y=0)
L.entity(12, 37, "deck", "w=4;d=4;rail=true;posts=true", y=6)
L.entity(12, 37, "zipline", zip_to(12, 37, 24, 24) + ";dy=-6;speed=7", y=6)   # volta para a nave

# --- missões ---
L.mission("andar", ("collect:nut", 5, "nut"))
L.mission("escada", ("checkpoint:*", 2, "flag"))
L.mission("bolha", ("bubble:bunny", 1, "bubble"))
L.mission("bichos", ("deliver:*", 3, "paw"))
L.mission("copas", ("collect:nut", 8, "nut"))
L.mission("casa", ("collect:gear", 1, "gear"))
L.mission("nordeste", ("collect:nut", 8, "nut"))
L.mission("bichos2", ("deliver:*", 3, "paw"))
L.mission("motor", ("collect:gear", 3, "gear"), ("zone:motor", 1, "star"))
L.save()
