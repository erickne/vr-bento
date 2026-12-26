#!/bin/bash
# Revisor separado: um modelo barato olha as folhas de fotos do que mudou e julga cada critério.
# Uso: revisor.sh <pasta do resultado>   (precisa de <pasta>/folhas/*.jpg; grava revisor.json)
# Modelo: docs/conferencia/config.json (revisor.modelo; revisor.escalar_para só para os itens em dúvida).
# REVISOR_SIMULAR=1 testa o fluxo sem chamar modelo.
set -u
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; RES="${1:?pasta do resultado}"
python3 - "$ROOT" "$RES" <<'PY'
import json, os, subprocess, sys, glob
root, res = sys.argv[1], sys.argv[2]
cfg = json.load(open(f"{root}/docs/conferencia/config.json"))["revisor"]
crit = json.load(open(f"{root}/docs/conferencia/criterios.json"))["pedidos"]
regras = json.load(open(f"{res}/regras.json")) if os.path.exists(f"{res}/regras.json") else []
folhas = sorted(glob.glob(f"{res}/folhas/*.jpg"))
registro = open(f"{res}/robo-registro.txt").read()[:4000] if os.path.exists(f"{res}/robo-registro.txt") else ""
medidas = ""
if os.path.exists(f"{res}/robo/medidas.jsonl"):  # resumo das medidas do robô por tipo (a seta nas 8 direções, voz, texto cortado...)
    resumo = {}
    for l in open(f"{res}/robo/medidas.jsonl"):
        if l.strip():
            m = json.loads(l); k = resumo.setdefault(m["tipo"], [0, 0, set()]); k[0] += 1; k[1] += 0 if m["ok"] else 1; k[2].add(m["fase"])
    medidas = "\n".join(f"medida {t}: {n} medidas, {f} falhas, fases {sorted(fs)}" for t, (n, f, fs) in resumo.items())
roteiro = open(f"{root}/docs/conferencia/revisor.md").read()
chamadas = {"n": 0, "modelos": {}}

def chamar(modelo, itens):
    prompt = roteiro + "\n\n# Entrada\ncriterios:\n" + json.dumps(itens, ensure_ascii=False) + "\n\nregras:\n" + json.dumps(regras, ensure_ascii=False)[:3000] \
        + "\n\nmedidas do robô (resumo):\n" + medidas + "\n\nregistro do robô:\n" + registro + "\n\nfolhas (leia com a ferramenta Read):\n" + "\n".join(folhas[:cfg["max_fotos_por_chamada"]])
    chamadas["n"] += 1; chamadas["modelos"][modelo] = chamadas["modelos"].get(modelo, 0) + 1
    if os.environ.get("REVISOR_SIMULAR"):
        return {"itens": [{"id": c["id"], "resultado": "aprovado", "foto": "simulado", "motivo": "simulado"} for c in itens], "extras": [], "veredito": "aprovado"}
    p = subprocess.run(["claude", "-p", "--model", modelo, "--allowedTools", "Read", "--output-format", "json", prompt], capture_output=True, text=True, cwd=root)
    try:
        txt = json.loads(p.stdout)["result"]; txt = txt[txt.index("{"):txt.rindex("}") + 1]
        return json.loads(txt)
    except Exception as e:
        return {"itens": [{"id": c["id"], "resultado": "duvida", "foto": "", "motivo": "resposta ilegível do revisor"} for c in itens], "extras": [], "veredito": "duvida"}

import fnmatch
fotos = [os.path.basename(f)[:-4] for f in glob.glob(f"{res}/robo/*/*.jpg")]
def tem_foto(c):  # critério só entra se a rodada fotografou o que ele cita ("ponto@fase"; "*" vale qualquer fase)
    return any(fnmatch.fnmatch(f, ponto.split("@")[0] + "*@" + ponto.split("@")[1]) for ponto in c["fotos"] for f in fotos)
alvo = [c for c in crit if c["fotos"] and c["como"] != "erick" and tem_foto(c)]
if not alvo:
    json.dump({"itens": [], "extras": [], "veredito": "aprovado", "chamadas": 0}, open(f"{res}/revisor.json", "w")); print("revisor: nenhum critério com foto nesta rodada"); sys.exit(0)
r = chamar(cfg["modelo"], alvo)
duvidas = [i["id"] for i in r["itens"] if i["resultado"] == "duvida"]
if duvidas and cfg.get("escalar_para"):
    r2 = chamar(cfg["escalar_para"], [c for c in alvo if c["id"] in duvidas])
    por = {i["id"]: i for i in r2["itens"]}
    r["itens"] = [por.get(i["id"], i) if i["resultado"] == "duvida" else i for i in r["itens"]]
    r["extras"] += r2.get("extras", [])
ruins = [i for i in r["itens"] if i["resultado"] == "reprovado"] + [e for e in r["extras"] if e.get("gravidade") == "alta"]
sobra = [i for i in r["itens"] if i["resultado"] == "duvida"]
r["veredito"] = "reprovado" if ruins else ("duvida" if sobra else "aprovado")
r["chamadas"] = chamadas["n"]; r["modelos"] = chamadas["modelos"]
json.dump(r, open(f"{res}/revisor.json", "w"), ensure_ascii=False, indent=1)
for i in r["itens"]: print("%-10s revisor: %-30s %s" % (i["resultado"].upper(), i["id"], i.get("motivo", "")[:90]))
for e in r["extras"]: print("EXTRA      revisor: [%s] %s %s" % (e.get("gravidade"), e.get("foto"), e.get("achado", "")[:90]))
print("revisor: %s (%d chamadas: %s)" % (r["veredito"], chamadas["n"], chamadas["modelos"]))
sys.exit(0 if r["veredito"] == "aprovado" else 1)
PY
