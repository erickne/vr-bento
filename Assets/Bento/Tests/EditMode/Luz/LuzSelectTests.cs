using System.Collections.Generic;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Escolha das luzes mais perto e tremor do fogo (cartão 79), sem quadros.</summary>
    public class LuzSelectTests
    {
        private static int Pick(List<Vector3> at, List<float> r, Vector3 focus, int max, out int[] picked, out float[] weight)
        {
            picked = new int[max];
            weight = new float[max];
            return GlowField.Select(at, r, focus, max, picked, weight);
        }

        [Test]
        public void Luz_escolhe_as_mais_perto_primeiro()
        {
            var at = new List<Vector3> { new Vector3(20, 0, 0), new Vector3(2, 0, 0), new Vector3(9, 0, 0), new Vector3(5, 0, 0) };
            var r = new List<float> { 6, 6, 6, 6 };
            var n = Pick(at, r, Vector3.zero, 3, out var picked, out _);
            Assert.AreEqual(3, n);
            CollectionAssert.AreEqual(new[] { 1, 3, 2 }, picked);
        }

        [Test]
        public void Luz_raio_grande_conta_como_mais_perto()
        {
            // A fogueira de 10 m a 8 m acende mais aqui do que a tocha de 2 m a 5 m.
            var at = new List<Vector3> { new Vector3(5, 0, 0), new Vector3(8, 0, 0) };
            var r = new List<float> { 2, 10 };
            Pick(at, r, Vector3.zero, 1, out var picked, out _);
            Assert.AreEqual(1, picked[0]);
        }

        [Test]
        public void Luz_nunca_passa_do_teto()
        {
            var at = new List<Vector3>();
            var r = new List<float>();
            for (var i = 0; i < 50; i++) { at.Add(new Vector3(i, 0, 0)); r.Add(5); }
            var n = Pick(at, r, Vector3.zero, GlowField.MaxLights, out var picked, out var weight);
            Assert.AreEqual(GlowField.MaxLights, n);
            Assert.AreEqual(GlowField.MaxLights, new HashSet<int>(picked).Count);
            foreach (var w in weight) Assert.That(w, Is.InRange(0f, 1f));
        }

        [Test]
        public void Luz_apagada_e_longe_demais_ficam_fora()
        {
            var at = new List<Vector3> { new Vector3(1, 0, 0), new Vector3(GlowField.ReachM + 20f, 0, 0), new Vector3(3, 0, 0) };
            var r = new List<float> { 0, 5, 5 };
            var n = Pick(at, r, Vector3.zero, 4, out var picked, out _);
            Assert.AreEqual(1, n);
            Assert.AreEqual(2, picked[0]);
        }

        [Test]
        public void Luz_a_ultima_apaga_aos_poucos_quando_outra_chega()
        {
            // Duas luzes quase empatadas para uma vaga: a escolhida quase não acende (sem pulo quando trocam).
            var at = new List<Vector3> { new Vector3(10, 0, 0), new Vector3(10.2f, 0, 0) };
            var r = new List<float> { 5, 5 };
            Pick(at, r, Vector3.zero, 1, out _, out var weight);
            Assert.Less(weight[0], 0.1f);
            // Sem ninguém disputando a vaga, acende cheia.
            Pick(new List<Vector3> { at[0] }, new List<float> { 5 }, Vector3.zero, 1, out _, out var alone);
            Assert.AreEqual(1f, alone[0], 1e-4f);
        }

        [Test]
        public void Luz_tremor_fica_na_faixa()
        {
            for (var i = 0; i < 2000; i++)
            {
                var t = i * 0.037f;
                var f = GlowField.Flicker(t, i % 17, 1f);
                Assert.That(f, Is.InRange(1f - GlowField.FlickerDepth - 1e-4f, 1f + 1e-4f));
                Assert.AreEqual(1f, GlowField.Flicker(t, 3f, 0f));
                Assert.That(GlowField.Flicker(t, 3f, 0.5f), Is.GreaterThanOrEqualTo(1f - 0.5f * GlowField.FlickerDepth - 1e-4f));
            }
        }

        [Test]
        public void Luz_tremor_mexe()
        {
            var min = 1f; var max = 0f;
            for (var i = 0; i < 200; i++) { var f = GlowField.Flicker(i * 0.05f, 4.2f, 1f); min = Mathf.Min(min, f); max = Mathf.Max(max, f); }
            Assert.Greater(max - min, 0.05f);
        }
    }
}
