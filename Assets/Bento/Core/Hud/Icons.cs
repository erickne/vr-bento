using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Os ícones do jogo, desenhados por código em texturas 128x128 e guardados em cache.</summary>
    public static class Icons
    {
        private const int Size = 128;
        private const string Fallback = "circle";

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private static readonly Dictionary<string, Action<Raster>> Painters = new Dictionary<string, Action<Raster>>
        {
            ["nut"] = Nut, ["gear"] = Gear, ["paw"] = Paw, ["bubble"] = Bubble, ["star"] = StarIcon,
            ["flag"] = Flag, ["jump"] = Jump, ["speed"] = Speed, ["magnet"] = Magnet, ["wing"] = Wing,
            ["pause"] = Pause, ["play"] = Play, ["home"] = Home, ["check"] = Check,
            ["circle"] = r => r.Circle(64, 64, 56, Color.white),
            ["ring"] = r => r.Ring(64, 64, 50, 12, Color.white),
        };

        /// <summary>Todos os nomes de ícone que existem.</summary>
        public static IEnumerable<string> Names => Painters.Keys;

        /// <summary>O ícone pedido. Nome desconhecido (ou nulo) devolve "circle".</summary>
        public static Sprite Get(string name)
        {
            if (name == null || !Painters.ContainsKey(name)) name = Fallback;
            if (Cache.TryGetValue(name, out var sprite) && sprite != null) return sprite;
            var raster = new Raster(Size);
            Painters[name](raster);
            var tex = raster.ToTexture();
            tex.name = "Icon_" + name;
            sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = tex.name;
            Cache[name] = sprite;
            return sprite;
        }

        private static readonly Color Gold = new Color(1f, 0.78f, 0.15f);
        private static readonly Color DarkGold = new Color(0.75f, 0.5f, 0.08f);

        private static void Nut(Raster r)
        {
            r.Poly(Raster.Regular(64, 64, 58, 6, 0), DarkGold);
            r.Poly(Raster.Regular(64, 64, 50, 6, 0), Gold);
            r.Circle(64, 64, 19, DarkGold);
            r.Circle(64, 64, 14, default, true);
        }

        private static void Gear(Raster r)
        {
            var orange = new Color(1f, 0.55f, 0.1f);
            for (var i = 0; i < 8; i++)
            {
                var theta = i * 45f;
                var rad = theta * Mathf.Deg2Rad;
                r.Box(64 + Mathf.Cos(rad) * 44, 64 + Mathf.Sin(rad) * 44, 12, 14, 3, theta - 90f, orange);
            }
            r.Circle(64, 64, 42, orange);
            r.Circle(64, 64, 15, default, true);
        }

        private static void Paw(Raster r)
        {
            var brown = new Color(0.55f, 0.35f, 0.2f);
            r.Circle(64, 38, 28, brown);
            r.Circle(26, 74, 14, brown);
            r.Circle(47, 98, 14, brown);
            r.Circle(81, 98, 14, brown);
            r.Circle(102, 74, 14, brown);
        }

        private static void Bubble(Raster r)
        {
            r.Circle(64, 64, 50, new Color(0.7f, 0.9f, 1f, 0.3f));
            r.Ring(64, 64, 50, 10, new Color(0.55f, 0.82f, 1f));
            r.Capsule(new Vector2(40, 86), new Vector2(52, 98), 6, Color.white);
            r.Circle(36, 76, 5, Color.white);
        }

        private static void StarIcon(Raster r)
        {
            r.Poly(Raster.Star(64, 62, 60, 26, 5), new Color(0.85f, 0.65f, 0.05f));
            r.Poly(Raster.Star(64, 62, 52, 22, 5), new Color(1f, 0.9f, 0.15f));
        }

        private static void Flag(Raster r)
        {
            r.Box(36, 64, 5, 56, 2, 0, new Color(0.45f, 0.3f, 0.2f));
            r.Poly(new[] { new Vector2(41, 116), new Vector2(41, 62), new Vector2(106, 89) }, new Color(0.25f, 0.75f, 0.35f));
        }

        private static void Jump(Raster r) =>
            r.Poly(new[]
            {
                new Vector2(64, 118), new Vector2(106, 70), new Vector2(80, 70), new Vector2(80, 12),
                new Vector2(48, 12), new Vector2(48, 70), new Vector2(22, 70),
            }, new Color(0.3f, 0.8f, 0.4f));

        private static void Speed(Raster r) =>
            r.Poly(new[]
            {
                new Vector2(78, 122), new Vector2(26, 62), new Vector2(58, 62), new Vector2(44, 6),
                new Vector2(102, 74), new Vector2(70, 74),
            }, new Color(1f, 0.9f, 0.1f));

        private static void Magnet(Raster r)
        {
            var red = new Color(0.9f, 0.2f, 0.2f);
            r.Ring(64, 72, 36, 28, red);
            r.Box(64, 28, 70, 44, 0, 0, default, true); // apaga a metade de baixo do anel
            r.Box(28, 50, 14, 22, 2, 0, red);
            r.Box(100, 50, 14, 22, 2, 0, red);
            var tip = new Color(0.88f, 0.9f, 0.95f);
            r.Box(28, 34, 14, 7, 2, 0, tip);
            r.Box(100, 34, 14, 7, 2, 0, tip);
        }

        private static void Wing(Raster r)
        {
            r.Poly(new[]
            {
                new Vector2(14, 34), new Vector2(28, 86), new Vector2(58, 112), new Vector2(100, 118),
                new Vector2(116, 100), new Vector2(98, 92), new Vector2(112, 76), new Vector2(90, 70),
                new Vector2(100, 52), new Vector2(76, 50), new Vector2(70, 28), new Vector2(40, 24),
            }, Color.white);
            var line = new Color(0.72f, 0.78f, 0.92f);
            r.Capsule(new Vector2(30, 40), new Vector2(98, 106), 3, line);
            r.Capsule(new Vector2(46, 38), new Vector2(92, 80), 3, line);
        }

        private static void Pause(Raster r)
        {
            r.Box(44, 64, 14, 46, 5, 0, Color.white);
            r.Box(84, 64, 14, 46, 5, 0, Color.white);
        }

        private static void Play(Raster r) =>
            r.Poly(new[] { new Vector2(32, 14), new Vector2(32, 114), new Vector2(112, 64) }, Color.white);

        private static void Home(Raster r)
        {
            var wall = new Color(0.98f, 0.82f, 0.55f);
            r.Box(64, 40, 38, 30, 3, 0, wall);
            r.Poly(new[] { new Vector2(8, 66), new Vector2(64, 120), new Vector2(120, 66) }, new Color(0.85f, 0.3f, 0.25f));
            r.Box(64, 30, 11, 20, 3, 0, default, true);
        }

        private static void Check(Raster r)
        {
            var green = new Color(0.2f, 0.75f, 0.3f);
            r.Capsule(new Vector2(24, 64), new Vector2(50, 36), 10, green);
            r.Capsule(new Vector2(50, 36), new Vector2(104, 96), 10, green);
        }
    }
}
