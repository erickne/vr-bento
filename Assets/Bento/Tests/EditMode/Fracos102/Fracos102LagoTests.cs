using System.Collections.Generic;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 102, lago: só a malha do terreno novo marca a margem redonda, e só ao pé de barranco alto.</summary>
    public class Fracos102LagoTests
    {
        // Barranco alto a oeste e ao norte, margem baixa a leste e ao sul; lago de 3 x 3 no meio.
        private static LevelDef Lake() => new LevelDef
        {
            id = "lago102", theme = "lake", cell = 2f, step = 1f,
            height = new[] { "11110", "1~~~0", "1~~~0", "1~~~0", "00000" },
            things = new[] { "S....", ".....", ".....", ".....", "....." },
        };

        private static void Read(Mesh mesh, out List<Vector2> depths, out Color32[] colors, out Vector3[] vertices)
        {
            depths = new List<Vector2>();
            mesh.GetUVs(1, depths);
            colors = mesh.colors32;
            vertices = mesh.vertices;
        }

        [Test]
        public void Fracos102_malha_de_antes_nao_marca_margem_redonda()
        {
            Read(WaterMesher.Build(Lake(), false), out var depths, out var colors, out _);
            Assert.Greater(depths.Count, 0);
            for (var k = 0; k < depths.Count; k++) Assert.AreEqual(0f, depths[k].y, $"vértice {k}");
            // E continua marcando o pé de barranco como antes (canal azul).
            var high = 0;
            foreach (var c in colors) if (c.g != 0 && c.b != 0) high++;
            Assert.Greater(high, 0);
        }

        [Test]
        public void Fracos102_terreno_novo_marca_so_a_agua_ao_pe_de_barranco_alto()
        {
            var def = Lake();
            Read(WaterMesher.Build(def, true), out var depths, out var colors, out var vertices);
            Assert.AreEqual(vertices.Length, depths.Count);
            int round = 0, plain = 0;
            for (var k = 0; k < vertices.Length; k++)
            {
                var water = colors[k].g != 0;
                var high = colors[k].b != 0;
                if (water && high) { Assert.AreEqual(WaterMesher.RoundBank, depths[k].y, $"vértice {k}"); round++; }
                else { Assert.AreEqual(0f, depths[k].y, $"vértice {k}: terra ou água de margem baixa"); if (water) plain++; }
            }
            // 3 x 3 de água: as 5 células que encostam (lado ou quina) no barranco de oeste e norte, 4 pontos cada.
            Assert.AreEqual(5 * 4, round);
            Assert.AreEqual(4 * 4, plain);
        }

        [Test]
        public void Fracos102_agua_e_a_mesma_nas_duas_malhas()
        {
            // A água (o que o WaterGuard e a criança enxergam como lago) não muda de lugar nem de tamanho.
            var def = Lake();
            Read(WaterMesher.Build(def, false), out _, out var oldColors, out var oldVertices);
            Read(WaterMesher.Build(def, true), out _, out var newColors, out var newVertices);
            var before = new List<Vector3>();
            var after = new List<Vector3>();
            for (var k = 0; k < oldVertices.Length; k++) if (oldColors[k].g != 0) before.Add(oldVertices[k]);
            for (var k = 0; k < newVertices.Length; k++) if (newColors[k].g != 0) after.Add(newVertices[k]);
            Assert.AreEqual(9 * 4, before.Count);
            CollectionAssert.AreEqual(before, after);
        }

        [Test]
        public void Fracos102_shader_do_lago_tem_os_numeros_da_margem_redonda()
        {
            var shader = Shader.Find("Bento/Lake");
            Assert.IsNotNull(shader);
            var material = new Material(shader);
            Assert.IsTrue(material.HasProperty("_BankMin"));
            Assert.IsTrue(material.HasProperty("_BankRound"));
            Assert.Greater(material.GetFloat("_BankMin"), 0.1f, "prainha mínima: a margem nunca coincide com a parede reta");
            Assert.IsTrue(material.HasProperty("_BankMax"));
            Assert.Less(material.GetFloat("_BankMin"), material.GetFloat("_BankMax"));
            Assert.Less(material.GetFloat("_BankMax"), 1f, "a prainha não passa de meia célula de 2 m");
            Assert.Greater(material.GetFloat("_BankRound"), material.GetFloat("_BankMax"), "o arco do canto é maior que a prainha");
            Object.DestroyImmediate(material);
        }
    }
}
