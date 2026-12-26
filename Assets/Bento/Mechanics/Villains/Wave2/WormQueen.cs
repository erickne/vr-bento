using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_worm": rainha minhoca do deserto. Some na areia: só um montinho anda até a criança (a bolha não alcança).
    /// Debaixo dela, a areia treme num anel (aviso) e a minhoca sai de boca aberta; depois fica para fora, cansada.
    /// Fase 2: sai duas vezes seguidas antes de cansar. Fase 3: anda mais rápido e cospe areia quando está fora.
    /// </summary>
    public sealed class WormQueen : Boss
    {
        public const float DigMps = 3.4f;
        public const float UnderM = 1f;
        public const float WarnS = 1f;
        public const float BurstS = 0.7f;
        public const float BurstCatchM = 1.6f;
        public const float OutS = 3f;
        public const float RestS = 1f;

        private enum Mode { Dig, Warn, Burst, Out }
        private Mode _mode;
        private float _clock;
        private int _bursts;
        private GameObject _mound, _mark;

        public bool Hidden => _mode == Mode.Dig || _mode == Mode.Warn;
        public bool Out => _mode == Mode.Out;
        public override bool Weak => Out;
        protected override bool BubbleReach => !Hidden;

        protected override string Look => "sandworm";
        protected override Color Tint => new Color(0.8f, 0.55f, 0.35f);
        protected override string Voice => "wormqueen";
        protected override float DefaultScale => 1.7f;

        protected override void Configure(MoveKit kit, Params args)
        {
            kit.ShotRange = 14f;
            _mound = BaddieLook.BuildMound(transform);
            Hide(true);
            _clock = RestS;
        }

        /// <summary>Mostra o corpo (e some o monte) ou volta a esconder: a entrada do chefão (cartão 113) mostra a minhoca inteira.</summary>
        public void Reveal(bool on) => Hide(!on);

        private void Hide(bool hidden)
        {
            Model.gameObject.SetActive(!hidden);
            if (_mound != null) _mound.SetActive(hidden);
        }

        protected override void Think(float dt)
        {
            if (!Hidden) Animate(dt);
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Dig:
                    Hide(true);
                    if (!Sees()) { GoHome(dt); break; }
                    if (PlayerDistance > UnderM) { Walk(ToPlayer, DigMps * Pace.Speed * (Phase >= 3 ? 1.3f : 1f), dt); break; }
                    if (_clock > 0f || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, transform.position, BurstCatchM * 2f);
                    Game.Audio.Play(Cue.Rumble, transform.position);
                    break;
                case Mode.Warn:
                    if (_mound != null) _mound.transform.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(Time.time * 30f));
                    if (_clock > 0f) break;
                    _mode = Mode.Burst; _clock = BurstS; Alert = false; Hide(false);
                    Game.Audio.Play(Cue.Whoosh, transform.position);
                    Fx.Shock(transform, transform.position, new Color(0.85f, 0.65f, 0.4f, 0.85f), BurstCatchM);   // saiu do chão: onda de terra
                    if (MoveMath.Planar(Player.Body.position - transform.position).magnitude < BurstCatchM) Catch();
                    break;
                case Mode.Burst:
                    var k = 1f - Mathf.Clamp01(_clock / BurstS);
                    Pose.localPosition = Vector3.up * (Mathf.Sin(k * Mathf.PI * 0.5f) * 0.5f - 0.5f) * HeightM * 0.4f;
                    if (_clock > 0f) break;
                    if (_mark != null) Destroy(_mark);
                    Pose.localPosition = Vector3.zero;
                    if (++_bursts < (Phase >= 2 ? 2 : 1)) { _mode = Mode.Dig; _clock = 0.3f; break; }
                    _bursts = 0;
                    _mode = Mode.Out; _clock = OutS * Pace.Weak;
                    Game.Audio.Play(Cue.VillainDizzy, transform.position);
                    if (Phase >= 3) Moves.Fire(transform.position + Vector3.up * HeightM, Player.Body.position, "mud", false);
                    break;
                case Mode.Out:
                    Pose.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 3f) * 12f);
                    if (_clock > 0f) break;
                    Pose.localRotation = Quaternion.identity;
                    _mode = Mode.Dig; _clock = RestS * Pace.Rest;
                    break;
            }
        }

        protected override void Woke() { if (_mode == Mode.Out) { Pose.localRotation = Quaternion.identity; _mode = Mode.Dig; _clock = RestS; } }
        protected override void Cleanup() { if (_mark != null) Destroy(_mark); }
    }
}
