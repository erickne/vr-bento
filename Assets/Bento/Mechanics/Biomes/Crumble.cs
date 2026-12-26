using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Plataforma de pedra que treme e cai depois de pisada, e volta depois de um tempo.</summary>
    public sealed class Crumble : MechanicBehaviour
    {
        private const float RestLiftM = 0.03f;      // m que a laje sobe sobre o chão (cartão 114)
        private const float Thickness = 0.4f;        // m, espessura do tampo
        private const float OnTopAbove = 0.35f;      // m acima do topo em que os pés ainda contam como "em cima"
        private const float OnTopBelow = 0.15f;      // m abaixo do topo em que ainda contam
        private const float ShakeMeters = 0.06f;     // m de tremor
        private const float FallGravity = 20f;       // m/s² da queda do visual
        private const float FallSeconds = 1f;        // s de queda antes de sumir
        private const float RiseSeconds = 0.6f;      // s subindo de volta, com suavidade
        private const float RiseFrom = 1.5f;         // m abaixo de onde volta subindo
        private const int CrackCount = 4;            // riscos de rachadura no aviso
        private static readonly Color Dust = new Color(0.6f, 0.48f, 0.4f, 0.9f);
        private const float ChunkBevelM = 0.09f;     // m da quina dos quatro blocos da laje macia
        private const float ChunkTiltDeg = 50f;      // graus por segundo que cada bloco tomba enquanto cai
        private const float ChunkSpreadM = 0.5f;     // m/s que cada bloco se afasta do meio enquanto cai

        private Transform[] _chunks;                 // os quatro blocos (só com a vida ligada)
        private Vector3[] _chunkRest;

        private float _w = 2.5f;
        private float _d = 2.5f;
        private float _delay = 1f;                   // s de tremor até cair
        private float _respawn = 4f;                 // s até voltar
        private BoxCollider _box;
        private Transform _visual;
        private Renderer _strip;
        private float _timer;
        private float _fallSpeed;
        private GameObject _cracks;
        private ParticleSystem _crumbs;
        private float _rise = -1f;                   // s desde que voltou (negativo = parada)

        /// <summary>Verdadeiro enquanto treme, antes de cair.</summary>
        public bool Shaking { get; private set; }
        /// <summary>Verdadeiro enquanto está caída (sem chão).</summary>
        public bool Fallen { get; private set; }

        protected override void OnInit(Params args)
        {
            _w = args.GetFloat("w", 2.5f);
            _d = args.GetFloat("d", 2.5f);
            _delay = Mathf.Max(0.1f, args.GetFloat("delay", 1f));
            _respawn = Mathf.Max(0.5f, args.GetFloat("respawn", 4f));
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            if (Vida.On)
            {
                // Laje de quatro blocos de pedra encostados (lê como "vai soltar"); na queda cada um tomba para o seu lado.
                _chunks = new Transform[4];
                _chunkRest = new Vector3[4];
                var block = RoundMesh.SoftBox(new Vector3(_w * 0.5f, Thickness, _d * 0.5f), ChunkBevelM, 1);   // pedra lascada: um corte só na quina, menos triângulos
                for (var k = 0; k < 4; k++)
                {
                    _chunkRest[k] = new Vector3((k % 2 == 0 ? -1f : 1f) * _w * 0.25f, -Thickness * 0.5f + RestLiftM, (k < 2 ? -1f : 1f) * _d * 0.25f);
                    var tone = k == 0 || k == 3 ? new Color(0.36f, 0.26f, 0.24f) : new Color(0.4f, 0.3f, 0.27f);
                    _chunks[k] = Art.Soft(block, _visual, _chunkRest[k], tone).transform;
                }
            }
            else Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, -Thickness * 0.5f + RestLiftM, 0f), new Vector3(_w, Thickness, _d), new Color(0.36f, 0.26f, 0.24f));
            // Com os blocos macios a faixa sobe meio centímetro: o topo dela não fica colado no topo dos blocos.
            _strip = Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, (_chunks != null ? -0.015f : -0.02f) + RestLiftM, 0f),
                new Vector3(Mathf.Max(0.1f, _w - 0.4f), 0.04f, Mathf.Max(0.1f, _d - 0.4f)), new Color(0.55f, 0.4f, 0.32f)).GetComponent<Renderer>();
            // Rachaduras escuras escondidas: aparecem quando treme (aviso antes de cair).
            _cracks = new GameObject("Cracks");
            _cracks.transform.SetParent(_visual, false);
            _cracks.transform.localPosition = Vector3.up * RestLiftM;
            for (var k = 0; k < CrackCount; k++)
            {
                var at = new Vector3((k - 1.5f) * _w * 0.18f, 0.005f, (k % 2 - 0.5f) * _d * 0.25f);
                var size = new Vector3(_w * 0.45f, 0.015f, 0.06f);
                var dark = new Color(0.2f, 0.14f, 0.12f);
                // Risco de 1,5 cm: com a vida ligada é caixa crua (12 triângulos); o chanfro não se vê.
                var c = _chunks != null ? Art.Soft(PecaMesh.PlainBox(), _cracks.transform, at, dark) : Art.Part(PrimitiveType.Cube, _cracks.transform, at, size, dark);
                if (_chunks != null) c.transform.localScale = size;
                c.transform.localRotation = Quaternion.Euler(0f, 20f + k * 47f, 0f);
            }
            _cracks.SetActive(false);
            _crumbs = BiomeArt.Particles(transform, new Vector3(0f, -Thickness, 0f), Dust, 0.12f, 0.8f, 0f, new Vector3(0.4f, -0.5f, 0.4f), Mathf.Min(_w, _d) * 0.45f, 9f, 24);
            _box = gameObject.AddComponent<BoxCollider>();
            // Cartão 114: a laje inteira (desenho e colisor) sobe 3 cm: parada rente ao chão, o topo brigava com o terreno.
            _box.center = new Vector3(0f, -Thickness * 0.5f + RestLiftM * 0.5f, 0f);
            _box.size = new Vector3(_w, Thickness + RestLiftM, _d);
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (Fallen)
            {
                _timer += dt;
                if (_timer < FallSeconds)
                {
                    _fallSpeed += FallGravity * dt;
                    _visual.localPosition += Vector3.down * (_fallSpeed * dt);
                    if (_chunks != null)
                        for (var k = 0; k < _chunks.Length; k++)
                        {
                            var away = new Vector3(_chunkRest[k].x, 0f, _chunkRest[k].z).normalized;
                            _chunks[k].localPosition = _chunkRest[k] + away * (ChunkSpreadM * _timer);
                            _chunks[k].localRotation = Quaternion.AngleAxis(ChunkTiltDeg * _timer, Vector3.Cross(Vector3.up, away));
                        }
                }
                else if (_visual.gameObject.activeSelf) _visual.gameObject.SetActive(false);
                if (_timer >= _respawn) Restore();
                return;
            }
            if (_rise >= 0f)
            {
                _rise += dt;
                _visual.localPosition = Vector3.down * (RiseFrom * (1f - BiomeArt.EaseOut(_rise / RiseSeconds)));
                if (_rise >= RiseSeconds) { _rise = -1f; _visual.localPosition = Vector3.zero; _box.enabled = true; }
                else return; // subindo: ainda não dá para pisar nem tremer
            }
            if (Shaking)
            {
                _timer += dt;
                _visual.localPosition = new Vector3(Mathf.Sin(Time.time * 80f) * ShakeMeters, 0f, Mathf.Cos(Time.time * 71f) * ShakeMeters);
                if (_timer >= _delay) Fall();
            }
            else if (PlayerOnTop())
            {
                Shaking = true;
                _timer = 0f;
                _strip.sharedMaterial = Art.Paint(new Color(1f, 0.45f, 0.1f)); // rachaduras laranja: vai cair
                _cracks.SetActive(true);
                BiomeArt.Rate(_crumbs, 14f);
                Game.Audio.Play(Cue.Crack, transform.position, 0.6f);
            }
        }

        private void Fall()
        {
            Shaking = false;
            Fallen = true;
            _timer = 0f;
            _fallSpeed = 0f;
            _box.enabled = false;
            BiomeArt.Rate(_crumbs, 0f);
            BiomeArt.Puff(_crumbs, 12);
            Game.Audio.Play(Cue.Rumble, transform.position, 0.5f);
        }

        private void Restore()
        {
            Fallen = false;
            _timer = 0f;
            _visual.localPosition = Vector3.down * RiseFrom;
            _rise = 0f;
            _cracks.SetActive(false);
            _visual.gameObject.SetActive(true);
            if (_chunks != null)
                for (var k = 0; k < _chunks.Length; k++) _chunks[k].SetLocalPositionAndRotation(_chunkRest[k], Quaternion.identity);
            _strip.sharedMaterial = Art.Paint(new Color(0.55f, 0.4f, 0.32f));
            // O chão só volta a segurar quando a laje termina de subir.
        }

        private bool PlayerOnTop()
        {
            if (Player == null || !Player.Grounded) return false;
            var local = transform.InverseTransformPoint(Player.Body.position);
            return Mathf.Abs(local.x) <= _w * 0.5f && Mathf.Abs(local.z) <= _d * 0.5f
                && local.y <= OnTopAbove && local.y >= -OnTopBelow;
        }
    }
}
