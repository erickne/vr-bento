using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos de oito cenas de história no meio (cartão 94), pela câmera do jogo e com as faixas de cinema.
    /// Só roda com BENTO_CENA=pasta (precisa de placa de vídeo: sem -nographics). Sai em PPM; o JPG é feito fora do Unity.
    /// </summary>
    public class CutsceneFotoPlayTests
    {
        private const int Width = 1600, Height = 900;   // px de cada foto
        private const int Samples = 4;
        private const float FastClock = 4f;             // corre até o instante da foto
        private const float MaxWaitSeconds = 8f;
        private const float StandOffM = 7f;             // a criança fica a isto da peça da cena
        // Faixa de cinema na foto: a mesma fração da tela que CutsceneFrame usa (120 px em 1080).
        private const float BarFraction = 120f / 1080f;
        private static readonly Color32 BarColor = new Color32(12, 10, 16, 255);

        // Cena, historinha e o instante (s) da foto: o momento que conta a história.
        private static readonly (string id, string story, float at)[] Shots =
        {
            ("cena-vale", "nave-do-bipe", 5.5f),
            ("cena-capuz-rouba", "nave-do-bipe", 3.4f),
            ("cena-retrato", "nave-do-bipe", 4.2f),
            ("cena-desenhos", "nave-do-bipe", 8.5f),
            ("cena-reencontro", "nave-do-bipe", 6f),
            ("cena-mao-de-fumaca", "nave-do-bipe", 10.4f),
            ("cena-coelhinho", "nave-do-bipe", 7.5f),
            ("cena-turma-toda", "nave-do-bipe", 8.6f),
        };

        [UnityTest]
        public IEnumerator Cutscene_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_CENA");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var only = System.Environment.GetEnvironmentVariable("BENTO_CENA_ONLY");
            // BENTO_CENA_TODAS=1: todas as cenas do livro, uma foto no meio de cada tomada que não é da criança (na mão de fumaça, de todas).
            var all = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("BENTO_CENA_TODAS"));
            var list = new System.Collections.Generic.List<(string id, string story, float[] at)>();
            if (all)
                foreach (var d in CutsceneBook.FromJson(Resources.Load<TextAsset>(Cutscene.Path("nave-do-bipe")).text).scenes)
                {
                    var times = new System.Collections.Generic.List<float>();
                    var t0 = 0f;
                    foreach (var shot in d.shots)
                    {
                        if (shot.type != Cutscene.ShotHero || d.id == "cena-mao-de-fumaca") times.Add(t0 + shot.seconds * 0.55f);
                        t0 += shot.seconds;
                    }
                    list.Add((d.id, "nave-do-bipe", times.ToArray()));
                }
            else
                foreach (var (sid, sstory, sat) in Shots) list.Add((sid, sstory, new[] { sat }));
            foreach (var (id, story, ats) in list)
            {
                if (!string.IsNullOrEmpty(only) && !only.Contains(id)) continue;
                var def = CutsceneBook.FromJson(Resources.Load<TextAsset>(Cutscene.Path(story)).text).Find(id);
                var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(def.level);
                app.Story.Advance(999f);
                yield return new WaitForSeconds(1.5f);
                var director = app.Cutscenes;
                // Na partida a criança está onde a missão acabou: põe ela perto da peça da cena.
                var near = NearSpot(def);
                if (near != null && director.Resolve(near, out var point, out _))
                {
                    var player = app.Game.Player;
                    var back = player.Body.position - point;
                    back.y = 0f;
                    back = back.sqrMagnitude < 0.01f ? Vector3.back : back.normalized;
                    player.Teleport(Stand(point, back), Quaternion.LookRotation(-back).eulerAngles.y);
                    yield return new WaitForSeconds(0.6f);
                }
                if (!director.Playing) director.Play(id);
                for (var k = 0; k < ats.Length; k++)
                {
                    var at = ats[k];
                    director.ClockSpeed = FastClock;
                    for (var t = 0f; (!director.Playing || director.Elapsed < at) && t < MaxWaitSeconds; t += Time.deltaTime) yield return null;
                    director.ClockSpeed = 0f;
                    yield return null;
                    yield return null;
                    Shoot(app.Game.Camera.Camera, director.Frame != null ? director.Frame.Amount : 0f, Path.Combine(dir, all ? $"{id}-{k}.ppm" : id + ".ppm"));
                }
                director.Resolve(near ?? "hero", out var spot, out _);
                Debug.Log($"CENA {id}: t={director.Elapsed:0.0}/{director.Duration:0.0} falhas={director.Fallbacks} crianca={app.Game.Player.Body.position} peca={spot} camera={director.CameraPose.position}");
                Object.Destroy(app.gameObject);
                yield return null;
            }
        }

        // Chão firme perto da peça (ela pode estar num morro): o mais longe que ainda tem chão na mesma altura.
        private static Vector3 Stand(Vector3 point, Vector3 back)
        {
            for (var d = StandOffM; d >= 2f; d -= 1f)
            {
                var at = point + back * d;
                if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore))
                    return hit.point + Vector3.up * 0.1f;
            }
            return point + back * 2f + Vector3.up * 0.5f;
        }

        // A primeira peça da fase ("kind:...") que a cena usa.
        private static string NearSpot(CutsceneDef def)
        {
            foreach (var shot in def.shots) if (shot.target.StartsWith("kind:")) return shot.target;
            foreach (var a in def.actions)
            {
                if (a.target != null && a.target.StartsWith("kind:")) return a.target;
                if (a.actor != null && a.actor.StartsWith("kind:")) return a.actor;
            }
            return null;
        }

        private static void Shoot(Camera camera, float bars, string path)
        {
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
            // As faixas são de uma tela por cima (não saem no Render): pinta igual na foto.
            var bar = Mathf.RoundToInt(Height * BarFraction * Mathf.Clamp01(bars));
            var pixels = image.GetPixels32();
            for (var y = 0; y < bar; y++)
                for (var x = 0; x < Width; x++)
                {
                    pixels[y * Width + x] = BarColor;
                    pixels[(Height - 1 - y) * Width + x] = BarColor;
                }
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
