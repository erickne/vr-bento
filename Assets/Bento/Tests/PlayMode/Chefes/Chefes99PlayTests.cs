using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 99: cada arena nova, montada pelo carregador de verdade. A bandeira do portão guarda a volta; entrando, o
    /// portão fecha, o chefão nasce em pé no anel e a volta passa para dentro; saindo, tudo recomeça e o portão abre.
    /// O chefão cai pelo caminho de verdade (bolha só na janela, como a criança, desviando no "!"), a arena abre e o
    /// passo "chefe" da missão termina. Para caber em 10 s a vitória usa hp=1 (a luta inteira com 6 pontos leva mais;
    /// as janelas repetidas já são conferidas em VillainsBeatablePlayTests).
    /// </summary>
    public class Chefes99PlayTests
    {
        private const float FeetSlackM = 0.6f;     // pés do chefão até tanto do chão da arena
        private const float FlagNearGateM = 14f;
        private const float WaitM = 6f;            // longe o bastante para o ataque começar
        private const float DodgeM = 4f;           // passo para o lado no "!"
        private const float InsideM = 1.5f;        // a criança fica tanto para dentro do muro
        private const float HitBudgetS = 7.5f;
        private const float SafeAwayM = 4f;        // a criança fica tanto longe do ponto seguro do portão
        private const float WinBudgetS = 2f;
        private const int Hard = 2;                // difícil: os chefões atacam mais depressa (a janela vem antes)

        /// <summary>As arenas do cartão 99.</summary>
        public static readonly string[] Placed =
        {
            "nave-do-bipe/pantano-1", "nave-do-bipe/pantano-2", "nave-do-bipe/pantano-3", "nave-do-bipe/deserto-3",
            "nave-do-bipe/montanha-2", "nave-do-bipe/nuvens-2", "nave-do-bipe/nuvens-3", "nave-do-bipe/lago-6", "espaco/marte-2"
        };

        /// <summary>Um caso por arena (UnityTest pede Returns(null)).</summary>
        public static IEnumerable<TestCaseData> Cases() => Placed.Select(e => new TestCaseData(e).Returns(null));

        private sealed class Scene
        {
            public GameContext Game;
            public FakePlayer Player;
            public LevelDef Def;
            public LevelInstance Level;
            public GameObject Scratch;
            public Arena Arena;
            public Vector3 Flag;

            public void Dispose()
            {
                if (Level != null) LevelBuilder.Unload(Game, Level);
                Object.Destroy(Scratch);
                Object.Destroy(Player.Body.gameObject);
            }
        }

        private static IEnumerator Open(string entry, bool oneHit, Scene s)
        {
            var slash = entry.IndexOf('/');
            s.Def = LevelLoader.Load(entry.Substring(0, slash), entry.Substring(slash + 1));
            Assert.IsNotNull(s.Def, entry);
            var spec = s.Def.entities.Single(e => e.type == "arena");
            if (oneHit) spec.args += ";hp=1";
            s.Game = TestKit.Game(out s.Player, out _);
            s.Game.Inventory.Add(Difficulty.SaveKind, Hard);
            MechanicPacks.RegisterAll(s.Game.Mechanics, typeof(BasicMechanics).Assembly);
            s.Scratch = s.Game.LevelRoot.gameObject;
            s.Player.Teleport(Far, 0f);
            s.Level = LevelBuilder.Build(s.Game, s.Def, null);
            yield return null;
            yield return null;
            s.Arena = s.Level.Root.GetComponentsInChildren<Arena>().Single();
            var gate = Gate(s.Arena);
            var flags = s.Level.Root.GetComponentsInChildren<Checkpoint>().Select(c => c.transform.position)
                .Where(p => Planar(p - gate) <= FlagNearGateM && Planar(p - s.Arena.transform.position) > s.Arena.Radius).ToList();
            Assert.IsNotEmpty(flags, entry + ": bandeira perto do portão");
            s.Flag = flags.OrderBy(p => Planar(p - gate)).First();
        }

        [UnityTest, TestCaseSource(nameof(Cases))]
        public IEnumerator Chefes99_portao_chefao_no_chao_e_volta(string entry)
        {
            LogAssert.ignoreFailingMessages = true;
            var s = new Scene();
            try
            {
                yield return Open(entry, false, s);
                var arena = s.Arena;
                var t = arena.transform;
                Assert.AreEqual(ArenaState.Waiting, arena.State);
                Assert.IsFalse(arena.GateClosed, "portão aberto antes da luta");

                // A bandeira do portão guarda a volta.
                s.Player.Teleport(s.Flag, 0f);
                yield return null;
                yield return null;
                Assert.Less(Planar(s.Player.RespawnPoint - s.Flag), 1.5f, "a bandeira do portão guarda a volta");
                var flagPoint = s.Player.RespawnPoint;

                // Entrando: portão fecha, chefão em pé no chão do anel, volta para dentro.
                s.Player.Teleport(t.position + t.forward * (arena.Radius - 3f), Yaw(-t.forward));
                yield return null;
                yield return null;
                Assert.AreEqual(ArenaState.Fighting, arena.State);
                Assert.IsTrue(arena.GateClosed, "portão fecha");
                var boss = arena.Boss != null ? arena.Boss.GetComponent<Boss>() : null;
                Assert.IsNotNull(boss, "chefão nasceu");
                Assert.AreEqual(BossName(s.Def), Registered(boss), "o chefão desta fase");
                Assert.AreEqual(t.position.y, boss.StartPoint.y, FeetSlackM, "chefão no chão da arena");
                Assert.Less(Planar(boss.StartPoint - t.position), arena.Radius - 1f, "chefão dentro do anel");
                Assert.Less(Vector3.Distance(s.Player.RespawnPoint, arena.SafePoint), 0.01f, "volta para dentro do anel");

                // Caiu na luta: volta ao ponto seguro, e a luta continua.
                s.Player.Respawn();
                yield return null;
                Assert.Less(Vector3.Distance(s.Player.Body.position, arena.SafePoint), 0.01f);
                Assert.AreEqual(ArenaState.Fighting, arena.State);

                // Saiu do anel: recomeça, volta para a bandeira do portão e o portão abre.
                s.Player.Teleport(t.position + t.forward * (arena.Radius + 4f), Yaw(-t.forward));
                yield return null;
                yield return null;
                Assert.AreEqual(ArenaState.Waiting, arena.State);
                Assert.IsTrue(arena.Boss == null, "chefão some");
                Assert.Less(Vector3.Distance(s.Player.RespawnPoint, flagPoint), 0.01f, "volta para a bandeira do portão");
                yield return new WaitForSeconds(Arena.GateRiseS + 0.2f);
                Assert.IsFalse(arena.GateClosed, "portão abre");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                s.Dispose();
            }
        }

        [UnityTest, TestCaseSource(nameof(Cases))]
        public IEnumerator Chefes99_chefao_cai_e_o_passo_da_missao_acaba(string entry)
        {
            LogAssert.ignoreFailingMessages = true;
            var s = new Scene();
            MissionRunner runner = null;
            try
            {
                yield return Open(entry, true, s);
                runner = new MissionRunner(s.Game, s.Def.id, s.Def.missions);
                runner.Restore("chefe", 0);
                runner.Start();
                Assert.AreEqual("chefe", runner.CurrentMission);
                Assert.IsTrue(s.Arena.Answers("signal:boss"), "a seta acha a arena");

                var arena = s.Arena;
                var t = arena.transform;
                s.Player.Teleport(t.position + t.forward * (arena.Radius - 3f), Yaw(-t.forward));
                yield return null;
                yield return null;
                var boss = arena.Boss.GetComponent<Boss>();
                var max = boss.HitsMax;
                yield return Patient(s, boss, HitBudgetS);
                Assert.IsTrue(boss == null || boss.State == BaddieState.Captured || boss.HitsLeft < max, entry + ": nenhum golpe contou");
                for (var clock = 0f; clock < WinBudgetS && arena.State != ArenaState.Won; clock += Time.deltaTime) yield return null;
                Assert.AreEqual(ArenaState.Won, arena.State, "arena vencida");
                Assert.AreNotEqual("chefe", runner.CurrentMission, "o passo do chefão acabou");
                Assert.AreEqual("nave", runner.CurrentMission, "depois vem a nave");
                Assert.IsFalse(arena.Answers("signal:boss"));
            }
            finally
            {
                runner?.Dispose();
                LogAssert.ignoreFailingMessages = false;
                s.Dispose();
            }
        }

        // Como a criança paciente: fica a uns passos, desvia quando o "!" acende e só bate quando a janela abre.
        // Fica sempre dentro do anel (sair recomeçaria a luta).
        private static IEnumerator Patient(Scene s, Boss b, float budget)
        {
            var center = s.Arena.transform.position;
            var keep = s.Arena.Radius - InsideM;
            var dodged = false;
            void Put(Vector3 at)
            {
                var off = at - center;
                off.y = 0f;
                if (off.magnitude > keep) off = off.normalized * keep;
                // Longe do ponto seguro do portão (zona segura: o chefão não ataca lá): vai para o outro lado.
                var safe = s.Arena.SafePoint - center;
                safe.y = 0f;
                if ((off - safe).magnitude < SafeAwayM) off = -off;
                s.Player.Teleport(new Vector3(center.x + off.x, center.y, center.z + off.z), 0f);
            }
            // Para o meio do anel: perto do portão é zona segura e o chefão não ataca quem está nela.
            Put(center);
            // Parada como nos testes dos chefões (VillainsWave2BossPlayTests): ser pega não tira do lugar a cada bote.
            s.Player.Frozen = true;
            for (var clock = 0f; clock < budget; clock += Time.deltaTime)
            {
                if (b == null || b.State == BaddieState.Captured) yield break;
                var at = b.transform.position;
                var away = s.Player.Body.position - at;
                away.y = 0f;
                if (b.Weak && ((IBubbleTarget)b).CanBeBubbled)
                {
                    ((IBubbleTarget)b).OnBubbleHit();
                    if (b == null || b.State == BaddieState.Captured) yield break;
                }
                else if (b.Warning)
                {
                    if (!dodged)
                    {
                        dodged = true;
                        var side = Vector3.Cross(Vector3.up, away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward);
                        Put(s.Player.Body.position + side * DodgeM);
                    }
                }
                else
                {
                    dodged = false;
                    // Longe demais, ou de volta no ponto seguro depois de ser pega: chega a uns passos do chefão.
                    var safe = Planar(s.Player.Body.position - s.Arena.SafePoint) < SafeAwayM;
                    if (away.magnitude > WaitM + 3f || safe) Put(at + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * WaitM);
                }
                yield return null;
            }
        }

        private static string BossName(LevelDef def) => new Params(def.entities.Single(e => e.type == "arena").args).GetString("boss", "boss");

        private static readonly Dictionary<string, System.Type> Classes = new Dictionary<string, System.Type>
        {
            { "boss_slime", typeof(SlimeKing) }, { "boss_flower", typeof(FlowerQueen) }, { "boss_frog", typeof(FrogKing) },
            { "boss_worm", typeof(WormQueen) }, { "boss_robot", typeof(RobotKing) }, { "boss_eagle", typeof(EagleKing) },
            { "boss_storm", typeof(StormKing) }, { "boss_duo", typeof(DuoKings) }, { "boss_armadillo", typeof(ArmadilloKing) }
        };

        private static string Registered(Boss b) => Classes.FirstOrDefault(kv => kv.Value == b.GetType()).Key ?? b.GetType().Name;

        private static Vector3 Gate(Arena a) => a.transform.position + a.transform.forward * a.Radius;

        private static readonly Vector3 Far = new Vector3(5000f, 0f, 5000f);

        private static float Planar(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private static float Yaw(Vector3 dir)
        {
            dir.y = 0f;
            return dir.sqrMagnitude < 0.0001f ? 0f : Quaternion.LookRotation(dir).eulerAngles.y;
        }
    }
}
