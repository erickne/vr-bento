using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Conteúdo da fase escondida (cartão 104): fora da lista de fases, fechada por paredes, portas em ordem, presente fora do catálogo.</summary>
    public class Oculta104ContentTests
    {
        private const string Story = "nave-do-bipe";
        private const string Level = "oculta";
        private const string Host = "caverna-3";

        private static string Type(LevelDef def, char key)
        {
            var legend = def.legend.FirstOrDefault(l => !string.IsNullOrEmpty(l.key) && l.key[0] == key);
            return legend == null ? "" : legend.type + " " + legend.args;
        }

        // Células alcançáveis a pé a partir do S; open = sinais de porta já dados.
        private static HashSet<Vector2Int> Reach(LevelDef def, params string[] open)
        {
            var rows = def.things.Length; var cols = def.things[0].Length;
            var start = new Vector2Int(-1, -1);
            for (var r = 0; r < rows; r++) for (var c = 0; c < cols; c++) if (def.things[r][c] == 'S') start = new Vector2Int(c, r);
            var seen = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var to = at + d;
                    if (to.x < 0 || to.y < 0 || to.x >= cols || to.y >= rows || seen.Contains(to)) continue;
                    var type = Type(def, def.things[to.y][to.x]);
                    if (type.StartsWith("owall")) continue;
                    if (type.StartsWith("odoor") && !open.Any(s => type.Contains("signal=" + s))) continue;
                    seen.Add(to);
                    queue.Enqueue(to);
                }
            }
            return seen;
        }

        private static bool Reaches(LevelDef def, HashSet<Vector2Int> reach, string typeAndArg) =>
            reach.Any(p => Type(def, def.things[p.y][p.x]).Contains(typeAndArg));

        [Test]
        public void Oculta104_fase_existe_e_fica_fora_da_lista_de_fases()
        {
            var def = LevelLoader.Load(Story, Level);
            Assert.IsNotNull(def);
            Assert.AreEqual("oculta", def.theme);
            CollectionAssert.DoesNotContain(LevelLoader.Levels(Story), Level, "a fase escondida não entra na jornada nem no mapa");
            CollectionAssert.Contains(LevelLoader.Levels(Story), Host);
        }

        [Test]
        public void Oculta104_tema_amarelo_registrado_escuro_e_sem_cenario()
        {
            Assert.IsTrue(ThemeRegistry.TryGet("oculta", out var theme));
            Assert.Greater(theme.Look.Dark, 0.1f, "luz baixa: quem ilumina são os painéis do teto");
            Assert.AreEqual("hum", theme.Ambience);
            CollectionAssert.Contains(Ambience.Sounds, "hum");
            Assert.AreNotSame(Ambience.LayersOf("forest"), Ambience.LayersOf("hum"));
        }

        [Test]
        public void Oculta104_paredes_fecham_a_volta_toda()
        {
            var def = LevelLoader.Load(Story, Level);
            var rows = def.things.Length; var cols = def.things[0].Length;
            for (var r = 0; r < rows; r++)
                for (var c = 0; c < cols; c++)
                {
                    if (r != 0 && c != 0 && r != rows - 1 && c != cols - 1) continue;
                    StringAssert.StartsWith("owall", Type(def, def.things[r][c]), $"borda aberta em {r},{c}");
                }
        }

        [Test]
        public void Oculta104_portas_abrem_em_ordem_e_tudo_e_alcancavel()
        {
            var def = LevelLoader.Load(Story, Level);
            var first = Reach(def);
            Assert.IsTrue(Reaches(def, first, "plate signal=oculta-a"), "a placa da primeira porta fica no trecho livre");
            Assert.IsFalse(Reaches(def, first, "oswitch signal=oculta-b"));
            var second = Reach(def, "oculta-a");
            Assert.IsTrue(Reaches(def, second, "oswitch signal=oculta-b"));
            Assert.IsFalse(Reaches(def, second, "creature"));
            var third = Reach(def, "oculta-a", "oculta-b");
            Assert.IsTrue(Reaches(def, third, "creature"));
            Assert.IsTrue(Reaches(def, third, "pen"));
            Assert.IsTrue(Reaches(def, third, "oswitch signal=oculta-c"));
            // Com tudo aberto, toda célula que não é parede é alcançável (nenhum quarto fechado).
            var all = Reach(def, "oculta-a", "oculta-b", "oculta-c");
            for (var r = 0; r < def.things.Length; r++)
                for (var c = 0; c < def.things[r].Length; c++)
                    if (!Type(def, def.things[r][c]).StartsWith("owall"))
                        Assert.IsTrue(all.Contains(new Vector2Int(c, r)), $"célula presa em {r},{c}");
        }

        [Test]
        public void Oculta104_entrada_fica_na_fase_da_caverna_e_so_la()
        {
            var host = LevelLoader.Load(Story, Host);
            Assert.AreEqual(1, host.entities.Count(e => e.type == "oentrance"));
            foreach (var id in LevelLoader.Levels(Story))
                if (id != Host) Assert.IsFalse(LevelLoader.Load(Story, id).entities.Any(e => e.type == "oentrance"), id);
            var def = LevelLoader.Load(Story, Level);
            Assert.AreEqual(1, def.entities.Count(e => e.type == "oexit"));
            Assert.AreEqual(1, def.entities.Count(e => e.type == "secret" && e.args.Contains(CosmeticCatalog.SecretLamp)));
        }

        [Test]
        public void Oculta104_chefe_fecha_a_fase_e_guarda_o_presente()
        {
            var def = LevelLoader.Load(Story, Level);
            var arena = def.entities.Single(e => e.type == "arena");
            StringAssert.Contains("boss=boss_shadow", arena.args);
            // A missão do chefão é a primeira: sinal só conta na missão da vez, e ela pode ser vencida a qualquer hora.
            Assert.AreEqual("signal:boss", def.missions[0].steps[0].goal);
            Assert.AreEqual("signal:" + "oculta-sair", def.missions[def.missions.Length - 1].steps[0].goal);
            var gift = def.entities.Single(e => e.type == "secret");
            StringAssert.Contains("signal=boss", gift.args);
            Assert.AreEqual(arena.x, gift.x, 0.01f);
            Assert.AreEqual(arena.z, gift.z, 0.01f);
            // Só se chega à arena pela porta que o último interruptor abre.
            Assert.IsTrue(def.legend.Any(l => l.type == "odoor" && l.args == "signal=oculta-c"));
        }

        [Test]
        public void Oculta104_presente_existe_mas_fica_fora_do_catalogo_das_historinhas()
        {
            var lamp = CosmeticCatalog.Find(CosmeticCatalog.SecretLamp);
            Assert.IsNotNull(lamp);
            Assert.AreEqual(CosmeticSlot.Head, lamp.Slot);
            Assert.IsFalse(CosmeticCatalog.All.Any(c => c.Id == lamp.Id));
            Assert.IsFalse(CosmeticCatalog.ForStory(CosmeticCatalog.SpaceStory).Any(c => c.Id == lamp.Id));
            Assert.AreEqual(1, CosmeticCatalog.ForWorld(CosmeticCatalog.SecretWorld).Count);
        }

        [Test]
        public void Oculta104_guarda_roupa_so_mostra_o_presente_depois_de_achado()
        {
            var game = new GameContext();
            using (var wardrobe = new Wardrobe(game))
            {
                var before = wardrobe.Items.Count;
                Assert.IsFalse(wardrobe.ForSlot(CosmeticSlot.Head).Any(c => c.Id == CosmeticCatalog.SecretLamp));
                game.Events.Publish(new SecretFound { Id = CosmeticCatalog.SecretLamp });
                Assert.IsTrue(wardrobe.Owns(CosmeticCatalog.SecretLamp));
                Assert.AreEqual(before + 1, wardrobe.Items.Count);
                Assert.IsTrue(wardrobe.ForSlot(CosmeticSlot.Head).Any(c => c.Id == CosmeticCatalog.SecretLamp));
            }
        }
    }
}
