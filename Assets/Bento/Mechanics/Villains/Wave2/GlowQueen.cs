using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_glow": rainha vaga-lume da caverna escura. Apaga a luz e voa no escuro (só os olhos aparecem; a bolha não
    /// a acha). De repente acende forte (aviso) e dá um rasante na criança; depois do rasante fica tonta com a própria
    /// luz, baixinho e piscando: a janela. Fase 2: solta faíscas no escuro. Fase 3: dois rasantes seguidos.
    /// </summary>
    public sealed class GlowQueen : Boss
    {
        public const float FlyM = 3f;
        public const float DarkS = 3f;
        public const float FlashS = 1f;
        public const float SwoopMps = 7f;
        public const float SwoopS = 1.6f;
        public const float DazedS = 3f;
        public const float DazedM = 0.8f;

        private enum Mode { Dark, Flash, Swoop, Dazed }
        private Mode _mode;
        private float _clock, _angle, _spark;
        private int _swoops;
        private Transform _glow;

        public bool Lit => _glow != null && _glow.gameObject.activeSelf;
        public bool Dazed => _mode == Mode.Dazed;
        public override bool Weak => Dazed;
        protected override bool BubbleReach => Lit;

        protected override string Look => "firefly";
        protected override Color Tint => new Color(0.3f, 0.25f, 0.45f);
        protected override string Voice => "glowqueen";
        protected override float DefaultScale => 2f;
        protected override float SightHeight => FlyM + 4f;

        protected override void Configure(MoveKit kit, Params args)
        {
            _glow = Body.Get("Glow");
            kit.ShotRange = 14f;
            transform.position = Home + Vector3.up * FlyM;
            Dark();
        }

        private void Dark() { _mode = Mode.Dark; _clock = DarkS * Pace.Rest; _glow.gameObject.SetActive(false); }

        private float Ground(Vector3 at) => VillainMotion.TryGround(at, at.y, 0.3f, 30f, Player?.Body, out var y) ? y : Home.y;

        protected override void Think(float dt)
        {
            Animate(dt);
            _clock -= dt;
            var engaged = Sees();
            switch (_mode)
            {
                case Mode.Dark:
                    _angle += 1.2f * dt;
                    var c = (engaged ? Player.Body.position : Home) + new Vector3(Mathf.Sin(_angle), 0f, Mathf.Cos(_angle)) * 4f;
                    c.y = Ground(c) + FlyM;
                    transform.position = Vector3.MoveTowards(transform.position, c, Speed * 2f * dt);
                    if (Phase >= 2 && engaged && (_spark -= dt) <= 0f) { _spark = 2f; Moves.Fire(transform.position, Player.Body.position, "spark", false); }
                    if (_clock > 0f || !engaged || Fair.PlayerSafe) break;
                    _mode = Mode.Flash; _clock = FlashS * Pace.Warn; Alert = true;
                    _glow.gameObject.SetActive(true);
                    Game.Audio.Play(Cue.PowerUp, transform.position, 0.6f);
                    break;
                case Mode.Flash:
                    Face(ToPlayer, dt, 10f);
                    _glow.localScale = Vector3.one * (1f + 0.3f * Mathf.Abs(Mathf.Sin(Time.time * 15f)));
                    if (_clock > 0f) break;
                    _glow.localScale = Vector3.one;
                    _mode = Mode.Swoop; _clock = SwoopS; Alert = false;
                    Game.Audio.Play(Cue.Whoosh, transform.position);
                    break;
                case Mode.Swoop:
                    transform.position = Vector3.MoveTowards(transform.position, Player.Body.position + Vector3.up * 0.5f, SwoopMps * Pace.Speed * dt);
                    Face(ToPlayer, dt);
                    if (Touching(1.2f)) Catch();
                    if (_clock > 0f) break;
                    if (++_swoops < (Phase >= 3 ? 2 : 1)) { _mode = Mode.Flash; _clock = FlashS * 0.6f; Alert = true; break; }
                    _swoops = 0;
                    _mode = Mode.Dazed; _clock = DazedS * Pace.Weak;
                    Game.Audio.Play(Cue.VillainDizzy, transform.position);
                    break;
                case Mode.Dazed:
                    var low = transform.position; low.y = Ground(low) + DazedM;
                    transform.position = Vector3.MoveTowards(transform.position, low, 3f * dt);
                    _glow.gameObject.SetActive(Mathf.Repeat(Time.time * 3f, 1f) > 0.3f);
                    if (_clock <= 0f) Dark();
                    break;
            }
        }

        protected override void Woke() => Dark();
    }
}
