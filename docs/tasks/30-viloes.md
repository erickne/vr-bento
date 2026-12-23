# Cartão 30: vilões

Área de teste: `Villains`. Arquivos seus: pasta nova `Mechanics/Villains/` (`Villain.cs`, `VillainLook.cs`, `Thief.cs`, `VillainMechanics.cs`) e, se precisar, um gancho pequeno em `Mechanics/Capture/BubbleProjectile.cs`. Namespace `Bento.Mechanics`.

## Objetivo
O dono do jogo liberou personagens malvados. Eles perseguem, assustam, roubam e atrapalham. O limite é a idade da criança (6 anos): sem sangue, ninguém morre, ninguém se machuca. Quem é pego volta ao último ponto seguro. Atenção: a regra 4 do `CLAUDE.md` ("sem violência") continua valendo nesse sentido; "vilão" aqui é um pega-pega.
Leia `Mechanics/Capture/Creature.cs`, `BubbleProjectile.cs`, `CreatureLook.cs` e `Mechanics/Night/Campfire.cs`. Eventos já existentes em `GameEvents.cs`: `PlayerCaught { By, Position }`, `ActionMove { Kind, Position, Power }`.

## O que criar (registro em `VillainMechanics.Register`)
### `Villain` (nomes registrados `chaser` e `patrol`)
Argumentos: `look` (`deer` padrão: cervo escuro de olhos amarelos brilhantes; `hooded`: vulto de capuz roxo; `alien`: alienígena verde de três olhos; `rival`: robô vermelho), `speed` (4.2 m/s; a criança corre a 5.5), `sight` (raio de visão, 9 m), `leash` (até onde se afasta de casa, 18 m), `path` (só no `patrol`: pontos `x,z` relativos separados por `|`, que ele percorre em ronda a 2 m/s).
- Estados: `Idle` (parado ou em ronda), `Chase` (viu a criança: corre atrás, virado para ela), `Stunned` (preso numa bolha por 4 s, flutuando 0.3 m, olhos fechados), `Return` (volta para casa andando). `public VillainState State`.
- Vê a criança se ela está dentro de `sight`, a menos de 3 m de diferença de altura, e fora de luz segura. Desiste se ela sai de `sight * 1.5`, entra em luz segura ou ele passa de `leash`.
- Pega: a menos de 0.9 m da criança em `Chase`: publica `PlayerCaught { By = look }`, tira até 3 porcas com `Game.Inventory.Spend("nut", n)` (n = o que ela tiver, no máximo 3), chama `Player.Respawn()`, toca `Cue.Respawn` e volta para casa. Nunca pega uma criança com `Frozen` verdadeiro.
- Luz segura: qualquer `Campfire` aceso do nível, no raio da luz dele (use o que a classe expõe; se faltar um membro público para o raio, acrescente em `Campfire.cs` só uma propriedade de leitura e diga no relatório). Vilão nunca entra na luz: para na borda.
- Bolha: a bolha da criança que acerta o vilão o deixa `Stunned`. Veja como `BubbleProjectile` acha os bichos e acrescente o menor gancho que sirva (por exemplo, uma interface `IBubbleTarget` no próprio arquivo dele). Uma barrigada (`ActionMove` "pound") a menos de 2.5 m também atordoa por 2 s.
- Movimento simples, sem navegação: anda reto para o alvo e não desce nem sobe degrau maior que 0.6 m (use um raio para baixo à frente; sem chão, para). Não cai em buraco.
- Aviso para a criança: ao ver, um "!" amarelo aparece sobre a cabeça por 0.6 s antes de começar a correr (tempo de reação), com `Cue.Hazard` se existir, senão outro som de aviso de `Cue`.
- `VillainLook.Build(parent, look)`: de 10 a 18 peças `Art.Part`, sem colisor, olhos que brilham (cor clara), reconhecível de longe e com cara de malvado de desenho animado, não de terror.

### `Thief` (`thief`)
Encapuzado pequeno que pega uma peça e foge. Argumentos: `steal` (`gear` padrão), `camp` (ponto `x,z` relativo para onde ele leva), `speed` (3.5).
- Parado ao lado da peça que guarda (ele a carrega na cabeça, visível). Quando a criança chega a 6 m, foge para `camp` em linha reta, parando 2 s a cada 8 m (para dar chance). Bolha ou barrigada perto o atordoa por 4 s: ele larga a peça, que vira `Collected { Kind = steal, Amount = 1 }` quando a criança encosta nela.
- Se chega a `camp`, senta e espera lá; a peça continua na cabeça dele e pode ser recuperada do mesmo jeito. `Answers("collect:<steal>")` é verdadeiro enquanto a peça não foi recuperada. `public bool Recovered`.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Villains/VillainsPlayTests.cs` (`TestKit.Game`, `TestKit.Floor`, `TestKit.At`, `FakePlayer`):
1. `chaser`: criança a 20 m, fica `Idle`; a 6 m vira `Chase` depois do aviso e se aproxima.
2. Pega: criança parada a 3 m, em até 3 s há um `PlayerCaught`, `Respawns` subiu 1 e as porcas caíram em 3 (com 5 no começo) ou zeraram (com 2).
3. Bolha: chamar o gancho de bolha deixa `Stunned`; em 4.5 s volta a se mexer. Enquanto `Stunned`, não pega.
4. Barrigada: `ActionMove` "pound" a 2 m atordoa; a 5 m não.
5. Luz segura: com um `campfire` aceso e a criança dentro da luz, o vilão não entra em `Chase`; se já perseguia, para na borda.
6. `leash`: a criança foge para além de `leash` e o vilão entra em `Return` e volta para casa.
7. `patrol` percorre os pontos de `path` em ordem.
8. `thief`: foge quando a criança chega; atordoado larga a peça; encostar nela publica `Collected` uma vez e `Recovered` vira verdadeiro.
9. Nenhuma peça de vilão tem colisor.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
