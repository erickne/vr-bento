using Bento.Core;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Perigo de teste: anda para +X e, se a criança está perto, chama Respawn (como um vilão que pega).</summary>
    public sealed class CutsceneTestHazard : MechanicBehaviour
    {
        /// <summary>Velocidade, em m/s.</summary>
        public const float SpeedMps = 2f;
        /// <summary>Raio em que pega a criança, em metros.</summary>
        public const float CatchM = 50f;

        protected override void OnInit(Params args) { }

        private void Update()
        {
            transform.position += Vector3.right * (SpeedMps * Time.deltaTime);
            if (PlayerWithin(CatchM)) Player.Respawn();
        }
    }
}
