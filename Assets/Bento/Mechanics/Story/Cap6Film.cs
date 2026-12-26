using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Capítulo 6 (floresta-5, a vila nas árvores): os amigos novos (o cervo, o Zuca, o pequeno Três-Olhos) acenam
    /// para o par; lá longe o vulcão solta fumaça; o Bipe aponta a oficina dele, uma bancada com engrenagens e
    /// ferramentas, e os dois trabalham nela entre faíscas.
    /// </summary>
    public sealed class Cap6Film : ChapterFilm
    {
        private static readonly float[] MinS = { 7.5f, 3.8f };
        private const float FriendsEnd = 0.36f, VolcanoEnd = 0.66f;
        private const float FriendsM = 3.8f;
        private const float VolcanoM = 90f;
        private static readonly string[] Friends = { "deer", "zuca", "alienkid" };
        private static readonly Color Wood = new Color(0.55f, 0.36f, 0.2f);
        private static readonly Color DarkWood = new Color(0.4f, 0.25f, 0.14f);
        private static readonly Color Metal = new Color(0.6f, 0.62f, 0.68f);
        private static readonly Color GearColor = new Color(1f, 0.55f, 0.1f);
        private static readonly Color Spark = new Color(1f, 0.85f, 0.3f);

        private readonly Transform[] _friends = new Transform[3];
        private Vector3 _friendsDir, _far, _bench, _benchDir;
        private float _sparkT;

        /// <inheritdoc/>
        public override int Shots => MinS.Length;
        /// <inheritdoc/>
        public override float MinSeconds(int shot) => MinS[shot];

        /// <inheritdoc/>
        public override void Setup()
        {
            StagePair();
            _friendsDir = FilmKit.Flat(-CamDir, Ahead);
            var across = Vector3.Cross(Vector3.up, _friendsDir);
            for (var i = 0; i < Friends.Length; i++)
            {
                var at = Film.Ground(Pair + _friendsDir * FriendsM + across * ((i - 1) * 1.7f) - _friendsDir * Mathf.Abs(i - 1) * 0.5f);
                _friends[i] = Film.Prop(Friends[i], at, Quaternion.LookRotation(-_friendsDir).eulerAngles.y, i == 0 ? 0.9f : 1f);
            }
            _far = HeroAt + FilmKit.Flat(_friendsDir + across * 0.6f, _friendsDir) * VolcanoM;
            Film.Prop("volcano", new Vector3(_far.x, HeroAt.y - 3f, _far.z), 0f, 2f);
            _benchDir = FilmKit.Flat(Right + CamDir * 0.3f, Right);
            _bench = Film.Ground(HeroAt + _benchDir * 3.2f);
            BuildBench(_bench, Quaternion.LookRotation(-_benchDir));
            Film.Fog(70f, 280f);
        }

        // A oficina do Bipe: bancada de madeira, morsa, engrenagens, chave, e uma lanterna acesa em cima.
        private void BuildBench(Vector3 at, Quaternion facing)
        {
            var t = FilmKit.Child("Bench", Film.Root, at, true);
            t.rotation = facing;
            Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 0.78f, 0f), new Vector3(1.8f, 0.1f, 0.8f), Wood);
            for (var i = 0; i < 4; i++)
                Art.Part(PrimitiveType.Cube, t, new Vector3((i % 2 == 0 ? -0.8f : 0.8f), 0.38f, (i < 2 ? -0.32f : 0.32f)), new Vector3(0.1f, 0.76f, 0.1f), DarkWood);
            Art.Part(PrimitiveType.Cube, t, new Vector3(0f, 1.25f, 0.38f), new Vector3(1.8f, 0.9f, 0.06f), DarkWood);
            Art.Part(PrimitiveType.Cube, t, new Vector3(-0.55f, 0.92f, 0f), new Vector3(0.25f, 0.18f, 0.2f), Metal);
            for (var i = 0; i < 3; i++)
            {
                var g = Art.Soft(PecaMesh.Gear(), t, new Vector3(0.1f + i * 0.28f, 0.86f, -0.05f), GearColor).transform;
                g.localScale = Vector3.one * (0.35f - i * 0.06f);
                g.localRotation = Quaternion.Euler(90f, i * 20f, 0f);
            }
            for (var i = 0; i < 2; i++)
            {
                var g = Art.Soft(PecaMesh.Gear(), t, new Vector3(-0.3f + i * 0.6f, 1.35f, 0.33f), GearColor).transform;
                g.localScale = Vector3.one * 0.45f;
            }
            var lantern = StoryProps.Build("lantern", t);
            if (lantern != null) lantern.transform.localPosition = new Vector3(0.7f, 0.83f, 0.1f);
        }

        /// <inheritdoc/>
        public override void Enter(int shot)
        {
            if (shot == 0) PlacePair(_friendsDir);
            if (shot == 1)
            {
                foreach (var f in _friends) if (f != null) f.gameObject.SetActive(false);
                var across = Vector3.Cross(Vector3.up, _benchDir);
                HeroAt = Film.Ground(_bench - _benchDir * 0.9f - across * 0.45f);
                BipeAt = Film.Ground(_bench - _benchDir * 0.8f + across * 0.55f) + Vector3.up * 1.1f;
                Film.PlaceHero(HeroAt, _bench + Vector3.up);
                Film.StageBipe(BipeAt, _bench + Vector3.up);
            }
        }

        /// <inheritdoc/>
        public override void Tick(int shot, float u, float dt)
        {
            var len = Film.ShotLength(shot);
            if (shot == 1) { Work(u, len, dt); return; }
            var said = Said(0, u);
            if (said < FriendsEnd)
            {
                // Por cima do ombro: os amigos de frente, acenando.
                LookAt(Pair + _friendsDir * FriendsM);
                foreach (var f in _friends)
                {
                    if (f == null) continue;
                    var rig = f.GetComponentInChildren<Rig>();
                    if (rig != null && Film.Once("cheer" + f.name)) { rig.SetMode(RigMode.Cheer); rig.FaceOverride = RigFace.Happy; }
                }
                if (Film.Once("hello")) { Film.Sfx(Cue.SceneWave, 0.45f); Sparkle.Play(Film.Root, Pair + _friendsDir * FriendsM + Vector3.up, 12); }
                Over(Pair + _friendsDir * FriendsM + Vector3.up * 0.5f, said / FriendsEnd, 2.2f, 0.6f, -0.4f);
            }
            else if (said < VolcanoEnd)
            {
                LookAt(_far + Vector3.up * 20f);
                Over(_far + Vector3.up * 12f, (said - FriendsEnd) / (VolcanoEnd - FriendsEnd), 2.4f, 0.9f, 0.5f);
                if (Film.Once("rumble")) Film.Sfx(Cue.Rumble, 0.35f);
            }
            else
            {
                // O Bipe de perto, virado para a oficina.
                LookAt(_bench + Vector3.up);
                CloseBipe((said - VolcanoEnd) / (1f - VolcanoEnd), -0.4f);
                if (Film.Once("point")) Film.Sfx(Cue.Bloop, 0.4f);
            }
        }

        // Na bancada: o herói bate o martelo, faíscas pulam, o Bipe gira uma engrenagem.
        private void Work(float u, float len, float dt)
        {
            _sparkT -= dt;
            if (_sparkT <= 0f)
            {
                _sparkT = 0.55f;
                Burst.Play(Film.Root, _bench + Vector3.up * 0.95f, Spark, 10, 3f, 0.4f, 0.06f, 6f);
                Film.Sfx(Cue.Hammer, 0.4f);
                Film.Avatar()?.OnLand();
            }
            var across = Vector3.Cross(Vector3.up, _benchDir);
            var mid = Vector3.Lerp(HeroAt, _bench, 0.45f) + Vector3.up * 0.9f;
            var k = FilmKit.Ease(u / len);
            var cam = _bench + _benchDir * 0.2f - across * 2.6f - _benchDir * Mathf.Lerp(2.6f, 2.1f, k) + Vector3.up * 1.4f;
            Film.Aim(mid, cam, mid);
        }
    }
}
