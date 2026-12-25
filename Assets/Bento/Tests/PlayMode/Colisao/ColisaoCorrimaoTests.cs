using System.Collections;
using System.Collections.Generic;
using Bento.App;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Corrimão dos deques (rail=true) na fase de verdade, com o corpo de verdade: onde há corrimão o corpo que anda
    /// contra ele fica no deque; onde o corrimão abre (entrada de chão, outra peça, escada ou tirolesa) o corpo sai por ali.
    /// Um caso por deque com corrimão, em todas as histórias.
    /// </summary>
    public class ColisaoCorrimaoTests
    {
        private const float SettleS = 0.5f;      // s depois de entrar na fase
        private const float LoadS = 4f;          // s esperando a fase aparecer
        private const float TryS = 0.8f;         // s andando para fora em cada tentativa
        private const float InsideM = 0.7f;      // m para dentro da borda em que o corpo começa
        private const float CrossedM = 0.15f;    // m além da borda que contam como "saiu"
        private const float MinGapM = 0.6f;      // m: vão mais estreito que isto não é testado como entrada
        private const float LostM = 6f;          // m do deque: o corpo foi parar longe (inimigo, volta ao ponto seguro)

        private sealed class Scripted : IInput
        {
            public Vector3 WorldDirection;
            public GameContext Game;
            public InputDeviceKind Device => InputDeviceKind.Touch;
            public InputFrame Frame
            {
                get
                {
                    var forward = Game.Camera != null ? Game.Camera.PlanarForward : Vector3.forward;
                    var right = new Vector3(forward.z, 0f, -forward.x);
                    return new InputFrame { Move = new Vector2(Vector3.Dot(WorldDirection, right), Vector3.Dot(WorldDirection, forward)), Run = true };
                }
            }
        }

        private static bool HasRail(EntityDef e) =>
            e.type == "deck" && e.args != null && (e.args.Contains("rail=true") || e.args.Contains("rail=1"));

        private const string Story = "nave-do-bipe";                         // a história que GameApp.Play(0) abre
        private static readonly string[] OtherStories = { "espaco", "playground" };

        /// <summary>"história/fase/n": o n-ésimo deque com corrimão da fase, na ordem do arquivo.</summary>
        public static IEnumerable<string> Decks()
        {
            foreach (var id in LevelLoader.Levels(Story))
            {
                var def = LevelLoader.Load(Story, id);
                var n = 0;
                foreach (var e in def.entities) if (HasRail(e)) yield return $"{Story}/{id}/{n++}";
            }
        }

        // As outras histórias não têm deque com corrimão; se ganharem, este teste avisa que é preciso cobri-las aqui.
        [Test]
        public void Colisao_Corrimao_SoNaNaveDoBipe()
        {
            var found = new List<string>();
            foreach (var story in OtherStories)
            foreach (var id in LevelLoader.Levels(story))
            foreach (var e in LevelLoader.Load(story, id).entities)
                if (HasRail(e)) found.Add($"{story}/{id}");
            Assert.IsEmpty(found, string.Join(", ", found));
        }

        [UnityTest]
        public IEnumerator Colisao_Corrimao_SeguraDosLadosEAbreNaEntrada([ValueSource(nameof(Decks))] string which)
        {
            var parts = which.Split('/');
            var story = parts[0];
            var levelId = parts[1];
            var index = int.Parse(parts[2]);
            var def = LevelLoader.Load(story, levelId);
            EntityDef entity = null;
            var k = 0;
            foreach (var e in def.entities) if (HasRail(e) && k++ == index) { entity = e; break; }
            Assert.IsNotNull(entity);

            var app = GameApp.Create(new MemorySaveStore());
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(levelId);
            // A primeira fase passa antes pela abertura da história: adianta a cena até o fim e espera a fase existir.
            if (app.Story != null && app.Story.Playing) app.Story.Advance(600f);
            for (var t = 0f; t < LoadS && (app.Game == null || app.Game.LevelRoot == null || app.Game.LevelRoot.GetComponentInChildren<Deck>() == null); t += Time.deltaTime)
                yield return null;
            yield return new WaitForSeconds(SettleS);
            var game = app.Game;
            var failures = new List<string>();
            try
            {
                var deck = FindDeck(game, new Vector3(entity.x, entity.y, entity.z));
                Assert.IsNotNull(deck, $"deque de {which} não encontrado em ({entity.x},{entity.y},{entity.z})");
                var box = deck.GetComponent<BoxCollider>();
                var alongX = box.size.x >= box.size.z;
                var length = alongX ? box.size.x : box.size.z;
                var half = (alongX ? box.size.z : box.size.x) * 0.5f;

                var input = new Scripted { Game = game };
                game.Input = input;
                var tried = 0;
                for (var side = -1; side <= 1; side += 2)
                {
                    foreach (var (a, b, guarded) in Segments(deck, alongX, side, length))
                    {
                        if (!guarded && b - a < MinGapM) continue;
                        var mid = (a + b) * 0.5f;
                        string trouble = null;
                        for (var attempt = 0; attempt < 2; attempt++)
                        {
                            var result = new Result();
                            yield return Walk(game, input, deck.transform, alongX, side, half, mid, result);
                            trouble = Judge(result, guarded, half, mid);
                            if (trouble == null || !result.Lost) break;
                        }
                        tried++;
                        if (trouble != null) failures.Add($"lado {side}, trecho {a:0.0}..{b:0.0} m ({(guarded ? "corrimão" : "vão")}): {trouble}");
                    }
                }
                // Escada de mão que solta no alto à frente do deque e tirolesa que parte dele: a reta delas cruza a borda
                // longa num vão, nunca no corrimão (senão a criança bate nele pulando da escada ou pendurada no cabo).
                foreach (var ladder in game.LevelRoot.GetComponentsInChildren<Ladder>(true))
                {
                    var topY = float.MinValue;
                    foreach (var r in ladder.GetComponentsInChildren<Renderer>(true)) topY = Mathf.Max(topY, r.bounds.max.y);
                    if (Mathf.Abs(topY - deck.transform.position.y) > 0.6f) continue;
                    var hit = Crossing(deck, alongX, half, length, ladder.transform.position, ladder.transform.forward, 3.5f);
                    if (hit != null) failures.Add($"escada de mão em {ladder.transform.position:F1}: {hit}");
                }
                foreach (var zip in game.LevelRoot.GetComponentsInChildren<Zipline>(true))
                {
                    if (Mathf.Abs(zip.transform.position.y - deck.transform.position.y) > 0.6f) continue;
                    var hit = Crossing(deck, alongX, half, length, zip.transform.position, zip.Direction, 4f);
                    if (hit != null) failures.Add($"tirolesa em {zip.transform.position:F1}: {hit}");
                }
                Debug.Log($"CORRIMAO {which}: {tried} trechos testados, {failures.Count} falhas");
            }
            finally
            {
                Object.Destroy(app.gameObject);
            }
            yield return null;
            Assert.IsEmpty(failures, which + "\n" + string.Join("\n", failures));
        }

        private sealed class Result
        {
            public float Out;       // m da borda para fora (negativo: ainda no deque)
            public float Drop;      // m abaixo do topo do deque
            public bool Held;       // pegou escada, tirolesa
            public bool Lost;       // foi parar longe do deque
            public string Blocker;  // o que estava na frente do corpo quando parou
        }

        private static string Judge(Result r, bool guarded, float half, float mid)
        {
            if (guarded)
            {
                if (r.Out > 0f) return $"o corpo passou pelo corrimão ({r.Out:0.00} m para fora, {r.Drop:0.0} m abaixo)";
                return null;
            }
            if (r.Held || r.Out >= CrossedM) return null;
            return $"o corpo não saiu pelo vão (parou {(-r.Out):0.00} m antes da borda; na frente: {r.Blocker})";
        }

        // Começa InsideM para dentro da borda, no meio do trecho, e anda para fora.
        private static IEnumerator Walk(GameContext game, Scripted input, Transform deck, bool alongX, int side, float half,
            float mid, Result result)
        {
            var outward = deck.TransformDirection(alongX ? new Vector3(0f, 0f, side) : new Vector3(side, 0f, 0f));
            var local = alongX ? new Vector3(mid, 0.1f, side * (half - InsideM)) : new Vector3(side * (half - InsideM), 0.1f, mid);
            var start = deck.TransformPoint(local);
            game.Player.Held = false;
            game.Player.Teleport(start, Quaternion.LookRotation(outward).eulerAngles.y);
            game.Player.Frozen = false;
            input.WorldDirection = outward;
            var edge = deck.TransformPoint(alongX ? new Vector3(mid, 0f, side * half) : new Vector3(side * half, 0f, mid));
            var best = float.MinValue;
            for (var t = 0f; t < TryS; t += Time.deltaTime)
            {
                yield return null;
                var p = game.Player.Body.position;
                if ((p - start).magnitude > LostM) { result.Lost = true; break; }
                best = Mathf.Max(best, Vector3.Dot(p - edge, outward));
                result.Held |= game.Player.Held;
                result.Drop = Mathf.Max(result.Drop, deck.position.y - p.y);
            }
            var body = game.Player.Body.position;
            result.Blocker = Physics.CapsuleCast(body + Vector3.up * 0.31f, body + Vector3.up * 0.89f, 0.29f, outward, out var hit, 1.2f, ~0, QueryTriggerInteraction.Ignore)
                ? $"{hit.collider.name} de {(hit.collider.transform.parent != null ? hit.collider.transform.parent.name : "-")} a {hit.distance:0.00} m em {hit.point:F1}" : "nada";
            input.WorldDirection = Vector3.zero;
            result.Out = best;
        }

        // Trechos da borda: com corrimão (onde há RailGuard) e vãos entre eles, em metros ao longo da borda.
        private static List<(float, float, bool)> Segments(Deck deck, bool alongX, int side, float length)
        {
            var guards = new List<(float, float)>();
            foreach (Transform child in deck.transform)
            {
                if (child.name != "RailGuard") continue;
                var p = child.localPosition;
                if (Mathf.Sign(alongX ? p.z : p.x) != side) continue;
                var size = child.GetComponent<BoxCollider>().size;
                var along = alongX ? p.x : p.z;
                var span = alongX ? size.x : size.z;
                guards.Add((along - span * 0.5f, along + span * 0.5f));
            }
            guards.Sort((x, y) => x.Item1.CompareTo(y.Item1));
            var list = new List<(float, float, bool)>();
            var at = -length * 0.5f;
            foreach (var (a, b) in guards)
            {
                if (a > at + 0.01f) list.Add((at, a, false));
                list.Add((a, b, true));
                at = b;
            }
            if (at < length * 0.5f - 0.01f) list.Add((at, length * 0.5f, false));
            return list;
        }

        // Onde a reta (no chão) que sai de from na direção dir cruza uma borda longa nos primeiros reach metros; erro se
        // ali há corrimão.
        private static string Crossing(Deck deck, bool alongX, float half, float length, Vector3 from, Vector3 dir, float reach)
        {
            var p = deck.transform.InverseTransformPoint(from);
            var d = deck.transform.InverseTransformDirection(dir); d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return null;
            d.Normalize();
            for (var side = -1; side <= 1; side += 2)
            {
                var across = alongX ? d.z : d.x;
                if (Mathf.Abs(across) < 1e-3f) continue;
                var t = (side * half - (alongX ? p.z : p.x)) / across;
                if (t < 0f || t > reach) continue;
                var at = (alongX ? p.x : p.z) + t * (alongX ? d.x : d.z);
                if (Mathf.Abs(at) > length * 0.5f) continue;
                foreach (var (a, b, guarded) in Segments(deck, alongX, side, length))
                    if (guarded && at >= a && at <= b) return $"cruza a borda {side} em {at:0.0} m, em cima do corrimão {a:0.0}..{b:0.0}";
            }
            return null;
        }

        private static Deck FindDeck(GameContext game, Vector3 near)
        {
            Deck best = null;
            var bestD = 1.5f;
            foreach (var d in game.LevelRoot.GetComponentsInChildren<Deck>(true))
            {
                var dist = (d.transform.position - near).magnitude;
                if (dist < bestD) { best = d; bestD = dist; }
            }
            return best;
        }
    }
}
