using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Toda tirolesa de toda fase: o robô pendurado (com folga) não pode atravessar chão, parede, morro, casa,
    /// laje, bloco, túnel nem caixa no caminho entre as pontas. Mesmas medidas de Zipline e PlayerMotor.
    /// </summary>
    public class ContentZiplinesTests
    {
        private const float PoleHeight = 2.2f;   // m, Zipline.PoleHeight
        private const float HangBelow = 1.3f;    // m, Zipline.HangBelow
        private const float BodyRadius = 0.3f;   // m, raio do colisor da criança
        private const float BodyHeight = 1.2f;   // m, altura do colisor da criança
        private const float Margin = 0.1f;       // m de folga em volta do corpo
        private const float SkipEnds = 1f;       // m de cada ponta, onde o corpo está junto dos postes
        private const float SampleStep = 0.25f;  // m entre amostras no cabo
        private const float RoofRise = 1.2f;     // m, House.RoofRise
        private const float RoofOverhang = 0.3f; // m, House.RoofOverhang

        private struct Solid { public string Name; public Vector3 Center, Half; public float Yaw; }

        private static IEnumerable<string> Levels() =>
            ContentStories.Stories.SelectMany(story => LevelLoader.Levels(story).Select(level => story + "/" + level));

        [Test]
        public void ZiplinePathIsClear([ValueSource(nameof(Levels))] string storyLevel)
        {
            var slash = storyLevel.IndexOf('/');
            var def = LevelLoader.Load(storyLevel.Substring(0, slash), storyLevel.Substring(slash + 1));
            var solids = Solids(def);
            var errors = new List<string>();
            foreach (var e in def.entities)
            {
                if (e.type != "zipline") continue;
                var a = new Params(e.args);
                var start = new Vector3(e.x, e.y, e.z);
                var offset = new Vector3(a.GetFloat("dx", 12f), a.GetFloat("dy", -3f), a.GetFloat("dz", 0f));
                var top0 = start + Vector3.up * (PoleHeight + a.GetFloat("rise", 0f));
                var top1 = start + offset + Vector3.up * (PoleHeight + a.GetFloat("endrise", 0f));
                var problem = FirstHit(def, solids, top0, top1);
                if (problem != null) errors.Add($"tirolesa em ({e.x:0.#}, {e.y:0.#}, {e.z:0.#}): {problem}");
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        private static string FirstHit(LevelDef def, List<Solid> solids, Vector3 top0, Vector3 top1)
        {
            var length = (top1 - top0).magnitude;
            var n = Mathf.CeilToInt(length / SampleStep);
            var r = BodyRadius + Margin;
            for (var i = 0; i <= n; i++)
            {
                var t = (float)i / n;
                var dist = t * length;
                if (dist < SkipEnds || dist > length - SkipEnds) continue;
                var feet = Vector3.Lerp(top0, top1, t) - Vector3.up * HangBelow;
                var low = feet.y - Margin;
                var high = feet.y + BodyHeight + Margin;

                // Chão e paredes do mapa: toda célula que o corpo cobre.
                var (r0, c0) = Cell(def, feet.x - r, feet.z + r);
                var (r1, c1) = Cell(def, feet.x + r, feet.z - r);
                for (var row = r0; row <= r1; row++)
                    for (var col = c0; col <= c1; col++)
                    {
                        var h = def.HeightAt(row, col);
                        if (h >= 0 && h * def.step > low)
                            return $"a {dist:0.#} m do começo, o corpo (pés em {feet.y:0.##}) entra no chão da célula ({row}, {col}), altura {h * def.step:0.#}";
                    }

                foreach (var s in solids)
                {
                    var local = Quaternion.Euler(0f, -s.Yaw, 0f) * (feet - s.Center);
                    if (Mathf.Abs(local.x) <= s.Half.x + r && Mathf.Abs(local.z) <= s.Half.z + r
                        && low <= s.Center.y + s.Half.y && high >= s.Center.y - s.Half.y)
                        return $"a {dist:0.#} m do começo, o corpo atravessa {s.Name} em ({s.Center.x:0.#}, {s.Center.z:0.#})";
                }
            }
            return null;
        }

        private static (int row, int col) Cell(LevelDef def, float x, float z) =>
            (Mathf.FloorToInt((def.Rows - 1) * 0.5f - z / def.cell + 0.5f), Mathf.FloorToInt(x / def.cell + (def.Columns - 1) * 0.5f + 0.5f));

        // As peças sólidas grandes, como caixas (centro, meia medida, giro).
        private static List<Solid> Solids(LevelDef def)
        {
            var list = new List<Solid>();
            for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.things[r].Length; c++)
                {
                    var key = def.things[r][c];
                    var legend = System.Array.Find(def.legend, l => l.key.Length == 1 && l.key[0] == key);
                    if (legend != null) Add(list, legend.type, new Params(legend.args), def.CellCenter(r, c), 0f);
                }
            foreach (var e in def.entities) Add(list, e.type, new Params(e.args), new Vector3(e.x, e.y, e.z), e.yaw);
            return list;
        }

        private static void Add(List<Solid> list, string type, Params a, Vector3 at, float yaw)
        {
            switch (type)
            {
                case "house":
                    var w = Mathf.Max(3f, a.GetFloat("w", 6f));
                    var d = Mathf.Max(3f, a.GetFloat("d", 6f));
                    var h = Mathf.Max(2.5f, a.GetFloat("h", 3f)) * Mathf.Clamp(a.GetInt("floors", 1), 1, 2);
                    if (a.GetString("look", "cabin") != "ruin") h += RoofRise;
                    list.Add(Box("casa", at, w * 0.5f + RoofOverhang, h, d * 0.5f + RoofOverhang, yaw, 0f));
                    break;
                case "deck":
                    var thick = Mathf.Max(0.05f, a.GetFloat("thick", 0.3f));
                    list.Add(new Solid { Name = "laje", Center = at - Vector3.up * thick * 0.5f, Yaw = yaw + a.GetFloat("yaw", 0f),
                        Half = new Vector3(a.GetFloat("w", 4f) * 0.5f, thick * 0.5f, a.GetFloat("d", 4f) * 0.5f) });
                    break;
                case "block":
                    list.Add(Box("bloco", at, a.GetFloat("w", 2f) * 0.5f, a.GetFloat("h", 1f), a.GetFloat("d", 2f) * 0.5f, yaw, 0f));
                    break;
                case "tunnel":
                    list.Add(Box("túnel", at, Mathf.Max(1f, a.GetFloat("w", 4f)) * 0.5f, Mathf.Max(1.5f, a.GetFloat("h", 3f)),
                        Mathf.Max(1f, a.GetFloat("d", 8f)) * 0.5f, yaw, a.GetFloat("yaw", 0f)));
                    break;
                case "crate":
                    list.Add(Box("caixa", at, 0.5f, 1f, 0.5f, yaw, 0f));
                    break;
            }
        }

        // Caixa apoiada no chão: base em at.y, altura height.
        private static Solid Box(string name, Vector3 at, float halfW, float height, float halfD, float yaw, float extraYaw) =>
            new Solid { Name = name, Center = at + Vector3.up * height * 0.5f, Half = new Vector3(halfW, height * 0.5f, halfD), Yaw = yaw + extraYaw };
    }
}
