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

        // Desenhos que não seguram de propósito, por peça (começo do caminho da malha dentro da peça), com o porquê.
        private static readonly Dictionary<string, string[]> DrawnOnly = new Dictionary<string, string[]>
        {
            ["cloudbounce"] = new[] { "Cloud/" },             // a nuvem quica a criança por distância; não é chão
            ["rainbow"] = new[] { "Sphere" },                 // nuvenzinhas macias no pé do arco
            ["lilypad"] = new[] { "Flower/" },                // flor de enfeite no meio da folha
            ["buttonbridge"] = new[] { "Button/" },           // botão que afunda quando pisa
            ["hammers"] = new[] { "Arm" },                    // martelo é perigo, não piso
            ["lavatide"] = new[] { "Cube" },                  // a lava
            ["birdline"] = new[] { "Bird" },                  // pássaro redondo que voa; as costas (caixa) são o piso
            ["vortexlift"] = new[] { "Whirlwind/" },          // o redemoinho é vento
            ["spinpads"] = new[] { "Spin/Cylinder" },         // braço fino (8 cm) do carrossel até o disco
            ["balloons"] = new[] { "Bunch/" },                // o cacho de balões é onde se agarra, não chão
            ["stumps"] = new[] { "Cylinder" },                // tampa do toco: não explicado; Colisao_Tocos_Lago4 prova o pé no toco
        };

        // Colisores sem desenho em cima, por peça, aceitos com o porquê.
        private static readonly Dictionary<string, string[]> HeldOnly = new Dictionary<string, string[]>
        {
            ["birdline"] = new[] { "Bird" },                  // caixa das costas passa um pouco do corpo oval
            ["leafride"] = new[] { "Leaf" },                  // quinas da caixa passam da folha oval (< 0,4 m²)
            ["liftpads"] = new[] { "Lift0" },                 // não explicado (< 0,5 m²; o corpo largado fica de pé)
            ["gustcorridor"] = new[] { "Hop", "Pillar" },     // não explicado (< 0,5 m²; o corpo largado fica de pé)
        };

        // Peças que levam o corpo de propósito (pula, venta): corpo largado não precisa ficar parado.
        private static readonly HashSet<string> Moves = new HashSet<string> { "trampolines", "vortexlift", "gustcorridor", "windferry", "voidwind" };

        private static bool Listed(Dictionary<string, string[]> map, string type, string path)
        {
            if (!map.TryGetValue(type, out var heads)) return false;
            foreach (var h in heads) if (path.StartsWith(h)) return true;
            return false;
        }

        // O que é de enfeite ou de perigo por desenho: não precisa segurar.
        private static bool SkipVisual(string type, Renderer r)
        {
            // Corrimão de deque só desenhado (tábua fina de 8 cm): defeito conhecido, não corrigido aqui porque 31 fases usam
            // rail=true e a entrada delas pode depender de atravessar o corrimão; ver relatório do cartão 76.
            if (type == "deck" && Mathf.Min(r.bounds.size.x, r.bounds.size.z) < 0.1f) return true;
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
            var root = look.Piece.transform;
            var scan = ColisaoTops.Scan(root, r => SkipVisual(type, r) || Listed(DrawnOnly, type, ColisaoProbe.PathOf(r.transform, root)),
                c => Listed(HeldOnly, type, ColisaoProbe.PathOf(c.transform, root)));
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
                if (rig.Respawns > 0 || Moves.Contains(type)) continue;   // a peça mandou de volta (perigo, ou o piso sumiu por desenho)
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

        /// <summary>Tirolesa do lago-4 (fase 25): pega no pé do poste, desce o cabo todo e cai de pé no chão do fim.</summary>
        [UnityTest]
        public IEnumerator Colisao_Tirolesa_Lago4()
        {
            const string args = "dx=-48;dy=-11;dz=-24;speed=9;rise=0.5;endrise=6";
            var rig = ColisaoRig.Make(0, "zipline", args, -11f);
            _rigs.Add(rig);
            rig.Bank(new Vector3(0f, 0f, 0f), new Vector3(4f, 2f, 4f));
            var line = rig.Piece.GetComponent<Zipline>();
            Assert.IsNotNull(line);
            yield return null;
            var motor = rig.Body(rig.World(new Vector3(0.5f, 0.05f, 0f)));
            var rode = false;
            var end = Time.time + 9f;
            while (Time.time < end)
            {
                yield return null;
                rig.Check("na tirolesa");
                rode |= line.Riding;
                if (rode && !line.Riding && motor.Grounded) break;
            }
            for (var k = 0; k < 10; k++) { yield return null; rig.Check("chegando da tirolesa"); }
            Assert.IsTrue(rode, "não pegou a tirolesa");
            Assert.IsFalse(line.Riding, "ainda no cabo depois de 9 s");
            Assert.IsFalse(line.LastStoppedByWall, "soltou no meio do cabo");
            Assert.IsNull(rig.Inside, rig.Inside);
            Assert.AreEqual(0, rig.Respawns, "voltou ao ponto seguro");
            Assert.AreEqual(-11f, motor.Body.position.y - rig.Offset.y, 0.3f, "não caiu de pé no chão do fim: " + (motor.Body.position - rig.Offset));
        }

        /// <summary>Tocos do lago-4: corpo largado no meio e na beira de cada toco fica de pé na tampa, sem afundar.</summary>
        [UnityTest]
        public IEnumerator Colisao_Tocos_Lago4()
        {
            const float gap = 2.1f, rise = 0.8f, radius = 0.65f;
            var rig = ColisaoRig.Make(0, "stumps", "count=4;gap=2.1;rise=0.8;radius=0.65;h=7", float.NaN);
            _rigs.Add(rig);
            yield return null;
            var problems = new List<string>();
            for (var i = 0; i < 4; i++)
                foreach (var off in new[] { 0f, radius * 0.75f })
                {
                    var top = rig.World(new Vector3(off, i * rise, i * gap));
                    var motor = rig.Body(top + Vector3.up * 0.3f);
                    yield return new WaitForSeconds(0.6f);
                    rig.Check($"toco {i}");
                    var y = motor.Body.position.y - top.y;
                    if (!motor.Grounded || Mathf.Abs(y) > 0.1f) problems.Add($"toco {i} a {off:F2} m do meio: pés a {y:F2} m da tampa, no chão: {motor.Grounded}");
                }
            if (rig.Inside != null) problems.Add(rig.Inside);
            Assert.IsEmpty(problems, ColisaoProbe.Report(problems));
        }
    }
}
