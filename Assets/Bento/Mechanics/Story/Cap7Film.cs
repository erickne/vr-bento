using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Capítulo 7 (floresta-6), a segunda queda: a nave risca o céu entre árvores gigantes, bate deitada, arrasta no
    /// chão e as engrenagens voam de novo. O Bipe sai tonto ("Ai, minha antena..."), a câmera sobe pelo tronco de uma
    /// árvore enorme, o herói não desiste ("A gente já fez isso uma vez!") e o Bipe chama ("Vamos, parceiro!"),
    /// com a câmera subindo por trás até a engrenagem mais perto, que brilha lá longe.
    /// </summary>
    public sealed class Cap7Film : ChapterFilm
    {
        private static readonly float[] MinS = { 6.2f, 5.2f, 5f };
        private const float FallStartS = 0.5f, ImpactS = 2.6f;     // tomada 1: a nave aparece e bate no chão
        private const float SkidS = 0.6f;                         // arrasta deitada depois do impacto
        private const float SkidM = 2.2f;
        private const float BipeOutS = 4.2f;
        private const float FallHeightM = 30f, FallAcrossM = 26f;
        private const float LieDeg = 82f;                          // deitada de lado
        private const float GiantM = 26f;                          // altura das árvores gigantes
        private const float RiseS = 2.6f;                          // tomada 3: a câmera sobe depois das falas
        private const float BeaconHeightM = 7f, BeaconWidthM = 0.22f;
        private static readonly Color Dirt = new Color(0.45f, 0.36f, 0.24f);
        private static readonly Color SmokeGrey = new Color(0.32f, 0.3f, 0.34f);
        private static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
        private static readonly Color GearColor = new Color(1f, 0.55f, 0.1f);
        private static readonly string[] Giants = { "tree_tall", "tree_pineTallA_detailed", "tree_detailed", "tree_pineTallC_detailed", "tree_oak_dark" };

        private Transform _ship;
        private Vector3 _rest, _land, _skidTo, _fallFrom, _fallDir, _tipAxis;
        private Quaternion _restRot, _lieRot;
        private Vector3 _crashCam, _trunk;
        private GameObject _fire;
        private Transform _dizzy, _beacon, _beaconGear;
        private Light _glint;
        private float _smokeT;
        private readonly List<Flying> _gears = new List<Flying>();

        private sealed class Flying { public Transform T; public Vector3 From, Vel; public bool Landed; }

        /// <inheritdoc/>
        public override int Shots => MinS.Length;
        /// <inheritdoc/>
        public override float MinSeconds(int shot) => MinS[shot];
        /// <inheritdoc/>
        public override float VoiceLead(int shot) => shot == 1 ? 0.6f : 0.35f;
        /// <inheritdoc/>
        public override float After(int shot) => shot == 2 ? RiseS : 0f;

        /// <inheritdoc/>
        public override void Setup()
        {
            StagePair();
            _ship = Film.Rocket.Ship;
            _rest = _ship.position;
            _restRot = _ship.rotation;
            // A nave cai do lado de lá do par (vista da câmera) e deita atravessada na tela.
            var across = Vector3.Cross(Vector3.up, CamDir);
            _fallDir = (-across * 0.8f - CamDir * 0.6f).normalized;
            _tipAxis = Vector3.Cross(Vector3.up, _fallDir);
            _land = Film.Ground(HeroAt - across * 3.6f + Ahead * 1.5f) + Vector3.up * 0.55f;
            _skidTo = _land + FilmKit.Flat(_fallDir, Vector3.forward) * SkidM;
            _fallFrom = _land - _fallDir * FallAcrossM + Vector3.up * FallHeightM;
            _lieRot = Quaternion.AngleAxis(LieDeg, _tipAxis) * Quaternion.LookRotation(FilmKit.Flat(_fallDir, Vector3.forward)) * Quaternion.Euler(0f, 0f, 0f);
            _crashCam = Pair + CamDir * 9f - across * 1.2f + Vector3.up * 0.9f;
            // Árvores gigantes atrás da nave e do par (do lado oposto à câmera): o mundo ficou enorme.
            for (var i = 0; i < Giants.Length; i++)
            {
                var a = (i - (Giants.Length - 1) * 0.5f) * 32f;
                var dir = Quaternion.Euler(0f, a, 0f) * -CamDir;
                var r = 11f + (i % 2) * 6f;
                Tree(Giants[i], _rest + dir * r, GiantM * (0.85f + 0.1f * (i % 3)), i * 70f);
            }
            _trunk = Film.Ground(HeroAt + Ahead * 6f - Right * 3.5f);
            Tree("tree_oak_dark", _trunk, GiantM * 1.15f, 15f);
            Film.HideHero(true);
            if (Film.Bipe != null) Film.Bipe.gameObject.SetActive(false);
        }

        /// <inheritdoc/>
        public override void Enter(int shot)
        {
            if (shot == 1)
            {
                // O herói já saiu da nave e esfrega a cabeça; o Bipe flutua tonto ao lado dele.
                if (_fire != null) Object.Destroy(_fire);
                _ship.SetPositionAndRotation(_skidTo, _lieRot);
                Film.HideHero(false);
                PlacePair(-CamDir * 0.2f + Ahead);
                Film.Avatar()?.Hit();
                if (_dizzy == null) _dizzy = DizzyStars(Film.Root);
            }
            if (shot == 2)
            {
                if (_dizzy != null) { Object.Destroy(_dizzy.gameObject); _dizzy = null; }
                Film.PlaceHero(HeroAt, HeroAt + CamDir);
                Film.StageBipe(BipeAt, HeroHead);
                _glint = Film.Lamp("GearGlint", GearAt + Vector3.up * 1.2f, Gold, 6f, 3f);
                _beacon = Art.Part(PrimitiveType.Cylinder, Film.Root, Vector3.zero, new Vector3(BeaconWidthM, BeaconHeightM * 0.5f, BeaconWidthM), Gold).transform;
                _beacon.position = GearAt + Vector3.up * (BeaconHeightM * 0.5f + 0.6f);
                _beaconGear = Art.Soft(PecaMesh.Gear(), Film.Root, GearAt + Vector3.up * 1.6f, GearColor).transform;
                _beaconGear.localScale = Vector3.one * 2.2f;
            }
        }

        /// <inheritdoc/>
        public override void Tick(int shot, float u, float dt)
        {
            StepGears(dt);
            if (_dizzy != null && Film.Bipe != null)
            {
                _dizzy.position = Film.Bipe.transform.position + Vector3.up * 0.62f;
                _dizzy.Rotate(0f, 300f * dt, 0f, Space.World);
            }
            var len = Film.ShotLength(shot);
            if (shot == 0) Crash(u, dt);
            else if (shot == 1) Dizzy(u, len);
            else Again(u, len, dt);
        }

        // Tomada 1: a queda vista de baixo, de longe; a nave contra o céu e as copas gigantes.
        private void Crash(float u, float dt)
        {
            var look = _land + Vector3.up * 2f;
            if (u < FallStartS)
            {
                _ship.position = _fallFrom + Vector3.up * 50f;   // fora do quadro, lá em cima
                look = Vector3.Lerp(_fallFrom, _land, 0.35f) + Vector3.up * 3f;
            }
            else if (u < ImpactS)
            {
                var k = (u - FallStartS) / (ImpactS - FallStartS);
                var pos = Vector3.Lerp(_fallFrom, _land, k * k);
                _ship.position = pos;
                // Vem inclinada, deitando aos poucos (não de bico): chega quase de lado.
                var tilt = Mathf.Lerp(55f, LieDeg - 8f, k);
                _ship.rotation = Quaternion.AngleAxis(tilt, _tipAxis) * Quaternion.LookRotation(FilmKit.Flat(_fallDir, Vector3.forward)) * Quaternion.Euler(0f, u * 200f, 0f);
                if (_fire == null) { _fire = Fx.Fire(_ship, new Vector3(0f, -0.2f, 0f), 1.4f); Film.Sfx(Cue.Whoosh, 0.6f); }
                _smokeT -= dt;
                if (_smokeT <= 0f) { _smokeT = 0.07f; Fx.Puff(Film.Root, _ship.position, SmokeGrey, 3, 1.1f, 0.4f); }
                look = Vector3.Lerp(_ship.position, look, 0.35f);
            }
            else
            {
                if (Film.Once("impact")) Impact();
                var b = u - ImpactS;
                var s = FilmKit.Ease(b / SkidS);
                _ship.SetPositionAndRotation(Vector3.Lerp(_land, _skidTo, s) + Vector3.up * (Mathf.Abs(Mathf.Sin(b * 9f)) * Mathf.Exp(-b * 5f) * 0.6f), _lieRot);
                if (b < SkidS) { _smokeT -= dt; if (_smokeT <= 0f) { _smokeT = 0.05f; Dust.Land(Film.Root, Film.Ground(_ship.position), 4); } }
                look = Vector3.Lerp(_land, _skidTo, s) + Vector3.up * 1.4f;
            }
            if (u >= BipeOutS && Film.Once("bipeout") && Film.Bipe != null)
            {
                var port = _ship.position + Vector3.up * 1.4f;
                Film.StageBipe(port, port + CamDir);
                Film.Bipe.Stage(BipeAt, BipeAt + CamDir);
                _dizzy = DizzyStars(Film.Root);
                Burst.Play(Film.Root, port, Color.white, 10, 3f, 0.5f, 0.15f, 2f);
                Film.Sfx(Cue.BipeChirp, 0.6f);
                Film.Sfx(Cue.VillainDizzy, 0.35f);
            }
            // Câmera baixa e longe, inclinada para cima; chega um pouco mais perto depois da batida.
            var c = FilmKit.Ease((u - ImpactS) / 2f);
            var want = Vector3.Lerp(_crashCam, _crashCam - CamDir * 3.5f + Vector3.up * 0.4f, c);
            Film.Aim(_land + Vector3.up * 1.5f, want, look);
        }

        private void Impact()
        {
            Film.Shake(0.9f);
            if (_fire != null) { Object.Destroy(_fire); _fire = null; }
            Burst.Play(Film.Root, _land, Dirt, 28, 7f, 1.2f, 0.45f, 9f);
            Burst.Play(Film.Root, _land, SmokeGrey, 18, 3f, 1.8f, 1f, -0.5f);
            Dust.Ring(Film.Root, Film.Ground(_land), 2.4f, 24);
            var smoke = StoryProps.Build("smoke", Film.Root);
            if (smoke != null) { smoke.transform.position = _skidTo + Vector3.up * 0.6f; smoke.transform.localScale = Vector3.one * 0.7f; }
            Film.Sfx(Cue.Boom, 0.75f);
            Film.Sfx(Cue.LandHard, 0.6f);
            // As engrenagens voam de novo, em arco, para todo lado (menos para a câmera).
            for (var i = 0; i < 6; i++)
            {
                var a = (i - 2.5f) * 38f;
                var dir = Quaternion.Euler(0f, a, 0f) * -CamDir;
                var g = Film.Prop("gear", _land + Vector3.up, Random.Range(0f, 360f), 1.2f);
                if (g == null) continue;
                _gears.Add(new Flying { T = g, From = g.position, Vel = dir * Random.Range(4f, 7f) + Vector3.up * Random.Range(7f, 10f) });
            }
            Film.Sfx(Cue.PartFall, 0.5f);
        }

        private void StepGears(float dt)
        {
            foreach (var g in _gears)
            {
                if (g.T == null || g.Landed) continue;
                g.Vel += Vector3.down * 18f * dt;
                g.T.position += g.Vel * dt;
                g.T.Rotate(400f * dt, 0f, 0f, Space.Self);
                var floor = Film.Ground(g.T.position).y;
                if (g.Vel.y < 0f && g.T.position.y <= floor)
                {
                    g.Landed = true;
                    g.T.position = new Vector3(g.T.position.x, floor, g.T.position.z);
                    g.T.rotation = Quaternion.Euler(0f, g.T.eulerAngles.y, 0f);
                    Sparkle.Play(Film.Root, g.T.position + Vector3.up * 0.5f, 6);
                }
            }
        }

        // Tomada 2: o Bipe tonto, de perto; em "olha o tamanho dessas árvores" a câmera desce ao chão e sobe pelo tronco.
        private void Dizzy(float u, float len)
        {
            var said = Said(1, u);
            if (said < 0.58f)
            {
                if (Film.Bipe != null)
                {
                    var sway = Mathf.Sin(u * 3.2f) * 0.12f;
                    Film.Bipe.Stage(BipeAt + Right * sway + Vector3.up * Mathf.Sin(u * 6.4f) * 0.04f, BipeAt + CamDir * 3f + Right * Mathf.Sin(u * 2.1f) * 1.5f);
                }
                CloseBipe(u / len, 0.4f);
                return;
            }
            if (Film.Once("look-up")) { Film.Sfx(Cue.Chime, 0.3f); LookAt(_trunk + Vector3.up * 8f); }
            LookAt(_trunk + Vector3.up * 8f);
            var k = FilmKit.Ease((said - 0.58f) / 0.42f + (u - Film.LineEnd(1, 0) > 0f ? (u - Film.LineEnd(1, 0)) / 1.2f : 0f));
            var dir = FilmKit.Flat(_trunk - HeroAt, Ahead);
            var side = Vector3.Cross(Vector3.up, dir);
            var cam = HeroAt - dir * 2.2f + side * 0.8f + Vector3.up * 0.35f;
            var look = Vector3.Lerp(_trunk + Vector3.up * 2f, _trunk + Vector3.up * GiantM * 0.7f, k);
            Film.Aim(HeroAt + Vector3.up * 0.6f, cam, look);
        }

        // Tomada 3: o herói não desiste, o Bipe chama; depois a câmera sobe por trás e mostra a engrenagem brilhando.
        private void Again(float u, float len, float dt)
        {
            if (_beaconGear != null) _beaconGear.Rotate(0f, 120f * dt, 0f, Space.World);
            if (_glint != null) _glint.intensity = 2f + Mathf.Sin(u * 6f) * 1.5f;
            if (_beacon != null) _beacon.localScale = new Vector3(BeaconWidthM, BeaconHeightM * 0.5f, BeaconWidthM) * (1f + Mathf.Sin(u * 6f) * 0.12f);
            var talkEnd = Mathf.Max(Film.LineEnd(2, 0), Film.LineEnd(2, 1));
            if (talkEnd < 0f) talkEnd = len - RiseS;
            if (Film.Voice.Speaker == Narration.Bipe && Film.Once("go")) { Film.Bipe?.Stage(BipeAt + Vector3.up * 0.25f, HeroHead); Sparkle.Play(Film.Root, BipeFace, 10); Film.Sfx(Cue.BipeHappy, 0.5f); }
            if (u < talkEnd + 0.15f)
            {
                if (Film.Voice.Speaker == Narration.Hero) Film.Bipe?.Stage(BipeAt, HeroHead);
                Converse(u, talkEnd);
                return;
            }
            if (Film.Once("turn")) { PlacePair(FilmKit.Flat(GearAt - HeroAt, Ahead)); Film.Sfx(Cue.Chime, 0.35f); }
            if (Film.Once("sparkle")) Sparkle.Play(Film.Root, GearAt + Vector3.up * 0.8f, 10);
            var k = FilmKit.Ease((u - talkEnd - 0.15f) / Mathf.Max(0.5f, len - talkEnd - 0.15f));
            var dir = FilmKit.Flat(GearAt - HeroAt, Ahead);
            var side = Vector3.Cross(Vector3.up, dir);
            var away = Vector3.Dot(side, _skidTo - HeroAt) > 0f ? -side : side;
            var from = HeroAt - dir * 2.6f + away * 1.2f + Vector3.up * 1.5f;
            var to = HeroAt - dir * 4.6f + away * 1.8f + Vector3.up * 2.6f;
            var look = Vector3.Lerp(HeroAt + Vector3.up + dir * 2.5f, Vector3.Lerp(HeroAt, GearAt, 0.4f) + Vector3.up * 0.3f, k);
            Film.Aim(HeroAt + Vector3.up * 1.2f, Vector3.Lerp(from, to, k), look);
        }

        /// <inheritdoc/>
        public override void Teardown()
        {
            if (_fire != null) Object.Destroy(_fire);
            _fire = null;
            _gears.Clear();
        }

        private static Transform DizzyStars(Transform parent)
        {
            var t = new GameObject("Dizzy").transform;
            t.SetParent(parent, false);
            for (var i = 0; i < 3; i++)
            {
                var a = i * 120f * Mathf.Deg2Rad;
                Art.Part(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.38f, Vector3.one * 0.13f, new Color(1f, 0.9f, 0.35f));
            }
            return t;
        }
    }
}
