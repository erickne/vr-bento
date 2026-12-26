using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos da água e dos abismos (cartão 95), sempre da mesma câmera em cada lugar (posta pelo mapa, não pelo
    /// visual), e o custo da fase (peças, triângulos, batches, ms de desenho). Só roda com BENTO_AGUA=pasta;
    /// BENTO_AGUA_TAG nomeia a rodada (antes, depois) e BENTO_AGUA_ONLY escolhe um lugar.
    /// </summary>
    public class AguaFotoPlayTests
    {
        private const int Width = 800, Height = 600;   // px de cada foto
        private const int Samples = 4;

        private enum Aim { Water, Hole, Entity }

        // historinha, fase, para onde olhar, distância para trás e altura do olho (m).
        private static readonly (string name, string story, string level, Aim aim, float back, float up)[] Shots =
        {
            ("lago4-lago", "nave-do-bipe", "lago-4", Aim.Water, 9f, 5f),
            ("lago4-perto", "nave-do-bipe", "lago-4", Aim.Water, 4f, 1.8f),
            ("pantano", "nave-do-bipe", "pantano-4", Aim.Water, 10f, 6f),
            ("caverna-lago", "nave-do-bipe", "caverna-3", Aim.Entity, 5.5f, 3.2f),
            ("gelo", "nave-do-bipe", "amostra-ice", Aim.Water, 9f, 6f),
            ("lago6-mar", "nave-do-bipe", "lago-6", Aim.Water, 12f, 7f),
            ("abismo-nuvens", "nave-do-bipe", "nuvens-4", Aim.Hole, 7f, 6f),
            ("abismo-caverna", "nave-do-bipe", "caverna-5", Aim.Hole, 6f, 4f),
        };

        [UnityTest]
        public IEnumerator Agua_fotos_e_custo()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_AGUA");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var tag = System.Environment.GetEnvironmentVariable("BENTO_AGUA_TAG") ?? "x";
            var only = System.Environment.GetEnvironmentVariable("BENTO_AGUA_ONLY");
            foreach (var (name, story, level, aim, back, up) in Shots)
            {
                if (!string.IsNullOrEmpty(only) && !only.Contains(name)) continue;
                var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(1f);
                var game = app.Game;
                var cam = game.Camera.Camera;
                var def = LevelLoader.Load(story, level);
                var root = game.LevelRoot;
                var spawn = root.InverseTransformPoint(game.Player.RespawnPoint);
                var target = Target(def, aim, spawn, root);
                // O olho sai do alvo na direção da partida (de onde a criança vem), para trás e para cima.
                var away = spawn - target; away.y = 0f;
                if (away.sqrMagnitude < 1f) away = Vector3.back;
                var eye = target + away.normalized * back + Vector3.up * up;
                var at = target + Vector3.up * (aim == Aim.Hole ? -2f : 0f);
                var (wEye, wAt) = Clear(root.TransformPoint(eye), root.TransformPoint(at));
                // A criança fica fora do quadro, longe, para não cobrir a água.
                game.Player.Teleport(root.TransformPoint(spawn), 0f);
                game.Player.Frozen = true;
                yield return new WaitForSeconds(1.5f);
                Shoot(cam, wEye, wAt, Path.Combine(dir, $"{name}-{tag}.ppm"));
                cam.transform.SetPositionAndRotation(wEye, Quaternion.LookRotation(wAt - wEye));
                var all = StyleMeter.Measure(root, cam, 30);
                Debug.Log($"AGUAFOTO {name} {level} {tag}: {all}");
                // Custo só da água e do abismo, e do espelho à parte (o Measure desenha 30 vezes no mesmo quadro,
                // e o espelho só se redesenha uma vez por quadro).
                var mirror = root.GetComponentInChildren<WaterMirror>();
                var waterTris = 0;
                foreach (Transform child in root)
                    if (child.name == "Water" || child.name.StartsWith("Abyss")) waterTris += StyleMeter.Measure(child).Triangles;
                var mirrorMs = -1f;
                var plainMs = -1f;
                if (mirror != null)
                {
                    mirror.enabled = false;
                    plainMs = StyleMeter.Measure(root, cam, 30).RenderMs;
                    mirror.enabled = true;
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    for (var k = 0; k < 10; k++) mirror.Draw(cam, WaterMirror.HighDivisor);
                    mirrorMs = (float)watch.Elapsed.TotalMilliseconds / 10f;
                    watch.Restart();
                    for (var k = 0; k < 10; k++) mirror.Draw(cam, WaterMirror.LowDivisor);
                    Debug.Log($"AGUAFOTO {name} {level} {tag}: espelho_quarto={(float)watch.Elapsed.TotalMilliseconds / 10f:0.00}ms");
                }
                Debug.Log($"AGUAFOTO {name} {level} {tag}: agua+abismo tris={waterTris} sem_espelho={plainMs:0.00}ms espelho_meia_tela={mirrorMs:0.00}ms");
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }

        // Alvo, em metros locais da fase: a água mais perto do miolo do maior lago, o buraco mais perto da
        // partida (com terra perto, para ver a beirada), ou o lago da caverna.
        private static Vector3 Target(LevelDef def, Aim aim, Vector3 spawn, Transform root)
        {
            var cells = new List<Vector3>();
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.height[r].Length; c++)
            {
                if (aim == Aim.Water && def.IsWater(r, c)) cells.Add(def.CellCenter(r, c));
                if (aim == Aim.Hole && def.HeightAt(r, c) < 0 && Interior(def, r, c)) cells.Add(def.CellCenter(r, c));
            }
            if (aim == Aim.Entity)
            {
                var lake = def.entities.FirstOrDefault(e => e.type == "cavepart" && e.args.Contains("lake"));
                return lake != null ? new Vector3(lake.x, lake.y, lake.z) : spawn;
            }
            if (cells.Count == 0) return spawn;
            if (aim == Aim.Hole) return cells.OrderBy(p => (p - spawn).sqrMagnitude).First();
            var mid = Vector3.zero;
            foreach (var p in cells) mid += p;
            mid /= cells.Count;
            return cells.OrderBy(p => (p - mid).sqrMagnitude).First();
        }

        // Gira o olho em volta do alvo até achar um lado sem parede na frente; sem nenhum, chega perto.
        private static (Vector3, Vector3) Clear(Vector3 eye, Vector3 at)
        {
            var from = at + Vector3.up * 0.5f;
            for (var step = 0; step < 8; step++)
            {
                var e = at + Quaternion.Euler(0f, step * 45f, 0f) * (eye - at);
                var dir = e - from;
                if (!Physics.SphereCast(from, 0.3f, dir.normalized, out _, dir.magnitude, ~0, QueryTriggerInteraction.Ignore)) return (e, at);
            }
            var d = eye - from;
            if (Physics.Raycast(from, d.normalized, out var hit, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
                return (from + d.normalized * Mathf.Max(1f, hit.distance - 0.4f), at);
            return (eye, at);
        }

        // Buraco cercado de terra dos dois lados da linha (e não a borda vazia do mapa).
        private static bool Interior(LevelDef def, int r, int c)
        {
            var row = def.height[r];
            return row.Take(c).Any(ch => ch != '.') && row.Skip(c + 1).Any(ch => ch != '.');
        }

        private static void Shoot(Camera camera, Vector3 eye, Vector3 at, string path)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation;
            t.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = Samples };
            camera.targetTexture = target;
            camera.aspect = Width / (float)Height;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            camera.targetTexture = null;
            camera.ResetAspect();
            RenderTexture.active = null;
            var pixels = image.GetPixels32();
            using (var file = new FileStream(path, FileMode.Create))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{Width} {Height}\n255\n");
                file.Write(header, 0, header.Length);
                var row = new byte[Width * 3];
                for (var y = Height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < Width; x++)
                    {
                        var c = pixels[y * Width + x];
                        row[x * 3] = c.r; row[x * 3 + 1] = c.g; row[x * 3 + 2] = c.b;
                    }
                    file.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
            t.SetPositionAndRotation(keepPos, keepRot);
        }
    }
}
