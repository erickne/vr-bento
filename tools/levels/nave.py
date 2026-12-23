"""nave "Clareira da Nave": a base calma para onde a criança volta. Sem vilão, sem pressa, missão que nunca fecha.
Não entra em story.json: o app abre este nível pelo id."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("nave", "Clareira da Nave", "forest", 30, 24)

# --- chão: clareira plana; a borda é um anel de buraco de 1 célula ---
L.fill(1, 1, 22, 28, 0)

# --- nave no centro, com a rampa (zona de sair) ao sul ---
L.spawn(17, 15, yaw=0)
L.put(11, 15, "rocket", "tilt=75")
L.put(14, 15, "zone", "id=sair;w=4;h=3;d=4")

# --- santuário dos bichos salvos (oeste) e espelho do guarda-roupa (leste) ---
L.entity(11, 6, "sanctuary", "radius=8", y=0)
L.entity(11, 25, "mirror", "", y=0, yaw=270)

# --- porcas para passear ---
L.line(20, 6, 20, 24, "nut", every=3)
L.line(3, 4, 3, 12, "nut", every=2)
L.put(16, 11, "nut")
L.put(16, 19, "nut")

# --- brincar: troncos no norte, deck com escada ao nordeste ---
L.entity(5, 7, "stumps", "count=5;gap=2.2;yaw=90", y=0)
L.entity(5, 21, "ladder", "h=3;yaw=0;look=rope", y=0)
L.entity(3, 21, "deck", "w=4;d=4;rail=true;posts=true", y=3)
L.entity(3, 21, "nut", "", y=3.2)

# --- uma missão só, que nunca fecha sozinha: a criança sai pela rampa quando quiser ---
L.mission("sair", ("zone:sair", 1, "star"))
L.save()
