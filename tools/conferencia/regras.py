#!/usr/bin/env python3
"""Regras fixas da conferência: leem os JSON das fases e o código, sem abrir o Unity.
Uso: regras.py --raiz <pasta do projeto> [--saida arq.json] [--tudo] [--mudados arq.txt] [--atualizar-baseline]
Sai com 1 se alguma regra REPROVAR. Cada regra devolve (id, estado, detalhe); estado: OK, FALHA ou SEM-MEDIDA."""
import argparse, array, json, math, os, re, subprocess, sys

ap = argparse.ArgumentParser()
ap.add_argument("--raiz", required=True)
ap.add_argument("--saida")
ap.add_argument("--tudo", action="store_true", help="mede todos os áudios, não só os mudados")
ap.add_argument("--mudados", help="arquivo com a lista de caminhos mudados (um por linha)")
ap.add_argument("--atualizar-baseline", action="store_true")
A = ap.parse_args()
R = os.path.abspath(A.raiz)
CONF = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "docs", "conferencia", "config.json")))
B = os.path.join(R, "Assets/Bento")
BASE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "docs", "conferencia", "save-baseline.json")
MIGR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "docs", "conferencia", "save-migracoes.json")
MUDADOS = set(open(A.mudados).read().split("\n")) if A.mudados and os.path.exists(A.mudados) else None
resultados = []

def rd(p):
    try: return open(os.path.join(R, p), encoding="utf-8").read()
    except OSError: return ""
def regra(id_, estado, detalhe=""):
    resultados.append({"id": id_, "estado": estado, "detalhe": detalhe})

# ---- dados das historinhas ----
def historinhas():
    base = os.path.join(B, "Resources/Stories")
    out = {}
    for s in sorted(os.listdir(base)) if os.path.isdir(base) else []:
        f = os.path.join(base, s, "story.json")
        if not os.path.exists(f): continue
        st = json.load(open(f))
        niveis = {}
        for lid in st["levels"]:
            p = os.path.join(base, s, "levels", lid + ".json")
            if os.path.exists(p): niveis[lid] = json.load(open(p))
        out[s] = {"story": st, "niveis": niveis, "dir": os.path.join(base, s)}
    return out
H = historinhas()

def tipos_do_nivel(n):
    usados = set()
    chaves = set("".join(n.get("things", [])))
    for e in n.get("legend", []):
        if e["key"] in chaves: usados.add(e["type"])
    for e in n.get("entities", []): usados.add(e["type"])
    return usados
def args_do_nivel(n):
    return [e.get("args", "") for e in n.get("entities", [])] + [e.get("args", "") for e in n.get("legend", [])]

KINDS = re.findall(r'public const string \w+ = "(\w+)";', rd("Assets/Bento/Core/Missions/ChallengeTuning.cs").split("class ChallengeKinds")[-1].split("}")[0]) if "ChallengeKinds" in rd("Assets/Bento/Core/Missions/ChallengeTuning.cs") else []

# 1. missão especial: cena + voz + áudio existe
def r_voz():
    erros = []
    intro = rd("Assets/Bento/Mechanics/Missions/MechanicIntro.cs")
    base = rd("Assets/Bento/Mechanics/Missions/MissionChallenge.cs")
    if "MechanicIntro.Play" not in base: erros.append("MissionChallenge não toca a cena de apresentação (MechanicIntro.Play)")
    if '"missao-"' not in intro: erros.append('MechanicIntro não toca a fala da missão (nenhum "missao-<tipo>-N" no código)')
    for s, d in H.items():
        usados = {}
        for lid, n in d["niveis"].items():
            for k in KINDS:
                if k in tipos_do_nivel(n): usados.setdefault(k, []).append(lid)
        for k, fases in usados.items():
            f = os.path.join(d["dir"], "narration", "missao-%s-1.mp3" % k)
            if not os.path.exists(f): erros.append("%s: missão '%s' (fases %s) sem áudio missao-%s-1.mp3" % (s, k, ",".join(fases[:3]), k))
        # cenas de história: toda fala tem áudio
        cj = os.path.join(d["dir"], "cutscenes.json")
        if os.path.exists(cj):
            for sc in json.load(open(cj)).get("scenes", []):
                for ln in sc.get("lines", []):
                    if not os.path.exists(os.path.join(d["dir"], "narration", ln["clip"] + ".mp3")):
                        erros.append("%s: cena %s sem áudio %s" % (s, sc["id"], ln["clip"]))
    regra("voz-antes-da-missao", "FALHA" if erros else "OK", "; ".join(erros[:8]) + (" (+%d)" % (len(erros) - 8) if len(erros) > 8 else ""))

