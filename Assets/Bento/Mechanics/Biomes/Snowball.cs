using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Bola de neve que rola indo e voltando num trilho: empurra a criança sem machucar; pular em cima quica.</summary>
    public sealed class Snowball : MechanicBehaviour
    {
        private const float Gravity = 25f;           // m/s², a mesma do personagem
        private const float ChildRadius = 0.35f;     // m, folga do corpo da criança
        private const float PushSpeed = 5f;          // m/s empurrando de lado
        private const float PushLift = 2.5f;         // m/s para cima ao empurrar
        private const float BounceHeight = 3.2f;     // m do quique em cima da bola
        private const float CooldownSeconds = 0.6f;  // s entre dois toques
        private const float EndPause = 0.6f;         // s parada em cada ponta
        // Cartão 91: manchas e caroços ficam quase dentro da bola (passam no máximo 4% do raio), senão rolando eles
        // entravam no chão.
        private const float ShadeAt = 0.68f;         // fração do raio até o centro das manchas azuis
        private const float LumpAt = 0.78f;          // fração do raio até o centro dos caroços

        private float _radius = 0.8f;
        private float _speed = 3f;                   // m/s
        private Vector3 _from;
        private Vector3 _to;
        private float _length;
        private float _travelled;
        private float _pause;
        private bool _forward = true;
        private float _cooldown;
        private Transform _roll;
        private Transform _ball;
        private float _squash;

        /// <summary>Onde está no trilho: 0 no começo, 1 na outra ponta.</summary>
        public float Progress => _length > 0f ? _travelled / _length : 0f;

        protected override void OnInit(Params args)
        {
            _radius = Mathf.Max(0.4f, args.GetFloat("r", 0.8f));
            _speed = Mathf.Max(0.5f, args.GetFloat("speed", 3f));
            var path = BiomeArt.List(args.GetString("path", "8,0"), 2);
            _from = transform.position;
            _to = _from + new Vector3(path[0], 0f, path[1]);
            _length = (_to - _from).magnitude;

            _ball = new GameObject("Ball").transform;
            _ball.SetParent(transform, false);
            _ball.localPosition = new Vector3(0f, _radius, 0f);
            _roll = new GameObject("Roll").transform;
            _roll.SetParent(_ball, false);
            Art.Part(PrimitiveType.Sphere, _roll, Vector3.zero, Vector3.one * _radius * 2f, new Color(0.96f, 0.98f, 1f));
            // Manchas azuis que giram junto: mostram que está rolando.
            var shade = new Color(0.6f, 0.75f, 0.9f);
            foreach (var dir in new[] { Vector3.up, Vector3.right, Vector3.back, new Vector3(1f, 1f, 1f).normalized, new Vector3(-1f, -0.5f, 1f).normalized })
                Art.Part(PrimitiveType.Sphere, _roll, dir * _radius * ShadeAt, Vector3.one * _radius * 0.7f, shade);
            // Torrões de neve grudados: a bola fica encaroçada, não uma esfera lisa.
            var lump = new Color(1f, 1f, 1f);
            var ice = new Color(0.78f, 0.9f, 1f);
            for (var i = 0; i < 10; i++)
            {
                var dir = Quaternion.Euler(i * 67f, i * 131f, 0f) * Vector3.forward;
                Art.Part(PrimitiveType.Sphere, _roll, dir * _radius * LumpAt, Vector3.one * _radius * (0.32f + 0.1f * (i % 3)), i % 3 == 0 ? ice : lump);
            }
            // Neve espirrando do chão enquanto rola.
            var spray = BiomeArt.Particles(_ball, new Vector3(0f, -_radius * 0.9f, 0f), new Color(1f, 1f, 1f, 0.9f), 0.12f, 0.6f, 10f,
                new Vector3(1.2f, 1.4f, 1.2f), _radius * 0.5f, 3f, 14);
            spray.transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            Move(dt);
            _squash = Mathf.Max(0f, _squash - dt * 4f);
            _ball.localScale = new Vector3(1f + _squash * 0.2f, 1f - _squash * 0.25f, 1f + _squash * 0.2f);
            _cooldown -= dt;
            if (Player == null || _cooldown > 0f) return;
            Touch();
        }

        private void Move(float dt)
        {
            if (_length <= 0f) return;
            if (_pause > 0f) { _pause -= dt; return; }
            var step = _speed * dt;
            _travelled += _forward ? step : -step;
            if (_travelled >= _length) { _travelled = _length; _forward = false; _pause = EndPause; }
            else if (_travelled <= 0f) { _travelled = 0f; _forward = true; _pause = EndPause; }
            var before = transform.position;
            transform.position = Vector3.Lerp(_from, _to, Progress);
            var moved = transform.position - before;
            if (moved.sqrMagnitude > 0f)
            {
                // Rola em volta do eixo perpendicular ao movimento: ângulo = distância / raio.
                var axis = Vector3.Cross(Vector3.up, moved.normalized);
                _roll.Rotate(axis, moved.magnitude / _radius * Mathf.Rad2Deg, Space.World);
            }
        }

        private void Touch()
        {
            var center = transform.position + Vector3.up * _radius;
            var feet = Player.Body.position;
            var flat = new Vector3(feet.x - center.x, 0f, feet.z - center.z);
            if (flat.magnitude > _radius + ChildRadius) return;
            var top = transform.position.y + _radius * 2f;

            if (feet.y >= top - _radius * 0.8f && Player.Velocity.y <= 0.5f)
            {
                // Em cima: quica.
                var v = Player.Velocity;
                Player.Launch(new Vector3(v.x, Mathf.Sqrt(2f * Gravity * BounceHeight), v.z));
                Game.Audio.Play(Cue.Spring, transform.position);
                _squash = 1f;
                _cooldown = CooldownSeconds;
            }
            else if (feet.y < top - _radius * 0.8f && feet.y > transform.position.y - 0.5f)
            {
                // De lado: empurra para longe, sem machucar.
                var away = flat.sqrMagnitude > 0.0001f ? flat.normalized : (_to - _from).normalized;
                Player.Launch(away * PushSpeed + Vector3.up * PushLift);
                Game.Audio.Play(Cue.Land, transform.position, 0.7f);
                _cooldown = CooldownSeconds;
            }
        }
    }
}
