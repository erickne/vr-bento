using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "gull": gaivota ladra. Circula alto, grita e dá um rasante na criança: rouba uma porca (se tiver) e foge com ela no
    /// bico para longe. Vence: bolha nela — a porca cai de volta para a criança; quando desce, também o pisão.
    /// </summary>
    public sealed class ThiefGull : Flyer
    {
        public const string LootKind = "nut";
        public const float CircleM = 4.5f;
        public const float SwoopMps = 7f;
        public const float FleeM = 12f;
        public const float WarnS = 0.8f;
        public const float RestS = 3f;

        private enum Mode { Circle, Warn, Swoop, Flee }
        private Mode _mode;
        private float _clock, _angle;
        private Vector3 _away;
        private Transform _loot;

        /// <summary>Está com uma porca roubada no bico.</summary>
        public bool Carrying { get; private set; }
        public bool Swooping => _mode == Mode.Swoop;

        protected override string Type => "gull";
        protected override BaddieSize Size => BaddieSize.Small;
        protected override float DefaultScale => 1.4f;
        protected override float DefaultSpeedMps => 3f;
        protected override float FlyHeightM => 4.5f;

        protected override void Begin(Params args) { _loot = Body.Get("Loot"); _clock = RestS * 0.5f; }

        protected override void Think(float dt)
        {
            _clock -= dt;
            switch (_mode)
            {
                case Mode.Circle:
                    Flap(2.5f, 30f);
                    var center = Carrying ? _away : (Sees() ? Player.Body.position : Home);
                    _angle += Speed / CircleM * dt;
                    FlyTo(Above(center + new Vector3(Mathf.Sin(_angle), 0f, Mathf.Cos(_angle)) * CircleM, FlyHeightM), Speed * 1.5f, dt);
                    Face(new Vector3(Mathf.Cos(_angle), 0f, -Mathf.Sin(_angle)), dt);
                    if (Carrying || _clock > 0f || !Sees() || Fair.PlayerSafe) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    Game.Audio.Play(Cue.VillainScreech, transform.position);
                    break;
                case Mode.Warn:
                    Flap(6f, 40f);
                    Face(ToPlayer, dt, 10f);
                    if (_clock <= 0f) { _mode = Mode.Swoop; Alert = false; _clock = 3f; }
                    break;
                case Mode.Swoop:
                    Flap(1.5f, 15f);
                    FlyTo(Player.Center, SwoopMps * Pace.Speed, dt);
                    Face(ToPlayer, dt);
                    if (Touching(1.1f)) Steal();
                    else if (_clock <= 0f) { _mode = Mode.Circle; _clock = RestS; }
                    break;
                case Mode.Flee:
                    Flap(5f, 40f);
                    FlyTo(Above(_away, FlyHeightM), SwoopMps * 0.8f, dt);
                    Face(_away - transform.position, dt);
                    if (MoveMath.Planar(_away - transform.position).magnitude < 1f) { _mode = Mode.Circle; _clock = RestS; }
                    break;
            }
        }

        private void Steal()
        {
            _away = Home + MoveMath.Planar(transform.position - Player.Body.position).normalized * FleeM;
            if (Fair.PlayerSafe || Player.Frozen) { _mode = Mode.Circle; _clock = RestS; return; }
            if (Game.Inventory.Get(LootKind) > 0)
            {
                Game.Inventory.Spend(LootKind, 1);
                Carrying = true;
                if (_loot != null) _loot.gameObject.SetActive(true);
                Game.Audio.Play(Cue.Collect, transform.position);
            }
            else Shove(MoveMath.Planar(Player.Body.position - transform.position), 4f, 2f);
            _mode = Mode.Flee;
        }

        // Golpe: solta a porca e ela volta para a criança.
        private void GiveBack()
        {
            if (!Carrying) return;
            Carrying = false;
            if (_loot != null) _loot.gameObject.SetActive(false);
            Game.Inventory.Add(LootKind, 1);
            Game.Audio.Play(Cue.Collect, transform.position);
        }

        protected override void Hurt() { GiveBack(); _mode = Mode.Circle; _clock = RestS; Alert = false; }

        // Ímã: puxa a porca do bico (sem tirar vida). Sem porca, só um tranco.
        protected override bool Strip()
        {
            if (!Carrying) return false;
            GiveBack();
            _mode = Mode.Circle; _clock = RestS; Alert = false;
            return true;
        }
        protected override void Beaten() { GiveBack(); Capture(); }
    }
}
