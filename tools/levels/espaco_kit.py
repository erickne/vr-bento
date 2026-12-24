"""Ajudantes comuns das fases da Viagem ao espaço (historinha "espaco").

Cada fase usa Level(..., story=STORY), fecha a borda com buraco (ring), preenche o resto com encostas (skirt)
e termina na nave (ship). Na Lua, uma zona lowgravity cobre o mapa inteiro (moon_gravity).
"""
import math
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level, DIGITS

STORY = "espaco"


def level(id, title, theme, cols=60, rows=30):
    return Level(id, title, theme, cols, rows, story=STORY)


def skirt(L, base=0, drop=2):
    """Preenche o que sobrou (buraco) com encostas de `drop` em `drop` degraus, sem buraco largo."""
    free = [(r, c) for r in range(L.rows) for c in range(L.cols) if L.h[r][c] == "."]
    for r, c in free:
        L.h[r][c] = DIGITS[base]
    changed = True
    while changed:
        changed = False
        for r, c in free:
            best = base
            for dr, dc in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                rr, cc = r + dr, c + dc
                if 0 <= rr < L.rows and 0 <= cc < L.cols and L.h[rr][cc] in DIGITS:
                    best = max(best, DIGITS.index(L.h[rr][cc]) - drop)
            if best > DIGITS.index(L.h[r][c]):
                L.h[r][c] = DIGITS[best]
                changed = True


def ring(L):
    """Borda do mapa: uma fileira de buraco em volta; o chão acaba em penhasco."""
    for r in range(L.rows):
        L.h[r][0] = L.h[r][L.cols - 1] = "."
    for c in range(L.cols):
        L.h[0][c] = L.h[L.rows - 1][c] = "."


def yaw_to(L, r0, c0, r1, c1):
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    return round(math.degrees(math.atan2(x1 - x0, z1 - z0)))


def moon_gravity(L):
    """A fase lunar inteira numa zona só de gravidade baixa (a peça fica no meio do mapa, na altura 0)."""
    L.entity((L.rows - 1) / 2, (L.cols - 1) / 2, "lowgravity", f"size={L.cols}x{L.rows}", y=0)


def ship(L, r, c, zr, zc, tilt=0, yaw=0):
    """A nave do Bipe pousada em (r, c) e a zona de entrar nela em (zr, zc)."""
    L.entity(r, c, "rocket", f"tilt={tilt}" if tilt else "", yaw=yaw)
    L.put(zr, zc, "zone", "id=nave;w=6;h=4;d=6")


def zipline(L, r0, c0, r1, c1, y0, y1, speed=8):
    """Tirolesa da célula (r0, c0), na altura y0, até (r1, c1) na altura y1 (metros)."""
    (x0, z0), (x1, z1) = L.xz(r0, c0), L.xz(r1, c1)
    L.entity(r0, c0, "zipline", f"dx={x1 - x0:g};dy={y1 - y0:g};dz={z1 - z0:g};speed={speed}", y=y0, yaw=yaw_to(L, r0, c0, r1, c1))


def walls(L, height=9):
    """O que sobrou vira paredão de cenário (altura 9): o teste não cobra degrau dele, e ninguém sobe nele."""
    for r in range(L.rows):
        for c in range(L.cols):
            if L.h[r][c] == ".":
                L.h[r][c] = DIGITS[height]
