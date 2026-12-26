using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 119: um golpe de bicho tira um coração, empurra e protege por 2 s; só sem corações a criança volta ao ponto seguro.</summary>
    public class Dano119HeartsTests
    {
        private GameContext _game;
        private FakePlayer _player;
        private float _now;
        private int _out, _hurtEvents, _caught;

        [SetUp]
        public void SetUp()
        {
            _game = TestKit.Game(out _player, out _, new Vector3(0f, 0f, 0f));
            _now = 100f;
            _out = _hurtEvents = _caught = 0;
            _game.Events.Subscribe<OutOfLives>(_ => _out++);
            _game.Events.Subscribe<PlayerHurt>(_ => _hurtEvents++);
            _game.Events.Subscribe<PlayerCaught>(_ => _caught++);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player.Body.gameObject);
            Object.DestroyImmediate(_game.LevelRoot.gameObject);
        }

        private Lives Make(DifficultyLevel level)
        {
            var lives = new Lives(_game, level, () => _now);
            _game.Lives = lives;
            return lives;
        }

        private bool Hit() => Damage.Hit(_game, "bee", new Vector3(-2f, 0f, 0f));

        [Test]
        public void Dano119_um_golpe_tira_um_coracao_empurra_e_protege_sem_voltar_ao_ponto()
        {
            var lives = Make(DifficultyLevel.Normal);
            _player.RespawnPoint = new Vector3(50f, 0f, 0f);
            Assert.IsTrue(Hit());
            Assert.AreEqual(lives.Max - 1, lives.Left, "um golpe, um coração");
            Assert.AreEqual(0, _player.Respawns, "não volta ao ponto seguro: fica onde está");
            Assert.IsTrue(lives.Protected, "protegida depois do golpe");
            Assert.Greater(_player.LastLaunch.x, 1f, "empurrada para longe de quem bateu (a criança está à direita dele)");
            Assert.Greater(_player.LastLaunch.y, 0f, "com um pulinho");
            Assert.AreEqual(1, _caught, "o susto e o som tocam uma vez");
            Assert.AreEqual(1, _hurtEvents, "avisa o boneco para piscar");
        }

        [Test]
        public void Dano119_protegida_por_dois_segundos_golpe_nenhum_vale()
        {
            var lives = Make(DifficultyLevel.Normal);
            Assert.IsTrue(Hit());
            var left = lives.Left;
            _now += 1.9f;
            Assert.IsFalse(Damage.CanHit(_game));
            Assert.IsFalse(Hit(), "dentro dos 2 s nada tira coração");
            Assert.AreEqual(left, lives.Left);
            Assert.AreEqual(1, _caught);
            _now += 0.2f;
            Assert.IsTrue(Damage.CanHit(_game));
            Assert.IsTrue(Hit());
            Assert.AreEqual(left - 1, lives.Left);
        }

        [Test]
        public void Dano119_em_toda_dificuldade_um_golpe_tira_so_um_coracao()
        {
            var expected = new[] { 5, 4, 3 };
            var levels = new[] { DifficultyLevel.Easy, DifficultyLevel.Normal, DifficultyLevel.Hard };
            for (var i = 0; i < levels.Length; i++)
            {
                var lives = Make(levels[i]);
                Assert.AreEqual(expected[i], lives.Max, levels[i] + ": corações da dificuldade");
                Assert.IsTrue(Hit());
                Assert.AreEqual(expected[i] - 1, lives.Left, levels[i] + ": só um coração a menos");
                Assert.AreEqual(0, _out, levels[i] + ": ainda não acabou");
                lives.Dispose();
                _now += 5f;
            }
            Assert.AreEqual(0, _player.Respawns);
        }

        [Test]
        public void Dano119_sem_coracoes_avisa_uma_vez_e_o_app_volta_ao_ponto_com_tudo_cheio()
        {
            var lives = Make(DifficultyLevel.Hard);
            for (var i = 0; i < 3; i++) { Assert.IsTrue(Hit()); _now += 3f; }
            Assert.AreEqual(0, lives.Left);
            Assert.AreEqual(1, _out, "OutOfLives uma vez só");
            Assert.AreEqual(2, _hurtEvents, "o último golpe não pisca: a criança vai voltar ao ponto");
            Assert.IsFalse(Hit(), "sem coração nada mais tira");
            Assert.AreEqual(0, _player.Respawns, "quem leva ao ponto é o app, ao ouvir OutOfLives");
            // O que o app faz ao ouvir OutOfLives (GameApp.Retry): volta ao ponto seguro e enche os corações.
            _player.Respawn();
            lives.Reset();
            Assert.AreEqual(1, _player.Respawns);
            Assert.AreEqual(lives.Max, lives.Left, "corações cheios de novo");
            Assert.IsFalse(lives.Protected);
            Assert.IsTrue(Hit(), "a fase continua valendo golpes");
        }

        [Test]
        public void Dano119_agua_buraco_e_lava_continuam_instantaneos()
        {
            var lives = Make(DifficultyLevel.Normal);
            _player.Respawn();   // é o que a água, o buraco, a lava e o esmagamento chamam
            Assert.AreEqual(1, _player.Respawns, "voltou ao ponto na hora");
            Assert.AreEqual(lives.Max - 1, lives.Left, "e custou um coração, como antes");
        }

        [Test]
        public void Dano119_parada_numa_cena_ninguem_perde_coracao()
        {
            var lives = Make(DifficultyLevel.Normal);
            _player.Frozen = true;
            Assert.IsFalse(Damage.CanHit(_game));
            Assert.IsFalse(Hit());
            Assert.AreEqual(lives.Max, lives.Left);
        }

        [Test]
        public void Dano119_sem_lives_o_golpe_volta_ao_ponto_como_antes()
        {
            _game.Lives = null;
            Assert.IsTrue(Hit());
            Assert.AreEqual(1, _player.Respawns);
            Assert.AreEqual(1, _caught);
        }

        [Test]
        public void Dano119_folego_dobrou_com_o_mesmo_gasto_e_recarga_por_segundo()
        {
            var s = new MotorSettings();
            Assert.AreEqual(24f, s.RunStaminaSeconds, 0.001f, "corre o dobro (eram 12 s)");
            // Recarga por segundo igual: 1/12 de gasto, e 0,5 de capacidade antiga por segundo vira 0,25 da nova.
            Assert.AreEqual(4f, s.RunRefillSeconds, 0.001f);
            Assert.AreEqual(0.075f, s.DiveStaminaCost, 0.001f);
            Assert.AreEqual(0.075f, s.SlideStaminaCost, 0.001f);
            Assert.AreEqual(0.125f, s.RunRestartFraction, 0.001f);
        }
    }
}
