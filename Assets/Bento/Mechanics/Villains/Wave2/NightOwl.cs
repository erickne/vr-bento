using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "owl": coruja num poleiro. Com luz, dorme (olhos fechados): dá para passar de mansinho. No escuro (fase escura,
    /// caverna ou dark=1) os olhos acendem, ela pia e plana até a criança e volta ao poleiro. Vence: bolha, ou pisão
    /// quando ela desce baixo.
    /// </summary>
    public sealed class NightOwl : Flyer
    {
        public const float PerchM = 2.6f;
        public const float DarkAmbient = 0.45f;   // abaixo deste brilho do ambiente é "escuro"
        public const float SwoopMps = 5f;
        public const float SwoopS = 2.5f;
        public const float WarnS = 0.8f;
        public const float RestS = 2.5f;

        private enum Mode { Perch, Warn, Swoop, Back }
        private Mode _mode;
        private float _clock;
        private bool _forceDark;
        private Transform _glow;

        /// <summary>Acordada (está escuro).</summary>
        public bool Awake => _forceDark || RenderSettings.ambientLight.grayscale < DarkAmbient;
        public bool Swooping => _mode == Mode.Swoop;

        protected override string Type => "owl";
        protected override float DefaultScale => 1.3f;
        protected override float DefaultSpeedMps => SwoopMps;
        protected override float FlyHeightM => PerchM;

        protected override void Begin(Params args)
        {
            _forceDark = args.GetBool("dark", false);
            _glow = Body.Get("Glow");
            // Poleiro de madeira (fica fora do Model: não encolhe na captura do bicho).
            Art.Part(PrimitiveType.Cylinder, Visual, new Vector3(0f, -PerchM * 0.5f, 0f), new Vector3(0.18f, PerchM * 0.5f, 0.18f), new Color(0.5f, 0.35f, 0.2f));
            _clock = RestS;
        }

        protected override void Think(float dt)
        {
            var awake = Awake;
            if (_glow != null && _glow.gameObject.activeSelf != awake) _glow.gameObject.SetActive(awake);
            Body.SetAsleep(!awake);   // dormindo calmo, não tonto
            _clock -= dt;
            var perch = Home + Vector3.up * PerchM;
            switch (_mode)
            {
                case Mode.Perch:
                    Flap(0.3f, 3f);
                    FlyTo(perch, Speed, dt);
                    Pose.localRotation = Quaternion.Euler(0f, 0f, awake ? 0f : Mathf.Sin(Time.time) * 6f);
                    if (!awake || _clock > 0f || !Sees() || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    Game.Audio.Play(Cue.VillainHoot, transform.position);
                    break;
                case Mode.Warn:
                    Face(ToPlayer, dt, 10f);
                    Flap(6f, 40f);
                    if (_clock <= 0f) { _mode = Mode.Swoop; _clock = SwoopS; Alert = false; }
                    break;
                case Mode.Swoop:
                    Flap(2f, 25f);
                    FlyTo(Player.Body.position + Vector3.up * 0.6f, Speed, dt);
                    Face(ToPlayer, dt);
                    if (Touching()) Catch();
                    if (_clock <= 0f || !Sees()) _mode = Mode.Back;
                    break;
                case Mode.Back:
                    Flap(4f, 35f);
                    FlyTo(perch, Speed * 0.7f, dt);
                    Face(perch - transform.position, dt);
                    if ((transform.position - perch).sqrMagnitude < 0.04f) { _mode = Mode.Perch; _clock = RestS * Pace.Rest; }
                    break;
            }
        }

        protected override void Hurt() { _mode = Mode.Back; Alert = false; }
    }
}
