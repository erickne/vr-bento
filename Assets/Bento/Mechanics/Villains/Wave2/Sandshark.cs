using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "sandshark": tubarão da areia. Só a barbatana aparece, nadando na areia até a criança; embaixo dela, a areia treme
    /// num anel (aviso) e ele pula para fora de boca aberta. Depois fica deitado na areia, tonto.
    /// Vence: sair do anel; pisão ou bolha quando ele está para fora.
    /// </summary>
    public sealed class Sandshark : Baddie
    {
        public const float SwimMps = 3.2f;
        public const float UnderM = 1f;            // tão perto: começa o aviso
        public const float WarnS = 0.9f;
        public const float BurstS = 0.6f;
        public const float BurstM = 1.6f;
        public const float OutS = 2.8f;
        public const float RestS = 1.5f;

        private enum Mode { Fin, Warn, Burst, Out }
        private Mode _mode;
        private float _clock;
        private Transform _fin, _body;
        private GameObject _mark;

        public bool FinOnly => _mode == Mode.Fin || _mode == Mode.Warn;
        public bool Exposed => _mode == Mode.Out;

        protected override string Type => "sandshark";
        protected override float DefaultScale => 1.3f;
        protected override float DefaultSpeedMps => SwimMps;
        protected override float DefaultSightM => 12f;
        protected override bool StompWorks => Exposed;
        protected override bool BubbleReach => !FinOnly;
        protected override bool HasWindow => true;   // a seta amarela mostra quando a janela abre

        protected override void Setup(Params args)
        {
            _fin = Body.Get("Fin");
            _body = Body.Get("Body");
            _clock = RestS;
        }

        private void Show(bool body)
        {
            _fin.gameObject.SetActive(!body);
            _body.gameObject.SetActive(body);
        }

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Fin:
                    Show(false);
                    var engaged = Sees();
                    _fin.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 5f) * 8f);
                    if (!engaged) { GoHome(dt); break; }
                    if (PlayerDistance > UnderM) { Walk(ToPlayer, Speed, dt); break; }
                    if (_clock > 0f || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    _mark = BaddieLook.BuildTargetMark(Game.LevelRoot, transform.position, 2f);
                    Game.Audio.Play(Cue.Rumble, transform.position);
                    break;
                case Mode.Warn:
                    _fin.localPosition = new Vector3(Mathf.Sin(Time.time * 40f) * 0.05f, 0f, 0f);
                    if (_clock > 0f) break;
                    _mode = Mode.Burst; _clock = BurstS; Alert = false; Show(true);
                    Game.Audio.Play(Cue.Whoosh, transform.position);
                    break;
                case Mode.Burst:
                    var k = 1f - Mathf.Clamp01(_clock / BurstS);
                    _body.localPosition = Vector3.up * (Mathf.Sin(k * Mathf.PI) * BurstM);
                    _body.localRotation = Quaternion.Euler(-60f + 60f * k, 0f, 0f);
                    if (Touching(1.3f)) Catch();
                    if (_clock > 0f) break;
                    ClearMark();
                    _body.localPosition = Vector3.zero;
                    _body.localRotation = Quaternion.Euler(0f, 0f, 70f);
                    _mode = Mode.Out; _clock = OutS * Pace.Weak;
                    Game.Audio.Play(Cue.VillainLand, transform.position);
                    break;
                case Mode.Out:
                    if (_clock > 0f) break;
                    _body.localRotation = Quaternion.identity;
                    _mode = Mode.Fin; _clock = RestS * Pace.Rest;
                    break;
            }
        }

        private void ClearMark()
        {
            if (_mark != null) Destroy(_mark);
            _mark = null;
        }

        protected override void Hurt() => ClearMark();
        protected override void Woke() { _body.localRotation = Quaternion.identity; _body.localPosition = Vector3.zero; _mode = Mode.Fin; _clock = RestS; }
        protected override void Cleanup() => ClearMark();
    }
}
