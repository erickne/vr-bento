using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Lógica pura dos movimentos novos dos vilões: relógios, contas do arco, mira, justiça e dificuldade.</summary>
    public class VillainsMovesTests
    {
        private static void Run(MoveClock c, float seconds, float step = 0.02f)
        {
            for (var t = 0f; t < seconds; t += step) c.Tick(step);
        }

        [Test]
        public void Relogio_passa_por_aviso_acao_fraqueza_e_pausa()
        {
            var c = new MoveClock(1f, 0.5f, 2f, 3f, 0f);
            Assert.IsTrue(c.CanStart);
            Assert.IsTrue(c.Start());
            Assert.AreEqual(MovePhase.Warn, c.Phase);
            Assert.IsFalse(c.Start(), "não começa duas vezes");
            Run(c, 1.01f);
            Assert.AreEqual(MovePhase.Act, c.Phase);
            Run(c, 0.52f);
            Assert.AreEqual(MovePhase.Weak, c.Phase);
            Run(c, 2.02f);
            Assert.AreEqual(MovePhase.Ready, c.Phase);
            Assert.IsFalse(c.CanStart, "descansa antes do próximo");
            Run(c, 3.02f);
            Assert.IsTrue(c.CanStart);
        }

        [Test]
        public void Relogio_sem_acao_nem_fraqueza_volta_direto_a_pausa()
        {
            var c = new MoveClock(0.5f, 0f, 0f, 2f, 0f);
            c.Start();
            Run(c, 0.52f);
            Assert.AreEqual(MovePhase.Ready, c.Phase);
            Assert.Greater(c.Cooldown, 1.5f);
        }

        [Test]
        public void Bater_na_parede_estica_a_fraqueza_e_golpe_cancela()
        {
            var c = new MoveClock(0.1f, 5f, 2f, 1f, 0f);
            c.Start();
            Run(c, 0.12f);
            c.EndAct(1.5f);
            Assert.AreEqual(MovePhase.Weak, c.Phase);
            Assert.AreEqual(3f, c.Length, 0.001f);
            c.Cancel();
            Assert.AreEqual(MovePhase.Ready, c.Phase);
            Assert.IsFalse(c.CanStart);
        }

        [Test]
        public void Primeiro_ataque_espera()
        {
            var c = new MoveClock(1f, 1f, 1f, 1f, 2f);
            Assert.IsFalse(c.Start());
            Run(c, 2.02f);
            Assert.IsTrue(c.Start());
        }

        [Test]
        public void Facil_avisa_mais_tempo_descansa_mais_e_anda_mais_devagar()
        {
            var easy = Pace.For(DifficultyLevel.Easy);
            var normal = Pace.For(DifficultyLevel.Normal);
            var hard = Pace.For(DifficultyLevel.Hard);
            Assert.Less(easy.Speed, normal.Speed);
            Assert.Greater(easy.Warn, normal.Warn);
            Assert.Greater(easy.Rest, normal.Rest);
            Assert.Greater(easy.Weak, normal.Weak);
            Assert.Greater(hard.Speed, normal.Speed);
            Assert.Less(hard.Warn, normal.Warn);
            Assert.Greater(new SuperJumpMove(easy).Clock.WarnS, new SuperJumpMove(hard).Clock.WarnS);
            Assert.Greater(new ShootMove(easy, "mud").Clock.RestS, new ShootMove(normal, "mud").Clock.RestS);
            Assert.Less(new SprintMove(easy).Speed, new SprintMove(hard).Speed);
        }

        [Test]
        public void Dificuldade_vem_do_inventario()
        {
            var game = new GameContext();
            Assert.AreEqual(Pace.For(DifficultyLevel.Easy).Warn, Pace.From(game).Warn);
            game.Inventory.Add(Difficulty.SaveKind, 2);
            Assert.AreEqual(Pace.For(DifficultyLevel.Hard).Warn, Pace.From(game).Warn);
        }

        [Test]
        public void Arco_sai_e_chega_nos_pontos_e_sobe_no_meio()
        {
            var a = Vector3.zero; var b = new Vector3(6f, 0f, 0f);
            Assert.AreEqual(a, MoveMath.Arc(a, b, 3f, 0f));
            Assert.AreEqual(b, MoveMath.Arc(a, b, 3f, 1f));
            Assert.AreEqual(3f, MoveMath.Arc(a, b, 3f, 0.5f).y, 0.001f);
        }

        [Test]
        public void Velocidade_do_arco_acerta_o_alvo()
        {
            var from = new Vector3(0f, 2f, 0f);
            var to = new Vector3(5f, 0f, 3f);
            const float t = 1.3f, g = 6f;
            var v = MoveMath.ArcVelocity(from, to, t, g);
            var land = from + v * t + 0.5f * Vector3.down * g * t * t;
            Assert.Less((land - to).magnitude, 0.001f);
            Assert.AreEqual(0.9f, MoveMath.FlightTime(from, from + Vector3.right, 6f, 0.9f, 2f), 0.001f);
            Assert.AreEqual(2f, MoveMath.FlightTime(from, from + Vector3.right * 40f, 6f, 0.9f, 2f), 0.001f);
        }

        [Test]
        public void Super_salto_mira_dentro_do_alcance_e_o_pouso_empurra_ou_pega()
        {
            var jump = new SuperJumpMove(Pace.Normal);
            Run(jump.Clock, SuperJumpMove.FirstS + 0.05f);
            Assert.IsTrue(jump.Begin(Vector3.zero, new Vector3(0f, 0f, 30f)));
            Assert.AreEqual(SuperJumpMove.ReachM, jump.Target.z, 0.001f);
            Assert.AreEqual(Landing.Squash, jump.Hit(jump.Target + Vector3.right * 0.3f));
            Assert.AreEqual(Landing.Push, jump.Hit(jump.Target + Vector3.right * 2f));
            Assert.AreEqual(Landing.Miss, jump.Hit(jump.Target + Vector3.right * 4f), "quem saiu do alvo escapa");
            var push = jump.Push(jump.Target + Vector3.right * 2f);
            Assert.Greater(push.x, 0f);
            Assert.Greater(push.y, 0f);
            Assert.IsTrue(SuperJumpMove.InRange(5f));
            Assert.IsFalse(SuperJumpMove.InRange(1f));
        }

        [Test]
        public void Super_salto_avisa_bem_mais_que_um_pulinho()
        {
            Assert.Greater(new SuperJumpMove(Pace.Normal).Clock.WarnS, 3f * new HopMove(Pace.Normal).Clock.WarnS);
            Assert.GreaterOrEqual(SuperJumpMove.CrouchS, 1f);
        }

        [Test]
        public void Corrida_trava_a_direcao_e_e_mais_rapida_que_a_crianca()
        {
            var sprint = new SprintMove(Pace.Normal);
            Run(sprint.Clock, SprintMove.FirstS + 0.05f);
            Assert.IsTrue(sprint.Begin(Vector3.zero, new Vector3(0f, 0f, 6f)));
            Assert.AreEqual(Vector3.forward, sprint.Dir);
            Assert.Greater(sprint.Speed, 5.5f, "mais que a corrida da criança");
            Assert.AreEqual(SprintMove.DashM / sprint.Speed, sprint.Clock.ActS, 0.001f);
            Run(sprint.Clock, sprint.Clock.WarnS + 0.05f);
            sprint.Bump(true);
            Assert.AreEqual(MovePhase.Weak, sprint.Clock.Phase);
            Assert.Greater(sprint.Clock.Length, sprint.Clock.WeakS, "parede: tonto por mais tempo");
        }

        [Test]
        public void Tiro_tem_cadencia_baixa()
        {
            var shot = new ShootMove(Pace.Normal, "nut");
            Assert.AreEqual("nut", shot.Kind);
            Assert.GreaterOrEqual(shot.Clock.RestS, 3f);
            Assert.GreaterOrEqual(shot.Clock.WarnS, 0.8f);
            Assert.IsTrue(ShootMove.InRange(8f));
            Assert.IsFalse(ShootMove.InRange(1f));
            Assert.IsFalse(ShootMove.InRange(30f));
        }

        [Test]
        public void Pulinho_nao_sobe_parede_alta_nem_desce_penhasco()
        {
            Assert.IsTrue(HopMove.Fits(Vector3.zero, new Vector3(2f, 1f, 0f)));
            Assert.IsFalse(HopMove.Fits(Vector3.zero, new Vector3(2f, 3f, 0f)));
            Assert.IsFalse(HopMove.Fits(Vector3.zero, new Vector3(2f, -5f, 0f)));
            var hop = new HopMove(Pace.Normal);
            Assert.IsTrue(hop.Begin(Vector3.zero, new Vector3(2.4f, 0f, 0f), 1f));
            Run(hop.Clock, hop.Clock.WarnS + hop.Clock.ActS * 0.5f);
            Assert.Greater(hop.Position.y, 1f, "passa por cima do obstáculo");
        }

        [Test]
        public void Quem_olha_quem_esta_atras_e_rebote()
        {
            Assert.IsTrue(MoveMath.Looking(Vector3.zero, Vector3.forward, new Vector3(1f, 0f, 5f), 55f));
            Assert.IsFalse(MoveMath.Looking(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -5f), 55f));
            Assert.IsTrue(MoveMath.Behind(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -2f)));
            Assert.IsFalse(MoveMath.Behind(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 2f)));
            var b = MoveMath.Bounce(Vector3.forward, Vector3.back);
            Assert.Less(b.z, -0.9f);
            var s = MoveMath.Steer(Vector3.forward, Vector3.right, 10f);
            Assert.AreEqual(10f, Vector3.Angle(Vector3.forward, s), 0.01f);
        }

        [Test]
        public void Justica_zona_segura_e_dois_segundos_depois_do_respawn()
        {
            var game = TestKit.Game(out var player, out _, new Vector3(0f, 0f, 0f));
            try
            {
                player.RespawnPoint = Vector3.zero;
                using var fair = new Fairness(game);
                player.Teleport(new Vector3(0f, 0f, 10f), 0f);
                Assert.IsFalse(fair.PlayerSafe);
                Assert.IsTrue(fair.InSafeZone(new Vector3(1f, 0f, 1f)));
                player.Respawn();
                Assert.IsTrue(fair.PlayerSafe);
                player.Teleport(new Vector3(0f, 0f, 10f), 0f);
                fair.Tick(1f);
                Assert.IsTrue(fair.PlayerSafe, "ainda nos 2 s");
                fair.Tick(1.1f);
                Assert.IsFalse(fair.PlayerSafe);
            }
            finally
            {
                Object.DestroyImmediate(player.Body.gameObject);
                Object.DestroyImmediate(game.LevelRoot.gameObject);
            }
        }

        [Test]
        public void Sem_argumentos_o_vilao_de_sempre_nao_ganha_movimentos()
        {
            Assert.IsFalse(MoveKit.Wanted(new Params("look=deer;speed=4")));
            Assert.IsFalse(MoveKit.Wanted(new Params("shoot=0")));
            Assert.IsTrue(MoveKit.Wanted(new Params("jump=1")));
            Assert.IsTrue(MoveKit.Wanted(new Params("shoot=mud")));
            Assert.IsNull(MoveKit.FromArgs(Params.Empty, new GameContext(), null, null, 2f, null, "deer", null));
        }

        [Test]
        public void Vida_por_tamanho_e_dificuldade_nunca_de_um_golpe_so()
        {
            Assert.AreEqual(2, Health.Default(BaddieSize.Small, DifficultyLevel.Normal));
            Assert.AreEqual(3, Health.Default(BaddieSize.Normal, DifficultyLevel.Normal));
            Assert.AreEqual(4, Health.Default(BaddieSize.Big, DifficultyLevel.Normal));
            Assert.AreEqual(6, Health.Default(BaddieSize.Boss, DifficultyLevel.Normal));
            foreach (BaddieSize size in System.Enum.GetValues(typeof(BaddieSize)))
            {
                var easy = Health.Default(size, DifficultyLevel.Easy);
                var normal = Health.Default(size, DifficultyLevel.Normal);
                var hard = Health.Default(size, DifficultyLevel.Hard);
                Assert.GreaterOrEqual(easy, 2, size + ": fácil ainda mais de um golpe");
                Assert.LessOrEqual(easy, normal);
                Assert.Greater(hard, normal);
            }
            Assert.AreEqual(5, Health.From(new Params("hp=5"), BaddieSize.Small, new GameContext()).Max, "hp= manda");
        }

        [Test]
        public void Vida_so_acaba_no_ultimo_golpe_e_fica_mais_bravo()
        {
            var h = new Health(3);
            Assert.AreEqual(1f, h.Anger);
            Assert.IsFalse(h.Take());
            Assert.Greater(h.Anger, 1f);
            Assert.IsFalse(h.Take());
            Assert.IsTrue(h.Take());
            Assert.AreEqual(0, h.Left);
        }

        [Test]
        public void Toda_voz_de_vilao_tem_som()
        {
            var voices = 0;
            foreach (var n in CueLibrary.Names)
            {
                if (!n.StartsWith("voice_")) continue;
                voices++;
                var clip = CueLibrary.Get(n);
                Assert.Greater(clip.samples, 500, n);
                Assert.AreNotEqual("cue_" + Cue.UiTap, clip.name, n + " caiu no clique padrão");
            }
            Assert.GreaterOrEqual(voices, 80);
        }
    }
}
