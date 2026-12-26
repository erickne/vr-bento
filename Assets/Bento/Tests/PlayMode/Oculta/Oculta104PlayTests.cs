using System.Collections;
using System.Collections.Generic;
using Bento.App;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Fase escondida das salas amarelas (cartão 104): peças novas, sombra tímida, passagem de ida e volta e custo.</summary>
    public class Oculta104PlayTests
    {
        private const string Story = "nave-do-bipe";
        private const string Host = "caverna-3";

        private GameContext _game;
        private FakePlayer _fake;
        private readonly List<GameObject> _extra = new List<GameObject>();
        private readonly List<string> _signals = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _fake, out _, new Vector3(0f, 0f, -30f));
            OcultaMechanics.Register(_game.Mechanics);
            CaptureMechanics.Register(_game.Mechanics);
            _extra.Add(TestKit.Floor(120f));
            _signals.Clear();
            _game.Events.Subscribe<Signal>(e => _signals.Add(e.Name));
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_fake.Body.gameObject);
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            _extra.Clear();
        }

        private T Spawn<T>(string name, Vector3 at, string args = "", float yaw = 0f) where T : Component =>
            _game.Mechanics.Spawn(name, TestKit.At(_game, at, args, yaw)).GetComponent<T>();

        private int Count(string signal) => _signals.FindAll(s => s == signal).Count;

        [UnityTest]
        public IEnumerator Oculta104_paredes_juntam_em_caixas_com_colisor_e_teto()
        {
            for (var i = 0; i < 4; i++) Spawn<OcultaWall>("owall", new Vector3(i * 2f, 0f, 0f));
            Spawn<OcultaWall>("owall", new Vector3(0f, 0f, 2f));
            var pillar = Spawn<OcultaWall>("owall", new Vector3(10f, 0f, 6f), "pillar=true");
            yield return null;
            yield return null;
            var shell = _game.LevelRoot.GetComponentInChildren<OcultaShell>();
            Assert.AreEqual(5, shell.Cells);
            Assert.AreEqual(2, shell.Boxes, "quatro em fila viram uma caixa; a de trás, outra");
            Assert.IsTrue(pillar.Pillar);
            Assert.IsNotNull(pillar.GetComponentInChildren<Collider>());
            // Parede segura de lado; o teto segura por cima, na altura combinada.
            Assert.IsTrue(Physics.Raycast(new Vector3(3f, 1f, -5f), Vector3.forward, out var side, 10f));
            Assert.AreEqual(-1f, side.point.z, 0.05f);
            Assert.IsTrue(Physics.Raycast(new Vector3(5f, 1f, 3f), Vector3.up, out var up, 10f));
            Assert.AreEqual(OcultaKit.CeilingM, up.point.y, 0.05f);
            Assert.AreEqual("Ceiling", up.collider.name);
        }

        [UnityTest]
        public IEnumerator Oculta104_porta_fecha_o_vao_ate_o_sinal()
        {
            var door = Spawn<OcultaDoor>("odoor", Vector3.zero, "signal=abre");
            yield return null;
            Assert.IsFalse(door.Open);
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 1f, -3f), Vector3.forward, 6f), "fechada: segura");
            _game.Events.Publish(new Signal { Name = "outro" });
            Assert.IsFalse(door.Open);
            _game.Events.Publish(new Signal { Name = "abre" });
            Assert.IsTrue(door.Open);
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 1f, -3f), Vector3.forward, 6f), "aberta: o vão fica livre até a altura da criança");
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 3.5f, -3f), Vector3.forward, 6f), "a bandeira por cima continua parede");
        }

        [UnityTest]
        public IEnumerator Oculta104_interruptor_vira_uma_vez_e_acende_a_luz()
        {
            var light = Spawn<OcultaLight>("olight", new Vector3(6f, 0f, 0f), "signal=luz");
            var always = Spawn<OcultaLight>("olight", new Vector3(12f, 0f, 0f));
            var dead = Spawn<OcultaLight>("olight", new Vector3(18f, 0f, 0f), "off=true");
            var button = Spawn<OcultaSwitch>("oswitch", Vector3.zero, "signal=luz");
            yield return null;
            Assert.IsFalse(light.Lit);
            Assert.IsTrue(always.Lit);
            Assert.IsFalse(dead.Lit);
            Assert.AreEqual(0f, light.GetComponentInChildren<GlowSource>().Strength);
            Assert.AreEqual(1f, always.GetComponentInChildren<GlowSource>().Strength);
            Assert.IsFalse(button.Pressed);
            Assert.IsTrue(button.Answers("signal:luz"));

            _fake.Body.position = new Vector3(0.8f, 0f, 0f);
            yield return null;
            yield return null;
            Assert.IsTrue(button.Pressed);
            Assert.AreEqual(1, Count("luz"));
            Assert.IsTrue(light.Lit);
            Assert.AreEqual(1f, light.GetComponentInChildren<GlowSource>().Strength);
            _fake.Body.position = new Vector3(0f, 0f, -30f);
            yield return null;
            _fake.Body.position = new Vector3(0.8f, 0f, 0f);
            yield return null;
            Assert.AreEqual(1, Count("luz"), "não vira de novo");
        }

        [UnityTest]
        public IEnumerator Oculta104_entrada_nao_segura_ninguem_e_so_vale_para_quem_chega_de_longe()
        {
            // A criança nasce encostada na laje (é como ela volta da fase escondida): não entra de novo sozinha.
            _fake.Body.position = new Vector3(0f, 0f, 0.3f);
            var entrance = Spawn<OcultaEntrance>("oentrance", Vector3.zero);
            yield return null;
            yield return null;
            Assert.AreEqual(0, entrance.GetComponentsInChildren<Collider>().Length, "nada na passagem segura a criança nem muda o caminho");
            Assert.IsNotNull(entrance.GetComponentInChildren<GlowSource>(), "a lâmpada que zumbe é a pista");
            Assert.IsFalse(entrance.Armed);
            Assert.AreEqual(0, Count(OcultaKit.EnterSignal));

            _fake.Body.position = new Vector3(0f, 0f, 6f);
            yield return null;
            Assert.IsTrue(entrance.Armed);
            // Passar andando pelo corredor, a mais de um passo da parede, não leva a lugar nenhum.
            _fake.Body.position = new Vector3(0f, 0f, 1.4f);
            yield return null;
            Assert.AreEqual(0, Count(OcultaKit.EnterSignal));
            _fake.Body.position = new Vector3(0.2f, 0f, 0.3f);
            yield return null;
            yield return null;
            Assert.AreEqual(1, Count(OcultaKit.EnterSignal));
            Assert.AreEqual(1, entrance.Entered);

            // A pista: em poucos segundos a laje pisca amarela pelo menos uma vez.
            var blinked = false;
            for (var t = 0f; t < 6f && !blinked; t += Time.deltaTime) { blinked = entrance.Glitching; yield return null; }
            Assert.IsTrue(blinked);
        }

        [UnityTest]
        public IEnumerator Oculta104_saida_publica_o_sinal_de_sair()
        {
            var exit = Spawn<OcultaExit>("oexit", Vector3.zero);
            yield return null;
            Assert.IsTrue(exit.Answers("signal:" + OcultaKit.ExitSignal));
            Assert.AreEqual(0, exit.GetComponentsInChildren<Collider>().Length);
            yield return null;
            Assert.IsTrue(exit.Armed);
            _fake.Body.position = new Vector3(0f, 0f, 0.5f);
            yield return null;
            Assert.AreEqual(1, Count(OcultaKit.ExitSignal));
        }

        [UnityTest]
        public IEnumerator Oculta104_moveis_seguram_a_crianca_e_enfeites_nao()
        {
            var desk = Spawn<OcultaProp>("oprop", Vector3.zero, "kind=desk");
            var shelf = Spawn<OcultaProp>("oprop", new Vector3(4f, 0f, 0f), "kind=shelf;h=2.8");
            var vent = Spawn<OcultaProp>("oprop", new Vector3(8f, 3f, 0f), "kind=vent");
            var arrow = Spawn<OcultaProp>("oprop", new Vector3(12f, 2f, 0f), "kind=arrow");
            Spawn<OcultaPool>("opool", new Vector3(30f, 0f, 0f), "w=12;d=8");
            // O chão do teste foi movido depois de criado: a física só o vê no lugar depois de um passo.
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 5f, 0f), Vector3.down, out var top, 10f));
            Assert.AreEqual(0.9f, top.point.y, 0.02f, "tampo da mesa: um pulo simples alcança");
            Assert.IsTrue(Physics.Raycast(new Vector3(4f, 5f, 0f), Vector3.down, out top, 10f));
            Assert.AreEqual(2.8f, top.point.y, 0.02f);
            Assert.AreEqual(0, vent.GetComponentsInChildren<Collider>().Length);
            Assert.AreEqual(0, arrow.GetComponentsInChildren<Collider>().Length);
            Assert.AreEqual("desk", desk.Kind);
            Assert.AreEqual("shelf", shelf.Kind);
            // Piscina: a ilha do meio segura; a água não.
            Assert.IsTrue(Physics.Raycast(new Vector3(30f, 5f, 0f), Vector3.down, out top, 10f));
            Assert.AreEqual(0.3f, top.point.y, 0.02f);
            Assert.IsTrue(Physics.Raycast(new Vector3(33f, 5f, 0f), Vector3.down, out top, 10f));
            Assert.AreEqual(0f, top.point.y, 0.02f, "dentro da piscina pisa-se no chão de sempre");
        }

        [UnityTest]
        public IEnumerator Oculta104_sombra_so_anda_quando_ninguem_olha_e_vai_para_a_bolha()
        {
            var cam = (FakeCamera)_game.Camera;
            _fake.Body.position = Vector3.zero;
            var shadow = Spawn<Creature>("creature", new Vector3(0f, 0f, 8f), "species=sombra;behavior=shadow;roam=3");
            yield return null;
            // Olhando para ela: parada e encolhida.
            cam.PlanarForward = Vector3.forward;
            var from = shadow.transform.position;
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(shadow.Watched);
            Assert.Less(Vector3.Distance(from, shadow.transform.position), 0.05f);
            // De costas: vem atrás, mas para a uns passos e nunca encosta.
            cam.PlanarForward = Vector3.back;
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(shadow.Watched);
            var mid = Vector3.Distance(shadow.transform.position, _fake.Body.position);
            Assert.Less(mid, 7f, "andou na direção da criança");
            yield return new WaitForSeconds(2.2f);
            var near = Vector3.Distance(shadow.transform.position, _fake.Body.position);
            Assert.Less(near, 3f);
            Assert.Greater(near, 2f, "não encosta: ninguém é pego");
            Assert.AreEqual(0, _fake.Respawns);
            // Parede no caminho: ela não atravessa.
            shadow.transform.position = new Vector3(0f, 0f, 12f);
            for (var i = -2; i <= 2; i++) Spawn<OcultaWall>("owall", new Vector3(i * 2f, 0f, 6f));
            yield return null;
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(shadow.transform.position.z, 7f, "ficou do lado de lá da parede");
            // A bolha pega como qualquer bicho.
            Assert.AreEqual(CreatureState.Free, shadow.State);
            shadow.Bubble(_fake.Body);
            Assert.AreEqual(CreatureState.Bubbled, shadow.State);
        }

        private static IEnumerator Settle(GameApp app)
        {
            app.Story.Advance(999f); app.Opening.Advance(999f);
            for (var i = 0; i < 5; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Oculta104_ida_e_volta_pela_passagem_guarda_lugar_e_progresso()
        {
            var store = new MemorySaveStore();
            var app = GameApp.Create(store, Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            Assert.IsFalse(app.Map.SecretButton.gameObject.activeSelf, "antes de achar, nada no mapa");
            app.Enter(Host);
            yield return Settle(app);
            var game = app.Game;
            Assert.AreEqual(0, game.Inventory.Get(GameApp.SecretKey));
            // A passagem está na fase e a criança, lá no começo, longe dela.
            var entrance = game.LevelRoot.GetComponentInChildren<OcultaEntrance>();
            Assert.IsNotNull(entrance);
            Assert.Greater(Vector3.Distance(entrance.transform.position, game.Player.Body.position), 10f);
            game.Inventory.Add("nut", 3);

            // Anda até encostar na laje: atravessa.
            var spot = entrance.transform.position + entrance.transform.forward * 0.35f;
            game.Player.Teleport(entrance.transform.position + entrance.transform.forward * 4f, 0f);
            yield return null;
            yield return null;
            game.Player.Teleport(spot, 0f);
            for (var i = 0; i < 6 && !app.InSecret; i++) yield return null;
            Assert.IsTrue(app.InSecret);
            Assert.AreEqual(GameApp.SecretLevel, app.CurrentLevel);
            Assert.AreEqual(1, game.Inventory.Get(GameApp.SecretKey));
            Assert.IsNotNull(game.LevelRoot.GetComponentInChildren<OcultaShell>());
            Assert.IsNull(game.LevelRoot.GetComponentInChildren<OcultaEntrance>());
            // O save lá dentro aponta para a fase de fora e já sabe que a fase escondida foi achada.
            var saved = StoryProgress.ForStory(store.Load(0), Story);
            Assert.AreEqual(Host, saved.level);
            CollectionAssert.DoesNotContain(saved.completedLevels ?? new string[0], GameApp.SecretLevel);
            yield return Settle(app);

            // Porta de saída: volta para o mesmo lugar da caverna, com o que tinha.
            var exit = game.LevelRoot.GetComponentInChildren<OcultaExit>();
            Assert.IsNotNull(exit);
            game.Player.Teleport(exit.transform.position + exit.transform.forward * 4f, 0f);
            yield return null;
            yield return null;
            game.Player.Teleport(exit.transform.position + exit.transform.forward * 0.4f, 0f);
            for (var i = 0; i < 6 && app.InSecret; i++) yield return null;
            Assert.AreEqual(Host, app.CurrentLevel);
            Assert.Less(Vector3.Distance(spot, game.Player.Body.position), 1.5f, "volta ao lugar de onde entrou");
            Assert.AreEqual(3, game.Inventory.Get("nut"));
            // De volta encostada na laje, não cai de novo lá dentro.
            for (var i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(Host, app.CurrentLevel);

            // No mapa, a porta amarela aparece só agora; tocar nela leva direto e a saída devolve ao mapa.
            app.Map.SetSecret(game.Inventory.Get(GameApp.SecretKey) > 0, false);
            Assert.IsTrue(app.Map.SecretButton.gameObject.activeSelf);
            app.Map.SecretButton.onClick.Invoke();
            yield return Settle(app);
            Assert.IsTrue(app.InSecret);
            exit = game.LevelRoot.GetComponentInChildren<OcultaExit>();
            game.Player.Teleport(exit.transform.position + exit.transform.forward * 4f, 0f);
            yield return null;
            yield return null;
            game.Player.Teleport(exit.transform.position + exit.transform.forward * 0.4f, 0f);
            for (var i = 0; i < 6 && !app.Map.Visible; i++) yield return null;
            Assert.IsTrue(app.Map.Visible);
            Assert.IsTrue(app.Map.SecretButton.gameObject.activeSelf);
            Object.Destroy(app.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Oculta104_sombra_entregue_ganha_pagina_no_album_e_presente_entra_no_guarda_roupa()
        {
            var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(GameApp.SecretLevel);
            yield return Settle(app);
            var game = app.Game;
            Assert.IsFalse(app.Wardrobe.Owns(CosmeticCatalog.SecretLamp));
            var gift = game.LevelRoot.GetComponentInChildren<Secret>();
            Assert.IsNotNull(gift, "o presente é o prêmio do chefão: mora na arena");
            Assert.IsFalse(gift.Shown, "e só aparece depois que ela é vencida");
            game.Events.Publish(new SecretFound { Id = CosmeticCatalog.SecretLamp, Position = gift.transform.position });
            Assert.IsTrue(app.Wardrobe.Owns(CosmeticCatalog.SecretLamp));
            Creature shadow = null;
            foreach (var c in game.LevelRoot.GetComponentsInChildren<Creature>()) if (c.Species == GameApp.SecretSpecies) shadow = c;
            Assert.IsNotNull(shadow);
            Assert.AreEqual(0, game.Inventory.Get("album:" + GameApp.SecretSpecies));
            game.Events.Publish(new CreatureDelivered { Species = GameApp.SecretSpecies, Position = shadow.transform.position });
            Assert.AreEqual(1, game.Inventory.Get("album:" + GameApp.SecretSpecies));
            Object.Destroy(app.gameObject);
            yield return null;
        }

        private static long Drawn(Transform root, out int renderers)
        {
            var now = 0L;
            renderers = 0;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null || !renderer.enabled || filter.sharedMesh == null) continue;
                renderers++;
                for (var s = 0; s < filter.sharedMesh.subMeshCount; s++) now += (long)filter.sharedMesh.GetIndexCount(s) / 3;
            }
            return now;
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator Oculta104_custo_da_fase_cabe_no_da_fase_de_fora()
        {
            var cost = new Dictionary<string, (long triangles, int renderers, int lights)>();
            foreach (var level in new[] { Host, GameApp.SecretLevel })
            {
                var app = GameApp.Create(new MemorySaveStore(), Story, LevelLoader.Levels(Story));
                yield return null;
                app.Play(0, ViewMode.Screen);
                app.Enter(level);
                app.Story.Advance(999f); app.Opening.Advance(999f);
                yield return new WaitForSeconds(1f);
                var fx = app.Game.LevelRoot.GetComponent<GraficoLevel>();
                for (var t = 0f; fx != null && !fx.Baked && t < 8f; t += Time.deltaTime) yield return null;
                var triangles = Drawn(app.Game.LevelRoot, out var renderers);
                cost[level] = (triangles, renderers, app.Game.LevelRoot.GetComponentsInChildren<GlowSource>().Length);
                Debug.Log($"OCULTA104 custo {level}: triangulos={triangles} pecas={renderers} luzes={cost[level].lights}");
                Object.Destroy(app.gameObject);
                yield return null;
                yield return null;
            }
            Assert.LessOrEqual(cost[GameApp.SecretLevel].triangles, cost[Host].triangles, "triângulos");
            Assert.LessOrEqual(cost[GameApp.SecretLevel].renderers, cost[Host].renderers, "peças desenhadas");
        }
    }
}
