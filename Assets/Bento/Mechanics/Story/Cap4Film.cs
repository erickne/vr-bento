using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Capítulo 4 (montanha-1): do deserto para a neve. O radar do Bipe apita (luzinha vermelha piscando), a câmera sobe
    /// até o pico nevado onde uma engrenagem brilha, e o herói treme de frio, soltando fumacinha pela boca.
    /// </summary>
    public sealed class Cap4Film : ChapterFilm
    {
        private static readonly float[] MinS = { 7f, 3.4f };
        private const float PeakM = 34f, PeakHeightM = 30f;
        private const float BeepHz = 2.4f;
        private static readonly Color Rock = new Color(0.55f, 0.56f, 0.62f);
        private static readonly Color Snow = new Color(0.95f, 0.97f, 1f);
        private static readonly Color Red = new Color(1f, 0.2f, 0.15f);
        private static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
        private static readonly Color Breath = new Color(0.95f, 0.97f, 1f);

        private Vector3 _peakDir, _peak, _top;
        private Light _radar, _glint;
        private Transform _topGear;
        private float _beepT, _breathT, _snowT;

        /// <inheritdoc/>
        public override int Shots => MinS.Length;
        /// <inheritdoc/>
        public override float MinSeconds(int shot) => MinS[shot];

        /// <inheritdoc/>
        public override void Setup()
        {
            StagePair();
            _peakDir = FilmKit.Flat(-CamDir + Right * 0.3f, Ahead);
            _peak = Film.Ground(HeroAt + _peakDir * PeakM);
            // O pico: rocha com a ponta branca (e um ombro menor ao lado), alto o bastante para a câmera subir por ele.
            var mountain = FilmKit.Child("Peak", Film.Root, _peak, true);
            Art.Cone(mountain, Vector3.zero, new Vector3(PeakHeightM * 0.9f, PeakHeightM, PeakHeightM * 0.9f), Rock);
            Art.Cone(mountain, Vector3.up * PeakHeightM * 0.58f, new Vector3(PeakHeightM * 0.4f, PeakHeightM * 0.43f, PeakHeightM * 0.4f), Snow);
            Art.Cone(mountain, new Vector3(12f, 0f, 6f), new Vector3(16f, 18f, 16f), Rock);
            Art.Cone(mountain, new Vector3(12f, 10.4f, 6f), new Vector3(7f, 7.7f, 7f), Snow);
            _top = _peak + Vector3.up * (PeakHeightM + 0.6f);
            _topGear = Art.Soft(PecaMesh.Gear(), Film.Root, _top, Gold).transform;
            _topGear.localScale = Vector3.one * 3f;
            _glint = Film.Lamp("PeakGlint", _top + Vector3.up, Gold, 14f, 4f);
            _radar = Film.Lamp("Radar", BipeAt + Vector3.up * 0.4f, Red, 2.5f, 0f);
            Film.Fog(60f, 240f);
        }

        /// <inheritdoc/>
        public override void Enter(int shot)
        {
            if (shot == 0) PlacePair(_peakDir);
            if (shot == 1) { Film.PlaceHero(HeroAt, HeroAt + CamDir); Film.StageBipe(BipeAt, HeroHead); }
        }

        /// <inheritdoc/>
        public override void Tick(int shot, float u, float dt)
        {
            var len = Film.ShotLength(shot);
            if (_topGear != null) _topGear.Rotate(0f, 90f * dt, 0f, Space.World);
            if (_glint != null) _glint.intensity = 3f + Mathf.Sin(u * 5f) * 1.5f;
            _snowT -= dt;
            if (_snowT <= 0f)
            {
                _snowT = 0.12f;
                Burst.Play(Film.Root, Pair + Vector3.up * 2.5f + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f)), Snow, 3, 0.3f, 2.2f, 0.07f, 0.6f);
            }
            if (shot == 1) { Shiver(u, len, dt); return; }
            var said = Said(0, u);
            Beep(u, said < 0.75f);
            if (said < 0.3f)
            {
                LookAt(HeroAt + _peakDir * 4f);
                TwoShot(said / 0.3f, 4.6f, 3.8f);
            }
            else if (said < 0.72f)
            {
                // Por trás dos dois, a câmera inclina para cima até o pico com a engrenagem brilhando.
                LookAt(_top);
                var k = FilmKit.Ease((said - 0.3f) / 0.42f);
                var mid = Pair;
                var side = Vector3.Cross(Vector3.up, _peakDir);
                var cam = mid - _peakDir * 2.6f + side * 0.9f + Vector3.up * 0.6f;
                Film.Aim(mid, cam, Vector3.Lerp(mid + _peakDir * 6f + Vector3.up * 1.5f, _top, k));
                if (Film.Once("peak")) { Sparkle.Play(Film.Root, _top, 14); Film.Sfx(Cue.Chime, 0.4f); }
            }
            else
            {
                // O herói de perto, tremendo e soltando fumacinha de frio.
                Shiver(u - Film.LineAt(0, 0), len, dt);
            }
        }

        private void Beep(float u, bool on)
        {
            if (_radar == null || Film.Bipe == null) return;
            _radar.transform.position = Film.Bipe.transform.position + Vector3.up * 0.4f;
            var blink = on && Mathf.Repeat(u * BeepHz, 1f) < 0.35f;
            _radar.intensity = blink ? 3f : 0f;
            _beepT -= UnityEngine.Time.deltaTime;
            if (on && _beepT <= 0f) { _beepT = 1f / BeepHz; Film.Sfx(Cue.Tick, 0.3f); }
        }

        private void Shiver(float u, float len, float dt)
        {
            var shake = Mathf.Sin(u * 38f) * 0.025f;
            Film.Game.Player.Teleport(HeroAt + Right * shake, Quaternion.LookRotation(FilmKit.Flat(CamDir, Ahead)).eulerAngles.y);
            _breathT -= dt;
            if (_breathT <= 0f)
            {
                _breathT = 0.9f;
                Fx.Puff(Film.Root, HeroHead + FilmKit.Flat(CamDir, Ahead) * 0.3f - Vector3.up * 0.1f, Breath, 4, 0.25f, 0.5f);
                Film.Sfx(Cue.Float, 0.2f);
            }
            CloseHero(u / Mathf.Max(0.5f, len), -0.3f);
        }
    }
}
