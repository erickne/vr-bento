using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>A ferramenta da mão: lança bolhas que capturam bichos e guarda a fila de quem foi capturado.</summary>
    public sealed class BubblerTool : MonoBehaviour
    {
        private const float CooldownS = 0.3f;
        // Tempo em que um toque dado cedo demais ainda vale.
        private const float QueueS = 0.4f;
        private const int MaxCarried = 3;
        private const float AssistRangeM = 14f;
        private const float AssistConeThirdPersonDeg = 30f;
        private const float AssistConeFirstPersonDeg = 12f;
        private const float TapAssistRadiusM = 1.5f;   // toque perto de um bicho vale como mirar nele

        private GameContext _game;
        private float _cooldown;
        private readonly List<Creature> _carried = new List<Creature>();
        private float _queuedFor;
        private readonly List<BubbleProjectile> _flying = new List<BubbleProjectile>();

        /// <summary>Liga a ferramenta à partida. O App chama quando a partida começa.</summary>
        public static BubblerTool Attach(GameContext game, Transform parent)
        {
            var go = new GameObject("BubblerTool");
            go.transform.SetParent(parent, false);
            var tool = go.AddComponent<BubblerTool>();
            tool._game = game;
            return tool;
        }

        /// <summary>Quantos bichos estão na bolha, esperando entrega.</summary>
        public int Carrying { get { Prune(); return _carried.Count; } }
        public IReadOnlyList<Creature> Carried { get { Prune(); return _carried; } }

        /// <summary>Quanto falta da recarga: 1 logo depois de disparar, 0 pronta.</summary>
        public float RechargeLeft => Mathf.Clamp01(_cooldown / CooldownS);

        private void Update()
        {
            var wasRecharging = _cooldown > 0f;
            _cooldown -= Time.deltaTime;
            // Conta a recarga para o botão e o HUD: a cada quadro enquanto dura, e um 0 quando acaba.
            var inHand = _game.Items.IsActive(ItemBelt.Bubbler);
            if (wasRecharging && inHand) _game.Events.Publish(new ToolRecharge { Tool = "bubbler", Left = RechargeLeft });
            Prune();
            // Com outro item do cinto na mão, o botão de usar é dele.
            if (!inHand) { _queuedFor = 0f; return; }
            if (_game.Input == null) return;
            // Toque dado durante a recarga não se perde: fica guardado um instante e sai quando a recarga acaba.
            if (_game.Input.Frame.UsePressed) _queuedFor = QueueS;
            else _queuedFor -= Time.deltaTime;
            if (_queuedFor <= 0f) return;
            if (_cooldown > 0f || _game.Player == null || _game.Camera == null || _game.Player.Frozen) return;
            _queuedFor = 0f;
            Fire();
        }

        private void OnDestroy()
        {
            foreach (var bubble in _flying)
                if (bubble != null) Destroy(bubble.gameObject);
        }

        private void Fire()
        {
            _cooldown = CooldownS;
            _game.Events.Publish(new ToolRecharge { Tool = "bubbler", Left = 1f });
            var camera = _game.Camera;
            var frame = _game.Input.Frame;
            var origin = camera.AimOrigin;
            var canCatch = _carried.Count < MaxCarried;

            Vector3 direction;
            Creature target = null;
            if (frame.HasAimPoint)
            {
                direction = frame.AimPoint - origin;
                if (canCatch) target = Nearest(frame.AimPoint, TapAssistRadiusM);
                if (target != null) direction = target.Center - origin;
            }
            else
            {
                direction = camera.AimDirection;
                if (canCatch) target = AssistTarget(origin, direction, camera.FirstPerson);
                if (target != null) direction = target.Center - origin;
            }
            if (direction.sqrMagnitude < 0.0001f) direction = camera.AimDirection;
            direction.Normalize();

            _game.Events.Publish(new ToolUsed { Tool = "bubbler", Origin = origin, Direction = direction });
            _game.Audio.Play(Cue.BubbleShot, origin);
            _flying.RemoveAll(b => b == null);
            _flying.Add(BubbleProjectile.Launch(_game, this, origin, direction, target));
        }

        /// <summary>Bicho livre mais perto do ponto, dentro do raio. Null se não há.</summary>
        private Creature Nearest(Vector3 point, float radius)
        {
            var index = CreatureIndex.For(_game);
            if (index == null) return null;
            Creature best = null;
            var bestSqr = radius * radius;
            foreach (var creature in index.All)
            {
                if (creature == null || creature.State != CreatureState.Free) continue;
                var sqr = (creature.Center - point).sqrMagnitude;
                if (sqr <= bestSqr) { bestSqr = sqr; best = creature; }
            }
            return best;
        }

        /// <summary>Ajuda de mira: o bicho livre mais perto que cabe no cone em volta da mira.</summary>
        private Creature AssistTarget(Vector3 origin, Vector3 aim, bool firstPerson)
        {
            var index = CreatureIndex.For(_game);
            if (index == null) return null;
            var cone = firstPerson ? AssistConeFirstPersonDeg : AssistConeThirdPersonDeg;
            Creature best = null;
            var bestSqr = AssistRangeM * AssistRangeM;
            foreach (var creature in index.All)
            {
                if (creature == null || creature.State != CreatureState.Free) continue;
                var to = creature.Center - origin;
                var sqr = to.sqrMagnitude;
                if (sqr > bestSqr || Vector3.Angle(aim, to) > cone) continue;
                bestSqr = sqr;
                best = creature;
            }
            return best;
        }

        /// <summary>Bicho livre a menos de radius do trecho from-to (e só se ainda cabe na fila).</summary>
        public Creature FindCatchable(Vector3 from, Vector3 to, float radius)
        {
            if (_carried.Count >= MaxCarried) return null;
            var index = CreatureIndex.For(_game);
            if (index == null) return null;
            var segment = to - from;
            var length = segment.sqrMagnitude;
            Creature best = null;
            var bestSqr = radius * radius;
            foreach (var creature in index.All)
            {
                if (creature == null || creature.State != CreatureState.Free) continue;
                var t = length > 0.0001f ? Mathf.Clamp01(Vector3.Dot(creature.Center - from, segment) / length) : 0f;
                var sqr = (creature.Center - (from + segment * t)).sqrMagnitude;
                if (sqr <= bestSqr) { bestSqr = sqr; best = creature; }
            }
            return best;
        }

        /// <summary>Põe o bicho na bolha e na fila. Falso se a fila está cheia.</summary>
        public bool Capture(Creature creature)
        {
            Prune();
            if (_carried.Count >= MaxCarried || creature.State != CreatureState.Free) return false;
            creature.Bubble(_game.Player.Body);
            _carried.Add(creature);
            Prune();
            _game.Audio.Play(Cue.BubbleCatch, creature.transform.position);
            return true;
        }

        /// <summary>Tira da fila quem já foi entregue ou escapou, e refaz as posições.</summary>
        private void Prune()
        {
            _carried.RemoveAll(c => c == null || c.State != CreatureState.Bubbled);
            for (var i = 0; i < _carried.Count; i++) _carried[i].QueueSlot = i;
        }
    }
}
