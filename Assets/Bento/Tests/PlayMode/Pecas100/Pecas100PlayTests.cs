using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Peças com forma macia e vida (cartão 100, grupo 2): com a vida desligada a peça é a de antes, os colisores são
    /// os mesmos nos dois jeitos, os triângulos cabem no teto, um material e uma malha por tipo, e nada aloca por quadro.
    /// </summary>
    public class Pecas100PlayTests
    {
        private const float SameM = 0.0005f;   // m: colisor no mesmo lugar
        private const float DrawnSlackM = 0.03f;   // m que o desenho novo pode passar da caixa do desenho de antes

        // Todas as peças mexidas pelo grupo 2 (mecânica, argumentos). Cada bloco acrescenta as suas.
        private static readonly (string type, string args)[] Pieces =
        {
            ("nut", ""), ("gear", ""), ("heart", ""), ("collectible", "kind=wood"), ("crystal", ""), ("firestone", ""), ("candy", ""),
            ("checkpoint", "id=a"), ("secret", "id=lua_botas"), ("powerup", "stat=speed"), ("powerup", "stat=jump"), ("powerup", "stat=magnet"),
            ("ability", "id=teste100"), ("itempickup", "id=icegun"),
        };

        // Bloco B: peças de pisar e de usar. A plataforma anda devagar para o colisor estar no mesmo lugar nas duas medidas.
        private static readonly (string type, string args)[] PiecesB =
        {
            ("deck", "w=4;d=4;rail=1;posts=1"), ("bridge", "signal=s100;length=3"), ("ropebridge", "length=4"), ("crumble", ""),
            ("platform", "dx=3;seconds=100000"), ("spring", ""), ("plate", "signal=p100"), ("stumps", "count=3;h=2"), ("lilypad", ""),
            ("chest", ""), ("crate", ""), ("ladder", "h=3"), ("ladder", "h=3;look=net"), ("ladder", "h=3;look=rope"),
        };

        // Bloco C: fogo, nave, rodas, tirolesa e desafios. Rodas paradas (rpm=0) e bola longe de rolar, para os
        // colisores estarem no mesmo lugar nas duas medidas.
        private static readonly (string type, string args)[] PiecesC =
        {
            ("rocket", ""), ("torch", ""), ("standtorch", ""), ("lamppost", ""), ("brazier", ""), ("bonfire", ""),
            ("windmill", "r=2.5;n=3;rpm=0"), ("waterwheel", "r=2.5;n=3;rpm=0"), ("zipline", "dx=7;dy=-1"),
            ("boulder", "length=5;r=0.7;period=100000;hide=2.5"), ("droptiles", "n=3;w=1.2"), ("bouncy", "size=1x1"),
            ("ridesaucer", "height=1.6;area=2"), ("geyser", ""),
        };
        private const int QuietC = 9;            // as primeiras peças do bloco C têm Update lido e sem lixo (entram no teste de alocação)
        private const float GrowM = 0.75f;       // m que o desenho do bloco C pode passar do de antes (antena da nave, poste da tirolesa)

        private GameContext _game;
        private FakePlayer _player;
        private Grafico.Level _keepTier;
        private bool _keepLock, _keepOff, _keepToy;

        [SetUp]
        public void SetUp()
        {
            _keepTier = Grafico.Tier; _keepLock = Grafico.Locked; _keepOff = Objetos.Off; _keepToy = ToyLook.Off;
            Grafico.Locked = true;
            Grafico.Tier = Grafico.Level.Completo;
            ToyLook.Off = false;
            _game = TestKit.Game(out _player, out _, new Vector3(50f, 0f, 50f));
            BasicMechanics.Register(_game.Mechanics);
            ItemMechanics.Register(_game.Mechanics);
            SpaceMechanics.Register(_game.Mechanics);
            StructureMechanics.Register(_game.Mechanics);
            BiomeMechanics.Register(_game.Mechanics);
            AdventureMechanics.Register(_game.Mechanics);
            MoveMechanics.Register(_game.Mechanics);
            if (!_game.Mechanics.Has("ridesaucer")) NightMechanics.Register(_game.Mechanics);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_game.LevelRoot.gameObject);
            Object.Destroy(_player.Body.gameObject);
            Grafico.Tier = _keepTier; Grafico.Locked = _keepLock; Objetos.Off = _keepOff; ToyLook.Off = _keepToy;
        }

        private GameObject Spawn(string name, Vector3 at, string args, bool soft)
        {
            Objetos.Off = !soft;
            Assert.AreEqual(soft, Vida.On, "Vida.On não acompanhou Objetos.Off");
            var go = _game.Mechanics.Spawn(name, TestKit.At(_game, at, args));
            Assert.IsNotNull(go, name);
            return go;
        }

        private static int Triangles(GameObject go)
        {
            var total = 0;
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null) total += filter.sharedMesh.triangles.Length / 3;
            return total;
        }

        // Centésimos, sem zero negativo.
        private static float R(float v) => Mathf.Round(v * 100f) / 100f + 0f;

        private static List<string> Parts(GameObject go)
        {
            var list = new List<string>();
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var t = filter.transform;
                var p = go.transform.InverseTransformPoint(t.position);
                var k = t.lossyScale;
                list.Add($"{t.name} {R(p.x):0.00},{R(p.y):0.00},{R(p.z):0.00} {R(k.x):0.00},{R(k.y):0.00},{R(k.z):0.00}");
            }
            return list;
        }

        [UnityTest]
        public IEnumerator Pecas100_desligado_monta_a_peca_de_antes()
        {
            // O desenho de antes, peça por peça (nome, lugar e escala), como estava antes do cartão 100.
            var nut = Spawn("nut", Vector3.zero, "", false);
            CollectionAssert.AreEqual(new[] { "Cylinder 0.00,0.00,0.00 0.35,0.06,0.35" }, Parts(nut));
            var gear = Spawn("gear", Vector3.right * 3f, "", false);
            Assert.AreEqual(7, Parts(gear).Count);
            Assert.AreEqual("Cylinder 0.00,0.00,0.00 0.60,0.05,0.60", Parts(gear)[0]);
            var heart = Spawn("heart", Vector3.right * 6f, "", false);
            CollectionAssert.AreEqual(new[] { "Sphere -0.14,0.10,0.00 0.32,0.32,0.32", "Sphere 0.14,0.10,0.00 0.32,0.32,0.32", "Cube 0.00,-0.06,0.00 0.30,0.30,0.22" }, Parts(heart));
            var flag = Spawn("checkpoint", Vector3.right * 9f, "id=a", false);
            CollectionAssert.AreEqual(new[] { "Cylinder 0.90,1.00,0.00 0.10,1.00,0.10", "Cube 1.25,1.70,0.00 0.70,0.45,0.05" }, Parts(flag));
            Assert.IsNull(flag.GetComponentInChildren<Balanco>());
            var secret = Spawn("secret", Vector3.right * 12f, "id=nenhum100", false);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("secret com id desconhecido"));
            Assert.AreEqual(5, Parts(secret).Count);
            Assert.AreEqual("Cube 0.00,0.20,0.00 0.50,0.40,0.50", Parts(secret)[0]);
            Assert.AreEqual(2, Parts(Spawn("powerup", Vector3.right * 15f, "stat=speed", false)).Count);
            Assert.AreEqual(3, Parts(Spawn("powerup", Vector3.right * 18f, "stat=jump", false)).Count);
            Assert.AreEqual(3, Parts(Spawn("powerup", Vector3.right * 21f, "stat=magnet", false)).Count);
            var ability = Spawn("ability", Vector3.right * 24f, "id=teste100", false);
            Assert.AreEqual(7, Parts(ability).Count);
            Assert.AreEqual("Cylinder 0.00,0.25,0.00 0.70,0.25,0.70", Parts(ability)[0]);
            var crystal = Spawn("crystal", Vector3.right * 27f, "", false);
            yield return null;
            Assert.AreEqual(2, Parts(crystal).Count);
            // Nada do desenho novo: nenhuma malha marcada pelo Vida.
            foreach (var filter in _game.LevelRoot.GetComponentsInChildren<MeshFilter>())
                Assert.IsFalse(filter.sharedMesh.name.StartsWith("vida_") || filter.sharedMesh.name.StartsWith("peca"), filter.sharedMesh.name);
        }

        [UnityTest]
        public IEnumerator Pecas100_colisores_iguais_antes_e_depois()
        {
            for (var i = 0; i < Pieces.Length; i++)
            {
                var (type, args) = Pieces[i];
                var at = new Vector3(i * 6f, 0f, 0f);
                var old = Spawn(type, at, args, false);
                var before = Colliders(old);
                Object.DestroyImmediate(old);
                var soft = Spawn(type, at, args, true);
                var after = Colliders(soft);
                Assert.AreEqual(before.Count, after.Count, $"{type} {args}: número de colisores");
                for (var k = 0; k < before.Count; k++)
                {
                    Assert.AreEqual(before[k].kind, after[k].kind, $"{type} {args}: tipo do colisor {k}");
                    Assert.AreEqual(before[k].trigger, after[k].trigger, $"{type} {args}: gatilho do colisor {k}");
                    Assert.Less((before[k].box.center - after[k].box.center).magnitude, SameM, $"{type} {args}: centro do colisor {k}");
                    Assert.Less((before[k].box.size - after[k].box.size).magnitude, SameM, $"{type} {args}: tamanho do colisor {k}");
                }
            }
            yield return null;
        }

        private static List<(string kind, bool trigger, Bounds box)> Colliders(GameObject go)
        {
            Physics.SyncTransforms();
            var list = new List<(string, bool, Bounds)>();
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) list.Add((c.GetType().Name, c.isTrigger, c.bounds));
            return list;
        }

        [UnityTest]
        public IEnumerator Pecas100_coletavel_macio_e_uma_malha_e_um_material_por_tipo()
        {
            var caps = new Dictionary<string, int> { ["nut"] = 120, ["gear"] = 260, ["heart"] = 170, ["crystal"] = 130, ["firestone"] = 130, ["candy"] = 130, ["collectible"] = 130 };
            foreach (var pair in caps)
            {
                var a = Spawn(pair.Key, Vector3.zero, "", true);
                var b = Spawn(pair.Key, Vector3.right * 4f, "", true);
                var fa = a.GetComponentsInChildren<MeshFilter>();
                var fb = b.GetComponentsInChildren<MeshFilter>();
                Assert.AreEqual(1, fa.Length, pair.Key + ": uma peça só");
                Assert.LessOrEqual(Triangles(a), pair.Value, pair.Key + ": triângulos");
                Assert.AreSame(fa[0].sharedMesh, fb[0].sharedMesh, pair.Key + ": a mesma malha");
                Assert.AreSame(fa[0].GetComponent<MeshRenderer>().sharedMaterial, fb[0].GetComponent<MeshRenderer>().sharedMaterial, pair.Key + ": o mesmo material");
                Assert.IsTrue(fa[0].sharedMesh.name.StartsWith("vida_"), pair.Key + ": gira no shader");
                Assert.AreEqual(Vector3.one, fa[0].transform.lossyScale, pair.Key + ": escala 1");
                // Malha sã: normais de tamanho 1 e triângulos virados para o lado das normais.
                var mesh = fa[0].sharedMesh;
                var verts = mesh.vertices; var norms = mesh.normals; var tris = mesh.triangles;
                foreach (var n in norms) Assert.AreEqual(1f, n.magnitude, 0.01f, pair.Key + ": normal");
                for (var t = 0; t < tris.Length; t += 3)
                {
                    var face = Vector3.Cross(verts[tris[t + 1]] - verts[tris[t]], verts[tris[t + 2]] - verts[tris[t]]);
                    Assert.GreaterOrEqual(Vector3.Dot(face, norms[tris[t]] + norms[tris[t + 1]] + norms[tris[t + 2]]), 0f, pair.Key + ": triângulo do avesso");
                }
                // Não passa do tamanho de antes por mais que um palmo (o raio de pegar não mudou).
                Assert.LessOrEqual(mesh.bounds.extents.magnitude, 0.75f, pair.Key + ": tamanho");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pecas100_pecas_macias_cabem_no_teto_de_triangulos()
        {
            // Teto por peça montada com as formas macias. O presente vai sem o enfeite de dentro (id desconhecido).
            var caps = new[]
            {
                ("checkpoint", "id=a", 220), ("secret", "id=nenhum100", 900), ("powerup", "stat=speed", 80), ("powerup", "stat=jump", 480),
                ("powerup", "stat=magnet", 560), ("ability", "id=teste100", 300), ("itempickup", "id=icegun", 220),
            };
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("secret com id desconhecido"));
            for (var i = 0; i < caps.Length; i++)
            {
                var go = Spawn(caps[i].Item1, new Vector3(i * 6f, 0f, 0f), caps[i].Item2, true);
                Assert.LessOrEqual(Triangles(go), caps[i].Item3, $"{caps[i].Item1} {caps[i].Item2}");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pecas100_porca_macia_cresce_perto_e_ainda_e_pega()
        {
            Collected? seen = null;
            _game.Events.Subscribe<Collected>(c => seen = c);
            var nut = Spawn("nut", Vector3.zero, "", true);
            var visual = nut.transform.GetChild(0);
            yield return null; yield return null;
            Assert.AreEqual(Vector3.one, visual.localScale, "longe: tamanho normal");
            Assert.AreEqual(Vector3.zero, visual.localPosition, "o sobe e desce é do shader");
            Assert.AreEqual(Quaternion.identity, visual.localRotation, "o giro é do shader");
            _player.Teleport(new Vector3(2f, 0f, 0f), 0f);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(visual.localScale.x, 1.05f, "perto: cresce");
            Assert.IsFalse(seen.HasValue);
            _player.Teleport(new Vector3(0f, 0.7f, 0f), 0f);
            for (var i = 0; i < 3 && !seen.HasValue; i++) yield return null;
            Assert.IsTrue(seen.HasValue);
            Assert.AreEqual("nut", seen.Value.Kind);
        }

        [UnityTest]
        public IEnumerator Pecas100_bandeira_sobe_e_fica_verde()
        {
            var checkpoint = Spawn("checkpoint", Vector3.zero, "id=a", true);
            var cloth = default(Transform);
            foreach (var filter in checkpoint.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh.name.Contains("Cloth")) cloth = filter.transform;
            Assert.IsNotNull(cloth, "bandeira de pano");
            var low = cloth.localPosition.y;
            var gray = cloth.GetComponent<MeshRenderer>().sharedMaterial;
            yield return null;
            _player.Teleport(Vector3.zero, 0f);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(1.7f, cloth.localPosition.y, 0.001f, "bandeira no alto");
            Assert.Greater(cloth.localPosition.y, low);
            Assert.AreNotSame(gray, cloth.GetComponent<MeshRenderer>().sharedMaterial, "ficou verde");
            Assert.AreEqual(Vector3.zero, _player.RespawnPoint);
            // O pulinho acabou: o desenho voltou ao tamanho de descanso.
            Assert.AreEqual(Vector3.one, cloth.parent.localScale);
        }

        // ---------- Bloco B ----------

        private static Bounds Drawn(GameObject go)
        {
            var any = false;
            var box = new Bounds();
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            Assert.IsTrue(any, go.name + ": sem desenho");
            return box;
        }

        [UnityTest]
        public IEnumerator Pecas100_bloco_b_desligado_monta_a_peca_de_antes()
        {
            // Número de peças de desenho de antes do cartão 100, por mecânica (a ponte de cordas tem lanternas de modelo: fica fora).
            var counts = new[] { 8, 6, 0, 6, 2, 2, 1, 6, 20, 3, 3, 9, 14, 6 };
            Assert.AreEqual(PiecesB.Length, counts.Length);
            for (var i = 0; i < PiecesB.Length; i++)
            {
                var name = $"{PiecesB[i].type} {PiecesB[i].args}";
                var go = Spawn(PiecesB[i].type, new Vector3(i * 12f, 0f, 0f), PiecesB[i].args, false);
                var meshes = 0;
                foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    meshes++;
                    var mesh = filter.sharedMesh.name;
                    Assert.IsFalse(mesh.StartsWith("vida_") || mesh.StartsWith("peca") || mesh.StartsWith("soft"), $"{name}: malha nova {mesh}");
                }
                if (PiecesB[i].type != "ropebridge") Assert.AreEqual(counts[i], meshes, name + ": peças de desenho");
                Assert.IsNull(go.GetComponentInChildren<Pisada>(true), name + ": Pisada");
                Assert.IsNull(go.GetComponentInChildren<Balanco>(true), name + ": Balanco");
                if (PiecesB[i].type != "crumble") Assert.IsNull(go.transform.Find("Visual"), name + ": filho Visual");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pecas100_bloco_b_colisores_iguais_e_desenho_dentro_do_de_antes()
        {
            // Um quadro para cada jeito: corrimão do deque e patamar da escada nascem no Start.
            var floor = TestKit.Floor();
            var before = new List<List<(string kind, bool trigger, Bounds box)>>();
            var drawn = new List<Bounds>();
            var old = new List<GameObject>();
            for (var i = 0; i < PiecesB.Length; i++) old.Add(Spawn(PiecesB[i].type, new Vector3(i * 12f, 3f, 0f), PiecesB[i].args, false));
            yield return null;
            _game.Events.Publish(new Signal { Name = "s100" });
            yield return new WaitForSeconds(1f);
            foreach (var go in old) { before.Add(Colliders(go)); drawn.Add(Drawn(go)); }
            foreach (var go in old) Object.DestroyImmediate(go);
            var soft = new List<GameObject>();
            for (var i = 0; i < PiecesB.Length; i++) soft.Add(Spawn(PiecesB[i].type, new Vector3(i * 12f, 3f, 0f), PiecesB[i].args, true));
            yield return null;
            _game.Events.Publish(new Signal { Name = "s100" });
            yield return new WaitForSeconds(1f);
            for (var i = 0; i < PiecesB.Length; i++)
            {
                var name = $"{PiecesB[i].type} {PiecesB[i].args}";
                var after = Colliders(soft[i]);
                Assert.AreEqual(before[i].Count, after.Count, name + ": número de colisores");
                for (var k = 0; k < after.Count; k++)
                {
                    Assert.AreEqual(before[i][k].kind, after[k].kind, $"{name}: tipo do colisor {k}");
                    Assert.AreEqual(before[i][k].trigger, after[k].trigger, $"{name}: gatilho do colisor {k}");
                    Assert.Less((before[i][k].box.center - after[k].box.center).magnitude, SameM, $"{name}: centro do colisor {k}");
                    Assert.Less((before[i][k].box.size - after[k].box.size).magnitude, SameM, $"{name}: tamanho do colisor {k}");
                }
                // O desenho novo cabe na caixa do desenho de antes (folga de 3 cm: bola da estaca, tremor da vida).
                var box = drawn[i];
                box.Expand(DrawnSlackM * 2f);
                var now = Drawn(soft[i]);
                Assert.IsTrue(box.Contains(now.min) && box.Contains(now.max), $"{name}: desenho {now} passa do de antes {drawn[i]}");
            }
            Object.Destroy(floor);
        }

        [UnityTest]
        public IEnumerator Pecas100_bloco_b_cabe_no_teto_de_triangulos()
        {
            // Teto por peça macia (com folga pequena sobre o medido na foto do bloco B).
            var caps = new[] { 1500, 800, 0, 300, 200, 500, 260, 700, 400, 400, 800, 500, 700, 500 };
            Assert.AreEqual(PiecesB.Length, caps.Length);
            for (var i = 0; i < PiecesB.Length; i++)
            {
                var go = Spawn(PiecesB[i].type, new Vector3(i * 12f, 0f, 0f), PiecesB[i].args, true);
                if (PiecesB[i].type == "ropebridge") continue;   // as lanternas são modelo pronto
                Assert.LessOrEqual(Triangles(go), caps[i], $"{PiecesB[i].type} {PiecesB[i].args}");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pecas100_deque_afunda_so_o_desenho_ao_pisar()
        {
            var deck = Spawn("deck", new Vector3(0f, 2f, 0f), "w=4;d=4", true);
            var visual = deck.transform.Find("Visual");
            Assert.IsNotNull(visual, "filho só de desenho");
            var box = deck.GetComponent<BoxCollider>().bounds;
            _player.Teleport(new Vector3(40f, 2f, 0f), 0f);
            yield return null; yield return null;
            Assert.AreEqual(0f, visual.localPosition.y, 1e-5f, "parado sem ninguém em cima");
            _player.Teleport(new Vector3(0.5f, 2f, 0.5f), 0f);
            var lowest = 0f;
            // Por tempo, não por número de quadros: em lote os quadros passam em menos de um milissegundo.
            for (var until = Time.time + 0.3f; Time.time < until;) { yield return null; lowest = Mathf.Min(lowest, visual.localPosition.y); }
            Assert.Less(lowest, -0.005f, "afundou");
            Assert.Greater(lowest, -Pisada.DipM - 0.001f, "nunca mais que DipM");
            Assert.AreEqual(box, deck.GetComponent<BoxCollider>().bounds, "o colisor não mexe");
            yield return new WaitForSeconds(Pisada.SettleS + 0.2f);
            Assert.AreEqual(0f, visual.localPosition.y, 1e-5f, "voltou");
        }

        [UnityTest]
        public IEnumerator Pecas100_botao_macio_afunda_fica_verde_e_sossega()
        {
            Signal? seen = null;
            _game.Events.Subscribe<Signal>(e => seen = e);
            var plate = Spawn("plate", Vector3.zero, "signal=p100", true);
            var button = default(MeshFilter);
            foreach (var filter in plate.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh.name.StartsWith("vida_")) button = filter;
            Assert.IsNotNull(button, "botão que respira");
            var red = button.GetComponent<MeshRenderer>().sharedMaterial;
            _player.Teleport(new Vector3(30f, 0f, 0f), 0f);
            yield return null;
            Assert.IsFalse(seen.HasValue);
            _player.Teleport(Vector3.zero, 0f);
            yield return null; yield return null;
            Assert.IsTrue(seen.HasValue && seen.Value.Name == "p100");
            Assert.Less(button.transform.localPosition.y, -0.05f, "afundou");
            Assert.AreNotSame(red, button.GetComponent<MeshRenderer>().sharedMaterial, "ficou verde");
            Assert.IsFalse(button.sharedMesh.name.StartsWith("vida_"), "apertado não respira mais");
        }

        [UnityTest]
        public IEnumerator Pecas100_mola_macia_estica_a_espiral_e_volta()
        {
            var spring = Spawn("spring", Vector3.zero, "", true);
            var coil = default(Transform);
            foreach (var filter in spring.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh.name.Contains("pecaCoil")) coil = filter.transform;
            Assert.IsNotNull(coil, "espiral");
            _player.Teleport(new Vector3(30f, 0f, 0f), 0f);
            yield return null;
            _player.Teleport(new Vector3(0f, 0.4f, 0f), 0f);
            yield return null;
            Assert.Greater(_player.LastLaunch.y, 5f, "lançou");
            _player.Teleport(new Vector3(30f, 0f, 0f), 0f);
            var tallest = 1f;
            // Por tempo, não por número de quadros: o esticão dura 0,2 s e em lote os quadros passam rápido demais.
            for (var until = Time.time + 0.25f; Time.time < until;) { yield return null; tallest = Mathf.Max(tallest, coil.localScale.y); }
            Assert.Greater(tallest, 1.3f, "a espiral esticou com o tampo");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1f, coil.localScale.y, 0.001f, "voltou");
        }

        [UnityTest]
        public IEnumerator Pecas100_malhas_do_bloco_b_sao_sas()
        {
            // Normais de tamanho 1 e triângulos virados para fora nas malhas feitas à mão.
            var bark = new Color(0.6f, 0.5f, 0.5f);
            var meshes = new[]
            {
                PecaMesh.Coil(0.26f, 0.2f, 3, 0.045f), PecaMesh.Log(0.6f, 2f, bark), PecaMesh.Pad(1.2f, 0.15f, bark, bark), PecaMesh.Flower(),
                PecaMesh.Lid(0.9f, 0.6f, 0.16f, 0.15f, bark), PecaMesh.Rod(0.04f, 2f), PecaMesh.Rod(0.04f, 0.6f, 6, 0.06f),
            };
            foreach (var mesh in meshes)
            {
                var verts = mesh.vertices; var norms = mesh.normals; var tris = mesh.triangles;
                Assert.Greater(tris.Length, 0, mesh.name);
                foreach (var n in norms) Assert.AreEqual(1f, n.magnitude, 0.01f, mesh.name + ": normal");
                for (var t = 0; t < tris.Length; t += 3)
                {
                    var face = Vector3.Cross(verts[tris[t + 1]] - verts[tris[t]], verts[tris[t + 2]] - verts[tris[t]]);
                    Assert.GreaterOrEqual(Vector3.Dot(face, norms[tris[t]] + norms[tris[t + 1]] + norms[tris[t + 2]]), 0f, mesh.name + ": triângulo do avesso");
                }
            }
            yield return null;
        }

        // ---------- Bloco C ----------

        [UnityTest]
        public IEnumerator Pecas100_bloco_c_desligado_monta_a_peca_de_antes()
        {
            for (var i = 0; i < PiecesC.Length; i++)
            {
                var name = $"{PiecesC[i].type} {PiecesC[i].args}";
                var go = Spawn(PiecesC[i].type, new Vector3(i * 20f, 0f, 0f), PiecesC[i].args, false);
                foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh.name;
                    Assert.IsFalse(mesh.StartsWith("vida_") || mesh.StartsWith("peca") || mesh.StartsWith("soft"), $"{name}: malha nova {mesh}");
                }
                Assert.IsNull(go.GetComponentInChildren<Pisada>(true), name + ": Pisada");
                Assert.IsNull(go.GetComponentInChildren<Balanco>(true), name + ": Balanco");
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    Assert.IsFalse(t.name == "Visual" || t.name == "Carriage" || t.name == "Lights", $"{name}: filho novo {t.name}");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pecas100_bloco_c_colisores_iguais_e_menos_triangulos()
        {
            var floor = TestKit.Floor();
            var before = new List<List<(string kind, bool trigger, Bounds box)>>();
            var drawn = new List<Bounds>();
            var cost = new List<int>();
            var old = new List<GameObject>();
            for (var i = 0; i < PiecesC.Length; i++) old.Add(Spawn(PiecesC[i].type, new Vector3(i * 20f, 3f, 0f), PiecesC[i].args, false));
            yield return null;
            foreach (var go in old) { before.Add(Colliders(go)); drawn.Add(Drawn(go)); cost.Add(Triangles(go)); }
            foreach (var go in old) Object.DestroyImmediate(go);
            var soft = new List<GameObject>();
            for (var i = 0; i < PiecesC.Length; i++) soft.Add(Spawn(PiecesC[i].type, new Vector3(i * 20f, 3f, 0f), PiecesC[i].args, true));
            yield return null;
            int totalOld = 0, totalSoft = 0;
            for (var i = 0; i < PiecesC.Length; i++)
            {
                var name = $"{PiecesC[i].type} {PiecesC[i].args}";
                var after = Colliders(soft[i]);
                Assert.AreEqual(before[i].Count, after.Count, name + ": número de colisores");
                for (var k = 0; k < after.Count; k++)
                {
                    Assert.AreEqual(before[i][k].kind, after[k].kind, $"{name}: tipo do colisor {k}");
                    Assert.AreEqual(before[i][k].trigger, after[k].trigger, $"{name}: gatilho do colisor {k}");
                    Assert.Less((before[i][k].box.size - after[k].box.size).magnitude, SameM, $"{name}: tamanho do colisor {k}");
                    // O disco balança com o relógio: só o tamanho é comparado.
                    if (PiecesC[i].type != "ridesaucer")
                        Assert.Less((before[i][k].box.center - after[k].box.center).magnitude, SameM, $"{name}: centro do colisor {k}");
                }
                var box = drawn[i];
                box.Expand(GrowM * 2f);
                var now = Drawn(soft[i]);
                Assert.IsTrue(box.Contains(now.min) && box.Contains(now.max), $"{name}: desenho {now} passa muito do de antes {drawn[i]}");
                totalOld += cost[i];
                totalSoft += Triangles(soft[i]);
            }
            // Bola leve no lugar da esfera pronta: o bloco inteiro tem de custar menos que antes.
            Assert.Less(totalSoft, totalOld, "triângulos do bloco C");
            Object.Destroy(floor);
        }

        [UnityTest]
        public IEnumerator Pecas100_tirolesa_macia_deixa_a_barra_no_ponto_das_maos()
        {
            var zip = Spawn("zipline", new Vector3(0f, 0f, 0f), "dx=7;dy=-1", true);
            _player.Teleport(new Vector3(40f, 0f, 0f), 0f);
            var trolley = zip.transform.Find("Trolley");
            Assert.IsNotNull(trolley, "roldana");
            var carriage = trolley.Find("Carriage");
            var grip = carriage.Find("Grip");
            Assert.IsNotNull(grip, "barra de segurar");
            for (var i = 0; i < 30; i++)
            {
                yield return null;
                // A barra balança de lado, mas fica à distância certa da roldana e a roldana acima do ponto das mãos.
                Assert.AreEqual(carriage.localPosition.y, (grip.position - carriage.position).magnitude, 1e-3f, "haste do tamanho da queda");
                Assert.Greater(carriage.localPosition.y, 0.2f, "roldana acima das mãos");
                Assert.Less((grip.position - trolley.position).magnitude, 0.1f, "barra perto do ponto das mãos");
            }
            // Sem a criança, ninguém anda: os colisores da peça (nenhum) e o cabo não mudam de lugar.
            Assert.IsFalse(zip.GetComponent<Zipline>().Riding);
        }

        [UnityTest]
        public IEnumerator Pecas100_disco_macio_gira_as_luzes_sem_mexer_no_colisor()
        {
            var ride = Spawn("ridesaucer", new Vector3(0f, 0f, 0f), "height=1.6;area=2", true);
            _player.Teleport(new Vector3(40f, 0f, 0f), 0f);
            var lights = ride.transform.Find("Disc/Lights");
            Assert.IsNotNull(lights, "roda de luzes");
            Assert.AreEqual(8, lights.childCount);
            var box = ride.GetComponentInChildren<BoxCollider>();
            var size = box.size; var center = box.center;
            var yaw = lights.localEulerAngles.y;
            for (var i = 0; i < 20; i++) yield return null;
            Assert.AreNotEqual(yaw, lights.localEulerAngles.y, "as luzes giram");
            Assert.AreEqual(size, box.size);
            Assert.AreEqual(center, box.center);
            Assert.AreEqual(Quaternion.identity, box.transform.localRotation, "o prato não gira");
        }

        [UnityTest]
        public IEnumerator Pecas100_nao_aloca_por_quadro()
        {
            var ticks = new List<System.Action>();
            var all = new List<(string type, string args)>(Pieces);
            all.AddRange(PiecesB);
            for (var i = 0; i < QuietC; i++) all.Add(PiecesC[i]);
            for (var i = 0; i < all.Count; i++)
            {
                var go = Spawn(all[i].type, new Vector3(i * 20f, 0f, 0f), all[i].args, true);
                foreach (var step in go.GetComponentsInChildren<Pisada>())
                    ticks.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), step, typeof(Pisada).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)));
                var piece = go.GetComponent<MechanicBehaviour>();
                var update = piece.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                    ?? piece.GetType().BaseType.GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (update != null) ticks.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), piece, update));
            }
            Assert.Greater(ticks.Count, 8);
            yield return null;
            // Com a criança longe e depois perto de cada fileira (cresce, pula), sem pegar nada.
            foreach (var x in new[] { 500f, 1.5f })
            {
                _player.Teleport(new Vector3(x, 1f, 1.5f), 0f);
                foreach (var tick in ticks) tick();
                var before = System.GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < 200; i++) foreach (var tick in ticks) tick();
                Assert.AreEqual(0, System.GC.GetAllocatedBytesForCurrentThread() - before, $"criança em x={x}");
            }
        }

        [UnityTest]
        public IEnumerator Pecas100_fala_do_comeco_so_segura_a_crianca_no_chao()
        {
            yield return null;
            var root = new GameObject("Pecas100Narracao");
            var clip = AudioClip.Create("f1-intro", 44100 * 8, 1, 44100, false);
            var narration = NarrationPlayer.Create(_game, root.transform);
            narration.ClipLoader = _ => clip;
            narration.TextLoader = _ => null;
            narration.UseStory("s");
            try
            {
                // No ar (mola, pulo, queda): a voz começa, a criança não trava.
                _player.Grounded = false;
                narration.LevelStarted("f1");
                narration.Advance(0.01f);
                Assert.IsTrue(narration.Busy, "a voz começa na hora");
                Assert.IsFalse(_player.Frozen, "no ar não trava");
                // Pousou, mas segurada por uma peça (tirolesa): ainda não.
                _player.Grounded = true; _player.Held = true;
                narration.Advance(0.5f);
                Assert.IsFalse(_player.Frozen, "numa peça não trava");
                _player.Held = false;
                narration.Advance(0.1f);
                Assert.IsTrue(_player.Frozen, "no chão e solta: para e escuta");
                narration.Skip();
                Assert.IsFalse(_player.Frozen, "fim da fala devolve o controle");

                // Ficou no ar mais que a espera: a fala segue sem segurar, mesmo pousando depois.
                narration.StopAll();
                _player.Grounded = false;
                narration.LevelFinished("f1");
                narration.Advance(NarrationPlayer.GapSeconds + 0.01f);
                narration.Advance(0.01f);
                Assert.IsTrue(narration.Busy);
                narration.Advance(NarrationPlayer.HoldWaitSeconds + 0.1f);
                _player.Grounded = true;
                narration.Advance(0.1f);
                Assert.IsFalse(_player.Frozen, "passou da espera: não segura mais");
            }
            finally
            {
                _player.Grounded = true; _player.Held = false; _player.Frozen = false;
                Object.Destroy(root);
                Object.Destroy(clip);
            }
        }
    }
}
