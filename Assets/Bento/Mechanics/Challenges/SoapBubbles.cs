using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Bolhas de sabão que carregam ("soapbubbles"): um soprador faz uma bolha gigante de tempos em tempos, que sobe
    /// devagar e anda para a frente (+z). Encostar nela de pé prende a criança dentro; dá para empurrar um pouco
    /// para os lados. Depois de life segundos a bolha treme e brilha (aviso) e estoura, soltando a criança devagar.
    /// Pular também estoura. Não machuca: é só uma carona com hora para acabar.
    /// </summary>
    public sealed class SoapBubbles : Challenge
    {
        private const float Radius = 1f;              // m da bolha
        private const float GrowSeconds = 1.2f;       // s inflando no soprador
        private const float Rise = 0.7f;              // m/s subindo
        private const float SteerSpeed = 1.5f;        // m/s que a criança empurra a bolha para os lados
        private const float WarnSeconds = 1.2f;       // s tremendo antes de estourar
        private const float MaxHeight = 4f;           // m: daqui não sobe mais, só anda
        private const float FirstSeconds = 0.5f;      // s até a primeira bolha
        private const float CatchMeters = 0.5f;       // m além do raio em que a bolha pega a criança

        private static readonly Color Soap = new Color(0.75f, 0.9f, 1f, 0.5f);

        private float _drift = 1.5f, _life = 5f, _every = 4f, _clock, _age, _next = FirstSeconds;
        private Transform _bubble, _ring;
        private Renderer[] _look;
        private bool _carrying, _alive;

        /// <summary>A criança está dentro da bolha?</summary>
        public bool Carrying => _carrying;
        /// <summary>A bolha está tremendo (vai estourar)?</summary>
        public bool Warning => _alive && _age > _life - WarnSeconds;

        protected override void Build(Params args)
        {
            _drift = Mathf.Clamp(args.GetFloat("drift", 1.5f), 0.3f, 3f);
            _life = Mathf.Clamp(args.GetFloat("life", 5f), 2.5f, 12f);
            _every = Mathf.Max(_life + 1f, args.GetFloat("every", 6f));
            _next = FirstSeconds + args.GetFloat("offset", 0f);
            // Soprador: um potinho com argola, de onde a bolha nasce.
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.3f, -1.2f), new Vector3(0.7f, 0.3f, 0.7f), new Color(1f, 0.55f, 0.7f));
            _ring = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.9f, -1.2f), new Vector3(0.8f, 0.02f, 0.8f), ChallengeArt.Warn).transform;
            _ring.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _bubble = new GameObject("Bubble").transform;
            _bubble.SetParent(transform, false);
            var ball = Art.Part(PrimitiveType.Sphere, _bubble, Vector3.zero, Vector3.one * Radius * 2f, Soap);
            BiomeArt.NoShadow(ball);
            Art.Part(PrimitiveType.Sphere, _bubble, new Vector3(-0.4f, 0.45f, -0.5f), Vector3.one * 0.3f, Color.white); // brilho
            Art.Part(PrimitiveType.Sphere, _bubble, new Vector3(0.35f, -0.3f, -0.6f), Vector3.one * 0.12f, new Color(1f, 0.8f, 0.95f));
            _look = _bubble.GetComponentsInChildren<Renderer>();
            _bubble.gameObject.SetActive(false);
            Shadow(_bubble, 0.7f);
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            if (!_alive)
            {
                if (_clock >= _next) { _next = _clock + _every; Spawn(); }
                return;
            }
            _age += dt;
            var grow = Mathf.Clamp01(_age / GrowSeconds);
            var wobble = Warning ? 1f + Mathf.Sin(_age * 30f) * 0.06f : 1f + Mathf.Sin(_age * 4f) * 0.03f;
            _bubble.localScale = new Vector3(wobble, 2f - wobble, wobble) * Mathf.Max(0.05f, grow);
            if (Warning && ChallengeArt.Blink((_age - _life + WarnSeconds) / WarnSeconds)) ChallengeArt.Tint(_look, Color.white); else ChallengeArt.Untint(_look);
            if (grow >= 1f)
            {
                var p = _bubble.localPosition;
                p.y = Mathf.Min(MaxHeight, p.y + Rise * dt);
                p.z += _drift * dt;
                if (_carrying)
                {
                    var steer = transform.InverseTransformDirection(MoveWorld());
                    p.x += steer.x * SteerSpeed * dt;
                }
                _bubble.localPosition = p;
            }
            if (_carrying)
            {
                if (!Player.Held) { _carrying = false; Pop(false); return; }
                if (JumpPressed) { Pop(true); return; }
                Player.Body.position = _bubble.position + Vector3.down * Radius * 0.7f;
                Physics.SyncTransforms();
            }
            else if (grow >= 1f && Player != null && !Player.Held && Vector3.Distance(Player.Center, _bubble.position) < Radius + CatchMeters) Catch();
            if (_age >= _life) Pop(_carrying);
        }

        private void Spawn()
        {
            _alive = true;
            _age = 0f;
            _bubble.localPosition = new Vector3(0f, 0.9f + Radius, -1.2f + Radius * 0.5f);
            _bubble.gameObject.SetActive(true);
            Sound(Cue.Bloop, _bubble.position, 0.35f);
        }

        private void Catch()
        {
            _carrying = true;
            Player.Held = true;
            Sound(Cue.BubbleCatch, _bubble.position, 0.5f);
        }

        private void Pop(bool release)
        {
            if (release && _carrying && Player != null)
            {
                Player.Held = false;
                Player.Launch(Vector3.up * 2f); // um pulinho para cima: a queda começa macia
            }
            _carrying = false;
            _alive = false;
            Sound(Cue.BubblePop, _bubble.position, 0.6f);
            Burst.Play(transform, _bubble.position, Soap, 14, 3f, 0.5f, 0.12f, 1f);
            _bubble.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_carrying && Player != null) Player.Held = false;
        }
    }
}
