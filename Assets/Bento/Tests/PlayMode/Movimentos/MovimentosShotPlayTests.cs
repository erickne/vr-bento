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
    /// <summary>Fotos de 3 quadros de cada movimento e dancinha; só roda com BENTO_MOVES apontando a pasta de saída.</summary>
    public class MovimentosShotPlayTests
    {
        private const int Width = 480, Height = 400;

        [UnityTest]
        public IEnumerator MovimentosShotSequences()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_MOVES");
            if (string.IsNullOrEmpty(dir)) { Assert.Pass("sem BENTO_MOVES: nada a fotografar"); yield break; }
            Directory.CreateDirectory(dir);

            var game = TestKit.Game(out var fake, out var input);
            var floor = TestKit.Floor(200f);
            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var camGo = new GameObject("ShotCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.8f, 0.95f);
            cam.fieldOfView = 40f;
            var motor = PlayerMotor.Create(game, game.LevelRoot);
            MoveMechanics.Register(game.Mechanics);
            var bipe = Bipe.Attach(game, game.LevelRoot);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.localScale = new Vector3(6f, 6f, 0.5f);
            wall.SetActive(false);

            // Câmera de lado, seguindo o robô na horizontal: vê-se a altura e o rumo do movimento.
            void Frame(string name, int i, Vector3 side, float distance = 5f)
            {
                var p = motor.Body.position;
                var target = new Vector3(p.x, Mathf.Max(0.8f, p.y + 0.6f), p.z);
                camGo.transform.position = target + side.normalized * distance + Vector3.up * 0.6f;
                camGo.transform.LookAt(target);
                Capture(cam, Path.Combine(dir, $"{name}-{i}.ppm"));
            }

            IEnumerator Reset(Vector3 at)
            {
                input.Held = new InputFrame();
                motor.Teleport(at, 0f);
                motor.ResetRun();
                for (var i = 0; i < 20; i++) yield return null;
            }

            IEnumerator Press(System.Action<bool> set) { set(true); yield return null; set(false); }

            IEnumerator Wait(float s) { var end = Time.time + s; while (Time.time < end) yield return null; }

            IEnumerator RunUp()
            {
                input.Held.Move = Vector2.up;
                yield return Press(v => input.Held.Run = v);
                yield return Wait(0.5f);
            }

            // Mergulho.
            yield return Reset(new Vector3(0f, 0.05f, -60f));
            yield return RunUp();
            input.Held.JumpHeld = true;
            yield return Press(v => input.Held.JumpPressed = v);
            yield return Wait(0.06f); Frame("1-mergulho", 0, Vector3.right);
            yield return Wait(0.14f); Frame("1-mergulho", 1, Vector3.right);
            yield return Wait(0.16f); Frame("1-mergulho", 2, Vector3.right);

            // Cambalhota no ar.
            yield return Reset(new Vector3(0f, 0.05f, -30f));
            yield return RunUp();
            input.Held.Move = Vector2.zero;
            yield return Wait(0.3f);
            input.Held.Move = Vector2.up;
            yield return Press(v => input.Held.JumpPressed = v); // mergulho; no ar, pular de novo = cambalhota
            yield return Wait(0.2f);
            yield return Press(v => input.Held.JumpPressed = v);
            yield return Wait(0.08f); Frame("2-cambalhota", 0, Vector3.right);
            yield return Wait(0.12f); Frame("2-cambalhota", 1, Vector3.right);
            yield return Wait(0.12f); Frame("2-cambalhota", 2, Vector3.right);

            // Escorregão contra uma caixa.
            yield return Reset(new Vector3(0f, 0.05f, 0f));
            game.Mechanics.Spawn("crate", TestKit.At(game, new Vector3(0f, 0f, 7.5f)));
            yield return RunUp();
            yield return Press(v => input.Held.ActionPressed = v);
            yield return Wait(0.1f); Frame("3-escorregao", 0, Vector3.right + Vector3.forward * 0.3f, 6f);
            yield return Wait(0.2f); Frame("3-escorregao", 1, Vector3.right + Vector3.forward * 0.3f, 6f);
            yield return Wait(0.25f); Frame("3-escorregao", 2, Vector3.right + Vector3.forward * 0.3f, 6f);

            // Pulo de parede: corre, pula alto para a parede e aperta pular de novo encostado.
            yield return Reset(new Vector3(0f, 0.05f, 24f));
            wall.transform.position = new Vector3(0f, 3f, 29.5f);
            wall.SetActive(true);
            var walled = false;
            using (game.Events.Subscribe<ActionMove>(m => { if (m.Kind == "walljump") walled = true; }))
            {
                input.Held.Move = Vector2.up;
                yield return Press(v => input.Held.Run = v);
                yield return Wait(0.45f);
                input.Held.JumpHeld = true;
                yield return Press(v => input.Held.JumpPressed = v);
                var until = Time.time + 1.2f;
                while (!walled && Time.time < until) { yield return Press(v => input.Held.JumpPressed = v); yield return Wait(0.04f); }
            }
            Assert.IsTrue(walled, $"pulo de parede na foto: p={motor.Body.position} run={motor.RunOn} folego={motor.Stamina:F2} cansado={motor.Exhausted} chao={motor.Grounded}");
            var wallSide = Vector3.right + Vector3.back * 0.6f;
            yield return Wait(0.02f); Frame("4-parede", 0, wallSide, 6f);
            yield return Wait(0.12f); Frame("4-parede", 1, wallSide, 6f);
            yield return Wait(0.2f); Frame("4-parede", 2, wallSide, 6f);
            wall.SetActive(false);

            // Barrigada (pulo, pulo e ação).
            yield return Reset(new Vector3(0f, 0.05f, 60f));
            motor.Abilities.Grant(Ability.DoubleJump);
            input.Held.JumpHeld = true;
            yield return Press(v => input.Held.JumpPressed = v);
            yield return Wait(0.3f);
            yield return Press(v => input.Held.JumpPressed = v);
            yield return Wait(0.25f);
            yield return Press(v => input.Held.ActionPressed = v);
            yield return Wait(0.05f); Frame("5-barrigada", 0, Vector3.right);
            yield return Wait(0.12f); Frame("5-barrigada", 1, Vector3.right);
            for (var i = 0; i < 60 && !motor.Grounded; i++) yield return null;
            yield return null; Frame("5-barrigada", 2, Vector3.right);

            // Dancinhas: de frente, com o Bipe junto.
            for (var d = 1; d <= 4; d++)
            {
                yield return Reset(new Vector3(20f * d, 0.05f, 90f));
                yield return Wait(0.6f); // o Bipe chega perto
                yield return Press(v => input.Held.Dance = v ? d : 0);
                // Quadros em pontos diferentes da batida (0,4 s): fora de fase, para mostrar o movimento.
                var front = Vector3.back + Vector3.right * 0.4f;
                yield return Wait(0.4f); Frame($"{5 + d}-danca{d}", 0, front, 4f);
                yield return Wait(0.2f); Frame($"{5 + d}-danca{d}", 1, front, 4f);
                yield return Wait(0.5f); Frame($"{5 + d}-danca{d}", 2, front, 4f);
                Assert.IsTrue(motor.Dancing);
            }

            Object.Destroy(wall);
            Object.Destroy(camGo);
            Object.Destroy(lightGo);
            Object.Destroy(floor);
            Object.Destroy(fake.Body.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            _ = bipe;
        }

        private static void Capture(Camera camera, string path)
        {
            var target = new RenderTexture(Width, Height, 24);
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
                        var c = pixels[y * Width + x];
                        row[x * 3] = c.r; row[x * 3 + 1] = c.g; row[x * 3 + 2] = c.b;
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
