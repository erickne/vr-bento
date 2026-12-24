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
        // Itens do cinto (cartão 62): cada arma de brinquedo tem o seu.
        public const string ItemSwitch = "item_switch";
        public const string JetpackPuff = "jetpack_puff";
        public const string IceShot = "ice_shot";
        public const string MagnetPull = "magnet_pull";
        public const string BoomerangThrow = "boomerang_throw";
        public const string PaintShot = "paint_shot";
        public const string PaintSplat = "paint_splat";
        public const string BlowerGust = "blower_gust";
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
