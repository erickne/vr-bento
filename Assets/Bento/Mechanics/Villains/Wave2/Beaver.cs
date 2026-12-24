using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "beaver": castor construtor. Vendo a criança, bate o rabo (aviso) e ergue um muro de troncos no meio do caminho
    /// entre os dois (no máximo três; o mais velho cai). Não pega a criança: atrapalha. Os muros somem quando ele vai
    /// para a mochila. Vence: pular o muro ou dar a volta; bolha ou pisão.
    /// </summary>
    public sealed class Beaver : Baddie
    {
        public const float WarnS = 1f;
        public const float BuildEveryS = 3.5f;
        public const float WallWideM = 3f;
        public const float WallHighM = 0.8f;       // dá para pular
        public const float MinGapM = 3f;

        private readonly System.Collections.Generic.List<GameObject> _walls = new System.Collections.Generic.List<GameObject>();
        private float _clock;
        private bool _warn;

        public int Walls { get { _walls.RemoveAll(w => w == null); return _walls.Count; } }

        protected override string Type => "beaver";
        protected override float DefaultSpeedMps => 2.2f;

        protected override void Setup(Params args) => _clock = 1f;

        protected override void Think(float dt)
        {
            _clock -= dt;
            var engaged = Sees();
            Pose.localRotation = _warn ? Quaternion.Euler(Mathf.Sin(Time.time * 20f) * 8f, 0f, 0f) : Quaternion.identity;
            if (!engaged) { _warn = false; Alert = false; GoHome(dt); return; }
            Face(ToPlayer, dt);
            if (PlayerDistance < 3f) Walk(-ToPlayer, Speed, dt);
            if (_clock > 0f || Fair.PlayerSafe) return;
            if (!_warn) { _warn = true; Alert = true; _clock = WarnS * Pace.Warn; Game.Audio.Play(Cue.Clank, transform.position, 0.5f); return; }
            _warn = false; Alert = false; _clock = BuildEveryS * Pace.Rest;
            if (PlayerDistance < MinGapM) return;
            Build((transform.position + Player.Body.position) * 0.5f, ToPlayer);
        }

        private void Build(Vector3 at, Vector3 facing)
        {
            if (Walls >= VillainCaps.MaxWallsPerBeaver) { Destroy(_walls[0]); _walls.RemoveAt(0); }
            if (VillainMotion.TryGround(at, at.y, 2f, 3f, Player.Body, out var y)) at.y = y;
            var wall = new GameObject("BeaverWall");
            wall.transform.SetParent(Game.LevelRoot, false);
            wall.transform.position = at;
            wall.transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
            var box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(WallWideM, WallHighM, 0.5f);
            box.center = new Vector3(0f, WallHighM * 0.5f, 0f);
            var wood = new Color(0.6f, 0.42f, 0.22f);
            for (var i = 0; i < 3; i++)
                Art.Part(PrimitiveType.Cylinder, wall.transform, new Vector3(0f, 0.15f + i * 0.26f, 0f), new Vector3(0.28f, WallWideM * 0.5f, 0.28f), i % 2 == 0 ? wood : new Color(0.5f, 0.34f, 0.18f))
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Physics.SyncTransforms();
            _walls.Add(wall);
            Game.Audio.Play(Cue.Clank, at);
        }

        protected override void Hurt() { _warn = false; Alert = false; }

        protected override void Cleanup()
        {
            foreach (var w in _walls) if (w != null) Destroy(w);
            _walls.Clear();
        }
    }
}
