using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "ghost": fantasma de lençol (noite, caverna). Só anda quando a criança não está olhando para ele; olhou, ele para
    /// e tapa a cara com as mãos, envergonhado. Encostar: volta ao ponto seguro. Vence: pisão ou bolha.
    /// </summary>
    public sealed class Ghost : Baddie
    {
        private const float LookHalfDeg = 55f;    // dentro deste ângulo da frente da câmera conta como "olhando"
        private const float FloatM = 0.12f;
        private const float FloatHz = 0.8f;

        private Transform _handL, _handR;
        private Vector3 _handLRest, _handRRest;

        /// <summary>Verdadeiro enquanto a criança olha para ele (e ele fica parado).</summary>
        public bool Watched { get; private set; }

        protected override string Type => "ghost";
        protected override float DefaultSpeedMps => 2.6f;
        protected override float DefaultSightM => 14f;

        protected override void Setup(Params args)
        {
            _handL = Body.Get("HandL");
            _handR = Body.Get("HandR");
            _handLRest = _handL.localPosition;
            _handRRest = _handR.localPosition;
            EnsureKit();
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            var forward = Game.Camera != null ? Game.Camera.PlanarForward : Player.Body.forward;
            Watched = engaged && MoveMath.Looking(Player.Body.position, forward, transform.position + Vector3.up, LookHalfDeg);
            // Mãos na cara quando olhado.
            var face = new Vector3(0f, Body.HeightM * 0.75f, 0.4f);
            var k = 1f - Mathf.Exp(-10f * dt);
            _handL.localPosition = Vector3.Lerp(_handL.localPosition, Watched ? face + Vector3.left * 0.12f : _handLRest, k);
            _handR.localPosition = Vector3.Lerp(_handR.localPosition, Watched ? face + Vector3.right * 0.12f : _handRRest, k);
            Model.localPosition = new Vector3(0f, FloatM + Mathf.Sin(Time.time * FloatHz * Mathf.PI * 2f) * FloatM, 0f);
            Moves.Tick(dt, engaged && !Watched);
            if (Moves.Busy || Watched) return;
            if (!engaged) { GoHome(dt); return; }
            if (Touching()) { Catch(); return; }
            Walk(ToPlayer, Speed, dt);
        }
    }
}
