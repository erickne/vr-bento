using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Projétil de vilão: bola grande, lenta e de cor forte (lama, noz, gosma, coco, neve). Marca no chão onde vai cair,
    /// some ao bater em parede ou chão, e a bolha da criança estoura. Acertou: o caminho de respawn de sempre;
    /// a bola de neve só deixa a criança lenta por um instante.
    /// </summary>
    public sealed class VillainShot : MonoBehaviour, IPausable, IBubbleTarget
    {
        public const float Gravity = 6f;             // m/s², mais fraca que a de verdade: arco lento e legível
        public const float HitRadiusM = 0.75f;       // do centro da bola ao peito da criança
        public const float MaxLifeS = 5f;
        public const float SlowS = 2.5f;             // bola de neve: tempo lenta
        public const float SlowSpeed = 0.5f;         // e quanto da velocidade sobra
        public const float SlowJump = 0.8f;
        public const int MaxPerLevel = 8;            // teto de projéteis vivos por fase
        private const float MarkPulseHz = 3f;
        private const float SpinDegPerS = 240f;

        private static readonly RaycastHit[] Hits = new RaycastHit[8];   // área de trabalho do raio

        private GameContext _game;
        private Fairness _fair;
        private Transform _owner;
        private Vector3 _velocity;
        private float _gravity;
        private float _life;
        private float _slow;
        private Transform _visual;
        private Transform _mark;
        private bool _done;

        /// <summary>Tipo do projétil.</summary>
        public string Kind { get; private set; }
        /// <summary>Verdadeiro depois que acertou, estourou ou bateu (está sumindo).</summary>
        public bool Done => _done;
        public Vector3 BubbleCenter => transform.position;
        public bool CanBeBubbled => !_done;

        /// <summary>Quantos projéteis de vilão estão voando dentro de root.</summary>
        public static int Count(Transform root)
        {
            if (root == null) return 0;
            var n = 0;
            foreach (var shot in root.GetComponentsInChildren<VillainShot>()) if (!shot._done) n++;
            return n;
        }

        /// <summary>Lança um projétil. target (opcional) é onde ele vai cair: ganha uma marca no chão.</summary>
        public static VillainShot Launch(GameContext game, Fairness fair, Transform owner, string kind,
            Vector3 from, Vector3 velocity, float gravity, Vector3? target)
        {
            var go = new GameObject("VillainShot");
            if (game?.LevelRoot != null) go.transform.SetParent(game.LevelRoot, false);
            go.transform.position = from;
            var shot = go.AddComponent<VillainShot>();
            shot._game = game;
            shot._fair = fair;
            shot._owner = owner;
            shot._velocity = velocity;
            shot._gravity = gravity;
            shot.Kind = string.IsNullOrEmpty(kind) ? "mud" : kind;
            shot._visual = new GameObject("Visual").transform;
            shot._visual.SetParent(go.transform, false);
            BaddieLook.BuildShot(shot._visual, shot.Kind);
            if (target.HasValue) shot._mark = BaddieLook.BuildTargetMark(game?.LevelRoot, target.Value, 1.3f).transform;
            return shot;
        }

        /// <summary>A bolha da criança estourou o projétil.</summary>
        public void OnBubbleHit()
        {
            _game?.Audio.Play(Cue.BubblePop, transform.position);
            Finish();
        }

        private void OnDestroy()
        {
            if (_mark != null) Destroy(_mark.gameObject);
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (_slow > 0f) { UpdateSlow(dt); return; }
            if (_done) return;
            _life += dt;
            if (_life > MaxLifeS) { Finish(); return; }

            var from = transform.position;
            _velocity += Vector3.down * (_gravity * dt);
            var to = from + _velocity * dt;
            _visual.Rotate(SpinDegPerS * dt, 0f, 0f, Space.Self);
            if (_mark != null)
                _mark.localScale = new Vector3(1f, 1f, 1f) * (1f + 0.12f * Mathf.Sin(_life * MarkPulseHz * Mathf.PI * 2f));

            if (HitsPlayer(from, to)) { HitPlayer(); return; }
            if (HitsWorld(from, to, out var at))
            {
                transform.position = at;
                _game?.Audio.Play(Cue.ShotSplat, at);
                Finish();
                return;
            }
            transform.position = to;
        }

        private bool HitsPlayer(Vector3 from, Vector3 to)
        {
            var player = _game?.Player;
            if (player == null) return false;
            var seg = to - from;
            var len = seg.sqrMagnitude;
            var t = len > 0.0001f ? Mathf.Clamp01(Vector3.Dot(player.Center - from, seg) / len) : 0f;
            return (player.Center - (from + seg * t)).sqrMagnitude <= HitRadiusM * HitRadiusM;
        }

        private void HitPlayer()
        {
            var player = _game.Player;
            _game.Audio.Play(Cue.ShotSplat, transform.position);
            if (Kind == "snow" || Kind == "web")
            {
                // Neve e teia não tiram coração: só deixa lenta por um instante.
                _slow = SlowS;
                _done = true;
                _visual.gameObject.SetActive(false);
                if (_mark != null) { Destroy(_mark.gameObject); _mark = null; }
                return;
            }
            if (!player.Frozen && (_fair == null || !_fair.PlayerSafe) && !ShieldTool.Absorb(_game))
            {
                _game.Events.Publish(new PlayerCaught { By = "shot:" + Kind, Position = player.Body.position });
                player.Respawn();
                _game.Audio.Play(Cue.Respawn, transform.position);
            }
            Finish();
        }

        private void UpdateSlow(float dt)
        {
            _slow -= dt;
            _game?.Player?.RequestTerrain(SlowSpeed, SlowJump, 1f);
            if (_slow <= 0f) Destroy(gameObject);
        }

        // Linha do quadro contra o cenário. Ignora gatilhos, a criança, bichos, bolhas e outros vilões.
        private bool HitsWorld(Vector3 from, Vector3 to, out Vector3 at)
        {
            at = to;
            var d = to - from;
            var len = d.magnitude;
            if (len < 0.0001f) return false;
            var count = Physics.RaycastNonAlloc(from, d / len, Hits, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var c = Hits[i].collider;
                if (Hits[i].distance >= best || Ignored(c)) continue;
                best = Hits[i].distance;
                at = Hits[i].point;
            }
            return best < float.MaxValue;
        }

        private bool Ignored(Collider c)
        {
            var body = _game?.Player?.Body;
            if (body != null && c.transform.IsChildOf(body)) return true;
            if (_owner != null && c.transform.IsChildOf(_owner)) return true;
            return c.GetComponentInParent<Creature>() != null || c.GetComponentInParent<BubbleProjectile>() != null
                || c.GetComponentInParent<VillainShot>() != null || c.GetComponentInParent<Baddie>() != null;
        }

        private void Finish()
        {
            _done = true;
            Destroy(gameObject);
        }
    }
}
