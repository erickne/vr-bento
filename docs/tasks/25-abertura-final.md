# Cartão 25: abertura e final da historinha

Área de teste: `StoryCard`. Arquivo seu: `Core/Menu/StoryCard.cs` (novo). Namespace `Bento.Core`. Não mexa em `App/`: quem chama é o orquestrador.

## Objetivo
A historinha não tem começo nem fim. A criança (6 anos, não lê) precisa entender sem texto: a nave do Bipe caiu e quatro peças se espalharam por quatro mundos; no fim, a nave consertada decola. São duas cenas curtas desenhadas em tela cheia com formas simples da interface, sem assets. Leia `Core/Menu/WorldMap.cs` (modelo de tela e de animação), `Core/Hud/UiKit.cs` e `Core/Hud/Icons.cs` (ícones que existem: use `circle`, `ring`, `star`, `gear`, `nut` e os que achar lá).

## O que criar
### `Core/Menu/StoryCard.cs` (`MonoBehaviour`)
- `public static StoryCard Create(Transform parent)`: canvas ScreenSpaceOverlay acima de tudo (ordem maior que a do `WorldMap` e a do título), escondido.
- `public void PlayIntro(Action done)` e `public void PlayEnding(Action done)`. Cada uma mostra a tela, roda a animação e chama `done` uma única vez ao terminar ou quando a criança toca na tela depois de 1 s (pular). `public bool Playing`. `public string Scene` ("intro", "ending" ou ""). `public float Elapsed`.
- Usa `Time.unscaledDeltaTime` em `Update`; nada de corrotina obrigatória.
- Foguete montado com formas: corpo branco arredondado, bico vermelho, duas aletas vermelhas, janela azul redonda. Um único método monta o foguete para as duas cenas.
- Abertura, cerca de 9 s: céu azul-escuro com estrelas; o foguete entra voando do canto superior esquerdo soltando fumaça (círculos cinza que somem); treme; cai até o chão verde na parte de baixo; ao bater, a tela dá um clarão branco curto e quatro engrenagens amarelas saem voando em arco para quatro direções, cada uma parando sobre um círculo de cor diferente (verde, roxo, azul, branco: os quatro mundos); o foguete fica inclinado e uma carinha redonda azul (o Bipe: círculo azul-claro com dois olhos) aparece ao lado piscando; por fim uma seta amarela grande pisca apontando para o círculo verde.
- Final, cerca de 8 s: o foguete em pé no chão; as quatro engrenagens voltam uma a uma dos quatro círculos e encaixam nele (a cada encaixe, um brilho de estrela); fogo laranja e amarelo sai de baixo; o foguete treme e sobe saindo pelo topo; chuva de estrelas coloridas; a carinha do Bipe acena no meio da tela.
- Sons: aceite um `IAudio` opcional em `Create(Transform parent, IAudio audio = null)` e toque `Cue.Spring` na batida ou na decolagem e `Cue.LevelDone` no fim, se houver áudio.

## Testes obrigatórios
PlayMode `Tests/PlayMode/StoryCard/StoryCardPlayTests.cs`:
1. `Create` começa sem tocar (`Playing` falso, canvas desligado).
2. `PlayIntro`: `Playing` verdadeiro, `Scene` "intro"; avançando o tempo (pode expor `public void Advance(float seconds)` que o `Update` também usa) até 12 s, `done` foi chamado exatamente uma vez e `Playing` ficou falso.
3. `PlayEnding`: o mesmo, com `Scene` "ending".
4. Pular: `public void Skip()` antes de 1 s não faz nada; depois de 1 s chama `done` uma vez e para.
5. Chamar `PlayIntro` enquanto outra cena toca termina a anterior sem chamar o `done` dela duas vezes.
6. Durante a abertura existem na tela pelo menos quatro engrenagens depois de 6 s (conte os objetos com nome começando por "Gear").

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
