using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Base das armas de brinquedo do cinto: só age com o item na mão, guarda o toque dado na recarga,
    /// publica a recarga para o anel (ToolRecharge) e mira com a mesma ajuda da bolha.
    /// </summary>
    public abstract class ToyTool : MonoBehaviour
    {
        private const float QueueS = 0.4f;                    // toque dado cedo demais ainda vale
        protected const float AssistRangeM = 14f;             // os mesmos números da bolha
        private const float AssistConeThirdPersonDeg = 30f;
        private const float AssistConeFirstPersonDeg = 12f;
        private const float TapAssistRadiusM = 1.5f;

        protected GameContext Game;
        private float _cooldown;
        private float _queuedFor;
        private bool _pendingMiss;                            // tocou sem poder usar (ex.: bota no ar): se não puder até o fim da fila, "nada aqui"
        private readonly List<Component> _buffer = new List<Component>();

        /// <summary>Nome do item no cinto e no campo "items" da fase.</summary>
        public abstract string Item { get; }
        /// <summary>Desenho do ícone (Icons).</summary>
        protected abstract string Icon { get; }
        /// <summary>Segundos de recarga depois de usar.</summary>
        protected abstract float CooldownS { get; }

        /// <summary>Dá para usar agora? Falso segura o toque por um instante sem gastar a recarga (bota de mola no ar).</summary>
        protected virtual bool Ready => true;

        /// <summary>Quanto falta da recarga: 1 logo depois de usar, 0 pronta.</summary>
        public float RechargeLeft => Mathf.Clamp01(_cooldown / CooldownS);

        /// <summary>Cria a arma, liga à partida e registra o item no cinto.</summary>
        public static T Attach<T>(GameContext game, Transform parent) where T : ToyTool
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(parent, false);
            var tool = go.AddComponent<T>();
            tool.Game = game;
            game.Items.Register(tool.Item, tool.Icon);
            return tool;
        }

        /// <summary>Encurta a recarga (o "nada aqui" do ímã deixa tentar de novo logo).</summary>
        protected void CutRecharge(float seconds) => _cooldown = Mathf.Min(_cooldown, seconds);

        /// <summary>Segura a recarga por mais um tempo (o bumerangue só recarrega depois de voltar).</summary>
        protected void HoldRecharge(float seconds) => _cooldown = Mathf.Max(_cooldown, seconds);

        private bool _wasOff;

        /// <summary>A criança desligou esta ferramenta na barra (difícil): acabe com o que ela deixou agindo (escudo, luz, ímã, prancha).</summary>
        protected virtual void OnSwitchedOff() { }

        protected virtual void Update()
        {
            if (Game == null) return;
            var off = Game.Items.IsOff(Item);
            if (off && !_wasOff) { _queuedFor = 0f; _pendingMiss = false; OnSwitchedOff(); }
            _wasOff = off;
            var wasRecharging = _cooldown > 0f;
            _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);
            var inHand = Game.Items.InHand(Item);
            if (wasRecharging && inHand) Game.Events.Publish(new ToolRecharge { Tool = Item, Left = RechargeLeft });
            if (!inHand || Game.Input == null) { _queuedFor = 0f; return; }
            if (Game.Input.Frame.UsePressed) { _queuedFor = QueueS; _pendingMiss = _cooldown <= 0f && !Ready; }
            else _queuedFor -= Time.deltaTime;
            if (_queuedFor <= 0f && _pendingMiss)
            {
                _pendingMiss = false;
                if (Game.Player != null) ToyTargets.NothingHere(Game, Game.Player.Center);
            }
            if (_queuedFor <= 0f || _cooldown > 0f) return;
            if (Game.Player == null || Game.Camera == null || Game.Player.Frozen) return;
            if (!Ready) return;
            _queuedFor = 0f;
            _pendingMiss = false;
            _cooldown = CooldownS;
            Game.Events.Publish(new ToolRecharge { Tool = Item, Left = 1f });
            Aim(out var origin, out var direction, out var target);
            Game.Events.Publish(new ToolUsed { Tool = Item, Origin = origin, Direction = direction });
            Use(origin, direction, target);
        }

        /// <summary>Usa a arma: de onde sai, para onde vai e o alvo que a ajuda de mira escolheu (pode ser nulo).</summary>
        protected abstract void Use(Vector3 origin, Vector3 direction, Component target);

        // Mira como a bolha: toque na tela mira no ponto (e no vilão perto dele); senão o cone em volta da câmera.
        private void Aim(out Vector3 origin, out Vector3 direction, out Component target)
        {
            var camera = Game.Camera;
            var frame = Game.Input.Frame;
            origin = camera.AimOrigin;
            target = null;
            if (frame.HasAimPoint)
            {
                direction = frame.AimPoint - origin;
                target = NearestTo(frame.AimPoint, TapAssistRadiusM);
            }
            else
            {
                direction = camera.AimDirection;
                target = AssistTarget(origin, direction, camera.FirstPerson);
            }
            if (target != null) direction = ToyTargets.CenterOf(target) - origin;
            if (direction.sqrMagnitude < 0.0001f) direction = camera.AimDirection;
            direction.Normalize();
        }

        private Component NearestTo(Vector3 point, float radius)
        {
            Component best = null;
            var bestSqr = radius * radius;
            foreach (var t in ToyTargets.All(Game, _buffer))
            {
                var sqr = (ToyTargets.CenterOf(t) - point).sqrMagnitude;
                if (sqr <= bestSqr) { bestSqr = sqr; best = t; }
            }
            return best;
        }

        private Component AssistTarget(Vector3 origin, Vector3 aim, bool firstPerson)
        {
            var cone = firstPerson ? AssistConeFirstPersonDeg : AssistConeThirdPersonDeg;
            Component best = null;
            var bestSqr = AssistRangeM * AssistRangeM;
            foreach (var t in ToyTargets.All(Game, _buffer))
            {
                var to = ToyTargets.CenterOf(t) - origin;
                var sqr = to.sqrMagnitude;
                if (sqr > bestSqr || Vector3.Angle(aim, to) > cone) continue;
                bestSqr = sqr;
                best = t;
            }
            return best;
        }
    }
}
