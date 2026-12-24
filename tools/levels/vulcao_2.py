"""vulcao-2 "Rio de Fogo": pedras que caem sobre a lava, forja em ruínas, plataforma sobre o rio de lava, tirolesa, vilão, gêiser e ponte de botão.

Forma do percurso: SERPENTE em três faixas verticais, cada uma indo para o lado oposto da anterior:
faixa oeste (chão 3, de sul para norte: porcas e pedras que caem sobre a lava) -> escadaria de 8 degraus ->
faixa do meio (chão 11, de norte para sul: forja em ruína com baú, bichos e cercado; plataforma sobre o rio de lava) ->
tirolesa para a faixa leste (chão 3, de sul para norte: vilão, gêiser, mola e item escondido, botão pesado e ponte) -> nave no norte.
6 missões, de tipos diferentes um depois do outro. Mapa de 60 colunas (mínimo do teste) por 30 fileiras.
Rode: python3 tools/levels/vulcao_2.py

Cartão 64A: a faixa oeste ganhou um poço de lava de lado com troncos e pedras até o soprador (opcional, o caminho
segue livre pela borda oeste); chamas que acendem e apagam na escadaria; planta-canhão de lama, javali de lata e
pernas-de-pau na forja; bola gigante no fim do rio de lava; pássaro-drone e sapo-robô na faixa leste.
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level
from fases_b import finish, tower_over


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


L = Level("vulcao-2", "Rio de Fogo", "volcano", 60, 30)

# ---------- chão ----------
L.fill(3, 3, 27, 15, 3)                        # faixa oeste (sul -> norte)
L.stairs(3, 16, 6, 23, 4, 11, along="c")       # escadaria larga: 8 degraus (de 4 a 11)
L.fill(3, 24, 24, 38, 11)                      # faixa do meio (norte -> sul), alta
L.fill(3, 45, 27, 57, 3)                       # faixa leste (sul -> norte)
L.fill(19, 54, 21, 56, 5)                      # prateleira da mola (2 degraus acima: só a mola leva)
skirt(L)
L.mark(0, 0, 0, 59, "."); L.mark(29, 0, 29, 59, "."); L.mark(0, 0, 29, 0, "."); L.mark(0, 59, 29, 59, ".")

# ---------- trecho 1: base e porcas (faixa oeste, sul) ----------
L.spawn(26, 5, yaw=0)
L.line(25, 7, 25, 11, "nut", every=2)          # missão 1, à vista
L.put(22, 6, "nut")
L.put(21, 12, "nut")
L.put(19, 9, "checkpoint")
L.put(22, 12, "creature", "species=mole;behavior=wander;roam=2")

# ---------- trecho 2: pedras que caem sobre o rio de lava ----------
L.put(14, 9, "lava", "size=13x5")
for row in (16, 14, 12):
    L.entity(row, 9, "crumble", "w=3;d=3;delay=2.5;respawn=3", y=3)
for row in (14, 12):
    L.entity(row, 9, "nut", "", y=4)
L.put(10, 9, "checkpoint")
L.line(8, 6, 8, 12, "nut", every=3)

# ---------- trecho 3: a forja (casa em ruína, bichos e cercado), faixa do meio ----------
L.put(5, 26, "checkpoint")
L.entity(9, 29, "house", "w=6;d=6;h=3;look=ruin;door=s")
L.put(9, 28, "gear")
L.put(8, 30, "chest", "kind=nut;amount=8")
L.put(10, 30, "heart")
L.put(13, 27, "pen", "radius=3")
L.put(11, 34, "creature", "species=bat;behavior=wander;roam=2")
L.put(7, 35, "creature", "species=bat;behavior=shy;roam=2")
L.line(12, 31, 12, 36, "nut", every=2)

# ---------- trecho 4: rio de lava com plataforma que anda, mirante e tirolesa ----------
L.put(14, 33, "checkpoint")
L.put(18, 31, "lava", "size=15x5")
L.entity(15, 31, "platform", "dx=0;dy=0;dz=-12;seconds=5;wait=2;w=3;d=3", y=11)
L.put(22, 31, "checkpoint")
L.line(23, 28, 23, 34, "nut", every=2)
x0, z0 = L.xz(23, 36)
x1, z1 = L.xz(24, 47)
L.entity(23, 36, "zipline", f"dx={x1 - x0:g};dy=-8;dz={z1 - z0:g};speed=8;rise=2", y=11, yaw=90)

# ---------- trecho 5: faixa leste (vilão, gêiser, mola), botão pesado e ponte ----------
L.put(23, 49, "checkpoint")
L.put(20, 52, "chaser", "look=hooded;speed=3.2;sight=9;leash=14;hp=1")
L.put(17, 49, "geyser", "height=6;period=5;on=1.5")
L.put(17, 53, "lava", "size=3x3")
L.put(16, 51, "heart")
L.put(21, 52, "spring", "height=6")
L.put(24, 54, "creature", "species=frog;behavior=jumper;roam=2")
L.put(20, 55, "secret", "id=vulcao_botas")
L.line(21, 46, 14, 46, "nut", every=2)
L.put(13, 52, "checkpoint")
L.put(13, 48, "heavy", "signal=ponte")
L.put(9, 51, "lava", "size=13x3")
L.entity(11, 51, "bridge", "signal=ponte;length=8;width=3;yaw=0", y=3)
L.put(5, 54, "rocket", "tilt=60")
L.put(7, 55, "gear")
L.put(5, 49, "zone", "id=nave;w=6;h=4;d=6")
L.line(6, 47, 4, 47, "nut")

# ---------- cartão 64A: poço de lava com troncos (faixa oeste, opcional) ----------
L.entity(21.5, 9.5, "lava", "size=4x6", y=3)  # colunas 8-11, fileiras 19-24; a borda oeste (3-7) segue livre
tower_over(L, 25, 10, 0, 3.0, "itempickup", "id=blower", n=4, crumbles=2, kind="lava")
L.put(20, 5, "charger", "color=8A3A2A")

# ---------- cartão 64A: mais desafio no caminho de sempre ----------
L.entity(4.5, 20, "flameline", "n=3;spacing=1.6;on=1.2;off=2.6;wave=0.4", y=7.5, yaw=0)
L.put(7, 25, "torch"); L.put(3, 37, "torch")
L.put(5, 32, "spitter", "shoot=mud;every=4;range=11")
L.put(11, 25, "giant")
L.put(22, 37, "bigroller")
L.entity(9, 48, "bomber", "every=4", y=0)
L.put(24, 51, "hopper", "color=C0502A")
L.put(26, 13, "brazier"); L.put(3, 55, "brazier")
for r, c, m in ((26, 3, "rock_tallB"), (3, 3, "rock_largeA"), (27, 46, "rock_tallE"), (3, 44, "rocks")):
    L.put(r, c, "prop", f"model={m};size=2")

# ---------- missões (cada meta de um tipo diferente da anterior) ----------
L.mission("cinzas", ("collect:nut", 3, "nut"))
L.mission("pedras", ("checkpoint:*", 3, "flag"))
L.mission("forja", ("collect:gear", 1, "gear"))
L.mission("morcegos", ("deliver:bat", 2, "paw"))
L.mission("botao", ("signal:ponte", 1, "jump"))
L.mission("nave", ("zone:nave", 1, "star"))

finish(L)
