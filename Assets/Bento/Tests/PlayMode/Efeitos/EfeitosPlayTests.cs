using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Testes do kit de efeitos (cartão 97): teto, pool, alocação, qualidade e pausa.</summary>
    public class EfeitosPlayTests
    {
        private int _quality;

        [SetUp]
        public void Guardar() { _quality = Fx.Quality; Fx.Paused = false; }

        [TearDown]
        public void Voltar() { Fx.Quality = _quality; Fx.Paused = false; }

        private static int Count(GameObject root)
        {
            var n = 0;
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>()) n += ps.particleCount;
            return n;
        }

        [UnityTest]
        public IEnumerator Efeitos_teto_de_particulas_segura()
        {
            Fx.Quality = 1;
            var root = new GameObject("Nivel");
            FxField.Apply(null, root.transform);
            for (var i = 0; i < 30; i++) Fx.Smoke(root.transform, new Vector3(i * 2f, 0f, 0f), Color.gray, 1f, 2f);
            var field = root.GetComponent<FxField>();
            // Tiros soltos de uma vez: o pool recusa depois do teto.
            var accepted = 0;
            for (var i = 0; i < 1000; i++)
                if (field.Emit(FxField.Shot.Dust, Vector3.zero, Vector3.up, 0.3f, 3f, Color.white)) accepted++;
            Assert.LessOrEqual(accepted, Fx.Budget);
            var peak = 0;
            for (var t = 0f; t < 4f; t += Time.deltaTime)
            {
                peak = Mathf.Max(peak, Count(root));
                yield return null;
            }
            Debug.Log($"Efeitos teto: aceitos={accepted} pico={peak} teto={Fx.Budget}");
            // Folga de uma escolha (0,25 s) antes de o campo cortar a emissão.
            Assert.LessOrEqual(peak, Mathf.RoundToInt(Fx.Budget * 1.2f));
            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator Efeitos_pool_nao_vaza_depois_do_nivel()
        {
            var before = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length;
            var root = new GameObject("Nivel");
            FxField.Apply(null, root.transform);
            var piece = new GameObject("Peca");
            piece.transform.SetParent(root.transform);
            for (var k = 0; k < 20; k++)
            {
                Burst.Play(piece.transform, Vector3.up, Color.yellow, 12, 3f, 0.4f);
                Burst.Play(piece.transform, Vector3.zero, Color.white, 8, 2f, 0.4f, flat: true);
                Ring.Play(piece.transform, Vector3.zero, Color.white, 2f, 0.4f);
                Fx.Splash(piece.transform, Vector3.zero);
                Fx.Confetti(piece.transform, Vector3.up);
                yield return null;
            }
            var field = root.GetComponent<FxField>();
            // Um emissor por tipo, reaproveitado: 100 efeitos não viram 100 objetos.
            Assert.LessOrEqual(field.Pooled, System.Enum.GetValues(typeof(FxField.Shot)).Length);
            Assert.Greater(field.Live, 0);
            Object.Destroy(root);
            yield return null;
            yield return null;
            Assert.AreEqual(before, Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(0, Object.FindObjectsByType<FxField>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator Efeitos_sem_alocacao_por_quadro()
        {
            var root = new GameObject("Nivel");
            FxField.Apply(null, root.transform);
            for (var i = 0; i < 10; i++) Fx.Smoke(root.transform, new Vector3(i, 0f, 0f), Color.gray);
            Fx.Fire(root.transform, new Vector3(0f, 0f, 5f), 1f);
            var hand = SmokeHand.Create(root.transform, Vector3.zero, 3f);
            hand.Reach(new Vector3(0f, 3f, 6f), 0.5f);
            var field = root.GetComponent<FxField>();
            for (var i = 0; i < 30; i++) yield return null; // aquece (caches, primeiros tiros)
            const int frames = 60;
            var start = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < frames; i++)
            {
                field.Emit(FxField.Shot.Dust, Vector3.zero, Vector3.up, 0.3f, 0.5f, Color.white);
                yield return null;
            }
            var perFrame = (System.GC.GetAllocatedBytesForCurrentThread() - start) / frames;
            Debug.Log($"Efeitos alocação: {perFrame} bytes por quadro");
            // Só o próprio laço do teste aloca alguma coisa; o kit não pode somar lixo por quadro.
            Assert.Less(perFrame, 256);
            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator Efeitos_qualidade_zero_guarda_os_sinais()
        {
            Fx.Quality = 0;
            var root = new GameObject("Nivel");
            FxField.Apply(null, root.transform);
            var plain = Fx.Smoke(root.transform, Vector3.zero, Color.gray).GetComponent<FxEmitter>();
            var signal = Fx.Smoke(root.transform, Vector3.right, Color.red);
            var sig = FxEmitter.Attach(signal, signal: true);
            var fire = Fx.Fire(root.transform, Vector3.forward, 1f);
            yield return new WaitForSeconds(0.4f);
            Debug.Log($"Efeitos qualidade 0: enfeite={plain.Rate} sinal={sig.Rate} pedido={sig.BaseRate}");
            Assert.LessOrEqual(plain.Rate, plain.BaseRate * 0.25f);
            Assert.GreaterOrEqual(sig.Rate, sig.BaseRate * Fx.SignalFloor - 0.001f);
            // Halo e línguas de luz somem na qualidade 0 (a chama de malha continua lá).
            foreach (var e in fire.GetComponentsInChildren<FxEmitter>())
                if (e.name == "FireHalo" || e.name == "FireTongues") Assert.AreEqual(0f, e.Rate);
            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator Efeitos_pausa_congela_tudo()
        {
            var root = new GameObject("Nivel");
            FxField.Apply(null, root.transform);
            var smoke = Fx.Smoke(root.transform, Vector3.zero, Color.gray);
            var burst = Burst.Play(root.transform, Vector3.up, Color.yellow, 10, 3f, 0.3f);
            var dust = Dust.Land(null, Vector3.zero);
            yield return new WaitForSeconds(0.2f);
            Fx.Paused = true;
            yield return null;
            yield return null;
            var frozen = smoke.particleCount;
            Assert.IsTrue(smoke.isPaused);
            yield return new WaitForSeconds(1.2f);
            // Parado: a explosão e a poeira não acabam, a fumaça não solta nem perde nuvem.
            Assert.IsTrue(burst != null);
            Assert.IsTrue(dust != null);
            Assert.AreEqual(frozen, smoke.particleCount);
            Fx.Paused = false;
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(smoke.isPaused);
            Assert.IsTrue(burst == null);
            Assert.IsTrue(dust == null);
            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator Efeitos_pausa_de_cena_para_so_os_sinais()
        {
            var game = TestKit.Game(out var player, out _);
            var root = game.LevelRoot.gameObject;
            FxField.Apply(game, root.transform);
            var smoke = Fx.Smoke(root.transform, Vector3.zero, Color.gray);
            var warn = Fx.Smoke(root.transform, Vector3.right, Color.red);
            FxEmitter.Attach(warn, signal: true);
            yield return new WaitForSeconds(0.3f);
            game.Pause.Hold(this);
            yield return null;
            yield return null;
            // Cena: fumaça de enfeite continua viva; o aviso de perigo congela junto com a mecânica.
            Assert.IsFalse(smoke.isPaused);
            Assert.IsTrue(warn.isPaused);
            game.Pause.Release(this);
            yield return null;
            yield return null;
            Assert.IsFalse(warn.isPaused);
            Object.Destroy(root);
            Object.Destroy(player.Body.gameObject);
        }
    }
}
