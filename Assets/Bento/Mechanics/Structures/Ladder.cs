using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Escada, rede ou corda de subir: segura a criança e a leva para cima ou para baixo.</summary>
    public sealed class Ladder : MechanicBehaviour
    {
        private const float ClimbSpeed = 2.2f;       // m/s
        private const float GrabRadius = 0.7f;       // m do pé em que a criança agarra andando
        private const float FallGrabHalfWidth = 0.6f;// m de cada lado em que agarra caindo
        private const float FallGrabDepth = 0.45f;   // m à frente e atrás em que agarra caindo
        private const float FootBelow = 0.3f;        // m abaixo do pé que ainda conta como "no pé"
        private const float FootAbove = 0.6f;        // m acima do pé que ainda conta como "no pé"
        private const float StandOff = 0.25f;        // m que a criança fica à frente da escada
        private const float TopStep = 0.5f;          // m adiante, em cima, onde solta
        private const float TopLift = 0.05f;         // m acima do topo ao soltar, para não afundar
        private const float PushThreshold = 0.3f;    // quanto do direcional vale como "para a frente"
        private const float JumpBack = 3f;           // m/s para trás ao pular
        private const float JumpUp = 4f;             // m/s para cima ao pular
        private const float RegrabSeconds = 0.5f;    // s sem agarrar de novo depois de soltar

        private float _height = 4f;
        private float _y;                            // altura da criança na escada, em metros desde o pé
        private float _cooldown;

        /// <summary>Verdadeiro enquanto a escada segura a criança.</summary>
        public bool Climbing { get; private set; }

        protected override void OnInit(Params args)
        {
            _height = Mathf.Max(1f, args.GetFloat("h", 4f));
            transform.Rotate(0f, args.GetFloat("yaw", 0f), 0f);
            Build(args.GetString("look", "ladder"));
        }

        private void Build(string look)
        {
            var wood = new Color(0.62f, 0.42f, 0.2f);
            var rope = new Color(0.85f, 0.75f, 0.5f);
            switch (look)
            {
                case "net":
                    for (var i = 0; i <= Mathf.RoundToInt(_height / 0.4f); i++)
                        Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, i * 0.4f, 0f), new Vector3(1.2f, 0.05f, 0.05f), rope);
                    for (var i = -2; i <= 2; i++)
                        Art.Part(PrimitiveType.Cube, transform, new Vector3(i * 0.3f, _height * 0.5f, 0f), new Vector3(0.05f, _height, 0.05f), rope);
                    break;
                case "rope":
                    Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, _height * 0.5f, 0f), new Vector3(0.12f, _height * 0.5f, 0.12f), rope);
                    for (var i = 1; i < Mathf.FloorToInt(_height / 0.5f); i++)
                        Art.Part(PrimitiveType.Sphere, transform, new Vector3(0f, i * 0.5f, 0f), new Vector3(0.22f, 0.22f, 0.22f), wood);
                    break;
                default:
                    for (var side = -1; side <= 1; side += 2)
                        Art.Part(PrimitiveType.Cube, transform, new Vector3(side * 0.3f, _height * 0.5f, 0f), new Vector3(0.08f, _height, 0.08f), wood);
                    for (var i = 1; i <= Mathf.FloorToInt(_height / 0.4f); i++)
                        Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, i * 0.4f - 0.2f, 0f), new Vector3(0.6f, 0.06f, 0.06f), wood);
                    break;
            }
        }

        private void Update()
        {
            if (Player == null) return;
            _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);
            var input = Game.Input != null ? Game.Input.Frame : default;

            if (Climbing)
            {
                if (!Player.Held) { Climbing = false; return; } // outra peça assumiu a criança
                Climb(input);
            }
            else if (_cooldown <= 0f && !Player.Held && CanGrab(input))
            {
                Grab();
            }
        }

        /// <summary>No pé, andando contra a escada; ou caindo rente a ela.</summary>
        private bool CanGrab(InputFrame input)
        {
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (Player.Grounded)
            {
                var flat = new Vector2(local.x, local.z).magnitude;
                return input.Move.y > PushThreshold && flat < GrabRadius && local.z < 0.3f
                    && local.y > -FootBelow && local.y < FootAbove;
            }
            return Player.Velocity.y < 0f && Mathf.Abs(local.x) <= FallGrabHalfWidth && Mathf.Abs(local.z) <= FallGrabDepth
                && local.y > FootAbove && local.y < _height;
        }

        private void Grab()
        {
            _y = Mathf.Clamp(transform.InverseTransformPoint(Player.Body.position).y, 0f, _height);
            Climbing = true;
            Game.Audio.Play(Cue.Grab, Player.Body.position, 0.6f);
            Player.Held = true;
            Player.Body.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
            Place(_y);
        }

        private void Climb(InputFrame input)
        {
            if (input.JumpPressed)
            {
                Release();
                Player.Launch(-transform.forward * JumpBack + Vector3.up * JumpUp);
                return;
            }
            var dir = input.Move.y > PushThreshold ? 1f : input.Move.y < -PushThreshold ? -1f : 0f;
            if (dir != 0f && Mathf.Floor(_y / 0.45f) != Mathf.Floor((_y + dir * ClimbSpeed * Time.deltaTime) / 0.45f)) Game.Audio.Play(Cue.Climb, Player.Body.position, 0.5f);
            _y += dir * ClimbSpeed * Time.deltaTime;
            if (_y >= _height)
            {
                Release();
                Player.Body.position = transform.TransformPoint(new Vector3(0f, _height + TopLift, TopStep));
                Physics.SyncTransforms();
                Player.Launch(Vector3.zero);
            }
            else if (_y <= 0f && dir < 0f)
            {
                Release();
                Place(0f);
                Player.Launch(Vector3.zero);
            }
            else Place(_y);
        }

        private void Place(float y)
        {
            Player.Body.position = transform.TransformPoint(new Vector3(0f, y, -StandOff));
            (Player as PlayerMotor)?.Avatar.HoldAt(Player.Body.position, true); // sobe mão a mão
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        private void Release()
        {
            Climbing = false;
            _cooldown = RegrabSeconds;
            if (Player != null) Player.Held = false;
        }

        private void OnDestroy()
        {
            if (Climbing && Player != null) Player.Held = false;
            Climbing = false;
        }
    }
}
