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

        // Os 14 chefões: nome, visual, escala e cor de cada classe (Types/ e Wave2/).
        internal static readonly (string name, string look, float scale, Color tint)[] Bosses =
        {
            ("boss", "boss", 1f, new Color(0.3f, 0.65f, 0.25f)),
            ("frog", "hopper", 2.3f, new Color(0.3f, 0.75f, 0.2f)),
            ("bull", "charger", 2.1f, new Color(0.85f, 0.3f, 0.25f)),
            ("flower", "cannon", 2f, new Color(0.7f, 0.25f, 0.85f)),
            ("armadillo", "roller", 2.2f, new Color(0.75f, 0.5f, 0.3f)),
            ("bird", "bomber", 2f, new Color(0.95f, 0.55f, 0.15f)),
            ("eagle", "diver", 2.2f, new Color(0.6f, 0.42f, 0.22f)),
            ("magmaking", "magma", 2.4f, new Color(1f, 0.35f, 0.08f)),
            ("yeti", "yeti", 2.1f, new Color(0.92f, 0.95f, 1f)),
            ("worm", "sandworm", 1.7f, new Color(0.8f, 0.55f, 0.35f)),
            ("glow", "firefly", 2f, new Color(0.3f, 0.25f, 0.45f)),
            ("storm", "stormcloud", 2.4f, new Color(0.45f, 0.45f, 0.6f)),
            ("duo", "duo", 1.5f, new Color(0.3f, 0.6f, 0.95f)),
            ("robot", "robot", 2f, new Color(0.75f, 0.75f, 0.82f)),
            ("slime", "slime", 1.4f, new Color(0.45f, 0.9f, 0.4f)),
        };
        private const int BossCell = 440;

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
                else if (group == "c")
                {
                    foreach (var b in Bosses)
                    {
                        var look = Boss(b, out var root);
                        yield return Settle(0.6f);
                        var head = look.Head != null ? root.transform.InverseTransformPoint(look.Head.position) : Vector3.zero;
                        counts.AppendLine($"{tag} {b.name} pecas={look.PartCount} triangulos={Triangles(root.transform)} desenhos={root.GetComponentsInChildren<Renderer>().Length} cabeca={head.x:0.000},{head.y:0.000},{head.z:0.000}");
                        // Mesmo enquadramento nas três fotos do chefão (medido parado), para dar para comparar.
                        Frame(root.transform, out var focus, out var far);
                        Shoot(Path.Combine(dir, $"{b.name}-{tag}.ppm"), focus, far, -24f, BossCell, BossCell);
                        // Janela de fraqueza como no jogo: olhos arregalados, tonto, e o corpo abaixa (Boss.Animate).
                        look.SetWeak(true);
                        root.transform.localScale = new Vector3(b.scale, b.scale * 0.8f, b.scale);
                        yield return Settle(0.8f);
                        Shoot(Path.Combine(dir, $"{b.name}-fraco-{tag}.ppm"), focus, far, -24f, BossCell, BossCell);
                        look.SetWeak(false);
                        root.transform.localScale = Vector3.one * b.scale;
                        // Mudanças de fase que mexem na forma.
                        var phase = false;
                        if (b.look == "robot") { look.Get("ArmL").gameObject.SetActive(false); phase = true; }
                        if (b.look == "slime") { root.transform.localScale = Vector3.one * SlimeKing.Phase3Scale; phase = true; }
                        if (b.look == "magma") { look.Get("Crust").gameObject.SetActive(true); phase = true; }
                        if (b.look == "duo") { look.Get("Shell1").gameObject.SetActive(true); phase = true; }
                        if (phase)
                        {
                            yield return Settle(0.4f);
                            if (b.look == "slime") Frame(root.transform, out focus, out far);   // cresceu: afasta a câmera
                            Shoot(Path.Combine(dir, $"{b.name}-fase-{tag}.ppm"), focus, far, -24f, BossCell, BossCell);
                        }
                        Object.Destroy(root);
                    }
                    // História: cervo dourado (agachado e de pé), encapuzado e o coelho, disco, fogueira, Zuca e Bipe.
                    NightMechanics.Register(_game.Mechanics);
                    foreach (var (kind, args, h, far, name) in new[]
                    {
                        ("hider", "spots=30:30", 1.5f, 3.6f, "hider"), ("hooded", "roam=0", 1.3f, 3.4f, "hooded"),
                        ("saucer", "", 3f, 9f, "saucer"), ("campfire", "", 1.4f, 5f, "campfire"),
                    })
                    {
                        var go = _game.Mechanics.Spawn(kind, TestKit.At(_game, Vector3.zero, args));
                        _made.Add(go);
                        yield return Settle(0.6f);
                        counts.AppendLine($"{tag} {name} triangulos={Triangles(go.transform)} desenhos={go.GetComponentsInChildren<Renderer>().Length}");
                        Shoot(Path.Combine(dir, $"{name}-{tag}.ppm"), Vector3.up * h * 0.5f, far, -24f, BossCell, BossCell);
                        if (kind == "hooded")
                        {
                            // A criança chega perto: a capa voa e sobra o coelho pulando.
                            var keep = _player.Body.position;
                            _player.Body.position = new Vector3(0.6f, 0f, -0.6f);
                            yield return Settle(0.9f);
                            counts.AppendLine($"{tag} coelho triangulos={Triangles(go.transform)} desenhos={go.GetComponentsInChildren<Renderer>().Length}");
                            Shoot(Path.Combine(dir, $"coelho-{tag}.ppm"), Vector3.up * 0.45f, 2.6f, -24f, BossCell, BossCell);
                            _player.Body.position = keep;
                        }
                        Object.Destroy(go);
                    }
                    var zuca = Holder("zuca");
                    var z = ZucaLook.Build(zuca.transform);
                    z.Wave(0.1f);
                    yield return Settle(0.3f);
                    counts.AppendLine($"{tag} zuca pecas={z.PartCount} triangulos={Triangles(zuca.transform)} desenhos={zuca.GetComponentsInChildren<Renderer>().Length}");
                    Shoot(Path.Combine(dir, $"zuca-{tag}.ppm"), Vector3.up * 0.75f, 3.3f, -24f, BossCell, BossCell);
                    Object.Destroy(zuca);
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
                BaddieLook tell = null;
                GameObject tellRoot = null;
                if (group == "c")
                {
                    // Dois chefões parados (sapo e yeti) e, no meio, o robô que abre a janela de fraqueza aos 4 s.
                    eye = new Vector3(0f, 2.7f, -14.2f);
                    at = new Vector3(0f, 1.55f, 0f);
                    foreach (var (index, x) in new[] { (1, -3.4f), (13, 0f), (8, 3.4f) })
                    {
                        var look = Boss(Bosses[index], out var root);
                        root.transform.position = new Vector3(x, 0f, 0f);
                        root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                        if (index == 13) { tell = look; tellRoot = root; }
                    }
                }
                yield return Settle(0.5f);
                var folder = Path.Combine(dir, $"grupo3-{group}-{tag}");
                Directory.CreateDirectory(folder);
                Time.captureFramerate = VideoFps;
                var frames = Mathf.RoundToInt(VideoSeconds * VideoFps);
                ZucaLook zuca = null;
                for (var f = 0; f < (group == "c" ? frames * 2 : frames); f++)
                {
                    yield return null;
                    if (tell != null && f == 4 * VideoFps) { tell.SetWeak(true); tellRoot.transform.localScale = new Vector3(2f, 1.6f, 2f); }
                    if (tell != null && f == 8 * VideoFps) { tell.SetWeak(false); tellRoot.transform.localScale = Vector3.one * 2f; }
                    if (group == "c" && f == frames)
                    {
                        // Segunda metade: a turma da história. Cervo escondido, encapuzado, fogueira, Zuca e o disco.
                        foreach (var go in _made) if (go != null) Object.Destroy(go);
                        _made.Clear();
                        tell = null;
                        NightMechanics.Register(_game.Mechanics);
                        eye = new Vector3(-0.1f, 2.4f, -10.5f);
                        at = new Vector3(-0.1f, 1f, 0.6f);
                        _made.Add(_game.Mechanics.Spawn("hider", TestKit.At(_game, new Vector3(-3.1f, 0f, -0.4f), "spots=-3.4:6", 200f)));
                        _made.Add(_game.Mechanics.Spawn("campfire", TestKit.At(_game, new Vector3(-1.5f, 0f, 1f), "")));
                        _made.Add(_game.Mechanics.Spawn("hooded", TestKit.At(_game, new Vector3(0.7f, 0f, 0f), "roam=0", 180f)));
                        _made.Add(_game.Mechanics.Spawn("saucer", TestKit.At(_game, new Vector3(3.2f, 0f, 4.5f), "")));
                        var holder = Holder("zuca");
                        holder.transform.position = new Vector3(2.6f, 0f, -0.3f);
                        holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                        zuca = ZucaLook.Build(holder.transform);
                    }
                    if (zuca != null)
                    {
                        if (f < frames + 5 * VideoFps) zuca.Idle(Time.time); else zuca.Wave(Time.time);
                        // Aos 15 s a criança chega no encapuzado: a capa voa e o coelho aparece.
                        if (f == frames + 5 * VideoFps) _player.Body.position = new Vector3(1f, 0f, -0.2f);
                    }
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

        // Chefão como Boss.BuildLook monta: visual do bicho, coroa, tamanho de chefe, olhando a câmera.
        private BaddieLook Boss((string name, string look, float scale, Color tint) b, out GameObject root)
        {
            root = Holder("boss-" + b.name);
            root.transform.localScale = Vector3.one * b.scale;
            var look = BaddieLook.Build(root.transform, b.look, b.tint);
            if (b.look != "boss") look.AddCrown(0.55f);
            look.Heavy();
            // O robô tem a cara chapada na caixa: virar a cabeça para a câmera afunda meio rosto (já era assim), então olha em frente.
            if (b.look != "robot") look.Watch(_cam.transform, null);
            return look;
        }

        // Foco e distância que cabem o que está desenhado debaixo de root numa foto quadrada.
        private static void Frame(Transform root, out Vector3 focus, out float far)
        {
            var box = new Bounds(root.position, Vector3.zero);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) box.Encapsulate(r.bounds);
            focus = box.center;
            far = 1.75f * Mathf.Max(box.size.y, box.size.x * 0.95f, box.size.z * 0.6f) + 0.6f;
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
