# Cartão 61: muitos tipos de inimigos, que saltam, atiram e dão corridas

Pedido do dono: "E adicione muito tipos diferentes de inimigos. E faça eles darem saltos e super saltos. E atirarem também. Podem dar sprints tb."

Leia antes: `CLAUDE.md` (regra 4: vilões de desenho animado, sem sangue e sem morte; bichos nunca se machucam; ser pego chama o caminho de dano/respawn que já existe), tudo em `Mechanics/Villains/` (`Villain.cs`, `Thief.cs`, `VillainLook.cs`, `VillainMechanics.cs`), `Mechanics/Night/`, `Mechanics/Rival/`, `Mechanics/Capture/` (como a bolha prende um vilão: `IBubbleTarget`, `OnBubbleHit`), como o pisão derrota um vilão (procure "stomp"), os corações e a dificuldade (`Core/Play/`), `Core/Audio/IAudio.cs`, os testes de `Villains`, `docs/level-design.md` e `docs/guia-de-criacao.md`.

Hoje existem três registros: `chaser`, `patrol` e `thief`. A criança derrota um vilão pisando na cabeça ou prendendo na bolha (ele encolhe e vai para a mochila). Isso continua valendo para todos os novos, salvo onde o cartão disser.

## Movimentos novos para a base (todo vilão pode usar, por argumento)
- **Salto**: pula obstáculos baixos e buracos curtos para seguir a criança, com agachada de aviso antes.
- **Super salto**: de tempos em tempos agacha por mais tempo (aviso claro: treme, brilha, som subindo), salta alto e cai num ponto marcado por uma sombra/alvo no chão que a criança vê e de onde pode sair. Ao cair dá um tranco que empurra, e fica tonto por um instante (janela para pisar ou prender).
- **Corrida (sprint)**: aviso (raspa o pé, fumaça), dispara em linha reta por um trecho curto mais rápido que a criança, e cansa depois (para e ofega; outra janela). Em linha reta: quem desvia para o lado escapa.
- **Tiro**: lança um projétil lento, grande e de cor forte (bola de lama, noz, bolha de gosma), com aviso antes (levanta o braço, pisca). O projétil descreve um arco ou vai reto, some ao bater em parede, e pode ser desviado, pulado ou estourado pela bolha da criança. Acertou: o caminho de dano que já existe. Cadência baixa.
Cada movimento é uma peça pequena e testável (lógica pura onde der, em EditMode), ligada por `Params` (`jump=1;superjump=1;sprint=1;shoot=mud;...`), com números no topo da classe. Os vilões antigos continuam iguais se os argumentos não forem dados.

## Pelo menos 10 tipos novos, registrados pelo nome
Cada um com silhueta e cor próprias que se leem de longe (feitos com `Art`, no estilo dos atuais), jeito próprio de andar, aviso antes de cada ataque e um jeito claro de ser vencido. Sugestões (troque as que não renderem):
1. **Saltador**: sapo-robô que anda aos pulos e usa o super salto.
2. **Corredor**: javali de lata que usa a corrida em linha reta e bate na parede (fica tonto).
3. **Atirador**: planta-canhão parada que atira em arco; pisar fecha a flor.
4. **Arremessador**: macaco que joga cocos de cima de uma plataforma e foge quando a criança chega.
5. **Bombardeiro**: pássaro ou drone que voa em círculo e solta bolas com sombra de alvo; só a bolha alcança.
6. **Escudeiro**: caranguejo com casco que a bolha não pega de frente; só por trás ou pisando.
7. **Toupeira**: some no chão, aparece perto da criança com aviso de terra mexendo, some de novo.
8. **Fantasma de lençol** (bioma da noite/caverna): só anda quando a criança não está olhando para ele; para quando ela olha.
9. **Gêmeos**: dois pequenos que se dividem quando o grande é pisado.
10. **Rolador**: tatu que vira bola e rola atrás da criança, ricocheteando nas paredes.
11. **Gelado**: boneco de neve que atira bolas de neve que deixam a criança lenta por um instante em vez de tirar coração.
12. **Chefão de bioma** (um, parametrizável por tema): grande, três pisões para vencer, alterna super salto, corrida e tiro em fases, com janela de fraqueza clara depois de cada ataque.
Variações por bioma via cor/tema onde fizer sentido, sem duplicar classe.

## Regras
- Dificuldade: no fácil os vilões são mais lentos, avisam por mais tempo e atiram menos; leia a dificuldade do jeito que o jogo já lê.
- Um vilão nunca entra nem atira dentro de uma zona segura (ponto de volta/checkpoint) e nunca mata de surpresa logo depois de um respawn: respeite a invencibilidade que já existir ou acrescente 2 s.
- Quantos projéteis vivos por vilão e por fase têm teto (constante), para não pesar no iPad.
- Tudo dentro de `Mechanics/Villains/` (subpastas se quiser), mais sons novos em `Cue` e eventos novos em `GameEvents.cs` (permitidos aqui) e os ganchos de teste de alcance se algum vilão bloquear passagem. Não mexa em `Mechanics/Biomes/`, `Mechanics/Basics/`, `Mechanics/Adventure/`, `Mechanics/Structures/`, entrada (toque/joystick), motor do personagem nem HUD: outros dois agentes estão nesses arquivos. Não mexa nas fases: outro cartão vai colocar os vilões novos nelas.
- Documente cada registro (nome, argumentos, como vencer, em que tipo de trecho usar) em `docs/guia-de-criacao.md` e `docs/level-design.md`.

## Como terminar
- Testes: EditMode para a lógica de cada movimento; PlayMode por tipo (anda, avisa, ataca, é vencido por pisão e por bolha quando vale, respeita a dificuldade). `tools/check.sh` com `CHECK OK`; `tools/test.sh` com `TEST OK` (hoje 231 de lógica e 348 de jogo). Nenhum teste existente apagado ou afrouxado.
- Imagens: um teste PlayMode temporário que monta cada tipo num chão de teste e grava imagens paradas e no meio do ataque (veja como `Tests/PlayMode/App/AppSmokePlayTests.cs` grava `.ppm`); olhe cada uma com olho crítico (lê de longe? parece vilão de desenho e não assusta demais uma criança de 6 anos?) e refaça o que estiver fraco. Monte `docs/img/inimigos/sheet-inimigos.jpg` (com `magick montage -font "/System/Library/Fonts/Supplemental/Arial Bold.ttf"`), faça commit dela e apague o teste temporário.
- Commit final: `feat(viloes): saltos, super saltos, corrida, tiro e tipos novos`. Sem push.

Relatório curto: lista dos registros novos com argumentos e como vencer, o que viu nas imagens, últimas linhas dos testes, o que ficou de fora.
