using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Textura de rocha feita por código e o material dos paredões (cartão 96).</summary>
    public static class TerrenoRock
    {
        private const int Size = 256;            // px de lado; repete sem costura
        private const int Layers = 9;            // camadas de pedra na altura da textura
        private const int PlatesX = 5, PlatesY = 8; // placas de pedra por lado: mais largas que altas
        private const float CrackWidth = 0.13f;  // largura da faixa macia da rachadura (o shader corta fino no meio)
        private const float SlopeGain = 3.2f;    // quanto a inclinação pesa no relevo falso

        private static Texture2D _texture;
        private static Shader _shader;
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        /// <summary>Material do paredão do tema (laterais do chão e borda), em cache.</summary>
        public static Material Material(string themeName)
        {
            var key = (themeName ?? "").ToLowerInvariant();
            if (Materials.TryGetValue(key, out var material) && material != null) return material;
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/Cliff");
            material = new Material(_shader) { name = "Paredao:" + key };
            material.SetTexture("_RockTex", Texture());
            var def = ThemeRegistry.Get(key);
            var top = def.Look.Top;
            Color.RGBToHSV(top, out var h, out var s, out _);
            var grassy = h > 0.18f && h < 0.45f && s > 0.3f;
            // Grama escorre e deixa musgo; neve e areia fazem beirada sem musgo; nuvem não é pedra.
            material.SetFloat("_Moss", grassy ? 0.7f : 0f);
            // Na borda, o que cobre os degraus (grama, neve) escorre um pouco por cima de cada camada.
            material.SetFloat("_Hang", grassy ? 0.8f : def.Border.Cap.HasValue ? 0.7f : 0f);
            // Gelo e nuvem são lisos: pouca camada, pouca rachadura. Vulcão tem rachadura acesa.
            var smooth = def.Border.Puffy || def.Ground.Gloss > 0f;
            material.SetFloat("_Strata", def.Border.Puffy ? 0.15f : smooth ? 0.3f : 0.6f);
            material.SetFloat("_Relief", smooth ? 0.35f : 0.8f);
            material.SetFloat("_Cracks", def.Border.Puffy ? 0.15f : smooth ? 0.45f : 1f);
            if (def.Ground.Veins > 0f && def.Border.Vein.HasValue)
            {
                material.SetFloat("_Glow", 1f);
                material.SetColor("_GlowColor", def.Border.Vein.Value);
            }
            Materials[key] = material;
            return material;
        }

        /// <summary>A textura: r = tom (meio = 0,5), g e b = inclinação do relevo, a = rachadura.</summary>
        public static Texture2D Texture()
        {
            if (_texture != null) return _texture;
            var height = new float[Size * Size];
            var tone = new float[Size * Size];
            var crack = new float[Size * Size];
            for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size, v = (y + 0.5f) / Size;
                    var grain = 0.55f * Tile(u, v, 5f, 11f) + 0.30f * Tile(u, v, 11f, 47f) + 0.15f * Tile(u, v, 23f, 83f);
                    // Camadas deitadas, tortas, cada uma mais para dentro ou para fora.
                    var warp = (Tile(u, v, 3f, 131f) - 0.5f) * 1.3f;
                    var lv = v * Layers + warp;
                    var li = Mathf.FloorToInt(lv);
                    var lf = lv - li;
                    var step = Hash(((li % Layers) + Layers) % Layers, 7);
                    var ledge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.45f, lf));
                    var prev = Hash((((li - 1) % Layers) + Layers) % Layers, 7);
                    var strata = Mathf.Lerp(prev, step, ledge);
                    Voronoi(u + (grain - 0.5f) * 0.05f, v + (grain - 0.5f) * 0.05f, out var edge, out var plate);
                    var c = 1f - Mathf.Clamp01(edge / CrackWidth);
                    var i = y * Size + x;
                    crack[i] = c;
                    height[i] = 0.40f * grain + 0.34f * strata + 0.26f * plate - 0.35f * Mathf.SmoothStep(0.3f, 0.8f, c);
                    tone[i] = 0.5f + (grain - 0.5f) * 0.42f + (plate - 0.5f) * 0.16f + (strata - 0.5f) * 0.12f;
                }
            var pixels = new Color32[Size * Size];
            for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                {
                    var i = y * Size + x;
                    var dx = height[y * Size + (x + 1) % Size] - height[y * Size + (x + Size - 1) % Size];
                    var dy = height[((y + 1) % Size) * Size + x] - height[((y + Size - 1) % Size) * Size + x];
                    // Um pouco de luz de cima já na cor: a pedra tem volume mesmo sem sol.
                    var t = Mathf.Clamp01(tone[i] - dy * 0.7f);
                    pixels[i] = new Color(t, Mathf.Clamp01(0.5f + dx * SlopeGain), Mathf.Clamp01(0.5f + dy * SlopeGain), crack[i]);
                }
            _texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true)
            {
                name = "TerrenoRocha", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4,
                hideFlags = HideFlags.HideAndDontSave,
            };
            _texture.SetPixels32(pixels);
            _texture.Apply(true, true);
            return _texture;
        }

        // Ruído que repete em 0..1: mistura de quatro cópias deslocadas.
        private static float Tile(float u, float v, float freq, float seed)
        {
            float a = Mathf.PerlinNoise(u * freq + seed, v * freq + seed);
            float b = Mathf.PerlinNoise((u - 1f) * freq + seed, v * freq + seed);
            float c = Mathf.PerlinNoise(u * freq + seed, (v - 1f) * freq + seed);
            float d = Mathf.PerlinNoise((u - 1f) * freq + seed, (v - 1f) * freq + seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float Hash(int a, int b)
        {
            unchecked
            {
                var h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        // Placas de pedra: distância até a divisa entre as duas placas mais perto (rachadura) e o tom da placa.
        private static void Voronoi(float u, float v, out float edge, out float plate)
        {
            float px = u * PlatesX, py = v * PlatesY;
            int cx = Mathf.FloorToInt(px), cy = Mathf.FloorToInt(py);
            float d1 = 9f, d2 = 9f;
            plate = 0.5f;
            for (var j = -1; j <= 1; j++)
                for (var i = -1; i <= 1; i++)
                {
                    int gx = cx + i, gy = cy + j;
                    int wx = ((gx % PlatesX) + PlatesX) % PlatesX, wy = ((gy % PlatesY) + PlatesY) % PlatesY;
                    float fx = gx + 0.15f + 0.7f * Hash(wx, wy), fy = gy + 0.15f + 0.7f * Hash(wy + 31, wx + 17);
                    var d = Mathf.Sqrt((fx - px) * (fx - px) + (fy - py) * (fy - py));
                    if (d < d1) { d2 = d1; d1 = d; plate = Hash(wx + 5, wy + 9); }
                    else if (d < d2) d2 = d;
                }
            edge = (d2 - d1);
        }
    }
}
