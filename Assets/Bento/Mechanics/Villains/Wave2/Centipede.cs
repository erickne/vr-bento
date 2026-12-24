using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "centipede": centopeia grande — cabeça e cinco gomos que seguem o caminho dela. Encostar em qualquer parte manda
    /// de volta. Só o último gomo, o do rabo que brilha amarelo, sente o golpe: pisão ou bolha nele. Cada golpe tira um
    /// gomo e o rabo novo acende. Vence: dar a volta e pegar o rabo.
    /// </summary>
    public sealed class Centipede : Baddie
    {
        public const int MaxSegments = 5;
        public const float GapM = 0.85f;         // entre gomos (antes do tamanho)
        public const float CrawlMps = 2.4f;
        public const float TrailStepM = 0.1f;
        private static readonly Color TailGlow = new Color(1f, 0.9f, 0.25f);

        private readonly List<Transform> _segments = new List<Transform>();
        private readonly List<Vector3> _trail = new List<Vector3>();
        private GameObject _glow;

        public int Segments => _segments.Count;
        public Vector3 Tail => _segments.Count > 0 ? _segments[_segments.Count - 1].position : transform.position;

        protected override string Type => "centipede";
        protected override BaddieSize Size => BaddieSize.Big;
        protected override float DefaultScale => 1.4f;
        protected override float DefaultSpeedMps => CrawlMps;
        protected override float DefaultSightM => 14f;
        protected override Vector3 StompPoint => Tail;
        protected override float StompTopM => 0.95f * Scale;
        public override Vector3 BubbleCenter => Tail + Vector3.up * (0.5f * Scale);

        protected override void Setup(Params args)
        {
            var color = args.Has("color") ? args.GetColor("color", Color.white) : (Color?)null;
            for (var i = 0; i < MaxSegments; i++)
            {
                var seg = new GameObject("Segment" + i).transform;
                seg.SetParent(transform.parent, false);
                seg.position = transform.position - transform.forward * (GapM * Scale * (i + 1));
                seg.rotation = transform.rotation;
                var model = new GameObject("Model").transform;
                model.SetParent(seg, false);
                model.localScale = Vector3.one * Scale * (1f - i * 0.06f);
                BaddieLook.Build(model, "segment", color);
                _segments.Add(seg);
            }
            for (var d = 0f; d < GapM * Scale * (MaxSegments + 1); d += TrailStepM)
                _trail.Add(transform.position - transform.forward * d);
            LightTail();
        }

        private void LightTail()
        {
            if (_glow != null) Destroy(_glow);
            if (_segments.Count == 0) return;
            _glow = Art.Part(PrimitiveType.Sphere, _segments[_segments.Count - 1], new Vector3(0f, 0.95f * Scale, 0f), Vector3.one * 0.45f * Scale, TailGlow);
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            var moved = engaged ? Walk(ToPlayer, Speed, dt) : !GoHome(dt);
            if (moved && (_trail.Count == 0 || (transform.position - _trail[0]).sqrMagnitude > TrailStepM * TrailStepM))
            {
                _trail.Insert(0, transform.position);
                var keep = Mathf.CeilToInt(GapM * Scale * (MaxSegments + 1) / TrailStepM) + 2;
                if (_trail.Count > keep) _trail.RemoveRange(keep, _trail.Count - keep);
            }
            var per = Mathf.Max(1, Mathf.RoundToInt(GapM * Scale / TrailStepM));
            for (var i = 0; i < _segments.Count; i++)
            {
                var k = Mathf.Min(_trail.Count - 1, per * (i + 1));
                var at = _trail[k];
                var ahead = _trail[Mathf.Max(0, k - per)];
                var seg = _segments[i];
                seg.position = at + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 6f + i)) * 0.06f;
                var look = MoveMath.Planar(ahead - at);
                if (look.sqrMagnitude > 0.0001f) seg.rotation = Quaternion.LookRotation(look, Vector3.up);
            }
            if (Touching() || TouchingBody()) Catch();
        }

        private bool TouchingBody()
        {
            var feet = Player.Body.position;
            foreach (var s in _segments)
                if (MoveMath.Planar(feet - s.position).magnitude < 0.7f * Scale && Mathf.Abs(feet.y - s.position.y) < CatchHeightM) return true;
            return false;
        }

        // Cada golpe tira o gomo do rabo; o de antes vira o rabo novo e acende.
        protected override void Hurt()
        {
            var keep = Mathf.Clamp(Mathf.CeilToInt(MaxSegments * (float)HitsLeft / HitsMax), 1, MaxSegments);
            while (_segments.Count > keep)
            {
                var last = _segments[_segments.Count - 1];
                _segments.RemoveAt(_segments.Count - 1);
                Destroy(last.gameObject);
            }
            LightTail();
            Game.Audio.Play(Cue.PartFall, transform.position);
        }

        protected override void Cleanup()
        {
            foreach (var s in _segments) if (s != null) Destroy(s.gameObject);
            _segments.Clear();
        }
    }
}
