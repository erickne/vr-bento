using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os ícones do jogo, desenhados por código em texturas 128x128 e guardados em cache. Todos têm o mesmo estilo:
    /// contorno escuro arredondado, um toque de luz em cima e sombra suave embaixo. O contorno é escuro de propósito:
    /// várias telas pintam o ícone com <c>Image.color</c> (a cor multiplica o desenho), e escuro vezes qualquer cor
    /// continua escuro, então o contorno sobrevive ao tingimento. "circle", "ring" e a bolha ficam de fora do estilo:
    /// os dois primeiros são fundos/pontos brancos feitos para receber cor, e a bolha é translúcida.
    /// </summary>
    public static partial class Icons
    {
        private const int Size = 128;
        private const string Fallback = "circle";
        private const float OutlinePx = 4.5f;
        private const float LightAmount = 0.4f;
        private const float ShadeAmount = 0.2f;
        private static readonly Color OutlineColor = new Color(0.16f, 0.09f, 0.24f);
        private static readonly HashSet<string> Flat = new HashSet<string> { "circle", "ring", "bubble" };

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private static readonly Dictionary<string, Action<Raster>> Painters = new Dictionary<string, Action<Raster>>
        {
            ["nut"] = Nut, ["gear"] = Gear, ["paw"] = Paw, ["bubble"] = Bubble, ["star"] = StarIcon,
            ["flag"] = Flag, ["jump"] = Jump, ["speed"] = Speed, ["magnet"] = Magnet, ["wing"] = Wing,
            ["pause"] = Pause, ["play"] = Play, ["home"] = Home, ["check"] = Check,
            ["backpack"] = Backpack, ["hanger"] = Hanger, ["ship"] = Ship, ["clock"] = Clock,
            ["villain"] = Villain, ["hand"] = Hand, ["heart"] = Heart,
            ["crystal"] = Crystal, ["firestone"] = Firestone, ["candy"] = Candy, ["jetpack"] = Jetpack,
            ["gear-mono"] = r => Mono(r, Gear), ["paw-mono"] = r => Mono(r, Paw), ["star-mono"] = r => Mono(r, StarIcon),
            ["home-mono"] = r => Mono(r, Home),
            ["robot"] = Robot, ["robot-mono"] = r => Mono(r, Robot), ["friends"] = Friends,
            ["antenna"] = Antenna, ["door"] = Door, ["cross"] = Cross,
            ["eye"] = Eye, ["robot-back"] = RobotBack,
            ["icegun"] = IceGun, ["boomerang"] = Boomerang, ["paint"] = PaintBall, ["blower"] = Blower, ["saucer"] = SaucerIcon,
            ["springboots"] = SpringBootsIcon, ["umbrella"] = UmbrellaIcon, ["lantern"] = LanternIcon,
            ["shield"] = ShieldIcon, ["skate"] = SkateIcon,
            ["race"] = RaceIcon, ["escape"] = EscapeIcon, ["chase"] = ChaseIcon, ["defend"] = DefendIcon, ["targets"] = TargetsIcon, ["rescue"] = RescueIcon,
            ["circle"] = r => r.Circle(64, 64, 56, Color.white),
            ["ring"] = r => r.Ring(64, 64, 50, 12, Color.white),
        };

        /// <summary>Todos os nomes de ícone que existem.</summary>
        public static IEnumerable<string> Names => Painters.Keys;

        /// <summary>Verdadeiro se existe um desenho com esse nome.</summary>
        public static bool Has(string name) => name != null && Painters.ContainsKey(name);

        /// <summary>O ícone pedido. Nome desconhecido (ou nulo) devolve "circle".</summary>
        public static Sprite Get(string name)
        {
            if (name == null || !Painters.ContainsKey(name)) name = Fallback;
            if (Cache.TryGetValue(name, out var sprite) && sprite != null) return sprite;
            var tex = Paint(name).ToTexture();
            tex.name = "Icon_" + name;
            sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = tex.name;
            Cache[name] = sprite;
            return sprite;
        }


        /// <summary>Desenha o ícone num raster novo (sem criar textura; os testes e a folha usam isto).</summary>
        internal static Raster Paint(string name)
        {
            var raster = new Raster(Size);
            Painters[name](raster);
            if (!Flat.Contains(name)) raster.Stylize(OutlineColor, OutlinePx, LightAmount, ShadeAmount);
            return raster;
        }

        private static readonly Color Gold = new Color(1f, 0.8f, 0.18f);
        private static readonly Color DarkGold = new Color(0.82f, 0.52f, 0.08f);
        private static readonly Color Skin = new Color(1f, 0.78f, 0.6f);
        private static readonly Color Ink = new Color(0.2f, 0.13f, 0.3f);

        /// <summary>Mesmo desenho em branco liso, para telas que pintam o ícone com Image.color (a cor vira o miolo).</summary>
        private static void Mono(Raster r, Action<Raster> paint)
        {
            paint(r);
            r.Whiten();
        }

        private static Vector2[] Mirror(params Vector2[] pts)
        {
            var m = new Vector2[pts.Length];
            for (var i = 0; i < pts.Length; i++) m[i] = new Vector2(128f - pts[i].x, pts[i].y);
            return m;
        }

        private static void Nut(Raster r)
        {
            r.Poly(Raster.Regular(64, 64, 54, 6, 0), Gold);
            r.Poly(Raster.Regular(64, 64, 41, 6, 0), new Color(1f, 0.9f, 0.4f));
            r.Circle(64, 64, 22, DarkGold);
            r.Circle(64, 64, 15, default, true);
        }

        private static void Gear(Raster r)
        {
            var orange = new Color(1f, 0.55f, 0.1f);
            for (var i = 0; i < 8; i++)
            {
                var theta = i * 45f;
                var rad = theta * Mathf.Deg2Rad;
                r.Box(64 + Mathf.Cos(rad) * 43, 64 + Mathf.Sin(rad) * 43, 11, 12, 4, theta - 90f, orange);
            }
            r.Circle(64, 64, 38, orange);
            r.Ring(64, 64, 25, 5, new Color(0.88f, 0.4f, 0.05f));
            r.Circle(64, 64, 13, default, true);
        }

        private static void Paw(Raster r)
        {
            var brown = new Color(0.55f, 0.35f, 0.2f);
            r.SmoothPoly(new[] { new Vector2(64, 62), new Vector2(34, 30), new Vector2(94, 30) }, 6, brown);
            r.Circle(64, 38, 27, brown);
            r.Circle(24, 76, 13, brown);
            r.Circle(46, 99, 13, brown);
            r.Circle(82, 99, 13, brown);
            r.Circle(104, 76, 13, brown);
        }

        private static void Bubble(Raster r)
        {
            r.Circle(64, 64, 52, new Color(0.7f, 0.9f, 1f, 0.3f));
            r.Ring(64, 64, 54, 6, OutlineColor);
            r.Ring(64, 64, 48, 7, new Color(0.55f, 0.82f, 1f));
            r.Capsule(new Vector2(38, 84), new Vector2(50, 96), 5, Color.white);
            r.Circle(34, 74, 4.5f, Color.white);
        }

        private static void StarIcon(Raster r)
        {
            r.SmoothPoly(Raster.Star(64, 62, 56, 24, 5), 4, new Color(1f, 0.9f, 0.15f));
        }

        private static void Flag(Raster r)
        {
            r.Box(32, 62, 5, 50, 3, 0, new Color(0.55f, 0.35f, 0.22f));
            r.Circle(32, 112, 7, Gold);
            r.SmoothPoly(new[] { new Vector2(34, 106), new Vector2(34, 58), new Vector2(104, 82) }, 5, new Color(0.25f, 0.78f, 0.38f));
        }

        private static void Jump(Raster r) =>
            r.SmoothPoly(new[]
            {
                new Vector2(64, 114), new Vector2(104, 68), new Vector2(80, 68), new Vector2(80, 14),
                new Vector2(48, 14), new Vector2(48, 68), new Vector2(24, 68),
            }, 5, new Color(0.3f, 0.8f, 0.4f));

        private static void Speed(Raster r) =>
            r.SmoothPoly(new[]
            {
                new Vector2(80, 118), new Vector2(26, 60), new Vector2(58, 60), new Vector2(46, 10),
                new Vector2(102, 72), new Vector2(70, 72),
            }, 4, new Color(1f, 0.9f, 0.1f));

        private static void Magnet(Raster r)
        {
            var red = new Color(0.9f, 0.2f, 0.2f);
            r.Ring(64, 68, 33, 26, red);
            r.Box(64, 30, 70, 38, 0, 0, default, true); // apaga a metade de baixo do anel
            r.Box(31, 48, 13, 22, 3, 0, red);
            r.Box(97, 48, 13, 22, 3, 0, red);
            var tip = new Color(0.88f, 0.9f, 0.95f);
            r.Box(31, 28, 13, 9, 3, 0, tip);
            r.Box(97, 28, 13, 9, 3, 0, tip);
        }

        private static void Wing(Raster r)
        {
            // Penas em leque a partir do ombro; cada uma tem uma borda azulada que a separa da vizinha.
            var rim = new Color(0.66f, 0.74f, 0.94f);
            var root = new Vector2(28, 34);
            var angles = new[] { 2f, 19f, 36f, 53f, 70f };
            var lengths = new[] { 72f, 82f, 84f, 76f, 60f };
            for (var i = 0; i < angles.Length; i++)
            {
                var rad = angles[i] * Mathf.Deg2Rad;
                var tip = root + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * lengths[i];
                r.Capsule(root, tip, 12.5f, rim);
                r.Capsule(root, tip, 10f, Color.white);
            }
            r.Circle(root.x + 6, root.y + 6, 14f, Color.white);
        }

        private static void Pause(Raster r)
        {
            r.Box(44, 64, 15, 44, 7, 0, Color.white);
            r.Box(84, 64, 15, 44, 7, 0, Color.white);
        }

        private static void Play(Raster r) =>
            r.SmoothPoly(new[] { new Vector2(34, 104), new Vector2(34, 24), new Vector2(104, 64) }, 6, Color.white);

        private static void Home(Raster r)
        {
            var wall = new Color(0.98f, 0.82f, 0.55f);
            r.Box(92, 98, 8, 13, 2, 0, new Color(0.7f, 0.25f, 0.2f));
            r.Box(64, 44, 38, 30, 5, 0, wall);
            r.SmoothPoly(new[] { new Vector2(10, 64), new Vector2(64, 116), new Vector2(118, 64) }, 4, new Color(0.85f, 0.3f, 0.25f));
            r.Box(64, 32, 11, 20, 4, 0, default, true);
        }

        private static void Heart(Raster r)
        {
            // Dois gomos em cima e uma ponta embaixo (y cresce para cima na textura).
            var red = new Color(0.95f, 0.22f, 0.32f);
            r.Circle(41, 78, 29, red);
            r.Circle(87, 78, 29, red);
            r.SmoothPoly(new[] { new Vector2(14, 70), new Vector2(114, 70), new Vector2(64, 14) }, 5, red);
            r.Capsule(new Vector2(34, 92), new Vector2(46, 100), 5, new Color(1f, 0.75f, 0.8f));
        }

        private static void Check(Raster r)
        {
            var green = new Color(0.2f, 0.75f, 0.3f);
            r.Capsule(new Vector2(26, 62), new Vector2(50, 38), 11, green);
            r.Capsule(new Vector2(50, 38), new Vector2(102, 92), 11, green);
        }

        private static void Backpack(Raster r)
        {
            var blue = new Color(0.25f, 0.6f, 0.95f);
            var navy = new Color(0.17f, 0.45f, 0.82f);
            r.Ring(64, 94, 15, 7, new Color(0.17f, 0.45f, 0.82f));
            r.Box(64, 84, 30, 10, 0, 0, default, true);
            r.Box(24, 38, 10, 18, 5, 0, navy);
            r.Box(104, 38, 10, 18, 5, 0, navy);
            r.Box(64, 50, 36, 40, 15, 0, blue);
            r.Box(64, 80, 34, 17, 13, 0, navy);
            r.Box(64, 32, 22, 15, 7, 0, Gold);
            r.Capsule(new Vector2(46, 32), new Vector2(82, 32), 2.5f, DarkGold);
            r.Circle(64, 78, 6, Gold);
        }

        private static void Hanger(Raster r)
        {
            var wood = new Color(0.86f, 0.58f, 0.3f);
            var steel = new Color(0.78f, 0.8f, 0.9f);
            r.Ring(64, 100, 13, 8, steel);
            r.Box(52, 89, 12, 11, 0, 0, default, true);
            r.Capsule(new Vector2(64, 88), new Vector2(64, 72), 4.5f, steel);
            r.SmoothPoly(new[]
            {
                new Vector2(64, 78), new Vector2(110, 46), new Vector2(110, 32), new Vector2(18, 32), new Vector2(18, 46),
            }, 4, wood);
            r.SmoothPoly(new[] { new Vector2(64, 62), new Vector2(92, 42), new Vector2(36, 42) }, 2, default, true);
        }

        private static void Ship(Raster r)
        {
            var red = new Color(0.92f, 0.25f, 0.25f);
            r.Poly(new[] { new Vector2(46, 38), new Vector2(82, 38), new Vector2(64, 8) }, new Color(1f, 0.55f, 0.1f));
            r.Poly(new[] { new Vector2(54, 38), new Vector2(74, 38), new Vector2(64, 20) }, new Color(1f, 0.92f, 0.3f));
            var leftFin = new[] { new Vector2(44, 70), new Vector2(18, 40), new Vector2(18, 22), new Vector2(44, 38) };
            r.SmoothPoly(leftFin, 2, red);
            r.SmoothPoly(Mirror(leftFin), 2, red);
            r.SmoothPoly(new[]
            {
                new Vector2(64, 118), new Vector2(90, 84), new Vector2(90, 34), new Vector2(38, 34), new Vector2(38, 84),
            }, 6, new Color(0.96f, 0.96f, 1f));
            r.SmoothPoly(new[] { new Vector2(64, 118), new Vector2(86, 90), new Vector2(42, 90) }, 3, red);
            r.Circle(64, 66, 15, new Color(0.35f, 0.42f, 0.6f));
            r.Circle(64, 66, 11, new Color(0.45f, 0.82f, 1f));
            r.Circle(60, 70, 3.5f, Color.white);
        }

        private static void Clock(Raster r)
        {
            r.Circle(64, 64, 54, new Color(0.3f, 0.6f, 0.95f));
            r.Circle(64, 64, 43, new Color(1f, 0.99f, 0.92f));
            for (var i = 0; i < 12; i++)
            {
                var rad = i * 30f * Mathf.Deg2Rad;
                var big = i % 3 == 0;
                var from = new Vector2(64 + Mathf.Cos(rad) * (big ? 30f : 34f), 64 + Mathf.Sin(rad) * (big ? 30f : 34f));
                var to = new Vector2(64 + Mathf.Cos(rad) * 38f, 64 + Mathf.Sin(rad) * 38f);
                r.Capsule(from, to, big ? 3f : 2f, Ink);
            }
            r.Capsule(new Vector2(64, 64), new Vector2(64, 94), 4f, Ink);
            r.Capsule(new Vector2(64, 64), new Vector2(84, 52), 5f, Ink);
            r.Circle(64, 64, 6.5f, new Color(0.95f, 0.3f, 0.3f));
        }

        private static void Villain(Raster r)
        {
            var purple = new Color(0.62f, 0.36f, 0.86f);
            var hornA = new[] { new Vector2(24, 84), new Vector2(26, 116), new Vector2(54, 96) };
            r.SmoothPoly(hornA, 3, Gold);
            r.SmoothPoly(Mirror(hornA), 3, Gold);
            r.Circle(64, 56, 47, purple);
            r.Circle(30, 44, 8, new Color(0.95f, 0.5f, 0.72f));
            r.Circle(98, 44, 8, new Color(0.95f, 0.5f, 0.72f));
            r.Circle(46, 62, 12, Color.white);
            r.Circle(82, 62, 12, Color.white);
            r.Circle(49, 59, 6, Ink);
            r.Circle(79, 59, 6, Ink);
            r.Capsule(new Vector2(34, 83), new Vector2(54, 74), 5, Ink);
            r.Capsule(new Vector2(94, 83), new Vector2(74, 74), 5, Ink);
            r.Capsule(new Vector2(48, 32), new Vector2(64, 38), 4, Ink);
            r.Capsule(new Vector2(64, 38), new Vector2(80, 32), 4, Ink);
        }

        private static void Hand(Raster r)
        {
            r.Box(64, 46, 31, 27, 13, 0, Skin);
            r.Capsule(new Vector2(36, 50), new Vector2(50, 72), 9, Skin);
            r.Capsule(new Vector2(54, 68), new Vector2(54, 102), 11, Skin);
            r.Box(80, 74, 12, 11, 7, 0, Skin);
            r.Box(94, 66, 9, 10, 6, 0, Skin);
            r.Capsule(new Vector2(70, 60), new Vector2(98, 60), 1.5f, new Color(0.9f, 0.62f, 0.45f));
            r.Box(64, 17, 31, 9, 4, 0, new Color(0.3f, 0.6f, 0.95f));
        }

        /// <summary>Cristal da Lua: pedra lapidada azul-turquesa, com faces mais claras e um brilho.</summary>
        private static void Crystal(Raster r)
        {
            var deep = new Color(0.18f, 0.62f, 0.86f);
            var mid = new Color(0.35f, 0.85f, 0.95f);
            var pale = new Color(0.75f, 0.97f, 1f);
            // y cresce para cima: coroa larga em cima, ponta embaixo.
            r.SmoothPoly(new[]
            {
                new Vector2(64, 12), new Vector2(112, 72), new Vector2(90, 104), new Vector2(38, 104), new Vector2(16, 72),
            }, 3, deep);
            r.Poly(new[] { new Vector2(64, 18), new Vector2(84, 72), new Vector2(44, 72) }, mid);
            r.Poly(new[] { new Vector2(40, 98), new Vector2(88, 98), new Vector2(102, 76), new Vector2(26, 76) }, pale);
            r.Poly(new[] { new Vector2(50, 98), new Vector2(78, 98), new Vector2(84, 78), new Vector2(44, 78) }, Color.white);
            r.Capsule(new Vector2(30, 70), new Vector2(46, 50), 3.5f, pale);
        }

        /// <summary>Pedra de fogo de Marte: pedra vermelha arredondada com chama amarela saindo de cima.</summary>
        private static void Firestone(Raster r)
        {
            var flame = new Color(1f, 0.55f, 0.1f);
            r.SmoothPoly(new[] { new Vector2(64, 120), new Vector2(92, 74), new Vector2(36, 74) }, 6, flame);
            r.SmoothPoly(new[] { new Vector2(66, 104), new Vector2(80, 76), new Vector2(50, 76) }, 4, new Color(1f, 0.9f, 0.3f));
            var rock = new Color(0.85f, 0.25f, 0.15f);
            r.Box(64, 46, 46, 34, 22, -6f, rock);
            r.Capsule(new Vector2(40, 40), new Vector2(60, 52), 5f, new Color(1f, 0.6f, 0.2f));
            r.Capsule(new Vector2(70, 34), new Vector2(88, 44), 4f, new Color(1f, 0.6f, 0.2f));
            r.Circle(44, 62, 6f, new Color(1f, 0.55f, 0.45f));
        }

        /// <summary>Bala embrulhada do Planeta dos Doces: bolinha rosa listrada com as duas pontas do papel.</summary>
        private static void Candy(Raster r)
        {
            var pink = new Color(1f, 0.35f, 0.65f);
            var wrap = new Color(1f, 0.75f, 0.88f);
            var left = new[] { new Vector2(40, 64), new Vector2(14, 90), new Vector2(14, 38) };
            r.SmoothPoly(left, 3, wrap);
            r.SmoothPoly(Mirror(left), 3, wrap);
            r.Circle(64, 64, 34, pink);
            r.Capsule(new Vector2(46, 42), new Vector2(72, 94), 5f, Color.white);
            r.Capsule(new Vector2(62, 34), new Vector2(86, 82), 5f, Color.white);
            r.Circle(52, 78, 5f, new Color(1f, 0.85f, 0.93f));
        }

        /// <summary>Jato nas costas: dois tanques prateados lado a lado, faixa vermelha e as chamas embaixo.</summary>
        private static void Jetpack(Raster r)
        {
            var steel = new Color(0.82f, 0.85f, 0.94f);
            var red = new Color(0.92f, 0.25f, 0.25f);
            var flame = new Color(1f, 0.6f, 0.12f);
            var core = new Color(1f, 0.92f, 0.35f);
            foreach (var x in new[] { 42f, 86f })
            {
                r.SmoothPoly(new[] { new Vector2(x - 13, 30), new Vector2(x + 13, 30), new Vector2(x, 6) }, 3, flame);
                r.SmoothPoly(new[] { new Vector2(x - 7, 30), new Vector2(x + 7, 30), new Vector2(x, 16) }, 2, core);
                r.Box(x, 70, 19, 40, 18, 0, steel);
                r.Box(x, 34, 12, 6, 3, 0, new Color(0.45f, 0.48f, 0.58f));
            }
            r.Box(64, 74, 34, 7, 3, 0, red);
            r.Circle(42, 96, 5f, Color.white);
            r.Circle(86, 96, 5f, Color.white);
        }

        // Robô do jogo de lado a lado: cabeça redonda com visor, antena e corpo. cx/cy = centro, k = escala.
        private static void RobotAt(Raster r, float cx, float cy, float k, Color suit)
        {
            r.Capsule(new Vector2(cx, cy + 34 * k), new Vector2(cx, cy + 46 * k), 3f * k, Ink);
            r.Circle(cx, cy + 48 * k, 6f * k, new Color(1f, 0.4f, 0.4f));
            r.Box(cx, cy - 26 * k, 26 * k, 20 * k, 10 * k, 0, suit);
            r.Circle(cx, cy + 8 * k, 30 * k, Color.white);
            r.Box(cx, cy + 8 * k, 20 * k, 12 * k, 10 * k, 0, new Color(0.12f, 0.14f, 0.26f));
            r.Circle(cx - 9 * k, cy + 9 * k, 4.5f * k, new Color(0.6f, 0.95f, 1f));
            r.Circle(cx + 9 * k, cy + 9 * k, 4.5f * k, new Color(0.6f, 0.95f, 1f));
        }

        /// <summary>Um robô (o personagem da criança).</summary>
        private static void Robot(Raster r) => RobotAt(r, 64, 62, 1.05f, new Color(0.3f, 0.55f, 0.95f));

        /// <summary>Dois robôs lado a lado: jogar a dois.</summary>
        private static void Friends(Raster r)
        {
            RobotAt(r, 40, 58, 0.85f, new Color(1f, 0.6f, 0.2f));
            RobotAt(r, 88, 58, 0.85f, new Color(0.3f, 0.55f, 0.95f));
        }

        /// <summary>Antena com ondas: chamar o amigo.</summary>
        private static void Antenna(Raster r)
        {
            var steel = new Color(0.78f, 0.8f, 0.9f);
            var wave = new Color(0.35f, 0.85f, 0.45f);
            foreach (var radius in new[] { 26f, 42f })
            {
                r.Ring(64, 70, radius, 7, wave);
                // Só os arcos dos lados: apaga o de cima e o de baixo.
                r.Box(64, 70 + radius, 14, 10, 0, 0, default, true);
                r.Box(64, 70 - radius, 14, 10, 0, 0, default, true);
            }
            // O mastro vem depois, para o apagador dos arcos não cortar ele.
            r.SmoothPoly(new[] { new Vector2(64, 66), new Vector2(84, 14), new Vector2(44, 14) }, 3, steel);
            r.Circle(64, 70, 11, new Color(1f, 0.4f, 0.4f));
            r.Box(64, 16, 30, 6, 3, 0, new Color(0.45f, 0.48f, 0.58f));
        }

        /// <summary>Porta aberta: entrar na casa do amigo.</summary>
        private static void Door(Raster r)
        {
            var wood = new Color(0.86f, 0.58f, 0.3f);
            r.Box(64, 62, 36, 50, 8, 0, new Color(0.45f, 0.28f, 0.14f));
            r.Box(64, 60, 28, 44, 4, 0, new Color(1f, 0.92f, 0.55f));
            r.Poly(new[] { new Vector2(36, 16), new Vector2(72, 26), new Vector2(72, 98), new Vector2(36, 104) }, wood);
            r.Circle(64, 60, 5, Gold);
        }

        /// <summary>Um olho aberto: ver pelos olhos do robô (primeira pessoa).</summary>
        private static void Eye(Raster r)
        {
            // Amêndoa branca, íris azul, pupila escura e um brilho.
            r.SmoothPoly(new[]
            {
                new Vector2(8, 64), new Vector2(36, 92), new Vector2(64, 100), new Vector2(92, 92), new Vector2(120, 64),
                new Vector2(92, 36), new Vector2(64, 28), new Vector2(36, 36),
            }, 4, Color.white);
            r.Circle(64, 64, 27, new Color(0.25f, 0.55f, 0.95f));
            r.Circle(64, 64, 13, Ink);
            r.Circle(55, 74, 6, Color.white);
        }

        /// <summary>O robô visto de costas, com o chão embaixo: ver o robô de fora (terceira pessoa).</summary>
        private static void RobotBack(Raster r)
        {
            var suit = new Color(0.3f, 0.55f, 0.95f);
            var navy = new Color(0.17f, 0.4f, 0.78f);
            r.Box(64, 12, 44, 5, 5, 0, new Color(0.45f, 0.8f, 0.4f));
            // Pernas e braços, depois o corpo com a mochilinha nas costas.
            r.Capsule(new Vector2(54, 20), new Vector2(54, 34), 7, navy);
            r.Capsule(new Vector2(74, 20), new Vector2(74, 34), 7, navy);
            r.Capsule(new Vector2(34, 54), new Vector2(28, 36), 6, navy);
            r.Capsule(new Vector2(94, 54), new Vector2(100, 36), 6, navy);
            r.Box(64, 46, 28, 20, 10, 0, suit);
            r.Box(64, 46, 15, 13, 5, 0, navy);
            // Cabeça redonda sem rosto (de costas), antena em cima.
            r.Capsule(new Vector2(64, 100), new Vector2(64, 112), 3f, Ink);
            r.Circle(64, 114, 6f, new Color(1f, 0.4f, 0.4f));
            r.Circle(64, 82, 26, Color.white);
            r.Box(64, 82, 18, 3, 3, 0, new Color(0.78f, 0.8f, 0.9f));
        }

        /// <summary>Um x vermelho: não deu, caiu.</summary>
        private static void Cross(Raster r)
        {
            var red = new Color(0.92f, 0.25f, 0.25f);
            r.Capsule(new Vector2(30, 30), new Vector2(98, 98), 13, red);
            r.Capsule(new Vector2(30, 98), new Vector2(98, 30), 13, red);
        }
    }
}
