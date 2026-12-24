"""Verificador sem Unity das fases (cartão 64B): porta em Python das regras de ContentLevelsTests e ReachabilityTests.

Uso (na raiz do repositório): python3 tools/levels/check64b.py [id ...]
Sem ids confere as fases do cartão 64B (as 12 novas). Confere também que as 35 fases antigas e a ordem delas no
story.json não mudaram em relação ao git HEAD do ramo base (feat/rebuild), para o progresso salvo não se perder.

O que confere em cada fase:
  - mapa retangular, um S em chão, toda letra com legenda, nada sobre buraco;
  - tipo de peça conhecido pelo teste e registrado no código (Register("nome") em Assets/Bento/Mechanics);
  - metas no formato palavra:algo, material de coleta suficiente, 5 missões ou mais, 60 colunas ou mais;
  - buraco de no máximo 1 célula entre dois chãos (a altura 9 não conta como chão), degrau grande só com mola perto;
  - cada passo de missão alcançável na ordem, andando como a criança (pulo simples), com decks, molas e os
    caminhos das peças (inclusive os desafios do cartão 67, lidos de ChallengeReach.cs);
  - até 250 peças (células com peça mais entidades).
Os números e as regras são copiados dos testes: se um teste mudar, mude aqui também.
"""
import json
import math
import os
import re
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
STORY = os.path.join(ROOT, "Assets/Bento/Resources/Stories/nave-do-bipe")
NEW = ["floresta-6", "deserto-4", "lago-6", "gelo-4", "pantano-4", "nuvens-4", "montanha-6", "caverna-6",
       "floresta-7", "lago-7", "deserto-5", "vulcao-4"]
OLD_COUNT = 35
MAX_PIECES = 250
WALL = 9
SPRING_REACH = 2
SPRING_MARGIN = 0.5
PAD_REACH = 1.5
PIECE_REACH = 2.0
ARGS = {}
DIGITS = "0123456789abcdefghijklmnopqrstuvwxyz"


# ---------- nomes ----------
def known_types():
    src = open(os.path.join(ROOT, "Assets/Bento/Tests/EditMode/Content/ContentLevelsTests.cs")).read()
    block = src[src.index("KnownTypes = new[]"):src.index("}.Concat(")]
    names = set(re.findall(r'"([a-z_0-9]+)"', block))
    ch = open(os.path.join(ROOT, "Assets/Bento/Mechanics/Challenges/ChallengeMechanics.cs")).read()
    for arr in re.findall(r'string\[\] \w+ = \{([^}]*)\}', ch):
        names |= set(re.findall(r'"([a-z_0-9]+)"', arr))
    return names


def registered():
    names = set()
    for d, _, files in os.walk(os.path.join(ROOT, "Assets/Bento/Mechanics")):
        for f in files:
            if f.endswith(".cs"):
                names |= set(re.findall(r'Register\("([a-z_0-9]+)"', open(os.path.join(d, f)).read()))
    return names


def arg_keys():
    """Para cada nome registrado, as chaves de argumento que a classe (e as classes-base) lê no código."""
    src = {}
    for d, _, files in os.walk(os.path.join(ROOT, "Assets/Bento")):
        for f in files:
            if f.endswith(".cs"):
                src[os.path.join(d, f)] = open(os.path.join(d, f)).read()
    classfile, base, reg = {}, {}, {}
    for f, s in src.items():
        for m in re.finditer(r'class (\w+)\s*(?::\s*(\w+))?', s):
            classfile.setdefault(m.group(1), f)
            base.setdefault(m.group(1), m.group(2))
        for m in re.finditer(r'Register\("([a-z_0-9]+)",[^;]*?Create<(\w+)>', s, re.S):
            reg[m.group(1)] = m.group(2)
    out = {}
    for name, cls in reg.items():
        keys = set()
        while cls in classfile:
            keys |= set(re.findall(r'(?:Get(?:Float|Int|String|Bool)|Has)\("([a-z_]+)"', src[classfile[cls]]))
            cls = base.get(cls)
        out[name] = keys | {"yaw", "y", "look", "color", "theme", "id", "size", "signal"}
    return out


