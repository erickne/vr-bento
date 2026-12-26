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
    /// Perfil novo não herda nada do perfil jogado antes. Só roda com BENTO_PERFIS_SAVE=arquivo save-0.json de verdade
    /// (BENTO_PERFIS_SAIDA=arquivo recebe o resultado); sem ela, passa em branco.
    /// </summary>
    public class Perfis128PlayTests
    {
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Perfis128_novo_perfil_comeca_do_zero()
        {
            var file = System.Environment.GetEnvironmentVariable("BENTO_PERFIS_SAVE");
            if (string.IsNullOrEmpty(file)) yield break;
            LogAssert.ignoreFailingMessages = true;
            var store = new MemorySaveStore();
            store.Save(0, SaveData.FromJson(File.ReadAllText(file)));
            var app = GameApp.Create(store, "nave-do-bipe", LevelLoader.Levels("nave-do-bipe"));
            yield return null;
            app.Play(0, ViewMode.Screen);
            for (var i = 0; i < 20; i++) yield return null;
            var nuts0 = app.Game.Inventory.Get("nut");
            var gears0 = app.Game.Inventory.Get("gear");
            app.Game.Inventory.Spend("gear", 8);               // compra no perfil 0
            app.Play(1, ViewMode.Screen);                      // perfil novo, sem save
            for (var i = 0; i < 20; i++) yield return null;
            var nuts1 = app.Game.Inventory.Get("nut");
            var gears1 = app.Game.Inventory.Get("gear");
            var keys1 = app.Game.Inventory.Counts.Count;
            var text = $"perfil0 porcas={nuts0} eng={gears0}; perfil1(novo) porcas={nuts1} eng={gears1} chaves={keys1}";
            var outFile = System.Environment.GetEnvironmentVariable("BENTO_PERFIS_SAIDA");
            if (!string.IsNullOrEmpty(outFile)) File.WriteAllText(outFile, text);
            Assert.AreEqual(0, nuts1, text);
            Assert.AreEqual(0, gears1, text);
        }

        /// <summary>Rejogar uma fase já feita não tira o ponto da fase mais avançada (save real de 16h03: floresta-2/torre).</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Perfis128_rejogar_fase_feita_guarda_ponto_da_mais_avancada()
        {
            var file = System.Environment.GetEnvironmentVariable("BENTO_PERFIS_SAVE");
            if (string.IsNullOrEmpty(file)) yield break;
            LogAssert.ignoreFailingMessages = true;
            var store = new MemorySaveStore();
            store.Save(0, SaveData.FromJson(File.ReadAllText(file)));
            var app = GameApp.Create(store, "nave-do-bipe", LevelLoader.Levels("nave-do-bipe"));
            yield return null;
            var before = store.Load(0);
            var service = new SaveService(app.Game, store, 0, "nave-do-bipe");
            service.Apply(before);               // como o Play faz ao abrir o perfil
            service.Bind("floresta-1", null);    // a criança volta à floresta-1, já feita
            app.Game.Events.Publish(new CheckpointReached { Position = new Vector3(-49f, 0f, -29f) });
            var after = store.Load(0);
            var text = $"antes {before.level}/{before.mission} concl={before.completedLevels.Length}; depois {after.level}/{after.mission} concl={after.completedLevels.Length} pontos={after.levelPoints.Length}";
            var outFile = System.Environment.GetEnvironmentVariable("BENTO_PERFIS_SAIDA");
            if (!string.IsNullOrEmpty(outFile)) File.WriteAllText(outFile + ".ponto", text);
            service.Dispose();
            Assert.AreEqual(before.level, after.level, text);
            Assert.AreEqual(before.mission, after.mission, text);
            Assert.AreEqual(before.respawnX, after.respawnX, 0.01f, text);
            Assert.AreEqual(1, after.levelPoints.Length, text);
        }
    }
}
