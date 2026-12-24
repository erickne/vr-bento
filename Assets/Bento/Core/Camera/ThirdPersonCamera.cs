using UnityEngine;

namespace Bento.Core
{
    /// <summary>Câmera de terceira pessoa para a tela: órbita em volta da criança, com colisão e alinhamento suave.</summary>
    public sealed class ThirdPersonCamera : MonoBehaviour, ICameraRig
    {
        // Lente
        private const float NearClip = 0.1f;
        private const float FarClip = 120f;
        private const float FieldOfView = 60f;
        // Órbita
        private const float FocusHeight = 0.6f;       // m acima do centro da criança
        private const float Distance = 6.5f;          // m do foco à câmera
        private const float StartPitch = 22f;         // graus
        private const float MinPitch = 5f;            // graus
        private const float MaxPitch = 60f;           // graus
        // Alinhamento automático atrás do corpo
        private const float AlignDelay = 1.2f;        // s sem mexer no Look
        private const float AlignMaxSpeed = 90f;      // graus/s
        private const float AlignGain = 2f;           // 1/s: quanto mais perto, mais devagar
        private const float AlignMinMoveSpeed = 0.5f; // m/s para contar como "andando"
        private const float NoAlignAngle = 120f;      // andando para a câmera: não gira
        // Suavização
        private const float FocusSmoothXZ = 0.08f;    // s
        private const float FocusSmoothY = 0.2f;      // s, para o pulo não sacudir a tela
        private const float PullOutSpeed = 10f;       // m/s ao se afastar depois de bater
        // Colisão
        private const float CollisionRadius = 0.25f;  // m
        private const float MinDistance = 1.2f;       // m
        private const float LookDeadZone = 0.01f;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private GameContext _game;
        private IPlayer _player;
        private Camera _camera;
        private float _yaw;
        private float _pitch = StartPitch;
        private float _idle;
        private Vector3 _focus;
        private Vector3 _focusVelocity;
        private float _focusVelocityY;
        private float _distance = Distance;

        public static ThirdPersonCamera Create(GameContext game, Transform parent)
        {
            var go = new GameObject("ThirdPersonCamera");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<ThirdPersonCamera>();
            rig._game = game;
            rig._camera = go.AddComponent<Camera>();
            rig._camera.nearClipPlane = NearClip;
            rig._camera.farClipPlane = FarClip;
            rig._camera.fieldOfView = FieldOfView;
            go.AddComponent<AudioListener>();
            return rig;
        }

        public Camera Camera => _camera;
        public bool FirstPerson => false;
        public bool Goggles => false;

        public Vector3 PlanarForward
        {
            get
            {
                var f = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                return f.sqrMagnitude < 1e-6f ? Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward : f.normalized;
            }
        }

        public Vector3 AimOrigin => _player != null ? _player.Center : transform.position;

        public Vector3 AimDirection => _player != null ? _player.Body.forward : transform.forward;

        public void Follow(IPlayer player)
        {
            _player = player;
            if (player == null) return;
            _yaw = player.Body.eulerAngles.y;
            _idle = 0f;
        }

        public void Snap()
        {
            if (_player == null) return;
            _focus = FocusTarget();
            _focusVelocity = Vector3.zero;
            _focusVelocityY = 0f;
            Place(true, 0f);
        }

        private Vector3 FocusTarget() => _player.Center + Vector3.up * FocusHeight;

        private void LateUpdate()
        {
            if (_player == null || _player.Body == null) return;
            var dt = Time.deltaTime;

            var look = _game != null && _game.Input != null ? _game.Input.Frame.Look : Vector2.zero;
            var touched = look.sqrMagnitude > LookDeadZone * LookDeadZone;
            _yaw += look.x * dt;
            _pitch = Mathf.Clamp(_pitch - look.y * dt, MinPitch, MaxPitch);
            _idle = touched ? 0f : _idle + dt;
            if (!touched) AutoAlign(dt);

            // XZ rápido e Y lento: o pulo não sacode a imagem.
            var target = FocusTarget();
            var xz = Vector3.SmoothDamp(_focus, target, ref _focusVelocity, FocusSmoothXZ);
            var y = Mathf.SmoothDamp(_focus.y, target.y, ref _focusVelocityY, FocusSmoothY);
            _focus = new Vector3(xz.x, y, xz.z);

            Place(false, dt);
        }

        /// <summary>Leva a guinada devagar para trás do corpo enquanto a criança anda sem mexer no olhar.</summary>
        private void AutoAlign(float dt)
        {
            if (_idle < AlignDelay) return;
            var v = Vector3.ProjectOnPlane(_player.Velocity, Vector3.up);
            if (v.magnitude < AlignMinMoveSpeed) return;
            var camForward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            if (Vector3.Angle(v, camForward) > NoAlignAngle) return;
            var delta = Mathf.DeltaAngle(_yaw, _player.Body.eulerAngles.y);
            var speed = Mathf.Min(AlignMaxSpeed, Mathf.Abs(delta) * AlignGain);
            _yaw = Mathf.MoveTowardsAngle(_yaw, _player.Body.eulerAngles.y, speed * dt);
        }

        private void Place(bool snap, float dt)
        {
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            var back = rotation * Vector3.back;
            var wanted = ClearDistance(back);
            // Aproxima na hora (a parede não espera); afasta devagar.
            _distance = snap || wanted < _distance ? wanted : Mathf.MoveTowards(_distance, wanted, PullOutSpeed * dt);
            transform.SetPositionAndRotation(_focus + back * _distance, rotation);
        }

        /// <summary>Distância livre do foco para trás, até Distance, sem atravessar parede.</summary>
        private float ClearDistance(Vector3 back)
        {
            // Camadas padrão: o que uma casa deixou transparente (camada "Ignore Raycast") não empurra a câmera.
            var count = Physics.SphereCastNonAlloc(_focus, CollisionRadius, back, _hits, Distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = Distance;
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.transform.IsChildOf(_player.Body) || hit.transform.IsChildOf(transform)) continue;
                if (hit.distance < best) best = hit.distance;
            }
            return Mathf.Max(best, MinDistance);
        }
    }
}