# ---------- argumentos ----------
class P:
    def __init__(self, text):
        self.v = {}
        for pair in (text or "").split(";"):
            if "=" in pair:
                k, x = pair.split("=", 1)
                self.v[k.strip()] = x.strip()

    def s(self, k, f=""):
        return self.v.get(k, f)

    def f(self, k, fb=0.0):
        try:
            return float(self.v[k])
        except (KeyError, ValueError):
            return fb

    def i(self, k, fb=0):
        try:
            return int(self.v[k])
        except (KeyError, ValueError):
            return fb


def rot(yaw, v):
    a = math.radians(yaw)
    x, y, z = v
    return (x * math.cos(a) + z * math.sin(a), y, -x * math.sin(a) + z * math.cos(a))


def add(a, b):
    return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


def mul(a, k):
    return (a[0] * k, a[1] * k, a[2] * k)


def ahead(m):
    return (0.0, 0.0, m + 1.0)


def clamp(x, a, b):
    return max(a, min(b, x))


def challenge_link(t, a):
    """ChallengeReach.Link, copiado."""
    both, fr, to = True, (0.0, 0.0, -1.0), (0.0, 0.0, 0.0)
    up = lambda k: (0.0, k, 0.0)
    if t == "swaybridge": to = ahead(a.f("length", 10))
    elif t == "plankrun": to = ahead(a.i("n", 8) * 1.2)
    elif t in ("spinbridge", "icebridge", "crankbridge", "rainbow", "logroll", "narrowpath", "ghostbridge"): to = ahead(a.f("length", 8))
    elif t == "buttonbridge": fr = (0.0, 0.0, -1.2); to = ahead(a.f("length", 8))
    elif t == "pillars": to = ahead(clamp(a.i("n", 6), 2, 16) * a.f("gap", 2.2))
    elif t == "blinkpads": to = ahead(a.i("n", 6) * a.f("gap", 2.4))
    elif t == "spinpads": fr = (0.0, 0.0, -a.f("r", 2.4)); to = (0.0, 0.0, a.f("r", 2.4) + 1.5)
    elif t == "liftpads": to = add(ahead(a.i("n", 4) * a.f("gap", 2.2)), up(a.f("h", 2)))
    elif t == "conveyor": both = a.f("speed", 2) >= 0; to = ahead(a.f("length", 8))
    elif t == "trampolines": both = False; to = ahead(a.i("n", 4) * min(3.2, a.f("gap", 3)) + 2)
    elif t == "pendulums": to = ahead((a.i("n", 3) + 0.5) * a.f("gap", 2.4))
    elif t == "hammers": to = ahead(a.i("n", 3) * a.f("gap", 3))
    elif t == "sawrun": to = ahead(a.i("n", 3) * a.f("gap", 2.5))
    elif t == "songblocks": to = add(ahead(a.i("n", 5) * a.f("gap", 2.3)), up(a.f("rise", 0.4) * (a.i("n", 5) - 1) + 0.3))
    elif t == "autostairs": to = add(ahead(max(a.f("h", 2) * 2.2, a.f("length", 6)) + 1.5), up(a.f("h", 2)))
    elif t == "lavariver": to = ahead((clamp(a.i("lanes", 3), 1, 8) + 1) * 1.8)
    elif t == "lavatide": to = ahead((a.i("n", 4) + 1) * a.f("gap", 2))
    elif t == "lavafall": to = ahead(1.2)
    elif t == "lavahop": to = ahead(a.i("n", 2) * a.f("gap", 2.5))
    elif t == "hotfloor": to = ahead(a.i("n", 6) * 1.5)
    elif t == "chasm": to = ahead(a.f("span", 7))
    elif t == "voidwind": to = ahead(a.f("length", 10))
    elif t == "chainlift": fr = (0.0, 0.0, 0.0); to = up(a.f("h", 6))
    elif t == "cablecar": fr = (0.0, 0.0, -2.3); to = (0.0, a.f("dy", 3), a.f("dz", 14) + 2.3)
    elif t == "birdline": to = add(ahead(a.i("n", 4) * a.f("gap", 2.6)), up(a.f("rise", 0.3) * a.i("n", 4)))
    elif t == "flock": to = ahead(a.f("depth", 2) + 2)
    elif t == "balloons": both = False; fr = (0.0, 0.0, 0.0); to = (0.0, a.f("h", 4), a.f("dz", 4))
    elif t == "soapbubbles": both = False; fr = (0.0, 0.0, -0.7); to = ahead(a.f("drift", 1.5) * a.f("life", 5))
    elif t == "leafride": both = False; fr = (0.0, 0.0, 0.0); to = add(ahead(a.f("length", 12)), up(a.f("rise", 0)))
    elif t == "airship": fr = (0.0, 0.0, -2.4); to = (a.f("dx", 0), a.f("dy", 2), a.f("dz", 14))
    elif t == "floatrocks": to = add(ahead(a.i("n", 5) * a.f("gap", 2.6)), up(a.f("rise", 0.6) * a.i("n", 5)))
    elif t == "gustcorridor": fr = (0.0, 0.0, 0.0); to = ahead(a.f("length", 12))
    elif t == "windferry": both = False; to = add(ahead(a.f("gap", 4.5) + 1.5), up(a.f("rise", 0)))
    elif t == "vortexlift": fr = (0.0, 0.0, 0.0); to = (0.0, a.f("height", 6) - 0.8, a.f("r", 1.6) + 1.2)
    else: return None
    return fr, to, both


