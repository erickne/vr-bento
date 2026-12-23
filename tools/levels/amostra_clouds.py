"""amostra-clouds: fase pequena só para fotografar o bioma 'clouds' (cartão 44). Fica fora do story.json."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

THEME = "clouds"
L = Level("amostra-clouds", "Amostra clouds", THEME, 20, 14)

# --- chão: campo baixo, morro de 4 degraus em anéis (um degrau por célula) e um degrau baixo ao sul ---
L.fill(0, 0, 13, 19, 0)
for r in range(14):
    for c in range(20):
        d = max(max(1 - r, r - 4, 0), max(15 - c, c - 18, 0))   # distância até o topo do morro
        if d < 4:
            L.fill(r, c, r, c, 4 - d)
L.fill(9, 13, 12, 18, 1)

# --- ilhas: sem água; o vazio em volta e no meio é céu ---
L.mark(0, 0, 13, 0, ".")            # bordas oeste, norte e sul caem no céu
L.mark(0, 0, 0, 19, ".")
L.mark(13, 0, 13, 19, ".")
L.mark(8, 6, 12, 6, ".")            # valinha de 1 célula: um pulo
L.mark(8, 1, 8, 4, ".")             # outra valinha, separa a ilhota do sul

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
