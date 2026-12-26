using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>O jogo inteiro liga, abre o parquinho e roda alguns segundos sem erro.</summary>
    public class AppSmokePlayTests
    {
        [UnityTest]
        public IEnumerator Jogo_liga_e_abre_o_parquinho()
        {
            // BENTO_STORY (com BENTO_LEVEL) fotografa uma fase de outra historinha; sem ele vale a nave do Bipe.
            var story = System.Environment.GetEnvironmentVariable("BENTO_STORY");
            var app = string.IsNullOrEmpty(story)
                ? GameApp.Create(new MemorySaveStore())
                : GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
            yield return null;
            Assert.IsTrue(app.Title.Visible, "o jogo começa no título");
            var shotPath = System.Environment.GetEnvironmentVariable("BENTO_SHOT");
            if (!string.IsNullOrEmpty(shotPath)) { yield return new WaitForSeconds(0.5f); Capture(app.Game.Camera.Camera, shotPath + ".title.ppm"); }
            app.Play(0, ViewMode.Screen);
            Assert.IsTrue(app.Map.Visible, "depois do título vem o mapa");
            if (!string.IsNullOrEmpty(shotPath)) { yield return new WaitForSeconds(0.3f); Capture(app.Game.Camera.Camera, shotPath + ".map.ppm"); }
            if (!string.IsNullOrEmpty(shotPath))
            {
                // Guarda-roupa aberto pelo mapa, antes de qualquer fase (era aí que tudo saía preto no aparelho).
                app.Map.WardrobeButton.onClick.Invoke();
                yield return null; yield return null;
                Capture(app.Game.Camera.Camera, shotPath + ".wardrobe0.ppm");
                app.WardrobeScreen.BackButton.onClick.Invoke();
                yield return null;
            }
            // BENTO_LEVEL serve só para fotografar outro nível; o teste em si vale para a floresta.
            var level = System.Environment.GetEnvironmentVariable("BENTO_LEVEL") ?? "floresta-1";
            app.Enter(level);
            app.Story.Advance(999f); app.Opening.Advance(999f); // a abertura só passa na primeira vez; aqui não interessa
            Assert.AreEqual(level, app.CurrentLevel);
            var completed = 0;
            app.Game.Events.Subscribe<LevelCompleted>(_ => completed++);
            yield return new WaitForSeconds(2f);

            var game = app.Game;
            Assert.IsNotNull(game.Player, "sem personagem");
            Assert.IsNotNull(game.Camera, "sem câmera");
            Assert.IsNotNull(game.LevelRoot, "sem nível");
            Assert.IsTrue(game.Player.Grounded, "a criança deveria estar no chão");
            Assert.Greater(game.Player.Body.position.y, -0.5f, "a criança caiu do nível");
            Assert.AreEqual(0, completed);

            // Entregar o que a missão pede termina o nível.
            var shot = System.Environment.GetEnvironmentVariable("BENTO_SHOT");
            if (!string.IsNullOrEmpty(shot))
            {
                game.Events.Publish(new Collected { Kind = "nut", Amount = 2 });
                game.Player.Abilities.AddBuff(Stat.Speed, 1.5f, 10f);
                game.Events.Publish(new BuffStarted { Stat = Stat.Speed, Seconds = 10f });
                yield return new WaitForSeconds(0.5f);
                Capture(game.Camera.Camera, shot);
                if (System.Environment.GetEnvironmentVariable("BENTO_VIEW") == "goggles")
                {
                    // Como o óculos vê a fase: de frente, para cima e para baixo.
                    var director = app.GetComponentInChildren<CameraDirector>();
                    director.Switch(ViewMode.Goggles);
                    yield return new WaitForSeconds(0.5f);
                    var pitches = new[] { 0f, -35f, 45f, 70f, 88f };
                    for (var i = 0; i < pitches.Length; i++)
                    {
                        game.Camera.Camera.transform.localRotation = Quaternion.Euler(pitches[i], 0f, 0f);
                        Capture(game.Camera.Camera, shot + ".fp" + i + ".ppm", 1, false);
                    }
                    director.Switch(ViewMode.Screen);
                    yield return null;
                }
                {
                    // Olha para o alvo do guia, para conferir a seta em cima dele e a setinha nos pés.
                    var guide = Object.FindFirstObjectByType<GoalGuide>();
                    var eye = game.Camera.Camera.transform;
                    var keepPos = eye.position; var keepRot = eye.rotation;
                    if (guide != null && guide.Target != null)
                    {
                        var at = guide.Target.transform.position;
                        var mid = (at + game.Player.Center) * 0.5f;
                        var span = Mathf.Max(6f, (at - game.Player.Center).magnitude);
                        Debug.Log($"GUIDE alvo={guide.Target.name} objetivo={guide.ActiveGoal} distancia={(at - game.Player.Center).magnitude:0.0}");
                        eye.position = mid + new Vector3(0f, span * 0.9f, -span * 0.9f);
                        eye.rotation = Quaternion.LookRotation(mid - eye.position);
                        Capture(game.Camera.Camera, shot + ".top.ppm");
                    }
                    else Debug.Log("GUIDE sem alvo");
                    // Vistas largas do nível, sem as telas por cima, para conferir chão, sombras e cenário.
                    var ground = game.LevelRoot.Find("Tops").GetComponent<Renderer>().bounds;
                    var views = new[]
                    {
                        (new Vector3(0f, 34f, -30f), Vector3.zero),
                        (new Vector3(-18f, 14f, 6f), new Vector3(-6f, 0f, 14f)),
                        (new Vector3(-22f, 12f, -4f), new Vector3(-8f, 2f, 0f)),
                        (new Vector3(4f, 16f, -20f), new Vector3(8f, 2f, -8f)),
                        (new Vector3(-24f, 7f, 14f), new Vector3(-14f, 1f, 6f)),
                    };
                    for (var i = 0; i < views.Length; i++)
                    {
                        eye.position = ground.center + views[i].Item1;
                        eye.rotation = Quaternion.LookRotation(ground.center + views[i].Item2 - eye.position);
                        Capture(game.Camera.Camera, shot + ".wide" + i + ".ppm", 2, false);
                    }
                    eye.SetPositionAndRotation(keepPos, keepRot);
                }
                // Foto de perfil do boneco andando, para conferir pernas e braços.
                var walker = new GameObject("Walker");
                walker.transform.position = game.Player.Center + new Vector3(0f, 30f, 0f);
                PlayerAvatar.Create(walker.transform);
                var lens = game.Camera.Camera.transform;
                for (var i = 0; i < 3; i++)
                {
                    for (var t = 0f; t < 0.17f; t += Time.deltaTime)
                    {
                        walker.transform.position += Vector3.right * 4f * Time.deltaTime;
                        walker.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                        yield return null;
                    }
                    var keepPos = lens.position; var keepRot = lens.rotation;
                    lens.position = walker.transform.position + new Vector3(0f, 0.6f, -2.4f);
                    lens.rotation = Quaternion.identity;
                    Capture(game.Camera.Camera, shot + ".walk" + i + ".ppm");
                    lens.SetPositionAndRotation(keepPos, keepRot);
                }
                Object.Destroy(walker);
                // Os quatro bichos lado a lado, de frente, para conferir se dá para reconhecer cada um.
                var zoo = new GameObject("Zoo");
                zoo.transform.position = game.Player.Center + new Vector3(0f, 60f, 0f);
                var species = new[] { "squirrel", "hedgehog", "bat", "mole", "duck", "turtle", "goat", "penguin" };
                var tones = new Color[8];
                for (var i = 0; i < species.Length; i++)
                {
                    var spot = new GameObject(species[i]).transform;
                    spot.SetParent(zoo.transform, false);
                    spot.localPosition = new Vector3((i % 4 - 1.5f) * 1.1f, i < 4 ? 1.1f : -0.3f, 0f);
                    spot.localRotation = Quaternion.Euler(0f, 150f, 0f);
                    Bento.Mechanics.CreatureLook.Build(spot, species[i], tones[i]);
                }
                yield return new WaitForSeconds(0.3f);
                {
                    var keepPos = lens.position; var keepRot = lens.rotation;
                    lens.position = zoo.transform.position + new Vector3(0f, 0.5f, -3.4f);
                    lens.rotation = Quaternion.identity;
                    Capture(game.Camera.Camera, shot + ".zoo.ppm");
                    lens.SetPositionAndRotation(keepPos, keepRot);
                }
                Object.Destroy(zoo);

                // Álbum (com dois bichos já capturados) e as cenas de abertura e final.
                game.Inventory.Add("album:fox", 2);
                game.Inventory.Add("album:duck", 1);
                game.Inventory.Add("villain:alien", 1);
                app.Map.AlbumButton.onClick.Invoke();
                yield return null;
                Capture(game.Camera.Camera, shot + ".album.ppm");
                app.Album.Hide();
                // Guarda-roupa com três itens achados e um vestido.
                var first = Bento.Core.CosmeticCatalog.All;
                for (var i = 0; i < first.Count; i += 5) app.Wardrobe.Unlock(first[i].Id);
                app.Wardrobe.Wear(first[0].Id);
                app.Map.WardrobeButton.onClick.Invoke();
                yield return null; yield return null;
                Capture(game.Camera.Camera, shot + ".wardrobe.ppm");
                app.WardrobeScreen.BackButton.onClick.Invoke();
                // As cenas da historinha fotografada (a nave do Bipe sem BENTO_STORY).
                var info = StoryCatalog.Find(string.IsNullOrEmpty(story) ? StoryCatalog.Default : story);
                app.Story.PlayIntro(info?.Intro, () => { });
                app.Story.Advance(3f); yield return null;
                Capture(game.Camera.Camera, shot + ".intro1.ppm");
                app.Story.Advance(4f); yield return null;
                Capture(game.Camera.Camera, shot + ".intro2.ppm");
                app.Story.Advance(99f); yield return null;
                app.Story.PlayEnding(info?.Ending, () => { });
                app.Story.Advance(5f); yield return null;
                Capture(game.Camera.Camera, shot + ".ending.ppm");
                app.Story.Advance(99f); yield return null;
            }

            // Entrega, na ordem, o que cada passo de cada missão pede: vale para qualquer fase.
            var def = LevelLoader.Load(string.IsNullOrEmpty(story) ? StoryCatalog.Default : story, level);
            foreach (var mission in def.missions)
            foreach (var step in mission.steps)
            {
                var parts = step.goal.Split(':');
                var n = Mathf.Max(1, step.count);
                for (var k = 0; k < n; k++)
                    switch (parts[0])
                    {
                        case "collect": game.Events.Publish(new Collected { Kind = parts[1], Amount = 1 }); break;
                        case "checkpoint": game.Events.Publish(new CheckpointReached { Id = mission.id + k }); break;
                        case "deliver": game.Events.Publish(new CreatureDelivered { Species = parts[1] == "*" ? "fox" : parts[1] }); break;
                        case "bubble": game.Events.Publish(new CreatureBubbled { Species = parts[1] }); break;
                        case "zone": game.Events.Publish(new ZoneEntered { Zone = parts[1] }); break;
                        case "signal": game.Events.Publish(new Signal { Name = parts[1] }); break;
                        case "ability": game.Events.Publish(new AbilityGranted { Ability = parts[1] }); break;
                        default:
                            // Desafios do cartão 123 (race, escape, chase, defend): a peça publica que venceu.
                            if (ChallengeKinds.Is(step.goal)) game.Events.Publish(new ChallengeWon { Kind = parts[0], Id = parts[1] });
                            break;
                    }
            }
            yield return null;
            Assert.AreEqual(1, completed);

            Object.Destroy(app.gameObject);
            yield return null;
        }

        private static void Capture(Camera camera, string path, int scale = 1, bool screens = true)
        {
            int width = Screen.width * scale, height = Screen.height * scale;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            // As telas por cima do jogo não passam pela câmera; para a foto, passam.
            var moved = new System.Collections.Generic.List<Canvas>();
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!screens || !canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.4f + 0.0005f * (200 - canvas.sortingOrder);
                moved.Add(canvas);
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            foreach (var canvas in moved) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            camera.targetTexture = null;
            RenderTexture.active = null;

            var pixels = image.GetPixels32();
            using var file = new FileStream(path, FileMode.Create);
            var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{width} {height}\n255\n");
            file.Write(header, 0, header.Length);
            var row = new byte[width * 3];
            for (var y = height - 1; y >= 0; y--)
            {
                for (var x = 0; x < width; x++)
                {
                    var p = pixels[y * width + x];
                    row[x * 3] = p.r; row[x * 3 + 1] = p.g; row[x * 3 + 2] = p.b;
                }
                file.Write(row, 0, row.Length);
            }
            Object.Destroy(image);
            target.Release();
        }
    }
}
