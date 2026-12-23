using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Visual do Zuca, o guaxinim rival: de pé, cinza, com máscara preta nos olhos, rabo de quatro anéis
    /// e lenço vermelho. Tem cara de brincalhão, nunca de bravo. Sem colisores; vira para +Z.
    /// </summary>
    public sealed class ZucaLook
    {
        private static readonly Color Fur = new Color(0.58f, 0.6f, 0.65f);
        private static readonly Color FurLight = new Color(0.82f, 0.84f, 0.88f);
        private static readonly Color Dark = new Color(0.1f, 0.1f, 0.13f);
        private static readonly Color Scarf = new Color(0.9f, 0.15f, 0.15f);
        private static readonly Color EyeWhite = new Color(0.98f, 0.98f, 0.95f);
        private static readonly Color Pink = new Color(0.95f, 0.6f, 0.65f);

        private const float ShoulderXM = 0.3f;
        private const float ShoulderYM = 0.85f;
        private const float WaveRaiseDeg = 150f;         // braço para cima
        private const float WaveSwingDeg = 28f;
        private const float WaveHz = 2.2f;
        private const float RunSwingDeg = 40f;
        private const float RunHz = 4.5f;
        private const float TailSwayDeg = 6f;
        private const int TailRings = 4;

        private Transform _armLeft;
        private Transform _armRight;
        private Transform _tail;

        /// <summary>Quantas peças visuais foram criadas.</summary>
        public int PartCount { get; private set; }
        /// <summary>Altura do topo das orelhas, em metros.</summary>
        public float HeightM { get; private set; }

        /// <summary>Monta o Zuca sob parent, com os pés na origem.</summary>
        public static ZucaLook Build(Transform parent)
        {
            var look = new ZucaLook();
            look.BuildAll(parent);
            return look;
        }

        /// <summary>Braços para baixo, parados.</summary>
        public void Rest()
        {
            _armLeft.localRotation = Quaternion.identity;
            _armRight.localRotation = Quaternion.identity;
        }

        /// <summary>Um braço sobe e desce acenando; o outro fica quieto. time em segundos.</summary>
        public void Wave(float time)
        {
            _armLeft.localRotation = Quaternion.identity;
            var angle = WaveRaiseDeg + Mathf.Sin(time * WaveHz * Mathf.PI * 2f) * WaveSwingDeg;
            _armRight.localRotation = Quaternion.Euler(0f, 0f, angle);
            SwayTail(time);
        }

        /// <summary>Os dois braços para cima, batendo palmas ou comemorando.</summary>
        public void Cheer(float time)
        {
            var angle = WaveRaiseDeg + Mathf.Sin(time * WaveHz * 2f * Mathf.PI * 2f) * WaveSwingDeg * 0.5f;
            _armLeft.localRotation = Quaternion.Euler(0f, 0f, -angle);
            _armRight.localRotation = Quaternion.Euler(0f, 0f, angle);
            SwayTail(time);
        }

        /// <summary>Braços balançando de corrida.</summary>
        public void Run(float time)
        {
            var swing = Mathf.Sin(time * RunHz * Mathf.PI * 2f) * RunSwingDeg;
            _armLeft.localRotation = Quaternion.Euler(swing, 0f, 0f);
            _armRight.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            SwayTail(time);
        }

        private void SwayTail(float time) =>
            _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(time * 3f) * TailSwayDeg, 0f);

        // ---------- Montagem ----------

        private Transform Part(PrimitiveType type, Transform parent, Vector3 at, Vector3 scale, Color color)
        {
            PartCount++;
            return Art.Part(type, parent, at, scale, color).transform;
        }

        private void BuildAll(Transform p)
        {
            // Corpo e barriga clara.
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.62f, 0.42f), Fur);
            Part(PrimitiveType.Sphere, p, new Vector3(0f, 0.58f, 0.1f), new Vector3(0.34f, 0.46f, 0.26f), FurLight);
            // Pernas e pés.
            foreach (var side in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Capsule, p, new Vector3(side * 0.13f, 0.2f, 0f), new Vector3(0.15f, 0.2f, 0.15f), Dark);
                Part(PrimitiveType.Sphere, p, new Vector3(side * 0.13f, 0.05f, 0.06f), new Vector3(0.18f, 0.1f, 0.26f), Dark);
            }
            BuildArms(p);
            BuildHead(p);
            BuildScarf(p);
            BuildTail(p);
        }

        private void BuildArms(Transform p)
        {
            _armLeft = Arm(p, -1f);
            _armRight = Arm(p, 1f);
        }

        // Pivô no ombro; o braço pende para baixo, então girar em Z o levanta.
        private Transform Arm(Transform p, float side)
        {
            var pivot = new GameObject(side < 0 ? "ArmLeft" : "ArmRight").transform;
            pivot.SetParent(p, false);
            pivot.localPosition = new Vector3(side * ShoulderXM, ShoulderYM, 0f);
            Part(PrimitiveType.Capsule, pivot, new Vector3(0f, -0.2f, 0f), new Vector3(0.13f, 0.22f, 0.13f), Fur);
            Part(PrimitiveType.Sphere, pivot, new Vector3(0f, -0.42f, 0f), Vector3.one * 0.14f, Dark);
            return pivot;
        }

        private void BuildHead(Transform p)
        {
            var head = new GameObject("Head").transform;
            head.SetParent(p, false);
            head.localPosition = new Vector3(0f, 1.12f, 0.03f);
            Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.52f, 0.44f, 0.46f), Fur);
            // Focinho claro e nariz.
            Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.07f, 0.2f), new Vector3(0.24f, 0.17f, 0.2f), FurLight);
            Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.02f, 0.3f), new Vector3(0.09f, 0.07f, 0.07f), Dark);
            // Máscara preta atravessando os olhos.
            Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.04f, 0.17f), new Vector3(0.5f, 0.15f, 0.2f), Dark);
            // Olhos grandes e simpáticos, com brilho.
            foreach (var side in new[] { -1f, 1f })
            {
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.1f, 0.05f, 0.25f), Vector3.one * 0.15f, EyeWhite);
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.1f, 0.05f, 0.32f), Vector3.one * 0.085f, Dark);
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.085f, 0.085f, 0.36f), Vector3.one * 0.03f, EyeWhite);
                // Bochecha rosada: dá cara de amigo.
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.18f, -0.08f, 0.17f), new Vector3(0.08f, 0.05f, 0.04f), Pink);
                // Orelha: cone cinza com miolo escuro.
                var ear = Art.Cone(head, new Vector3(side * 0.18f, 0.17f, -0.02f), new Vector3(0.17f, 0.2f, 0.12f), Fur);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 15f);
                PartCount++;
                Part(PrimitiveType.Sphere, head, new Vector3(side * 0.18f, 0.2f, 0.03f), new Vector3(0.08f, 0.1f, 0.04f), Dark);
            }
            HeightM = 1.12f + 0.17f + 0.2f;
        }

        private void BuildScarf(Transform p)
        {
            Part(PrimitiveType.Cylinder, p, new Vector3(0f, 0.93f, 0.02f), new Vector3(0.4f, 0.04f, 0.34f), Scarf);
            // Nó e ponta pendurada, de lado.
            Part(PrimitiveType.Sphere, p, new Vector3(0.12f, 0.9f, 0.2f), Vector3.one * 0.11f, Scarf);
            var tip = Part(PrimitiveType.Cube, p, new Vector3(0.14f, 0.78f, 0.22f), new Vector3(0.08f, 0.2f, 0.03f), Scarf);
            tip.localRotation = Quaternion.Euler(0f, 0f, 10f);
        }

        // Rabo grosso para trás e para cima, com anéis escuros e claros alternados.
        private void BuildTail(Transform p)
        {
            _tail = new GameObject("Tail").transform;
            _tail.SetParent(p, false);
            _tail.localPosition = new Vector3(0f, 0.35f, -0.18f);
            for (var i = 0; i < TailRings; i++)
            {
                var along = (i + 0.5f) / TailRings;
                var at = new Vector3(0f, along * 0.45f, -along * 0.55f);
                var width = Mathf.Lerp(0.2f, 0.15f, along);
                var ring = Part(PrimitiveType.Sphere, _tail, at, new Vector3(width, width, 0.17f), i % 2 == 0 ? Fur : Dark);
                ring.localRotation = Quaternion.Euler(-45f, 0f, 0f);
            }
        }
    }
}
