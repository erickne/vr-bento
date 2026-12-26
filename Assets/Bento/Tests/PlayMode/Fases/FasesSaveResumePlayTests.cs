using System.Collections;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// O progresso salvo no tablet continua valendo depois das fases novas: a cópia do save real abre a
    /// caverna-4 na missão certa, com o robô em chão firme; e um ponto de volta sem chão embaixo vira o começo da fase.
    /// </summary>
    public class FasesSaveResumePlayTests
    {
        private const string Level = "caverna-4";
        private const float SettleS = 1.5f;

        // Cópia do save-0.json do iPad de 24/12/2026 (.backups/ipad-20261224-1225), sem mudança.
        private const string RealSave = @"{""version"":2,""story"":""nave-do-bipe"",""level"":""caverna-4"",""mission"":""torre"",""step"":1,""abilities"":[""double_jump""],""inventory"":[{""kind"":""nut"",""total"":848},{""kind"":""gear"",""total"":82},{""kind"":""tutorial:done"",""total"":1},{""kind"":""album:hedgehog"",""total"":5},{""kind"":""album:squirrel"",""total"":10},{""kind"":""album:bunny"",""total"":15},{""kind"":""villain"",""total"":23},{""kind"":""villain:deer"",""total"":5},{""kind"":""album:fox"",""total"":7},{""kind"":""skin:floresta_coroa"",""total"":1},{""kind"":""skin:floresta_capa"",""total"":1},{""kind"":""mask"",""total"":11},{""kind"":""wood"",""total"":0},{""kind"":""found"",""total"":14},{""kind"":""fire"",""total"":22},{""kind"":""album:alien"",""total"":9},{""kind"":""villain:hooded"",""total"":16},{""kind"":""skin:floresta_molas"",""total"":1},{""kind"":""skin:floresta_verde"",""total"":1},{""kind"":""album:mole"",""total"":7},{""kind"":""album:bat"",""total"":5},{""kind"":""album:frog"",""total"":8},{""kind"":""wear:head:floresta_coroa"",""total"":1},{""kind"":""view"",""total"":0},{""kind"":""album:penguin"",""total"":14},{""kind"":""album:goat"",""total"":14},{""kind"":""album:bird"",""total"":9},{""kind"":""skin:nuvens_aureola"",""total"":1},{""kind"":""album:duck"",""total"":2},{""kind"":""album:turtle"",""total"":4},{""kind"":""heart"",""total"":6},{""kind"":""skin:lago_cilindro"",""total"":1},{""kind"":""skin:caverna_foguete"",""total"":1},{""kind"":""skin:pantano_capa"",""total"":1},{""kind"":""wear:head:nuvens_aureola"",""total"":0},{""kind"":""wear:back:lago_cilindro"",""total"":0},{""kind"":""wear:back:floresta_capa"",""total"":0},{""kind"":""wear:back:caverna_foguete"",""total"":1},{""kind"":""wear:back:pantano_capa"",""total"":0},{""kind"":""wear:body:floresta_verde"",""total"":0},{""kind"":""wear:feet:floresta_molas"",""total"":1},{""kind"":""skin:montanha_mochila"",""total"":1},{""kind"":""villain:alien"",""total"":2},{""kind"":""difficulty"",""total"":2}],""completedLevels"":[""floresta"",""caverna"",""lago"",""montanha"",""floresta-1"",""floresta-2"",""floresta-3"",""floresta-4"",""floresta-5"",""caverna-1"",""gelo-1"",""caverna-2"",""nuvens-1"",""lago-2"",""vulcao-1"",""montanha-2"",""deserto-2"",""caverna-3"",""pantano-2"",""lago-3"",""gelo-2"",""montanha-3"",""nuvens-2""],""respawnX"":-13.0,""respawnY"":0.0,""respawnZ"":-27.0,""hasRespawn"":true,""stories"":[]}";

        private sealed class Opened
        {
            public GameApp App;
            public string Mission;
            public int Step = -1;
        }

        private static IEnumerator Open(string json, Opened result)
        {
            var store = new MemorySaveStore();
            // O save real é de antes da ordem nova: aqui o assunto é retomar a fase, então ele já conta como da jornada nova.
            var data = SaveData.FromJson(json);
            data.journey = JourneyRestart.Current;
            store.Save(0, data);
            var app = GameApp.Create(store);
            result.App = app;
            yield return null;
            app.Game.Events.Subscribe<MissionStepStarted>(e => { result.Mission = e.Mission; result.Step = e.Step; });
            app.Play(0, ViewMode.Screen);
            app.Enter(Level);
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return new WaitForSeconds(SettleS);
        }

        [UnityTest]
        public IEnumerator SaveRealAbreCaverna4NaMissaoCertaEmChaoFirme()
        {
            var saved = SaveData.FromJson(RealSave);
            Assert.AreEqual(Level, saved.level);
            var opened = new Opened();
            yield return Open(RealSave, opened);
            var app = opened.App;
            Assert.AreEqual(Level, app.CurrentLevel);
            // "torre" tem um passo só e o save guardou o passo 1: ela já acabou, e a fase segue para a "ponte".
            var def = LevelLoader.Load("nave-do-bipe", Level);
            var torre = System.Array.FindIndex(def.missions, m => m.id == saved.mission);
            Assert.GreaterOrEqual(torre, 0, "a missão do save sumiu da fase");
            Assert.AreEqual(saved.step, def.missions[torre].steps.Length, "o número de passos da missão do save mudou");
            Assert.AreEqual(def.missions[torre + 1].id, opened.Mission, "a fase não abriu na missão seguinte à do save");
            Assert.AreEqual(0, opened.Step);
            var player = app.Game.Player;
            var point = new Vector3(saved.respawnX, saved.respawnY, saved.respawnZ);
            Assert.Less(Vector3.Distance(player.RespawnPoint, point), 1f, "o ponto de volta salvo deveria valer");
            Assert.Less(Vector3.Distance(player.Body.position, point), 1.5f, "o robô não voltou ao ponto salvo");
            Assert.IsTrue(player.Grounded, "o robô deveria estar em chão firme");
            Assert.Greater(player.Body.position.y, point.y - 0.5f, "o robô caiu");
            Object.Destroy(app.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PontoDeVoltaSemChaoViraOComecoDaFase()
        {
            var lost = SaveData.FromJson(RealSave);
            lost.respawnX = 400f; lost.respawnY = 0f; lost.respawnZ = 400f;   // longe de tudo: nada embaixo
            var opened = new Opened();
            yield return Open(lost.ToJson(), opened);
            var app = opened.App;
            var player = app.Game.Player;
            Assert.Greater(Vector3.Distance(player.Body.position, new Vector3(400f, 0f, 400f)), 100f, "foi para o ponto sem chão");
            Assert.Greater(Vector3.Distance(player.RespawnPoint, new Vector3(400f, 0f, 400f)), 100f, "o ponto de volta ficou no vazio");
            Assert.IsTrue(player.Grounded, "no começo da fase a criança fica no chão");
            Assert.Greater(player.Body.position.y, -0.5f, "a criança caiu do nível");
            Assert.AreEqual("ponte", opened.Mission, "a missão do save continua valendo");
            Object.Destroy(app.gameObject);
            yield return null;
        }
    }
}
