using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "stormcloud": nuvenzinha brava que flutua em cima da criança. Ronca e marca o chão; um segundo depois cai um
    /// raiozinho ali. Gasta, desce baixinho sem força por um tempo. Vence: sair do alvo; bolha, ou pisão quando desce.
    /// </summary>
    public sealed class Stormcloud : Flyer
    {
        public const float FloatM = 3.5f;
        public const float WarnS = 1f;
        public const float ZapRadiusM = 1.1f;
        public const float ZapShowS = 0.3f;
        public const float DrainedS = 2.6f;
        public const float DrainedM = 1.2f;
        public const float RestS = 2f;

        private enum Mode { Drift, Warn, Zap, Drained }
        private Mode _mode;
        private float _clock;
        private Vector3 _spot;
        private GameObject _mark;
        private Transform _bolt;

        public bool Drained => _mode == Mode.Drained;
        public bool Zapping => _mode == Mode.Zap;

        protected override string Type => "stormcloud";
        protected override float DefaultScale => 1.3f;
        protected override float DefaultSpeedMps => 2f;
        protected override float FlyHeightM => FloatM;

        protected override void Begin(Params args)
        {
            _bolt = Body.Get("Bolt");
            _clock = RestS;
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            var puff = 1f + Mathf.Sin(Time.time * 2f) * 0.04f;
            Pose.localScale = new Vector3(puff, 1f / puff, puff);
            switch (_mode)
            {
                case Mode.Drift:
                    var engaged = Sees();
                    FlyTo(Above(engaged ? Player.Body.position : Home, FloatM), Speed, dt);
                    if (!engaged || _clock > 0f || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    _spot = Above(Player.Body.position, 0f);
                    _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, _spot, ZapRadiusM * 2f);
                    Game.Audio.Play(Cue.Rumble, transform.position, 0.6f);
                    break;
                case Mode.Warn:
                    FlyTo(_spot + Vector3.up * FloatM, Speed, dt);
                    if (_clock > 0f) break;
                    _mode = Mode.Zap; _clock = ZapShowS; Alert = false;
                    Game.Audio.Play(Cue.Zap, _spot);
                    if (_bolt != null) _bolt.localScale = new Vector3(1.5f, (transform.position.y - _spot.y) / 0.6f, 1.5f);
                    if (MoveMath.Planar(Player.Body.position - _spot).magnitude < ZapRadiusM && Player.Body.position.y < _spot.y + 1.5f) Catch();
                    break;
                case Mode.Zap:
                    if (_clock > 0f) break;
                    if (_bolt != null) _bolt.localScale = Vector3.one;
                    ClearMark();
                    _mode = Mode.Drained; _clock = DrainedS * Pace.Weak;
                    break;
                case Mode.Drained:
                    FlyTo(Above(transform.position, DrainedM), 2f, dt);
                    if (_clock <= 0f) { _mode = Mode.Drift; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        private void ClearMark()
        {
            if (_mark != null) Destroy(_mark);
            _mark = null;
        }

        protected override void Hurt() { ClearMark(); Alert = false; if (_bolt != null) _bolt.localScale = Vector3.one; _mode = Mode.Drift; _clock = RestS; }
        protected override void Cleanup() => ClearMark();
    }
}
