using Bento.Core;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Barra de ferramentas (cartão 112): padrões do save antigo, lugares, guardar/devolver, desligar e modos.</summary>
    public class Barra112BeltTests
    {
        private static readonly string[] Tools = { "umbrella", "jetpack", "shield", "magnet", "lantern", "skate" };

        private static ItemBelt Make(BarMode mode, out Inventory inv, int owned = 6)
        {
            var events = new EventBus();
            inv = new Inventory(events);
            var belt = new ItemBelt(events);
            foreach (var t in Tools) belt.Register(t, t);
            belt.AllowForLevel(Tools);
            for (var i = 0; i < owned; i++) belt.Give(Tools[i]);
            belt.Configure(mode, inv);
            return belt;
        }

        [Test]
        public void Facil_nao_muda_nada_e_nao_grava_chaves()
        {
            var belt = Make(BarMode.Free, out var inv);
            Assert.AreEqual(7, belt.Available.Count);
            foreach (var t in Tools) { Assert.AreEqual(0, inv.Get(ItemBelt.BarKey + t)); Assert.AreEqual(0, inv.Get(ItemBelt.OffKey + t)); }
        }

        [Test]
        public void Normal_save_antigo_enche_a_barra_de_5_com_a_bolha_e_guarda_o_resto()
        {
            var belt = Make(BarMode.Bar, out _);
            Assert.AreEqual(5, belt.Slots);
            Assert.AreEqual(5, belt.BarCount);
            Assert.AreEqual(5, belt.Available.Count);
            Assert.IsTrue(belt.OnBar("umbrella"));
            Assert.IsFalse(belt.OnBar("skate"));
        }

        [Test]
        public void Dificil_tem_3_lugares()
        {
            var belt = Make(BarMode.BarToggle, out _);
            Assert.AreEqual(3, belt.Slots);
            Assert.AreEqual(3, belt.Available.Count);
        }

        [Test]
        public void Guardar_libera_lugar_e_devolver_com_barra_cheia_falha()
        {
            var belt = Make(BarMode.Bar, out _);
            Assert.IsFalse(belt.ReturnToBar("skate"));
            Assert.IsTrue(belt.StoreAway("umbrella"));
            Assert.IsFalse(belt.OnBar("umbrella"));
            Assert.IsTrue(belt.ReturnToBar("skate"));
            Assert.IsTrue(belt.OnBar("skate"));
        }

        [Test]
        public void Bolha_nunca_sai_da_barra_nem_desliga()
        {
            var belt = Make(BarMode.BarToggle, out _);
            Assert.IsFalse(belt.StoreAway(ItemBelt.Bubbler));
            Assert.IsFalse(belt.SetOff(ItemBelt.Bubbler, true));
            Assert.IsFalse(belt.IsOff(ItemBelt.Bubbler));
        }

        [Test]
        public void Desligar_so_vale_no_dificil_e_tira_a_ferramenta_da_mao()
        {
            var normal = Make(BarMode.Bar, out _);
            Assert.IsFalse(normal.SetOff("umbrella", true));
            var hard = Make(BarMode.BarToggle, out _);
            Assert.IsTrue(hard.Select("umbrella"));
            Assert.IsTrue(hard.InHand("umbrella"));
            Assert.IsTrue(hard.SetOff("umbrella", true));
            Assert.IsTrue(hard.IsActive("umbrella"));
            Assert.IsFalse(hard.InHand("umbrella"));
            hard.ToggleActive();
            Assert.IsTrue(hard.InHand("umbrella"));
        }

        [Test]
        public void Trocar_do_dificil_para_o_normal_e_voltar_mantem_as_escolhas()
        {
            var belt = Make(BarMode.BarToggle, out var inv);
            belt.SetOff("jetpack", true);
            belt.Configure(BarMode.Bar, inv);
            Assert.AreEqual(5, belt.BarCount);
            Assert.IsFalse(belt.IsOff("jetpack"));
            belt.Configure(BarMode.BarToggle, inv);
            Assert.IsTrue(belt.IsOff("jetpack"));
        }

        [Test]
        public void O_que_a_crianca_guardou_nao_volta_no_normal()
        {
            var belt = Make(BarMode.BarToggle, out var inv);
            Assert.IsTrue(belt.StoreAway("umbrella"));
            belt.Configure(BarMode.Bar, inv);
            Assert.IsFalse(belt.OnBar("umbrella"));
            Assert.AreEqual(5, belt.BarCount);
        }

        [Test]
        public void ModeOf_mapeia_os_niveis()
        {
            Assert.AreEqual(BarMode.Free, ItemBelt.ModeOf(DifficultyLevel.Easy));
            Assert.AreEqual(BarMode.Bar, ItemBelt.ModeOf(DifficultyLevel.Normal));
            Assert.AreEqual(BarMode.BarToggle, ItemBelt.ModeOf(DifficultyLevel.Hard));
        }

        [Test]
        public void Contadores_do_guia_somam_e_nao_mexem_na_dificuldade()
        {
            var store = new MemorySaveStore();
            Difficulty.Save(store, 0, DifficultyLevel.Hard);
            Difficulty.SaveCounter(store, 0, Difficulty.GuideKind, 1);
            Assert.AreEqual(1, Difficulty.LoadCounter(store, 0, Difficulty.GuideKind));
            Assert.AreEqual(DifficultyLevel.Hard, Difficulty.Load(store, 0));
        }
    }
}