def challenge_hazard(t, a):
    if t == "lavariver":
        w = (clamp(a.i("lanes", 3), 1, 8) + 1) * 1.8
        return (0.0, 0.0, w * 0.5), (a.f("span", 10), w)
    if t == "lavatide":
        l = (a.i("n", 4) + 1) * a.f("gap", 2)
        return (0.0, 0.0, l * 0.5), (a.f("w", 3), l)
    return None


# ---------- fase ----------
class Level:
    def __init__(self, d):
        self.d = d
        self.id = d["id"]
        self.h = d["height"]
        self.t = d["things"]
        self.rows, self.cols = len(self.h), len(self.h[0])
        self.cell, self.step = d.get("cell", 2), d.get("step", 1)
        top = 0
        for row in self.h:
            for ch in row:
                if ch in DIGITS:
                    top = max(top, DIGITS.index(ch))
        self.wall_steps = top + 5
        self.legend = {l["key"][0]: l for l in d["legend"] if l.get("key")}
        self.old_wall = not any(ch == "#" or "a" <= ch <= "z" for row in self.h for ch in row)

    def H(self, r, c):
        if r < 0 or r >= self.rows or c < 0 or c >= len(self.h[r]):
            return -1
        ch = self.h[r][c]
        if ch == "~": return 0
        if ch == "#": return self.wall_steps
        if ch in DIGITS: return DIGITS.index(ch)
        return -1

    def center(self, r, c):
        return ((c - (self.cols - 1) * 0.5) * self.cell, self.H(r, c) * self.step, ((self.rows - 1) * 0.5 - r) * self.cell)

    def cell_of(self, at):
        return (round((self.rows - 1) * 0.5 - at[2] / self.cell), round(at[0] / self.cell + (self.cols - 1) * 0.5))

    def inmap(self, r, c):
        return 0 <= r < self.rows and 0 <= c < len(self.h[r])

    def pieces(self):
        out = []
        for r in range(self.rows):
            for c in range(len(self.t[r])):
                k = self.t[r][c]
                if k in ".S": continue
                l = self.legend.get(k)
                if l: out.append(dict(type=l["type"], a=P(l["args"]), r=r, c=c, at=self.center(r, c), yaw=0.0))
        for e in self.d.get("entities", []):
            at = (e["x"], e["y"], e["z"])
            out.append(dict(type=e["type"], a=P(e["args"]), at=at, yaw=e.get("yaw", 0),
                            c=round(e["x"] / self.cell + (self.cols - 1) * 0.5),
                            r=round((self.rows - 1) * 0.5 - e["z"] / self.cell)))
        return out


