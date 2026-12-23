# Cartão 10: som

Área de teste: `Audio`. Arquivos seus: arquivos novos em `Core/Audio/`. Não edite `IAudio.cs`.

## Objetivo
Todos os sons do jogo gerados por código (sem arquivos de áudio por enquanto), agradáveis para uma criança, e uma música de fundo calma.

## O que criar

### `Core/Audio/Synth.cs` (classe estática, lógica pura)
Geradores que devolvem `float[]` a 44100 Hz, mono, já com envelope (ataque de 5 ms e soltura suave, para não estalar):
`Tone(freq, seconds, volume)` senoide; `Sweep(fromHz, toHz, seconds, volume)`; `Noise(seconds, volume, lowpass)` ruído filtrado; `Chord(float[] freqs, seconds, volume)`;
`Sequence(params float[][] parts)` que concatena; `Mix(params float[][] parts)` que soma com limite em -1..1.
Timbre macio: some à senoide 30% do segundo harmônico.

### `Core/Audio/CueLibrary.cs` (classe estática)
`public static AudioClip Get(string cue)`: cria na primeira vez (`AudioClip.Create` + `SetData`) e guarda em cache. Um som para cada constante de `Cue`:
`jump` varredura 300 para 600 Hz em 0.12 s; `double_jump` 500 para 900 em 0.12 s; `land` ruído grave de 0.08 s; `step` ruído muito curto e baixo (0.04 s);
`collect` duas notas agudas rápidas (mi e sol, oitava 6); `collect_big` arpejo de quatro notas subindo; `spring` varredura 200 para 1200 em 0.25 s;
`bubble_shot` "plop": varredura 800 para 300 em 0.1 s; `bubble_catch` três notas subindo com um "pop" de ruído; `bubble_pop` ruído curto agudo;
`deliver` acorde maior feliz de 0.5 s; `power_up` arpejo de cinco notas subindo; `checkpoint` duas notas (quinta justa); `respawn` varredura descendo suave 600 para 300 em 0.3 s (triste não, só "ops");
`mission_step` três notas; `mission_done` fanfarra de 1 s; `level_done` fanfarra de 2 s com acorde final; `ui_tap` clique de 0.03 s.
Nome desconhecido: `Debug.LogWarning` uma vez por nome e devolve o clip de `ui_tap`.
`public static IEnumerable<string> Names` devolve todas as constantes de `Cue` (use reflexão sobre os campos `const` de `Cue`).

### `Core/Audio/SynthAudio.cs` (`MonoBehaviour`, `IAudio`)
`public static SynthAudio Create(GameContext game, Transform parent)`; faz `game.Audio = this`.
- 8 `AudioSource` em rodízio (filhos próprios). `Play(cue, at, volume)`: com `at`, o som é 3D naquele ponto (`spatialBlend = 1`, `rolloffMode = Linear`, `minDistance = 2`, `maxDistance = 30`); sem `at`, é 2D.
- Varie a afinação de `step`, `collect` e `jump` em mais ou menos 6% a cada toque, para não cansar.
- `public float SfxVolume { get; set; } = 1`, `public float MusicVolume { get; set; } = 0.35`.
- `public int PlayedCount { get; }` e `public string LastCue { get; }` para os testes.

### `Core/Audio/Music.cs` (classe estática)
`public static AudioClip Calm()`: 16 compassos em loop perfeito, 90 bpm, escala pentatônica de dó maior, melodia simples e um baixo de uma nota por compasso. Gerado com `Synth`. Determinístico (use `new System.Random(7)`), sem estalo na emenda do loop.
`SynthAudio` tem `public void PlayMusic(AudioClip clip)` e `public void StopMusic()`, numa `AudioSource` própria em loop.

## Testes obrigatórios
EditMode `Tests/EditMode/Audio/AudioSynthTests.cs`:
1. `Tone(440, 0.5, 1)` tem 22050 amostras, todas entre -1 e 1, começa e termina com valor absoluto menor que 0.05.
2. `Mix` nunca passa de 1 em módulo.
3. Todo nome de `CueLibrary.Names` devolve um clip com mais de 500 amostras e menos de 3 s. São pelo menos 18 nomes.
4. `Music.Calm()` tem entre 30 e 50 s, e a primeira e a última amostras diferem em menos de 0.05.
PlayMode `Tests/PlayMode/Audio/AudioPlayTests.cs`:
1. `SynthAudio.Create` faz `game.Audio` ser ele; `Play(Cue.Jump)` aumenta `PlayedCount` e ajusta `LastCue`.
2. 20 `Play` seguidos não lançam exceção nem criam mais de 8 fontes de efeito.
3. `Play` com nome desconhecido não lança exceção (`LogAssert.Expect` para o aviso).

## Pronto quando
`tools/check.sh` e `tools/test.sh` passam, e o commit está feito.
