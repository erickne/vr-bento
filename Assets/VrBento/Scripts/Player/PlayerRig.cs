using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace VrBento
{
    /// <summary>Corpo da criança: cabeça pelo sensor do celular, andar pelo joystick.</summary>
    public sealed class PlayerRig : MonoBehaviour
    {
        // Conforto: devagar, sem aceleração lateral brusca e sem giro contínuo.
        private const float EyeHeight = 1.1f;
        private const float WalkSpeed = 1.6f;
        private const float RunSpeed = 3f;
        private const float SnapDegrees = 30f;
        private const float DeadZone = 0.2f;
        private const float WalkStride = 0.7f;
        private const float RunStride = 1f;
        private const float MouseDegreesPerPixel = 0.15f;
        private const float StickYawSpeed = 90f;
        private const float StickPitchSpeed = 60f;

        private CharacterController _body;
        private ComfortVignette _vignette;
        private AudioSource _feet;
        private AudioClip[] _steps;
        private int _stepCount;
        private SnapTurn _snap;
        private float _radius = 20f;
        private float _walked;
        private Vector2 _look;

        public Transform Head { get; private set; }

        /// <summary>Durante as cenas: a criança só olha, não anda nem gira.</summary>
        public bool Frozen { get; set; }

        public static PlayerRig Create(Transform parent)
        {
            var rig = new GameObject("Player").AddComponent<PlayerRig>();
            rig.transform.SetParent(parent);
            rig.Setup();
            return rig;
        }

        public void ResetTo(Vector3 position, float radius)
        {
            _radius = radius;
            _body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            _body.enabled = true;
        }

        private void Setup()
        {
            _body = gameObject.AddComponent<CharacterController>();
            _body.height = 1.3f;
            _body.radius = 0.3f;
            _body.center = new Vector3(0f, 0.65f, 0f);

            var offset = new GameObject("EyeOffset").transform;
            offset.SetParent(transform, false);
            offset.localPosition = new Vector3(0f, EyeHeight, 0f);

            // Reaproveita a câmera da cena, se houver.
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Head") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            Head = cam.transform;
            Head.SetParent(offset, false);
            Head.localPosition = Vector3.zero;
            Head.localRotation = Quaternion.identity;

#if !UNITY_EDITOR
            if (!CardboardSession.IsTablet)
            {
                var driver = cam.gameObject.AddComponent<TrackedPoseDriver>();
                driver.trackingType = TrackedPoseDriver.TrackingType.RotationOnly;
                var action = new InputAction("HeadRotation", binding: "<XRHMD>/centerEyeRotation");
                action.Enable();
                driver.rotationInput = new InputActionProperty(action);
            }
#endif

            _vignette = ComfortVignette.Create(Head);
            _feet = gameObject.AddComponent<AudioSource>();
            _steps = SoundSynth.GrassSteps();
        }

        private void Update()
        {
            if (Frozen) return;
#if UNITY_EDITOR
            MouseLook();
#endif
            if (CardboardSession.IsTablet)
            {
                StickLook();
            }
            else
            {
                var turn = _snap.Step(PlayerInput.Turn, SnapDegrees);
                if (turn != 0f) transform.RotateAround(Head.position, Vector3.up, turn);
            }

            var velocity = Locomotion.PlanarVelocity(PlayerInput.Move, Head.eulerAngles.y,
                PlayerInput.Run ? RunSpeed : WalkSpeed, DeadZone);
            var before = transform.position;
            _body.SimpleMove(velocity);
            var clamped = Locomotion.ClampToRadius(transform.position, _radius);
            if (clamped != transform.position) ResetTo(clamped, _radius);

            // Correndo, as bordas escurecem por inteiro; andando, só um pouco.
            _vignette.SetStrength(velocity.magnitude / RunSpeed);
            Footsteps(Vector3.Distance(before, transform.position), velocity.magnitude > WalkSpeed + 0.1f);
        }

        private void Footsteps(float distance, bool running)
        {
            _walked += distance;
            if (_walked < (running ? RunStride : WalkStride)) return;
            _walked = 0f;
            // Alterna as variações e os pés, para não soar como metrônomo.
            _feet.pitch = Random.Range(0.9f, 1.1f);
            _feet.panStereo = _stepCount % 2 == 0 ? -0.15f : 0.15f;
            _feet.PlayOneShot(_steps[_stepCount++ % _steps.Length], running ? 0.7f : 0.45f);
        }

        private void MouseLook()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.isPressed) return;
            Look(mouse.delta.ReadValue() * MouseDegreesPerPixel);
        }

        /// <summary>Tablet: analógico direito gira a câmera, como no Roblox.</summary>
        private void StickLook()
        {
            var stick = PlayerInput.Look;
            if (stick.magnitude < DeadZone) return;
            Look(new Vector2(stick.x * StickYawSpeed, stick.y * StickPitchSpeed) * Time.deltaTime);
        }

        private void Look(Vector2 delta)
        {
            _look = new Vector2(_look.x + delta.x, Mathf.Clamp(_look.y - delta.y, -80f, 80f));
            Head.localRotation = Quaternion.Euler(_look.y, _look.x, 0f);
        }
    }
}
