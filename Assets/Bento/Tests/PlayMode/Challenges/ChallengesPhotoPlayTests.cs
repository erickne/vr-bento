using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos dos desafios para a folha docs/img/desafios: só roda com BENTO_DESAFIOS_SHOT=pasta (senão passa sem
    /// fazer nada). Cada peça nasce sozinha, entre duas margens de grama, e é fotografada de três quartos.
    /// </summary>
    public class ChallengesPhotoPlayTests
    {
        private const int Width = 480, Height = 360;
        private static readonly Color Grass = new Color(0.42f, 0.72f, 0.3f);

        // Peças que ficam no chão (o resto é sobre o vão, entre margens).
        private static readonly HashSet<string> Grounded = new HashSet<string>
        {
            "conveyor", "trampolines", "hammers", "sawrun", "hotfloor", "flock", "balloons", "soapbubbles", "autostairs",
            "gustcorridor", "lavafall", "lavahop", "spinpads", "liftpads", "chainlift", "vortexlift", "songblocks",
        };

        // Onde a criança de mentira fica para a peça mostrar o que faz.
        private static readonly Dictionary<string, Vector3> Standing = new Dictionary<string, Vector3>
        {
            { "buttonbridge", new Vector3(0f, 0f, -1.2f) },
            { "ghostbridge", new Vector3(0f, 0f, 3f) },
            { "swaybridge", new Vector3(0f, 0f, 5f) },
            { "plankrun", new Vector3(0f, 0f, 0.6f) },
        };

        // Momento da foto (s depois de nascer), para pegar a peça "fazendo a coisa".
        private static readonly Dictionary<string, float> When = new Dictionary<string, float>
        {
            { "hammers", 3.4f }, { "plankrun", 3.2f }, { "lavafall", 0.6f }, { "lavahop", 2.6f }, { "flock", 3.3f },
            { "spinbridge", 4.8f }, { "crankbridge", 0.2f }, { "soapbubbles", 2.5f }, { "icebridge", 0.5f }, { "lavatide", 5.5f },
        };

        [UnityTest]
        public IEnumerator ChallengesPhotoSheet()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_DESAFIOS_SHOT");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var only = System.Environment.GetEnvironmentVariable("BENTO_DESAFIOS_ONLY");
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);
            var camera = new GameObject("PhotoCam").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.8f, 0.95f);
            camera.fieldOfView = 40f;
            camera.farClipPlane = 200f;
            foreach (var name in ChallengeMechanics.Names)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(name)) continue;
                var kit = new ChallengesKit(Standing.TryGetValue(name, out var stand) ? stand : new Vector3(30f, 0f, -30f));
                var made = new List<GameObject>();
                ChallengeReach.Link(name, Params.Empty, out var from, out var to, out _);
                var ground = Grounded.Contains(name);
                if (ground) made.Add(Box(new Vector3(0f, -0.5f, 4f), new Vector3(16f, 1f, 22f), Grass));
                else
                {
                    made.Add(Box(new Vector3(0f, -0.5f, -2.5f), new Vector3(8f, 1f, 5f), Grass));
                    made.Add(Box(new Vector3(0f, to.y - 0.5f, to.z + 1.5f), new Vector3(8f, 1f, 5f), Grass));
                    made.Add(Box(new Vector3(0f, -9f, 6f), new Vector3(60f, 1f, 60f), new Color(0.35f, 0.45f, 0.4f)));
                }
                var piece = kit.Game.Mechanics.Spawn(name, TestKit.At(kit.Game, Vector3.zero));
                var wait = When.TryGetValue(name, out var w) ? w : 1.5f;
                for (var t = 0f; t < wait; t += Time.deltaTime) yield return null;
                Frame(camera, piece);
                Capture(camera, Path.Combine(dir, name + ".ppm"));
                foreach (var go in made) Object.Destroy(go);
                kit.Dispose();
                yield return null;
            }
            Object.Destroy(light.gameObject);
            Object.Destroy(camera.gameObject);
        }

        private static GameObject Box(Vector3 center, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Art.Paint(color);
            return go;
        }

        // Enquadra todos os desenhos da peça de três quartos (frente-direita, de cima).
        private static void Frame(Camera camera, GameObject piece)
        {
            var bounds = new Bounds(piece.transform.position, Vector3.one);
            foreach (var r in piece.GetComponentsInChildren<MeshRenderer>())
                if (r.bounds.size.magnitude < 60f && r.bounds.center.y > -5f) bounds.Encapsulate(r.bounds);
            var radius = Mathf.Max(3f, bounds.extents.magnitude);
            var dir = new Vector3(1f, 0.75f, -0.55f).normalized;
            var distance = radius / Mathf.Sin(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.85f;
            camera.transform.position = bounds.center + dir * distance;
            camera.transform.LookAt(bounds.center);
        }

        private static void Capture(Camera camera, string path)
        {
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            camera.targetTexture = null;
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
                        var p = pixels[y * Width + x];
                        row[x * 3] = p.r; row[x * 3 + 1] = p.g; row[x * 3 + 2] = p.b;
                    }
                    file.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
        }
    }
}
