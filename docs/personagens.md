# Personagens: modelos e animação (cartão 68)

Todo personagem vivo (robô, Bipe, bichos, vilões antigos) é montado por código com formas macias e anima num
**Rig** único, em `Assets/Bento/Core/Art/Rig/`. Não há Animator nem arquivo de animação.

## Peças

- `Shapes` (`Rig/Shapes.cs`): `Ball`, `Egg` (ovo que afina em cima), `Box` (cantos redondos), `Limb` (membro
  pendurado que afina), `Spike` (chifre, orelha, espinho). As malhas são feitas uma vez e guardadas; a cor dos
  vértices escurece a barriga e, com `gloss`, faz um brilho suave em cima (o shader `LowPoly` multiplica a cor dos
  vértices pela do material). O material continua vindo de `Art.Paint`, um por cor, com instancing.

## Rig

- `Rig.Create(pai, jeito de andar, altura, perna)` cria a raiz `Squash` (pés em y = 0), que estica e amassa
  mantendo o volume. `AddJoint(RigJoint.X, pai, posição)` cria as juntas; a pose de criação é o repouso.
- Juntas (`RigJoint`): quadril, tronco, cabeça, braços, cotovelos, pernas, joelhos, pés, patas da frente, rabo
  (duas partes), orelhas, asas e antena. Quem não tem uma junta simplesmente não a cria.
- Clipes que repetem (`RigMode`): `Normal` (respirar, olhar em volta, andar e correr misturados pela velocidade),
  `Air`, `Cheer`, `Dizzy`, `Trapped`, `Flee`, `Fly`. A troca mistura em 0,18 s.
- Movimentos de uma vez (`RigShot`, `Play`): `Jump`, `Land` (amassa e volta com sobra), `Scared` (encolhe e pula
  para trás), `Attack` (recua devagar e avança de uma vez), `Look` (olha para um lado e para o outro), `Hop`, `Hit`.
- Jeitos de andar (`RigGait`): duas pernas, quatro patas em trote, pulando (coelho, sapo), rebolando (pato,
  pinguim) e flutuando (morcego, Bipe, vulto de capuz).
- O passo não patina: a fase anda com a distância percorrida, a abertura da perna vem do tamanho do passo e o
  quadril desce o quanto a perna aberta encurta, então o pé de apoio fica no chão.
- Velocidade e ar são medidos sozinhos pela posição no mundo (`DriveSpeed` manda a velocidade, se preciso).
- Olhos (`AddEye`) piscam, crescem com susto, apertam com alegria e as pupilas seguem `LookTarget`; a cabeça
  vira para o alvo até 65°. Caras (`AddFace`) mostram a peça da cara atual (`RigFace`).
- Peças moles (`AddSoft`: antena, orelha, rabo) balançam com atraso quando o corpo acelera.
- Custo: com `Viewer` (a câmera), passa de 14 m anima um quadro sim outro não, passa de 24 m um em quatro e
  passa de 40 m para.

## Quem usa

- Robô da criança: `Core/Player/PlayerAvatar.cs` continua com a sua própria animação (as poses e dancinhas do
  cartão 65 dependem dela), agora com as mesmas formas macias: tronco e capacete de cantos redondos, rosto numa
  tela (olhos de luz que piscam, bochechas, boca que sorri, abre um "ó" no ar e sorri largo dançando), luvas,
  joelhos e botas. O passo usa a mesma conta do Rig: a fase anda o que o pé de apoio varre (até 18 rad/s; acima
  disso desliza um pouco), o quadril desce com a perna aberta, o joelho dobra na perna que vai para a frente e a
  bota gira ao contrário para ficar rente ao chão. O pouso amassa com mola mantendo o volume. Peles, macacão
  inteiro e os encaixes do guarda-roupa (`HeadAnchor`, `BackAnchor`, `FeetAnchor`) ficaram nos mesmos lugares.

- Bichos: `Mechanics/Capture/CreatureLook.cs` (12 espécies e "outro"). `SetScared` (foge), `SetHappy`
  (comemora), `SetTrapped` (nada no ar dentro da bolha), `LookTarget` (o `Creature` liga quando a criança chega
  a 6 m).
- Bipe: `Mechanics/Companion/Bipe.cs`, robozinho de tela que comemora a cada passo da missão.
- Vilões antigos: `Mechanics/Villains/VillainLook.cs` (cervo vinho e creme com chifres dourados, vulto roxo,
  alienígena de três olhos, robô rival). `Warn` no aviso, `SetEyesClosed` fica tonto na bolha, `SetFleeing` no
  ladrão, `LookAt` encara a criança.

## Como o BaddieLook (cartão 61) passaria para o Rig depois

Não mexi no `BaddieLook` nem em `Types/` (são do cartão 61). Para trocar:

1. Em `BaddieLook.Build`, criar `Rig.Create(parent, jeito, HeightM, perna)` e uma junta `Hips`; montar as peças
   dentro das juntas em vez de direto no `parent`.
2. As peças com nome (`Get("Head")`, `"Arm"`, `"Wing"`, `"Shell"`) viram juntas (`RigJoint.Head`, `ArmL/ArmR`,
   `WingL/WingR`). Quem hoje gira essas peças à mão nos `Types/` passa a chamar `Rig.Play(RigShot.Attack)` no
   ataque e `Rig.SetMode(RigMode.Dizzy)` no atordoado.
3. Trocar `Art.Part` por `Shapes.*` para os cantos ficarem redondos.
4. `SetEyesClosed` passa a ser `Rig.EyesClosed` + `RigMode.Dizzy`, como no `VillainLook`.

## Fotos

`docs/img/personagens/sheet-personagens.jpg`: antes e depois de cada personagem em 3 poses (parado, andando e
pulo, susto ou atordoado). Nenhum modelo de fora foi usado: tudo é feito por código.
