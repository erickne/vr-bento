using System.Collections;
using System.IO;
using Bento.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Folha de fotos do robô (cartão 80): cada jeito do corpo visto da câmera do jogo e de perto, e a conta de
    /// peças e triângulos. Só roda com BENTO_ROBO_SHOTS=pasta de saída; BENTO_ROBO_TAG dá o sufixo dos arquivos.
    /// </summary>
    public class RoboFotosPlayTests
    {
        private const int Width = 560, Height = 420;   // px de cada foto
        private const int Samples = 4;

        private GameObject _world;
        private Transform _body;
        private PlayerAvatar _avatar;
        private Camera _camera;
        private string _dir, _tag;

        [UnityTest]
        public IEnumerator Robo_folha_de_fotos()
        {
            _dir = System.Environment.GetEnvironmentVariable("BENTO_ROBO_SHOTS");
            if (string.IsNullOrEmpty(_dir)) yield break;
            _tag = System.Environment.GetEnvironmentVariable("BENTO_ROBO_TAG") ?? "x";
            Directory.CreateDirectory(_dir);
            Build();
            yield return null;
            File.WriteAllText(Path.Combine(_dir, $"custo-{_tag}.txt"), RoboCusto.Measure(_avatar.gameObject));

            yield return Idle("01-parado", 1.3f);
            yield return Walk("02-andando", 3f, 1.1f);
            yield return Walk("03-correndo", 6.5f, 1.0f);
            yield return Air("04-pulo", 4f, 0.18f, false);
            yield return Air("05-pulo-duplo", 4f, 0.12f, true);
            yield return Air("06-caindo", -5f, 0.4f, false);
            yield return Land("07-pouso");
            foreach (var m in new[] { "dive", "slide", "roll", "dash", "pound" }) yield return Move("08-" + m, m);
            yield return Spin("09-cambalhota", false);
            yield return Spin("10-parede", true);
            for (var d = 1; d <= 4; d++) yield return Dance("11-danca" + d, d);
            yield return Stairs("12-escada");
            yield return Extra("13-pendurado", "hang");
            yield return Extra("14-subindo", "climb");
            yield return Extra("15-carregando", "carry");
            yield return Extra("16-levou", "hit");
            yield return Extra("17-bolha", "shoot");
            Object.Destroy(_world);
        }

        private void Build()
        {
            _world = new GameObject("RoboFotos");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_world.transform, false);
            floor.transform.localScale = new Vector3(60f, 1f, 60f);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.55f, 0.75f, 0.45f));
            // Escada de três degraus de 15 cm, longe do resto.
            for (var i = 0; i < 4; i++)
            {
                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.transform.SetParent(_world.transform, false);
                step.transform.localScale = new Vector3(2f, 0.15f * (i + 1), 0.35f);
                step.transform.position = new Vector3(20f, 0.075f * (i + 1), 0.35f * i + 0.175f);
                step.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.8f, 0.7f, 0.55f));
            }
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(_world.transform, false);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);
            _camera = new GameObject("FotoCam").AddComponent<Camera>();
            _camera.transform.SetParent(_world.transform, false);
            _camera.fieldOfView = 50f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.62f, 0.8f, 0.95f);
            _camera.enabled = false;
            _body = new GameObject("Body").transform;
            _body.SetParent(_world.transform, false);
            _avatar = PlayerAvatar.Create(_body);
        }

        private string _state;

        private void Reset(Vector3 at)
        {
            _avatar.SetDance(0, 0f);
            _avatar.SetMove("");
            RoboExtras.Clear(_avatar);
            _state = null;
            _avatar.OnLand();
            _body.SetPositionAndRotation(at, Quaternion.identity);
        }

        private IEnumerator Wait(float seconds, Vector3 velocity)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                _body.position += velocity * Time.deltaTime;
                RoboExtras.Hold(_avatar, _state, _body);
                yield return null;
            }
        }

        private IEnumerator Idle(string name, float seconds)
        {
            Reset(Vector3.zero);
            yield return Wait(seconds, Vector3.zero);
            Shoot(name);
        }

        private IEnumerator Walk(string name, float speed, float seconds)
        {
            Reset(new Vector3(-10f, 0f, -10f));
            yield return Wait(seconds, Vector3.forward * speed);
            Shoot(name);
        }

        private IEnumerator Air(string name, float vy, float seconds, bool twice)
        {
            Reset(new Vector3(0f, 1.2f, 0f));
            yield return null;
            _avatar.OnJump();
            if (twice) { yield return Wait(0.1f, new Vector3(0f, vy, 1f)); _avatar.OnJump(); _avatar.Spin(); }
            yield return Wait(seconds, new Vector3(0f, vy, 1f));
            Shoot(name);
        }

        private IEnumerator Land(string name)
        {
            Reset(new Vector3(0f, 1.5f, 0f));
            _avatar.OnJump();
            yield return Wait(0.3f, new Vector3(0f, -5f, 0f));
            _body.position = Vector3.zero;
            _avatar.OnLand();
            yield return Wait(0.07f, Vector3.zero);
            Shoot(name);
        }

        private IEnumerator Move(string name, string move)
        {
            Reset(Vector3.zero);
            yield return null;
            _avatar.SetMove(move);
            var speed = move == "pound" ? Vector3.down * 0.01f : Vector3.forward * 5f;
            yield return Wait(move == "roll" ? 0.12f : 0.3f, speed);
            Shoot(name);
        }

        private IEnumerator Spin(string name, bool twist)
        {
            Reset(new Vector3(0f, 1f, 0f));
            _avatar.OnJump();
            yield return null;
            if (twist) _avatar.Twist(); else _avatar.Spin();
            yield return Wait(twist ? 0.12f : 0.15f, new Vector3(0f, 2f, 2f));
            Shoot(name);
        }

        private IEnumerator Dance(string name, int index)
        {
            Reset(Vector3.zero);
            _body.rotation = Quaternion.Euler(0f, 180f, 0f);
            var t = 0f;
            for (; t < 1.1f; t += Time.deltaTime) { _avatar.SetDance(index, t); yield return null; }
            Shoot(name);
        }

        private IEnumerator Stairs(string name)
        {
            Reset(new Vector3(20f, 0f, -1.2f));
            for (var t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                var p = _body.position + Vector3.forward * (1.6f * Time.deltaTime);
                p.y = Mathf.Clamp(Mathf.Floor(p.z / 0.35f + 1f) * 0.15f, 0f, 0.6f);
                _body.position = p;
                yield return null;
            }
            Shoot(name);
        }

        private IEnumerator Extra(string name, string state)
        {
            Reset(state == "hang" || state == "climb" ? new Vector3(0f, 1.2f, 0f) : Vector3.zero);
            yield return null;
            _state = state;
            RoboExtras.Set(_avatar, state, _body);
            yield return Wait(state == "hit" ? 0.12f : state == "shoot" ? 0.15f : 0.7f, state == "hang" ? Vector3.forward * 2f : state == "climb" ? Vector3.up * 0.5f : Vector3.zero);
            Shoot(name);
        }

        private void Shoot(string name)
        {
            var p = _body.position + Vector3.up * 0.6f;
            var fwd = _body.forward;
            var side = _body.right;
            Snap(p - fwd * 4.2f - side * 1.4f + Vector3.up * 1.6f, p, $"{name}-a-{_tag}");
            Snap(p + fwd * 1.7f + side * 1.3f + Vector3.up * 0.2f, p, $"{name}-b-{_tag}");
            Snap(p + side * 2.3f + Vector3.up * 0.1f, p, $"{name}-c-{_tag}");
        }

        private void Snap(Vector3 eye, Vector3 at, string file)
        {
            var t = _camera.transform;
            t.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = Samples };
            _camera.targetTexture = target;
            _camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            _camera.targetTexture = null;
            RenderTexture.active = null;
            var pixels = image.GetPixels32();
            using (var f = new FileStream(Path.Combine(_dir, file + ".ppm"), FileMode.Create))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{Width} {Height}\n255\n");
                f.Write(header, 0, header.Length);
                var row = new byte[Width * 3];
                for (var y = Height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < Width; x++) { var c = pixels[y * Width + x]; row[x * 3] = c.r; row[x * 3 + 1] = c.g; row[x * 3 + 2] = c.b; }
                    f.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
        }
    }
}
