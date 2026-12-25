using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_shadow": a sombra grande das salas amarelas, a mãe da sombra tímida. Mora no escuro: flutua atrás da
    /// criança, incha (aviso) e dá um bote devagar. Luz ela não aguenta: em volta da arena há três placas de pisar, cada
    /// uma acende por uns segundos o painel do teto em cima dela. Com painéis bastantes acesos ao mesmo tempo (um na
    /// fase 1, dois na 2, três na 3) ela tapa os olhos, tonta: é a janela da bolha e do pisão. Depois sopra as luzes e
    /// volta ao escuro. Fase 3: dois botes seguidos. Quem é pego só volta ao ponto seguro.
    /// </summary>
    public sealed class ShadowKing : Boss
    {
        public const int LampCount = 3;
        public const float LampS = 9f;              // s que um painel fica aceso depois de pisado
        public const float LampBlinkS = 2.5f;       // nos últimos segundos ele pisca: vai apagar
        public const float LampRingFraction = 0.62f; // as placas ficam a esta fração do raio da arena
        public const float LampHighM = 3.9f;        // m do chão de onde a luz do painel desce
        public const float LampGlowM = 9f;          // m de alcance da luz de um painel
        public const float PlateRadiusM = 1.1f;     // pisar a esta distância do meio da placa acende
        public const float HoverM = 0.35f;
        public const float LurkS = 3.5f;            // s rondando antes de cada bote
        public const float LungeFromM = 9f;         // só arma o bote com a criança a esta distância
        public const float WarnS = 1.2f;            // s inchando antes do bote
        public const float LungeMps = 5.5f;
        public const float LungeS = 1.3f;
        public const float DazedS = 5f;
        public const float EdgeM = 1.8f;            // m de folga da parede da arena
        public const float OwnGlowM = 5.5f;         // m do brilho roxo dela mesma (para ser vista no escuro)
        private static readonly Color OwnGlow = new Color(0.55f, 0.45f, 0.95f);
        private static readonly Color PlateOff = new Color(0.55f, 0.50f, 0.30f);
        private static readonly Color PlateOn = new Color(1f, 0.92f, 0.45f);

        private enum Mode { Lurk, Warn, Lunge, Dazed }

        private sealed class Lamp
        {
            public Vector3 At;
            public MeshRenderer Plate, Panel;
            public GlowSource Glow;
            public float Left;
            public bool Shown;
        }

        private readonly List<Lamp> _lamps = new List<Lamp>();
        private GameObject _holder;
        private Transform _handL, _handR;
        private Vector3 _center, _dash;
        private float _radius = 8f;
        private Mode _mode;
        private float _clock;
        private int _lunges;

        /// <summary>Painéis acesos agora.</summary>
        public int LampsLit { get; private set; }
        /// <summary>Quantos painéis acesos ao mesmo tempo a deixam tonta nesta fase.</summary>
        public int LampsNeeded => Mathf.Clamp(Phase, 1, LampCount);
        /// <summary>Tonta com a luz, de olhos tapados: a janela.</summary>
        public bool Dazed => _mode == Mode.Dazed;
        /// <summary>Inchando antes do bote (o aviso).</summary>
        public bool Swelling => _mode == Mode.Warn;
        /// <summary>O meio de cada placa de pisar, no chão.</summary>
        public Vector3 PlateAt(int i) => _lamps[i].At;
        public override bool Weak => Dazed;

        protected override string Look => "shadowking";
        protected override Color Tint => new Color(0.50f, 0.45f, 0.88f);
        protected override string Voice => "ghost";
        protected override float DefaultScale => 1.7f;
        protected override float DefaultSpeedMps => 1.9f;

        protected override void Configure(MoveKit kit, Params args)
        {
            _handL = Body.Get("HandL");
            _handR = Body.Get("HandR");
            _center = Home;
            var forward = Vector3.forward;
            // A arena que chamou: as placas rodeiam o meio dela, longe do portão.
            Arena arena = null;
            if (transform.parent != null)
                foreach (var a in transform.parent.GetComponentsInChildren<Arena>())
                    if (arena == null || (a.transform.position - Home).sqrMagnitude < (arena.transform.position - Home).sqrMagnitude) arena = a;
            if (arena != null && (arena.transform.position - Home).magnitude <= arena.Radius)
            {
                _center = arena.transform.position;
                _radius = arena.Radius;
                forward = arena.transform.forward;
            }
            BuildLamps(forward);
            GlowSource.Add(transform, Vector3.up * 1.6f, OwnGlowM, OwnGlow, 0f);
            Lurk();
        }

        private void BuildLamps(Vector3 forward)
        {
            _holder = new GameObject("ShadowLamps");
            _holder.transform.SetParent(transform.parent, false);
            for (var i = 0; i < LampCount; i++)
            {
                // 60, 180 e 300 graus a partir do portão: uma no fundo, duas dos lados da entrada.
                var dir = Quaternion.Euler(0f, 60f + i * 360f / LampCount, 0f) * forward;
                var at = _center + dir * (_radius * LampRingFraction);
                at.y = Ground(at);
                var lamp = new Lamp { At = at };
                var root = new GameObject("Lamp" + i).transform;
                root.SetParent(_holder.transform, false);
                root.position = at;
                OcultaKit.Box(root, new Vector3(0f, 0.03f, 0f), new Vector3(2f, 0.06f, 2f), OcultaKit.Dark, false, false, 0.03f);
                lamp.Plate = OcultaKit.Box(root, new Vector3(0f, 0.07f, 0f), new Vector3(1.6f, 0.08f, 1.6f), PlateOff, false, false, 0.04f).GetComponent<MeshRenderer>();
                // O desenho na placa é um painel de teto pequeno: pisa aqui, acende lá em cima.
                OcultaKit.Box(root, new Vector3(0f, 0.12f, 0f), new Vector3(0.7f, 0.03f, 0.7f), OcultaKit.PanelOn, false, true, 0.01f);
                // Lá em cima, o mesmo painel de teto das outras salas (apagado até pisarem na placa).
                var top = OcultaKit.CeilingM;
                OcultaKit.Box(root, new Vector3(0f, top - OcultaLight.PanelThickM * 0.25f, 0f), new Vector3(OcultaLight.FrameM, OcultaLight.PanelThickM * 0.5f, OcultaLight.FrameM), OcultaKit.Frame, false, false, 0.02f);
                lamp.Panel = OcultaKit.Box(root, new Vector3(0f, top - OcultaLight.PanelThickM * 0.5f, 0f), new Vector3(OcultaLight.PanelM, OcultaLight.PanelThickM, OcultaLight.PanelM), OcultaKit.PanelOff, false, false, 0.03f).GetComponent<MeshRenderer>();
                lamp.Glow = GlowSource.Add(root, new Vector3(0f, LampHighM - 1.4f, 0f), LampGlowM, OcultaKit.LightTint * 1.5f, 0f);
                lamp.Glow.Strength = 0f;
                _lamps.Add(lamp);
            }
        }

        private float Ground(Vector3 at) => VillainMotion.TryGround(at, at.y, 0.5f, 30f, Player?.Body, out var y) ? y : Home.y;

        private void Lurk() { _mode = Mode.Lurk; _clock = LurkS * Pace.Rest; Alert = false; _lunges = 0; }

        // Pisar numa placa acende o painel dela; o tempo passa e ele apaga piscando.
        private void TickLamps(float dt)
        {
            LampsLit = 0;
            foreach (var lamp in _lamps)
            {
                if (_mode != Mode.Dazed && Player != null && PlayerWithin(lamp.At + Vector3.up * 0.5f, PlateRadiusM))
                {
                    if (lamp.Left <= 0f) Game.Audio.Play(Cue.Plate, lamp.At);
                    lamp.Left = LampS * Pace.Weak;
                }
                else if (_mode != Mode.Dazed) lamp.Left = Mathf.Max(0f, lamp.Left - dt);
                if (lamp.Left > 0f) LampsLit++;
                var shown = lamp.Left > 0f && (lamp.Left > LampBlinkS || _mode == Mode.Dazed || Mathf.Repeat(Time.time * 4f, 1f) > 0.35f);
                if (shown == lamp.Shown) continue;
                lamp.Shown = shown;
                lamp.Panel.sharedMaterial = OcultaKit.Mat(shown ? OcultaKit.PanelOn : OcultaKit.PanelOff, shown);
                lamp.Plate.sharedMaterial = OcultaKit.Mat(shown ? PlateOn : PlateOff, shown);
                lamp.Glow.Strength = shown ? 1f : 0f;
            }
        }

        private void BlowOut()
        {
            var any = false;
            foreach (var lamp in _lamps) { any |= lamp.Left > 0f; lamp.Left = 0f; }
            if (any) Game.Audio.Play(Cue.Whoosh, transform.position, 0.5f);
        }

        // Não sai da arena: o alvo fica a uma folga da parede.
        private Vector3 Inside(Vector3 goal)
        {
            var off = MoveMath.Planar(goal - _center);
            var max = Mathf.Max(1f, _radius - EdgeM);
            if (off.magnitude > max) off = off.normalized * max;
            var at = _center + off;
            at.y = Ground(at) + HoverM;
            return at;
        }

        protected override void Think(float dt)
        {
            Animate(dt);
            TickLamps(dt);
            Hands(dt);
            if (_mode != Mode.Dazed && LampsLit >= LampsNeeded)
            {
                _mode = Mode.Dazed; _clock = DazedS * Pace.Weak; Alert = false;
                Game.Audio.Play(Cue.VillainDizzy, transform.position);
            }
            _clock -= dt;
            var engaged = Sees();
            switch (_mode)
            {
                case Mode.Lurk:
                    var goal = engaged ? Player.Body.position - ToPlayer * KeepNearM : Home;
                    FlyToward(Inside(goal), Speed * Pace.Speed * dt);
                    if (engaged) Face(ToPlayer, dt);
                    if (_clock > 0f || !engaged || Fair.PlayerSafe || PlayerDistance > LungeFromM) break;
                    _mode = Mode.Warn; _clock = WarnS * Pace.Warn; Alert = true;
                    Sounds.Warn();
                    break;
                case Mode.Warn:
                    Face(ToPlayer, dt, 10f);
                    if (_clock > 0f) break;
                    _dash = ToPlayer;
                    _mode = Mode.Lunge; _clock = LungeS; Alert = false;
                    Game.Audio.Play(Cue.Whoosh, transform.position, 0.6f);
                    break;
                case Mode.Lunge:
                    FlyToward(Inside(transform.position + _dash * 3f), LungeMps * Pace.Speed * dt);
                    if (Touching(CatchRadiusM * 1.3f)) Catch();
                    if (_clock > 0f) break;
                    if (Phase >= 3 && ++_lunges < 2) { _mode = Mode.Warn; _clock = WarnS * 0.6f * Pace.Warn; Alert = true; break; }
                    Lurk();
                    break;
                case Mode.Dazed:
                    FlyToward(Inside(transform.position), 2f * dt);
                    if (_clock > 0f) break;
                    BlowOut();
                    Lurk();
                    break;
            }
        }

        // No aviso as mãos sobem e ela incha; tonta, tapa os olhos.
        private void Hands(float dt)
        {
            if (_handL == null) return;
            var cover = Dazed ? 1f : 0f;
            var k = 1f - Mathf.Exp(-8f * dt);
            foreach (var hand in new[] { _handL, _handR })
            {
                var side = hand == _handL ? -1f : 1f;
                var rest = new Vector3(side * 0.72f, 0.7f, 0.35f);
                var eyes = new Vector3(side * 0.27f, 1.02f, 0.72f);
                var up = new Vector3(side * 0.85f, 1.5f, 0.2f);
                hand.localPosition = Vector3.Lerp(hand.localPosition, cover > 0f ? eyes : Swelling ? up : rest, k);
            }
            if (Swelling)
            {
                var puff = 1f + 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 9f));
                Model.localScale = new Vector3(Scale * puff, Scale * puff, Scale * puff);
            }
        }

        // Levou o golpe: a luz apaga e ela some de volta no escuro.
        protected override void Hurt()
        {
            base.Hurt();
            BlowOut();
            Lurk();
        }

        protected override void Woke() => Lurk();

        protected override void Cleanup()
        {
            if (_holder != null) Destroy(_holder);
        }
    }
}
