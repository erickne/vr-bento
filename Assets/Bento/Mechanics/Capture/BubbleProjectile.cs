using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>A bolha lançada pelo BubblerTool: voa reto (ou atrás do alvo) e envolve o primeiro bicho livre.</summary>
    public sealed class BubbleProjectile : MonoBehaviour
    {
        private const float SpeedMps = 14f;
        private const float RangeM = 16f;
        private const float CatchRadiusM = 0.9f;
        private const float SizeM = 0.5f;
        private const float HomingTurnRadPerS = 5f;
        private const float PopVolume = 0.4f;

        private GameContext _game;
        private BubblerTool _tool;
        private Creature _target;
        private Vector3 _direction;
        private float _travelled;

        public static BubbleProjectile Launch(GameContext game, BubblerTool tool, Vector3 origin, Vector3 direction, Creature target)
        {
            var go = new GameObject("BubbleProjectile");
            go.transform.position = origin;
            Art.Part(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * SizeM, new Color(0.65f, 0.88f, 1f));
            var bubble = go.AddComponent<BubbleProjectile>();
            bubble._game = game;
            bubble._tool = tool;
            bubble._target = target;
            bubble._direction = direction.normalized;
            return bubble;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (_target != null && _target.State == CreatureState.Free)
            {
                var wanted = (_target.Center - transform.position).normalized;
                _direction = Vector3.RotateTowards(_direction, wanted, HomingTurnRadPerS * dt, 0f);
            }

            var from = transform.position;
            var step = Mathf.Min(SpeedMps * dt, RangeM - _travelled);
            var to = from + _direction * step;
            transform.position = to;
            _travelled += step;

            // Mede contra o trecho percorrido, não só o ponto final: quadro lento não atravessa o bicho.
            var catchable = _tool != null ? _tool.FindCatchable(from, to, CatchRadiusM) : null;
            if (catchable != null && _tool.Capture(catchable))
            {
                Destroy(gameObject);
                return;
            }

            if (_travelled >= RangeM)
            {
                _game.Audio.Play(Cue.BubblePop, transform.position, PopVolume);
                Destroy(gameObject);
            }
        }
    }
}
