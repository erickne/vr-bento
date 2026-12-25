using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Os adereços das cenas de história, montados por código: os personagens que já existem (cervo, encapuzado,
    /// Três-Olhos, Zuca, bichos de lata) e as coisas novas (mão de fumaça, sombra do Grão-Capuz, pinturas da caverna,
    /// retrato, disco procurando, luz de casa...). Todos com o pé na origem, olhando para +Z.
    /// </summary>
    public static class StoryProps
    {
        private static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
        private static readonly Color Smoke = new Color(0.45f, 0.43f, 0.48f);
        private static readonly Color DarkSmoke = new Color(0.22f, 0.2f, 0.25f);
        private static readonly Color Ember = new Color(1f, 0.45f, 0.1f);
        private static readonly Color Flame = new Color(1f, 0.35f, 0.08f);
        private static readonly Color FlameCore = new Color(1f, 0.85f, 0.2f);
        private static readonly Color Purple = new Color(0.45f, 0.2f, 0.6f);
        private static readonly Color Rust = new Color(0.62f, 0.36f, 0.2f);
        private static readonly Color OldTin = new Color(0.5f, 0.5f, 0.48f);
        private static readonly Color Wall = new Color(0.36f, 0.3f, 0.34f);
        private static readonly Color Chalk = new Color(0.95f, 0.9f, 0.8f);
        private static readonly Color AlienGreen = new Color(0.45f, 0.85f, 0.5f);
        private static readonly Color Sack = new Color(0.55f, 0.4f, 0.25f);
        private static readonly Color Bunny = new Color(0.97f, 0.95f, 0.93f);
        private static readonly Color Pink = new Color(1f, 0.65f, 0.75f);
        private static readonly Color Holo = new Color(0.4f, 0.9f, 1f);
        private static readonly Color Stone = new Color(0.55f, 0.53f, 0.52f);
        private static readonly Color Mud = new Color(0.25f, 0.18f, 0.1f);
        private static Material _beam;

        /// <summary>Os tipos que este montador conhece (o teste de conteúdo confere o JSON contra eles).</summary>
        public static readonly string[] Kinds =
        {
            "smoke", "glint", "gear", "deer", "hooded", "alien", "alienkid", "frog", "tinfrog", "flamemark", "sack",
            "mudcrown", "lantern", "bigshadow", "embereyes", "charger", "ferrugem", "dronequeen", "portrait", "saucer",
            "saucerbeam", "nutplanet", "painting1", "painting2", "painting3", "smokehand", "ship", "zuca", "yeti",
            "bunny", "cloak", "junk", "lever", "magmastone", "musicbox", "homelight", "tinbaby", "fire", "oildrop",
            "magma", "stars", "volcano", "wingshadow", "icerock", "worldmap", "bolt", "burrow", "oldtin", "redrock"
        };

        /// <summary>Monta o adereço kind sob parent. Tipo desconhecido devolve null (o diretor põe um enfeite simples).</summary>
        public static GameObject Build(string kind, Transform parent)
        {
            if (System.Array.IndexOf(Kinds, kind) < 0) return null;
            var root = new GameObject(kind);
            root.transform.SetParent(parent, false);
            var t = root.transform;
            switch (kind)
            {
                case "smoke": BuildSmoke(t); break;
                case "glint": Glint(t); break;
                case "gear": Gear(t, Vector3.up * 0.4f, 0.6f, Gold); break;
                case "deer": VillainLook.Build(t, "deer"); break;
                case "hooded": VillainLook.Build(t, "hooded"); break;
                case "alien": VillainLook.Build(t, "alien"); Kind(t); break;
                case "alienkid": VillainLook.Build(t, "alien"); Kind(t); t.localScale = Vector3.one * 0.5f; break;
                case "frog": Frog(t); break;
                case "tinfrog":
                    BaddieLook.Build(t, "hopper");
                    WindKey(t, new Vector3(0f, 0.75f, -0.45f));
                    FlameMark(t, new Vector3(0f, 0.6f, -0.42f), 0.35f, true);
                    break;
                case "flamemark": FlameMark(t, Vector3.zero, 1f, false); break;
                case "sack": SackProp(t); break;
                case "mudcrown": MudCrown(t); break;
                case "lantern": Lantern(t, Vector3.zero); break;
                case "bigshadow": BigShadow(t); break;
                case "embereyes": EmberEyes(t, Vector3.zero, 1f); break;
                case "charger": BaddieLook.Build(t, "charger"); FlameMark(t, new Vector3(0.45f, 0.6f, 0f), 0.3f, true, 90f); break;
                case "ferrugem": BaddieLook.Build(t, "robot", Rust); break;
                case "dronequeen": DroneQueen(t); break;
                case "portrait": Portrait(t); break;
                case "saucer": Saucer(t, false); break;
                case "saucerbeam": Saucer(t, true); break;
                case "nutplanet": NutPlanet(t); break;
                case "painting1": Painting(t, 1); break;
                case "painting2": Painting(t, 2); break;
                case "painting3": Painting(t, 3); break;
                case "smokehand": SmokeHand(t); break;
                case "ship": Ship(t); break;
                case "zuca": ZucaLook.Build(t); break;
                case "yeti": BaddieLook.Build(t, "yeti"); break;
                case "bunny": BunnyProp(t); break;
                case "cloak": Cloak(t); break;
                case "junk": Junk(t); break;
                case "lever": Lever(t); break;
                case "magmastone": MagmaStone(t); break;
                case "musicbox": MusicBox(t); break;
                case "homelight": HomeLight(t); break;
                case "tinbaby": BaddieLook.Build(t, "hopper"); t.localScale = Vector3.one * 0.55f; break;
                case "fire": Fire(t, Vector3.zero, 1f); break;
                case "oildrop": P(PrimitiveType.Sphere, t, new Vector3(0f, 0.08f, 0f), new Vector3(0.12f, 0.16f, 0.12f), new Color(0.15f, 0.12f, 0.08f)); break;
                case "magma": BaddieLook.Build(t, "magma"); break;
                case "stars": Stars(t); break;
                case "volcano": Volcano(t, 1f); break;
                case "wingshadow": WingShadow(t); break;
                case "icerock": Art.Rock(t, new Vector3(0f, 0.65f, 0f), new Vector3(1.8f, 1.6f, 1.4f), new Color(0.75f, 0.9f, 1f)); break;
                case "redrock": Art.Rock(t, new Vector3(0f, 0.5f, 0f), new Vector3(1.8f, 1.3f, 1.4f), new Color(0.75f, 0.3f, 0.2f)); break;
                case "worldmap": WorldMap(t); break;
                case "bolt": P(PrimitiveType.Cylinder, t, new Vector3(0f, 0.05f, 0f), new Vector3(0.1f, 0.05f, 0.1f), OldTin); break;
                case "burrow": Burrow(t); break;
                case "oldtin": BaddieLook.Build(t, "hopper", OldTin); t.localScale = Vector3.one * 0.7f; break;
            }
            return root;
        }

        private static GameObject P(PrimitiveType type, Transform parent, Vector3 at, Vector3 size, Color color) =>
            Art.Part(type, parent, at, size, color);

        private static Transform Group(string name, Transform parent, Vector3 at)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = at;
            return g;
        }

        private static Light Lamp(Transform parent, Vector3 at, Color color, float range, float intensity)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        private static StoryPulse Pulse(Transform t, Light lamp, float hz, float intensity, Transform grow = null)
        {
            var p = t.gameObject.AddComponent<StoryPulse>();
            p.Lamp = lamp;
            p.Hz = hz;
            p.Intensity = intensity;
            p.Grow = grow;
            return p;
        }

        // Fumacinha: bolas cinza empilhadas que sobem e recomeçam.
        private static void BuildSmoke(Transform t)
        {
            var column = Group("Column", t, Vector3.zero);
            for (var i = 0; i < 5; i++)
                P(PrimitiveType.Sphere, column, new Vector3(Mathf.Sin(i * 1.7f) * 0.25f, i * 0.55f, 0f), Vector3.one * (0.5f + i * 0.18f), Smoke);
            var p = t.gameObject.AddComponent<StoryPulse>();
            p.Rise = column;
            p.RiseSpeed = 0.35f;
            p.RiseHeight = 0.8f;
        }

        private static void Gear(Transform t, Vector3 at, float size, Color color)
        {
            var g = Group("Gear", t, at);
            g.localRotation = Quaternion.Euler(90f, 0f, 0f);
            P(PrimitiveType.Cylinder, g, Vector3.zero, new Vector3(size, size * 0.12f, size), color);
            for (var i = 0; i < 8; i++)
            {
                var a = i * 45f * Mathf.Deg2Rad;
                var tooth = P(PrimitiveType.Cube, g, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size * 0.55f, new Vector3(size * 0.2f, size * 0.12f, size * 0.2f), color);
                tooth.transform.localRotation = Quaternion.Euler(0f, -i * 45f, 0f);
            }
        }

        // Brilho de engrenagem caída ao longe: grande, dourada e com luz, para ler do alto.
        private static void Glint(Transform t)
        {
            Gear(t, Vector3.up * 0.8f, 1.2f, Gold);
            Pulse(t, Lamp(t, Vector3.up * 1.2f, Gold, 6f, 3f), 1.2f, 3f, t.GetChild(0));
        }

        private static void Frog(Transform t)
        {
            var green = new Color(0.3f, 0.7f, 0.25f);
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.15f, 0f), new Vector3(0.4f, 0.28f, 0.45f), green);
            for (var s = -1; s <= 1; s += 2)
            {
                P(PrimitiveType.Sphere, t, new Vector3(s * 0.1f, 0.3f, 0.12f), Vector3.one * 0.12f, Color.white);
                P(PrimitiveType.Sphere, t, new Vector3(s * 0.1f, 0.31f, 0.17f), Vector3.one * 0.05f, Color.black);
            }
        }

        private static void WindKey(Transform t, Vector3 at)
        {
            var key = Group("WindKey", t, at);
            P(PrimitiveType.Cylinder, key, new Vector3(0f, 0f, -0.1f), new Vector3(0.06f, 0.1f, 0.06f), Gold).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            P(PrimitiveType.Sphere, key, new Vector3(-0.13f, 0f, -0.22f), new Vector3(0.2f, 0.14f, 0.06f), Gold);
            P(PrimitiveType.Sphere, key, new Vector3(0.13f, 0f, -0.22f), new Vector3(0.2f, 0.14f, 0.06f), Gold);
        }

        // A marca de fogo: uma chama de três línguas, pintada (fina) ou em pé.
        private static void FlameMark(Transform t, Vector3 at, float size, bool painted, float yaw = 180f)
        {
            var m = Group("FlameMark", t, at);
            m.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var depth = painted ? 0.03f : 0.25f;
            P(PrimitiveType.Sphere, m, new Vector3(0f, 0.2f * size, 0f), new Vector3(0.5f * size, 0.4f * size, depth), Flame);
            Art.Cone(m, new Vector3(0f, 0.3f * size, 0f), new Vector3(0.35f * size, 0.6f * size, depth), Flame);
            Art.Cone(m, new Vector3(-0.17f * size, 0.22f * size, 0f), new Vector3(0.2f * size, 0.4f * size, depth), Flame);
            Art.Cone(m, new Vector3(0.17f * size, 0.22f * size, 0f), new Vector3(0.2f * size, 0.4f * size, depth), Flame);
            P(PrimitiveType.Sphere, m, new Vector3(0f, 0.2f * size, painted ? -0.01f : -0.05f), new Vector3(0.22f * size, 0.22f * size, depth), FlameCore);
        }

        private static void SackProp(Transform t)
        {
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.3f, 0f), new Vector3(0.6f, 0.6f, 0.5f), Sack);
            Art.Cone(t, new Vector3(0f, 0.55f, 0f), new Vector3(0.25f, 0.2f, 0.25f), Sack);
            FlameMark(t, new Vector3(0f, 0.15f, 0.25f), 0.45f, true);
        }

        // Coroa de chamas desenhada na lama, deitada, com o graveto ao lado.
        private static void MudCrown(Transform t)
        {
            var c = Group("Drawing", t, new Vector3(0f, 0.03f, 0f));
            c.localRotation = Quaternion.Euler(90f, 180f, 0f);
            P(PrimitiveType.Cube, c, Vector3.zero, new Vector3(1.2f, 0.12f, 0.03f), Mud);
            for (var i = -2; i <= 2; i++)
            {
                var tall = i == 0 ? 0.2f : 0f;
                Art.Cone(c, new Vector3(i * 0.28f, 0.05f, 0f), new Vector3(0.16f, 0.45f + tall, 0.03f), Mud);
                Art.Cone(c, new Vector3(i * 0.28f, 0.5f + tall, 0f), new Vector3(0.12f, 0.25f, 0.03f), Flame);
            }
            var stick = P(PrimitiveType.Cylinder, t, new Vector3(0.8f, 0.05f, -0.2f), new Vector3(0.05f, 0.4f, 0.05f), new Color(0.45f, 0.3f, 0.15f));
            stick.transform.localRotation = Quaternion.Euler(0f, 30f, 80f);
        }

        private static void Lantern(Transform t, Vector3 at)
        {
            var l = Group("Lantern", t, at);
            var frame = new Color(0.3f, 0.25f, 0.2f);
            P(PrimitiveType.Cylinder, l, new Vector3(0f, 0.2f, 0f), new Vector3(0.22f, 0.2f, 0.22f), FlameCore);
            P(PrimitiveType.Cylinder, l, new Vector3(0f, 0.42f, 0f), new Vector3(0.26f, 0.03f, 0.26f), frame);
            P(PrimitiveType.Cylinder, l, new Vector3(0f, -0.01f, 0f), new Vector3(0.26f, 0.03f, 0.26f), frame);
            Pulse(l, Lamp(l, new Vector3(0f, 0.3f, 0f), FlameCore, 6f, 2.5f), 3f, 2.5f);
        }

        // A sombra enorme do Grão-Capuz: um vulto escuro de capuz pontudo, bem mais alto que a criança.
        private static void BigShadow(Transform t)
        {
            var dark = new Color(0.08f, 0.05f, 0.12f);
            P(PrimitiveType.Capsule, t, new Vector3(0f, 1.6f, 0f), new Vector3(1.8f, 1.6f, 0.4f), dark);
            Art.Cone(t, new Vector3(0f, 2.8f, 0f), new Vector3(1.4f, 2.2f, 0.4f), dark);
            var arm = P(PrimitiveType.Capsule, t, new Vector3(1.1f, 2.2f, 0f), new Vector3(0.4f, 1f, 0.3f), dark);
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, 60f);
            P(PrimitiveType.Sphere, t, new Vector3(-0.25f, 3.1f, 0.22f), new Vector3(0.18f, 0.1f, 0.05f), FlameCore);
            P(PrimitiveType.Sphere, t, new Vector3(0.25f, 3.1f, 0.22f), new Vector3(0.18f, 0.1f, 0.05f), FlameCore);
        }

        // Dois olhos de brasa no meio de uma nuvem de fumaça escura.
        private static void EmberEyes(Transform t, Vector3 at, float size)
        {
            var e = Group("EmberEyes", t, at);
            for (var i = 0; i < 7; i++)
            {
                var a = i / 7f * Mathf.PI * 2f;
                P(PrimitiveType.Sphere, e, new Vector3(Mathf.Cos(a) * 1.3f, Mathf.Sin(a) * 0.7f, -0.3f) * size, Vector3.one * 1.3f * size, DarkSmoke);
            }
            P(PrimitiveType.Sphere, e, new Vector3(0f, 0f, -0.4f) * size, new Vector3(2.4f, 1.6f, 1f) * size, DarkSmoke);
            P(PrimitiveType.Sphere, e, new Vector3(-0.5f, 0.1f, 0.25f) * size, new Vector3(0.45f, 0.25f, 0.2f) * size, Ember);
            P(PrimitiveType.Sphere, e, new Vector3(0.5f, 0.1f, 0.25f) * size, new Vector3(0.45f, 0.25f, 0.2f) * size, Ember);
            Pulse(e, Lamp(e, new Vector3(0f, 0f, 1f) * size, Ember, 8f * size, 3f), 0.6f, 3f);
        }

        private static void DroneQueen(Transform t)
        {
            BaddieLook.Build(t, "vulture", new Color(0.55f, 0.58f, 0.65f));
            t.localScale = Vector3.one * 2.5f;
            Gear(t, new Vector3(-0.25f, -0.1f, 0.1f), 0.3f, Gold);
            Gear(t, new Vector3(0.25f, -0.1f, 0.1f), 0.3f, Gold);
        }

        // Retrato com três pequenininhos de três olhos.
        private static void Portrait(Transform t)
        {
            P(PrimitiveType.Cube, t, new Vector3(0f, 0.5f, 0f), new Vector3(0.7f, 0.55f, 0.05f), Gold);
            P(PrimitiveType.Cube, t, new Vector3(0f, 0.5f, 0.03f), new Vector3(0.6f, 0.45f, 0.02f), new Color(0.75f, 0.9f, 1f));
            for (var i = -1; i <= 1; i++)
            {
                var head = new Vector3(i * 0.18f, 0.48f, 0.05f);
                P(PrimitiveType.Sphere, t, head, new Vector3(0.14f, 0.15f, 0.02f), AlienGreen);
                for (var k = -1; k <= 1; k++)
                    P(PrimitiveType.Sphere, t, head + new Vector3(k * 0.035f, 0.02f, 0.012f), Vector3.one * 0.03f, Color.black);
            }
        }

        private static void Saucer(Transform t, bool beam)
        {
            P(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(3f, 0.5f, 3f), new Color(0.7f, 0.75f, 0.82f));
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.3f, 0f), new Vector3(1.2f, 0.9f, 1.2f), new Color(0.5f, 0.9f, 0.85f));
            for (var i = 0; i < 6; i++)
            {
                var a = i / 6f * Mathf.PI * 2f;
                P(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a) * 1.3f, -0.05f, Mathf.Sin(a) * 1.3f), Vector3.one * 0.2f, FlameCore);
            }
            if (!beam) return;
            // O facho de luz que varre o chão: cone claro e transparente para baixo, com luz.
            var cone = Art.Cone(t, new Vector3(0f, -6f, 0f), new Vector3(3f, 6f, 3f), Color.white);
            var r = cone.GetComponent<MeshRenderer>();
            r.sharedMaterial = BeamMaterial();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Lamp(t, new Vector3(0f, -3f, 0f), new Color(1f, 0.97f, 0.7f), 9f, 2f);
        }

        private static Material BeamMaterial()
        {
            if (_beam != null) return _beam;
            _beam = new Material(Ambient.ParticleMaterial()) { name = "StoryBeam", color = new Color(1f, 0.97f, 0.7f, 0.25f) };
            return _beam;
        }

        // O Planeta Parafuso: uma porca sextavada de luz azul, com robozinhos acenando em cima.
        private static void NutPlanet(Transform t)
        {
            var n = Group("Nut", t, new Vector3(0f, 0.6f, 0f));
            for (var i = 0; i < 6; i++)
            {
                var a = i * 60f;
                var side = P(PrimitiveType.Cube, n, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.43f), new Vector3(0.5f, 0.35f, 0.08f), Holo);
                side.transform.localRotation = Quaternion.Euler(0f, a, 0f);
            }
            P(PrimitiveType.Cylinder, n, Vector3.zero, new Vector3(0.35f, 0.18f, 0.35f), new Color(0.1f, 0.2f, 0.3f));
            for (var i = 0; i < 3; i++)
            {
                var a = (i * 120f + 30f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(a) * 0.35f, 0.22f, Mathf.Sin(a) * 0.35f);
                P(PrimitiveType.Cube, n, at, new Vector3(0.08f, 0.1f, 0.08f), Color.white);
                P(PrimitiveType.Sphere, n, at + Vector3.up * 0.09f, Vector3.one * 0.07f, Holo);
            }
            Pulse(n, Lamp(n, Vector3.zero, Holo, 4f, 2f), 0.7f, 2f, n).GrowAmount = 0.06f;
        }

        // As três pinturas da caverna, em giz claro numa laje escura de pedra.
        private static void Painting(Transform t, int which)
        {
            P(PrimitiveType.Cube, t, new Vector3(0f, 1.1f, 0f), new Vector3(2.2f, 1.7f, 0.15f), Wall);
            var face = Group("Drawing", t, new Vector3(0f, 1.1f, 0.09f));
            const float flat = 0.02f;
            if (which == 3)
                P(PrimitiveType.Cube, face, new Vector3(0f, 0f, -0.005f), new Vector3(2f, 1.5f, flat), new Color(0.1f, 0.08f, 0.12f));
            var king = which == 3 ? new Vector3(-0.45f, -0.25f, 0.01f) : new Vector3(0f, -0.3f, 0.01f);
            // O rei: redondo, de fogo, com coroa.
            P(PrimitiveType.Sphere, face, king, new Vector3(0.6f, 0.55f, flat), Flame);
            P(PrimitiveType.Sphere, face, king + new Vector3(0f, -0.02f, 0.005f), new Vector3(0.38f, 0.33f, flat), FlameCore);
            for (var i = -1; i <= 1; i++)
                Art.Cone(face, king + new Vector3(i * 0.13f, 0.24f, 0.01f), new Vector3(0.1f, 0.18f, flat), Gold);
            // Olhos fechados (dormindo) no primeiro, abertos nos outros.
            for (var s = -1; s <= 1; s += 2)
                P(PrimitiveType.Cube, face, king + new Vector3(s * 0.1f, 0.02f, 0.02f), which == 1 ? new Vector3(0.1f, 0.02f, flat) : new Vector3(0.06f, 0.06f, flat), Color.black);
            switch (which)
            {
                case 1:
                    // Bichinhos de lata em volta e o vulcão em giz.
                    foreach (var x in new[] { -0.75f, -0.45f, 0.45f, 0.75f })
                        P(PrimitiveType.Sphere, face, new Vector3(x, -0.5f, 0.01f), new Vector3(0.16f, 0.12f, flat), Chalk);
                    Art.Cone(face, new Vector3(0f, -0.75f, -0.005f), new Vector3(1.8f, 0.4f, flat), new Color(0.48f, 0.4f, 0.42f));
                    break;
                case 2:
                    // Uma estrela caindo com rastro, e o rei de olhos abertos.
                    P(PrimitiveType.Sphere, face, new Vector3(0.5f, 0.45f, 0.01f), new Vector3(0.2f, 0.2f, flat), FlameCore);
                    for (var i = 1; i <= 4; i++)
                        P(PrimitiveType.Sphere, face, new Vector3(0.5f + i * 0.1f, 0.45f + i * 0.08f, 0.01f), Vector3.one * (0.12f - i * 0.02f), Chalk);
                    break;
                case 3:
                    // Sozinho no escuro, olhando uma engrenagem que brilha longe.
                    Gear(face, new Vector3(0.6f, 0.4f, 0.02f), 0.22f, Gold);
                    break;
            }
        }

        // A mão de fumaça do Rei Magma: palma, quatro dedos e polegar de fumaça, com dois olhos de brasa.
        private static void SmokeHand(Transform t)
        {
            var hand = Group("Hand", t, new Vector3(0f, 4f, 0f));
            P(PrimitiveType.Sphere, hand, Vector3.zero, new Vector3(3.2f, 3.4f, 1.4f), DarkSmoke);
            for (var i = 0; i < 4; i++)
            {
                var x = -1.2f + i * 0.8f;
                var finger = P(PrimitiveType.Capsule, hand, new Vector3(x, 2.4f, 0.3f), new Vector3(0.7f, 1.3f, 0.7f), Smoke);
                finger.transform.localRotation = Quaternion.Euler(-25f, 0f, x * -6f);
            }
            var thumb = P(PrimitiveType.Capsule, hand, new Vector3(-2f, 0.4f, 0.4f), new Vector3(0.75f, 1.1f, 0.75f), Smoke);
            thumb.transform.localRotation = Quaternion.Euler(-20f, 0f, 55f);
            P(PrimitiveType.Capsule, t, new Vector3(0f, 1.2f, -0.3f), new Vector3(2f, 2.4f, 1.2f), DarkSmoke);
            EmberEyes(hand, new Vector3(0f, -0.2f, 0.75f), 0.6f);
        }

        // A nave do Bipe: branca com bico vermelho e foguinho embaixo.
        private static void Ship(Transform t)
        {
            var red = new Color(0.9f, 0.2f, 0.2f);
            P(PrimitiveType.Cylinder, t, new Vector3(0f, 1.2f, 0f), new Vector3(1.2f, 0.9f, 1.2f), new Color(0.95f, 0.95f, 0.97f));
            Art.Cone(t, new Vector3(0f, 2.1f, 0f), new Vector3(1.2f, 1.1f, 1.2f), red);
            P(PrimitiveType.Sphere, t, new Vector3(0f, 1.5f, 0.55f), new Vector3(0.5f, 0.5f, 0.2f), new Color(0.5f, 0.85f, 1f));
            for (var i = 0; i < 3; i++)
            {
                var fin = P(PrimitiveType.Cube, t, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.45f, 0.6f), new Vector3(0.1f, 0.7f, 0.5f), red);
                fin.transform.localRotation = Quaternion.Euler(0f, i * 120f, 0f);
            }
            Fire(t, Vector3.zero, 0.6f);
        }

        private static void BunnyProp(Transform t)
        {
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.5f, 0.45f), Bunny);
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.62f, 0.05f), new Vector3(0.36f, 0.34f, 0.34f), Bunny);
            for (var s = -1; s <= 1; s += 2)
            {
                var ear = P(PrimitiveType.Capsule, t, new Vector3(s * 0.09f, 0.95f, 0f), new Vector3(0.1f, 0.22f, 0.07f), Bunny);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, s * -10f);
                P(PrimitiveType.Capsule, t, new Vector3(s * 0.09f, 0.95f, 0.03f), new Vector3(0.05f, 0.16f, 0.03f), Pink);
                P(PrimitiveType.Sphere, t, new Vector3(s * 0.08f, 0.66f, 0.2f), Vector3.one * 0.07f, Color.black);
            }
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.58f, 0.22f), Vector3.one * 0.05f, Pink);
            Lantern(t, new Vector3(0.3f, 0.15f, 0.15f));
        }

        private static void Cloak(Transform t)
        {
            Art.Cone(t, Vector3.zero, new Vector3(1f, 1.6f, 1f), Purple);
            Art.Cone(t, new Vector3(0f, 1.2f, 0.05f), new Vector3(0.5f, 0.8f, 0.5f), Purple);
        }

        // Ferro-velho: bichos de lata velhinhos amontoados, tortos e cinza.
        private static void Junk(Transform t)
        {
            for (var i = 0; i < 5; i++)
            {
                var holder = Group("Old", t, new Vector3((i % 3 - 1) * 0.7f, i >= 3 ? 0.5f : 0f, (i / 3) * 0.4f));
                holder.localRotation = Quaternion.Euler(i * 17f, i * 70f, i * 25f);
                holder.localScale = Vector3.one * 0.7f;
                BaddieLook.Build(holder, i % 2 == 0 ? "hopper" : "charger", OldTin);
            }
        }

        // Alavanca grande: base, haste e bola vermelha. "tilt" gira a cena inteira pela base.
        private static void Lever(Transform t)
        {
            P(PrimitiveType.Cube, t, new Vector3(0f, 0.15f, 0f), new Vector3(0.8f, 0.3f, 0.5f), new Color(0.35f, 0.35f, 0.4f));
            var stick = Group("Stick", t, new Vector3(0f, 0.3f, 0f));
            stick.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            P(PrimitiveType.Cylinder, stick, new Vector3(0f, 0.6f, 0f), new Vector3(0.1f, 0.6f, 0.1f), new Color(0.6f, 0.6f, 0.65f));
            P(PrimitiveType.Sphere, stick, new Vector3(0f, 1.25f, 0f), Vector3.one * 0.28f, new Color(0.9f, 0.15f, 0.15f));
        }

        // O Rei Magma frio: pedra cinza redonda, coroa e olhos fechados, roncando (cresce e encolhe).
        private static void MagmaStone(Transform t)
        {
            var body = Group("Body", t, Vector3.zero);
            P(PrimitiveType.Sphere, body, new Vector3(0f, 1f, 0f), new Vector3(2.2f, 2f, 2f), Stone);
            for (var s = -1; s <= 1; s += 2)
                P(PrimitiveType.Cube, body, new Vector3(s * 0.4f, 1.25f, 0.95f), new Vector3(0.35f, 0.06f, 0.05f), new Color(0.2f, 0.2f, 0.22f));
            BaddieLook.BuildCrown(body, 2f, 0.9f);
            Pulse(t, Lamp(t, new Vector3(0f, 1f, 1.5f), new Color(0.5f, 0.7f, 1f), 6f, 1.5f), 0.4f, 1.5f, body).GrowAmount = 0.04f;
        }

        private static void MusicBox(Transform t)
        {
            P(PrimitiveType.Cube, t, new Vector3(0f, 0.12f, 0f), new Vector3(0.35f, 0.24f, 0.25f), new Color(0.55f, 0.35f, 0.2f));
            Gear(t, new Vector3(0f, 0.3f, 0f), 0.2f, Gold);
        }

        // A luz de casa: uma estrelinha que pisca devagar, sempre no mesmo lugar.
        private static void HomeLight(Transform t)
        {
            var star = P(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 0.8f, FlameCore).transform;
            var p = Pulse(t, Lamp(t, Vector3.zero, FlameCore, 12f, 4f), 0.5f, 4f, star);
            p.Blink = true;
            p.GrowAmount = 0.6f;
        }

        private static void Fire(Transform t, Vector3 at, float size)
        {
            var f = Group("Fire", t, at);
            Art.Cone(f, Vector3.zero, new Vector3(0.6f, 0.9f, 0.6f) * size, Flame);
            Art.Cone(f, new Vector3(0f, 0.02f, 0f), new Vector3(0.35f, 0.6f, 0.35f) * size, FlameCore);
            Pulse(f, Lamp(f, Vector3.up * 0.5f * size, Ember, 6f * size, 2.5f), 4f, 2.5f, f).GrowAmount = 0.08f;
        }

        private static void Stars(Transform t)
        {
            for (var i = 0; i < 14; i++)
            {
                var a = i * 2.4f;
                var at = new Vector3(Mathf.Cos(a) * (2f + i * 0.6f), 1f + (i * 37 % 11) * 0.5f, Mathf.Sin(a) * (2f + i * 0.6f));
                P(PrimitiveType.Sphere, t, at, Vector3.one * (0.12f + (i % 3) * 0.06f), new Color(1f, 0.97f, 0.85f));
            }
        }
    
        // A montanha de fogo ao longe: cone escuro com a boca acesa e fumaça.
        private static void Volcano(Transform t, float size)
        {
            Art.Cone(t, Vector3.zero, new Vector3(26f, 14f, 26f) * size, new Color(0.35f, 0.24f, 0.2f));
            P(PrimitiveType.Cylinder, t, new Vector3(0f, 13.2f, 0f) * size, new Vector3(4f, 0.3f, 4f) * size, Ember);
            var smoke = Group("Smoke", t, new Vector3(0f, 14f, 0f) * size);
            smoke.localScale = Vector3.one * 4f * size;
            BuildSmoke(smoke);
            Lamp(t, new Vector3(0f, 15f, 0f) * size, Ember, 14f * size, 3f);
        }

        // A sombra das asas da Rainha Drone, deitada na neve.
        private static void WingShadow(Transform t)
        {
            var dark = new Color(0.18f, 0.2f, 0.28f);
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.03f, 0f), new Vector3(2f, 0.02f, 3f), dark);
            for (var s = -1; s <= 1; s += 2)
            {
                var wing = P(PrimitiveType.Sphere, t, new Vector3(s * 3f, 0.03f, -0.3f), new Vector3(5f, 0.02f, 1.6f), dark);
                wing.transform.localRotation = Quaternion.Euler(0f, s * 12f, 0f);
            }
        }

        // O mundo inteiro visto do alto, como no mapa: clareira, pântano, deserto, montanha branca e o vulcão no meio.
        private static void WorldMap(Transform t)
        {
            P(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(60f, 0.5f, 60f), new Color(0.3f, 0.55f, 0.85f));
            P(PrimitiveType.Cylinder, t, new Vector3(-12f, 0.4f, -10f), new Vector3(20f, 0.4f, 16f), new Color(0.4f, 0.75f, 0.3f));
            P(PrimitiveType.Cylinder, t, new Vector3(12f, 0.4f, -10f), new Vector3(16f, 0.4f, 14f), new Color(0.3f, 0.45f, 0.25f));
            P(PrimitiveType.Cylinder, t, new Vector3(-12f, 0.4f, 12f), new Vector3(18f, 0.4f, 16f), new Color(0.92f, 0.78f, 0.45f));
            P(PrimitiveType.Cylinder, t, new Vector3(13f, 0.4f, 12f), new Vector3(16f, 0.4f, 16f), new Color(0.85f, 0.9f, 0.95f));
            Art.Cone(t, new Vector3(13f, 0.5f, 12f), new Vector3(9f, 7f, 9f), Color.white);
            for (var i = 0; i < 6; i++)
                Art.Cone(t, new Vector3(-14f + (i % 3) * 3f, 0.5f, -12f + (i / 3) * 4f), new Vector3(1.6f, 3f, 1.6f), new Color(0.2f, 0.5f, 0.2f));
            var v = Group("Volcano", t, new Vector3(0f, 0.5f, 0f));
            Volcano(v, 0.5f);
        }

        // A toca dos coelhos: um montinho de terra com a porta escura.
        private static void Burrow(Transform t)
        {
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.1f, 0f), new Vector3(1.4f, 0.7f, 1.2f), new Color(0.45f, 0.32f, 0.2f));
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.15f, 0.5f), new Vector3(0.5f, 0.4f, 0.3f), new Color(0.1f, 0.07f, 0.05f));
        }
    
        // Ângulo das sobrancelhas bravas do vilão (VillainLook) e o das sobrancelhas de quem está contente, em graus.
        private const float AngryBrowDeg = 22f;
        private const float KindBrowDeg = 14f;

        // Nas cenas a família alienígena não é vilã: vira as sobrancelhas bravas (lado de dentro baixo) ao contrário.
        private static void Kind(Transform t)
        {
            foreach (var part in t.GetComponentsInChildren<Transform>())
            {
                var z = Mathf.DeltaAngle(0f, part.localEulerAngles.z);
                if (Mathf.Abs(Mathf.Abs(z) - AngryBrowDeg) < 0.5f) part.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sign(z) * KindBrowDeg);
            }
        }
    }
}
