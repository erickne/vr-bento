using System.Collections;
using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Cena entre os mundos, feita no próprio jogo: nave no espaço, o Bipe e a voz dele.
    /// Câmera parada e sem cortes bruscos de movimento, para não enjoar no óculos.
    /// </summary>
    public static class Cutscene
    {
        private static readonly Vector3 Stage = new Vector3(0f, 300f, 0f);

        /// <param name="shipParts">Quantas peças da nave já foram achadas (0 a 4).</param>
        public static IEnumerator Play(PlayerRig player, string line, int shipParts, bool launch)
        {
            var camera = player.Head.GetComponent<Camera>();
            camera.backgroundColor = new Color(0.03f, 0.02f, 0.10f);
            Shader.SetGlobalColor("_VrFogColor", camera.backgroundColor);
            Shader.SetGlobalVector("_VrFogRange", new Vector4(100f, 300f, 0f, 0f));
            player.ResetTo(Stage, 1f);
            player.Frozen = true;

            var root = new GameObject("Cutscene").transform;
            root.position = Stage;
            Stars(root);
            var ship = Ship(root, shipParts);
            var bipe = Bipe(root);

            var length = Narrator.Say(line);
            var time = 0f;
            var total = Mathf.Max(length, 2f) + 1f;
            while (time < total)
            {
                time += Time.deltaTime;
                bipe.localPosition = new Vector3(-1.3f, -0.9f + Mathf.Sin(time * 2f) * 0.06f, 3.2f);
                ship.localPosition = new Vector3(0.8f, -0.3f + Mathf.Sin(time) * 0.05f, 4.5f);
                // Decolagem: sobe devagar e acelera, sempre à vista.
                if (launch && time > total * 0.4f)
                    ship.localPosition += Vector3.up * Mathf.Pow(time - total * 0.4f, 2f) * 0.8f;
                yield return null;
            }

            player.Frozen = false;
            Object.Destroy(root.gameObject);
        }

        private static void Stars(Transform root)
        {
            var random = new System.Random(5);
            for (var i = 0; i < 150; i++)
            {
                var direction = Random.onUnitSphere;
                LowPoly.Part(PrimitiveType.Sphere, root, direction * Placement.Range(random, 25f, 40f),
                    Vector3.one * Placement.Range(random, 0.1f, 0.35f), Color.white);
            }
        }

        /// <summary>A nave só mostra as peças já achadas: motor, bateria, antena e asas.</summary>
        private static Transform Ship(Transform root, int parts)
        {
            var ship = new GameObject("Ship").transform;
            ship.SetParent(root, false);
            LowPoly.Part(PrimitiveType.Capsule, ship, Vector3.zero, new Vector3(0.9f, 1.3f, 0.9f), new Color(0.85f, 0.87f, 0.92f));
            LowPoly.Cone(ship, new Vector3(0f, 1.2f, 0f), new Vector3(0.9f, 0.9f, 0.9f), new Color(0.9f, 0.25f, 0.25f));
            LowPoly.Part(PrimitiveType.Sphere, ship, new Vector3(0f, 0.3f, -0.4f), Vector3.one * 0.4f, new Color(0.5f, 0.8f, 1f));
            if (parts >= 1) LowPoly.Part(PrimitiveType.Cylinder, ship, new Vector3(0f, -1.35f, 0f), new Vector3(0.6f, 0.2f, 0.6f), new Color(1f, 0.82f, 0.15f));
            if (parts >= 2) LowPoly.Part(PrimitiveType.Cylinder, ship, new Vector3(0f, -0.3f, 0.45f), new Vector3(0.25f, 0.25f, 0.25f), new Color(0.3f, 1f, 0.45f));
            if (parts >= 3)
            {
                LowPoly.Part(PrimitiveType.Cylinder, ship, new Vector3(0f, 1.9f, 0f), new Vector3(0.05f, 0.4f, 0.05f), new Color(0.8f, 0.8f, 0.85f));
                LowPoly.Part(PrimitiveType.Sphere, ship, new Vector3(0f, 2.35f, 0f), Vector3.one * 0.16f, new Color(0.35f, 0.7f, 1f));
            }
            if (parts >= 4)
                foreach (var side in new[] { -1f, 1f })
                    LowPoly.Part(PrimitiveType.Cube, ship, new Vector3(side * 0.9f, -0.5f, 0f), new Vector3(0.9f, 0.08f, 0.5f), new Color(1f, 0.35f, 0.3f))
                        .transform.localRotation = Quaternion.Euler(0f, 0f, side * -12f);
            return ship;
        }

        private static Transform Bipe(Transform root)
        {
            var bipe = new GameObject("Bipe").transform;
            bipe.SetParent(root, false);
            var blue = new Color(0.45f, 0.75f, 0.95f);
            LowPoly.Part(PrimitiveType.Cube, bipe, new Vector3(0f, 0f, 0f), new Vector3(0.5f, 0.5f, 0.4f), blue);
            LowPoly.Part(PrimitiveType.Sphere, bipe, new Vector3(0f, 0.5f, 0f), Vector3.one * 0.45f, blue);
            foreach (var side in new[] { -0.1f, 0.1f })
                LowPoly.Part(PrimitiveType.Sphere, bipe, new Vector3(side, 0.55f, -0.18f), Vector3.one * 0.1f, Color.black);
            LowPoly.Part(PrimitiveType.Cylinder, bipe, new Vector3(0f, 0.85f, 0f), new Vector3(0.03f, 0.12f, 0.03f), Color.gray);
            LowPoly.Part(PrimitiveType.Sphere, bipe, new Vector3(0f, 1.0f, 0f), Vector3.one * 0.08f, new Color(1f, 0.3f, 0.3f));
            bipe.localRotation = Quaternion.Euler(0f, 160f, 0f);
            return bipe;
        }
    }
}
