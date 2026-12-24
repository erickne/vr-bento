using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte de cordas: tábuas soltas (algumas faltam) que balançam só no visual, com corrimão sólido dos dois lados.
    /// A ponte sem corrimão (a arriscada) é a "bridge".
    /// </summary>
    public sealed class RopeBridge : MechanicBehaviour
    {
        private const float PlankStep = 0.8f;        // m entre centros de tábuas
        private const float PlankDepth = 0.65f;      // m de comprimento de cada tábua
        private const float PlankThickness = 0.12f;  // m
        private const float RailHeight = 0.9f;       // m do corrimão
        private const float RailThickness = 0.04f;   // m
        // Colisor do corrimão: parede fina e invisível, mais alta que a corda, para ninguém sair pelo lado.
        private const float RailWallHeight = 1.5f;   // m acima das tábuas
        private const float RailWallThickness = 0.2f; // m
        private const float SwayDegrees = 3f;        // graus, máximo de balanço visual
        private const float SwayRate = 1.8f;         // rad/s
        private const float SwayPhaseStep = 0.7f;    // rad de defasagem entre tábuas
        private const float PlankToneJitter = 0.12f; // fração de variação do tom de cada tábua
        private const float LanternSize = 0.55f;     // m da lanterna em cima de cada poste

        private readonly List<Transform> _visuals = new List<Transform>();

        /// <summary>Quantas tábuas existem (as que não estão em gaps).</summary>
        public int PlankCount { get; private set; }

        protected override void OnInit(Params args)
        {
            var length = Mathf.Max(PlankStep, args.GetFloat("length", 8f));
            var width = Mathf.Max(0.3f, args.GetFloat("width", 1.4f));
            transform.Rotate(0f, args.GetFloat("yaw", 0f), 0f);
            var total = Mathf.Max(1, Mathf.RoundToInt(length / PlankStep));
            var gaps = ParseGaps(args.GetString("gaps", ""));
            var brown = new Color(0.55f, 0.35f, 0.18f);

            for (var i = 0; i < total; i++)
            {
                if (gaps.Contains(i)) continue;
                var z = PlankStep * (i + 0.5f);
                // O colisor fica quieto; só o visual balança.
                var solid = new GameObject("PlankCollider" + i);
                solid.transform.SetParent(transform, false);
                solid.transform.localPosition = new Vector3(0f, -PlankThickness * 0.5f, z);
                var box = solid.AddComponent<BoxCollider>();
                box.size = new Vector3(width, PlankThickness, PlankDepth);
                // Tábuas de tons e larguras um pouco diferentes: madeira velha, não uma régua.
                var tone = brown * (1f + PlankToneJitter * Mathf.Sin(i * 2.3f));
                var visual = Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, -PlankThickness * 0.5f, z),
                    new Vector3(width * (1f - 0.06f * Mathf.Abs(Mathf.Sin(i * 1.7f))), PlankThickness, PlankDepth), tone);
                _visuals.Add(visual.transform);
                PlankCount++;
            }

            var rope = new Color(0.75f, 0.65f, 0.4f);
            var span = total * PlankStep;
            for (var side = -1; side <= 1; side += 2)
            {
                var x = side * width * 0.5f;
                var rail = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(x, RailHeight, span * 0.5f),
                    new Vector3(RailThickness, span * 0.5f, RailThickness), rope);
                rail.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                // O corrimão segura de verdade: antes era só desenho e o robô passava por ele.
                var wall = new GameObject(side < 0 ? "RailWall_l" : "RailWall_r");
                wall.transform.SetParent(transform, false);
                wall.transform.localPosition = new Vector3(x + side * RailWallThickness * 0.5f, RailWallHeight * 0.5f, span * 0.5f);
                wall.AddComponent<BoxCollider>().size = new Vector3(RailWallThickness, RailWallHeight, span);
                foreach (var z in new[] { 0f, span })
                {
                    Art.Part(PrimitiveType.Cylinder, transform, new Vector3(x, RailHeight * 0.5f, z),
                        new Vector3(0.1f, RailHeight * 0.5f, 0.1f), brown);
                    Art.Model("Town/lantern", transform, new Vector3(x, RailHeight, z), LanternSize);
                }
            }
        }

        private static HashSet<int> ParseGaps(string text)
        {
            var set = new HashSet<int>();
            foreach (var part in text.Split(','))
                if (int.TryParse(part.Trim(), out var index)) set.Add(index);
            return set;
        }

        private void Update()
        {
            for (var i = 0; i < _visuals.Count; i++)
                _visuals[i].localRotation = Quaternion.Euler(0f, 0f, SwayDegrees * Mathf.Sin(Time.time * SwayRate + i * SwayPhaseStep));
        }
    }
}
