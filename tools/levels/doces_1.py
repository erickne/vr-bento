"""doces-1 "Gelatina Pula-Pula": apresenta o chão de gelatina (quica sozinho) e o caramelo (gruda), cada um sozinho.

Forma do percurso: RETA de oeste para leste, numa faixa larga, até a nave.
5 trechos: gelatina da chegada -> caramelo com balas -> ouriços -> segunda gelatina (alien) -> nave.
5 missões. A gelatina joga sempre na mesma altura; o caramelo deixa lento e com pulo baixo, e sempre dá para
contornar.
Rode: python3 tools/levels/doces_1.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, ring, walls, ship

L = level("doces-1", "Gelatina Pula-Pula", "candy", 60, 16)

# ---------- chão ----------
L.fill(2, 1, 13, 9, 0)                  # trecho 1: chegada
L.fill(2, 10, 13, 40, 2)                # trechos 2 e 3: em cima do degrau
L.fill(2, 41, 13, 48, 4)                # trecho 4: outro degrau
L.fill(2, 49, 13, 58, 3)                # trecho 5: nave
walls(L)
ring(L)

# ---------- trecho 1: a gelatina, sozinha ----------
L.spawn(8, 2, yaw=90)
L.put(8, 8, "bouncy", "height=4")
L.line(6, 11, 10, 11, "candy", every=2)

# ---------- trecho 2: caramelo, com caminho por fora ----------
L.put(8, 14, "checkpoint")
L.put(8, 20, "sticky", "size=4x4")
L.put(7, 20, "candy")
L.put(4, 16, "heart")

# ---------- trecho 3: ouriços para o cercado ----------
L.put(8, 26, "checkpoint")
L.put(4, 30, "creature", "species=hedgehog;behavior=wander;roam=2")
L.put(12, 33, "creature", "species=hedgehog;behavior=shy;roam=2")
L.put(8, 32, "pen", "radius=3")
L.put(4, 36, "patrol", "look=alien;speed=2.2;sight=6;leash=8;path=0,-12|0,0")

# ---------- trecho 4: segunda gelatina ----------
L.put(8, 37, "checkpoint")
L.put(8, 39, "bouncy", "height=5;color=#7BD3F7")
L.put(5, 44, "candy")
L.put(11, 46, "candy")

# ---------- trecho 5: a nave ----------
L.put(8, 50, "checkpoint")
L.put(11, 52, "heart")
ship(L, 5, 56, 10, 55, yaw=270)

# ---------- missões ----------
L.mission("gelatina", ("collect:candy", 3, "candy"))
L.mission("bandeiras", ("checkpoint:*", 2, "flag"))
L.mission("ouricos", ("deliver:hedgehog", 2, "paw"))
L.mission("balas", ("collect:candy", 3, "candy"))
L.mission("nave", ("zone:nave", 1, "ship"))
L.save()
