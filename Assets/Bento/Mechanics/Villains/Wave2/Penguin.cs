using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "penguin": pinguim do gelo. Anda gingando devagar; de repente bate as nadadeiras (aviso), deita de barriga e
    /// escorrega rápido em linha reta, quicando nas paredes. No fim fica tonto girando de barriga para cima.
    /// Vence: sair da linha do escorregão; pisão ou bolha quando tonto.
    /// </summary>
    public sealed class Penguin : Baddie
    {
        public const float WaddleMps = 1.4f;

        private Transform _wingL, _wingR;

        public bool Sliding => Moves.Dashing;

        protected override string Type => "penguin";
        protected override float DefaultScale => 1.1f;
        protected override float DefaultSpeedMps => WaddleMps;
        protected override float DefaultSightM => 11f;

        protected override void Setup(Params args)
        {
            _wingL = Body.Get("WingL");
            _wingR = Body.Get("WingR");
            var kit = EnsureKit();
            kit.Sprint ??= new SprintMove(Pace);
            kit.Ricochet = true;
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            var flap = Moves.Warning ? Mathf.Sin(Time.time * 30f) * 50f : Mathf.Sin(Time.time * 4f) * 10f;
            if (_wingL != null) { _wingL.localRotation = Quaternion.Euler(0f, 0f, -flap); _wingR.localRotation = Quaternion.Euler(0f, 0f, flap); }
            Model.localRotation = Moves.Dashing ? Quaternion.Euler(80f, 0f, 0f) : Quaternion.identity;
            Model.localPosition = Moves.Dashing ? new Vector3(0f, 0.35f, 0f) : Vector3.zero;
            if (Moves.Busy) return;
            if (!engaged) { GoHome(dt); return; }
            if (Touching()) { Catch(); return; }
            Visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 6f) * 8f);   // ginga
            Walk(ToPlayer, Speed, dt);
        }
    }
}
