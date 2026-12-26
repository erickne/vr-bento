using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// O modelo 3D de cada item do cinto, para a peça achada na fase (e quem mais precisar mostrar o item de verdade).
    /// Os itens que a criança veste ou usa (mochila, guarda-chuva, lanterna, prancha, botas, bolha, bumerangue) reusam o
    /// MESMO corpo que o item tem na mão; os brinquedos de tiro (gelo, ímã, tinta, ventilador) não têm corpo no jogo,
    /// então aqui ganham um só para a peça. Cada modelo sai centrado no próprio meio e na mesma medida, pronto para girar.
    /// </summary>
    public static class ItemModels
    {
        private const float DefaultTargetM = 1.15f;                // o maior lado de todo modelo (peças ficam do mesmo tamanho)
        private static readonly Color IceBlue = new Color(0.5f, 0.85f, 1f);
        private static readonly Color IceWhite = new Color(0.95f, 0.99f, 1f);
        private static readonly Color Dark = new Color(0.25f, 0.27f, 0.34f);
        private static readonly Color MagnetRed = new Color(0.92f, 0.22f, 0.25f);
        private static readonly Color Silver = new Color(0.86f, 0.88f, 0.92f);
        private static readonly Color PaintPink = new Color(1f, 0.4f, 0.7f);
        private static readonly Color BucketBlue = new Color(0.3f, 0.55f, 0.95f);
        private static readonly Color BrushWood = new Color(0.85f, 0.6f, 0.3f);
        private static readonly Color BlowerGreen = new Color(0.3f, 0.78f, 0.5f);
        private static readonly Color BlowerLight = new Color(0.8f, 1f, 0.85f);

        /// <summary>Todos os itens que ganham modelo 3D (os 11 que aparecem em fases).</summary>
        public static readonly string[] All =
        {
            JetpackTool.Name, IceRayTool.Name, MagnetTool.Name, BoomerangTool.Name, PaintTool.Name, BlowerTool.Name,
            UmbrellaTool.Name, ShieldTool.Name, LanternTool.Name, SkateTool.Name, SpringBootsTool.Name,
        };

        /// <summary>Verdadeiro se o item tem modelo 3D aqui; senão a peça cai no ícone chato.</summary>
        public static bool Has(string item) => System.Array.IndexOf(All, item) >= 0;

        /// <summary>
        /// Monta o modelo do item como filho de parent: centrado, com o maior lado em targetM metros e já inclinado para ler bem
        /// de longe. Devolve a raiz do modelo, ou null se o item não tem modelo. A malha e o material são os de sempre do jogo
        /// (brinquedo com contorno).
        /// </summary>
        public static Transform Build(string item, Transform parent, float targetM = DefaultTargetM)
        {
            if (!Has(item)) return null;
            var root = new GameObject("Model_" + item).transform;
            root.SetParent(parent, false);
            var model = new GameObject("Body").transform;
            model.SetParent(root, false);
            Fill(item, model);
            model.localRotation = Tilt(item);
            Center(root, model, targetM);
            return root;
        }

        // Inclinação inicial: o que é comprido fica de pé ou deitado do jeito que mais lembra o objeto.
        private static Quaternion Tilt(string item)
        {
            switch (item)
            {
                case "umbrella": return Quaternion.Euler(0f, 0f, 22f);
                case "skate": return Quaternion.Euler(18f, 0f, 0f);
                case "boomerang": return Quaternion.Euler(75f, 0f, 0f);
                case "icegun": return Quaternion.Euler(0f, 90f, 0f);
                case "blower": return Quaternion.Euler(0f, 90f, 0f);
                default: return Quaternion.identity;
            }
        }

        // Põe o meio do modelo na origem da raiz e escala tudo para o maior lado ter targetM.
        private static void Center(Transform root, Transform model, float targetM)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            model.position -= bounds.center - root.position;
            var largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (largest > 0.001f) root.localScale = Vector3.one * (targetM / largest);
        }

        private static void Fill(string item, Transform m)
        {
            switch (item)
            {
                case "jetpack":
                {
                    JetpackTool.BuildPackBody(m);
                    // Dois bicos de chama pequenos embaixo, para ler como mochila a jato parada.
                    foreach (var x in new[] { -0.12f, 0.12f })
                    {
                        var flame = Art.Cone(m, new Vector3(x, -0.38f, -0.02f), new Vector3(0.1f, 0.22f, 0.1f), new Color(1f, 0.6f, 0.15f));
                        flame.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                    }
                    break;
                }
                case "umbrella": UmbrellaTool.BuildUmbrella(m); break;
                case "lantern": LanternTool.BuildLamp(m); break;
                case "skate": SkateTool.BuildBoard(m); break;
                case "springboots": SpringBootsTool.BuildBoots(m); break;
                case "shield": ShieldTool.BuildBubble(m, 0.9f); break;
                case "boomerang": BoomerangProjectile.BuildModel(m); break;
                case "icegun": IceGun(m); break;
                case "magnet": Magnet(m); break;
                case "paint": PaintBucket(m); break;
                case "blower": Blower(m); break;
            }
        }

        // Pistola de gelo: corpo azul-claro, cano comprido com a ponta de neve e cabo escuro.
        private static void IceGun(Transform m)
        {
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.18f, 0.2f, 0.46f), 0.05f), m, Vector3.zero, IceBlue);
            var barrel = Art.Soft(RoundMesh.Capsule(0.06f, 0.5f), m, new Vector3(0f, 0.03f, 0.4f), IceWhite);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Part(PrimitiveType.Sphere, m, new Vector3(0f, 0.03f, 0.66f), Vector3.one * 0.13f, Color.white);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.12f, 0.3f, 0.14f), 0.04f), m, new Vector3(0f, -0.22f, -0.1f), Dark);
            Art.Part(PrimitiveType.Sphere, m, new Vector3(0f, 0.14f, 0.05f), new Vector3(0.1f, 0.06f, 0.1f), Color.white);
        }

        // Ímã de ferradura: duas pernas e o arco vermelhos, pontas prateadas.
        private static void Magnet(Transform m)
        {
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.18f, 0.5f, 0.18f), 0.05f), m, new Vector3(-0.22f, 0.05f, 0f), MagnetRed);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.18f, 0.5f, 0.18f), 0.05f), m, new Vector3(0.22f, 0.05f, 0f), MagnetRed);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.62f, 0.18f, 0.18f), 0.05f), m, new Vector3(0f, -0.2f, 0f), MagnetRed);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.18f, 0.16f, 0.18f), 0.04f), m, new Vector3(-0.22f, 0.38f, 0f), Silver);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.18f, 0.16f, 0.18f), 0.04f), m, new Vector3(0.22f, 0.38f, 0f), Silver);
        }

        // Balde de tinta cheio e um pincel apoiado na borda.
        private static void PaintBucket(Transform m)
        {
            Art.Part(PrimitiveType.Cylinder, m, Vector3.zero, new Vector3(0.5f, 0.22f, 0.5f), BucketBlue);
            Art.Soft(RoundMesh.Torus(0.25f, 0.025f, 14, 6), m, new Vector3(0f, 0.22f, 0f), Silver);
            Art.Part(PrimitiveType.Cylinder, m, new Vector3(0f, 0.2f, 0f), new Vector3(0.44f, 0.03f, 0.44f), PaintPink);
            var handle = Art.Soft(RoundMesh.Capsule(0.018f, 0.7f), m, new Vector3(0.1f, 0.45f, 0f), BrushWood);
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            Art.Soft(RoundMesh.Capsule(0.05f, 0.14f), m, new Vector3(0.28f, 0.73f, 0f), PaintPink).transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
        }

        // Ventilador soprador: tubo verde com o bocal aberto na frente, cabo e uma hélice.
        private static void Blower(Transform m)
        {
            var tube = Art.Soft(RoundMesh.Capsule(0.13f, 0.56f), m, Vector3.zero, BlowerGreen);
            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var nozzle = Art.Cone(m, new Vector3(0f, 0f, 0.42f), new Vector3(0.34f, 0.26f, 0.34f), BlowerLight);
            nozzle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.1f, 0.3f, 0.14f), 0.04f), m, new Vector3(0f, -0.22f, -0.05f), Dark);
            var fan = Art.Soft(RoundMesh.Torus(0.12f, 0.025f, 14, 6), m, new Vector3(0f, 0f, -0.3f), BlowerLight);
            fan.transform.localRotation = Quaternion.identity;
            Art.Part(PrimitiveType.Cube, m, new Vector3(0f, 0f, -0.3f), new Vector3(0.22f, 0.04f, 0.03f), Dark);
            Art.Part(PrimitiveType.Cube, m, new Vector3(0f, 0f, -0.3f), new Vector3(0.04f, 0.22f, 0.03f), Dark);
        }
    }
}
