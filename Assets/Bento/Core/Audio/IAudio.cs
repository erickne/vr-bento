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
        // Cartão 60: sons dos elementos dos biomas e dos objetos de mexer.
        public const string Rumble = "rumble";       // aviso grave (gêiser, bola gigante, chão que cai)
        public const string Hiss = "hiss";           // vapor e vento soprando
        public const string Splash = "splash";       // água ou lama espirrando
        public const string Crack = "crack";         // gelo ou pedra rachando
        public const string Crackle = "crackle";     // fogo estalando
        public const string Whoosh = "whoosh";       // jato, rajada, chama subindo
        public const string Clank = "clank";         // alavanca, manivela, portão
        public const string Gong = "gong";           // sino e gongo
        public const string Boom = "boom";           // canhão
        public const string Bloop = "bloop";         // bolha estourando na lama ou na lava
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
