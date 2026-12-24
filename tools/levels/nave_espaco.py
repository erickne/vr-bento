"""nave da Viagem ao espaço: a base calma na Lua para onde a criança volta. Sem vilão, sem pressa, missão que nunca fecha.
Não entra em story.json: o app abre o nível "nave" da historinha atual pelo id.
Rode: python3 tools/levels/nave_espaco.py
"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from espaco_kit import level, moon_gravity

L = level("nave", "Base na Lua", "moon", 30, 24)

# --- chão: planície plana; a borda é um anel de buraco de 1 célula ---
L.fill(1, 1, 22, 28, 0)
L.fill(3, 19, 6, 23, 3)                 # pedra para brincar de pulo lunar
moon_gravity(L)

# --- nave no centro, com a rampa (zona de sair) ao sul ---
L.spawn(17, 15, yaw=0)
L.put(11, 15, "rocket", "tilt=75")
L.put(14, 15, "zone", "id=sair;w=4;h=3;d=4")

# --- santuário dos bichos salvos (oeste) e espelho do guarda-roupa (leste) ---
L.entity(11, 6, "sanctuary", "radius=8", y=0)
L.entity(11, 25, "mirror", "", y=0, yaw=270)

# --- porcas para passear ---
L.line(20, 6, 20, 24, "nut", every=3)
L.line(4, 20, 4, 22, "nut")

L.mission("sair", ("zone:sair", 1, "star"))
L.save()
