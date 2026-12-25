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
        private const float FlagTopM = 1.7f;      // m: altura da bandeira (a de sempre)
        private const float FlagLowM = 1.2f;      // m: bandeira cinza, a meio mastro, antes de a criança chegar
        private const float RiseS = 0.5f;         // s que a bandeira leva para subir
        private const float FlagWaveM = 0.06f;    // m de onda na ponta do pano
        private GameObject _flag;
        private Balanco _balanco;
        private float _rise = -1f;                // s que faltam da subida (negativo: parada)

        public override bool Answers(string goal) => !_reached && GoalKey.Matches(goal, "checkpoint:" + _id);

        protected override void OnInit(Params args)
        {
            _id = args.GetString("id", "");
            _radius = args.GetFloat("radius", 1.5f);
            // O mastro fica ao lado do ponto, não em cima: a criança nasce e renasce exatamente no ponto, e em
            // primeira pessoa (e no óculos) ficava com os olhos dentro do mastro, vendo uma peça cinza colada no rosto.
            if (Vida.On) { BuildSoft(); return; }
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(PoleSideM, 1f, 0f), new Vector3(0.1f, 1f, 0.1f), new Color(0.9f, 0.9f, 0.85f));
            _flag = Art.Part(PrimitiveType.Cube, transform, new Vector3(PoleSideM + 0.35f, 1.7f, 0f), new Vector3(0.7f, 0.45f, 0.05f), Gray);
        }

        // Mastro de torno com a bola em cima e bandeira de pano que ondula (cartão 100). Tudo num filho só de desenho,
        // no pé do mastro, para o Balanco amassar em volta dele.
        private void BuildSoft()
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            visual.localPosition = new Vector3(PoleSideM, 0f, 0f);
            Art.Soft(RoundMesh.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.11f, 0f), new Vector2(0.11f, 0.05f), new Vector2(0.05f, 0.1f), new Vector2(0.045f, 1.92f),
                new Vector2(0.03f, 1.95f), new Vector2(0.08f, 1.99f), new Vector2(0.09f, 2.04f), new Vector2(0.06f, 2.1f), new Vector2(0f, 2.12f),
            }, 8), visual, Vector3.zero, new Color(0.9f, 0.9f, 0.85f));
            _flag = Art.Soft(RoundMesh.Cloth(0.7f, 0.45f), visual, new Vector3(0.04f, FlagLowM, 0f), Gray);
            Vida.Mark(_flag, Vida.Kind.Cloth, FlagWaveM);
            _balanco = Balanco.On(visual);
        }

        // Fica verde; na forma macia a bandeira sobe o mastro e o conjunto dá um pulinho.
        private void Raise()
        {
            _flag.GetComponent<MeshRenderer>().sharedMaterial = Art.Paint(Green);
            if (_balanco == null) return;
            _balanco.Squash();
            _rise = RiseS;
        }

        private void Update()
        {
            if (_rise >= 0f)
            {
                _rise -= Time.deltaTime;
                var k = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(_rise / RiseS));
                var p = _flag.transform.localPosition;
                _flag.transform.localPosition = new Vector3(p.x, Mathf.Lerp(FlagLowM, FlagTopM, k), p.z);
            }
            if (_reached || !PlayerWithin(_radius)) return;
            _reached = true;
            Player.RespawnPoint = transform.position;
            Raise();
            Game.Events.Publish(new CheckpointReached { Id = _id, Position = transform.position });
            Game.Audio.Play(Cue.Checkpoint, transform.position);
        }

        /// <summary>O amigo chegou nesta bandeira: fica verde aqui e conta para as missões. O ponto seguro daqui não muda.</summary>
        public bool ApplyRemote(NetAction action)
        {
            if (_reached || action.Action != "checkpoint") return false;
            _reached = true;
            Raise();
            Game.Events.Publish(new CheckpointReached { Id = _id, Position = transform.position });
            return true;
        }

        public bool Owns(string action, string arg) => false;
    }
}
