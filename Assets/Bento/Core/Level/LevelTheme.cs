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
        /// <summary>Tamanho do disco do sol, em vezes o normal (ilhas nas nuvens: sol grande).</summary>
        public float SunScale = 1f;

        /// <summary>Quanto o líquido brilha sozinho, de 0 a 1 (lava: 1; água comum: 0).</summary>
        public float WaterGlow;
        /// <summary>Cor da espuma da margem.</summary>
        public Color WaterFoam = new Color(0.92f, 0.96f, 1f, 1f);
        /// <summary>Velocidade das ondas, em vezes o normal (lava e lama: devagar).</summary>
        public float WaterWaves = 1f;
        /// <summary>Brilho do sol na água, de 0 a 1.</summary>
        public float WaterGlint = 0.35f;

        /// <summary>Os cinco biomas do cartão 44, na ordem do mapa.</summary>
        public static readonly string[] Biomes = { "desert", "volcano", "ice", "swamp", "clouds" };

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

        /// <summary>Tema pelo nome (vem do ThemeRegistry); nome desconhecido vira "playground". Cada chamada é uma cópia.</summary>
        public static LevelTheme For(string name) => ThemeRegistry.Get(name).Look.Clone();

        /// <summary>Cópia rasa: quem recebe pode mudar sem estragar o tema registrado.</summary>
        public LevelTheme Clone() => (LevelTheme)MemberwiseClone();

        /// <summary>
        /// O tema dono de uma cor de água (cada tema tem a sua). Serve ao Art.Water, que só recebe as cores,
        /// para achar o jeito do líquido (lava brilha, lama ondula devagar). Null se nenhum tema usa essa cor.
        /// </summary>
        public static LevelTheme ByWater(Color shallow)
        {
            foreach (var def in ThemeRegistry.All)
                if (def.OwnsWater && def.Look.Water == shallow) return def.Look.Clone();
            return null;
        }

        /// <summary>Preenche céu e luz de acordo com a hora e devolve o mesmo tema.</summary>
        public static LevelTheme WithHour(LevelTheme t, SkyHour hour)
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
