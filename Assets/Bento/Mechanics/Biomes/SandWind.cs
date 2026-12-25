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
        private const float WarnSeconds = 1f;        // s de aviso (bandeira sobe, poeira) antes da rajada
        private const float SoundRadius = 12f;       // m: perto disso a criança ouve o vento
        private const float DustRate = 18f;          // poeira por segundo soprando
        private const int GroundSamples = 17;        // medidas do chão ao longo do caminho de cada grão
        private const float GroundReachM = 4f;       // m acima e abaixo da base em que o grão procura o chão

        private Vector3 _dir = Vector3.right;
        private float _length = 8f;
        private float _force = 3f;                   // m/s de empurrão
        private float _on = 2f;                      // s soprando
        private float _off = 2f;                     // s parado
        private float _clock;
        private Transform[] _grains;
        private float[,] _ground;                    // m acima da base: chão embaixo de cada grão, ao longo do caminho
        private WindFlag _flag;
        private ParticleSystem _dust;
        private bool _wasWarning, _wasBlowing;

        /// <summary>Verdadeiro no segundo antes da rajada: bandeira levanta e a poeira começa.</summary>
        public bool Warning { get; private set; }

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

            // Bandeira na beira do corredor: caída parada, levanta no aviso, voa na rajada.
            var side = Vector3.Cross(Vector3.up, _dir);
            _flag = WindFlag.Create(transform, side * (CorridorWidth * 0.5f + 0.4f), 2.2f, new Color(0.9f, 0.45f, 0.3f));
            _flag.transform.rotation = Quaternion.LookRotation(_dir);
            // Poeira andando com o vento (partículas leves, poucas).
            var flow = new GameObject("Dust").transform;
            flow.SetParent(transform, false);
            flow.rotation = Quaternion.LookRotation(_dir);
            _dust = ElementArt.Streaks(flow, new Vector3(0f, 1f, _length * 0.5f), new Vector3(CorridorWidth, 1.8f, _length), GrainSpeed, 0f, sand);
        }

        // Cartão 91: mede o chão embaixo do caminho de cada grão, para o grão passar por cima de um degrau em vez de
        // atravessá-lo.
        private void Start()
        {
            Physics.SyncTransforms();
            var side = Vector3.Cross(Vector3.up, _dir);
            _ground = new float[GrainCount, GroundSamples];
            for (var i = 0; i < GrainCount; i++)
                for (var k = 0; k < GroundSamples; k++)
                {
                    var at = transform.position + _dir * (_length * k / (GroundSamples - 1f)) + side * (Lane(i) * CorridorWidth);
                    _ground[i, k] = PathClearance.GroundBelow(transform, at, GroundReachM, GroundReachM, out var y) ? Mathf.Max(0f, y - transform.position.y) : 0f;
                }
        }

        private static float Lane(int i) => Mathf.Repeat(i * 0.37f, 1f) - 0.5f;

        private float GroundAt(int grain, float f)
        {
            if (_ground == null) return 0f;
            var x = Mathf.Clamp01(f) * (GroundSamples - 1);
            var k = Mathf.Min(GroundSamples - 2, Mathf.FloorToInt(x));
            // O mais alto dos dois vizinhos: o grão de 0,9 m não pode raspar a quina do degrau.
            return Mathf.Max(_ground[grain, k], _ground[grain, k + 1]);
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            var phase = Mathf.Repeat(_clock, _on + _off);
            Blowing = phase < _on;
            Warning = !Blowing && _off > 0f && phase > _on + _off - Mathf.Min(WarnSeconds, _off);
            Feedback();
            Animate();
            if (!Blowing || Player == null || Player.Held) return;

            var rel = Player.Body.position - transform.position;
            var along = Vector3.Dot(rel, _dir);
            var side = Vector3.Dot(rel, Vector3.Cross(Vector3.up, _dir));
            if (along < 0f || along > _length || Mathf.Abs(side) > CorridorWidth * 0.5f || rel.y < -0.5f || rel.y > CorridorHeight) return;

            Player.Body.position += _dir * (_force * Time.deltaTime);
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        // Aviso e rajada: bandeira, poeira e som nas viradas.
        private void Feedback()
        {
            var near = Player != null && PlayerWithin(_length + SoundRadius);
            if (Warning && !_wasWarning && near) Game.Audio.Play(Cue.Hiss, transform.position, 0.4f);
            if (Blowing && !_wasBlowing && near) Game.Audio.Play(Cue.Whoosh, transform.position, 0.6f);
            _wasWarning = Warning;
            _wasBlowing = Blowing;
            var target = Blowing ? 1f : Warning ? 0.45f : 0.05f;
            _flag.Strength = Mathf.MoveTowards(_flag.Strength, target, Time.deltaTime * 2.5f);
            BiomeArt.Rate(_dust, Blowing ? DustRate : Warning ? DustRate * 0.25f : 0f);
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
                var lane = Lane(i);
                grain.localPosition = _dir * (f * _length) + side * (lane * CorridorWidth) + Vector3.up * (GroundAt(i, f) + 0.4f + Mathf.Repeat(i * 0.23f, 1f) * 1.6f);
                grain.localRotation = Quaternion.LookRotation(_dir) * Quaternion.Euler(0f, 90f, 0f);
            }
        }
    }
}
