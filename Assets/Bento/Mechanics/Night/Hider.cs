using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Cervo tímido de esconde-esconde: foge para o próximo esconderijo e, no último, vira amigo.</summary>
    public sealed class Hider : MechanicBehaviour
    {
        private const float DefaultNearM = 3.5f;
        private const float DefaultSpeedMps = 7f;
        private const string DefaultSpots = "8:0|8:8|0:8";
        private const float CrouchScaleY = 0.8f;
        private const float StandScaleY = 1f;
        private const float StandLerpPerS = 8f;
        private const float ArriveM = 0.1f;
        private const float FollowDistanceM = 2f;
        private const float FollowSlackM = 0.4f;
        private const float FollowSpeedFactor = 0.6f;
        private const float HopHeightM = 0.25f;
        private const float HopHz = 1.6f;

        private readonly List<Vector3> _spots = new List<Vector3>();
        private float _near;
        private float _speed;
        private int _next;
        private Vector3 _target;
        private Transform _visual;
        private float _hopClock;

        /// <summary>Quantas vezes o cervo foi achado.</summary>
        public int Found { get; private set; }
        /// <summary>Verdadeiro enquanto ele corre para o esconderijo.</summary>
        public bool Running { get; private set; }
        /// <summary>Verdadeiro depois de achado no último esconderijo.</summary>
        public bool Friend { get; private set; }
        /// <summary>Quantos esconderijos existem.</summary>
        public int SpotCount => _spots.Count;

        protected override void OnInit(Params args)
        {
            _near = Mathf.Max(0.5f, args.GetFloat("near", DefaultNearM));
            _speed = Mathf.Max(0.5f, args.GetFloat("speed", DefaultSpeedMps));
            ParseSpots(args.GetString("spots", DefaultSpots));
            BuildVisual();
        }

        public override bool Answers(string goal) =>
            GoalKey.Matches(goal, "collect:found") && !Friend && !Running;

        private void ParseSpots(string text)
        {
            var start = transform.position;
            foreach (var item in text.Split('|'))
            {
                var parts = item.Split(':');
                if (parts.Length != 2) continue;
                if (!float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x)) continue;
                if (!float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z)) continue;
                _spots.Add(start + new Vector3(x, 0f, z));
            }
        }

        // O Cervo Dourado da história: pelo de ouro brilhante; chifres, pintas e rabinho com luz suave (a fase é de noite).
        private static readonly Color GoldFur = new Color(0.98f, 0.76f, 0.24f);
        private static readonly Color GoldLight = new Color(1f, 0.93f, 0.62f);
        private static readonly Color GoldHorn = new Color(1f, 0.86f, 0.42f);

        private void BuildVisual()
        {
            var fur = GoldFur;
            var light = GoldLight;
            var horn = GoldHorn;
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _visual.localScale = new Vector3(1f, CrouchScaleY, 1f);
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0f, 0.7f, 0f), new Vector3(0.5f, 0.45f, 0.9f), fur);       // corpo
            var neck = Art.Part(PrimitiveType.Capsule, _visual, new Vector3(0f, 1f, 0.38f), new Vector3(0.16f, 0.25f, 0.16f), fur);
            neck.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0f, 1.18f, 0.5f), new Vector3(0.24f, 0.22f, 0.32f), fur);   // cabeça
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0f, 1.15f, 0.66f), new Vector3(0.1f, 0.08f, 0.1f), new Color(0.2f, 0.12f, 0.1f)); // focinho
            foreach (var side in new[] { -1f, 1f })
            {
                foreach (var z in new[] { 0.28f, -0.28f })
                    Art.Part(PrimitiveType.Cylinder, _visual, new Vector3(side * 0.16f, 0.27f, z), new Vector3(0.07f, 0.27f, 0.07f), fur); // patas
                var h1 = Art.Part(PrimitiveType.Cylinder, _visual, new Vector3(side * 0.1f, 1.38f, 0.46f), new Vector3(0.03f, 0.1f, 0.03f), horn);
                h1.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 15f);
                var h2 = Art.Part(PrimitiveType.Cylinder, _visual, new Vector3(side * 0.18f, 1.5f, 0.46f), new Vector3(0.025f, 0.07f, 0.025f), horn);
                h2.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 40f);
                var h3 = Art.Part(PrimitiveType.Cylinder, _visual, new Vector3(side * 0.12f, 1.5f, 0.46f), new Vector3(0.022f, 0.05f, 0.022f), horn);
                h3.transform.localRotation = Quaternion.Euler(0f, 0f, side * 5f);
                Art.Part(PrimitiveType.Sphere, _visual, new Vector3(side * 0.07f, 1.3f, 0.46f), new Vector3(0.06f, 0.1f, 0.05f), fur); // orelha
            }
            Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0f, 0.85f, -0.48f), new Vector3(0.14f, 0.14f, 0.12f), Color.white);  // rabinho
            var spots = new[] { new Vector3(0.1f, 0.93f, 0.1f), new Vector3(-0.12f, 0.92f, -0.1f), new Vector3(0.05f, 0.93f, -0.25f), new Vector3(-0.08f, 0.93f, 0.25f) };
            foreach (var spot in spots) Art.Part(PrimitiveType.Sphere, _visual, spot, new Vector3(0.1f, 0.04f, 0.1f), light);
            Gild(_visual, fur, light, horn);
        }

        // Troca só o acabamento (mesmas peças, materiais compartilhados): ouro metálico no pelo, brilho no resto claro.
        private static void Gild(Transform visual, Color fur, Color light, Color horn)
        {
            if (ToyLook.Off) return;
            var gold = ToyLook.Paint(fur, ToyLook.Finish.Metal, ToyLook.Kind.Plastic, true);
            var glow = ToyLook.Paint(light, ToyLook.Finish.Emissive, ToyLook.Kind.Plastic, true);
            var glowHorn = ToyLook.Paint(horn, ToyLook.Finish.Emissive, ToyLook.Kind.Plastic, true);
            foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>())
            {
                var color = renderer.sharedMaterial != null ? renderer.sharedMaterial.color : Color.black;
                if (Same(color, fur)) renderer.sharedMaterial = gold;
                else if (Same(color, light) || Same(color, Color.white)) renderer.sharedMaterial = glow;
                else if (Same(color, horn)) renderer.sharedMaterial = glowHorn;
            }
        }

        private static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f;

        private void Update()
        {
            var target = Running || Friend ? StandScaleY : CrouchScaleY;
            var s = _visual.localScale;
            s.y = Mathf.Lerp(s.y, target, StandLerpPerS * Time.deltaTime);
            _visual.localScale = s;

            if (Running) { Run(); return; }
            if (Friend) { Follow(); return; }
            if (PlayerWithin(transform.position, _near)) Discover();
        }

        private void Discover()
        {
            Found++;
            Game.Audio.Play(Cue.BubblePop, transform.position);
            Game.Events.Publish(new Collected { Kind = "found", Amount = 1, Position = transform.position });
            if (_next < _spots.Count)
            {
                _target = _spots[_next++];
                Running = true;
                return;
            }
            Friend = true;
            Game.Events.Publish(new Signal { Name = "deer_friend" });
        }

        private void Run()
        {
            var delta = _target - transform.position;
            delta.y = 0f;
            var step = _speed * Time.deltaTime;
            if (delta.magnitude <= Mathf.Max(step, ArriveM))
            {
                transform.position = new Vector3(_target.x, transform.position.y, _target.z);
                Running = false;
                return;
            }
            transform.position += delta.normalized * step;
            transform.rotation = Quaternion.LookRotation(delta.normalized);
        }

        private void Follow()
        {
            _hopClock += Time.deltaTime * HopHz;
            _visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_hopClock * Mathf.PI)) * HopHeightM, 0f);
            if (Player == null) return;
            var delta = Player.Body.position - transform.position;
            delta.y = 0f;
            if (delta.magnitude <= FollowDistanceM + FollowSlackM) return;
            transform.position += delta.normalized * (_speed * FollowSpeedFactor * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(delta.normalized);
        }
    }
}
