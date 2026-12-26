using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos do chão especial (cartão 92): areia movediça, lama, gelo, lava e caramelo, cada um de longe e de perto,
    /// sempre da mesma câmera (posta pela mancha). Mede peças, triângulos e batches da fase. Só roda com
    /// BENTO_CHAO=pasta; BENTO_CHAO_TAG nomeia a rodada (antes, depois).
    /// </summary>
    public class ChaoFluidoFotoPlayTests
    {
        private const int Width = 800, Height = 600;   // px de cada foto
        private const int Samples = 4;

        // historinha, fase, tipo da mancha, qual delas (ordem no nível).
        private static readonly (string story, string level, string kind, int index)[] Shots =
        {
            ("nave-do-bipe", "deserto-1", "Quicksand", 0),
            ("nave-do-bipe", "pantano-3", "Mud", 0),
            ("nave-do-bipe", "pantano-2", "Mud", 0),
            ("nave-do-bipe", "floresta-1", "Mud", 0),
            ("nave-do-bipe", "gelo-1", "Ice", 0),
            ("nave-do-bipe", "vulcao-1", "Lava", 0),
            ("nave-do-bipe", "caverna-4", "Lava", 0),
            ("espaco", "doces-1", "Sticky", 0),
        };

        [UnityTest]
        public IEnumerator ChaoFluido_fotos_e_custo()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_CHAO");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var tag = System.Environment.GetEnvironmentVariable("BENTO_CHAO_TAG") ?? "x";
            var only = System.Environment.GetEnvironmentVariable("BENTO_CHAO_ONLY");
            foreach (var (story, level, kind, index) in Shots)
            {
                if (!string.IsNullOrEmpty(only) && !only.Contains(level)) continue;
                var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(1f);
                var game = app.Game;
                var cam = game.Camera.Camera;
                SurfacePatch patch = null;
                var seen = 0;
                foreach (var p in game.LevelRoot.GetComponentsInChildren<SurfacePatch>())
                    if (p.GetType().Name == kind && seen++ == index) { patch = p; break; }
                if (patch == null) { Debug.Log($"CHAO {level} {tag}: sem {kind}"); Object.Destroy(app.gameObject); yield return null; continue; }
                var t = patch.transform;
                var c = t.position;
                var ext = patch.Extent;
                var s = Mathf.Max(ext.x, ext.y);
                // A criança fica do lado da mancha, um passo fora dela.
                game.Player.Teleport(c + t.right * (ext.x * 0.5f + 1.2f) + Vector3.up * 0.3f, t.eulerAngles.y - 90f);
                yield return new WaitForSeconds(1.2f);
                game.Player.Frozen = true;
                yield return new WaitForSeconds(0.2f);
                var wide = (c - t.forward * (s * 0.75f + 3f) - t.right * (s * 0.25f) + Vector3.up * (s * 0.5f + 2.5f), c);
                var near = (c + t.right * (ext.x * 0.5f + 3f) - t.forward * 2.6f + Vector3.up * 1.7f, c + t.right * (ext.x * 0.2f));
                wide = Clear(wide); near = Clear(near);
                Shoot(cam, wide, Path.Combine(dir, $"{level}-{kind}-longe-{tag}.ppm"));
                Shoot(cam, near, Path.Combine(dir, $"{level}-{kind}-perto-{tag}.ppm"));
                cam.transform.SetPositionAndRotation(wide.Item1, Quaternion.LookRotation(wide.Item2 - wide.Item1));
                var all = StyleMeter.Measure(game.LevelRoot, cam, 20);
                Debug.Log($"CHAO {level} {kind} {tag}: fase {all} manchas={game.LevelRoot.GetComponentsInChildren<SurfacePatch>().Length}");
                int pieces = 0, tris = 0;
                foreach (var p in game.LevelRoot.GetComponentsInChildren<SurfacePatch>())
                {
                    var m = StyleMeter.Measure(p.transform);
                    pieces += m.Renderers; tris += m.Triangles;
                }
                var field = game.LevelRoot.GetComponent<PatchField>();
                if (field != null)
                    foreach (Transform child in field.transform)
                        if (child.name.StartsWith("Patches_")) { var m = StyleMeter.Measure(child); pieces += m.Renderers; tris += m.Triangles; }
                var mesh = field != null ? field.MeshOf(kind) : null;
                Debug.Log($"CHAO {level} {kind} {tag}: so manchas pecas={pieces} tris={tris} malha_unica={(mesh != null ? mesh.triangles.Length / 3 : 0)}");
                game.Player.Frozen = false;
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }

        // Gira o olho em volta do alvo até achar um lado sem parede ou árvore na frente; sem nenhum, chega perto.
        private static (Vector3, Vector3) Clear((Vector3 eye, Vector3 at) view)
        {
            var from = view.at + Vector3.up * 0.4f;
            for (var step = 0; step < 8; step++)
            {
                var eye = view.at + Quaternion.Euler(0f, step * 45f, 0f) * (view.eye - view.at);
                var dir = eye - from;
                if (!Physics.SphereCast(from, 0.3f, dir.normalized, out _, dir.magnitude, ~0, QueryTriggerInteraction.Ignore)) return (eye, view.at);
            }
            var d = view.eye - from;
            if (Physics.Raycast(from, d.normalized, out var hit, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
                return (from + d.normalized * Mathf.Max(1f, hit.distance - 0.4f), view.at);
            return view;
        }

        private static void Shoot(Camera camera, (Vector3 eye, Vector3 at) view, string path)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation;
            t.SetPositionAndRotation(view.eye, Quaternion.LookRotation(view.at - view.eye));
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
