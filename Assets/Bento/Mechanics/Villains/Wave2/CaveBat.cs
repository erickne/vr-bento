using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "bat": morcego pendurado de cabeça para baixo no teto (da caverna, ou a 4 m se não houver teto). Quando a criança
    /// passa embaixo, se mexe e chia; cai e persegue em zigue-zague por um tempo, depois volta ao teto.
    /// Vence: passar correndo, bolha, ou pisão quando ele voa baixo.
    /// </summary>
    public sealed class CaveBat : Flyer
    {
        public const float NoCeilingM = 4f;
        public const float MaxCeilingM = 10f;
        public const float TriggerM = 3f;
        public const float WarnS = 0.6f;
        public const float ChaseS = 3.5f;
        public const float ChaseHeightM = 1.1f;
        public const float ZigHz = 1.5f;
        public const float RestS = 2f;

        private enum Mode { Hang, Warn, Chase, Back }
        private Mode _mode;
        private float _clock;
        private Vector3 _roost;

        public bool Hanging => _mode == Mode.Hang;
        public bool Chasing => _mode == Mode.Chase;

        protected override string Type => "bat";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultScale => 1.2f;
        protected override float DefaultSpeedMps => 3.4f;
        protected override float FlyHeightM => NoCeilingM;

        protected override void Begin(Params args)
        {
            var from = Home + Vector3.up * 1.5f;
            _roost = Physics.Raycast(from, Vector3.up, out var hit, MaxCeilingM, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.point
                : Home + Vector3.up * NoCeilingM;
            transform.position = _roost;
            Hang(true);
        }

        private void Hang(bool on)
        {
            Pose.localRotation = on ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
            Pose.localPosition = Vector3.zero;
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Hang:
                    Flap(0.2f, 3f);
                    var under = MoveMath.Planar(Player.Body.position - transform.position).magnitude < TriggerM && Player.Body.position.y < transform.position.y;
                    if (_clock > 0f || !under || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    Game.Audio.Play(Cue.VillainScreech, transform.position, 0.7f);
                    break;
                case Mode.Warn:
                    Pose.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 30f) * 15f, 180f);
                    if (_clock > 0f) break;
                    Hang(false); _mode = Mode.Chase; _clock = ChaseS; Alert = false;
                    break;
                case Mode.Chase:
                    Flap(7f, 45f);
                    var side = Vector3.Cross(Vector3.up, ToPlayer) * Mathf.Sin(Time.time * ZigHz * Mathf.PI * 2f) * 1.2f;
                    FlyTo(Above(Player.Body.position + side, ChaseHeightM), Speed, dt);
                    Face(ToPlayer, dt);
                    if (Touching()) Catch();
                    if (_clock <= 0f) _mode = Mode.Back;
                    break;
                case Mode.Back:
                    Flap(5f, 40f);
                    FlyTo(_roost, Speed, dt);
                    if ((transform.position - _roost).sqrMagnitude < 0.04f) { Hang(true); _mode = Mode.Hang; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        protected override void Hurt() { Hang(false); _mode = Mode.Back; Alert = false; }
    }
}