# 2. primeira fase limpa
def r_primeira():
    erros = []
    for s, d in H.items():
        if not d["niveis"]: continue
        lid = d["story"]["levels"][0]; n = d["niveis"].get(lid)
        if not n: continue
        achados = [k for k in KINDS if k in tipos_do_nivel(n)]
        if achados: erros.append("%s/%s tem missão especial: %s" % (s, lid, ",".join(achados)))
        if any(re.search(r"(^|;)time=", a) for a in args_do_nivel(n)): erros.append("%s/%s tem relógio (time=)" % (s, lid))
        for m in n.get("missions", []):
            for st in m.get("steps", []):
                if st["goal"].split(":")[0] in KINDS or st["goal"].startswith("race:"): erros.append("%s/%s missão '%s' pede %s" % (s, lid, m["id"], st["goal"]))
    regra("primeira-fase-sem-especial-nem-relogio", "FALHA" if erros else "OK", "; ".join(erros))

# 3. no máximo um tipo novo por fase
def r_um_novo():
    erros = []
    for s, d in H.items():
        vistos = set()
        for lid in d["story"]["levels"]:
            n = d["niveis"].get(lid)
            if not n: continue
            novos = [k for k in KINDS if k in tipos_do_nivel(n) and k not in vistos]
            vistos |= set(novos)
            if len(novos) > 1: erros.append("%s/%s ensina %d tipos de uma vez: %s" % (s, lid, len(novos), ",".join(novos)))
    regra("um-tipo-novo-por-fase", "FALHA" if erros else "OK", "; ".join(erros[:6]))

# 4. troca de tela sem som
def r_troca():
    erros = []
    d = os.path.join(B, "Core/Transition")
    for f in sorted(os.listdir(d)) if os.path.isdir(d) else []:
        if not f.endswith(".cs"): continue
        t = rd("Assets/Bento/Core/Transition/" + f)
        for m in re.finditer(r"(Audio\b|\bCue\.|AudioSource|PlayOneShot|\.Play\w*\()", re.sub(r"//.*", "", t)):
            erros.append("%s toca som (%s)" % (f, m.group(1)))
    regra("troca-de-tela-muda", "FALHA" if erros else "OK", "; ".join(sorted(set(erros))))

# 5. pulo no A
def r_pulo():
    t = rd("Assets/Bento/Core/Input/GamepadInput.cs")
    ok = re.search(r"var a = map\.Button\(pad, PadLabel\.A\);\s*frame\.JumpPressed = a\.wasPressedThisFrame", t)
    outros = re.findall(r"frame\.JumpPressed = (?!a\.)", t)
    regra("pulo-no-A", "OK" if ok and not outros else "FALHA", "" if ok and not outros else "GamepadInput não liga o pulo só ao botão A")

# 6. óculos nunca abre sozinho
def r_oculos():
    erros = []
    perm = set(CONF["oculos_arquivos_permitidos"])
    for raiz, _, fs in os.walk(B):
        if "/Tests" in raiz: continue
        for f in fs:
            if not f.endswith(".cs"): continue
            rel = os.path.relpath(os.path.join(raiz, f), B)
            t = re.sub(r"//.*", "", open(os.path.join(raiz, f), encoding="utf-8").read())
            if rel == "App/GameApp.cs" and "if (GogglesDisplay.AutoTest) StartCoroutine(AutoGoggles())" in t: continue  # só com o arquivo de teste no aparelho
            if (re.search(r"ViewMode\.Goggles|GogglesDisplay\.Set\(true", t) or re.search(r"\bSetGoggles\(true", t)) and rel not in perm:
                erros.append("%s liga o óculos e não está na lista" % rel)
    if not re.search(r"View \{ get; private set; \} = ViewMode\.Screen", rd("Assets/Bento/Core/Menu/TitleScreen.cs")): erros.append("a vista padrão não é a tela")
    if "return ViewMode.Screen" not in rd("Assets/Bento/Core/Play/ViewChoice.cs") or "ViewMode.Goggles" in rd("Assets/Bento/Core/Play/ViewChoice.cs").split("Clean")[0]: pass
    regra("oculos-nunca-abre-sozinho", "FALHA" if erros else "OK", "; ".join(erros))

# 7. água mata
def r_agua():
    g = rd("Assets/Bento/Core/Level/WaterGuard.cs")
    liga = any("WaterGuard" in rd(os.path.relpath(os.path.join(rr, f), R)) and "AddComponent<WaterGuard>" in rd(os.path.relpath(os.path.join(rr, f), R))
               for rr, _, fs in os.walk(B) for f in fs if f.endswith(".cs") and "/Tests" not in rr)
    erros = []
    if "Respawn" not in g: erros.append("WaterGuard não manda a criança de volta")
    if not liga: erros.append("nada cria o WaterGuard na fase")
    regra("agua-mata", "FALHA" if erros else "OK", "; ".join(erros))

# 8. save antigo continua válido
def assinatura():
    out = {}
    for s, d in H.items():
        out[s] = {"fases": d["story"]["levels"], "missoes": {lid: {m["id"]: [(st["goal"], st.get("count", 1)) for st in m.get("steps", [])] for m in n.get("missions", [])} for lid, n in d["niveis"].items()}}
    return json.loads(json.dumps(out))
