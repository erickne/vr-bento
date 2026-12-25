using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Cercadinho: recebe os bichos que estão na bolha e os deixa felizes lá dentro.</summary>
    public sealed class Pen : MechanicBehaviour
    {
        private const float DefaultRadiusM = 2.5f;
        private const float DeliverMarginM = 1f;   // a bolha só precisa chegar perto da cerca
        private const int PostCount = 12;
        private const float PostHeightM = 0.5f;
        // Cercadinho macio (cartão 101): estacas de torno, duas cordas, portão com placa de patinha e bandeirinhas.
        private const float PostRadiusM = 0.07f;
        private const float RopeRadiusM = 0.022f;
        private const float RopeLowM = 0.2f, RopeHighM = 0.38f;
        private const float GateHalfWidthM = 0.55f;
        private const float GatePostHeightM = 1.35f;
        private const float GateAngleDeg = 270f;       // portão virado para -Z, de onde a câmera costuma olhar
        private const float FlagWidthM = 0.42f, FlagHeightM = 0.26f, FlagWaveM = 0.05f;
        private const float SignSquash = 0.8f;         // a placa amassa quando chega um bicho

        private float _radius;
        private CreatureIndex _index;

        protected override void OnInit(Params args)
        {
            _radius = Mathf.Max(0.5f, args.GetFloat("radius", DefaultRadiusM));
            var straw = new Color(0.95f, 0.82f, 0.35f);
            var wood = new Color(0.45f, 0.28f, 0.14f);
            if (Vida.On) { BuildSoft(straw, wood); return; }

            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.02f, 0f), new Vector3(_radius * 2f, 0.02f, _radius * 2f), straw);
            for (var i = 0; i < PostCount; i++)
            {
                var angle = i * Mathf.PI * 2f / PostCount;
                var at = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * _radius;
                at.y = PostHeightM * 0.5f;
                Art.Part(PrimitiveType.Cylinder, transform, at, new Vector3(0.14f, PostHeightM * 0.5f, 0.14f), wood);
            }
        }

        private Balanco _sign;

        private void BuildSoft(Color straw, Color wood)
        {
            var rope = new Color(0.93f, 0.87f, 0.7f);
            var r = _radius;
            // Chão de palha: disco baixo de borda redonda, com um monte de feno e uma tigela d'água no fundo.
            Art.Soft(RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(r, 0f), new Vector2(r + 0.03f, 0.025f), new Vector2(r - 0.05f, 0.045f), new Vector2(0f, 0.045f) }, 24),
                transform, Vector3.zero, straw);
            Art.Soft(RoundMesh.Dome(0.32f, 0.2f), transform, Polar(60f, r * 0.72f, 0.03f), new Color(0.88f, 0.7f, 0.25f));
            var bowl = Polar(120f, r * 0.72f, 0.04f);
            Art.Soft(RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.21f, 0.1f), new Vector2(0.21f, 0.1f), new Vector2(0.17f, 0.1f), new Vector2(0.15f, 0.07f), new Vector2(0f, 0.07f) }),
                transform, bowl, new Color(0.9f, 0.3f, 0.3f));
            Art.Soft(RoundMesh.Dome(0.16f, 0.02f), transform, bowl + Vector3.up * 0.07f, new Color(0.45f, 0.75f, 1f));

            // Estacas: a do portão sai e entram duas altas, uma de cada lado.
            var gate = Mathf.Asin(Mathf.Min(0.9f, GateHalfWidthM / r)) * Mathf.Rad2Deg;
            var angles = new System.Collections.Generic.List<float>();
            for (var i = 0; i < PostCount; i++)
            {
                var deg = i * 360f / PostCount;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, GateAngleDeg)) > gate + 4f) angles.Add(deg);
            }
            var post = Post(PostHeightM + 0.06f);
            var shortPost = Post(PostHeightM - 0.02f);
            for (var i = 0; i < angles.Count; i++) Art.Soft(i % 2 == 0 ? post : shortPost, transform, Polar(angles[i], r, 0f), wood);
            var tall = Post(GatePostHeightM);
            Art.Soft(tall, transform, Polar(GateAngleDeg - gate, r, 0f), wood);
            Art.Soft(tall, transform, Polar(GateAngleDeg + gate, r, 0f), wood);

            // Cordas: um trecho reto de estaca a estaca, em duas alturas, sem fechar o portão.
            angles.Insert(0, GateAngleDeg - gate);
            angles.Add(GateAngleDeg + gate);
            angles.Sort((a, b) => Mathf.Repeat(a - GateAngleDeg - gate, 360f).CompareTo(Mathf.Repeat(b - GateAngleDeg - gate, 360f)));
            for (var i = 0; i + 1 < angles.Count; i++)
                foreach (var y in new[] { RopeLowM, RopeHighM })
                {
                    Vector3 a = Polar(angles[i], r, y), b = Polar(angles[i + 1], r, y);
                    var length = Vector3.Distance(a, b);
                    var piece = Art.Soft(RoundMesh.Lathe(new[] { new Vector2(RopeRadiusM, 0f), new Vector2(RopeRadiusM, length) }, 6), transform, a, rope);
                    piece.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                }
            Art.Merge(transform, "pen-" + Mathf.RoundToInt(r * 100f));

            // Portão: travessa com a placa da patinha (amassa quando chega um bicho) e duas bandeirinhas de pano.
            var mid = Polar(GateAngleDeg, r, GatePostHeightM - 0.14f);
            var outward = Polar(GateAngleDeg, 1f, 0f);
            var sign = new GameObject("Sign").transform;
            sign.SetParent(transform, false);
            sign.localPosition = mid;
            sign.localRotation = Quaternion.LookRotation(outward);
            var span = Vector3.Distance(Polar(GateAngleDeg - gate, r, 0f), Polar(GateAngleDeg + gate, r, 0f));
            Art.Soft(RoundMesh.SoftBox(new Vector3(span + 0.2f, 0.14f, 0.1f), 0.05f), sign, Vector3.zero, wood);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.46f, 0.4f, 0.07f), 0.1f), sign, new Vector3(0f, -0.2f, 0.03f), new Color(1f, 0.93f, 0.75f));
            var pink = new Color(1f, 0.5f, 0.62f);
            SoftBits.Ball(sign, new Vector3(0f, -0.25f, 0.07f), new Vector3(0.17f, 0.14f, 0.04f), pink);
            foreach (var x in new[] { -0.11f, 0f, 0.11f })
                SoftBits.Ball(sign, new Vector3(x, -0.12f + (x == 0f ? 0.03f : 0f), 0.07f), new Vector3(0.075f, 0.085f, 0.04f), pink, SoftBits.TinySides);
            Art.Merge(sign);
            _sign = Balanco.On(sign);
            var colors = new[] { new Color(0.95f, 0.3f, 0.3f), new Color(0.3f, 0.6f, 0.95f) };
            for (var i = 0; i < 2; i++)
            {
                var top = Polar(GateAngleDeg + (i == 0 ? -gate : gate), r, GatePostHeightM - FlagHeightM * 0.5f - 0.02f);
                var flag = Art.Soft(RoundMesh.Cloth(FlagWidthM, FlagHeightM, 6, 2), transform, top, colors[i]);
                // O pano sai da estaca para o lado de fora do portão, com a frente para quem chega.
                flag.transform.localRotation = Quaternion.LookRotation(-outward) * Quaternion.Euler(0f, 0f, i == 0 ? 180f : 0f);
                Vida.Mark(flag, Vida.Kind.Cloth, FlagWaveM);
            }
        }

        // Estaca de torno com a ponta arredondada: bem mais leve que uma cápsula (são 12 por cercadinho).
        private static Mesh Post(float height) => RoundMesh.Lathe(new[]
        {
            new Vector2(0f, 0f), new Vector2(PostRadiusM, 0f), new Vector2(PostRadiusM, height - 0.09f),
            new Vector2(PostRadiusM * 0.8f, height - 0.03f), new Vector2(0f, height),
        }, 8);

        private static Vector3 Polar(float degrees, float radius, float y)
        {
            var a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
        }

        /// <summary>Com um bicho na bolha, o próximo passo é trazê-lo para cá.</summary>
        public override bool Answers(string goal)
        {
            if (goal == null || !goal.StartsWith("deliver:") || _index == null) return false;
            foreach (var creature in _index.All)
                if (creature != null && creature.State == CreatureState.Bubbled) return true;
            return false;
        }

        public override int GoalPriority => 1;

        private void Update()
        {
            if (_index == null) _index = CreatureIndex.For(Game);
            if (_index == null) return;

            var center = transform.position;
            var limit = _radius + DeliverMarginM;
            var all = _index.All;
            // De trás para frente: Deliver não mexe na lista, mas assim fica seguro se um dia mexer.
            for (var i = all.Count - 1; i >= 0; i--)
            {
                var creature = all[i];
                if (creature == null || creature.State != CreatureState.Bubbled) continue;
                var offset = creature.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > limit * limit) continue;
                creature.Deliver(center, _radius);
                Game.Audio.Play(Cue.Deliver, center);
                if (_sign != null) _sign.Squash(SignSquash);
            }
        }
    }
}
