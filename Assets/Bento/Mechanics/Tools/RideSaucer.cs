using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Disco voador de pilotar: a criança sobe na cúpula e ele leva. O direcional move no plano, numa altura fixa,
    /// devagar, sem atravessar parede e só dentro da área. O pulo desce. A câmera só acompanha (o disco não gira).
    /// Args: area (raio da área de voo, m), height (altura do voo acima do ponto da peça, m), speed (m/s).
    /// </summary>
    public sealed class RideSaucer : MechanicBehaviour
    {
        private const float DefaultAreaM = 8f;
        private const float DefaultHeightM = 2.5f;
        private const float DefaultSpeedMps = 3f;    // calmo
        private const float AccelPerS = 4f;          // suaviza partida e parada
        private const float DiscDiameterM = 3f;
        private const float TopY = 0.225f;           // topo do prato acima do centro
        private const float TopSideM = 2.1f;         // quadrado de pisar dentro do prato
        private const float BoardRadiusM = 0.9f;     // em pé perto da cúpula embarca
        private const float CarryAboveM = 0.35f;
        private const float WallProbeM = 1.4f;       // raio da esfera que procura parede
        private const float ExitUpMps = 7f;          // o pulo de descer
        private const float ReboardS = 1f;           // depois de descer, um tempo sem embarcar
        private const float ShadowRadiusM = 1.6f;
        private const float BobM = 0.08f;
        private const float BobHz = 0.5f;
        private static readonly Color Hull = new Color(0.95f, 0.6f, 0.25f);
        private static readonly Color Dome = new Color(0.55f, 0.9f, 1f, 0.55f);

        private const float LightSpinDps = 40f;      // graus por segundo da roda de luzes
        private const float DomeBreathe = 0.03f;     // fração que a cúpula pulsa

        private Transform _lights;                   // roda de luzes que gira (só com a vida ligada)
        private float _area, _height, _speed;
        private Vector3 _home;
        private Transform _body, _shadow;
        private Vector3 _velocity;
        private float _reboard;
        private float _bob;
        private readonly RaycastHit[] _hits = new RaycastHit[8];

        /// <summary>A criança está pilotando.</summary>
        public bool Riding { get; private set; }
        /// <summary>Centro do disco agora (mundo).</summary>
        public Vector3 Center => _body.position;
        /// <summary>Raio da área de voo, em metros.</summary>
        public float Area => _area;
        /// <summary>A sombra no chão (para testes e fotos).</summary>
        public Transform Shadow => _shadow;

        protected override void OnInit(Params args)
        {
            _area = Mathf.Max(1f, args.GetFloat("area", DefaultAreaM));
            _height = Mathf.Max(1f, args.GetFloat("height", DefaultHeightM));
            _speed = Mathf.Clamp(args.GetFloat("speed", DefaultSpeedMps), 0.5f, 6f);
            _home = transform.position;
            _body = new GameObject("Disc").transform;
            _body.SetParent(transform, false);
            _body.localPosition = Vector3.up * _height;
            if (Vida.On)
            {
                // Prato e cúpula em bola leve (a esfera pronta custava 768 triângulos cada), aro na borda, cúpula que
                // pulsa e a roda de luzes girando devagar em volta.
                PecaMesh.BallPart(_body, Vector3.zero, new Vector3(DiscDiameterM, 0.45f, DiscDiameterM), Hull, 16, 6);
                Art.Soft(RoundMesh.Torus(DiscDiameterM * 0.47f, 0.06f, 16, 4), _body, Vector3.zero, Color.Lerp(Hull, Color.black, 0.25f));
                Vida.Mark(PecaMesh.BallPart(_body, new Vector3(0f, 0.25f, 0f), new Vector3(1.1f, 0.7f, 1.1f), Dome, 12, 6), Vida.Kind.Breathe, DomeBreathe, 0.8f);
                _lights = new GameObject("Lights").transform;
                _lights.SetParent(_body, false);
            }
            else
            {
                Art.Part(PrimitiveType.Sphere, _body, Vector3.zero, new Vector3(DiscDiameterM, 0.45f, DiscDiameterM), Hull);
                Art.Part(PrimitiveType.Sphere, _body, new Vector3(0f, 0.25f, 0f), new Vector3(1.1f, 0.7f, 1.1f), Dome);
            }
            for (var i = 0; i < 8; i++)
            {
                var a = i * Mathf.PI / 4f;
                var at = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (DiscDiameterM * 0.43f);
                var color = i % 2 == 0 ? Color.white : new Color(1f, 0.9f, 0.3f);
                if (_lights != null) PecaMesh.BallPart(_lights, at, Vector3.one * 0.16f, color, 8, 4);
                else Art.Part(PrimitiveType.Sphere, _body, at, Vector3.one * 0.16f, color);
            }
            var top = _body.gameObject.AddComponent<BoxCollider>();
            top.center = new Vector3(0f, TopY - 0.15f, 0f);
            top.size = new Vector3(TopSideM, 0.3f, TopSideM);
            _body.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            // Sombra no chão para a criança ver onde está: a mesma mancha suave e translúcida do robô (não um disco preto).
            _shadow = BlobShadow.Attach(_body, ShadowRadiusM).transform;
            _shadow.name = "Shadow";
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            _reboard = Mathf.Max(0f, _reboard - dt);
            if (Player == null) { Hover(dt, Vector3.zero); return; }
            if (!Riding)
            {
                Hover(dt, Vector3.zero);
                if (_reboard <= 0f && OnDome()) Board();
                return;
            }
            var frame = Game.Input != null ? Game.Input.Frame : default;
            if (frame.JumpPressed) { Exit(); return; }
            var want = Vector3.zero;
            if (Game.Camera != null && frame.Move.sqrMagnitude > 0.01f)
            {
                var forward = Game.Camera.PlanarForward;
                var right = Vector3.Cross(Vector3.up, forward);
                want = Vector3.ClampMagnitude(forward * frame.Move.y + right * frame.Move.x, 1f) * _speed;
            }
            _velocity = Vector3.MoveTowards(_velocity, want, AccelPerS * _speed * dt);
            Hover(dt, _velocity * dt);
            // Leva a criança em pé no topo (o motor fica parado enquanto Held).
            Player.Body.position = _body.position + Vector3.up * TopY;
            Physics.SyncTransforms();
        }

        // Anda no plano: sem atravessar parede e sem sair da área. A altura só balança de leve.
        private void Hover(float dt, Vector3 step)
        {
            _bob += dt;
            if (_lights != null) _lights.Rotate(0f, LightSpinDps * dt, 0f, Space.Self);
            var pos = _body.position;
            if (step.sqrMagnitude > 0f && !Blocked(pos, step)) pos += step;
            var flat = pos - _home; flat.y = 0f;
            if (flat.magnitude > _area) { flat = flat.normalized * _area; _velocity = Vector3.zero; }
            pos = _home + flat;
            pos.y = _home.y + _height + Mathf.Sin(_bob * BobHz * Mathf.PI * 2f) * BobM;
            _body.position = pos;
        }

        private bool Blocked(Vector3 from, Vector3 step)
        {
            var count = Physics.SphereCastNonAlloc(from, WallProbeM, step.normalized, _hits, step.magnitude + 0.05f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var c = _hits[i].collider;
                if (c.transform.IsChildOf(transform)) continue;
                if (Player != null && c.transform.IsChildOf(Player.Body)) continue;
                if (_hits[i].distance <= 0f && _hits[i].point == Vector3.zero) continue; // já encostava antes: deixa sair
                return true;
            }
            return false;
        }

        private bool OnDome()
        {
            if (!Player.Grounded) return false;
            var local = Player.Body.position - _body.position;
            var flat = new Vector2(local.x, local.z).magnitude;
            return flat <= BoardRadiusM + 0.6f && local.y >= TopY - 0.1f && local.y <= TopY + CarryAboveM + 0.5f;
        }

        private void Board()
        {
            Riding = true;
            _velocity = Vector3.zero;
            Player.Held = true;
            Game.Audio.Play(Cue.PowerUp, _body.position, 0.6f);
        }

        private void Exit()
        {
            Riding = false;
            _reboard = ReboardS;
            Player.Held = false;
            Player.Launch(_velocity + Vector3.up * ExitUpMps);
            Game.Audio.Play(Cue.Jump, _body.position);
        }

        private void OnDestroy()
        {
            // A fase acabou com a criança a bordo: solta o motor.
            if (Riding && Player != null) Player.Held = false;
        }
    }
}
