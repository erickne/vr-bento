using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Capítulo 8 (nuvens-4, a reta final): o céu escurece com relâmpagos; lá longe, em cima do vulcão, o Rei Magma
    /// enorme, de olhos acesos, com as últimas engrenagens girando em volta dele. O Bipe, sério, diz que chegou a hora
    /// e que não sai do lado do herói; o herói responde "Nem eu do seu!" e os dois encaram o vulcão juntos.
    /// </summary>
    public sealed class Cap8Film : ChapterFilm
    {
        private static readonly float[] MinS = { 5f, 4.5f, 3.2f };
        private const float VolcanoM = 80f, VolcanoScale = 3f;
        private const float KingScale = 7f;
        private const int Orbit = 6;
        private const float OrbitM = 9f;
        private const float FlashEveryS = 1.7f;
        private const float StandS = 2.6f;           // tomada 3: os dois encarando o vulcão depois das falas
        private static readonly Color Storm = new Color(0.1f, 0.08f, 0.16f);
        private static readonly Color Lightning = new Color(0.8f, 0.85f, 1f);
        private static readonly Color Ember = new Color(1f, 0.4f, 0.1f);
        private static readonly Color GearColor = new Color(1f, 0.55f, 0.1f);

        private Vector3 _dir, _far, _kingAt;
        private Transform _king;
        private readonly Transform[] _orbit = new Transform[Orbit];
        private Light _flash, _kingGlow;
        private float _flashT, _flashAge = 9f;

        /// <inheritdoc/>
        public override int Shots => MinS.Length;
        /// <inheritdoc/>
        public override float MinSeconds(int shot) => MinS[shot];
        /// <inheritdoc/>
        public override float After(int shot) => shot == 2 ? StandS : 0f;

        /// <inheritdoc/>
        public override void Setup()
        {
            StagePair();
            _dir = FilmKit.Flat(-CamDir + Right * 0.25f, Ahead);
            _far = HeroAt + _dir * VolcanoM;
            var baseY = HeroAt.y - 24f;   // nas nuvens o chão é alto: o vulcão sobe de lá de baixo
            Film.Prop("volcano", new Vector3(_far.x, baseY, _far.z), 0f, VolcanoScale);
            _kingAt = new Vector3(_far.x, baseY + 14f * VolcanoScale - 1f, _far.z);
            _king = Film.Prop("magma", _kingAt, Quaternion.LookRotation(-_dir).eulerAngles.y, KingScale);
            Film.Cast(Narration.Magma, _king, 4f, 3f);
            for (var i = 0; i < Orbit; i++)
            {
                var g = Art.Soft(PecaMesh.Gear(), Film.Root, _kingAt, GearColor).transform;
                g.localScale = Vector3.one * 2.4f;
                _orbit[i] = g;
            }
            _kingGlow = Film.Lamp("KingGlow", _kingAt + Vector3.up * 8f - _dir * 6f, Ember, 40f, 4f);
            _flash = Film.Lamp("Lightning", Pair + Vector3.up * 30f + _dir * 20f, Lightning, 120f, 0f);
            Film.Sky(false, Storm);
            Film.Fog(260f, 900f);         // a neblina branca das nuvens apagaria o vulcão
        }

        /// <inheritdoc/>
        public override void Enter(int shot)
        {
            if (shot == 0) PlacePair(_dir);
            if (shot == 1) { Film.PlaceHero(HeroAt, HeroAt + CamDir); Film.StageBipe(BipeAt, BipeAt + CamDir * 3f - Right); }
            if (shot == 2) { Film.PlaceHero(HeroAt, HeroAt + CamDir * 3f + Right); Film.StageBipe(BipeAt, HeroHead); }
        }

        /// <inheritdoc/>
        public override void Tick(int shot, float u, float dt)
        {
            var len = Film.ShotLength(shot);
            Storming(u, dt);
            if (shot == 0)
            {
                // Por trás do par, baixo: o vulcão e o rei no horizonte; a câmera sobe devagar.
                LookAt(_kingAt);
                var k = u / len;
                var mid = Pair;
                var side = Vector3.Cross(Vector3.up, _dir);
                var cam = mid - _dir * Mathf.Lerp(2.2f, 3.2f, FilmKit.Ease(k)) + side * 1f + Vector3.up * Mathf.Lerp(0.2f, 0.9f, FilmKit.Ease(k));
                Film.Aim(mid, cam, Vector3.Lerp(mid + _dir * 10f, _kingAt + Vector3.up * 4f, 0.7f));
                if (Film.Once("growl")) Film.Sfx(Cue.VoiceMagmakingIdle, 0.5f);
                return;
            }
            if (shot == 1)
            {
                // O Bipe sério, de perto; no fim da fala, os dois.
                var said = Said(1, u);
                if (said < 0.7f) CloseBipe(said / 0.7f, 0.4f);
                else TwoShot((said - 0.7f) / 0.3f, 3.6f, 3f);
                return;
            }
            var talkEnd = Film.LineEnd(2, 0);
            if (talkEnd < 0f) talkEnd = len - StandS;
            if (u < talkEnd + 0.1f) { CloseHero(u / Mathf.Max(0.5f, talkEnd), -0.35f); return; }
            // Os dois encaram o vulcão juntos; a câmera recua por trás deles.
            if (Film.Once("face")) { PlacePair(_dir); Film.Sfx(Cue.BossSting, 0.4f); }
            Over(_kingAt + Vector3.up * 4f, (u - talkEnd) / Mathf.Max(0.5f, len - talkEnd), 2f, 0.7f, 1.6f);
        }

        // Relâmpagos de tempos em tempos e as engrenagens girando em volta do rei.
        private void Storming(float u, float dt)
        {
            var t = Film.Time;
            for (var i = 0; i < Orbit; i++)
            {
                if (_orbit[i] == null) continue;
                var a = t * 0.8f + i * Mathf.PI * 2f / Orbit;
                _orbit[i].position = _kingAt + new Vector3(Mathf.Cos(a) * OrbitM, 7f + Mathf.Sin(a * 2f) * 1.5f, Mathf.Sin(a) * OrbitM);
                _orbit[i].Rotate(0f, 0f, 120f * dt, Space.Self);
            }
            if (_kingGlow != null) _kingGlow.intensity = 4f + Mathf.Sin(t * 3f) * 1.2f;
            _flashT -= dt;
            if (_flashT <= 0f)
            {
                _flashT = FlashEveryS + Mathf.Sin(t * 7f) * 0.4f;
                _flashAge = 0f;
                Film.Sfx(Cue.Rumble, 0.3f);
            }
            _flashAge += dt;
            if (_flash != null) _flash.intensity = _flashAge < 0.08f || (_flashAge > 0.16f && _flashAge < 0.22f) ? 2.5f : 0f;
        }
    }
}