def static_checks(L, known, reg, errs):
    d = L.d
    if len(d["height"]) != len(d["things"]): errs.append("height e things com linhas diferentes")
    for r, row in enumerate(d["height"]):
        if len(row) != L.cols: errs.append(f"height linha {r} com largura errada")
    for r, row in enumerate(d["things"]):
        if len(row) != L.cols: errs.append(f"things linha {r} com largura errada")
    starts = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.t[r][c] == "S"]
    if len(starts) != 1: errs.append(f"{len(starts)} letras S")
    elif L.H(*starts[0]) < 0: errs.append("S sem chão")
    for r in range(L.rows):
        for c in range(L.cols):
            ch = L.t[r][c]
            if ch not in ".S" and ch not in L.legend: errs.append(f"letra {ch} sem legenda")
            if ch != "." and L.H(r, c) < 0: errs.append(f"'{ch}' sobre buraco em ({r},{c})")
    types = [l["type"] for l in d["legend"]] + [e["type"] for e in d.get("entities", [])]
    for t in sorted(set(types)):
        if t not in known: errs.append(f"tipo desconhecido do teste: {t}")
        if t not in reg: errs.append(f"tipo não registrado no código: {t}")
    for m in d["missions"]:
        for s in m["steps"]:
            parts = s["goal"].split(":")
            if len(parts) != 2 or not parts[1] or parts[0] not in ("collect", "deliver", "bubble", "zone", "signal", "ability", "checkpoint"):
                errs.append(f"meta inválida {s['goal']}")
    supply = {"nut": 0, "gear": 0}
    for p in L.pieces():
        for k in supply:
            if p["type"] == k: supply[k] += p["a"].i("amount", 1)
            elif p["type"] == "collectible" and p["a"].s("kind", "nut") == k: supply[k] += p["a"].i("amount", 1)
            elif p["type"] == "chest" and p["a"].s("kind", "nut") == k: supply[k] += p["a"].i("amount", 8)
    for m in d["missions"]:
        for s in m["steps"]:
            k = s["goal"][len("collect:"):] if s["goal"].startswith("collect:") else None
            if k in supply and supply[k] < s["count"]: errs.append(f"{m['id']}: pede {s['count']} {k}, o nível tem {supply[k]}")
    if len(d["missions"]) < 5: errs.append("menos de 5 missões")
    if L.cols < 60: errs.append("menos de 60 colunas")
    # buraco e degrau (ContentLevelsTests): a altura 9 não é chão aqui
    walk = lambda r, c: L.H(r, c) >= 0 and L.H(r, c) != 9
    springs = [(p["r"], p["c"]) for p in L.pieces() if p["type"] in ("spring", "bouncy")]
    for r in range(L.rows):
        for c in range(L.cols):
            if L.H(r, c) < 0:
                for dr, dc in ((0, 1), (1, 0)):
                    if L.inmap(r - dr, c - dc) and L.H(r - dr, c - dc) < 0: continue
                    n, rr, cc = 0, r, c
                    while L.inmap(rr, cc) and L.H(rr, cc) < 0: n += 1; rr += dr; cc += dc
                    if n > 1 and L.inmap(r - dr, c - dc) and walk(r - dr, c - dc) and L.inmap(rr, cc) and walk(rr, cc):
                        errs.append(f"buraco de {n} em ({r},{c}) {'EW' if dr == 0 else 'NS'}")
                continue
            for r2, c2 in ((r + 1, c), (r, c + 1)):
                if not L.inmap(r2, c2) or L.H(r2, c2) < 0: continue
                if L.H(r, c) == 9 or L.H(r2, c2) == 9: continue
                df = abs(L.H(r, c) - L.H(r2, c2))
                if df <= 2: continue
                if not any(max(abs(s[0] - a), abs(s[1] - b)) <= SPRING_REACH for s in springs for a, b in ((r, c), (r2, c2))):
                    errs.append(f"degrau de {df} entre ({r},{c}) e ({r2},{c2}) sem mola")
    for x in d["legend"] + d.get("entities", []):
        keys = ARGS.get(x["type"])
        for kv in x["args"].split(";"):
            k = kv.split("=")[0].strip()
            if "=" in kv and keys is not None and k not in keys:
                errs.append(f"{x['type']}: o código não lê o argumento '{k}'")
    n = sum(1 for row in L.t for ch in row if ch not in ".S") + len(d.get("entities", []))
    if n > MAX_PIECES: errs.append(f"{n} peças (máximo {MAX_PIECES})")
    return n


