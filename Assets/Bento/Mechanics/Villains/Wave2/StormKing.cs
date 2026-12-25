using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_storm": rei nuvem (nuvens; arena com wind=1). Sopra a criança para a beira por um tempo e depois marca raios
    /// no chão (1, 2 ou 3 alvos conforme a fase) que caem um segundo depois. Sem fôlego, desce baixinho e murcho: a
    /// janela de pisão e bolha.
    /// </summary>
    public sealed class StormKing : Boss
    {
        public const float FlyM = 4f;
        public const float BlowS = 2.2f;
        public const float PushMps = 3.5f;
        public const float PushEveryS = 0.3f;
        public const float ZapWarnS = 1.2f;
        public const float ZapRadiusM = 1.3f;
        public const float BreathS = 3.2f;
        public const float BreathM = 1.1f;
        public const float RestS = 1.5f;

        private enum Mode { Drift, Blow, Zap, Breath }
        private Mode _mode;
        private float _clock, _push;
        private readonly System.Collections.Generic.List<GameObject> _marks = new System.Collections.Generic.List<GameObject>();

        public bool Blowing => _mode == Mode.Blow;
        public bool OutOfBreath => _mode == Mode.Breath;
        public int Marks => _marks.Count;
        public override bool Weak => OutOfBreath;

        protected override string Look => "stormcloud";
        protected override Color Tint => new Color(0.45f, 0.45f, 0.6f);
        protected override string Voice => "stormking";
        protected override float DefaultScale => 2.4f;
        protected override float SightHeight => FlyM + 4f;

        protected override void Configure(MoveKit kit, Params args)
        {
            transform.position = Home + Vector3.up * FlyM;
            _clock = RestS;
        }

        private float Ground(Vector3 at) => VillainMotion.TryGround(at, at.y, 0.3f, 30f, Player?.Body, out var y) ? y : Home.y;

        protected override void Think(float dt)
        {
            Animate(dt);
            _clock -= dt;
            var engaged = Sees();
            switch (_mode)
            {
                case Mode.Drift:
                    var c = engaged ? Player.Body.position - ToPlayer * 4f : Home;
                    c.y = Ground(c) + FlyM;
                    FlyToward(c, Speed * dt);
                    if (engaged) Face(ToPlayer, dt);
                    if (_clock > 0f || !engaged || Fair.PlayerSafe) break;
                    _mode = Mode.Blow; _clock = BlowS; Game.Audio.Play(Cue.VillainBlow, transform.position);
                    break;
                case Mode.Blow:
                    Face(ToPlayer, dt);
                    Pose.localScale = new Vector3(1.1f, 0.9f, 1.2f);
                    if ((_push -= dt) <= 0f && !Fair.PlayerSafe && !Player.Frozen)
                    {
                        _push = PushEveryS;
                        var d = ToPlayer;
                        Player.Launch(new Vector3(d.x * PushMps, Mathf.Max(Player.Velocity.y, 0.8f), d.z * PushMps));
                    }
                    if (_clock > 0f) break;
                    Pose.localScale = Vector3.one;
                    _mode = Mode.Zap; _clock = ZapWarnS * Pace.Warn; Alert = true;
                    for (var i = 0; i < Phase; i++)
                    {
                        var at = Player.Body.position + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 2.5f);
                        at.y = Ground(at);
                        _marks.Add(BaddieLook.BuildTargetMark(Game.LevelRoot, at, ZapRadiusM * 2f));
                    }
                    Game.Audio.Play(Cue.Rumble, transform.position);
                    break;
                case Mode.Zap:
                    if (_clock > 0f) break;
                    Alert = false;
                    foreach (var m in _marks)
                    {
                        if (m == null) continue;
                        Game.Audio.Play(Cue.Zap, m.transform.position);
                        Fx.Shock(transform, m.transform.position, new Color(1f, 0.95f, 0.45f, 0.9f), ZapRadiusM, 0.4f);   // raio caiu ali
                        if (MoveMath.Planar(Player.Body.position - m.transform.position).magnitude < ZapRadiusM) Catch();
                    }
                    ClearMarks();
                    _mode = Mode.Breath; _clock = BreathS * Pace.Weak;
                    break;
                case Mode.Breath:
                    var low = transform.position; low.y = Ground(low) + BreathM;
                    FlyToward(low, 3f * dt);
                    Pose.localScale = new Vector3(0.9f, 0.75f, 0.9f);
                    if (_clock > 0f) break;
                    Pose.localScale = Vector3.one;
                    _mode = Mode.Drift; _clock = RestS * Pace.Rest;
                    break;
            }
        }

        private void ClearMarks()
        {
            foreach (var m in _marks) if (m != null) Destroy(m);
            _marks.Clear();
        }

        protected override void Woke() { _mode = Mode.Drift; _clock = RestS; Pose.localScale = Vector3.one; }
        protected override void Cleanup() => ClearMarks();
    }
}
