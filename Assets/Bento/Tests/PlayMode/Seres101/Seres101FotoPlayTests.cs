using System.Collections;
using System.Collections.Generic;
using System.IO;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Só com BENTO_SERES_FOTOS=pasta ou BENTO_SERES_VIDEO=pasta (cartão 101): fotografa e filma os seres vivos antes
    /// (Objetos.Off) e depois, de perto. BENTO_SERES_GRUPO=a (bichos e cercadinho), b (inimigos) ou c (chefões e história).
    /// </summary>
    public class Seres101FotoPlayTests
    {
        private const int Cell = 300;
        private const int VideoWidth = 640, VideoHeight = 540, VideoFps = 30;
        private const float VideoSeconds = 10f;
        private static readonly int FlagId = Shader.PropertyToID("_VrFxObjetos");

        private static readonly string[] Species =
            { "fox", "bunny", "bird", "frog", "squirrel", "hedgehog", "bat", "mole", "duck", "turtle", "goat", "penguin" };

        private static readonly string[] Villains = { "deer", "hooded", "alien", "rival" };
        // Inimigos comuns, os mais usados primeiro (chefões ficam para o grupo c).
        private static readonly string[] Baddies =
        {
            "hopper", "charger", "cannon", "bomber", "crab", "ghost", "snowman", "giant",
            "tower", "monkey", "mole", "twins", "roller", "diver", "owl", "bat", "bee", "dragonfly", "gull", "vulture",
            "balloonist", "flyfish", "magma", "penguin", "sandshark", "stormcloud", "spider", "puffer", "knight", "mimic",
            "whistler", "medic", "beaver", "sumo", "popper", "tossers", "stack", "blower", "centipede", "octopus",
            "golem", "cloudwhale", "flock", "firefly",
        };

        private GameContext _game;
        private FakePlayer _player;
        private GameObject _floor;
        private Camera _cam;
        private readonly List<GameObject> _made = new List<GameObject>();
        private Grafico.Level _keepTier;
        private bool _keepLock, _keepOff;

        private static string Group()
        {
            var g = System.Environment.GetEnvironmentVariable("BENTO_SERES_GRUPO");
            return string.IsNullOrEmpty(g) ? "a" : g.Trim().ToLowerInvariant();
        }

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Seres101_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_SERES_FOTOS");
            if (string.IsNullOrEmpty(dir)) { Assert.Pass("só com BENTO_SERES_FOTOS"); yield break; }
            Directory.CreateDirectory(dir);
            var group = Group();
            var counts = new System.Text.StringBuilder();
            foreach (var (off, tag) in new[] { (true, "antes"), (false, "depois") })
            {
                Begin(off);
                if (group == "a")
                {
                    foreach (var species in Species)
                    {
                        var root = new GameObject(species);
                        _made.Add(root);
                        var visual = new GameObject("Visual").transform;
                        visual.SetParent(root.transform, false);
                        var look = CreatureLook.Build(visual, species, CreatureColor(species));
                        look.LookTarget = _cam.transform;
                        yield return Settle(0.5f);
                        var h = Height(root.transform);
                        counts.AppendLine($"{tag} {species} pecas={look.PartCount} triangulos={Triangles(root.transform)} desenhos={root.GetComponentsInChildren<Renderer>().Length}");
                        Shoot(Path.Combine(dir, $"{species}-{tag}.ppm"), root.transform.position + Vector3.up * h * 0.5f, h * 1.6f + 1.1f, -28f, Cell, Cell);
                        Object.Destroy(root);
                    }
                    var pen = _game.Mechanics.Spawn("pen", TestKit.At(_game, Vector3.zero, "radius=2.5"));
                    _made.Add(pen);
                    yield return Settle(0.3f);
                    counts.AppendLine($"{tag} pen triangulos={Triangles(pen.transform)} desenhos={pen.GetComponentsInChildren<Renderer>().Length}");
                    Shoot(Path.Combine(dir, $"pen-{tag}.ppm"), new Vector3(0f, 0.5f, 0f), 8.5f, 180f, Cell * 2, Cell);
                    Shoot(Path.Combine(dir, $"pengate-{tag}.ppm"), new Vector3(0f, 0.8f, -2.5f), 5.5f, 150f, Cell, Cell);
                    // Por dentro do cercadinho: as bandeirolas têm de aparecer também pelas costas.
                    Shoot(Path.Combine(dir, $"penback-{tag}.ppm"), new Vector3(0f, 0.9f, -2.5f), 4.5f, 20f, Cell, Cell);
                }
                else if (group == "b")
                {
                    foreach (var name in Villains)
                    {
                        var root = Holder("v-" + name);
                        var look = VillainLook.Build(root.transform, name);
                        look.LookAt(_cam.transform);
                        yield return Settle(0.5f);
                        counts.AppendLine($"{tag} {name} pecas={look.PartCount} triangulos={Triangles(root.transform)} desenhos={root.GetComponentsInChildren<Renderer>().Length}");
                        Shoot(Path.Combine(dir, $"{name}-{tag}.ppm"), Vector3.up * look.HeightM * 0.45f, look.HeightM * 1.5f + 1f, -28f, Cell, Cell);
                        Object.Destroy(root);
                    }
                    foreach (var type in Baddies)
                    {
                        var root = Holder("b-" + type);
                        var look = BaddieLook.Build(root.transform, type);
                        look.Watch(_cam.transform, null);
                        yield return Settle(0.5f);
                        counts.AppendLine($"{tag} {type} pecas={look.PartCount} triangulos={Triangles(root.transform)} desenhos={root.GetComponentsInChildren<Renderer>().Length}");
                        Shoot(Path.Combine(dir, $"{type}-{tag}.ppm"), Vector3.up * look.HeightM * 0.5f, look.HeightM * 1.5f + 1f, -28f, Cell, Cell);
                        Object.Destroy(root);
                    }
                }
                End();
                yield return null;
            }
            File.WriteAllText(Path.Combine(dir, $"contas-{group}.txt"), counts.ToString());
        }

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Seres101_video()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_SERES_VIDEO");
            if (string.IsNullOrEmpty(dir)) { Assert.Pass("só com BENTO_SERES_VIDEO"); yield break; }
            var group = Group();
            foreach (var (off, tag) in new[] { (true, "antes"), (false, "depois") })
            {
                Begin(off);
                var eye = new Vector3(5.2f, 2.9f, -8.6f);
                var at = new Vector3(0.2f, 0.5f, -1.4f);
                if (group == "a")
                {
                    _made.Add(_game.Mechanics.Spawn("pen", TestKit.At(_game, Vector3.zero, "radius=2.5")));
                    // Três entregues (pulam de alegria dentro) e três soltos do lado de fora, na frente do portão.
                    foreach (var (species, x, z) in new[] { ("fox", -0.9f, 0.4f), ("duck", 0.9f, 0.2f), ("penguin", 0f, -0.9f) })
                    {
                        var c = _game.Mechanics.Spawn("creature", TestKit.At(_game, new Vector3(x, 0f, z), $"species={species};behavior=sleepy"));
                        _made.Add(c);
                        c.GetComponent<Creature>().Bubble(_player.Body);
                    }
                    foreach (var (species, x, z, behavior) in new[] { ("bunny", -1.5f, -3.6f, "sleepy"), ("squirrel", 1.5f, -3.5f, "sleepy"), ("frog", 0.2f, -4.1f, "jumper;roam=1.2") })
                        _made.Add(_game.Mechanics.Spawn("creature", TestKit.At(_game, new Vector3(x, 0f, z), $"species={species};behavior={behavior}", 180f)));
                }
                var warn = new List<BaddieLook>();
                if (group == "b")
                {
                    // Parados, olhando a câmera: um perseguidor (cervo), o sapo que pula, o javali, o fantasma e o caranguejo.
                    eye = new Vector3(0.4f, 1.9f, -10f);
                    at = new Vector3(0f, 0.8f, 0f);
                    var deer = Holder("v-deer");
                    deer.transform.position = new Vector3(-2.9f, 0f, 0.4f);
                    deer.transform.rotation = Quaternion.Euler(0f, 160f, 0f);
                    VillainLook.Build(deer.transform, "deer").LookAt(_cam.transform);
                    var x = -1.45f;
                    foreach (var type in new[] { "hopper", "charger", "ghost", "crab" })
                    {
                        var root = Holder("b-" + type);
                        root.transform.position = new Vector3(x, 0f, type == "charger" ? 0.5f : 0f);
                        root.transform.rotation = Quaternion.Euler(0f, type == "charger" ? 215f : 180f, 0f);
                        var look = BaddieLook.Build(root.transform, type);
                        look.Watch(_cam.transform, null);
                        warn.Add(look);
                        x += 1.45f;
                    }
                }
                yield return Settle(0.5f);
                var folder = Path.Combine(dir, $"grupo3-{group}-{tag}");
                Directory.CreateDirectory(folder);
                Time.captureFramerate = VideoFps;
                var frames = Mathf.RoundToInt(VideoSeconds * VideoFps);
                for (var f = 0; f < frames; f++)
                {
                    yield return null;
                    // Aos 6 s o preparo do bote (encolhe e treme) e aos 7,5 s o aviso do ataque: os avisos têm de continuar claros.
                    if (f == 6 * VideoFps) foreach (var look in warn) look.SetWindup(true);
                    if (f == 15 * VideoFps / 2) foreach (var look in warn) { look.SetWindup(false); look.Warn(); }
                    Render(Path.Combine(folder, $"f{f:0000}.ppm"), eye, at, VideoWidth, VideoHeight);
                }
                Time.captureFramerate = 0;
                End();
                yield return null;
            }
        }

        // ---------- Cena ----------

        private void Begin(bool off)
        {
            _keepTier = Grafico.Tier; _keepLock = Grafico.Locked; _keepOff = Objetos.Off;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            Objetos.Off = off;
            // Sem fase não há o componente Objetos para ligar o global do shader: liga à mão.
            Shader.SetGlobalFloat(FlagId, off ? 0f : 2f);
            Random.InitState(101);
            _game = TestKit.Game(out _player, out _, new Vector3(0f, 0f, -12f));
            LookSetup.Apply(_game, LevelTheme.For("forest"), _game.LevelRoot);
            CaptureMechanics.Register(_game.Mechanics);
            _floor = TestKit.Floor(200f);
            _floor.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.55f, 0.8f, 0.4f));
            _cam = new GameObject("ShotCam").AddComponent<Camera>();
            _cam.fieldOfView = 35f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.62f, 0.8f, 0.95f);
            _cam.transform.position = new Vector3(0f, 1.5f, -6f);
        }

        private void End()
        {
            foreach (var go in _made) if (go != null) Object.Destroy(go);
            _made.Clear();
            Object.Destroy(_cam.gameObject);
            Object.Destroy(_floor);
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
            Shader.SetGlobalFloat(FlagId, 0f);
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff;
        }

        private GameObject Holder(string name)
        {
            var root = new GameObject(name);
            _made.Add(root);
            return root;
        }

        private static Color CreatureColor(string species)
        {
            switch (species)
            {
                case "fox": return new Color(0.95f, 0.5f, 0.12f);
                case "bunny": return new Color(0.96f, 0.96f, 0.96f);
                case "bird": return new Color(0.25f, 0.55f, 0.95f);
                case "frog": return new Color(0.3f, 0.75f, 0.3f);
                default: return new Color(0.8f, 0.6f, 0.9f);
            }
        }

        private static float Height(Transform root)
        {
            var top = 0.2f;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - root.position.y);
            return top;
        }

        internal static int Triangles(Transform root)
        {
            var n = 0;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
                if (f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null && f.GetComponent<MeshRenderer>().enabled) n += f.sharedMesh.triangles.Length / 3;
            return n;
        }

        private static IEnumerator Settle(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        // Câmera olhando focus de um ângulo (yaw em graus a partir da frente), a distance metros.
        private void Shoot(string path, Vector3 focus, float distance, float yaw, int width, int height)
        {
            var dir = Quaternion.Euler(12f, 180f + yaw, 0f) * Vector3.forward;
            Render(path, focus - dir * distance, focus, width, height);
        }

        private void Render(string path, Vector3 eye, Vector3 at, int width, int height)
        {
            _cam.transform.position = eye;
            _cam.transform.rotation = Quaternion.LookRotation(at - eye);
            var target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            _cam.targetTexture = target;
            _cam.aspect = width / (float)height;
            _cam.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            _cam.targetTexture = null;
            RenderTexture.active = null;
            var pixels = image.GetPixels32();
            using (var file = new FileStream(path, FileMode.Create))
            {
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
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
        }
    }
}