# ---------- alcance (ReachabilityTests) ----------
def reach_checks(L, errs):
    pieces = L.pieces()
    start = next((r, c) for r in range(L.rows) for c in range(L.cols) if L.t[r][c] == "S")
    lava = set()
    for p in pieces:
        hz = challenge_hazard(p["type"], p["a"])
        if hz:
            hc, hs = hz
            for r in range(L.rows):
                for c in range(L.cols):
                    v = L.center(r, c)
                    loc = rot(-p["yaw"], (v[0] - p["at"][0], v[1] - p["at"][1], v[2] - p["at"][2]))
                    loc = (loc[0] - hc[0], loc[1], loc[2] - hc[2])
                    if abs(loc[0]) <= hs[0] * 0.5 - 0.01 and abs(loc[2]) <= hs[1] * 0.5 - 0.01: lava.add((r, c))
        if p["type"] == "hazard":   # mais rígido que o teste: o perigo plano manda de volta, então não é chão
            hw, hd = p["a"].f("w", 2) * 0.5, p["a"].f("d", 2) * 0.5
            for r in range(L.rows):
                for c in range(L.cols):
                    v = L.center(r, c)
                    if abs(v[0] - p["at"][0]) <= hw - 0.01 and abs(v[2] - p["at"][2]) <= hd - 0.01: lava.add((r, c))
        if p["type"] == "lava":
            sz = p["a"].s("size", "2x2").lower().split("x")
            try: w, l = float(sz[0]), float(sz[1] if len(sz) > 1 else 0)
            except ValueError: w, l = 0, 0
            if w <= 0 or l <= 0: w, l = 2, 2
            dy = lambda a, b: ((b - a + 180) % 360) - 180
            if abs(dy(p["yaw"], 90)) < 45 or abs(dy(p["yaw"], 270)) < 45: w, l = l, w
            for r in range(L.rows):
                for c in range(L.cols):
                    v = L.center(r, c)
                    if abs(v[0] - p["at"][0]) <= w * L.cell * 0.5 - 0.01 and abs(v[2] - p["at"][2]) <= l * L.cell * 0.5 - 0.01: lava.add((r, c))

    def walkable(r, c):
        if not L.inmap(r, c): return False
        if (r, c) in lava: return False
        h = L.H(r, c)
        return h >= 0 and L.h[r][c] != "#" and not (h == WALL and L.old_wall)

    def dangle(a, b):
        return ((b - a + 180) % 360) - 180

    pads = []
    for p in pieces:
        if p["type"] not in ("deck", "crumble", "lilypad"): continue
        w = p["a"].f("w", 2.5 if p["type"] == "crumble" else 4) * 0.5
        dd = p["a"].f("d", 2.5 if p["type"] == "crumble" else 4) * 0.5
        if p["type"] == "lilypad": w = dd = p["a"].f("r", 1.2) * 0.75
        y = p["a"].f("yaw", 0) + p["yaw"]
        turned = abs(dangle(y, 90)) < 45 or abs(dangle(y, 270)) < 45
        pads.append((p["at"], dd if turned else w, w if turned else dd))

    def pad_at(at, margin):
        for i, (pa, hw, hd) in enumerate(pads):
            if abs(at[0] - pa[0]) <= hw + margin and abs(at[2] - pa[2]) <= hd + margin and abs(at[1] - pa[1]) <= PAD_REACH: return i
        return -1

    def fwd(p):
        y = math.radians(p["a"].f("yaw", 0) + p["yaw"])
        return (math.sin(y), 0.0, math.cos(y))

    links = []
    for p in pieces:
        a, t, at = p["a"], p["type"], p["at"]
        F = fwd(p)
        if t == "zipline": links.append((at, add(at, (a.f("dx", 12), a.f("dy", -3), a.f("dz", 0))), False))
        elif t == "platform": links.append((at, add(at, (a.f("dx", 6), a.f("dy", 0), a.f("dz", 0))), True))
        elif t == "bridge": links.append((add(at, mul(F, -L.cell)), add(at, mul(F, a.f("length", 4) + L.cell * 0.5)), True))
        elif t == "ropebridge": links.append((add(at, mul(F, -L.cell)), add(at, mul(F, a.f("length", 8) + L.cell * 0.5)), True))
        elif t == "stumps":
            n = max(1, a.i("count", 5)); gap = a.f("gap", 2.2)
            links.append((add(at, mul(F, -gap)), add(add(at, mul(F, n * gap)), (0, a.f("rise", 0) * (n - 1), 0)), True))
        elif t == "ladder": links.append((add(at, mul(F, -L.cell * 0.5)), add(add(at, mul(F, L.cell)), (0, a.f("h", 4), 0)), True))
        elif t == "vinewall": links.append((add(at, mul(F, -L.cell * 0.5)), add(add(at, mul(F, L.cell)), (0, a.f("height", 4), 0)), True))
        elif t == "gapbridge": links.append((add(at, mul(F, -L.cell)), add(at, mul(F, a.f("length", 10) + L.cell * 0.5)), True))
        elif t == "droptiles": links.append((add(at, mul(F, -L.cell)), add(at, mul(F, a.i("n", 6) * a.f("w", 2) + L.cell * 0.5)), True))
        elif t == "lantern":
            n = max(1, a.i("n", 4))
            links.append((at, add(add(at, mul(F, n * a.f("step", 2.5))), (0, n * a.f("rise", 0.5), 0)), True))
        elif t in ("waterwheel", "windmill"): links.append((at, add(at, (0, 2 * a.f("r", 4), 0)), True))
        elif t == "drift":
            pa = a.s("path", "6,0,0").split(",")
            g = lambda i: float(pa[i]) if i < len(pa) else 0.0
            links.append((at, add(at, (g(0), g(1), g(2))), True))
        else:
            lk = challenge_link(t, a)
            if lk:
                fr, to, both = lk
                yy = a.f("yaw", 0) + p["yaw"]
                links.append((add(at, rot(yy, fr)), add(at, rot(yy, to)), both))

    def lift_of(p):
        t, a = p["type"], p["a"]
        if t == "bouncy": return clamp(a.f("height", 4), 3, 6)
        return a.f("height", {"spring": 5, "cloudbounce": 4.5, "geyser": 7, "whirlwind": 6}.get(t, 8))
    springs = {}
    for p in pieces:
        if p["type"] in ("spring", "cloudbounce", "geyser", "updraft", "bouncy", "whirlwind"):
            springs[(p["r"], p["c"])] = lift_of(p)   # ToDictionary: duas na mesma célula reprovariam no teste

    def reach(jump):
        cells, padset = set(), set()
        cq, pq = [], []

        def visit(r, c):
            if walkable(r, c) and (r, c) not in cells: cells.add((r, c)); cq.append((r, c))

        def visit_pad(i):
            if i not in padset: padset.add(i); pq.append(i)

        def arrive(at):
            i = pad_at(at, 1.2)
            if i >= 0: visit_pad(i); return
            r, c = L.cell_of(at)
            if walkable(r, c) and L.H(r, c) * L.step <= at[1] + jump * L.step + 0.5: visit(r, c)

        def standing(at):
            i = pad_at(at, 1.2)
            if i >= 0: return i in padset
            r, c = L.cell_of(at)
            return (r, c) in cells and abs(L.H(r, c) * L.step - at[1]) <= jump * L.step + 0.5

        visit(*start)
        grew = True
        while grew:
            grew = False
            while cq:
                grew = True
                r, c = cq.pop(0)
                here = L.H(r, c)
                climb, gap = jump, 1
                for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    r1, c1 = r + dr, c + dc
                    if walkable(r1, c1):
                        if L.H(r1, c1) - here <= climb: visit(r1, c1)
                        continue
                    for k in range(1, gap + 1):
                        rk, ck = r + dr * k, c + dc * k
                        rl, cl = rk + dr, ck + dc
                        if not L.inmap(rk, ck) or L.H(rk, ck) >= 0: break
                        if walkable(rl, cl):
                            if L.H(rl, cl) - here <= climb - 1: visit(rl, cl)
                            break
                at = L.center(r, c)
                for i, (pa, hw, hd) in enumerate(pads):
                    if abs(at[0] - pa[0]) <= hw + L.cell and abs(at[2] - pa[2]) <= hd + L.cell and pa[1] - at[1] <= jump * L.step + 0.3 and pa[1] - at[1] >= -0.3:
                        visit_pad(i)
                lift = springs.get((r, c))
                if lift is None: continue
                for r1 in range(r - SPRING_REACH, r + SPRING_REACH + 1):
                    for c1 in range(c - SPRING_REACH, c + SPRING_REACH + 1):
                        if walkable(r1, c1) and L.H(r1, c1) * L.step <= here * L.step + lift - SPRING_MARGIN: visit(r1, c1)
                for i, (pa, hw, hd) in enumerate(pads):
                    if abs(at[0] - pa[0]) <= hw + L.cell * SPRING_REACH and abs(at[2] - pa[2]) <= hd + L.cell * SPRING_REACH and pa[1] <= at[1] + lift - SPRING_MARGIN:
                        visit_pad(i)
            while pq:
                grew = True
                i = pq.pop(0)
                pa, hw, hd = pads[i]
                for r in range(L.rows):
                    for c in range(L.cols):
                        at = L.center(r, c)
                        if abs(at[0] - pa[0]) <= hw + L.cell and abs(at[2] - pa[2]) <= hd + L.cell and at[1] <= pa[1] + jump * L.step + 0.3: visit(r, c)
                for j, (pb, hw2, hd2) in enumerate(pads):
                    if j != i and abs(pb[0] - pa[0]) <= hw2 + hw + 2.5 and abs(pb[2] - pa[2]) <= hd2 + hd + 2.5 and pb[1] - pa[1] <= jump * L.step + 0.3:
                        visit_pad(j)
            for fr, to, both in links:
                before = len(cells) + len(padset)
                if standing(fr): arrive(to)
                if both and standing(to): arrive(fr)
                if len(cells) + len(padset) != before: grew = True
        return cells, padset

    def touches(p, cells, padset):
        i = pad_at(p["at"], 0.3)
        if i >= 0: return i in padset
        return (p["r"], p["c"]) in cells and p["at"][1] - L.H(p["r"], p["c"]) * L.step <= PIECE_REACH

    def supply(near, kind):
        tot = 0
        for p in near:
            t, a = p["type"], p["a"]
            if t == kind: tot += max(1, a.i("amount", 1))
            elif kind == "villain" and t in ("chaser", "patrol"): tot += 1
            elif t == "thief" and a.s("steal", "gear") == kind: tot += 1
            elif t in ("collectible", "chest") and a.s("kind", "nut") == kind: tot += max(1, a.i("amount", 1))
        return tot

    jump, spent = 1, {}
    cache = {}
    for m in L.d["missions"]:
        for s in m["steps"]:
            if jump not in cache: cache[jump] = reach(jump)
            cells, padset = cache[jump]
            near = [p for p in pieces if touches(p, cells, padset)]
            kind, what = s["goal"].split(":")
            count = max(1, s["count"])
            prob = None
            if kind == "collect":
                before = spent.get(s["goal"], 0)
                spent[s["goal"]] = before + count
                have = supply(near, what)
                if have < before + count: prob = f"só alcança {have} de {before + count}"
            elif kind == "checkpoint":
                n = sum(1 for p in near if p["type"] == "checkpoint")
                if n < count: prob = f"só alcança {n} bandeiras de {count}"
            elif kind == "deliver":
                n = sum(1 for p in near if p["type"] == "creature" and (what == "*" or p["a"].s("species") == what))
                if n < count: prob = f"só alcança {n} bichos de {count}"
                elif not any(p["type"] == "pen" for p in near): prob = "cercado fora de alcance"
            elif kind == "zone":
                if not any(p["type"] == "zone" and p["a"].s("id") == what for p in near): prob = "zona fora de alcance"
            elif kind == "ability":
                shop = next((p for p in near if p["type"] == "workshop" and p["a"].s("ability") == what), None)
                pick = any(p["type"] == "ability" and p["a"].s("id") == what for p in near)
                if shop is None and not pick: prob = "oficina fora de alcance"
                elif shop is not None and supply(near, "nut") < shop["a"].i("cost", 10): prob = "faltam porcas para a oficina"
                elif what == "double_jump": jump = 2
            if prob: errs.append(f"alcance {m['id']} ({s['goal']}): {prob}")
    return cache[1] if 1 in cache else reach(1)


