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
        public static void Battle(this IAudio audio, bool on)
        {
            if (audio is SynthAudio synth) synth.SetBattleMusic(on ? Music.Generated(Music.Boss) : null);
        }
    }
}
