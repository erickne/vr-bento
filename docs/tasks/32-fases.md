# Cartão 32: as cinco fases de um mundo

Você desenha as cinco fases de UM mundo (o seu prompt diz qual: `floresta`, `caverna`, `lago` ou `montanha`).
Leia antes: `CLAUDE.md`, `docs/level-design.md` inteiro (tamanho, ritmo, o que toda fase tem, a tabela das 20 fases) e `tools/levels/levelkit.py`.

## Arquivos que você cria

- `tools/levels/<mundo>_<n>.py` (n de 1 a 5): o roteiro que monta a fase com `levelkit.Level`.
- `Assets/Bento/Resources/Stories/nave-do-bipe/levels/<mundo>-<n>.json`: saída do roteiro. Nunca edite o JSON à mão.
- Os `.meta` que o Unity gerar para os JSON.

Não toque em mais nada: nem `story.json`, nem código, nem testes, nem as fases antigas (`floresta.json` etc., que servem só de exemplo de argumentos).
Se o verificador reprovar algo que você tem certeza de que a criança consegue fazer, não entorte a fase: deixe o trecho mais simples e escreva no relatório o que o verificador não entendeu.

## Como trabalhar

1. Faça a fase 1 primeiro, do começo ao fim, antes de começar as outras.
2. Rode na raiz do worktree: `python3 tools/levels/<mundo>_1.py`. Ele grava o JSON e imprime o mapa; olhe o mapa.
3. `tools/test.sh edit` (1 a 3 minutos; espera se outro Unity estiver rodando). Precisa terminar com `TEST OK`.
   `ContentLevelsTests` e `ReachabilityTests` conferem toda fase da pasta, mesmo fora do `story.json`.
4. Depois faça as fases 2 a 5, rodando o teste a cada uma.
5. `git add -A && git commit -m "feat(content): fases do mundo <mundo>"`. Sem push.

Exemplo de roteiro:

```python
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from levelkit import Level

L = Level("floresta-1", "Clareira", "forest", 60, 40)
L.fill(30, 2, 38, 14, 0)            # clareira de partida (fileiras 30-38, colunas 2-14, altura 0)
L.spawn(36, 4, yaw=45)
L.line(34, 6, 34, 12, "nut", every=2)
L.stairs(30, 15, 33, 20, 0, 5)      # escada natural: sobe 1 degrau por coluna
L.put(31, 21, "checkpoint")
L.put(32, 22, "spring", "height=6")
L.entity(31, 26, "deck", "w=6;d=6;rail=true;posts=true", y=9)
L.entity(31, 29.5, "ropebridge", "length=10;yaw=90", y=9)
L.mission("andar", ("collect:nut", 4, "nut"))
L.save()
```

## Regras do verificador que mais pegam

- A criança sobe 1 degrau por pulo e cruza buraco de 1 célula no mesmo nível. Desenhe sempre para o pulo simples.
- `put` usa a altura do chão. Peça no alto (deck, ponte, tirolesa, coisa em cima de deck) é `entity` com `y` em metros.
- `yaw=0` aponta para o norte (fileira menor), `yaw=90` para o leste (coluna maior). `bridge`, `ropebridge`, `stumps` e `ladder` começam no ponto dado e seguem para a frente. A `ladder` sobe `h` metros e solta a criança uma célula à frente, no alto: ponha um deck ou chão ali.
- `zipline` e `platform` usam `dx`, `dy`, `dz` em metros no mundo (`dx` leste, `dz` norte). A tirolesa só vai num sentido.
- Coisas em cima de um `deck` (porcas, baú, item escondido) ficam com `y` igual ao do deck, dentro da área dele.
- Bicho precisa de um `pen` alcançável; meta `deliver:*`. Vilão vencido conta como `collect:villain`.
- Borda do mapa é buraco: tudo que você não preencher com `fill` já é buraco.

## Argumentos das peças

- `nut` `amount`; `gear`; `chest` `kind;amount`; `spring` `height` (metros); `checkpoint`; `zone` `id;w;h;d`; `rocket` `tilt`; `prop`; `hazard`; `block`.
- `platform` `dx;dy;dz;seconds;wait;w;d;signal`; `plate` `signal;radius`; `bridge` `signal;length;width;yaw` (com `signal` só aparece quando o botão é apertado).
- `crate` `drop;amount` (quebra com barrigada); `cracked` `w;d` (chão que quebra com barrigada); `heavy` `signal` (botão que só a barrigada aperta).
- `deck` `w;d;thick;look;yaw;rail;posts`; `house` `w;d;h;floors(1-2);look(cabin|ruin|tent);door(n|s|l|o)`; `tunnel` `w;d;h;yaw`; `ladder` `h;yaw;look(ladder|net|rope)`.
- `zipline` `dx;dy;dz;speed`; `ropebridge` `length;width;yaw;gaps`; `stumps` `count;gap;rise;radius;h;yaw`; `swing` `length;arc;yaw`.
- `creature` `species;behavior(wander|shy|jumper);roam`; `pen` `radius`.
- `powerup` `stat`; `ability`/`workshop` `ability;cost` (copie da fase antiga do seu mundo); `secret` `id`.
- `campfire` `need;radius`; `collectible` `kind=wood`; `hider` `near;speed;spots`; `hooded` `radius;roam`; `saucer` `radius`.
- `chaser` `look(deer|hooded|alien|rival);speed;sight;leash;hp`; `patrol` igual, mais `path=x,z|x,z` (metros a partir de onde nasce); `thief` `steal;speed;camp=x,z`.

Para dúvidas, o topo de cada classe em `Assets/Bento/Mechanics/` mostra os argumentos e os valores padrão.

## O que cada fase precisa ter

Tudo da seção "O que toda fase tem" e "Tamanho e ritmo" do guia, e o tema da linha dela na tabela das 20 fases. Em resumo:

- 60 x 40 células (a fase 5 e a Noite na Floresta: até 80 x 50), de 8 a 12 missões, a primeira à vista do nascimento.
- Um trecho que sobe 8 degraus ou mais; uma `house` ou `tunnel` com algo dentro; duas peças de arvorismo ou mais; 3 bichos ou mais de 2 espécies do mundo e um `pen`; checkpoints antes dos trechos difíceis.
- Itens escondidos: os 6 `id` do seu mundo em `Core/Cosmetics/CosmeticCatalog.cs`, um em cada fase de 1 a 4 e dois na fase 5, fora do caminho das missões.
- A partir da fase 2, pelo menos um vilão (`chaser` ou `patrol`), longe do nascimento; na fase 5, um `thief` com uma engrenagem.
- A última missão de toda fase: juntar as engrenagens e entrar na `zone` da nave (ponha um `rocket` ali). Na fase 5 a oficina (`workshop`) do mundo vem antes.
- As cinco fases têm plantas diferentes entre si: não repita o mesmo desenho com outras peças.

## Relatório final

Curto: as fases prontas, as últimas linhas de `tools/test.sh edit`, e o que o verificador não entendeu ou o que você simplificou.
