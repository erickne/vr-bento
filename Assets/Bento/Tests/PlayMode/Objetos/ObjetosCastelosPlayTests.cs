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
    /// Cartão 98, grupo 1 (c): as construções grandes ganham pano, facho, engrenagem e quina gasta só no desenho.
    /// Os colisores ficam iguais aos de antes e, sem gráfico, volta a montagem antiga com o movimento por script.
    /// </summary>
    public class ObjetosCastelosPlayTests
    {
        private static readonly (string name, string args)[] Pieces =
        {
            ("castletower", "floors=2;door=e"), ("lighthouse", "floors=3;door=s"), ("mill", "floors=2;look=wood"),
            ("pyramid", "size=small;look=sand"), ("ship", "size=small;look=wood"), ("factory", "size=small"),
            ("treevillage", "size=small"), ("mine", "size=small"),
        };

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
            _game = TestKit.Game(out _player, out _input, new Vector3(300f, 0f, 300f));
            CastleMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            if (_game.LevelRoot != null) Object.Destroy(_game.LevelRoot.gameObject);
            if (_player.Body != null) Object.Destroy(_player.Body.gameObject);
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff;
        }

        private GameObject Spawn(string name, Vector3 at, string args) => _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));

        // Colisores pela forma (tipo, nome, centro e tamanho no mundo), sem depender da ordem.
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

        private static int Named(GameObject root, string prefix)
        {
            var count = 0;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh != null && filter.sharedMesh.name.StartsWith(prefix)) count++;
            return count;
        }

        [UnityTest]
        public IEnumerator Objetos_construcao_grande_guarda_exatamente_os_colisores_de_antes()
        {
            foreach (var (name, args) in Pieces)
            {
                // Uma de cada vez, no mesmo lugar: a lista compara posições escritas, que a 120 m arredondam diferente.
                Objetos.Off = true;
                var old = Spawn(name, Vector3.zero, args);
                yield return new WaitForFixedUpdate();
                var before = Solids(old, old.transform.position);
                Object.DestroyImmediate(old);
                Objetos.Off = false;
                var made = Spawn(name, Vector3.zero, args);
                yield return new WaitForFixedUpdate();
                CollectionAssert.AreEqual(before, Solids(made, made.transform.position), $"{name}: o desenho novo mudou algum colisor");
                Object.DestroyImmediate(made);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Objetos_construcao_grande_tem_pano_e_guarda_as_pecas_paradas_soltas()
        {
            var tower = Spawn("castletower", Vector3.zero, "floors=2;door=e");
            var mill = Spawn("mill", new Vector3(60f, 0f, 0f), "floors=2;look=wood");
            var ship = Spawn("ship", new Vector3(120f, 0f, 0f), "size=small;look=wood");
            yield return null;
            var flag = tower.GetComponentInChildren<CastleFlag>();
            Assert.IsNotNull(flag, "torre sem bandeira");
            Assert.IsFalse(flag.enabled, "bandeira de pano não precisa de conta por quadro");
            Assert.AreEqual(1, Named(flag.gameObject, "vida_"), "a bandeira é um pano só, com a onda no desenho");
            Assert.AreEqual(4 + 1, Named(mill, "vida_"), "quatro panos nas pás e o da bandeira");
            Assert.GreaterOrEqual(Named(ship, "vida_"), 2, "velas de pano no navio");
            // As peças paradas (grupo Art) ficam soltas: juntadas, a varredura de colisão perdia as isenções por peça.
            foreach (var piece in new[] { tower, mill, ship })
            {
                var art = piece.transform.Find("Art");
                Assert.IsNotNull(art, "peça sem o grupo Art");
                Assert.AreEqual(0, Named(art.gameObject, "merged_"), $"{piece.name}: peça parada juntada em Art");
            }
        }

        [UnityTest]
        public IEnumerator Objetos_piramide_gasta_a_quina_so_no_desenho()
        {
            var made = Spawn("pyramid", Vector3.zero, "size=small;look=sand");
            yield return new WaitForFixedUpdate();
            var worn = 0;
            foreach (var filter in made.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.transform.localScale != Vector3.one || filter.sharedMesh == null) continue;
                var size = filter.sharedMesh.bounds.size;
                if (size.x < 6f || size.z < 6f) continue;   // só os degraus grandes
                worn++;
                // O desenho gasto cabe na caixa firme do degrau: nada sobra para fora onde se anda.
                var box = new Bounds(filter.transform.position, size + Vector3.one * 0.02f);
                var hit = false;
                var near = "";
                foreach (var c in made.GetComponentsInChildren<BoxCollider>())
                {
                    var world = c.transform.TransformPoint(c.center);
                    var extent = Vector3.Scale(c.size, c.transform.lossyScale);
                    if ((world - box.center).sqrMagnitude < 0.01f && (extent - size).magnitude < 0.05f) hit = true;
                    if ((world - box.center).sqrMagnitude < 1f) near += $" {world} {extent}";
                }
                Assert.IsTrue(hit, $"degrau gasto em {box.center} de {size} sem a caixa firme do mesmo tamanho; perto:{near}");
            }
            Assert.Greater(worn, 0, "nenhum degrau com a quina gasta");
        }

        [UnityTest]
        public IEnumerator Objetos_construcao_grande_sem_grafico_volta_a_montagem_antiga()
        {
            Grafico.Tier = Grafico.Level.Off;
            var tower = Spawn("castletower", Vector3.zero, "floors=2;door=e");
            var mill = Spawn("mill", new Vector3(60f, 0f, 0f), "floors=2;look=wood");
            yield return null;
            Assert.AreEqual(0, Named(tower, "vida_") + Named(mill, "vida_"), "sem gráfico não tem malha com vida");
            Assert.AreEqual(0, Named(tower, "merged_") + Named(mill, "merged_"), "sem gráfico nada é juntado");
            Assert.IsTrue(tower.GetComponentInChildren<CastleFlag>().enabled, "sem gráfico a bandeira ondula por script");
            var sails = mill.transform.Find("Live/Sails");
            Assert.IsNotNull(sails, "moinho sem pás");
            var before = sails.localRotation;
            yield return new WaitForSeconds(0.3f);
            Assert.AreNotEqual(before, sails.localRotation, "as pás giram por script em qualquer nível de gráfico");
        }
    }
}
