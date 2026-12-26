using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;

namespace Bento.Tests
{
    /// <summary>Contas da entrada do chefão (cartão 113) que não precisam de cena: tabelas, músicas e o mundo sem diretor.</summary>
    public class Chefao113EntradaTests
    {
        private static readonly string[] Bosses =
        {
            "boss_frog", "boss_bull", "boss_flower", "boss_armadillo", "boss_bird", "boss_eagle", "boss_magma", "boss_yeti",
            "boss_worm", "boss_glow", "boss_shadow", "boss_storm", "boss_duo", "boss_robot", "boss_slime"
        };

        [Test]
        public void Chefao113_todo_chefao_tem_um_jeito_de_chegar_e_o_resto_cai_em_drop()
        {
            foreach (var boss in Bosses) Assert.IsTrue(System.Enum.IsDefined(typeof(BossIntro.Arrival), BossIntro.ArrivalFor(boss)), boss);
            Assert.AreEqual(BossIntro.Arrival.Drop, BossIntro.ArrivalFor("chefao_novo"));
            Assert.AreEqual(BossIntro.Arrival.Drop, BossIntro.ArrivalFor(null));
            Assert.AreEqual(BossIntro.Arrival.Fly, BossIntro.ArrivalFor("boss_eagle"));
            Assert.AreEqual(BossIntro.Arrival.Rise, BossIntro.ArrivalFor("boss_worm"));
            Assert.AreEqual(BossIntro.Arrival.Walk, BossIntro.ArrivalFor("boss_yeti"));
        }

        [Test]
        public void Chefao113_cada_chefao_tem_a_sua_musica_e_ela_e_diferente_das_outras()
        {
            var lengths = new System.Collections.Generic.List<int>();
            var heads = new System.Collections.Generic.List<float[]>();
            foreach (var boss in Bosses)
            {
                Assert.AreEqual(boss, BossIntro.TrackFor(boss), boss);
                var tune = Music.BuildTune(boss);
                Assert.IsNotNull(tune, boss);
                foreach (var other in heads) CollectionAssert.AreNotEqual(other, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Take(tune, 20000)), boss + " soa igual a outro");
                heads.Add(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Take(tune, 20000)));
                lengths.Add(tune.Length);
            }
            Assert.AreEqual(Music.Boss, BossIntro.TrackFor("chefao_novo"), "sem música própria: a de sempre");
            Assert.AreEqual(Music.Boss, BossIntro.TrackFor(null));
        }

        [Test]
        public void Chefao113_soltar_as_musicas_de_luta_guarda_so_a_que_toca()
        {
            Music.Generated("boss_frog");
            var keep = Music.Generated("boss_bull");
            Music.ReleaseBattleTracks("boss_bull");
            Assert.AreSame(keep, Music.Generated("boss_bull"));
        }

        [Test]
        public void Chefao113_sem_diretor_de_cenas_a_entrada_nao_comeca()
        {
            Assert.IsNull(BossIntro.Play(new GameContext(), null, "arena", null, "boss_frog", UnityEngine.Vector3.zero, 8f, null, null));
        }

        [Test]
        public void Chefao113_o_aperto_no_canto_da_pausa_nao_conta()
        {
            Assert.IsTrue(ReadyInput.InPauseCorner(new UnityEngine.Vector2(UnityEngine.Screen.width - 5f, UnityEngine.Screen.height - 5f)));
            Assert.IsFalse(ReadyInput.InPauseCorner(new UnityEngine.Vector2(UnityEngine.Screen.width * 0.5f, UnityEngine.Screen.height * 0.3f)));
        }
    }
}
