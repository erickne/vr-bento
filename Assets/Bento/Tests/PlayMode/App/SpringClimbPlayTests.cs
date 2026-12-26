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
    /// Anda de verdade, só andando (sem correr nem pular), em cima de cada mola de cada mundo
    /// e confere que a criança chega ao andar de cima. É o ponto em que um mundo poderia travar.
    /// </summary>
    public class SpringClimbPlayTests
    {
        private const string Story = "nave-do-bipe";
        private const float TrySeconds = 3.5f;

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
                    return new InputFrame { Move = new Vector2(Vector3.Dot(WorldDirection, right), Vector3.Dot(WorldDirection, forward)) };
                }
            }
        }

        private static IEnumerable<string> Levels() => LevelLoader.Levels(Story);

        [UnityTest]
        public IEnumerator EveryNeededSpringLiftsAWalkingChild([ValueSource(nameof(Levels))] string levelId)
        {
            var app = GameApp.Create(new MemorySaveStore());
            yield return null;
            app.Play(0, ViewMode.Screen);
            app.Enter(levelId);
            app.Story.Advance(999f); app.Opening.Advance(999f); // a abertura só passa na primeira vez; aqui não interessa
            yield return new WaitForSeconds(0.5f);
            var game = app.Game;
            var def = LevelLoader.Load(Story, levelId);
            var input = new Scripted { Game = game };
            game.Input = input;
            var failures = new List<string>();
            var tried = 0;

            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.things[r].Length; c++)
            {
                var key = def.things[r][c];
                var legend = System.Array.Find(def.legend, l => l.key.Length == 1 && l.key[0] == key);
                if (legend == null || legend.type != "spring") continue;

                // O andar de cima colado na mola: é para lá que ela existe.
                var here = def.HeightAt(r, c);
                int bestR = -1, bestC = -1, best = here + 1;
                foreach (var (dr, dc) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                {
                    var h = def.HeightAt(r + dr, c + dc);
                    if (h == 9 || h <= best) continue;
                    best = h; bestR = r + dr; bestC = c + dc;
                }
                if (bestR < 0) continue;
                tried++;

                var from = def.CellCenter(r, c);
                var to = def.CellCenter(bestR, bestC);
                var dir = to - from; dir.y = 0f; dir.Normalize();
                // Começa um passo antes da mola, se houver chão ali; senão, em cima dela.
                var backH = def.HeightAt(r - (bestR - r), c - (bestC - c));
                var start = backH == here ? from - dir * 1.2f : from;
                game.Player.Teleport(start + Vector3.up * 0.1f, 0f);
                game.Player.Frozen = false;
                input.WorldDirection = dir;

                var arrived = false;
                for (var t = 0f; t < TrySeconds && !arrived; t += Time.deltaTime)
                {
                    yield return null;
                    arrived = game.Player.Grounded && game.Player.Body.position.y > to.y - 0.2f;
                }
                input.WorldDirection = Vector3.zero;
                if (!arrived)
                    failures.Add($"mola em ({r},{c}) não levou do andar {here} ao {best}: parou em y={game.Player.Body.position.y:0.0}");
            }

            Object.Destroy(app.gameObject);
            yield return null;
            Debug.Log($"SPRINGS {levelId}: {tried} molas testadas, {failures.Count} falhas");
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
