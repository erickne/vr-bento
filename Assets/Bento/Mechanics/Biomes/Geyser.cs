using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Gêiser: a cada período liga um jato que lança a criança para cima; antes avisa com tremor e som.</summary>
    public sealed class Geyser : MechanicBehaviour
    {
        private const float Gravity = 25f;           // m/s², a mesma do personagem
        private const float WarningSeconds = 1f;     // s de tremor antes do jato
        private const float VentRadius = 0.9f;       // m em que o jato pega a criança
        private const float VentBelow = 0.4f;        // m abaixo da boca que ainda pega
        private const float VentAbove = 1.2f;        // m acima da boca que ainda pega
        private const float CooldownSeconds = 0.5f;  // s entre dois lançamentos
        private const int ColumnParts = 7;           // bolas que formam o jato visual

        private float _height = 7f;                  // m de altura do lançamento
        private float _period = 5f;                  // s de um ciclo
        private float _on = 1.6f;                    // s de jato por ciclo
        private float _clock;
        private float _cooldown;
        private Transform _vent;
        private Transform _jet;
        private Transform[] _column;
        private GameObject _glow;
        private Transform[] _steam;
        private bool _wasWarning;
        private bool _wasErupting;

        /// <summary>Verdadeiro durante o jato.</summary>
        public bool Erupting { get; private set; }
        /// <summary>Verdadeiro no segundo de tremor antes do jato.</summary>
        public bool Warning { get; private set; }

        protected override void OnInit(Params args)
        {
            _height = Mathf.Max(1f, args.GetFloat("height", 7f));
            _period = Mathf.Max(1f, args.GetFloat("period", 5f));
            _on = Mathf.Clamp(args.GetFloat("on", 1.6f), 0.2f, _period - WarningSeconds);
            _clock = args.GetFloat("offset", 0f);

            var rock = new Color(0.3f, 0.24f, 0.24f);
            _vent = new GameObject("Vent").transform;
            _vent.SetParent(transform, false);
            Art.Part(PrimitiveType.Cylinder, _vent, new Vector3(0f, 0.12f, 0f), new Vector3(1.9f, 0.12f, 1.9f), rock);
            Art.Part(PrimitiveType.Cylinder, _vent, new Vector3(0f, 0.25f, 0f), new Vector3(1.1f, 0.02f, 1.1f), new Color(0.08f, 0.05f, 0.05f));
            _glow = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.27f, 0f), new Vector3(1.5f, 0.01f, 1.5f), new Color(1f, 0.5f, 0.1f));
            // Jato: pilha de bolas brancas e azuis claras, mais finas para cima, que balançam.
            _jet = new GameObject("Jet").transform;
            _jet.SetParent(transform, false);
            _column = new Transform[ColumnParts];
            for (var i = 0; i < ColumnParts; i++)
                _column[i] = Art.Part(PrimitiveType.Sphere, _jet, Vector3.zero, Vector3.one, i % 2 == 0 ? Color.white : new Color(0.75f, 0.92f, 1f)).transform;
            _steam = new Transform[3];
            for (var i = 0; i < _steam.Length; i++)
                _steam[i] = BiomeArt.Puff(transform, Vector3.zero, 0.5f, new Color(0.95f, 0.95f, 0.97f)).transform;
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            _cooldown -= Time.deltaTime;
            var phase = Mathf.Repeat(_clock, _period);
            Erupting = phase >= _period - _on;
            Warning = !Erupting && phase >= _period - _on - WarningSeconds;

            if (Warning && !_wasWarning) Game.Audio.Play(Cue.Land, transform.position, 0.5f);
            if (Erupting && !_wasErupting) Game.Audio.Play(Cue.Spring, transform.position);
            _wasWarning = Warning;
            _wasErupting = Erupting;
            Animate();

            if (!Erupting || _cooldown > 0f || Player == null) return;
            var rel = Player.Body.position - transform.position;
            if (new Vector2(rel.x, rel.z).magnitude > VentRadius || rel.y < -VentBelow || rel.y > VentAbove) return;
            var v = Player.Velocity;
            Player.Launch(new Vector3(v.x, Mathf.Sqrt(2f * Gravity * _height), v.z));
            _cooldown = CooldownSeconds;
        }

        private void Animate()
        {
            // Tremor da boca antes do jato.
            _vent.localPosition = Warning ? new Vector3(Mathf.Sin(Time.time * 70f) * 0.04f, 0f, Mathf.Cos(Time.time * 63f) * 0.04f) : Vector3.zero;
            _glow.SetActive(Warning || Erupting);
            _jet.gameObject.SetActive(Erupting);
            if (Erupting)
            {
                for (var i = 0; i < ColumnParts; i++)
                {
                    var f = i / (float)(ColumnParts - 1);
                    var size = Mathf.Lerp(1.1f, 0.6f, f);
                    _column[i].localScale = new Vector3(size, size * 1.2f, size);
                    _column[i].localPosition = new Vector3(Mathf.Sin(Time.time * 12f + i) * 0.08f * f, 0.3f + f * _height * 0.85f, 0f);
                }
            }
            // Fumaça: três bolinhas brancas que sobem da boca e somem.
            var speed = Warning || Erupting ? 1.2f : 0.45f;
            for (var i = 0; i < _steam.Length; i++)
            {
                var f = Mathf.Repeat(Time.time * speed + i / (float)_steam.Length, 1f);
                _steam[i].localPosition = new Vector3(Mathf.Sin(i * 2.1f + f * 3f) * 0.25f, 0.3f + f * 1.8f, Mathf.Cos(i * 1.7f) * 0.2f);
                var s = 0.5f * Mathf.Sin(f * Mathf.PI);
                _steam[i].localScale = new Vector3(s, s * 0.75f, s);
            }
        }
    }
}
