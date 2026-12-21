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
        private const float SnapDegrees = 30f;
        private const float DeadZone = 0.2f;
        private const float StrideMeters = 0.7f;
        private const float MouseDegreesPerPixel = 0.15f;
        private const float StickYawSpeed = 90f;
        private const float StickPitchSpeed = 60f;

        private CharacterController _body;
        private ComfortVignette _vignette;
        private AudioSource _feet;
        private AudioClip _step;
        private SnapTurn _snap;
        private float _radius = 20f;
        private float _walked;
        private Vector2 _look;

        public Transform Head { get; private set; }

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
            transform.position = position;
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
            _feet.volume = 0.35f;
            _step = SoundSynth.Footstep();
        }

        private void Update()
        {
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

            var velocity = Locomotion.PlanarVelocity(PlayerInput.Move, Head.eulerAngles.y, WalkSpeed, DeadZone);
            var before = transform.position;
            _body.SimpleMove(velocity);
            var clamped = Locomotion.ClampToRadius(transform.position, _radius);
            if (clamped != transform.position) ResetTo(clamped, _radius);

            _vignette.SetStrength(velocity.magnitude / WalkSpeed);
            Footsteps(Vector3.Distance(before, transform.position));
        }

        private void Footsteps(float distance)
        {
            _walked += distance;
            if (_walked < StrideMeters) return;
            _walked = 0f;
            _feet.pitch = Random.Range(0.85f, 1.15f);
            _feet.PlayOneShot(_step);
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
