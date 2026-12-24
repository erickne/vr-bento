using UnityEngine;

namespace Bento.Core
{
    /// <summary>Nomes dos sons. Um som novo ganha uma constante aqui.</summary>
    public static class Cue
    {
        public const string Jump = "jump";
        public const string DoubleJump = "double_jump";
        public const string Land = "land";
        public const string Step = "step";
        public const string Collect = "collect";
        public const string CollectBig = "collect_big";
        public const string Spring = "spring";
        public const string BubbleShot = "bubble_shot";
        public const string BubbleCatch = "bubble_catch";
        public const string BubblePop = "bubble_pop";
        public const string Deliver = "deliver";
        public const string PowerUp = "power_up";
        public const string Checkpoint = "checkpoint";
        public const string Respawn = "respawn";
        public const string MissionStep = "mission_step";
        public const string MissionDone = "mission_done";
        public const string LevelDone = "level_done";
        public const string UiTap = "ui_tap";
        // Combinações e dancinhas (cartão 65).
        public const string Dive = "dive";
        public const string Spin = "spin";
        public const string Slide = "slide";
        public const string WallJump = "wall_jump";
        /// <summary>Barrigada forte (depois do pulo duplo).</summary>
        public const string Slam = "slam";
        public const string Dance1 = "dance_1";
        public const string Dance2 = "dance_2";
        public const string Dance3 = "dance_3";
        public const string Dance4 = "dance_4";

        /// <summary>O som da dancinha 1 a 4.</summary>
        public static string DanceOf(int index) => index == 2 ? Dance2 : index == 3 ? Dance3 : index == 4 ? Dance4 : Dance1;
    }

    public interface IAudio
    {
        /// <summary>Toca um som curto. Com posição, o som vem daquele ponto; sem, vem "da cabeça".</summary>
        void Play(string cue, Vector3? at = null, float volume = 1f);
    }

    /// <summary>Som nenhum, para testes.</summary>
    public sealed class NullAudio : IAudio
    {
        public void Play(string cue, Vector3? at = null, float volume = 1f) { }
    }
}
