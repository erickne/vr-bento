using UnityEngine;

namespace Bento.Core
{
    /// <summary>Atalhos de som que não mudam o contrato IAudio: com outro IAudio (testes), não fazem nada.</summary>
    public static class AudioExtensions
    {
        /// <summary>Som contínuo de um ponto do mundo enquanto "at" existir ("fire", "lavapool", "waterfall"...).</summary>
        public static void Loop(this IAudio audio, string layer, Transform at, float gain = 1f)
        {
            if (audio is SynthAudio synth) synth.AddLoop(layer, at, gain);
        }

        /// <summary>Abaixa a música e o fundo até "level" por "seconds" (narração, aviso importante).</summary>
        public static void Duck(this IAudio audio, float level, float seconds)
        {
            if (audio is SynthAudio synth) synth.DuckFor(level, seconds);
        }

        /// <summary>Liga ou desliga a música de luta do chefão; ao desligar, a música do lugar volta de onde parou.</summary>
        public static void Battle(this IAudio audio, bool on) => audio.Battle(on, Music.Boss);

        /// <summary>Música de luta da faixa track (Music.Boss ou Music.BossTrack(nome)); nome que não existe toca a de sempre.</summary>
        public static void Battle(this IAudio audio, bool on, string track)
        {
            if (!(audio is SynthAudio synth)) return;
            synth.SetBattleMusic(on ? Music.Generated(track) ?? Music.Generated(Music.Boss) : null);
        }
    }
}
