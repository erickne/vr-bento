using UnityEngine;
#if !UNITY_EDITOR
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
#endif

namespace Bento.Core
{
    /// <summary>
    /// Câmera de primeira pessoa. No óculos a cabeça segue o sensor do aparelho (ou o Look, no editor) e gira em degraus;
    /// na tela a cabeça segue só o Look do toque, contínuo nos dois eixos.
    /// </summary>
    public sealed class FirstPersonCamera : MonoBehaviour, ICameraRig
    {
        private const float NearClip = 0.05f;
        private const float FarClip = 120f;
        /// <summary>Altura do olho acima dos pés, em metros.</summary>
        public const float EyeHeight = 1.05f;
        // A altura do olho segue o corpo atrasada em uns 0,1 s (amortece o tranco do pouso),
        // mas nunca fica mais longe que isso do corpo (num pulo ou queda longa o olho não fica para trás).
        private const float EyeSmoothSeconds = 0.1f; // s
        private const float EyeMaxLag = 0.25f;       // m
        /// <summary>Quanto a cabeça olha para cima ou para baixo pelo Look (tela, e óculos no editor), em graus.</summary>
        public const float MaxPitch = 70f;
        // Giro em degraus: giro contínuo dá enjoo.
        private const float SnapDegrees = 30f;
        private const float SnapTrigger = 60f;       // graus/s no Look.x para disparar
        private const float SnapRelease = 20f;       // graus/s para poder girar de novo

        private GameContext _game;
        private IPlayer _player;
        private Transform _head;
        private Camera _camera;
        private float _pitch;
        private bool _snapReady = true;
        private float _eyeY;

        /// <summary>Cria a câmera; goggles falso é a primeira pessoa na tela (sem sensor, sem vinheta).</summary>
        public static FirstPersonCamera Create(GameContext game, Transform parent, bool goggles = true)
        {
            var go = new GameObject("FirstPersonPivot");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<FirstPersonCamera>();
            rig._game = game;
            rig.Goggles = goggles;

            // A altura dos olhos mora num pai: no óculos o XR reescreve a posição local da câmera a cada quadro,
            // e a altura posta direto nela se perdia (a câmera ia parar nos pés do robô).
            var eye = new GameObject("EyeOffset");
            eye.transform.SetParent(go.transform, false);
            eye.transform.localPosition = new Vector3(0f, EyeHeight, 0f);
            var head = new GameObject("Head");
            head.transform.SetParent(eye.transform, false);
            rig._head = head.transform;
            rig._camera = head.AddComponent<Camera>();
            rig._camera.nearClipPlane = NearClip;
            rig._camera.farClipPlane = FarClip;
            head.AddComponent<AudioListener>();
            // A vinheta é regra de conforto do óculos; na tela ela só taparia a visão.

#if !UNITY_EDITOR
            // No óculos a cabeça gira com o sensor; a posição fica por conta do pivô. Na tela o sensor não vale.
            if (goggles)
            {
                var driver = head.AddComponent<TrackedPoseDriver>();
                driver.trackingType = TrackedPoseDriver.TrackingType.RotationOnly;
                var action = new InputAction("HeadRotation", binding: "<XRHMD>/centerEyeRotation");
                action.Enable();
                driver.rotationInput = new InputActionProperty(action);
            }
#endif
            return rig;
        }

        public Camera Camera => _camera;
        public bool FirstPerson => true;
        public bool Goggles { get; private set; }
        /// <summary>Quanto a cabeça está inclinada, em graus (positivo = olhando para baixo).</summary>
        public float Pitch => _pitch;

        public Vector3 PlanarForward
        {
            get
            {
                var f = Vector3.ProjectOnPlane(_head.forward, Vector3.up);
                return f.sqrMagnitude < 1e-6f ? transform.forward : f.normalized;
            }
        }

        public Vector3 AimOrigin => _head.position;
        public Vector3 AimDirection => _head.forward;

        public void Follow(IPlayer player)
        {
            _player = player;
            if (player == null) return;
            transform.rotation = Quaternion.Euler(0f, player.Body.eulerAngles.y, 0f);
            Snap();
        }

        public void Snap()
        {
            if (_player == null || _player.Body == null) return;
            transform.position = _player.Body.position;
            _eyeY = transform.position.y;
        }

        private void LateUpdate()
        {
            if (_player == null || _player.Body == null) return;
            // Sem balanço de cabeça: x e z seguem o corpo exatos; só a altura é suavizada.
            var body = _player.Body.position;
            _eyeY = SmoothEye(_eyeY, body.y, Time.deltaTime);
            transform.position = new Vector3(body.x, _eyeY, body.z);

            var look = _game != null && _game.Input != null ? _game.Input.Frame.Look : Vector2.zero;
#if UNITY_EDITOR
            // No editor não há sensor: até o óculos usa o Look direto.
            var smooth = true;
#else
            var smooth = !Goggles;
#endif
            if (smooth)
            {
                // O Look vira cabeça, contínuo: giro no corpo, inclinação só na cabeça, com limite.
                transform.Rotate(0f, look.x * Time.deltaTime, 0f, Space.World);
                _pitch = Mathf.Clamp(_pitch - look.y * Time.deltaTime, -MaxPitch, MaxPitch);
                _head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
            else transform.Rotate(0f, StepTurn(look.x, ref _snapReady), 0f, Space.World);
        }

        /// <summary>Altura suavizada do pivô: aproxima de target em EyeSmoothSeconds, sem passar de EyeMaxLag de distância.</summary>
        public static float SmoothEye(float current, float target, float dt)
        {
            var k = 1f - Mathf.Exp(-Mathf.Max(dt, 0f) / EyeSmoothSeconds);
            var y = Mathf.Lerp(current, target, k);
            return Mathf.Clamp(y, target - EyeMaxLag, target + EyeMaxLag);
        }

        /// <summary>
        /// Giro em degraus: passou de 60 graus/s, gira 30 de uma vez; só gira de novo depois que o Look voltar a menos de 20.
        /// Devolve quantos graus girar neste quadro.
        /// </summary>
        public static float StepTurn(float lookX, ref bool ready)
        {
            var speed = Mathf.Abs(lookX);
            if (speed < SnapRelease) ready = true;
            if (!ready || speed <= SnapTrigger) return 0f;
            ready = false;
            return Mathf.Sign(lookX) * SnapDegrees;
        }
    }
}
