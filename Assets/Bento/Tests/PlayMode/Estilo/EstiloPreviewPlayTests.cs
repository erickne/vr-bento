using System.Collections;
using System.Collections.Generic;
using System.IO;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Prévia do estilo (cartão 70): fotografa a fase de amostra como o jogo desenha hoje (A) e com o estilo novo
    /// aplicado por cima das mesmas peças (B), das mesmas câmeras. Só roda com BENTO_PREVIEW=pasta de saída.
    /// </summary>
    public class EstiloPreviewPlayTests
    {
        private const int Width = 1200, Height = 900;   // px de cada foto
        private const int Samples = 4;                  // suavização de borda (a mesma do óculos)

        // Tipos de peça que ganham contorno: personagens, inimigos, coletáveis e objetos de mexer.
        private static readonly HashSet<string> Outlined = new HashSet<string>
        { "Bipe", "Creature", "Villain", "Nut", "Gear", "Collectible", "Spring", "Lever", "Checkpoint", "PushCrate", "Button" };
        private static readonly HashSet<string> Shiny = new HashSet<string> { "Bipe", "Villain", "Spring", "Lever", "Checkpoint" };
        private static readonly HashSet<string> NoContact = new HashSet<string> { "Lava", "Tunnel", "MoodZone", "RopeBridge", "Bridge" };

        [UnityTest]
        public IEnumerator Estilo_previa_antes_e_depois()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_PREVIEW");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);

            var app = GameApp.Create(new MemorySaveStore(), "playground", LevelLoader.Levels("playground"));
            yield return null;
            app.Play(0, ViewMode.Screen);
            var jobs = new[] { ("amostra-visual", "forest", "floresta"), ("amostra-visual-vulcao", "volcano", "vulcao") };
            foreach (var (level, theme, tag) in jobs)
            {
                app.Enter(level);
                app.Story.Advance(999f);
                var game = app.Game;
                game.Player.Teleport(new Vector3(-11f, 0.2f, -4f), 60f);
                yield return new WaitForSeconds(2.5f);
                game.Player.Frozen = true;
                yield return new WaitForSeconds(0.3f);

                var views = Views(game);
                for (var i = 0; i < views.Length; i++) Shoot(game.Camera.Camera, views[i], Path.Combine(dir, $"{tag}-{i}-A.png"));
                Restyle(game, app.transform, theme);
                yield return null;
                yield return null;
                for (var i = 0; i < views.Length; i++) Shoot(game.Camera.Camera, views[i], Path.Combine(dir, $"{tag}-{i}-B.png"));
                Debug.Log($"PREVIA {tag}: materiais={ToyLook.MaterialCount} malhas={RoundMesh.Cached}");
                game.Player.Frozen = false;
            }
            Object.Destroy(app.gameObject);
        }

        private static (Vector3, Vector3)[] Views(GameContext game)
        {
            var p = game.Player.Body.position;
            return new[]
            {
                (new Vector3(-6f, 17f, -31f), new Vector3(0f, 0f, -2f)),                       // a fase toda
                (new Vector3(-17f, 5f, -15f), new Vector3(-6f, 0.8f, -4f)),                    // floresta, ponte, lava
                (p + new Vector3(2.2f, 1.5f, -3.4f), p + new Vector3(-0.3f, 0.8f, 0f)),       // personagens de perto
                (new Vector3(-2f, 7f, -20f), new Vector3(12f, 1.5f, -6f)),                     // casa, lagoa, bicho, inimigo
            };
        }

        // Troca o material antigo pelo do estilo, os primitivos pelas malhas arredondadas, acende a luz do bioma
        // e põe sombra de contato sob as peças. Protótipo: no jogo isto vai morar em Art.Paint/Art.Part.
        private static void Restyle(GameContext game, Transform appRoot, string theme)
        {
            Light sun = null;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) sun = light;
            ToyLook.ApplyLight(theme, sun, 0f);

            var block = new MaterialPropertyBlock();
            foreach (var renderer in appRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                var old = renderer.sharedMaterial;
                if (old == null || old.shader == null || old.shader.name != "VrBento/LowPoly") continue;
                if (old.GetFloat("_NoFog") > 0.5f || old.GetFloat("_ZTest") > 7.5f) continue;   // céu e seta do guia
                var owner = OwnerType(renderer.transform, game);
                renderer.GetPropertyBlock(block);
                var calm = !block.isEmpty && block.GetFloat("_Outline") < 0.5f && block.HasFloat("_Outline");
                var outline = Outlined.Contains(owner) && !calm;

                var mats = renderer.sharedMaterials;
                for (var m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null || mats[m].shader.name != "VrBento/LowPoly") continue;
                    var color = mats[m].color;
                    var kind = KindOf(owner, color);
                    var finish = Shiny.Contains(owner) || owner == "Player" ? ToyLook.Finish.Glossy : ToyLook.Finish.Matte;
                    if (owner == "Nut" || owner == "Gear") { color = Palette.Collectible; finish = ToyLook.Finish.Metal; }
                    if ((owner == "Spring" || owner == "Lever") && IsWarm(color)) color = Palette.Interactive;
                    mats[m] = ToyLook.Paint(Palette.Toyify(color), finish, kind, outline || owner == "Player");
                }
                renderer.sharedMaterials = mats;

                var filter = renderer.GetComponent<MeshFilter>();
                var shape = filter != null ? RoundMesh.ShapeOf(filter.sharedMesh) : null;
                if (shape.HasValue)
                {
                    var round = RoundMesh.For(shape.Value, renderer.transform.lossyScale);
                    if (round != null) filter.sharedMesh = round;
                }
            }
            ContactShadows(game, appRoot);
        }

        private static void ContactShadows(GameContext game, Transform appRoot)
        {
            var pieces = new List<Transform>();
            foreach (Transform child in game.LevelRoot) pieces.Add(child);
            pieces.Add(game.Player.Body);
            foreach (var mb in appRoot.GetComponentsInChildren<MonoBehaviour>())
                if (mb.GetType().Name == "Bipe") pieces.Add(mb.transform);
            foreach (var piece in pieces)
            {
                if (NoContact.Contains(OwnerType(piece, game))) continue;
                var renderers = piece.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length == 0 || piece.name == "Tops" || piece.name == "Sides") continue;
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) if (r.enabled && r.name != "ContactShadow") bounds.Encapsulate(r.bounds);
                if (bounds.size.y < 0.1f || bounds.size.x > 9f || bounds.size.z > 9f) continue;
                var from = new Vector3(bounds.center.x, bounds.max.y + 0.2f, bounds.center.z);
                if (!Ground(from, piece, bounds.size.y + 4f, out var ground)) continue;
                if (bounds.min.y - ground.y > 1.5f) continue;   // peça no ar: sombra de contato não faz sentido
                var foot = new Vector2(Mathf.Max(0.6f, bounds.size.x * 1.2f), Mathf.Max(0.6f, bounds.size.z * 1.2f));
                ToyLook.ContactShadow(game.LevelRoot, ground, foot);
            }
        }

        private static bool Ground(Vector3 from, Transform self, float reach, out Vector3 point)
        {
            point = default;
            var best = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(from, Vector3.down, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(self)) continue;
                if (hit.distance < best) { best = hit.distance; point = hit.point; }
            }
            return best < float.MaxValue;
        }

        // Nome do tipo da peça dona do renderer: a mecânica mais próxima, o Bipe, ou "Player".
        private static string OwnerType(Transform t, GameContext game)
        {
            if (t.IsChildOf(game.Player.Body)) return "Player";
            for (var at = t; at != null; at = at.parent)
                foreach (var mb in at.GetComponents<MonoBehaviour>())
                {
                    var name = mb.GetType().Name;
                    if (mb is MechanicBehaviour || name == "Bipe") return name;
                }
            return "";
        }

        private static ToyLook.Kind KindOf(string owner, Color color)
        {
            if (owner == "Creature") return ToyLook.Kind.Fur;
            if (owner == "Player" || Outlined.Contains(owner)) return ToyLook.Kind.Plastic;
            if (owner == "RopeBridge" || owner == "Bridge") return ToyLook.Kind.Wood;
            Color.RGBToHSV(color, out var h, out var s, out var v);
            if (s < 0.18f) return ToyLook.Kind.Stone;
            if (h > 0.02f && h < 0.13f && v < 0.8f) return ToyLook.Kind.Wood;
            if (h > 0.18f && h < 0.45f) return ToyLook.Kind.Leaf;
            return ToyLook.Kind.Plastic;
        }

        private static bool IsWarm(Color color)
        {
            Color.RGBToHSV(color, out var h, out var s, out _);
            return s > 0.3f && h > 0.0f && h < 0.2f;
        }

        private static void Shoot(Camera camera, (Vector3 eye, Vector3 at) view, string path)
        {
            var t = camera.transform;
            var keepPos = t.position; var keepRot = t.rotation; var keepFov = camera.fieldOfView;
            t.position = view.eye;
            t.rotation = Quaternion.LookRotation(view.at - view.eye);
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
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
            t.SetPositionAndRotation(keepPos, keepRot);
            camera.fieldOfView = keepFov;
        }
    }
}
