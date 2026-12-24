"""Ajudantes das fases 19 a 35 da Nave do Bipe (cartão 64A, metade B).

- finish(L): grava a fase com o campo "items" (os seis itens do cinto valem; só aparecem os que a criança já achou).
- tower_over(L, ...): parkour em altura sobre um perigo (lava, água gelada, espinhos): troncos que sobem,
  pedras que caem e uma laje no alto com o prêmio. Cair no perigo manda ao ponto seguro (custa um coração).
Tudo aqui é opcional para as missões: nada de passo de missão depende destas peças.
"""
import json
import os

ITEMS = ["jetpack", "icegun", "magnet", "boomerang", "paint", "blower"]

# Cores do chão que manda de volta (peça hazard): água gelada, espinhos, lama fervendo, nuvem de chuva.
HAZARD = {"water": "3F8FD9", "ice": "7FC8F0", "thorns": "5A3A6A", "mud": "6B4A2A", "storm": "6A6F8A", "goo": "6FBF3A", "sand": "8A5A2A"}


def finish(L, items=ITEMS):
    L.save()
    out = os.path.join("Assets/Bento/Resources/Stories", L.story, "levels", L.id + ".json")
    with open(out) as f:
        data = json.load(f)
    data["items"] = list(items)
    with open(out, "w") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
    n = sum(1 for row in L.t for ch in row if ch not in ".S") + len(L.entities)
    print(f"  peças: {n}")


def pool(L, r, c, w, d, kind="water", base=0.0):
    """Perigo plano de w x d células centrado em (r, c): lava no vulcão/caverna, hazard colorido nos outros."""
    if kind == "lava":
        L.entity(r, c, "lava", f"size={w}x{d}", y=base)
    else:
        L.entity(r, c, "hazard", f"w={w * 2 - 0.4:g};d={d * 2 - 0.4:g};h=0.25;color={HAZARD[kind]}", y=base)


def tower_over(L, r, c, yaw, base, prize, prize_args="", n=5, rise=0.8, gap=2.1, crumbles=2, kind="water",
               pool_size=None, checkpoint=None):
    """Troncos que sobem a partir de (r, c) no rumo yaw (0 norte, 90 leste, 180 sul, 270 oeste), duas pedras que caem
    e a laje do prêmio. base: altura do chão (m). pool_size=(w, d) em células, centrada no meio do caminho."""
    import math
    dx, dz = math.sin(math.radians(yaw)), math.cos(math.radians(yaw))
    # rumo em células: z cresce para o norte (fileira menor)
    dc, dr = dx / 2.0, -dz / 2.0
    if checkpoint:
        L.put(checkpoint[0], checkpoint[1], "checkpoint")
    L.entity(r, c, "stumps", f"count={n};gap={gap:g};rise={rise:g};radius=0.65;h={base + 6:g}", y=base + 0.6, yaw=yaw)
    top = base + 0.6 + (n - 1) * rise
    dist = (n - 1) * gap + 0.4            # o primeiro pulo sai do último tronco
    for i in range(crumbles):
        dist += 2.6
        top += 0.4
        L.entity(r + dr * dist, c + dc * dist, "crumble", "w=2.2;d=2.2;delay=1.2;respawn=3", y=top)
    dist += 3.2
    top += 0.4
    L.entity(r + dr * dist, c + dc * dist, "deck", "w=3.6;d=3.6;look=stone;rail=0", y=top)
    L.entity(r + dr * dist, c + dc * dist, prize, prize_args, y=top)
    if pool_size:
        mid = dist * 0.5
        pool(L, r + dr * mid, c + dc * mid, pool_size[0], pool_size[1], kind, base)
    return top
