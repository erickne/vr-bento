using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Botão de pisar: afunda, fica verde e avisa com um Signal, uma única vez.</summary>
    public sealed class PressurePlate : MechanicBehaviour, INetPiece
    {
        private const float DiscHeight = 0.12f;      // m
        private const float SinkDepth = 0.08f;       // m que afunda ao ser apertado
        private const float ReachAbove = 0.5f;       // m acima do chão da peça em que os pés ainda contam
        private const float ReachBelow = 0.3f;       // m abaixo

        private string _signal = "";
        private float _radius = 0.9f;
        private Transform _disc;

        /// <summary>Já foi apertado (fica assim para sempre).</summary>
        public bool Pressed { get; private set; }

        public override bool Answers(string goal) => !Pressed && GoalKey.Matches(goal, "signal:" + _signal);

        protected override void OnInit(Params args)
        {
            _signal = args.GetString("signal", "");
            _radius = args.GetFloat("radius", 0.9f);
            // Cilindro de altura 2 por padrão: escala y de metade da altura.
            _disc = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, DiscHeight * 0.5f, 0f),
                new Vector3(_radius * 2f, DiscHeight * 0.5f, _radius * 2f), new Color(0.85f, 0.15f, 0.15f)).transform;
        }

        private void Update()
        {
            if (Pressed || Player == null || !Player.Grounded) return;
            var feet = Player.Body.position - transform.position;
            if (new Vector2(feet.x, feet.z).magnitude > _radius) return;
            if (feet.y > ReachAbove || feet.y < -ReachBelow) return;

            Pressed = true;
            _disc.localPosition -= new Vector3(0f, SinkDepth, 0f);
            _disc.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.2f, 0.75f, 0.25f));
            Game.Events.Publish(new Signal { Name = _signal });
            Game.Audio.Play(Cue.Checkpoint, transform.position);
        }

        /// <summary>O amigo apertou este no aparelho dele: afunda aqui também e avisa as pontes daqui.</summary>
        public bool ApplyRemote(NetAction action)
        {
            if (Pressed || action.Action != "signal") return false;
            Pressed = true;
            _disc.localPosition -= new Vector3(0f, SinkDepth, 0f);
            _disc.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.2f, 0.75f, 0.25f));
            Game.Events.Publish(new Signal { Name = _signal });
            return true;
        }

        /// <summary>O Signal com este nome saiu deste botão (já apertado).</summary>
        public bool Owns(string action, string arg) => Pressed && action == "signal" && arg == _signal;
    }
}
