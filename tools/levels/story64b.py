"""Acrescenta as fases do cartão 64B ao fim do story.json da Nave do Bipe (nunca mexe nas 35 de antes) e acerta a
contagem de fases nos testes de conteúdo. Uso: python3 tools/levels/story64b.py floresta-6 deserto-4 ..."""
import json, re, sys

STORY = "Assets/Bento/Resources/Stories/nave-do-bipe/story.json"
text = open(STORY).read()
story = json.loads(text)
for i in sys.argv[1:]:
    if i not in story["levels"]:
        story["levels"].append(i)
n = len(story["levels"])
new = json.dumps(story["levels"], ensure_ascii=False, separators=(",", ":"))
text = re.sub(r'"levels"\s*:\s*\[[^\]]*\]', '"levels":' + new, text)
open(STORY, "w").write(text)
for path, pat, rep in (
        ("Assets/Bento/Tests/EditMode/Content/ContentLevelsTests.cs", r'CheckStory\("nave-do-bipe", \d+,', f'CheckStory("nave-do-bipe", {n},'),
        ("Assets/Bento/Tests/EditMode/Pacotes/PacotesTests.cs", r'Assert\.AreEqual\(\d+, nave\.Levels\.Length\)', f'Assert.AreEqual({n}, nave.Levels.Length)')):
    s = open(path).read()
    s2 = re.sub(pat, rep, s)
    assert s2 != s or rep in s, path
    open(path, "w").write(s2)
print(f"{n} fases")
