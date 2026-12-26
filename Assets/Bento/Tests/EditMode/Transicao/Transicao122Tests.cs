using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Troca de tela (cartão 122): o trabalho coberto roda uma vez, o toque some, o relógio da tela nova espera e o vigia abre.</summary>
    public class Transicao122Tests
    {
        private const float Frame = 0.016f;
        private GameObject _root;
        private ScreenTransition _t;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Transicao122");
            _t = ScreenTransition.Create(null, _root.transform);
            _t.Enabled = true;
            _t.Manual = true;
        }

        [TearDown]
        public void TearDown()
        {
            _t.Settle();
            while (IntroClock.Holds > 0) IntroClock.Hold(false);
            Object.DestroyImmediate(_root);
        }

        // Anda até acabar (ou desiste depois de muitos quadros).
        private int Drain(float dt = Frame)
        {
            var n = 0;
            while (_t.Running && n < 2000) { _t.Step(dt); n++; }
            return n;
        }

        [Test]
        public void Transicao122_CoveredCallbackRunsOnce()
        {
            var covered = 0; var done = 0;
            Assert.IsTrue(_t.Run(TransitionKind.Iris, () => covered++, () => done++));
            Drain();
            Assert.AreEqual(1, covered);
            Assert.AreEqual(1, done);
            Assert.IsFalse(_t.Running);
        }

        [Test]
        public void Transicao122_InputIgnoredWhileRunning()
        {
            var second = 0;
            Assert.IsTrue(_t.Run(TransitionKind.Menu, () => { }));
            Assert.IsTrue(_t.Blocking);
            Assert.IsFalse(_t.Run(TransitionKind.Iris, () => second++), "segundo pedido é jogado fora, não entra em fila");
            _t.Step(Frame);
            Assert.IsFalse(_t.Run(TransitionKind.Boss, () => second++));
            Drain();
            Assert.AreEqual(0, second);
            Assert.IsFalse(_t.Blocking, "acabou: o toque volta");
        }

        [Test]
        public void Transicao122_ClockStartsAfterOpening()
        {
            var readyWhenCovered = true;
            Assert.IsTrue(IntroClock.ScreenReady);
            _t.Run(TransitionKind.Cut, () => readyWhenCovered = IntroClock.ScreenReady);
            // fechando: a tela velha ainda anda
            _t.Step(Frame);
            Assert.IsTrue(IntroClock.ScreenReady);
            var sawHeldWhileOpening = false;
            var n = 0;
            while (_t.Running && n++ < 2000)
            {
                _t.Step(Frame);
                if (_t.Phase == ScreenTransition.PhaseKind.Opening) sawHeldWhileOpening |= !IntroClock.ScreenReady;
            }
            Assert.IsFalse(readyWhenCovered, "coberta, o relógio da tela nova espera");
            Assert.IsTrue(sawHeldWhileOpening, "abrindo, ainda espera");
            Assert.IsTrue(IntroClock.ScreenReady, "aberta de vez, o relógio anda");
            Assert.AreEqual(0, IntroClock.Holds);
        }

        [Test]
        public void Transicao122_WatchdogUncoversWhenScreenNeverReady()
        {
            _t.Run(TransitionKind.Iris, () => { }, null, null, null, () => false);
            var seconds = 0f;
            var n = 0;
            while (_t.Running && n++ < 5000) { _t.Step(0.1f); seconds += 0.1f; }
            Assert.IsFalse(_t.Running, "o vigia abre mesmo sem a tela nova ficar pronta");
            Assert.LessOrEqual(seconds, ScreenTransition.WatchdogSeconds + 1.5f);
            Assert.AreEqual(0, IntroClock.Holds);
            Assert.AreEqual(0f, _t.Cover);
        }

        [Test]
        public void Transicao122_WorksAtTimeScaleZero()
        {
            var keep = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                var done = 0;
                _t.Run(TransitionKind.Respawn, () => { }, () => done++);
                Drain();
                Assert.AreEqual(1, done, "a troca anda em tempo real, com o jogo pausado");
            }
            finally { Time.timeScale = keep; }
        }

        [Test]
        public void Transicao122_DurationsMatchTheCard()
        {
            Assert.AreEqual(0.2f, TransitionPlan.For(TransitionKind.Menu).Out, 1e-4f);
            Assert.AreEqual(0.35f, TransitionPlan.For(TransitionKind.Iris).In, 1e-4f);
            Assert.AreEqual(0.25f, TransitionPlan.For(TransitionKind.Respawn).Out, 1e-4f);
            Assert.AreEqual(0.3f, TransitionPlan.For(TransitionKind.Cut).In, 1e-4f);
            Assert.AreEqual(0.4f, TransitionPlan.For(TransitionKind.Boss).Out, 1e-4f);
        }

        [Test]
        public void Transicao122_HitchDoesNotSkipTheAnimation()
        {
            _t.Run(TransitionKind.Iris, () => { });
            _t.Step(2f);   // um quadro travado vale no máximo MaxStepSeconds
            Assert.AreEqual(ScreenTransition.PhaseKind.Closing, _t.Phase);
        }

        [Test]
        public void Transicao122_SettleFinishesCleanly()
        {
            var covered = 0; var done = 0;
            _t.Run(TransitionKind.Boss, () => covered++, () => done++);
            _t.Step(Frame);
            _t.Settle();
            Assert.AreEqual(1, covered, "interrompida, ainda roda o trabalho (a tela nova existe)");
            Assert.AreEqual(1, done);
            Assert.IsFalse(_t.Running);
            Assert.IsFalse(_t.ViewVisible, "a tela não fica coberta");
            Assert.AreEqual(0, IntroClock.Holds);
        }

        [Test]
        public void Transicao122_DisabledRunsAtOnce()
        {
            _t.Enabled = false;
            var covered = 0; var done = 0;
            Assert.IsTrue(_t.Run(TransitionKind.Iris, () => covered++, () => done++));
            Assert.AreEqual(1, covered);
            Assert.AreEqual(1, done);
            Assert.IsFalse(_t.Running);
        }

        [Test]
        public void Transicao122_FailingWorkNeverLeavesTheScreenCovered()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            try
            {
                _t.Run(TransitionKind.Iris, () => throw new System.InvalidOperationException("teste"));
                Drain();
                Assert.IsFalse(_t.Running);
            }
            finally { UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false; }
        }

        [Test]
        public void Transicao122_WhenIdleWaitsForTheOpening()
        {
            var ran = 0;
            _t.Run(TransitionKind.Iris, () => _t.WhenIdle(() => ran++));
            Drain();
            Assert.AreEqual(1, ran);
        }
    }
}
