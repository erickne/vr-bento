# Cartão 36: som ambiente por mundo e música mais baixa quando o Bipe fala

Leia `CLAUDE.md`, `Core/Audio/SynthAudio.cs`, `Synth.cs`, `Music.cs`, `IAudio.cs`.

## Arquivos (só estes)

- `Assets/Bento/Core/Audio/Ambience.cs` (novo) e `SynthAudio.cs` (acréscimos; não mude assinaturas existentes).
- `Assets/Bento/Tests/PlayMode/Audio/AmbiencePlayTests.cs` e, se precisar, `Tests/EditMode/Audio/AmbienceTests.cs`.

## O que faz

- `Ambience.Clip(string theme)`: gera por código (com `Synth`, sem arquivo) um laço de 8 s, sem estalo na emenda, para cada tema: `forest` (vento leve e passarinhos: pios curtos em alturas variadas), `cave` (gotas com eco e um grave contínuo bem baixo), `lake` (ondas: ruído filtrado que sobe e desce devagar), `mountain` (vento mais forte com assobio), `night` (grilos e coruja de vez em quando), qualquer outro: `forest`. Cache estático por tema. Volume de pico 0,25.
- `SynthAudio.SetAmbience(string theme)`: toca o laço do tema numa fonte própria, trocando com 1 s de transição; `null` ou vazio para. `SynthAudio.AmbienceVolume` (0 a 1, padrão 0,5) multiplicado por `SfxVolume`. `string CurrentAmbience`.
- `SynthAudio.Duck` (`bool`): quando verdadeiro, a música e o ambiente descem para 35% do volume em 0,25 s; quando falso, voltam em 0,6 s. `float DuckLevel` (1 normal, 0,35 abaixado) para teste. O volume que o jogador escolheu em `MusicVolume` não muda: o abaixamento é um multiplicador à parte.

## Testes

Cada tema devolve um clipe de 8 s, diferente dos outros e igual ao pedir de novo (cache); primeira e última amostra perto de zero (sem estalo); `SetAmbience("cave")` muda `CurrentAmbience`; `Duck = true` leva `DuckLevel` a 0,35 em menos de 0,5 s e `false` devolve a 1 em menos de 1 s; `MusicVolume` lido de volta não muda com o `Duck`.
