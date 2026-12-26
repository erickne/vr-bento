using System.Collections;
using System.Collections.Generic;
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
    /// Fotos de antes e depois dos efeitos (cartão 97) e a medida da cena cheia de efeitos. Só roda com
    /// BENTO_EFEITOS=pasta (precisa de placa de vídeo, sem -nographics); BENTO_EFEITOS_TAG nomeia a rodada.
    /// A câmera sai do lugar do efeito e do começo da fase: a rodada de depois fotografa do mesmo ponto.
    /// </summary>
    public class EfeitosFotoPlayTests
    {
        private const int Width = 800, Height = 600;   // px de cada foto (duas lado a lado = 1600)
        private const int Samples = 4;
        private const int TimedFrames = 20;
        private const string Story = "nave-do-bipe";

        private static string Dir => System.Environment.GetEnvironmentVariable("BENTO_EFEITOS");
        private static string Tag => System.Environment.GetEnvironmentVariable("BENTO_EFEITOS_TAG") ?? "x";
        // BENTO_EFEITOS_ONLY=mao,neve: só essas partes (rodada curta para acertar um efeito).
        private static bool Want(string part)
        {
            var only = System.Environment.GetEnvironmentVariable("BENTO_EFEITOS_ONLY");
            return string.IsNullOrEmpty(only) || only.Contains(part);
        }

        [UnityTest]
        public IEnumerator Efeitos_fotos()
        {
            if (string.IsNullOrEmpty(Dir)) yield break;
            Directory.CreateDirectory(Dir);
            GameApp app = null;

            // Fumaça da casinha (floresta-1): o emissor "Smoke" mais perto do começo.
            if (Want("casa")) {
            yield return Open("floresta-1", a => app = a);
            var smoke = Nearest<ParticleSystem>(app, p => p.name == "Smoke");
            if (smoke != null) yield return Look(app, smoke.transform.position + Vector3.up * 0.8f, 3.2f, 0.6f, "chamine", 5f);
            else Debug.Log("EFEITOS sem fumaça de casinha em floresta-1");
            // Poeira de pouso, poof de captura e comemoração, perto da criança.
            var feet = app.Game.Player.Body.position;
            app.Game.Player.Frozen = true;
            app.Game.Events.Publish(new PlayerLanded { FallSpeed = 9f, Position = feet });
            yield return new WaitForSeconds(0.12f);
            Near(app, feet + Vector3.up * 0.3f, 2.6f, 0.7f, "pouso");
            yield return new WaitForSeconds(1f);
            app.Game.Events.Publish(new CreatureBubbled { Creature = null });
            app.Game.Events.Publish(new VillainCaptured { Look = "crow", Position = feet + Vector3.forward * 0.5f });
            yield return new WaitForSeconds(0.08f);
            Near(app, app.Game.Player.Center, 3.2f, 0.8f, "captura-clarao");
            yield return new WaitForSeconds(0.17f);
            Near(app, app.Game.Player.Center, 3.2f, 0.8f, "captura");
            yield return new WaitForSeconds(1.5f);
            app.Game.Events.Publish(new MissionCompleted { Mission = "foto" });
            yield return new WaitForSeconds(0.35f);
            Near(app, app.Game.Player.Center, 4f, 1.2f, "festa");
            Close(app);
            yield return null;

            }
            // Fogueira de noite (floresta-4).
            if (Want("fogo")) {
            yield return Open("floresta-4", a => app = a);
            var fire = Nearest<Campfire>(app, _ => true);
            if (fire != null) yield return Look(app, fire.transform.position + Vector3.up * 0.8f, 3.4f, 1f, "fogueira");
            Close(app);
            yield return null;

            // Tochas na caverna (caverna-4).
            yield return Open("caverna-4", a => app = a);
            var torch = Nearest<Torch>(app, _ => true);
            if (torch != null) yield return Look(app, torch.transform.position, 3f, 0.2f, "tocha");
            else Debug.Log("EFEITOS sem tocha em caverna-4");
            // Tocha de perto, de frente para a parede (a foto antiga não pegava nenhuma).
            var flame = torch != null ? torch.GetComponentInChildren<FlameDance>() : null;
            if (flame != null)
            {
                var f = flame.transform.position;
                var torchEye = f + torch.transform.forward * 2.4f + Vector3.up * 0.2f + torch.transform.right * 0.6f;
                app.Game.Player.Teleport(torchEye + torch.transform.forward * 2f, 0f);
                yield return new WaitForSeconds(2.5f);
                Shoot(app.Game.Camera.Camera, (torchEye, f + Vector3.up * 0.3f), "tocha-perto");
            }
            Shoot(app.Game.Camera.Camera, null, "caverna4-jogo");
            }
            Close(app);
            yield return null;

            // Gêiser e vulcão (vulcao-1): o gêiser fotografado no meio do jato.
            if (Want("vulcao") || Want("mao")) {
            yield return Open("vulcao-1", a => app = a);
            Shoot(app.Game.Camera.Camera, null, "vulcao-jogo");
            var geyser = Want("vulcao") ? Nearest<Geyser>(app, _ => true) : null;
            if (geyser != null)
            {
                var geyserAt = geyser.transform.position + Vector3.up * 2.5f;
                var geyserEye = Eye(app, app.Game.Player.Body.position, geyserAt, 7f, 0.5f);
                var back = geyserEye - geyserAt; back.y = 0f;
                app.Game.Player.Teleport(geyserEye + back.normalized * 2.5f + Vector3.up * 0.3f, 0f);
                yield return new WaitForSeconds(1f);
                for (var t = 0f; t < 8f && geyser.Erupting; t += Time.deltaTime) yield return null;
                for (var t = 0f; t < 8f && !geyser.Erupting; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.35f);
                Shoot(app.Game.Camera.Camera, (geyserEye, geyserAt), "geiser");
            }
            var lava = Want("vulcao") ? Nearest<Lava>(app, _ => true) : null;
            if (lava != null) yield return Look(app, lava.transform.position + Vector3.up * 0.5f, 5f, 2f, "lava");
            // Mão de fumaça (cena do montanha-5) em três poses: esticando aberta, agarrando, se desfazendo.
            var cam = app.Game.Camera.Camera.transform;
            var flat = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            var wrist = cam.position + flat * 9f + Vector3.down * 0.5f;
            var prey = new GameObject("Alvo").transform;
            prey.position = cam.position + flat * 6f + Vector3.up * 1.5f + Vector3.Cross(Vector3.up, flat) * 1.5f;
            var hand = SmokeHand.Create(null, wrist, 4f);
            hand.transform.rotation = Quaternion.LookRotation(-flat);
            // Palma virada para a câmera, como na cena (a nave é quem está do lado de cá).
            var eye = cam.position + Vector3.up * 0.5f;
            var at = wrist + Vector3.up * 3.8f;
            yield return new WaitForSeconds(1.3f);
            Shoot(app.Game.Camera.Camera, (eye, at), "mao-aberta");
            hand.Grab();
            yield return new WaitForSeconds(0.7f);
            Shoot(app.Game.Camera.Camera, (eye, at), "mao-fechada");
            hand.Dissolve(1.5f);
            yield return new WaitForSeconds(0.8f);
            Shoot(app.Game.Camera.Camera, (eye, at), "mao-desfazendo");
            if (hand != null) Object.Destroy(hand.gameObject);
            Object.Destroy(prey.gameObject);
            Close(app);
            yield return null;

            }
            // Neve (gelo-1), na vista do jogo.
            if (Want("neve")) {
            yield return Open("gelo-1", a => app = a);
            yield return new WaitForSeconds(2f);
            Shoot(app.Game.Camera.Camera, null, "neve-jogo");
            // Neve de perto: olhando para a frente na altura do rosto, com os flocos passando na frente.
            var face = app.Game.Player.Center + Vector3.up * 0.6f;
            var ahead = Vector3.ProjectOnPlane(app.Game.Camera.Camera.transform.forward, Vector3.up).normalized;
            Shoot(app.Game.Camera.Camera, (face - ahead * 1.5f, face + ahead * 6f + Vector3.up * 1.2f), "neve-perto");
            Close(app);
            yield return null;
            }
            // Chuva (pantano-1), na vista do jogo.
            if (Want("chuva")) {
            yield return Open("pantano-1", a => app = a);
            yield return new WaitForSeconds(2f);
            Shoot(app.Game.Camera.Camera, null, "chuva-jogo");
            Close(app);
            yield return null;
            }
            // Noite (floresta-4 e floresta-7): começo da fase e perto do primeiro vilão, na vista do jogo.
            if (Want("noite"))
                foreach (var night in new[] { "floresta-4", "floresta-7" })
                {
                    yield return Open(night, a => app = a);
                    yield return new WaitForSeconds(1.5f);
                    Shoot(app.Game.Camera.Camera, null, night + "-jogo");
                    var bad = Nearest<Baddie>(app, _ => true);
                    if (bad != null)
                    {
                        var start = app.Game.Player.Body.position;
                        var back = start - bad.transform.position; back.y = 0f;
                        back = back.sqrMagnitude < 0.01f ? Vector3.back : back.normalized;
                        app.Game.Player.Teleport(bad.transform.position + back * 6f + Vector3.up * 0.5f, Quaternion.LookRotation(-back).eulerAngles.y);
                        yield return new WaitForSeconds(2f);
                        Shoot(app.Game.Camera.Camera, null, night + "-vilao");
                    }
                    Close(app);
                    yield return null;
                }
            // Diagnóstico do quadrado em volta da nuvem: alfa na borda dos quadros do atlas e uma nuvem sozinha no preto.
            if (Want("quadro"))
            {
                var atlas = FxTextures.Atlas;
                var rt = new RenderTexture(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(atlas, rt);
                RenderTexture.active = rt;
                var read = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, atlas.width, atlas.height), 0, 0);
                RenderTexture.active = null;
                var maxEdge = 0f; var maxRgb = 0f;
                for (var y = 0; y < atlas.height; y++)
                for (var x = 0; x < atlas.width; x++)
                {
                    var i = x % 128; var j = y % 128;
                    if (Mathf.Min(Mathf.Min(i, j), Mathf.Min(127 - i, 127 - j)) >= 8) continue;
                    var c = read.GetPixel(x, y);
                    maxEdge = Mathf.Max(maxEdge, c.a); maxRgb = Mathf.Max(maxRgb, c.r);
                }
                Debug.Log($"EFEITOS atlas: formato={atlas.format} mips={atlas.mipmapCount} alfa máximo na borda={maxEdge:0.000} rgb máximo na borda={maxRgb:0.000} meio do quadro 0 alfa={read.GetPixel(64, 448).a:0.00}");
                Object.Destroy(read); rt.Release();
                var camGo = new GameObject("FotoQuadro");
                var shot = camGo.AddComponent<Camera>();
                shot.clearFlags = CameraClearFlags.SolidColor;
                shot.backgroundColor = Color.black;
                camGo.transform.position = new Vector3(0f, 500f, -6f);
                var made = new List<GameObject> { camGo };
                for (var k = 0; k < 3; k++)
                {
                    var ps = Fx.NewSystem("Quadro" + k, null, new Vector3(-3f + k * 3f, 500f, 0f), 4);
                    Fx.Style(ps, k == 1 ? Fx.Look.Dot : Fx.Look.Puff, k != 2, false);
                    ps.Emit(new ParticleSystem.EmitParams { position = ps.transform.position, startSize = 2.6f, startLifetime = 100f, startColor = Color.white, applyShapeToPosition = false }, 1);
                    made.Add(ps.gameObject);
                }
                var fireRoot = new GameObject("FogoSozinho");
                fireRoot.transform.position = new Vector3(0f, 497.5f, 0f);
                var fire = Fx.Fire(fireRoot.transform, Vector3.zero, 1f);
                made.Add(fireRoot);
                yield return new WaitForSeconds(1.5f);
                foreach (var ps in fire.GetComponentsInChildren<ParticleSystem>())
                {
                    var r = ps.GetComponent<ParticleSystemRenderer>();
                    Debug.Log($"EFEITOS fogo sozinho: {ps.name} vivas={ps.particleCount} taxa={ps.emission.rateOverTime.constant:0.0} desenho={r.enabled} ativo={ps.gameObject.activeInHierarchy} tocando={ps.isPlaying} pausado={ps.isPaused} soltando={ps.isEmitting} t={ps.time:0.00} espaco={ps.main.simulationSpace} vida={ps.main.startLifetime.constantMin:0.00}-{ps.main.startLifetime.constantMax:0.00} max={ps.main.maxParticles}");
                }
                Shoot(shot, null, "quadro");
                foreach (var m in made) Object.Destroy(m);
                yield return null;
            }
            // Botão do visual na área dos pais, nos quatro níveis (a tela de verdade, desenhada por uma câmera).
            if (Want("botao"))
            {
                var keep = Grafico.Chosen;
                var camGo = new GameObject("FotoBotao");
                var shot = camGo.AddComponent<Camera>();
                shot.clearFlags = CameraClearFlags.SolidColor;
                shot.backgroundColor = new Color(0.2f, 0.3f, 0.25f);
                var panel = ParentsPanel.Create(new MemorySaveStore(), null);
                var canvas = panel.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = shot;
                canvas.planeDistance = 1f;
                Grafico.Choose(Grafico.Level.Completo);
                panel.Open();
                for (var i = 0; i < 4; i++)
                {
                    yield return null;
                    Shoot(shot, null, "botao-" + (3 - i));
                    panel.Visual.Button.onClick.Invoke();
                }
                Grafico.Choose(keep);
                Object.Destroy(panel.gameObject);
                Object.Destroy(camGo);
                yield return null;
            }
        }

        /// <summary>Vídeo de 10 s (300 quadros a 30/s) de fumaça, fogo e gêiser no vulcão; com BENTO_EFEITOS_VIDEO=1.</summary>
        [UnityTest]
        public IEnumerator Efeitos_video()
        {
            if (string.IsNullOrEmpty(Dir) || System.Environment.GetEnvironmentVariable("BENTO_EFEITOS_VIDEO") != "1") yield break;
            Directory.CreateDirectory(Dir);
            GameApp app = null;
            yield return Open("vulcao-1", a => app = a);
            var game = app.Game;
            game.Player.Frozen = true;
            var geyser = Nearest<Geyser>(app, _ => true);
            var at = geyser != null ? geyser.transform.position : game.Player.Body.position + game.Camera.PlanarForward * 6f;
            var cam = game.Camera.Camera.transform;
            var toward = Vector3.ProjectOnPlane(at - cam.position, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, toward);
            var made = new List<GameObject>
            {
                game.Mechanics.Spawn("bonfire", TestKit.At(game, at - side * 3.5f - toward * 1.5f)),
            };
            var chimney = new GameObject("Chamine").transform;
            chimney.position = at + side * 3.5f - toward * 1f + Vector3.up * 1.5f;
            Fx.Smoke(chimney, Vector3.zero, new Color(0.75f, 0.73f, 0.75f), 1.2f, 1.2f);
            var eye = at - toward * 10f + Vector3.up * 2.5f;
            game.Player.Teleport(eye - toward * 2f, 0f);
            yield return new WaitForSeconds(3f);
            Time.captureFramerate = 30;
            try
            {
                for (var i = 0; i < 300; i++)
                {
                    Shoot(game.Camera.Camera, (eye, at + Vector3.up * 3f), $"quadro-{i:000}");
                    yield return null;
                }
            }
            finally { Time.captureFramerate = 0; }
            foreach (var m in made) if (m != null) Object.Destroy(m);
            Object.Destroy(chimney.gameObject);
            Close(app);
        }

        /// <summary>Cena cheia: 12 fogueiras, 8 fumaças, 3 gêiseres e a chuva do pântano. Mede partículas, peças e tempo.</summary>
        [UnityTest]
        public IEnumerator Efeitos_custo_cena_cheia()
        {
            if (string.IsNullOrEmpty(Dir)) yield break;
            Directory.CreateDirectory(Dir);
            GameApp app = null;
            yield return Open("pantano-1", a => app = a);
            var game = app.Game;
            var cam = game.Camera.Camera;
            game.Player.Frozen = true;
            var start = game.Player.Body.position;
            var forward = game.Camera.PlanarForward;
            var side = Vector3.Cross(Vector3.up, forward);
            var made = new List<GameObject>();
            for (var i = 0; i < 12; i++)
                made.Add(game.Mechanics.Spawn("bonfire", TestKit.At(game, start + forward * (5f + (i / 4) * 3f) + side * ((i % 4) - 1.5f) * 3f)));
            for (var i = 0; i < 8; i++)
            {
                var s = new GameObject("Chimney");
                s.transform.SetParent(game.LevelRoot, false);
                s.transform.position = start + forward * (8f + (i / 4) * 4f) + side * ((i % 4) - 1.5f) * 3.5f + Vector3.up * 2f;
                s.AddComponent<CastleSmoke>().Build(new Color(0.85f, 0.85f, 0.88f));
                made.Add(s);
            }
            for (var i = 0; i < 3; i++)
                made.Add(game.Mechanics.Spawn("geyser", TestKit.At(game, start + forward * 11f + side * (i - 1) * 5f, "period=2;on=1.2")));
            yield return new WaitForSeconds(3f);
            var eye = start - forward * 3f + Vector3.up * 4f;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(start + forward * 10f - eye));
            var alive = 0;
            var systems = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
            foreach (var ps in systems) alive += ps.particleCount;
            var one = GpuMs(cam, 1);
            var two = GpuMs(cam, 2);
            var meter = StyleMeter.Measure(game.LevelRoot, cam, 20);
            Debug.Log($"EFEITOS custo {Tag}: emissores={systems.Length} vivas={alive} {meter} umavista={one:0.00}ms duasvistas={two:0.00}ms");
            File.AppendAllText(Path.Combine(Dir, "custo.txt"),
                $"{Tag}: emissores={systems.Length} vivas={alive} {meter} umavista={one:0.00}ms duasvistas={two:0.00}ms\n");
            Shoot(cam, null, "cena-cheia");
            foreach (var go in made) if (go != null) Object.Destroy(go);
            Close(app);
            yield return null;
        }

        private static IEnumerator Open(string level, System.Action<GameApp> got)
        {
            var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(level);
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(2f);
            got(app);
        }

        private static void Close(GameApp app)
        {
            if (app != null) Object.Destroy(app.gameObject);
        }

        // O componente mais perto do começo da criança (no nível ou solto na cena).
        private static T Nearest<T>(GameApp app, System.Predicate<T> ok) where T : Component
        {
            var from = app.Game.Player.Body.position;
            T best = null;
            var bestD = float.MaxValue;
            foreach (var c in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                if (!ok(c)) continue;
                var d = (c.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        // Foto de perto: a câmera fica do lado de onde a criança começou, a dist metros, um pouco acima.
        // Como Near, mas antes leva a criança para trás da câmera e espera: o campo de efeitos liga os emissores
        // perto de onde a câmera do jogo de fato está (a foto não pode mostrar o efeito desligado por distância).
        private static IEnumerator Look(GameApp app, Vector3 target, float dist, float up, string name, float wait = 2.5f)
        {
            var origin = app.Game.Player.Body.position;
            var eye = Eye(app, origin, target, dist, up);
            var back = eye - target; back.y = 0f;
            app.Game.Player.Teleport(eye + back.normalized * 2.5f + Vector3.up * 0.3f, 0f);
            yield return new WaitForSeconds(wait);
            Shoot(app.Game.Camera.Camera, (eye, target), name);
        }

        private static Vector3 Eye(GameApp app, Vector3 origin, Vector3 target, float dist, float up)
        {
            var from = origin - target;
            from.y = 0f;
            if (from.sqrMagnitude < 0.5f) from = -app.Game.Camera.PlanarForward;
            from.Normalize();
            var side = Vector3.Cross(Vector3.up, from);
            var eye = target + from * dist + side * dist * 0.35f + Vector3.up * (up + dist * 0.15f);
            if (Physics.Linecast(target, eye, out var wall, ~0, QueryTriggerInteraction.Ignore)) eye = Vector3.Lerp(target, wall.point, 0.85f);
            return eye;
        }

        private static void Near(GameApp app, Vector3 target, float dist, float up, string name)
        {
            var from = app.Game.Player.Body.position - target;
            from.y = 0f;
            if (from.sqrMagnitude < 0.5f) from = -app.Game.Camera.PlanarForward;
            from.Normalize();
            var side = Vector3.Cross(Vector3.up, from);
            var eye = target + from * dist + side * dist * 0.35f + Vector3.up * (up + dist * 0.15f);
            if (Physics.Linecast(target, eye, out var wall, ~0, QueryTriggerInteraction.Ignore)) eye = Vector3.Lerp(target, wall.point, 0.85f);
            Shoot(app.Game.Camera.Camera, (eye, target), name);
        }

        // Tempo de quadro com espera da placa de vídeo; views = 1 (tela) ou 2 (óculos: duas vistas por quadro).
        private static float GpuMs(Camera camera, int views)
        {
            var target = new RenderTexture(Width * 2, Height, 24) { antiAliasing = Samples };
            var keep = camera.targetTexture;
            var keepRect = camera.rect;
            camera.targetTexture = target;
            var probe = new Texture2D(1, 1, TextureFormat.RGB24, false);
            camera.Render();
            RenderTexture.active = target;
            probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < TimedFrames; i++)
            {
                for (var v = 0; v < views; v++)
                {
                    camera.rect = views == 2 ? new Rect(v * 0.5f, 0f, 0.5f, 1f) : new Rect(0f, 0f, 1f, 1f);
                    camera.Render();
                }
                RenderTexture.active = target;
                probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            }
            var ms = (float)watch.Elapsed.TotalMilliseconds / TimedFrames;
            RenderTexture.active = null;
            camera.rect = keepRect;
            camera.targetTexture = keep;
            Object.Destroy(probe);
            target.Release();
            Object.Destroy(target);
            return ms;
        }

        /// <summary>Grava a foto (PPM) de camera em view (null = onde a câmera está), nome-tag.ppm na pasta.</summary>
        public static void Shoot(Camera camera, (Vector3 eye, Vector3 at)? view, string name)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation;
            if (view.HasValue)
            {
                t.position = view.Value.eye;
                t.rotation = Quaternion.LookRotation(view.Value.at - view.Value.eye);
            }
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
            using (var file = new FileStream(Path.Combine(Dir, $"{name}-{Tag}.ppm"), FileMode.Create))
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
