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
        private const float HitRadius = 0.6f;        // m, no plano, em que acerta
        private const float BodyHeight = 1.1f;       // m, altura da criança para o acerto
        private const float RenewSeconds = 3f;       // s até renascer lá em cima
        private const float ShakeMeters = 0.05f;     // m de tremor

        private float _hang = 3f;                    // m do chão até a raiz
        private Transform _ice;
        private GameObject _marker;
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
            var pivot = new GameObject("Ice").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(0f, _hang, 0f);
            pivot.localRotation = Quaternion.Euler(180f, 0f, 0f); // o cone aponta para baixo
            _ice = pivot;
            Art.Cone(pivot, Vector3.zero, new Vector3(0.6f, Length, 0.6f), new Color(0.8f, 0.94f, 1f));
            Art.Cone(pivot, new Vector3(0.18f, 0f, 0.05f), new Vector3(0.3f, Length * 0.6f, 0.3f), Color.white);
            // Crosta de gelo no alto: mostra de onde a estalactite pende.
            Art.Part(PrimitiveType.Sphere, transform, new Vector3(0f, _hang + 0.05f, 0f), new Vector3(1.2f, 0.5f, 1.2f), new Color(0.7f, 0.86f, 0.97f));
            // Marca laranja no chão: avisa onde vai cair.
            _marker = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.04f, 0f), new Vector3(1.1f, 0.01f, 1.1f), new Color(1f, 0.5f, 0.1f));
            _marker.SetActive(false);
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (Broken)
            {
                _timer += dt;
                if (_timer >= RenewSeconds) Renew();
                return;
            }
            if (Falling) { Fall(dt); return; }
            if (Shaking)
            {
                _timer += dt;
                _ice.localPosition = new Vector3(Mathf.Sin(Time.time * 90f) * ShakeMeters, _hang, Mathf.Cos(Time.time * 77f) * ShakeMeters);
                if (_timer >= ShakeSeconds) { Shaking = false; Falling = true; _speed = 0f; _tipDrop = 0f; _ice.localPosition = new Vector3(0f, _hang, 0f); }
                return;
            }
            if (Player == null) return;
            var rel = Player.Body.position - transform.position;
            if (new Vector2(rel.x, rel.z).magnitude <= TriggerRadius && rel.y < _hang - Length * 0.5f)
            {
                Shaking = true;
                _timer = 0f;
                _marker.SetActive(true);
                Game.Audio.Play(Cue.Land, transform.position, 0.5f);
            }
        }

        private void Fall(float dt)
        {
            _speed += FallGravity * dt;
            _tipDrop += _speed * dt;
            var tipY = _hang - Length - _tipDrop;     // altura da ponta, em metros sobre o chão
            _ice.localPosition = new Vector3(0f, _hang - _tipDrop, 0f);

            if (Player != null)
            {
                var rel = Player.Body.position - transform.position;
                if (new Vector2(rel.x, rel.z).magnitude <= HitRadius && tipY <= rel.y + BodyHeight && tipY + Length >= rel.y)
                {
                    Break();
                    Player.Respawn();
                    return;
                }
            }
            if (tipY <= 0f) Break();
        }

        private void Break()
        {
            Falling = false;
            Broken = true;
            _timer = 0f;
            _ice.gameObject.SetActive(false);
            _marker.SetActive(false);
            Game.Audio.Play(Cue.Land, transform.position, 0.7f);
        }

        private void Renew()
        {
            Broken = false;
            _ice.localPosition = new Vector3(0f, _hang, 0f);
            _ice.gameObject.SetActive(true);
        }
    }
}
