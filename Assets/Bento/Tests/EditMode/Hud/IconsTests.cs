using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Tests
{
    /// <summary>Estilo dos ícones (contorno que sobrevive ao tingimento), ícones novos, carta 9-slice e a folha de ícones em PNG.</summary>
    public class HudIconsStyleTests
    {
        private static readonly string[] Newcomers = { "backpack", "hanger", "ship", "clock", "villain", "hand" };
        private static readonly string[] Flat = { "circle", "ring", "bubble" };

        private static Color32[] Pixels(string name) => Icons.Get(name).texture.GetPixels32();

        private static bool IsFlat(string name) => Flat.Contains(name);

        [Test]
        public void NewIconsExist()
        {
            var names = Icons.Names.ToList();
            foreach (var name in Newcomers) Assert.Contains(name, names);
            foreach (var name in Newcomers) Assert.AreNotSame(Icons.Get("circle"), Icons.Get(name), name);
        }

        [Test]
        public void StyledIconsHaveADarkOutlineThatSurvivesTinting()
        {
            // Várias telas pintam o ícone com Image.color (multiplica); o contorno escuro continua escuro em qualquer cor.
            var tints = new[] { Color.white, new Color(1f, 0.8f, 0.6f), new Color(0.2f, 0.45f, 0.85f), new Color(0.85f, 0.35f, 0.75f) };
            foreach (var name in Icons.Names.Where(n => !IsFlat(n)))
            foreach (var tint in tints)
            {
                var dark = Pixels(name).Count(p =>
                {
                    if (p.a < 200) return false;
                    var luma = 0.3f * p.r / 255f * tint.r + 0.59f * p.g / 255f * tint.g + 0.11f * p.b / 255f * tint.b;
                    return luma < 0.25f;
                });
                Assert.GreaterOrEqual(dark, 250, name + " tint " + tint);
            }
        }

        [Test]
        public void CircleAndRingStayPureWhiteForTinting()
        {
            foreach (var name in new[] { "circle", "ring" })
                Assert.IsTrue(Pixels(name).Where(p => p.a > 0).All(p => p.r == 255 && p.g == 255 && p.b == 255), name);
        }

        [Test]
        public void MonoVariantsAreWhiteInside()
        {
            foreach (var name in Icons.Names.Where(n => n.EndsWith("-mono")))
            {
                var opaque = Pixels(name).Where(p => p.a >= 200).ToList();
                Assert.GreaterOrEqual(opaque.Count(p => p.r > 235 && p.g > 235 && p.b > 235), opaque.Count * 0.4f, name);
            }
        }

        [Test]
        public void NothingTouchesTheTextureEdge()
        {
            foreach (var name in Icons.Names)
            {
                var tex = Icons.Get(name).texture;
                var pixels = tex.GetPixels32();
                var n = tex.width;
                for (var i = 0; i < n; i++)
                {
                    Assert.Less(pixels[i].a, 30, name + " bottom");
                    Assert.Less(pixels[(n - 1) * n + i].a, 30, name + " top");
                    Assert.Less(pixels[i * n].a, 30, name + " left");
                    Assert.Less(pixels[i * n + n - 1].a, 30, name + " right");
                }
            }
        }

        [Test]
        public void CardSpriteIsRoundedLightBorderedAndShadowed()
        {
            var uiKit = typeof(Icons).Assembly.GetType("Bento.Core.UiKit");
            Assert.NotNull(uiKit);
            var sprite = (Sprite)uiKit.GetProperty("CardSprite", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Assert.Greater(sprite.border.x, 0f);
            Assert.Greater(sprite.border.y, 0f);
            Assert.Greater(sprite.border.z, 0f);
            Assert.Greater(sprite.border.w, 0f);
            var tex = sprite.texture;
            var w = tex.width;
            Assert.AreEqual(0, tex.GetPixel(0, w - 1).a, 0.01f, "canto de cima transparente (cantos redondos)");
            var center = tex.GetPixel(w / 2, w / 2);
            Assert.AreEqual(1f, center.a, 0.01f);
            // Borda: o primeiro pixel opaco indo do meio para a esquerda é mais claro que o miolo.
            var edge = Enumerable.Range(0, w / 2).Select(x => tex.GetPixel(x, w / 2)).First(c => c.a > 0.99f);
            Assert.Greater(edge.r, center.r, "borda clara");
            // Sombra: abaixo do corpo há alfa parcial.
            var below = Enumerable.Range(0, w / 2).Select(y => tex.GetPixel(w / 2, y).a).ToList();
            Assert.IsTrue(below.Any(a => a > 0.05f && a < 0.9f), "sombra suave");
        }

        [Test]
        public void CardCreatesASlicedImageWithTheGivenColor()
        {
            var uiKit = typeof(Icons).Assembly.GetType("Bento.Core.UiKit");
            var card = uiKit.GetMethod("Card", BindingFlags.Public | BindingFlags.Static);
            var color = new Color(0.9f, 0.5f, 0.2f);
            var image = (Image)card.Invoke(null, new object[]
            {
                "TestCard", null, color, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 300f),
            });
            try
            {
                Assert.AreEqual(Image.Type.Sliced, image.type);
                Assert.AreEqual(color, image.color);
                Assert.NotNull(image.sprite);
            }
            finally { UnityEngine.Object.DestroyImmediate(image.gameObject); }
        }

        [Test]
        public void WritesTheIconSheet()
        {
            // Folha para olhar: cada ícone em fundo claro e, embaixo, no uso tingido real (ou em fundo escuro).
            var names = Icons.Names.OrderBy(n => n).ToList();
            const int cell = 128, cols = 7;
            var rows = (names.Count + cols - 1) / cols;
            var width = cols * cell;
            var height = rows * cell * 2;
            var sheet = new Color[width * height];
            for (var i = 0; i < names.Count; i++)
            {
                var src = Icons.Get(names[i]).texture.GetPixels();
                for (var band = 0; band < 2; band++)
                {
                    var bg = band == 0 ? new Color(0.93f, 0.95f, 1f) : new Color(0.16f, 0.35f, 0.6f);
                    var tint = Color.white;
                    if (band == 1) bg = TintedUse(names[i], out tint) ?? bg;
                    var ox = i % cols * cell;
                    var oy = (rows - 1 - i / cols) * cell * 2 + (band == 0 ? cell : 0);
                    for (var y = 0; y < cell; y++)
                    for (var x = 0; x < cell; x++)
                    {
                        var c = src[y * cell + x];
                        var a = c.a * tint.a;
                        sheet[(oy + y) * width + ox + x] = new Color(
                            c.r * tint.r * a + bg.r * (1f - a), c.g * tint.g * a + bg.g * (1f - a), c.b * tint.b * a + bg.b * (1f - a), 1f);
                    }
                }
            }
            for (var i = 0; i < sheet.Length; i++) if (sheet[i].a == 0f) sheet[i] = Color.gray;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels(sheet);
            var path = Environment.GetEnvironmentVariable("BENTO_ICON_SHEET");
            if (string.IsNullOrEmpty(path))
                path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "tools", ".out", "icon-sheet.png"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Assert.Greater(new FileInfo(path).Length, 5000);
        }

        /// <summary>Como as telas pintam hoje cada ícone (cor do Image.color e fundo); nulo = sem tingimento.</summary>
        private static Color? TintedUse(string name, out Color tint)
        {
            tint = Color.white;
            var pale = new Color(0.95f, 0.95f, 0.95f);
            switch (name)
            {
                case "play": tint = new Color(0.1f, 0.12f, 0.3f); return pale;
                case "paw": case "paw-mono": tint = new Color(0.55f, 0.3f, 0.12f); return pale;
                case "star": case "star-mono": tint = new Color(0.85f, 0.35f, 0.75f); return pale;
                case "home": case "home-mono": tint = new Color(0.2f, 0.45f, 0.85f); return pale;
                case "gear": case "gear-mono": tint = new Color(0.25f, 0.2f, 0.45f); return new Color(0.5f, 0.5f, 0.55f);
                case "check": return new Color(0.2f, 0.62f, 0.3f);
            }
            return null;
        }
    }
}
