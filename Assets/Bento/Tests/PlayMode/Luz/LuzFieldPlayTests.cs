using System.Collections;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Campo de luzes do nível (cartão 79): quem entra e sai, o teto e as peças de luz novas.</summary>
    public class LuzFieldPlayTests
    {
        private static readonly int CountId = Shader.PropertyToID("_VrGlowCount");

        [UnityTest]
        public IEnumerator Luz_fonte_entra_e_sai_do_campo()
        {
            var game = TestKit.Game(out var player, out _);
            var field = GlowField.Apply(game, game.LevelRoot, 0f);
            var early = GlowSource.Add(game.LevelRoot, new Vector3(2f, 1f, 0f), 6f, GlowSource.FireTint, 1f);
            // Criada solta e só depois posta no nível: entra no Start.
            var late = new GameObject("Late").AddComponent<GlowSource>();
            late.transform.SetParent(game.LevelRoot, false);
            yield return null;
            Assert.AreEqual(2, field.Sources.Count);
            Assert.IsTrue(field.Sources.Contains(early) && field.Sources.Contains(late));
            late.gameObject.SetActive(false);
            Assert.AreEqual(1, field.Sources.Count);
            late.gameObject.SetActive(true);
            Assert.AreEqual(2, field.Sources.Count);
            Object.Destroy(early.gameObject);
            yield return null;
            Assert.AreEqual(1, field.Sources.Count);
            // Outro nível de teste não vê as luzes deste: não há lista estática.
            var other = new GameObject("OtherLevel").transform;
            var otherField = GlowField.Apply(game, other, 0f);
            Assert.AreEqual(0, otherField.Sources.Count);
            Object.Destroy(other.gameObject);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Luz_muitas_luzes_nao_passam_do_teto()
        {
            var game = TestKit.Game(out var player, out _);
            var field = GlowField.Apply(game, game.LevelRoot, 1f);
            for (var i = 0; i < 40; i++) GlowSource.Add(game.LevelRoot, new Vector3(i * 1.5f, 1f, 0f), 6f, GlowSource.FireTint, 1f);
            yield return null;
            yield return null;
            Assert.AreEqual(40, field.Sources.Count);
            Assert.AreEqual(GlowField.MaxLights, field.Active);
            Assert.AreEqual(GlowField.MaxLights, Shader.GetGlobalFloat(CountId), 0.01f);
            Assert.GreaterOrEqual(field.Blockers, 2, "a criança faz sombra");
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
            Assert.AreEqual(0f, Shader.GetGlobalFloat(CountId), 0.01f, "o nível acabou: o shader não vê mais luz");
        }

        [UnityTest]
        public IEnumerator Luz_pecas_de_fogo_sao_ponto_de_luz()
        {
            var game = TestKit.Game(out var player, out _);
            var field = GlowField.Apply(game, game.LevelRoot, 1f);
            var floor = TestKit.Floor();
            var pieces = new GameObject[]
            {
                MechanicBehaviour.Create<Torch>(TestKit.At(game, new Vector3(-6f, 0f, 0f)), "Torch"),
                MechanicBehaviour.Create<Brazier>(TestKit.At(game, new Vector3(-3f, 0f, 0f)), "Brazier"),
                MechanicBehaviour.Create<StandTorch>(TestKit.At(game, new Vector3(0f, 0f, 3f)), "StandTorch"),
                MechanicBehaviour.Create<LampPost>(TestKit.At(game, new Vector3(3f, 0f, 3f)), "LampPost"),
                MechanicBehaviour.Create<Bonfire>(TestKit.At(game, new Vector3(6f, 0f, 3f)), "Bonfire"),
            };
            yield return null;
            Assert.AreEqual(pieces.Length, field.Sources.Count);
            foreach (var s in field.Sources) Assert.Greater(s.Radius, 0f, s.transform.parent.name);
            // As de pé têm colisor; o fogo não machuca (a criança não renasce perto dele).
            Assert.IsNotNull(pieces[2].GetComponent<CapsuleCollider>());
            Assert.IsNotNull(pieces[3].GetComponent<CapsuleCollider>());
            Assert.IsNotNull(pieces[4].GetComponent<CapsuleCollider>());
            player.Body.position = new Vector3(6f, 0f, 2f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, player.Respawns);
            foreach (var p in pieces) Object.Destroy(p);
            yield return null;
            Assert.AreEqual(0, field.Sources.Count);
            Object.Destroy(floor);
            Object.Destroy(game.LevelRoot.gameObject);
            Object.Destroy(player.Body.gameObject);
            yield return null;
        }
    }
}
