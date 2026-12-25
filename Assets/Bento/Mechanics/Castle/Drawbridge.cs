using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Ponte levadiça: em pé tampa a entrada; com o sinal desce devagar sobre o fosso. A dobradiça fica em z=0 local e a
    /// ponte deitada vai para -z. Args: len (m), w (m), signal, open=1, moat=1, moatlen (m), look.
    /// Pisar na água do fosso devolve a criança ao último ponto seguro.
    /// </summary>
    public sealed class Drawbridge : CastlePiece
    {
        private const float LowerSeconds = 3f;     // tempo para deitar
        private const float HingeYM = 0.12f;       // altura da dobradiça; o tampo fica 0,1 m acima dela
        private const float DeckThickM = 0.2f;
        private const float WaterFeetM = 0.18f;    // pé abaixo disto, dentro do fosso, é água

        private Transform _pivot;
        private readonly Transform[] _chains = new Transform[2];
        private float _down;       // 0 em pé, 1 deitada
        private bool _lowering;
        private IDisposable _sub;
        private string _signal;
        private float _creak;      // s até o próximo rangido
        private float _len, _w, _moatLen;
        private bool _moat;

        /// <summary>Terminou de deitar.</summary>
        public bool IsDown => _down >= 1f;

        protected override string DefaultLook => "wood";

        protected override void Make(Params args)
        {
            _len = Mathf.Max(3f, args.GetFloat("len", 6.6f));
            _w = Mathf.Max(2f, args.GetFloat("w", 3.4f));
            _signal = args.GetString("signal", "gate");
            _moat = args.GetBool("moat", false);
            _moatLen = Mathf.Max(_w + 2f, args.GetFloat("moatlen", 14f));

            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = Vector3.up * HingeYM;
            var deck = new GameObject("Deck").transform;
            deck.SetParent(_pivot, false);
            deck.localPosition = new Vector3(0f, 0f, -_len * 0.5f);
            Art.Part(PrimitiveType.Cube, deck, Vector3.zero, new Vector3(_w, DeckThickM, _len), Style.Wood);
            for (var z = -_len * 0.5f + 0.5f; z < _len * 0.5f; z += 1f)
                Art.Part(PrimitiveType.Cube, deck, new Vector3(0f, DeckThickM * 0.5f, z), new Vector3(_w + 0.1f, 0.04f, 0.12f), Style.Trim);
            Art.Part(PrimitiveType.Cube, deck, new Vector3(-_w * 0.5f, 0.05f, 0f), new Vector3(0.12f, 0.2f, _len), Style.Metal);
            Art.Part(PrimitiveType.Cube, deck, new Vector3(_w * 0.5f, 0.05f, 0f), new Vector3(0.12f, 0.2f, _len), Style.Metal);
            var box = deck.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(_w, DeckThickM, _len);
            _pivot.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            Site.Colliders++;
            for (var i = 0; i < 2; i++)
            {
                _chains[i] = new GameObject("Chain" + i).transform;
                _chains[i].SetParent(transform, false);
                Art.Part(PrimitiveType.Cube, _chains[i], new Vector3(0f, 0f, 0.5f), new Vector3(0.08f, 0.08f, 1f), Style.Metal);
            }
            if (_moat) BuildMoat();
            if (args.GetBool("open", false)) { _down = 1f; _lowering = true; }
            Apply();
            Site.Link(new Vector3(0f, 0f, 0.6f), new Vector3(0f, 0f, -_len - 0.6f), true, "drawbridge", _signal);
            Site.Walk(new Vector3(0f, 0f, -_len - 1.5f));
            Site.Walk(new Vector3(0f, 0f, 1.5f));
            _sub = Game.Events.Subscribe<Signal>(OnSignal);
        }

        private void BuildMoat()
        {
            var g = Site.Art;
            var width = _len - 0.6f;
            var center = new Vector3(0f, 0.03f, -_len * 0.5f);
            Site.Cube(center, new Vector3(_moatLen, 0.06f, width), Style.Water, 0f, g);
            Site.Cube(center + new Vector3(0f, 0f, width * 0.5f + 0.2f), new Vector3(_moatLen, 0.1f, 0.4f), Style.Trim, 0f, g);
            Site.Cube(center + new Vector3(0f, 0f, -width * 0.5f - 0.2f), new Vector3(_moatLen, 0.1f, 0.4f), Style.Trim, 0f, g);
            for (var i = 0; i < 5; i++)
            {
                var ripple = new GameObject("Ripple" + i).transform;
                ripple.SetParent(Site.Live, false);
                ripple.localPosition = center + new Vector3((CastleKit.Hash(i, 3) - 0.5f) * _moatLen * 0.8f, 0.04f, (CastleKit.Hash(i, 7) - 0.5f) * width * 0.6f);
                Art.Part(PrimitiveType.Cube, ripple, Vector3.zero, new Vector3(1.2f, 0.02f, 0.15f), Color.Lerp(Style.Water, Color.white, 0.45f));
                var m = ripple.gameObject.AddComponent<CastleMotion>();
                m.Mode = CastleMotion.Kind.Bob; m.Axis = Vector3.right; m.Speed = 0.25f + i * 0.04f; m.Amount = 0.4f;
            }
        }

        private void OnSignal(Signal s)
        {
            if (!string.Equals(s.Name, _signal, StringComparison.OrdinalIgnoreCase) || _lowering) return;
            _lowering = true;
            Game.Audio.Play(Cue.Clank, transform.position, 0.7f);
        }

        private void Update()
        {
            if (_lowering && _down < 1f)
            {
                _down = Mathf.MoveTowards(_down, 1f, Time.deltaTime / LowerSeconds);
                // Desce rangendo e assenta com um baque de madeira.
                _creak -= Time.deltaTime;
                if (_creak <= 0f && _down < 1f) { _creak = 0.9f; Game.Audio.Play(Cue.Creak, transform.position, 0.7f); }
                if (_down >= 1f) Game.Audio.Play(Cue.Hammer, transform.position, 0.5f);
                Apply();
            }
            if (_moat && Player != null && InWater(Player.Body.position)) Player.Respawn();
        }

        private bool InWater(Vector3 feet)
        {
            var local = transform.InverseTransformPoint(feet);
            if (local.y > WaterFeetM) return false;
            var halfW = (_len - 0.6f) * 0.5f;
            return Mathf.Abs(local.x) < _moatLen * 0.5f && Mathf.Abs(local.z + _len * 0.5f) < halfW;
        }

        private void Apply()
        {
            var angle = Mathf.Lerp(90f, 0f, Mathf.SmoothStep(0f, 1f, _down));
            _pivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
            for (var i = 0; i < 2; i++)
            {
                var x = (i == 0 ? -1f : 1f) * (_w * 0.5f - 0.1f);
                var tip = _pivot.localPosition + _pivot.localRotation * new Vector3(x, 0.1f, -_len + 0.3f);
                var anchor = new Vector3(x, 5.5f, 0.4f);
                var d = anchor - tip;
                _chains[i].localPosition = tip;
                _chains[i].localRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                _chains[i].localScale = new Vector3(1f, 1f, d.magnitude);
            }
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
