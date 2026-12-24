using System.Collections;
using System.IO;
using System.Text;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Só com BENTO_ISHOT=pasta (cartão 81): fotos dos vilões representativos em seis jeitos e a conta de peças e
    /// triângulos de todos os tipos. BENTO_ITAG dá o sufixo. Os comandos novos são chamados por reflexão, para a mesma
    /// folha rodar antes e depois da mudança.
    /// </summary>
    public class InimigosSobrasFotoPlayTests
    {
        private const int Size = 200;
        private static readonly string[] Types = { "hopper", "charger", "crab", "knight", "tower", "pickpocket", "thief", "diver", "boss", "yeti" };

        private string _dir, _tag;
        private Camera _cam;
        private Transform _target;

        [UnityTest]
        public IEnumerator Inimigos_sobras_fotos()
        {
            _dir = System.Environment.GetEnvironmentVariable("BENTO_ISHOT");
            if (string.IsNullOrEmpty(_dir)) { Assert.Pass("só com BENTO_ISHOT"); yield break; }
            _tag = System.Environment.GetEnvironmentVariable("BENTO_ITAG") ?? "x";
            Directory.CreateDirectory(_dir);
            var game = TestKit.Game(out var player, out _, new Vector3(0f, 0f, -60f));
            LookSetup.Apply(game, LevelTheme.For("forest"), game.LevelRoot);
            var floor = TestKit.Floor(200f);
            floor.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.55f, 0.8f, 0.4f));
            _cam = new GameObject("ShotCam").AddComponent<Camera>();
            _cam.fieldOfView = 35f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.62f, 0.8f, 0.95f);
            _target = new GameObject("Alvo").transform;
            File.WriteAllText(Path.Combine(_dir, $"custo-{_tag}.txt"), InimigosCusto.Table());

            foreach (var type in Types)
            {
                var root = new GameObject(type).transform;
                Build(root, type, out var look, out var villain, out var h);
                var d = h * 1.5f + 1f;
                // 0: parado olhando a criança à direita, na frente.
                _target.position = new Vector3(2.4f, h * 0.6f, 2.4f);
                Watch(look, villain);
                yield return Settle(1.0f);
                Shoot($"{type}-0", root.position, h, d);
                // 1: andando.
                root.rotation = Quaternion.Euler(0f, 90f, 0f);
                _target.position = new Vector3(6f, h * 0.6f, 3f);
                yield return Move(root, look, 1.6f, 0.9f, false);
                Shoot($"{type}-1", root.position, h, d, 60f);
                Home(root, look);
                yield return Settle(0.3f);
                // 2: aviso, no fundo da antecipação.
                _target.position = new Vector3(0f, h * 0.5f, 4f);
                look?.Warn();
                villain?.Warn();
                Call(look, "SetWindup", true);
                yield return Settle(0.3f);
                Shoot($"{type}-2", root.position, h, d, -60f);
                Call(look, "SetWindup", false);
                yield return Settle(0.9f);
                // 3: janela de fraqueza (a seta amarela acesa).
                if (look != null && (type == "boss" || type == "yeti")) { look.Heavy(); look.SetWeak(true); }
                Call(look, "SetWinded", true);
                yield return Settle(0.8f);
                Shoot($"{type}-3", root.position, h, d);
                if (look != null) look.SetWeak(false);
                Call(look, "SetWinded", false);
                yield return Settle(0.4f);
                // 4: fugindo (ladrões), recuando (perna-de-pau), ou olhando para cima e para o outro lado.
                if (type == "pickpocket" || type == "thief") yield return Flee(root, look, villain, h);
                else if (type == "tower") yield return Back(root, look, h);
                else
                {
                    _target.position = new Vector3(-2f, h + 2.5f, 1.5f);
                    yield return Settle(0.8f);
                }
                Shoot($"{type}-4", root.position, h, d, type == "tower" ? -60f : type == "pickpocket" || type == "thief" ? 60f : -25f);
                Home(root, look);
                Call(look, "SetFleeing", false);
                Call(look, "SetCarrying", false);
                villain?.SetFleeing(false);
                // 5: pego (na bolha, indo para a mochila).
                look?.SetEyesClosed(true);
                look?.SetBubble(true);
                Call(look, "SetCaptured", true);
                villain?.SetEyesClosed(true);
                var bubble = VillainLook.BuildBubble(root, Mathf.Max(1.3f, h * 0.95f), h * 0.45f);
                root.position = Vector3.up * 0.4f;
                yield return Settle(0.6f);
                Shoot($"{type}-5", root.position, h, d);
                Object.Destroy(bubble);
                Object.Destroy(root.gameObject);
                yield return null;
            }

            Object.Destroy(_target.gameObject);
            Object.Destroy(_cam.gameObject);
            Object.Destroy(floor);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        private static void Build(Transform root, string type, out BaddieLook look, out VillainLook villain, out float h)
        {
            look = null;
            villain = null;
            if (type == "thief")
            {
                var model = new GameObject("Model").transform;
                model.SetParent(root, false);
                model.localScale = Vector3.one * 0.7f;
                villain = VillainLook.Build(model, "hooded");
                h = villain.HeightM * 0.7f;
                return;
            }
            look = type == "pickpocket" ? BaddieLook.Build(root, "monkey", new Color(0.55f, 0.3f, 0.75f)) : BaddieLook.Build(root, type);
            if (type == "yeti")
            {
                if (!Call(look, "AddCrown", 0.55f)) BaddieLook.BuildCrown(root, look.HeightM + 0.02f, 0.55f);
            }
            if (type == "pickpocket") { var held = look.Get("Held"); if (held != null) held.gameObject.SetActive(false); }
            h = look.HeightM;
        }

        private void Watch(BaddieLook look, VillainLook villain)
        {
            look?.Watch(_target, null);
            villain?.LookAt(_target);
        }

        private static void Home(Transform root, BaddieLook look)
        {
            root.rotation = Quaternion.identity;
            root.position = Vector3.zero;
            look?.Drive(0f);
        }

        // Chama um comando novo do visual, se existir (antes da mudança não existe). Verdadeiro se chamou.
        private static bool Call(object target, string name, object arg)
        {
            if (target == null) return false;
            var m = target.GetType().GetMethod(name, new[] { arg.GetType() });
            if (m == null) return false;
            m.Invoke(target, new[] { arg });
            return true;
        }

        private static void Drive(BaddieLook look, float mps, bool backward)
        {
            if (look == null) return;
            var m = typeof(BaddieLook).GetMethod("Drive", new[] { typeof(float), typeof(bool) });
            if (m != null) m.Invoke(look, new object[] { mps, backward });
            else look.Drive(mps);
        }

        private static IEnumerator Settle(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        private static IEnumerator Move(Transform root, BaddieLook look, float speed, float seconds, bool backward)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                root.position += Vector3.right * speed * Time.deltaTime;
                Drive(look, speed, backward);
                yield return null;
            }
        }

        // Ladrão fugindo para +X com a criança atrás (em -X).
        private IEnumerator Flee(Transform root, BaddieLook look, VillainLook villain, float h)
        {
            root.rotation = Quaternion.Euler(0f, 90f, 0f);
            _target.position = new Vector3(-3f, h * 0.6f, 0.5f);
            Call(look, "SetFleeing", true);
            Call(look, "SetCarrying", true);
            villain?.SetFleeing(true);
            for (var t = 0f; t < 1f; t += Time.deltaTime)
            {
                root.position += Vector3.right * 3.4f * Time.deltaTime;
                _target.position += Vector3.right * 3.4f * Time.deltaTime;
                Drive(look, 3.4f, false);
                yield return null;
            }
        }

        // Perna-de-pau recuando de costas: olha para -X e anda para +X.
        private IEnumerator Back(Transform root, BaddieLook look, float h)
        {
            root.rotation = Quaternion.Euler(0f, -90f, 0f);
            _target.position = new Vector3(-5f, 1f, 0f);
            for (var t = 0f; t < 0.85f; t += Time.deltaTime)
            {
                root.position += Vector3.right * 1.8f * Time.deltaTime;
                _target.position += Vector3.right * 1.8f * Time.deltaTime;
                Drive(look, 1.8f, true);
                yield return null;
            }
        }

        // Câmera olhando at + meia altura, de um ângulo (yaw em graus a partir da frente do mundo).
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
            using (var file = new FileStream(Path.Combine(_dir, $"{name}-{_tag}.ppm"), FileMode.Create))
            {
                var header = Encoding.ASCII.GetBytes($"P6\n{Size} {Size}\n255\n");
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
            Object.Destroy(target);
        }
    }

    /// <summary>Conta de peças (renderers) e triângulos de cada tipo de vilão (cartão 81).</summary>
    public static class InimigosCusto
    {
        /// <summary>Todos os tipos do BaddieLook, mais o ladrão (encapuzado).</summary>
        public static readonly string[] All =
        {
            "giant", "tower", "hopper", "charger", "cannon", "monkey", "bomber", "crab", "mole", "ghost", "twins", "twin",
            "roller", "snowman", "boss", "diver", "flock", "owl", "bat", "bee", "dragonfly", "gull", "vulture", "balloonist",
            "flyfish", "magma", "penguin", "sandshark", "stormcloud", "spider", "puffer", "knight", "mimic", "whistler",
            "medic", "beaver", "sumo", "popper", "tossers", "stack", "blower", "centipede", "segment", "octopus", "golem",
            "cloudwhale", "yeti", "sandworm", "firefly", "duo", "robot", "slime", "thief",
        };

        /// <summary>Renderers e triângulos de um visual montado (inclui peças escondidas).</summary>
        public static void Measure(GameObject root, out int renderers, out int triangles)
        {
            renderers = root.GetComponentsInChildren<Renderer>(true).Length;
            triangles = 0;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null) triangles += f.sharedMesh.triangles.Length / 3;
        }

        /// <summary>Monta um tipo, mede e destrói.</summary>
        public static void Of(string type, out int renderers, out int triangles)
        {
            var root = new GameObject("Custo");
            if (type == "thief") VillainLook.Build(root.transform, "hooded");
            else BaddieLook.Build(root.transform, type);
            Measure(root, out renderers, out triangles);
            Object.DestroyImmediate(root);
        }

        // Cabeça do tipo (reflexão: antes do cartão 81 não existe): neck, neckless ou none.
        private static string HeadOf(string type)
        {
            if (type == "thief") return "neck";
            var root = new GameObject("Cabeca");
            var look = BaddieLook.Build(root.transform, type);
            var head = typeof(BaddieLook).GetProperty("Head")?.GetValue(look) as Transform;
            var neckless = typeof(BaddieLook).GetProperty("Neckless")?.GetValue(look) is bool b && b;
            Object.DestroyImmediate(root);
            return head == null ? "none" : neckless ? "neckless" : "neck";
        }

        /// <summary>Tabela "tipo peças triângulos cabeça", uma linha por tipo.</summary>
        public static string Table()
        {
            var sb = new StringBuilder();
            foreach (var type in All)
            {
                Of(type, out var r, out var t);
                sb.AppendLine($"{type} {r} {t} {HeadOf(type)}");
            }
            return sb.ToString();
        }
    }
}
