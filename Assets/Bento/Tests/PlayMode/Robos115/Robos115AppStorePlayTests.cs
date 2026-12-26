using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Imagens da loja de aplicativos (cartão 115): ícone 1024 (rosto do robô) e tela de abertura 2732x2048 na floresta.
    /// Só roda com BENTO_APPSTORE_FOTOS=pasta. Grava PAM/PPM no tamanho dobrado ou exato; o script de fotos converte e reduz.
    /// </summary>
    public class Robos115AppStorePlayTests
    {
        private const string Story = "nave-do-bipe";
        private const string Level = "floresta-1";
        private const int IconPx = 2048;                 // renderiza 2x e reduz para 1024
        private const int SplashW = 2732, SplashH = 2048;

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Robos115_loja()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_APPSTORE_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true; Grafico.Tier = Grafico.Level.Completo;
            Abertura107Tela.SetSize(1366, 1024);
            for (var i = 0; i < 6; i++) yield return null;

            var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(Level);
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(2f);
            var game = app.Game;
            game.Player.Frozen = true;

            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var keepShadows = new LightShadows[lights.Length];
            for (var i = 0; i < lights.Length; i++) keepShadows[i] = lights[i].shadows;

            // ---------- Ícone: rosto sorrindo de três quartos, malhas finas, sem sombra projetada (o fundo entra depois) ----------
            for (var i = 0; i < lights.Length; i++) lights[i].shadows = LightShadows.None;
            Shapes.Fine = true;
            var root = new GameObject("IconRoot").transform;
            root.position = new Vector3(0f, -500f, 0f);
            var avatar = PlayerAvatar.Create(root);
            avatar.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            avatar.Portrait();
            Shapes.Fine = false;
            var cgo = new GameObject("IconCamera");
            var cam = cgo.AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 26f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
            cam.allowMSAA = true; cam.allowHDR = false;
            cam.aspect = 1f;
            var focus = root.position + new Vector3(0f, 0.945f, 0.1f);
            cam.transform.position = focus + new Vector3(0f, 0.02f, 1.38f);
            cam.transform.rotation = Quaternion.LookRotation(focus - cam.transform.position, Vector3.up);
            yield return null;
            var rt = PreviewShot.Create("Icone", IconPx, IconPx, 8);
            PreviewShot.Render(cam, rt, 7f);
            Write(rt, Path.Combine(dir, "icone-robo-2048.pam"), true);
            PreviewShot.Release(rt);
            Object.Destroy(cgo); Object.Destroy(root.gameObject);
            for (var i = 0; i < lights.Length; i++) lights[i].shadows = keepShadows[i];

            // ---------- Abertura: palco da floresta do título, com o robô acenando, o Bipe e a nave ----------
            var bipe = Object.FindFirstObjectByType<Bipe>();
            Shapes.Fine = true;
            var stage = TitleStage.Create(null, new[] { new Color(1f, 0.6f, 0.2f), new Color(0.3f, 0.55f, 0.95f), new Color(0.65f, 0.4f, 0.85f) });
            Shapes.Fine = false;
            yield return new WaitForSeconds(2.5f);
            foreach (var t in stage.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Pedestal") || t.name == "BigRobot" || t.name == "Ship" || t.name == "Stars") t.gameObject.SetActive(false);
            var o = stage.transform.position;
            Vector3 At(float x, float y, float z) => o + new Vector3(x, y, z);

            // Fora do quadro tudo o que fica cortado ou solto: lago, vaga-lumes, sombras de bolha, pedra, flores, moita e a árvore cortada na borda.
            foreach (var t in stage.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Pond" || t.name == "Mote" || t.name == "Sombra" || t.name == "rock_smallC" || t.name == "flower_yellowB" || t.name == "plant_bushLargeTriangle" || t.name == "tree_default" || t.name == "mushroom_red" || t.name == "flower_redA" || t.name == "grass_leafs") t.gameObject.SetActive(false);
                if (t.name.StartsWith("tree_") && t.position.z < o.z + 6f) t.gameObject.SetActive(false);   // árvore perto da câmera, cortada na borda
                if (t.name == "Flora") foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // sem sombra de árvore manchando o morro
            }
            foreach (var l in lights)
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(1f, 0.93f, 0.8f);   // luz quente de tarde
                    l.transform.rotation = Quaternion.Euler(38f, 32f, 0f);
                    l.shadows = LightShadows.Soft; l.shadowStrength = 0.6f;
                }

            Shapes.Fine = true;
            var robotRoot = new GameObject("RoboAbertura").transform;
            robotRoot.position = At(0f, 0f, -0.6f);
            var robot = PlayerAvatar.Create(robotRoot);
            robot.transform.localRotation = Quaternion.Euler(0f, 168f, 0f);
            robot.Portrait();
            foreach (var t in robot.GetComponentsInChildren<Transform>()) if (t.name == "ArmR") t.localRotation = Quaternion.Euler(0f, 0f, 158f);
            BuildRocket(At(1.25f, 0f, 0.2f), 18f);
            Shapes.Fine = false;

            var camPos = At(0.1f, 0.6f, -9.9f);
            var bipeAt = At(-0.8f, 1.12f, -0.9f);
            if (bipe != null)
            {
                bipe.transform.position = bipeAt;
                foreach (var t in bipe.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Balloon") t.gameObject.SetActive(false);   // sem balão: nada de HUD
                    if (t.name == "Visual") t.rotation = Quaternion.LookRotation((camPos - bipeAt).normalized);   // de frente para a câmera
                }
            }
            if (bipe != null) BipeHappy(bipe);
            var scam = stage.Camera;
            scam.enabled = false;
            scam.fieldOfView = 24f;   // paisagem: o grupo grande dentro do recorte 2048x946
            scam.aspect = (float)SplashW / SplashH;
            scam.transform.position = camPos;
            scam.transform.rotation = Quaternion.LookRotation(At(0.2f, 1.0f, 0f) - camPos, Vector3.up);
            var seen = new System.Collections.Generic.Dictionary<string, int>();   // lista do que aparece no quadro (para achar coisas soltas)
            var planes = GeometryUtility.CalculateFrustumPlanes(scam);
            foreach (var r in stage.GetComponentsInChildren<Renderer>())
            {
                if (!r.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                var path = r.name; var tt = r.transform.parent;
                while (tt != null && tt != stage.transform) { path = tt.name + "/" + path; tt = tt.parent; }
                var key = path + " @" + r.bounds.center.ToString("F1").Replace(o.ToString("F1"), "") + " sz" + r.bounds.size.ToString("F1");
                seen[key] = seen.TryGetValue(key, out var n) ? n + 1 : 1;
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(planes, r.bounds) || r.bounds.center.y < 6f || r.name == "SkyDome") continue;
                var cp = r.transform.parent != null ? r.transform.parent.name : "";
                Debug.Log("APPSTORE-ALTO " + r.transform.root.name + "/" + cp + "/" + r.name + " " + r.bounds.center + " " + r.bounds.size);
            }
            foreach (var kv in seen) Debug.Log("APPSTORE-VISTO " + kv.Key + " x" + kv.Value);
            var srt = PreviewShot.Create("Abertura", SplashW, SplashH, 4);
            var keepTarget = scam.targetTexture;
            scam.targetTexture = srt;
            scam.Render();
            scam.targetTexture = keepTarget;
            Write(srt, Path.Combine(dir, "splash-2732x2048.ppm"), false);
            PreviewShot.Release(srt);

            Object.Destroy(stage.gameObject);
            Object.Destroy(app.gameObject);
            yield return null; yield return null;
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }

        // Bipe sorrindo como o robô: olhos felizes em arco e sorriso curvo no lugar dos olhos e da boca de sempre.
        private static void BipeHappy(Bipe bipe)
        {
            var cyan = new Color(0f, 0.9f, 0.95f);
            Transform head = null;
            foreach (var t in bipe.GetComponentsInChildren<Transform>(true)) if (t.name == "Head") { head = t; break; }
            if (head == null) return;
            foreach (Transform c in head)
            {
                var p = c.localPosition;
                var eye = Mathf.Abs(Mathf.Abs(p.x) - 0.075f) < 0.01f && Mathf.Abs(p.y - 0.15f) < 0.01f && p.z > 0.15f;
                var mouth = Mathf.Abs(p.x) < 0.01f && p.y > 0.06f && p.y < 0.08f && p.z > 0.15f;
                if (eye || mouth) c.gameObject.SetActive(false);
            }
            Shapes.Fine = true;
            const int dots = 25;
            for (var i = 0; i < dots; i++)
            {
                var t = i / (dots - 1f) * 2f - 1f;
                Shapes.Ball(head, new Vector3(t * 0.05f, 0.062f + 0.026f * t * t, 0.178f), new Vector3(0.016f, 0.016f, 0.01f), cyan);
                for (var s = -1; s <= 1; s += 2)
                    Shapes.Ball(head, new Vector3(s * 0.075f + t * 0.036f, 0.145f + 0.032f * (1f - t * t), 0.178f), new Vector3(0.017f, 0.017f, 0.01f), cyan);
            }
            Shapes.Fine = false;
        }

        // Foguete de brinquedo: cápsula lisa, nariz em cone, vigia redonda com aro, três nadadeiras arredondadas, faixa e bocal.
        // Mesmas peças e mesmo contorno dos personagens; 1,9 m, perto de 1,6 vez o robô.
        private static Transform BuildRocket(Vector3 at, float yaw)
        {
            var white = new Color(0.97f, 0.97f, 0.99f); var red = new Color(0.92f, 0.27f, 0.24f);
            var blue = new Color(0.25f, 0.5f, 0.95f); var glass = new Color(0.35f, 0.72f, 1f);
            var rim = new Color(1f, 0.8f, 0.25f); var dark = new Color(0.3f, 0.3f, 0.38f);
            var root = new GameObject("Foguete").transform;
            root.position = at;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            Shapes.Box(root, new Vector3(0f, 0.82f, 0f), new Vector3(0.56f, 1.25f, 0.56f), 0.28f, white, true);
            Shapes.Spike(root, new Vector3(0f, 1.27f, 0f), 0.63f, 0.29f, red);
            Shapes.Egg(root, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 0.12f, 0.6f), 0f, blue, true);
            Shapes.Ball(root, new Vector3(0f, 0.95f, -0.245f), new Vector3(0.32f, 0.32f, 0.1f), rim, true);
            Shapes.Ball(root, new Vector3(0f, 0.95f, -0.285f), new Vector3(0.23f, 0.23f, 0.08f), glass, true);
            for (var i = 0; i < 3; i++)
            {
                var pivot = new GameObject("Nadadeira" + i).transform;
                pivot.SetParent(root, false);
                pivot.localRotation = Quaternion.Euler(0f, i * 120f, 0f);
                var fin = Shapes.Egg(pivot, new Vector3(0f, 0.3f, 0.34f), new Vector3(0.1f, 0.5f, 0.34f), 0f, red, true);
                fin.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
            }
            Shapes.Limb(root, new Vector3(0f, 0.26f, 0f), 0.17f, 0.14f, 0.2f, dark);
            return root;
        }

        // PAM (com alfa) ou PPM (sem): o ImageMagick lê os dois; o projeto não tem o módulo de conversão de imagem.
        private static void Write(RenderTexture rt, string path, bool alpha)
        {
            var keep = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = keep;
            var px = tex.GetPixels32();
            int w = rt.width, h = rt.height, n = alpha ? 4 : 3;
            using (var file = new FileStream(path, FileMode.Create))
            {
                var header = alpha
                    ? $"P7\nWIDTH {w}\nHEIGHT {h}\nDEPTH 4\nMAXVAL 255\nTUPLTYPE RGB_ALPHA\nENDHDR\n"
                    : $"P6\n{w} {h}\n255\n";
                var hb = System.Text.Encoding.ASCII.GetBytes(header);
                file.Write(hb, 0, hb.Length);
                var row = new byte[w * n];
                for (var y = h - 1; y >= 0; y--)
                {
                    for (var x = 0; x < w; x++)
                    {
                        var p = px[y * w + x];
                        row[x * n] = p.r; row[x * n + 1] = p.g; row[x * n + 2] = p.b;
                        if (alpha) row[x * n + 3] = p.a;
                    }
                    file.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(tex);
        }
    }
}
