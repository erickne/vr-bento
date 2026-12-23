using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Visual dos vilões do pega-pega: cervo, vulto de capuz, alienígena e robô rival.
    /// Todos com cara de malvado de desenho animado (sobrancelhas bravas, olhos que brilham), nunca de terror.
    /// </summary>
    public sealed class VillainLook
    {
        private static readonly Color EyeGlow = new Color(1f, 0.95f, 0.4f);
        private static readonly Color BubbleColor = new Color(0.65f, 0.88f, 1f, 0.35f);
        private const float ClosedEyeFraction = 0.15f;     // altura do olho fechado, fração da aberta

        private readonly List<Transform> _eyes = new List<Transform>();
        private readonly List<Vector3> _eyeOpenScale = new List<Vector3>();

        /// <summary>Quantas peças visuais foram criadas.</summary>
        public int PartCount { get; private set; }
        /// <summary>Altura do topo da cabeça, em metros, para pôr o "!" por cima.</summary>
        public float HeightM { get; private set; }

        /// <summary>Monta o vilão de aparência look ("deer", "hooded", "alien", "rival") sob parent, virado para +Z.</summary>
        public static VillainLook Build(Transform parent, string look)
        {
            var v = new VillainLook();
            switch ((look ?? string.Empty).ToLowerInvariant())
            {
                case "hooded": v.BuildHooded(parent); break;
                case "alien": v.BuildAlien(parent); break;
                case "rival": v.BuildRival(parent); break;
                default: v.BuildDeer(parent); break;
            }
            return v;
        }

        /// <summary>Fecha ou abre os olhos (vilão preso na bolha dorme de olhos fechados).</summary>
        public void SetEyesClosed(bool closed)
        {
            for (var i = 0; i < _eyes.Count; i++)
            {
                var open = _eyeOpenScale[i];
                _eyes[i].localScale = closed ? new Vector3(open.x, open.y * ClosedEyeFraction, open.z) : open;
            }
        }

        /// <summary>Bolha azul clara em volta do vilão atordoado, centrada na altura centerY.</summary>
        public static GameObject BuildBubble(Transform parent, float diameterM, float centerY) =>
            Art.Part(PrimitiveType.Sphere, parent, new Vector3(0f, centerY, 0f), Vector3.one * diameterM, BubbleColor);

        // ---------- Ajudantes ----------

        private Transform Part(PrimitiveType type, Transform parent, Vector3 at, Vector3 scale, Color color, float rotZ = 0f, float rotX = 0f)
        {
            var go = Art.Part(type, parent, at, scale, color);
            if (rotZ != 0f || rotX != 0f) go.transform.localRotation = Quaternion.Euler(rotX, 0f, rotZ);
            PartCount++;
            return go.transform;
        }

        private void Eye(Transform parent, Vector3 at, float size)
        {
            var eye = Part(PrimitiveType.Sphere, parent, at, Vector3.one * size, EyeGlow);
            _eyes.Add(eye);
            _eyeOpenScale.Add(eye.localScale);
        }

        /// <summary>Sobrancelha brava: o lado de dentro (perto do nariz) fica mais baixo.</summary>
        private void Brow(Transform parent, float side, Vector3 at, Vector3 size, Color color) =>
            Part(PrimitiveType.Cube, parent, new Vector3(side * at.x, at.y, at.z), size, color, rotZ: side * 25f);

        // ---------- Aparências ----------

        private void BuildDeer(Transform p)
        {
            var dark = new Color(0.14f, 0.11f, 0.16f);
            var lighter = new Color(0.22f, 0.18f, 0.24f);
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 0.85f, 0f), new Vector3(0.6f, 0.55f, 1f), dark);
            Part(PrimitiveType.Capsule, p, new Vector3(0f, 1.2f, 0.5f), new Vector3(0.2f, 0.35f, 0.2f), dark, rotX: 30f);
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 1.5f, 0.7f), Vector3.one * 0.38f, dark);
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 1.42f, 0.92f), new Vector3(0.2f, 0.18f, 0.28f), lighter);
            foreach (var x in new[] { -0.2f, 0.2f })
                foreach (var z in new[] { -0.35f, 0.35f })
                    Part(PrimitiveType.Capsule, p, new Vector3(x, 0.4f, z), new Vector3(0.1f, 0.4f, 0.1f), dark);
            foreach (var side in new[] { -1f, 1f })
            {
                Eye(p, new Vector3(side * 0.12f, 1.56f, 0.86f), 0.1f);
                Brow(p, side, new Vector3(0.12f, 1.65f, 0.86f), new Vector3(0.14f, 0.03f, 0.04f), dark);
                Part(PrimitiveType.Capsule, p, new Vector3(side * 0.12f, 1.8f, 0.6f), new Vector3(0.04f, 0.25f, 0.04f), lighter, rotZ: -side * 20f);
                Part(PrimitiveType.Capsule, p, new Vector3(side * 0.2f, 1.95f, 0.6f), new Vector3(0.03f, 0.15f, 0.03f), lighter, rotZ: -side * 50f);
            }
            HeightM = 2.1f;
        }

        private void BuildHooded(Transform p)
        {
            var purple = new Color(0.28f, 0.12f, 0.45f);
            var deep = new Color(0.18f, 0.07f, 0.3f);
            var black = new Color(0.05f, 0.03f, 0.08f);
            Art.Cone(p, Vector3.zero, new Vector3(1.1f, 1.5f, 1.1f), purple);
            PartCount++;
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 1.35f, 0.05f), Vector3.one * 0.5f, purple);
            Art.Cone(p, new Vector3(0f, 1.5f, -0.05f), new Vector3(0.35f, 0.5f, 0.35f), purple);
            PartCount++;
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 1.32f, 0.17f), new Vector3(0.32f, 0.3f, 0.2f), black);
            Part(PrimitiveType.Cube, p, new Vector3(0f, 0.7f, -0.35f), new Vector3(0.7f, 1.1f, 0.05f), deep, rotX: -10f);
            foreach (var side in new[] { -1f, 1f })
            {
                Eye(p, new Vector3(side * 0.09f, 1.36f, 0.27f), 0.09f);
                Brow(p, side, new Vector3(0.09f, 1.45f, 0.27f), new Vector3(0.12f, 0.03f, 0.04f), black);
                Part(PrimitiveType.Sphere, p, new Vector3(side * 0.5f, 0.85f, 0.25f), Vector3.one * 0.16f, black);
            }
            HeightM = 2.05f;
        }

        private void BuildAlien(Transform p)
        {
            var green = new Color(0.35f, 0.8f, 0.3f);
            var dark = new Color(0.1f, 0.3f, 0.1f);
            var glow = new Color(0.95f, 1f, 0.4f);
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 0.7f, 0f), new Vector3(0.55f, 0.7f, 0.45f), green);
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 1.4f, 0f), new Vector3(0.8f, 0.65f, 0.65f), green);
            Eye(p, new Vector3(-0.22f, 1.42f, 0.28f), 0.15f);
            Eye(p, new Vector3(0f, 1.5f, 0.31f), 0.15f);
            Eye(p, new Vector3(0.22f, 1.42f, 0.28f), 0.15f);
            Part(PrimitiveType.Cube, p, new Vector3(0f, 1.2f, 0.3f), new Vector3(0.3f, 0.04f, 0.05f), dark);
            foreach (var side in new[] { -1f, 1f })
            {
                Brow(p, side, new Vector3(0.22f, 1.55f, 0.3f), new Vector3(0.18f, 0.035f, 0.04f), dark);
                Part(PrimitiveType.Capsule, p, new Vector3(side * 0.2f, 1.85f, 0f), new Vector3(0.03f, 0.18f, 0.03f), green);
                Part(PrimitiveType.Sphere, p, new Vector3(side * 0.25f, 2.05f, 0f), Vector3.one * 0.1f, glow);
                Part(PrimitiveType.Capsule, p, new Vector3(side * 0.15f, 0.2f, 0f), new Vector3(0.1f, 0.25f, 0.1f), green);
                Part(PrimitiveType.Capsule, p, new Vector3(side * 0.4f, 0.75f, 0.1f), new Vector3(0.08f, 0.3f, 0.08f), green, rotZ: side * 30f);
            }
            HeightM = 2.2f;
        }

        private void BuildRival(Transform p)
        {
            var red = new Color(0.85f, 0.12f, 0.12f);
            var steel = new Color(0.3f, 0.3f, 0.34f);
            var dark = new Color(0.12f, 0.1f, 0.12f);
            Part(PrimitiveType.Cube, p, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.8f, 0.45f), red);
            Part(PrimitiveType.Cube, p, new Vector3(0f, 1.55f, 0f), new Vector3(0.5f, 0.4f, 0.4f), red);
            Part(PrimitiveType.Cube, p, new Vector3(0f, 1.45f, 0.21f), new Vector3(0.25f, 0.05f, 0.03f), dark);
            Part(PrimitiveType.Cylinder, p, new Vector3(0f, 1.9f, 0f), new Vector3(0.04f, 0.15f, 0.04f), steel);
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 2.1f, 0f), Vector3.one * 0.1f, EyeGlow);
            foreach (var side in new[] { -1f, 1f })
            {
                Eye(p, new Vector3(side * 0.11f, 1.58f, 0.21f), 0.1f);
                Brow(p, side, new Vector3(0.11f, 1.68f, 0.21f), new Vector3(0.16f, 0.04f, 0.04f), dark);
                Part(PrimitiveType.Capsule, p, new Vector3(side * 0.5f, 0.95f, 0f), new Vector3(0.12f, 0.35f, 0.12f), steel);
                Part(PrimitiveType.Sphere, p, new Vector3(side * 0.5f, 0.55f, 0.05f), Vector3.one * 0.16f, dark);
                Part(PrimitiveType.Cube, p, new Vector3(side * 0.18f, 0.25f, 0f), new Vector3(0.2f, 0.5f, 0.25f), steel);
            }
            HeightM = 2.25f;
        }
    }
}
