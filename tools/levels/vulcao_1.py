"""vulcao-1 "Cratera Acordada": apresenta lava, gêiser e pedra que cai, cada um sozinho e com volta segura ao lado.

Forma do percurso: ANEL em volta da cratera (sentido anti-horário): nave (sudoeste) -> planície com uma poça de lava e um gêiser
(sul) -> subida de 12 degraus (leste) -> cume com túnel (baú, engrenagem, item escondido) -> poço de lava com pedras que caem (norte)
-> botão pesado que faz aparecer a ponte sobre o rio de lava -> mirante e tirolesa de volta à nave.
5 trechos, 6 missões, de tipos diferentes um depois do outro. Mapa de 60 colunas (mínimo do teste) por 30 fileiras.
Rode: python3 tools/levels/vulcao_1.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
import kit64a


def skirt(L, base=0):
    """Preenche o que sobrou (buraco) com encostas de 2 em 2 degraus: parede para a criança, sem buraco largo."""
    D = "0123456789abcdefghijklmnopqrstuvwxyz"
    free = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.h[r][c] == "."]
    for r, c in free: L.h[r][c] = D[base]
    changed = True
    while changed:
        changed = False
        for r, c in free:
            best = base
            for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                rr, cc = r + dr, c + dc
                if 0 <= rr < L.rows and 0 <= cc < L.cols:
                    best = max(best, D.index(L.h[rr][cc]) - 2 if L.h[rr][cc] in D else 0)
            if best > D.index(L.h[r][c]):
                L.h[r][c] = D[best]; changed = True


L = Level("vulcao-1", "Cratera Acordada", "volcano", 60, 30)

# ---------- chão ----------
L.fill(21, 3, 27, 11, 0)                       # campina de cinzas (nave)
L.fill(21, 12, 27, 36, 0)                      # planície das poças
L.fill(18, 27, 20, 31, 2)                      # prateleira do gêiser (só se chega pelo jato)
L.stairs(20, 34, 9, 36, 1, 12, along="r")      # subida: 12 degraus, um por fileira
L.fill(24, 34, 27, 36, 0)
L.fill(2, 10, 8, 42, 12)                       # cume em volta da cratera (túnel, poço, rio e mirante)
skirt(L)
L.mark(0, 0, 0, 59, "."); L.mark(29, 0, 29, 59, "."); L.mark(0, 0, 29, 0, "."); L.mark(0, 59, 29, 59, ".")

# ---------- trecho 1: campina de cinzas (nave, porcas e toupeiras) ----------
L.spawn(24, 4, yaw=90)
L.line(22, 5, 22, 9, "nut", every=2)          # missão 1, à vista
L.put(26, 4, "nut")
L.put(25, 8, "zone", "id=nave;w=6;h=4;d=6")
L.put(21, 10, "rocket", "tilt=60")
L.put(24, 7, "pen", "radius=3")
L.put(25, 5, "creature", "species=mole;behavior=wander;roam=2")
L.put(23, 10, "creature", "species=mole;behavior=shy;roam=2")

# ---------- trecho 2: planície (uma poça de lava e um gêiser, cada um sozinho) ----------
L.put(22, 11, "checkpoint")
L.put(24, 17, "lava", "size=7x3")              # poça: o caminho largo é o resto da planície
L.line(22, 14, 22, 20, "nut", every=2)
L.put(21, 22, "creature", "species=bat;behavior=wander;roam=2")
L.put(22, 24, "checkpoint")
L.put(22, 29, "geyser", "height=7;period=5;on=1.5")    # avisa com tremor antes
L.put(19, 29, "heart")                         # na prateleira: só o jato leva até lá
L.put(26, 28, "gear")
L.line(26, 14, 26, 24, "nut", every=2)         # trilha segura ao sul da poça

# ---------- trecho 3: subida e túnel ----------
L.put(23, 34, "checkpoint")
L.line(18, 35, 10, 35, "nut", every=2)
L.put(7, 36, "checkpoint")
L.entity(4, 39, "tunnel", "w=6;d=10;h=3;yaw=90")
L.put(4, 35, "chest", "kind=nut;amount=8")
L.put(4, 39, "gear")
L.put(3, 42, "secret", "id=vulcao_capacete")

# ---------- trecho 4: poço de lava com pedras que caem (caminho largo ao sul) ----------
L.put(7, 31, "checkpoint")
L.put(4, 26, "lava", "size=7x3")
for c in (29, 27, 25, 23):
    L.entity(4, c, "crumble", "w=2.5;d=2.5;delay=2;respawn=3", y=12)
    L.entity(4, c, "nut", "", y=13)
L.line(7, 29, 7, 23, "nut", every=2)
L.put(6, 21, "heart")                          # na margem oeste do poço
L.put(5, 20, "creature", "species=frog;behavior=wander;roam=2")

# ---------- trecho 5: botão pesado, ponte sobre o rio de lava e tirolesa ----------
L.put(7, 19, "checkpoint")
L.put(4, 19, "heavy", "signal=ponte")
L.put(5, 16, "lava", "size=3x7")
L.entity(5, 18, "bridge", "signal=ponte;length=8;width=3;yaw=270", y=12)
L.put(5, 12, "gear")
x0, z0 = L.xz(4, 11)
x1, z1 = L.xz(23, 6)
L.entity(4, 11, "zipline", f"dx={x1 - x0:g};dy=-11;dz={z1 - z0:g};speed=8;rise=3", y=12, yaw=200)

# ---------- cartão 64A: lago de lava do leste, fábrica de robôs, vilões ----------
# Lago de lava: pilares de basalto levam a uma ilha no meio, com baú. Encostar na lava volta à bandeira (um coração).
L.put(18, 43, "checkpoint")
L.put(18, 50, "lava", "size=11x7")             # colunas 45-55, fileiras 15-21
L.entity(18, 44.6, "stumps", "count=4;gap=2.2;rise=0.5;radius=0.6;h=4;yaw=90", y=0.8)
L.entity(18, 50, "deck", "w=4;d=4;look=stone;rail=true", y=2.4)
L.entity(17.6, 49.4, "chest", "kind=nut;amount=12", y=2.4)
L.entity(18.4, 50.6, "heart", y=2.4)
# fábrica de robôs no canto nordeste (opcional; dentro, um baú)
L.entity(6, 51, "factory", "size=small")
L.entity(6, 51, "chest", "kind=nut;amount=10", y=0)
L.line(11, 48, 11, 54, "nut", every=3)
# chamas que acendem em onda na beira da planície (dá para esperar a vez)
L.entity(27, 38, "flameline", "n=4;spacing=1.6;on=1.5;off=2.4;wave=0.3", yaw=0)
# vilões: javali de lata na planície, torre que atira cocos de lava perto do lago e sapo-robô no cume
L.put(23, 42, "charger")
L.put(25, 52, "tower", "every=4;range=8")
L.put(3, 14, "hopper")

# ---------- missões (cada meta de um tipo diferente da anterior) ----------
L.mission("cinzas", ("collect:nut", 3, "nut"))
L.mission("toupeiras", ("deliver:mole", 2, "paw"))
L.mission("bandeiras", ("checkpoint:*", 3, "flag"))
L.mission("tesouro", ("collect:gear", 1, "gear"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("nave", ("zone:nave", 1, "star"))

kit64a.save(L, items=["magnet", "jetpack", "icegun"])
