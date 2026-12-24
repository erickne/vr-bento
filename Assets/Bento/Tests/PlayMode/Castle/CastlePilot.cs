using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Piloto dos testes das construções: leva o corpo de verdade ponto a ponto pelo caminho de exemplo.</summary>
    public static class CastlePilot
    {
        private const float ReachM = 0.4f;      // perto assim do ponto, passa ao próximo

        /// <summary>Anda pelos pontos correndo; para quando acaba ou o tempo de jogo passa de seconds.</summary>
        public static IEnumerator Walk(PlayerMotor motor, FakeCamera cam, ScriptedInput input, IList<Vector3> route, float seconds, bool run = true)
        {
            var end = Time.time + seconds;
            var i = 0;
            while (i < route.Count && Time.time < end)
            {
                var to = route[i];
                var flat = to - motor.Body.position;
                flat.y = 0f;
                if (flat.magnitude < ReachM) { i++; continue; }
                cam.PlanarForward = flat.normalized;
                input.Held.Move = new Vector2(0f, 1f);
                input.Held.Run = run;
                yield return null;
            }
            input.Held.Move = Vector2.zero;
            input.Held.Run = false;
            for (var k = 0; k < 10; k++) yield return null;
        }
    }
}
