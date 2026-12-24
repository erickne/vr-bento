using System.Collections;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>
    /// Cartão 74: todo tipo de vilão dá para vencer no difícil (3 estrelas, 20% mais rápido), só com bolha, pisão e
    /// barrigada, com a vida cheia padrão. A vida desce a cada golpe que conta e as bolinhas aparecem.
    /// Quem só cai numa janela (chefões, cavaleiro) é enfrentado com paciência, como a criança faria: fica a uns passos,
    /// sai do caminho quando o "!" acende e só ataca quando a seta amarela aparece. Em 9,5 s: a seta acende e o golpe
    /// conta. A janela volta a cada ataque (6 a 8 s): a luta inteira de um chefão passa do teto de 10 s por teste.
    /// </summary>
    public sealed class VillainsBeatablePlayTests
    {
        private const int Hard = 2;
        private const float BudgetS = 9f;
        private const float TryEveryS = 0.2f;
        private const float StompEveryS = 1f;
        private const float BossBudgetS = 9.5f;
        private const float WaitM = 6f;       // longe o bastante para o ataque começar (corrida e salto: de 2,5 m)
        private const float DodgeM = 4f;      // passo para o lado quando o "!" acende
        private const float BehindM = 2f;
        private const float WeakStompS = 0.6f;

        private static readonly string[] Types =
        {
            "hopper", "charger", "spitter", "monkey", "bomber", "crab", "mole", "ghost", "twins", "roller", "snowman",
            "giant", "bigroller", "tower", "diver", "geese", "owl", "bat", "bee", "dragonfly", "gull", "vulture",
            "balloonist", "flyfish", "magma", "penguin", "sandshark", "stormcloud", "spider", "puffer", "mimic",
            "whistler", "medic", "beaver", "sumo", "popper", "tossers", "stack", "blower", "pickpocket", "centipede",
            "octopus", "golem", "cloudwhale"
        };

        private static readonly string[] Windowed =
        {
            "boss", "boss_frog", "boss_bull", "boss_flower", "boss_armadillo", "boss_bird", "boss_eagle", "boss_magma",
            "boss_yeti", "boss_worm", "boss_glow", "boss_storm", "boss_duo", "boss_robot", "boss_slime", "knight"
        };

        private VillainsKit _k;

        [TearDown] public void TearDown() => _k?.Dispose();

        // Tenta de tudo, como uma criança insistente: bolha pelas costas, barrigada perto e pisão na cabeça.
        private IEnumerator Fight(Baddie b, float budget, System.Func<bool> done)
        {
            var tryClock = 0f;
            var stompClock = StompEveryS;
            var last = b.HitsLeft;
            for (var start = Time.time; Time.time - start < budget && b != null && !done();)
            {
                tryClock -= Time.deltaTime;
                stompClock -= Time.deltaTime;
                if (b.HitsLeft > last) Assert.Fail(b.name + ": a vida subiu sem médico");
                last = b.HitsLeft;
                if (stompClock <= 0f)
                {
                    stompClock = StompEveryS;
                    yield return _k.StompOn(b);
                    continue;
                }
                if (tryClock <= 0f)
                {
                    tryClock = TryEveryS;
                    var at = b.transform.position;
                    var back = -MoveMath.Planar(b.transform.forward).normalized;
                    _k.PlayerAt(at.x + back.x * 2.5f, at.z + back.z * 2.5f);
                    if (((IBubbleTarget)b).CanBeBubbled) ((IBubbleTarget)b).OnBubbleHit();
                    if (b != null && b.State != BaddieState.Captured)
                        _k.Game.Events.Publish(new ActionMove { Kind = "pound", Position = new Vector3(at.x, at.y, at.z), Power = 1f });
                }
                yield return null;
            }
        }

        // Paciente: espera o ataque, desvia no aviso e só bate quando a seta mostra a janela (ela é o único sinal).
        private IEnumerator Wait(Baddie b, float budget, System.Func<bool> done)
        {
            var tryClock = 0f;
            var stompClock = WeakStompS;
            var dodged = false;
            for (var start = Time.time; Time.time - start < budget && b != null && !done();)
            {
                tryClock -= Time.deltaTime;
                var at = b.transform.position;
                var me = _k.Player.Body.position;
                var away = MoveMath.Planar(me - at);
                if (b.WeakShown)
                {
                    stompClock -= Time.deltaTime;
                    if (stompClock <= 0f)
                    {
                        stompClock = WeakStompS;
                        yield return _k.StompOn(b);
                        continue;
                    }
                    if (tryClock <= 0f)
                    {
                        tryClock = TryEveryS;
                        var back = -MoveMath.Planar(b.transform.forward).normalized;
                        _k.PlayerAt(at.x + back.x * BehindM, at.z + back.z * BehindM);
                        if (((IBubbleTarget)b).CanBeBubbled) ((IBubbleTarget)b).OnBubbleHit();
                        if (b != null && b.State != BaddieState.Captured)
                            _k.Game.Events.Publish(new ActionMove { Kind = "pound", Position = at, Power = 1f });
                    }
                }
                else if (b.Warning)
                {
                    if (!dodged)
                    {
                        dodged = true;
                        var side = Vector3.Cross(Vector3.up, away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward);
                        _k.PlayerAt(me.x + side.x * DodgeM, me.z + side.z * DodgeM);
                    }
                }
                else
                {
                    dodged = false;
                    if (away.magnitude > WaitM + 4f)
                    {
                        var dir = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                        _k.PlayerAt(at.x + dir.x * WaitM, at.z + dir.z * WaitM);
                    }
                }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Todo_vilao_se_vence_no_dificil([ValueSource(nameof(Types))] string type)
        {
            _k = new VillainsKit(Hard);
            yield return null;
            var b = _k.Spawn<Baddie>(type, Vector3.zero);
            Assert.IsNotNull(b, type);
            var max = b.HitsMax;
            Assert.LessOrEqual(max, 6, type + ": vida demais para uma criança");
            _k.PlayerAt(0f, 4f);
            yield return null;
            var shown = false;
            yield return Fight(b, BudgetS, Beaten);
            bool Beaten()
            {
                if (b != null && b.HealthView.PipsShown) shown = true;
                return b == null || b.State == BaddieState.Captured;
            }
            Assert.IsTrue(b == null || b.State == BaddieState.Captured,
                type + ": não foi vencido em " + BudgetS + " s (vida " + (b != null ? b.HitsLeft : 0) + " de " + max + ")");
            Assert.IsTrue(shown || max == 1, type + ": as bolinhas de vida aparecem no primeiro golpe");
        }

        [UnityTest]
        public IEnumerator Quem_so_cai_na_janela_perde_vida_e_volta_a_atacar_no_dificil([ValueSource(nameof(Windowed))] string type)
        {
            _k = new VillainsKit(Hard);
            yield return null;
            var b = _k.Spawn<Baddie>(type, Vector3.zero);
            Assert.IsNotNull(b, type);
            var max = b.HitsMax;
            _k.PlayerAt(0f, WaitM);
            yield return null;
            var sign = false;
            yield return Wait(b, BossBudgetS, () =>
            {
                if (b == null || b.State == BaddieState.Captured) return true;
                if (b.WeakShown) sign = true;
                return b.HitsLeft < max;
            });
            var lost = b == null || b.State == BaddieState.Captured ? max : max - b.HitsLeft;
            Assert.GreaterOrEqual(lost, 1, type + ": o golpe na janela conta");
            Assert.IsTrue(sign, type + ": a seta amarela mostra a janela");
        }
    }
}
