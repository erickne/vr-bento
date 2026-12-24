using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Botão grande e cinza: só uma barrigada por perto o aperta. Avisa com um Signal, uma única vez.</summary>
    public sealed class HeavyButton : MechanicBehaviour, INetPiece
    {
        private const float PressRadius = 1.2f;      // m da peça até onde a barrigada foi feita
        private const float Radius = 0.7f;           // m, tamanho do botão
        private const float Height = 0.3f;           // m
        private const float SinkDepth = 0.2f;        // m que afunda ao ser apertado

        private string _signal = "";
        private Transform _disc;
        private System.IDisposable _sub;

        /// <summary>Já foi apertado (fica assim para sempre).</summary>
        public bool Pressed { get; private set; }

        public override bool Answers(string goal) => !Pressed && GoalKey.Matches(goal, "signal:" + _signal);

        protected override void OnInit(Params args)
        {
            _signal = args.GetString("signal", "");
            // Cilindro de altura 2 por padrão: escala y de metade da altura.
            _disc = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, Height * 0.5f, 0f),
                new Vector3(Radius * 2f, Height * 0.5f, Radius * 2f), new Color(0.5f, 0.52f, 0.56f)).transform;
            _sub = Game.Events.Subscribe<ActionMove>(OnMove);
        }

        private void OnMove(ActionMove move)
        {
            if (Pressed || move.Kind != "pound") return;
            if ((move.Position - transform.position).sqrMagnitude > PressRadius * PressRadius) return;

            Pressed = true;
            _sub?.Dispose();
            _disc.localPosition -= new Vector3(0f, SinkDepth, 0f);
            _disc.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.2f, 0.75f, 0.25f));
            Game.Events.Publish(new Signal { Name = _signal });
            Game.Audio.Play(Cue.Checkpoint, transform.position);
        }

        private void OnDestroy() => _sub?.Dispose();

        /// <summary>O amigo apertou este no aparelho dele: afunda aqui também e avisa as pontes daqui.</summary>
        public bool ApplyRemote(NetAction action)
        {
            if (Pressed || action.Action != "signal") return false;
            Pressed = true;
            _sub?.Dispose();
            _disc.localPosition -= new Vector3(0f, SinkDepth, 0f);
            _disc.GetComponent<Renderer>().sharedMaterial = Art.Paint(new Color(0.2f, 0.75f, 0.25f));
            Game.Events.Publish(new Signal { Name = _signal });
            return true;
        }

        /// <summary>O Signal com este nome saiu deste botão (já apertado).</summary>
        public bool Owns(string action, string arg) => Pressed && action == "signal" && arg == _signal;
    }
}
