using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 105: os 15 itens novos do guarda-roupa e os 5 itens de uso existem, têm desenho e ícone, estão escondidos
    /// nas fases (ao alcance) e não mexem em nada do que um save antigo já tinha.
    /// </summary>
    public class Itens105Tests
    {
        private static readonly string[] Tools = { SpringBootsTool.Name, UmbrellaTool.Name, LanternTool.Name, ShieldTool.Name, SkateTool.Name };

        // Save de antes do cartão: itens de cinto e roupas antigas, nas duas historinhas.
        private const string OldProfile =
            "{\"version\":1,\"story\":\"nave-do-bipe\",\"level\":\"caverna-2\",\"mission\":\"m2\",\"step\":1," +
            "\"abilities\":[\"double_jump\"],\"items\":[\"jetpack\",\"magnet\"],\"activeItem\":\"magnet\"," +
            "\"inventory\":[{\"kind\":\"nut\",\"total\":12},{\"kind\":\"skin:floresta_chapeu\",\"total\":1}," +
            "{\"kind\":\"skin:caverna_morcego\",\"total\":1},{\"kind\":\"wear:head:floresta_chapeu\",\"total\":1}," +
            "{\"kind\":\"wear:back:caverna_morcego\",\"total\":1}]," +
            "\"completedLevels\":[\"floresta-1\",\"lago-1\"],\"respawnX\":1.0,\"respawnY\":2.0,\"respawnZ\":3.0,\"hasRespawn\":true," +
            "\"stories\":[{\"story\":\"espaco\",\"data\":\"{\\\"version\\\":1,\\\"story\\\":\\\"espaco\\\",\\\"level\\\":\\\"marte-1\\\"," +
            "\\\"mission\\\":\\\"fogo\\\",\\\"step\\\":0,\\\"abilities\\\":[],\\\"inventory\\\":[{\\\"kind\\\":\\\"skin:lua_aneis\\\",\\\"total\\\":1}," +
            "{\\\"kind\\\":\\\"wear:head:lua_aneis\\\",\\\"total\\\":1}]," +
            "\\\"completedLevels\\\":[\\\"lua-1\\\"],\\\"respawnX\\\":0.0,\\\"respawnY\\\":0.0,\\\"respawnZ\\\":0.0,\\\"hasRespawn\\\":false," +
            "\\\"stories\\\":[]}\"}]}";

        private static List<(string level, string type, string id)> Hidden(string story)
        {
            var found = new List<(string, string, string)>();
            foreach (var level in LevelLoader.Levels(story))
                foreach (var p in ContentStories.Pieces(LevelLoader.Load(story, level)))
                    if (p.type == "secret" || p.type == "itempickup") found.Add((level, p.type, p.args.GetString("id", "")));
            return found;
        }

        // As duas levas do cartão: as 15 primeiras e as 6 do começo da jornada.
        private static readonly string[] NewIds = CosmeticCatalog.Ids105.Concat(CosmeticCatalog.Ids105Inicio).ToArray();

        [Test]
        public void Itens105_vinte_e_uma_roupas_novas_com_desenho_e_vida()
        {
            Assert.AreEqual(15, CosmeticCatalog.Ids105.Length);
            Assert.AreEqual(6, CosmeticCatalog.Ids105Inicio.Length);
            Assert.AreEqual(21, NewIds.Distinct().Count());
            var marked = 0;
            foreach (var id in NewIds)
            {
                var item = CosmeticCatalog.Find(id);
                Assert.IsNotNull(item, id);
                StringAssert.StartsWith(item.World + "_", id, "o id começa pelo mundo");
                if (item.Slot == CosmeticSlot.Body) { Assert.AreNotEqual(item.Main, item.Accent, id); continue; }
                var anchor = new GameObject("Anchor_" + id);
                item.Build(anchor.transform);
                Assert.GreaterOrEqual(anchor.GetComponentsInChildren<MeshRenderer>().Length, 3, id + " tem pouca peça para se ler");
                foreach (var filter in anchor.GetComponentsInChildren<MeshFilter>()) Assert.IsNotNull(filter.sharedMesh, id);
                // Cabe no boneco: nada passa de 1,2 m do ponto de encaixe.
                var bounds = new Bounds(anchor.transform.position, Vector3.zero);
                foreach (var r in anchor.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(r.bounds);
                Assert.Less(bounds.extents.magnitude, 1.2f, id + " grande demais");
                if (anchor.GetComponentsInChildren<MeshFilter>().Any(f => f.sharedMesh.name.StartsWith("vida_"))) marked++;
                Object.DestroyImmediate(anchor);
            }
            // Todos menos os óculos (parados de propósito) e a cor de ferrugem têm vida parada: hélice, pano, antena...
            if (Vida.On) Assert.GreaterOrEqual(marked, 19);
            // Entraram no fim: os quadrinhos de antes não mudam de lugar em nenhuma aba.
            Assert.AreEqual("floresta_chapeu", CosmeticCatalog.ForStory(StoryCatalog.Default)[0].Id);
            Assert.AreEqual("floresta_helice", CosmeticCatalog.ForStory(StoryCatalog.Default)[39].Id);
            Assert.AreEqual("floresta_abelha", CosmeticCatalog.ForStory(StoryCatalog.Default)[48].Id);
            Assert.AreEqual("lua_capacete", CosmeticCatalog.ForStory("espaco")[9].Id);
        }

        [Test]
        public void Itens105_as_seis_roupas_do_comeco_ficam_nas_doze_primeiras_fases_uma_por_fase()
        {
            var first = LevelLoader.Levels(StoryCatalog.Default).Take(12).ToList();
            var hidden = Hidden(StoryCatalog.Default).Where(h => h.type == "secret" && CosmeticCatalog.Ids105Inicio.Contains(h.id)).ToList();
            Assert.AreEqual(6, hidden.Count);
            Assert.AreEqual(6, hidden.Select(h => h.level).Distinct().Count(), "uma por fase");
            foreach (var h in hidden)
            {
                CollectionAssert.Contains(first, h.level, h.id + " tem de estar no começo da jornada");
                // Longe de onde se pega a mochila a jato (outro cartão cuida dela).
                Assert.AreNotEqual("caverna-1", h.level, h.id);
            }
        }

        [Test]
        public void Itens105_cada_roupa_nova_esta_escondida_uma_vez_no_mundo_dela_e_da_para_alcancar()
        {
            var errors = new List<string>();
            foreach (var story in ContentStories.Stories)
            {
                var hidden = Hidden(story).Where(h => h.type == "secret").ToList();
                foreach (var item in CosmeticCatalog.ForStory(story).Where(c => NewIds.Contains(c.Id)))
                {
                    var where = hidden.Where(h => h.id == item.Id).ToList();
                    if (where.Count != 1) { errors.Add($"{item.Id}: em {where.Count} fases"); continue; }
                    if (!where[0].level.StartsWith(item.World + "-")) errors.Add($"{item.Id} fora do mundo dele: {where[0].level}");
                    var def = LevelLoader.Load(story, where[0].level);
                    if (!ReachabilityTests.ReachableAtEnd(def).Any(p => p.type == "secret" && p.args.GetString("id", "") == item.Id))
                        errors.Add($"{where[0].level}: '{item.Id}' fora de alcance");
                }
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Itens105_cada_item_de_uso_tem_onde_pegar_nas_duas_historinhas_e_vale_na_fase()
        {
            var errors = new List<string>();
            foreach (var story in ContentStories.Stories)
            {
                var pickups = Hidden(story).Where(h => h.type == "itempickup").ToList();
                foreach (var tool in Tools)
                {
                    var where = pickups.Where(h => h.id == tool).ToList();
                    if (where.Count == 0) { errors.Add($"{story}: sem {tool} para pegar"); continue; }
                    foreach (var (level, _, _) in where)
                    {
                        var def = LevelLoader.Load(story, level);
                        if (!def.items.Contains(tool)) errors.Add($"{level}: {tool} está na fase mas não vale nela");
                        if (!ReachabilityTests.ReachableAtEnd(def).Any(p => p.type == "itempickup" && p.args.GetString("id", "") == tool))
                            errors.Add($"{level}: {tool} fora de alcance");
                    }
                }
                // Todo item de pegar numa fase vale nela (senão o ícone não aparece no cinto).
                foreach (var (level, _, id) in pickups)
                    if (!LevelLoader.Load(story, level).items.Contains(id)) errors.Add($"{level}: {id} não está em items");
            }
            // Na Lua a gravidade é 0,3: o pulão das botas passaria por cima das paredes, então lá elas ficam guardadas.
            foreach (var level in LevelLoader.Levels("espaco").Where(l => l.StartsWith("lua-")))
                CollectionAssert.DoesNotContain(LevelLoader.Load("espaco", level).items, SpringBootsTool.Name, level);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Itens105_itens_de_uso_entram_no_cinto_depois_dos_de_antes_e_tem_icone_proprio()
        {
            var game = TestKit.Game(out var player, out _);
            var root = new GameObject("Itens105Belt");
            BubblerTool.Attach(game, root.transform);
            ToyBelt.Attach(game, root.transform);
            CollectionAssert.AreEqual(
                new[] { "bubbler", "jetpack", "icegun", "magnet", "boomerang", "paint", "blower", "springboots", "umbrella", "lantern", "shield", "skate" },
                game.Items.Registered.ToArray());
            var names = Icons.Names.ToList();
            var icons = new HashSet<string>();
            foreach (var tool in Tools)
            {
                var icon = game.Items.IconOf(tool);
                CollectionAssert.Contains(names, icon, tool);
                Assert.IsTrue(icons.Add(icon), tool + " repete ícone");
                var sprite = Icons.Get(icon);
                Assert.IsNotNull(sprite, tool);
                var painted = sprite.texture.GetPixels32().Count(p => p.a > 128);
                Assert.Greater(painted, 128 * 128 / 8, icon + " quase vazio");
            }
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(player.Body.gameObject);
            if (game.LevelRoot != null) Object.DestroyImmediate(game.LevelRoot.gameObject);
        }

        [Test]
        public void Itens105_save_antigo_abre_igual_e_os_novos_nascem_por_achar()
        {
            foreach (var story in ContentStories.Stories)
            {
                var game = TestKit.Game(out var player, out _);
                var root = new GameObject("Itens105Save");
                BubblerTool.Attach(game, root.transform);
                ToyBelt.Attach(game, root.transform);
                var data = StoryProgress.ForStory(SaveData.FromJson(OldProfile), story);
                Assert.IsNotNull(data, story);
                var service = new SaveService(game, new MemorySaveStore(), 0, story);
                service.Apply(data);
                using (var w = new Wardrobe(game, story))
                {
                    if (story == StoryCatalog.Default)
                    {
                        Assert.AreEqual("caverna-2", data.level);
                        Assert.AreEqual("m2", data.mission);
                        Assert.IsTrue(w.Owns("floresta_chapeu") && w.Owns("caverna_morcego"));
                        Assert.AreEqual("floresta_chapeu", w.Worn(CosmeticSlot.Head));
                        Assert.AreEqual("caverna_morcego", w.Worn(CosmeticSlot.Back));
                        Assert.AreEqual(1, w.OwnedCount(CosmeticWorld.Forest));
                        Assert.AreEqual(9, w.TotalCount(CosmeticWorld.Forest), "o contador ganha os itens novos como pendentes");
                        Assert.IsTrue(game.Items.Owns("jetpack") && game.Items.Owns("magnet"));
                        Assert.AreEqual(12, game.Inventory.Get("nut"));
                    }
                    else
                    {
                        Assert.IsTrue(w.Owns("lua_aneis"));
                        Assert.AreEqual("lua_aneis", w.Worn(CosmeticSlot.Head));
                        Assert.AreEqual(5, w.TotalCount(CosmeticWorld.Moon));
                    }
                    foreach (var id in NewIds) Assert.IsFalse(w.Owns(id), id + " não pode nascer achado");
                }
                foreach (var tool in Tools) Assert.IsFalse(game.Items.Owns(tool), tool + " não pode nascer achado");
                // Gravar de novo não perde nem inventa nada.
                var again = service.Capture(data.level, null);
                CollectionAssert.AreEquivalent(data.items ?? new string[0], again.items, story);
                CollectionAssert.AreEquivalent(
                    data.inventory.Where(c => c.kind.StartsWith("skin:") || c.kind.StartsWith("wear:")).Select(c => c.kind + "=" + c.total).ToList(),
                    again.inventory.Where(c => c.kind.StartsWith("skin:") || c.kind.StartsWith("wear:")).Select(c => c.kind + "=" + c.total).ToList(), story);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(player.Body.gameObject);
                if (game.LevelRoot != null) Object.DestroyImmediate(game.LevelRoot.gameObject);
            }
        }

        [Test]
        public void Itens105_achar_e_pegar_gravam_e_voltam_no_save()
        {
            var game = TestKit.Game(out var player, out _);
            var root = new GameObject("Itens105Round");
            BubblerTool.Attach(game, root.transform);
            ToyBelt.Attach(game, root.transform);
            var store = new MemorySaveStore();
            var service = new SaveService(game, store, 0, StoryCatalog.Default);
            using (var w = new Wardrobe(game, StoryCatalog.Default))
            {
                game.Events.Publish(new SecretFound { Id = "floresta_helice" });
                Assert.IsTrue(w.Owns("floresta_helice"));
                w.Wear("floresta_helice");
                Assert.AreEqual("floresta_helice", w.Worn(CosmeticSlot.Head));
            }
            game.Items.AllowForLevel(Tools);
            game.Items.Give(UmbrellaTool.Name);
            game.Items.Select(UmbrellaTool.Name);
            var back = SaveData.FromJson(service.Capture("floresta-6", null).ToJson());
            CollectionAssert.Contains(back.items, UmbrellaTool.Name);
            Assert.AreEqual(UmbrellaTool.Name, back.activeItem);
            Assert.IsTrue(back.inventory.Any(c => c.kind == "skin:floresta_helice" && c.total > 0));
            Assert.IsTrue(back.inventory.Any(c => c.kind == "wear:head:floresta_helice" && c.total > 0));
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(player.Body.gameObject);
            if (game.LevelRoot != null) Object.DestroyImmediate(game.LevelRoot.gameObject);
        }
    }
}
