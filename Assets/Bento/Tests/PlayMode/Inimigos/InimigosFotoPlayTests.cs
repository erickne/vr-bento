using System.Collections;
using System.IO;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Só com BENTO_BSHOT (cartão 72): fotografa os vilões do BaddieLook para a folha de antes e depois.</summary>
    public class InimigosFotoPlayTests
    {
        private const int Size = 240;
        private static readonly string[] Types =
        {
            "giant", "tower", "hopper", "charger", "cannon", "monkey", "bomber", "crab", "mole", "ghost", "twins", "roller", "snowman", "boss",
            "diver", "owl", "bat", "bee", "gull", "penguin", "magma", "spider", "puffer", "knight", "mimic", "whistler", "sumo", "popper",
            "golem", "octopus", "cloudwhale", "sandshark", "stormcloud", "yeti", "robot", "slime", "firefly", "duo", "sandworm",
        };

        private string _dir;
        private Camera _cam;

        [UnityTest]
        public IEnumerator Inimigos_fotos()
        {
            _dir = System.Environment.GetEnvironmentVariable("BENTO_BSHOT");
            if (string.IsNullOrEmpty(_dir)) { Assert.Pass("só com BENTO_BSHOT"); yield break; }
            Directory.CreateDirectory(_dir);
            var game = TestKit.Game(out var player, out _, new Vector3(0f, 0f, -30f));
            LookSetup.Apply(game, LevelTheme.For("forest"), game.LevelRoot);
            var floor = TestKit.Floor(200f);
            floor.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.55f, 0.8f, 0.4f));
            _cam = new GameObject("ShotCam").AddComponent<Camera>();
            _cam.fieldOfView = 35f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.62f, 0.8f, 0.95f);
            var counts = new System.Text.StringBuilder();

            foreach (var type in Types)
            {
                var root = new GameObject(type).transform;
                var look = BaddieLook.Build(root, type);
                counts.AppendLine($"{type} {look.PartCount} {root.GetComponentsInChildren<Collider>().Length}");
                var h = look.HeightM;
                var d = h * 1.5f + 1f;
                look.Watch(_cam.transform, null);
                yield return Settle(0.4f);
                Shoot(type + "-0", root.position, h, d);
                // Andando: o passo acompanha a velocidade (sem escorregar).
                yield return Move(root, 1.6f, 0.9f, at => Shoot(type + "-1", at, h, d, 60f));
                yield return Settle(0.3f);
                // Aviso: no fundo da antecipação (recuado e encolhido).
                look.Warn();
                yield return Settle(0.36f);
                Shoot(type + "-2", root.position, h, d, -60f);
                yield return Settle(0.9f);
                // Levou golpe e ficou tonto.
                look.SetEyesClosed(true);
                look.Flinch();
                yield return Settle(0.2f);
                Shoot(type + "-3", root.position, h, d);
                // Preso na bolha.
                look.SetBubble(true);
                var bubble = VillainLook.BuildBubble(root, Mathf.Max(1.3f, h * 0.95f), h * 0.45f);
                root.position = Vector3.up * 0.4f;
                yield return Settle(0.6f);
                Shoot(type + "-4", root.position, h, d);
                Object.Destroy(bubble);
                look.SetEyesClosed(false);
                root.position = Vector3.zero;
                // Chefão: janela de fraqueza.
                look.Heavy();
                look.SetWeak(true);
                yield return Settle(0.5f);
                Shoot(type + "-5", root.position, h, d);
                Object.Destroy(root.gameObject);
            }
            File.WriteAllText(Path.Combine(_dir, "parts.txt"), counts.ToString());

            Object.Destroy(_cam.gameObject);
            Object.Destroy(floor);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        private static IEnumerator Settle(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        private static IEnumerator Move(Transform root, float speed, float seconds, System.Action<Vector3> shoot)
        {
            root.rotation = Quaternion.Euler(0f, 90f, 0f);
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                root.position += Vector3.right * speed * Time.deltaTime;
                yield return null;
            }
            shoot(root.position);
            root.rotation = Quaternion.identity;
            root.position = Vector3.zero;
        }

        // Câmera olhando o ponto at + meia altura, de um ângulo (yaw em graus a partir da frente).
        private void Shoot(string name, Vector3 at, float height, float distance, float yaw = -25f)
        {
            var focus = at + Vector3.up * height * 0.5f;
            var dir = Quaternion.Euler(12f, 180f + yaw, 0f) * Vector3.forward;
            _cam.transform.position = focus - dir * distance * 1.4f;
            _cam.transform.rotation = Quaternion.LookRotation(dir);
            var target = new RenderTexture(Size, Size, 24) { antiAliasing = 4 };
            _cam.targetTexture = target;
            _cam.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            _cam.targetTexture = null;
            RenderTexture.active = null;
            var pixels = image.GetPixels32();
            using (var file = new FileStream(Path.Combine(_dir, name + ".ppm"), FileMode.Create))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{Size} {Size}\n255\n");
                file.Write(header, 0, header.Length);
                var row = new byte[Size * 3];
                for (var y = Size - 1; y >= 0; y--)
                {
                    for (var x = 0; x < Size; x++)
                    {
                        var p = pixels[y * Size + x];
                        row[x * 3] = p.r; row[x * 3 + 1] = p.g; row[x * 3 + 2] = p.b;
                    }
                    file.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
        }
    }
}
