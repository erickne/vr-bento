using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "mimic": parece uma porca dourada girando no chão. Quando a criança chega bem perto, vira um baú de dentes com
    /// perninhas, pula e corre atrás por um tempo; depois senta cansado de tampa aberta e, longe da criança, se disfarça
    /// de novo. Vence: desconfiar da porca que não brilha igual; bolha ou pisão (melhor quando cansado).
    /// </summary>
    public sealed class Mimic : Baddie
    {
        public const float WakeM = 2.2f;
        public const float ChaseS = 4f;
        public const float TiredS = 2.5f;
        public const float HideM = 8f;           // longe assim, volta a se disfarçar

        private enum Mode { Disguised, Chase, Tired }
        private Mode _mode;
        private float _clock;
        private Transform _disguise, _real, _lid;

        public bool Disguised => _mode == Mode.Disguised;
        public bool Chasing => _mode == Mode.Chase;

        protected override string Type => "mimic";
        protected override float DefaultSpeedMps => 3.6f;

        protected override void Setup(Params args)
        {
            _disguise = Body.Get("Disguise");
            _real = Body.Get("Real");
            _lid = Body.Get("Lid");
        }

        private void Show(bool real)
        {
            _disguise.gameObject.SetActive(!real);
            _real.gameObject.SetActive(real);
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Disguised:
                    Show(false);
                    _disguise.localRotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
                    _disguise.localPosition = new Vector3(0f, 0.6f + Mathf.Sin(Time.time * 2f) * 0.08f, 0f);
                    if (PlayerDistance < WakeM && !Fair.PlayerSafe) Wake();
                    break;
                case Mode.Chase:
                    _lid.localRotation = Quaternion.Euler(-Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 40f, 0f, 0f);
                    Pose.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.15f;
                    Walk(ToPlayer, Speed, dt);
                    if (Touching()) Catch();
                    if (_clock <= 0f) { _mode = Mode.Tired; _clock = TiredS * Pace.Weak; Pose.localPosition = Vector3.zero; }
                    break;
                case Mode.Tired:
                    _lid.localRotation = Quaternion.Euler(-50f, 0f, 0f);
                    if (_clock > 0f) break;
                    _lid.localRotation = Quaternion.identity;
                    if (PlayerDistance > HideM) _mode = Mode.Disguised;
                    else { _mode = Mode.Chase; _clock = ChaseS; }
                    break;
            }
        }

        private void Wake()
        {
            Show(true);
            _mode = Mode.Chase;
            _clock = ChaseS;
            Alert = true;
            Game.Audio.Play(Cue.VillainCharge, transform.position);
            Invoke(nameof(Calm), 0.6f);
        }

        private void Calm() => Alert = false;

        protected override void Hurt() { if (_mode == Mode.Disguised) Show(true); _mode = Mode.Tired; _clock = TiredS; }
    }
}
