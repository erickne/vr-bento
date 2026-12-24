using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Mancha que deixa a criança lenta e com pulo baixo (areia movediça, lama). Sai-se andando ou pulando.</summary>
    public abstract class SlowPatch : SurfacePatch
    {
        private const float SinkSpeed = 0.35f;       // m/s que o boneco afunda parado ou andando
        private const float JumpLift = 0.22f;        // m que cada pulo tira do afundado
        private const float RiseSpeed = 1.6f;        // m/s que o boneco volta ao sair da mancha

        private Transform _avatar;
        private float _avatarBaseY;
        private bool _wasGrounded = true;
        private ParticleSystem _churn;

        /// <summary>Fração da velocidade normal em cima da mancha.</summary>
        protected abstract float SpeedFactor { get; }
        /// <summary>Fração da altura normal do pulo em cima da mancha.</summary>
        protected abstract float JumpFactor { get; }
        /// <summary>Quanto o boneco afunda no máximo, em metros (só o desenho; o corpo não muda).</summary>
        protected virtual float MaxSink => 0f;
        /// <summary>Cor dos grãos ou respingos que saem em volta dos pés.</summary>
        protected virtual Color ChurnColor => SlabColor;

        /// <summary>Quanto o boneco está afundado agora, em metros.</summary>
        public float SinkDepth { get; private set; }

        protected override void Tick(bool on)
        {
            if (on) Player.RequestTerrain(SpeedFactor, JumpFactor, 1f);
            Sink(on);
        }

        // Afunda o desenho do boneco aos pouquinhos; cada pulo puxa para cima; fora da mancha ele volta.
        private void Sink(bool on)
        {
            if (MaxSink <= 0f || Player == null) return;
            var dt = Time.deltaTime;
            var grounded = Player.Grounded;
            if (on)
            {
                if (_avatar == null) Grab();
                if (_wasGrounded && !grounded) { SinkDepth = Mathf.Max(0f, SinkDepth - JumpLift); Game.Audio.Play(Cue.Splash, Player.Body.position, 0.35f); BiomeArt.Puff(_churn, 6); }
                else if (grounded) SinkDepth = Mathf.Min(MaxSink, SinkDepth + SinkSpeed * dt);
            }
            else SinkDepth = Mathf.MoveTowards(SinkDepth, 0f, RiseSpeed * dt);
            _wasGrounded = grounded;
            if (_churn != null)
            {
                _churn.transform.position = Player.Body.position + Vector3.up * 0.05f;
                BiomeArt.Rate(_churn, on && grounded ? 10f : 0f);
            }
            if (_avatar == null) return;
            var p = _avatar.localPosition;
            _avatar.localPosition = new Vector3(p.x, _avatarBaseY - SinkDepth, p.z);
            if (!on && SinkDepth <= 0f) Release();
        }

        private void Grab()
        {
            // O desenho do boneco: o avatar do motor; no teste, o primeiro filho do corpo.
            var avatar = (Player as PlayerMotor)?.Avatar;
            _avatar = avatar != null ? avatar.transform : Player.Body.childCount > 0 ? Player.Body.GetChild(0) : null;
            if (_avatar != null) _avatarBaseY = _avatar.localPosition.y;
            if (_churn == null)
                _churn = BiomeArt.Particles(transform, Vector3.zero, ChurnColor, 0.16f, 0.6f, 0f, new Vector3(1.2f, 1.4f, 1.2f), 0.35f, 8f, 24);
        }

        private void Release()
        {
            if (_avatar != null) _avatar.localPosition = new Vector3(_avatar.localPosition.x, _avatarBaseY, _avatar.localPosition.z);
            _avatar = null;
        }

        private void OnDisable()
        {
            SinkDepth = 0f;
            Release();
        }
    }
}
