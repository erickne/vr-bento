using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "stack": torre de três robôs empilhados. Anda devagar; perto da criança balança (aviso) e tomba para a frente
    /// como uma árvore: quem estiver na linha da queda volta ao começo. Deitada, fica tonta e depois se levanta.
    /// Cada golpe derruba o de cima: a torre fica mais baixa e o tombo mais curto. Vence: sair da linha; bolha ou pisão.
    /// </summary>
    public sealed class StackTower : Baddie
    {
        public const float PieceM = 0.75f;
        public const float WarnS = 1.1f;
        public const float FallS = 0.45f;
        public const float DownS = 2.4f;
        public const float UpS = 0.6f;
        public const float RestS = 1.5f;
        public const float LaneHalfM = 0.7f;

        private enum Mode { Walk, Warn, Fall, Down, Up }
        private Mode _mode;
        private float _clock;
        private Vector3 _dir;
        private Transform[] _pieces;

        public int Pieces { get; private set; } = 3;
        public bool Toppled => _mode == Mode.Down;
        public bool Falling => _mode == Mode.Fall;

        protected override string Type => "stack";
        protected override float DefaultSpeedMps => 1.4f;
        protected override float StompTopM => Toppled ? PieceM * Scale : Pieces * PieceM * Scale;
        private float Length => Pieces * PieceM * Scale;

        protected override void Setup(Params args)
        {
            _pieces = new[] { Body.Get("Low"), Body.Get("Mid"), Body.Get("Top") };
            _clock = RestS;
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Walk:
                    if (!Sees()) { GoHome(dt); break; }
                    Face(ToPlayer, dt);
                    if (PlayerDistance > Length * 0.8f) { Walk(ToPlayer, Speed, dt); Pose.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 6f) * 3f); break; }
                    if (Touching()) Catch();
                    if (_clock > 0f || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true; _dir = ToPlayer;
                    Game.Audio.Play(Cue.Rumble, transform.position, 0.6f);
                    break;
                case Mode.Warn:
                    Face(_dir, dt, 15f);
                    Pose.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 18f) * 6f, 0f, 0f);
                    if (_clock > 0f) break;
                    _mode = Mode.Fall; _clock = FallS; Alert = false;
                    break;
                case Mode.Fall:
                    Pose.localRotation = Quaternion.Euler(90f * (1f - Mathf.Clamp01(_clock / FallS)), 0f, 0f);
                    if (_clock > 0f) break;
                    Game.Audio.Play(Cue.VillainLand, transform.position);
                    var to = MoveMath.Planar(Player.Body.position - transform.position);
                    var along = Vector3.Dot(to, _dir);
                    var off = (to - _dir * along).magnitude;
                    if (along > 0f && along < Length + 0.4f && off < LaneHalfM * Scale && Player.Body.position.y - transform.position.y < 1.2f) Catch();
                    _mode = Mode.Down; _clock = DownS * Pace.Weak;
                    break;
                case Mode.Down:
                    Pose.localRotation = Quaternion.Euler(90f, 0f, Mathf.Sin(Time.time * 4f) * 3f);
                    if (_clock <= 0f) { _mode = Mode.Up; _clock = UpS; }
                    break;
                case Mode.Up:
                    Pose.localRotation = Quaternion.Euler(90f * Mathf.Clamp01(_clock / UpS), 0f, 0f);
                    if (_clock <= 0f) { _mode = Mode.Walk; _clock = RestS * Pace.Rest; Pose.localRotation = Quaternion.identity; }
                    break;
            }
        }

        // Cada golpe derruba a peça de cima.
        protected override void Hurt()
        {
            Pieces = Mathf.Clamp(Mathf.CeilToInt(3f * HitsLeft / HitsMax), 1, 3);
            for (var i = 0; i < 3; i++) if (_pieces[i] != null) _pieces[i].gameObject.SetActive(i < Pieces);
            HealthView.SetHeight(Length);
            Alert = false;
            if (_mode == Mode.Warn) { _mode = Mode.Walk; Pose.localRotation = Quaternion.identity; }
        }
    }
}
