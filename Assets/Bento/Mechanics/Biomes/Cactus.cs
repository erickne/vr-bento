using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Cacto espinhudo: encostar empurra a criança para trás com um pulinho. Com hurt=1 manda ao ponto seguro.</summary>
    public sealed class Cactus : MechanicBehaviour
    {
        private const float TouchRadius = 0.8f;      // m do centro, no plano, em que encosta
        private const float TouchHeight = 1.6f;      // m de altura em que ainda encosta
        private const float PushSpeed = 5f;          // m/s para trás
        private const float HopSpeed = 5f;           // m/s para cima
        private const float CooldownSeconds = 0.8f;  // s sem empurrar de novo
        private const float SwayDegrees = 3f;        // balanço do corpo
        private const float SwayPeriod = 1.4f;       // s de um balanço

        private Transform _body;
        private float _cooldown;
        private bool _hurt;
        private float _squash;

        protected override void OnInit(Params args)
        {
            _hurt = args.GetBool("hurt", false);
            var green = new Color(0.2f, 0.62f, 0.3f);
            var spike = _hurt ? new Color(1f, 0.12f, 0.08f) : new Color(1f, 0.45f, 0.1f); // vermelho: este dá respawn
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            Art.Part(PrimitiveType.Cylinder, _body, new Vector3(0f, 0.7f, 0f), new Vector3(0.7f, 0.7f, 0.7f), green);
            Art.Part(PrimitiveType.Sphere, _body, new Vector3(0f, 1.4f, 0f), new Vector3(0.7f, 0.7f, 0.7f), green);
            Art.Part(PrimitiveType.Capsule, _body, new Vector3(-0.5f, 0.95f, 0f), new Vector3(0.28f, 0.4f, 0.28f), green);
            Art.Part(PrimitiveType.Capsule, _body, new Vector3(0.5f, 0.75f, 0f), new Vector3(0.28f, 0.35f, 0.28f), green);
            // Espinhos laranja: avisam que pica.
            for (var i = 0; i < 6; i++)
            {
                var a = i * 60f * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(a) * 0.36f, 0.4f + (i % 3) * 0.4f, Mathf.Sin(a) * 0.36f);
                var cone = Art.Cone(_body, at, new Vector3(0.12f, 0.22f, 0.12f), spike);
                cone.transform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(at.x, 0f, at.z).normalized);
            }
            Art.Part(PrimitiveType.Sphere, _body, new Vector3(0f, 1.8f, 0f), new Vector3(0.25f, 0.25f, 0.25f), new Color(1f, 0.35f, 0.5f));
        }

        private void Update()
        {
            _body.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2f * Mathf.PI / SwayPeriod) * SwayDegrees, 0f, 0f);
            _squash = Mathf.Max(0f, _squash - Time.deltaTime * 4f);
            _body.localScale = new Vector3(1f + _squash * 0.2f, 1f - _squash * 0.15f, 1f + _squash * 0.2f);

            _cooldown -= Time.deltaTime;
            if (Player == null || _cooldown > 0f) return;
            var feet = Player.Body.position;
            var flat = new Vector3(feet.x - transform.position.x, 0f, feet.z - transform.position.z);
            var above = feet.y - transform.position.y;
            if (flat.magnitude > TouchRadius || above > TouchHeight || above < -0.5f) return;

            _cooldown = CooldownSeconds;
            _squash = 1f;
            if (_hurt) { Player.Respawn(); return; }
            var away = flat.sqrMagnitude > 0.0001f ? flat.normalized : -Player.Body.forward;
            Player.Launch(away * PushSpeed + Vector3.up * HopSpeed);
            Game.Audio.Play(Cue.Land, transform.position);
        }
    }
}
