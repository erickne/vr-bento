"""Monta o JSON de uma fase a partir de retângulos e peças, para ninguém contar caracteres à mão.

Uso: veja floresta_1.py. Rode `python3 tools/levels/<fase>.py` na raiz do repositório;
ele grava em Assets/Bento/Resources/Stories/<story>/levels/<id>.json e imprime o mapa.
A historinha padrão é nave-do-bipe; outra vem em Level(..., story="espaco").
Fileira 0 é o norte. Cada célula tem 2 m; cada degrau, 1 m.
"""
import json
import os

DIGITS = "0123456789abcdefghijklmnopqrstuvwxyz"
KEYS = "nmgckpbfrvozxqwertyuiadhjlNMGCKPBFRVOZXQWERTYUIADHJL0123456789!@$%&*+=<>?"
STORIES = "Assets/Bento/Resources/Stories"
DEFAULT_STORY = "nave-do-bipe"
OUT = os.path.join(STORIES, DEFAULT_STORY, "levels")


class Level:
    def __init__(self, id, title, theme, cols, rows, story=DEFAULT_STORY):
        self.id, self.title, self.theme, self.cols, self.rows = id, title, theme, cols, rows
        self.story = story
        self.h = [["."] * cols for _ in range(rows)]
        self.t = [["."] * cols for _ in range(rows)]
        self.legend, self.entities, self.missions = {}, [], []
        self.spawn_yaw = 0

    # ---------- chão ----------
    def fill(self, r0, c0, r1, c1, height):
        """Chão na altura dada (0 a 35) do canto (r0, c0) ao canto (r1, c1), incluídos."""
        for r in range(min(r0, r1), max(r0, r1) + 1):
            for c in range(min(c0, c1), max(c0, c1) + 1):
                self.h[r][c] = DIGITS[height]

    def mark(self, r0, c0, r1, c1, char):
        """'.' buraco, '~' água rasa, '#' parede."""
        for r in range(min(r0, r1), max(r0, r1) + 1):
            for c in range(min(c0, c1), max(c0, c1) + 1):
                self.h[r][c] = char

    def stairs(self, r0, c0, r1, c1, start, end, along="c"):
        """Degraus de start a end, um por célula, andando pelas colunas ('c') ou pelas fileiras ('r')."""
        n = (abs(c1 - c0) if along == "c" else abs(r1 - r0)) + 1
        for i in range(n):
            height = round(start + (end - start) * i / max(1, n - 1))
            if along == "c":
                c = c0 + i * (1 if c1 >= c0 else -1)
                self.fill(r0, c, r1, c, height)
            else:
                r = r0 + i * (1 if r1 >= r0 else -1)
                self.fill(r, c0, r, c1, height)

    def height(self, r, c):
        ch = self.h[r][c]
        return DIGITS.index(ch) if ch in DIGITS else (0 if ch == "~" else -1)

    # ---------- peças ----------
    def spawn(self, r, c, yaw=0):
        self.t[r][c] = "S"
        self.spawn_yaw = yaw

    def put(self, r, c, type, args=""):
        """Peça no chão da célula. A letra da legenda é escolhida sozinha."""
        assert self.h[r][c] != ".", f"{type} em buraco ({r},{c})"
        assert self.t[r][c] == ".", f"célula ocupada ({r},{c}) por {self.t[r][c]}"
        key = self.legend.get((type, args))
        if key is None:
            key = next(k for k in KEYS if k not in self.legend.values())
            self.legend[(type, args)] = key
        self.t[r][c] = key

    def line(self, r0, c0, r1, c1, type, args="", every=1):
        """A mesma peça numa fileira ou coluna, a cada `every` células."""
        n = max(abs(r1 - r0), abs(c1 - c0))
        for i in range(0, n + 1, every):
            r = r0 + (0 if r1 == r0 else i * (1 if r1 > r0 else -1))
            c = c0 + (0 if c1 == c0 else i * (1 if c1 > c0 else -1))
            self.put(r, c, type, args)

    def xz(self, r, c):
        """Centro da célula em metros (aceita meio passo, como r=10.5)."""
        return (c - (self.cols - 1) / 2) * 2, ((self.rows - 1) / 2 - r) * 2

    def entity(self, r, c, type, args="", y=None, dy=0.0, yaw=0):
        """Peça fora da grade, no centro da célula (r, c). y em metros; sem y, usa o chão da célula mais dy."""
        x, z = self.xz(r, c)
        if y is None:
            y = self.height(int(round(r)), int(round(c))) + dy
        self.entities.append({"type": type, "x": x, "y": float(y), "z": z, "yaw": yaw, "args": args})

    def mission(self, id, *steps):
        """steps: tuplas (meta, quantidade, ícone)."""
        self.missions.append({"id": id, "steps": [{"goal": g, "count": n, "icon": i} for g, n, i in steps]})

    # ---------- saída ----------
    def save(self):
        data = {
            "id": self.id, "title": self.title, "theme": self.theme, "spawnYaw": self.spawn_yaw, "cell": 2, "step": 1,
            "height": ["".join(row) for row in self.h],
            "things": ["".join(row) for row in self.t],
            "legend": [{"key": k, "type": t, "args": a} for (t, a), k in self.legend.items()],
            "entities": self.entities,
            "missions": self.missions,
        }
        out = OUT if self.story == DEFAULT_STORY else os.path.join(STORIES, self.story, "levels")
        os.makedirs(out, exist_ok=True)
        path = os.path.join(out, self.id + ".json")
        with open(path, "w") as f:
            json.dump(data, f, ensure_ascii=False, indent=1)
        print(f"{path}: {self.cols} x {self.rows}, {len(self.legend)} tipos na legenda, "
              f"{len(self.entities)} entidades, {len(self.missions)} missões")
        for r in range(self.rows):
            print("".join(self.t[r][c] if self.t[r][c] != "." else self.h[r][c] for c in range(self.cols)))
