using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Travessias com o corpo de verdade (cartão 76): pontes, plataformas, pisos que caem, desafios e elementos.
    /// Piso: o que parece pisável segura na mesma altura, o que é vão desenhado é vão, e corpos largados em cima ficam de pé
    /// sem afundar. Corrida: o corpo corre de uma ponta à outra ziguezagueando e pulando, levado e empurrado pela peça,
    /// e nunca acaba dentro de um colisor.
    /// </summary>
    public class ColisaoTravessiasTests
    {
        private const int Drops = 6;               // corpos largados por peça
        private const float DropS = 0.6f;          // s de pé depois de largado
        private const float RunS = 7f;             // s correndo pela travessia
        private const float WeaveS = 0.6f;         // s de cada lado no ziguezague
        private const float HopS = 1.1f;           // s entre pulos
        private const float SignalAtS = 0.3f;      // s até mandar o sinal de quem espera um (ponte que aparece)

        /// <summary>Peças de travessia (fora as de ChallengeReach, que entram sozinhas).</summary>
        public static readonly string[] Crossings =
        {
            "bridge", "ropebridge", "gapbridge", "droptiles", "platform", "drift", "crumble", "lilypad", "cloudbounce",
            "stumps", "deck", "lantern", "torch", "lift",
        };

        /// <summary>Desafios com começo e fim declarados em ChallengeReach.</summary>
        public static readonly string[] Challenges =
        {
            "swaybridge", "plankrun", "spinbridge", "buttonbridge", "icebridge", "crankbridge", "rainbow", "logroll",
            "pillars", "blinkpads", "spinpads", "liftpads", "conveyor", "trampolines", "pendulums", "hammers", "sawrun",
            "songblocks", "autostairs", "lavariver", "lavatide", "lavafall", "lavahop", "hotfloor", "chasm", "narrowpath",
            "ghostbridge", "chainlift", "cablecar", "birdline", "flock", "balloons", "soapbubbles", "leafride", "airship",
            "floatrocks", "voidwind", "gustcorridor", "windferry", "vortexlift",
        };

        private static string[] All()
        {
            var list = new List<string>(Crossings);
            list.AddRange(Challenges);
            return list.ToArray();
        }

        private readonly List<ColisaoRig> _rigs = new List<ColisaoRig>();

        [TearDown]
        public void TearDown() => ColisaoRig.DisposeAll(_rigs);

        private static IEnumerable<TestCaseData> FloorCases() => ColisaoSweepTests.CasesNamed("Colisao_Piso_", All());
        private static IEnumerable<TestCaseData> RunCases()
        {
            var list = new List<string>(Challenges) { "bridge", "ropebridge", "gapbridge", "droptiles" };
            return ColisaoSweepTests.CasesNamed("Colisao_Travessia_", list.ToArray());
        }

        // O que é de enfeite ou de perigo por desenho: não precisa segurar.
        private static bool SkipVisual(Renderer r)
        {
            if (r.GetComponentInParent<CapsuleCollider>() != null) return true;   // modelo com cápsula própria
            for (var t = r.transform; t != null; t = t.parent)
                if (t.GetComponent<Collectible>() != null) return true;
            return false;
        }

        // Sinal que a peça espera, se houver (ponte que aparece, ponte da manivela).
        private static void SendSignal(ColisaoRig rig, string args)
        {
            var signal = new Params(args).GetString("signal", "");
            if (signal != "") rig.Game.Events.Publish(new Signal { Name = signal });
        }

        [UnityTest, TestCaseSource(nameof(FloorCases))]
        public IEnumerator Piso(string type, string args)
        {
            var look = ColisaoRig.Make(0, type, args, float.NaN);
            _rigs.Add(look);
            var drops = new List<ColisaoRig>();
            for (var i = 1; i <= Drops; i++) { var r = ColisaoRig.Make(i, type, args, float.NaN); drops.Add(r); _rigs.Add(r); }
            var problems = new List<string>();
            yield return new WaitForSeconds(SignalAtS);
            foreach (var r in _rigs) SendSignal(r, args);
            yield return new WaitForSeconds(2.5f);   // a ponte termina de aparecer
            var scan = ColisaoTops.Scan(look.Piece.transform, SkipVisual);
            problems.AddRange(scan.Problems("parado"));
            // Larga corpos em pontos bons espalhados, cada um na sua cópia (no mesmo momento da peça).
            var spots = scan.Good;
            var placed = new List<(ColisaoRig rig, Vector3 at)>();
            if (spots.Count > 0)
                for (var k = 0; k < drops.Count && k < spots.Count; k++)
                {
                    var spot = spots[(int)((k + 0.5f) * spots.Count / Mathf.Min(drops.Count, spots.Count))];
                    var at = spot.Point - look.Offset + drops[k].Offset;
                    drops[k].Body(at + Vector3.up * 0.3f);
                    placed.Add((drops[k], at));
                }
            var end = Time.time + DropS;
            while (Time.time < end)
            {
                yield return null;
                foreach (var p in placed) p.rig.Check("largado");
            }
            foreach (var (rig, at) in placed)
            {
                var where = $"largado em {at - rig.Offset:F2}";
                if (rig.Inside != null) { problems.Add($"{where}: {rig.Inside}"); continue; }
                if (rig.Respawns > 0) continue;   // a peça mandou de volta (perigo, ou o piso sumiu por desenho)
                var now = rig.Motor.Body.position;
                if (!rig.StandsOnPiece()) problems.Add($"{where}: caiu, está em {now - rig.Offset:F2}");
            }
            Assert.IsEmpty(problems, $"{type}({args}):" + ColisaoProbe.Report(problems, 20));
        }

        // Começo e fim locais da travessia.
        private static bool Ends(string type, string args, out Vector3 from, out Vector3 to)
        {
            var a = new Params(args);
            if (ChallengeReach.Link(type, a, out from, out to, out _)) return true;
            from = Vector3.back;
            switch (type)
            {
                case "bridge": to = Vector3.forward * (a.GetFloat("length", 4f) + 1f); return true;
                case "ropebridge": to = Vector3.forward * (a.GetFloat("length", 8f) + 1f); return true;
                case "gapbridge": to = Vector3.forward * (a.GetFloat("length", 10f) + 1f); return true;
                case "droptiles": to = Vector3.forward * (Mathf.Clamp(a.GetInt("n", 6), 1, 20) * Mathf.Clamp(a.GetFloat("w", 2f), 0.8f, 4f) + 1f); return true;
            }
            to = Vector3.zero;
            return false;
        }

        [UnityTest, TestCaseSource(nameof(RunCases))]
        public IEnumerator Corrida(string type, string args)
        {
            Assert.IsTrue(Ends(type, args, out var from, out var to), "sem começo e fim");
            // Três corpos: um pela linha do meio, dois puxando cada um para um lado.
            var sides = new[] { 0f, 1f, -1f };
            var runs = new List<ColisaoRig>();
            for (var i = 0; i < sides.Length; i++)
            {
                var rig = ColisaoRig.Make(i, type, args, float.NaN);
                _rigs.Add(rig);
                runs.Add(rig);
                rig.Bank(new Vector3(from.x, from.y, from.z - 1.25f), new Vector3(6f, 2f, 3.5f));
                var flat = new Vector2(to.x - from.x, to.z - from.z);
                if (flat.magnitude > 1f)
                {
                    var dir = new Vector3(flat.x, 0f, flat.y).normalized;
                    var land = to + dir * 1.75f;
                    rig.Bank(land, new Vector3(6f, 2f, 3.5f));
                }
            }
            yield return new WaitForSeconds(SignalAtS);
            foreach (var r in runs) { SendSignal(r, args); r.Body(r.World(from) + Vector3.up * 0.05f); }
            yield return new WaitForSeconds(0.5f);
            var end = Time.time + RunS;
            var arrived = new bool[runs.Count];
            while (Time.time < end)
            {
                var t = Time.time;
                for (var i = 0; i < runs.Count; i++)
                {
                    var r = runs[i];
                    var side = sides[i] != 0f ? sides[i] : (Mathf.Repeat(t, 2f * WeaveS) < WeaveS ? 0.8f : -0.8f);
                    arrived[i] |= r.Steer(r.World(to), true, side);
                    r.Input.Held.JumpPressed = r.Motor.Grounded && Mathf.Repeat(t + i * 0.3f, HopS) < 0.05f;
                    r.Input.Held.JumpHeld = r.Input.Held.JumpPressed;
                }
                yield return null;
                foreach (var r in runs) r.Check("correndo");
            }
            var problems = new List<string>();
            for (var i = 0; i < runs.Count; i++)
                if (runs[i].Inside != null) problems.Add($"corpo {i} (lado {sides[i]}): {runs[i].Inside}");
            Assert.IsEmpty(problems, $"{type}({args}):" + ColisaoProbe.Report(problems));
        }
    }
}
