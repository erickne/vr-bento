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
        // Cartão 67: sons dos desafios de travessia.
        public const string Creak = "creak";         // madeira rangendo (ponte, tábua que vai cair)
        public const string Tick = "tick";           // tique de aviso (some, esquenta, fecha)
        public const string Tweet = "tweet";         // passarinho
        public const string Sizzle = "sizzle";       // chão quente chiando
        public const string Chime = "chime";         // brilho mágico (aparece, revela)
        // Vilões (cartão 61): avisos e ataques.
        public const string VillainCharge = "villain_charge";
        public const string VillainLand = "villain_land";
        public const string VillainDash = "villain_dash";
        public const string VillainShoot = "villain_shoot";
        public const string ShotSplat = "shot_splat";
        public const string VillainDizzy = "villain_dizzy";
        public const string ShellBlock = "shell_block";
        public const string MoleDig = "mole_dig";
        // Vozes dos vilões (cartão 61): voice_<tipo>_<idle|warn|hit|defeat|step>, sintetizadas em CueLibrary.Voice.
        public const string VoiceChaserIdle = "voice_chaser_idle";
        public const string VoiceChaserWarn = "voice_chaser_warn";
        public const string VoiceChaserHit = "voice_chaser_hit";
        public const string VoiceChaserDefeat = "voice_chaser_defeat";
        public const string VoiceHopperIdle = "voice_hopper_idle";
        public const string VoiceHopperWarn = "voice_hopper_warn";
        public const string VoiceHopperHit = "voice_hopper_hit";
        public const string VoiceHopperDefeat = "voice_hopper_defeat";
        public const string VoiceChargerIdle = "voice_charger_idle";
        public const string VoiceChargerWarn = "voice_charger_warn";
        public const string VoiceChargerHit = "voice_charger_hit";
        public const string VoiceChargerDefeat = "voice_charger_defeat";
        public const string VoiceCannonIdle = "voice_cannon_idle";
        public const string VoiceCannonWarn = "voice_cannon_warn";
        public const string VoiceCannonHit = "voice_cannon_hit";
        public const string VoiceCannonDefeat = "voice_cannon_defeat";
        public const string VoiceMonkeyIdle = "voice_monkey_idle";
        public const string VoiceMonkeyWarn = "voice_monkey_warn";
        public const string VoiceMonkeyHit = "voice_monkey_hit";
        public const string VoiceMonkeyDefeat = "voice_monkey_defeat";
        public const string VoiceBomberIdle = "voice_bomber_idle";
        public const string VoiceBomberWarn = "voice_bomber_warn";
        public const string VoiceBomberHit = "voice_bomber_hit";
        public const string VoiceBomberDefeat = "voice_bomber_defeat";
        public const string VoiceCrabIdle = "voice_crab_idle";
        public const string VoiceCrabWarn = "voice_crab_warn";
        public const string VoiceCrabHit = "voice_crab_hit";
        public const string VoiceCrabDefeat = "voice_crab_defeat";
        public const string VoiceMoleIdle = "voice_mole_idle";
        public const string VoiceMoleWarn = "voice_mole_warn";
        public const string VoiceMoleHit = "voice_mole_hit";
        public const string VoiceMoleDefeat = "voice_mole_defeat";
        public const string VoiceGhostIdle = "voice_ghost_idle";
        public const string VoiceGhostWarn = "voice_ghost_warn";
        public const string VoiceGhostHit = "voice_ghost_hit";
        public const string VoiceGhostDefeat = "voice_ghost_defeat";
        public const string VoiceTwinsIdle = "voice_twins_idle";
        public const string VoiceTwinsWarn = "voice_twins_warn";
        public const string VoiceTwinsHit = "voice_twins_hit";
        public const string VoiceTwinsDefeat = "voice_twins_defeat";
        public const string VoiceRollerIdle = "voice_roller_idle";
        public const string VoiceRollerWarn = "voice_roller_warn";
        public const string VoiceRollerHit = "voice_roller_hit";
        public const string VoiceRollerDefeat = "voice_roller_defeat";
        public const string VoiceSnowmanIdle = "voice_snowman_idle";
        public const string VoiceSnowmanWarn = "voice_snowman_warn";
        public const string VoiceSnowmanHit = "voice_snowman_hit";
        public const string VoiceSnowmanDefeat = "voice_snowman_defeat";
        public const string VoiceGiantIdle = "voice_giant_idle";
        public const string VoiceGiantWarn = "voice_giant_warn";
        public const string VoiceGiantHit = "voice_giant_hit";
        public const string VoiceGiantDefeat = "voice_giant_defeat";
        public const string VoiceGiantStep = "voice_giant_step";
        public const string VoiceBoulderIdle = "voice_boulder_idle";
        public const string VoiceBoulderWarn = "voice_boulder_warn";
        public const string VoiceBoulderHit = "voice_boulder_hit";
        public const string VoiceBoulderDefeat = "voice_boulder_defeat";
        public const string VoiceBoulderStep = "voice_boulder_step";
        public const string VoiceTowerIdle = "voice_tower_idle";
        public const string VoiceTowerWarn = "voice_tower_warn";
        public const string VoiceTowerHit = "voice_tower_hit";
        public const string VoiceTowerDefeat = "voice_tower_defeat";
        public const string VoiceTowerStep = "voice_tower_step";
        public const string VoiceBossIdle = "voice_boss_idle";
        public const string VoiceBossWarn = "voice_boss_warn";
        public const string VoiceBossHit = "voice_boss_hit";
        public const string VoiceBossDefeat = "voice_boss_defeat";
        public const string VoiceBossStep = "voice_boss_step";
        public const string VoiceFrogkingIdle = "voice_frogking_idle";
        public const string VoiceFrogkingWarn = "voice_frogking_warn";
        public const string VoiceFrogkingHit = "voice_frogking_hit";
        public const string VoiceFrogkingDefeat = "voice_frogking_defeat";
        public const string VoiceFrogkingStep = "voice_frogking_step";
        public const string VoiceBullkingIdle = "voice_bullking_idle";
        public const string VoiceBullkingWarn = "voice_bullking_warn";
        public const string VoiceBullkingHit = "voice_bullking_hit";
        public const string VoiceBullkingDefeat = "voice_bullking_defeat";
        public const string VoiceBullkingStep = "voice_bullking_step";
        public const string VoiceFlowerqueenIdle = "voice_flowerqueen_idle";
        public const string VoiceFlowerqueenWarn = "voice_flowerqueen_warn";
        public const string VoiceFlowerqueenHit = "voice_flowerqueen_hit";
        public const string VoiceFlowerqueenDefeat = "voice_flowerqueen_defeat";
        public const string VoiceFlowerqueenStep = "voice_flowerqueen_step";
        public const string VoiceArmadillokingIdle = "voice_armadilloking_idle";
        public const string VoiceArmadillokingWarn = "voice_armadilloking_warn";
        public const string VoiceArmadillokingHit = "voice_armadilloking_hit";
        public const string VoiceArmadillokingDefeat = "voice_armadilloking_defeat";
        public const string VoiceArmadillokingStep = "voice_armadilloking_step";
        public const string VoiceBirdqueenIdle = "voice_birdqueen_idle";
        public const string VoiceBirdqueenWarn = "voice_birdqueen_warn";
        public const string VoiceBirdqueenHit = "voice_birdqueen_hit";
        public const string VoiceBirdqueenDefeat = "voice_birdqueen_defeat";
        public const string VoiceBirdqueenStep = "voice_birdqueen_step";
        // Itens do cinto (cartão 62): cada arma de brinquedo tem o seu.
        public const string ItemSwitch = "item_switch";
        public const string JetpackPuff = "jetpack_puff";
        public const string IceShot = "ice_shot";
        public const string MagnetPull = "magnet_pull";
        public const string BoomerangThrow = "boomerang_throw";
        public const string PaintShot = "paint_shot";
        public const string PaintSplat = "paint_splat";
        public const string BlowerGust = "blower_gust";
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
