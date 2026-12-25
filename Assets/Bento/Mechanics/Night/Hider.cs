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
        // Vida (cartão 101): o cervo macio respira, espia, mexe orelha e rabo e troca as patas quando corre.
        private const float BreatheFraction = 0.04f;     // quanto o corpo enche (fração do tamanho)
        private const float BreatheHz = 0.35f;
        private const float PeekDeg = 22f;               // escondido, vira a cabeça para os lados espiando
        private const float PeekHz = 0.18f;
        private const float NodDeg = 5f;
        private const float EarFlickDeg = 22f;
        private const float EarFlickEveryS = 2.2f;
        private const float EarFlickS = 0.28f;
        private const float TailWagDeg = 18f;
        private const float TailCalmHz = 0.6f;
        private const float TailHappyHz = 3f;            // amigo: rabinho rápido
        private const float StrideDeg = 32f;             // abertura da pata na corrida
        private const float StrideHz = 3.4f;
        private const float StrideBlendPerS = 8f;        // quão rápido entra e sai do passo
        private const float MovedMPerS = 0.05f;          // mais rápido que isto (m/s): está andando; por velocidade, vale em qualquer taxa de quadros

        private readonly List<Vector3> _spots = new List<Vector3>();
        private float _near;
        private float _speed;
        private int _next;
        private Vector3 _target;
        private Transform _visual;
        private float _hopClock;
        private bool _alive;
        private Transform _body, _head, _tail;
        private Vector3 _bodyRest;
        private readonly Transform[] _ears = new Transform[2];
        private readonly Quaternion[] _earRest = new Quaternion[2];
        private readonly Transform[] _legs = new Transform[4];
        private float _stride;
        private Vector3 _lastPosition;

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
            if (Vida.On) { BuildSoft(fur, light, horn); return; }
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

        // Cervo macio: mesmas medidas e cores, em peças redondas; cabeça, orelhas, rabo e patas em pivôs para se mexerem.
        private void BuildSoft(Color fur, Color light, Color horn)
        {
            // Mesmos acabamentos do cervo antigo (materiais compartilhados): ouro no pelo, luz suave no claro e no chifre.
            var gold = ToyLook.Paint(fur, ToyLook.Finish.Metal, ToyLook.Kind.Plastic, true);
            var glow = ToyLook.Paint(light, ToyLook.Finish.Emissive, ToyLook.Kind.Plastic, true);
            var glowHorn = ToyLook.Paint(horn, ToyLook.Finish.Emissive, ToyLook.Kind.Plastic, true);
            var dark = new Color(0.2f, 0.12f, 0.1f);

            _body = Finish(Shapes.Ball(_visual, new Vector3(0f, 0.7f, 0f), new Vector3(0.5f, 0.45f, 0.9f), fur, true), gold);
            _bodyRest = _body.localScale;
            // Peito e pintas não se mexem: um grupo, uma malha.
            var coat = Pivot("Coat", Vector3.zero);
            Finish(Shapes.Ball(coat, new Vector3(0f, 0.64f, 0.2f), new Vector3(0.36f, 0.34f, 0.46f), light), glow);   // peito claro
            var spots = new[] { new Vector3(0.1f, 0.91f, 0.1f), new Vector3(-0.12f, 0.9f, -0.1f), new Vector3(0.05f, 0.91f, -0.25f), new Vector3(-0.08f, 0.91f, 0.25f) };
            foreach (var spot in spots) Finish(SoftBits.Ball(coat, spot, new Vector3(0.11f, 0.05f, 0.11f), light, SoftBits.TinySides), glow);
            Art.Merge(coat, "hider-coat");

            // Cabeça e pescoço num pivô na base do pescoço: é ele que espia e balança.
            var neck = new Vector3(0f, 0.78f, 0.27f);
            _head = Pivot("Head", neck);
            // A cara inteira (menos as orelhas, que mexem) vira uma malha por cor.
            var face = new GameObject("Face").transform;
            face.SetParent(_head, false);
            var limb = Finish(Shapes.Limb(face, new Vector3(0f, 1.227f, 0.486f) - neck, 0.5f, 0.07f, 0.1f, fur), gold);
            limb.localRotation = Quaternion.Euler(25f, 0f, 0f);
            Finish(Shapes.Ball(face, new Vector3(0f, 1.19f, 0.5f) - neck, new Vector3(0.28f, 0.26f, 0.36f), fur, true), gold);
            Finish(SoftBits.Ball(face, new Vector3(0f, 1.14f, 0.64f) - neck, new Vector3(0.15f, 0.12f, 0.15f), light), glow);  // focinho claro
            SoftBits.Ball(face, new Vector3(0f, 1.16f, 0.715f) - neck, new Vector3(0.07f, 0.05f, 0.05f), dark, SoftBits.TinySides);
            var tine = RoundMesh.Lathe(new[] { new Vector2(0.02f, 0f), new Vector2(0.013f, 0.75f), new Vector2(0.018f, 0.9f), new Vector2(0f, 1f) }, 6);
            foreach (var side in new[] { -1f, 1f })
            {
                var i = side < 0f ? 0 : 1;
                // Olhão escuro com brilho: cara de bicho manso.
                SoftBits.Ball(face, new Vector3(side * 0.105f, 1.23f, 0.6f) - neck, new Vector3(0.06f, 0.075f, 0.06f), dark);
                SoftBits.Ball(face, new Vector3(side * 0.118f, 1.25f, 0.625f) - neck, Vector3.one * 0.022f, Color.white, SoftBits.TinySides);
                _ears[i] = Finish(SoftBits.Ball(_head, new Vector3(side * 0.13f, 1.3f, 0.44f) - neck, new Vector3(0.07f, 0.13f, 0.04f), fur), gold);
                _ears[i].localRotation = Quaternion.Euler(0f, 0f, -side * 40f);
                _earRest[i] = _ears[i].localRotation;
                Tine(tine, face, new Vector3(side * 0.07f, 1.29f, 0.46f) - neck, 0.24f, -side * 18f, horn, glowHorn);
                Tine(tine, face, new Vector3(side * 0.11f, 1.41f, 0.46f) - neck, 0.13f, -side * 58f, horn, glowHorn);
                Tine(tine, face, new Vector3(side * 0.13f, 1.47f, 0.46f) - neck, 0.09f, side * 12f, horn, glowHorn);
            }
            Art.Merge(face, "hider-face");

            // Patas: pivô no quadril, fina embaixo, com casco escuro.
            var n = 0;
            foreach (var side in new[] { -1f, 1f })
                foreach (var z in new[] { 0.28f, -0.28f })
                {
                    var leg = Pivot("Leg", new Vector3(side * 0.16f, 0.56f, z));
                    Finish(Shapes.Limb(leg, Vector3.zero, 0.5f, 0.055f, 0.032f, fur), gold);
                    SoftBits.Ball(leg, new Vector3(0f, -0.515f, 0.012f), new Vector3(0.085f, 0.09f, 0.105f), dark);
                    _legs[n++] = leg;
                }

            _tail = Pivot("Tail", new Vector3(0f, 0.82f, -0.42f));
            Finish(SoftBits.Ball(_tail, new Vector3(0f, 0.04f, -0.06f), new Vector3(0.14f, 0.16f, 0.12f), Color.white), glow);
            _lastPosition = transform.position;
            _alive = true;
        }

        private Transform Pivot(string name, Vector3 at)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_visual, false);
            pivot.localPosition = at;
            return pivot;
        }

        private static Transform Finish(GameObject part, Material material)
        {
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        // Galho do chifre: a malha tem 1 m, esticada para length e inclinada tilt graus para o lado.
        private static void Tine(Mesh mesh, Transform parent, Vector3 at, float length, float tilt, Color color, Material material)
        {
            var t = Finish(Art.Soft(mesh, parent, at, color), material);
            t.localScale = new Vector3(1f, length, 1f);
            t.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        // Só contas e transforms guardados: nada é criado por quadro.
        private void Life()
        {
            var t = Time.time;
            var slack = MovedMPerS * Time.deltaTime;
            var moved = (transform.position - _lastPosition).sqrMagnitude > slack * slack;
            _lastPosition = transform.position;
            _stride = Mathf.MoveTowards(_stride, moved ? 1f : 0f, StrideBlendPerS * Time.deltaTime);
            var still = 1f - _stride;

            var b = Mathf.Sin(t * BreatheHz * Mathf.PI * 2f) * BreatheFraction * still;
            _body.localScale = new Vector3(_bodyRest.x * (1f + b), _bodyRest.y * (1f + b), _bodyRest.z * (1f - b * 0.4f));

            // Escondido espia para os lados; correndo, a cabeça só acompanha o passo.
            var peek = Friend ? 0.3f : 1f;
            var step = Mathf.Sin(t * StrideHz * Mathf.PI * 2f);
            _head.localRotation = Quaternion.Euler(
                Mathf.Sin(t * PeekHz * 2.3f * Mathf.PI * 2f) * NodDeg * still + step * NodDeg * _stride,
                Mathf.Sin(t * PeekHz * Mathf.PI * 2f) * PeekDeg * peek * still, 0f);

            var beat = t / EarFlickEveryS;
            var which = Mathf.FloorToInt(beat) & 1;
            var into = (beat - Mathf.Floor(beat)) * EarFlickEveryS;
            var flick = into < EarFlickS ? Mathf.Sin(into / EarFlickS * Mathf.PI) * EarFlickDeg : 0f;
            for (var i = 0; i < 2; i++) _ears[i].localRotation = _earRest[i] * Quaternion.Euler(i == which ? -flick : 0f, 0f, 0f);

            _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * (Friend ? TailHappyHz : TailCalmHz) * Mathf.PI * 2f) * TailWagDeg, 0f);

            // Trote: patas em diagonal juntas (0 e 3, 1 e 2).
            var swing = step * StrideDeg * _stride;
            _legs[0].localRotation = _legs[3].localRotation = Quaternion.Euler(swing, 0f, 0f);
            _legs[1].localRotation = _legs[2].localRotation = Quaternion.Euler(-swing, 0f, 0f);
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

            if (_alive) Life();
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
