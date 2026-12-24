using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Botão grande no chão: afunda com a criança em cima ou com uma caixa de empurrar parada nele. Ao afundar publica
    /// o sinal; ao soltar publica "&lt;sinal&gt;:off" (um portão com hold=1 fecha de novo).
    /// </summary>
    public sealed class BigButton : MechanicBehaviour
    {
        private const float Size = 1.6f;             // m de lado
        private const float PressDepth = 0.12f;      // m que afunda
        private const float PressSeconds = 0.15f;    // s afundando

        private Transform _cap;
        private GameObject _lit;
        private string _signal;
        private float _shown;
        private readonly Collider[] _hits = new Collider[8];

        /// <summary>Verdadeiro enquanto está afundado.</summary>
        public bool Pressed { get; private set; }

        protected override void OnInit(Params args)
        {
            _signal = args.GetString("signal", "");
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.06f, 0f), new Vector3(Size + 0.3f, 0.12f, Size + 0.3f), ElementArt.StoneDark);
            _lit = BiomeArt.Glowing(Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.125f, 0f), new Vector3(Size + 0.1f, 0.01f, Size + 0.1f), ElementArt.Go));
            _lit.SetActive(false);
            _cap = new GameObject("Cap").transform;
            _cap.SetParent(transform, false);
            Art.Part(PrimitiveType.Cylinder, _cap, new Vector3(0f, 0.2f, 0f), new Vector3(Size * 0.85f, 0.1f, Size * 0.85f), ElementArt.Stop);
            Art.Part(PrimitiveType.Sphere, _cap, new Vector3(0f, 0.28f, 0f), new Vector3(Size * 0.6f, 0.14f, Size * 0.6f), new Color(1f, 0.5f, 0.45f));
        }

        public override bool Answers(string goal) => !Pressed && GoalKey.Matches(goal, "signal:" + _signal);

        private void Update()
        {
            var down = PlayerInsideBox(new Vector3(0f, 0.6f, 0f), new Vector3(Size, 1.4f, Size)) || CrateOnTop();
            if (down != Pressed)
            {
                Pressed = down;
                _lit.SetActive(down);
                Game.Audio.Play(Cue.Clank, transform.position, down ? 0.8f : 0.4f);
                ElementArt.Signal(Game, down ? _signal : _signal + ":off");
            }
            _shown = Mathf.MoveTowards(_shown, Pressed ? 1f : 0f, Time.deltaTime / PressSeconds);
            _cap.localPosition = Vector3.down * (PressDepth * _shown);
        }

        private bool CrateOnTop()
        {
            var n = Physics.OverlapBoxNonAlloc(transform.position + Vector3.up * 0.7f, new Vector3(Size * 0.35f, 0.4f, Size * 0.35f), _hits);
            for (var i = 0; i < n; i++)
            {
                var crate = _hits[i].GetComponentInParent<PushCrate>();
                if (crate != null && !crate.Sliding) return true;
            }
            return false;
        }
    }
}
