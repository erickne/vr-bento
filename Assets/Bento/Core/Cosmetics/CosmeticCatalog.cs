using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Os 24 itens fixos do jogo (6 por mundo), todos desenhados por código.</summary>
    public static class CosmeticCatalog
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
        };

        /// <summary>Todos os itens, em ordem fixa.</summary>
        public static IReadOnlyList<Cosmetic> All => Items;

        /// <summary>O item com esse id, ou null.</summary>
        public static Cosmetic Find(string id)
        {
            if (id == null) return null;
            for (var i = 0; i < Items.Count; i++) if (Items[i].Id == id) return Items[i];
            return null;
        }

        /// <summary>Os itens escondidos num mundo.</summary>
        public static List<Cosmetic> ForWorld(string world) => Items.FindAll(c => c.World == world);

        /// <summary>Os itens de um slot.</summary>
        public static List<Cosmetic> ForSlot(string slot) => Items.FindAll(c => c.Slot == slot);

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
    }
}
