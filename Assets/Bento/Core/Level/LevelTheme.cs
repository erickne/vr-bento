using UnityEngine;

namespace Bento.Core
{
    /// <summary>Hora do dia de um tema: escolhe o céu, a luz e a névoa.</summary>
    public enum SkyHour { Day, Morning, Cold, Dusk, Night, Underground }

    /// <summary>Cores e neblina de um tema de nível.</summary>
    public sealed class LevelTheme
    {
        public Color Top, Side, Water, Sky, Fog;
        /// <summary>Distância (m) onde a neblina começa.</summary>
        public float FogStart = 40f;
        /// <summary>Distância (m) onde a neblina cobre tudo.</summary>
        public float FogEnd = 110f;
        /// <summary>Escuro do tema: 0 = dia, 1 = breu. No escuro só a lanterna e as luzes quentes iluminam.</summary>
        public float Dark;

        /// <summary>Hora do dia do tema.</summary>
        public SkyHour Hour = SkyHour.Day;
        /// <summary>Cor do alto do céu (o horizonte usa a cor da neblina, para o longe sumir nele).</summary>
        public Color Zenith;
        /// <summary>De onde vem a luz principal (sol ou lua), apontando para o céu.</summary>
        public Vector3 SunDirection = DefaultSun;
        /// <summary>Cor do disco do sol ou da lua e do seu halo.</summary>
        public Color SunColor = Color.white;
        /// <summary>Tom da luz sobre o mundo (multiplica a luz de hemisfério): branco no dia, quente no entardecer.</summary>
        public Color LightTint = Color.white;
        /// <summary>Quanto do céu tem nuvens, de 0 a 1.</summary>
        public float Clouds;
        /// <summary>Cor do miolo das nuvens.</summary>
        public Color CloudColor = Color.white;
        /// <summary>Cor da borda das nuvens.</summary>
        public Color CloudShade = Color.white;
        /// <summary>Quantas estrelas aparecem, de 0 a 1.</summary>
        public float Stars;
        /// <summary>À noite o disco é uma lua crescente.</summary>
        public bool Moon;
        /// <summary>Falso na caverna: teto escuro, sem sol nem nuvens.</summary>
        public bool HasSky = true;

        /// <summary>Sol do meio do dia: a mesma direção fixa que os shaders usam para sombrear.</summary>
        public static readonly Vector3 DefaultSun = new Vector3(0.4f, 0.8f, 0.3f).normalized;

        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        // Sol no mesmo rumo do sombreado dos shaders, só mais alto ou mais baixo: o lado claro das coisas não muda.
        private static Vector3 SunAt(float elevationDeg)
        {
            var flat = new Vector3(DefaultSun.x, 0f, DefaultSun.z).normalized;
            var e = elevationDeg * Mathf.Deg2Rad;
            return (flat * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)).normalized;
        }

