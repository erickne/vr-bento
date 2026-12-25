using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Nuvem-trampolim: quica a criança; segurando o pulo, quica mais alto.</summary>
    public sealed class CloudBounce : MechanicBehaviour
    {
        private const float Gravity = 25f;           // m/s², a mesma do personagem
        private const float TopHeight = 0.5f;        // m, altura do tampo sobre o chão
        private const float TopReach = 0.6f;         // m acima do tampo em que ainda pega
        private const float TopBelow = 0.5f;         // m abaixo do tampo em que ainda pega
        private const float HeldBoost = 1.5f;        // multiplica a altura se segura o pulo
        private const float CooldownSeconds = 0.3f;
        private const float SquashSeconds = 0.3f;

        private float _height = 4.5f;                // m do quique normal
        private const float DefaultRadius = 1.2f;    // m do argumento radius quando não vem: a nuvem do desenho
        private float _radius = DefaultRadius;
        private float _halfX = DefaultRadius, _halfZ = DefaultRadius;   // m: meia largura e meio fundo da nuvem desenhada
        private Transform _cloud;
        private float _squash;
        private float _cooldown;

        /// <summary>Altura pedida no último quique, em metros (0 se ainda não quicou).</summary>
        public float LastHeight { get; private set; }

        protected override void OnInit(Params args)
        {
            _height = Mathf.Max(1f, args.GetFloat("height", 4.5f));
            _radius = args.GetFloat("radius", DefaultRadius);
            _cloud = new GameObject("Cloud").transform;
            _cloud.SetParent(transform, false);
            var white = Color.white;
            BiomeArt.Puff(_cloud, new Vector3(0f, 0.3f, 0f), 1.9f, white);
            BiomeArt.Puff(_cloud, new Vector3(-0.8f, 0.2f, 0.1f), 1.2f, white);
            BiomeArt.Puff(_cloud, new Vector3(0.8f, 0.2f, -0.1f), 1.3f, white);
            BiomeArt.Puff(_cloud, new Vector3(0.1f, 0.55f, 0.2f), 1.1f, new Color(0.85f, 0.93f, 1f));
            // Barriga azulada embaixo e bolotas pequenas em cima: a nuvem ganha volume e lê como fofa.
            var belly = BiomeArt.Puff(_cloud, new Vector3(0f, 0.02f, 0f), 2.1f, new Color(0.86f, 0.88f, 1f));
            belly.transform.localScale = new Vector3(2.2f, 0.4f, 1.4f);
            BiomeArt.Puff(_cloud, new Vector3(-0.45f, 0.75f, -0.15f), 0.8f, white);
            BiomeArt.Puff(_cloud, new Vector3(0.5f, 0.7f, 0.25f), 0.7f, white);
            BiomeArt.Puff(_cloud, new Vector3(-1.25f, 0.15f, -0.2f), 0.7f, new Color(0.95f, 0.97f, 1f));
            BiomeArt.Puff(_cloud, new Vector3(1.3f, 0.15f, 0.15f), 0.75f, new Color(0.95f, 0.97f, 1f));
            DrawnReach();
            // Brilhinhos subindo: mostram que ela joga para cima.
            BiomeArt.Particles(_cloud, new Vector3(0f, 0.9f, 0f), new Color(1f, 0.95f, 0.6f, 0.9f), 0.08f, 1.2f, 4f,
                new Vector3(0.2f, 1.6f, 0.2f), _radius * 0.6f, 0f, 8);
        }

        // Quica onde a nuvem está desenhada: elipse que cobre as bolotas (a nuvem é mais larga que funda). O radius da
        // fase aumenta ou diminui a elipse na mesma proporção.
        private void DrawnReach()
        {
            float hx = 0f, hz = 0f;
            foreach (Transform puff in _cloud)
            {
                var half = puff.localScale * 0.5f;   // esfera primitiva: raio 0,5
                hx = Mathf.Max(hx, Mathf.Abs(puff.localPosition.x) + half.x);
                hz = Mathf.Max(hz, Mathf.Abs(puff.localPosition.z) + half.z);
            }
            var scale = _radius / DefaultRadius;
            _halfX = Mathf.Max(0.1f, hx * scale);
            _halfZ = Mathf.Max(0.1f, hz * scale);
        }

        private void Update()
        {
            _cooldown -= Time.deltaTime;
            if (_squash > 0f)
            {
                _squash -= Time.deltaTime;
                var t = Mathf.Clamp01(_squash / SquashSeconds);
                var s = 1f + 0.3f * Mathf.Sin(t * Mathf.PI);
                _cloud.localScale = new Vector3(s, 2f - s, s);
            }
            if (Player == null || _cooldown > 0f) return;

            var feet = Player.Body.position;
            var local = transform.InverseTransformPoint(feet);
            var above = feet.y - (transform.position.y + TopHeight);
            var ex = local.x / _halfX; var ez = local.z / _halfZ;
            if (ex * ex + ez * ez > 1f || above > TopReach || above < -TopBelow) return;
            if (!Player.Grounded && Player.Velocity.y > 0f) return; // subindo: deixa passar

            var held = Game.Input != null && Game.Input.Frame.JumpHeld;
            LastHeight = held ? _height * HeldBoost : _height;
            var v = Player.Velocity;
            Player.Launch(new Vector3(v.x, Mathf.Sqrt(2f * Gravity * LastHeight), v.z));
            Game.Audio.Play(Cue.Spring, transform.position);
            _squash = SquashSeconds;
            _cooldown = CooldownSeconds;
        }
    }
}
