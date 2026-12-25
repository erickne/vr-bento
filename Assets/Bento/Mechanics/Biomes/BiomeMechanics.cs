using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Registra as peças dos biomas (deserto, vulcão, geleira, pântano e nuvens) no catálogo de mecânicas.</summary>
    [UnityEngine.Scripting.Preserve]
    public sealed class BiomeMechanics : IMechanicPack
    {
        void IMechanicPack.Register(MechanicRegistry registry) => Register(registry);

        private static readonly Color VineGreen = new Color(0.2f, 0.6f, 0.25f);
        private static readonly Color LeafGreen = new Color(0.4f, 0.78f, 0.3f);

        /// <summary>Acrescenta quicksand, cactus, sandwind, lava, geyser, crumble, ice, icicle, snowball, mud, lilypad, vinewall, cloudbounce, updraft e drift.</summary>
        public static void Register(MechanicRegistry registry)
        {
            registry.Register("quicksand", c => MechanicBehaviour.Create<Quicksand>(c, "Quicksand"));
            registry.Register("cactus", c => MechanicBehaviour.Create<Cactus>(c, "Cactus"));
            registry.Register("sandwind", c => MechanicBehaviour.Create<SandWind>(c, "SandWind"));
            registry.Register("lava", c => MechanicBehaviour.Create<Lava>(c, "Lava"));
            registry.Register("geyser", c => MechanicBehaviour.Create<Geyser>(c, "Geyser"));
            registry.Register("crumble", c => MechanicBehaviour.Create<Crumble>(c, "Crumble"));
            registry.Register("ice", c => MechanicBehaviour.Create<Ice>(c, "Ice"));
            registry.Register("icicle", c => MechanicBehaviour.Create<Icicle>(c, "Icicle"));
            registry.Register("snowball", c => MechanicBehaviour.Create<Snowball>(c, "Snowball"));
            registry.Register("mud", c => MechanicBehaviour.Create<Mud>(c, "Mud"));
            registry.Register("lilypad", c => MechanicBehaviour.Create<LilyPad>(c, "LilyPad"));
            registry.Register("cloudbounce", c => MechanicBehaviour.Create<CloudBounce>(c, "CloudBounce"));
            registry.Register("updraft", c => MechanicBehaviour.Create<Updraft>(c, "Updraft"));
            registry.Register("vinewall", VineWall);
            registry.Register("drift", Drift);
            // Cartão 60: elementos novos (desafios, fogo, vento, objetos de mexer).
            ElementMechanics.Register(registry);
        }

        /// <summary>Parede de cipó: a escada que já existe (rede de subir), pintada de verde e com folhas.</summary>
        private static GameObject VineWall(SpawnContext c)
        {
            var height = Mathf.Max(1f, c.Args.GetFloat("height", 4f));
            var inner = new SpawnContext
            {
                Game = c.Game, Parent = c.Parent, Position = c.Position, Yaw = c.Yaw,
                Args = new Params($"h={height.ToString(System.Globalization.CultureInfo.InvariantCulture)};look=net;yaw={c.Args.GetFloat("yaw", 0f).ToString(System.Globalization.CultureInfo.InvariantCulture)}"),
            };
            var go = MechanicBehaviour.Create<Ladder>(inner, "VineWall");
            BiomeArt.Tint(go, VineGreen);
            for (var i = 0; i < Mathf.FloorToInt(height / 0.8f); i++)
                Art.Part(PrimitiveType.Sphere, go.transform, new Vector3((i % 2 == 0 ? -0.35f : 0.35f), 0.6f + i * 0.8f, -0.05f), new Vector3(0.3f, 0.12f, 0.3f), LeafGreen);
            return go;
        }

        private const float PuffFlat = 0.55f;        // fração da altura dos pompons da nuvem que anda

        /// <summary>Nuvem que anda: a plataforma que já existe, devagar, com cara de nuvem. Arg path=dx,dy,dz em metros.</summary>
        private static GameObject Drift(SpawnContext c)
        {
            var path = BiomeArt.List(c.Args.GetString("path", "6,0,0"), 3);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var inner = new SpawnContext
            {
                Game = c.Game, Parent = c.Parent, Position = c.Position, Yaw = c.Yaw,
                Args = new Params($"dx={path[0].ToString(inv)};dy={path[1].ToString(inv)};dz={path[2].ToString(inv)};"
                    + $"seconds={c.Args.GetFloat("seconds", 6f).ToString(inv)};wait={c.Args.GetFloat("wait", 1.5f).ToString(inv)};"
                    + $"w={c.Args.GetFloat("w", 3f).ToString(inv)};d={c.Args.GetFloat("d", 3f).ToString(inv)};signal={c.Args.GetString("signal", "")}"),
            };
            var go = MechanicBehaviour.Create<MovingPlatform>(inner, "Drift");
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length >= 2)
            {
                renderers[0].sharedMaterial = Art.Paint(Color.white);
                renderers[1].sharedMaterial = Art.Paint(new Color(0.85f, 0.94f, 1f));
            }
            var w = c.Args.GetFloat("w", 3f);
            // Pompons achatados e rentes ao tampo (cartão 91): pendurados fundo, entravam no chão quando a nuvem descia.
            BiomeArt.Puff(go.transform, new Vector3(-w * 0.4f, -0.25f, 0f), 1.2f, Color.white).transform.localScale = new Vector3(1.2f, 1.2f * PuffFlat, 1.2f);
            BiomeArt.Puff(go.transform, new Vector3(w * 0.35f, -0.25f, 0.2f), 1.4f, Color.white).transform.localScale = new Vector3(1.4f, 1.4f * PuffFlat, 1.4f);
            return go;
        }
    }
}