def r_save():
    atual = assinatura()
    if A.atualizar_baseline:
        json.dump(atual, open(BASE, "w"), ensure_ascii=False, indent=1, sort_keys=True); regra("save-antigo-valido", "OK", "baseline regravada"); return
    if not os.path.exists(BASE): regra("save-antigo-valido", "SEM-MEDIDA", "sem docs/conferencia/save-baseline.json"); return
    base = json.load(open(BASE)); migr = json.load(open(MIGR)) if os.path.exists(MIGR) else {}
    erros = []
    for s, b in base.items():
        a = atual.get(s)
        if not a: erros.append("historinha %s sumiu" % s); continue
        for lid in b["fases"]:
            if lid not in a["fases"] and migr.get(lid) is None: erros.append("fase %s/%s sumiu" % (s, lid))
        for lid, ms in b["missoes"].items():
            for mid, passos in ms.items():
                chave = "%s/%s" % (lid, mid)
                novo = a["missoes"].get(lid, {}).get(mid)
                if chave in migr: continue
                if novo is None: erros.append("missão %s sumiu (id do save)" % chave)
                elif len(novo) != len(passos): erros.append("missão %s mudou de %d para %d passos" % (chave, len(passos), len(novo)))
                elif [p[0] for p in novo] != [p[0] for p in passos]: erros.append("missão %s mudou o objetivo dos passos" % chave)
    regra("save-antigo-valido", "FALHA" if erros else "OK", "; ".join(erros[:8]) + (" (declare em docs/conferencia/save-migracoes.json)" if erros else ""))

# 9. id do app
def r_appid():
    t = rd("ProjectSettings/ProjectSettings.asset")
    bloco = t.split("applicationIdentifier:")[-1].split("buildNumber:")[0]
    ids = re.findall(r"^\s+(?:Android|iPhone): (\S+)$", bloco, re.M)
    ruim = [i for i in ids if i != CONF["app_id"]]
    regra("id-do-app", "FALHA" if ruim or not ids else "OK", "id no projeto: %s (esperado %s fora do build da loja)" % (",".join(set(ids)), CONF["app_id"]) if ruim or not ids else "")

# 10. chiado (medida de ruído de banda larga nos áudios mudados)
def medir(path):
    raw = subprocess.run(["ffmpeg", "-v", "quiet", "-i", path, "-ac", "1", "-ar", "22050", "-f", "s16le", "-"], capture_output=True).stdout
    a = array.array("h"); a.frombytes(raw[:len(raw) // 2 * 2]); n = 1102; fr = []
    for i in range(0, len(a) - n, n):
        seg = a[i:i + n]; e = sum(x * x for x in seg) / n
        if e <= 0: continue
        d = sum((seg[j] - seg[j - 1]) ** 2 for j in range(1, n)) / n
        fr.append((10 * math.log10(e / 32768 ** 2), math.sqrt(d / e)))
    if len(fr) < 20: return None  # clipes de menos de 1 s não têm silêncio para medir o piso
    fr.sort(); q = fr[:max(2, len(fr) // 5)]
    return sum(x[0] for x in q) / len(q), sum(x[1] for x in q) / len(q)
def r_chiado():
    arqs = []
    for rr, _, fs in os.walk(os.path.join(B, "Resources")):
        if "/Music" in rr: continue
        for f in fs:
            if f.endswith((".mp3", ".wav", ".ogg")):
                rel = os.path.relpath(os.path.join(rr, f), R)
                if A.tudo or MUDADOS is None or rel in MUDADOS: arqs.append(rel)
    if not subprocess.run(["which", "ffmpeg"], capture_output=True).stdout: regra("sem-chiado", "SEM-MEDIDA", "ffmpeg ausente"); return
    ruins = []
    for rel in arqs:
        m = medir(os.path.join(R, rel))
        if m and m[0] > CONF["audio"]["piso_db_max"] and m[1] > CONF["audio"]["razao_agudo_min"]:
            ruins.append("%s (piso %.0f dB, agudo %.2f)" % (os.path.basename(rel), m[0], m[1]))
    regra("sem-chiado", "FALHA" if ruins else "OK", "%d áudios medidos; %s" % (len(arqs), "; ".join(ruins[:6])))

# 11. objeto sólido tem colisão: só o robô mede
regra_pendente = [("objeto-solido-tem-colisao", "fica no bloco do robô (solido)")]

for fn in (r_voz, r_primeira, r_um_novo, r_troca, r_pulo, r_oculos, r_agua, r_save, r_appid, r_chiado): fn()
for i, d in regra_pendente: regra(i, "SEM-MEDIDA", d)
if A.saida: json.dump(resultados, open(A.saida, "w"), ensure_ascii=False, indent=1)
falhas = 0
for r in resultados:
    print("%-9s %-40s %s" % (r["estado"], r["id"], r["detalhe"])); falhas += r["estado"] == "FALHA"
sys.exit(1 if falhas else 0)
