using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Capítulo 3 (deserto-1): pegadinhas da Turma do Capuz seguem pela areia; lá longe a montanha de fogo solta fumaça;
    /// o Bipe, de perto, avisa que vai esquentar (gotinhas de suor). Depois os dois partem na direção do vulcão.
    /// </summary>
    public sealed class Cap3Film : ChapterFilm
    {
        private static readonly float[] MinS = { 7f, 3.6f };
        private const int Prints = 9;
        private const float PrintStepM = 0.9f;
        private const float VolcanoM = 85f, VolcanoScale = 1.8f;
        private static readonly Color PrintColor = new Color(0.62f, 0.45f, 0.28f);
        private static readonly Color Sweat = new Color(0.55f, 0.8f, 1f);

        private Vector3 _far, _printDir, _printEnd, _walkFrom;
        private float _dropT;

        /// <inheritdoc/>
        public override int Shots => MinS.Length;
        /// <inheritdoc/>
        public override float MinSeconds(int shot) => MinS[shot];

        /// <inheritdoc/>
        public override void Setup()
        {
            StagePair();
            // As pegadas e o vulcão ficam do lado de lá do par, vistos por cima do ombro.
            _printDir = OpenDir(HeroAt, -CamDir, Prints * PrintStepM + 2f);
            _far = HeroAt + _printDir * VolcanoM;
            var volcano = Film.Prop("volcano", new Vector3(_far.x, HeroAt.y - 3f, _far.z), 0f, VolcanoScale);
            var across = Vector3.Cross(Vector3.up, _printDir);
            for (var i = 0; i < Prints; i++)
            {
                // Duas fileiras de patinhas, alternadas, saindo do pé do par para o vulcão.
                var at = Film.Ground(HeroAt + _printDir * (1.2f + i * PrintStepM) + across * ((i % 2 == 0 ? 0.18f : -0.18f) + 0.5f));
                var paw = Art.Part(PrimitiveType.Sphere, Film.Root, Vector3.zero, new Vector3(0.22f, 0.03f, 0.3f), PrintColor);
                paw.transform.position = at + Vector3.up * 0.01f;
                paw.transform.rotation = Quaternion.LookRotation(_printDir);
                for (var t = 0; t < 3; t++)
                {
                    var toe = Art.Part(PrimitiveType.Sphere, paw.transform, new Vector3((t - 1) * 0.35f, 0f, 0.62f), new Vector3(0.28f, 1f, 0.25f), PrintColor);
                    toe.name = "Toe";
                }
                _printEnd = at;
            }
            if (volcano != null) Film.Fog(70f, 260f);
        }

        /// <inheritdoc/>
        public override void Enter(int shot)
        {
            if (shot == 0) PlacePair(_printDir);
            if (shot == 1) _walkFrom = HeroAt;
        }

        /// <inheritdoc/>
        public override void Tick(int shot, float u, float dt)
        {
            var len = Film.ShotLength(shot);
            if (shot == 1) { Leave(u, len); return; }
            var said = Said(0, u);
            var across = Vector3.Cross(Vector3.up, _printDir);
            if (said < 0.34f)
            {
                // Rente ao chão, ao lado das pegadas: elas levam para longe; o par olha para elas.
                LookAt(_printEnd);
                var k = FilmKit.Ease(said / 0.34f);
                var cam = HeroAt + _printDir * Mathf.Lerp(1.4f, 2.4f, k) - across * 1.3f + Vector3.up * 0.45f;
                Film.Aim(HeroAt + _printDir * 3f, cam, Vector3.Lerp(HeroAt + _printDir * 4f, _printEnd, k) + Vector3.up * 0.2f);
                if (Film.Once("prints")) Film.Sfx(Cue.StepSand, 0.5f);
            }
            else if (said < 0.68f)
            {
                // Por cima do ombro: o vulcão enorme no horizonte, soltando fumaça.
                LookAt(_far + Vector3.up * 20f);
                Over(_far + Vector3.up * 10f, (said - 0.34f) / 0.34f, 2.4f, 0.9f, 0.6f);
                if (Film.Once("rumble")) Film.Sfx(Cue.Rumble, 0.35f);
            }
            else
            {
                // O Bipe de perto, suando: vai esquentar.
                if (Film.Bipe != null) Film.Bipe.Stage(BipeAt + Vector3.up * Mathf.Sin(u * 5f) * 0.03f, BipeAt + CamDir * 3f);
                CloseBipe((said - 0.68f) / 0.32f, 0.35f);
                _dropT -= dt;
                if (_dropT <= 0f && Film.Bipe != null)
                {
                    _dropT = 0.35f;
                    Burst.Play(Film.Root, BipeFace + Vector3.up * 0.22f + Right * 0.15f, Sweat, 2, 0.8f, 0.6f, 0.06f, 4f);
                }
            }
        }

        // Os dois partem na direção do vulcão; a câmera fica e sobe um pouco, com as pegadas na frente deles.
        private void Leave(float u, float len)
        {
            var k = FilmKit.Ease(u / len);
            var at = Film.Ground(Vector3.Lerp(_walkFrom, _walkFrom + _printDir * 3.5f, k));
            Film.PlaceHero(at, at + _printDir);
            var across = Vector3.Cross(Vector3.up, _printDir);
            if (Film.Bipe != null) Film.Bipe.Stage(at + across * 0.95f + Vector3.up * 0.8f, _far);
            var cam = _walkFrom - _printDir * 3f - across * 1.4f + Vector3.up * Mathf.Lerp(1.4f, 2.6f, k);
            Film.Aim(at + Vector3.up * 0.8f, cam, Vector3.Lerp(at + Vector3.up, _far + Vector3.up * 8f, 0.25f));
        }
    }
}
