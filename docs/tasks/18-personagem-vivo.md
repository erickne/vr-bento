# Cartão 18: personagem com braços, pernas e animação

Área de teste: `Avatar`. Arquivo seu: `Core/Player/PlayerAvatar.cs` (reescrever por dentro, sem mudar o que é público) e os testes. Namespace `Bento.Core`.

## Objetivo
O boneco hoje é uma cápsula com cabeça que desliza. Ele precisa andar de verdade: pernas e braços que balançam, corpo que inclina ao correr, pose de pulo, piscar de olhos. Tudo por código com `Art.Part`, sem assets e sem `Animator`.

## O que fazer
- Manter exatamente os membros públicos atuais (`Create(Transform body)`, `SetVisible`, `OnJump`, `OnLand`) e o esticão e achatão que já existem. Leia `Core/Player/PlayerMotor.cs` para ver como o avatar é usado, sem editar esse arquivo.
- Novo boneco, 1,2 m, pés em y = 0, olhando para +Z: tronco (cápsula azul), mochila laranja, capacete branco com visor escuro e dois olhos claros dentro do visor, antena pequena, dois braços e duas pernas. Cada braço e cada perna é um pivô (`GameObject` vazio no ombro ou no quadril) com a peça pendurada, para girar pelo pivô. Mãos e botas mais claras.
- O avatar descobre o movimento sozinho, medindo a própria posição no mundo a cada quadro (velocidade horizontal e vertical por diferença), para não depender do motor:
  - Parado: respiração leve (tronco sobe e desce 0.01 m, 0.4 Hz), braços soltos.
  - Andando: pernas e braços balançam em oposição, amplitude proporcional à velocidade (até 35 graus a 3 m/s, até 55 graus correndo a 6 m/s ou mais), frequência proporcional à velocidade (uns 2 passos por metro... use `fase += velocidade * 2.2 * dt`). Tronco inclina para a frente até 10 graus correndo.
  - No ar subindo: braços para cima (140 graus), pernas juntas levemente dobradas. No ar caindo: braços abertos para os lados, pernas abertas 20 graus.
  - Transições suaves (`Mathf.LerpAngle` com taxa 14 por segundo), nunca estalos.
  - Piscar: os olhos achatam em y por 0.1 s a cada 3 a 5 s (intervalo com `System.Random` de seed fixa).
- Para os testes: `public float SwingDegrees` (amplitude atual do balanço), `public bool Airborne`, `public float LeanDegrees`, `public int Blinks`.
- Detecção de ar: velocidade vertical acima de 0.5 m/s em módulo por mais de 0.08 s, ou entre `OnJump` e `OnLand`.

## Testes obrigatórios
PlayMode `Tests/PlayMode/Avatar/AvatarPlayTests.cs` (crie um `GameObject` corpo, `PlayerAvatar.Create`, mova o corpo à mão a cada quadro):
1. Parado por 0.5 s: `SwingDegrees` menor que 2.
2. Movendo a 3 m/s por 0.6 s: `SwingDegrees` entre 20 e 40; a 7 m/s: maior que 45 e `LeanDegrees` maior que 5.
3. Parar depois de andar: em 0.5 s `SwingDegrees` volta a menos de 5.
4. `OnJump` liga `Airborne`; `OnLand` desliga.
5. Subindo a 4 m/s sem chamar `OnJump`: `Airborne` fica verdadeiro em até 0.2 s.
6. Em 6 s parado, `Blinks` é pelo menos 1.
7. `SetVisible(false)` desativa o objeto; os testes antigos do personagem (cartão 01) continuam passando.

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
