"""amostra-volcano: fase pequena só para fotografar o bioma 'volcano' (cartão 44). Fica fora do story.json."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

THEME = "volcano"
L = Level("amostra-volcano", "Amostra volcano", THEME, 20, 14)

# --- chão: campo baixo, morro de 4 degraus em anéis (um degrau por célula) e um degrau baixo ao sul ---
L.fill(0, 0, 13, 19, 0)
for r in range(14):
    for c in range(20):
        d = max(max(1 - r, r - 4, 0), max(15 - c, c - 18, 0))   # distância até o topo do morro
        if d < 4:
            L.fill(r, c, r, c, 4 - d)
L.fill(9, 13, 12, 18, 1)

# --- rio de lava ao sudoeste (o perigo é de outro cartão; aqui é só a cor) ---
L.mark(7, 6, 13, 7, "~")
L.mark(9, 1, 11, 5, "~")
L.fill(10, 3, 10, 3, 0)             # pedra no meio da lava

# --- peças (as mesmas em todo bioma, para comparar lado a lado) ---
L.spawn(4, 2, yaw=90)
L.put(2, 4, "checkpoint")
L.line(4, 10, 4, 14, "nut")                 # uma porca por degrau
L.put(3, 16, "nut")
L.put(5, 17, "nut")
L.put(10, 15, "gear")
L.put(11, 17, "nut")
L.put(6, 9, "spring")

L.mission("juntar", ("collect:nut", 6, "nut"), ("collect:gear", 1, "gear"))
L.save()
