using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Corredor de vento do deserto: empurra a criança de lado em rajadas que ligam e desligam.</summary>
    public sealed class SandWind : MechanicBehaviour
    {
        private const float CorridorWidth = 4f;      // m de largura do corredor
        private const float CorridorHeight = 3f;     // m de altura acima do chão
        private const int GrainCount = 16;           // grãos de areia voando
        private const float GrainSpeed = 7f;         // m/s dos grãos

        private Vector3 _dir = Vector3.right;
        private float _length = 8f;
        private float _force = 3f;                   // m/s de empurrão
        private float _on = 2f;                      // s soprando
        private float _off = 2f;                     // s parado
        private float _clock;
        private Transform[] _grains;

        /// <summary>Verdadeiro enquanto a rajada sopra.</summary>
        public bool Blowing { get; private set; }

        protected override void OnInit(Params args)
        {
            var d = BiomeArt.List(args.GetString("dir", "1,0"), 2);
            _dir = new Vector3(d[0], 0f, d[1]);
            _dir = _dir.sqrMagnitude < 0.0001f ? Vector3.right : _dir.normalized;
            _length = Mathf.Max(1f, args.GetFloat("length", 8f));
            _force = args.GetFloat("force", 3f);
            _on = Mathf.Max(0.1f, args.GetFloat("on", 2f));
            _off = Mathf.Max(0f, args.GetFloat("off", 2f));
            _clock = args.GetFloat("offset", 0f);

            // Grãos de areia: riscos claros que andam na direção do vento.
            _grains = new Transform[GrainCount];
            var sand = new Color(0.97f, 0.88f, 0.6f);
            for (var i = 0; i < GrainCount; i++)
                _grains[i] = Art.Part(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(0.9f, 0.1f, 0.1f), sand).transform;
            // Setas no chão do começo do corredor: mostram o lado do sopro mesmo parado.
            var arrow = Art.Cone(transform, _dir * 0.3f + Vector3.up * 0.05f, new Vector3(0.7f, 0.5f, 0.7f), new Color(1f, 0.6f, 0.15f));
            arrow.transform.rotation = Quaternion.LookRotation(_dir) * Quaternion.Euler(90f, 0f, 0f);
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            Blowing = Mathf.Repeat(_clock, _on + _off) < _on;
            Animate();
            if (!Blowing || Player == null || Player.Held) return;

            var rel = Player.Body.position - transform.position;
            var along = Vector3.Dot(rel, _dir);
            var side = Vector3.Dot(rel, Vector3.Cross(Vector3.up, _dir));
            if (along < 0f || along > _length || Mathf.Abs(side) > CorridorWidth * 0.5f || rel.y < -0.5f || rel.y > CorridorHeight) return;

            Player.Body.position += _dir * (_force * Time.deltaTime);
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        private void Animate()
        {
            var side = Vector3.Cross(Vector3.up, _dir);
            for (var i = 0; i < GrainCount; i++)
            {
                var grain = _grains[i];
                grain.gameObject.SetActive(Blowing);
                if (!Blowing) continue;
                var f = Mathf.Repeat(_clock * GrainSpeed / _length + i * 0.0625f, 1f);
                var lane = Mathf.Repeat(i * 0.37f, 1f) - 0.5f;
                grain.localPosition = _dir * (f * _length) + side * (lane * CorridorWidth) + Vector3.up * (0.4f + Mathf.Repeat(i * 0.23f, 1f) * 1.6f);
                grain.localRotation = Quaternion.LookRotation(_dir) * Quaternion.Euler(0f, 90f, 0f);
            }
        }
    }
}
