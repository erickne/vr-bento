using System;
using UnityEngine;

namespace VrBento
{
    /// <summary>Floresta: achar os animais escondidos guiando-se pelo som.</summary>
    public sealed class ForestPhase : Phase
    {
        private const int TreeCount = 90;
        private const int BushCount = 60;
        private const float Radius = 18f;
        private const float ClearingRadius = 3f;

        private static readonly Color Grass = new Color(0.30f, 0.55f, 0.24f);
        private static readonly Color Trunk = new Color(0.40f, 0.26f, 0.15f);
        private static readonly Color Pine = new Color(0.12f, 0.40f, 0.22f);
        private static readonly Color PineLight = new Color(0.20f, 0.52f, 0.26f);
        private static readonly Color Sky = new Color(0.66f, 0.82f, 0.92f);

        public override float PlayRadius => Radius;

        protected override int BuildWorld(System.Random random, Transform player)
        {
            SetAtmosphere(player.GetComponent<Camera>());

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(transform, false);
            BuildGround(scenery.transform);
            for (var i = 0; i < TreeCount; i++)
                BuildTree(scenery.transform, random, Spot(random, ClearingRadius, Radius + 6f));
            for (var i = 0; i < BushCount; i++)
                BuildBush(scenery.transform, random, Spot(random, ClearingRadius, Radius));
            StaticBatchingUtility.Combine(scenery);

            var wind = gameObject.AddComponent<AudioSource>();
            wind.clip = SoundSynth.Wind();
            wind.loop = true;
            wind.volume = 0.5f;
            wind.Play();

            return HideAnimals(random, player);
        }

        private int HideAnimals(System.Random random, Transform player)
        {
            var species = new (string name, Color color, Func<AudioClip> call)[]
            {
                ("Passarinho", new Color(0.95f, 0.75f, 0.10f), SoundSynth.Bird),
                ("Sapo", new Color(0.45f, 0.85f, 0.20f), SoundSynth.Frog),
                ("Coruja", new Color(0.55f, 0.40f, 0.30f), SoundSynth.Owl),
                ("Grilo", new Color(0.10f, 0.60f, 0.55f), SoundSynth.Cricket),
                ("Gato", new Color(0.95f, 0.50f, 0.15f), SoundSynth.Cat),
            };

            // Um animal por fatia do mapa, para não ficarem amontoados.
            var slice = Mathf.PI * 2f / species.Length;
            for (var i = 0; i < species.Length; i++)
            {
                var angle = slice * (i + Range(random, 0.15f, 0.85f));
                var distance = Range(random, 7f, Radius - 3f);
                var animal = BuildAnimal(species[i].name, species[i].color);
                animal.localPosition = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                animal.gameObject.AddComponent<HiddenAnimal>().Setup(i, this, player, species[i].call());
            }
            return species.Length;
        }

        private Transform BuildAnimal(string animalName, Color color)
        {
            var root = new GameObject(animalName).transform;
            root.SetParent(transform, false);
            LowPoly.Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.3f, 0f), Vector3.one * 0.5f, color);
            LowPoly.Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.65f, 0.1f), Vector3.one * 0.35f, color);
            foreach (var side in new[] { -0.08f, 0.08f })
            {
                LowPoly.Part(PrimitiveType.Sphere, root, new Vector3(side, 0.7f, 0.25f), Vector3.one * 0.09f, Color.white);
                LowPoly.Part(PrimitiveType.Sphere, root, new Vector3(side, 0.7f, 0.29f), Vector3.one * 0.045f, Color.black);
                LowPoly.Cone(root, new Vector3(side * 1.3f, 0.77f, 0.08f), new Vector3(0.12f, 0.18f, 0.12f), color);
            }
            return root;
        }

        private static void SetAtmosphere(Camera camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sky;
            Shader.SetGlobalColor("_VrFogColor", Sky);
            Shader.SetGlobalVector("_VrFogRange", new Vector4(8f, 32f, 0f, 0f));
        }

        private static void BuildGround(Transform parent)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(parent, false);
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = LowPoly.Paint(Grass);
        }

        private static void BuildTree(Transform parent, System.Random random, Vector3 spot)
        {
            var tree = new GameObject("Tree").transform;
            tree.SetParent(parent, false);
            tree.localPosition = spot;
            tree.localScale = Vector3.one * Range(random, 0.8f, 1.5f);

            var trunk = LowPoly.Part(PrimitiveType.Cylinder, tree, new Vector3(0f, 0.6f, 0f), new Vector3(0.3f, 0.6f, 0.3f), Trunk);
            trunk.AddComponent<CapsuleCollider>();
            var leaves = random.Next(2) == 0 ? Pine : PineLight;
            LowPoly.Cone(tree, new Vector3(0f, 1.0f, 0f), new Vector3(1.8f, 1.6f, 1.8f), leaves);
            LowPoly.Cone(tree, new Vector3(0f, 1.8f, 0f), new Vector3(1.3f, 1.4f, 1.3f), leaves);
        }

        private static void BuildBush(Transform parent, System.Random random, Vector3 spot)
        {
            var size = Range(random, 0.3f, 0.8f);
            LowPoly.Part(PrimitiveType.Sphere, parent, spot + Vector3.up * size * 0.25f,
                new Vector3(size, size * 0.7f, size), random.Next(2) == 0 ? Pine : PineLight);
        }

        private static Vector3 Spot(System.Random random, float minRadius, float maxRadius)
        {
            var angle = Range(random, 0f, Mathf.PI * 2f);
            // Raiz quadrada distribui por área, sem concentrar no centro.
            var distance = Mathf.Sqrt(Range(random, minRadius * minRadius, maxRadius * maxRadius));
            return new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
        }

        private static float Range(System.Random random, float min, float max) =>
            min + (float)random.NextDouble() * (max - min);
    }
}
