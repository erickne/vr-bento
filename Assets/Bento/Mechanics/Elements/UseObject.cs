using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Base dos objetos de mexer: perto (radius) e apertando o botão de usar, chama OnUse; mostra a estrelinha.</summary>
    public abstract class UseObject : MechanicBehaviour
    {
        private const float DefaultReach = 1.8f;     // m em que a criança alcança o objeto
        private const float HintBobMeters = 0.12f;   // m que a estrelinha sobe e desce
        private const float HintSpinDegPerS = 90f;   // giro da estrelinha

        private Transform _hint;
        private float _hintHeight;
        private bool _wasPressed = true;             // começa "apertado": o botão que trouxe a criança não conta

        /// <summary>Distância de alcance em metros.</summary>
        protected virtual float Reach => DefaultReach;
        /// <summary>Ponto (local) de onde se mede o alcance.</summary>
        protected virtual Vector3 ReachPoint => Vector3.zero;
        /// <summary>Verdadeiro enquanto ainda dá para mexer (a estrelinha só aparece assim).</summary>
        protected virtual bool CanUse => true;
        /// <summary>Verdadeiro enquanto a criança segura o botão de usar perto do objeto.</summary>
        protected bool Holding { get; private set; }
        /// <summary>Nome do sinal que o objeto publica (arg signal=).</summary>
        protected string SignalName { get; private set; }

        /// <summary>A criança apertou usar perto do objeto.</summary>
        protected abstract void OnUse();

        protected override void OnInit(Params args)
        {
            SignalName = args.GetString("signal", "");
            Build(args);
            _hint = ElementArt.Sparkle(transform, _hintHeight = HintHeight);
        }

        /// <summary>Monta o desenho e lê os argumentos próprios.</summary>
        protected abstract void Build(Params args);
        /// <summary>Altura da estrelinha, em metros.</summary>
        protected virtual float HintHeight => 2f;

        public override bool Answers(string goal) => CanUse && GoalKey.Matches(goal, "signal:" + SignalName);

        protected virtual void Update()
        {
            var near = PlayerWithin(transform.TransformPoint(ReachPoint), Reach);
            var frame = Game.Input != null ? Game.Input.Frame : default;
            var pressed = frame.UsePressed || frame.InteractPressed;
            var held = frame.UseHeld || pressed;
            Holding = near && held && CanUse;
            if (near && pressed && !_wasPressed && CanUse) OnUse();
            _wasPressed = pressed;

            var show = near && CanUse;
            if (_hint.gameObject.activeSelf != show) _hint.gameObject.SetActive(show);
            if (show)
            {
                _hint.localPosition = new Vector3(0f, _hintHeight + Mathf.Sin(Time.time * 4f) * HintBobMeters, 0f);
                _hint.localRotation = Quaternion.Euler(0f, Time.time * HintSpinDegPerS, 0f);
            }
        }
    }
}
