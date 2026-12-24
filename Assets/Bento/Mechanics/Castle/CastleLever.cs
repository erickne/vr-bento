using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Alavanca: encostar vira a alavanca e manda o sinal (abre portão, ponte, celas). Args: signal, once=1.</summary>
    public sealed class CastleLever : MechanicBehaviour
    {
        private const float TouchRadiusM = 1.3f;   // perto assim, a alavanca vira
        private const float ReArmRadiusM = 2.2f;   // precisa se afastar isto para virar de novo
        private const float FlipSeconds = 0.35f;
        private const float AngleDeg = 40f;

        private string _signal;
        private bool _once, _armed = true, _on;
        private Transform _stick;
        private float _angle = -AngleDeg;

        /// <summary>Quantas vezes já virou.</summary>
        public int Pulls { get; private set; }
        /// <summary>Para onde está virada (verdadeiro depois da primeira vez, alterna depois).</summary>
        public bool On => _on;

        protected override void OnInit(Params args)
        {
            _signal = args.GetString("signal", "gate");
            _once = args.GetBool("once", false);
            var wood = new Color(0.55f, 0.38f, 0.2f);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.7f, 0.5f, 0.5f), new Color(0.5f, 0.5f, 0.55f));
            _stick = new GameObject("Stick").transform;
            _stick.SetParent(transform, false);
            _stick.localPosition = new Vector3(0f, 0.5f, 0f);
            Art.Part(PrimitiveType.Cylinder, _stick, new Vector3(0f, 0.45f, 0f), new Vector3(0.1f, 0.45f, 0.1f), wood);
            Art.Part(PrimitiveType.Sphere, _stick, new Vector3(0f, 0.95f, 0f), Vector3.one * 0.3f, new Color(0.95f, 0.25f, 0.25f));
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.25f, 0f);
            box.size = new Vector3(0.7f, 0.5f, 0.5f);
        }

        private void Update()
        {
            var near = PlayerWithin(transform.position + Vector3.up * 0.5f, TouchRadiusM);
            if (near && _armed && !(_once && Pulls > 0))
            {
                _armed = false;
                _on = !_on;
                Pulls++;
                Game.Events.Publish(new Signal { Name = _signal });
                Game.Audio?.Play(Cue.UiTap, transform.position);
            }
            if (!_armed && !PlayerWithin(transform.position, ReArmRadiusM)) _armed = true;
            _angle = Mathf.MoveTowards(_angle, _on ? AngleDeg : -AngleDeg, 2f * AngleDeg / FlipSeconds * Time.deltaTime);
            _stick.localRotation = Quaternion.Euler(_angle, 0f, 0f);
        }
    }
}
