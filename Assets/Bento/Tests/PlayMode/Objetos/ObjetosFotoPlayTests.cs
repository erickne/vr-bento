using System.Collections;
using System.Collections.Generic;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos e custo dos objetos com volume (cartão 98), das mesmas câmeras, em três colunas: antes (gráfico completo
    /// com os objetos de antes), depois (completo com os objetos novos) e o nível Off. Só roda com
    /// BENTO_OBJETOS_FOTOS=pasta. BENTO_OBJETOS_FASES troca a lista de fases e BENTO_OBJETOS_COLUNAS a de colunas.
    /// </summary>
    public class ObjetosFotoPlayTests
    {
        private const int Width = 1600, Height = 900;
        private const int Samples = 4;
        private const int TimedFrames = 30;
        private const float TallM = 2f;            // m: enfeite alto (árvore, torre) para a vista de perto
        private const string DefaultLevels = "floresta-1,deserto-1,gelo-1,caverna-4,vulcao-1,nuvens-1,pantano-1,montanha-1";

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Objetos_fotos_e_custo()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var list = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_FASES");
            if (string.IsNullOrEmpty(list)) list = DefaultLevels;
            // BENTO_OBJETOS_COLUNAS=depois refaz só essas colunas (antes, depois, off, leve, medio).
            var only = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_COLUNAS");
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked; var keepOff = Objetos.Off;
            Grafico.Locked = true;
            var story = "nave-do-bipe";
            var columns = new[]
            {
                (Grafico.Level.Completo, true, "antes"), (Grafico.Level.Completo, false, "depois"),
                (Grafico.Level.Off, false, "off"), (Grafico.Level.Leve, false, "leve"), (Grafico.Level.Medio, false, "medio"),
            };

            foreach (var entry in list.Split(','))
            {
                var level = entry.Trim();
                if (level.Length == 0) continue;
                foreach (var (tier, off, tag) in columns)
                {
                    if (!string.IsNullOrEmpty(only) && System.Array.IndexOf(only.Split(','), tag) < 0) continue;
                    Grafico.Tier = tier;
                    Objetos.Off = off;
                    var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(level);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(2f);
                    var game = app.Game;
                    var fx = game.LevelRoot.GetComponent<GraficoLevel>();
                    for (var t = 0f; tier != Grafico.Level.Off && fx != null && !fx.Baked && t < 20f; t += Time.deltaTime) yield return null;
                    yield return new WaitForSeconds(1f);
                    game.Player.Frozen = true;
                    yield return new WaitForSeconds(0.3f);
                    var cam = game.Camera.Camera;
                    var views = Views(game);
                    if (tag != "leve" && tag != "medio")
                        for (var i = 0; i < views.Count; i++) Shoot(cam, views[i], Path.Combine(dir, $"{level}-{i}-{tag}.ppm"), Width, Height);
                    var keepPos = cam.transform.position; var keepRot = cam.transform.rotation;
                    for (var i = 0; i < 2; i++)
                    {
                        cam.transform.SetPositionAndRotation(views[i].eye, Quaternion.LookRotation(views[i].at - views[i].eye));
                        var meter = StyleMeter.Measure(game.LevelRoot);
                        Debug.Log($"OBJETOS {level} {tag} vista{i}: pecas={meter.Renderers} triangulos={meter.Triangles} materiais={meter.Materials} malhas={meter.Meshes} {Cost(cam)}");
                    }
                    cam.transform.SetPositionAndRotation(keepPos, keepRot);
                    game.Player.Frozen = false;
                    Object.Destroy(app.gameObject);
                    yield return null;
                    yield return null;
                }
            }
            Grafico.Tier = keepTier; Grafico.Locked = keepLock; Objetos.Off = keepOff;
        }

        private const int VideoWidth = 854, VideoHeight = 480, VideoFps = 30;
        private const float VideoSeconds = 10f;
        private const float SampleStepM = 1.5f;     // m entre as peças da amostra
        private const float SampleSquashS = 2.5f;   // s entre os pisões de mentira na caixa da amostra

        /// <summary>
        /// Vídeo de antes e depois (terceira volta: foto não mostra movimento). Só roda com BENTO_OBJETOS_VIDEO=pasta;
        /// grava os quadros em pasta/fase-antes e pasta/fase-depois (o script video.sh junta os dois lado a lado).
        /// BENTO_OBJETOS_FASES: fases (padrão floresta-1). BENTO_OBJETOS_ALVO=a,b: um vídeo por alvo, enquadrando o
        /// objeto com esse nome mais perto da criança (pastas fase-alvo-antes e fase-alvo-depois). BENTO_OBJETOS_VISTA=0..4: uma das vistas das fotos (padrão 0, a câmera do jogo).
        /// BENTO_OBJETOS_ANDA=1: a criança anda para a frente (com a vista 0). BENTO_OBJETOS_SEGUNDOS: duração (padrão 10).
        /// BENTO_OBJETOS_AMOSTRA=1: monta e filma uma fileira com as formas macias e os tipos de vida.
        /// </summary>
        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Objetos_video()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_VIDEO");
            if (string.IsNullOrEmpty(dir)) yield break;
            var list = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_FASES");
            if (string.IsNullOrEmpty(list)) list = "floresta-1";
            var targetName = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_ALVO");
            int.TryParse(System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_VISTA"), out var viewIndex);
            var walk = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_ANDA") == "1";
            var sample = System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_AMOSTRA") == "1";
            if (!float.TryParse(System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_SEGUNDOS"), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var seconds) || seconds <= 0f) seconds = VideoSeconds;
            // BENTO_OBJETOS_ORBITA=120 dá a volta de 120 graus em torno do alvo durante o vídeo; BENTO_OBJETOS_ANGULO é
            // de onde ela começa (0 = câmera do lado +z do alvo, 180 = do lado -z).
            float.TryParse(System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_ORBITA"), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var orbitDeg);
            // BENTO_OBJETOS_RECUO=1.6 afasta a câmera da volta (construção alta com pás ou velas não cabe no enquadre padrão).
            if (!float.TryParse(System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_RECUO"), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var back) || back <= 0f) back = 1f;
            float.TryParse(System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_ANGULO"), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var orbitFrom);
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked; var keepOff = Objetos.Off;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            var story = "nave-do-bipe";
            var orbits = new System.Collections.Generic.Dictionary<string, Bounds>();
            foreach (var entry in list.Split(','))
            {
                var level = entry.Trim();
                if (level.Length == 0) continue;
                foreach (var (off, tag) in new[] { (true, "antes"), (false, "depois") })
                {
                    Objetos.Off = off;
                    var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
                    yield return null;
                    app.Play(0, ViewMode.Screen);
                    app.Enter(level);
                    app.Story.Advance(999f); app.Opening.Advance(999f);
                    yield return new WaitForSeconds(3f);
                    var game = app.Game;
                    var cam = game.Camera.Camera;
                    var input = new ScriptedInput();
                    if (walk) game.Input = input; else game.Player.Frozen = true;
                    yield return new WaitForSeconds(0.3f);
                    var p = game.Player.Center;
                    var view = Views(game)[Mathf.Clamp(viewIndex, 0, 4)];
                    Balanco squash = null;
                    var orbit = new Bounds(); var orbiting = false;
                    // Um vídeo por alvo (BENTO_OBJETOS_ALVO=hut,fence): pastas fase-alvo-antes e fase-alvo-depois.
                    var targets = string.IsNullOrEmpty(targetName) || sample ? new[] { "" } : targetName.Split(',');
                    foreach (var wanted in targets)
                    {
                        var name = wanted.Trim();
                        if (sample)
                        {
                            var row = Sample(game, cam, out squash);
                            view = Frame(Box(row), row.position - Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 4f);
                        }
                        else if (name.Length > 0)
                        {
                            // O objeto com esse nome exato mais perto da criança; se não há, o primeiro que contém o texto.
                            Transform target = null; var best = float.MaxValue;
                            foreach (var t in game.LevelRoot.GetComponentsInChildren<Transform>())
                            {
                                if (t == game.LevelRoot || t.GetComponentInChildren<Renderer>() == null) continue;
                                var exact = string.Equals(t.name, name, System.StringComparison.OrdinalIgnoreCase);
                                if (!exact && t.name.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                                var d = (t.position - p).sqrMagnitude + (exact ? 0f : 1e6f);
                                if (d < best) { best = d; target = t; }
                            }
                            if (target == null) { Debug.LogWarning($"OBJETOS video: nenhum objeto com '{name}' no nome em {level}"); continue; }
                            view = Frame(Box(target), p);
                            // A volta do "depois" usa a caixa do "antes": o alvo novo pode ser maior e a câmera ficaria em outro lugar.
                            if (!orbits.TryGetValue(level + name, out orbit)) orbits[level + name] = orbit = Box(target);
                            orbiting = orbitDeg != 0f;
                            if (System.Environment.GetEnvironmentVariable("BENTO_OBJETOS_PERTO") == "1")
                            {
                                // A criança vai para perto do alvo: a fumaça e os outros efeitos só saem perto da câmera do
                                // jogo, e o robô ao lado dá a escala.
                                var side = (orbitFrom + orbitDeg * 0.35f) * Mathf.Deg2Rad;
                                var spot = orbit.center + new Vector3(Mathf.Sin(side), 0f, Mathf.Cos(side)) * (Mathf.Max(orbit.extents.x, orbit.extents.z) + NearM);
                                spot.y = target.position.y + 0.3f;
                                game.Player.Teleport(spot, 0f);
                                yield return new WaitForSeconds(4f);
                            }
                        }
                        var folder = Path.Combine(dir, name.Length > 0 ? $"{level}-{name}-{tag}" : $"{level}-{tag}");
                        Directory.CreateDirectory(folder);
                        // Passo fixo: as duas gravações têm os mesmos instantes, quadro a quadro.
                        Time.captureFramerate = VideoFps;
                        var frames = Mathf.RoundToInt(seconds * VideoFps);
                        var squashEvery = Mathf.RoundToInt(SampleSquashS * VideoFps);
                        for (var f = 0; f < frames; f++)
                        {
                            if (walk) input.Held = new InputFrame { Move = new Vector2(0f, 0.55f) };
                            if (squash != null && f % squashEvery == squashEvery / 2) squash.Squash();
                            yield return null;
                            var shot = walk && viewIndex == 0 && !sample && name.Length == 0
                                ? (cam.transform.position, cam.transform.position + cam.transform.forward) : view;
                            if (orbiting)
                            {
                                var angle = (orbitFrom + orbitDeg * f / Mathf.Max(1, frames - 1)) * Mathf.Deg2Rad;
                                var reach = Mathf.Max(orbit.size.x, orbit.size.z) * OrbitReach * back;
                                var eye = orbit.center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * reach + Vector3.up * (orbit.extents.y * OrbitLift);
                                shot = (eye, orbit.center);
                            }
                            Shoot(cam, shot, Path.Combine(folder, $"f{f:0000}.ppm"), VideoWidth, VideoHeight);
                        }
                        Time.captureFramerate = 0;
                    }
                    Time.captureFramerate = 0;
                    game.Player.Frozen = false;
                    Object.Destroy(app.gameObject);
                    yield return null;
                    yield return null;
                }
            }
            Time.captureFramerate = 0;
            Grafico.Tier = keepTier; Grafico.Locked = keepLock; Objetos.Off = keepOff;
        }

        // Fileira de amostra na frente da criança: com a vida ligada, as formas macias e um tipo de movimento em cada;
        // com ela desligada (o "antes"), as mesmas peças com os primitivos de sempre. É o modelo de como usar o Vida.On.
        private const float NearM = 2.5f;         // m do alvo até onde a criança fica com BENTO_OBJETOS_PERTO=1
        private const float OrbitReach = 1.25f;   // distância da câmera na volta, em tamanhos do alvo
        private const float OrbitLift = 0.35f;    // altura da câmera na volta, em meias alturas do alvo acima do meio

        private static Transform Sample(GameContext game, Camera cam, out Balanco squash)
        {
            squash = null;
            var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var side = Vector3.Cross(Vector3.up, forward);
            var p = game.Player.Center + forward * 4f;
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) p = hit.point;
            var row = new GameObject("VidaAmostra").transform;
            row.SetParent(game.LevelRoot, false);
            row.SetPositionAndRotation(p, Quaternion.LookRotation(-forward));
            Color wood = new Color(0.62f, 0.42f, 0.24f), red = new Color(0.85f, 0.2f, 0.2f), green = new Color(0.3f, 0.7f, 0.3f);
            Color clay = new Color(0.8f, 0.45f, 0.3f), gold = new Color(1f, 0.8f, 0.2f), wall = new Color(0.9f, 0.85f, 0.7f), pink = new Color(1f, 0.5f, 0.7f);
            Transform Slot(int i, string name)
            {
                var slot = new GameObject(name).transform;
                slot.SetParent(row, false);
                slot.localPosition = Vector3.right * ((i - 3.5f) * SampleStepM);
                return slot;
            }
            var crate = Slot(0, "caixa"); var flag = Slot(1, "bandeira"); var pot = Slot(2, "vaso"); var blob = Slot(3, "bicho");
            var ring = Slot(4, "aro"); var house = Slot(5, "casa"); var bush = Slot(6, "moita"); var jelly = Slot(7, "gelatina");
            if (!Vida.On)
            {
                Art.Part(PrimitiveType.Cube, crate, Vector3.up * 0.4f, Vector3.one * 0.8f, wood);
                Art.Part(PrimitiveType.Cylinder, flag, Vector3.up * 0.7f, new Vector3(0.1f, 0.7f, 0.1f), wood);
                Art.Part(PrimitiveType.Cube, flag, new Vector3(0.4f, 1.15f, 0f), new Vector3(0.8f, 0.5f, 0.04f), red);
                Art.Part(PrimitiveType.Cylinder, pot, Vector3.up * 0.3f, new Vector3(0.6f, 0.3f, 0.6f), clay);
                Art.Part(PrimitiveType.Sphere, blob, Vector3.up * 0.35f, new Vector3(0.9f, 0.7f, 0.9f), green);
                Art.Part(PrimitiveType.Cylinder, ring, Vector3.up * 0.8f, new Vector3(0.6f, 0.06f, 0.6f), gold);
                Art.Part(PrimitiveType.Cube, house, Vector3.up * 0.35f, new Vector3(1f, 0.7f, 0.9f), wall);
                Art.Cone(house, Vector3.up * 0.7f, new Vector3(1.3f, 0.6f, 1.2f), red);
                Art.Part(PrimitiveType.Cylinder, bush, Vector3.up * 0.7f, new Vector3(0.5f, 0.7f, 0.5f), green);
                Art.Part(PrimitiveType.Cube, jelly, Vector3.up * 0.3f, Vector3.one * 0.6f, pink);
                return row;
            }
            // Caixa macia num filho só de desenho, com o Balanco: o colisor (se tivesse) ficaria em "caixa".
            var crateVisual = new GameObject("Visual").transform;
            crateVisual.SetParent(crate, false);
            Art.Soft(RoundMesh.SoftBox(Vector3.one * 0.8f, 0.12f), crateVisual, Vector3.up * 0.4f, wood);
            squash = Balanco.On(crateVisual);
            // Poste de cápsula e bandeira de pano com onda.
            Art.Soft(RoundMesh.Capsule(0.06f, 1.5f), flag, Vector3.zero, wood);
            Vida.Mark(Art.Soft(RoundMesh.Cloth(0.8f, 0.5f), flag, new Vector3(0.05f, 1.15f, 0f), red), Vida.Kind.Cloth, 0.07f);
            // Vaso de torno.
            Art.Soft(RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.34f, 0.25f), new Vector2(0.3f, 0.5f),
                new Vector2(0.22f, 0.58f), new Vector2(0.27f, 0.64f), new Vector2(0.27f, 0.64f), new Vector2(0.2f, 0.64f), new Vector2(0.16f, 0.4f), new Vector2(0f, 0.4f) }), pot, Vector3.zero, clay);
            // Bicho que respira, aro que gira, moita no vento, gelatina que treme.
            Vida.Mark(Art.Soft(RoundMesh.Dome(0.45f, 0.7f), blob, Vector3.zero, green), Vida.Kind.Breathe, 0.04f);
            var torus = Art.Soft(RoundMesh.Torus(0.24f, 0.08f), ring, Vector3.up * 0.8f, gold);
            torus.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Vida.Mark(torus, Vida.Kind.SpinBob, 0.08f);
            Vida.Mark(Art.Soft(RoundMesh.Capsule(0.3f, 1.4f), bush, Vector3.zero, green, false), Vida.Kind.Sway, 0.18f);
            Vida.Mark(Art.Soft(RoundMesh.SoftBox(Vector3.one * 0.6f, 0.2f, 3), jelly, Vector3.up * 0.3f, pink), Vida.Kind.Wobble, 0.04f);
            // Casinha: paredes de caixa macia e telhado de duas águas, juntas numa malha por material.
            Art.Soft(RoundMesh.SoftBox(new Vector3(1f, 0.7f, 0.9f), 0.08f), house, Vector3.up * 0.35f, wall, false);
            Art.Soft(RoundMesh.Roof(1.3f, 0.55f, 1.2f), house, Vector3.up * 0.7f, red, false);
            Art.Merge(house, "amostra-casa");
            foreach (var filter in row.GetComponentsInChildren<MeshFilter>())
                Debug.Log($"OBJETOS amostra {filter.transform.parent.name}/{filter.name}: triangulos={filter.sharedMesh.triangles.Length / 3} vertices={filter.sharedMesh.vertexCount}");
            return row;
        }

        private static Bounds Box(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(root.position, Vector3.one);
            for (var i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        // Vista de perto de uma caixa, do lado de quem está em p; se desse lado há parede na frente, roda em volta
        // até achar um lado livre.
        private static (Vector3 eye, Vector3 at) Frame(Bounds box, Vector3 p)
        {
            var from = Vector3.ProjectOnPlane(p - box.center, Vector3.up);
            from = from.sqrMagnitude < 0.01f ? Vector3.back : from.normalized;
            var size = Mathf.Max(box.size.y, box.size.x, box.size.z);
            var far = Mathf.Max(2.6f, size * 1.5f);
            var eye = box.center + from * far + Vector3.up * Mathf.Max(0.7f, size * 0.35f);
            for (var k = 0; k < 12; k++)
            {
                // 0, +30, -30, +60, -60... graus em volta do objeto.
                var turn = Quaternion.Euler(0f, (k + 1) / 2 * 30f * (k % 2 == 0 ? -1f : 1f), 0f);
                var tried = box.center + turn * from * far + Vector3.up * Mathf.Max(0.7f, size * 0.35f);
                var toward = box.center - tried;
                if (Physics.Raycast(tried, toward.normalized, toward.magnitude - size * 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.CheckSphere(tried, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                eye = tried;
                break;
            }
            return (eye, box.center);
        }

        // Câmera do jogo, o enfeite alto mais perto, o enfeite médio mais perto, a parede mais perto e a criança de cima.
        private static List<(Vector3 eye, Vector3 at)> Views(GameContext game)
        {
            var cam = game.Camera.Camera.transform;
            var p = game.Player.Center;
            var forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.5f) forward = Vector3.forward;
            // A parede de chão mais perto: procura em roda, a 1 m de altura.
            var wall = forward; var best = 30f;
            for (var a = 0; a < 16; a++)
            {
                var d = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward;
                if (Physics.Raycast(p + Vector3.up * 0.8f, d, out var hit, best, ~0, QueryTriggerInteraction.Ignore) && (hit.collider.name == "Sides" || hit.collider.name == "Border") && hit.distance > 3f)
                { best = hit.distance; wall = d; }
            }
            var foot = p + wall * best;
            var wallSide = Vector3.Cross(Vector3.up, wall);
            return new List<(Vector3, Vector3)>
            {
                (cam.position, cam.position + cam.forward),
                Close(game, p, TallM, 99f),
                Close(game, p, 0.7f, TallM),
                (foot - wall * 5.5f + wallSide * 3f + Vector3.up * 1.7f, foot + Vector3.up * 1.6f - wallSide * 1.5f),
                (p + new Vector3(0f, 16f, -16f), p + forward * 2f),
            };
        }

        // Vista de perto do enfeite do cenário mais perto da criança com altura entre min e max.
        private static (Vector3 eye, Vector3 at) Close(GameContext game, Vector3 p, float min, float max)
        {
            var scenery = game.LevelRoot.Find("Scenery");
            var found = false; var bestD = float.MaxValue; var box = new Bounds();
            if (scenery != null)
                foreach (Transform child in scenery)
                {
                    if (child.name == "Cloud" || child.name == "Rainbow") continue;
                    var renderers = child.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0) continue;
                    var b = renderers[0].bounds;
                    for (var i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                    if (b.size.y < min || b.size.y >= max || b.size.y > 12f) continue;
                    var d = (b.center - p).sqrMagnitude;
                    if (d < bestD) { bestD = d; box = b; found = true; }
                }
            if (!found) return (p + new Vector3(3f, 2f, -4f), p);
            var from = Vector3.ProjectOnPlane(p - box.center, Vector3.up);
            from = from.sqrMagnitude < 0.01f ? Vector3.back : from.normalized;
            var size = Mathf.Max(box.size.y, box.size.x, box.size.z);
            var eye = box.center + from * Mathf.Max(2.2f, size * 1.25f) + Vector3.Cross(Vector3.up, from) * size * 0.35f + Vector3.up * (size * 0.15f);
            return (eye, box.center);
        }

        // Tempo médio de um quadro da câmera: só a CPU do Render() e com a placa de vídeo terminando
        // (lê um ponto de volta a cada quadro).
        private static string Cost(Camera camera)
        {
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = Samples };
            var keep = camera.targetTexture;
            camera.targetTexture = target;
            var probe = new Texture2D(1, 1, TextureFormat.RGB24, false);
            camera.Render();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < TimedFrames; i++) camera.Render();
            var cpu = watch.Elapsed.TotalMilliseconds / TimedFrames;
            RenderTexture.active = target;
            probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            watch.Restart();
            for (var i = 0; i < TimedFrames; i++)
            {
                camera.Render();
                RenderTexture.active = target;
                probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            }
            var gpu = watch.Elapsed.TotalMilliseconds / TimedFrames;
            RenderTexture.active = null;
            camera.targetTexture = keep;
            Object.Destroy(probe);
            target.Release();
            Object.Destroy(target);
            return $"cpu={cpu:0.00}ms comgpu={gpu:0.00}ms";
        }

        private static void Shoot(Camera camera, (Vector3 eye, Vector3 at) view, string path, int width, int height)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation;
            t.position = view.eye;
            t.rotation = Quaternion.LookRotation(view.at - view.eye);
            var target = new RenderTexture(width, height, 24) { antiAliasing = Samples };
            camera.targetTexture = target;
            camera.aspect = width / (float)height;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            camera.targetTexture = null;
            camera.ResetAspect();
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
                        var c = pixels[y * width + x];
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
