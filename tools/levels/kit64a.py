"""Ajudantes do cartão 64A (fases 1 a 18 da nave do Bipe): o campo `items` e o fosso de parkour.

O levelkit não grava `items`; aqui ele é acrescentado depois do save, sem mexer no resto do JSON.
"""
import json
import os


def save(L, items=()):
    """Grava a fase como o levelkit e, se houver, a lista de itens do cinto liberados nela."""
    L.save()
    if not items:
        return
    path = os.path.join("Assets/Bento/Resources/Stories", L.story, "levels", L.id + ".json")
    with open(path) as f:
        data = json.load(f)
    data["items"] = list(items)
    with open(path, "w") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
    print(f"  items: {', '.join(items)}")


def pit(L, r0, c0, r1, c1):
    """Fosso de buraco dentro da rocha (altura 9): cair nele volta ao ponto seguro (custa um coração).
    Cave sempre cercado de rocha, com uma beira só de chão: o vão largo passa no teste de buraco porque
    do outro lado não há chão onde pisar."""
    L.mark(r0, c0, r1, c1, ".")


def ledge(L, r, c, height):
    """Uma célula de chão na altura dada (a beira de onde o parkour sai)."""
    L.fill(r, c, r, c, height)
