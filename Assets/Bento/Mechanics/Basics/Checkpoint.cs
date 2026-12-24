using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Bandeira de checkpoint: grava o ponto seguro na primeira vez que a criança chega perto.</summary>
    public sealed class Checkpoint : MechanicBehaviour, INetPiece
    {
        private static readonly Color Gray = new Color(0.6f, 0.6f, 0.6f);
        private static readonly Color Green = new Color(0.2f, 0.8f, 0.3f);

        private string _id = "";
        private float _radius = 1.5f;
        private bool _reached;
        private const float PoleSideM = 0.9f; // m que o mastro fica ao lado do ponto
        private GameObject _flag;

        public override bool Answers(string goal) => !_reached && GoalKey.Matches(goal, "checkpoint:" + _id);

        protected override void OnInit(Params args)
        {
            _id = args.GetString("id", "");
            _radius = args.GetFloat("radius", 1.5f);
            // O mastro fica ao lado do ponto, não em cima: a criança nasce e renasce exatamente no ponto, e em
            // primeira pessoa (e no óculos) ficava com os olhos dentro do mastro, vendo uma peça cinza colada no rosto.
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(PoleSideM, 1f, 0f), new Vector3(0.1f, 1f, 0.1f), new Color(0.9f, 0.9f, 0.85f));
            _flag = Art.Part(PrimitiveType.Cube, transform, new Vector3(PoleSideM + 0.35f, 1.7f, 0f), new Vector3(0.7f, 0.45f, 0.05f), Gray);
        }

        private void Update()
        {
            if (_reached || !PlayerWithin(_radius)) return;
            _reached = true;
            Player.RespawnPoint = transform.position;
            _flag.GetComponent<MeshRenderer>().sharedMaterial = Art.Paint(Green);
            Game.Events.Publish(new CheckpointReached { Id = _id, Position = transform.position });
            Game.Audio.Play(Cue.Checkpoint, transform.position);
        }

        /// <summary>O amigo chegou nesta bandeira: fica verde aqui e conta para as missões. O ponto seguro daqui não muda.</summary>
        public bool ApplyRemote(NetAction action)
        {
            if (_reached || action.Action != "checkpoint") return false;
            _reached = true;
            _flag.GetComponent<MeshRenderer>().sharedMaterial = Art.Paint(Green);
            Game.Events.Publish(new CheckpointReached { Id = _id, Position = transform.position });
            return true;
        }

        public bool Owns(string action, string arg) => false;
    }
}
