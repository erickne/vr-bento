using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Os 39 itens fixos da nave do Bipe (6 nos quatro primeiros mundos, 3 nos cinco novos), todos desenhados por código.</summary>
    public static partial class CosmeticCatalog
    {
        private static readonly Color Tan = new Color(0.8f, 0.62f, 0.35f);
        private static readonly Color Brown = new Color(0.4f, 0.25f, 0.12f);
        private static readonly Color Green = new Color(0.25f, 0.65f, 0.3f);
        private static readonly Color Red = new Color(0.85f, 0.15f, 0.15f);
        private static readonly Color Yellow = new Color(1f, 0.85f, 0.2f);
        private static readonly Color Metal = new Color(0.7f, 0.72f, 0.78f);
        private static readonly Color White = new Color(0.96f, 0.97f, 1f);
        private static readonly Color Cyan = new Color(0.3f, 0.75f, 0.95f);
        private static readonly Color Orange = new Color(1f, 0.55f, 0.15f);
        private static readonly Color Purple = new Color(0.4f, 0.2f, 0.55f);
        private static readonly Color Sand = new Color(0.9f, 0.78f, 0.52f);
        private static readonly Color Cream = new Color(0.97f, 0.92f, 0.78f);
        private static readonly Color Turquoise = new Color(0.15f, 0.75f, 0.7f);
        private static readonly Color FireRed = new Color(0.8f, 0.12f, 0.08f);
        private static readonly Color Black = new Color(0.12f, 0.12f, 0.14f);
        private static readonly Color Ice = new Color(0.75f, 0.9f, 1f);
        private static readonly Color DeepBlue = new Color(0.15f, 0.35f, 0.8f);
        private static readonly Color Frog = new Color(0.35f, 0.7f, 0.2f);
        private static readonly Color Leaf = new Color(0.2f, 0.5f, 0.18f);
        private static readonly Color Boot = new Color(1f, 0.82f, 0.1f);

        private static readonly List<Cosmetic> Items = new List<Cosmetic>
        {
            // floresta
            new Cosmetic("floresta_chapeu", CosmeticSlot.Head, CosmeticWorld.Forest, ExplorerHat),
            new Cosmetic("floresta_coroa", CosmeticSlot.Head, CosmeticWorld.Forest, LeafCrown),
            new Cosmetic("floresta_capa", CosmeticSlot.Back, CosmeticWorld.Forest, Cape),
            new Cosmetic("floresta_molas", CosmeticSlot.Feet, CosmeticWorld.Forest, SpringBoots),
            new Cosmetic("floresta_verde", CosmeticSlot.Body, CosmeticWorld.Forest, null, new Color(0.2f, 0.6f, 0.3f), new Color(0.75f, 0.9f, 0.3f)),
            new Cosmetic("floresta_folhas", CosmeticSlot.Trail, CosmeticWorld.Forest, b => Trail(b, Green, 6, PrimitiveType.Sphere, 0.08f)),
            // caverna
            new Cosmetic("caverna_capacete", CosmeticSlot.Head, CosmeticWorld.Cave, MinerHelmet),
            new Cosmetic("caverna_morcego", CosmeticSlot.Back, CosmeticWorld.Cave, BatWings),
            new Cosmetic("caverna_foguete", CosmeticSlot.Back, CosmeticWorld.Cave, RocketPack),
            new Cosmetic("caverna_patins", CosmeticSlot.Feet, CosmeticWorld.Cave, Skates),
            new Cosmetic("caverna_pedra", CosmeticSlot.Body, CosmeticWorld.Cave, null, new Color(0.5f, 0.52f, 0.58f), new Color(0.95f, 0.75f, 0.2f)),
            new Cosmetic("caverna_faiscas", CosmeticSlot.Trail, CosmeticWorld.Cave, b => Trail(b, Orange, 6, PrimitiveType.Cube, 0.06f)),
            // lago
            new Cosmetic("lago_touca", CosmeticSlot.Head, CosmeticWorld.Lake, DivingCap),
            new Cosmetic("lago_cilindro", CosmeticSlot.Back, CosmeticWorld.Lake, DivingTank),
            new Cosmetic("lago_casco", CosmeticSlot.Back, CosmeticWorld.Lake, TurtleShell),
            new Cosmetic("lago_patos", CosmeticSlot.Feet, CosmeticWorld.Lake, DuckFeet),
            new Cosmetic("lago_azul", CosmeticSlot.Body, CosmeticWorld.Lake, null, new Color(0.15f, 0.6f, 0.85f), new Color(0.9f, 0.95f, 1f)),
            new Cosmetic("lago_bolhas", CosmeticSlot.Trail, CosmeticWorld.Lake, b => Trail(b, Cyan, 5, PrimitiveType.Sphere, 0.07f)),
            // montanha
            new Cosmetic("montanha_gorro", CosmeticSlot.Head, CosmeticWorld.Mountain, SnowBeanie),
            new Cosmetic("montanha_chifres", CosmeticSlot.Head, CosmeticWorld.Mountain, GoatHorns),
            new Cosmetic("montanha_mochila", CosmeticSlot.Back, CosmeticWorld.Mountain, ClimberPack),
            new Cosmetic("montanha_botas", CosmeticSlot.Feet, CosmeticWorld.Mountain, SnowBoots),
            new Cosmetic("montanha_neve", CosmeticSlot.Body, CosmeticWorld.Mountain, null, new Color(0.92f, 0.95f, 1f), new Color(0.35f, 0.55f, 0.9f)),
            new Cosmetic("montanha_flocos", CosmeticSlot.Trail, CosmeticWorld.Mountain, b => Trail(b, White, 6, PrimitiveType.Sphere, 0.06f)),
            // deserto
            new Cosmetic("deserto_turbante", CosmeticSlot.Head, CosmeticWorld.Desert, Turban),
            new Cosmetic("deserto_capa", CosmeticSlot.Back, CosmeticWorld.Desert, SandCape),
            new Cosmetic("deserto_sandalias", CosmeticSlot.Feet, CosmeticWorld.Desert, Sandals),
            // vulcão
            new Cosmetic("vulcao_capacete", CosmeticSlot.Head, CosmeticWorld.Volcano, FireHelmet),
            new Cosmetic("vulcao_botas", CosmeticSlot.Feet, CosmeticWorld.Volcano, FireBoots),
            new Cosmetic("vulcao_coroa", CosmeticSlot.Head, CosmeticWorld.Volcano, FlameCrown),
            // gelo
            new Cosmetic("gelo_gorro", CosmeticSlot.Head, CosmeticWorld.Ice, PomPomBeanie),
            new Cosmetic("gelo_patins", CosmeticSlot.Feet, CosmeticWorld.Ice, IceSkates),
            new Cosmetic("gelo_cachecol", CosmeticSlot.Back, CosmeticWorld.Ice, Scarf),
            // pântano
            new Cosmetic("pantano_chapeu", CosmeticSlot.Head, CosmeticWorld.Swamp, FrogHat),
            new Cosmetic("pantano_capa", CosmeticSlot.Back, CosmeticWorld.Swamp, LeafCape),
            new Cosmetic("pantano_botas", CosmeticSlot.Feet, CosmeticWorld.Swamp, Galoshes),
            // nuvens
            new Cosmetic("nuvens_aureola", CosmeticSlot.Head, CosmeticWorld.Clouds, Halo),
            new Cosmetic("nuvens_asas", CosmeticSlot.Back, CosmeticWorld.Clouds, FeatherWings),
            new Cosmetic("nuvens_arcoiris", CosmeticSlot.Trail, CosmeticWorld.Clouds, RainbowTrail),
        };

        /// <summary>Todos os itens da nave do Bipe, em ordem fixa.</summary>
        public static IReadOnlyList<Cosmetic> All => Items;

        /// <summary>
        /// O item com esse id, de qualquer historinha, ou null. Procura em todas: um item que o save já tem
        /// continua valendo mesmo se a criança o achou em outra historinha.
        /// </summary>
        public static Cosmetic Find(string id)
        {
            if (id == null) return null;
            for (var i = 0; i < Items.Count; i++) if (Items[i].Id == id) return Items[i];
            for (var i = 0; i < SpaceItems.Count; i++) if (SpaceItems[i].Id == id) return SpaceItems[i];
            for (var i = 0; i < SecretItems.Count; i++) if (SecretItems[i].Id == id) return SecretItems[i];
            var shop = ShopItems;
            for (var i = 0; i < shop.Count; i++) if (shop[i].Id == id) return shop[i];
            return null;
        }

        /// <summary>Os itens escondidos num mundo (os mundos não se repetem entre historinhas).</summary>
        public static List<Cosmetic> ForWorld(string world)
        {
            var found = Items.FindAll(c => c.World == world);
            found.AddRange(SpaceItems.FindAll(c => c.World == world));
            found.AddRange(SecretItems.FindAll(c => c.World == world));
            return found;
        }

        /// <summary>Os itens de um slot na nave do Bipe.</summary>
        public static List<Cosmetic> ForSlot(string slot) => Items.FindAll(c => c.Slot == slot);

        /// <summary>Os itens da historinha; historinha sem itens próprios usa os da nave do Bipe.</summary>
        public static IReadOnlyList<Cosmetic> ForStory(string story) => story == SpaceStory ? SpaceItems : Items;

        /// <summary>Os itens de um slot na historinha.</summary>
        public static List<Cosmetic> ForSlot(string story, string slot) =>
            new List<Cosmetic>(ForStory(story)).FindAll(c => c.Slot == slot);

        /// <summary>Os mundos com itens na historinha, na ordem dos contadores.</summary>
        public static string[] Worlds(string story) => story == SpaceStory ? CosmeticWorld.Space : CosmeticWorld.All;

        private static void P(Transform t, PrimitiveType type, float x, float y, float z, float sx, float sy, float sz, Color c, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            var go = Art.Part(type, t, new Vector3(x, y, z), new Vector3(sx, sy, sz), c);
            go.transform.localRotation = Quaternion.Euler(rx, ry, rz);
        }

        private static void C(Transform t, float x, float y, float z, float sx, float sy, float sz, Color c, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            var go = Art.Cone(t, new Vector3(x, y, z), new Vector3(sx, sy, sz), c);
            go.transform.localRotation = Quaternion.Euler(rx, ry, rz);
        }

        // ---- cabeça (encaixe no centro da cabeça, raio 0,24) ----
        private static void ExplorerHat(Transform b)
        {
            P(b, PrimitiveType.Cylinder, 0, 0.2f, 0, 0.64f, 0.015f, 0.64f, Tan);
            P(b, PrimitiveType.Cylinder, 0, 0.27f, 0, 0.36f, 0.08f, 0.36f, Tan);
            P(b, PrimitiveType.Cylinder, 0, 0.23f, 0, 0.37f, 0.02f, 0.37f, Brown);
        }

        private static void LeafCrown(Transform b)
        {
            for (var i = 0; i < 6; i++)
            {
                var a = i * Mathf.PI / 3f;
                C(b, Mathf.Cos(a) * 0.2f, 0.17f, Mathf.Sin(a) * 0.2f, 0.1f, 0.22f, 0.06f, Green);
            }
            P(b, PrimitiveType.Sphere, 0, 0.2f, 0.2f, 0.09f, 0.09f, 0.09f, Red);
        }

        private static void MinerHelmet(Transform b)
        {
            P(b, PrimitiveType.Sphere, 0, 0.1f, 0, 0.56f, 0.36f, 0.56f, Yellow);
            P(b, PrimitiveType.Cylinder, 0, 0.04f, 0, 0.6f, 0.02f, 0.6f, Yellow);
            P(b, PrimitiveType.Cylinder, 0, 0.16f, 0.27f, 0.12f, 0.03f, 0.12f, Metal, 90f);
            P(b, PrimitiveType.Sphere, 0, 0.16f, 0.32f, 0.1f, 0.1f, 0.06f, new Color(1f, 1f, 0.8f));
        }

        private static void DivingCap(Transform b)
        {
            P(b, PrimitiveType.Sphere, 0, 0.08f, 0, 0.54f, 0.4f, 0.54f, Cyan);
            P(b, PrimitiveType.Sphere, -0.1f, 0.08f, 0.2f, 0.14f, 0.12f, 0.06f, Orange);
            P(b, PrimitiveType.Sphere, 0.1f, 0.08f, 0.2f, 0.14f, 0.12f, 0.06f, Orange);
            P(b, PrimitiveType.Cylinder, 0, 0.08f, 0.2f, 0.52f, 0.02f, 0.52f, Orange);
        }

        private static void SnowBeanie(Transform b)
        {
            P(b, PrimitiveType.Sphere, 0, 0.1f, 0, 0.54f, 0.36f, 0.54f, Red);
            P(b, PrimitiveType.Cylinder, 0, 0.03f, 0, 0.55f, 0.05f, 0.55f, White);
            P(b, PrimitiveType.Sphere, 0, 0.3f, 0, 0.14f, 0.14f, 0.14f, White);
        }

        private static void GoatHorns(Transform b)
        {
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Sphere, s * 0.14f, 0.18f, 0, 0.12f, 0.08f, 0.12f, Brown);
                C(b, s * 0.17f, 0.2f, 0, 0.1f, 0.3f, 0.1f, Tan, 0, 0, -s * 25f);
            }
        }

        // ---- costas (encaixe na face de trás do tronco; itens ficam em z < 0) ----
        private static void Cape(Transform b)
        {
            P(b, PrimitiveType.Cube, 0, -0.08f, -0.12f, 0.5f, 0.72f, 0.03f, Red);
            P(b, PrimitiveType.Sphere, 0, 0.26f, -0.06f, 0.4f, 0.1f, 0.14f, Red);
            P(b, PrimitiveType.Sphere, 0, 0.24f, 0.0f, 0.08f, 0.08f, 0.04f, Yellow);
        }

        private static void BatWings(Transform b)
        {
            var d = new Color(0.25f, 0.15f, 0.35f);
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cube, s * 0.32f, 0.12f, -0.14f, 0.5f, 0.3f, 0.02f, d, 0, 0, s * 20f);
                P(b, PrimitiveType.Cube, s * 0.28f, -0.12f, -0.14f, 0.34f, 0.2f, 0.02f, Purple, 0, 0, s * -15f);
                C(b, s * 0.55f, 0.2f, -0.14f, 0.08f, 0.2f, 0.04f, d, 0, 0, -s * 70f);
            }
        }

        private static void RocketPack(Transform b)
        {
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0f, -0.2f, 0.14f, 0.25f, 0.14f, Metal);
                C(b, s * 0.1f, 0.25f, -0.2f, 0.14f, 0.16f, 0.14f, Red);
                C(b, s * 0.1f, -0.25f, -0.2f, 0.1f, -0.2f, 0.1f, Orange);
            }
        }

        private static void DivingTank(Transform b)
        {
            P(b, PrimitiveType.Cylinder, 0, 0f, -0.2f, 0.18f, 0.3f, 0.18f, Yellow);
            P(b, PrimitiveType.Sphere, 0, 0.32f, -0.2f, 0.1f, 0.08f, 0.1f, Metal);
            P(b, PrimitiveType.Cylinder, 0.12f, 0.3f, -0.1f, 0.03f, 0.1f, 0.03f, new Color(0.15f, 0.15f, 0.18f), 0, 0, -50f);
        }

        private static void TurtleShell(Transform b)
        {
            var dark = new Color(0.3f, 0.4f, 0.15f);
            P(b, PrimitiveType.Sphere, 0, 0, -0.16f, 0.58f, 0.52f, 0.26f, Green);
            P(b, PrimitiveType.Sphere, 0, 0.1f, -0.28f, 0.18f, 0.18f, 0.04f, dark);
            P(b, PrimitiveType.Sphere, -0.14f, -0.08f, -0.27f, 0.14f, 0.14f, 0.04f, dark);
            P(b, PrimitiveType.Sphere, 0.14f, -0.08f, -0.27f, 0.14f, 0.14f, 0.04f, dark);
        }

        private static void ClimberPack(Transform b)
        {
            P(b, PrimitiveType.Cube, 0, 0, -0.2f, 0.36f, 0.5f, 0.2f, new Color(0.15f, 0.55f, 0.6f));
            P(b, PrimitiveType.Cube, 0, -0.1f, -0.32f, 0.26f, 0.2f, 0.05f, Orange);
            P(b, PrimitiveType.Cylinder, 0, -0.3f, -0.2f, 0.14f, 0.2f, 0.14f, Metal, 0, 0, 90f);
            P(b, PrimitiveType.Sphere, 0, 0.27f, -0.2f, 0.3f, 0.1f, 0.18f, Orange);
        }

        // ---- pés (encaixe na raiz, y = 0, pés em x = ±0,1) ----
        private static void SpringBoots(Transform b)
        {
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.03f, 0.04f, 0.17f, 0.08f, 0.28f, Red);
                for (var i = 0; i < 3; i++)
                    P(b, PrimitiveType.Cylinder, s * 0.1f, 0.09f + i * 0.06f, 0f, 0.13f, 0.012f, 0.13f, Metal);
            }
        }

        private static void Skates(Transform b)
        {
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cube, s * 0.1f, 0.02f, 0.04f, 0.03f, 0.05f, 0.36f, Metal);
                P(b, PrimitiveType.Cube, s * 0.1f, 0.08f, 0.04f, 0.15f, 0.03f, 0.3f, Cyan);
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.03f, 0.2f, 0.06f, 0.06f, 0.06f, Orange);
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.03f, -0.12f, 0.06f, 0.06f, 0.06f, Orange);
            }
        }

        private static void DuckFeet(Transform b)
        {
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cube, s * 0.1f, 0.015f, 0.14f, 0.22f, 0.03f, 0.3f, Orange);
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.03f, 0.3f, 0.16f, 0.03f, 0.08f, Orange);
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.04f, 0.0f, 0.12f, 0.06f, 0.1f, Yellow);
            }
        }

        private static void SnowBoots(Transform b)
        {
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.1f, 0.03f, 0.19f, 0.16f, 0.3f, White);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.2f, 0f, 0.19f, 0.05f, 0.19f, Cyan);
                P(b, PrimitiveType.Cube, s * 0.1f, 0.01f, 0.03f, 0.18f, 0.03f, 0.32f, new Color(0.2f, 0.25f, 0.4f));
            }
        }

        // ---- rastro: peças soltas atrás dos pés, cada vez menores e mais altas ----
        private static void Trail(Transform b, Color color, int count, PrimitiveType shape, float size)
        {
            for (var i = 0; i < count; i++)
            {
                var k = i / (float)count;
                var side = i % 2 == 0 ? -0.1f : 0.1f;
                var s = size * (1.2f - k * 0.6f);
                P(b, shape, side, 0.08f + k * 0.3f, -0.3f - k * 0.6f, s, s, s, color, k * 80f, k * 40f, 0f);
            }
        }

        // ---- biomas novos: cabeça ----
        private static void Turban(Transform b)
        {
            // Três voltas de pano, cada uma menor, e uma joia na frente.
            P(b, PrimitiveType.Sphere, 0, 0.1f, 0, 0.58f, 0.3f, 0.58f, Cream);
            P(b, PrimitiveType.Sphere, 0, 0.19f, -0.01f, 0.5f, 0.22f, 0.5f, Sand, 0, 0, 8f);
            P(b, PrimitiveType.Sphere, 0, 0.27f, -0.02f, 0.36f, 0.16f, 0.36f, Cream, 0, 0, -8f);
            P(b, PrimitiveType.Sphere, 0, 0.13f, 0.27f, 0.1f, 0.12f, 0.06f, Turquoise);
            C(b, 0, 0.25f, 0.25f, 0.06f, 0.14f, 0.03f, Orange, -20f);
        }

        private static void FireHelmet(Transform b)
        {
            // Capacete de bombeiro: aba que desce atrás, distintivo dourado e viseira cor de âmbar.
            P(b, PrimitiveType.Sphere, 0, 0.1f, 0, 0.56f, 0.36f, 0.56f, FireRed);
            P(b, PrimitiveType.Cylinder, 0, 0.03f, -0.06f, 0.66f, 0.02f, 0.76f, FireRed, -6f);
            P(b, PrimitiveType.Cube, 0, 0.26f, 0, 0.06f, 0.08f, 0.5f, new Color(0.6f, 0.05f, 0.04f));
            P(b, PrimitiveType.Cube, 0, 0.17f, 0.26f, 0.16f, 0.14f, 0.03f, Yellow, -15f);
            P(b, PrimitiveType.Sphere, 0, 0.02f, 0.27f, 0.34f, 0.1f, 0.05f, new Color(1f, 0.65f, 0.15f), 10f);
        }

        private static void FlameCrown(Transform b)
        {
            // Aro dourado e chamas: vermelhas atrás, laranja e amarelas por cima, mais altas na frente.
            P(b, PrimitiveType.Cylinder, 0, 0.16f, 0, 0.46f, 0.04f, 0.46f, Yellow);
            for (var i = 0; i < 8; i++)
            {
                var a = i * Mathf.PI / 4f;
                var front = 0.5f + 0.5f * Mathf.Sin(a);
                var c = i % 2 == 0 ? Orange : FireRed;
                C(b, Mathf.Cos(a) * 0.2f, 0.26f, Mathf.Sin(a) * 0.2f, 0.11f, 0.18f + front * 0.12f, 0.11f, c);
            }
            for (var i = 0; i < 4; i++)
            {
                var a = Mathf.PI / 4f + i * Mathf.PI / 2f;
                C(b, Mathf.Cos(a) * 0.12f, 0.3f, Mathf.Sin(a) * 0.12f, 0.08f, 0.2f, 0.08f, Yellow);
            }
        }

        private static void PomPomBeanie(Transform b)
        {
            // Gorro branco listrado de azul, com abas nas orelhas e um pompom azul grande.
            P(b, PrimitiveType.Sphere, 0, 0.1f, 0, 0.54f, 0.38f, 0.54f, White);
            P(b, PrimitiveType.Cylinder, 0, 0.16f, 0, 0.5f, 0.03f, 0.5f, DeepBlue);
            P(b, PrimitiveType.Cylinder, 0, 0.03f, 0, 0.56f, 0.05f, 0.56f, Cyan);
            for (var s = -1; s <= 1; s += 2)
                P(b, PrimitiveType.Sphere, s * 0.25f, -0.06f, 0, 0.08f, 0.2f, 0.14f, Cyan);
            P(b, PrimitiveType.Sphere, 0, 0.32f, 0, 0.2f, 0.2f, 0.2f, DeepBlue);
        }

        private static void FrogHat(Transform b)
        {
            // Chapéu de sapo: cúpula verde, dois olhos grandes em cima e um sorriso.
            P(b, PrimitiveType.Sphere, 0, 0.1f, 0, 0.56f, 0.34f, 0.56f, Frog);
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Sphere, s * 0.12f, 0.27f, 0.08f, 0.17f, 0.17f, 0.17f, Frog);
                P(b, PrimitiveType.Sphere, s * 0.12f, 0.29f, 0.14f, 0.12f, 0.12f, 0.08f, White);
                P(b, PrimitiveType.Sphere, s * 0.12f, 0.29f, 0.18f, 0.06f, 0.07f, 0.03f, Black);
            }
            P(b, PrimitiveType.Cube, 0, 0.06f, 0.27f, 0.26f, 0.025f, 0.03f, new Color(0.9f, 0.35f, 0.45f));
        }

        private static void Halo(Transform b)
        {
            // Aro de contas douradas flutuando acima da cabeça.
            const int beads = 14;
            for (var i = 0; i < beads; i++)
            {
                var a = i * Mathf.PI * 2f / beads;
                P(b, PrimitiveType.Sphere, Mathf.Cos(a) * 0.18f, 0.38f, Mathf.Sin(a) * 0.18f, 0.08f, 0.06f, 0.08f, Yellow);
            }
        }

        // ---- biomas novos: costas ----
        private static void SandCape(Transform b)
        {
            // Capa comprida cor de areia com duas listras e fecho turquesa.
            P(b, PrimitiveType.Cube, 0, -0.14f, -0.12f, 0.56f, 0.84f, 0.03f, Sand, -6f);
            P(b, PrimitiveType.Cube, 0, -0.3f, -0.1f, 0.57f, 0.06f, 0.035f, Orange, -6f);
            P(b, PrimitiveType.Cube, 0, -0.44f, -0.09f, 0.57f, 0.04f, 0.035f, Brown, -6f);
            P(b, PrimitiveType.Sphere, 0, 0.26f, -0.06f, 0.44f, 0.1f, 0.14f, Cream);
            P(b, PrimitiveType.Sphere, 0, 0.24f, 0.0f, 0.1f, 0.1f, 0.05f, Turquoise);
        }

        private static void Scarf(Transform b)
        {
            // Volta no pescoço e duas pontas compridas listradas, tortas como se o vento soprasse.
            P(b, PrimitiveType.Cylinder, 0, 0.3f, 0.24f, 0.6f, 0.05f, 0.6f, DeepBlue);
            P(b, PrimitiveType.Cylinder, 0, 0.27f, 0.24f, 0.62f, 0.02f, 0.62f, White);
            P(b, PrimitiveType.Sphere, 0, 0.26f, -0.14f, 0.22f, 0.13f, 0.16f, DeepBlue);
            for (var tail = 0; tail < 2; tail++)
            {
                var x = tail == 0 ? -0.08f : 0.06f;
                var lean = tail == 0 ? 10f : -18f;
                // Fica atrás da mochila do robô; as listras se encostam para parecer um pano só.
                var side = tail == 0 ? -1f : 1f;
                for (var i = 0; i < 6; i++)
                {
                    var y = 0.22f - i * 0.09f;
                    var drift = i * i * 0.006f * side;
                    P(b, PrimitiveType.Cube, x + drift, y, -0.2f - i * 0.015f, 0.13f, 0.1f, 0.03f, i % 2 == 0 ? DeepBlue : White, -6f, 0, lean * i / 5f);
                }
                P(b, PrimitiveType.Sphere, x + 25 * 0.006f * side, -0.27f, -0.29f, 0.13f, 0.05f, 0.05f, Cyan);
            }
        }

        private static void LeafCape(Transform b)
        {
            // Uma folha grande nas costas: nervura no meio, veias para os lados e o cabinho em cima.
            P(b, PrimitiveType.Sphere, 0, -0.1f, -0.12f, 0.58f, 0.86f, 0.04f, Frog);
            P(b, PrimitiveType.Cube, 0, -0.1f, -0.145f, 0.03f, 0.76f, 0.02f, Leaf);
            for (var i = 0; i < 3; i++)
            for (var s = -1; s <= 1; s += 2)
                P(b, PrimitiveType.Cube, s * 0.1f, 0.08f - i * 0.18f, -0.145f, 0.2f, 0.02f, 0.02f, Leaf, 0, 0, s * 30f);
            P(b, PrimitiveType.Cylinder, 0, 0.33f, -0.1f, 0.04f, 0.06f, 0.04f, Brown);
        }

        private static void FeatherWings(Transform b)
        {
            // Asinhas brancas: três penas por lado, abertas em leque, com ponta azul-clara.
            for (var s = -1; s <= 1; s += 2)
            {
                for (var i = 0; i < 3; i++)
                {
                    var len = 0.42f - i * 0.1f;
                    var angle = 20f - i * 28f;
                    var dir = Quaternion.Euler(0, 0, s * angle) * new Vector3(s, 0, 0);
                    var mid = new Vector3(s * 0.12f, 0.12f, -0.16f) + dir * (len * 0.5f);
                    P(b, PrimitiveType.Sphere, mid.x, mid.y, mid.z, len, 0.13f, 0.04f, White, 0, 0, s * angle);
                    var tip = new Vector3(s * 0.12f, 0.12f, -0.17f) + dir * (len * 0.9f);
                    P(b, PrimitiveType.Sphere, tip.x, tip.y, tip.z, 0.1f, 0.08f, 0.045f, Ice, 0, 0, s * angle);
                }
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.12f, -0.15f, 0.14f, 0.16f, 0.06f, White);
            }
        }

        // ---- biomas novos: pés ----
        private static void Sandals(Transform b)
        {
            // Sola fina marrom e tiras cruzadas no peito do pé.
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cube, s * 0.1f, 0.012f, 0.04f, 0.17f, 0.025f, 0.32f, Brown);
                P(b, PrimitiveType.Cube, s * 0.1f, 0.06f, 0.1f, 0.18f, 0.025f, 0.04f, Sand, 0, 25f, 0);
                P(b, PrimitiveType.Cube, s * 0.1f, 0.06f, 0.1f, 0.18f, 0.025f, 0.04f, Sand, 0, -25f, 0);
                P(b, PrimitiveType.Cube, s * 0.1f, 0.07f, -0.06f, 0.18f, 0.025f, 0.04f, Sand);
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.08f, 0.1f, 0.05f, 0.05f, 0.05f, Turquoise);
            }
        }

        private static void FireBoots(Transform b)
        {
            // Botas vermelhas de sola preta bem grossa e faixa amarela que brilha no escuro.
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cube, s * 0.1f, 0.03f, 0.04f, 0.16f, 0.06f, 0.32f, Black);
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.12f, 0.04f, 0.19f, 0.14f, 0.3f, FireRed);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.2f, 0f, 0.18f, 0.06f, 0.18f, FireRed);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.2f, 0f, 0.19f, 0.02f, 0.19f, Yellow);
            }
        }

        private static void IceSkates(Transform b)
        {
            // Bota branca alta sobre uma lâmina fina de metal com a ponta enrolada.
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cube, s * 0.1f, 0.03f, 0.03f, 0.02f, 0.06f, 0.38f, Metal);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.06f, 0.22f, 0.05f, 0.01f, 0.05f, Metal, 0, 0, 90f);
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.13f, 0.03f, 0.17f, 0.14f, 0.28f, White);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.22f, 0f, 0.16f, 0.06f, 0.16f, White);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.26f, 0f, 0.17f, 0.015f, 0.17f, Ice);
                P(b, PrimitiveType.Cube, s * 0.1f, 0.17f, 0.12f, 0.06f, 0.04f, 0.08f, Cyan);
            }
        }

        private static void Galoshes(Transform b)
        {
            // Galochas amarelas altas, de bico redondo e sola verde-escura.
            for (var s = -1; s <= 1; s += 2)
            {
                P(b, PrimitiveType.Cube, s * 0.1f, 0.015f, 0.05f, 0.16f, 0.03f, 0.3f, Leaf);
                P(b, PrimitiveType.Sphere, s * 0.1f, 0.08f, 0.06f, 0.19f, 0.14f, 0.3f, Boot);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.2f, 0f, 0.18f, 0.1f, 0.18f, Boot);
                P(b, PrimitiveType.Cylinder, s * 0.1f, 0.3f, 0f, 0.2f, 0.015f, 0.2f, Orange);
            }
        }

        // ---- biomas novos: rastro ----
        private static readonly Color[] Rainbow =
        {
            new Color(0.95f, 0.2f, 0.2f), new Color(1f, 0.55f, 0.15f), new Color(1f, 0.9f, 0.2f),
            new Color(0.3f, 0.8f, 0.3f), new Color(0.25f, 0.55f, 1f), new Color(0.6f, 0.3f, 0.85f),
        };

        private static void RainbowTrail(Transform b)
        {
            // Bolinhas de nuvem, uma de cada cor do arco-íris, subindo atrás dos pés.
            for (var i = 0; i < Rainbow.Length; i++)
            {
                var k = i / (float)Rainbow.Length;
                var side = i % 2 == 0 ? -0.08f : 0.08f;
                var size = 0.1f * (1.2f - k * 0.5f);
                P(b, PrimitiveType.Sphere, side, 0.1f + k * 0.3f, -0.3f - k * 0.6f, size * 1.3f, size, size, Rainbow[i]);
            }
        }
    }
}
