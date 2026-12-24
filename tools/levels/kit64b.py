"""Ajudantes das fases 36 a 47 da Nave do Bipe (cartão 64B).

Mapas maiores, com vazio em volta e travessias do cartão 67 por cima dele. Duas regras dos testes moldam tudo:
  - buraco com mais de 1 célula só pode ter chão "de verdade" de um lado; a altura 9 não conta como chão para essa
    regra (é a rocha de cenário das fases novas), mas a criança anda nela. Por isso as ilhas ligadas por travessia
    ficam na altura 9 (ou têm uma beira 9 do lado de chegada) e `fix_holes` põe pilares de rocha onde sobrar buraco;
  - o teste de alcance lê o começo e o fim de cada desafio de ChallengeReach (1 m antes da origem até 1 m depois do fim).
`cross` põe a peça na beira (origem no limite entre o chão e o vazio) e guarda as células do caminho, onde nenhum pilar
pode nascer. Rode cada fase na raiz: python3 tools/levels/<fase>.py; depois python3 tools/levels/check64b.py.
"""
import json
import math
import os

ITEMS = ["jetpack", "icegun", "magnet", "boomerang", "paint", "blower"]
HAZARD = {"water": "3F8FD9", "ice": "7FC8F0", "thorns": "5A3A6A", "mud": "6B4A2A", "storm": "6A6F8A",
          "goo": "6FBF3A", "sand": "8A5A2A"}


class Keep:
    """Células onde não pode nascer pilar (o caminho das travessias)."""
    def __init__(self):
        self.cells = set()

    def box(self, r0, c0, r1, c1):
        for r in range(min(r0, r1), max(r0, r1) + 1):
            for c in range(min(c0, c1), max(c0, c1) + 1):
                self.cells.add((r, c))


def cross(L, keep, r, c, yaw, type, args="", y=None, length=None, width=1):
    """Desafio de travessia com origem em (r, c) (aceita meio passo: a beira entre duas células) rumo a yaw
    (0 norte, 90 leste, 180 sul, 270 oeste). length em metros (para guardar o caminho); width em células de cada lado."""
    L.entity(r, c, type, args, y=y, yaw=yaw)
    if length is None:
        return
    dx, dz = math.sin(math.radians(yaw)), math.cos(math.radians(yaw))
    steps = int(length / 1.0) + 3
    for i in range(-2, steps):
        rr = r - dz * i / 2.0
        cc = c + dx * i / 2.0
        keep.box(int(round(rr)) - width, int(round(cc)) - width, int(round(rr)) + width, int(round(cc)) + width)


def fix_holes(L, keep, low=8, high=11, radius=2):
    """Onde um buraco comprido liga dois chãos (fileira ou coluna), põe um pilar de rocha (altura 9) numa célula do
    buraco fora do caminho guardado e longe (radius células) de chão de low a high degraus, de onde se subiria nele."""
    rows, cols = L.rows, L.cols

    def ground(r, c):
        return L.h[r][c] not in (".", "9")

    def near_ground(r, c):
        return any(ground(rr, cc) and low <= L.height(rr, cc) <= high
                   for rr in range(max(0, r - radius), min(rows, r + radius + 1))
                   for cc in range(max(0, c - radius), min(cols, c + radius + 1)))

    def runs():
        lines = [[(r, c) for c in range(cols)] for r in range(rows)] + [[(r, c) for r in range(rows)] for c in range(cols)]
        for line in lines:
            k = 0
            while k < len(line):
                if L.h[line[k][0]][line[k][1]] != ".":
                    k += 1
                    continue
                e = k
                while e < len(line) and L.h[line[e][0]][line[e][1]] == ".":
                    e += 1
                if k > 0 and e < len(line) and e - k >= 2 and ground(*line[k - 1]) and ground(*line[e]):
                    yield line[k:e]
                k = e

    placed = 0
    changed = True
    while changed:
        changed = False
        for run in runs():
            mid = run[len(run) // 2]
            for r, c in sorted(run, key=lambda rc: abs(rc[0] - mid[0]) + abs(rc[1] - mid[1])):
                if (r, c) in keep.cells or near_ground(r, c):
                    continue
                L.h[r][c] = "9"
                placed += 1
                print(f"  pilar em ({r},{c}), buraco de {run[0]} a {run[-1]}")
                changed = True
                break
            else:
                raise SystemExit(f"{L.id}: buraco sem lugar para pilar entre {run[0]} e {run[-1]}")
            break
    if placed:
        print(f"  pilares de rocha postos no vazio: {placed}")
    return placed


def pool(L, r, c, w, d, kind="water", base=None):
    """Perigo plano de w x d células centrado em (r, c): lava (não se pisa) ou chão colorido que manda de volta."""
    if kind == "lava":
        L.entity(r, c, "lava", f"size={w}x{d}", y=base)
    else:
        L.entity(r, c, "hazard", f"w={w * 2 - 0.4:g};d={d * 2 - 0.4:g};h=0.25;color={HAZARD[kind]}", y=base)


def ship_end(L, r, c, launch=False, yaw=0):
    """Fim da fase: engrenagem, nave e a zona de entrar (id nave)."""
    L.put(r, c - 3, "gear")
    L.entity(r, c, "rocket", "launch=true" if launch else "", yaw=yaw)
    L.put(r + 2, c, "zone", "id=nave;w=6;h=4;d=6")


def arena_yard(L, r, c, size, height):
    """Pátio plano (size x size células) para a arena, centrado em (r, c)."""
    h = size // 2
    L.fill(r - h, c - h, r + h, c + h, height)


def finish(L, items=ITEMS):
    """Grava a fase com o campo items e conta as peças."""
    L.save()
    out = os.path.join("Assets/Bento/Resources/Stories", L.story, "levels", L.id + ".json")
    with open(out) as f:
        data = json.load(f)
    data["items"] = list(items)
    with open(out, "w") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
    n = sum(1 for row in L.t for ch in row if ch not in ".S") + len(L.entities)
    print(f"  peças: {n}")
