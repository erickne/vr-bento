using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Capítulo 5 (floresta-4, de noite): de baixo, entre as copas, o disco voador passa baixinho com o facho de luz
    /// varrendo e some no céu; o Bipe acende a luz dele e o herói chega pertinho; os dois juntos, com vaga-lumes.
    /// </summary>
    public sealed class Cap5Film : ChapterFilm
    {
        private static readonly float[] MinS = { 7f, 3.4f };
        private const float PassEnd = 0.58f;          // parte da fala em que o disco já passou
        private const float SaucerUpM = 9f, SaucerSpanM = 26f;
        private const float BipeGlow = 2.4f;
        private static readonly Color Glow = new Color(0.55f, 0.85f, 1f);
        private static readonly Color Firefly = new Color(0.85f, 1f, 0.4f);
        private static readonly string[] Trees = { "tree_pineTallA_detailed", "tree_tall_dark", "tree_pineTallC_detailed", "tree_detailed_dark" };

        private Transform _saucer;
        private Vector3 _passFrom, _passTo, _away, _skyDir;
        private Light _bipeLight;
        private float _flyT;

        /// <inheritdoc/>
        public override int Shots => MinS.Length;
        /// <inheritdoc/>
        public override float MinSeconds(int shot) => MinS[shot];

        /// <inheritdoc/>
        public override void Setup()
        {
            StagePair();
            _skyDir = FilmKit.Flat(-CamDir, Ahead);
            var across = Vector3.Cross(Vector3.up, _skyDir);
            // Copas altas emoldurando o céu do lado de lá do par.
            for (var i = 0; i < Trees.Length; i++)
                Tree(Trees[i], HeroAt + _skyDir * (7f + (i % 2) * 3f) + across * ((i - 1.5f) * 4.5f), 11f + (i % 3) * 2f, i * 50f);
            _passFrom = HeroAt + _skyDir * 9f - across * SaucerSpanM * 0.5f + Vector3.up * SaucerUpM;
            _passTo = HeroAt + _skyDir * 9f + across * SaucerSpanM * 0.5f + Vector3.up * SaucerUpM;
            _away = _passTo + _skyDir * 30f + Vector3.up * 30f;
            _saucer = Film.Prop("saucerbeam", _passFrom, 0f, 1.4f);
            _bipeLight = Film.Lamp("BipeGlow", BipeAt, Glow, 5f, 0f);
        }

        /// <inheritdoc/>
        public override void Enter(int shot)
        {
            if (shot == 0) PlacePair(_skyDir);
            if (shot == 1)
            {
                if (_saucer != null) _saucer.gameObject.SetActive(false);
                HeroAt = Film.Ground(Vector3.Lerp(HeroAt, BipeAt, 0.25f));
                Film.PlaceHero(HeroAt, HeroAt + CamDir);
                Film.StageBipe(BipeAt, HeroHead);
            }
        }

        /// <inheritdoc/>
        public override void Tick(int shot, float u, float dt)
        {
            var len = Film.ShotLength(shot);
            if (_bipeLight != null && Film.Bipe != null) _bipeLight.transform.position = Film.Bipe.transform.position + Vector3.up * 0.3f;
            if (shot == 1)
            {
                if (_bipeLight != null) _bipeLight.intensity = BipeGlow;
                _flyT -= dt;
                if (_flyT <= 0f) { _flyT = 0.4f; Sparkle.Play(Film.Root, Pair + new Vector3(Random.Range(-2f, 2f), Random.Range(0.2f, 1.8f), Random.Range(-2f, 2f)), 2); }
                TwoShot(u / len, 3.6f, 2.8f, 0.2f);
                return;
            }
            var said = Said(0, u);
            if (said < PassEnd)
            {
                // De baixo, por trás do par, para o alto: o disco cruza o céu sobre as copas e acelera para longe.
                var k = said / PassEnd;
                if (_saucer != null)
                {
                    var pass = Mathf.Clamp01(k / 0.75f);
                    var pos = Vector3.Lerp(_passFrom, _passTo, FilmKit.Ease(pass));
                    if (k > 0.75f) pos = Vector3.Lerp(_passTo, _away, FilmKit.Ease((k - 0.75f) / 0.25f));
                    _saucer.position = pos;
                    _saucer.rotation = Quaternion.Euler(0f, u * 90f, Mathf.Sin(u * 2f) * 6f);
                }
                if (Film.Once("buzz")) Film.Sfx(Cue.VillainBuzz, 0.4f);
                if (k > 0.75f && Film.Once("zoom")) Film.Sfx(Cue.Whoosh, 0.5f);
                var target = _saucer != null ? _saucer.position : _passTo;
                LookAt(target);
                var mid = Pair;
                var cam = mid - _skyDir * 1.8f + Vector3.up * 0.2f + Vector3.Cross(Vector3.up, _skyDir) * 0.8f;
                Film.Aim(mid, cam, Vector3.Lerp(mid + _skyDir * 4f + Vector3.up * 2f, target, 0.55f));
                return;
            }
            // O Bipe acende e chama para perto; o herói chega mais junto.
            if (Film.Once("glow")) Film.Sfx(Cue.Chime, 0.35f);
            var g = FilmKit.Ease((said - PassEnd) / 0.2f);
            if (_bipeLight != null) _bipeLight.intensity = BipeGlow * g;
            var close = FilmKit.Ease((said - PassEnd) / (1f - PassEnd));
            Film.PlaceHero(Film.Ground(Vector3.Lerp(HeroAt, Vector3.Lerp(HeroAt, BipeAt, 0.25f), close)), BipeAt);
            if (Film.Bipe != null) Film.Bipe.Stage(BipeAt, BipeAt + CamDir * 3f);
            CloseBipe(close, 0.4f);
        }
    }
}
