using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Plataformas-pêndulo ("pendulums"): n tábuas penduradas em correntes, em fila ao longo de +z, balançando de lado
    /// (eixo x) com as vizinhas em contratempo. No meio do balanço elas passam na linha do caminho: é a hora de pular.
    /// </summary>
    public sealed class Pendulums : Challenge
    {
        private const float PadSize = 1.6f;           // m de lado
        private const float Period = 4f;              // s de um vaivém completo

        private float _swing = 30f, _chain = 4f, _clock, _gap = 2.4f;
        private Transform[] _pivots;
        private float[] _angle;                       // graus no último quadro (para saber quando cruza o meio)
        private const float SwishHearM = 7f;          // m: só o pêndulo perto da criança faz o sopro

        /// <summary>Quanto a plataforma i está fora da linha do caminho, em metros.</summary>
        public float OffLine(int i) => Mathf.Abs(_pivots[i].GetChild(0).position.x - transform.position.x);

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 3), 1, 10);
            _gap = Mathf.Clamp(args.GetFloat("gap", 2.4f), 1.8f, 3.2f);
            _swing = Mathf.Clamp(args.GetFloat("swing", 30f), 5f, 50f);
            _chain = Mathf.Clamp(args.GetFloat("chain", 4f), 2f, 8f);
            _clock = args.GetFloat("offset", 0f);
            _pivots = new Transform[n];
            var beam = (n + 0.5f) * _gap;
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, _chain + 0.1f, beam * 0.5f - _gap * 0.25f), new Vector3(0.3f, 0.3f, beam), ChallengeArt.WoodDark);
            for (var e = 0; e < 2; e++)
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, (_chain - 2f) * 0.5f, e * beam - _gap * 0.25f), new Vector3(0.3f, _chain + 2f, 0.3f), ChallengeArt.WoodDark);
            for (var i = 0; i < n; i++)
            {
                var pivot = new GameObject("Pivot" + i).transform;
                pivot.SetParent(transform, false);
                pivot.localPosition = new Vector3(0f, _chain, (i + 0.5f) * _gap);
                var pad = AddPad(pivot, new Vector3(0f, -_chain, 0f), new Vector3(PadSize, 0.25f, PadSize), true, "Swing" + i);
                ChallengeArt.Plank(pad.T, Vector3.zero, new Vector3(PadSize, 0.24f, PadSize), i % 2 == 0 ? ChallengeArt.Wood : ChallengeArt.WoodLight);
                for (var s = -1; s <= 1; s += 2)
                    ChallengeArt.Line(pivot, Vector3.zero, new Vector3(s * PadSize * 0.42f, -_chain, 0f), 0.05f, ChallengeArt.Iron);
                _pivots[i] = pivot;
            }
            Pose();
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            Pose();
        }

        private void Pose()
        {
            for (var i = 0; i < _pivots.Length; i++)
            {
                var a = Mathf.Sin((_clock / Period + i * 0.5f) * Mathf.PI * 2f) * _swing;
                if (_angle == null || _angle.Length != _pivots.Length) _angle = new float[_pivots.Length];
                var pad = _pivots[i].GetChild(0).position;
                if (_angle[i] * a < 0f && PlayerWithin(pad, SwishHearM)) Game.Audio.Play(Cue.Whoosh, pad, 0.22f);
                _angle[i] = a;
                _pivots[i].localRotation = Quaternion.Euler(0f, 0f, a);
                // A tábua fica de pé (nivelada), como um balanço de parquinho.
                _pivots[i].GetChild(0).rotation = transform.rotation;
            }
        }
    }
}
