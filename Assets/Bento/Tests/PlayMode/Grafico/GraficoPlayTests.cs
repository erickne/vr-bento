using System.Collections;
using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Chave do gráfico novo (cartão 90): padrão, escada de níveis, ligar e desligar sem deixar sobras.</summary>
    public class GraficoPlayTests
    {
        private const float BakeWaitS = 6f;   // a medição do mapa se espalha por quadros

        [Test]
        public void Grafico_padrao_e_escada_de_niveis()
        {
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            try
            {
                Assert.AreEqual(Grafico.Level.Completo, Grafico.Default, "o jogo começa no nível completo");
                Assert.AreEqual(Grafico.Level.Leve, Grafico.GogglesMax, "o óculos não usa passada de tela");
                Grafico.Locked = false;
                Grafico.Tier = Grafico.Level.Completo;
                Assert.IsTrue(Grafico.Drop()); Assert.AreEqual(Grafico.Level.Medio, Grafico.Tier);
                Assert.IsTrue(Grafico.Drop()); Assert.AreEqual(Grafico.Level.Leve, Grafico.Tier);
                Assert.IsTrue(Grafico.Drop()); Assert.AreEqual(Grafico.Level.Off, Grafico.Tier);
                Assert.IsFalse(Grafico.Drop(), "o visual antigo é o último degrau");
                Grafico.Tier = Grafico.Level.Completo;
                Grafico.Locked = true;
                Assert.IsFalse(Grafico.Drop(), "travado não desce");
                Assert.AreEqual(Grafico.Level.Completo, Grafico.Tier);
            }
            finally { Grafico.Tier = keepTier; Grafico.Locked = keepLock; }
        }

        [UnityTest]
        public IEnumerator Grafico_desligado_fica_igual_e_ligar_e_desligar_nao_deixa_sobras()
        {
            var keepTier = Grafico.Tier; var keepLock = Grafico.Locked;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Off;
            var story = "nave-do-bipe";
            var app = GameApp.Create(new MemorySaveStore(), story, LevelLoader.Levels(story));
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter("floresta-1");
            app.Story.Advance(999f); app.Opening.Advance(999f);
            yield return null;
            yield return null;
            var game = app.Game;
            var level = game.LevelRoot.GetComponent<GraficoLevel>();
            var cam = game.Camera.Camera;
            Assert.IsNotNull(level);
            Assert.AreEqual(Grafico.Level.Off, level.Applied);
            Assert.IsFalse(Shader.IsKeywordEnabled(Grafico.Keyword), "desligado: os shaders usam a variante de antes");
            Assert.IsNull(cam.GetComponent<GraficoPost>(), "desligado: nada na câmera");
            Assert.AreEqual(0f, Shader.GetGlobalVector("_VrFxAo").x);

            Grafico.Tier = Grafico.Level.Completo;
            yield return null;
            Assert.IsTrue(Shader.IsKeywordEnabled(Grafico.Keyword));
            Assert.IsNotNull(cam.GetComponent<GraficoPost>());
            Assert.IsTrue(cam.GetComponent<GraficoPost>().Bloom);
            for (var t = 0f; t < BakeWaitS && !level.Baked; t += Time.deltaTime) yield return null;
            Assert.IsTrue(level.Baked, "o mapa de altura fica pronto em poucos segundos");
            // O mapa vê o chão onde a criança começa (altura perto dos pés dela, nunca o fundo da fase).
            var feet = game.Player.Body.position;
            Assert.Less(Mathf.Abs(level.HeightAt(feet.x, feet.z) - feet.y), 2.5f);
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(Shader.GetGlobalVector("_VrFxAo").x, 0.3f, "a sombra de contato entra depois da medição");

            Grafico.Tier = Grafico.Level.Medio;
            yield return null;
            Assert.IsFalse(cam.GetComponent<GraficoPost>().Bloom, "nível médio: sem brilho");
            Grafico.Tier = Grafico.Level.Leve;
            yield return null;
            yield return null;
            Assert.IsNull(cam.GetComponent<GraficoPost>(), "nível leve: sem passada de tela");
            Assert.IsTrue(Shader.IsKeywordEnabled(Grafico.Keyword));

            Grafico.Tier = Grafico.Level.Off;
            yield return null;
            yield return null;
            Assert.IsFalse(Shader.IsKeywordEnabled(Grafico.Keyword));
            Assert.IsNull(cam.GetComponent<GraficoPost>());

            // Liga de novo e destrói tudo: nenhum componente, material ou textura do gráfico sobra.
            Grafico.Tier = Grafico.Level.Completo;
            yield return null;
            Object.Destroy(app.gameObject);
            yield return null;
            yield return null;
            Assert.IsFalse(Shader.IsKeywordEnabled(Grafico.Keyword), "sem fase, os shaders voltam à variante de antes");
            Assert.AreEqual(0, Resources.FindObjectsOfTypeAll<GraficoLevel>().Length);
            Assert.AreEqual(0, Resources.FindObjectsOfTypeAll<GraficoPost>().Length);
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) Assert.AreNotEqual("GraficoPost", m.name, "material da passada de tela vazou");
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) Assert.AreNotEqual("GraficoMapa", t.name, "mapa de altura vazou");
            Grafico.Tier = keepTier; Grafico.Locked = keepLock;
        }
    }
}
