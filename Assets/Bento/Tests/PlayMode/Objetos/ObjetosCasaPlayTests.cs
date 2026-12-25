using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 98, grupo 1 (b): a casa e a oficina enfeitadas guardam os colisores de antes, o enfeite não sai do
    /// que é firme na altura do robô e a seta da oficina gira no desenho.
    /// </summary>
    public class ObjetosCasaPlayTests
    {
        private const float HeadM = 1.2f;    // m, altura do robô
        private const float TouchM = 0.2f;   // m que o desenho pode passar do colisor (o mesmo da sonda de colisão)

        private GameContext _game;
        private FakePlayer _player;
        private ScriptedInput _input;
        private Grafico.Level _keepTier;
        private bool _keepLock, _keepOff;

        [SetUp]
        public void SetUp()
        {
            _keepTier = Grafico.Tier; _keepLock = Grafico.Locked; _keepOff = Objetos.Off;
            Grafico.Locked = true; Grafico.Tier = Grafico.Level.Completo; Objetos.Off = false;
            _game = TestKit.Game(out _player, out _input, new Vector3(30f, 0f, 30f));
            StructureMechanics.Register(_game.Mechanics);
            ItemMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            if (_game.LevelRoot != null) Object.Destroy(_game.LevelRoot.gameObject);
            if (_player.Body != null) Object.Destroy(_player.Body.gameObject);
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff;
        }

        private GameObject Spawn(string name, Vector3 at, string args) => _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        // Colisores pela forma (nome do tipo, centro e tamanho no mundo), sem depender da ordem.
        private static List<string> Solids(GameObject root, Vector3 origin)
        {
            var list = new List<string>();
            foreach (var c in root.GetComponentsInChildren<Collider>())
            {
                var b = c.bounds;
                list.Add($"{c.GetType().Name} {c.name} {(b.center - origin).ToString("0.00")} {b.size.ToString("0.00")}");
            }
            list.Sort();
            return list;
        }

        [UnityTest]
        public IEnumerator Objetos_casa_enfeitada_guarda_os_colisores_de_antes_e_so_ganha_empena_e_chamine()
        {
            foreach (var args in new[] { "w=6;d=6;h=3;look=cabin;door=s", "w=4;d=7;h=3;floors=2;door=l", "w=5;d=5;h=3;look=tent;door=n" })
            {
                Objetos.Off = true;
                var old = Spawn("house", new Vector3(0f, 0f, 0f), args);
                Objetos.Off = false;
                var made = Spawn("house", new Vector3(40f, 0f, 0f), args);
                yield return new WaitForFixedUpdate();
                var before = Solids(old, old.transform.position);
                var after = Solids(made, made.transform.position);
                foreach (var solid in before) Assert.Contains(solid, after, $"{args}: sumiu ou mudou um colisor de antes");
                foreach (var solid in after)
                    if (!before.Contains(solid))
                        Assert.IsTrue(solid.Contains(" Gable ") || solid.Contains(" Chimney "), $"{args}: colisor novo que não é empena nem chaminé: {solid}");
                Object.Destroy(old);
                Object.Destroy(made);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Objetos_casa_enfeite_nao_sai_do_firme_na_altura_do_robo()
        {
            foreach (var args in new[] { "w=6;d=6;h=3;look=cabin;door=s", "w=3;d=3;h=2.5;door=o", "w=4;d=7;h=3;floors=2;door=l" })
            {
                var house = Spawn("house", Vector3.zero, args);
                yield return new WaitForFixedUpdate();
                var solids = house.GetComponentsInChildren<Collider>();
                var trims = 0;
                foreach (var filter in house.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.GetComponent<Collider>() != null || filter.sharedMesh == null) continue;
                    var inTrim = false;
                    for (var t = filter.transform; t != null && t != house.transform; t = t.parent) inTrim |= t.name == "Enfeite";
                    if (!inTrim) continue;
                    trims++;
                    foreach (var v in filter.sharedMesh.vertices)
                    {
                        var p = filter.transform.TransformPoint(v);
                        if (p.y > HeadM) continue;
                        var best = float.MaxValue;
                        foreach (var c in solids) best = Mathf.Min(best, Vector3.Distance(p, c.ClosestPoint(p)));
                        Assert.LessOrEqual(best, TouchM, $"{args}: {filter.name} sai {best:0.00} m do que é firme a {p.y:0.00} m do chão");
                    }
                }
                Assert.Greater(trims, 0, $"{args}: a casa veio sem enfeite");
                Object.Destroy(house);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Objetos_casa_sem_grafico_fica_sem_enfeite_mas_com_a_mesma_colisao()
        {
            var full = Spawn("house", Vector3.zero, "w=6;d=6;h=3");
            Grafico.Tier = Grafico.Level.Off;
            var plain = Spawn("house", new Vector3(40f, 0f, 0f), "w=6;d=6;h=3");
            yield return new WaitForFixedUpdate();
            foreach (var t in plain.GetComponentsInChildren<Transform>()) Assert.AreNotEqual("Enfeite", t.name, "nível Off não tem enfeite");
            CollectionAssert.AreEqual(Solids(full, full.transform.position), Solids(plain, plain.transform.position), "a colisão não depende do gráfico");
        }

        [UnityTest]
        public IEnumerator Objetos_oficina_guarda_o_colisor_e_a_seta_gira_no_desenho()
        {
            Objetos.Off = true;
            var old = Spawn("workshop", Vector3.zero, "ability=glide;cost=10");
            Objetos.Off = false;
            var made = Spawn("workshop", new Vector3(40f, 0f, 0f), "ability=glide;cost=10");
            yield return new WaitForFixedUpdate();
            CollectionAssert.AreEqual(Solids(old, old.transform.position), Solids(made, made.transform.position));
            var sign = made.transform.Find("Sign");
            var oldSign = old.transform.Find("Sign");
            var marked = false;
            foreach (var filter in sign.GetComponentsInChildren<MeshFilter>())
            {
                var marks = new List<Vector4>();
                filter.sharedMesh.GetUVs(Vida.MarkChannel, marks);
                marked |= marks.Count > 0 && Mathf.Approximately(marks[0].y, (float)Vida.Kind.SpinBob);
            }
            Assert.IsTrue(marked, "a seta tem a marca de giro");
            var rest = sign.localRotation; var oldRest = oldSign.localRotation;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, Quaternion.Angle(rest, sign.localRotation), 0.01f, "com a vida ligada o script não gira a seta");
            Assert.Greater(Quaternion.Angle(oldRest, oldSign.localRotation), 5f, "sem a vida, o giro de antes continua");
            // O desenho novo da bancada cabe na caixa do de antes, com a folga das ferramentas em cima.
            var box = made.GetComponent<BoxCollider>().bounds;
            foreach (var filter in made.transform.Find("Bancada").GetComponentsInChildren<MeshFilter>())
                foreach (var v in filter.sharedMesh.vertices)
                {
                    var p = filter.transform.TransformPoint(v);
                    Assert.LessOrEqual(Vector3.Distance(p, box.ClosestPoint(p)), 0.4f, "a bancada nova não passa do colisor (fora as ferramentas, até 0,4 m acima)");
                }
        }
    }
}
