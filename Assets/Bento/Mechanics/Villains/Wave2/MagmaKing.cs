using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_magma": rei da lava (vulcão; arena com floor=lava, cujo chão afunda a cada fase). Mergulha na lava e some;
    /// borbulha (aviso, alvo) perto da criança e sobe ali, cospe bolas de fogo (2, 3, 4 por fase) e esfria: com a casca
    /// cinza, pisão e bolha contam. Quente, tudo quica nele.
    /// </summary>
    public sealed class MagmaKing : Boss
    {
        public const float SunkM = 2.5f;
        public const float SunkS = 1.6f;
        public const float RiseS = 1f;
        public const float ShotGapS = 0.7f;
        public const float CoolS = 3.2f;
        public const float NearM = 3.5f;          // sobe a esta distância da criança
        public const float LeashM = 7f;           // nunca longe de casa (o meio da arena)

        private enum Mode { Sunk, Rise, Spit, Cool }
        private Mode _mode;
        private float _clock;
        private int _shots;
        private Transform _crust;
        private GameObject _mark;

        public bool Hidden => _mode == Mode.Sunk;
        public bool Cooled => _mode == Mode.Cool;
        public override bool Weak => Cooled;
        protected override bool BubbleReach => !Hidden;

        protected override string Look => "magma";
        protected override Color Tint => new Color(1f, 0.35f, 0.08f);
        protected override string Voice => "magmaking";
        protected override float DefaultScale => 2.4f;
        protected override float SightHeight => 12f;   // enxerga de dentro da lava

        protected override void Configure(MoveKit kit, Params args)
        {
            _crust = Body.Get("Crust");
            kit.ShotRange = 16f;
            _clock = SunkS;
            Sink();
        }

        private void Sink()
        {
            _mode = Mode.Sunk; _clock = SunkS * Pace.Rest;
            if (_crust != null) _crust.gameObject.SetActive(false);
            transform.position = new Vector3(transform.position.x, Home.y - SunkM * Scale, transform.position.z);
        }

        protected override void Think(float dt)
        {
            Animate(dt);
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Sunk:
                    if (_clock > 0f || !Sees()) break;
                    var spot = Player.Body.position - ToPlayer * NearM;
                    var off = MoveMath.Planar(spot - Home);
                    if (off.magnitude > LeashM) spot = Home + off.normalized * LeashM;
                    transform.position = new Vector3(spot.x, Home.y - SunkM * Scale, spot.z);
                    _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, new Vector3(spot.x, Home.y, spot.z), 2.5f);
                    _mode = Mode.Rise; _clock = RiseS * Pace.Warn; Alert = true;
                    Game.Audio.Play(Cue.Bloop, transform.position);
                    Game.Audio.Play(Cue.Rumble, transform.position);
                    break;
                case Mode.Rise:
                    var k = 1f - Mathf.Clamp01(_clock / (RiseS * Pace.Warn));
                    transform.position = new Vector3(transform.position.x, Home.y - SunkM * Scale * (1f - k), transform.position.z);
                    if (Touching(1.2f) && k > 0.5f) Catch();
                    if (_clock > 0f) break;
                    if (_mark != null) Destroy(_mark);
                    _mode = Mode.Spit; _clock = ShotGapS; _shots = 0; Alert = false;
                    break;
                case Mode.Spit:
                    Face(ToPlayer, dt);
                    if (_clock > 0f) break;
                    _clock = ShotGapS;
                    Moves.Fire(transform.position + Vector3.up * HeightM, Player.Body.position + Random.insideUnitSphere * 0.5f, "fire", false);
                    Game.Audio.Play(Cue.Crackle, transform.position);
                    if (++_shots < Phase + 1) break;
                    _mode = Mode.Cool; _clock = CoolS * Pace.Weak;
                    if (_crust != null) _crust.gameObject.SetActive(true);
                    Game.Audio.Play(Cue.Hiss, transform.position);
                    break;
                case Mode.Cool:
                    if (Touching()) Catch();
                    if (_clock <= 0f) Sink();
                    break;
            }
        }

        protected override void Woke() { if (_mode == Mode.Cool) Sink(); }
        protected override void Cleanup() { if (_mark != null) Destroy(_mark); }
    }
}