def check_old():
    """As 35 fases antigas e a ordem delas não mudaram (comparado com o primeiro commit do ramo)."""
    errs = []
    base = subprocess.run(["git", "-C", ROOT, "merge-base", "HEAD", "feat/rebuild"], capture_output=True, text=True).stdout.strip() or "HEAD"
    story_old = json.loads(subprocess.run(["git", "-C", ROOT, "show", f"{base}:Assets/Bento/Resources/Stories/nave-do-bipe/story.json"],
                                          capture_output=True, text=True).stdout)
    story_now = json.load(open(os.path.join(STORY, "story.json")))
    if story_now["levels"][:OLD_COUNT] != story_old["levels"][:OLD_COUNT]: errs.append("a ordem das 35 fases antigas mudou")
    for k, v in story_old.items():
        if k != "levels" and story_now.get(k) != v: errs.append(f"story.json: campo {k} mudou")
    diff = subprocess.run(["git", "-C", ROOT, "diff", "--name-only", base, "--"] +
                          [f"Assets/Bento/Resources/Stories/nave-do-bipe/levels/{i}.json" for i in story_old["levels"]],
                          capture_output=True, text=True).stdout.split()
    if diff: errs.append(f"fases antigas mudaram: {diff}")
    return errs


def main():
    ids = sys.argv[1:] or NEW
    global ARGS
    known, reg, ARGS = known_types(), registered(), arg_keys()
    bad = 0
    for e in check_old():
        print("ANTIGAS:", e); bad += 1
    for i in ids:
        path = os.path.join(STORY, "levels", i + ".json")
        if not os.path.exists(path):
            print(f"{i}: falta o arquivo"); bad += 1; continue
        L = Level(json.load(open(path)))
        errs = []
        n = static_checks(L, known, reg, errs)
        reach_checks(L, errs)
        print(f"{i}: {L.cols}x{L.rows}, {n} peças, {len(L.d['missions'])} missões: {'OK' if not errs else ''}")
        for e in errs[:25]: print("   ", e)
        bad += bool(errs)
    print("CHECK64B OK" if not bad else "CHECK64B FALHOU")
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()
