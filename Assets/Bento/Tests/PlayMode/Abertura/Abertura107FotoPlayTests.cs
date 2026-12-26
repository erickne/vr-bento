using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos das telas de abertura (cartão 107) em cada formato de aparelho: iPad 4:3, iPad 2360x1640, iPhone e 16:9.
    /// Só roda com BENTO_ABERTURA_FOTOS=pasta. BENTO_ABERTURA_TAMANHOS=2048x1536,... troca a lista de tamanhos e
    /// BENTO_ABERTURA_NIVEL=Off|Leve|Medio|Completo o nível do visual (padrão Completo).
    /// </summary>
    public class Abertura107FotoPlayTests
    {
        private const string DefaultSizes = "2048x1536,2360x1640,2532x1170,1920x1080,2520x1080";
        private const string Story = "nave-do-bipe";

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Abertura_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_ABERTURA_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            var sizes = System.Environment.GetEnvironmentVariable("BENTO_ABERTURA_TAMANHOS");
            if (string.IsNullOrEmpty(sizes)) sizes = DefaultSizes;
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true;
            Grafico.Tier = System.Enum.TryParse<Grafico.Level>(System.Environment.GetEnvironmentVariable("BENTO_ABERTURA_NIVEL"), true, out var tier)
                ? tier : Grafico.Level.Completo;

            foreach (var entry in sizes.Split(','))
            {
                var parts = entry.Trim().Split('x');
                if (parts.Length != 2 || !int.TryParse(parts[0], out var w) || !int.TryParse(parts[1], out var h)) continue;
                var set = Abertura107Tela.SetSize(w, h);
                for (var i = 0; i < 4; i++) yield return null;
                Debug.Log($"ABERTURA tamanho pedido {w}x{h} ({set}); Screen={Screen.width}x{Screen.height} safeArea={Screen.safeArea}");
                var tag = $"{w}x{h}";

                var levels = LevelLoader.Levels(Story);
                var store = new MemorySaveStore();
                var done = new string[Mathf.Min(5, levels.Length)];
                System.Array.Copy(levels, done, done.Length);
                store.Save(0, new SaveData { story = Story, level = levels[Mathf.Min(5, levels.Length - 1)], completedLevels = done });
                store.Save(1, new SaveData { story = Story, level = levels[0], completedLevels = new[] { levels[0] } });

                var app = GameApp.Create(store);
                yield return null;
                var cam = app.Game.Camera.Camera;
                yield return new WaitForSeconds(0.9f);
                Shot(cam, dir, tag, "1-entrada");
                yield return new WaitForSeconds(2.6f);
                Shot(cam, dir, tag, "2-titulo");

                app.Title.Parents.Open();
                yield return null; yield return null;
                Shot(cam, dir, tag, "3-pais");
                app.Title.Parents.Close();
                yield return null;

                app.Play(app.Title.Slot, ViewMode.Screen); // cartão 127: o jogar do título agora pergunta dificuldade e historinha antes
                yield return new WaitForSeconds(1.2f);
                Shot(cam, dir, tag, "5-mapa");

                app.Game.Inventory.Add("album:fox", 2);
                app.Game.Inventory.Add("album:duck", 1);
                app.Map.AlbumButton.onClick.Invoke();
                yield return null; yield return null;
                yield return new WaitForSeconds(1.5f);   // deixa os quadrinhos terminarem de chegar quicando
                Shot(cam, dir, tag, "6-album");
                app.Album.Hide();

                var all = CosmeticCatalog.All;
                for (var i = 0; i < all.Count; i += 5) app.Wardrobe.Unlock(all[i].Id);
                app.Wardrobe.Wear(all[0].Id);
                app.Map.WardrobeButton.onClick.Invoke();
                yield return null; yield return null;
                yield return new WaitForSeconds(0.5f);
                Shot(cam, dir, tag, "7-guarda-roupa");
                app.WardrobeScreen.BackButton.onClick.Invoke();
                yield return null;

                var info = StoryCatalog.Find(Story);
                app.Story.PlayIntro(info?.Intro, () => { });
                app.Story.Advance(3f);
                yield return null; yield return null;
                Shot(cam, dir, tag, "4-cena");
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return null;

                Object.Destroy(app.gameObject);
                yield return null; yield return null;
            }
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }

        private static void Shot(Camera camera, string dir, string tag, string name)
        {
            Abertura107Tela.Capture(camera, Path.Combine(dir, $"{name}-{tag}.ppm"));
            Debug.Log($"ABERTURA foto {name}-{tag} Screen={Screen.width}x{Screen.height}");
        }
    }
}
