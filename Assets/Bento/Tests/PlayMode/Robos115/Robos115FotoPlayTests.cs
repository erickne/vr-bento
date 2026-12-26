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
    /// Fotos dos robôs nas telas de seleção (cartão 115): título, perfil escolhido, mapa, álbum, guarda-roupa e o jogo de referência.
    /// Só roda com BENTO_ROBOS_FOTOS=pasta. BENTO_ROBOS_TAMANHOS=2048x1536,2532x1170 troca a lista de tamanhos.
    /// </summary>
    public class Robos115FotoPlayTests
    {
        private const string DefaultSizes = "2048x1536,2532x1170";
        private const string Story = "nave-do-bipe";
        private const string Level = "floresta-1";

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Robos115_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_ROBOS_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var sizes = System.Environment.GetEnvironmentVariable("BENTO_ROBOS_TAMANHOS");
            if (string.IsNullOrEmpty(sizes)) sizes = DefaultSizes;
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;

            foreach (var entry in sizes.Split(','))
            {
                var parts = entry.Trim().Split('x');
                if (parts.Length != 2 || !int.TryParse(parts[0], out var w) || !int.TryParse(parts[1], out var h)) continue;
                Abertura107Tela.SetSize(w, h);
                for (var i = 0; i < 6; i++) yield return null;
                var tag = $"{w}x{h}";

                var levels = LevelLoader.Levels(Story);
                var store = new MemorySaveStore();
                var done = new string[Mathf.Min(5, levels.Length)];
                System.Array.Copy(levels, done, done.Length);
                store.Save(0, new SaveData { story = Story, level = levels[Mathf.Min(5, levels.Length - 1)], completedLevels = done });
                store.Save(1, new SaveData { story = Story, level = levels[0], completedLevels = new[] { levels[0] } });
                Difficulty.Save(store, 0, DifficultyLevel.Normal);
                Difficulty.Save(store, 1, DifficultyLevel.Normal);
                Difficulty.Save(store, 2, DifficultyLevel.Normal);
                for (var slot = 0; slot < 3; slot++) Difficulty.SaveCounter(store, slot, Difficulty.GuideKind, 1);   // sem o guia por cima

                var app = GameApp.Create(store);
                yield return null;
                var cam = app.Game.Camera.Camera;
                yield return new WaitForSeconds(3.5f);
                Shot(cam, dir, tag, "1-titulo");
                app.Title.ProfileButtons[1].onClick.Invoke();
                yield return new WaitForSeconds(1.0f);
                Shot(cam, dir, tag, "2-titulo-escolhido");
                // A estrelinha do alto da abertura é o botão da historinha "espaco" (ícone star).
                app.Title.SelectStory("espaco");
                yield return new WaitForSeconds(1.2f);
                Shot(cam, dir, tag, "2b-estrela");
                app.Title.SelectStory(Story);
                yield return new WaitForSeconds(0.5f);

                if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("BENTO_ROBOS_SO_TITULO"))) { Object.Destroy(app.gameObject); yield return null; continue; }
                app.Play(app.Title.Slot, ViewMode.Screen); // cartão 127: o jogar do título agora pergunta dificuldade e historinha antes
                yield return new WaitForSeconds(1.2f);
                Shot(cam, dir, tag, "3-mapa");

                app.Game.Inventory.Add("album:fox", 2);
                app.Game.Inventory.Add("album:duck", 1);
                app.Map.AlbumButton.onClick.Invoke();
                yield return null; yield return null;
                yield return new WaitForSeconds(1.5f);
                Shot(cam, dir, tag, "4-album");
                app.Album.Hide();

                var all = CosmeticCatalog.All;
                for (var i = 0; i < all.Count; i += 5) app.Wardrobe.Unlock(all[i].Id);
                app.Wardrobe.Wear(all[0].Id);
                app.Map.WardrobeButton.onClick.Invoke();
                yield return null; yield return null;
                yield return new WaitForSeconds(0.8f);
                Shot(cam, dir, tag, "5-guarda-roupa");
                Object.Destroy(app.gameObject);
                yield return null; yield return null;

                // Referência: o mesmo robô jogando.
                var store2 = new MemorySaveStore();
                var app2 = GameApp.Create(store2, Story, LevelLoader.Levels(Story));
                yield return null;
                app2.Play(0, ViewMode.Screen);
                app2.Enter(Level);
                app2.Story.Advance(999f); app2.Opening.Advance(999f);
                yield return new WaitForSeconds(2f);
                app2.Game.Player.Frozen = true;
                yield return new WaitForSeconds(0.5f);
                Shot(app2.Game.Camera.Camera, dir, tag, "6-jogo");
                Object.Destroy(app2.gameObject);
                yield return null; yield return null;

                // Personagem de macacão inteiro (rosa do espaço) jogando: confere o contorno único do macacão.
                var app3 = GameApp.Create(new MemorySaveStore(), "espaco", LevelLoader.Levels("espaco"));
                yield return null;
                app3.Play(0, ViewMode.Screen);
                app3.Enter("lua-1");
                app3.Story.Advance(999f); app3.Opening.Advance(999f);
                yield return new WaitForSeconds(2f);
                app3.Game.Player.Frozen = true;
                yield return new WaitForSeconds(0.5f);
                Shot(app3.Game.Camera.Camera, dir, tag, "7-jogo-espaco");
                Object.Destroy(app3.gameObject);
                yield return null; yield return null;

                // Guarda-roupa do macacão inteiro com mochila e cor de corpo vestidas: confere que nada se soltou.
                var store4 = new MemorySaveStore();
                Difficulty.Save(store4, 0, DifficultyLevel.Normal);
                for (var slot = 0; slot < 3; slot++) Difficulty.SaveCounter(store4, slot, Difficulty.GuideKind, 1);
                var app4 = GameApp.Create(store4);
                yield return null;
                app4.Title.ProfileButtons[0].onClick.Invoke();
                yield return new WaitForSeconds(0.6f);
                app4.Title.SelectStory("espaco");
                yield return new WaitForSeconds(0.6f);
                app4.Play(app4.Title.Slot, ViewMode.Screen); // cartão 127: o jogar do título agora pergunta dificuldade e historinha antes
                yield return new WaitForSeconds(1.2f);
                foreach (var id in new[] { "caverna_cristais", "marte_ferrugem" }) { app4.Wardrobe.Unlock(id); app4.Wardrobe.Wear(id); }
                app4.Map.WardrobeButton.onClick.Invoke();
                yield return null; yield return null;
                yield return new WaitForSeconds(0.8f);
                Shot(app4.Game.Camera.Camera, dir, tag, "8-guarda-roupa-traje");
                Object.Destroy(app4.gameObject);
                yield return null; yield return null;
            }
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }

        private static void Shot(Camera camera, string dir, string tag, string name)
        {
            Abertura107Tela.Capture(camera, Path.Combine(dir, $"{name}-{tag}.ppm"));
            Debug.Log($"ROBOS foto {name}-{tag} Screen={Screen.width}x{Screen.height}");
        }
    }
}
