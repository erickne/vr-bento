# VR Bento

Jogo VR casual para criança, em celular dentro de óculos tipo Cardboard (Android e iOS).
A cabeça é rastreada pelo sensor do celular e o andar vem de um joystick Bluetooth.

**História:** a nave do robô Bipe caiu. **Fase 1, Floresta:** cinco animais escondidos chamam com som 3D; cada um
entrega uma peça do motor, que a criança precisa pegar.

As falas do Bipe são geradas por `tools/voices.sh` (macOS).

## Rodar

Requisitos: Unity 6000.0.58f2 ou mais novo, com Android Build Support e iOS Build Support;
Git no PATH; Xcode para iOS.

1. Abra a pasta no Unity Hub.
2. Menu **VrBento > Configurar projeto** (cria a cena, ativa o Cardboard e ajusta o build)
   e reinicie o editor.
3. Para testar no editor, dê Play: WASD anda, Q/E gira, botão direito do mouse olha.
4. Troque a plataforma em **File > Build Profiles** (Android ou iOS) e use **VrBento > Build Android (APK)** ou **Build iOS (projeto Xcode)**.

Pela linha de comando:

```bash
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod VrBento.EditorTools.BuildCommands.Android -logFile -
```

```bash
Unity -batchmode -quit -projectPath . -buildTarget iOS -executeMethod VrBento.EditorTools.BuildCommands.IOS -logFile -
```

Depois de abrir o projeto pela primeira vez, faça commit dos arquivos `.meta` e `ProjectSettings/`.

## Controles

| Ação | Joystick | Editor |
|---|---|---|
| Andar (na direção do olhar) | direcional esquerdo ou D-pad | WASD |
| Girar 30° | direcional direito ou L1/R1 | Q / E |
| Correr (segurar) | gatilho direito, A/✕ ou clique no analógico esquerdo | Shift |
| Usar a ferramenta da mão (sininho, rede) | X/▢ ou gatilho esquerdo | F |
| Trocar de ferramenta | Y/△ | T |

## Ferramentas e desafios

A criança tem mãos na visão. A direita segura a ferramenta do mundo; a lanterna e a bússola
funcionam sozinhas enquanto seguradas, e o sininho se toca com o botão de usar.

| Mundo | Desafio | Ferramentas |
|---|---|---|
| Floresta | aprender a ouvir | nenhuma |
| Caverna | escuro: só se vê de perto | lanterna alarga a vista |
| Lago | bichos quietos | sininho faz todos responderem por 5 s |
| Montanha | nevasca: radar some, névoa fecha | bússola aponta o alvo mais próximo |
| Lua | escuro e quieto | lanterna + sininho |
| Planeta Vermelho | tempestade e quieto | bússola + sininho |
| Planeta dos Doces | tudo junto | as quatro |

A **rede** lança uma bolha que leva uma borboleta fujona (sem violência: ela sai voando feliz). Ela aparece nos mundos com borboletas.

## Missões e checkpoints

Em cada mundo, antes dos bichos chamarem, há uma missão com mecânica própria. Cada peça entregue
planta uma bandeirinha e grava o checkpoint (mundo, peças e posição): ao reabrir o jogo, a criança
volta à última bandeirinha, no mesmo mundo, com os bichos já entregues fora do mapa.

| Mundo | Missão |
|---|---|
| Floresta | achar 3 frutas |
| Caverna | acender 3 cristais apontando a lanterna por 2 s |
| Lago | repetir uma melodia de 3 notas pisando nas bolinhas (X toca de novo), depois pegar 4 borboletas com a rede |
| Montanha | pegar 3 borboletas com a rede, com o frio subindo longe das fogueiras, que estalam |
| Lua | acender 5 cristais |
| Planeta Vermelho | pegar 4 borboletas com a rede, com o calor subindo longe dos oásis, que pingam |
| Planeta dos Doces | repetir uma melodia de 4 notas, depois pegar 5 borboletas |

Se o frio ou o calor encher, o Bipe leva a criança ao último abrigo; ninguém perde.

A história inteira, com as falas, está em `docs/historia.md`; o texto das falas (legenda e voz)
fica em `Assets/VrBento/Resources/Story/lines.txt`.

No tablet (que não cabe no óculos) a tela é inteira e o analógico direito move a câmera, sem giro em passos.

No iOS o joystick precisa ser compatível com o sistema (MFi, Xbox ou PlayStation).

## Cuidado com a criança

Os fabricantes de óculos VR costumam indicar uso a partir de 12 ou 13 anos. Para uma criança de 6,
use sessões curtas (10 minutos), com um adulto por perto, em lugar sem obstáculos, e pare ao
primeiro sinal de enjoo ou cansaço nos olhos. O jogo anda devagar, gira em passos e escurece
as bordas ao andar.

## Estrutura

- `Assets/VrBento/Scripts/Core`: movimento, progresso e a classe base `Phase`.
- `Assets/VrBento/Scripts/Phases`: uma temática por arquivo. Fase nova = subclasse de `Phase`
  registrada em `GameBootstrap`.
- Cenário e sons são gerados por código, sem assets de terceiros.

## Próximo passo: multiplayer na rede de casa

PC (mouse e teclado) como *host*, celular VR como cliente, com Unity Netcode for GameObjects.
O projeto já ajuda: cada fase é montada a partir de uma semente e o progresso é uma lista de ids.
