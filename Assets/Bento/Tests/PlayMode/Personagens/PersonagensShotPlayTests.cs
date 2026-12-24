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
    /// <summary>Temporário (cartão 68): fotografa cada personagem em poses para a folha de antes e depois.</summary>
    public class PersonagensShotPlayTests
    {
        private const int Size = 420;
        private static readonly string[] Species =
            { "fox", "bunny", "bird", "frog", "squirrel", "hedgehog", "bat", "mole", "duck", "turtle", "goat", "penguin" };
        private static readonly string[] Villains = { "deer", "hooded", "alien", "rival" };

        private string _dir;
        private Camera _cam;
        private GameContext _game;

        [UnityTest]
        public IEnumerator Personagens_fotos()
        {
            _dir = System.Environment.GetEnvironmentVariable("BENTO_PSHOT");
            if (string.IsNullOrEmpty(_dir)) { Assert.Pass("só com BENTO_PSHOT"); yield break; }
            Directory.CreateDirectory(_dir);
            _game = TestKit.Game(out var player, out _, new Vector3(0f, 0f, -30f));
            LookSetup.Apply(_game, LevelTheme.For("forest"), _game.LevelRoot);
            var floor = TestKit.Floor(200f);
            floor.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.55f, 0.8f, 0.4f));
            _cam = new GameObject("ShotCam").AddComponent<Camera>();
            _cam.fieldOfView = 35f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.62f, 0.8f, 0.95f);

            // Robô do jogador
            {
                var root = new GameObject("Avatar").transform;
                var avatar = PlayerAvatar.Create(root);
                yield return Settle(0.6f);
                Shoot("robo-1", root.position, 1.3f, 2.6f);
                yield return Move(root, 3f, 0.7f, at => Shoot("robo-2", at, 1.3f, 2.6f, 60f));
                avatar.OnJump();
                for (var t = 0f; t < 0.25f; t += Time.deltaTime) { root.position += Vector3.up * 4f * Time.deltaTime; yield return null; }
                Shoot("robo-3", root.position, 1.3f, 2.6f);
                avatar.OnLand();
                root.position = Vector3.zero;
                yield return Settle(0.5f);
                yield return Move(root, 6.5f, 0.7f, at => Shoot("robo-4", at, 1.3f, 2.6f, 60f));
                yield return Settle(0.3f);
                for (var t = 0f; t < 0.5f; t += Time.deltaTime) { avatar.SetDance(4, t); yield return null; }
                Shoot("robo-5", root.position, 1.3f, 2.6f);
                avatar.SetDance(0, 0f);
                var roster = CharacterRoster.Builtin();
                avatar.SetCharacter(roster[roster.Length - 1]);
                yield return Settle(0.4f);
                Shoot("robo-6", root.position, 1.3f, 2.6f);
                Object.Destroy(root.gameObject);
            }
            // Bipe
            {
                player.Body.position = Vector3.zero;
                var bipe = Bipe.Attach(_game, null);
                yield return Settle(0.8f);
                var at = bipe.transform.position;
                Shoot("bipe-1", at, 0.9f, 1.6f);
                _game.Events.Publish(new MissionProgressed { Done = 1, Count = 3 });
                yield return Settle(0.2f);
                Shoot("bipe-2", bipe.transform.position, 0.9f, 1.6f);
                _game.Events.Publish(new MissionStepStarted { Icon = "nut", Count = 3 });
                yield return Settle(0.3f);
                Shoot("bipe-3", bipe.transform.position + Vector3.up * 0.4f, 1.3f, 2.2f);
                Object.Destroy(bipe.gameObject);
                player.Body.position = new Vector3(0f, 0f, -30f);
            }
            // Bichos
            foreach (var s in Species)
            {
                var root = new GameObject(s).transform;
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root, false);
                var look = CreatureLook.Build(visual, s, new Color(0.9f, 0.5f, 0.2f));
                yield return Settle(0.5f);
                Shoot(s + "-1", root.position, 0.9f, 1.6f, -30f);
                yield return Move(root, 2f, 0.6f, at => Shoot(s + "-2", at, 0.9f, 1.6f, 60f));
                look.SetScared(true);
                yield return Move(root, 3.2f, 0.5f, at => Shoot(s + "-3", at, 0.9f, 1.6f, 40f));
                look.SetScared(false);
                look.SetHappy(true);
                yield return Settle(0.18f);
                Shoot(s + "-4", root.position, 0.9f, 1.6f, -30f);
                look.SetHappy(false);
                look.SetTrapped(true);
                root.position = Vector3.up * 0.9f;
                yield return Settle(0.5f);
                Shoot(s + "-5", root.position, 1.2f, 1.8f, -30f);
                Object.Destroy(root.gameObject);
            }
            // Vilões antigos
            foreach (var v in Villains)
            {
                var root = new GameObject(v).transform;
                var look = VillainLook.Build(root, v);
                yield return Settle(0.4f);
                Shoot(v + "-1", root.position, 2.2f, 3.4f, -30f);
                yield return Move(root, 3f, 0.6f, at => Shoot(v + "-2", at, 2.2f, 3.4f, 60f));
                look.Warn();
                yield return Settle(0.47f);
                Shoot(v + "-4", root.position, 2.2f, 3.4f, -60f);
                yield return Settle(0.6f);
                look.SetEyesClosed(true);
                yield return Settle(0.5f);
                Shoot(v + "-3", root.position, 2.2f, 3.4f, -30f);
                Object.Destroy(root.gameObject);
            }

            Object.Destroy(_cam.gameObject);
            Object.Destroy(floor);
            Object.Destroy(_game.LevelRoot.gameObject);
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

        // Câmera olhando o ponto at + altura, de um ângulo (yaw em graus a partir da frente).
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
