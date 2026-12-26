using System;
using System.IO;
using System.Linq;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 106: mochila a jato cedo e fácil de achar, que fica no cinto, e corrida com mais fôlego.</summary>
    public class Jato106Tests
    {
        private const string Story = "nave-do-bipe";
        private const string Fixture = "ipad-20261224-1957-save-0.json";

        private static EntityDef[] JetPickups(LevelDef def) =>
            def.entities.Where(e => e.type == "itempickup" && new Params(e.args).GetString("id", "") == JetpackTool.Name).ToArray();

        [Test]
        public void Jato106_mochila_aparece_nas_tres_primeiras_fases()
        {
            var levels = LevelLoader.Levels(Story);
            var early = levels.Take(3).Where(id => JetPickups(LevelLoader.Load(Story, id)).Length > 0).ToArray();
            CollectionAssert.IsNotEmpty(early, "nenhuma das 3 primeiras fases tem a mochila");
            var def = LevelLoader.Load(Story, early[0]);
            CollectionAssert.Contains(def.items, JetpackTool.Name, "a fase da mochila deixa usar a mochila");
        }

        [Test]
        public void Jato106_pilar_da_caverna_pede_a_mochila()
        {
            var def = LevelLoader.Load(Story, "caverna-1");
            var pickup = JetPickups(def).Single();
            var pillar = def.entities.Single(e => e.type == "block" && Vector2.Distance(new Vector2(e.x, e.z), new Vector2(pickup.x, pickup.z)) < 12f);
            var h = new Params(pillar.args).GetFloat("h", 1f);
            var motor = new MotorSettings();
            Assert.Greater(h, motor.JumpHeight + motor.DoubleJumpHeight, "o pulo duplo não alcança: precisa do jato");
            Assert.Less(h + 0.5f, JetpackTool.MaxHeightM, "o jato alcança o topo");
            var nutsOnTop = def.entities.Count(e => e.type == "nut" && Mathf.Abs(e.x - pillar.x) <= 1.5f && Mathf.Abs(e.z - pillar.z) <= 1.5f && e.y > h);
            Assert.AreEqual(3, nutsOnTop, "prêmio em cima do pilar");
            // Pedestal no chão do caminho, perto de onde se nasce.
            var start = Enumerable.Range(0, def.Rows).SelectMany(r => Enumerable.Range(0, def.things[r].Length).Select(c => (r, c)))
                .First(rc => def.things[rc.r][rc.c] == 'S');
            var spawn = def.CellCenter(start.r, start.c);
            Assert.Less(Vector2.Distance(new Vector2(spawn.x, spawn.z), new Vector2(pickup.x, pickup.z)), 15f, "perto do começo");
        }

        [Test]
        public void Jato106_depois_de_achar_a_mochila_toda_fase_seguinte_deixa_usar()
        {
            var levels = LevelLoader.Levels(Story);
            var first = Array.FindIndex(levels, id => JetPickups(LevelLoader.Load(Story, id)).Length > 0);
            Assert.GreaterOrEqual(first, 0);
            for (var i = first; i < levels.Length; i++)
                CollectionAssert.Contains(LevelLoader.Load(Story, levels[i]).items, JetpackTool.Name, levels[i]);
        }

        [Test]
        public void Jato106_save_do_ipad_abre_igual_e_a_fase_atual_tem_a_mochila()
        {
            var path = Path.Combine(Application.dataPath, "Bento", "Tests", "EditMode", "Historia93", "Fixtures", Fixture);
            var data = SaveData.FromJson(File.ReadAllText(path));
            var belt = new ItemBelt(new EventBus());
            belt.Register(JetpackTool.Name, "jetpack");
            belt.Register("boomerang", "boomerang");
            belt.Load(data.items, data.activeItem);
            CollectionAssert.AreEqual(new[] { "boomerang" }, belt.Owned, "o cinto do save fica igual");
            Assert.IsFalse(belt.Owns(JetpackTool.Name), "a criança ainda não tem a mochila");
            // A fase em que a criança parou agora tem a mochila (as fases com ela já tinham sido jogadas antes).
            var current = LevelLoader.Load(data.story, data.level);
            Assert.AreEqual(1, JetPickups(current).Length, data.level);
            CollectionAssert.Contains(current.items, JetpackTool.Name);
        }

        [Test]
        public void Jato106_corrida_dura_vinte_e_quatro_segundos_e_volta_rapido()
        {
            // Cartão 119: o fôlego dobrou (eram 12 s); gasto e recarga por segundo iguais.
            var s = new MotorSettings();
            Assert.AreEqual(24f, s.RunStaminaSeconds, 0.001f);
            Assert.AreEqual(4f, s.RunRefillSeconds, 0.001f);
            Assert.LessOrEqual(s.RunRefillDelay, 0.3f);
            // Mergulho e escorregão custam o mesmo de antes em segundos de corrida (1,8 s): dá para fazer ~13 seguidos.
            Assert.AreEqual(0.075f, s.DiveStaminaCost, 0.001f);
            Assert.AreEqual(0.075f, s.SlideStaminaCost, 0.001f);
        }

        [Test]
        public void Jato106_cinto_publica_item_novo_uma_vez()
        {
            var bus = new EventBus();
            var granted = 0;
            using (bus.Subscribe<ItemGranted>(e => granted++))
            {
                var belt = new ItemBelt(bus);
                belt.Register(JetpackTool.Name, "jetpack");
                belt.AllowForLevel(new[] { JetpackTool.Name });
                belt.Give(JetpackTool.Name);
                belt.Give(JetpackTool.Name);
                Assert.AreEqual(1, granted);
                Assert.AreEqual(JetpackTool.Name, belt.Active);
            }
        }
    }
}
