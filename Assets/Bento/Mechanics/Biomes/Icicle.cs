using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Estalactite: treme quando a criança passa embaixo, cai 0,8 s depois e renasce. Acertar manda ao ponto seguro.</summary>
    public sealed class Icicle : MechanicBehaviour
    {
        private const float TriggerRadius = 1.2f;    // m, no plano, em que a criança "passa embaixo"
        private const float ShakeSeconds = 0.8f;     // s de tremor antes de cair
        private const float FallGravity = 28f;       // m/s² da queda
        private const float Length = 1.3f;           // m de comprimento do gelo
        private const float Width = 0.7f;            // m, grossura na raiz
        private const float HitRadius = 0.6f;        // m, no plano, em que acerta
        private const float BodyHeight = 1.1f;       // m, altura da criança para o acerto
        private const float RenewSeconds = 3f;       // s até renascer lá em cima
        private const float RegrowSeconds = 1.2f;    // s finais em que o gelo novo cresce de volta
        private const float ShakeMeters = 0.06f;     // m de tremor
        private const float MarkMin = 0.35f;         // m, tamanho da sombra quando começa a tremer
        private const float MarkMax = 1.3f;          // m, tamanho da sombra quando cai

        private static readonly Color Ice = new Color(0.74f, 0.9f, 0.98f);
        private static readonly Color IceLight = new Color(0.93f, 0.98f, 1f);
        private static readonly Color Crust = new Color(0.66f, 0.8f, 0.92f);
        private static readonly Color Warn = new Color(1f, 0.55f, 0.18f);
        private static readonly Color Shade = new Color(0.3f, 0.42f, 0.58f);

        private float _hang = 3f;                    // m do chão até a raiz
        private Transform _ice;
        private Transform _body;
        private Transform _mark;
        private Transform _markRing;
        private ParticleSystem _crumbs;
        private float _timer;
        private float _speed;
        private float _tipDrop;                      // m que a ponta já desceu

        /// <summary>Verdadeiro durante o tremor.</summary>
        public bool Shaking { get; private set; }
        /// <summary>Verdadeiro enquanto cai.</summary>
        public bool Falling { get; private set; }
        /// <summary>Verdadeiro depois de quebrar, até renascer.</summary>
        public bool Broken { get; private set; }

        protected override void OnInit(Params args)
        {
            _hang = Mathf.Max(Length + 0.5f, args.GetFloat("h", 3f));
            // _ice fica na raiz; a gota pende para baixo dela.
            _ice = new GameObject("Ice").transform;
            _ice.SetParent(transform, false);
            _ice.localPosition = new Vector3(0f, _hang, 0f);
            _body = new GameObject("Body").transform;
            _body.SetParent(_ice, false);
            BiomeArt.Lathe("IcicleDrop", BiomeArt.DropProfile, _body, new Vector3(0f, -Length, 0f), new Vector3(Width, Length, Width), Ice);
            BiomeArt.Lathe("IcicleDrop", BiomeArt.DropProfile, _body, new Vector3(0.1f, -Length * 0.62f, 0.08f), new Vector3(Width * 0.4f, Length * 0.6f, Width * 0.4f), IceLight);

            // Teto de gelo: placa com pinguinhos pequenos que nunca caem (mostram de onde a grande pende).
            var roof = new GameObject("Roof").transform;
            roof.SetParent(transform, false);
            roof.localPosition = new Vector3(0f, _hang, 0f);
            Art.Part(PrimitiveType.Sphere, roof, new Vector3(0f, 0.12f, 0f), new Vector3(1.6f, 0.4f, 1.4f), Crust);
            for (var i = 0; i < 5; i++)
            {
                var a = i * Mathf.PI * 2f / 5f + 0.5f;
                var len = 0.25f + 0.2f * Mathf.Repeat(i * 0.53f, 1f);
                BiomeArt.Lathe("IcicleDrop", BiomeArt.DropProfile, roof, new Vector3(Mathf.Cos(a) * 0.58f, -len + 0.05f, Mathf.Sin(a) * 0.5f),
                    new Vector3(0.22f, len, 0.22f), i % 2 == 0 ? Ice : IceLight);
            }

            // Sombra no chão: cresce enquanto treme, com borda laranja que pisca (aviso de onde vai cair).
            _mark = new GameObject("Mark").transform;
            _mark.SetParent(transform, false);
            _mark.localPosition = new Vector3(0f, 0.03f, 0f);
            _markRing = Art.Part(PrimitiveType.Cylinder, _mark, Vector3.zero, new Vector3(1f, 0.01f, 1f), Warn).transform;
            Art.Part(PrimitiveType.Cylinder, _mark, new Vector3(0f, 0.005f, 0f), new Vector3(0.78f, 0.01f, 0.78f), Shade);
            BiomeArt.NoShadow(_mark.gameObject);
            _mark.gameObject.SetActive(false);

            _crumbs = BiomeArt.Particles(transform, new Vector3(0f, _hang - 0.05f, 0f), IceLight, 0.12f, 0.9f, 0f, new Vector3(0.35f, -0.3f, 0.35f), 0.4f, 9f);
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (Broken)
            {
                _timer += dt;
                Regrow();
                if (_timer >= RenewSeconds) Renew();
                return;
            }
            if (Falling) { Fall(dt); return; }
            if (Shaking)
            {
                _timer += dt;
                var f = Mathf.Clamp01(_timer / ShakeSeconds);
                var amp = ShakeMeters * (0.5f + f);
                _ice.localPosition = new Vector3(Mathf.Sin(Time.time * 90f) * amp, _hang, Mathf.Cos(Time.time * 77f) * amp);
                var size = Mathf.Lerp(MarkMin, MarkMax, BiomeArt.Smooth(f));
                _mark.localScale = new Vector3(size, 1f, size);
                _markRing.gameObject.SetActive(Mathf.Repeat(_timer * (4f + 6f * f), 1f) < 0.6f);
                if (_timer >= ShakeSeconds) { Shaking = false; Falling = true; _speed = 0f; _tipDrop = 0f; _ice.localPosition = new Vector3(0f, _hang, 0f); BiomeArt.Rate(_crumbs, 0f); }
                return;
            }
            if (Player == null) return;
            var rel = Player.Body.position - transform.position;
            if (new Vector2(rel.x, rel.z).magnitude <= TriggerRadius && rel.y < _hang - Length * 0.5f)
            {
                Shaking = true;
                _timer = 0f;
                _mark.gameObject.SetActive(true);
                _mark.localScale = new Vector3(MarkMin, 1f, MarkMin);
                BiomeArt.Rate(_crumbs, 16f);
                Game.Audio.Play(Cue.Crack, transform.position + Vector3.up * _hang, 0.6f);
            }
        }

        private void Fall(float dt)
        {
            _speed += FallGravity * dt;
            _tipDrop += _speed * dt;
            var tipY = _hang - Length - _tipDrop;     // altura da ponta, em metros sobre o chão
            _ice.localPosition = new Vector3(0f, _hang - _tipDrop, 0f);
            // Estica um pouco na queda: lê como movimento rápido mesmo num quadro parado.
            _body.localScale = new Vector3(0.9f, 1.12f, 0.9f);

            if (Player != null)
            {
                var rel = Player.Body.position - transform.position;
                if (new Vector2(rel.x, rel.z).magnitude <= HitRadius && tipY <= rel.y + BodyHeight && tipY + Length >= rel.y && Damage.CanHit(Game))
                {
                    Break(Mathf.Max(0.1f, tipY));
                    Damage.Hit(Game, "icicle", transform.position);
                    return;
                }
            }
            if (tipY <= 0f) Break(0.1f);
        }

        private void Break(float atY)
        {
            Falling = false;
            Broken = true;
            _timer = 0f;
            _ice.gameObject.SetActive(false);
            _mark.gameObject.SetActive(false);
            _body.localScale = Vector3.one;
            // Estilhaços brancos e azuis espalhados rente ao chão.
            Burst.Play(transform, transform.TransformPoint(new Vector3(0f, atY, 0f)), IceLight, 14, 4f, 0.7f, 0.18f, 12f, true);
            Burst.Play(transform, transform.TransformPoint(new Vector3(0f, atY, 0f)), Ice, 8, 2.5f, 0.6f, 0.26f, 14f, false);
            Game.Audio.Play(Cue.Crack, transform.position, 0.9f);
        }

        // O gelo novo cresce da raiz no fim da espera, para a criança ver que vai voltar.
        private void Regrow()
        {
            var t = (_timer - (RenewSeconds - RegrowSeconds)) / RegrowSeconds;
            if (t <= 0f) return;
            if (!_ice.gameObject.activeSelf)
            {
                _ice.localPosition = new Vector3(0f, _hang, 0f);
                _ice.gameObject.SetActive(true);
            }
            var s = BiomeArt.Overshoot(t);
            _body.localScale = new Vector3(Mathf.Max(0.01f, s), Mathf.Max(0.01f, s), Mathf.Max(0.01f, s));
        }

        private void Renew()
        {
            Broken = false;
            _ice.localPosition = new Vector3(0f, _hang, 0f);
            _body.localScale = Vector3.one;
            _ice.gameObject.SetActive(true);
        }
    }
}
