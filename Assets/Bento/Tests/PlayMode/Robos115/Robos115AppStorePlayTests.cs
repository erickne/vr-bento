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
            app.Story.Advance(999f);
            yield return new WaitForSeconds(2f);
            var game = app.Game;
            game.Player.Frozen = true;

            // ---------- Ícone: rosto de três quartos, fundo transparente (o degradê entra depois) ----------
            var root = new GameObject("IconRoot").transform;
            root.position = new Vector3(0f, -500f, 0f);
            var avatar = PlayerAvatar.Create(root);
            avatar.transform.localRotation = Quaternion.Euler(0f, 24f, 0f);
            var cgo = new GameObject("IconCamera");
            var cam = cgo.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = false;
            cam.fieldOfView = 26f;   // perspectiva suave: o rosto não distorce
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
            cam.allowMSAA = true; cam.allowHDR = false;
            cam.aspect = 1f;
            var focus = root.position + new Vector3(0f, 0.93f, 0.1f);
            cam.transform.position = focus + new Vector3(0f, 0.04f, 1.8f);
            cam.transform.rotation = Quaternion.LookRotation(focus - cam.transform.position, Vector3.up);
            yield return null;
            var rt = PreviewShot.Create("Icone", IconPx, IconPx, 8);
            PreviewShot.Render(cam, rt, 7f);
            Write(rt, Path.Combine(dir, "icone-robo-2048.pam"), true);
            PreviewShot.Release(rt);
            Object.Destroy(cgo); Object.Destroy(root.gameObject);

            // ---------- Abertura: floresta, robô, Bipe e a nave no meio ----------
            var body = game.Player.Body;
            var start = body.position;
            var fwd = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, fwd);
            var robotAt = start + fwd * 9f - right * 0.5f;   // fora da linha de moedas do nível
            var camPos = start - fwd * 3.2f;
            var toCam = camPos - robotAt; toCam.y = 0f;
            game.Player.Teleport(robotAt, Quaternion.LookRotation(toCam.normalized + right * 0.35f).eulerAngles.y);
            yield return null;
            var ground = robotAt.y;   // o raio para baixo acerta enfeites no alto; o pé do robô é o chão certo
            var shipAt = start + fwd * 9.8f + right * 1.3f;
            shipAt.y = ground;
            var ship = BuildShip(shipAt);
            var bipe = Object.FindFirstObjectByType<Bipe>();
            var gcam = game.Camera.Camera;
            gcam.fieldOfView = 30f;
            gcam.aspect = (float)SplashW / SplashH;
            gcam.transform.position = new Vector3(camPos.x, ground + 1.6f, camPos.z);
            var centre = (robotAt + shipAt) * 0.5f;
            var aim = new Vector3(centre.x, ground + 1.35f, centre.z);
            gcam.transform.rotation = Quaternion.LookRotation(aim - gcam.transform.position, Vector3.up);
            if (bipe != null)
            {
                bipe.transform.position = robotAt + right * 0.4f - fwd * 0.6f + Vector3.up * (ground - robotAt.y + 1.75f);
                foreach (var t in bipe.GetComponentsInChildren<Transform>(true)) if (t.name == "Balloon") t.gameObject.SetActive(false);   // sem balão: nada de HUD
            }
            // Tira do quadro o que é de jogo (setas de missão, porcas do caminho): a imagem da loja não é um HUD.
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                var n = t.name.ToLowerInvariant();
                if (n.Contains("arrow") || n.Contains("marker") || n.Contains("nut") || n.Contains("coin") || n.Contains("pointer") || n.Contains("beacon") || n.Contains("quest") || n.Contains("checkpoint") || n.Contains("zone") || n.Contains("gate") || n.Contains("lever") || n.Contains("goalguide") || n.Contains("compass") || n.Contains("movetrail") || n.Contains("footprints"))
                t.gameObject.SetActive(false);
            }
            var srt = PreviewShot.Create("Abertura", SplashW, SplashH, 4);
            var keepTarget = gcam.targetTexture;
            gcam.targetTexture = srt;
            gcam.Render();
            gcam.targetTexture = keepTarget;
            Write(srt, Path.Combine(dir, "splash-2732x2048.ppm"), false);
            PreviewShot.Release(srt);
            Object.Destroy(ship.gameObject);

            Object.Destroy(app.gameObject);
            yield return null; yield return null;
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }

        // A nave do Bipe: a mesma forma da do palco do título (o foguete branco e vermelho).
        private static Transform BuildShip(Vector3 at)
        {
            const float height = 4.5f, radius = 0.9f;
            var white = new Color(0.93f, 0.94f, 0.97f); var red = new Color(0.9f, 0.25f, 0.2f); var glass = new Color(0.35f, 0.75f, 0.95f);
            var ship = new GameObject("Ship").transform;
            ship.position = at;
            ship.rotation = Quaternion.Euler(0f, 200f, -4f);
            Art.Part(PrimitiveType.Cylinder, ship, new Vector3(0f, height * 0.45f, 0f), new Vector3(radius * 2f, height * 0.32f, radius * 2f), white);
            Art.Cone(ship, new Vector3(0f, height * 0.77f, 0f), new Vector3(radius * 2f, height * 0.23f, radius * 2f), red);
            Art.Part(PrimitiveType.Cylinder, ship, new Vector3(0f, height * 0.1f, 0f), new Vector3(radius * 1.3f, height * 0.04f, radius * 1.3f), new Color(0.3f, 0.3f, 0.36f));
            Art.Part(PrimitiveType.Sphere, ship, new Vector3(0f, height * 0.55f, -radius * 0.9f), new Vector3(0.7f, 0.7f, 0.25f), glass);
            for (var i = 0; i < 3; i++)
            {
                var angle = (i * 120f + 60f) * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius * 1.15f + Vector3.up * height * 0.14f;
                var fin = Art.Part(PrimitiveType.Cube, ship, pos, new Vector3(0.18f, height * 0.28f, 0.9f), red);
                fin.transform.localRotation = Quaternion.Euler(0f, i * 120f + 60f, 0f);
            }
            ship.localScale = Vector3.one * 0.62f;
            return ship;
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
