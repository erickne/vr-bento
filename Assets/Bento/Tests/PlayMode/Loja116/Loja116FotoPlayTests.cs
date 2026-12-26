using System.Collections;
using System.IO;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Fotos da lojinha do título (cartão 116): botão no título, grade em várias abas, provar, comprar, sem dinheiro e guarda-roupa.
    /// Só roda com BENTO_LOJA_FOTOS=pasta. BENTO_LOJA_TAMANHOS=2048x1536,2532x1170 troca a lista de tamanhos.
    /// </summary>
    public class Loja116FotoPlayTests
    {
        private const string DefaultSizes = "2048x1536,2532x1170";
        private const string Story = "nave-do-bipe";

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator Loja116_fotos()
        {
            var dir = System.Environment.GetEnvironmentVariable("BENTO_LOJA_FOTOS");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            LogAssert.ignoreFailingMessages = true;
            var sizes = System.Environment.GetEnvironmentVariable("BENTO_LOJA_TAMANHOS");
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
                var phone = w > h * 1.9f;

                var levels = LevelLoader.Levels(Story);
                var store = new MemorySaveStore();
                var done = new string[Mathf.Min(4, levels.Length)];
                System.Array.Copy(levels, done, done.Length);
                // Perfil 0: o save do pai (900 porcas, 86 engrenagens). Perfil 1: pouco dinheiro, para ver o "não dá".
                store.Save(0, new SaveData
                {
                    story = Story, level = levels[Mathf.Min(3, levels.Length - 1)], completedLevels = done,
                    inventory = new[] { new SaveData.Counter { kind = "nut", total = 900 }, new SaveData.Counter { kind = "gear", total = 86 } },
                });
                store.Save(1, new SaveData
                {
                    story = Story, level = levels[0], completedLevels = new[] { levels[0] },
                    inventory = new[] { new SaveData.Counter { kind = "nut", total = 140 }, new SaveData.Counter { kind = "gear", total = 4 } },
                });
                for (var slot = 0; slot < 3; slot++)
                {
                    Difficulty.Save(store, slot, DifficultyLevel.Normal);
                    Difficulty.SaveCounter(store, slot, Difficulty.GuideKind, 1);   // sem o guia por cima
                }

                var app = GameApp.Create(store);
                yield return null;
                var cam = app.Game.Camera.Camera;
                yield return new WaitForSeconds(3.5f);
                Shot(cam, dir, tag, "01-titulo");
                yield return new WaitForSeconds(1.3f);
                Shot(cam, dir, tag, "01b-titulo-balanco");

                var before = Profiler.GetAllocatedMemoryForGraphicsDriver();
                app.Title.ShopButton.onClick.Invoke();
                yield return new WaitForSeconds(1.2f);
                Shot(cam, dir, tag, "02-loja-dica");
                yield return new WaitForSeconds(1.0f);
                Shot(cam, dir, tag, "02b-loja-dica-1s-depois");
                Debug.Log($"LOJA memoria aberta: previas={app.Shop.PreviewBytes / 1024}KB driver+={(Profiler.GetAllocatedMemoryForGraphicsDriver() - before) / 1024}KB tiles={app.Shop.TileCount}");

                // Contagem por aba: quantos itens a aba tem, quantos dá para alcançar rolando e quantos mostruários 3D giram agora.
                foreach (var slotTab in CosmeticSlot.All)
                {
                    app.Shop.TabButton(slotTab).onClick.Invoke();
                    yield return new WaitForSeconds(0.5f);
                    var lh = app.Shop.ListHeights;
                    Debug.Log($"LOJA contagem {tag} aba={slotTab} itens={CosmeticCatalog.GoodsForSlot(slotTab).Count} tiles={app.Shop.TileCount} alcancaveis={app.Shop.ReachableCount} ao-vivo={app.Shop.LiveCount} lista={lh.x:0}px janela={lh.y:0}px");
                    if (slotTab == CosmeticSlot.Head)
                    {
                        Shot(cam, dir, tag, "S1-topo-cabeca");
                        app.Shop.ScrollTo(0.5f); yield return new WaitForSeconds(0.4f);
                        Debug.Log($"LOJA rolagem meio ao-vivo={app.Shop.LiveCount} scroll={app.Shop.Scroll:0.00}");
                        Shot(cam, dir, tag, "S2-meio-cabeca");
                        app.Shop.ScrollTo(1f); yield return new WaitForSeconds(0.4f);
                        Debug.Log($"LOJA rolagem fim ao-vivo={app.Shop.LiveCount} scroll={app.Shop.Scroll:0.00}");
                        Shot(cam, dir, tag, "S3-fim-cabeca");
                        app.Shop.ScrollTo(0f); yield return new WaitForSeconds(0.3f);
                    }
                    else if (slotTab == CosmeticSlot.Body)
                    {
                        Shot(cam, dir, tag, "S4-topo-corpo");
                        app.Shop.ScrollTo(1f); yield return new WaitForSeconds(0.4f);
                        Shot(cam, dir, tag, "S5-fim-corpo");
                        app.Shop.ScrollTo(0f); yield return new WaitForSeconds(0.3f);
                    }
                }
                app.Shop.TabButton(CosmeticSlot.Head).onClick.Invoke();
                yield return new WaitForSeconds(0.5f);

                app.Shop.TileButton(1).onClick.Invoke();
                yield return new WaitForSeconds(1.0f);
                Shot(cam, dir, tag, "03-provando");

                app.Shop.BuyButton.onClick.Invoke();
                yield return new WaitForSeconds(0.3f);
                Shot(cam, dir, tag, "04-comprando");
                yield return new WaitForSeconds(2.0f);
                Shot(cam, dir, tag, "05-comprado");

                // Mais duas compras na cabeça: a grade mostra comprado, vestido e o que ainda dá para comprar.
                app.Shop.FocusGood("loja_oculos_sol");
                yield return new WaitForSeconds(0.8f);
                app.Shop.BuyButton.onClick.Invoke();
                yield return new WaitForSeconds(1.0f);
                app.Shop.FocusGood("loja_antena_bola");
                yield return new WaitForSeconds(0.8f);
                app.Shop.BuyButton.onClick.Invoke();
                yield return new WaitForSeconds(1.0f);
                app.Shop.FocusGood("loja_cartola");
                yield return new WaitForSeconds(1.0f);
                Shot(cam, dir, tag, "06-cabeca-estados");
                app.Shop.FocusGood("loja_mago");
                yield return new WaitForSeconds(0.8f);
                Shot(cam, dir, tag, "06b-pagina-do-mago");

                app.Shop.TabButton(CosmeticSlot.Back).onClick.Invoke();
                yield return new WaitForSeconds(0.2f);
                app.Shop.TileButton(3).onClick.Invoke();
                yield return new WaitForSeconds(1.0f);
                Shot(cam, dir, tag, "07-aba-costas");
                app.Shop.TabButton(CosmeticSlot.Feet).onClick.Invoke();
                yield return new WaitForSeconds(0.8f);
                Shot(cam, dir, tag, "08-aba-pes");
                app.Shop.TabButton(CosmeticSlot.Body).onClick.Invoke();
                yield return new WaitForSeconds(0.2f);
                app.Shop.TileButton(2).onClick.Invoke();
                yield return new WaitForSeconds(1.0f);
                Shot(cam, dir, tag, "09-aba-corpo");
                app.Shop.TabButton(CosmeticSlot.Trail).onClick.Invoke();
                yield return new WaitForSeconds(0.2f);
                app.Shop.TileButton(1).onClick.Invoke();
                yield return new WaitForSeconds(1.0f);
                Shot(cam, dir, tag, "10-aba-rastro");
                Debug.Log($"LOJA saldo depois: porcas={app.Shop.Ledger.Nuts} engrenagens={app.Shop.Ledger.Gears}");

                app.Shop.Close();
                yield return new WaitForSeconds(0.8f);
                Shot(cam, dir, tag, "11-titulo-depois");

                // Perfil sem dinheiro.
                app.Title.ProfileButtons[1].onClick.Invoke();
                yield return new WaitForSeconds(0.6f);
                app.Title.ShopButton.onClick.Invoke();
                yield return new WaitForSeconds(1.0f);
                app.Shop.FocusGood("loja_viseira");
                yield return new WaitForSeconds(0.8f);
                Shot(cam, dir, tag, "12-sem-dinheiro");
                app.Shop.BuyButton.onClick.Invoke();
                yield return new WaitForSeconds(0.12f);
                Shot(cam, dir, tag, "13-sem-dinheiro-balanco");
                app.Shop.FocusGood("loja_coroa");
                yield return new WaitForSeconds(1.4f);
                Shot(cam, dir, tag, "13b-sem-dinheiro-misto");
                Debug.Log($"LOJA sem dinheiro: porcas={app.Shop.Ledger.Nuts} (esperado 140)");
                app.Shop.Close();
                yield return new WaitForSeconds(0.5f);

                // Guarda-roupa com o que foi comprado no perfil 0.
                app.Title.ProfileButtons[0].onClick.Invoke();
                yield return new WaitForSeconds(0.6f);
                app.Play(app.Title.Slot, ViewMode.Screen); // cartão 127: o jogar do título agora pergunta dificuldade e historinha antes
                yield return new WaitForSeconds(1.2f);
                app.Map.WardrobeButton.onClick.Invoke();
                yield return null; yield return null;
                yield return new WaitForSeconds(1.0f);
                Shot(cam, dir, tag, "14-guarda-roupa");
                app.WardrobeScreen.FlipPage(1);
                yield return new WaitForSeconds(0.8f);
                Shot(cam, dir, tag, "15-guarda-roupa-pag2");
                if (phone) Debug.Log("LOJA tela larga");
                Object.Destroy(app.gameObject);
                yield return null; yield return null;
            }
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }

        private static void Shot(Camera camera, string dir, string tag, string name)
        {
            Abertura107Tela.Capture(camera, Path.Combine(dir, $"{name}-{tag}.ppm"));
            Debug.Log($"LOJA foto {name}-{tag} Screen={Screen.width}x{Screen.height}");
        }
    }
}