        /// <summary>Tema pelo nome; nome desconhecido vira "playground".</summary>
        public static LevelTheme For(string name)
        {
            switch ((name ?? "").ToLowerInvariant())
            {
                case "forest":
                    return WithHour(new LevelTheme { Top = C(0.36f, 0.68f, 0.30f), Side = C(0.26f, 0.56f, 0.32f), Water = C(0.30f, 0.60f, 0.70f), Sky = C(0.62f, 0.82f, 0.78f), Fog = C(0.62f, 0.82f, 0.78f) }, SkyHour.Day);
                case "cave":
                    return WithHour(new LevelTheme { Top = C(0.50f, 0.42f, 0.68f), Side = C(0.36f, 0.30f, 0.56f), Water = C(0.20f, 0.35f, 0.70f), Sky = C(0.08f, 0.07f, 0.16f), Fog = C(0.08f, 0.07f, 0.16f), FogStart = 26f, FogEnd = 80f, Dark = 0.45f }, SkyHour.Underground);
                case "night":
                    return WithHour(new LevelTheme { Top = C(0.30f, 0.58f, 0.30f), Side = C(0.24f, 0.44f, 0.30f), Water = C(0.16f, 0.30f, 0.55f), Sky = C(0.05f, 0.07f, 0.18f), Fog = C(0.05f, 0.07f, 0.18f), FogStart = 18f, FogEnd = 60f, Dark = 0.85f }, SkyHour.Night);
                case "lake":
                    return WithHour(new LevelTheme { Top = C(0.85f, 0.80f, 0.55f), Side = C(0.60f, 0.50f, 0.35f), Water = C(0.25f, 0.60f, 0.90f), Sky = C(0.65f, 0.85f, 0.95f), Fog = C(0.65f, 0.85f, 0.95f) }, SkyHour.Morning);
                case "mountain":
                    return WithHour(new LevelTheme { Top = C(0.95f, 0.97f, 1.00f), Side = C(0.55f, 0.65f, 0.80f), Water = C(0.55f, 0.75f, 0.95f), Sky = C(0.72f, 0.84f, 0.98f), Fog = C(0.80f, 0.88f, 0.98f) }, SkyHour.Cold);
                case "dusk":
                    return WithHour(new LevelTheme { Top = C(0.50f, 0.66f, 0.34f), Side = C(0.52f, 0.38f, 0.30f), Water = C(0.40f, 0.45f, 0.75f), Sky = C(0.96f, 0.66f, 0.52f), Fog = C(0.96f, 0.66f, 0.52f), FogStart = 34f, FogEnd = 100f }, SkyHour.Dusk);
                default:
                    return WithHour(new LevelTheme { Top = C(0.55f, 0.82f, 0.38f), Side = C(0.55f, 0.38f, 0.24f), Water = C(0.35f, 0.70f, 0.95f), Sky = C(0.60f, 0.82f, 0.98f), Fog = C(0.60f, 0.82f, 0.98f) }, SkyHour.Day);
            }
        }

        // Preenche céu e luz de acordo com a hora.
        private static LevelTheme WithHour(LevelTheme t, SkyHour hour)
        {
            t.Hour = hour;
            switch (hour)
            {
                case SkyHour.Day:
                    t.Zenith = C(0.34f, 0.60f, 0.90f);
                    t.SunDirection = DefaultSun;
                    t.SunColor = C(1.00f, 0.97f, 0.82f);
                    t.Clouds = 0.42f;
                    t.CloudShade = C(0.84f, 0.90f, 0.96f);
                    break;
                case SkyHour.Morning:
                    t.Zenith = C(0.30f, 0.56f, 0.92f);
                    t.SunDirection = SunAt(32f);
                    t.SunColor = C(1.00f, 0.95f, 0.80f);
                    t.LightTint = C(0.96f, 0.99f, 1.04f);
                    t.Clouds = 0.36f;
                    t.CloudShade = C(0.82f, 0.88f, 0.98f);
                    break;
                case SkyHour.Cold:
                    t.Zenith = C(0.28f, 0.50f, 0.92f);
                    t.SunDirection = DefaultSun;
                    t.SunColor = C(1.00f, 1.00f, 0.94f);
                    t.LightTint = C(0.95f, 0.98f, 1.05f);
                    t.Clouds = 0.18f;
                    t.CloudShade = C(0.86f, 0.90f, 0.98f);
                    break;
                case SkyHour.Dusk:
                    t.Zenith = C(0.42f, 0.34f, 0.62f);
                    t.SunDirection = SunAt(14f);
                    t.SunColor = C(1.00f, 0.80f, 0.45f);
                    t.LightTint = C(1.12f, 0.90f, 0.76f);
                    t.Clouds = 0.40f;
                    t.CloudColor = C(1.00f, 0.78f, 0.74f);
                    t.CloudShade = C(0.78f, 0.52f, 0.62f);
                    break;
                case SkyHour.Night:
                    // A luz fraca e azulada da noite já vem de Dark; aqui só o céu e um tom frio.
                    t.Zenith = C(0.02f, 0.03f, 0.10f);
                    t.SunDirection = SunAt(38f);
                    t.SunColor = C(0.94f, 0.96f, 1.00f);
                    t.LightTint = C(0.88f, 0.92f, 1.08f);
                    t.Moon = true;
                    t.Stars = 1f;
                    t.Clouds = 0.14f;
                    t.CloudColor = C(0.22f, 0.25f, 0.40f);
                    t.CloudShade = C(0.12f, 0.14f, 0.26f);
                    break;
                case SkyHour.Underground:
                    t.Zenith = C(0.03f, 0.025f, 0.07f);
                    t.HasSky = false;
                    t.LightTint = C(0.96f, 0.94f, 1.04f);
                    break;
            }
            return t;
        }
    }
}
